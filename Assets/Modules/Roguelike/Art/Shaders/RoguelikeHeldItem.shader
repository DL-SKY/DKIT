// Picture of an item in a hand. It is always over the level, so walls and doors never cut it, and the darkness does not touch it.
Shader "Roguelike/HeldItem"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "Transparent+100" }
        // The left hand is a mirrored right one.
        Cull Off
        ZTest Always
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            // Set by the sprite renderer: its color and flips work as usual.
            CBUFFER_START(UnityPerDrawSprite)
                fixed4 _RendererColor;
                fixed2 _Flip;
            CBUFFER_END

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(float4(v.vertex.xy * _Flip, v.vertex.z, 1));
                o.uv = v.texcoord.xy;
                o.color = v.color * _RendererColor;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = tex2D(_MainTex, i.uv) * i.color;
                clip(color.a - 0.5);
                return half4(color.rgb, 1);
            }
            ENDCG
        }
    }
}
