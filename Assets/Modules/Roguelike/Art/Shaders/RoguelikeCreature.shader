// Flat picture of an enemy or an item. The whole picture has one light value and stays readable in the darkness.
Shader "Roguelike/Creature"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _MinBrightness ("Brightness in the darkness", Range(0, 1)) = 0.3
        _Flash ("White flash", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "DisableBatching" = "True" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "RoguelikeLight.cginc"

            sampler2D _MainTex;
            float _MinBrightness;
            float _Flash;

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 color = tex2D(_MainTex, i.uv);
                clip(color.a - 0.5);

                float3 origin = unity_ObjectToWorld._m03_m13_m23;
                float brightness = max(GetRoguelikeBrightness(origin), _MinBrightness);
                half3 lit = ApplyRoguelikeLight(color.rgb, origin, origin.xz, brightness, i.position.xy);
                return half4(lerp(lit, half3(1, 1, 1), _Flash), 1);
            }
            ENDCG
        }
    }
}
