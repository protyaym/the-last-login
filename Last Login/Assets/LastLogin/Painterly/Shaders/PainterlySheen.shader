// The look of a takeable thing (user: "a white streak of light passing across the surface"):
// a copy of the item's mesh, drawn after the brush filter like the rain and Ren's door
// light (Kuwahara smeared a thin streak into a blob). The streak is a diagonal band in view
// space ("/", sweeping left to right as the player sees it, whatever the item's orientation),
// measured in item radii from the item's centre, so a sticky note and a helmet get the same
// stroke. Sheen.cs sets _Item (world centre, radius) and _Sweep (0..1 across; outside = none).
Shader "Painterly/Sheen"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.98, 0.95, 1)
        _Intensity ("Intensity", Float) = 1
        _Width ("Streak half width (item radii)", Float) = 0.13
        _Shade ("Shade beside the streak (contrast on pale things)", Float) = 0.42
        _Item ("Item centre (world) and radius", Vector) = (0, 0, 0, 0.1)
        _Sweep ("Sweep 0..1", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        // premultiplied: the streak adds light, the band beside it takes a little away (white on
        // the yellow sticky note had no contrast)
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Offset -1, -1
        Cull Back

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity, _Width, _Shade;
                float4 _Item;
                float _Sweep;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // fades in and out at the ends of the pass: no pop
                half life = smoothstep(0.0, 0.18, _Sweep) * (1.0 - smoothstep(0.82, 1.0, _Sweep));
                float2 d = (TransformWorldToView(i.positionWS).xy - TransformWorldToView(_Item.xyz).xy) / max(_Item.w, 1e-3);
                float s = dot(d, float2(0.91, -0.41));               // across a steep "/" band
                float at = lerp(-1.35, 1.35, _Sweep);
                // a soft streak (user: the crisp one was too sharp and too quick), and either
                // side of it a gentle shade, so it reads on pale things as well as dark ones
                half x = (s - at) / _Width;
                half core = exp(-x * x * 1.6);
                half beside = exp(-x * x * 0.18) - core;
                // brighter where the surface faces the eye: it reads as light on the surface
                half3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half facing = saturate(dot(normalize(i.normalWS), v));
                half3 light = _Color.rgb * (_Intensity * life * 1.15 * core * lerp(0.6, 1.0, facing));
                return half4(light, life * _Shade * saturate(beside));
            }
            ENDHLSL
        }
    }
}
