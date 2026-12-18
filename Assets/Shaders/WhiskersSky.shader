// Ceu da vila: degrade do horizonte (cor da neblina, emenda com o mar) ate o alto, sol com halo,
// nuvens toon que andam devagar e estrelas de noite. Cores e sol vem do GameTime (globais).
Shader "Whiskers/Sky"
{
    Properties
    {
        _CloudSpeed ("Velocidade das nuvens", Float) = 0.004
        _CloudCover ("Quantidade de nuvens", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _CloudSpeed, _CloudCover;
            float4 _SkyTop, _SkyHorizon, _SkySunColor, _SkySunDir;   // globais (GameTime); _SkySunDir.w = noite (0..1)

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A v)
            {
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 3.7) * 0.28 + Noise(p * 4.3 + 7.1) * 0.17; }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float night = _SkySunDir.w;
                float3 sun = normalize(_SkySunDir.xyz);
                half3 col = lerp(_SkyHorizon.rgb, _SkyTop.rgb, pow(smoothstep(0.0, 0.45, d.y), lerp(0.8, 0.45, night)));   // de noite escurece logo acima do mar

                // halo e disco do sol (de noite vira a lua, mais fraca e fria)
                float sd = saturate(dot(d, sun));
                col += _SkySunColor.rgb * (pow(sd, 12.0) * 0.25 + pow(sd, 90.0) * 0.35) * (1.0 - night * 0.85);   // halo da lua bem fraco: nao clareia o ceu todo
                col = lerp(col, lerp(half3(1, 0.97, 0.88), half3(0.85, 0.9, 1.0), night), smoothstep(0.9975, 0.9985, sd));

                // estrelas
                float2 sp = floor(d.xz / max(d.y, 0.05) * 60.0);
                float star = step(0.996, Hash(sp)) * night * smoothstep(0.08, 0.35, d.y);
                col += star * 0.9;

                // nuvens: projetadas num teto, contorno firme (toon), base sombreada
                float2 cp = d.xz / (d.y + 0.12) * 1.4 + _Time.y * _CloudSpeed * float2(1.0, 0.35);
                float n = Fbm(cp);
                float cover = 1.0 - _CloudCover;
                float shape = smoothstep(cover, cover + 0.04, n);
                float shade = smoothstep(cover + 0.02, cover + 0.16, Fbm(cp + float2(0.06, 0.09)));   // lado de baixo mais escuro
                half3 lit = lerp(half3(1, 1, 1), _SkySunColor.rgb, 0.35);
                half3 dark = lerp(_SkyTop.rgb, _SkyHorizon.rgb, 0.5) * 1.05;
                half3 cloud = lerp(lerp(dark, lit, shade), _SkyTop.rgb * 1.5 + _SkySunColor.rgb * 0.05 * shade, night);   // de noite: silhueta pouco mais clara que o ceu, borda tocada pela lua   // de noite: nuvem azulada pela lua
                float fade = smoothstep(0.004, 0.05, d.y) * (1.0 - smoothstep(0.6, 0.9, d.y));   // nuvens baixas: aparecem na faixa vista do pier
                col = lerp(col, cloud, shape * fade * lerp(0.95, 0.45, night));
                // perto da linha do mar tudo vira a cor da neblina (emenda sem costura com a agua)
                col = lerp(_SkyHorizon.rgb, col, smoothstep(-0.02, 0.06, d.y));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
