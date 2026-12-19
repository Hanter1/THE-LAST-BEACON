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
            float4 _ShoreWeather;
            float4 _ShoreLightning;
            float _ShoreCloudDrift;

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

            float CloudHash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float CloudNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(CloudHash(cell), CloudHash(cell + float2(1, 0)), f.x),
                    lerp(CloudHash(cell + float2(0, 1)), CloudHash(cell + 1.0), f.x), f.y);
            }

            float LightningOffset(float height, float seed)
            {
                float segment = height * 64.0;
                float index = floor(segment);
                return lerp(CloudHash(float2(index, seed)), CloudHash(float2(index + 1.0, seed)), frac(segment)) - 0.5;
            }

            float3 StormSky(float3 color, float3 n)
            {
                float2 p = n.xz / (max(0.0, n.y) + 0.22) * 2.6;
                p += float2(-0.84, 0.54) * _ShoreCloudDrift;
                float layer = CloudNoise(p) * 0.56 + CloudNoise(p * 2.6 + 12.4) * 0.29
                    + CloudNoise(p * 6.3 - 19.0) * 0.15;
                float cover = smoothstep(0.20, 0.68, layer) * smoothstep(-0.04, 0.16, n.y);
                float3 dark = lerp(float3(0.09, 0.13, 0.22), float3(0.018, 0.024, 0.046), cover);
                color = lerp(color, dark, _ShoreWeather.x * lerp(0.53, 0.94, cover));
                if (_ShoreLightning.z > 0.001)
                {
                    float2 aim = _ShoreLightning.xy;
                    float lateral = dot(n.xz, float2(-aim.y, aim.x));
                    float forward = saturate(dot(n.xz, aim));
                    float altitude = n.y;
                    float seed = _ShoreLightning.w * 5.0;
                    float zigzag = LightningOffset(altitude, seed) * 0.069;
                    float width = abs(lateral - zigzag);
                    float visible = smoothstep(0.0, 0.035, altitude) * (1.0 - smoothstep(0.42, 0.51, altitude));
                    float core = 1.0 - smoothstep(0.0008, 0.0036, width);
                    float branchFall = saturate((0.29 - altitude) / 0.19);
                    float branchPath = LightningOffset(0.29, seed) * 0.069 + 0.092 * branchFall
                        + LightningOffset(altitude, seed + 7.9) * 0.029 * branchFall;
                    float branch = (1.0 - smoothstep(0.0006, 0.0026, abs(lateral - branchPath)))
                        * smoothstep(0.10, 0.18, altitude) * step(altitude, 0.29);
                    float halo = exp(-width * 12.0) * smoothstep(-0.1, 0.22, altitude);
                    color += float3(0.60, 0.74, 1.0) * _ShoreLightning.z * pow(forward, 3.0)
                        * ((core + branch * 0.6) * visible * 5.0 + halo * lerp(0.48, 0.90, cover));
                }
                return color;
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
                if (_ShoreWeather.x > 0.001)
                    color = StormSky(color, normalize(RotateY(input.direction, _Rotation)));
                return float4(color, 1);
            }
            ENDHLSL
        }
    }
}
