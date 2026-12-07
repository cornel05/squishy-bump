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

            float Hash(float2 cell)
            {
                return frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
            }

            // Value noise: sine products read as a woven fabric from the gameplay camera.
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
                half broad = Noise(xz * 1.1) * 2 - 1;
                half bumpX = Noise(xz * 3.2 + 19) - 0.5;
                half bumpZ = Noise(xz * 3.2 + 71) - 0.5;
                half3 normal = normalize(input.normalWS + half3(bumpX * 0.34, 0, bumpZ * 0.34));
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
                float2 crystal = xz * 7.0;
                float seed = Hash(floor(crystal));
                float2 inset = frac(seed * float2(53.379, 91.819)) * 0.52 + 0.24;
                float2 delta = frac(crystal) - inset;
                half twinkle = 0.5 + 0.5 * sin(_Time.y * 2.5 + seed * 60 + dot(view.xz, float2(23, 31)));
                half dust = (1 - smoothstep(0.008, 0.06, dot(delta, delta))) *
                    step(0.8, seed) * (0.35 + glint) * twinkle * sun.shadowAttenuation * 0.5;
                // Lit colour stays below white so slopes and sparkles have headroom.
                half3 color = lerp(half3(0.46, 0.61, 0.80), half3(0.85, 0.91, 0.97), smoothstep(0.25, 0.95, light));
                return half4(color + broad * 0.03 + dust, 1);
            }
            ENDHLSL
        }
    }
}
