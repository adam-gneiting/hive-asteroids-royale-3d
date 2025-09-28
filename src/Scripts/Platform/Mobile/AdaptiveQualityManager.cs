using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Platform.Mobile
{
    /// <summary>
    /// Manages adaptive quality settings based on device capabilities and performance
    /// </summary>
    public class AdaptiveQualityManager : MonoBehaviour
    {
        [Header("Quality Settings")]
        [SerializeField] private QualityProfile[] qualityProfiles;
        [SerializeField] private bool enableAdaptiveQuality = true;
        [SerializeField] private float qualityCheckInterval = 2.0f;
        [SerializeField] private float performanceThreshold = 0.8f;
        
        [Header("Performance Monitoring")]
        [SerializeField] private int frameRateWindow = 60;
        [SerializeField] private float targetFrameRate = 60.0f;
        [SerializeField] private float minAcceptableFrameRate = 30.0f;
        
        [Header("Thermal Management")]
        [SerializeField] private bool enableThermalAdaptation = true;
        [SerializeField] private float thermalCheckInterval = 1.0f;
        [SerializeField] private ThermalThresholds thermalThresholds;
        
        // Current state
        private QualityProfile currentProfile;
        private DeviceProfiler.DeviceTier deviceTier;
        private int currentQualityLevel;
        private Queue<float> frameTimeHistory;
        private float lastQualityCheck;
        private float lastThermalCheck;
        private bool isPerformanceOptimized;
        
        // Events
        public static event Action<QualityProfile> OnQualityProfileChanged;
        public static event Action<int> OnQualityLevelChanged;
        public static event Action<float> OnPerformanceChanged;
        public static event Action<ThermalState> OnThermalStateChanged;
        
        [Serializable]
        public class QualityProfile
        {
            public string name;
            public DeviceProfiler.DeviceTier targetTier;
            public RenderingSettings rendering;
            public LightingSettings lighting;
            public PostProcessingSettings postProcessing;
            public ParticleSettings particles;
            public AudioSettings audio;
        }
        
        [Serializable]
        public class RenderingSettings
        {
            [Range(0.25f, 2.0f)] public float renderScale = 1.0f;
            public int maxTextureSize = 2048;
            public AnisotropicFiltering anisotropicFiltering = AnisotropicFiltering.Enable;
            public int anisotropicLevel = 8;
            public bool enableMSAA = true;
            public int msaaLevel = 4;
            public bool enableHDR = true;
            public ShadowQuality shadowQuality = ShadowQuality.All;
            public ShadowResolution shadowResolution = ShadowResolution.Medium;
            public int shadowDistance = 150;
            public int shadowCascades = 4;
            public bool enableSoftShadows = true;
            public bool enableRealtimeReflections = true;
            public int pixelLightCount = 4;
            public bool enableLODBias = true;
            [Range(0.5f, 2.0f)] public float lodBias = 1.0f;
        }
        
        [Serializable]
        public class LightingSettings
        {
            public bool enableDynamicLighting = true;
            public bool enableBakedLighting = true;
            public int maxDynamicLights = 8;
            public bool enableLightProbes = true;
            public bool enableReflectionProbes = true;
            public bool enableAmbientOcclusion = true;
            public bool enableVolumetricLighting = false;
            public bool enableGlobalIllumination = true;
        }
        
        [Serializable]
        public class PostProcessingSettings
        {
            public bool enablePostProcessing = true;
            public bool enableBloom = true;
            public bool enableColorGrading = true;
            public bool enableDepthOfField = false;
            public bool enableMotionBlur = false;
            public bool enableAntiAliasing = true;
            public bool enableSSAO = false;
            public bool enableSSR = false;
            public bool enableVignette = true;
            public bool enableChromaticAberration = false;
        }
        
        [Serializable]
        public class ParticleSettings
        {
            public int maxParticles = 1000;
            [Range(0.1f, 2.0f)] public float particleQuality = 1.0f;
            public bool enableSoftParticles = true;
            public bool enableParticleShadows = false;
            public bool enableParticleLighting = true;
            public int maxParticleSystems = 50;
        }
        
        [Serializable]
        public class AudioSettings
        {
            public AudioSpeakerMode speakerMode = AudioSpeakerMode.Stereo;
            public int dspBufferSize = 1024;
            public int sampleRate = 44100;
            public bool enableVirtualization = true;
            public int maxVirtualVoices = 512;
            public int maxRealVoices = 32;
        }
        
        [Serializable]
        public class ThermalThresholds
        {
            [Range(0f, 1f)] public float nominalThreshold = 0.0f;
            [Range(0f, 1f)] public float fairThreshold = 0.33f;
            [Range(0f, 1f)] public float seriousThreshold = 0.66f;
            [Range(0f, 1f)] public float criticalThreshold = 0.9f;
        }
        
        public enum ThermalState
        {
            Nominal,
            Fair,
            Serious,
            Critical
        }
        
        void Awake()
        {
            frameTimeHistory = new Queue<float>();
            InitializeQualityProfiles();
        }
        
        void Start()
        {
            deviceTier = DeviceProfiler.GetDeviceTier();
            SetQualityForDeviceTier(deviceTier);
            
            if (enableAdaptiveQuality)
            {
                InvokeRepeating(nameof(MonitorPerformance), qualityCheckInterval, qualityCheckInterval);
            }
            
            if (enableThermalAdaptation)
            {
                InvokeRepeating(nameof(MonitorThermalState), thermalCheckInterval, thermalCheckInterval);
            }
        }
        
        void Update()
        {
            // Track frame time for performance monitoring
            frameTimeHistory.Enqueue(Time.deltaTime);
            if (frameTimeHistory.Count > frameRateWindow)
            {
                frameTimeHistory.Dequeue();
            }
        }
        
        private void InitializeQualityProfiles()
        {
            if (qualityProfiles == null || qualityProfiles.Length == 0)
            {
                CreateDefaultQualityProfiles();
            }
        }
        
        private void CreateDefaultQualityProfiles()
        {
            qualityProfiles = new QualityProfile[4];
            
            // Ultra High Quality
            qualityProfiles[0] = new QualityProfile
            {
                name = "Ultra High",
                targetTier = DeviceProfiler.DeviceTier.UltraHigh,
                rendering = new RenderingSettings
                {
                    renderScale = 1.0f,
                    maxTextureSize = 4096,
                    anisotropicFiltering = AnisotropicFiltering.Enable,
                    anisotropicLevel = 16,
                    enableMSAA = true,
                    msaaLevel = 8,
                    enableHDR = true,
                    shadowQuality = ShadowQuality.All,
                    shadowResolution = ShadowResolution.VeryHigh,
                    shadowDistance = 200,
                    shadowCascades = 4,
                    enableSoftShadows = true,
                    enableRealtimeReflections = true,
                    pixelLightCount = 8,
                    lodBias = 1.0f
                },
                lighting = new LightingSettings
                {
                    enableDynamicLighting = true,
                    enableBakedLighting = true,
                    maxDynamicLights = 16,
                    enableLightProbes = true,
                    enableReflectionProbes = true,
                    enableAmbientOcclusion = true,
                    enableVolumetricLighting = true,
                    enableGlobalIllumination = true
                },
                postProcessing = new PostProcessingSettings
                {
                    enablePostProcessing = true,
                    enableBloom = true,
                    enableColorGrading = true,
                    enableDepthOfField = true,
                    enableMotionBlur = true,
                    enableAntiAliasing = true,
                    enableSSAO = true,
                    enableSSR = true,
                    enableVignette = true,
                    enableChromaticAberration = true
                },
                particles = new ParticleSettings
                {
                    maxParticles = 5000,
                    particleQuality = 1.0f,
                    enableSoftParticles = true,
                    enableParticleShadows = true,
                    enableParticleLighting = true,
                    maxParticleSystems = 100
                }
            };
            
            // High Quality
            qualityProfiles[1] = new QualityProfile
            {
                name = "High",
                targetTier = DeviceProfiler.DeviceTier.High,
                rendering = new RenderingSettings
                {
                    renderScale = 1.0f,
                    maxTextureSize = 2048,
                    anisotropicFiltering = AnisotropicFiltering.Enable,
                    anisotropicLevel = 8,
                    enableMSAA = true,
                    msaaLevel = 4,
                    enableHDR = true,
                    shadowQuality = ShadowQuality.All,
                    shadowResolution = ShadowResolution.High,
                    shadowDistance = 150,
                    shadowCascades = 4,
                    enableSoftShadows = true,
                    enableRealtimeReflections = true,
                    pixelLightCount = 4,
                    lodBias = 1.0f
                },
                postProcessing = new PostProcessingSettings
                {
                    enablePostProcessing = true,
                    enableBloom = true,
                    enableColorGrading = true,
                    enableDepthOfField = false,
                    enableMotionBlur = false,
                    enableAntiAliasing = true,
                    enableSSAO = false,
                    enableSSR = false
                }
            };
            
            // Medium Quality
            qualityProfiles[2] = new QualityProfile
            {
                name = "Medium",
                targetTier = DeviceProfiler.DeviceTier.Medium,
                rendering = new RenderingSettings
                {
                    renderScale = 0.8f,
                    maxTextureSize = 1024,
                    anisotropicFiltering = AnisotropicFiltering.Enable,
                    anisotropicLevel = 4,
                    enableMSAA = true,
                    msaaLevel = 2,
                    enableHDR = false,
                    shadowQuality = ShadowQuality.HardOnly,
                    shadowResolution = ShadowResolution.Medium,
                    shadowDistance = 100,
                    shadowCascades = 2,
                    enableSoftShadows = false,
                    enableRealtimeReflections = false,
                    pixelLightCount = 2,
                    lodBias = 1.2f
                },
                postProcessing = new PostProcessingSettings
                {
                    enablePostProcessing = true,
                    enableBloom = false,
                    enableColorGrading = true,
                    enableAntiAliasing = false
                }
            };
            
            // Low Quality
            qualityProfiles[3] = new QualityProfile
            {
                name = "Low",
                targetTier = DeviceProfiler.DeviceTier.Low,
                rendering = new RenderingSettings
                {
                    renderScale = 0.6f,
                    maxTextureSize = 512,
                    anisotropicFiltering = AnisotropicFiltering.Disable,
                    anisotropicLevel = 1,
                    enableMSAA = false,
                    msaaLevel = 0,
                    enableHDR = false,
                    shadowQuality = ShadowQuality.Disable,
                    shadowResolution = ShadowResolution.Low,
                    shadowDistance = 50,
                    shadowCascades = 1,
                    enableSoftShadows = false,
                    enableRealtimeReflections = false,
                    pixelLightCount = 1,
                    lodBias = 1.5f
                },
                postProcessing = new PostProcessingSettings
                {
                    enablePostProcessing = false
                }
            };
        }
        
        public void SetQualityForDeviceTier(DeviceProfiler.DeviceTier tier)
        {
            var profile = Array.Find(qualityProfiles, p => p.targetTier == tier);
            if (profile != null)
            {
                SetQualityProfile(profile);
                currentQualityLevel = GetQualityLevelForTier(tier);
            }
        }
        
        private int GetQualityLevelForTier(DeviceProfiler.DeviceTier tier)
        {
            return tier switch
            {
                DeviceProfiler.DeviceTier.UltraHigh => 3,
                DeviceProfiler.DeviceTier.High => 2,
                DeviceProfiler.DeviceTier.Medium => 1,
                DeviceProfiler.DeviceTier.Low => 0,
                _ => 1
            };
        }
        
        public void SetQualityProfile(QualityProfile profile)
        {
            if (profile == null) return;
            
            currentProfile = profile;
            ApplyQualitySettings(profile);
            OnQualityProfileChanged?.Invoke(profile);
            
            Debug.Log($"Quality profile set to: {profile.name}");
        }
        
        private void ApplyQualitySettings(QualityProfile profile)
        {
            // Apply rendering settings
            var rendering = profile.rendering;
            QualitySettings.masterTextureLimit = GetTextureLimitFromMaxSize(rendering.maxTextureSize);
            QualitySettings.anisotropicFiltering = rendering.anisotropicFiltering;
            QualitySettings.antiAliasing = rendering.enableMSAA ? rendering.msaaLevel : 0;
            QualitySettings.shadows = rendering.shadowQuality;
            QualitySettings.shadowResolution = rendering.shadowResolution;
            QualitySettings.shadowDistance = rendering.shadowDistance;
            QualitySettings.shadowCascades = rendering.shadowCascades;
            QualitySettings.softParticles = profile.particles.enableSoftParticles;
            QualitySettings.realtimeReflectionProbes = rendering.enableRealtimeReflections;
            QualitySettings.pixelLightCount = rendering.pixelLightCount;
            QualitySettings.lodBias = rendering.lodBias;
            
            // Apply render scale
            if (Camera.main != null)
            {
                var pipeline = RenderPipelineManager.currentPipeline;
                if (pipeline != null)
                {
                    // Apply render scale through render pipeline
                    ApplyRenderScale(rendering.renderScale);
                }
            }
            
            // Apply particle settings
            QualitySettings.particleRaycastBudget = profile.particles.maxParticles;
            
            // Apply audio settings
            var audio = profile.audio;
            AudioSettings.speakerMode = audio.speakerMode;
            AudioSettings.dspTime = audio.dspBufferSize;
        }
        
        private void ApplyRenderScale(float scale)
        {
            // This would need to be implemented based on the specific render pipeline
            // For URP: UniversalRenderPipeline.asset.renderScale = scale
            // For HDRP: HDRenderPipeline.asset.renderPipelineSettings.dynamicResolutionSettings.enabled = true
        }
        
        private int GetTextureLimitFromMaxSize(int maxSize)
        {
            return maxSize switch
            {
                >= 4096 => 0,
                >= 2048 => 1,
                >= 1024 => 2,
                >= 512 => 3,
                _ => 4
            };
        }
        
        private void MonitorPerformance()
        {
            if (frameTimeHistory.Count < frameRateWindow) return;
            
            float averageFrameTime = 0f;
            foreach (float frameTime in frameTimeHistory)
            {
                averageFrameTime += frameTime;
            }
            averageFrameTime /= frameTimeHistory.Count;
            
            float currentFPS = 1.0f / averageFrameTime;
            float performanceRatio = currentFPS / targetFrameRate;
            
            OnPerformanceChanged?.Invoke(performanceRatio);
            
            // Adjust quality based on performance
            if (performanceRatio < performanceThreshold && currentQualityLevel > 0)
            {
                // Performance is poor, reduce quality
                ReduceQuality();
            }
            else if (performanceRatio > 1.2f && currentQualityLevel < qualityProfiles.Length - 1)
            {
                // Performance is good, potentially increase quality
                IncreaseQuality();
            }
        }
        
        private void MonitorThermalState()
        {
            float thermalState = GetCurrentThermalState();
            ThermalState state = GetThermalStateFromValue(thermalState);
            
            OnThermalStateChanged?.Invoke(state);
            
            // Adjust quality based on thermal state
            switch (state)
            {
                case ThermalState.Critical:
                    if (currentQualityLevel > 0)
                    {
                        SetQualityLevel(0); // Force lowest quality
                    }
                    break;
                    
                case ThermalState.Serious:
                    if (currentQualityLevel > 1)
                    {
                        ReduceQuality();
                    }
                    break;
                    
                case ThermalState.Fair:
                    if (currentQualityLevel > 2)
                    {
                        ReduceQuality();
                    }
                    break;
                    
                case ThermalState.Nominal:
                    // Thermal state is good, no action needed
                    break;
            }
        }
        
        private float GetCurrentThermalState()
        {
#if UNITY_IOS && !UNITY_EDITOR
            // iOS thermal state detection
            return GetIOSThermalState();
#elif UNITY_ANDROID && !UNITY_EDITOR
            // Android thermal state detection
            return GetAndroidThermalState();
#else
            return 0.0f; // No thermal issues in editor
#endif
        }
        
        private ThermalState GetThermalStateFromValue(float value)
        {
            if (value >= thermalThresholds.criticalThreshold) return ThermalState.Critical;
            if (value >= thermalThresholds.seriousThreshold) return ThermalState.Serious;
            if (value >= thermalThresholds.fairThreshold) return ThermalState.Fair;
            return ThermalState.Nominal;
        }
        
        public void ReduceQuality()
        {
            if (currentQualityLevel > 0)
            {
                SetQualityLevel(currentQualityLevel - 1);
            }
        }
        
        public void IncreaseQuality()
        {
            if (currentQualityLevel < qualityProfiles.Length - 1)
            {
                SetQualityLevel(currentQualityLevel + 1);
            }
        }
        
        public void SetQualityLevel(int level)
        {
            level = Mathf.Clamp(level, 0, qualityProfiles.Length - 1);
            if (level != currentQualityLevel)
            {
                currentQualityLevel = level;
                SetQualityProfile(qualityProfiles[level]);
                OnQualityLevelChanged?.Invoke(level);
            }
        }
        
        public void SetAdaptiveQualityEnabled(bool enabled)
        {
            enableAdaptiveQuality = enabled;
            
            if (enabled)
            {
                InvokeRepeating(nameof(MonitorPerformance), qualityCheckInterval, qualityCheckInterval);
            }
            else
            {
                CancelInvoke(nameof(MonitorPerformance));
            }
        }
        
        public void SetThermalAdaptationEnabled(bool enabled)
        {
            enableThermalAdaptation = enabled;
            
            if (enabled)
            {
                InvokeRepeating(nameof(MonitorThermalState), thermalCheckInterval, thermalCheckInterval);
            }
            else
            {
                CancelInvoke(nameof(MonitorThermalState));
            }
        }
        
        // Public API
        public QualityProfile GetCurrentProfile()
        {
            return currentProfile;
        }
        
        public int GetCurrentQualityLevel()
        {
            return currentQualityLevel;
        }
        
        public string GetCurrentQualityName()
        {
            return currentProfile?.name ?? "Unknown";
        }
        
        public float GetCurrentPerformanceRatio()
        {
            if (frameTimeHistory.Count == 0) return 1.0f;
            
            float averageFrameTime = 0f;
            foreach (float frameTime in frameTimeHistory)
            {
                averageFrameTime += frameTime;
            }
            averageFrameTime /= frameTimeHistory.Count;
            
            return (1.0f / averageFrameTime) / targetFrameRate;
        }
        
        public QualityProfile[] GetAvailableProfiles()
        {
            return qualityProfiles;
        }
        
        // Platform-specific thermal state methods (stubs for compilation)
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float _getIOSThermalState();
        
        private float GetIOSThermalState()
        {
            return _getIOSThermalState();
        }
#endif
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private float GetAndroidThermalState()
        {
            // Android thermal state detection implementation
            return 0.0f;
        }
#endif
    }
}