using UnityEngine;

namespace PlanetDefender
{
    // Two graphics tiers. Weak phones start on Low (little RAM); any device drops to Low for the rest of the session
    // when play runs under SlowFps for two measuring windows in a row. Low turns bloom off, drops the backdrop's
    // dust layers (the most expensive full-screen work) and, when memory is the reason, halves texture resolution.
    // Render scale stays at 1: the UI is drawn by the same camera, and a lower scale blurs every label.
    public sealed class QualityTier : MonoBehaviour
    {
        const int LowMemoryMb = 3000;
        const float Window = 5f, SlowFps = 45f;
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
