Shader "SquishyBump/Beach Sea"
{
    Properties
    {
        _ShallowColor ("Shallow water", Color) = (0.22, 0.80, 0.82, 1)
        _MidColor ("Mid ocean", Color) = (0.05, 0.56, 0.78, 1)
        _DeepColor ("Deep ocean", Color) = (0.03, 0.34, 0.64, 1)
        _FoamColor ("Surf foam", Color) = (0.97, 0.99, 1.00, 1)
        _HorizonColor ("Horizon haze", Color) = (0.70, 0.86, 0.96, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "BeachSea"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _HorizonColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half4 color : COLOR;
            };

            float Hash2(float2 cell)
            {
                return frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
            }

            float Noise2(float2 p)
            {
                float2 c = floor(p);
                float2 f = smoothstep(0, 1, frac(p));
                return lerp(lerp(Hash2(c), Hash2(c + float2(1, 0)), f.x),
                    lerp(Hash2(c + float2(0, 1)), Hash2(c + 1), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 ws = TransformObjectToWorld(input.positionOS);
                float t = _Time.y;
                float wave = sin(ws.x * 0.22 + ws.z * 0.14 + t * 1.4) * 0.032
                           + sin(ws.x * 0.09 - ws.z * 0.26 + t * 1.0) * 0.028;
                ws.y += wave * input.color.g;
                output.positionWS = ws;
                output.positionCS = TransformWorldToHClip(ws);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float t = _Time.y;
                half depth01 = saturate(input.color.r);
                half surfFade = saturate(input.color.g);

                // Layered ocean swells + fine coastal ripples.
                float nA = Noise2(xz * 0.16 + float2(t * 0.18, -t * 0.14));
                float nB = Noise2(xz * 0.48 + float2(-t * 0.25, t * 0.21));
                float nx = (Noise2((xz + float2(0.4, 0)) * 0.36 + float2(t * 0.2, 0)) - nA) * 0.55
                         + (nB - 0.5) * 0.30 + sin(xz.x * 0.45 + xz.y * 0.35 + t * 1.9) * 0.08;
                float nz = (Noise2((xz + float2(0, 0.4)) * 0.36 + float2(0, -t * 0.2)) - nA) * 0.55
                         + (nB - 0.5) * 0.30 + cos(xz.x * 0.35 - xz.y * 0.42 + t * 1.6) * 0.08;
                half3 normal = normalize(half3((half)nx * 0.55h, 1.0h, (half)nz * 0.55h));

                Light sun = GetMainLight();
                half3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0h - saturate(dot(normal, viewDir)), 3.2h);

                half3 baseSea = lerp(_ShallowColor.rgb, _MidColor.rgb, smoothstep(0.02h, 0.38h, depth01));
                baseSea = lerp(baseSea, _DeepColor.rgb, smoothstep(0.32h, 0.92h, depth01));
                baseSea = lerp(baseSea, _HorizonColor.rgb * 0.96h, fresnel * 0.42h);

                // Crisp animated surf foam ribbon along the shoreline + secondary gentle breaking surf waves.
                half foamNoise = (half)(nA * 0.6 + nB * 0.4);
                half shoreFoam = smoothstep(0.24h, 0.02h, surfFade + (foamNoise - 0.5h) * 0.14h);
                half wavePhase = surfFade * 16.0h - (half)t * 1.9h + foamNoise * 3.6h;
                half rollingCrest = smoothstep(0.68h, 0.96h, (half)sin(wavePhase)) * (1.0h - smoothstep(0.15h, 0.92h, surfFade));
                half whiteCap = smoothstep(0.84h, 0.96h, foamNoise) * depth01 * 0.45h;
                half foam = saturate(max(shoreFoam, rollingCrest * 0.88h) + whiteCap);

                half ndotl = saturate(dot(normal, sun.direction) * 0.45h + 0.55h);
                half3 halfVec = normalize(sun.direction + viewDir);
                half glint = pow(saturate(dot(normal, halfVec)), 96.0h) * 0.85h;

                half3 lit = baseSea * (0.45h + sun.color * ndotl * 0.65h) + sun.color * glint;
                lit = lerp(lit, _FoamColor.rgb * (0.75h + sun.color * 0.30h), foam);

                half haze = smoothstep(190.0h, 315.0h, distance(xz, _WorldSpaceCameraPos.xz));
                return half4(lerp(lit, _HorizonColor.rgb, haze), 1.0h);
            }
            ENDHLSL
        }
    }
}
