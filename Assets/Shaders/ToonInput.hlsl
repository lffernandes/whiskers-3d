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
    half _AmbientStrength;
    half _PaintStrength;
    half _PaintScale;
    half4 _PaintTint;
    half4 _OutlineColor;
    float _OutlineWidth;
    half _Fade;   // 0 = inteiro, 1 = invisivel (telhado/parede de interiores, com o material transparente)
    float _DetailScale;      // repeticoes por metro (0,5 = textura cobre 2 m)
    half _DetailStrength;    // quanto a textura muda a cor do material
    half _DetailNormalScale;
    half _DetailSwap;        // 1 = gira 90 graus no chao (avenida norte-sul)
CBUFFER_END


#endif
