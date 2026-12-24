// Rastro do barco navegando: V de espuma atras da proa (uv.x = -1..1 de lado, uv.y = 0 na proa, 1 no fim do rastro).
// Acompanha a onda do mar: cada ponto sobe com a agua embaixo dele.
Shader "Whiskers/Wake"
{
    Properties
    {
        _Foam ("Espuma", Color) = (0.97, 0.97, 0.93, 1)
        _Speed ("Velocidade", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Mar.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Foam; half _Speed;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fog : TEXCOORD2; };
            float2 Hash2(float2 c) { c = float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3))); return frac(sin(c) * 43758.5453); }
            float Cells(float2 q)
            {
                float2 c = floor(q), f = frac(q); float d = 8.0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y); d = min(d, length(o + Hash2(c + o) - f)); }
                return d;
            }
            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.ws.y = -0.2 + MarOnda(o.ws.xz, 60.0).z + 0.05;   // -0.2 = Sea.Level
                o.positionCS = TransformWorldToHClip(o.ws); o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float x = abs(i.uv.x), y = i.uv.y;
                float2 q = float2(i.ws.x, i.ws.z);
                float bub = Cells(q * 3.4 + t * 0.12), big = Cells(q * 2.1 - t * 0.07);
                float arm = 1.0 - smoothstep(0.05, 0.05 + 0.13 * (1.0 - y * 0.4), abs(x - lerp(0.16, 0.86, y)));    // as duas pernas do V
                float wash = (1.0 - smoothstep(0.10, 0.34, x)) * smoothstep(0.28, 0.42, y);                          // agua revolta atras da popa
                float fade = pow(1.0 - y, 1.3);
                float a = saturate(arm * step(0.16 + y * 0.45, bub) + wash * step(0.2 + y * 0.5, big)) * fade * 0.85;
                Light L = GetMainLight();
                half3 col = _Foam.rgb * (L.color * 0.75 + SampleSH(half3(0, 1, 0)) * 0.45);
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
