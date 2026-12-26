#ifndef WHISKERS_TOON_INPUT
#define WHISKERS_TOON_INPUT

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

// Mesmo CBUFFER em todos os passes (SRP Batcher). Nomes _BaseMap/_BaseColor/_Cutoff
// sao os que os passes de sombra/profundidade do URP esperam.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half _Cutoff;
    half4 _ShadowColor;
    half _RampThreshold;
    half _RampSmooth;
    half _BumpScale;
    half _RimStrength;
    half4 _HairSpecColor;
    half4 _HairShadow;
    half _HairSpecCut;
    half _AmbientStrength;
    half _PaintStrength;
    half _PaintScale;
    half4 _PaintTint;
    half4 _OutlineColor;
    float _OutlineWidth;
    half _Fade;   // quanto a sombra ja sumiu (Interior)
    half _See;    // quanto deixa ver atraves (SeeThrough, com o material transparente)
    float _DetailScale;      // repeticoes por metro (0,5 = textura cobre 2 m)
    half _DetailStrength;    // quanto a textura muda a cor do material
    half _DetailNormalScale;
    half _DetailSwap;        // 1 = gira 90 graus no chao (avenida norte-sul)
    half _JointShade;
    half _PieceTone;
    float4 _PieceCell;
    float _PieceSize;
    half _Sheen;
    half _SheenCut;
    half4 _SandColor;
    half _Wind;
    float _SandScale;
    half _WcAmount;      // quanto da aquarela global este material recebe
    half _Preso;         // 1 = pintura presa a peca (barco): pelo mundo ela escorregava por cima de quem anda
    half _OutlineTangent;   // 1 = contorno pela normal suavizada no tangente (personagem facetado)
CBUFFER_END



#endif
