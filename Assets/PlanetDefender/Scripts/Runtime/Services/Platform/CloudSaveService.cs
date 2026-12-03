using System;
using System.Text;
using UnityEngine;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

namespace PlanetDefender
{
    // Cloud copy of pd_save_v1: Play Games Saved Games on Android, iCloud key-value storage on iOS (Plugins/iOS/PDNative.mm).
    // Merge rule: the copy with more play time wins, so a fresh install on a new phone picks up the old progress and a
    // stale cloud copy never overwrites newer local play. Uploads are throttled; the local file is always the source.
    public static class CloudSaveService
    {
        const string SlotName = "pd_save_v1";
        const float UploadGap = 60f;
        static float lastUpload = -999f;
        static bool syncing, dirty;
        public static event Action<PlayerSave> Replaced;

        // After sign-in (Android) or at boot (iOS): pull, merge, push.
        public static void Sync()
        {
            if (syncing) return;
#if UNITY_ANDROID
            if (!PlayGamesPlatform.Instance.IsAuthenticated()) return;
            syncing = true;
            Open(meta =>
            {
                if (meta == null) { syncing = false; return; }
                PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(meta, (status, bytes) =>
                {
                    if (status == SavedGameRequestStatus.Success && bytes != null && bytes.Length > 0) Merge(Encoding.UTF8.GetString(bytes));
                    syncing = false;
                    Upload(true);
                });
            });
#elif UNITY_IOS
            syncing = true;
            string json = NativeBridge.CloudGet(SlotName);
            if (!string.IsNullOrEmpty(json)) Merge(json);
            syncing = false;
            Upload(true);
#endif
        }

        static void Merge(string json)
        {
            var remote = SaveService.Parse(json);
            var local = SaveService.Data;
            if (remote == null || remote.playSeconds <= local.playSeconds + 5f) return;
            SaveService.Replace(remote);
            Replaced?.Invoke(remote);
            PlaygamaBridgeAdapter.Analytics("cloud_restore", new System.Collections.Generic.Dictionary<string, object> { { "play_minutes", Mathf.RoundToInt(remote.playSeconds / 60f) } });
        }

        // Called after local saves; sends at most once a minute unless forced (pause, quit, sync).
        public static void Upload(bool force = false)
        {
            if (syncing) { dirty = true; return; }
            if (!force && Time.realtimeSinceStartup - lastUpload < UploadGap) { dirty = true; return; }
            lastUpload = Time.realtimeSinceStartup;
            dirty = false;
            string json = JsonUtility.ToJson(SaveService.Data);
#if UNITY_ANDROID
            if (!PlayGamesPlatform.Instance.IsAuthenticated()) return;
            Open(meta =>
            {
                if (meta == null) return;
                var update = new SavedGameMetadataUpdate.Builder()
                    .WithUpdatedDescription("Planet Defender")
                    .WithUpdatedPlayedTime(TimeSpan.FromSeconds(SaveService.Data.playSeconds))
                    .Build();
                PlayGamesPlatform.Instance.SavedGame.CommitUpdate(meta, update, Encoding.UTF8.GetBytes(json), (status, _) =>
                {
                    if (status != SavedGameRequestStatus.Success) Debug.LogWarning("Cloud save: " + status);
                });
            });
#elif UNITY_IOS
            NativeBridge.CloudSet(SlotName, json);
#endif
        }

        public static void Tick() { if (dirty && Time.realtimeSinceStartup - lastUpload >= UploadGap) Upload(); }

#if UNITY_ANDROID
        static void Open(Action<ISavedGameMetadata> done)
        {
            PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(SlotName, DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime, (status, meta) => done(status == SavedGameRequestStatus.Success ? meta : null));
        }
#endif
    }
}
