using System.Runtime.InteropServices;
using UnityEngine;

namespace PlanetDefender
{
    public enum Haptic { Light, Medium, Heavy, Success }

    // Short vibrations on kills, planet hits and level-ups. Android uses the system vibrator (amplitude-controlled on
    // API 26+), iOS the Taptic Engine (Plugins/iOS/PDHaptics.mm), mobile browsers the Vibration API. Off in Settings.
    public static class HapticsService
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _PDHapticImpact(int style);
        [DllImport("__Internal")] static extern void _PDHapticSuccess();
#elif UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PDHapticsVibrate(int ms);
#endif

        // Rapid fire can kill several meteors per frame; light taps closer together than this blur into a buzz.
        const float LightGap = 0.08f;
        static float lastLight = -1f;

        // The editor shows the toggle so the Settings layout can be checked; it never vibrates.
        public static bool Supported =>
            Application.isEditor || Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer
            || (Application.platform == RuntimePlatform.WebGLPlayer && PlaygamaBridgeAdapter.IsMobile);

        public static bool Enabled
        {
            // Stored inverted so saves written before this setting existed read as "on".
            get => !SaveService.Data.settings.hapticsOff;
            set { SaveService.Data.settings.hapticsOff = !value; SaveService.Save(); if (value) Play(Haptic.Medium); }
        }

        public static void Play(Haptic kind)
        {
            if (!Enabled || !Supported || Application.isEditor) return;
            if (kind == Haptic.Light)
            {
                if (Time.unscaledTime - lastLight < LightGap) return;
                lastLight = Time.unscaledTime;
            }
#if UNITY_IOS && !UNITY_EDITOR
            if (kind == Haptic.Success) _PDHapticSuccess();
            else _PDHapticImpact(kind == Haptic.Light ? 0 : kind == Haptic.Medium ? 1 : 2);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Android(kind);
#elif UNITY_WEBGL && !UNITY_EDITOR
            PDHapticsVibrate(kind == Haptic.Light ? 12 : kind == Haptic.Medium ? 25 : kind == Haptic.Heavy ? 55 : 40);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;
        static int sdk = -1;

        static void Android(Haptic kind)
        {
            long ms = kind == Haptic.Light ? 14 : kind == Haptic.Medium ? 28 : kind == Haptic.Heavy ? 60 : 45;
            int amplitude = kind == Haptic.Light ? 70 : kind == Haptic.Medium ? 140 : 255;
            try
            {
                if (vibrator == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    sdk = version.GetStatic<int>("SDK_INT");
                    if (sdk >= 26) effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (vibrator == null) { Handheld.Vibrate(); return; }   // also makes Unity declare the VIBRATE permission
                if (effectClass != null)
                {
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude);
                    vibrator.Call("vibrate", effect);
                }
                else vibrator.Call("vibrate", ms);
            }
            catch (System.Exception) { vibrator = null; }
        }
#endif
    }
}
