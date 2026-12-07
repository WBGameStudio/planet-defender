using System.Collections.Generic;
using UnityEngine;

namespace PlanetDefender
{
    // Roadmap phases 3 and 4 on the game loop: progression services, menu popups (comeback, offline gold, daily reward),
    // run-end bookkeeping, mobile platform services and leaving/returning to the app.
    public sealed partial class GameManager
    {
        // What the last run added beyond the settlement, shown on the results screen.
        public struct RunExtras { public int dailyGold, challengeGold, masteryLevels, achievements, achievementGold; public bool challengeBest; }
        public RunExtras LastExtras { get; private set; }

        int pendingComeback;
        bool offlineShownThisVisit;
        readonly List<AchievementConfig> runAchievements = new List<AchievementConfig>();

        void InitMeta()
        {
            ResearchService.Init(Config);
            MasteryService.Init(Config);
            SkinService.Init(Config);
            AchievementService.Init(Config);
            DailyMissionService.Init(Config);
            ChallengeService.Init(Config);
            OfflineService.Init(Config);
            Arena.Planet.ApplySkin(SkinService.Current);
            pendingComeback = OfflineService.TakeComeback();
            if (SaveService.Data.offlineFromUtc <= 0) OfflineService.MarkAway();
            AchievementService.Unlocked += OnAchievement;
            CloudSaveService.Replaced += _ => { Arena.Planet.ApplySkin(SkinService.Current); if (State == GameState.Menu) EnterMenu(); };
            StoreService.Changed += () => { if (UI != null && UI.Settings.Visible) UI.Settings.RefreshRows(); };
            SocialService.SignInChanged += () => { if (UI != null && UI.Settings.Visible) UI.Settings.RefreshRows(); };
            // The privacy-choices row in Settings exists only where the consent form applies; build it once that is known.
            MobileAdsService.ConsentResolved += () => { if (MobileAdsService.PrivacyOptionsRequired && UI != null && State != GameState.Running) UI.Rebuild(); };
            ApplyOrientation();
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            FirebaseService.Start();
            MobileAdsService.Start(Config.mobile);
            if (Application.platform != RuntimePlatform.IPhonePlayer || Config.mobile.iosPurchases) StoreService.Start(Config.mobile);
            SocialService.Start(Config.mobile);
#endif
#if UNITY_IOS && !UNITY_EDITOR
            CloudSaveService.Sync();
#endif
            NotificationService.OnResume();
            SaveService.Save();
        }

        void TickMeta()
        {
            if (Application.isFocused && !PlaygamaBridgeAdapter.ExternalPause) SaveService.Data.playSeconds += Time.unscaledDeltaTime;
            MobileAdsService.Tick();
            CloudSaveService.Tick();
        }

        // Phones play in portrait; tablets (7" and up) may turn.
        static void ApplyOrientation()
        {
            if (!Application.isMobilePlatform) return;
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
            float inches = Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height) / dpi;
            bool tablet = inches >= 7f;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = tablet;
            Screen.autorotateToLandscapeLeft = tablet;
            Screen.autorotateToLandscapeRight = tablet;
            Screen.orientation = tablet ? ScreenOrientation.AutoRotation : ScreenOrientation.Portrait;
            if (!tablet) QualityTier.CapResolution(QualityTier.ShortSide);
        }

        // ------------------------------------------------------------------ menu popups

        // One at a time, most valuable first: comeback gift, offline gold, then the daily reward.
        void ShowMenuPopups()
        {
            if (State != GameState.Menu || UI.Reward.Visible || UI.Daily.Visible) return;
            if (pendingComeback > 0)
            {
                int gold = pendingComeback;
                pendingComeback = 0;
                UI.Reward.Open(Loc.T("comeback_title"), gold, Loc.T("comeback_body"), false, doubled => { UI.Menu.Refresh(); UI.Menu.CelebrateBank(gold); ShowMenuPopups(); });
                SaveService.Save();
                return;
            }
            if (!offlineShownThisVisit && OfflineService.Pending > 0)
            {
                offlineShownThisVisit = true;
                int gold = OfflineService.Pending;
                UI.Reward.Open(Loc.T("offline_title"), gold, Loc.F("offline_body", UIKit.Num(OfflineService.Cap)), RewardedAvailable, doubled =>
                {
                    int got = OfflineService.Claim(doubled);
                    UI.Menu.Refresh();
                    UI.Menu.CelebrateBank(got);
                    ShowMenuPopups();
                });
                return;
            }
            if (DailyService.Pending) UI.Daily.Show();
        }

        // RewardScreen's "watch" button: rewarded ad, then the popup closes with doubled = granted.
        public void WatchRewardDouble(System.Action<bool> finished) => ShowRewarded(PlaygamaBridgeAdapter.AdDoubleGold, finished);

        // ------------------------------------------------------------------ run end

        void SettleMeta(RunState run, Settlement settlement)
        {
            var d = SaveService.Data;
            var extras = new RunExtras();
            runAchievements.Clear();
            d.stats.kills += run.kills;
            d.stats.gold += run.goldEarned;
            d.stats.bestSector = Mathf.Max(d.stats.bestSector, run.sectorsPassed + 1);
            d.stats.bestLevel = Mathf.Max(d.stats.bestLevel, run.level);
            d.stats.killStreak = Mathf.Max(d.stats.killStreak, run.bestStreak);
            d.stats.evacuated += run.evacuated;
            d.runsFinished++;
            extras.masteryLevels = MasteryService.AddRun(run.planet.id, run.score);
            extras.dailyGold = DailyMissionService.AddRun(run);
            if (run.IsChallenge)
            {
                extras.challengeGold = ChallengeService.Finish(run, out bool best);
                extras.challengeBest = best;
                if (best) SocialService.ReportDaily(run.score);
            }
            if (settlement.newBest) SocialService.ReportBest(settlement.best);
            AchievementService.Check();
            extras.achievements = runAchievements.Count;
            foreach (var a in runAchievements) extras.achievementGold += a.reward;
            LastExtras = extras;
            SaveService.Save();
            NotificationService.AskPermissionOnce();
            MaybeAskReview(settlement.newBest || run.bossKills > 0);
        }

        void OnAchievement(AchievementConfig a)
        {
            runAchievements.Add(a);
            if (UI == null) return;
            string body = $"{AchievementTitle(a)}  +{UIKit.Num(a.reward)}";
            if (State == GameState.Running && UI.Hud.Visible) UI.Hud.Announce(Loc.T("achievement_unlocked"), body, Palette.Gold, fromBottom: true);
            else if (State != GameState.GameOver) UI.Toast.Show(Loc.T("achievement_unlocked"), body);
        }

        public static string AchievementTitle(AchievementConfig a)
        {
            string target = a.stat == "survive" ? UIKit.Clock(a.target) : a.stat == "evac" ? UIKit.People(a.target) : UIKit.Num(a.target);
            return Loc.F("ach_" + a.stat, target);
        }

        // The store's rating prompt after a new best, once enough runs are in and not more often than reviewEveryDays.
        // After a high point (a new best or a boss down), with the system's own rating sheet, rarely.
        void MaybeAskReview(bool highPoint)
        {
            var d = SaveService.Data;
            var m = Config.mobile;
            if (!highPoint || d.runsFinished < m.reviewAfterRuns || !NativeBridge.ShareSupported) return;
            if (d.reviewAskedDay >= 0 && DailyService.Today - d.reviewAskedDay < m.reviewEveryDays) return;
            d.reviewAskedDay = DailyService.Today;
            SaveService.Save();
            NativeBridge.RequestReview();
        }

        // ------------------------------------------------------------------ app lifecycle

        void OnLeaveApp()
        {
            if (!SaveService.Loaded) return;
            OfflineService.MarkAway();
            SaveService.Save();
            CloudSaveService.Upload(true);
            NotificationService.OnLeave();
        }

        void OnReturnToApp()
        {
            if (!SaveService.Loaded) return;
            NotificationService.OnResume();
            offlineShownThisVisit = false;
            if (State == GameState.Menu) ShowMenuPopups();
        }

        // ------------------------------------------------------------------ actions from the new screens

        public void PlayChallenge()
        {
            if (busy || !ChallengeService.Available) return;
            if (HasResumableRun)
            {
                var old = RunState.FromSnapshot(SaveService.Data.runSnapshot, Config);
                EconomyService.Settle(old.runId, old.sessionGold, old.score);
            }
            StartRun(RunState.Fresh(Config.Planet(SaveService.Data.selectedPlanet), ChallengeService.Today), false);
        }

        public void OpenLab() => UI.Lab.Show();
        public void OpenAchievements() => UI.Achievements.Show();

        public bool BuyResearch(string id)
        {
            if (!ResearchService.Buy(id)) { AudioService.Instance?.Play(Sfx.Denied); return false; }
            AudioService.Instance?.Play(Sfx.Purchase);
            HapticsService.Play(Haptic.Medium);
            Juice.BloomPulse(0.6f, 0.4f);
            Arena.Planet.ApplyResearch(true);   // the new module appears on the satellite behind the lab card
            return true;
        }

        public void SelectSkin(string id)
        {
            SkinService.Select(id);
            AudioService.Instance?.Play(Sfx.Purchase, 0.6f);
            Arena.Planet.Pulse(0.1f);
        }

        public void ShareResult()
        {
            var run = LastRun;
            if (run == null) return;
            string url = Application.platform == RuntimePlatform.IPhonePlayer ? Config.mobile.storeUrlIos : Config.mobile.storeUrlAndroid;
            NativeBridge.ShareScreen(Loc.F("share_text", UIKit.Num(run.score)) + (string.IsNullOrEmpty(url) ? "" : "\n" + url));
            PlaygamaBridgeAdapter.Analytics("share", new Dictionary<string, object> { { "score", run.score } });
        }
    }
}
