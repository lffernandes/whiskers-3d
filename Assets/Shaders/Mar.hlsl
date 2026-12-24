#ifndef WHISKERS_MAR
#define WHISKERS_MAR
// Ondulacao do mar, a mesma conta do Sea.cs (barcos, boias e golfinhos sobem e descem com a agua que se ve).
// Tres ondas longas: nada na beira da praia, cheias em mar aberto, somem bem longe (la a malha e larga).
float _MarTempo;   // global, mandado pelo Sea
static const float4 MarOndas[3] = { float4(0.92, 0.39, 0.21, 0.90), float4(-0.34, 0.94, 0.33, 1.15), float4(0.71, -0.70, 0.62, 1.70) };   // direcao xz, frequencia, velocidade
static const float2 MarForca[3] = { float2(0.16, 0.0), float2(0.10, 1.3), float2(0.05, 4.1) };                                              // altura (m), fase
float MarAberto(float dm) { return smoothstep(3.0, 45.0, dm) * (1.0 - smoothstep(110.0, 190.0, dm)); }
// xy = inclinacao (dh/dx, dh/dz), z = altura
float3 MarOnda(float2 p, float dm)
{
    float3 r = 0;
    [unroll] for (int i = 0; i < 3; i++)
    {
        float a = dot(p, MarOndas[i].xy) * MarOndas[i].z + _MarTempo * MarOndas[i].w + MarForca[i].y;
        r += float3(MarOndas[i].xy * MarOndas[i].z * cos(a), sin(a)) * MarForca[i].x;
    }
    return r * MarAberto(dm);
}
#endif
