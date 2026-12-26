// So profundidade, desenhada antes da construcao translucida (TopDownCamera): a casa vira uma camada so, sem miolo nem peca por tras de peca.
Shader "Whiskers/Veil"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+40" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0 ZWrite On Offset 1, 1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
