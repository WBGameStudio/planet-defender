using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace PlanetDefender
{
    // Small native calls with no package: iOS through Plugins/iOS/PDNative.mm, Android through JNI.
    // Tracking permission (iOS ATT), iCloud key-value storage, the share sheet and the store's in-app review prompt.
    public static class NativeBridge
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int _PDTrackingStatus();
        [DllImport("__Internal")] static extern void _PDRequestTracking();
        [DllImport("__Internal")] static extern string _PDCloudGet(string key);
        [DllImport("__Internal")] static extern void _PDCloudSet(string key, string value);
        [DllImport("__Internal")] static extern void _PDShare(string text, string imagePath);
        [DllImport("__Internal")] static extern void _PDRequestReview();
#endif

        sealed class Runner : MonoBehaviour { }
        static Runner runner;
        static Runner Host
        {
            get
            {
                if (runner == null) { var go = new GameObject("NativeBridge"); UnityEngine.Object.DontDestroyOnLoad(go); runner = go.AddComponent<Runner>(); }
                return runner;
            }
        }

        // iOS 14.5+: asks once (the system remembers the answer), then continues whatever the choice. Other platforms: at once.
        public static void RequestTrackingAuthorization(Action done)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (_PDTrackingStatus() != 0) { done?.Invoke(); return; }
            _PDRequestTracking();
            Host.StartCoroutine(WaitTracking(done));
#else
            done?.Invoke();
#endif
        }

#if UNITY_IOS && !UNITY_EDITOR
        static IEnumerator WaitTracking(Action done)
        {
            float until = Time.realtimeSinceStartup + 90f;
            while (_PDTrackingStatus() == 0 && Time.realtimeSinceStartup < until) yield return new WaitForSecondsRealtime(0.25f);
            done?.Invoke();
        }
#endif

        public static string CloudGet(string key)
        {
#if UNITY_IOS && !UNITY_EDITOR
            return _PDCloudGet(key);
#else
            return null;
#endif
        }

        public static void CloudSet(string key, string value)
        {
#if UNITY_IOS && !UNITY_EDITOR
            _PDCloudSet(key, value);
#endif
        }

        public static bool ShareSupported => Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;

        // Captures the current frame and opens the share sheet with it and the text.
        public static void ShareScreen(string text)
        {
            if (!ShareSupported) return;
            Host.StartCoroutine(CaptureAndShare(text));
        }

        static IEnumerator CaptureAndShare(string text)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "planet_defender_score.png");
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.Destroy(tex);
#if UNITY_IOS && !UNITY_EDITOR
            _PDShare(text, path);
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidShare(text, path);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The image goes through the FileProvider declared in Plugins/Android/PDShare.androidlib.
        static void AndroidShare(string text, string path)
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var file = new AndroidJavaObject("java.io.File", path);
                using var provider = new AndroidJavaClass("androidx.core.content.FileProvider");
                string authority = Application.identifier + ".pdshare";
                using var uri = provider.CallStatic<AndroidJavaObject>("getUriForFile", activity, authority, file);
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                intent.Call<AndroidJavaObject>("setType", "image/png");
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                intent.Call<AndroidJavaObject>("addFlags", 1);   // FLAG_GRANT_READ_URI_PERMISSION
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Planet Defender");
                activity.Call("startActivity", chooser);
            }
            catch (Exception e) { Debug.LogWarning("Share failed: " + e.Message); }
        }
#endif

        // The store's own rating prompt. The OS decides whether it actually appears (quotas apply on both stores).
        public static void RequestReview()
        {
#if UNITY_IOS && !UNITY_EDITOR
            _PDRequestReview();
#elif UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
                var manager = factory.CallStatic<AndroidJavaObject>("create", activity);
                var request = manager.Call<AndroidJavaObject>("requestReviewFlow");
                request.Call<AndroidJavaObject>("addOnCompleteListener", new TaskListener(task =>
                {
                    if (!task.Call<bool>("isSuccessful")) return;
                    var info = task.Call<AndroidJavaObject>("getResult");
                    manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info);
                }));
            }
            catch (Exception e) { Debug.LogWarning("Review prompt failed: " + e.Message); }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        sealed class TaskListener : AndroidJavaProxy
        {
            readonly Action<AndroidJavaObject> callback;
            public TaskListener(Action<AndroidJavaObject> callback) : base("com.google.android.gms.tasks.OnCompleteListener") { this.callback = callback; }
            public void onComplete(AndroidJavaObject task) => callback?.Invoke(task);
        }
#endif

        // Mobile only: the language of the phone (the web build takes Playgama's platform.language instead).
        public static string DeviceLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Russian: case SystemLanguage.Ukrainian: case SystemLanguage.Belarusian: return "ru";
                case SystemLanguage.Spanish: return "es";
                default: return "en";
            }
        }
    }
}
