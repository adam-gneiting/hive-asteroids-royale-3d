Shader "HiveAsteroids/AsteroidSurface"
{
    Properties
    {
        [Header(Base Surface)]
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.6, 0.55, 0.5, 1)
        _BaseColorVariation ("Color Variation", Color) = (0.8, 0.75, 0.7, 1)

        [Header(Surface Properties)]
        _Roughness ("Roughness", Range(0.0, 1.0)) = 0.85
        _RoughnessMap ("Roughness Map", 2D) = "white" {}
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.05
        _MetallicMap ("Metallic Map", 2D) = "black" {}

        [Header(Normal Mapping)]
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _DetailNormalMap ("Detail Normal", 2D) = "bump" {}
        _DetailNormalScale ("Detail Normal Scale", Float) = 0.5

        [Header(Height Displacement)]
        _HeightMap ("Height Map", 2D) = "gray" {}
        _HeightScale ("Height Scale", Float) = 0.02
        _HeightOffset ("Height Offset", Float) = 0.0

        [Header(Ambient Occlusion)]
        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0.0, 1.0)) = 1.0

        [Header(Mineral Veins)]
        _VeinMap ("Vein Mask", 2D) = "black" {}
        _VeinColor ("Vein Color", Color) = (0.8, 0.6, 0.3, 1)
        _VeinMetallic ("Vein Metallic", Range(0.0, 1.0)) = 0.8
        _VeinRoughness ("Vein Roughness", Range(0.0, 1.0)) = 0.3
        [HDR] _VeinEmission ("Vein Emission", Color) = (0, 0, 0, 1)

        [Header(Procedural Variation)]
        _NoiseScale ("Noise Scale", Float) = 10.0
        _NoiseStrength ("Noise Strength", Float) = 0.3
        _ColorVariationStrength ("Color Variation", Range(0.0, 1.0)) = 0.2

        [Header(Atmosphere Effects)]
        _RimPower ("Rim Power", Float) = 2.0
        _RimIntensity ("Rim Intensity", Float) = 0.5
        [HDR] _RimColor ("Rim Color", Color) = (0.5, 0.7, 1.0, 1)

        [Header(LOD and Optimization)]
        _LODFade ("LOD Fade", Range(0.0, 1.0)) = 1.0
        _DetailDistance ("Detail Distance", Float) = 50.0

        [Header(Rendering)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2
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
            #pragma shader_feature _DETAIL_NORMALMAP
            #pragma shader_feature _HEIGHTMAP
            #pragma shader_feature _OCCLUSIONMAP
            #pragma shader_feature _METALLICMAP
            #pragma shader_feature _ROUGHNESSMAP
            #pragma shader_feature _MINERAL_VEINS
            #pragma shader_feature _PROCEDURAL_VARIATION
            #pragma shader_feature _ATMOSPHERE_EFFECTS

            // Mobile optimization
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
                #if defined(_NORMALMAP) || defined(_DETAIL_NORMALMAP)
                float4 tangentWS                : TEXCOORD4;
                #endif

                float3 viewDirWS                : TEXCOORD5;
                half4 fogFactorAndVertexLight   : TEXCOORD6;
                float4 shadowCoord              : TEXCOORD7;

                #ifdef _PROCEDURAL_VARIATION
                float3 worldPosition            : TEXCOORD8;
                #endif

                float4 positionCS               : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Texture and sampler declarations
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
            TEXTURE2D(_MetallicMap); SAMPLER(sampler_MetallicMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DetailNormalMap); SAMPLER(sampler_DetailNormalMap);
            TEXTURE2D(_HeightMap); SAMPLER(sampler_HeightMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_VeinMap); SAMPLER(sampler_VeinMap);

            // Property declarations
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _BaseColorVariation;
                float _Roughness;
                float _Metallic;
                float _BumpScale;
                float _DetailNormalScale;
                float _HeightScale;
                float _HeightOffset;
                float _OcclusionStrength;
                float4 _VeinColor;
                float _VeinMetallic;
                float _VeinRoughness;
                float4 _VeinEmission;
                float _NoiseScale;
                float _NoiseStrength;
                float _ColorVariationStrength;
                float _RimPower;
                float _RimIntensity;
                float4 _RimColor;
                float _LODFade;
                float _DetailDistance;
            CBUFFER_END

            // Utility functions
            float3 GetProceduralNoise(float3 worldPos)
            {
                float3 p = worldPos * _NoiseScale;

                // Multi-octave noise for realistic surface variation
                float noise1 = sin(p.x) * cos(p.y) * sin(p.z);
                float noise2 = sin(p.x * 2.1) * cos(p.y * 1.9) * sin(p.z * 2.3) * 0.5;
                float noise3 = sin(p.x * 4.2) * cos(p.y * 3.8) * sin(p.z * 4.6) * 0.25;

                return float3(noise1, noise2, noise3) * _NoiseStrength;
            }

            float3 GetColorVariation(float3 worldPos)
            {
                float3 noise = GetProceduralNoise(worldPos * 0.1);
                float3 variation = lerp(_BaseColor.rgb, _BaseColorVariation.rgb,
                                      saturate(noise.x * _ColorVariationStrength + 0.5));
                return variation;
            }

            float GetDetailFade(float3 worldPos, float3 cameraPos)
            {
                float distance = length(worldPos - cameraPos);
                return saturate((_DetailDistance - distance) / _DetailDistance);
            }

            float3 BlendNormals(float3 normal1, float3 normal2, float blend)
            {
                return normalize(lerp(normal1, normal2, blend));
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
                #if defined(_NORMALMAP) || defined(_DETAIL_NORMALMAP)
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

                #ifdef _PROCEDURAL_VARIATION
                output.worldPosition = vertexInput.positionWS;
                #endif

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample base texture
                half4 albedoAlpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                // Apply procedural color variation
                #ifdef _PROCEDURAL_VARIATION
                float3 baseColor = GetColorVariation(input.worldPosition);
                albedoAlpha.rgb *= baseColor;
                #else
                albedoAlpha.rgb *= _BaseColor.rgb;
                #endif

                // Sample material properties
                half roughness = _Roughness;
                #ifdef _ROUGHNESSMAP
                roughness *= SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, input.uv).r;
                #endif

                half metallic = _Metallic;
                #ifdef _METALLICMAP
                metallic *= SAMPLE_TEXTURE2D(_MetallicMap, sampler_MetallicMap, input.uv).r;
                #endif

                // Sample and apply mineral veins
                #ifdef _MINERAL_VEINS
                half veinMask = SAMPLE_TEXTURE2D(_VeinMap, sampler_VeinMap, input.uv).r;
                albedoAlpha.rgb = lerp(albedoAlpha.rgb, _VeinColor.rgb, veinMask);
                metallic = lerp(metallic, _VeinMetallic, veinMask);
                roughness = lerp(roughness, _VeinRoughness, veinMask);
                #endif

                // Calculate detail fade based on distance
                float detailFade = GetDetailFade(input.positionWS, _WorldSpaceCameraPos);

                // Normal mapping
                half3 normalTS = SampleNormal(input.uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);

                #ifdef _DETAIL_NORMALMAP
                half3 detailNormalTS = SampleNormal(input.uv * 4, TEXTURE2D_ARGS(_DetailNormalMap, sampler_DetailNormalMap),
                                                   _DetailNormalScale * detailFade);
                normalTS = BlendNormals(normalTS, detailNormalTS, detailFade);
                #endif

                #if defined(_NORMALMAP) || defined(_DETAIL_NORMALMAP)
                float sgn = input.tangentWS.w;
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
                input.normalWS = TransformTangentToWorld(normalTS, tangentToWorld);
                #endif

                input.normalWS = NormalizeNormalPerPixel(input.normalWS);
                input.viewDirWS = SafeNormalize(input.viewDirWS);

                // Ambient occlusion
                half occlusion = 1.0;
                #ifdef _OCCLUSIONMAP
                occlusion = lerp(1.0, SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).r, _OcclusionStrength);
                #endif

                // Lighting calculation
                SurfaceData surfaceData;
                surfaceData.albedo = albedoAlpha.rgb;
                surfaceData.metallic = metallic;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = 1.0 - roughness;
                surfaceData.normalTS = normalTS;
                surfaceData.emission = 0;
                surfaceData.occlusion = occlusion;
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

                // Calculate PBR lighting
                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                // Add mineral vein emission
                #ifdef _MINERAL_VEINS
                half veinMask = SAMPLE_TEXTURE2D(_VeinMap, sampler_VeinMap, input.uv).r;
                color.rgb += _VeinEmission.rgb * veinMask;
                #endif

                // Add atmospheric rim lighting
                #ifdef _ATMOSPHERE_EFFECTS
                float rimDot = 1.0 - saturate(dot(input.normalWS, input.viewDirWS));
                float rimIntensity = pow(rimDot, _RimPower) * _RimIntensity;
                color.rgb += _RimColor.rgb * rimIntensity;
                #endif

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
    }

    // Mobile LOD fallback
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
                float _Roughness;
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

                // Simple Lambert lighting for mobile
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(input.normalWS, mainLight.direction));

                // Add basic ambient
                half3 ambient = SampleSH(input.normalWS) * 0.5;

                half3 color = albedo.rgb * (mainLight.color * NdotL + ambient);
                color = MixFog(color, input.fogFactor);

                return half4(color, albedo.a);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "HiveAsteroids.Graphics.AsteroidSurfaceShaderGUI"
}