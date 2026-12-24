#ifndef WHISKERS_MAR
#define WHISKERS_MAR
// Ondulacao do mar, a mesma conta do Sea.cs (barcos, boias e golfinhos sobem e descem com a agua que se ve).
// Quatro ondas de 6 a 30 m, de crista fina e vale largo, que chegam em series: nada na beira, abrigadas no pier, cheias em mar aberto.
float _MarTempo;   // globais, mandados pelo Sea
float4 _MarIlha;   // centro (xz) e raios (xz) da ilha
static const float4 MarOndas[4] = { float4(0.92, 0.39, 0.21, 0.90), float4(-0.34, 0.94, 0.33, 1.15), float4(0.71, -0.70, 0.62, 1.70), float4(0.42, 0.91, 0.95, 2.20) };   // direcao xz, frequencia, velocidade
static const float2 MarForca[4] = { float2(0.24, 0.0), float2(0.15, 1.3), float2(0.08, 4.1), float2(0.04, 2.6) };                                                             // altura (m), fase
#define MAR_CRISTA 0.22
// Metros ate a praia (Sea.Shore)
float MarPraia(float2 p)
{
    float2 d = p - _MarIlha.xy; float r = max(length(d), 0.01);
    return _MarIlha.z < 1.0 ? 60.0 : r - r / length(d / _MarIlha.zw);
}
float MarAberto(float dm) { return smoothstep(4.0, 34.0, dm) * (1.0 - smoothstep(110.0, 190.0, dm)); }
float MarSerie(float2 p) { return 0.78 + 0.22 * sin(dot(p, float2(0.021, 0.034)) - _MarTempo * 0.19); }
// xy = inclinacao (dh/dx, dh/dz), z = altura
float3 MarOnda(float2 p, float dm)
{
    float3 r = 0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float a = dot(p, MarOndas[i].xy) * MarOndas[i].z + _MarTempo * MarOndas[i].w + MarForca[i].y;
        r += float3(MarOndas[i].xy * MarOndas[i].z * (cos(a) + 2.0 * MAR_CRISTA * sin(2.0 * a)), sin(a) - MAR_CRISTA * cos(2.0 * a)) * MarForca[i].x;
    }
    return r * MarAberto(dm) * MarSerie(p);
}
// Marola curta, 3 cm, que chega ate perto da praia. t = _Time.y (Sea.Ripple)
float MarMarola(float2 p, float dm, float t) { return sin(p.x * 0.4 + t) * cos(p.y * 0.35 + t * 0.8) * 0.03 * saturate(dm / 15.3 * 4.0); }
#endif
