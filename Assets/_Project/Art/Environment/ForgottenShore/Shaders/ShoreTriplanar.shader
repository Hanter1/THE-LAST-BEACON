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
        _PathMap ("Path Albedo", 2D) = "white" {}
        _PathBump ("Path Normal", 2D) = "bump" {}
        _PathRough ("Path Roughness", 2D) = "gray" {}
        _PathColor ("Path Tint", Color) = (0.46, 0.38, 0.30, 1)
        _PathTileMetres ("Path Metres Per Tile", Float) = 1.1
        _CliffMap ("Cliff Albedo", 2D) = "white" {}
        _CliffBump ("Cliff Normal", 2D) = "bump" {}
        _CliffRough ("Cliff Roughness", 2D) = "gray" {}
        _CliffColor ("Cliff Tint", Color) = (0.82, 0.80, 0.78, 1)
        _CliffTileMetres ("Cliff Metres Per Tile", Float) = 3.2
        _CliffStrength ("Cliff Blend", Range(0, 1)) = 0
        _GroundVariation ("Ground Variation", Range(0, 1)) = 0
        _HighTint ("Plateau Tint", Color) = (1.08, 0.98, 0.86, 1)
        _LowTint ("Low Slope Tint", Color) = (0.86, 0.86, 0.88, 1)
        _MossTint ("Moss Tint", Color) = (0.62, 0.70, 0.46, 1)
        _WetTint ("Wet Shore Tint", Color) = (0.42, 0.42, 0.44, 1)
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
            TEXTURE2D(_PathMap);
            SAMPLER(sampler_PathMap);
            TEXTURE2D(_PathBump);
            SAMPLER(sampler_PathBump);
            TEXTURE2D(_PathRough);
            SAMPLER(sampler_PathRough);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EdgeTint;
                float4 _CliffColor;
                float4 _PathColor;
                float _TileMetres;
                float _NormalScale;
                float _DetailStrength;
                float _EdgeWidth;
                float _EdgeTileMetres;
                float _PathBlend;
                float _PathTileMetres;
                float _CliffTileMetres;
                float _CliffStrength;
                float _GroundVariation;
                float4 _HighTint;
                float4 _LowTint;
                float4 _MossTint;
                float4 _WetTint;
            CBUFFER_END
            float4 _ShoreWeather;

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

            float3 SamplePathNormal(float3 positionWS, float3 normalWS, float3 weights)
            {
                float scale = 1.0 / max(_PathTileMetres, 0.05);
                float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D(_PathBump, sampler_PathBump, positionWS.zy * scale), _NormalScale);
                float3 ny = UnpackNormalScale(SAMPLE_TEXTURE2D(_PathBump, sampler_PathBump, positionWS.xz * scale), _NormalScale);
                float3 nz = UnpackNormalScale(SAMPLE_TEXTURE2D(_PathBump, sampler_PathBump, positionWS.xy * scale), _NormalScale);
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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float3 GroundTint(float3 positionWS, float3 meshNormal)
            {
                float2 xz = positionWS.xz;
                float broad = ValueNoise(xz / 11.0) * 0.62 + ValueNoise(xz / 4.3 + 17.0) * 0.38;
                float fine = ValueNoise(xz / 1.6 + 41.0);
                float high = smoothstep(14.0, 21.0, positionWS.y);
                float wet = 1.0 - smoothstep(-0.6, 2.8, positionWS.y);
                float flat = smoothstep(0.82, 0.96, meshNormal.y);

                float3 tint = lerp(_LowTint.rgb, _HighTint.rgb, high);
                float moss = smoothstep(0.52, 0.74, broad) * flat * (1.0 - wet);
                tint = lerp(tint, tint * _MossTint.rgb * 1.45, moss);
                float blotch = smoothstep(0.25, 0.75, broad);
                tint *= lerp(0.6, 1.5, blotch) * lerp(0.86, 1.12, fine);
                tint = lerp(tint, _WetTint.rgb, wet * 0.85);
                return tint;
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

                if (_GroundVariation > 0.001)
                {
                    albedo *= lerp(1.0, GroundTint(input.positionWS, meshNormal), _GroundVariation);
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

                float pathMask = saturate(input.path);
                float shoulder = smoothstep(0.10, 0.38, pathMask) * (1.0 - smoothstep(0.60, 0.90, pathMask));
                float edgeNoise = ValueNoise(input.positionWS.xz * 0.72) * 0.65
                    + ValueNoise(input.positionWS.xz * 2.1) * 0.35 - 0.5;
                float path = smoothstep(0.25, 0.79, pathMask + edgeNoise * shoulder * 0.66) * _PathBlend;
                if (path > 0.001)
                {
                    float3 pathAlbedo = SampleTriplanar(TEXTURE2D_ARGS(_PathMap, sampler_PathMap), input.positionWS, weights, _PathTileMetres).rgb * _PathColor.rgb;
                    float worn = sin(input.positionWS.x * 0.21) * sin(input.positionWS.z * 0.17);
                    worn = worn * 0.5 + 0.5;
                    pathAlbedo *= lerp(0.78, 1.0, worn);
                    if (_GroundVariation > 0.001)
                    {
                        float trodden = ValueNoise(input.positionWS.xz / 6.5 + 7.0) * 0.6 + ValueNoise(input.positionWS.xz / 2.2 + 29.0) * 0.4;
                        float3 pathTint = lerp(float3(0.74, 0.76, 0.80), float3(1.12, 1.04, 0.94), trodden);
                        pathTint = lerp(pathTint, _WetTint.rgb, 1.0 - smoothstep(-0.6, 2.8, input.positionWS.y));
                        pathAlbedo *= lerp(1.0, pathTint, _GroundVariation);
                    }

                    albedo = lerp(albedo, pathAlbedo * 1.25, path);
                    normalWS = normalize(lerp(normalWS, SamplePathNormal(input.positionWS, meshNormal, weights), path));
                    float pathRough = SampleTriplanar(TEXTURE2D_ARGS(_PathRough, sampler_PathRough), input.positionWS, weights, _PathTileMetres).r;
                    roughness = lerp(roughness, pathRough, path);
                }
                // Water lingers longer on level stone and in the pebbled trail.
                float wet = _ShoreWeather.y * lerp(0.58, 1.0, max(path, saturate(meshNormal.y)));
                float patchWet = lerp(0.55, 1.0, ValueNoise(input.positionWS.xz * 0.74));
                wet *= patchWet;
                // Break up the floor into intermittent shingle and exposed bedrock.
                // The blend falls away irregularly toward the walls and the descent.
                float2 arenaOffset = input.positionWS.xz - float2(30.0, 22.0);
                float arenaNoise = ValueNoise(input.positionWS.xz * 0.26);
                float basin = 1.0 - smoothstep(8.0, 17.0, length(arenaOffset) + arenaNoise * 4.0);
                basin *= _GroundVariation * (1.0 - smoothstep(5.4, 7.2, input.positionWS.y));
                float arenaFloor = basin * smoothstep(0.62, 0.91, meshNormal.y);
                if (arenaFloor > 0.001)
                {
                    float shingle = smoothstep(0.22, 0.78, arenaNoise) * arenaFloor * (1.0 - path);
                    float3 gravel = SampleTriplanar(TEXTURE2D_ARGS(_PathMap, sampler_PathMap),
                        input.positionWS, weights, _PathTileMetres).rgb * float3(0.38, 0.37, 0.34);
                    albedo = lerp(albedo, gravel, shingle * 0.74);
                    roughness = lerp(roughness, 0.63, arenaFloor * 0.48);
                }
                albedo *= lerp(1.0, lerp(0.56, 0.79, path), wet);
                float smoothness = saturate(1.0 - lerp(roughness, 0.25, wet));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float sunNdL = saturate(dot(normalWS, sun.direction));
                float3 color = albedo * sun.color * sunNdL * sun.shadowAttenuation;
                color += albedo * SampleSH(normalWS);
                // A little diffuse sky in the gravel keeps the tread legible in heavy rain.
                color += albedo * path * _ShoreWeather.x * float3(0.28, 0.30, 0.32);
                color += albedo * arenaFloor * _ShoreWeather.x * float3(0.18, 0.19, 0.21);

                float3 view = SafeNormalize(GetCameraPositionWS() - input.positionWS);
                float3 sunHalf = SafeNormalize(sun.direction + view);
                float backgroundGlare = lerp(1.0, 0.47, basin * (1.0 - arenaFloor));
                color += sun.color * pow(saturate(dot(normalWS, sunHalf)), lerp(8.0, 64.0, smoothness)) * smoothness * sun.shadowAttenuation * (0.08 + wet * 0.20 * backgroundGlare);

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
