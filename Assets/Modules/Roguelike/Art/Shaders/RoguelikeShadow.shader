// Half-transparent shadow of an enemy or an item: the floor is seen through it.
Shader "Roguelike/Shadow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Opacity ("Opacity, 1 hides the floor", Range(0, 1)) = 0.5
    }

    SubShader
    {
        // After the floor and before enemies and things.
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+1" "DisableBatching" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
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
            float _Opacity;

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
                half3 lit = ApplyRoguelikeLight(color.rgb, origin, origin.xz, GetRoguelikeBrightness(origin), i.position.xy);
                // Opacity is set for colors as they are seen, blending is linear.
                return half4(lit, 1.0 - pow(1.0 - _Opacity, 2.2));
            }
            ENDCG
        }
    }
}
