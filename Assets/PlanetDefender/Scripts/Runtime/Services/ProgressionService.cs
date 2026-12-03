using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    // Roadmap phase 3: everything a session leaves behind. Each service reads and writes SaveService.Data; callers save.

    // Research lab: six permanent upgrades bought with Bank Gold.
    public static class ResearchService
    {
        static GameConfig config;
        public static void Init(GameConfig c) => config = c;

        public static int Level(string id)
        {
            foreach (var r in SaveService.Data.research) if (r.id == id) return r.level;
            return 0;
        }

        public static int TotalLevels
        {
            get { int n = 0; foreach (var r in SaveService.Data.research) n += r.level; return n; }
        }

        public static float Value(string id) => config?.Research(id) is ResearchConfig r ? r.Value(Level(id)) : 0f;
        public static bool Maxed(string id) => config?.Research(id) is ResearchConfig r && Level(id) >= r.MaxLevel;
        public static int Price(string id) => config?.Research(id) is ResearchConfig r ? r.Price(Level(id)) : 0;
        public static bool CanBuy(string id) => !Maxed(id) && EconomyService.BankGold >= Price(id);

        public static bool Buy(string id)
        {
            if (!CanBuy(id)) return false;
            int price = Price(id);
            var data = SaveService.Data;
            data.bankGold -= price;
            var entry = data.research.Find(r => r.id == id);
            if (entry == null) data.research.Add(entry = new UpgradeLevel { id = id, level = 0 });
            entry.level++;
            SaveService.Save();
            PlaygamaBridgeAdapter.Analytics("research_buy", new Dictionary<string, object> { { "branch", id }, { "level", entry.level }, { "price", price } });
            AchievementService.Check();
            return true;
        }

        // Effects, read by RunState.Fresh and PlayerStats.Compute.
        public static int ExtraLives => Mathf.RoundToInt(Value("hull"));
        public static float GoldBonus => Value("magnet");
        public static float DamageBonus => Value("cannon");
        public static float FireRateBonus => Value("reactor");
        public static float XpBonus => Value("scanner");
        public static int StartGold => Mathf.RoundToInt(Value("salvage"));
    }

    // Planet mastery: playing a planet levels it up and strengthens its passive.
    public static class MasteryService
    {
        static GameConfig config;
        public static void Init(GameConfig c) => config = c;
        public const int MaxLevel = 5;

        public static int Xp(string planet)
        {
            foreach (var m in SaveService.Data.mastery) if (m.id == planet) return m.level;
            return 0;
        }

        public static int Level(string planet)
        {
            if (config == null) return 1;
            int xp = Xp(planet), level = 1;
            var t = config.mastery.thresholds;
            for (int i = 1; i < t.Length && i < MaxLevel; i++) if (xp >= t[i]) level = i + 1;
            return level;
        }

        // 0..1 progress to the next level (1 at max).
        public static float Progress(string planet)
        {
            int level = Level(planet);
            var t = config.mastery.thresholds;
            if (level >= MaxLevel || level >= t.Length) return 1f;
            int from = t[level - 1], to = t[level];
            return Mathf.Clamp01((Xp(planet) - from) / (float)Mathf.Max(1, to - from));
        }

        public static int MaxedPlanets
        {
            get { int n = 0; if (config != null) foreach (var p in config.planets) if (Level(p.id) >= MaxLevel) n++; return n; }
        }

        // Returns the levels gained (0 when none).
        public static int AddRun(string planet, int score)
        {
            if (config == null || score <= 0) return 0;
            int before = Level(planet);
            int gain = Mathf.Max(1, Mathf.RoundToInt(score / Mathf.Max(1f, config.mastery.scorePerXp)));
            var data = SaveService.Data;
            var entry = data.mastery.Find(m => m.id == planet);
            if (entry == null) data.mastery.Add(entry = new UpgradeLevel { id = planet, level = 0 });
            entry.level += gain;
            return Level(planet) - before;
        }

        public static float PassiveMultiplier(string planet) => 1f + config.mastery.passivePerLevel * (Level(planet) - 1);
        public static float NoPassiveGoldBonus(string planet) => config.mastery.goldPerLevelNoPassive * (Level(planet) - 1);
    }

    // Satellite colour schemes, unlocked by achievements.
    public static class SkinService
    {
        static GameConfig config;
        public static event Action Changed;
        public static void Init(GameConfig c) => config = c;
        public static SkinConfig Current => config?.Skin(SaveService.Data.skin);
        public static bool Unlocked(SkinConfig skin) => skin != null && SaveService.Data.achievements.Count >= skin.achievements;

        public static void Select(string id)
        {
            var skin = config.Skin(id);
            if (!Unlocked(skin) || SaveService.Data.skin == id) return;
            SaveService.Data.skin = id;
            SaveService.Save();
            Changed?.Invoke();
        }
    }

    // Thirty achievements over lifetime stats, mirrored to Game Center / Play Games when signed in.
    public static class AchievementService
    {
        static GameConfig config;
        public static event Action<AchievementConfig> Unlocked;
        public static void Init(GameConfig c) { config = c; }

        public static int Count => SaveService.Data.achievements.Count;
        public static bool Has(string id) => SaveService.Data.achievements.Contains(id);

        public static int StatValue(string stat)
        {
            var d = SaveService.Data;
            var s = d.stats;
            switch (stat)
            {
                case "kills": return s.kills;
                case "score": return d.bestScore;
                case "survive": return d.bestSeconds;
                case "sectors": return s.bestSector;
                case "level": return s.bestLevel;
                case "gold": return s.gold;
                case "big": return s.bigKills;
                case "planets": return d.unlockedPlanets.Count;
                case "missions": return d.missionsDone;
                case "daily": return d.dailyStreak;
                case "research": return ResearchService.TotalLevels;
                case "mastery": return MaxMasteryLevel();
                case "challenges": return s.challenges;
                case "revive": return s.revives;
                case "killstreak": return s.killStreak;
                case "bosses": return s.bossKills;
                case "evolutions": return s.evolutions;
                case "evac": return (int)System.Math.Min(int.MaxValue, s.evacuated);
                case "saved": return d.savedPlanets.Count;
            }
            return 0;
        }

        static int MaxMasteryLevel()
        {
            int best = 1;
            if (config != null) foreach (var p in config.planets) best = Mathf.Max(best, MasteryService.Level(p.id));
            return best;
        }

        // Unlocks whatever the current stats have reached. Rewards go to the bank; the caller's next save keeps them.
        public static void Check()
        {
            if (config == null) return;
            bool any = false;
            foreach (var a in config.achievements)
            {
                if (Has(a.id) || StatValue(a.stat) < a.target) continue;
                SaveService.Data.achievements.Add(a.id);
                SaveService.Data.bankGold += a.reward;
                any = true;
                SocialService.Unlock(a);
                PlaygamaBridgeAdapter.Analytics("achievement", new Dictionary<string, object> { { "id", a.id }, { "count", Count } });
                Unlocked?.Invoke(a);
            }
            if (any) SaveService.Save();
        }

        // Re-sends every unlocked achievement after a sign-in, in case it was earned offline.
        public static void SyncAll()
        {
            if (config == null) return;
            foreach (var a in config.achievements) if (Has(a.id)) SocialService.Unlock(a);
        }
    }

    // Three missions a day, the same for everyone that day, plus a bonus for finishing all three.
    public static class DailyMissionService
    {
        static GameConfig config;
        public static void Init(GameConfig c) { config = c; Roll(); }

        public sealed class Entry { public DailyMissionConfig config; public int progress; public bool paid; public float Fraction => Mathf.Clamp01(progress / (float)Mathf.Max(1, config.target)); }

        static void Roll()
        {
            var data = SaveService.Data;
            int today = DailyService.Today;
            if (data.dailyMissionDay == today && data.dailyMissions.Count > 0) return;
            data.dailyMissionDay = today;
            data.dailyMissions.Clear();
            data.dailyMissionsPaid.Clear();
            data.dailyBonusPaid = false;
            var pool = new List<DailyMissionConfig>(config.dailyMissions.pool);
            var rng = new System.Random(today * 7919 + 17);
            var usedStats = new HashSet<string>();
            while (data.dailyMissions.Count < config.dailyMissions.count && pool.Count > 0)
            {
                var pick = pool[rng.Next(pool.Count)];
                pool.Remove(pick);
                if (usedStats.Contains(pick.stat)) continue;   // three different kinds of goal
                usedStats.Add(pick.stat);
                data.dailyMissions.Add(new MissionState { id = pick.id });
            }
        }

        static DailyMissionConfig Config(string id)
        {
            foreach (var m in config.dailyMissions.pool) if (m.id == id) return m;
            return null;
        }

        public static List<Entry> Active()
        {
            if (config != null) Roll();
            var list = new List<Entry>();
            foreach (var s in SaveService.Data.dailyMissions)
            {
                var c = Config(s.id);
                if (c != null) list.Add(new Entry { config = c, progress = s.progress, paid = SaveService.Data.dailyMissionsPaid.Contains(s.id) });
            }
            return list;
        }

        public static int AllDoneBonus => config?.dailyMissions.allDoneBonus ?? 0;
        public static bool BonusPaid => SaveService.Data.dailyBonusPaid;

        // Run end: adds this run to today's missions and banks any newly finished ones. Returns the gold paid.
        public static int AddRun(RunState run)
        {
            if (config == null || run == null) return 0;
            Roll();
            var data = SaveService.Data;
            int paid = 0, done = 0;
            foreach (var s in data.dailyMissions)
            {
                var c = Config(s.id);
                if (c == null) continue;
                switch (c.stat)
                {
                    case "kills": s.progress += run.kills; break;
                    case "gold": s.progress += run.goldEarned; break;
                    case "survive": s.progress = Mathf.Max(s.progress, Mathf.FloorToInt(run.elapsed)); break;
                    case "score": s.progress = Mathf.Max(s.progress, run.score); break;
                    case "level": s.progress = Mathf.Max(s.progress, run.level); break;
                    case "sectors": s.progress = Mathf.Max(s.progress, run.sectorsPassed + 1); break;
                    case "bosses": s.progress += run.bossKills; break;
                }
                if (s.progress >= c.target && !data.dailyMissionsPaid.Contains(s.id))
                {
                    data.dailyMissionsPaid.Add(s.id);
                    paid += c.reward;
                }
                if (data.dailyMissionsPaid.Contains(s.id)) done++;
            }
            if (done >= data.dailyMissions.Count && data.dailyMissions.Count > 0 && !data.dailyBonusPaid)
            {
                data.dailyBonusPaid = true;
                paid += config.dailyMissions.allDoneBonus;
            }
            data.bankGold += paid;
            if (paid > 0) PlaygamaBridgeAdapter.Analytics("daily_missions_paid", new Dictionary<string, object> { { "gold", paid }, { "done", done } });
            return paid;
        }
    }

    // Daily challenge: one seed and one rule change per day, a daily best and a first-finish reward.
    public static class ChallengeService
    {
        static GameConfig config;
        public static void Init(GameConfig c) => config = c;
        public static bool Available => config != null && config.challenges.rules.Length > 0;
        public static int Seed => DailyService.Today * 104729 + 31;
        public static ChallengeConfig Today => Available ? config.challenges.rules[((DailyService.Today % config.challenges.rules.Length) + config.challenges.rules.Length) % config.challenges.rules.Length] : null;
        public static int BestToday => SaveService.Data.challengeDay == DailyService.Today ? SaveService.Data.challengeBest : 0;
        public static bool RewardPending => SaveService.Data.challengePaidDay != DailyService.Today;
        public static int Reward => config?.challenges.reward ?? 0;
        public static int FinishSeconds => config?.challenges.finishSeconds ?? 60;

        // Run end. Returns the gold paid for the first finish today (0 otherwise).
        public static int Finish(RunState run, out bool newBest)
        {
            newBest = false;
            var data = SaveService.Data;
            int today = DailyService.Today;
            if (data.challengeDay != today) { data.challengeDay = today; data.challengeBest = 0; }
            data.stats.challenges++;
            if (run.score > data.challengeBest) { data.challengeBest = run.score; newBest = true; }
            int paid = 0;
            if (data.challengePaidDay != today && run.elapsed >= FinishSeconds)
            {
                data.challengePaidDay = today;
                paid = Reward;
                data.bankGold += paid;
            }
            PlaygamaBridgeAdapter.Analytics("challenge_end", new Dictionary<string, object> { { "rule", Today?.id }, { "score", run.score }, { "elapsed", Mathf.RoundToInt(run.elapsed) } });
            return paid;
        }
    }

    // Offline earnings and the comeback gift.
    public static class OfflineService
    {
        static GameConfig config;
        public static void Init(GameConfig c) => config = c;
        static long Now => DateTime.UtcNow.Ticks;

        public static float Rate => config == null ? 0 : config.offline.goldPerMinute + config.offline.perSalvageLevel * ResearchService.Level("salvage");
        public static int Cap => config == null ? 0 : Mathf.RoundToInt(config.offline.maxMinutes * Rate);

        // Gold waiting since the player left (0 if below the minimum worth showing).
        public static int Pending
        {
            get
            {
                var d = SaveService.Data;
                if (config == null || d.offlineFromUtc <= 0) return 0;
                double minutes = Math.Min(config.offline.maxMinutes, Math.Max(0, (Now - d.offlineFromUtc) / (double)TimeSpan.TicksPerMinute));
                int gold = Mathf.FloorToInt((float)(minutes * Rate));
                return gold >= config.offline.minClaim ? gold : 0;
            }
        }

        public static double MinutesToCap
        {
            get
            {
                var d = SaveService.Data;
                if (config == null) return 0;
                if (d.offlineFromUtc <= 0) return config.offline.maxMinutes;
                return Math.Max(0, config.offline.maxMinutes - (Now - d.offlineFromUtc) / (double)TimeSpan.TicksPerMinute);
            }
        }

        public static int Claim(bool doubled)
        {
            int gold = Pending * (doubled ? 2 : 1);
            SaveService.Data.offlineFromUtc = Now;
            if (gold > 0) EconomyService.AddBank(gold); else SaveService.Save();
            PlaygamaBridgeAdapter.Analytics("offline_claim", new Dictionary<string, object> { { "gold", gold }, { "doubled", doubled } });
            return gold;
        }

        // The clock starts when the player leaves (pause, quit) and only if nothing is pending already.
        public static void MarkAway()
        {
            var d = SaveService.Data;
            d.lastSeenUtc = Now;
            if (d.offlineFromUtc <= 0 || Pending == 0) d.offlineFromUtc = Now;
        }

        // Called once at boot: a gap of comebackDays or more pays a one-time gift (returned; 0 otherwise).
        public static int TakeComeback()
        {
            var d = SaveService.Data;
            int today = DailyService.Today, last = d.lastPlayDay;
            d.lastPlayDay = today;
            if (config == null || last < 0 || today - last < config.offline.comebackDays) return 0;
            d.bankGold += config.offline.comebackGold;
            PlaygamaBridgeAdapter.Analytics("comeback", new Dictionary<string, object> { { "days", today - last } });
            return config.offline.comebackGold;
        }
    }
}
