using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL
using Playgama;
#endif

namespace PlanetDefender
{
    [Serializable] public sealed class SaveSettings { public bool musicMuted; public bool sfxMuted; public string language = ""; public bool hapticsOff; }
    [Serializable] public sealed class UpgradeLevel { public string id; public int level; }
    [Serializable] public sealed class MissionState { public string id; public int progress; }

    // GDD §15 RunSnapshot. Written only at level-up/ad/pause breaks, never per meteor or per gold.
    [Serializable] public sealed class RunSnapshot
    {
        public string runId, planet;
        public int hp, level, xp, score, sessionGold, goldEarned, goldSpent, kills;
        public List<UpgradeLevel> upgrades = new List<UpgradeLevel>();
        public bool reviveUsed, runSettled;
        public float elapsedSeconds;
        public int sectorsPassed;
        public string challengeId = "";
        public int bossKills, bossesSeen;
        public double evacuated;
        public List<string> crystals = new List<string>();
        public int rerolls;
        public bool rescued;
    }

    // GDD §14 pd_save_v1. JsonUtility cannot hold a null object, so hasSnapshot marks a live runSnapshot.
    [Serializable] public sealed class PlayerSave
    {
        public int version = 1;
        public int bankGold;
        public List<string> unlockedPlanets = new List<string> { "earth" };
        public List<string> savedPlanets = new List<string>();   // planets whose evacuation target was reached in a run
        public string selectedPlanet = "earth";
        public int bestScore;
        public bool bestScorePending;       // a new best that the leaderboard has not accepted yet
        public string lastSettledRunId = "";
        public SaveSettings settings = new SaveSettings();
        public bool tutorialDone;
        public bool hasSnapshot;
        public RunSnapshot runSnapshot = new RunSnapshot();
        // Goals: three active missions, the next tier of each type, and the daily reward streak.
        public int bestSeconds;
        public List<MissionState> missions = new List<MissionState>();
        public List<UpgradeLevel> missionTiers = new List<UpgradeLevel>();
        public int missionCursor, missionsDone;
        public int dailyDay, dailyStreak;

        // Phase 3: long-term progression.
        public List<UpgradeLevel> research = new List<UpgradeLevel>();
        public List<UpgradeLevel> mastery = new List<UpgradeLevel>();       // planet id -> mastery XP
        public string skin = "classic";
        public List<string> achievements = new List<string>();
        public LifetimeStats stats = new LifetimeStats();
        public int dailyMissionDay = -1;
        public List<MissionState> dailyMissions = new List<MissionState>();
        public List<string> dailyMissionsPaid = new List<string>();
        public bool dailyBonusPaid;
        public int challengeDay = -1, challengeBest, challengePaidDay = -1;
        public long lastSeenUtc, offlineFromUtc;
        public int lastPlayDay = -1;
        // Phase 4: platform state.
        public bool adsRemoved;
        public int revision;                // bumped on every write; cloud merges keep the newer play time
        public float playSeconds;
        public bool notificationsAsked;
        public int reviewAskedDay = -1, runsFinished;
    }

    [Serializable] public sealed class LifetimeStats
    {
        public int kills, gold, bigKills, bestSector, bestLevel, revives, challenges, killStreak;
        public int bossKills, evolutions;
        public double evacuated;
    }

    // Bridge Storage on the web (the only save channel there, GDD §14). Android/iOS: a JSON file in persistentDataPath with
    // the previous good copy kept as .bak (a write cut short by a crash or a full disk never loses progress), plus the
    // cloud copy (CloudSaveService). Other builds (editor, desktop): PlayerPrefs.
    public static class SaveService
    {
        public const string Key = "pd_save_v1";
        public static PlayerSave Data { get; private set; } = new PlayerSave();
        public static bool Loaded { get; private set; }
        public static bool LastWriteFailed { get; private set; }
        static bool writing, dirtyWhileWriting;
        static float retryAt = -1;

        public static IEnumerator Load()
        {
            string json = null;
            bool done = false;
#if UNITY_WEBGL
            Bridge.storage.Get(Key, (success, value) => { if (success) json = value; done = true; });
            float giveUp = Time.realtimeSinceStartup + 8f;  // Bridge resolves or rejects; this guards a broken host page
            while (!done && Time.realtimeSinceStartup < giveUp) yield return null;
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            json = ReadFile(FilePath);
            if (!Valid(json)) json = ReadFile(FilePath + ".bak");
            if (string.IsNullOrEmpty(json)) json = PlayerPrefs.GetString(Key, null);   // saves from before the file store
            done = true;
#else
            json = PlayerPrefs.GetString(Key, null);
            done = true;
#endif
            Data = Parse(json);
            Loaded = true;
            yield break;
        }

        public static PlayerSave Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return new PlayerSave();
            try
            {
                var data = JsonUtility.FromJson<PlayerSave>(json) ?? new PlayerSave();
                if (data.unlockedPlanets == null || data.unlockedPlanets.Count == 0) data.unlockedPlanets = new List<string> { "earth" };
                if (!data.unlockedPlanets.Contains("earth")) data.unlockedPlanets.Insert(0, "earth");
                if (string.IsNullOrEmpty(data.selectedPlanet) || !data.unlockedPlanets.Contains(data.selectedPlanet)) data.selectedPlanet = "earth";
                data.settings ??= new SaveSettings();
                data.runSnapshot ??= new RunSnapshot();
                data.missions ??= new List<MissionState>();
                data.missionTiers ??= new List<UpgradeLevel>();
                data.research ??= new List<UpgradeLevel>();
                data.mastery ??= new List<UpgradeLevel>();
                data.achievements ??= new List<string>();
                data.stats ??= new LifetimeStats();
                data.dailyMissions ??= new List<MissionState>();
                data.dailyMissionsPaid ??= new List<string>();
                if (string.IsNullOrEmpty(data.skin)) data.skin = "classic";
                data.bankGold = Mathf.Max(0, data.bankGold);
                return data;
            }
            catch (ArgumentException) { return new PlayerSave(); } // corrupt save: start fresh rather than crash the menu
        }

        // Whole document in one write, so settlement (bank gold + lastSettledRunId) is atomic (GDD §14).
        public static void Save()
        {
            if (writing) { dirtyWhileWriting = true; return; }
            Data.revision++;
            string json = JsonUtility.ToJson(Data);
#if UNITY_WEBGL
            writing = true;
            Bridge.storage.Set(Key, json, success =>
            {
                writing = false;
                LastWriteFailed = !success;
                if (!success) retryAt = Time.realtimeSinceStartup + 3f;
                if (dirtyWhileWriting) { dirtyWhileWriting = false; Save(); }
            });
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            try
            {
                string tmp = FilePath + ".tmp";
                System.IO.File.WriteAllText(tmp, json);
                if (System.IO.File.Exists(FilePath)) System.IO.File.Copy(FilePath, FilePath + ".bak", true);
                System.IO.File.Copy(tmp, FilePath, true);
                System.IO.File.Delete(tmp);
                LastWriteFailed = false;
            }
            catch (Exception e) { LastWriteFailed = true; retryAt = Time.realtimeSinceStartup + 3f; Debug.LogWarning("Save failed: " + e.Message); }
            CloudSaveService.Upload();
#else
            PlayerPrefs.SetString(Key, json);
            PlayerPrefs.Save();
#endif
        }

        static string FilePath => System.IO.Path.Combine(Application.persistentDataPath, Key + ".json");

        static bool Valid(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            try { return JsonUtility.FromJson<PlayerSave>(json) != null; }
            catch (ArgumentException) { return false; }
        }

        static string ReadFile(string path)
        {
            try { return System.IO.File.Exists(path) ? System.IO.File.ReadAllText(path) : null; }
            catch (Exception) { return null; }
        }

        // A newer cloud copy replaces the local one (CloudSaveService merge) and is written straight back.
        public static void Replace(PlayerSave data)
        {
            if (data == null) return;
            Data = data;
            Save();
        }

        // Retries a failed write from the game loop; never writes on its own otherwise.
        public static void Tick()
        {
            if (retryAt >= 0 && Time.realtimeSinceStartup >= retryAt) { retryAt = -1; Save(); }
        }

        public static void ResetForTests(PlayerSave data) { Data = data ?? new PlayerSave(); Loaded = true; }
    }
}
