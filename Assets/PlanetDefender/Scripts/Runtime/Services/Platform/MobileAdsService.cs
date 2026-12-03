using System;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS)
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace PlanetDefender
{
    // AdMob on Android and iOS: the mobile half of PlaygamaBridgeAdapter's ad calls (same placements, same pacing).
    // Order at boot: iOS tracking prompt (ATT) → Google consent form where required (UMP, EEA/UK) → SDK start →
    // preload one interstitial and one rewarded. Everything fails soft: no ad simply means the game carries on.
    public static class MobileAdsService
    {
        public static bool Initialized { get; private set; }
        public static bool PrivacyOptionsRequired { get; private set; }
        public static event Action<bool> AdOpenChanged;
        public static event Action ConsentResolved;

#if (UNITY_ANDROID || UNITY_IOS)
        static MobileConfig config;
        static InterstitialAd interstitial;
        static RewardedAd rewarded;
        static bool starting;
        static float retryInterstitialAt, retryRewardedAt;

        static string InterstitialId => Application.platform == RuntimePlatform.IPhonePlayer ? config.iosInterstitial : config.androidInterstitial;
        static string RewardedId => Application.platform == RuntimePlatform.IPhonePlayer ? config.iosRewarded : config.androidRewarded;

        public static void Start(MobileConfig mobile)
        {
            if (starting || Initialized) return;
            starting = true;
            config = mobile;
            NativeBridge.RequestTrackingAuthorization(() => RequestConsent());
        }

        static void RequestConsent()
        {
            var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(request, updateError =>
            {
                if (updateError != null) Debug.LogWarning("UMP update: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null) Debug.LogWarning("UMP form: " + formError.Message);
                    PrivacyOptionsRequired = ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
                    ConsentResolved?.Invoke();
                    if (ConsentInformation.CanRequestAds()) StartSdk();
                    else starting = false;
                });
            });
        }

        static void StartSdk()
        {
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ =>
            {
                Initialized = true;
                starting = false;
                LoadInterstitial();
                LoadRewarded();
            });
        }

        // Settings → privacy choices (shown only where the consent form applies).
        public static void ShowPrivacyOptions()
        {
            ConsentForm.ShowPrivacyOptionsForm(error => { if (error != null) Debug.LogWarning("UMP options: " + error.Message); });
        }

        static void LoadInterstitial()
        {
            if (!Initialized || SaveService.Data.adsRemoved) return;
            interstitial?.Destroy();
            interstitial = null;
            InterstitialAd.Load(InterstitialId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { retryInterstitialAt = Time.realtimeSinceStartup + 30f; return; }
                interstitial = ad;
            });
        }

        static void LoadRewarded()
        {
            if (!Initialized) return;
            rewarded?.Destroy();
            rewarded = null;
            RewardedAd.Load(RewardedId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { retryRewardedAt = Time.realtimeSinceStartup + 30f; return; }
                rewarded = ad;
            });
        }

        // Retries failed loads now and then (called from the game loop).
        public static void Tick()
        {
            if (!Initialized) return;
            float now = Time.realtimeSinceStartup;
            if (interstitial == null && retryInterstitialAt > 0 && now >= retryInterstitialAt) { retryInterstitialAt = -1; LoadInterstitial(); }
            if (rewarded == null && retryRewardedAt > 0 && now >= retryRewardedAt) { retryRewardedAt = -1; LoadRewarded(); }
        }

        public static bool InterstitialReady => interstitial != null && interstitial.CanShowAd() && !SaveService.Data.adsRemoved;
        public static bool RewardedReady => rewarded != null && rewarded.CanShowAd();
        public static bool RewardedSupported => Initialized;

        public static void ShowInterstitial(Action<bool> done)
        {
            if (!InterstitialReady) { done?.Invoke(false); return; }
            var ad = interstitial;
            interstitial = null;
            bool finished = false;
            void Finish(bool opened) { if (finished) return; finished = true; AdOpenChanged?.Invoke(false); ad.Destroy(); LoadInterstitial(); done?.Invoke(opened); }
            ad.OnAdFullScreenContentOpened += () => AdOpenChanged?.Invoke(true);
            ad.OnAdFullScreenContentClosed += () => Finish(true);
            ad.OnAdFullScreenContentFailed += _ => Finish(false);
            ad.Show();
        }

        // rewarded fires at most once, only when AdMob grants the reward; done fires once afterwards.
        public static void ShowRewarded(Action granted, Action done)
        {
            if (!RewardedReady) { if (rewarded == null) LoadRewarded(); done?.Invoke(); return; }
            var ad = rewarded;
            rewarded = null;
            bool finished = false, paid = false;
            void Finish() { if (finished) return; finished = true; AdOpenChanged?.Invoke(false); ad.Destroy(); LoadRewarded(); done?.Invoke(); }
            ad.OnAdFullScreenContentOpened += () => AdOpenChanged?.Invoke(true);
            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += _ => Finish();
            ad.Show(_ => { if (paid) return; paid = true; granted?.Invoke(); });
        }

        // Remove-ads purchase: drop the loaded interstitial; rewarded ads stay (they are the player's choice).
        public static void OnAdsRemoved() { interstitial?.Destroy(); interstitial = null; }
#else
        public static void Start(MobileConfig mobile) { }
        public static void ShowPrivacyOptions() { }
        public static void Tick() { }
        public static bool InterstitialReady => false;
        public static bool RewardedReady => false;
        public static bool RewardedSupported => false;
        public static void ShowInterstitial(Action<bool> done) => done?.Invoke(false);
        public static void ShowRewarded(Action granted, Action done) => done?.Invoke();
        public static void OnAdsRemoved() { }
        static void Unused() { AdOpenChanged?.Invoke(false); ConsentResolved?.Invoke(); PrivacyOptionsRequired = false; Initialized = false; }
#endif
    }
}
