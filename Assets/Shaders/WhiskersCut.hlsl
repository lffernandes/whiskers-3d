#ifndef WHISKERS_CUT
#define WHISKERS_CUT
// Casa se abrindo (Interior.cs): a abertura nasce na Izzy e cresce ate passar da tela.
// Tudo e pixel inteiro ou nada: sem ordem de desenho, sem parede fantasma.
float4 _CutAt;   // global: xyz = meio do corpo dela

void WhiskersCut(float4 sv, half fade)
{
    if (fade < 0.001h) return;
    float dither = InterleavedGradientNoise(sv.xy, 0);
    float3 ws = ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(sv), sv.z, UNITY_MATRIX_I_VP);
    float3 eye = _WorldSpaceCameraPos, axis = _CutAt.xyz - eye, v = ws - eye;
    float len = max(length(axis), 0.01); axis /= len;
    float t = max(dot(v, axis), 0.001);
    float3 off = v - axis * t;
    // borda de mancha de tinta, nao de compasso
    float3 right = normalize(cross(float3(0, 1, 0), axis));
    float a = atan2(dot(off, cross(axis, right)), dot(off, right));
    float wobble = 1.0 + 0.045 * sin(a * 5.0) + 0.03 * sin(a * 8.0 + 1.0);
    float d = length(off) / (t * wobble);   // distancia dela na tela (tangente do angulo)
    // casa se abrindo: nevoa larga na borda; em fade 1 ja passou dos cantos da tela
    clip(d - fade * 1.5 * lerp(0.6, 1.0, dither));
}
#endif
