// A soft ring of light round something the walk points at (Scripts/Accent.cs): additive, drawn
// after the brush filter, over whatever is in front of it. Brightest just outside the thing itself,
// so the thing stays readable; radial, its edge a little uneven like the lamps'.
Shader "Painterly/Glow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.82, 0.52, 1)
        _Intensity ("Intensity", Float) = 0
        _Inner ("Ring's inner radius (0..1)", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _Inner;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float r = length(i.uv);
                float a = atan2(i.uv.y, i.uv.x);
                r += 0.035 * sin(a * 5.0 + 1.3) + 0.02 * sin(a * 11.0);
                float rise = smoothstep(_Inner * 0.45, _Inner, r);
                float fall = 1.0 - smoothstep(_Inner, 1.0, r);
                float k = rise * fall * fall;
                return half4(_Color.rgb * k * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
