Shader "TheLastBeacon/ShoreTriplanar"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _RoughMap ("Roughness", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (0.72, 0.74, 0.76, 1)
        _TileMetres ("Metres Per Tile", Float) = 1.8
        _NormalScale ("Normal Scale", Range(0, 2)) = 1
        _DetailMap ("Detail Albedo", 2D) = "white" {}
        _DetailStrength ("Detail Blend", Range(0, 1)) = 0
        _EdgeWidth ("Edge Blend", Range(0, 0.5)) = 0
        _EdgeTileMetres ("Edge Tile Metres", Float) = 4.6
        _EdgeTint ("Edge Tint", Color) = (0.7, 0.72, 0.74, 1)
        _PathBlend ("Path Blend", Range(0, 1)) = 0
        _CliffMap ("Cliff Albedo", 2D) = "white" {}
        _CliffBump ("Cliff Normal", 2D) = "bump" {}
        _CliffRough ("Cliff Roughness", 2D) = "gray" {}
        _CliffColor ("Cliff Tint", Color) = (0.82, 0.80, 0.78, 1)
        _CliffTileMetres ("Cliff Metres Per Tile", Float) = 3.2
        _CliffStrength ("Cliff Blend", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "UniversalMaterialType" = "Lit"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap);
            SAMPLER(sampler_RoughMap);
            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);
            TEXTURE2D(_CliffMap);
            SAMPLER(sampler_CliffMap);
            TEXTURE2D(_CliffBump);
            SAMPLER(sampler_CliffBump);
            TEXTURE2D(_CliffRough);
            SAMPLER(sampler_CliffRough);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EdgeTint;
                float4 _CliffColor;
                float _TileMetres;
                float _NormalScale;
                float _DetailStrength;
                float _EdgeWidth;
                float _EdgeTileMetres;
                float _PathBlend;
                float _CliffTileMetres;
                float _CliffStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float path : TEXCOORD4;
            };

            float3 BlendWeights(float3 normalWS)
            {
                float3 weights = abs(normalWS);
                weights = pow(max(weights, 0.0001), 4.0);
                return weights / (weights.x + weights.y + weights.z);
            }

            float4 SampleTriplanar(TEXTURE2D_PARAM(tex, samp), float3 positionWS, float3 weights, float tileMetres)
            {
                float scale = 1.0 / max(tileMetres, 0.05);
                float4 x = SAMPLE_TEXTURE2D(tex, samp, positionWS.zy * scale);
                float4 y = SAMPLE_TEXTURE2D(tex, samp, positionWS.xz * scale);
                float4 z = SAMPLE_TEXTURE2D(tex, samp, positionWS.xy * scale);
                return x * weights.x + y * weights.y + z * weights.z;
            }

            float3 SampleTriplanarNormal(float3 positionWS, float3 normalWS, float3 weights)
            {
                float scale = 1.0 / max(_TileMetres, 0.05);
                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.zy * scale), _NormalScale);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.xz * scale), _NormalScale);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, positionWS.xy * scale), _NormalScale);
                nx = float3(nx.xy + normalWS.zy, abs(nx.z) * normalWS.x);
                ny = float3(ny.xy + normalWS.xz, abs(ny.z) * normalWS.y);
                nz = float3(nz.xy + normalWS.xy, abs(nz.z) * normalWS.z);
                return normalize(nx.zyx * weights.x + ny.xzy * weights.y + nz.xyz * weights.z);
            }

            float3 SampleCliffNormal(float3 positionWS, float3 normalWS, float3 weights)
            {
                float scale = 1.0 / max(_CliffTileMetres, 0.05);
                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(_CliffBump, sampler_CliffBump, positionWS.zy * scale), _NormalScale);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(_CliffBump, sampler_CliffBump, positionWS.xz * scale), _NormalScale);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(_CliffBump, sampler_CliffBump, positionWS.xy * scale), _NormalScale);
                nx = float3(nx.xy + normalWS.zy, abs(nx.z) * normalWS.x);
                ny = float3(ny.xy + normalWS.xz, abs(ny.z) * normalWS.y);
                nz = float3(nz.xy + normalWS.xy, abs(nz.z) * normalWS.z);
                return normalize(nx.zyx * weights.x + ny.xzy * weights.y + nz.xyz * weights.z);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                output.uv = input.uv;
                output.path = saturate(1.0 - input.color.r);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 meshNormal = normalize(input.normalWS);
                float3 weights = BlendWeights(meshNormal);
                float3 normalWS = SampleTriplanarNormal(input.positionWS, meshNormal, weights);
                float3 albedo = SampleTriplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), input.positionWS, weights, _TileMetres).rgb * _BaseColor.rgb;
                float patch = sin(input.positionWS.x * 0.041) * sin(input.positionWS.z * 0.033);
                patch = patch * 0.5 + 0.5;
                albedo *= lerp(0.86, 1.08, patch);
                if (_DetailStrength > 0.001)
                {
                    float3 detail = SampleTriplanar(TEXTURE2D_ARGS(_DetailMap, sampler_DetailMap), input.positionWS, weights, max(_TileMetres * 1.65, 0.05)).rgb * _BaseColor.rgb;
                    float mix = sin(input.positionWS.x * 0.09 + 1.7) * sin(input.positionWS.z * 0.07);
                    mix = saturate(mix * 0.5 + 0.5);
                    albedo = lerp(albedo, detail, mix * _DetailStrength);
                }

                if (_EdgeWidth > 0.001)
                {
                    float side = min(input.uv.x, 1.0 - input.uv.x);
                    float edge = smoothstep(0.0, _EdgeWidth, side);
                    float3 shore = SampleTriplanar(TEXTURE2D_ARGS(_DetailMap, sampler_DetailMap), input.positionWS, weights, max(_EdgeTileMetres, 0.05)).rgb * _EdgeTint.rgb;
                    float shorePatch = sin(input.positionWS.x * 0.041) * sin(input.positionWS.z * 0.033);
                    shorePatch = shorePatch * 0.5 + 0.5;
                    shore *= lerp(0.86, 1.08, shorePatch);
                    albedo = lerp(shore, albedo, edge);
                }

                float roughness = SampleTriplanar(TEXTURE2D_ARGS(_RoughMap, sampler_RoughMap), input.positionWS, weights, _TileMetres).r;
                if (_CliffStrength > 0.001)
                {
                    float cliff = smoothstep(0.78, 0.42, meshNormal.y) * _CliffStrength * (1.0 - saturate(input.path));
                    float3 cliffAlbedo = SampleTriplanar(TEXTURE2D_ARGS(_CliffMap, sampler_CliffMap), input.positionWS, weights, _CliffTileMetres).rgb * _CliffColor.rgb;
                    albedo = lerp(albedo, cliffAlbedo, cliff);
                    normalWS = normalize(lerp(normalWS, SampleCliffNormal(input.positionWS, meshNormal, weights), cliff));
                    float cliffRough = SampleTriplanar(TEXTURE2D_ARGS(_CliffRough, sampler_CliffRough), input.positionWS, weights, _CliffTileMetres).r;
                    roughness = lerp(roughness, cliffRough, cliff);
                }

                albedo = lerp(albedo, albedo * float3(0.70, 0.68, 0.64), saturate(input.path) * _PathBlend);
                float smoothness = saturate(1.0 - roughness);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float sunNdL = saturate(dot(normalWS, sun.direction));
                float3 color = albedo * sun.color * sunNdL * sun.shadowAttenuation;
                color += albedo * SampleSH(normalWS);

                float3 view = SafeNormalize(GetCameraPositionWS() - input.positionWS);
                float3 sunHalf = SafeNormalize(sun.direction + view);
                color += sun.color * pow(saturate(dot(normalWS, sunHalf)), lerp(8.0, 64.0, smoothness)) * smoothness * sun.shadowAttenuation * 0.08;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    float ndl = saturate(dot(normalWS, light.direction));
                    float atten = light.distanceAttenuation * light.shadowAttenuation;
                    color += albedo * light.color * ndl * atten;
                LIGHT_LOOP_END
                #endif

                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
