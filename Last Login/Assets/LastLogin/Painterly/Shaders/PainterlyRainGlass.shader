// Painterly/RainGlass  —  window glass for a rainy dusk. Drawn after the brush-stroke filter
// (it is transparent), so the rivulets and beads stay visible. Fresnel picks up the painted
// sky, which is what makes a dark pane read as glass from the street. _Rain = 0 for indoor
// glass (cabinet doors, the visor).

Shader "Painterly/RainGlass"
{
    Properties
    {
        _BaseColor ("Tint (alpha = opacity)", Color) = (0.55, 0.62, 0.66, 0.16)
        _Rain ("Rain On The Glass", Range(0, 1)) = 1
        _StreakColor ("Rivulet Colour", Color) = (0.78, 0.80, 0.92, 1)
        _Reflection ("Sky Reflection", Range(0, 1)) = 0.6
        [NoScaleOffset] _BrushTex ("Brush Texture", 2D) = "gray" {}
        [HideInInspector] _Cull ("__cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull [_Cull]

        Pass
        {
            Name "RainGlass"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PainterlyGlobals.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _StreakColor;
                half _Rain, _Reflection;
            CBUFFER_END
            TEXTURE2D(_BrushTex); SAMPLER(sampler_BrushTex);

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half3 N = normalize(i.normalWS);
                half3 Vd = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0h - saturate(abs(dot(N, Vd))), 3.0h);
                half3 R = reflect(-Vd, N);
                half3 sky = dot(_PainterlySkyHorizon.rgb, 1) > 1e-4h ? PainterlySkyColor(R) : half3(0.3h, 0.32h, 0.4h);

                // glass coordinates in metres: across the pane, and down it
                half3 T = normalize(cross(half3(0, 1, 0), N) + half3(1e-4h, 0, 0));
                float u = dot(i.positionWS, T);
                float v = i.positionWS.y;
                float t = _Time.y;
                // rivulets: thin vertical strokes crawling down at their own speeds
                half lane = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, float2(u * 1.7, 0.13)).b;
                half riv = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, float2(u * 9.0, v * 0.55 + t * (0.05 + 0.08 * lane))).r;
                riv = smoothstep(0.66h, 0.74h, riv) * smoothstep(0.35h, 0.6h, lane);
                // beads: static drops that pop in and out slowly
                half bead = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, float2(u * 16.0 + floor(t * 0.25) * 0.37, v * 16.0)).b;
                bead = smoothstep(0.84h, 0.89h, bead);
                half rain = saturate(riv * 0.8h + bead) * _Rain * saturate(_PainterlyWetness + 0.001h);

                half3 col = _BaseColor.rgb + sky * fres * _Reflection;
                // a lit room, painted: windows of rooms with their lights on read as warm shapes
                // from the street (outside face only; garage and attic glass have no cut box)
                half outside = step(0.0h, dot(N.xz, (half2)i.positionWS.xz));
                half pane = outside * (PainterlyInWindow(i.positionWS) ? 1.0h : 0.0h);
                half glow = pane * (1.0h - fres);
                col += _PainterlyRoomGlow.rgb * glow;
                // the power off: a dark room behind the pane, so the street sees the glass -- a dim
                // reflection of the dusk sky, not a warm interior (the house reads empty)
                half unlit = pane * (1.0h - step(0.001h, _PainterlyRoomGlow.r));
                col = lerp(col, sky * 0.3h + _BaseColor.rgb * 0.2h, unlit * 0.75h);
                // light enough that a lit room still glows warm through the pane from the street
                col = lerp(col, _StreakColor.rgb * (0.6h + sky), rain * 0.45h);
                half a = saturate(_BaseColor.a + fres * 0.4h * _Reflection + rain * 0.16h + glow * 0.3h * step(0.001h, _PainterlyRoomGlow.r) + unlit * 0.6h);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
