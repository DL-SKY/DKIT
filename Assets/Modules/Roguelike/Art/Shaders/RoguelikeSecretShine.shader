// A slanted band of light that runs over a secret wall.
// It only multiplies the already drawn wall, so stone, joints and darkness stay as they are,
// and outside the band not a single pixel changes.
Shader "Roguelike/SecretShine"
{
    Properties
    {
        _Power ("Power: how much brighter the wall gets", Range(0, 0.8)) = 0.2
        _Width ("Band width, 1 is the whole wall", Range(0.05, 1)) = 0.35
        _Slant ("Slant, 0 is upright", Range(0, 1)) = 0.4
        _RunSeconds ("Run time, seconds", Range(0.2, 4)) = 0.8
        _PeriodSeconds ("Period from start to start, seconds", Range(1, 15)) = 4
    }

    SubShader
    {
        // After the walls and before enemies and things.
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+1" "DisableBatching" = "True" }

        // result = wall * (1 + band)
        Blend DstColor One, Zero One
        ZWrite Off
        // The quad lies exactly on the wall.
        Offset -1, -1

        CGINCLUDE
        #include "UnityCG.cginc"

        float _Power;
        float _Width;
        float _Slant;
        float _Progress; // 0 - the band is before the wall, 1 - behind it
        float _Texels;   // pixels of the wall texture along one side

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
            // One value per texel of the wall.
            float2 uv = (floor(i.uv * _Texels) + 0.5) / _Texels;
            float halfWidth = _Width * 0.5;
            float edge = _Slant * 0.5 + halfWidth;
            float center = lerp(-edge, 1.0 + edge, _Progress);
            float offset = abs(uv.x - (uv.y - 0.5) * _Slant - center);
            float band = smoothstep(0.0, 1.0, 1.0 - offset / halfWidth);
            clip(band - 0.0001);

            // Power is set for colors as they are seen, blending is linear: 2.2 is halved between the two passes.
            return half4((pow(1.0 + _Power * band, 1.1) - 1.0).xxx, 0);
        }
        ENDCG

        // Two passes: one can only double the color.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            ENDCG
        }
    }
}
