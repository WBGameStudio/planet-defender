using System;
using UnityEngine;

namespace PlanetDefender
{
    // Long-term progression and platform settings (roadmap phases 3 and 4). All tunable in game_config.json.

    // Research lab: permanent upgrades bought with Bank Gold. values[level-1] is the total effect at that level.
    [Serializable] public sealed class ResearchConfig
    {
        public string id;
        public int basePrice = 150;
        public float priceGrowth = 1.8f;
        public float[] values = new float[0];
        public int MaxLevel => values.Length;
        public int Price(int currentLevel) => Mathf.RoundToInt(basePrice * Mathf.Pow(priceGrowth, currentLevel) / 5f) * 5;
        public float Value(int level) => level <= 0 || values.Length == 0 ? 0 : values[Mathf.Min(level, values.Length) - 1];
    }

    // Planet mastery: every run on a planet adds score/xpPerScore mastery XP; each level strengthens its passive.
    [Serializable] public sealed class MasteryConfig
    {
        public int[] thresholds = { 0, 300, 900, 2000, 4000 };   // XP needed for level 1..5
        public float scorePerXp = 100f;
        public float passivePerLevel = 0.12f;                    // +12% passive strength per level above 1
        public float goldPerLevelNoPassive = 0.03f;              // planets without a passive: +3% gold per level above 1
    }

    // Satellite colour schemes, unlocked by achievement count.
    [Serializable] public sealed class SkinConfig
    {
        public string id;
        public string core, bolt, panel;   // hex colours
        public int achievements;           // unlocked achievements needed
        public Color Core => Hex(core, Palette.Plasma);
        public Color Bolt => Hex(bolt, Palette.PlasmaSoft);
        public Color Panel => Hex(panel, Color.white);
        static Color Hex(string s, Color fallback) => ColorUtility.TryParseHtmlString(s, out var c) ? c : fallback;
    }

    // stat names: kills, score, survive, sectors, level, gold, big, planets, missions, streak, research, mastery,
    // challenges, revive, daily, killstreak
    [Serializable] public sealed class AchievementConfig
    {
        public string id, stat;
        public int target, reward;
        public string android, ios;   // platform ids from Play Console / App Store Connect; empty = local only
    }

    [Serializable] public sealed class DailyMissionConfig
    {
        public string id, stat;   // kills, gold (summed over the day), survive, score, level, sectors (best run)
        public int target, reward;
    }

    [Serializable] public sealed class DailyMissionsConfig
    {
        public int count = 3, allDoneBonus = 150;
        public DailyMissionConfig[] pool = new DailyMissionConfig[0];
    }

    // Daily challenge: everyone gets the same seed and one rule change.
    [Serializable] public sealed class ChallengeConfig
    {
        public string id;
        public float spawnInterval = 1f, meteorSpeed = 1f, goldInterval = 1f, fireInterval = 1f, scoreMultiplier = 1f, bigWeight = 0f;
        public int lives;            // 0 = the planet's own
    }

    [Serializable] public sealed class ChallengesConfig
    {
        public int finishSeconds = 60, reward = 100;
        public ChallengeConfig[] rules = new ChallengeConfig[0];
    }

    [Serializable] public sealed class OfflineConfig
    {
        public float goldPerMinute = 1f, perSalvageLevel = 0.25f, maxMinutes = 240f;
        public int minClaim = 10, comebackDays = 3, comebackGold = 300;
    }

    // Mobile platform ids. The defaults are Google's public AdMob test units; replace them before release.
    [Serializable] public sealed class MobileConfig
    {
        public string removeAdsProduct = "games.whitebeard.planetdefender.removeads";
        // Off: iOS ships without the Remove Ads purchase (no store connection, no Settings rows). Android is unaffected.
        public bool iosPurchases = true;
        public string androidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public string androidRewarded = "ca-app-pub-3940256099942544/5224354917";
        public string iosInterstitial = "ca-app-pub-3940256099942544/4411468910";
        public string iosRewarded = "ca-app-pub-3940256099942544/1712485313";
        public string androidLeaderboard = "", iosLeaderboard = "planet_defender_best_score";
        public string androidDailyLeaderboard = "", iosDailyLeaderboard = "planet_defender_daily";
        public string storeUrlAndroid = "https://play.google.com/store/apps/details?id=games.whitebeard.planetdefender";
        public string storeUrlIos = "";
        public string privacyUrl = "";       // public privacy policy page; Settings links to it when set (store requirement)
        public int reviewAfterRuns = 5, reviewEveryDays = 60;
    }
}
