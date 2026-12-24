#ifndef WHISKERS_CUT
#define WHISKERS_CUT
// O que sai da frente da Izzy sem meia transparencia (Interior.cs e TopDownCamera.cs):
//   fade: a peca inteira se desfaz em manchas (telhado e paredes com ela dentro);
//   cut:  recorte redondo em volta dela, so no que esta entre a camera e ela (casa e arvore que a tapam).
// Tudo e pixel inteiro ou nada: sem ordem de desenho, sem parede fantasma, sem janela boiando.
float4 _CutAt;   // global: xyz = meio do corpo dela, w = raio em metros

float CutNoise(float3 p)
{
    p = sin(p * 2.3 + 1.7 * sin(p.yzx * 1.9)) ;
    return saturate(0.5 + (p.x + p.y + p.z) * 0.2);
}

void WhiskersCut(float4 sv, half fade, half cut)
{
    if (fade < 0.001h && cut < 0.001h) return;
    float dither = InterleavedGradientNoise(sv.xy, 0);
    float3 ws = ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(sv), sv.z, UNITY_MATRIX_I_VP);
    if (fade > 0.001h) clip(lerp(CutNoise(ws), dither, 0.35) * 0.98 + 0.01 - fade);
    if (cut > 0.001h)
    {
        float3 eye = _WorldSpaceCameraPos, axis = _CutAt.xyz - eye, v = ws - eye;
        float len = max(length(axis), 0.01); axis /= len;
        float t = dot(v, axis);
        float3 off = v - axis * t;
        // borda de mancha de tinta, nao de compasso
        float3 right = normalize(cross(float3(0, 1, 0), axis));
        float a = atan2(dot(off, cross(axis, right)), dot(off, right));
        float r = _CutAt.w * cut * t / len * (1.0 + 0.045 * sin(a * 5.0) + 0.03 * sin(a * 8.0 + 1.0));
        // so o que esta do lado da camera: a fachada atras dela fica inteira
        float ahead = dot(ws.xz - _CutAt.xz, -normalize(axis.xz));
        if (ahead > 0.2) clip(length(off) - r * lerp(0.9, 1.0, dither));
    }
}
#endif
