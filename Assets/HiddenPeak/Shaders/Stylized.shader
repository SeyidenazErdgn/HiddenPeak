// Hidden Peak — düz, stylized aydınlatma. Blender'dan gelen vertex color'ı kullanır.
// Opak veya saydam olabilir (_SrcBlend/_DstBlend/_ZWrite malzemeden ayarlanır).
Shader "HiddenPeak/Stylized"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Işıma", Color) = (0,0,0,1)
        _Alpha ("Görünürlük", Range(0,1)) = 1
        [HDR] _RimColor ("Kenar Parıltısı", Color) = (0,0,0,1)
        _RimPower ("Kenar Keskinliği", Range(0.5,8)) = 3
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Alpha;
                half4 _RimColor;
                half _RimPower;
            CBUFFER_END
            half4 _HP_Ambient;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                Light l = GetMainLight();
                half ndl = saturate(dot(n, l.direction) * 0.5 + 0.5);
                ndl *= ndl;
                half3 amb = _HP_Ambient.a > 0 ? _HP_Ambient.rgb : half3(0.32, 0.28, 0.5);
                half3 albedo = _BaseColor.rgb * SRGBToLinear(i.color.rgb);
                half3 c = albedo * (l.color * ndl + amb);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1.0 - saturate(dot(n, v)), _RimPower);
                c += _RimColor.rgb * rim + _EmissionColor.rgb;
                c = MixFog(c, i.fog);
                return half4(c, saturate(_Alpha * _BaseColor.a));
            }
            ENDHLSL
        }
    }
}
