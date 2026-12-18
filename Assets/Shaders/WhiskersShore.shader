// Vai e vem da onda na areia (Whiskers): faixa fina colada no declive da praia, transparente.
// uv.y = metros a partir da beira da grama-areia (0) descendo pra agua (a linha d'agua fica em _WaterLine).
// A lamina sobe rapido, para e volta devagar; franja de espuma com bolhas na frente; areia molhada escura
// por onde ela passou, secando aos poucos. Sem textura: tudo procedural, barato.
Shader "Whiskers/Shore"
{
    Properties
    {
        _Film ("Lamina d'agua", Color) = (0.62, 0.88, 0.88, 1)
        _Foam ("Espuma", Color) = (0.98, 0.98, 0.95, 1)
        _Wet ("Areia molhada", Color) = (0.55, 0.45, 0.32, 1)
        _WaterLine ("Linha d'agua (m)", Float) = 0.75
        _Reach ("Quanto sobe (m)", Float) = 0.45
        _Speed ("Velocidade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "ShoreForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Film, _Foam, _Wet;
                float _WaterLine, _Reach, _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };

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
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float3 p = i.positionWS;
                float dm = i.uv.y;
                // cada trecho da praia no seu tempo (onda nao chega igual em todo lugar)
                float along = sin(p.x * 0.11 + p.z * 0.07) + sin(p.x * 0.05 - p.z * 0.13) * 0.7;
                float ph = frac(t * 0.11 + along * 0.18);
                // sobe rapido (ate 25% do ciclo), volta devagar
                float e = ph < 0.25 ? sin(ph / 0.25 * 1.5708) : 1.0 - smoothstep(0.25, 1.0, ph);
                float top = _WaterLine - _Reach * (0.75 + 0.25 * sin(along * 2.3 + floor(t * 0.11 + along * 0.18) * 1.7));
                float wig = (Cells(p.xz * 1.3) - 0.5) * 0.06;                   // frente irregular
                float front = lerp(_WaterLine, top, e) + wig;

                half4 o = 0;
                // areia molhada: entre o ponto mais alto que a onda chegou e a frente, secando enquanto ela volta
                float dry = ph < 0.25 ? 0.0 : smoothstep(0.25, 1.0, ph);
                half wet = step(top + wig, dm) * step(dm, _WaterLine + 0.05) * (1.0 - dry * 0.85);
                o = half4(_Wet.rgb, 0.28 * wet);
                // lamina d'agua: da frente ate a linha d'agua, mais fina na ponta
                half film = step(front, dm) * smoothstep(front, front + 0.25, dm);
                o = lerp(o, half4(_Film.rgb, 0.55), film);
                // franja de espuma na frente + bolhas espalhadas na lamina logo atras
                float b = Cells(p.xz * 9.0 + float2(0, t * 0.15));
                half fringe = step(abs(dm - front - 0.03), 0.035) * step(0.12, b);
                half bubbles = step(front, dm) * step(dm, front + 0.3) * step(b, 0.22) * step(0.1, b) * (1.0 - (dm - front) / 0.3);
                half foam = saturate(fringe + bubbles * (0.4 + 0.6 * (1.0 - dry)));
                o = lerp(o, half4(_Foam.rgb, 0.95), foam);
                o.rgb = MixFog(o.rgb, ComputeFogFactor(TransformWorldToHClip(p).z));
                return o;
            }
            ENDHLSL
        }
    }
}
