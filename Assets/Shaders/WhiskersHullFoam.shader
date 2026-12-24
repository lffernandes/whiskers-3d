// Espuma da agua batendo no casco: anel em volta do barco (uv.y = 0 colado no casco, 1 na borda de fora).
// Vai e volta com o balanco e quebra em bolhas pra fora.
Shader "Whiskers/HullFoam"
{
    Properties
    {
        _Foam ("Espuma", Color) = (0.97, 0.97, 0.93, 1)
        _Speed ("Velocidade", Float) = 1
        _Forca ("Velocidade do barco (0 a 1)", Range(0, 1)) = 0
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
                half4 _Foam; half _Speed, _Forca;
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
                float dm = MarPraia(o.ws.xz);
                o.ws.y = -0.2 + MarOnda(o.ws.xz, dm).z + MarMarola(o.ws.xz, dm, _Time.y) + 0.03;   // deitada na agua, nao no casco. -0.2 = Sea.Level
                o.positionCS = TransformWorldToHClip(o.ws); o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float ang = i.uv.x * 6.2831;
                // alcance da espuma respira (onda batendo e voltando), cada trecho do casco num tempo
                float reach = 0.55 + 0.3 * (0.5 + 0.5 * sin(t * 1.6 + ang * 2.0)) + 0.12 * sin(t * 2.7 + ang * 5.0);
                reach = lerp(reach * 0.55, 1.15, _Forca * smoothstep(0.55, 1.0, 1.0 - abs(i.uv.x * 2.0 - 1.0)));   // onda da proa cresce com a velocidade; parado, so um fio
                float r = i.uv.y;
                float bub = Cells(i.ws.xz * 7.0 + float2(t * 0.25, -t * 0.2));
                float solid = 1.0 - smoothstep(reach * 0.45, reach * 0.55, r);           // faixa cheia colada no casco
                float bubbles = step(0.22 + r * 0.6, bub) * (1.0 - smoothstep(reach * 0.8, reach, r));
                float a = saturate(max(solid, bubbles)) * 0.9;
                Light L = GetMainLight();
                half3 col = _Foam.rgb * (L.color * 0.75 + SampleSH(half3(0, 1, 0)) * 0.45);
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
