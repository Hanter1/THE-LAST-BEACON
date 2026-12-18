Shader "TheLastBeacon/CampfireFlame"
{
    Properties
    {
        _Flame ("Flame", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 0.42, 0.08, 1)
        _Speed ("Speed", Float) = 1.6
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Flame);
            SAMPLER(sampler_Flame);
            float4 _Flame_ST;
            float4 _Tint;
            float _Speed;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float wobble = sin((_Time.y * _Speed) + (input.positionOS.x * 9.0)) * 0.035 * input.uv.y;
                input.positionOS.x += wobble;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                uv.y = frac(uv.y - (_Time.y * _Speed * 0.35));
                uv.x += sin((_Time.y * _Speed * 2.2) + (input.uv.y * 8.0)) * 0.04 * input.uv.y;
                half4 flame = SAMPLE_TEXTURE2D(_Flame, sampler_Flame, uv);
                float rise = saturate(1.0 - input.uv.y);
                float body = flame.a * rise * rise;
                half3 color = flame.rgb * _Tint.rgb * (0.65 + (rise * 1.4));
                return half4(color, body);
            }
            ENDHLSL
        }
    }
}
