using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PlanetDefender
{
    // Three graphics tiers.
    //   High:   authored look; phones render at most 1080 pixels across.
    //   Medium: 900 pixels across, cheaper bloom (quarter size, dual filter), lighter meteor surfaces.
    //   Low:    720 pixels across, no bloom, lighter meteor surfaces.
    // A phone starts on the tier its GPU class suggests (budget Mali / Adreno / PowerVR parts start lower), on Low when
    // RAM is short, and never above the tier it fell to early in an earlier session. During play any device steps one
    // tier down when it runs under SlowFps for two measuring windows in a row.
    // Phones render below their native resolution (CapResolution): every pixel runs the backdrop, planet and bloom
    // shaders, and a 1440p panel costs almost twice a 1080-pixel-wide frame for no visible gain.
    public sealed class QualityTier : MonoBehaviour
    {
        public enum Tier { High, Medium, Low }

        const int LowMemoryMb = 3000;
        const float Window = 3f, SlowFps = 52f;
        const float RememberWithin = 120f;   // drops after this much play are likely heat, not the device: not saved
        const string PrefKey = "pd_quality_tier";
        public const int PhoneShortSide = 1080, MediumShortSide = 900, LowShortSide = 720;   // 1080: text stays crisp
        static int nativeWidth, nativeHeight;
        static bool phone;
        static readonly int LowDetail = Shader.PropertyToID("_PD_LowDetail");

        public static Tier Current { get; private set; }
        public static bool Low => Current == Tier.Low;
        public static int ShortSide => Current == Tier.Low ? LowShortSide : Current == Tier.Medium ? MediumShortSide : PhoneShortSide;

        // Phones only (portrait-locked): renders at shortSide pixels across, scaled up by the display.
        public static void CapResolution(int shortSide)
        {
            if (!Application.isMobilePlatform) return;
            phone = true;
            if (nativeWidth == 0) { nativeWidth = Screen.width; nativeHeight = Screen.height; }
            int native = Mathf.Min(nativeWidth, nativeHeight);
            if (native <= shortSide) return;
            float k = shortSide / (float)native;
            Screen.SetResolution(Mathf.RoundToInt(nativeWidth * k), Mathf.RoundToInt(nativeHeight * k), true);
        }

        GameManager game;
        CameraJuice juice;
        float windowTime, playTime;
        int windowFrames, slowWindows;

        public void Init(GameManager game, CameraJuice juice)
        {
            this.game = game; this.juice = juice;
            Current = Tier.High;
            Shader.SetGlobalFloat(LowDetail, 0f);
            // 60 fps everywhere: no vsync divider (ignored on phones anyway), the frame cap does the pacing.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            bool mobile = Application.isMobilePlatform || PlaygamaBridgeAdapter.IsMobile;
            if (!mobile) return;

            int memory = SystemInfo.systemMemorySize;
            if (memory > 0 && memory < LowMemoryMb)
            {
                QualitySettings.globalTextureMipmapLimit = 1;   // only safe before textures are in use
                Apply(Tier.Low, "memory " + memory + " MB");
                return;
            }
            string gpu = SystemInfo.graphicsDeviceName ?? "";
            var start = ClassifyGpu(gpu);
            var saved = (Tier)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
            if (saved > start) Apply(saved, "remembered");
            else if (start > Tier.High) Apply(start, "gpu " + gpu);
        }

        // Budget GPUs common in 2019-2022 phones (Helio G/P, Snapdragon 4xx/6xx, Dimensity 700): the backdrop, bloom and
        // meteor shaders cannot hold 60 fps at 1080p on them. Unknown names stay on High; the fps check still applies.
        public static Tier ClassifyGpu(string name)
        {
            string gpu = name.ToLowerInvariant();
            if (gpu.Contains("powervr")) return gpu.Contains("bxm") ? Tier.Medium : Tier.Low;   // Rogue GE8xxx / GM9xxx
            if (gpu.Contains("mali-t") || gpu.Contains("mali-4")) return Tier.Low;
            var adreno = Regex.Match(gpu, @"adreno\D*(\d{3})");
            if (adreno.Success)
            {
                int n = int.Parse(adreno.Groups[1].Value);
                if (n < 600) return Tier.Low;                        // 5xx and older
                if (n <= 613 || (n >= 700 && n <= 710)) return Tier.Medium;   // 610 / 612 / 613 (SD 460-680), 702-710
                return Tier.High;
            }
            var mali = Regex.Match(gpu, @"mali-g(\d+)");
            if (mali.Success)
            {
                int n = int.Parse(mali.Groups[1].Value);
                var mcMatch = Regex.Match(gpu, @"mc(\d+)");
                int mc = mcMatch.Success ? int.Parse(mcMatch.Groups[1].Value) : 0;
                if (n == 31 || n == 51) return Tier.Low;
                if (n == 52 || n == 71 || n == 72) return Tier.Medium;
                if ((n == 57 || n == 68 || n == 610 || n == 615) && mc <= 2) return Tier.Medium;   // G57 MC2: Helio G96, Dimensity 700
                return Tier.High;
            }
            return Tier.High;
        }

        void Update()
        {
            if (Low || game == null || game.State != GameState.Running || TimeController.Frozen) { windowTime = 0; windowFrames = 0; return; }
            float dt = Time.unscaledDeltaTime;
            playTime += dt;
            windowTime += dt;
            windowFrames++;
            if (windowTime < Window) return;
            float fps = windowFrames / windowTime;
            windowTime = 0; windowFrames = 0;
            slowWindows = fps < SlowFps ? slowWindows + 1 : 0;
            if (slowWindows < 2) return;
            slowWindows = 0;
            var next = Current + 1;
            Apply(next, $"{fps:0} fps");
            if (playTime < RememberWithin && (int)next > PlayerPrefs.GetInt(PrefKey, 0))
            {
                PlayerPrefs.SetInt(PrefKey, (int)next);
                PlayerPrefs.Save();
            }
        }

        // Kept for callers that only know "go low".
        public void SetLow(string reason) => Apply(Tier.Low, reason);

        void Apply(Tier tier, string reason)
        {
            if (tier <= Current) return;
            Current = tier;
            juice?.SetCheapBloom(tier == Tier.Medium);
            juice?.SetBloom(tier != Tier.Low);
            Shader.SetGlobalFloat(LowDetail, 1f);
            if (phone) CapResolution(ShortSide);
            string name = tier == Tier.Low ? "low" : "medium";
            Debug.Log("PD_QUALITY_" + name.ToUpperInvariant() + " " + reason);
            PlaygamaBridgeAdapter.Analytics("quality_" + name, new Dictionary<string, object> { { "reason", reason } });
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(LowDetail, 0f);
            Current = Tier.High;
        }
    }
}
