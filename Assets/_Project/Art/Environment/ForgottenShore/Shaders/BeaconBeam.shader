Shader "TheLastBeacon/BeaconBeam"
{
    Properties
    {
        _Color ("Color", Color) = (1.0, 0.82, 0.55, 1)
        _Intensity ("Intensity", Float) = 0.16
        _EdgeSoftness ("Edge Softness", Float) = 1.6
    }

    SubShader
    {
        // Additive and unlit. It never writes depth, so it cannot hide anything.
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BeaconBeam"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite Off
            Blend One One
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Intensity;
                float _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float along = input.uv.y;
                float fade = pow(saturate(1.0 - along), 1.6) * smoothstep(0.0, 0.05, along);

                float3 view = SafeNormalize(GetCameraPositionWS() - input.positionWS);
                float facing = abs(dot(normalize(input.normalWS), view));
                float edge = pow(facing, _EdgeSoftness);
                float3 axis = normalize(mul((float3x3)UNITY_MATRIX_M, float3(0, 0, 1)));
                float aligned = abs(dot(axis, view));
                edge = lerp(edge, smoothstep(0.0, 0.6, facing), smoothstep(0.55, 0.98, aligned));

                float dust = 0.82 + 0.18 * sin(along * 23.0 - _Time.y * 0.9 + input.uv.x * 6.2832 * 3.0);

                float3 color = _Color.rgb * (_Intensity * fade * edge * dust);
                color = MixFogColor(color, float3(0, 0, 0), input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
