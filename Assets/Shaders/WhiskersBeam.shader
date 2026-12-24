// Luz do farol (aditiva). Modo feixe: cone que some com a distancia (uv.y) e e mais forte no miolo.
// Modo halo: brilho deitado virado pra camera, sem contorno redondo; estica quando um feixe aponta pra camera.
Shader "Whiskers/Beam"
{
    Properties
    {
        _Color ("Cor", Color) = (1, 0.85, 0.5, 1)
        _Intensity ("Forca", Float) = 1
        [Toggle(_HALO)] _Halo ("Halo (virado pra camera)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _HALO
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 posWS : TEXCOORD2; float flash : TEXCOORD3; float fog : TEXCOORD4; };

            V vert(A v)
            {
                V o;
                #if defined(_HALO)
                    // billboard: o quad (xy local) vira pra camera; o eixo x local do pai e a direcao dos feixes
                    float3 c = TransformObjectToWorld(float3(0, 0, 0));
                    float3 camR = UNITY_MATRIX_V[0].xyz, camU = UNITY_MATRIX_V[1].xyz;
                    float s = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                    float3 ws = c + (camR * v.positionOS.x * 3.0 + camU * v.positionOS.y) * s;
                    float3 beam = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                    float3 toCam = normalize(GetCameraPositionWS() - c);
                    float a = abs(dot(beam, toCam));
                    o.flash = pow(a, 24.0);
                #else
                    float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                    // so some quase de frente, quando a camera ficaria dentro do cone
                    float3 axis = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                    float3 toCam = normalize(GetCameraPositionWS() - TransformObjectToWorld(float3(0, 0, 0)));
                    o.flash = 1.0 - smoothstep(0.86, 0.985, abs(dot(axis, toCam)));
                #endif
                o.posWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half k;
                #if defined(_HALO)
                    // nevoa fraca + risco deitado de lente: um disco simetrico parecia uma bola colada no ceu
                    float2 q = i.uv * 2.0 - 1.0;
                    float beira = saturate(1.0 - dot(q, q)); beira *= beira;
                    float nevoa = exp(-dot(q * float2(3.2, 4.5), q * float2(3.2, 4.5)));
                    float risco = exp(-abs(q.x) * 4.0) * exp(-q.y * q.y * 900.0);
                    k = beira * (nevoa * (0.05 + 0.07 * i.flash) + risco * (0.06 + 0.5 * i.flash));
                #else
                    float3 Vd = normalize(GetCameraPositionWS() - i.posWS);
                    half edge = pow(abs(dot(normalize(i.normalWS), Vd)), 2.6);   // borda do cone some, miolo forte
                    k = pow(saturate(1.0 - i.uv.y), 2.2) * edge * 0.6 * i.flash * smoothstep(8.0, 45.0, distance(GetCameraPositionWS(), i.posWS));   // saturate: na beira o MSAA passa de 1, pow de negativo = NaN e o bloom estourava a tela
                #endif
                half3 col = _Color.rgb * k * _Intensity;
                col = MixFogColor(col, half3(0, 0, 0), i.fog);   // aditivo: a neblina apaga, nao pinta
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
