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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam;
                half _Sparkle, _Speed;
                float _Width;
            CBUFFER_END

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

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y * _Speed;
                ws.y += sin(ws.x * 0.4 + t) * cos(ws.z * 0.35 + t * 0.8) * 0.04 * saturate(v.uv.y * 4);   // ondinha, parada na beira
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 p = i.positionWS;
                half depth = smoothstep(0.0, 0.85, i.uv.y);
                half3 col = lerp(_Shallow.rgb, _Deep.rgb, depth);
                // faixas de brilho (toon: liga/desliga, nada de gradiente)
                float n = sin(p.x * 0.33 + t * 0.7 + sin(p.z * 0.21 + t * 0.4) * 2.2) * sin(p.z * 0.29 - t * 0.55 + sin(p.x * 0.17) * 1.7);
                col += step(0.86, n) * _Sparkle;
                // distancia da praia em metros (o mar aberto, uv.y = 1, fica longe de tudo isso)
                float dm = i.uv.y * _Width;
                float along = sin(p.x * 0.11 + p.z * 0.07) + sin(p.x * 0.05 - p.z * 0.13) * 0.7;
                // cristas chegando: linhas que andam pra praia, quebradas aos pedacos, mais fortes perto da areia
                float c = frac(dm * 0.42 + t * 0.55 + along * 0.35);
                float near = 1.0 - smoothstep(1.5, 6.5, dm);
                float crest = smoothstep(0.93, 0.985, c) * near;
                float holes = Cells(p.xz * 2.2 + float2(t * 0.3, 0));
                crest *= step(0.35 - 0.25 * near, holes);                    // perto da praia a crista e cheia, longe some em pedacos
                col = lerp(col, lerp(_Shallow.rgb, half3(1, 1, 1), 0.35), smoothstep(0.75, 0.93, c) * near * 0.5);   // face da onda mais clara
                // beira: espuma grossa de bolhas que respira com as ondas
                float breathe = 0.35 + 0.25 * sin(t * 0.9 + along * 1.7);
                float bub = Cells(p.xz * 4.5 - float2(0, t * 0.2));
                half edge = step(dm, breathe) * step(0.18 + dm * 0.9, bub);   // fecha perto da areia, abre em bolhas pra fora
                half foam = max(crest, edge);
                col = lerp(col, _Foam.rgb, foam);
                // neblina por pixel: o mar aberto e um quadrado enorme, por vertice ficaria todo enevoado
                return half4(MixFog(col, ComputeFogFactor(TransformWorldToHClip(p).z)), 1);
            }
            ENDHLSL
        }
    }
}
