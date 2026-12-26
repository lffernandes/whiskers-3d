// Sombreado toon do Whiskers (referencia de estilo: video do rewind02).
// Luz em faixas suaves, sombra colorida (nao cinza), borda de luz, contorno escuro fino,
// e luzes extras (lanterna, postes, janelas) tambem em faixa. Funciona com malha animada.
// Textura pintada procedural opcional (_PaintStrength > 0): ruido suave em espaco de mundo
// varia a cor base como pincelada, sem textura pintada a mao (referencias cozy do Luiz:
// Shallow Pond, GRASS-E, jogo de pesca). Padrao 0 = personagens nao mudam.
Shader "Whiskers/Toon"
{
    Properties
    {
        _BaseMap ("Cor (textura)", 2D) = "white" {}
        _BaseColor ("Cor", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Relevo (normal map)", 2D) = "bump" {}
        _BumpScale ("Forca do relevo", Range(0, 2)) = 0.6
        _ShadowColor ("Cor da sombra", Color) = (0.72, 0.62, 0.78, 1)
        _RampThreshold ("Corte da luz", Range(0, 1)) = 0.5
        _RampSmooth ("Suavidade da faixa", Range(0.001, 0.5)) = 0.06
        _RimStrength ("Borda de luz", Range(0, 1)) = 0.25
        _AmbientStrength ("Luz ambiente", Range(0, 2)) = 0.35
        _PaintStrength ("Textura pintada (forca)", Range(0, 1)) = 0
        _PaintScale ("Textura pintada (escala/m)", Range(0.05, 5)) = 0.8
        _PaintTint ("Textura pintada (tom quente)", Color) = (1, 0.94, 0.86, 1)
        _OutlineColor ("Cor do contorno", Color) = (0.18, 0.11, 0.1, 1)
        _OutlineWidth ("Largura do contorno (m)", Range(0, 0.03)) = 0.006
        [ToggleUI] _OutlineTangent ("Contorno pela normal suavizada (tangente)", Float) = 0
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Recortar pelo alfa (raminhos de folha)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Lados", Float) = 2
        _Fade ("Sombra sumindo (interiores)", Range(0, 1)) = 0
        _See ("Ver atraves (arvores)", Range(0, 1)) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [Header(Detalhe no mundo (ambiente))]
        [Toggle(_WORLD_DETAIL)] _WorldDetail ("Textura pelo mundo", Float) = 0
        [NoScaleOffset] _DetailMap ("Detalhe (0.5 = neutro)", 2D) = "grey" {}
        [NoScaleOffset][Normal] _DetailNormal ("Relevo do detalhe", 2D) = "bump" {}
        _DetailScale ("Repeticoes por metro", Float) = 0.5
        _DetailStrength ("Forca na cor", Range(0, 1)) = 1
        _DetailNormalScale ("Forca do relevo", Range(0, 2)) = 1
        _DetailSwap ("Girar no chao", Float) = 0
        [ToggleUI] _JointShade ("Junta na penumbra (altura no alfa)", Float) = 0
        [Header(Variacao por peca)]
        [NoScaleOffset] _PieceMap ("Pecas (Art/pecas.py)", 2D) = "grey" {}
        _PieceTone ("Variacao de tom", Range(0, 0.4)) = 0
        _PieceCell ("Sorteio novo a cada repeticao (x, y)", Vector) = (1, 1, 0, 0)
        _PieceSize ("Sem mapa: tamanho da variacao (m)", Float) = 0
        [Header(Brilho fosco)]
        _Sheen ("Brilho", Range(0, 0.6)) = 0
        _SheenCut ("Corte do brilho", Range(0.7, 0.995)) = 0.93
        [ToggleUI] _Preso ("Pintura presa a peca (o que se move)", Float) = 0
        [Header(Cabelo (mascara na cor por vertice R))]
        [Toggle(_HAIR)] _Hair ("Brilho de cabelo", Float) = 0
        _HairSpecColor ("Cor do brilho", Color) = (1, 0.86, 0.72, 1)
        _HairSpecCut ("Tamanho do brilho (corte)", Range(0.5, 0.99)) = 0.88
        _HairShadow ("Sombra do cabelo", Color) = (0.62, 0.42, 0.62, 1)
        [Toggle(_VERTEX_COLOR)] _VertexColor ("Cor por vertice (arvores)", Float) = 0
        _Wind ("Vento (arvores, com cor por vertice)", Range(0, 2)) = 0
        [Header(Chao que vira areia)]
        [Toggle(_SAND_BLEND)] _SandBlend ("Misturar areia", Float) = 0
        [NoScaleOffset] _SandMap ("Areia (detalhe)", 2D) = "grey" {}
        _SandColor ("Cor da areia", Color) = (0.92, 0.85, 0.69, 1)
        _SandScale ("Areia: repeticoes por metro", Float) = 0.5
        _WcAmount ("Aquarela (cenario 1, personagem pouco)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _WORLD_DETAIL
            #pragma shader_feature_local_fragment _SAND_BLEND
            #pragma shader_feature_local _VERTEX_COLOR
            #pragma shader_feature_local _HAIR
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Watercolor.hlsl"

            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            TEXTURE2D(_DetailNormal);
            TEXTURE2D(_PieceMap);
            half _Relevo, _Pecas, _BrilhoFosco;   // globais (Look): forca de cada efeito, 0 desliga
            float _PecasSemente;
            TEXTURE2D(_SandMap); SAMPLER(sampler_SandMap);

            // Textura de ambiente pelo mundo (telha, tabua, paralelepipedo...): escala real em qualquer caixa,
            // sem UV. Barato: so a projecao da face dominante (2 leituras), nao as 3 de um triplanar completo.
            // Caixas, telhados e empenas trazem a propria medida (duv.z = 1): a textura acompanha a peca girada ou inclinada, sem esticar.
            void WorldDetail(float3 posWS, float3 duv, half3 T, half3 B, inout half3 albedo, inout half3 N, out half gloss)
            {
                half3 a = abs(N);
                float2 uv;
                half3 tn;
                half k = _DetailNormalScale * _Relevo;
                if (duv.z > 0.5)
                {
                    uv = duv.xy * _DetailScale;
                    tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, uv), k);
                    N = normalize(T * tn.x + B * tn.y + N);
                }
                else if (a.y >= a.x && a.y >= a.z)
                {
                    uv = (_DetailSwap > 0.5h ? posWS.zx : posWS.xz) * _DetailScale;
                    tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, uv), k);
                    N = normalize((_DetailSwap > 0.5h ? half3(tn.y, 0, tn.x) : half3(tn.x, 0, tn.y)) + N);
                }
                else if (a.x >= a.z)
                {
                    uv = posWS.zy * _DetailScale * float2(sign(N.x), 1);
                    tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, uv), k);
                    N = normalize(half3(0, tn.y, tn.x * sign(N.x)) + N);
                }
                else
                {
                    uv = posWS.xy * _DetailScale * float2(-sign(N.z), 1);
                    tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailMap, uv), k);
                    N = normalize(half3(-tn.x * sign(N.z), tn.y, 0) + N);
                }
                half4 d = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uv);
                albedo *= lerp(1.0h, d.rgb * 2.0h, _DetailStrength);
                gloss = saturate(0.4h + (Luminance(d.rgb) - 0.42h) * 5.0h);   // brilho so no alto da peca, nunca na junta
                if (_JointShade > 0.5h) albedo *= lerp(0.78h, 1.08h, d.a);     // o que esta mais baixo (junta, placa afundada) fica na penumbra

                // cada telha, pedra e tabua no seu tom. O mapa diz a peca; a repeticao da textura gira o sorteio
                half tone = _PieceTone * _Pecas;
                if (tone > 0.001h)
                {
                    half4 pc = SAMPLE_TEXTURE2D(_PieceMap, sampler_DetailMap, uv) * 2.0h - 1.0h;
                    float2 cell = floor(uv) * _PieceCell.xy + _PecasSemente;
                    float g = 6.2832 * frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                    half2 r = half2(cos(g), sin(g));
                    albedo *= 1.0h + dot(pc.xy, r) * tone;
                    half warm = dot(pc.zw, r) * tone * 0.35h;
                    albedo *= half3(1.0h + warm, 1.0h, 1.0h - warm);
                }
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float3 duv : TEXCOORD3;    // metros ao longo da peca; z = 1 quando a malha traz (sem o canal vem 0)
                #if defined(_VERTEX_COLOR) || defined(_HAIR)
                half4 color : COLOR;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half fog : TEXCOORD4;
                #if defined(_VERTEX_COLOR) || defined(_HAIR)
                half3 color : TEXCOORD5;   // copa: sombra interna e luz no topo, assadas no Blender
                #endif
                float3 duv : TEXCOORD6;
                float3 paintPos : TEXCOORD7;   // onde a pintura e lida: no mundo, ou na peca (_Preso)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 _Pushers[8];      // global (GrassField): xyz = pes de quem passa (Izzy, gatos), w = raio
            float _PusherCount;
            float4 _Vento;          // global (Wind): x relogio, z forca nas copas, w ligado
            half4 _LuzGente;        // global (GameTime): luz minima dos personagens a noite

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                #if defined(_VERTEX_COLOR)
                if (_Wind > 0.001h)
                {
                    // vento: a arvore inteira balanca devagar (mais no alto), cada uma no seu tempo;
                    // as folhas (alfa 1 no vertice) ainda tremem. Fase pela posicao no mundo: rajada passando pelo campo
                    // (e funciona com lote estatico, que junta as arvores e perde a origem de cada uma). Chao da ilha em y = 0.
                    // shortcut: sombra e profundidade usam a posicao parada (balanco de poucos cm), animar la se aparecer descolado
                    float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                    float hgt = max(0.0, ws.y);
                    float ph = dot(ws.xz, float2(0.13, 0.19));
                    float gust = _Vento.w > 0.5 ? _Vento.z : 1.0;
                    float t = _Vento.w > 0.5 ? _Vento.x : _Time.y;
                    float bend = hgt * hgt / 16.0;
                    float3 off = float3(sin(t * 0.9 + ph) + 0.4 * sin(t * 2.1 + ph * 1.7), 0, 0.6 * cos(t * 0.7 + ph * 1.3)) * 0.07 * bend * gust;
                    off.xz += float2(0.928, 0.371) * max(0.0, gust - 1.0) * 0.045 * bend;   // na rajada a copa tambem cede pro lado do vento
                    off += sin(t * 4.5 + dot(ws, float3(3.1, 2.3, 2.7))) * 0.018 * v.color.a * saturate(hgt / 0.6) * float3(1, 0.5, 1) * gust;
                    // moita e flor abrem quando a Izzy ou um gato passa (igual a grama); so perto do chao e so folha (alfa 1)
                    float low = saturate((1.6 - ws.y) / 0.6) * v.color.a * saturate(hgt / 0.35);
                    for (int k = 0; k < 8; k++)
                    {
                        if (k >= (int)_PusherCount) break;
                        float4 P = _Pushers[k];
                        float2 d = ws.xz - P.xz;
                        float dist = max(length(d), 1e-3);
                        float pk = saturate(1.0 - dist / (P.w + 0.35)) * low;
                        off.xz += d / dist * pk * 0.28;
                        off.y -= pk * 0.1;
                    }
                    v.positionOS.xyz += mul((float3x3)GetWorldToObjectMatrix(), off * _Wind);
                }
                #endif
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                #if defined(_VERTEX_COLOR) || defined(_HAIR)
                o.color = v.color.rgb;
                #endif
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.duv = v.duv;
                float4x4 m = GetObjectToWorldMatrix();
                o.paintPos = _Preso > 0.5h ? v.positionOS.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)) : p.positionWS;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Ruido de valor 3D (hash + interpolacao suave): pincelada macia, sem textura.
            // Em espaco de mundo pra nao depender de UV (caixa de greybox nao tem UV util)
            // e nao esticar em parede alta.
            float PaintHash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float PaintNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(PaintHash(i), PaintHash(i + float3(1,0,0)), f.x),
                         lerp(PaintHash(i + float3(0,1,0)), PaintHash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(PaintHash(i + float3(0,0,1)), PaintHash(i + float3(1,0,1)), f.x),
                         lerp(PaintHash(i + float3(0,1,1)), PaintHash(i + float3(1,1,1)), f.x), f.y),
                    f.z);
            }

            // Duas oitavas: mancha grande de cor + grao fino de pincel.
            half PaintedVariation(float3 positionWS)
            {
                float3 p = positionWS * _PaintScale;
                return (half)(PaintNoise(p) * 0.65 + PaintNoise(p * 3.1 + 7.3) * 0.35);
            }

            // Faixa toon: luz vira degrau suave; sombra e cor (lilas quente), nao preto.
            half Band(half ndl)
            {
                return smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl * 0.5h + 0.5h);
            }

            half SheenBand(half3 N, half3 L, half3 V)
            {
                half nh = saturate(dot(N, normalize(L + V)));
                return smoothstep(_SheenCut - 0.05h, min(_SheenCut + 0.05h, 1.0h), nh);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #if defined(_ALPHATEST_ON)
                clip(tex.a - _Cutoff);
                #endif
                half3 albedo = tex.rgb * _BaseColor.rgb;
                #if defined(_VERTEX_COLOR)
                albedo *= i.color * 2.0h;   // 0.5 = neutro (cinza no Blender)
                #endif

                // Pincelada procedural: varia brilho e puxa pro tom quente nas manchas,
                // mantendo a cor base (paleta nao muda). Forca 0 = desligado.
                if (_PaintStrength > 0.001h)
                {
                    half paint = PaintedVariation(i.paintPos);
                    half3 painted = albedo * _PaintTint.rgb * (0.82h + 0.36h * paint);
                    albedo = lerp(albedo, painted, _PaintStrength);
                }

                half3 nTS = SampleNormal(i.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
                half3 bit = i.tangentWS.w * cross(i.normalWS, i.tangentWS.xyz);
                half3 N = normalize(TransformTangentToWorld(nTS, half3x3(i.tangentWS.xyz, bit, i.normalWS)));
                #if defined(_SAND_BLEND)
                half3 sandAlb = _SandColor.rgb * SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, i.positionWS.xz * _SandScale).rgb * 2.0h;
                #endif
                if (_PieceSize > 0.01)   // copa, moita, vaso: cada um puxa um pouco pra um lado (muda devagar pelo mundo, vizinhos saem diferentes)
                {
                    float3 q = i.positionWS / _PieceSize + _PecasSemente; q.y *= 0.35;
                    half v = (half)PaintNoise(q) * 2.0h - 1.0h, w = (half)PaintNoise(q * 1.7 + 19.1) * 2.0h - 1.0h, tone = _PieceTone * _Pecas;
                    albedo *= (1.0h + v * tone) * half3(1.0h + w * tone * 0.6h, 1.0h, 1.0h - w * tone * 0.4h);
                }
                half gloss = 1.0h;
                #if defined(_WORLD_DETAIL)
                if (_Preso > 0.5h)
                {
                    float3x3 m = (float3x3)GetObjectToWorldMatrix();
                    half3 n = normalize(mul(N, m)), nt = normalize(mul(i.tangentWS.xyz, m)), nb = normalize(mul(bit, m));
                    WorldDetail(i.paintPos, i.duv, nt, nb, albedo, n, gloss);
                    N = normalize(mul(m, n));
                }
                else WorldDetail(i.positionWS, i.duv, i.tangentWS.xyz, bit, albedo, N, gloss);
                #endif
                half wc = (half)_Watercolor * _WcAmount;
                half wash = 0.5h;
                if (wc > 0.001h)
                {
                    wash = WcWash(i.paintPos);
                    albedo = WcAlbedo(albedo, i.paintPos, wash, wc);
                }
                half ambient = _AmbientStrength;
                #if defined(_SAND_BLEND)
                {
                    // grama -> areia por manchas: areia salpicada no comeco, vai juntando ate cobrir tudo
                    float2 q = i.positionWS.xz;
                    half n = (half)(0.55 * PaintNoise(float3(q.x * 1.1, 0.5, q.y * 1.1)) + 0.3 * PaintNoise(float3(q.x * 3.7, 2.5, q.y * 3.7)) + 0.15 * PaintNoise(float3(q.x * 11.0, 4.5, q.y * 11.0)));
                    half w = saturate(i.uv.x);
                    half s = smoothstep(n - 0.04h, n + 0.04h, w * 1.25h - 0.12h);
                    albedo = lerp(albedo, sandAlb, s);
                    N = normalize(lerp(N, i.normalWS, s));   // areia sem o relevo da grama
                    ambient = lerp(ambient, 0.8h, s);          // areia em cima da calcada com a mesma luz do chao da praia
                }
                #endif
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                // aquarela: a mancha entorta a borda da sombra (tinta que escorre, nao regua)
                half bleed = (wash - 0.5h) * wc;
                half shadow = smoothstep(0.15h, 0.85h, mainLight.shadowAttenuation + bleed * 0.3h);   // sombra projetada tambem em faixa; mais estreita que isso apaga sombra fina (haste de poste) e faz a borda tremer
                half lit = Band(dot(N, mainLight.direction) + bleed * 0.35h) * shadow * mainLight.distanceAttenuation;
                half3 color = albedo * lerp(_ShadowColor.rgb * ShadeLight(mainLight.color, _WcAmount < 0.01h ? 0.0h : 1.0h), mainLight.color, lit);   // personagem (_WcAmount 0) fica como esta

                // Luz ambiente do ceu (acompanha o ciclo do dia).
                color += albedo * SampleSH(N) * ambient;

                // Borda de luz suave no lado iluminado (silhueta legivel de cima).
                half rim = pow(1.0h - saturate(dot(N, V)), 4.0h) * _RimStrength;
                color += rim * mainLight.color * lit;

                #if defined(_HAIR)
                {
                    // Cabelo toon: sombra puxada pro roxo + brilho em faixa que acompanha a luz,
                    // quebrado pelo relevo dos fios (normal map) = anel de brilho pintado.
                    half hair = i.color.r;
                    half3 hs = albedo * mainLight.color * lerp(_HairShadow.rgb, 1.0h, lit) + albedo * SampleSH(N) * ambient;
                    half nh = dot(N, normalize(mainLight.direction + V));
                    half spec = smoothstep(_HairSpecCut - 0.015h, _HairSpecCut + 0.015h, nh) * lit;
                    hs += _HairSpecColor.rgb * mainLight.color * spec * 0.55h;
                    hs += rim * mainLight.color * lit * 0.8h;   // borda clara contra o fundo
                    color = lerp(color, hs, hair);
                }
                #endif

                // brilho fosco: mancha larga e macia de cor da luz, so em metal, louca e azulejo (_Sheen 0 = nada)
                half sheen = _Sheen * _BrilhoFosco * gloss;
                if (sheen > 0.001h) color += SheenBand(N, mainLight.direction, V) * sheen * lit * mainLight.color;

                half3 extra = 0;   // luzes praticas
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    half a = min(l.distanceAttenuation, 1.0h) * l.shadowAttenuation;   // a menos de 1 m nao cresce mais: a chapa colada na lampada chegava a 9000 e o bloom virava bola
                    // Mesma intensidade do Lit (lanterna/postes calibrados nele), so a face vira degrau.
                    half band = smoothstep(0.0h, 0.15h, dot(N, l.direction));
                    extra += albedo * l.color * a * band;
                    if (sheen > 0.001h) extra += SheenBand(N, l.direction, V) * sheen * min(a, 0.35h) * l.color * band;
                LIGHT_LOOP_END
                #endif
                // a lanterna na mao dela estourava casaco e rosto: em personagem a luz pratica soma no maximo a cor dele
                if (_WcAmount < 0.01h) { half m = max(extra.r, max(extra.g, extra.b)) / max(max(albedo.r, max(albedo.g, albedo.b)), 0.02h); extra /= max(1.0h, m / 0.85h); }
                color += extra;

                // noite: quem importa nunca some. So personagem (_WcAmount 0); o volume continua, mais claro de frente pra camera
                if (_WcAmount < 0.01h) color = max(color, albedo * _LuzGente.rgb * (0.62h + 0.38h * saturate(dot(N, V))));

                if (wc > 0.001h) color = WcFinish(color, i.paintPos, lit, wc);
                color = MixFog(color, i.fog);
                return half4(color, 1.0h - _See);
            }
            ENDHLSL
        }

        // Contorno: casca invertida empurrada pela normal (estilo do video de referencia).
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "ToonInput.hlsl"
            #include "Watercolor.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                // pelo menos ~1 px de tela: com a camera alta, a largura em metros ficava abaixo de 1 px e o contorno piscava
                float pixelWorld = 2.0 * distance(ws, _WorldSpaceCameraPos) / (UNITY_MATRIX_P._m11 * _ScreenParams.y);
                // personagem facetado: normal suavizada guardada no tangente (SmoothOutlineNormals.cs), sem fresta entre faces
                float3 nOS = _OutlineTangent > 0.5 ? v.tangentOS.xyz : v.normalOS;
                ws += normalize(TransformObjectToWorldNormal(nOS)) * max(_OutlineWidth, pixelWorld);
                o.positionCS = TransformWorldToHClip(ws);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(_OutlineWidth - 1e-5);
                clip(0.001h - _See);   // sem contorno no que esta translucido
                return half4(MixFog(WcOutline(_OutlineColor.rgb, _BaseColor.rgb, (half)_Watercolor * _WcAmount), i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local _ALPHATEST_ON
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            // telhado saindo: a sombra dele rareia aos poucos, em vez de a luz entrar de um golpe
            half4 ShadowFragment(Varyings i) : SV_TARGET { clip(InterleavedGradientNoise(i.positionCS.xy, 0) - _Fade); return ShadowPassFragment(i); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "ToonInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
