// Hidden Peak — damlacık, iz (trail), çizgi ve top gölgesi için basit saydam shader. Doku gerekmez.
Shader "HiddenPeak/SoftParticle"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1,1,1,1)
        _Softness ("Kenar Yumuşaklığı", Range(0.01,1)) = 0.25
        [Toggle] _Circle ("Daire (kapalıysa şerit)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Softness;
                half _Circle;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                half4 c = _BaseColor;
                c.rgb *= SRGBToLinear(i.color.rgb);
                c.a *= i.color.a;
                float2 d = i.uv * 2.0 - 1.0;
                float dist = _Circle > 0.5 ? length(d) : abs(d.y);
                c.a *= 1.0 - smoothstep(1.0 - _Softness, 1.0, dist);
                return c;
            }
            ENDHLSL
        }
    }
}
