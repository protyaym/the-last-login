// Mood values shared by the Painterly shaders. Set globally by LastLogin.PainterlyMood
// (linear colours). All zero = no mood component: Unity's ambient probe is used instead.
#ifndef PAINTERLY_GLOBALS_INCLUDED
#define PAINTERLY_GLOBALS_INCLUDED

float4 _PainterlyAmbientSky;         // interior: up-facing shadows
float4 _PainterlyAmbientEquator;     // interior: walls
float4 _PainterlyAmbientGround;      // interior: down-facing (lamp bounce from the floor)
float4 _PainterlyAmbientSkyExt;      // exterior: dusk sky on roofs and lawn
float4 _PainterlyAmbientEquatorExt;  // exterior: facades
float4 _PainterlyAmbientGroundExt;   // exterior: eaves, porch ceiling (bounce off wet ground)
float4 _PainterlyBasement;           // rgb multiplies the interior ambient below ground, a = blend
float4 _PainterlySkyZenith;
float4 _PainterlySkyHorizon;
float4 _PainterlyFogExt;             // rgb colour, a = max amount
float4 _PainterlyFogExtRange;        // x start, y end (metres)
float4 _PainterlyFogInt;
float4 _PainterlyFogIntRange;
float  _PainterlyWetness;            // 1 in the rain, lower when it has stopped
float  _PainterlyAOStrength;
// Room windows: the imported model's siding runs on behind every pane, so from the street a
// "window" was glass over a wall. Siding (_WindowCut) discards inside these boxes (world AABBs
// from the pane back to the room lining) to open the view into the lit room.
#define PAINTERLY_MAX_WINDOWS 32
float4 _PainterlyWindowMin[PAINTERLY_MAX_WINDOWS];
float4 _PainterlyWindowMax[PAINTERLY_MAX_WINDOWS];
float  _PainterlyWindowCount;
float4 _PainterlyRoomGlow;           // rgb: warm wash on lit room windows seen from outside (0 = lights off)

bool PainterlyInWindow(float3 p)
{
    int n = (int)_PainterlyWindowCount;
    [loop] for (int i = 0; i < n; i++)
        if (all(p >= _PainterlyWindowMin[i].xyz) && all(p <= _PainterlyWindowMax[i].xyz)) return true;
    return false;
}

// Room shadow-fill lifts (art direction per room, e.g. Ren's room is searched for clues):
// interior ambient inside these boxes is multiplied by rgb, fading out over w metres outside.
#define PAINTERLY_MAX_LIFTS 8
float4 _PainterlyLiftMin[PAINTERLY_MAX_LIFTS];
float4 _PainterlyLiftMax[PAINTERLY_MAX_LIFTS];    // w = fade distance
float4 _PainterlyLiftColor[PAINTERLY_MAX_LIFTS];
float  _PainterlyLiftCount;

half3 PainterlyRoomLift(float3 p)
{
    half3 m = half3(1, 1, 1);
    int n = (int)_PainterlyLiftCount;
    [loop] for (int i = 0; i < n; i++)
    {
        float3 d = max(max(_PainterlyLiftMin[i].xyz - p, p - _PainterlyLiftMax[i].xyz), 0.0);
        half w = 1.0h - saturate(length(d) / max(_PainterlyLiftMax[i].w, 1e-3));
        m = max(m, lerp(half3(1, 1, 1), (half3)_PainterlyLiftColor[i].rgb, w));
    }
    return m;
}

#if defined(UNIVERSAL_LIGHTING_INCLUDED)   // needs SampleSH (the glass shader doesn't light)
half3 PainterlyAmbient(half3 n, half ext, float3 p)
{
    float y = p.y;
    half3 sky = lerp(_PainterlyAmbientSky.rgb, _PainterlyAmbientSkyExt.rgb, ext);
    half3 equ = lerp(_PainterlyAmbientEquator.rgb, _PainterlyAmbientEquatorExt.rgb, ext);
    half3 gnd = lerp(_PainterlyAmbientGround.rgb, _PainterlyAmbientGroundExt.rgb, ext);
    if (dot(sky + equ + gnd, half3(1, 1, 1)) < 1e-4h)
        return SampleSH(n);                       // fallback: Unity ambient
    half3 a = lerp(equ, sky, saturate(n.y));
    a = lerp(a, gnd, saturate(-n.y));
    // the cellar (floor -1.85, ceiling under the ground floor at 0.6)
    half cellar = smoothstep(0.25h, -0.35h, (half)y) * (1.0h - ext) * _PainterlyBasement.a;
    a *= lerp(half3(1, 1, 1), _PainterlyBasement.rgb, cellar);
    return a * lerp(half3(1, 1, 1), PainterlyRoomLift(p), 1.0h - ext);
}
#endif

half3 PainterlySkyColor(half3 dir)
{
    return lerp(_PainterlySkyHorizon.rgb, _PainterlySkyZenith.rgb, smoothstep(0.0h, 0.6h, dir.y));
}

half3 PainterlyFog(half3 color, float3 positionWS, half ext)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    float4 c = ext > 0.5h ? _PainterlyFogExt : _PainterlyFogInt;
    float4 r = ext > 0.5h ? _PainterlyFogExtRange : _PainterlyFogIntRange;
    float f = saturate((d - r.x) / max(r.y - r.x, 0.01)) * c.a;
    return lerp(color, c.rgb, f);
}

#endif
