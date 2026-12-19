Shader "TheLastBeacon/TowerStone"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _RoughMap ("Roughness", 2D) = "gray" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.62, 0.60, 0.56, 1)
        _Grime ("Base Grime", Color) = (0.34, 0.31, 0.28, 1)
        _TileMetres ("Metres Per Tile", Float) = 2.6
        _NormalScale ("Normal Scale", Range(0, 2)) = 1.15
        _GrimeHeight ("Grime Height", Float) = 9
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
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap);
            SAMPLER(sampler_RoughMap);
            TEXTURE2D(_OcclusionMap);
            SAMPLER(sampler_OcclusionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Grime;
                float _TileMetres;
                float _NormalScale;
                float _GrimeHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            float3 BlendWeights(float3 normalWS)
            {
                float3 weights = abs(normalWS);
                weights = pow(max(weights, 0.0001), 4.0);
                return weights / (weights.x + weights.y + weights.z);
            }

            float4 SampleTriplanar(TEXTURE2D_PARAM(tex, samp), float3 positionWS, float3 weights)
            {
                float scale = 1.0 / max(_TileMetres, 0.05);
                float4 x = SAMPLE_TEXTURE2D(tex, samp, positionWS.zy * scale);
                float4 y = SAMPLE_TEXTURE2D(tex, samp, positionWS.xz * scale);
                float4 z = SAMPLE_TEXTURE2D(tex, samp, positionWS.xy * scale);
                return x * weights.x + y * weights.y + z * weights.z;
            }

            float3 SampleNormal(float3 positionWS, float3 normalWS, float3 weights, float scaleAmount)
            {
                float scale = 1.0 / max(_TileMetres, 0.05);
                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.zy * scale), scaleAmount);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.xz * scale), scaleAmount);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.xy * scale), scaleAmount);
                nx = float3(nx.xy + normalWS.zy, abs(nx.z) * normalWS.x);
                ny = float3(ny.xy + normalWS.xz, abs(ny.z) * normalWS.y);
                nz = float3(nz.xy + normalWS.xy, abs(nz.z) * normalWS.z);
                return normalize(nx.zyx * weights.x + ny.xzy * weights.y + nz.xyz * weights.z);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 meshNormal = normalize(input.normalWS);
                float3 weights = BlendWeights(meshNormal);
                float grime = 1.0 - saturate(input.positionOS.y / max(_GrimeHeight, 0.5));
                grime = grime * grime;
                float normalAmount = lerp(_NormalScale, _NormalScale * 1.35, grime);
                float3 normalWS = SampleNormal(input.positionWS, meshNormal, weights, normalAmount);
                float3 albedo = SampleTriplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), input.positionWS, weights).rgb * _BaseColor.rgb;
                float ao = SampleTriplanar(TEXTURE2D_ARGS(_OcclusionMap, sampler_OcclusionMap), input.positionWS, weights).r;
                ao = lerp(ao, ao * ao, grime);
                albedo *= ao;
                albedo *= lerp(1.0, _Grime.rgb, grime);
                albedo *= lerp(1.0, 0.42, saturate(meshNormal.y));
                float inShaft = step(1.4, input.positionOS.y) * (1.0 - step(29.15, input.positionOS.y));
                float course = frac((input.positionOS.y - 1.55) / 2.5);
                float joint = 1.0 - smoothstep(0.0, 0.34, course);
                joint = joint * joint;
                float block = step(0.5, frac((input.positionOS.y - 1.55) / 5.0));
                float around = frac(atan2(input.positionOS.z, input.positionOS.x) * 0.955 + block * 0.37);
                float gap = smoothstep(0.0, 0.14, around) * smoothstep(0.0, 0.14, 1.0 - around);
                joint *= lerp(0.25, 1.0, gap);
                float roughness = SampleTriplanar(TEXTURE2D_ARGS(_RoughMap, sampler_RoughMap), input.positionWS, weights).r;
                roughness = saturate(lerp(roughness, 1.0, grime * 0.45));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float wrap = saturate(dot(normalWS, sun.direction));
                float3 color = albedo * (SampleSH(normalWS) + sun.color * sun.shadowAttenuation * wrap);
                float3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                float3 halfDir = SafeNormalize(sun.direction + viewDir);
                float smoothness = saturate(1.0 - roughness);
                float spec = pow(saturate(dot(normalWS, halfDir)), lerp(10.0, 48.0, smoothness)) * smoothness;
                spec *= lerp(1.0, 0.15, joint * inShaft);
                color += spec * sun.shadowAttenuation * sun.color * 0.15;

                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint lightIndex = 0; lightIndex < count; lightIndex++)
                {
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    color += albedo * extra.color * extra.distanceAttenuation * saturate(dot(normalWS, extra.direction));
                }
                #endif

                // Smaller staggered courses carry the detail between the structural bands.
                float angular = atan2(input.positionOS.z, input.positionOS.x) / TWO_PI;
                float courseY = input.positionOS.y / 0.48;
                float row = floor(courseY);
                float courseX = angular * 28.0 + fmod(row, 2.0) * 0.5;
                float2 cell = frac(float2(courseX, courseY));
                float2 edge = min(cell, 1.0 - cell);
                float mortar = 1.0 - smoothstep(0.013, 0.054, min(edge.x, edge.y));
                float variation = frac(sin(dot(float2(floor(courseX), row), float2(73.1, 19.6))) * 41717.4);
                float runoff = sin(angular * TWO_PI * 23.0 + sin(angular * TWO_PI * 53.0) * 2.0);
                runoff = smoothstep(0.63, 0.98, runoff) * lerp(0.27, 0.58, grime);
                float3 stone = (color + albedo * 0.18) * lerp(0.78, 1.14, variation);
                stone = lerp(stone, stone * float3(0.77, 0.80, 0.72), runoff);
                stone *= lerp(1.0, 0.48, mortar) * lerp(1.0, 0.64, joint);
                color = lerp(color, stone, inShaft);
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
