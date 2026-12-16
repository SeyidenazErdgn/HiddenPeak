// Hidden Peak — boyanabilir arena zemini.
// _PaintTex: RGB = boya rengi, A = boyanma miktarı. PaintableArena her karede günceller.
// UV, dünya konumundan hesaplanır (arena merkezi + yarıçap), modelin UV'sine bağlı değildir.
Shader "HiddenPeak/ArenaPaint"
{
    Properties
    {
        _BaseColor ("Boyanmamış Zemin", Color) = (0.30,0.27,0.40,1)
        _LineColor ("Zemin Çizgileri", Color) = (0.40,0.36,0.54,1)
        _PaintTex ("Boya Dokusu", 2D) = "black" {}
        _StripeStrength ("Boya Deseni (erişilebilirlik)", Range(0,0.3)) = 0.08
        _Gloss ("Islak Parlaklık", Range(0,1)) = 0.35
        _EdgeNoise ("Kenar Dalgası", Range(0,0.5)) = 0.25
        _ArenaCenter ("Arena Merkezi", Vector) = (0,0,0,0)
        _ArenaRadius ("Arena Yarıçapı", Float) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_PaintTex); SAMPLER(sampler_PaintTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _LineColor;
                half _StripeStrength;
                half _Gloss;
                half _EdgeNoise;
                float4 _ArenaCenter;
                float _ArenaRadius;
            CBUFFER_END
            half4 _HP_Ambient;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half fog : TEXCOORD2; };

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p); float2 f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1,0)), f.x), lerp(hash21(i + float2(0,1)), hash21(i + float2(1,1)), f.x), f.y);
            }

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 rel = (i.positionWS.xz - _ArenaCenter.xz) / (2.0 * max(_ArenaRadius, 0.01));
                float2 uv = rel + 0.5;
                half4 paint = SAMPLE_TEXTURE2D(_PaintTex, sampler_PaintTex, uv);

                // Boyanmamış zemin: soluk halkalar (alanı okumayı kolaylaştırır)
                float r = length(rel) * 2.0;
                float ringD = abs(frac(r * 4.0) - 0.5);
                float fw = fwidth(r * 4.0) * 1.5;
                float ring = smoothstep(0.47 - fw, 0.47, ringD);
                half3 baseCol = lerp(_BaseColor.rgb, _LineColor.rgb, saturate(ring) * 0.8);
                baseCol *= 0.9 + 0.1 * vnoise(uv * 60.0);

                // Boya: dalgalı ıslak kenar
                float n = vnoise(uv * 45.0) * 0.6 + vnoise(uv * 120.0) * 0.4;
                float a = paint.a + (n - 0.5) * _EdgeNoise * step(0.01, paint.a);
                float cov = smoothstep(0.40, 0.60, a);
                float stripe = step(0.5, frac((uv.x + uv.y) * 55.0));
                half3 paintCol = paint.rgb * (1.0 + (stripe - 0.5) * 2.0 * _StripeStrength);

                half3 albedo = lerp(baseCol, paintCol, cov);
                float3 nrm = normalize(i.normalWS);
                Light l = GetMainLight();
                half ndl = saturate(dot(nrm, l.direction) * 0.5 + 0.5);
                half3 amb = _HP_Ambient.a > 0 ? _HP_Ambient.rgb : half3(0.32, 0.28, 0.5);
                half3 c = albedo * (l.color * ndl * ndl + amb);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 h = normalize(l.direction + v);
                c += l.color * pow(saturate(dot(nrm, h)), 48.0) * _Gloss * cov;
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
