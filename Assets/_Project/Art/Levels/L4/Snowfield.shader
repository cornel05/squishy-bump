Shader "SquishyBump/L4 Snowfield"
{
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

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                half broad = sin(xz.x * 1.71 + xz.y * 0.57) * sin(xz.y * 1.41 - xz.x * 0.46);
                half grain = sin(xz.x * 17.7 + xz.y * 11.1 + broad * 6.3) *
                    sin(xz.y * 21.9 - xz.x * 7.2 - broad * 4.1);
                half3 normal = normalize(input.normalWS + half3(grain * 0.045, 0, broad * 0.055));
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light sun = GetMainLight(ComputeScreenPos(TransformWorldToHClip(input.positionWS)));
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #endif
                half light = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half glint = saturate(dot(normal, normalize(view + sun.direction)));
                glint *= glint;
                glint *= glint;
                glint *= glint;
                glint *= glint;
                float2 crystal = xz * 9.0;
                float seed = frac(52.9829189 * frac(dot(floor(crystal), float2(0.06711056, 0.00583715))));
                float2 inset = frac(seed * float2(53.379, 91.819)) * 0.52 + 0.24;
                float2 delta = frac(crystal) - inset;
                half dust = (1 - smoothstep(0.005, 0.038, dot(delta, delta))) *
                    step(0.76, seed) * glint * sun.shadowAttenuation * 0.24;
                half3 color = lerp(half3(0.52, 0.67, 0.83), half3(0.88, 0.94, 0.98), light);
                return half4(color + broad * 0.036 + grain * 0.013 + dust, 1);
            }
            ENDHLSL
        }
    }
}
