// Agua da fonte da praca, no mesmo desenho do mar (WhiskersWater) em escala de tanque.
// _Fluxo 0, espelho: ve o fundo de pedra na beira, turquesa no meio, rede de luz, linhas da superficie, aneis das bicas, espuma de bolhas e reflexo do ceu.
// _Fluxo 1, fio de agua: translucido, acelera e afina na queda, brilho nas bordas. _Fluxo 2, gotas.
Shader "Whiskers/Fountain"
{
    Properties
    {
        _Shallow ("Rasa", Color) = (0.498, 0.863, 0.824, 1)
        _Deep ("Funda", Color) = (0.184, 0.525, 0.690, 1)
        _Foam ("Espuma", Color) = (0.97, 0.97, 0.93, 1)
        _Pedra ("Fundo de pedra", Color) = (0.72, 0.70, 0.66, 1)
        _Fluxo ("0 espelho, 1 fio, 2 gota", Float) = 0
        _Fundura ("Quanto o meio esconde a pedra", Range(0, 1)) = 0.9
        _Centro ("Centro xz, raios da beira", Vector) = (0, 0, 1, 1)
        _Giro ("Cos e sen do giro, raio do miolo", Vector) = (1, 0, 0, 0)
        _Q01 ("Quedas 1 e 2 (xz, xz)", Vector) = (999, 999, 999, 999)
        _Q23 ("Quedas 3 e 4 (xz, xz)", Vector) = (999, 999, 999, 999)
        _Queda ("Topo e pe do fio (y)", Vector) = (1, 0, 0, 0)
        [HideInInspector] _Src ("Src", Float) = 1
        [HideInInspector] _Dst ("Dst", Float) = 0
        [HideInInspector] _ZW ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam, _Pedra;
                float4 _Centro, _Giro, _Q01, _Q23, _Queda;
                half _Fluxo, _Fundura;
            CBUFFER_END
            float4 _SkyTop, _SkyHorizon;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; };

            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS);
                if (_Fluxo > 0.5 && _Fluxo < 1.5)
                {
                    // a queda pulsa e serpenteia: nada na bica, mais perto da agua
                    float k = saturate((_Queda.x - o.ws.y) / max(_Queda.x - _Queda.y, 0.01)), s = sqrt(k), t = _Time.y;
                    o.ws += o.n * 0.0045 * k * (sin(s * 16.0 - t * 13.0 + o.ws.x * 9.0) + 0.6 * sin(s * 27.0 - t * 21.0 + o.ws.z * 11.0));
                    o.ws.xz += float2(sin(t * 3.1 - s * 5.0), cos(t * 2.7 - s * 5.0)) * 0.006 * k;
                }
                o.positionCS = TransformWorldToHClip(o.ws);
                return o;
            }

            float2 Hash2(float2 c) { c = float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3))); return frac(sin(c) * 43758.5453); }
            // ruido celular: distancia ao ponto mais perto (x) e ate a borda da celula (y)
            float2 Cells(float2 q)
            {
                float2 c = floor(q), f = frac(q); float d1 = 8.0, d2 = 8.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 o = float2(x, y); float d = length(o + Hash2(c + o) - f);
                        if (d < d1) { d2 = d1; d1 = d; } else d2 = min(d2, d);
                    }
                return float2(d1, d2 - d1);
            }

            // aneis que nascem na queda e morrem abrindo: inclinacao (xy) e distancia (z)
            float3 Queda(float2 p, float2 q, float t)
            {
                float2 d = p - q; float r = length(d) + 1e-4;
                float morre = exp(-r * 3.4) * smoothstep(0.03, 0.12, r);
                float f = cos(r * 46.0 - t * 8.5) + 0.45 * cos(r * 71.0 - t * 12.0 + 1.3);
                return float3(d / r * f * morre * 0.34, r);
            }

            half4 frag(V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                float t = _Time.y; float3 p = i.ws; float2 w = p.xz;
                half3 W = GetWorldSpaceNormalizeViewDir(p);
                Light L = GetMainLight(TransformWorldToShadowCoord(p));
                half sombra = lerp(0.62, 1.0, L.shadowAttenuation);
                half lum = dot(L.color, half3(0.3, 0.59, 0.11));
                half3 sol = lerp(L.color, half3(lum, lum, lum * 1.08), 0.65) * sombra;   // como no mar: a agua guarda a cor dela
                half3 amb = SampleSH(half3(0, 1, 0));

                // postes, lampadas e luz da feira
                half3 perto = 0; half3 faisca = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                {
                    InputData inputData = (InputData)0; inputData.positionWS = p; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, p);
                        half3 c = l.color * l.distanceAttenuation; perto += c * saturate(l.direction.y * 0.7 + 0.3);
                    LIGHT_LOOP_END
                    perto = perto / (1.0 + dot(perto, half3(0.3, 0.59, 0.11)));   // junto do poste nao estoura
                }
                #endif
                half3 luz = sol * 0.95 + amb * 0.3 + perto * 0.55;

                if (_Fluxo > 1.5)   // gota
                    return half4(MixFog(lerp(_Shallow.rgb, _Foam.rgb, 0.7) * luz, ComputeFogFactor(TransformWorldToHClip(p).z)), 1);

                if (_Fluxo > 0.5)   // fio de agua
                {
                    float k = saturate((_Queda.x - p.y) / max(_Queda.x - _Queda.y, 0.01)), s = sqrt(k);
                    half3 n = normalize(i.n);
                    half beira = 1.0 - saturate(dot(n, W));
                    float lado = dot(n, normalize(cross(W, half3(0, 1, 0)) + 1e-4));     // -1 a 1 de um lado ao outro do fio
                    float2 q = float2(lado * 1.6 + w.x * 3.0, s * 5.5 - t * 4.2);         // esticado e acelerando: a agua cai
                    half veio = 1.0 - smoothstep(0.05, 0.30, Cells(q * float2(1.6, 0.55)).x);
                    half risca = 1.0 - smoothstep(0.02, 0.12, abs(lado + 0.35 + 0.12 * sin(s * 7.0 - t * 5.0)));
                    half3 c = lerp(_Shallow.rgb, half3(0.86, 0.95, 0.94), 0.45 + 0.3 * beira) * luz;
                    c = lerp(c, lerp(_SkyHorizon.rgb, _SkyTop.rgb, 0.4), pow(beira, 2.0) * 0.45);
                    half branco = saturate(veio * 0.55 + risca * 0.7 + smoothstep(0.80, 1.0, k) * 0.55);
                    c = lerp(c, _Foam.rgb * luz * 1.05, branco);
                    half a = saturate(0.34 + beira * 0.38 + branco * 0.55);
                    return half4(MixFog(c, ComputeFogFactor(TransformWorldToHClip(p).z)), a);
                }

                // ---- espelho ----
                float2 d = w - _Centro.xy, e = float2(d.x * _Giro.x - d.y * _Giro.y, d.x * _Giro.y + d.y * _Giro.x);
                float borda = (1.0 - length(e / _Centro.zw)) * min(_Centro.z, _Centro.w);   // metros ate a beira
                float miolo = length(d) - _Giro.z;                                           // metros ate o pedestal
                float beira = _Giro.z > 0.0 ? min(borda, miolo) : borda;

                float3 q0 = Queda(w, _Q01.xy, t), q1 = Queda(w, _Q01.zw, t + 0.7), q2 = Queda(w, _Q23.xy, t + 1.9), q3 = Queda(w, _Q23.zw, t + 3.1);
                float cai = min(min(q0.z, q1.z), min(q2.z, q3.z));
                float2 g = q0.xy + q1.xy + q2.xy + q3.xy;
                // marola miuda cruzada, em quatro direcoes
                g += float2(0.80, 0.60) * cos(dot(w, float2(0.80, 0.60)) * 9.0 + t * 1.7) * 0.050 + float2(-0.45, 0.89) * cos(dot(w, float2(-0.45, 0.89)) * 13.0 + t * 2.1) * 0.045
                   + float2(0.20, -0.98) * cos(dot(w, float2(0.20, -0.98)) * 19.0 + t * 2.6) * 0.035 + float2(-0.92, -0.38) * cos(dot(w, float2(-0.92, -0.38)) * 27.0 + t * 3.3) * 0.028;
                half3 N = normalize(half3(-g.x, 1.0, -g.y));

                // fundo de pedra, torto pela agua, que some com a fundura
                float fundo = saturate(beira / 0.42);
                float2 f = w - W.xz / max(W.y, 0.35) * 0.10 * fundo + g * 0.16;
                float2 laje = Cells(f * 4.3);
                half3 pedra = _Pedra.rgb * (0.80 + 0.22 * Hash2(floor(f * 1.7)).x) * lerp(0.72, 1.0, smoothstep(0.02, 0.09, laje.y));
                half veu = saturate(0.42 + fundo * 0.58) * _Fundura;
                half3 agua = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0.1, 1.0, fundo) * 0.75 * _Fundura);
                half3 col = lerp(pedra * lerp(1.0, _Shallow.rgb, 0.55), agua, veu);

                // rede de luz dancando no fundo
                float2 r = f * 5.2;
                half web = 1.0 - smoothstep(0.02, 0.10, abs(Cells(r + float2(t * 0.34, t * 0.22)).x - Cells(r * 1.13 - float2(t * 0.26, -t * 0.18) + 7.3).x));
                half ndl = saturate(dot(N, L.direction)), faixa = saturate(0.5 + (ndl - saturate(L.direction.y)) * 4.0);
                half3 lit = col * (sol * (0.84 + 0.24 * faixa) + amb * 0.3 + perto * 0.5);
                lit += web * (0.13 * sol + 0.10 * perto) * (1.0 - 0.45 * fundo);

                // ceu nas ondinhas e faiscas soltas que piscam
                half3 Nr = normalize(half3(-g.x * 0.6, 1.0, -g.y * 0.6));
                half fres = pow(1.0 - max(dot(Nr, W), 0.12), 4.0);
                half3 R = reflect(-W, Nr); R.y = max(R.y, 0.12);
                lit = lerp(lit, lerp(_SkyHorizon.rgb, _SkyTop.rgb, smoothstep(0.0, 0.45, R.y)), fres * 0.5);
                half pisca = step(Cells(w * 9.0 + float2(t * 0.3, -t * 0.22)).x, 0.10) * step(0.25, sin(w.x * 7.0 + t * 2.6) * sin(w.y * 6.0 - t * 2.1));
                lit += pisca * step(0.93, dot(N, normalize(L.direction + W))) * L.color * 0.5 * sombra + pisca * perto * 0.35;

                // linhas da superficie, as mesmas do mar
                float2 q = w * 2.6; q += float2(sin(q.y * 1.7 + t * 0.7) + 0.5 * sin(q.y * 3.9 - t * 1.1), cos(q.x * 1.5 + t * 0.6) + 0.5 * cos(q.x * 4.3 + t * 0.9)) * 0.28 + g * 1.2;
                half linha = (1.0 - smoothstep(0.015, 0.06, Cells(q + t * 0.05).y)) * (0.5 + 0.5 * sin(q.x * 2.3 + q.y * 1.7 + t * 1.3)) * smoothstep(0.03, 0.15, beira);
                lit = lerp(lit, lit * 1.14 + 0.08 * luz, linha * 0.65);
                // crista dos aneis das bicas pega luz
                lit += saturate(dot(g, normalize(L.direction.xz + 1e-3)) * 1.6 - 0.12) * 0.30 * luz;

                // espuma: bolhas que fervem onde a bica cai e se desfazem em volta, e um fio de bolhas na beira
                float bolha = Cells(w * 21.0 + float2(sin(t * 1.3), cos(t * 1.1)) * 0.5).x, grao = Cells(w * 11.0 - float2(t * 0.6, t * 0.4)).x;
                float ferve = cai + (grao - 0.45) * 0.09 + 0.012 * sin(t * 7.0 + w.x * 30.0);
                half foam = 1.0 - smoothstep(0.055, 0.085, ferve);
                float solta = 0.50 - max(cai - 0.05, 0.0) * 2.1 + 0.06 * sin(t * 2.3 + w.x * 17.0 + w.y * 13.0);   // bolhas soltas: menores quanto mais longe da bica
                foam = max(foam, (1.0 - smoothstep(solta - 0.05, solta, bolha)) * step(0.05, solta) * 0.85);
                float respira = 0.016 + 0.010 * sin(t * 0.9 + (w.x + w.y) * 3.0);
                foam = max(foam, step(beira, respira) * step(0.22, bolha) * 0.6);
                lit = lerp(lit, _Foam.rgb * (sol * 0.85 + amb * 0.4 + perto * 0.5), foam * 0.92);

                return half4(MixFog(lit, ComputeFogFactor(TransformWorldToHClip(p).z)), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
