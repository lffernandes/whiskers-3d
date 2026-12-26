// Ceu da vila: degrade do horizonte (cor da neblina, emenda com o mar) ate o alto, sol com halo,
// nuvens toon que andam devagar e estrelas de noite. Cores e sol vem do GameTime (globais).
Shader "Whiskers/Sky"
{
    Properties
    {
        _CloudSpeed ("Velocidade das nuvens", Float) = 0.004
        _CloudCover ("Quantidade de nuvens", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _CloudSpeed, _CloudCover;
            float4 _SkyTop, _SkyHorizon, _SkySunColor, _SkySunDir;   // globais (GameTime); _SkySunDir.w = noite (0..1)

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 3.7) * 0.28 + Noise(p * 4.3 + 7.1) * 0.17; }

            // gomos redondos de nuvem (1 no centro do gomo)
            float Puff(float2 q)
            {
                float2 c = floor(q), f = frac(q); float d = 8.0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y); float2 h = float2(Hash(c + o), Hash(c + o + 17.3)); d = min(d, length(o + h * 0.7 + 0.15 - f)); }
                return 1.0 - saturate(d);
            }
            float Cloud(float2 q) { return (Noise(q * 0.75) * 0.7 + Noise(q * 1.7 + 3.7) * 0.3) * 0.72 + Puff(q * 2.2) * 0.22 + Puff(q * 4.6 + 3.1) * 0.06; }

            float3 Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            float Noise3(float3 p) { return (Noise(p.xy + p.z * 0.7) + Noise(p.yz * 1.1 + 5.3) + Noise(p.zx * 0.9 + 9.1)) / 3.0; }

            // Uma leva de estrelas: no maximo uma por cubo, em lugar sorteado na propria direcao do ceu (sem grade vista nem esticar no horizonte).
            // size e o raio em radianos; cada estrela sorteia tamanho, brilho, tom e o ritmo em que cintila.
            float3 Layer(float3 d, float n, float amount, float size, float power, float px)
            {
                float3 c = floor(d * n), h = Hash3(c + n);
                float3 q = normalize(c + 0.12 + 0.76 * h);
                float3 inside = abs(frac(q * n) - 0.5);
                if (any(floor(q * n) != c) || max(inside.x, max(inside.y, inside.z)) > 0.5 - size * n) return 0;   // o centro caiu fora do cubo: apareceria cortada
                float3 g = Hash3(c * 1.7 + 41.0);
                if (g.x > amount) return 0;
                float big = g.y * g.y * g.y, r = size * lerp(0.28, 1.0, big), a = length(d - q);   // quase todas miudas, poucas grandes
                float rr = max(r, px * 0.75), disc = (1.0 - smoothstep(rr - px * 0.75, rr + px * 0.75, a)) * min(1.0, r * r / (rr * rr) * 1.6);
                float halo = exp(-a / (r * 1.1)) * 0.22 * smoothstep(0.35, 1.0, big);
                float blink = 1.0 - 0.28 * g.z * (0.5 + 0.5 * sin(_Time.y * (0.5 + 1.6 * h.x) + h.y * 40.0));
                float3 tint = lerp(float3(1.0, 0.86, 0.68), float3(0.76, 0.86, 1.0), smoothstep(0.15, 0.6, h.z));
                return tint * (disc + halo) * power * lerp(0.14, 1.0, big * 0.65 + g.z * g.z * 0.35) * blink;
            }
            float3 Stars(float3 d)
            {
                float px = max(length(fwidth(d)), 1e-4);
                float crowd = smoothstep(0.36, 0.66, Noise3(d * 3.1 + 2.0));   // regioes cheias e regioes vazias
                float band = exp(-pow(dot(d, normalize(float3(0.55, 0.42, -0.72))) * 4.0, 2.0)) * (0.5 + Noise3(d * 7.0));   // faixa mais povoada cruzando o ceu
                float k = saturate(0.25 + crowd * 0.75);
                return Layer(d, 9.0, 0.30 * k + 0.05, 0.0062, 1.15, px) + Layer(d, 21.0, 0.30 * k, 0.0028, 0.8, px)
                     + Layer(d, 47.0, 0.20 * k + 0.32 * band, 0.0014, 0.55, px) + band * float3(0.020, 0.022, 0.040);
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float night = _SkySunDir.w;
                float3 sun = normalize(_SkySunDir.xyz);
                float dusk = (1.0 - smoothstep(0.12, 0.5, sun.y)) * (1.0 - night);
                half3 top = lerp(_SkyTop.rgb, _SkyTop.rgb * half3(0.30, 0.42, 1.25) + half3(0.02, 0.03, 0.12), dusk);   // sol baixo: em cima ja e azul-lilas
                half3 col = lerp(_SkyHorizon.rgb, top, pow(smoothstep(0.0, lerp(0.45, 0.34, dusk), d.y), lerp(lerp(0.8, 0.6, dusk), 0.45, night)));   // de noite escurece logo acima do mar

                // halo e disco do sol (de noite vira a lua, mais fraca e fria)
                float sd = saturate(dot(d, sun));
                col += _SkySunColor.rgb * (pow(sd, 12.0) * 0.25 + pow(sd, 90.0) * 0.35) * (1.0 - night * 0.85);   // halo da lua bem fraco: nao clareia o ceu todo
                col = lerp(col, lerp(half3(1, 0.97, 0.88), half3(0.85, 0.9, 1.0), night), smoothstep(0.9975, 0.9985, sd));

                // fim de tarde: faixa quente encostada no mar, mais forte do lado do sol
                float side = 0.35 + 0.65 * saturate(dot(normalize(d.xz + 1e-4), normalize(sun.xz + 1e-4)) * 0.5 + 0.5);
                col = lerp(col, _SkySunColor.rgb * half3(1.15, 0.95, 0.72), dusk * side * 0.75 * exp(-abs(d.y) * 9.0));

                // cirros: fiapos altos e finos, esticados pelo vento
                float2 ci = d.xz / (d.y + 0.25) * float2(0.7, 2.6) + _Time.y * _CloudSpeed * float2(0.5, 0.1);
                float wisp = smoothstep(0.52, 0.85, Fbm(ci + Noise(ci * 0.6) * 1.4)) * smoothstep(0.10, 0.3, d.y) * (1.0 - smoothstep(0.75, 0.98, d.y));
                col = lerp(col, lerp(half3(1, 1, 1), _SkySunColor.rgb, 0.4 + dusk * 0.4), wisp * lerp(0.24, 0.05, night));

                // estrelas
                if (night > 0.01 && d.y > 0.02) col += Stars(d) * night * smoothstep(0.03, 0.3, d.y) * (1.0 - smoothstep(0.990, 0.9975, sd));   // nao passa na frente da lua

                // nuvens: projetadas num teto, contorno firme (toon), base sombreada
                float2 cp = d.xz / (d.y + 0.12) * 1.4 + _Time.y * _CloudSpeed * float2(1.0, 0.35);
                float n = Cloud(cp);
                float cover = 1.02 - _CloudCover;
                float shape = smoothstep(cover, cover + 0.025, n);
                float shade = smoothstep(cover + 0.02, cover + 0.16, Cloud(cp + float2(0.06, 0.09)));   // lado de baixo mais escuro
                half3 lit = lerp(half3(1, 1, 1), _SkySunColor.rgb, 0.35);
                half3 dark = lerp(_SkyTop.rgb, _SkyHorizon.rgb, 0.5) * 1.05;
                half3 cloud = lerp(lerp(dark, lit, shade), _SkyTop.rgb * 1.5 + _SkySunColor.rgb * 0.05 * shade, night);   // de noite: silhueta pouco mais clara que o ceu, borda tocada pela lua   // de noite: nuvem azulada pela lua
                float fade = smoothstep(0.07, 0.17, d.y) * (1.0 - smoothstep(0.6, 0.9, d.y));   // nuvens baixas: aparecem na faixa vista do pier
                // borda acesa: nuvem na frente do sol ganha um fio de luz
                cloud += _SkySunColor.rgb * (1.0 - smoothstep(cover + 0.03, cover + 0.09, n)) * pow(sd, 6.0) * 0.55 * (1.0 - night);
                col = lerp(col, cloud, shape * fade * lerp(0.95, 0.45, night));
                // cumulos no horizonte: fileira de nuvens gordas la longe, atras das ilhas
                float az = atan2(d.x, d.z) + _Time.y * _CloudSpeed * 0.19;
                float2 ring = float2(sin(az), cos(az)) * 3.2;   // em volta de um circulo: a fileira fecha sem corte atras da camera
                float pile = 0.035 + 0.11 * pow(Noise(ring * 1.3 + 2.0), 2.0) + 0.035 * Noise(ring * 5.0 + 9.0) + 0.014 * Noise(ring * 14.0 + 4.0);
                float bank = smoothstep(pile, pile - 0.006, d.y) * smoothstep(0.42, 0.6, Noise(ring * 0.8 + 6.5) + 0.12);
                half3 puff = lerp(_SkyHorizon.rgb, lerp(lit, _SkyTop.rgb * 1.4, night), smoothstep(0.012, pile + 0.02, d.y) * 0.75);
                col = lerp(col, puff, bank * lerp(0.85, 0.35, night));
                // perto da linha do mar tudo vira a cor da neblina (emenda sem costura com a agua)
                col = lerp(_SkyHorizon.rgb, col, smoothstep(-0.02, 0.06, d.y));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
