// Rastro do barco navegando: V de espuma atras da proa (uv.x = -1..1 de lado, uv.y = 0 na proa, 1 no fim do rastro).
// Acompanha a onda do mar: cada ponto sobe com a agua embaixo dele.
Shader "Whiskers/Wake"
{
    Properties
    {
        _Foam ("Espuma", Color) = (0.97, 0.97, 0.93, 1)
        _Speed ("Velocidade", Float) = 1
        _Praia ("Metros ate a praia", Float) = 60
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
                half4 _Foam; half _Speed; float _Praia;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 os : TEXCOORD3; float3 ws : TEXCOORD1; float fog : TEXCOORD2; };
            float2 Hash2(float2 c) { c = float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3))); return frac(sin(c) * 43758.5453); }
            float Noise(float2 q) { float2 c = floor(q), f = frac(q); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(Hash2(c).x, Hash2(c + float2(1, 0)).x, f.x), lerp(Hash2(c + float2(0, 1)).x, Hash2(c + 1.0).x, f.x), f.y); }
            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.ws.y = -0.2 + MarOnda(o.ws.xz, _Praia).z + 0.05;   // -0.2 = Sea.Level
                o.positionCS = TransformWorldToHClip(o.ws); o.uv = v.uv; o.os = v.positionOS.xz; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float x = abs(i.uv.x), y = i.uv.y;
                // a espuma escorre pra tras do barco, em fiapos compridos que se rasgam ate sumir
                float2 q = float2(i.os.x * 2.2, i.os.y * 0.75 + t * 1.3);
                float n = Noise(q) * 0.6 + Noise(q * 2.3 + 5.1) * 0.4;
                float hull = 0.27 * smoothstep(0.0, 0.13, y);                                   // cola no casco da proa ate a popa
                float mid = hull + 0.62 * smoothstep(0.1, 1.0, y) + (Noise(float2(y * 9.0 - t * 0.6, 1.0)) - 0.5) * 0.07;
                float w = lerp(0.035, 0.12, y) * smoothstep(0.0, 0.05, y);
                float arm = 1.0 - abs(x - mid) / w;                                              // 1 no miolo, 0 na borda
                float wash = (1.0 - x / lerp(0.24, 0.34, y)) * smoothstep(0.33, 0.42, y);         // agua batida atras da popa
                float cut = lerp(0.12, 0.8, y);
                float a = max(smoothstep(cut, cut + 0.10, arm * 0.75 + n * 0.45), smoothstep(cut, cut + 0.12, wash * 0.45 + n * 0.62) * 0.8);
                a *= step(0.0, arm + wash) * (1.0 - smoothstep(0.75, 1.0, y)) * 0.9;
                Light L = GetMainLight();
                half3 col = _Foam.rgb * (L.color * 0.75 + SampleSH(half3(0, 1, 0)) * 0.45);
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
