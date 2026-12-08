Shader "SquishyBump/Beach Building Wall"
{
    Properties
    {
        _BaseMap ("Plaster albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Plaster normal", 2D) = "bump" {}
        _RoughMap ("Plaster roughness", 2D) = "gray" {}
        _UVScale ("World UV scale", Float) = 0.24
        _ShadowLift ("Hemisphere ambient lift", Range(0, 0.5)) = 0.20
        _HorizonColor ("Horizon haze", Color) = (0.70, 0.86, 0.96, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_RoughMap);
            SAMPLER(sampler_RoughMap);

            CBUFFER_START(UnityPerMaterial)
                float _UVScale;
                half _ShadowLift;
                half4 _HorizonColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv * _UVScale;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                // Center plaster modulation around 1.0 so bright pastel walls stay true with subtle stucco grain.
                half lum = dot(tex, half3(0.30h, 0.59h, 0.11h));
                half3 stuccoGrain = lerp(half3(1.0h, 1.0h, 1.0h), saturate(tex / max(lum, 0.2h) * (0.88h + lum * 0.22h)), 0.45h);
                half3 albedo = input.color.rgb * stuccoGrain;

                half3 nWS = normalize(input.normalWS);
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), 0.75h);
                half3 up = abs(nWS.y) > 0.9h ? half3(0.0h, 0.0h, 1.0h) : half3(0.0h, 1.0h, 0.0h);
                half3 tWS = normalize(cross(up, nWS));
                half3 bWS = normalize(cross(nWS, tWS));
                half3 normal = normalize(tWS * nTS.x + bWS * nTS.y + nWS * nTS.z);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif

                half ndotl = saturate(dot(normal, sun.direction) * 0.85h + 0.15h);
                half direct = ndotl * sun.shadowAttenuation;
                half3 ambient = lerp(half3(0.46h, 0.54h, 0.62h), half3(0.68h, 0.74h, 0.78h), saturate(nWS.y * 0.5h + 0.5h)) * (0.70h + _ShadowLift);
                half3 lit = albedo * (ambient + sun.color * direct * 0.92h);

                half haze = smoothstep(175.0h, 315.0h, distance(input.positionWS.xz, _WorldSpaceCameraPos.xz));
                return half4(lerp(lit, _HorizonColor.rgb, haze), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
