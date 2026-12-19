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
                float2 uv : TEXCOORD0;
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

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(cell);
                float b = Hash21(cell + float2(1, 0));
                float c = Hash21(cell + float2(0, 1));
                float d = Hash21(cell + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Analytic slope of smooth value noise. Fade subpixel ripples before they sparkle.
            float2 Ripple(float2 p, float footprint)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + 1.0);
                float2 slope = float2(b - a, c - a) + (a - b - c + d) * u.yx;
                return slope * (6.0 * f * (1.0 - f)) * (1.0 - smoothstep(0.25, 1.0, footprint));
            }

            float Surf(float2 xz, float gap, float crest, float grain)
            {
                float pulse = 0.5 + 0.5 * sin(_Time.y * 1.26 + dot(xz, float2(0.16, 0.09)));
                float reach = max(_FoamDistance, 0.2) * (0.22 + 0.48 * pulse + 0.48 * crest) * (0.52 + grain);
                float wash = gap / reach;
                float edge = 1.0 - smoothstep(0.02, 0.22 + grain * 0.28, wash);
                float broken = smoothstep(0.34, 0.62, grain - 0.18 * wash);
                float front = 1.0 - smoothstep(0.02, 0.18, abs(wash - 0.68 + 0.46 * (grain - 0.5)));
                return saturate(edge * (0.15 + 0.8 * grain) + broken * (1.0 - smoothstep(0.1, 1.0, wash)) + front * grain);
            }

            float Waves(float2 xz, out float2 gradient)
            {
                float2 a, b, c, d;
                float height = Wave(xz, _WaveDirA.xy, _WaveA.xyz, a);
                height += Wave(xz, _WaveDirB.xy, _WaveB.xyz, b);
                height += Wave(xz, float2(0.54, 0.84), float3(0.18, 0.32, 1.14), c);
                height += Wave(xz, float2(-0.47, 0.88), float3(0.10, 0.61, 1.68), d);
                // Sharpen crests and flatten troughs, using the same derivative for lighting.
                gradient = (a + b + c + d) * (1.0 + 0.9 * height);
                return height + 0.45 * height * height - 0.04;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float2 gradient;
                // Keep the distant rim level where the finite sea meets the sky.
                float2 rim = abs(input.uv * 2.0 - 1.0);
                world.y += Waves(world.xz, gradient) * (1.0 - smoothstep(0.80, 1.0, max(rim.x, rim.y)));
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world;
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float2 gradient;
                float height = Waves(xz, gradient);
                float pixel = max(length(ddx(xz)), length(ddy(xz)));
                float2 wind = float2(0.31, 0.52) * _Time.y;
                float2 flow = xz + wind + gradient * 1.7;
                float2 chop = Ripple(flow * 0.86, pixel * 0.86);
                float2 detail = Ripple((xz - wind * 0.47 + chop * 0.09) * 3.2, pixel * 3.2);
                gradient += chop * 0.16 + detail * 0.11;
                gradient += Ripple((flow + detail * 0.02) * 9.0, pixel * 9.0) * 0.065;
                float3 normalWS = normalize(float3(-gradient.x, 1.0, -gradient.y));

                float crest = smoothstep(0.25, 0.86, height);
                float grain = lerp(ValueNoise(flow * 0.68), 0.5, saturate(pixel * 0.56)) * 0.55;
                grain += lerp(ValueNoise(xz * 2.9 - wind), 0.5, saturate(pixel * 2.6)) * 0.3;
                grain += lerp(ValueNoise(flow * 10.0), 0.5, saturate(pixel * 8.0)) * 0.15;
                float shore = crest * smoothstep(0.80, 1.03, grain + height * 0.46) * (1.0 - smoothstep(75.0, 155.0, input.screenPos.w));
                float rawDepth = SampleSceneDepth(input.screenPos.xy / input.screenPos.w);
                float gap = max(0.0, LinearEyeDepth(rawDepth, _ZBufferParams) - input.screenPos.w);
                float depthFade = smoothstep(0.0, 8.0, gap);
                if (gap < max(_FoamDistance, 0.2) * 1.8)
                    shore = max(shore, Surf(xz, gap, crest, grain));

                float3 albedo = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthFade);
                albedo += float3(0.008, 0.061, 0.063) * (0.18 + crest + 0.55 * (1.0 - depthFade));

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float sunNdL = saturate(dot(normalWS, sun.direction) * 0.65 + 0.35);
                float3 color = albedo * sun.color * sunNdL * sun.shadowAttenuation;
                color += albedo * SampleSH(normalWS);

                float3 view = SafeNormalize(GetCameraPositionWS() - input.positionWS);
                float3 sunHalf = SafeNormalize(sun.direction + view);
                float spec = pow(saturate(dot(normalWS, sunHalf)), lerp(60.0, 340.0, _Smoothness));
                color += sun.color * spec * _Specular * _Smoothness * sun.shadowAttenuation;

                float fresnel = pow(1.0 - saturate(dot(normalWS, view)), 4.0);
                float sky = smoothstep(-0.2, 0.65, reflect(-view, normalWS).y);
                color = lerp(color, _ReflectColor.rgb * lerp(0.36, 0.95, sky), 0.045 + fresnel * 0.48);
                float3 foam = _FoamColor.rgb * (sun.color * lerp(0.55, 1.0, sun.shadowAttenuation) * 0.6 + SampleSH(float3(0, 1, 0)));
                color = lerp(color, foam + _FoamColor.rgb * 0.24, shore);
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
