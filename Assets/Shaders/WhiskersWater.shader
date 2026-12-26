// Agua da ilha da cidade (sem transparencia, barata pro celular): raso claro junto a praia indo pro fundo,
// faixas de brilho que andam e espuma que vai e volta na beira. uv.y = 0 na beira, 1 em mar aberto.
// A neblina (cor do ceu clareada) faz o mar sumir num horizonte suave.
Shader "Whiskers/Water"
{
    Properties
    {
        _Shallow ("Raso", Color) = (0.55, 0.85, 0.86, 1)
        _Deep ("Fundo", Color) = (0.27, 0.55, 0.72, 1)
        _Foam ("Espuma", Color) = (0.97, 0.97, 0.93, 1)
        _Sparkle ("Brilho", Range(0, 0.3)) = 0.09
        _Speed ("Velocidade", Float) = 1
        _Width ("Largura do raso (m)", Float) = 15.3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Mar.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam;
                half _Sparkle, _Speed;
                float _Width;
            CBUFFER_END
            float4 _SkyTop, _SkyHorizon, _SkySunDir;   // globais do ceu (GameTime): o mar reflete o ceu que se ve
            half _FundoMar;   // global (Look): areia desenhada no raso, 0 desliga
            float4 _Farol, _FarolGiro;   // posicao da lanterna; direcao xz do feixe e aceso (w)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            // bolhas: ruido celular 2D (distancia ao ponto mais perto), barato (3x3)
            float2 Hash2(float2 c) { c = float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3))); return frac(sin(c) * 43758.5453); }
            float Cells(float2 q)
            {
                float2 c = floor(q), f = frac(q);
                float d = 8.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        d = min(d, length(o + Hash2(c + o) - f));
                    }
                return d;
            }

            // F2 - F1 do ruido celular: perto de 0 nas bordas entre celulas (linhas da superficie)
            float CellEdge(float2 q)
            {
                float2 c = floor(q), f = frac(q);
                float d1 = 8.0, d2 = 8.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y);
                        float d = length(o + Hash2(c + o) - f);
                        if (d < d1) { d2 = d1; d1 = d; } else d2 = min(d2, d);
                    }
                return d2 - d1;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _Speed;
                float dm = MarPraia(ws.xz);
                ws.y += MarMarola(ws.xz, dm, t) + MarOnda(ws.xz, dm).z;   // marola parada na beira, onda longa em mar aberto
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                return o;
            }

            // ondas de verdade: soma de ondas em direcoes diferentes, so a inclinacao (vira normal pra luz)
            float2 WaveSlope(float2 q, float t)
            {
                float2 g = 0;
                const float4 W[6] = {   // dir.xy, freq, amp*freq
                    float4(0.80, 0.60, 1.30, 0.13), float4(-0.45, 0.89, 1.70, 0.12), float4(0.20, -0.98, 2.30, 0.11),
                    float4(0.96, -0.28, 3.10, 0.10), float4(-0.70, -0.71, 4.20, 0.09), float4(0.31, 0.95, 5.50, 0.08) };   // marola de 1 a 5 m
                [unroll] for (int k = 0; k < 6; k++)
                {
                    float ph = dot(W[k].xy, q) * W[k].z + t * (0.9 + 0.35 * k);
                    g += W[k].xy * cos(ph) * W[k].w;
                }
                return g;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 p = i.positionWS;
                float dm = i.uv.y * _Width;                  // metros ate a praia
                float far = distance(p.xz, _WorldSpaceCameraPos.xz);
                float3 swell = MarOnda(p.xz, MarPraia(p.xz));
                float along = sin(p.x * 0.11 + p.z * 0.07) + sin(p.x * 0.05 - p.z * 0.13) * 0.7;

                // cor por fundura, com manchas largas de fundo (pedra/alga) pra o mar nao ser um bloco so
                half depth = smoothstep(0.0, 0.85, i.uv.y);
                half patches = 0.5 + 0.5 * sin(p.x * 0.045 + sin(p.z * 0.06) * 2.0) * sin(p.z * 0.05 + sin(p.x * 0.03) * 1.5);
                half3 col = lerp(_Shallow.rgb, _Deep.rgb, saturate(depth + (patches - 0.5) * 0.25));
                // rajada: manchas de agua arrepiada, mais escura, correndo com o vento; crista mais clara e vale mais fundo
                float gust = smoothstep(0.35, 0.9, sin(p.x * 0.031 - t * 0.21 + sin(p.z * 0.043) * 1.6) * sin(p.z * 0.037 - t * 0.33 + sin(p.x * 0.027) * 1.9)) * smoothstep(12.0, 40.0, dm);
                col *= 1.0 - gust * 0.14;
                col = lerp(col, _Shallow.rgb, saturate(swell.z * 1.3) * 0.5);
                col *= 1.0 + min(swell.z, 0.0) * 0.45;
                // bem na beira da pra ver a areia por baixo
                col = lerp(half3(0.93, 0.86, 0.66), col, smoothstep(0.0, 2.2, dm) * 0.55 + 0.45);

                // relevo das ondas: perto da praia elas viram frentes que andam pra areia
                float2 slope = WaveSlope(p.xz, t);
                // marolinha fina por cima (some de longe: vira chiado)
                float fine = 1.0 - smoothstep(25.0, 70.0, distance(p, GetCameraPositionWS()));
                slope += (float2(cos(dot(p.xz, float2(6.1, 2.3)) + t * 2.6), cos(dot(p.xz, float2(-2.7, 5.9)) + t * 2.2)) * float2(0.05, 0.05)
                       + float2(sin(dot(p.xz, float2(3.3, -7.7)) - t * 3.1), sin(dot(p.xz, float2(8.9, 1.7)) + t * 2.9)) * 0.035) * fine;
                float front = dm * 0.42 + t * 0.55 + along * 0.35;      // mesmo ritmo das cristas
                float c = frac(front);
                float near = 1.0 - smoothstep(1.0, 7.0, dm);
                // perfil da frente: sobe devagar e cai de uma vez (lado da praia mais inclinado)
                slope *= 1.0 - near * 0.5;
                slope *= 1.0 + gust * 0.7;
                slope *= lerp(1.0, 0.45, smoothstep(60.0, 260.0, far));   // de longe as ondas curtas somem na media
                slope += swell.xy * 1.5;
                half3 N = normalize(half3(-slope.x, 1.0, -slope.y));

                // fundo desenhado no raso: riscas da areia e seixos, entortados pela onda que passa por cima (sem copiar a tela)
                half raso = smoothstep(0.25, 0.9, dm) * (1.0 - smoothstep(1.8, 4.2, dm)) * fine * _FundoMar;
                if (raso > 0.01h)
                {
                    float2 b = p.xz + slope * 0.5;
                    float risca = sin((dm + dot(slope, float2(0.35, 0.35))) * 10.0 + sin(b.x * 1.3 + b.y * 0.9) * 1.3 + sin(b.x * 0.7 - b.y * 1.9));
                    col = lerp(col, col * half3(0.86, 0.85, 0.90), smoothstep(0.2, 0.85, risca) * raso * 0.75h);
                    col += smoothstep(0.55, 1.0, -risca) * raso * 0.03h;
                    float2 g = floor(b * 1.4); float sorte = frac(sin(dot(g, float2(41.3, 289.1))) * 43758.5);
                    float2 miolo = (g + 0.3 + 0.4 * float2(sorte, frac(sorte * 7.7))) / 1.4;
                    half seixo = (1.0 - smoothstep(0.05 + 0.05 * frac(sorte * 3.1), 0.09 + 0.06 * frac(sorte * 3.1), length((b - miolo) * float2(1.0, 1.35)))) * step(0.72, sorte);
                    col = lerp(col, col * lerp(half3(0.66, 0.62, 0.70), half3(0.84, 0.76, 0.70), frac(sorte * 5.3)), seixo * raso);
                }

                Light L = GetMainLight();
                half3 V = GetWorldSpaceNormalizeViewDir(p);
                half ndl = saturate(dot(N, L.direction));
                // luz da marola relativa ao mar liso: a hora do sol nao vira manchas grandes
                half band = saturate(0.5 + (ndl - saturate(L.direction.y)) * 5.0);
                half face = smoothstep(0.55, 0.85, c) * (1.0 - smoothstep(0.85, 0.9, c)) * near;   // face da onda que vem
                // a agua guarda a cor dela: so parte do tom do sol entra (laranja puro no turquesa dava verde sujo)
                half lum = dot(L.color, half3(0.3, 0.59, 0.11));
                half3 sunC = lerp(L.color, half3(lum, lum, lum * 1.08), 0.65);
                half3 lit = col * (sunC * (0.86 + 0.2 * band) + SampleSH(half3(0, 1, 0)) * 0.3);
                lit = lerp(lit, lit * 1.18 + 0.04, face * 0.6);
                lit *= 1.0 - near * smoothstep(0.88, 1.0, c) * 0.12;  // vale logo atras da crista, mais escuro

                // reflexo do ceu nas beiradas das ondas (fresnel) e brilho do sol em pontinhos
                // normal mansa e nunca de costas pra camera: a face de tras da onda virava borrao branco
                half3 Nr = normalize(half3(-slope.x * 0.45, 1.0, -slope.y * 0.45));
                half fres = pow(1.0 - max(dot(Nr, V), 0.12), 4.0);
                float3 R = reflect(-V, Nr); R.y = max(R.y, 0.12);
                half3 sky = lerp(_SkyHorizon.rgb, _SkyTop.rgb, smoothstep(0.0, 0.45, R.y));
                lit = lerp(lit, sky, fres * lerp(0.5, 0.4, _SkySunDir.w));
                // estrada de luz: o sol baixo (ou a lua) se parte em riscas de brilho ate a camera
                float3 sunDir = normalize(_SkySunDir.xyz);
                half low = 1.0 - smoothstep(0.35, 0.8, sunDir.y);
                half road = smoothstep(0.86, 0.975, dot(normalize(float3(R.x, R.y * 0.6, R.z)), normalize(float3(sunDir.x, sunDir.y * 0.6, sunDir.z))));
                half chop = smoothstep(0.1, 0.5, sin(dot(p.xz, float2(1.9, 2.7)) + t * 2.1) * sin(dot(p.xz, float2(-2.3, 1.6)) - t * 1.7) + slope.x * 1.5);
                lit += L.color * road * low * lerp(1.0, chop, 0.75) * smoothstep(8.0, 30.0, dm) * lerp(0.55, 1.1, _SkySunDir.w);
                half3 H = normalize(L.direction + V);
                
                half spec = step(0.965, dot(N, H)) * step(Cells(p.xz * 3.2 + float2(t * 0.2, -t * 0.15)), 0.085) * step(0.35, sin(p.x * 2.1 + t * 2.6) * sin(p.z * 1.7 - t * 2.1)) * step(3.0, dm);   // faiscas soltas que piscam: cheio virava mancha de tinta branca
                lit += spec * L.color * (0.35 + _Sparkle * 3.0);

                half renda = 0;
                // linhas toon da superficie: rede que se deforma e anda (estilo mar desenhado)
                {
                    float2 q = p.xz * 0.6;
                    q += float2(sin(q.y * 1.7 + t * 0.7) + 0.5 * sin(q.y * 3.9 - t * 1.1), cos(q.x * 1.5 + t * 0.6) + 0.5 * cos(q.x * 4.3 + t * 0.9)) * 0.28;   // curva as linhas: sem cara de vidro trincado
                    q += float2(t * 0.05, t * 0.03);
                    float e = CellEdge(q);
                    half lineK = 1.0 - smoothstep(0.012, 0.045, e);
                    lineK *= 0.5 + 0.5 * sin(q.x * 2.3 + q.y * 1.7 + t * 1.3);           // linhas aparecem e somem aos pedacos
                    lineK *= smoothstep(0.6, 2.0, dm) * (1.0 - smoothstep(6.0, 14.0, dm)) * fine;                            // nao em cima da espuma nem no horizonte
                    lit = lerp(lit, lit * 1.12 + 0.07 * L.color, lineK * 0.6);
                    // renda de espuma que se abre no alto da onda e se desfaz descendo
                    float alta = smoothstep(0.17, 0.36, swell.z + (sin(q.x * 1.9 + t * 0.5) + sin(q.y * 2.7 - t * 0.4)) * 0.035);
                    renda = (1.0 - smoothstep(0.02 + 0.07 * alta, 0.05 + 0.13 * alta, e)) * alta * (1.0 - smoothstep(45.0, 80.0, far)) * 0.75;
                }

                // causticas no raso: rede de luz que dança no fundo
                if (dm < 5.0)
                {
                    float c1 = Cells(p.xz * 2.4 + float2(t * 0.17, t * 0.11));
                    float c2 = Cells(p.xz * 2.4 * 1.13 - float2(t * 0.13, -t * 0.09) + 7.3);
                    half web = 1.0 - smoothstep(0.02, 0.08, abs(c1 - c2));
                    lit += web * 0.06 * smoothstep(0.2, 0.8, dm) * (1.0 - smoothstep(1.0, 4.0, dm)) * L.color;
                }

                // espuma: so a crista que esta quebrando perto da areia (quebrada em pedacos), e a beira de bolhas
                float crest = smoothstep(0.92, 0.975, c) * (1.0 - smoothstep(0.985, 1.0, c)) * (1.0 - smoothstep(0.8, 3.5, dm));
                float stretch = 0.5 + 0.5 * sin(along * 2.3 + floor(front) * 1.7);       // cada onda quebra num trecho diferente
                crest *= smoothstep(0.35, 0.6, stretch) * step(0.25, Cells(p.xz * 3.0 + float2(t * 0.3, 0)));
                // carneirinhos: espuma curta no alto da onda, onde a rajada passa
                float cap = 0;
                if (dm > 14.0)
                {
                    float2 q = float2(dot(p.xz, float2(0.92, 0.39)), dot(p.xz, float2(-0.39, 0.92)));
                    q.x += sin(q.y * 1.3 + t * 0.4) * 0.35 + sin(q.y * 3.1) * 0.12;                    // risca torta, nunca oval
                    float streak = abs(frac(q.x * 0.16 + t * 0.05) - 0.5) * 2.0;
                    float bits = Cells(float2(q.x * 3.2 + t * 0.5, q.y * 1.1));
                    float where = smoothstep(0.30, 0.6, sin(q.y * 0.55 + floor(q.x * 0.16 + t * 0.05) * 2.4) * 0.5 + 0.5 - (1.0 - gust) * 0.25);
                    cap = step(bits, 0.30 * where * smoothstep(0.80, 0.97, streak)) * smoothstep(0.06, 0.16, swell.z + gust * 0.06) * (1.0 - smoothstep(90.0, 160.0, far)) * smoothstep(28.0, 50.0, far);   // de perto viraria bolacha branca
                }
                float breathe = 0.35 + 0.25 * sin(t * 0.9 + along * 1.7);
                float bub = Cells(p.xz * 4.5 - float2(0, t * 0.2));
                half edge = step(dm, breathe) * step(0.18 + dm * 0.9, bub);
                half foam = max(max(max(crest, edge), cap * 0.8), renda);
                lit = lerp(lit, _Foam.rgb * (L.color * 0.8 + SampleSH(half3(0, 1, 0)) * 0.4), foam);
                lit = MixFog(lit, ComputeFogFactor(TransformWorldToHClip(p).z));

                // farol: faixa do feixe varrendo a agua e reflexo da lanterna quebrado nas ondas (depois da neblina, que apagava tudo)
                if (_FarolGiro.w > 0.5)
                {
                    float2 df = p.xz - _Farol.xz; float lf = max(length(df), 1.0);
                    float varre = pow(abs(dot(df / lf, _FarolGiro.xy)), 260.0) * smoothstep(15.0, 90.0, lf) * exp(-lf / 130.0) * smoothstep(0.012, 0.05, V.y);   // V.y: perto do horizonte a faixa virava um risco reto
                    float2 dc = p.xz - _WorldSpaceCameraPos.xz, fc = _Farol.xz - _WorldSpaceCameraPos.xz;
                    float lc = max(length(dc), 1.0), l0 = max(length(fc), 1.0);
                    float lado = (dc.x * fc.y - dc.y * fc.x) / (lc * l0);
                    // reflexo em cacos soltos: estreito junto do farol, aberto e fraco perto de quem olha; a onda empurra, acende e apaga cada um
                    float perto = 1.0 - smoothstep(12.0, l0 * 0.8, lc);
                    float desvio = lado + dot(swell.xy, float2(fc.y, -fc.x) / l0) * 0.05 * perto + sin(log(lc) * 17.0 - t * 0.5) * 0.004;
                    float larg = lerp(0.009, 0.034, perto);
                    float caco = Cells(float2(desvio * lerp(75.0, 38.0, perto) + 3.7, log(lc) * 26.0 - t * 0.45));
                    float risca = (1.0 - smoothstep(0.16, 0.40, caco)) * smoothstep(-0.16, 0.14, swell.z + sin(log(lc) * 9.0 + t * 0.8) * 0.07);
                    float coluna = exp(-desvio * desvio / (larg * larg)) * step(0.0, dot(dc, fc)) * smoothstep(8.0, 40.0, lc) * (1.0 - smoothstep(l0 - 14.0, l0 - 6.0, lc)) * lerp(1.0, 0.45, perto);
                    float vira = pow(abs(dot(fc / l0, _FarolGiro.xy)), 24.0);
                    lit += half3(1.0, 0.78, 0.46) * (varre * (0.16 + 0.2 * band) * smoothstep(4.0, 60.0, lc) + coluna * risca * (0.11 + 0.15 * vira));
                }
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
}
