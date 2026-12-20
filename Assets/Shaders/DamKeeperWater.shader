Shader "DamKeeper/RealisticRiverWater"
{
    Properties
    {
        _BaseColor ("Flow Tint", Color) = (1, 1, 1, 1)
        _ShallowColor ("Shallow Aqua Color", Color) = (0.14, 0.54, 0.56, 0.45)
        _DeepColor ("Deep Alpine Water", Color) = (0.04, 0.23, 0.36, 0.86)
        _FoamColor ("Foam Color", Color) = (0.94, 0.98, 1.0, 1.0)
        _SkyReflectColor ("Sky Horizon Reflection", Color) = (0.72, 0.88, 0.98, 1.0)
        _SkyZenithReflect ("Sky Zenith Reflection", Color) = (0.24, 0.52, 0.78, 1.0)

        _WaveNormalMap ("Wave Normal Map", 2D) = "bump" {}
        _FoamNoiseTex ("Foam Noise Texture", 2D) = "white" {}
        _NormalScale ("Wave Chop Strength", Range(0, 2)) = 0.85
        _WaveTiling ("Wave Tiling (XY1, ZW2)", Vector) = (1.6, 4.2, 2.3, 5.5)
        _FlowSpeed ("Flow Speed", Float) = 0.95
        _FlowPhase ("Flow Phase Offset", Float) = 0.37
        _FlowIntensity ("Flow Rapids Intensity", Range(0, 2)) = 0.85
        _WaterOpacity ("Water Fill Opacity", Range(0, 1)) = 1.0

        _DepthAbsorption ("Depth Absorption", Float) = 7.5
        _RefractionStrength ("Refraction Strength", Range(0, 0.08)) = 0.018
        _FoamDepth ("Depth Foam Distance", Float) = 0.085
        _EdgeFoamWidth ("Shoreline Edge Foam Width", Range(0, 0.35)) = 0.13
        _FoamIntensity ("Foam Intensity", Range(0, 2)) = 0.75

        _SpecularPower ("Sun Glint Tightness", Float) = 160.0
        _SpecularIntensity ("Sun Glint Intensity", Float) = 1.65
        _FresnelPower ("Fresnel Power", Float) = 5.0
        _WaveAmp ("Vertex Wave Amplitude", Float) = 0.014
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
            };

            TEXTURE2D(_WaveNormalMap);
            SAMPLER(sampler_WaveNormalMap);
            TEXTURE2D(_FoamNoiseTex);
            SAMPLER(sampler_FoamNoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _SkyReflectColor;
                float4 _SkyZenithReflect;
                float4 _WaveNormalMap_ST;
                float4 _FoamNoiseTex_ST;
                float _NormalScale;
                float4 _WaveTiling;
                float _FlowSpeed;
                float _FlowPhase;
                float _FlowIntensity;
                float _WaterOpacity;
                float _DepthAbsorption;
                float _RefractionStrength;
                float _FoamDepth;
                float _EdgeFoamWidth;
                float _FoamIntensity;
                float _SpecularPower;
                float _SpecularIntensity;
                float _FresnelPower;
                float _WaveAmp;
            CBUFFER_END

            // Seamless 2D value noise for crisp procedural water wavelets (zero pow(), 100% DX12 safe)
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // 4-octave world-space flowing mountain river wavelet heightfield
            float waveHeight(float2 p, float t)
            {
                float2 flow1 = float2(0.18 * t, 1.45 * t);
                float2 flow2 = float2(-0.24 * t, 2.15 * t);
                float h = 0.0;
                h += (vnoise(p * 2.4 + flow1) - 0.5) * 0.45;
                h += (vnoise(p * 5.2 + flow2) - 0.5) * 0.28;
                h += (vnoise(p * 10.8 + flow1 * 1.4 + float2(3.1, 1.7)) - 0.5) * 0.16;
                h += (vnoise(p * 21.0 + flow2 * 1.6 + float2(-2.4, 4.3)) - 0.5) * 0.09;
                return h;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 posWSPre = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _FlowSpeed + _FlowPhase;
                float ripple = sin(posWSPre.z * 3.8 + t * 2.6) * cos(posWSPre.x * 4.2 - t * 1.8);

                float3 posOS = input.positionOS.xyz;
                posOS.y += ripple * _WaveAmp;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(posOS);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _FlowSpeed + _FlowPhase;
                float2 p = input.positionWS.xz;

                // Crisp world-space finite-difference wavelet normal (continuous across every segment & junction pool!)
                float eps = 0.035;
                float hC = waveHeight(p, t);
                float hX = waveHeight(p + float2(eps, 0.0), t);
                float hZ = waveHeight(p + float2(0.0, eps), t);

                float chop = _NormalScale * (0.65 + 0.45 * saturate(_FlowIntensity));
                float3 N = normalize(float3((hC - hX) / eps * 0.24 * chop, 1.0, (hC - hZ) / eps * 0.24 * chop));
                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Organic shallow-bank to deep-center absorption (perturbed by world noise so edges aren't rigid stripes)
                float edgeDist = min(input.uv.x, 1.0 - input.uv.x);
                float organicEdge = edgeDist + hC * 0.10;
                float centerDepth = smoothstep(0.02, 0.34, organicEdge);

                // Beer-Lambert natural alpine water color (crystal clear aqua edges -> rich deep mountain teal-blue)
                float3 waterBody = lerp(_ShallowColor.rgb, _DeepColor.rgb, centerDepth) * _BaseColor.rgb;

                // Crisp world-space sun caustics shimmering on shallow pebbles
                float cA = vnoise(p * 4.6 + float2(0.2 * t, 1.3 * t));
                float cB = vnoise(p * 6.3 + float2(-0.3 * t, 1.8 * t));
                float causticRidge = 1.0 - abs(cA - cB) * 2.2;
                float caustic = saturate(causticRidge);
                caustic = caustic * caustic * caustic * (1.0 - centerDepth * 0.55) * 0.48;
                waterBody += float3(0.55, 0.90, 0.94) * caustic;

                // Main directional sunlight + physical Schlick Fresnel sky reflection
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float3 R = reflect(-V, N);

                float NdotL = saturate(dot(N, L) * 0.5 + 0.5);
                float NdotH = saturate(dot(N, H));

                // Reflected sky gradient (bright horizon -> deep zenith -> dark valley bounce)
                float skyT = saturate(R.y * 1.4);
                float3 envReflect = lerp(_SkyReflectColor.rgb, _SkyZenithReflect.rgb, skyT);
                envReflect *= (0.78 + 0.35 * saturate(dot(R, L)));

                float f1 = 1.0 - saturate(dot(N, V));
                float f2 = f1 * f1;
                float fresnel = saturate(0.06 + 0.84 * (f2 * f2 * f1));

                float3 litWater = waterBody * (mainLight.color * NdotL * 0.82 + float3(0.28, 0.36, 0.42));
                litWater = lerp(litWater, envReflect, fresnel * 0.72);

                // Dual-lobe crisp water sun sparkles (NdotH^16 glossy sheen + NdotH^128 razor-sharp glints)
                float s2 = NdotH * NdotH;
                float s4 = s2 * s2;
                float s8 = s4 * s4;
                float s16 = s8 * s8;
                float s32 = s16 * s16;
                float s64 = s32 * s32;
                float s128 = s64 * s64;
                litWater += mainLight.color * (s128 * _SpecularIntensity * 1.85 + s16 * 0.22);

                // Delicate lacy shoreline foam + turbulent fast-current whitewater (world-space continuous!)
                float lacyNoise = vnoise(p * 7.5 + float2(0.15 * t, 1.7 * t)) * 0.65
                                + vnoise(p * 15.0 + float2(-0.2 * t, 2.5 * t)) * 0.35;
                float shoreFoam = smoothstep(_EdgeFoamWidth, 0.0, organicEdge) * smoothstep(0.38, 0.68, lacyNoise);
                float rapidCrest = smoothstep(0.14, 0.34, hC) * smoothstep(0.55, 0.82, lacyNoise) * saturate(_FlowIntensity) * 0.52;
                float foamMask = saturate((shoreFoam * 0.78 + rapidCrest) * _FoamIntensity);

                float3 finalColor = lerp(litWater, _FoamColor.rgb, foamMask);
                finalColor = clamp(finalColor, 0.0, 2.8);
                finalColor = MixFog(finalColor, input.fogFactor);

                // Crystal-clear shallow edges (0.44 alpha reveals wet pebbles!) -> rich deep center (0.86) -> opaque foam
                float baseAlpha = lerp(0.44, 0.86, saturate(centerDepth * 0.88 + fresnel * 0.35));
                float outAlpha = saturate(lerp(baseAlpha, 0.96, foamMask)) * saturate(_WaterOpacity);
                return float4(finalColor, outAlpha);
            }
            ENDHLSL
        }
    }
}
