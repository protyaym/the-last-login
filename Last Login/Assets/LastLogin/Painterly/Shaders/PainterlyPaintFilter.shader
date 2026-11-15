// Painterly/PaintFilter  —  full-screen "brush stroke" pass (URP Full Screen Pass Renderer Feature).
//
// Kuwahara filter: for every pixel, look at 4 overlapping square regions around it and keep
// the average colour of the calmest (lowest-variance) one. Detail collapses into flat,
// blocky dabs of colour while edges stay crisp  ->  the A3 "palette-knife" look.
// Wobble distorts the sampling position with a brush texture so strokes feel hand-made,
// and a paper grain is multiplied on top (A1).
//
// Extra stylisation stages (all off by default, driven by the Style Editor):
//   * Pixel size    : snaps the image to big square pixels (pixel-art look)
//   * Colour levels : posterises into a limited number of colour steps, with ordered dither
//   * Ink edges     : darkens colour edges like an ink / outline pass
//
// Sato house: it runs BEFORE TRANSPARENTS, so rain streaks, window glass and decals are drawn
// on top of the painted image (thin streaks would otherwise be erased by the filter), and
// bloom, grading and grain still follow. The scene's alpha channel (64-bit colour buffer) says
// how much each pixel may be painted: prints and clues write a low value and keep their text.

Shader "Painterly/PaintFilter"
{
    Properties
    {
        _Radius ("Stroke Size (pixels)", Range(0, 8)) = 4
        _Wobble ("Stroke Wobble (pixels)", Range(0, 6)) = 1.5
        _PaperStrength ("Paper Grain", Range(0, 0.5)) = 0.06
        _PaperScale ("Paper Grain Scale", Range(0.25, 8)) = 1
        _Blend ("Effect Blend", Range(0, 1)) = 1
        [NoScaleOffset] _BrushTex ("Brush Texture", 2D) = "gray" {}
        _BrushScreenScale ("Brush Texture Screen Scale", Range(0.25, 6)) = 1.5

        [Header(Stylise)]
        _PixelSize ("Pixel Size (at 1080p, 1 = off)", Range(1, 16)) = 1
        _Posterize ("Colour Levels (0 = off)", Range(0, 32)) = 0
        _Dither ("Dither", Range(0, 1)) = 0
        _EdgeStrength ("Ink Edges", Range(0, 1)) = 0
        _EdgeThreshold ("Ink Edge Threshold", Range(0.01, 1)) = 0.1
        _EdgeColor ("Ink Colour (multiplied)", Color) = (0.25, 0.2, 0.25, 1)
        _CrispPaint ("Paint Amount On Crisp Detail", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "PainterlyKuwahara"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Radius;
            float _Wobble;
            float _PaperStrength;
            float _PaperScale;
            float _Blend;
            float _BrushScreenScale;
            float _PixelSize;
            float _Posterize;
            float _Dither;
            float _EdgeStrength;
            float _EdgeThreshold;
            float4 _EdgeColor;
            float _CrispPaint;
            TEXTURE2D(_BrushTex); SAMPLER(sampler_BrushTex);

            // Accumulates one Kuwahara quadrant.
            struct Region
            {
                float3 sum;      // HDR colour sum (what we output)
                float3 sumC;     // compressed colour sum   (for variance)
                float3 sumC2;    // compressed colour^2 sum (for variance)
                float  n;
            };

            void AddSample(inout Region r, float3 c, float3 cc)
            {
                r.sum += c; r.sumC += cc; r.sumC2 += cc * cc; r.n += 1.0;
            }

            void PickCalmest(Region r, inout float bestVar, inout float3 bestColor)
            {
                float3 mean = r.sumC / r.n;
                float3 var3 = abs(r.sumC2 / r.n - mean * mean);
                float v = var3.r + var3.g + var3.b;
                if (v < bestVar) { bestVar = v; bestColor = r.sum / r.n; }
            }

            float3 SampleScene(float2 suv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, suv, 0).rgb;
            }

            float CompressedLuma(float2 suv)
            {
                float l = dot(SampleScene(suv), float3(0.2126, 0.7152, 0.0722));
                return l / (1.0 + l);
            }

            // 4x4 ordered dither threshold in 0..1
            float Bayer4(float2 p)
            {
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                int2 q = int2(fmod(p, 4.0));
                return (m[q.y * 4 + q.x] + 0.5) / 16.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                float2 res = _ScaledScreenParams.xy;
                float2 texel = 1.0 / res;
                float4 originalA = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);
                float3 original = originalA.rgb;
                float paintMask = lerp(_CrispPaint, 1.0, saturate(originalA.a));

                // Pixel-art snapping: every pixel inside a block reads the block centre.
                bool pixelate = _PixelSize > 1.01;
                float px = pixelate ? max(1.0, round(_PixelSize * res.y / 1080.0)) : 1.0;
                float2 block = floor(uv * res / px);
                float2 baseUV = pixelate ? (block + 0.5) * px / res : uv;
                float2 stepUV = texel * px;

                // Brush texture mapped in screen pixels (512 px texture).
                float2 brushUV = baseUV * res / (512.0 * _BrushScreenScale);
                float4 brush = SAMPLE_TEXTURE2D_LOD(_BrushTex, sampler_BrushTex, brushUV, 0);

                // Hand-made wobble: nudge where this pixel "looks".
                float2 centerUV = baseUV + (brush.rg - 0.5) * 2.0 * _Wobble * stepUV;

                Region r0 = (Region)0; Region r1 = (Region)0;
                Region r2 = (Region)0; Region r3 = (Region)0;

                int radius = (int)round(_Radius);
                [loop] for (int y = -radius; y <= radius; y++)
                {
                    [loop] for (int x = -radius; x <= radius; x++)
                    {
                        float2 suv = centerUV + float2(x, y) * stepUV;
                        float3 c = SampleScene(suv);
                        float3 cc = c / (1.0 + c);     // tame HDR so bright windows don't dominate variance

                        if (x <= 0 && y <= 0) AddSample(r0, c, cc);
                        if (x >= 0 && y <= 0) AddSample(r1, c, cc);
                        if (x <= 0 && y >= 0) AddSample(r2, c, cc);
                        if (x >= 0 && y >= 0) AddSample(r3, c, cc);
                    }
                }

                float bestVar = 1e10;
                float3 painted = SampleScene(baseUV);
                PickCalmest(r0, bestVar, painted);
                PickCalmest(r1, bestVar, painted);
                PickCalmest(r2, bestVar, painted);
                PickCalmest(r3, bestVar, painted);

                // Ink edges: Sobel on luminance, multiplied in with the ink colour.
                if (_EdgeStrength > 0.001)
                {
                    float tl = CompressedLuma(baseUV + float2(-1,  1) * stepUV);
                    float tc = CompressedLuma(baseUV + float2( 0,  1) * stepUV);
                    float tr = CompressedLuma(baseUV + float2( 1,  1) * stepUV);
                    float ml = CompressedLuma(baseUV + float2(-1,  0) * stepUV);
                    float mr = CompressedLuma(baseUV + float2( 1,  0) * stepUV);
                    float bl = CompressedLuma(baseUV + float2(-1, -1) * stepUV);
                    float bc = CompressedLuma(baseUV + float2( 0, -1) * stepUV);
                    float br = CompressedLuma(baseUV + float2( 1, -1) * stepUV);
                    float gx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl);
                    float gy = (tl + 2.0 * tc + tr) - (bl + 2.0 * bc + br);
                    float mag = sqrt(gx * gx + gy * gy);
                    float edge = smoothstep(_EdgeThreshold, _EdgeThreshold * 1.5 + 0.02, mag) * _EdgeStrength;
                    painted = lerp(painted, painted * _EdgeColor.rgb, edge);
                }

                // Paper / canvas grain.
                float paper = SAMPLE_TEXTURE2D_LOD(_BrushTex, sampler_BrushTex, brushUV * 3.1 * _PaperScale, 0).b;
                painted *= 1.0 + (paper - 0.5) * 2.0 * _PaperStrength;

                // Limited colour levels with ordered dither (in a perceptual, HDR-safe space).
                if (_Posterize >= 1.5)
                {
                    float levels = round(_Posterize);
                    float3 v = sqrt(saturate(painted / (1.0 + painted)));
                    float d = (Bayer4(block) - 0.5) * _Dither;
                    v = saturate(floor(v * levels + 0.5 + d) / levels);
                    v = v * v;
                    painted = v / max(1.0 - v, 0.02);
                }

                return half4(lerp(original, max(painted, 0.0), _Blend * paintMask), 1.0);
            }
            ENDHLSL
        }
    }
}
