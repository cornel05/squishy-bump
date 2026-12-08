Shader "SquishyBump/Garden Tuft Wind"
{
    Properties
    {
        _HorizonColor ("Horizon haze", Color) = (0.67, 0.81, 0.78, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor;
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

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS);
                float phase = _Time.y * 2.3 + posWS.x * 0.41 + posWS.z * 0.29;
                float gust = sin(phase) * 0.048 + sin(phase * 1.85 + posWS.z * 0.65) * 0.022;
                half sway = input.color.a;
                posWS.xz += float2(0.86, 0.51) * (gust * sway);
                posWS.y -= abs(gust) * 0.18 * sway;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif

                float2 xz = input.positionWS.xz;
                half patchMix = smoothstep(0.18h, 0.84h, lerp(Noise(xz * 0.042 + 3.1h), Noise(xz * 0.13 + 17.4h), 0.42h));
                half patchTone = lerp(0.82h, 1.18h, patchMix);
                half3 tint = input.color.rgb * lerp(half3(0.88h, 0.96h, 0.82h), half3(1.12h, 1.12h, 0.84h), patchMix) * patchTone;

                half3 normal = normalize(input.normalWS);
                half ndotl = saturate(abs(dot(normal, sun.direction)) * 0.55h + 0.45h);
                half direct = ndotl * sun.shadowAttenuation;
                half sway = input.color.a;
                half3 tipGlow = sun.color * (sway * sway * 0.06h * sun.shadowAttenuation);
                half3 lit = tint * (half3(0.42h, 0.50h, 0.38h) + sun.color * direct * 0.96h) + tint * tipGlow;

                half haze = smoothstep(105.0h, 260.0h, distance(xz, _WorldSpaceCameraPos.xz));
                return half4(lerp(lit, _HorizonColor.rgb, haze), 1.0h);
            }
            ENDHLSL
        }
    }
}
