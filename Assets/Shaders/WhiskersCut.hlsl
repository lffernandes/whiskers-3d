#ifndef WHISKERS_CUT
#define WHISKERS_CUT
// O que sai da frente da Izzy sem meia transparencia (Interior.cs e TopDownCamera.cs):
//   fade: a abertura nasce nela e cresce ate passar da tela (telhado e paredes com ela dentro);
//   cut:  recorte redondo em volta dela, so no que esta entre a camera e ela (casa e arvore que a tapam).
// Tudo e pixel inteiro ou nada: sem ordem de desenho, sem parede fantasma, sem janela boiando.
float4 _CutAt;   // global: xyz = meio do corpo dela, w = raio em metros

void WhiskersCut(float4 sv, half fade, half cut)
{
    if (fade < 0.001h && cut < 0.001h) return;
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
    if (fade > 0.001h) clip(d - fade * 1.5 * lerp(0.6, 1.0, dither));
    // so o que esta do lado da camera: a fachada atras dela fica inteira
    if (cut > 0.001h && dot(ws.xz - _CutAt.xz, -normalize(axis.xz)) > 0.2) clip(d - _CutAt.w * cut / len * lerp(0.86, 1.0, dither));
}
#endif
