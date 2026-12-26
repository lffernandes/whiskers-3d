// Fogo da fogueira: linguas pintadas em tres tons chapados (terracota, mel, creme) viradas pra camera, e a brasa deitada na cinza.
// Malha: posicao = pe da lingua, uv0 = canto (-1..1, 0..1), uv1 = largura, altura, fase, 1 na brasa. Forca e ritmo vem do Campfire.
Shader "Whiskers/Fire"
{
    Properties
    {
        _Outer ("Borda", Color) = (0.890, 0.400, 0.220, 1)
        _Mid ("Meio", Color) = (1.000, 0.660, 0.260, 1)
        _Core ("Miolo", Color) = (1.000, 0.890, 0.640, 1)
        _Fire ("Forca, ritmo", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Outer, _Mid, _Core; float4 _Fire;
            CBUFFER_END
            half _LuzForca;   // global (Look): entra no mesmo halo das lampadas

            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };

            V vert(A v)
            {
                V o; float3 c = TransformObjectToWorld(v.p.xyz);
                if (v.k.w > 0.5) c.xz += v.uv * v.k.x;
                else
                {
                    float3 up = normalize(float3(0, 1, 0) + UNITY_MATRIX_V[1].xyz * 0.5);   // em pe, mas sem achatar vista de cima
                    c += UNITY_MATRIX_V[0].xyz * v.uv.x * v.k.x * lerp(0.6, 1.0, _Fire.x) + up * v.uv.y * v.k.y * _Fire.x;
                }
                o.p = TransformWorldToHClip(c); o.uv = v.uv; o.k = v.k.zw; return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Fire.y, x = i.uv.x, y = i.uv.y, ph = i.k.x; half3 c; half a;
                if (i.k.y > 0.5)
                {
                    float r = length(i.uv), n = Noise(i.uv * 5.0 + 3.0), breath = 0.75 + 0.25 * sin(t * 1.7 + n * 9.0);
                    a = smoothstep(1.0, 0.35, r + (n - 0.5) * 0.5) * _Fire.x * 0.9;
                    c = lerp(_Outer.rgb * 0.75, _Mid.rgb, smoothstep(0.45, 0.62, n * breath + 0.12));
                }
                else
                {
                    x += (Noise(float2(y * 2.2 - t * 1.5, ph)) - 0.5) * 0.95 * y + (Noise(float2(y * 5.0 - t * 2.9, ph + 7.0)) - 0.5) * 0.30 * y;   // serpenteia mais na ponta
                    float w = 0.72 * pow(saturate(y + 0.03), 0.38) * pow(saturate(1.0 - y), 0.72);
                    float f = 1.0 - abs(x) / max(w, 0.001) - Noise(float2(x * 2.6 + ph, y * 3.0 - t * 2.3)) * 0.75 * smoothstep(0.15, 1.0, y);   // a ponta se rasga e sobe
                    float e = max(fwidth(f), 0.03);
                    a = smoothstep(0.0, e, f) * smoothstep(0.0, 0.08, y) * 0.96;
                    float m = f - y * 0.35;
                    c = lerp(_Outer.rgb, _Mid.rgb, smoothstep(0.12, 0.12 + e, m)); c = lerp(c, _Core.rgb, smoothstep(0.42, 0.42 + e, m));
                }
                half3 q = c / max(c.r, max(c.g, c.b)); c *= 1.0h + _LuzForca * q * q * q * q;   // igual ao Whiskers/Glow
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
