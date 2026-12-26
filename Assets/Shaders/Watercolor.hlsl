#ifndef WHISKERS_WATERCOLOR
#define WHISKERS_WATERCOLOR

// Acabamento aquarela (teste 18/12): manchas de pigmento, granulacao, borda de tinta onde a luz vira sombra
// e grao de papel, tudo preso ao mundo (nao a tela: nao vira "vidro sujo" com a camera andando).
// _Watercolor global (0..1) liga tudo; cada material escolhe quanto recebe (cenario 1, personagem pouco).
// shortcut: ruido procedural (4 leituras por pixel); trocar por textura assada se pesar no celular/Switch
float _Watercolor;
half _SombraLilas;   // global (GameTime): 0 = sombra leva a cor do sol, 1 = so a forca dele

// Luz que sobra na sombra. O lilas do material vezes o sol laranja da marrom: aqui entra a mesma forca, sem a cor.
half3 ShadeLight(half3 light, half amount)
{
    return lerp(light, dot(light, half3(0.2126h, 0.7152h, 0.0722h)).xxx, amount * _SombraLilas);
}

float WcHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float WcNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(WcHash(i), WcHash(i + float3(1, 0, 0)), f.x),
                     lerp(WcHash(i + float3(0, 1, 0)), WcHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(WcHash(i + float3(0, 0, 1)), WcHash(i + float3(1, 0, 1)), f.x),
                     lerp(WcHash(i + float3(0, 1, 1)), WcHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// Mancha de tinta (0..1): camadas grandes, mais e menos pigmento.
half WcWash(float3 ws)
{
    return (half)(WcNoise(ws * 0.22) * 0.6 + WcNoise(ws * 0.61 + 13.1) * 0.4);
}

// Cor com pigmento irregular e granulado, levemente menos saturada (tinta diluida).
// Borda molhada: onde uma mancha termina o pigmento seca mais escuro (linha fina e irregular).
half3 WcAlbedo(half3 albedo, float3 ws, half wash, half amount)
{
    half gran = (half)WcNoise(ws * 7.3 + 3.7);
    half wet = saturate(1.0h - abs(wash - 0.55h) * 14.0h);
    half3 w = albedo * lerp(0.74h, 1.18h, wash) * (1.0h - 0.14h * gran) * (1.0h - 0.26h * wet);   // mancha e borda de tinta visiveis
    half l = dot(w, half3(0.3h, 0.59h, 0.11h));
    w = lerp(l.xxx, w, 0.95h);   // quase sem desbotar: cor do jogo continua viva
    return lerp(albedo, w, amount);
}

// Borda da tinta: na passagem luz -> sombra o pigmento acumula (linha mais escura); na luz o papel aparece.
half3 WcFinish(half3 color, float3 ws, half lit, half amount)
{
    half edge = saturate(1.0h - abs(lit * 2.0h - 1.0h));
    edge *= edge;
    half paper = (half)WcNoise(ws * 14.0 + 7.7);
    half3 c = color * (1.0h - 0.3h * edge) * (0.9h + 0.1h * paper);
    // papel so clareia o que ja esta claro: a noite fica escura em vez de cinza
    half bright = saturate(dot(color, half3(0.299h, 0.587h, 0.114h)) * 2.0h);
    c = lerp(c, half3(1.0h, 0.97h, 0.92h), (0.06h + 0.08h * lit) * bright);
    return lerp(color, c, amount);
}

// Contorno do cenario em aquarela: linha da cor do objeto, mais escura, em vez de quase preta.
half3 WcOutline(half3 outline, half3 baseColor, half amount)
{
    // contorno colorido escurece junto com a luz do sol/lua (sem isso brilha mais que a parede a noite)
    half sun = saturate(dot(_MainLightColor.rgb, half3(0.299h, 0.587h, 0.114h)));
    return lerp(outline * sun, baseColor * 0.5h * sun, amount * 0.75h);
}

#endif
