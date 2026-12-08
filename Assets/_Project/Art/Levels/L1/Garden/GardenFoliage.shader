Shader "SquishyBump/Garden Foliage"
{
    Properties
    {
        _BaseMap ("Base (RGB) / Alpha (A)", 2D) = "white" {}
        [NoScaleOffset] _AlphaMap ("Separate Alpha Mask (R)", 2D) = "white" {}
        _UseAlphaMap ("Use Separate Alpha Map", Float) = 0
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 0.9
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha Cutoff", Range(0.01, 0.95)) = 0.42
        _Lift ("Shadow / Albedo Lift", Range(0, 0.4)) = 0.08
        _WindAmp ("Wind Amplitude", Float) = 0.025
        _HorizonColor ("Horizon haze", Color) = (0.67, 0.81, 0.78, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AlphaMap);
            SAMPLER(sampler_AlphaMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BumpMap_ST;
                half4 _BaseColor;
                half4 _HorizonColor;
                half _UseAlphaMap;
                half _BumpScale;
                half _Cutoff;
                half _Lift;
                half _WindAmp;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float3 ApplyFoliageWindWS(float3 posWS)
            {
                float3 originWS = float3(UNITY_MATRIX_M[0][3], UNITY_MATRIX_M[1][3], UNITY_MATRIX_M[2][3]);
                float heightMask = smoothstep(0.18, 2.2, posWS.y - originWS.y);
                float phase = _Time.y * 1.9 + posWS.x * 0.47 + posWS.z * 0.37;
                float gust = sin(phase) * 0.65 + sin(phase * 1.7 + posWS.z * 0.61) * 0.35;
                posWS.xz += float2(0.84, 0.54) * (gust * _WindAmp * heightMask);
                return posWS;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = ApplyFoliageWindWS(TransformObjectToWorld(input.positionOS));
                VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = nrm.normalWS;
                output.tangentWS = half4(nrm.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE isFrontFace : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alphaTex = SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, input.uv).r;
                half alpha = _UseAlphaMap > 0.5h ? alphaTex : baseTex.a;
                clip(alpha - _Cutoff);

                half3 nWS = normalize(input.normalWS);
                half3 tWS = normalize(input.tangentWS.xyz);
                half3 bWS = normalize(cross(nWS, tWS)) * input.tangentWS.w;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                half3 normal = normalize(tWS * nTS.x + bWS * nTS.y + nWS * nTS.z);
                if (!IS_FRONT_VFACE(isFrontFace, true, false))
                    normal = -normal;

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif

                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half3 albedo = saturate(baseTex.rgb * _BaseColor.rgb + _Lift);
                half wrap = saturate((dot(normal, sun.direction) + 0.52h) / 1.52h);
                half back = pow(saturate(dot(viewDir, -sun.direction)), 2.5h) * 0.30h * sun.shadowAttenuation;
                half3 ambient = lerp(half3(0.48h, 0.58h, 0.46h), half3(0.70h, 0.78h, 0.64h), saturate(normal.y * 0.5h + 0.5h));
                half3 lit = albedo * (ambient + sun.color * (wrap * sun.shadowAttenuation * 1.05h + back));

                half haze = smoothstep(110.0h, 260.0h, distance(input.positionWS.xz, _WorldSpaceCameraPos.xz));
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_AlphaMap);
            SAMPLER(sampler_AlphaMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BumpMap_ST;
                half4 _BaseColor;
                half4 _HorizonColor;
                half _UseAlphaMap;
                half _BumpScale;
                half _Cutoff;
                half _Lift;
                half _WindAmp;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 originWS = float3(UNITY_MATRIX_M[0][3], UNITY_MATRIX_M[1][3], UNITY_MATRIX_M[2][3]);
                float3 posWS = TransformObjectToWorld(input.positionOS);
                float heightMask = smoothstep(0.18, 2.2, posWS.y - originWS.y);
                float phase = _Time.y * 1.9 + posWS.x * 0.47 + posWS.z * 0.37;
                float gust = sin(phase) * 0.65 + sin(phase * 1.7 + posWS.z * 0.61) * 0.35;
                posWS.xz += float2(0.84, 0.54) * (gust * _WindAmp * heightMask);

                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 clipPos = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, lightDir));
                output.positionCS = ApplyShadowClamping(clipPos);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half alphaTex = _UseAlphaMap > 0.5h
                    ? SAMPLE_TEXTURE2D(_AlphaMap, sampler_AlphaMap, input.uv).r
                    : SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a;
                clip(alphaTex - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
