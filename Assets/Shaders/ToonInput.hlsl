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
    half _Fade;   // 0 = inteiro, 1 = invisivel (WhiskersCut.hlsl)
    half _See;    // arvore e moita na frente da Izzy: quanto deixa ver atraves (com o material transparente)
    half _Cut;    // recorte em volta da Izzy: 0 fechado, 1 aberto
    float _DetailScale;      // repeticoes por metro (0,5 = textura cobre 2 m)
    half _DetailStrength;    // quanto a textura muda a cor do material
    half _DetailNormalScale;
    half _DetailSwap;        // 1 = gira 90 graus no chao (avenida norte-sul)
    half _DetailParallax;
    half4 _SandColor;
    half _Wind;
    float _SandScale;    // profundidade aparente no chao, em metros (0 = desligado)
    half _WcAmount;      // quanto da aquarela global este material recebe
    half _OutlineTangent;   // 1 = contorno pela normal suavizada no tangente (personagem facetado)
CBUFFER_END

#include "WhiskersCut.hlsl"


#endif
