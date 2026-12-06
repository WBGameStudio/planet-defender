// Deep-space backdrop: three parallax star layers that twinkle and drift, a three-layer nebula whose colours the game
// shifts per sector, two far planets lit by the scene's sun, and the glow of that sun in the top-left corner.
// World-space so scale never stretches it.
//
// The nebula is ~60 noise lookups per pixel and changes only over many seconds, so in the game it is not drawn per
// screen pixel: NebulaBake renders it a few times a second into a small texture covering the backdrop quad (pass
// "NebulaBake", keyword PD_NEBULA_BAKED), and this pass only samples it. Without the keyword (editor captures, any
// material copy nobody bakes for) the nebula is computed inline exactly as before.
Shader "PD/Starfield"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _Base ("Base", Color) = (0.006, 0.009, 0.026, 1)
        _NebulaA ("Nebula A", Color) = (0.07, 0.02, 0.12, 1)
        _NebulaB ("Nebula B", Color) = (0.01, 0.07, 0.12, 1)
        _NebulaC ("Nebula C (dust lanes)", Color) = (0.05, 0.03, 0.08, 1)
        _FarPlanets ("Far planets", Range(0, 1)) = 1
        _StarBrightness ("Star brightness", Float) = 1.6
        [HideInInspector] _NebulaTex ("Baked nebula", 2D) = "black" {}
        [HideInInspector] _NebulaRect ("Baked nebula rect (world min xy, size zw)", Vector) = (0, 0, 1, 1)
    }

    HLSLINCLUDE
    #include "PDCommon.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Base, _NebulaA, _NebulaB, _NebulaC;
        float4 _NebulaRect;
        float _StarBrightness, _FarPlanets;
    CBUFFER_END
    float _PD_LowDetail;   // set by QualityTier on weak devices

    // rgb: base colour, nebula layers and the sun's glow. a: star tint (0 cool .. 1 warm), a slow field as well.
    float4 Nebula(float2 w, float t, bool dust)
    {
        float3 col = _Base.rgb;
        float n = PDFbm(w * 0.09 + float2(t * 0.004, -t * 0.003), 4);
        float n2 = PDFbm(w * 0.16 + 5.3 - float2(t * 0.006, 0), 3);
        col += _NebulaA.rgb * smoothstep(0.42, 0.85, n) * 0.9;
        col += _NebulaB.rgb * smoothstep(0.45, 0.9, n2) * 0.9;
        // Dust lanes: a slower, larger layer that adds depth behind the two glows.
        if (dust)
        {
            float n3 = PDFbm(w * 0.05 + float2(-t * 0.002, t * 0.0025) + 9.1, 4);
            col += _NebulaC.rgb * smoothstep(0.38, 0.8, n3) * 1.1;
            col *= 1.0 - 0.35 * smoothstep(0.55, 0.75, PDFbm(w * 0.11 + 2.7, 3));
        }
        float sun = exp(-length(w - float2(-9.0, 10.0)) * 0.22);
        col += float3(0.10, 0.12, 0.22) * sun * 0.35;
        return float4(col, PDNoise(w * 0.5));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" }
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Starfield"
            HLSLPROGRAM
            #pragma vertex PDVertSprite
            #pragma fragment frag
            #pragma multi_compile_local _ PD_NEBULA_BAKED

            TEXTURE2D(_NebulaTex); SAMPLER(sampler_NebulaTex);

            // A small, dim, lit planet far behind the play field. cover returns how much of the sky it hides.
            float3 FarPlanet(float2 w, float2 c, float r, float3 tint, float bands, float seed, out float cover)
            {
                float2 d = (w - c) / r;
                float rr = length(d);
                float aa = max(fwidth(rr) * 1.5, 1e-4);   // before the branch: derivatives need every pixel of the quad
                cover = 0;
                // Past 1.6 radii the halo is below 1/4000 of the tint: almost the whole screen skips the shading below.
                if (rr > 1.6) return 0;
                cover = PDFall(1.0, 1.0 - aa, rr);
                float z = sqrt(saturate(1.0 - rr * rr));
                float3 N = float3(d, z);
                float ndl = saturate(dot(N, normalize(PD_SUN)));
                float band = 1.0 + bands * (sin(d.y * 10.0 + PDNoise(d * 3.0 + seed) * 2.5) * 0.5 + PDNoise(d * 7.0 + seed) - 0.5);
                float3 col = tint * band * (0.05 + ndl * 0.85);
                col += tint * pow(1.0 - z, 3.0) * 0.35 * saturate(ndl + 0.3);
                float halo = exp(-max(rr - 1.0, 0.0) * 14.0) * step(1.0, rr) * 0.12;
                return col * cover + tint * halo;
            }

            float Stars(float2 p, float density, float size, float seed)
            {
                float2 cell = floor(p), f = frac(p);
                float2 rnd = PDHash22(cell + seed);
                if (rnd.x > density) return 0;
                float2 c = 0.15 + rnd * 0.7;
                float d = length(f - c);
                float tw = 0.65 + 0.35 * sin(_Time.y * (1.0 + rnd.y * 3.0) + rnd.x * 40.0);
                float b = lerp(0.3, 1.0, PDHash21(cell + seed + 7.0));
                return PDFall(size, 0.0, d) * b * tw;
            }

            half4 frag(PDVaryings i) : SV_Target
            {
                float2 w = i.positionWS.xy;
                float t = _Time.y;
            #if defined(PD_NEBULA_BAKED)
                float4 neb = SAMPLE_TEXTURE2D_LOD(_NebulaTex, sampler_NebulaTex, (w - _NebulaRect.xy) / _NebulaRect.zw, 0);
            #else
                float4 neb = Nebula(w, t, _PD_LowDetail < 0.5);
            #endif
                float3 col = neb.rgb;

                float s = 0;
                s += Stars(w * 1.2 + float2(t * 0.02, t * 0.01), 0.30, 0.06, 1.0) * 0.5;
                s += Stars(w * 0.7 + float2(t * 0.04, t * 0.02), 0.22, 0.055, 2.0) * 0.8;
                s += Stars(w * 0.35 + float2(t * 0.07, t * 0.035), 0.16, 0.05, 3.0) * 1.2;
                float3 starTint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.9, 0.75), saturate(neb.a));

                float coverA = 0, coverB = 0;
                if (_FarPlanets > 0.001)
                {
                    float2 drift = float2(sin(t * 0.021), cos(t * 0.017)) * 0.12;
                    float3 pa = FarPlanet(w, float2(2.45, 3.55) + drift, 0.3, float3(0.8, 0.58, 0.46), 0.45, 1.3, coverA);
                    float3 pb = FarPlanet(w, float2(-2.55, -5.35) - drift * 0.6, 0.55, float3(0.42, 0.58, 0.78), 0.18, 7.7, coverB);
                    float cover = saturate(coverA + coverB) * _FarPlanets;
                    col = lerp(col, (pa + pb) * 0.55, cover) + (pa * (1.0 - coverA) + pb * (1.0 - coverB)) * 0.55 * _FarPlanets;
                    s *= 1.0 - cover;
                }
                col += starTint * s * _StarBrightness;
                return half4(col, 1);
            }
            ENDHLSL
        }

        // Renders the nebula into the bake target: one full-screen triangle, uv spanning _NebulaRect.
        Pass
        {
            Name "NebulaBake"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct BakeVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            BakeVaryings vert(uint id : SV_VertexID)
            {
                BakeVaryings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(id);
                o.uv = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            // The bake is cheap (a few thousand texels), so every device gets the dust lanes.
            half4 frag(BakeVaryings i) : SV_Target
            {
                return half4(Nebula(_NebulaRect.xy + i.uv * _NebulaRect.zw, _Time.y, true));
            }
            ENDHLSL
        }
    }
}
