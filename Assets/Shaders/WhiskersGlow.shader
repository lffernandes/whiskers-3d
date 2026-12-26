// Cor chapada que brilha (janela acesa, lampada). Igual ao Unlit do URP, mas clareia junto com a casa (SeeThrough).
Shader "Whiskers/Glow"
{
    Properties
    {
        _BaseColor ("Cor", Color) = (1,1,1,1)
        [HideInInspector] _See ("", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; half _See; half _SrcBlend; half _DstBlend;
        CBUFFER_END
        half _LuzForca;   // global (Look): janela e lampada passam do branco e so elas entram no brilho
        struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 p : SV_POSITION; half fog : TEXCOORD0; };
        V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.p = TransformObjectToHClip(v.p.xyz); o.fog = ComputeFogFactor(o.p.z); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            half4 frag(V i) : SV_Target
            {
                half3 c = _BaseColor.rgb, q = c / max(max(c.r, max(c.g, c.b)), 0.01h);
                c *= 1.0h + _LuzForca * q * q * q * q;   // sobe so o tom dominante: passar tudo do branco deixava a janela esverdeada
                return half4(MixFog(c, i.fog), 1.0h - _See);
            }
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
            half4 frag(V i) : SV_Target { return i.p.z; }
            ENDHLSL
        }
    }
}
