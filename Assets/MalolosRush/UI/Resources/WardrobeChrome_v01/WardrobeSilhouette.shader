// Locked outfit on the Runner Outfits stage: the live model flattened to one dark colour with a soft blue glowing rim.
Shader "MalolosRush/UI Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture", 2D) = "white" {}
        _Fill("Fill", Color) = (0.02, 0.06, 0.18, 1)
        _Rim("Rim", Color) = (0.36, 0.68, 1, 1)
        _StencilComp("Stencil Comparison", Float) = 8
        _Stencil("Stencil ID", Float) = 0
        _StencilOp("Stencil Operation", Float) = 0
        _StencilWriteMask("Stencil Write Mask", Float) = 255
        _StencilReadMask("Stencil Read Mask", Float) = 255
        _ColorMask("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Fill, _Rim;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float Ring(float2 uv, float radius)
            {
                float2 d = _MainTex_TexelSize.xy * radius;
                float k = 0.7071;
                return (tex2D(_MainTex, uv + d * float2(1, 0)).a + tex2D(_MainTex, uv - d * float2(1, 0)).a
                      + tex2D(_MainTex, uv + d * float2(0, 1)).a + tex2D(_MainTex, uv - d * float2(0, 1)).a
                      + tex2D(_MainTex, uv + d * float2(k, k)).a + tex2D(_MainTex, uv - d * float2(k, k)).a
                      + tex2D(_MainTex, uv + d * float2(k, -k)).a + tex2D(_MainTex, uv - d * float2(k, -k)).a) * 0.125;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a;
                float glow = saturate(Ring(i.uv, 5) * 1.7) * 0.95 + Ring(i.uv, 13) * 0.5;
                fixed4 col = lerp(_Rim, _Fill, a);
                col.a = max(a, saturate(glow)) * i.color.a;
                return col;
            }
            ENDCG
        }
    }
}
