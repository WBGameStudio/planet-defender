using System.Collections.Generic;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS)
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
#endif

namespace PlanetDefender
{
    // Firebase Analytics + Crashlytics on Android and iOS. The same event names the web build sends to Playgama go here,
    // so both builds compare directly. Needs google-services.json (Android) / GoogleService-Info.plist (iOS) in Assets;
    // without them Firebase stays off and events are dropped (the game is unaffected).
    // Consent: Analytics collects nothing until Google's consent form has an answer. The app ships with collection off
    // (Android manifest flag in PDShare.androidlib, iOS Info.plist key from MobileBuildSetup); ApplyConsent turns it on
    // only when the player allowed it, sets Google's consent-mode types to match, and runs again when they change their
    // mind in Settings. Events from before the answer wait in a short queue and are dropped if the answer is no.
    // Crashlytics (crash reports without player identifiers) runs from launch.
    public static class FirebaseService
    {
        public static bool Ready { get; private set; }
        static readonly List<(string name, Dictionary<string, object> data)> early = new List<(string, Dictionary<string, object>)>();

#if (UNITY_ANDROID || UNITY_IOS)
        static bool starting, consentKnown, analyticsAllowed;

        public static void Start()
        {
            if (starting || Ready) return;
            starting = true;
            MobileAdsService.ConsentUpdated += ApplyConsent;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                starting = false;
                if (task.Result != DependencyStatus.Available) { Debug.LogWarning("Firebase unavailable: " + task.Result); return; }
                try
                {
                    _ = FirebaseApp.DefaultInstance;
                    Firebase.Crashlytics.Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    Ready = true;
                    if (MobileAdsService.Consent.known) ApplyConsent();
                }
                catch (System.Exception e) { Debug.LogWarning("Firebase config missing: " + e.Message); }
            });
        }

        static void ApplyConsent()
        {
            if (!Ready) return;   // Start applies it once Firebase is up
            var c = MobileAdsService.Consent;
            bool wasAllowed = analyticsAllowed;
            consentKnown = c.known;
            analyticsAllowed = c.known && c.analytics;
            ConsentStatus Of(bool granted) => granted ? ConsentStatus.Granted : ConsentStatus.Denied;
            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, Of(analyticsAllowed) },
                { ConsentType.AdStorage, Of(c.known && c.adStorage) },
                { ConsentType.AdUserData, Of(c.known && c.adUserData) },
                { ConsentType.AdPersonalization, Of(c.known && c.adPersonalization) },
            });
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(analyticsAllowed);
            if (wasAllowed && !analyticsAllowed) FirebaseAnalytics.ResetAnalyticsData();   // withdrawn: forget this install's analytics id
            var queued = analyticsAllowed ? early.ToArray() : null;
            early.Clear();
            if (queued != null) foreach (var e in queued) Log(e.name, e.data);
        }

        public static void Log(string name, Dictionary<string, object> data)
        {
            if (!Ready || !consentKnown) { if (early.Count < 50) early.Add((name, data)); return; }
            if (!analyticsAllowed) return;
            var parameters = new List<Parameter>();
            if (data != null)
                foreach (var pair in data)
                {
                    string key = Clean(pair.Key, 40);
                    switch (pair.Value)
                    {
                        case int i: parameters.Add(new Parameter(key, i)); break;
                        case long l: parameters.Add(new Parameter(key, l)); break;
                        case float f: parameters.Add(new Parameter(key, f)); break;
                        case double d: parameters.Add(new Parameter(key, d)); break;
                        case bool b: parameters.Add(new Parameter(key, b ? 1 : 0)); break;
                        case null: break;
                        default: parameters.Add(new Parameter(key, Clean(pair.Value.ToString(), 100))); break;
                    }
                }
            FirebaseAnalytics.LogEvent(EventName(name), parameters.ToArray());
        }

        // Firebase drops events that use its reserved names (session_start, app_open, ...); the game's own events keep their
        // Playgama names everywhere else and get a "game_" prefix here.
        static readonly HashSet<string> Reserved = new HashSet<string>
        {
            "ad_activeview", "ad_click", "ad_exposure", "ad_impression", "ad_query", "ad_reward", "adunit_exposure",
            "app_background", "app_clear_data", "app_exception", "app_remove", "app_store_refund", "app_store_subscription_cancel",
            "app_store_subscription_convert", "app_store_subscription_renew", "app_update", "app_upgrade", "dynamic_link_app_open",
            "dynamic_link_app_update", "dynamic_link_first_open", "error", "first_open", "first_visit", "in_app_purchase",
            "notification_dismiss", "notification_foreground", "notification_open", "notification_receive", "os_update",
            "session_start", "session_start_with_rollout", "user_engagement",
        };

        static string EventName(string name)
        {
            string clean = Clean(name, 40);
            return Reserved.Contains(clean) ? Clean("game_" + clean, 40) : clean;
        }

        // Firebase names: letters, digits and underscores, starting with a letter.
        static string Clean(string s, int max)
        {
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            if (sb.Length > max) sb.Length = max;
            return sb.ToString();
        }
#else
        public static void Start() { }
        public static void Log(string name, Dictionary<string, object> data) { if (early.Count < 0) Ready = false; }
#endif
    }
}
