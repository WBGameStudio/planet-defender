using UnityEngine;

namespace PlanetDefender
{
    // Two graphics tiers. Weak phones start on Low (little RAM); any device drops to Low for the rest of the session
    // when play runs under SlowFps for two measuring windows in a row. Low turns bloom off, drops the backdrop's
    // dust layers (the most expensive full-screen work) and, when memory is the reason, halves texture resolution.
    // Phones also render below their native resolution (CapResolution): every pixel here runs the nebula, planet and
    // bloom shaders, and a 1440p panel costs almost twice a 1080-pixel-wide frame for no visible gain; the low tier drops to 720.
    public sealed class QualityTier : MonoBehaviour
    {
        const int LowMemoryMb = 3000;
        const float Window = 3f, SlowFps = 52f;
        public const int PhoneShortSide = 1080, LowShortSide = 720;   // 1080: text stays crisp; only 1440p-class panels scale
        static int nativeWidth, nativeHeight;
        static bool capped;

        // Phones only (portrait-locked): renders at shortSide pixels across, scaled up by the display.
        public static void CapResolution(int shortSide)
        {
            if (!Application.isMobilePlatform) return;
            if (nativeWidth == 0) { nativeWidth = Screen.width; nativeHeight = Screen.height; }
            int native = Mathf.Min(nativeWidth, nativeHeight);
            if (native <= shortSide) return;
            float k = shortSide / (float)native;
            Screen.SetResolution(Mathf.RoundToInt(nativeWidth * k), Mathf.RoundToInt(nativeHeight * k), true);
            capped = true;
        }
        static readonly int LowDetail = Shader.PropertyToID("_PD_LowDetail");

        public static bool Low { get; private set; }

        GameManager game;
        CameraJuice juice;
        float windowTime;
        int windowFrames, slowWindows;

        public void Init(GameManager game, CameraJuice juice)
        {
            this.game = game; this.juice = juice;
            Low = false;
            Shader.SetGlobalFloat(LowDetail, 0f);
            // 60 fps everywhere: no vsync divider (ignored on phones anyway), the frame cap does the pacing.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            bool mobile = Application.isMobilePlatform || PlaygamaBridgeAdapter.IsMobile;
            int memory = SystemInfo.systemMemorySize;
            if (mobile && memory > 0 && memory < LowMemoryMb)
            {
                QualitySettings.globalTextureMipmapLimit = 1;   // only safe before textures are in use
                SetLow("memory " + memory + " MB");
            }
        }

        void Update()
        {
            if (Low || game == null || game.State != GameState.Running || TimeController.Frozen) { windowTime = 0; windowFrames = 0; return; }
            windowTime += Time.unscaledDeltaTime;
            windowFrames++;
            if (windowTime < Window) return;
            float fps = windowFrames / windowTime;
            windowTime = 0; windowFrames = 0;
            slowWindows = fps < SlowFps ? slowWindows + 1 : 0;
            if (slowWindows >= 2) SetLow($"{fps:0} fps");
        }

        public void SetLow(string reason)
        {
            if (Low) return;
            Low = true;
            juice?.SetBloom(false);
            if (capped) CapResolution(LowShortSide);
            Shader.SetGlobalFloat(LowDetail, 1f);
            Debug.Log("PD_QUALITY_LOW " + reason);
            PlaygamaBridgeAdapter.Analytics("quality_low", new System.Collections.Generic.Dictionary<string, object> { { "reason", reason } });
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(LowDetail, 0f);
            Low = false;
        }
    }
}
