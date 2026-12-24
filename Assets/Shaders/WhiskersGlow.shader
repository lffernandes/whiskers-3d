// Cor chapada que brilha (janela acesa, lampada). Igual ao Unlit do URP, mas some junto com a casa (WhiskersCut).
Shader "Whiskers/Glow"
{
    Properties
    {
        _BaseColor ("Cor", Color) = (1,1,1,1)
        [HideInInspector] _Fade ("", Float) = 0
        [HideInInspector] _Cut ("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WhiskersCut.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; half _Fade; half _Cut;
        CBUFFER_END
        struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; half fog : TEXCOORD0; };
        V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.p = TransformObjectToHClip(v.p.xyz); o.fog = ComputeFogFactor(o.p.z); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { WhiskersCut(i.p, _Fade, _Cut); return half4(MixFog(_BaseColor.rgb, i.fog), 1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target { WhiskersCut(i.p, _Fade, _Cut); return i.p.z; }
            ENDHLSL
        }
    }
}
