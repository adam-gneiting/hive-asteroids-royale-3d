Shader "HiveAsteroids/SpaceshipPBR"
{
    Properties
    {
        [Header(Base Maps)]
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)

        [Header(Surface Properties)]
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.5
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.5
        _MetallicGlossMap ("Metallic Map (R) Smoothness (A)", 2D) = "white" {}

        [Header(Normal Mapping)]
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0

        [Header(Emission)]
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _EmissionStrength ("Emission Strength", Float) = 1.0

        [Header(Engine Glow)]
        [HDR] _EngineGlowColor ("Engine Glow Color", Color) = (0,0.5,1,1)
        _EngineGlowMap ("Engine Glow Mask", 2D) = "black" {}
        _EngineGlowIntensity ("Engine Glow Intensity", Float) = 2.0
        _EngineGlowPulse ("Engine Glow Pulse Speed", Float) = 3.0

        [Header(Shield Effects)]
        [HDR] _ShieldColor ("Shield Color", Color) = (0,1,1,0.3)
        _ShieldNoise ("Shield Noise", 2D) = "white" {}
        _ShieldDistortion ("Shield Distortion", Float) = 0.1
        _ShieldActive ("Shield Active", Float) = 0.0

        [Header(Damage Effects)]
        _DamageMap ("Damage Mask", 2D) = "black" {}
        _DamageAmount ("Damage Amount", Range(0.0, 1.0)) = 0.0
        _DamageColor ("Damage Color", Color) = (1,0.3,0,1)

        [Header(Mobile Optimization)]
        _LODFade ("LOD Fade", Range(0.0, 1.0)) = 1.0

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        [Enum(Off, 0, On, 1)] _ZWrite ("Z Write", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // Universal Render Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _MIXED_LIGHTING_SUBTRACTIVE

            // Unity keywords
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fog

            // Shader features
            #pragma shader_feature _NORMALMAP
            #pragma shader_feature _METALLICSPECGLOSSMAP
            #pragma shader_feature _EMISSION
            #pragma shader_feature _ENGINE_GLOW
            #pragma shader_feature _SHIELD_ACTIVE
            #pragma shader_feature _DAMAGE_EFFECTS

            // Mobile optimization keywords
            #pragma multi_compile _ _MOBILE_OPTIMIZATION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float4 tangentOS    : TANGENT;
                float2 texcoord     : TEXCOORD0;
                float2 lightmapUV   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv                       : TEXCOORD0;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 1);

                float3 positionWS               : TEXCOORD2;
                float3 normalWS                 : TEXCOORD3;
                #ifdef _NORMALMAP
                float4 tangentWS                : TEXCOORD4;
                #endif

                float3 viewDirWS                : TEXCOORD5;
                half4 fogFactorAndVertexLight   : TEXCOORD6;
                float4 shadowCoord              : TEXCOORD7;

                float4 positionCS               : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Texture and sampler declarations
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            TEXTURE2D(_EngineGlowMap); SAMPLER(sampler_EngineGlowMap);
            TEXTURE2D(_ShieldNoise); SAMPLER(sampler_ShieldNoise);
            TEXTURE2D(_DamageMap); SAMPLER(sampler_DamageMap);

            // Property declarations
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Metallic;
                float _Smoothness;
                float _BumpScale;
                float4 _EmissionColor;
                float _EmissionStrength;
                float4 _EngineGlowColor;
                float _EngineGlowIntensity;
                float _EngineGlowPulse;
                float4 _ShieldColor;
                float _ShieldDistortion;
                float _ShieldActive;
                float4 _DamageColor;
                float _DamageAmount;
                float _LODFade;
            CBUFFER_END

            // Utility functions
            float3 GetEngineGlow(float2 uv, float time)
            {
                float glow = SAMPLE_TEXTURE2D(_EngineGlowMap, sampler_EngineGlowMap, uv).r;
                float pulse = sin(time * _EngineGlowPulse) * 0.5 + 0.5;
                return _EngineGlowColor.rgb * glow * _EngineGlowIntensity * pulse;
            }

            float3 GetShieldEffect(float2 uv, float3 normalWS, float time)
            {
                float2 noiseUV = uv + time * 0.1;
                float noise = SAMPLE_TEXTURE2D(_ShieldNoise, sampler_ShieldNoise, noiseUV).r;

                float fresnel = 1.0 - saturate(dot(normalWS, _WorldSpaceCameraPos - _WorldSpaceCameraPos));
                fresnel = pow(fresnel, 2.0);

                float shield = fresnel * noise * _ShieldActive;
                return _ShieldColor.rgb * shield;
            }

            float3 GetDamageEffect(float2 uv)
            {
                float damage = SAMPLE_TEXTURE2D(_DamageMap, sampler_DamageMap, uv).r;
                return _DamageColor.rgb * damage * _DamageAmount;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.positionWS = vertexInput.positionWS;
                output.positionCS = vertexInput.positionCS;

                output.normalWS = normalInput.normalWS;
                #ifdef _NORMALMAP
                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);
                #endif

                output.viewDirWS = GetWorldSpaceViewDir(vertexInput.positionWS);

                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
                half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);

                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(output.normalWS.xyz, output.vertexSH);

                output.shadowCoord = GetShadowCoord(vertexInput);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample base texture
                half4 albedoAlpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                albedoAlpha *= _BaseColor;

                // Mobile optimization: early alpha test
                #ifdef _MOBILE_OPTIMIZATION
                clip(albedoAlpha.a - 0.01);
                #endif

                // Sample metallic/smoothness
                half4 metallicSmoothness = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, input.uv);
                half metallic = metallicSmoothness.r * _Metallic;
                half smoothness = metallicSmoothness.a * _Smoothness;

                // Normal mapping
                half3 normalTS = SampleNormal(input.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);

                #ifdef _NORMALMAP
                float sgn = input.tangentWS.w;
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
                input.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
                #endif

                input.normalWS = NormalizeNormalPerPixel(input.normalWS);
                input.viewDirWS = SafeNormalize(input.viewDirWS);

                // Lighting calculation
                SurfaceData surfaceData;
                surfaceData.albedo = albedoAlpha.rgb;
                surfaceData.metallic = metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.emission = 0;
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = albedoAlpha.a * _LODFade;

                InputData inputData;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = input.normalWS;
                inputData.viewDirectionWS = input.viewDirWS;
                inputData.shadowCoord = input.shadowCoord;
                inputData.fogCoord = input.fogFactorAndVertexLight.x;
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
                inputData.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);

                // Calculate lighting
                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                // Add emission effects
                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb;
                emission *= _EmissionColor.rgb * _EmissionStrength;

                // Add engine glow
                #ifdef _ENGINE_GLOW
                emission += GetEngineGlow(input.uv, _Time.y);
                #endif

                // Add shield effects
                #ifdef _SHIELD_ACTIVE
                emission += GetShieldEffect(input.uv, input.normalWS, _Time.y);
                #endif

                // Add damage effects
                #ifdef _DAMAGE_EFFECTS
                emission += GetDamageEffect(input.uv);
                #endif

                color.rgb += emission;

                // Apply fog
                color.rgb = MixFog(color.rgb, inputData.fogCoord);

                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask 0
            Cull[_Cull]

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags{"LightMode" = "Meta"}

            Cull Off

            HLSLPROGRAM
            #pragma vertex UniversalVertexMeta
            #pragma fragment UniversalFragmentMeta

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitMetaPass.hlsl"
            ENDHLSL
        }
    }

    // Mobile fallback
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        LOD 150

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 texcoord     : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv           : TEXCOORD0;
                float3 positionWS   : TEXCOORD1;
                float3 normalWS     : TEXCOORD2;
                half fogFactor      : TEXCOORD3;
                float4 positionCS   : SV_POSITION;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.positionWS = vertexInput.positionWS;
                output.positionCS = vertexInput.positionCS;
                output.normalWS = normalInput.normalWS;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                // Simple Lambert lighting
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(input.normalWS, mainLight.direction));
                half3 color = albedo.rgb * mainLight.color * NdotL;

                color = MixFog(color, input.fogFactor);

                return half4(color, albedo.a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "HiveAsteroids.Graphics.SpaceshipPBRShaderGUI"
}