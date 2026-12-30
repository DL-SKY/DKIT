// Flat pixel look: no Unity lights, darkness grows with distance in visible steps.
// Global values come from RoguelikeLevelLighting.
Shader "Roguelike/Level"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _TexelsPerUnit ("Texels per unit", Float) = 24
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "RoguelikeLight.cginc"

            sampler2D _MainTex;
            float _TexelsPerUnit;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR; // a - own light that ignores darkness
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                half4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 albedo = tex2D(_MainTex, i.uv).rgb * i.color.rgb;

                // One light value per texel. The shift along the normal keeps rounding stable on the surface itself.
                float3 inside = i.world - i.normal * 0.01;
                float3 world = (floor(inside * _TexelsPerUnit) + 0.5) / _TexelsPerUnit;

                // The point is moved into the open cell: a wall between two rooms belongs to both.
                float2 lit = i.world.xz + i.normal.xz * 0.05;
                float brightness = GetRoguelikeBrightness(world);
                return half4(ApplyRoguelikeLight(albedo, world, lit, max(brightness * brightness, i.color.a), i.position.xy), 1);
            }
            ENDCG
        }
    }
}
