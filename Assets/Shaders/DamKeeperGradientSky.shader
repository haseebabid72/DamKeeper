Shader "DamKeeper/GradientSky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.22, 0.56, 0.88, 1)
        _HorizonColor ("Horizon Color", Color) = (0.68, 0.87, 0.98, 1)
        _LowerColor ("Lower Haze Color", Color) = (0.52, 0.76, 0.92, 1)
        _SunGlowColor ("Sun Glow Color", Color) = (1.0, 0.95, 0.82, 1)
        _Exposure ("Exposure", Range(0.2, 2.5)) = 1.15
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            half4 _TopColor;
            half4 _HorizonColor;
            half4 _LowerColor;
            half4 _SunGlowColor;
            half _Exposure;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dirWS = normalize(input.positionOS.xyz);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 dir = normalize(input.dirWS);
                half y = dir.y;

                half3 sky = y >= 0.0h
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(max(1e-4h, saturate(y)), 0.55h))
                    : lerp(_HorizonColor.rgb, _LowerColor.rgb, saturate(-y * 1.8h));

                Light mainLight = GetMainLight();
                half sunAmt = pow(max(1e-4h, saturate(dot(dir, normalize(mainLight.direction)))), 24.0h);
                sky += _SunGlowColor.rgb * sunAmt * 0.35h;

                return half4(clamp(sky * _Exposure, 0.0h, 2.5h), 1.0h);
            }
            ENDHLSL
        }
    }
}
