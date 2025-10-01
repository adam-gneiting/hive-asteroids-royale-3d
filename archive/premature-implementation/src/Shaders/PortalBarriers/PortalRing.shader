Shader "HiveAsteroids/PortalBarrier/PortalRing"
{
    Properties
    {
        // Base Properties
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _AxisColor ("Axis Color", Color) = (1,0,0,1)
        _EmissionColor ("Emission Color", Color) = (2,2,2,1)
        _Metallic ("Metallic", Range(0,1)) = 0.8
        _Smoothness ("Smoothness", Range(0,1)) = 0.9

        // Ring Properties
        _InnerRadius ("Inner Radius", Range(0,1)) = 0.7
        _OuterRadius ("Outer Radius", Range(0,1)) = 1.0
        _RingThickness ("Ring Thickness", Range(0.01,0.5)) = 0.1
        _RingIntensity ("Ring Intensity", Range(0,3)) = 1.5

        // Energy Flow
        _FlowSpeed ("Flow Speed", Range(0,5)) = 1.0
        _FlowDirection ("Flow Direction", Range(-1,1)) = 1.0
        _EnergyFlowOffset ("Energy Flow Offset", Float) = 0
        _FlowIntensity ("Flow Intensity", Range(0,2)) = 1.0

        // Directional Indicators
        _DirectionArrows ("Direction Arrows", Range(0,1)) = 1
        _ArrowScale ("Arrow Scale", Range(0.1,2)) = 0.5
        _ArrowSpacing ("Arrow Spacing", Range(0.1,1)) = 0.3

        // Portal Connection Effect
        _ConnectionPulse ("Connection Pulse", Range(0,1)) = 0
        _PortalActive ("Portal Active", Range(0,1)) = 0

        // Holographic Effect
        _HologramStrength ("Hologram Strength", Range(0,1)) = 0.5
        _ScanlineFrequency ("Scanline Frequency", Float) = 50
        _ScanlineSpeed ("Scanline Speed", Range(0,5)) = 2

        // Distortion
        _DistortionAmount ("Distortion Amount", Range(0,0.1)) = 0.02
        _NoiseScale ("Noise Scale", Float) = 10

        // Textures
        _MainTex ("Base Texture", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _EmissionMap ("Emission Map", 2D) = "black" {}
        _FlowMap ("Flow Map", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
            "Queue"="Geometry"
            "RenderPipeline"="UniversalPipeline"
        }

        Pass
        {
            Name "PortalRingForward"
            Tags{"LightMode" = "UniversalForward"}

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            // URP includes
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // Multi-compile for optimization
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MOBILE_OPTIMIZED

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
                float3 tangentWS : TEXCOORD2;
                float3 bitangentWS : TEXCOORD3;
                float3 viewDirWS : TEXCOORD4;
                float2 uv : TEXCOORD5;
                float4 color : TEXCOORD6;

                #ifdef _MAIN_LIGHT_SHADOWS
                float4 shadowCoord : TEXCOORD7;
                #endif
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _AxisColor;
            float4 _EmissionColor;
            float _Metallic;
            float _Smoothness;
            float _InnerRadius;
            float _OuterRadius;
            float _RingThickness;
            float _RingIntensity;
            float _FlowSpeed;
            float _FlowDirection;
            float _EnergyFlowOffset;
            float _FlowIntensity;
            float _DirectionArrows;
            float _ArrowScale;
            float _ArrowSpacing;
            float _ConnectionPulse;
            float _PortalActive;
            float _HologramStrength;
            float _ScanlineFrequency;
            float _ScanlineSpeed;
            float _DistortionAmount;
            float _NoiseScale;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_FlowMap);
            SAMPLER(sampler_FlowMap);

            // Utility functions
            float2 rotateUV(float2 uv, float rotation)
            {
                float cosR = cos(rotation);
                float sinR = sin(rotation);
                float2x2 rotMatrix = float2x2(cosR, -sinR, sinR, cosR);
                uv -= 0.5;
                uv = mul(rotMatrix, uv);
                uv += 0.5;
                return uv;
            }

            float circle(float2 uv, float2 center, float radius, float softness)
            {
                float dist = distance(uv, center);
                return 1.0 - smoothstep(radius - softness, radius + softness, dist);
            }

            float ring(float2 uv, float2 center, float innerRadius, float outerRadius, float softness)
            {
                float outer = circle(uv, center, outerRadius, softness);
                float inner = circle(uv, center, innerRadius, softness);
                return outer - inner;
            }

            // Arrow pattern for directional indicators
            float arrow(float2 uv, float scale)
            {
                uv = (uv - 0.5) / scale;
                float arrowHead = max(abs(uv.x + uv.y * 0.5), abs(uv.x - uv.y * 0.5)) - 0.3;
                float arrowTail = abs(uv.y) - 0.1;
                arrowTail = max(arrowTail, uv.x - 0.3);
                return 1.0 - smoothstep(0.0, 0.02, min(arrowHead, arrowTail));
            }

            // Energy flow pattern
            float energyFlow(float2 uv, float time, float direction)
            {
                float angle = atan2(uv.y - 0.5, uv.x - 0.5);
                float flow = sin(angle * 8.0 + time * direction * 10.0) * 0.5 + 0.5;
                return flow;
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

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Setup
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(input.viewDirWS);
                float2 uv = input.uv;
                float2 centerUV = float2(0.5, 0.5);

                // Time-based animation
                float time = _Time.y * _FlowSpeed + _EnergyFlowOffset;

                // Sample textures
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float3 normalTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv));
                float4 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv);

                // Create ring mask
                float ringMask = ring(uv, centerUV, _InnerRadius, _OuterRadius, 0.02);

                // If not in ring area, discard
                clip(ringMask - 0.01);

                // Energy flow effect
                float2 flowUV = uv + SAMPLE_TEXTURE2D(_FlowMap, sampler_FlowMap, uv).rg * _DistortionAmount;
                float flow = energyFlow(flowUV, time, _FlowDirection) * _FlowIntensity;

                // Directional arrows
                float arrows = 0;
                if (_DirectionArrows > 0.5)
                {
                    // Create multiple arrows around the ring
                    float angle = atan2(uv.y - 0.5, uv.x - 0.5);
                    float arrowCount = 8.0;
                    float arrowAngle = fmod(angle + 3.14159, 6.28318 / arrowCount);
                    float2 arrowUV = float2(cos(arrowAngle), sin(arrowAngle)) * 0.5 + 0.5;
                    arrows = arrow(arrowUV, _ArrowScale) * step(_ArrowSpacing, fmod(time + angle, 1.0));
                }

                // Portal connection pulse
                float connectionEffect = _ConnectionPulse * sin(time * 5.0) * 0.5 + 0.5;

                // Holographic scanlines
                float scanlines = sin(uv.y * _ScanlineFrequency + time * _ScanlineSpeed) * 0.5 + 0.5;
                float hologram = lerp(1.0, scanlines, _HologramStrength);

                // Calculate distance from center for radial effects
                float distFromCenter = distance(uv, centerUV);
                float radialGradient = 1.0 - smoothstep(_InnerRadius, _OuterRadius, distFromCenter);

                // Combine base color with axis color
                float3 baseColor = albedo.rgb * _BaseColor.rgb * _AxisColor.rgb;

                // Apply energy flow
                baseColor += flow * _AxisColor.rgb * 0.5;

                // Apply directional arrows
                baseColor += arrows * _AxisColor.rgb * 2.0;

                // Apply connection effect
                baseColor += connectionEffect * _EmissionColor.rgb * 0.3;

                // Apply holographic effect
                baseColor *= hologram;

                // Apply radial gradient for depth
                baseColor *= (0.5 + radialGradient * 0.5);

                // Portal active state glow
                if (_PortalActive > 0.5)
                {
                    float activeGlow = sin(time * 3.0) * 0.3 + 0.7;
                    baseColor += _EmissionColor.rgb * activeGlow * 0.5;
                }

                // Calculate emission
                float3 emissionColor = emission.rgb * _EmissionColor.rgb;
                emissionColor += flow * _AxisColor.rgb * _RingIntensity;
                emissionColor += arrows * _AxisColor.rgb * 3.0;
                emissionColor *= ringMask;

                // Lighting calculation
                Light mainLight = GetMainLight();
                float3 lighting = mainLight.color * saturate(dot(normalWS, mainLight.direction));

                #ifndef _MOBILE_OPTIMIZED
                // Add additional lights for high quality
                #ifdef _ADDITIONAL_LIGHTS
                int additionalLightsCount = GetAdditionalLightsCount();
                for (int i = 0; i < additionalLightsCount; ++i)
                {
                    Light light = GetAdditionalLight(i, input.positionWS);
                    lighting += light.color * light.distanceAttenuation * saturate(dot(normalWS, light.direction));
                }
                #endif
                #endif

                // Apply lighting to base color
                baseColor *= (0.3 + lighting * 0.7);

                // Final color combination
                float3 finalColor = baseColor + emissionColor;

                // Apply vertex colors
                finalColor *= input.color.rgb;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        // Shadow casting pass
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

        // Depth only pass
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Lit"
    CustomEditor "HiveAsteroidsRoyale.Editors.PortalRingShaderGUI"
}