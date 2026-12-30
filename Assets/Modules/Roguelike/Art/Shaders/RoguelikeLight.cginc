// Darkness and light spots of a level. Global values come from RoguelikeLevelLighting.
#ifndef ROGUELIKE_LIGHT_INCLUDED
#define ROGUELIKE_LIGHT_INCLUDED

// Same value as in RoguelikeLevelLighting.cs.
#define MAX_LIGHTS 4

half4 _RoguelikeDarkness;
float4 _RoguelikeDistances; // x - fully bright, y - fully dark
float4 _RoguelikeSteps;     // x - number of steps, y - dithering, z - dither pixel size
float4 _RoguelikeLightPositions[MAX_LIGHTS]; // w - radius
float4 _RoguelikeLightColors[MAX_LIGHTS];
float4 _RoguelikeLightAreas[MAX_LIGHTS]; // xy - smallest world x and z, zw - largest

// Ordered 4x4 pattern, values are between 0 and 1.
float GetRoguelikeDither(float2 pixel)
{
    float2 cell = fmod(floor(pixel), 4.0);
    float2 low = fmod(cell, 2.0);
    float2 high = floor(cell * 0.5);
    float coarse = low.x * 2.0 + low.y * 3.0 - 4.0 * low.x * low.y;
    float fine = high.x * 2.0 + high.y * 3.0 - 4.0 * high.x * high.y;
    return (coarse * 4.0 + fine + 0.5) / 16.0;
}

// 1 near the eye, 0 in the darkness, without steps.
float GetRoguelikeBrightness(float3 world)
{
    float range = max(_RoguelikeDistances.y - _RoguelikeDistances.x, 0.001);
    return 1.0 - saturate((distance(world, _WorldSpaceCameraPos) - _RoguelikeDistances.x) / range);
}

// lit - floor position that decides which room the point belongs to.
half3 ApplyRoguelikeLight(half3 albedo, float3 world, float2 lit, float brightness, float2 pixel)
{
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
    float total = max(brightness, saturate(spot));

    float steps = max(_RoguelikeSteps.x, 1.0);
    float dither = lerp(0.5, GetRoguelikeDither(pixel / max(_RoguelikeSteps.z, 1.0)), _RoguelikeSteps.y);
    float stepped = saturate(floor(total * steps + dither) / steps);

    half3 tint = lerp(half3(1, 1, 1), lightColor / max(spot, 0.001), saturate(spot) * 0.7);
    return lerp(_RoguelikeDarkness.rgb, albedo * tint, stepped);
}

#endif
