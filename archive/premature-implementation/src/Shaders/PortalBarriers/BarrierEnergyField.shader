Shader "HiveAsteroids/PortalBarrier/EnergyField"
{
    Properties
    {
        // Base Properties
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _AxisColor ("Axis Color", Color) = (1,0,0,1)
        _Opacity ("Opacity", Range(0,1)) = 0.6
        _EnergyIntensity ("Energy Intensity", Range(0,2)) = 1.0

        // Animation Properties
        _PulseSpeed ("Pulse Speed", Range(0,5)) = 1.0
        _PulseValue ("Pulse Value", Range(0,1)) = 0.5
        _EnergyFlowOffset ("Energy Flow Offset", Float) = 0
        _CountdownProgress ("Countdown Progress", Range(0,1)) = 0

        // Distortion and Effects
        _DistortionStrength ("Distortion Strength", Range(0,0.1)) = 0.02
        _FresnelPower ("Fresnel Power", Range(0.1,5)) = 2.0
        _FresnelIntensity ("Fresnel Intensity", Range(0,2)) = 1.0

        // Ripple Effect
        _RippleCenter ("Ripple Center", Vector) = (0.5,0.5,0,0)
        _RippleRadius ("Ripple Radius", Float) = 0
        _RippleStrength ("Ripple Strength", Float) = 0

        // Noise Textures
        _NoiseTexture ("Noise Texture", 2D) = "white" {}
        _FlowTexture ("Flow Texture", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}

        // Energy Grid
        _GridScale ("Grid Scale", Float) = 10
        _GridThickness ("Grid Thickness", Range(0.01,0.5)) = 0.1
        _GridIntensity ("Grid Intensity", Range(0,2)) = 1.0

        // Performance Scaling
        _QualityMultiplier ("Quality Multiplier", Range(0.1,1)) = 1.0
        _LODLevel ("LOD Level", Int) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
            "LightMode"="UniversalForward"
        }

        Pass
        {
            Name "BarrierEnergyField"

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            // URP includes
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Multi-compile variants for mobile optimization
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _MOBILE_OPTIMIZED
            #pragma multi_compile _ _HIGH_QUALITY
            #pragma multi_compile _ _ENABLE_RIPPLES
            #pragma multi_compile _ _ENABLE_GRID

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 color : TEXCOORD4;
                float3 tangentWS : TEXCOORD5;
                float3 bitangentWS : TEXCOORD6;

                #ifdef _MAIN_LIGHT_SHADOWS
                float4 shadowCoord : TEXCOORD7;
                #endif
            };

            // Properties
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _AxisColor;
            float _Opacity;
            float _EnergyIntensity;
            float _PulseSpeed;
            float _PulseValue;
            float _EnergyFlowOffset;
            float _CountdownProgress;
            float _DistortionStrength;
            float _FresnelPower;
            float _FresnelIntensity;
            float4 _RippleCenter;
            float _RippleRadius;
            float _RippleStrength;
            float _GridScale;
            float _GridThickness;
            float _GridIntensity;
            float _QualityMultiplier;
            int _LODLevel;
            CBUFFER_END

            // Textures
            TEXTURE2D(_NoiseTexture);
            SAMPLER(sampler_NoiseTexture);
            TEXTURE2D(_FlowTexture);
            SAMPLER(sampler_FlowTexture);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            // Noise function for energy distortions
            float3 hash3(float3 p)
            {
                p = float3(dot(p, float3(127.1, 311.7, 74.7)),
                          dot(p, float3(269.5, 183.3, 246.1)),
                          dot(p, float3(113.5, 271.9, 124.6)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
            }

            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                return lerp(lerp(lerp(dot(hash3(i + float3(0.0, 0.0, 0.0)), f - float3(0.0, 0.0, 0.0)),
                                     dot(hash3(i + float3(1.0, 0.0, 0.0)), f - float3(1.0, 0.0, 0.0)), u.x),
                                lerp(dot(hash3(i + float3(0.0, 1.0, 0.0)), f - float3(0.0, 1.0, 0.0)),
                                     dot(hash3(i + float3(1.0, 1.0, 0.0)), f - float3(1.0, 1.0, 0.0)), u.x), u.y),
                           lerp(lerp(dot(hash3(i + float3(0.0, 0.0, 1.0)), f - float3(0.0, 0.0, 1.0)),
                                     dot(hash3(i + float3(1.0, 0.0, 1.0)), f - float3(1.0, 0.0, 1.0)), u.x),
                                lerp(dot(hash3(i + float3(0.0, 1.0, 1.0)), f - float3(0.0, 1.0, 1.0)),
                                     dot(hash3(i + float3(1.0, 1.0, 1.0)), f - float3(1.0, 1.0, 1.0)), u.x), u.y), u.z);
            }

            // Energy grid pattern
            float2 energyGrid(float2 uv, float scale, float thickness)
            {
                float2 grid = abs(frac(uv * scale) - 0.5) / scale;
                float2 gridLines = smoothstep(thickness, thickness * 0.5, grid);
                return gridLines;
            }

            // Ripple effect function
            float calculateRipple(float2 uv, float2 center, float radius, float strength)
            {
                float dist = distance(uv, center);
                float ripple = sin((dist - radius) * 20.0) * exp(-abs(dist - radius) * 5.0);
                return ripple * strength;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.tangentWS = normalInput.tangentWS;
                output.bitangentWS = normalInput.bitangentWS;
                output.viewDirWS = GetWorldSpaceViewDir(vertexInput.positionWS);
                output.uv = input.uv;
                output.color = input.color;

                #ifdef _MAIN_LIGHT_SHADOWS
                output.shadowCoord = GetShadowCoord(vertexInput);
                #endif

                // Vertex animation for energy distortion
                float3 worldPos = vertexInput.positionWS;
                float time = _Time.y * _PulseSpeed + _EnergyFlowOffset;

                #ifndef _MOBILE_OPTIMIZED
                // Add subtle vertex displacement for energy effect
                float3 noisePos = worldPos * 0.1 + float3(time * 0.1, time * 0.05, time * 0.08);
                float vertexNoise = noise3D(noisePos) * _DistortionStrength * _QualityMultiplier;
                output.positionWS += normalInput.normalWS * vertexNoise;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Base setup
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(input.viewDirWS);
                float2 uv = input.uv;

                // Time-based animation
                float time = _Time.y * _PulseSpeed + _EnergyFlowOffset;

                // Sample noise textures
                float2 flowUV = uv + float2(time * 0.1, time * 0.05);
                float4 noiseColor = SAMPLE_TEXTURE2D(_NoiseTexture, sampler_NoiseTexture, flowUV);
                float4 flowColor = SAMPLE_TEXTURE2D(_FlowTexture, sampler_FlowTexture, uv + time * 0.02);

                // Calculate energy patterns
                float energyNoise = noise3D(float3(uv * 5.0, time * 0.5));
                float energyFlow = sin(time * 2.0 + uv.x * 10.0 + uv.y * 10.0) * 0.5 + 0.5;

                #ifdef _ENABLE_GRID
                // Energy grid overlay
                float2 gridPattern = energyGrid(uv, _GridScale, _GridThickness);
                float gridValue = max(gridPattern.x, gridPattern.y) * _GridIntensity;
                #else
                float gridValue = 0;
                #endif

                // Fresnel effect for energy field edges
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDirWS)), _FresnelPower);
                fresnel *= _FresnelIntensity;

                // Pulsing effect
                float pulse = _PulseValue + sin(time * 3.14159) * 0.2;

                // Countdown effect (color shift from green to red)
                float3 countdownColor = lerp(float3(0, 1, 0), float3(1, 0, 0), _CountdownProgress);

                #ifdef _ENABLE_RIPPLES
                // Ripple effect from collisions
                float rippleEffect = calculateRipple(uv, _RippleCenter.xy, _RippleRadius, _RippleStrength);
                #else
                float rippleEffect = 0;
                #endif

                // Combine all effects
                float3 baseColor = _BaseColor.rgb * _AxisColor.rgb;
                float3 energyColor = baseColor;

                // Apply countdown color shift
                energyColor = lerp(energyColor, countdownColor, _CountdownProgress * 0.8);

                // Add energy patterns
                energyColor += (energyNoise + energyFlow + gridValue) * _EnergyIntensity * 0.3;

                // Apply fresnel glow
                energyColor += fresnel * _AxisColor.rgb * 0.5;

                // Add ripple effect
                energyColor += rippleEffect * _AxisColor.rgb;

                // Apply pulse
                energyColor *= (1.0 + pulse * 0.3);

                // Calculate final opacity
                float finalOpacity = _Opacity;
                finalOpacity *= (0.8 + energyNoise * 0.2); // Subtle opacity variation
                finalOpacity *= (1.0 + fresnel * 0.5); // Stronger edges
                finalOpacity *= _QualityMultiplier; // Quality scaling

                #ifdef _HIGH_QUALITY
                // Add normal mapping for high quality
                float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv + time * 0.01));
                float3x3 TBN = float3x3(input.tangentWS, input.bitangentWS, input.normalWS);
                normalWS = normalize(mul(normalTS, TBN));

                // Enhanced lighting calculation
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                energyColor += mainLight.color * NdotL * 0.3;
                #endif

                // Mobile optimization: reduce complex calculations for lower LOD levels
                if (_LODLevel > 1)
                {
                    // Simplified version for distant rendering
                    energyColor = baseColor * (1.0 + pulse * 0.2);
                    finalOpacity *= 0.7; // Reduce opacity for distant barriers
                }

                // Apply vertex colors if available
                energyColor *= input.color.rgb;
                finalOpacity *= input.color.a;

                // Ensure we don't exceed reasonable values
                energyColor = saturate(energyColor);
                finalOpacity = saturate(finalOpacity);

                return half4(energyColor, finalOpacity);
            }
            ENDHLSL
        }

        // Shadow casting pass for proper occlusion
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }

    // Fallback for older hardware
    FallBack "Hidden/Universal Render Pipeline/FallbackError"

    CustomEditor "HiveAsteroidsRoyale.Editors.BarrierShaderGUI"
}