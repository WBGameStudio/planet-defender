using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    // Everything one run owns. Discarded at settlement; nothing here is permanent (GDD §3.1, §8).
    public sealed class RunState
    {
        public string runId;
        public PlanetConfig planet;
        public int hp, maxHp, level = 1, xp, score, sessionGold, goldEarned, goldSpent, kills, sectorsPassed;
        public float elapsed;
        public bool reviveUsed, settled;
        public readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();

        public int killStreak, bestStreak;
        public int bossKills, bossesSeen;
        public double evacuated;   // people flown out while the planet held (the story counter on the results screen)
        public readonly List<string> crystals = new List<string>();   // core crystals picked after bosses
        public int rerolls;          // level-up rerolls used this run
        public bool rescued;         // the planet's evacuation target was reached this run
        public double RescueTarget => challenge == null && planet != null ? planet.rescue : 0;
        public float RescueProgress => RescueTarget > 0 ? Mathf.Clamp01((float)(evacuated / RescueTarget)) : 0f;
        public float Combo { get; private set; } = 1f;
        public ChallengeConfig challenge;   // daily challenge rule; null for a normal run
        public bool IsChallenge => challenge != null;

        // Research adds lives and starting gold; a challenge rule can fix the lives.
        public static RunState Fresh(PlanetConfig planet, ChallengeConfig challenge = null)
        {
            int hp = challenge != null && challenge.lives > 0 ? challenge.lives : planet.hp + ResearchService.ExtraLives;
            return new RunState
            {
                runId = Guid.NewGuid().ToString("N"),
                planet = planet,
                hp = hp,
                maxHp = hp,
                sessionGold = challenge != null ? 0 : ResearchService.StartGold,
                challenge = challenge,
            };
        }

        public static RunState FromSnapshot(RunSnapshot s, GameConfig config)
        {
            var run = new RunState
            {
                runId = s.runId, planet = config.Planet(s.planet), hp = Mathf.Max(1, s.hp), level = Mathf.Max(1, s.level), xp = s.xp,
                score = s.score, sessionGold = s.sessionGold, goldEarned = s.goldEarned, goldSpent = s.goldSpent, kills = s.kills,
                elapsed = s.elapsedSeconds, reviveUsed = s.reviveUsed,
                bossKills = s.bossKills, bossesSeen = s.bossesSeen, evacuated = s.evacuated, rerolls = s.rerolls, rescued = s.rescued,
            };
            if (s.crystals != null) run.crystals.AddRange(s.crystals);
            run.maxHp = Mathf.Max(run.planet.hp + ResearchService.ExtraLives + run.CrystalLives(config), run.hp);
            if (!string.IsNullOrEmpty(s.challengeId)) foreach (var c in config.challenges.rules) if (c.id == s.challengeId) { run.challenge = c; run.maxHp = Mathf.Max(run.hp, c.lives > 0 ? c.lives : run.maxHp); }
            // Older saves have no sector count: already-passed milestones must not pay out again.
            run.sectorsPassed = Mathf.Max(s.sectorsPassed, config.SectorsAt(s.elapsedSeconds));
            if (s.upgrades != null) foreach (var u in s.upgrades) run.upgrades[u.id] = u.level;
            return run;
        }

        public RunSnapshot ToSnapshot()
        {
            var s = new RunSnapshot
            {
                runId = runId, planet = planet.id, hp = hp, level = level, xp = xp, score = score, sessionGold = sessionGold,
                goldEarned = goldEarned, goldSpent = goldSpent, kills = kills, reviveUsed = reviveUsed, elapsedSeconds = elapsed, runSettled = settled, sectorsPassed = sectorsPassed,
                challengeId = challenge != null ? challenge.id : "",
                bossKills = bossKills, bossesSeen = bossesSeen, evacuated = evacuated, rerolls = rerolls, rescued = rescued,
            };
            s.crystals.AddRange(crystals);
            foreach (var pair in upgrades) s.upgrades.Add(new UpgradeLevel { id = pair.Key, level = pair.Value });
            return s;
        }

        public int Level(string upgrade) => upgrades.TryGetValue(upgrade, out int l) ? l : 0;

        // Sum of one kind of core-crystal bonus this run owns.
        public float CrystalBonus(GameConfig config, string stat)
        {
            float sum = 0;
            foreach (var id in crystals) { var c = config.Crystal(id); if (c != null && c.stat == stat) sum += c.value; }
            return sum;
        }

        public int CrystalLives(GameConfig config) => Mathf.RoundToInt(CrystalBonus(config, "hull"));
        public int XpNeeded => GameConfig.XpForLevel(level);

        // GDD §6: every 5 consecutive kills +0.25x, capped at 3x; a planet hit drops it back to 1x.
        public void RegisterKill(ComboConfig combo)
        {
            kills++;
            killStreak++;
            if (killStreak > bestStreak) bestStreak = killStreak;
            Combo = Mathf.Min(combo.max, 1f + combo.step * (killStreak / Mathf.Max(1, combo.killsPerStep)));
        }
        public void BreakCombo() { killStreak = 0; Combo = 1f; }
    }

    // Derived numbers for the current planet passive + bought upgrades, with the GDD's hard caps.
    public sealed class PlayerStats
    {
        public float fireInterval, damage, doubleSpread, doubleOffset, explosionRadius, explosionDamage;
        public float freezeDuration, freezeSlow, freezePeriod, droneInterval, laserCooldown, laserDps;
        public bool storm;   // Storm Cannon evolution: hotter, larger bolts
        public float xpMultiplier = 1, goldMultiplier = 1, meteorSpeedMultiplier = 1;
        public int shots = 1, pierce, drones;
        public bool hasShield, hasSlowPulse;
        public float shieldPeriod, slowPulsePeriod, slowPulseDuration, slowPulseAmount;

        public static PlayerStats Compute(GameConfig config, RunState run)
        {
            var p = run.planet;
            var s = new PlayerStats();
            // Mastery strengthens the planet's passive; research applies to every planet.
            float pv = p.value * MasteryService.PassiveMultiplier(p.id);
            float interval = config.player.fireInterval * (1f - ResearchService.FireRateBonus);
            if (p.passive == "fireRate") interval *= 1f - pv;
            interval *= Mathf.Pow(1f - config.Upgrade("rapid_fire").values[0], run.Level("rapid_fire"));
            if (run.challenge != null) interval *= run.challenge.fireInterval;
            interval *= 1f - run.CrystalBonus(config, "fireRate");
            // Evolutions (two maxed upgrades fused into one card): see EvolutionConfig in game_config.json.
            var storm = Evolved(config, run, "storm_cannon");
            if (storm != null) { interval *= storm.value2; s.storm = true; }
            s.fireInterval = Mathf.Max(config.caps.minFireInterval * (run.challenge != null ? run.challenge.fireInterval : 1f), interval);

            s.damage = config.player.bulletDamage * (p.passive == "damage" ? 1f + pv : 1f) * (1f + ResearchService.DamageBonus)
                       * (1f + config.Upgrade("damage_boost").values[0] * run.Level("damage_boost"))
                       * (storm != null ? 1f + storm.value : 1f)
                       * (1f + run.CrystalBonus(config, "damage"));

            int doubleLevel = run.Level("double_shot");
            if (doubleLevel > 0)
            {
                var up = config.Upgrade("double_shot");
                s.shots = 2; s.doubleSpread = up.Value(doubleLevel); s.doubleOffset = up.Value2(doubleLevel);
            }
            s.pierce = Mathf.RoundToInt(config.Upgrade("piercing").Value(run.Level("piercing")));
            var trident = Evolved(config, run, "trident");
            if (trident != null) { s.shots = Mathf.Max(s.shots, Mathf.RoundToInt(trident.value)); s.pierce += Mathf.RoundToInt(trident.value2); s.doubleSpread = Mathf.Max(s.doubleSpread, 7f); }
            s.pierce += Mathf.RoundToInt(run.CrystalBonus(config, "pierce"));

            int explosion = run.Level("explosion");
            s.explosionRadius = config.Upgrade("explosion").Value(explosion);
            s.explosionDamage = explosion > 0 ? config.Upgrade("explosion").Value2(explosion) * s.damage : 0;
            var cryo = Evolved(config, run, "cryo_blast");
            s.freezePeriod = config.freezePulsePeriod;
            if (cryo != null) { s.explosionRadius *= cryo.value; s.freezePeriod = cryo.value2; }

            int freeze = run.Level("freeze_pulse");
            s.freezeDuration = config.Upgrade("freeze_pulse").Value(freeze);
            s.freezeSlow = config.Upgrade("freeze_pulse").Value2(freeze);

            int drone = run.Level("orbital_drone");
            s.drones = Mathf.RoundToInt(config.Upgrade("orbital_drone").Value(drone));
            s.droneInterval = config.Upgrade("orbital_drone").Value2(drone);

            int laser = run.Level("laser_beam");
            s.laserCooldown = config.Upgrade("laser_beam").Value(laser);
            s.laserDps = config.Upgrade("laser_beam").Value2(laser) * s.damage;
            var sentinel = Evolved(config, run, "sentinel");
            if (sentinel != null) { s.drones += Mathf.RoundToInt(sentinel.value); s.droneInterval *= sentinel.value2; s.laserCooldown *= sentinel.value2; }

            if (p.passive == "xpBonus") s.xpMultiplier = 1f + pv;
            if (p.passive == "goldBonus") s.goldMultiplier = 1f + pv;
            if (p.passive == "meteorSlow") s.meteorSpeedMultiplier = 1f - Mathf.Min(pv, config.caps.maxSlow);
            if (p.passive == "shield") { s.hasShield = true; s.shieldPeriod = p.period / MasteryService.PassiveMultiplier(p.id); }
            if (p.passive == "slowPulse") { s.hasSlowPulse = true; s.slowPulsePeriod = p.period; s.slowPulseDuration = p.duration; s.slowPulseAmount = Mathf.Min(pv, config.caps.maxSlow); }
            if (p.passive == "none") s.goldMultiplier += MasteryService.NoPassiveGoldBonus(p.id);
            s.xpMultiplier *= 1f + ResearchService.XpBonus;
            s.goldMultiplier *= 1f + ResearchService.GoldBonus;
            // Core crystals (picked after bosses).
            s.xpMultiplier *= 1f + run.CrystalBonus(config, "xp");
            s.goldMultiplier *= 1f + run.CrystalBonus(config, "gold");
            s.meteorSpeedMultiplier *= 1f - Mathf.Min(run.CrystalBonus(config, "slow"), config.caps.maxSlow);
            float aegis = run.CrystalBonus(config, "shield");
            if (aegis > 0) { s.shieldPeriod = s.hasShield ? Mathf.Min(s.shieldPeriod, aegis) * 0.75f : aegis; s.hasShield = true; }
            return s;
        }

        static EvolutionConfig Evolved(GameConfig config, RunState run, string id) => run.Level(id) > 0 ? config.Evolution(id) : null;
    }
}
