using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    // Pre-launch features: level-up card reroll, the core crystal choice after each boss, and the planet rescue goal.
    public sealed partial class GameManager
    {
        // ------------------------------------------------------------------ reroll

        public enum RerollKind { None, Free, Ad, Gold }

        int adRerollLevel = -1;   // one ad-paid reroll per level-up

        // What the reroll button offers now: the run's free rerolls first, then one rewarded ad per level-up, then gold.
        public RerollKind NextReroll(out int price)
        {
            price = 0;
            var run = Run;
            if (run == null || State != GameState.LevelUp || choosingCrystal) return RerollKind.None;
            var cfg = Config.reroll;
            if (run.rerolls < cfg.free) return RerollKind.Free;
            if (RewardedAvailable && adRerollLevel != run.level) return RerollKind.Ad;
            int paid = Mathf.Clamp(run.rerolls - cfg.free, 0, 4);
            price = Mathf.RoundToInt(cfg.price * Mathf.Pow(cfg.growth, paid));
            return RerollKind.Gold;
        }

        public void Reroll(Action<bool> done)
        {
            var kind = NextReroll(out int price);
            if (kind == RerollKind.None || busy) { done?.Invoke(false); return; }
            if (kind == RerollKind.Free) { DealAgain("free", 0); done?.Invoke(true); return; }
            if (kind == RerollKind.Gold)
            {
                if (Run.sessionGold < price) { done?.Invoke(false); return; }
                Run.sessionGold -= price;
                Run.goldSpent += price;
                UI.Hud.SetGold(Run.sessionGold);
                DealAgain("gold", price);
                done?.Invoke(true);
                return;
            }
            ShowRewarded(PlaygamaBridgeAdapter.AdReroll, granted =>
            {
                if (State != GameState.LevelUp) return;
                if (granted) { adRerollLevel = Run.level; DealAgain("ad", 0); }
                done?.Invoke(granted);
            });
        }

        void DealAgain(string how, int price)
        {
            Run.rerolls++;
            Offers = UpgradeShop.Roll(Config, Run, rng, 3, false);
            UI.LevelUp.Deal(Run, Offers);
            AudioService.Instance?.Play(Sfx.Purchase, 0.5f, 1.25f);
            PlaygamaBridgeAdapter.Analytics("reroll", new Dictionary<string, object>
                { { "how", how }, { "price", price }, { "level", Run.level }, { "count", Run.rerolls } });
        }

        // ------------------------------------------------------------------ core crystals

        bool crystalQueued, choosingCrystal, skipBreakAd;
        float crystalAt;

        // After a boss falls the celebration plays first; the choice opens once the run is live again (a level-up the
        // boss's XP earned waits behind it).
        void QueueCrystal()
        {
            if (Config.crystals.Length == 0 || Run == null) return;
            crystalQueued = true;
            crystalAt = Time.unscaledTime + 1.4f;
        }

        bool CrystalDue => crystalQueued && Time.unscaledTime >= crystalAt && State == GameState.Running && Run != null;

        void BeginCrystalChoice()
        {
            crystalQueued = false;
            var run = Run;
            var offers = RollCrystals(run, 3);
            if (offers.Count == 0) return;
            State = GameState.LevelUp;
            choosingCrystal = true;
            Arena.InputEnabled = false;
            TimeController.Freeze(0.22f);
            AudioService.Instance?.Duck(true);
            AudioService.Instance?.Play(Sfx.LevelUp, 0.9f, 0.8f);
            HapticsService.Play(Haptic.Success);
            Juice.BloomPulse(1.2f, 0.6f);
            SaveSnapshot();
            UI.Hud.HideHint();
            UI.LevelUp.OpenCrystals(run, offers);
        }

        // Three crystals this run does not own yet, in random order.
        List<CrystalConfig> RollCrystals(RunState run, int count)
        {
            var pool = new List<CrystalConfig>();
            foreach (var c in Config.crystals) if (!run.crystals.Contains(c.id)) pool.Add(c);
            for (int i = pool.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
            return pool.GetRange(0, Mathf.Min(count, pool.Count));
        }

        public void PickCrystal(CrystalConfig crystal)
        {
            if (State != GameState.LevelUp || !choosingCrystal || crystal == null) return;
            choosingCrystal = false;
            var run = Run;
            run.crystals.Add(crystal.id);
            if (crystal.stat == "hull")
            {
                int lives = Mathf.RoundToInt(crystal.value);
                run.maxHp += lives;
                run.hp = Mathf.Min(run.maxHp, run.hp + lives);
            }
            Arena.RecomputeStats();
            AudioService.Instance?.Play(Sfx.Purchase);
            UI.Hud.Radio(Loc.T("radio_crystal"));
            // The boss fight was the break; no interstitial right after its reward.
            skipBreakAd = true;
            PlaygamaBridgeAdapter.Analytics("crystal_pick", new Dictionary<string, object>
                { { "crystal", crystal.id }, { "boss", run.bossKills }, { "elapsed", Mathf.RoundToInt(run.elapsed) } });
        }

        // ------------------------------------------------------------------ planet rescue

        // A normal run that evacuates the planet's target saves it: a banner, the radio's closing line, a score bonus and,
        // the first time for that planet, gold. The run goes on for the high score.
        void TickRescue()
        {
            var run = Run;
            if (run == null || run.rescued || run.RescueTarget <= 0 || run.evacuated < run.RescueTarget) return;
            run.rescued = true;
            var data = SaveService.Data;
            var planet = run.planet;
            bool first = !data.savedPlanets.Contains(planet.id);
            int gold = first ? Config.rescue.firstGold + Config.rescue.goldStep * Config.PlanetIndex(planet) : 0;
            if (first) data.savedPlanets.Add(planet.id);
            run.score += Config.rescue.score;
            if (gold > 0)
            {
                run.sessionGold += gold;
                run.goldEarned += gold;
                UI.FlyCoin(Arena.Planet.transform.position, UI.Hud.PunchGold);
                UI.Hud.SetGold(run.sessionGold);
            }
            string name = Loc.T("planet_" + planet.id);
            string body = "+" + UIKit.Num(Config.rescue.score) + (gold > 0 ? "  ·  +" + UIKit.Num(gold) : "");
            UI.Hud.Announce(Loc.T("rescue_title"), body, Palette.Buy);
            UI.Hud.Radio(Loc.F("radio_rescued", name));
            AudioService.Instance?.Play(Sfx.NewBest);
            HapticsService.Play(Haptic.Success);
            Juice.BloomPulse(1.4f, 0.8f);
            Vfx.Play(assets.levelUpBurst, Arena.Planet.transform.position, 1.8f, Palette.Buy);
            Arena.Planet.Pulse(0.15f);
            AchievementService.Check();
            SaveSnapshot();
            SaveService.Save();
            PlaygamaBridgeAdapter.Analytics("planet_saved", new Dictionary<string, object>
                { { "planet", planet.id }, { "first", first }, { "elapsed", Mathf.RoundToInt(run.elapsed) }, { "level", run.level } });
        }
    }
}
