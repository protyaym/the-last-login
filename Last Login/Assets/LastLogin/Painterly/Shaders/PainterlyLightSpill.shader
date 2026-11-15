// Light leaking through a gap (Ren's door, ajar "just an inch"): an additive glow drawn after
// the brush filter, like the rain and the glass, so a thin line of light stays a thin line.
// Falloff is analytic from the UVs: u runs across the beam (bright in the middle, soft edges),
// v runs away from the gap (fades by _Fall toward the tip, soft start over _Soft).
Shader "Painterly/LightSpill"
{
    Properties
    {
        _Color ("Colour", Color) = (0.55, 0.95, 0.85, 1)
        _Intensity ("Intensity", Float) = 1
        _Fall ("Fall-off along", Float) = 1.6
        _Soft ("Soft start", Range(0.001, 1)) = 0.04
        _Edge ("Edge softness across", Range(0.05, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _Fall, _Soft, _Edge;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half across = 1.0 - abs(i.uv.x * 2.0 - 1.0);
                across = smoothstep(0.0, _Edge, across);
                half along = pow(max(1.0 - i.uv.y, 1e-4), _Fall) * saturate(i.uv.y / _Soft);
                return half4(_Color.rgb * (_Intensity * across * along), 0.0);
            }
            ENDHLSL
        }
    }
}
