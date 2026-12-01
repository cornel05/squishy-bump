Shader "SquishyBump/Snow Globe Glass"
{
    Properties { _BaseY ("Base height", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _BaseY;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            float SnowGrain(float3 samplePosition)
            {
                float3 cell = floor(samplePosition);
                float3 centre = frac(sin(float3(dot(cell, float3(127.1, 311.7, 74.7)),
                    dot(cell, float3(269.5, 183.3, 246.1)), dot(cell, float3(113.5, 271.9, 124.6)))) * 43758.5453);
                return 1.0 - smoothstep(0.18, 0.40, length(frac(samplePosition) - centre));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.positionWS.y - _BaseY);
                float3 normal = normalize(input.normalWS);
                float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                float rim = pow(1.0 - abs(dot(normal, view)), 3.5);
                float highlight = pow(saturate(dot(normal, normalize(float3(-0.55, 0.65, -0.48)))), 18.0);
                float aboveBase = input.positionWS.y - _BaseY;
                float frostBand = (1.0 - smoothstep(0.25, 3.4, aboveBase)) * 0.9;
                float frostSpots = SnowGrain(input.positionWS * 2.4) * frostBand;
                float iceDust = SnowGrain(input.positionWS * 4.5) * rim * 0.15;
                float snow = saturate(frostSpots * 0.75 + iceDust);
                float alpha = 0.024 + rim * 0.52 + highlight * (0.10 + rim * 0.16) + snow * 0.55;
                return half4(lerp(float3(0.67, 0.89, 1.0), float3(0.95, 0.98, 1.0), snow), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
