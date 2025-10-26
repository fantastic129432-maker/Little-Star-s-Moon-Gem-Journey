// Ê¾Àý Shader ´úÂë
Shader "TextEffect/Text2DOutline"
{
   Properties
   {
       _MainTex ("Main Texture", 2D) = "white" {}
       _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
       _OutlineWidth ("Outline Width", Float) = 1
   }
   SubShader
   {
       Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
       Pass
       {
           CGPROGRAM
           #pragma vertex vert
           #pragma fragment frag
           #include "UnityCG.cginc"
           struct appdata_t
           {
               float4 vertex : POSITION;
               float2 texcoord : TEXCOORD0;
           };
           struct v2f
           {
               float4 vertex : SV_POSITION;
               float2 texcoord : TEXCOORD0;
           };
           sampler2D _MainTex;
           float4 _OutlineColor;
           float _OutlineWidth;
           v2f vert(appdata_t v)
           {
               v2f o;
               o.vertex = UnityObjectToClipPos(v.vertex);
               o.texcoord = v.texcoord;
               return o;
           }
           fixed4 frag(v2f i) : SV_Target
           {
               fixed4 col = tex2D(_MainTex, i.texcoord);
               fixed4 outline = _OutlineColor * step(0.5, length(i.texcoord - 0.5) - _OutlineWidth);
               return col + outline;
           }
           ENDCG
       }
   }
}