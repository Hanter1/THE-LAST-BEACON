Shader "TheLastBeacon/WornSurface"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.35
        _Tile ("Tiles Per Metre", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float4 _BaseColor;
            float _Metallic;
            float _Smoothness;
            float _Tile;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            float3 SampleTriplanar(float3 positionOS, float3 normalOS)
            {
                float3 weight = abs(normalize(normalOS));
                weight = pow(weight, 4);
                weight /= max(dot(weight, 1), 0.001);
                float3 x = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionOS.zy * _Tile).rgb;
                float3 y = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionOS.xz * _Tile).rgb;
                float3 z = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, positionOS.xy * _Tile).rgb;
                return (x * weight.x) + (y * weight.y) + (z * weight.z);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.normalOS = input.normalOS;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 albedo = SampleTriplanar(input.positionOS, input.normalOS) * _BaseColor.rgb;
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float wrap = saturate(dot(normalWS, sun.direction));
                float3 ambient = SampleSH(normalWS);
                float3 color = albedo * (ambient + (sun.color * sun.shadowAttenuation * wrap));
                float3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float3 halfDir = SafeNormalize(sun.direction + viewDir);
                float shine = lerp(12, 80, _Smoothness);
                float spec = pow(saturate(dot(normalWS, halfDir)), shine) * _Smoothness * sun.shadowAttenuation;
                color += spec * lerp(albedo, 1, _Metallic) * sun.color;

                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint lightIndex = 0; lightIndex < count; lightIndex++)
                {
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    color += albedo * extra.color * extra.distanceAttenuation * saturate(dot(normalWS, extra.direction));
                }
                #endif

                color = MixFog(color, input.fog);
                return float4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                return TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
            }

            float4 ShadowFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
