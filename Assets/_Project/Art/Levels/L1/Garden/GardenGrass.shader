Shader "SquishyBump/Garden Grass"
{
    Properties
    {
        _HorizonColor ("Horizon haze", Color) = (0.67, 0.81, 0.78, 1)
        _BaseColor ("Grass colour", Color) = (0.33, 0.55, 0.23, 1)
        [NoScaleOffset] _GrassMap ("Lawn colour", 2D) = "white" {}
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
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _HorizonColor;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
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

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                half broad = lerp(0.74, 1.16, Noise(xz * 0.38));
                // Slightly rotate the world projection so repeat edges do not align with the pool.
                float2 grassUV = float2(dot(xz, float2(0.94, 0.34)), dot(xz, float2(-0.34, 0.94))) / 2.1;
                half3 lawn = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, grassUV).rgb;
                half mottling = lerp(0.88, 1.1, Noise(xz * 1.6));
                half fine = 1 - smoothstep(0.05, 0.3, max(fwidth(xz.x), fwidth(xz.y)));
                half bumpX = Noise(xz * 6.1 + 19.0) - 0.5;
                half bumpZ = Noise(xz * 6.1 + 71.0) - 0.5;
                half3 normal = normalize(input.normalWS + half3(bumpX, 0, bumpZ) * (0.22 * fine));
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif
                half direct = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 grass = lerp(_BaseColor.rgb, min(lawn * 1.45, 1), 0.72);
                grass *= broad * mottling * (0.62 + 0.42 * direct);
                half haze = smoothstep(52.0, 245.0, distance(input.positionWS.xz, _WorldSpaceCameraPos.xz));
                return half4(lerp(grass, _HorizonColor.rgb, haze), 1);
            }
            ENDHLSL
        }
    }
}
