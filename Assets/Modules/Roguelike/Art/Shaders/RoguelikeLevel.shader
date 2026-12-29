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

            // Same value as in RoguelikeLevelLighting.cs.
            #define MAX_LIGHTS 4

            sampler2D _MainTex;
            float _TexelsPerUnit;

            half4 _RoguelikeDarkness;
            float4 _RoguelikeDistances; // x - fully bright, y - fully dark
            float4 _RoguelikeSteps;     // x - number of steps, y - dithering, z - dither pixel size
            float4 _RoguelikeLightPositions[MAX_LIGHTS]; // w - radius
            float4 _RoguelikeLightColors[MAX_LIGHTS];
            float4 _RoguelikeLightAreas[MAX_LIGHTS]; // xy - smallest world x and z, zw - largest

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

            // Ordered 4x4 pattern, values are between 0 and 1.
            float GetDither(float2 pixel)
            {
                float2 cell = fmod(floor(pixel), 4.0);
                float2 low = fmod(cell, 2.0);
                float2 high = floor(cell * 0.5);
                float coarse = low.x * 2.0 + low.y * 3.0 - 4.0 * low.x * low.y;
                float fine = high.x * 2.0 + high.y * 3.0 - 4.0 * high.x * high.y;
                return (coarse * 4.0 + fine + 0.5) / 16.0;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 albedo = tex2D(_MainTex, i.uv).rgb * i.color.rgb;

                // One light value per texel. The shift along the normal keeps rounding stable on the surface itself.
                float3 inside = i.world - i.normal * 0.01;
                float3 world = (floor(inside * _TexelsPerUnit) + 0.5) / _TexelsPerUnit;

                float distanceToEye = distance(world, _WorldSpaceCameraPos);
                float range = max(_RoguelikeDistances.y - _RoguelikeDistances.x, 0.001);
                float brightness = 1.0 - saturate((distanceToEye - _RoguelikeDistances.x) / range);
                brightness *= brightness;

                // The point is moved into the open cell: a wall between two rooms belongs to both.
                float2 lit = i.world.xz + i.normal.xz * 0.05;
                half3 lightColor = 0;
                for (int index = 0; index < MAX_LIGHTS; index++)
                {
                    float radius = max(_RoguelikeLightPositions[index].w, 0.001);
                    float power = 1.0 - saturate(distance(world, _RoguelikeLightPositions[index].xyz) / radius);
                    float4 area = _RoguelikeLightAreas[index];
                    float2 inArea = step(area.xy, lit) * step(lit, area.zw);
                    lightColor += _RoguelikeLightColors[index].rgb * power * power * inArea.x * inArea.y;
                }

                float spot = max(lightColor.r, max(lightColor.g, lightColor.b));
                float total = max(max(brightness, saturate(spot)), i.color.a);

                float steps = max(_RoguelikeSteps.x, 1.0);
                float dither = lerp(0.5, GetDither(i.position.xy / max(_RoguelikeSteps.z, 1.0)), _RoguelikeSteps.y);
                float stepped = saturate(floor(total * steps + dither) / steps);

                half3 tint = lerp(half3(1, 1, 1), lightColor / max(spot, 0.001), saturate(spot) * 0.7);
                return half4(lerp(_RoguelikeDarkness.rgb, albedo * tint, stepped), 1);
            }
            ENDCG
        }
    }
}
