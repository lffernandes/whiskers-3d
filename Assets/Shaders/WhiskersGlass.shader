// Vidro de lanterna/janela de dia: transparente, borda reflete o ceu (fresnel) e dois riscos de reflexo na diagonal.
// Usa a UV do cubo (0..1 por face).
Shader "Whiskers/Glass"
{
    Properties
    {
        _Tint ("Tom", Color) = (0.75, 0.86, 0.88, 1)
        _Alpha ("Transparencia", Range(0, 1)) = 0.28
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint; half _Alpha;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A v)
            {
                V o; o.ws = TransformObjectToWorld(v.positionOS.xyz); o.n = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.ws); o.uv = v.uv; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 N = normalize(i.n);
                half3 Vd = GetWorldSpaceNormalizeViewDir(i.ws);
                half fres = pow(1.0h - saturate(dot(N, Vd)), 3.0h);
                Light L = GetMainLight();
                half3 sky = SampleSH(reflect(-Vd, N));
                // dois riscos diagonais (largo + fino), so na parte de cima da face
                float d = i.uv.x + i.uv.y;
                half streak = (smoothstep(0.02, 0.0, abs(d - 0.75) - 0.07) + smoothstep(0.015, 0.0, abs(d - 1.02) - 0.025)) * smoothstep(0.2, 0.6, i.uv.y);
                half3 col = _Tint.rgb * (L.color * 0.5 + sky * 0.6) + sky * fres;
                col += streak * (L.color * 0.9 + 0.15);
                half a = saturate(_Alpha + fres * 0.5 + streak * 0.7);
                col = MixFog(col, i.fog);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
