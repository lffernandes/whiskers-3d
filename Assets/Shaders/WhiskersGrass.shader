// Grama viva do Whiskers: tufos instanciados (GrassField) que balancam ao vento e abrem quando a Izzy passa.
// Luz na mesma faixa do Whiskers/Toon (sombra lilas, nunca preta), normal pra cima: o tufo casa com o chao.
// Barato: sem sombra projetada, sem textura; cor da base pra ponta + variacao por tufo (hash da posicao).
Shader "Whiskers/Grass"
{
    Properties
    {
        _BaseColor ("Cor da base", Color) = (0.43, 0.62, 0.33, 1)
        _TipColor ("Cor da ponta", Color) = (0.73, 0.86, 0.54, 1)
        _ShadowColor ("Cor da sombra", Color) = (0.72, 0.62, 0.78, 1)
        _RampThreshold ("Corte da luz", Range(0, 1)) = 0.5
        _RampSmooth ("Suavidade da faixa", Range(0.001, 0.5)) = 0.06
        _AmbientStrength ("Luz ambiente", Range(0, 2)) = 0.35
        _WindDir ("Direcao do vento (xz)", Vector) = (1, 0, 0.4, 0)
        _WindStrength ("Forca do vento (m)", Range(0, 0.5)) = 0.12
        _WindSpeed ("Velocidade do vento", Range(0, 5)) = 1.4
        [ToggleUI] _ColorFromX ("Cor pelo uv.x (miudezas)", Float) = 0
        _ShrinkFrom ("Encolhe a partir de (m, 0 = nunca)", Float) = 0
        _ShrinkTo ("Some em (m)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _TipColor;
            half4 _ShadowColor;
            half _RampThreshold;
            half _RampSmooth;
            half _AmbientStrength;
            float4 _WindDir;
            float _WindStrength;
            float _WindSpeed;
            half _ColorFromX;
            float _ShrinkFrom;
            float _ShrinkTo;
        CBUFFER_END

        float4 _Pushers[8];    // global (GrassField): xyz = pes de quem passa (Izzy, gatos), w = raio
        float _PusherCount;
        float4 _Vento;         // global (Wind): x relogio, y forca, w ligado

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;      // y = altura no fio (0 base, 1 ponta)
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // Vento: ondas largas atravessando o campo + tremor fino por tufo. A ponta mexe, a base nao.
        float3 Sway(float3 ws, float h, float3 origin)
        {
            float bend = h * h;
            float gust = _Vento.w > 0.5 ? _Vento.y : 1.0;
            float t = (_Vento.w > 0.5 ? _Vento.x : _Time.y) * _WindSpeed;
            float2 dir = normalize(_WindDir.xz);
            float wave = sin(t * 0.8 - dot(origin.xz, dir) * 0.35) * 0.5 + 0.5;
            float flutter = sin(t * 3.1 + origin.x * 1.7 + origin.z * 1.3) * 0.3;
            float2 disp = dir * (wave * 0.9 + flutter) * _WindStrength * gust * bend;
            // Izzy e os gatos abrem a grama ao passar
            for (int k = 0; k < 8; k++)
            {
                if (k >= (int)_PusherCount) break;
                float4 P = _Pushers[k];
                float2 d = ws.xz - P.xz;
                float dist = max(length(d), 1e-3);
                float push = saturate(1.0 - dist / max(P.w, 1e-3)) * step(abs(ws.y - P.y), 1.5);
                disp += d / dist * push * 0.4 * bend;
            }
            ws.xz += disp;
            ws.y -= length(disp) * 0.5 * h;   // fio dobra, nao estica
            return ws;
        }

        float3 SwayedWorldPos(Attributes v, out float3 origin)
        {
            origin = TransformObjectToWorld(float3(0, 0, 0));
            float3 ws = TransformObjectToWorld(v.positionOS.xyz);
            if (_ShrinkTo > 0.0) ws = lerp(ws, origin, smoothstep(_ShrinkFrom, _ShrinkTo, distance(origin, _WorldSpaceCameraPos)));
            return Sway(ws, v.uv.y, origin);
        }
        ENDHLSL

        Pass
        {
            Name "GrassForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Watercolor.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half h : TEXCOORD1;
                half tint : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 origin;
                float3 ws = SwayedWorldPos(v, origin);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.h = _ColorFromX > 0.5h ? v.uv.x : v.uv.y;
                o.tint = frac(sin(dot(origin.xz, float2(12.9898, 78.233))) * 43758.5453);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, smoothstep(0.0h, 1.0h, i.h));
                albedo *= lerp(0.86h, 1.1h, i.tint);
                albedo.r *= lerp(0.95h, 1.12h, frac(i.tint * 7.31h));   // alguns tufos mais secos
                const half3 N = half3(0, 1, 0);
                half wc = (half)_Watercolor;
                half wash = 0.5h;
                if (wc > 0.001h) { wash = WcWash(i.positionWS); albedo = WcAlbedo(albedo, i.positionWS, wash, wc); }

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = N;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = smoothstep(0.15h, 0.85h, mainLight.shadowAttenuation + (wash - 0.5h) * wc * 0.3h);
                half band = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, dot(N, mainLight.direction) * 0.5h + 0.5h);
                half lit = band * shadow * mainLight.distanceAttenuation;
                half3 color = albedo * lerp(_ShadowColor.rgb * ShadeLight(mainLight.color, 1.0h), mainLight.color, lit);
                color += albedo * SampleSH(N) * _AmbientStrength;

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
                    color += albedo * l.color * l.distanceAttenuation * l.shadowAttenuation * smoothstep(0.0h, 0.15h, dot(N, l.direction));
                LIGHT_LOOP_END
                #endif

                if (wc > 0.001h) color = WcFinish(color, i.positionWS, lit, wc);
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            float4 vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 origin;
                return TransformWorldToHClip(SwayedWorldPos(v, origin));
            }

            half frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
