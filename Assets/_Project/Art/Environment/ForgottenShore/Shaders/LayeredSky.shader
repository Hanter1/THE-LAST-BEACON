Shader "TheLastBeacon/LayeredSky"
{
    Properties
    {
        _MainTex ("Sky", 2D) = "white" {}
        _Tint ("Tint", Color) = (0.78, 0.80, 0.84, 1)
        _Exposure ("Exposure", Float) = 0.44
        _Contrast ("Contrast", Float) = 2.4
        _Pivot ("Pivot", Float) = 0.78
        _Rotation ("Rotation", Range(0, 360)) = 0
        _ZenithTint ("Zenith Tint", Color) = (1, 1, 1, 1)
        _GlowColor ("Horizon Glow", Color) = (0, 0, 0, 1)
        _GlowAzimuth ("Glow Azimuth", Range(0, 360)) = 0
        _GlowSpread ("Glow Spread", Float) = 2.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_HDR;
            float4 _Tint;
            float _Exposure;
            float _Contrast;
            float _Pivot;
            float _Rotation;
            float4 _ZenithTint;
            float4 _GlowColor;
            float _GlowAzimuth;
            float _GlowSpread;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            float3 RotateY(float3 direction, float degrees)
            {
                float s, c;
                sincos(radians(degrees), s, c);
                return float3(c * direction.x + s * direction.z, direction.y, -s * direction.x + c * direction.z);
            }

            float2 LatLong(float3 direction)
            {
                float3 n = normalize(direction);
                float latitude = acos(clamp(n.y, -1.0, 1.0));
                float longitude = atan2(n.z, n.x);
                float2 sphere = float2(longitude, latitude) * float2(0.5 / PI, 1.0 / PI);
                return float2(0.5, 1.0) - sphere;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 rotated = RotateY(input.positionOS.xyz, _Rotation);
                output.positionCS = TransformObjectToHClip(rotated);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 sampleHdr = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, LatLong(input.direction));
                float3 color = DecodeHDREnvironment(sampleHdr, _MainTex_HDR);
                float luma = max(dot(color, float3(0.2126, 0.7152, 0.0722)), 0.0001);
                float shaped = _Pivot * pow(luma / _Pivot, _Contrast);
                color *= shaped / luma;
                float3 n = normalize(input.direction);
                float up = smoothstep(0.02, 0.65, n.y);
                color *= lerp(_Tint.rgb, _ZenithTint.rgb, up) * 4.59479380 * _Exposure;

                float2 glowDir;
                sincos(radians(_GlowAzimuth), glowDir.x, glowDir.y);
                float toward = saturate(dot(normalize(n.xz + 1e-5), glowDir) * 0.5 + 0.5);
                float band = 1.0 - smoothstep(-0.04, 0.32, n.y);
                band *= smoothstep(-0.12, 0.0, n.y);
                float glow = band * pow(toward, _GlowSpread);
                color += _GlowColor.rgb * glow * lerp(0.6, 1.0, saturate(luma * 3.0));
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
