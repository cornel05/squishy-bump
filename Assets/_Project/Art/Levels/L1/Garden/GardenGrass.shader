Shader "SquishyBump/Garden Grass"
{
    Properties
    {
        _HorizonColor ("Horizon haze", Color) = (0.70, 0.86, 0.96, 1)
        _BaseColor ("Grass colour", Color) = (0.82, 1.06, 0.78, 1)
        _SandColor ("Sand colour", Color) = (0.98, 0.91, 0.76, 1)
        _SoilColor ("Garden bed soil", Color) = (0.40, 0.27, 0.16, 1)
        _SeaLevel ("Sea level", Float) = 0.35
        [NoScaleOffset] _GrassMap ("Lawn colour", 2D) = "white" {}
        [NoScaleOffset][Normal] _GrassNormal ("Lawn normal", 2D) = "bump" {}
        [NoScaleOffset] _GrassRough ("Lawn roughness", 2D) = "gray" {}
        [NoScaleOffset] _SandMap ("Sand colour", 2D) = "white" {}
        [NoScaleOffset][Normal] _SandNormal ("Sand normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GrassMap);
            SAMPLER(sampler_GrassMap);
            TEXTURE2D(_GrassNormal);
            SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_GrassRough);
            SAMPLER(sampler_GrassRough);
            TEXTURE2D(_SandMap);
            SAMPLER(sampler_SandMap);
            TEXTURE2D(_SandNormal);
            SAMPLER(sampler_SandNormal);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _SandColor;
                half4 _SoilColor;
                half4 _HorizonColor;
                half _SeaLevel;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = smoothstep(0, 1, frac(p));
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1), f.x), f.y);
            }

            float2 RotateUV(float2 p, float cosA, float sinA)
            {
                return float2(p.x * cosA - p.y * sinA, p.x * sinA + p.y * cosA);
            }

            half3 RotateNormalXY(half3 nTS, half cosA, half sinA)
            {
                return half3(nTS.x * cosA + nTS.y * sinA, -nTS.x * sinA + nTS.y * cosA, nTS.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;

                // Dual non-commensurate rotated UV sampling eliminates tiling at every camera distance.
                const float c1 = 0.92388, s1 = 0.38268;
                const float c2 = 0.64279, s2 = -0.76604;
                float2 uv1 = RotateUV(xz, c1, s1) / 2.15;
                float2 uv2 = RotateUV(xz, c2, s2) / 5.15 + float2(0.37, 0.61);
                half blend = smoothstep(0.25, 0.75, Noise(xz * 0.24 + 11.3));

                half3 gCol1 = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, uv1).rgb;
                half3 gCol2 = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, uv2).rgb;
                half3 grassTex = lerp(gCol1, gCol2, blend);

                half3 gNorm1 = RotateNormalXY(UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassNormal, sampler_GrassNormal, uv1), 1.55h), c1, s1);
                half3 gNorm2 = RotateNormalXY(UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassNormal, sampler_GrassNormal, uv2), 1.55h), c2, s2);
                half3 grassNormTS = normalize(lerp(gNorm1, gNorm2, blend));

                half gRough1 = SAMPLE_TEXTURE2D(_GrassRough, sampler_GrassRough, uv1).r;
                half gRough2 = SAMPLE_TEXTURE2D(_GrassRough, sampler_GrassRough, uv2).r;
                half grassRough = lerp(gRough1, gRough2, blend);

                float2 sUv1 = RotateUV(xz, c2, s2) / 2.4;
                float2 sUv2 = RotateUV(xz, c1, s1) / 5.7 + float2(0.19, 0.73);
                half3 sandTex = lerp(
                    SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, sUv1).rgb,
                    SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, sUv2).rgb,
                    blend);
                half3 sNorm1 = RotateNormalXY(UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, sUv1), 1.15h), c2, s2);
                half3 sNorm2 = RotateNormalXY(UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, sUv2), 1.15h), c1, s1);
                half3 sandNormTS = normalize(lerp(sNorm1, sNorm2, blend));

                half3 nWS = normalize(input.normalWS);

                // Sharp fence boundary for grass vs outer coastal beach sand; organic edge around pool & beds inside.
                half edgeNoise = (Noise(xz * 0.45) - 0.5h) * 0.20h + (Noise(xz * 2.1) - 0.5h) * 0.14h;
                half exteriorSand = smoothstep(0.92h, 0.99h, input.color.r);
                half innerSand = saturate((input.color.r + edgeNoise * 0.9h - 0.30h) * 2.9h);
                half sandW = saturate(max(innerSand, exteriorSand));
                half soilW = saturate((input.color.g + edgeNoise * 0.75h - 0.34h) * 3.1h) * (1.0h - sandW * 0.85h);

                half broadA = Noise(xz * 0.042 + 3.1h);
                half broadB = Noise(xz * 0.13 + 17.4h);
                half patchMix = smoothstep(0.18h, 0.84h, lerp(broadA, broadB, 0.42h));
                half3 lushHue = half3(0.66h, 0.92h, 0.52h);
                half3 warmHue = half3(1.26h, 1.24h, 0.70h);
                half3 meadowShift = lerp(lushHue, warmHue, saturate(lerp(patchMix, input.color.b, 0.35h)));

                half clumpContrast = lerp(0.84h, 1.16h, Noise(xz * 0.52 + 8.3h))
                                   * lerp(0.90h, 1.10h, Noise(xz * 1.75 + 21.7h));
                half valueContrast = lerp(0.76h, 1.22h, patchMix);
                half3 grassAlbedo = grassTex * _BaseColor.rgb * 1.45h * meadowShift * valueContrast * clumpContrast;

                half sandWave = sin(xz.x * 0.35h + xz.y * 0.25h + Noise(xz * 0.18h) * 3.0h) * 0.035h;
                half wet = smoothstep(_SeaLevel + 0.28h, _SeaLevel - 0.05h, input.positionWS.y);
                half3 sandAlbedo = sandTex * _SandColor.rgb * 1.18h * lerp(0.92h, 1.08h, Noise(xz * 0.22 + 7.2h) + sandWave);
                sandAlbedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.76h, 0.70h, 0.60h), wet);
                half3 soilAlbedo = _SoilColor.rgb * lerp(0.74h, 1.22h, Noise(xz * 5.8 + 5.1h));

                half3 albedo = lerp(grassAlbedo, sandAlbedo, sandW);
                albedo = lerp(albedo, soilAlbedo, soilW);
                albedo *= input.color.a;

                half3 tWS = normalize(half3(1.0h, 0.0h, 0.0h) - nWS * nWS.x);
                half3 bWS = normalize(cross(nWS, tWS));
                half3 nTS = normalize(lerp(grassNormTS, sandNormTS, saturate(sandW + soilW * 0.6h)));
                half macroWeight = 1.0h - sandW * 0.65h;
                half macroBx = ((Noise(xz * 0.42 + 19.0h) - 0.5h) * 0.24h + (Noise(xz * 1.45 + 7.0h) - 0.5h) * 0.12h) * macroWeight;
                half macroBz = ((Noise(xz * 0.42 + 71.0h) - 0.5h) * 0.24h + (Noise(xz * 1.45 + 43.0h) - 0.5h) * 0.12h) * macroWeight;
                half3 normal = normalize(tWS * nTS.x + bWS * nTS.y + nWS * nTS.z + half3(macroBx, 0.0h, macroBz));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif

                half ndotl = saturate(dot(normal, sun.direction));
                half direct = ndotl * sun.shadowAttenuation;
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 halfVec = normalize(sun.direction + viewDir);
                half rough = lerp(lerp(grassRough, lerp(0.84h, 0.34h, wet), sandW), 0.92h, soilW);
                half spec = pow(saturate(dot(normal, halfVec)), lerp(22.0h, 8.0h, rough)) * (1.0h - rough) * 0.16h * sun.shadowAttenuation;

                half3 ambient = lerp(half3(0.46h, 0.54h, 0.56h), half3(0.58h, 0.66h, 0.62h), saturate(nWS.y)) * 0.72h;
                half3 lit = albedo * (ambient + sun.color * direct * 1.12h) + sun.color * spec;

                half haze = smoothstep(175.0h, 305.0h, distance(xz, _WorldSpaceCameraPos.xz));
                return half4(lerp(lit, _HorizonColor.rgb, haze), 1.0h);
            }
            ENDHLSL
        }
    }
}
