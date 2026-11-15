// Painterly/Lit  —  "The Default" warm gouache shading from 260927_Art Style, adapted to the
// Sato house (textured, many rooms, dusk + rain).
//
// Kept from The Default (same maths, same default values):
//   * shadows are TINTED + SATURATED, never black (hemisphere ambient set by PainterlyMood)
//   * key light is a soft 2-step ramp with a small hot step; brushy shadow edges
//   * lamps are wrapped and posterised into soft bands (painted light pools; banded on
//     attenuated brightness so a street lamp reaches the street, see the light loop)
//   * stroke-by-stroke paint variation from a world-space (triplanar) brush texture
//
// Added for the house:
//   * Texture Detail: the generated textures are pulled toward their own local average colour,
//     so surfaces read as flat paint while wallpaper / wood keep their identity. Prints stay 1.
//   * Two ambient sets: interior (lamp bounce, warm) and exterior (dusk sky, cool), chosen per
//     renderer by rendering layer bit 2 (set on the exterior model and the street).
//   * Basement tint: the cellar gets its own (damper, darker) shadow colour.
//   * Rain: exterior surfaces darken, deepen and pick up a painted sheen + sky reflection;
//     flat ground gets puddles. Only renderers on the exterior layer are ever wet.
//   * Painted sheen (banded glints from lamps) for metal / gloss, room reflections for mirrors
//     and chrome (baked reflection probes), tinted screen-space AO for contact shading.
//   * Per-zone fog (cool rain veil outside, faint warm haze inside).
//   * Alpha = how much the brush-stroke filter may paint this pixel: prints and clues write
//     a low value so their text stays legible (the filter reads it back).

Shader "Painterly/Lit"
{
    Properties
    {
        [MainColor] _BaseColor ("Base Colour", Color) = (0.8, 0.55, 0.35, 1)
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        _TexDetail ("Texture Detail (0 = flat paint)", Range(0, 1)) = 0.65

        [Header(Light and Shadow Colour)]
        _ShadowColor ("Shadow Tint", Color) = (1.0, 0.88, 0.8, 1)
        _ShadowSaturation ("Shadow Saturation Boost", Range(0.5, 2.0)) = 1.15
        _HighlightColor ("Light Tint", Color) = (1.0, 0.95, 0.82, 1)
        _AmbientStrength ("Ambient Strength", Range(0, 2)) = 1.0

        [Header(Painted Light Ramp)]
        _RampThreshold ("Light Shadow Threshold", Range(0, 1)) = 0.22
        _RampSoftness ("Light Shadow Edge Softness", Range(0.005, 0.5)) = 0.08
        _HotThreshold ("Highlight Threshold", Range(0, 1)) = 0.8
        _HotStrength ("Highlight Strength", Range(0, 1)) = 0.2
        _LightBands ("Lamp Light Bands", Range(1, 8)) = 4
        _BandSoftness ("Lamp Band Softness", Range(0.01, 0.5)) = 0.18

        [Header(Brush Strokes)]
        [NoScaleOffset] _BrushTex ("Brush Stroke Texture", 2D) = "gray" {}
        _BrushScale ("Brush Scale (tiles per metre)", Float) = 1.2
        _BrushStrength ("Brushy Shadow Edges", Range(0, 0.6)) = 0.24
        _PaintVariation ("Paint Colour Variation", Range(0, 0.5)) = 0.14

        [Header(Sheen Reflection Rain)]
        _Sheen ("Painted Sheen", Range(0, 1)) = 0
        _SheenFromAlpha ("Sheen Mask From Base Alpha", Range(0, 1)) = 0
        _Reflect ("Room Reflection (mirror, chrome)", Range(0, 1)) = 0
        _Wetness ("Rain Wetness (exterior only)", Range(0, 1)) = 0
        _Puddles ("Puddles (exterior ground)", Range(0, 1)) = 0

        [Header(Detail)]
        _Crisp ("Keep Crisp Under Brush Filter", Range(0, 1)) = 0
        [Toggle] _WindowCut ("Open Behind Room Windows (siding)", Float) = 0

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "white" {}

        [HideInInspector] _Surface ("__surface", Float) = 0
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _SrcBlendA ("__srcA", Float) = 1
        [HideInInspector] _DstBlendA ("__dstA", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1
        [HideInInspector] _Cull ("__cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Same per-material buffer in every pass -> SRP Batcher compatible.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half   _TexDetail;
            half4  _ShadowColor;
            half   _ShadowSaturation;
            half4  _HighlightColor;
            half   _AmbientStrength;
            half   _RampThreshold;
            half   _RampSoftness;
            half   _HotThreshold;
            half   _HotStrength;
            half   _LightBands;
            half   _BandSoftness;
            float  _BrushScale;
            half   _BrushStrength;
            half   _PaintVariation;
            half   _Sheen;
            half   _SheenFromAlpha;
            half   _Reflect;
            half   _Wetness;
            half   _Puddles;
            half   _Crisp;
            half   _WindowCut;
            half4  _EmissionColor;
            half   _Surface;
            half   _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap);     SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BrushTex);    SAMPLER(sampler_BrushTex);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
        ENDHLSL

        // ------------------------------------------------------------------
        // Main colour pass
        // ------------------------------------------------------------------
        Pass
        {
            Name "PainterlyForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendA] [_DstBlendA]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex PainterlyVert
            #pragma fragment PainterlyFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PainterlyGlobals.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // World-space (triplanar) brush texture: no UVs needed.
            half4 SampleBrushTriplanar(float3 positionWS, half3 normalWS)
            {
                float3 p = positionWS * _BrushScale;
                half3 w = pow(abs(normalWS), 4.0h);
                w /= max(w.x + w.y + w.z, 1e-4h);
                half4 bx = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, p.zy);
                half4 by = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, p.xz + 0.37);
                half4 bz = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, p.xy + 0.61);
                return bx * w.x + by * w.y + bz * w.z;
            }

            // Posterise a 0..1 value into soft-edged bands (painted light pools).
            half SoftBands(half x, half bands)
            {
                if (bands <= 1.0h) return x;
                half xb = x * bands;
                half stepPart = smoothstep(0.5h - _BandSoftness, 0.5h + _BandSoftness, frac(xb));
                return (floor(xb) + stepPart) / bands;
            }

            half3 SaturateColor(half3 c, half s)
            {
                half l = dot(c, half3(0.2126h, 0.7152h, 0.0722h));
                return max(0.0h, lerp(l.xxx, c, s));
            }

            // A painted glint: a highlight blob with a hard-ish edge instead of a smooth falloff.
            half PaintedGlint(half3 N, half3 L, half3 V, half power)
            {
                half3 H = SafeNormalize(L + V);
                half s = pow(saturate(dot(N, H)), power);
                return smoothstep(0.35h, 0.55h, s) * 0.75h + smoothstep(0.75h, 0.85h, s) * 0.25h;
            }

            Varyings PainterlyVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS   = nrm.normalWS;
                output.uv         = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 PainterlyFrag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                if (_WindowCut > 0.5h && PainterlyInWindow(input.positionWS)) discard;

                half3 N = normalize(input.normalWS);
                N = IS_FRONT_VFACE(face, N, -N);              // double-sided cloth, shades, sheets
                float3 positionWS = input.positionWS;
                half3 V = GetWorldSpaceNormalizeViewDir(positionWS);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint meshLayers = GetMeshRenderingLayer();
                half ext = (meshLayers & 2u) != 0u ? 1.0h : 0.0h;
                half4 brush = SampleBrushTriplanar(positionWS, N);

                // 1. Albedo: texture softened toward its own local average (flat gouache areas),
                //    then stroke-by-stroke paint variation exactly as The Default.
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 avg = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, input.uv, 6).rgb;
                half3 albedo = lerp(avg, tex.rgb, _TexDetail) * _BaseColor.rgb;
                half alpha = tex.a * _BaseColor.a;
                half variation = (brush.g - 0.5h) * 2.0h * _PaintVariation;
                albedo *= 1.0h + variation;
                albedo.r *= 1.0h + variation * 0.35h;   // lighter strokes lean warmer
                albedo = max(albedo, 0.0h);

                // 2. Rain (exterior only): soaked surfaces are darker and richer; puddles on
                //    flat ground. Walls are wet in streaks (brush strokes), the ground evenly.
                half wet = _Wetness * _PainterlyWetness * ext;
                half up = saturate(N.y);
                wet *= lerp(0.45h + 0.55h * smoothstep(0.35h, 0.65h, brush.r), 1.0h, up);
                half puddleNoise = SAMPLE_TEXTURE2D(_BrushTex, sampler_BrushTex, positionWS.xz * 0.19 + 0.23).g;
                half puddle = _Puddles * _PainterlyWetness * ext
                            * smoothstep(0.64h, 0.69h, puddleNoise) * smoothstep(0.9h, 0.97h, N.y);
                albedo = SaturateColor(albedo * lerp(1.0h, 0.6h, wet), 1.0h + 0.25h * wet);
                albedo *= lerp(1.0h, 0.5h, puddle);

                half jitter = (brush.r - 0.5h) * _BrushStrength;
                half sheen = saturate(_Sheen * lerp(1.0h, tex.a, _SheenFromAlpha) + wet * 0.6h + puddle);
                half glintPower = lerp(24.0h, 90.0h, saturate(wet + puddle));

                // 3. Key light (dusk sky outside / sun by day): soft two-step ramp, brushy edges.
                float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half mainOn = 1.0h;
                #if defined(_LIGHT_LAYERS)
                    mainOn = IsMatchingLightLayer(mainLight.layerMask, meshLayers) ? 1.0h : 0.0h;
                #endif
                half ndl = saturate(dot(N, mainLight.direction));
                half sunAmount = ndl * mainLight.shadowAttenuation * mainLight.distanceAttenuation + jitter;
                half ramp = smoothstep(_RampThreshold - _RampSoftness, _RampThreshold + _RampSoftness, sunAmount);
                half hot  = smoothstep(_HotThreshold - 0.04h, _HotThreshold + 0.04h, sunAmount) * _HotStrength;
                half3 direct = mainLight.color * (ramp + hot) * mainOn;
                half3 glints = mainLight.color * PaintedGlint(N, mainLight.direction, V, glintPower)
                             * mainLight.shadowAttenuation * mainOn;

                // 4. Lamps, window fill and bounce lights: wrapped, then posterised into bands.
                half3 lamps = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;          // needed by the clustered light loop
                    inputData.positionWS = positionWS;
                    inputData.normalWS = N;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    half4 shadowMask = half4(1, 1, 1, 1);
                    uint lightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(lightCount)
                        Light light = GetAdditionalLight(lightIndex, positionWS, shadowMask);
                        #if defined(_LIGHT_LAYERS)
                        if (IsMatchingLightLayer(light.layerMask, meshLayers))
                        #endif
                        {
                            half att = light.distanceAttenuation * light.shadowAttenuation;
                            half wrap = dot(N, light.direction) * 0.5h + 0.5h;
                            // The Default bands attenuation alone, which caps every light's reach
                            // at ~3 m (a 6 m street lamp painted nothing). Banding the attenuated
                            // brightness with 2x headroom matches The Default at its own bulb
                            // intensities and lets bright, distant lamps reach as they should.
                            half lum = max(dot(light.color, half3(0.2126h, 0.7152h, 0.0722h)), 1e-4h);
                            // jitter 0.3 (The Default: 0.5): dim rooms sit on the first band edge
                            // over whole walls, and 0.5 dappled them like camouflage
                            half amount = saturate(wrap * att * lum * 0.5h + jitter * 0.3h);
                            lamps += light.color * (2.0h / lum) * SoftBands(amount, _LightBands);
                            glints += light.color * PaintedGlint(N, light.direction, V, glintPower) * saturate(att * 2.0h);
                        }
                    LIGHT_LOOP_END
                #endif

                // 5. Ambient: interior or exterior hemisphere, basement tint, tinted contact AO.
                half3 ambient = PainterlyAmbient(N, ext, positionWS) * _AmbientStrength;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUV);
                    ambient *= lerp(1.0h, ao.indirectAmbientOcclusion, _PainterlyAOStrength);
                #endif

                // 6. Compose exactly like The Default: saturated, tinted shadow side + warm lit side.
                half3 shadowSide = SaturateColor(albedo * ambient * _ShadowColor.rgb, _ShadowSaturation);
                half3 litSide    = albedo * _HighlightColor.rgb * (direct + lamps);
                half3 color      = shadowSide + litSide;

                // painted glints (metal, gloss, wet ground) and the dusk sky in the wet
                color += glints * _HighlightColor.rgb * sheen * 0.6h;
                half3 R = reflect(-V, N);
                half fres = pow(1.0h - saturate(dot(N, V)), 4.0h);
                half3 skyRefl = PainterlySkyColor(R);
                color += skyRefl * (wet * (0.06h + 0.35h * fres) + puddle * (0.2h + 0.35h * fres));

                // mirrors and chrome: the room's baked probe, painted over by the brush filter
                if (_Reflect > 0.001h)
                {
                    half3 room = GlossyEnvironmentReflection(R, positionWS, 0.08h, 1.0h, screenUV);
                    color = lerp(color, room * lerp(half3(1, 1, 1), _BaseColor.rgb, 0.3h) + color * 0.15h, _Reflect);
                }

                color += _EmissionColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb;
                color = PainterlyFog(color, positionWS, ext);

                // alpha: opaque -> how much the brush filter may paint here; transparent -> coverage
                half outA = _Surface > 0.5h ? alpha : 1.0h - _Crisp;
                return half4(color, outA);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Utility passes reuse URP's own implementations
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
