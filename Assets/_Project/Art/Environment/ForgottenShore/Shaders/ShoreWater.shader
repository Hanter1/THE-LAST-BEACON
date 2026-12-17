Shader "TheLastBeacon/ShoreWater"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.020, 0.040, 0.050, 1)
        _ShallowColor ("Shallow", Color) = (0.055, 0.078, 0.086, 1)
        _FoamColor ("Foam", Color) = (0.40, 0.44, 0.46, 1)
        _ReflectColor ("Reflect", Color) = (0.46, 0.52, 0.58, 1)
        _WaveA ("Wave A (amp, freq, speed)", Vector) = (0.32, 0.20, 0.45, 0)
        _WaveB ("Wave B (amp, freq, speed)", Vector) = (0.16, 0.46, 0.32, 0)
        _WaveDirA ("Direction A", Vector) = (0.92, 0.28, 0, 0)
        _WaveDirB ("Direction B", Vector) = (-0.22, 0.88, 0, 0)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.62
        _Specular ("Specular", Range(0, 1)) = 0.35
        _FoamDistance ("Foam Distance", Float) = 1.8
    }

    SubShader
    {
        // Drawn after the opaque depth copy so the shore foam can see the cliff.
        // ZWrite keeps it solid. The blend is off, so the sea is not glass.
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ShoreWater"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Blend One Zero
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor;
                float4 _ShallowColor;
                float4 _FoamColor;
                float4 _ReflectColor;
                float4 _WaveA;
                float4 _WaveB;
                float4 _WaveDirA;
                float4 _WaveDirB;
                float _Smoothness;
                float _Specular;
                float _FoamDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            float Wave(float2 xz, float2 direction, float3 wave, out float2 gradient)
            {
                direction = normalize(direction);
                float phase = dot(xz, direction) * wave.y + _Time.y * wave.z;
                float sine = sin(phase);
                float cosine = cos(phase);
                gradient = direction * (wave.y * wave.x * cosine);
                return sine * wave.x;
            }

            float Waves(float2 xz, out float2 gradient)
            {
                float2 gradA;
                float2 gradB;
                float height = Wave(xz, _WaveDirA.xy, _WaveA.xyz, gradA);
                height += Wave(xz, _WaveDirB.xy, _WaveB.xyz, gradB);
                gradient = gradA + gradB;
                return height;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float2 gradient;
                world.y += Waves(world.xz, gradient);
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world;
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 gradient;
                Waves(input.positionWS.xz, gradient);
                float3 normalWS = normalize(float3(-gradient.x * 3.5, 1.0, -gradient.y * 3.5));

                float2 screenUv = input.screenPos.xy / input.screenPos.w;
                float rawDepth = SampleSceneDepth(screenUv);
                float shore = 0.0;
                float depthFade = 1.0;
                if (rawDepth > 0.0001)
                {
                    float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                    float gap = sceneEye - input.screenPos.w;
                    depthFade = saturate(gap / 6.0);
                    float band = 1.0 - saturate(gap / max(_FoamDistance, 0.2));
                    float ripple = 0.5 + 0.5 * sin(dot(input.positionWS.xz, float2(0.42, 0.23)) + _Time.y * 1.1);
                    shore = smoothstep(0.2, 1.0, band) * lerp(0.45, 1.0, ripple);
                }

                float patch = 0.5 + 0.5 * sin(input.positionWS.x * 0.02 + _Time.y * 0.05);
                patch *= 0.5 + 0.5 * sin(input.positionWS.z * 0.017 - _Time.y * 0.04);
                float3 albedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(depthFade * 0.85 + 0.15));
                albedo = lerp(albedo, _ShallowColor.rgb, patch * 0.08);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float sunNdL = saturate(dot(normalWS, sun.direction) * 0.65 + 0.35);
                float3 color = albedo * sun.color * sunNdL * sun.shadowAttenuation;
                color += albedo * SampleSH(normalWS);

                float3 view = SafeNormalize(GetCameraPositionWS() - input.positionWS);
                float3 sunHalf = SafeNormalize(sun.direction + view);
                float spec = pow(saturate(dot(normalWS, sunHalf)), lerp(20.0, 72.0, _Smoothness));
                color += sun.color * spec * _Specular * _Smoothness * sun.shadowAttenuation;

                float fresnel = pow(1.0 - saturate(dot(normalWS, view)), 4.0);
                color = lerp(color, _ReflectColor.rgb, fresnel * 0.12);
                color = lerp(color, _FoamColor.rgb, shore * 0.5);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
