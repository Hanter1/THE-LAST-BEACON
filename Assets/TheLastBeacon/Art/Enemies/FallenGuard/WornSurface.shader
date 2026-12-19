Shader "TheLastBeacon/WornSurface"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.35
        _Tile ("Tiles Per Metre", Float) = 2
        _Wear ("Weathering", Range(0, 1)) = 0
        _OxideColor ("Oxidation", Color) = (0.24, 0.11, 0.057, 1)
        _Fill ("Diffuse Fill", Range(0, 1)) = 0
        _Weave ("Fabric Weave", Range(0, 1)) = 0
        _MapStrength ("Albedo Map Strength", Range(0, 1)) = 1
        [PerRendererData] _GuardReadability ("Guard Readability", Vector) = (0, 0, 0, 0)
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
            float _Wear;
            float4 _OxideColor;
            float _Fill;
            float _Weave;
            float _MapStrength;
            float4 _GuardReadability;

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

            float WeatheringNoise(float3 samplePosition)
            {
                return sin(dot(samplePosition, float3(12.8, 7.3, 17.2))
                    + sin(dot(samplePosition, float3(3.6, 15.1, 4.7))));
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 map = lerp(1.0, SampleTriplanar(input.positionOS, input.normalOS), _MapStrength);
                float3 albedo = map * _BaseColor.rgb;
                float roughness = 1.0 - _Smoothness;
                if (_Wear > 0.001)
                {
                    float3 p = input.positionOS;
                    float patches = WeatheringNoise(p * 2.2) + WeatheringNoise(p * 5.4) * 0.35;
                    float oxidation = smoothstep(0.17, 0.87, patches) * _Wear;
                    float fine = WeatheringNoise(p * 24.0);
                    albedo = lerp(albedo, albedo * 0.23 + _OxideColor.rgb * 0.45, oxidation);
                    albedo *= lerp(0.87, 1.10, fine * 0.5 + 0.5);
                    roughness = saturate(roughness + oxidation * 0.40 + fine * 0.075);
                }
                if (_Weave > 0.001)
                {
                    float2 thread = input.positionOS.xy * float2(370.0, 510.0);
                    float visibility = 1.0 - smoothstep(0.6, 2.5, max(fwidth(thread.x), fwidth(thread.y)));
                    float fabric = sin(thread.x) * sin(thread.y);
                    albedo *= 1.0 + fabric * _Weave * visibility * 0.21;
                }
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float wrap = saturate(dot(normalWS, sun.direction));
                float3 ambient = SampleSH(normalWS);
                float3 color = albedo * (max(ambient, _Fill) + (sun.color * sun.shadowAttenuation * wrap));
                float3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float edge = pow(1.0 - saturate(dot(normalWS, viewDir)), 3.4);
                float armor = smoothstep(0.28, 0.62, _Metallic);
                color += float3(0.052, 0.071, 0.098) * _GuardReadability.x * armor * (0.12 + 0.88 * edge);
                color += float3(0.19, 0.081, 0.025) * _GuardReadability.y * armor * (0.12 + 0.88 * edge);
                float3 halfDir = SafeNormalize(sun.direction + viewDir);
                float smoothness = 1.0 - roughness;
                float shine = lerp(12, 80, smoothness);
                float spec = pow(saturate(dot(normalWS, halfDir)), shine) * smoothness * sun.shadowAttenuation;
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
