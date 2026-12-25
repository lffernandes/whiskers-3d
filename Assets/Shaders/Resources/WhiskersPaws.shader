// Pegadas de gato (PawTrail): a patinha e desenhada por conta, sem textura. Miolo escuro e contorno creme: le pela forma
// em piso claro e escuro, de dia e de noite. uv.z = metros ao longo do caminho; o shader decide quais aparecem.
Shader "Whiskers/Paws"
{
    Properties { _Walk("Andado", Float) = 0  _Front("Frente", Float) = 0  _Ahead("Alcance", Float) = 11  _Fade("Aparece", Float) = 0  _Day("Claridade", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Walk, _Front, _Ahead, _Fade, _Day;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }

            float oval(float2 p, float2 c, float2 r, float turn)
            {
                p -= c; float s = sin(turn), k = cos(turn); p = float2(k * p.x - s * p.y, s * p.x + k * p.y);
                return (length(p / r) - 1.0) * min(r.x, r.y);
            }
            float blend(float a, float b, float k) { float h = saturate(0.5 + 0.5 * (b - a) / k); return lerp(b, a, h) - k * h * (1.0 - h); }

            half4 frag(V i) : SV_Target
            {
                float d = i.uv.z - _Walk;
                float born = saturate((_Front - d) / 0.9);   // a onda de nascer sai de perto dela
                float2 p = i.uv.xy / lerp(0.55, 1.0, born * born * (3.0 - 2.0 * born));
                p.x = abs(p.x);
                // almofada de tres lobos e quatro dedos pra frente: patinha de gato, e o rumo le sem cor
                float paw = blend(oval(p, float2(0, -0.30), float2(0.36, 0.30), 0), oval(p, float2(0.25, -0.43), float2(0.20, 0.18), 0), 0.12);
                paw = min(paw, oval(p, float2(0.20, 0.50), float2(0.145, 0.215), 0.12));
                paw = min(paw, oval(p, float2(0.56, 0.17), float2(0.135, 0.20), 0.42));
                float w = max(fwidth(paw), 1e-4);
                float ink = 1.0 - smoothstep(0.12 - w, 0.12 + w, paw), pad = 1.0 - smoothstep(-w, w, paw);
                float a = ink * lerp(0.9, 1.0, pad) * saturate(born * 1.6) * _Fade;
                a *= smoothstep(0.0, 0.7, d) * (1.0 - smoothstep(_Ahead - 3.0, _Ahead, d));
                clip(a - 0.004);
                half3 c = lerp(half3(1.0, 0.93, 0.80) * lerp(0.55, 1.0, _Day), half3(0.135, 0.030, 0.022), pad);
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
