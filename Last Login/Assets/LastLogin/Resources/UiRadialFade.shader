// The item viewer's 3D view (Inventory.model, InspectStage's render): its picture fades out
// round its middle into the dimmed room -- a soft round vignette with no corners (user,
// 2026-11-14: the square of the render showed, its edges only faded straight in by RectMask2D's
// softness). Alpha = the colour's alpha x a smoothstep from _Inner to _Outer of the distance from
// the middle (0 middle, 1 the edge's midpoint). In Resources so player builds include it.
Shader "LastLogin/UiRadialFade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Inner ("Fully shown inside", Float) = 0.3
        _Outer ("Gone by", Float) = 0.97
        _Power ("Falloff shape", Float) = 1.6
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
            float4 _MainTex_ST;
            float _Inner, _Outer, _Power;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 local : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.local = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float d = length(i.local - 0.5) * 2.0;
                float k = 1.0 - smoothstep(_Inner, _Outer, d);
                k = pow(saturate(k), _Power);
                return fixed4(c.rgb * i.color.rgb, i.color.a * k);
            }
            ENDCG
        }
    }
}
