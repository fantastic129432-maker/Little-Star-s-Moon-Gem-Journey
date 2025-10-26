    Shader "Custom/GlowingOrangeParticle"
    {
        Properties
        {
            _MainTex ("粒子纹理 (带Alpha)", 2D) = "white" {}
            _TintColor ("粒子颜色", Color) = (1,1,1,1)
            _GlowColor ("发光颜色 (橙色)", Color) = (1, 0.5, 0.2, 0.5)
            _GlowPower ("发光强度", Range(0.1, 5)) = 2.0
            _GlowRange ("发光范围", Range(0.1, 2)) = 1.2
        }

        SubShader
        {
            Tags 
            { 
                "Queue"="Transparent" 
                "IgnoreProjector"="True" 
                "RenderType"="Transparent" 
                "PreviewType"="Plane"
                "CanUseSpriteAtlas"="True"
            }

            Cull Off
            Lighting Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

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
                    fixed4 color : COLOR;
                };

                struct v2f
                {
                    float4 vertex : SV_POSITION;
                    float2 texcoord : TEXCOORD0;
                    fixed4 color : COLOR;
                };

                sampler2D _MainTex;
                float4 _MainTex_ST;
                fixed4 _TintColor;
                fixed4 _GlowColor;
                float _GlowPower;
                float _GlowRange;

                v2f vert (appdata_t v)
                {
                    v2f o;
                    o.vertex = UnityObjectToClipPos(v.vertex);
                    o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                    o.color = v.color;
                    return o;
                }

                fixed4 frag (v2f i) : SV_Target
                {
                    // 采样粒子纹理
                    fixed4 col = tex2D(_MainTex, i.texcoord);
                    // 应用粒子颜色和顶点颜色
                    col.rgb *= _TintColor.rgb * i.color.rgb;
                    col.a *= _TintColor.a * i.color.a;

                    // 计算纹理中心到当前像素的距离（用于发光效果）
                    float2 center = float2(0.5, 0.5); // 纹理中心
                    float distanceFromCenter = distance(i.texcoord, center);
                
                    // 计算发光因子 - 中心发光弱，边缘发光强
                    float glowFactor = 1 - saturate(distanceFromCenter * _GlowRange);
                    glowFactor = pow(glowFactor, _GlowPower);

                    // 混合粒子颜色和发光颜色
                    fixed3 finalColor = lerp(col.rgb, _GlowColor.rgb, glowFactor * _GlowColor.a);
                    fixed finalAlpha = col.a + glowFactor * _GlowColor.a;

                    return fixed4(finalColor, finalAlpha);
                }
                ENDCG
            }
        }
        FallBack "Transparent/VertexLit"
    }