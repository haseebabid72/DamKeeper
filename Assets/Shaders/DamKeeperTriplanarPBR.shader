Shader "DamKeeper/TriplanarPBR"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Albedo Map", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.85
        _TriplanarScale ("Triplanar World Scale", Float) = 0.55
        _Smoothness ("Smoothness", Range(0, 1)) = 0.20
        _Metallic ("Metallic", Range(0, 1)) = 0.0

        [Header(Slope and Snow Blending)]
        _EnableSlopeBlend ("Enable Slope & Snow Blend", Float) = 0.0
        _TopColor ("Top Grass/Moss Color", Color) = (0.34, 0.60, 0.25, 1)
        _TopMap ("Top Albedo Map", 2D) = "white" {}
        _SnowColor ("Snow Color", Color) = (0.95, 0.98, 1.0, 1)
        _SnowHeight ("Snow Start Height", Float) = 3.1
        _SnowBlend ("Snow Blend Range", Float) = 1.2

        [Header(Ambient Occlusion and Rim)]
        _GroundAOStrength ("Ground Contact AO Strength", Range(0, 1)) = 0.35
        _GroundAOHeight ("Ground Contact AO Height", Float) = 0.65
        _RimColor ("Sunlit Rim Color", Color) = (0.85, 0.95, 0.72, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.14
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _TopColor;
            half4 _SnowColor;
            half4 _RimColor;
            half4 _EmissionColor;
            float4 _BaseMap_ST;
            float4 _BumpMap_ST;
            float4 _TopMap_ST;
            half _BumpScale;
            float _TriplanarScale;
            half _Smoothness;
            half _Metallic;
            float _EnableSlopeBlend;
            float _SnowHeight;
            float _SnowBlend;
            half _GroundAOStrength;
            float _GroundAOHeight;
            half _RimStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);
            TEXTURE2D(_TopMap);
            SAMPLER(sampler_TopMap);

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vInput.positionCS;
                output.positionWS = vInput.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(vInput.positionCS.z);
                output.shadowCoord = TransformWorldToShadowCoord(vInput.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                half3 geomN = normalize(input.normalWS);

                // World-space triplanar blend weights (pure multiplication — zero pow(0,x) NaN on DX12!)
                half3 aN = abs(geomN);
                half3 w = aN * aN;
                w = w * w;
                w /= (w.x + w.y + w.z + 1e-4h);

                float2 uvX = posWS.zy * _TriplanarScale;
                float2 uvY = posWS.xz * _TriplanarScale;
                float2 uvZ = posWS.xy * _TriplanarScale;

                half3 colX = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb;
                half3 colY = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb;
                half3 colZ = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb;
                half3 triAlbedo = colX * w.x + colY * w.y + colZ * w.z;
                half3 albedo = triAlbedo * _BaseColor.rgb;

                // Triplanar UDN/whiteout world-space normal perturbation
                half3 nX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _BumpScale);
                half3 nY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _BumpScale);
                half3 nZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _BumpScale);

                half3 worldNX = half3(geomN.x, nX.y + geomN.y, nX.x + geomN.z);
                half3 worldNY = half3(nY.x + geomN.x, geomN.y, nY.y + geomN.z);
                half3 worldNZ = half3(nZ.x + geomN.x, nZ.y + geomN.y, geomN.z);
                half3 N = normalize(worldNX * w.x + worldNY * w.y + worldNZ * w.z);

                half smoothness = _Smoothness;

                // Optional slope-based moss/grass & altitude-based snow caps
                if (_EnableSlopeBlend > 0.5)
                {
                    half topMask = smoothstep(0.55h, 0.78h, geomN.y);
                    half3 topTex = SAMPLE_TEXTURE2D(_TopMap, sampler_TopMap, uvY).rgb;
                    albedo = lerp(albedo, topTex * _TopColor.rgb, topMask);

                    half noiseVal = (triAlbedo.r - 0.5h) * 0.9h;
                    float h = posWS.y + noiseVal;
                    half snowHMask = smoothstep(_SnowHeight - _SnowBlend, _SnowHeight + _SnowBlend, h);
                    half snowSlope = smoothstep(0.32h, 0.70h, geomN.y);
                    half snowMask = saturate(snowHMask * snowSlope);

                    albedo = lerp(albedo, _SnowColor.rgb, snowMask);
                    smoothness = lerp(smoothness, 0.42h, snowMask);
                }

                // Soft grounded contact AO near y = 0
                half groundAO = lerp(1.0h - _GroundAOStrength, 1.0h, saturate((half)(posWS.y / max(0.05, _GroundAOHeight))));
                albedo *= groundAO;

                // Main directional light + shadows
                Light mainLight = GetMainLight(input.shadowCoord);
                half3 L = normalize(mainLight.direction);
                half3 V = normalize(GetWorldSpaceViewDir(posWS));
                half3 H = normalize(L + V);

                half NdotL = saturate(dot(N, L));
                half wrapDiffuse = saturate(dot(N, L) * 0.75h + 0.25h);
                half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                half3 ambient = SampleSH(N) * groundAO;
                half3 diffuse = albedo * (mainLight.color * lerp(wrapDiffuse * 0.28h, NdotL, shadow) + ambient);

                half specPow = min(exp2(8.0h * smoothness + 1.0h), 64.0h);
                half specStrength = lerp(0.04h, 0.45h, _Metallic) + smoothness * 0.22h;
                half3 specColor = lerp(half3(1.0h, 1.0h, 1.0h), albedo, _Metallic);
                half ndh = max(1e-4h, saturate(dot(N, H)));
                half3 specular = specColor * mainLight.color * pow(ndh, specPow) * specStrength * shadow;

                half oneMinusNdotV = 1.0h - saturate(dot(N, V));
                half rim = oneMinusNdotV * oneMinusNdotV * oneMinusNdotV * _RimStrength;
                half3 rimGlow = _RimColor.rgb * rim * (0.45h + 0.55h * NdotL);

                half3 finalCol = diffuse + specular + rimGlow + _EmissionColor.rgb;
                finalCol = clamp(finalCol, 0.0h, 4.0h);
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = posCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
