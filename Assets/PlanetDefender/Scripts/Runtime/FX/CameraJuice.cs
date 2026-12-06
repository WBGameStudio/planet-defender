using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PlanetDefender
{
    // Screen shake, zoom kicks and post-processing pulses. The camera sits under a rig so shake offsets never
    // accumulate with the framing done by ArenaCamera.
    public sealed class CameraJuice : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        Transform shaker;
        Vignette vignette;
        ChromaticAberration chroma;
        Bloom bloom;
        float baseVignette, baseBloom;
        bool bloomWasActive = true;
        // Authored bloom filtering, restored when the cheap setting is lifted and on destroy (the profile is an asset).
        BloomFilterMode baseFilter; BloomDownscaleMode baseDownscale; int baseIterations; bool baseFilterOverride, cheapBloom;
        Color baseVignetteColor;
        float baseSize;
        Tween shake, zoom, vignetteTween, chromaTween, bloomTween;

        public void Init(Camera camera, VolumeProfile profile)
        {
            Camera = camera;
            shaker = camera.transform;
            if (profile != null)
            {
                profile.TryGet(out vignette); profile.TryGet(out chroma); profile.TryGet(out bloom);
                if (vignette) { baseVignette = vignette.intensity.value; baseVignetteColor = vignette.color.value; }
                if (bloom)
                {
                    baseBloom = bloom.intensity.value; bloomWasActive = bloom.active;
                    baseFilter = bloom.filter.value; baseFilterOverride = bloom.filter.overrideState;
                    baseDownscale = bloom.downscale.value; baseIterations = bloom.maxIterations.value;
                }
                if (chroma) chroma.intensity.value = 0;
            }
        }

        public void SetBaseSize(float size) { baseSize = size; if (zoom == null || !zoom.IsActive()) Camera.orthographicSize = size; }

        public void Shake(float strength, float duration = 0.25f, int vibrato = 22)
        {
            if (shake != null && shake.IsActive()) shake.Complete();
            shaker.localPosition = new Vector3(0, 0, shaker.localPosition.z);
            shake = shaker.DOShakePosition(duration, new Vector3(strength, strength, 0), vibrato, 90, false, true, ShakeRandomnessMode.Harmonic);
        }

        // Brief zoom-in punch on heavy events; returns to the framed size.
        public void Kick(float amount = 0.25f, float duration = 0.28f)
        {
            zoom?.Kill();
            Camera.orthographicSize = baseSize;
            zoom = Camera.DOOrthoSize(baseSize - amount, duration * 0.3f).SetEase(Ease.OutQuad)
                .OnComplete(() => zoom = Camera.DOOrthoSize(baseSize, duration * 0.7f).SetEase(Ease.OutBack));
        }

        public void DamageFlash()
        {
            if (!vignette) return;
            vignetteTween?.Kill();
            vignette.color.value = Palette.Danger;
            vignette.intensity.value = 0.5f;
            vignetteTween = DOTween.To(() => vignette.intensity.value, v => vignette.intensity.value = v, baseVignette, 0.6f)
                .SetEase(Ease.OutQuad).OnComplete(() => vignette.color.value = baseVignetteColor);
            Chroma(0.6f, 0.35f);
        }

        // Low life: a slow red breathing at the frame edge until healed or the run ends.
        public void LowHealth(bool on)
        {
            if (!vignette) return;
            vignetteTween?.Kill();
            if (!on) { vignette.color.value = baseVignetteColor; vignette.intensity.value = baseVignette; return; }
            vignette.color.value = Palette.Danger;
            vignette.intensity.value = baseVignette;
            vignetteTween = DOTween.To(() => vignette.intensity.value, v => vignette.intensity.value = v, 0.42f, 0.7f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }

        public void Chroma(float amount, float duration)
        {
            if (!chroma) return;
            chromaTween?.Kill();
            chroma.intensity.value = amount;
            chromaTween = DOTween.To(() => chroma.intensity.value, v => chroma.intensity.value = v, 0f, duration).SetUpdate(true);
        }

        public void BloomPulse(float extra, float duration)
        {
            if (!bloom) return;
            bloomTween?.Kill();
            bloom.intensity.value = baseBloom + extra;
            bloomTween = DOTween.To(() => bloom.intensity.value, v => bloom.intensity.value = v, baseBloom, duration).SetUpdate(true);
        }

        // The low graphics tier turns bloom off; OnDestroy puts the authored state back.
        public void SetBloom(bool on) { if (bloom) bloom.active = on && bloomWasActive; }

        // The medium tier keeps the glow but builds it from a quarter-size image with the cheaper dual filter and fewer
        // blur steps: about a third of the authored cost, and the soft halo looks nearly the same.
        public void SetCheapBloom(bool on)
        {
            if (!bloom || cheapBloom == on) return;
            cheapBloom = on;
            bloom.filter.overrideState = on || baseFilterOverride;
            bloom.filter.value = on ? BloomFilterMode.Dual : baseFilter;
            bloom.downscale.value = on ? BloomDownscaleMode.Quarter : baseDownscale;
            bloom.maxIterations.value = on ? Mathf.Min(baseIterations, 4) : baseIterations;
        }

        public void ResetEffects()
        {
            vignetteTween?.Kill(); chromaTween?.Kill(); bloomTween?.Kill();
            if (vignette) { vignette.intensity.value = baseVignette; vignette.color.value = baseVignetteColor; }
            if (chroma) chroma.intensity.value = 0;
            if (bloom) bloom.intensity.value = baseBloom;
        }

        void OnDestroy() { ResetEffects(); SetCheapBloom(false); if (bloom) bloom.active = bloomWasActive; } // the profile is an asset; leave it as authored
    }
}
