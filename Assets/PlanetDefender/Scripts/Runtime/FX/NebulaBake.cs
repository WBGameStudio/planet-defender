using UnityEngine;
using UnityEngine.Rendering;

namespace PlanetDefender
{
    // Keeps the backdrop's nebula in a small texture instead of computing it for every screen pixel every frame.
    // The nebula is the most expensive full-screen work in the game (~60 noise lookups a pixel) yet it only drifts
    // over tens of seconds and has no detail finer than about a world unit, so a few texels per unit, refreshed a few
    // times a second, look the same. On a 1080x2400 phone this turns ~2.6 million heavy pixels a frame into ~30
    // thousand every few frames. Stars and the far planets stay per pixel: they are sharp.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class NebulaBake : MonoBehaviour
    {
        const float TexelsPerUnit = 12f;   // finest nebula octave is ~0.75 cycles per unit: 16 texels per cycle
        const int MaxSide = 512, Interval = 3;
        const string Keyword = "PD_NEBULA_BAKED";
        static readonly int TexId = Shader.PropertyToID("_NebulaTex"), RectId = Shader.PropertyToID("_NebulaRect");

        SpriteRenderer sprite;
        Material material;
        RenderTexture target;
        CommandBuffer cmd;
        Vector4 rect;
        int pass = -1, frame;

        public void Init(Material material)
        {
            this.material = material;
            sprite = GetComponent<SpriteRenderer>();
            pass = material != null ? material.FindPass("NebulaBake") : -1;
            if (pass < 0) { enabled = false; return; }   // an older shader: it keeps drawing the nebula inline
            cmd = new CommandBuffer { name = "PD Nebula Bake" };
        }

        void LateUpdate()
        {
            var b = sprite.bounds;
            var r = new Vector4(b.min.x, b.min.y, b.size.x, b.size.y);
            bool force = false;
            if (r != rect)
            {
                rect = r;
                material.SetVector(RectId, rect);
                Allocate(b.size);
                force = true;
            }
            if (target == null) return;
            // The texture can be lost while the app sits in the background on some Android drivers.
            if (!target.IsCreated()) { target.Create(); force = true; }
            if (!force && ++frame % Interval != 0) return;
            cmd.Clear();
            cmd.SetRenderTarget(target, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            cmd.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(cmd);
            if (force) material.EnableKeyword(Keyword);   // only once there is something in the texture
        }

        void Allocate(Vector2 size)
        {
            int w = Mathf.Clamp(Mathf.CeilToInt(size.x * TexelsPerUnit), 16, MaxSide);
            int h = Mathf.Clamp(Mathf.CeilToInt(size.y * TexelsPerUnit), 16, MaxSide);
            if (target != null && target.width == w && target.height == h) return;
            Release();
            // Half floats keep the dark nebula gradients free of banding; 8-bit sRGB is the fallback (sRGB spends its
            // precision on the darks, where this texture lives).
            bool half = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            target = new RenderTexture(w, h, 0, half ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32,
                half ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB)
            {
                name = "PD Nebula", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, anisoLevel = 0
            };
            target.Create();
            material.SetTexture(TexId, target);
        }

        void Release()
        {
            if (material != null) material.DisableKeyword(Keyword);
            if (target == null) return;
            target.Release();
            Destroy(target);
            target = null;
        }

        void OnDestroy()
        {
            Release();
            cmd?.Release();
        }
    }
}
