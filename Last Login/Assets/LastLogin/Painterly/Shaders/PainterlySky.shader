// Painterly/Sky  —  a painted sky for the house: zenith -> horizon gradient, a low warm glow
// where the sun is going down (a hazy disc just above the horizon, cloud undersides lit by it),
// and rain-cloud strokes from the same brush texture the surfaces use. The horizon colour matches the exterior fog, so the street dissolves into the sky.
// The brush-stroke filter paints over it like everything else.

Shader "Painterly/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.22, 0.24, 0.40, 1)
        _Horizon ("Horizon", Color) = (0.58, 0.54, 0.68, 1)
        _Ground ("Below Horizon", Color) = (0.20, 0.19, 0.25, 1)
        _Glow ("Sunset Glow", Color) = (0.85, 0.55, 0.42, 1)
        _GlowDir ("Glow Direction", Vector) = (-0.6, 0.05, -0.8, 0)
        _GlowPower ("Glow Tightness", Range(1, 32)) = 6
        _GlowHeight ("Glow Height", Range(0.02, 1)) = 0.28
        _CloudColor ("Cloud Colour", Color) = (0.36, 0.36, 0.50, 1)
        _CloudLit ("Cloud Underside (sunlit)", Color) = (0.85, 0.6, 0.47, 1)
        [HDR] _Sun ("Sun Disc", Color) = (0, 0, 0, 1)
        _SunSize ("Sun Radius (rad)", Range(0.004, 0.05)) = 0.016
        _Clouds ("Cloud Cover", Range(0, 1)) = 0.7
        _CloudScale ("Cloud Scale", Range(0.05, 2)) = 0.9
        _Exposure ("Exposure", Range(0, 4)) = 1
        [NoScaleOffset] _BrushTex ("Brush Texture", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Zenith, _Horizon, _Ground, _Glow, _CloudColor, _CloudLit, _Sun;
                float4 _GlowDir;
                half _GlowPower, _GlowHeight, _Clouds, _CloudScale, _Exposure, _SunSize;
            CBUFFER_END
            TEXTURE2D(_BrushTex); SAMPLER(sampler_BrushTex);

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V Vert(A i)
            {
                V o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half h = (half)d.y;
                half3 col = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0.0h, 0.55h, h));
                col = lerp(col, _Ground.rgb, smoothstep(0.0h, -0.08h, h));

                // the last of the light, low in the west, smothered by rain cloud
                float sd = dot(d, normalize(_GlowDir.xyz));
                half g = pow(saturate(sd * 0.5h + 0.5h), _GlowPower);
                g *= 1.0h - smoothstep(-0.02h, _GlowHeight, h);
                g *= smoothstep(-0.1h, 0.0h, h);

                // rain cloud: two layers of brush strokes projected on a dome, streaming with the wind
                float2 uv = d.xz / (max(d.y, 0.0) + 0.18) * _CloudScale;
                half c1 = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, uv + float2(_Time.x * 0.15, 0)).g;
                half c2 = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, uv * 2.3 + 0.41).r;
                half cloud = smoothstep(0.34h, 0.7h, c1 * 0.65h + c2 * 0.35h) * _Clouds * smoothstep(-0.02h, 0.12h, h);
                col += _Glow.rgb * g * (1.0h - cloud * 0.55h);
                // the sun about to set: a soft disc in a tight halo, veiled by haze and cloud,
                // its lower edge already touching the horizon
                half disc = smoothstep(cos(_SunSize * 1.8), cos(_SunSize), sd);
                half halo = pow(saturate(sd), 900.0h) * 0.5h + pow(saturate(sd), 120.0h) * 0.18h;
                col += _Sun.rgb * (disc * 0.85h + halo) * (1.0h - cloud * 0.7h) * smoothstep(-0.012h, 0.004h, h);
                // cloud undersides near the glow catch the low sun
                col = lerp(col, lerp(_CloudColor.rgb, _CloudLit.rgb, saturate(g * 1.3h)), cloud * 0.75h);

                return half4(col * _Exposure, 1.0h);
            }
            ENDHLSL
        }
    }
}
