using System;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS)
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace PlanetDefender
{
    // What the player allowed in Google's consent form, for the other SDKs (Firebase Analytics). Outside the regions where
    // the form applies everything is allowed; inside, it follows the TCF v2 purposes the player consented to, mapped the
    // way Google's consent mode does: ad_storage ← purpose 1, ad_user_data ← 1 + 7, ad_personalization ← 3 + 4, and
    // analytics_storage ← 1 (keeping an identifier on the device).
    public readonly struct ConsentSignals
    {
        public readonly bool known, analytics, adStorage, adUserData, adPersonalization;

        public ConsentSignals(bool known, bool analytics, bool adStorage, bool adUserData, bool adPersonalization)
        {
            this.known = known; this.analytics = analytics; this.adStorage = adStorage;
            this.adUserData = adUserData; this.adPersonalization = adPersonalization;
        }

        public static ConsentSignals All => new ConsentSignals(true, true, true, true, true);
        public static ConsentSignals None => new ConsentSignals(true, false, false, false, false);

        // purposes: the IABTCF_PurposeConsents string, one '0'/'1' per purpose starting at purpose 1.
        public static ConsentSignals FromTcf(string purposes)
        {
            bool P(int n) => purposes != null && purposes.Length >= n && purposes[n - 1] == '1';
            return new ConsentSignals(true, P(1), P(1), P(1) && P(7), P(3) && P(4));
        }
    }

    // AdMob on Android and iOS: the mobile half of PlaygamaBridgeAdapter's ad calls (same placements, same pacing).
    // Order at boot: iOS tracking prompt (ATT) → Google consent form where required (UMP, EEA/UK) → SDK start →
    // preload one interstitial and one rewarded. Everything fails soft: no ad simply means the game carries on.
    public static class MobileAdsService
    {
        public static bool Initialized { get; private set; }
        public static bool PrivacyOptionsRequired { get; private set; }
        public static event Action<bool> AdOpenChanged;
        public static event Action ConsentResolved;
        // Fires when Consent is first known and again after the player changes it in Settings → privacy choices.
        public static event Action ConsentUpdated;
        public static ConsentSignals Consent { get; private set; }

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
                    ReadConsent();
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
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("UMP options: " + error.Message);
                ReadConsent();
            });
        }

        // GDPR regions: the purposes in the TCF string the consent form saved. Elsewhere (form not required, or a US-state
        // message, which writes no TCF data): everything allowed. Required but never answered (form failed, offline):
        // nothing allowed for this session; the form comes back on the next launch.
        static void ReadConsent()
        {
            int gdprApplies = TcfInt("IABTCF_gdprApplies");
            var status = ConsentInformation.ConsentStatus;
            if (gdprApplies == 1) Consent = ConsentSignals.FromTcf(TcfString("IABTCF_PurposeConsents"));
            else if (gdprApplies == 0 || status == ConsentStatus.NotRequired || status == ConsentStatus.Obtained) Consent = ConsentSignals.All;
            else Consent = ConsentSignals.None;
            ConsentUpdated?.Invoke();
        }

        // The consent form keeps TCF data in the platform's default store: Android's default SharedPreferences, iOS's
        // standard NSUserDefaults (which PlayerPrefs reads on iOS).
        static string TcfString(string key)
        {
#if UNITY_ANDROID
            try { using (var prefs = DefaultPreferences()) return prefs.Call<string>("getString", key, ""); }
            catch (Exception e) { Debug.LogWarning("TCF read: " + e.Message); return ""; }
#else
            return PlayerPrefs.GetString(key, "");
#endif
        }

        static int TcfInt(string key)
        {
#if UNITY_ANDROID
            try { using (var prefs = DefaultPreferences()) return prefs.Call<bool>("contains", key) ? prefs.Call<int>("getInt", key, -1) : -1; }
            catch (Exception e) { Debug.LogWarning("TCF read: " + e.Message); return -1; }
#else
            return PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key, -1) : -1;
#endif
        }

#if UNITY_ANDROID
        static AndroidJavaObject DefaultPreferences()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var manager = new AndroidJavaClass("android.preference.PreferenceManager"))
                return manager.CallStatic<AndroidJavaObject>("getDefaultSharedPreferences", activity);
        }
#endif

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
        static void Unused() { AdOpenChanged?.Invoke(false); ConsentResolved?.Invoke(); ConsentUpdated?.Invoke(); Consent = default; PrivacyOptionsRequired = false; Initialized = false; }
#endif
    }
}
