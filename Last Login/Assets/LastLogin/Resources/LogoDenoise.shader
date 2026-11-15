// The Last Login's motion logo has its static baked into the video; this calms it (user,
// 2026-11-13: "dial down on the static ... make them look more consistent"). A UI shader for the
// logo's RawImage (LogoIntro): a 7 x 7 edge-preserving (bilateral) smoothing -- the grain on the
// dark ground averages away, the logo's edges and colours stay sharp; the black a touch deeper. Used while it plays and on
// its held frame (the title), so the two match. In Resources so player builds include it.
Shader "LastLogin/LogoDenoise"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Radius ("Step (texels)", Float) = 2.0
        _Edge ("Edge (keeps differences above this)", Float) = 0.15
        _Black ("Black point (linear)", Float) = 0.0015
        _Strength ("Strength", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST, _MainTex_TexelSize;
            float _Radius, _Edge, _Strength, _Black;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 step = _MainTex_TexelSize.xy * _Radius;
                float3 c0 = tex2D(_MainTex, i.uv).rgb;
                float3 g0 = sqrt(max(c0, 0));                 // compared in a perceptual-ish scale (linear darks are tiny)
                float inv = 1.0 / (2.0 * _Edge * _Edge);
                float3 sum = 0; float wsum = 0;
                [unroll] for (int y = -3; y <= 3; y++)
                [unroll] for (int x = -3; x <= 3; x++)
                {
                    float2 o = float2(x, y);
                    float3 c = tex2D(_MainTex, i.uv + o * step).rgb;
                    float3 d = sqrt(max(c, 0)) - g0;
                    float w = exp(-dot(o, o) / 8.0 - dot(d, d) * inv);
                    sum += c * w; wsum += w;
                }
                float3 r = lerp(c0, sum / wsum, _Strength);
                // the ground a touch deeper: the settled logo (the title) sat on a greyer black than the rest
                r = max(r - _Black * _Strength, 0) / (1 - _Black * _Strength);
                return fixed4(r * i.color.rgb, i.color.a);
            }
            ENDCG
        }
    }
}
