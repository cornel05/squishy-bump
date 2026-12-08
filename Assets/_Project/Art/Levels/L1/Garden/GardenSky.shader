Shader "SquishyBump/Garden Sky"
{
    Properties
    {
        _HorizonColor ("Horizon haze", Color) = (0.67, 0.81, 0.78, 1)
        _ZenithColor ("Blue sky", Color) = (0.27, 0.58, 0.88, 1)
        _CloudMap ("Soft cloud coverage", 2D) = "black" {}
        _SunMap ("Sun disc and glow", 2D) = "black" {}
        _SunDirection ("Sun direction", Vector) = (0.4, 0.7, 0.5, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            sampler2D _CloudMap, _SunMap;
            half4 _HorizonColor, _ZenithColor;
            float4 _SunDirection;

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(position);
                output.direction = position.xyz;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half altitude = saturate(direction.y);
                half3 lowSky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, 0.72);
                half3 blueSky = lerp(lowSky, _ZenithColor.rgb, smoothstep(0.0, 0.65, altitude));
                half3 sky = lerp(_HorizonColor.rgb, blueSky, smoothstep(0.0, 0.065, altitude));
                float azimuth = atan2(direction.x, direction.z) * 0.15915494 + 0.5;
                float elevation = saturate((direction.y + 0.055) / 0.50);
                float2 cloudUV = float2(azimuth, elevation);
                float2 dx = ddx(cloudUV);
                float2 dy = ddy(cloudUV);
                // Azimuth wraps at one turn. Keep adjacent texels on the same mip across that seam.
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                half cloud = tex2Dgrad(_CloudMap, cloudUV, dx, dy).a;
                cloud *= smoothstep(0.012, 0.065, altitude) * (1 - smoothstep(0.32, 0.445, altitude));
                sky = lerp(sky, half3(0.98, 0.98, 0.95), cloud * 0.87);

                float3 sunDirection = normalize(_SunDirection.xyz);
                float3 right = normalize(cross(float3(0, 1, 0), sunDirection));
                float3 up = cross(sunDirection, right);
                float2 sunUV = float2(dot(direction, right), dot(direction, up)) / 0.20 + 0.5;
                half4 sun = tex2D(_SunMap, saturate(sunUV));
                sky = lerp(sky, sun.rgb, sun.a * step(0, dot(direction, sunDirection)) * (1 - cloud * 0.45));
                return half4(sky, 1);
            }
            ENDCG
        }
    }
}
