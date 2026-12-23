// Luz do farol (aditiva). Modo feixe: cone que some com a distancia (uv.y) e e mais forte no miolo.
// Modo halo: quadrado virado pra camera em volta da lanterna; cresce um pouco quando um feixe aponta pra camera.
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
                    float3 ws = c + (camR * v.positionOS.x + camU * v.positionOS.y) * s;
                    float3 beam = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                    float3 toCam = normalize(GetCameraPositionWS() - c);
                    float a = abs(dot(beam, toCam));
                    o.flash = pow(a, 24.0);
                #else
                    float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                    // feixe de frente/costas pra camera: some (a boca do cone viraria um disco); o halo pisca no lugar
                    float3 axis = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                    float3 toCam = normalize(GetCameraPositionWS() - TransformObjectToWorld(float3(0, 0, 0)));
                    o.flash = 1.0 - smoothstep(0.45, 0.85, abs(dot(axis, toCam)));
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
                    float r = length(i.uv * 2.0 - 1.0);
                    float w = saturate(1.0 - r); k = w * w * w * (0.12 + 0.22 * i.flash);   // cai ate zero na beira e nunca satura: clarao, nao disco
                #else
                    float3 Vd = normalize(GetCameraPositionWS() - i.posWS);
                    half edge = pow(abs(dot(normalize(i.normalWS), Vd)), 1.6);   // borda do cone some, miolo forte
                    k = pow(1.0 - i.uv.y, 1.8) * (1.0 - smoothstep(0.5, 0.95, i.uv.y)) * edge * 0.6 * i.flash;
                #endif
                half3 col = _Color.rgb * k * _Intensity;
                col = MixFogColor(col, half3(0, 0, 0), i.fog);   // aditivo: a neblina apaga, nao pinta
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
