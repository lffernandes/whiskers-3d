// Letra de placa: o material padrao do TextMesh ignora a profundidade (letreiro aparecia atraves de gaivota, barco e telhado) e se le espelhado por tras.
Shader "Whiskers/Sign"
{
    Properties { _MainTex ("Fonte", 2D) = "white" {} [HideInInspector] _Fade ("", Float) = 0 [HideInInspector] _See ("", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "WhiskersCut.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Fade; half _See;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; half fog : TEXCOORD1; };
            V vert(A v) { V o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; o.c = v.c; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                WhiskersCut(i.p, _Fade);
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.c.a * (1.0h - _See);
                half3 luz = saturate(GetMainLight().color + SampleSH(half3(0, 1, 0)));   // de noite a letra escurece com a placa
                return half4(MixFog(SRGBToLinear(i.c.rgb) * luz, i.fog), a);
            }
            ENDHLSL
        }
    }
}
