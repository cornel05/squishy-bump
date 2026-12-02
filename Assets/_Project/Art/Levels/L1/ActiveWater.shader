Shader "SquishyBump/Training Ring Water"
{
    Properties
    {
        _WaterColor ("Water color", Color) = (0.06, 0.52, 0.72, 1)
        _GlintColor ("Glint color", Color) = (0.38, 0.78, 0.94, 1)
        _RippleStrength ("Ripple strength", Range(0, 1)) = 0.46
        _ShallowsColor ("Shallows color", Color) = (0.30, 0.79, 0.71, 1)
        [HideInInspector] _Shoreline ("Shoreline center, radius and visibility", Vector) = (0, 0, 12, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor;
                half4 _GlintColor;
                half _RippleStrength;
                half4 _ShallowsColor;
                float4 _Shoreline;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float WaterHash(float2 cell)
            {
                float3 h = frac(float3(cell.xyx) * float3(0.1031, 0.11369, 0.13787));
                h += dot(h, h.yzx + 19.19);
                return frac((h.x + h.y) * h.z);
            }

            float WaterNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(WaterHash(cell), WaterHash(cell + float2(1, 0)), f.x),
                    lerp(WaterHash(cell + float2(0, 1)), WaterHash(cell + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // World-space currents stay continuous between the pool and the flooded band.
                float2 p = input.positionWS.xz;
                float t = _Time.y;
                float a = dot(p, float2(1.30, 0.56)) - t * 1.28;
                float b = dot(p, float2(-0.68, 1.83)) + t * 1.62 + sin(a * 0.58) * 0.72;
                float c = dot(p, float2(3.36, -2.25)) - t * 2.15 + sin(b) * 0.62;
                float footprint = max(length(ddx(p)), length(ddy(p)));
                float detail = 1.0 - smoothstep(0.14, 0.52, footprint);
                float2 fromCenter = p - _Shoreline.xy;
                float shoreDistance = max(0.0, length(fromCenter) - _Shoreline.z);
                float shallows = (1.0 - smoothstep(0.08, 3.6, shoreDistance)) * _Shoreline.w;

                // Bend the incoming wave fronts and vary their spacing and foam independently.
                float drift = WaterNoise(p * 0.33 + float2(-0.12, 0.08) * t);
                float broadFoam = WaterNoise(p * 0.64 + float2(0.14, -0.07) * t);
                float fineFoam = WaterNoise(p * 2.5 + float2(-0.24, 0.19) * t);
                float swash = shoreDistance * lerp(5.2, 7.5, drift) + t * 3.0
                    + (drift - 0.5) * 4.0 + (broadFoam - 0.5) * 1.3;
                float crest = 0.5 + 0.5 * sin(swash);
                float crestWidth = lerp(0.58, 0.88, broadFoam);
                float foamCoverage = smoothstep(0.21, 0.73, broadFoam * 0.8 + fineFoam * 0.2);
                float foamWash = smoothstep(crestWidth, 1.0, crest) * foamCoverage * detail;
                float edgeWidth = lerp(0.085, 0.37, broadFoam) * (0.85 + 0.15 * sin(swash));
                float foamEdge = (1.0 - smoothstep(0.015, edgeWidth, shoreDistance))
                    * lerp(0.32, 1.0, smoothstep(0.2, 0.83, broadFoam + fineFoam * 0.14));
                float foam = (foamWash * 0.35 + foamEdge * 0.66) * shallows;

                float2 slope = float2(0.31, 0.13) * cos(a) + float2(-0.14, 0.37) * cos(b)
                    + float2(0.18, -0.12) * cos(c) * detail
                    + fromCenter * rsqrt(max(dot(fromCenter, fromCenter), 0.001))
                        * (0.29 * cos(swash) * shallows);
                float3 normalWS = normalize(float3(-slope.x * _RippleStrength, 1.0, -slope.y * _RippleStrength));
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight();
                float3 halfWS = SafeNormalize(viewWS + sun.direction);
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), 4.0);
                float shimmer = pow(saturate(dot(normalWS, halfWS)), 54.0) * 0.38;
                float ripples = (sin(a) * 0.07 + sin(b) * 0.08 + sin(c) * 0.035 * detail);
                half3 water = lerp(_WaterColor.rgb, _ShallowsColor.rgb, shallows) * (0.86 + ripples);
                water += _ShallowsColor.rgb * crest * 0.11 * shallows;
                water = lerp(water, _GlintColor.rgb, saturate(fresnel * 0.60 + shimmer));
                water += sun.color * shimmer * 0.28;
                water = lerp(water, half3(0.91, 0.99, 0.97), foam);
                return half4(water, 1.0);
            }
            ENDHLSL
        }
    }
}
