using System;
using UnityEngine;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif
#if UNITY_IOS
using UnityEngine.SocialPlatforms.GameCenter;
#endif

namespace PlanetDefender
{
    // Google Play Games (Android) and Game Center (iOS): silent sign-in, best score and daily challenge leaderboards,
    // achievements. Ids come from game_config.json "mobile" / "achievements"; an empty id is skipped, so the game runs
    // before the store consoles are set up. On the web this class does nothing (Playgama keeps its own leaderboard).
    public static class SocialService
    {
        static MobileConfig config;
        public static bool SignedIn { get; private set; }
        public static event Action SignInChanged;
        public static bool Supported => Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;

        static string BestBoard => Application.platform == RuntimePlatform.IPhonePlayer ? config?.iosLeaderboard : config?.androidLeaderboard;
        static string DailyBoard => Application.platform == RuntimePlatform.IPhonePlayer ? config?.iosDailyLeaderboard : config?.androidDailyLeaderboard;

        public static void Start(MobileConfig mobile)
        {
            config = mobile;
            if (!Supported) return;
#if UNITY_ANDROID
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnPlayGames);
#elif UNITY_IOS
            GameCenterPlatform.ShowDefaultAchievementCompletionBanner(true);
            Social.localUser.Authenticate(ok => SetSignedIn(ok));
#endif
        }

#if UNITY_ANDROID
        static void OnPlayGames(SignInStatus status) => SetSignedIn(status == SignInStatus.Success);
#endif

        static void SetSignedIn(bool ok)
        {
            SignedIn = ok;
            SignInChanged?.Invoke();
            if (!ok) return;
            ReportBest(SaveService.Data.bestScore);
            AchievementService.SyncAll();
            CloudSaveService.Sync();
        }

        // Settings button: Play Games v2 signs in silently; a player who declined can try again by hand.
        public static void SignInManually()
        {
#if UNITY_ANDROID
            PlayGamesPlatform.Instance.ManuallyAuthenticate(OnPlayGames);
#elif UNITY_IOS
            Social.localUser.Authenticate(ok => SetSignedIn(ok));
#endif
        }

        public static void ReportBest(int score) => Report(BestBoard, score);
        public static void ReportDaily(int score) => Report(DailyBoard, score);

        static void Report(string board, int score)
        {
            if (!SignedIn || string.IsNullOrEmpty(board) || score <= 0) return;
            Social.ReportScore(score, board, ok => { if (!ok) Debug.LogWarning("Score report failed: " + board); });
        }

        public static void Unlock(AchievementConfig a)
        {
            if (!SignedIn || a == null) return;
            string id = Application.platform == RuntimePlatform.IPhonePlayer ? a.ios : a.android;
            if (string.IsNullOrEmpty(id)) return;
            Social.ReportProgress(id, 100.0, ok => { if (!ok) Debug.LogWarning("Achievement report failed: " + id); });
        }

        // The platform's own leaderboard UI (daily, weekly and all-time tabs live there).
        public static bool CanShowLeaderboard => SignedIn && !string.IsNullOrEmpty(BestBoard);

        public static void ShowLeaderboard(bool daily = false)
        {
            if (!SignedIn) { SignInManually(); return; }
            string board = daily ? DailyBoard : BestBoard;
#if UNITY_ANDROID
            if (!string.IsNullOrEmpty(board)) PlayGamesPlatform.Instance.ShowLeaderboardUI(board);
            else PlayGamesPlatform.Instance.ShowLeaderboardUI();
#elif UNITY_IOS
            if (!string.IsNullOrEmpty(board)) GameCenterPlatform.ShowLeaderboardUI(board, UnityEngine.SocialPlatforms.TimeScope.Week);
            else Social.ShowLeaderboardUI();
#endif
        }

        public static void ShowAchievements()
        {
            if (!SignedIn) { SignInManually(); return; }
            Social.ShowAchievementsUI();
        }
    }
}
