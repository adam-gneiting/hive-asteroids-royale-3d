using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Platform.Mobile
{
    /// <summary>
    /// Detects and profiles device capabilities for adaptive quality settings
    /// </summary>
    public class DeviceProfiler : MonoBehaviour
    {
        [Header("Profiling Settings")]
        [SerializeField] private bool enableAutomaticProfiling = true;
        [SerializeField] private bool enableBenchmarking = true;
        [SerializeField] private float benchmarkDuration = 3.0f;
        
        // Device information
        public static DeviceProfile CurrentProfile { get; private set; }
        public static DeviceTier CurrentTier { get; private set; }
        public static DeviceCapabilities CurrentCapabilities { get; private set; }
        
        // Events
        public static event Action<DeviceProfile> OnDeviceProfileDetected;
        public static event Action<DeviceTier> OnDeviceTierDetermined;
        public static event Action<PerformanceBenchmark> OnBenchmarkCompleted;
        
        // Cached values
        private static bool isProfiled = false;
        private static PerformanceBenchmark lastBenchmark;
        
        public enum DeviceTier
        {
            UltraHigh,
            High,
            Medium,
            Low
        }
        
        [Serializable]
        public class DeviceProfile
        {
            public string deviceName;
            public string operatingSystem;
            public string processor;
            public string graphicsDevice;
            public int systemMemoryMB;
            public int graphicsMemoryMB;
            public int screenWidth;
            public int screenHeight;
            public float screenDpi;
            public DeviceTier tier;
            public DateTime profiledAt;
        }
        
        [Serializable]
        public class DeviceCapabilities
        {
            // Graphics capabilities
            public GraphicsDeviceType graphicsDeviceType;
            public int maxTextureSize;
            public bool supportsComputeShaders;
            public bool supportsGeometryShaders;
            public bool supportsTessellationShaders;
            public bool supportsInstancing;
            public bool supportsMultisampling;
            public bool supportsHDR;
            public RenderTextureFormat[] supportedRenderTextureFormats;
            public TextureFormat[] supportedTextureFormats;
            
            // Platform-specific
            public bool supportsVibration;
            public bool supportsGyroscope;
            public bool supportsAccelerometer;
            public bool supportsMagnetometer;
            public bool supportsLocationService;
            public bool supportsCameraAccess;
            public bool supportsMicrophone;
            
            // Performance indicators
            public int shaderLevel;
            public bool supportsRayTracing;
            public bool supportsMeshShaders;
            public bool supportsVariableRateShading;
            public int maxAnisotropyLevel;
            public int recommendedMSAALevel;
        }
        
        [Serializable]
        public class PerformanceBenchmark
        {
            public float averageFrameTime;
            public float averageFPS;
            public float minFPS;
            public float maxFPS;
            public float frameTimeVariance;
            public float memoryUsageMB;
            public float thermalState;
            public int droppedFrames;
            public DateTime benchmarkedAt;
            public float benchmarkScore;
        }
        
        void Awake()
        {
            if (!isProfiled)
            {
                DetectDeviceCapabilities();
            }
        }
        
        void Start()
        {
            if (enableBenchmarking && Application.isPlaying)
            {
                StartCoroutine(RunPerformanceBenchmark());
            }
        }
        
        public static void DetectDeviceCapabilities()
        {
            if (isProfiled) return;
            
            CurrentProfile = CreateDeviceProfile();
            CurrentCapabilities = DetectCapabilities();
            CurrentTier = DetermineDeviceTier(CurrentProfile, CurrentCapabilities);
            
            isProfiled = true;
            
            OnDeviceProfileDetected?.Invoke(CurrentProfile);
            OnDeviceTierDetermined?.Invoke(CurrentTier);
            
            Debug.Log($"Device profiled: {CurrentProfile.deviceName} - Tier: {CurrentTier}");
            LogDetailedCapabilities();
        }
        
        private static DeviceProfile CreateDeviceProfile()
        {
            var profile = new DeviceProfile
            {
                deviceName = SystemInfo.deviceName,
                operatingSystem = SystemInfo.operatingSystem,
                processor = SystemInfo.processorType,
                graphicsDevice = SystemInfo.graphicsDeviceName,
                systemMemoryMB = SystemInfo.systemMemorySize,
                graphicsMemoryMB = SystemInfo.graphicsMemorySize,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                screenDpi = Screen.dpi,
                profiledAt = DateTime.Now
            };
            
            return profile;
        }
        
        private static DeviceCapabilities DetectCapabilities()
        {
            var capabilities = new DeviceCapabilities
            {
                graphicsDeviceType = SystemInfo.graphicsDeviceType,
                maxTextureSize = SystemInfo.maxTextureSize,
                supportsComputeShaders = SystemInfo.supportsComputeShaders,
                supportsGeometryShaders = SystemInfo.supportsGeometryShaders,
                supportsTessellationShaders = SystemInfo.supportsTessellationShaders,
                supportsInstancing = SystemInfo.supportsInstancing,
                supportsMultisampling = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32),
                supportsHDR = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf),
                
                // Device sensors
                supportsVibration = SystemInfo.supportsVibration,
                supportsGyroscope = SystemInfo.supportsGyroscope,
                supportsAccelerometer = SystemInfo.supportsAccelerometer,
                supportsMagnetometer = Input.compass.enabled,
                supportsLocationService = SystemInfo.supportsLocationService,
                supportsCameraAccess = WebCamTexture.devices.Length > 0,
                supportsMicrophone = Microphone.devices.Length > 0,
                
                // Graphics features
                shaderLevel = SystemInfo.graphicsShaderLevel,
                supportsRayTracing = SystemInfo.supportsRayTracing,
                supportsMeshShaders = SystemInfo.hasDynamicUniformArrayIndexingInFragmentShaders,
                supportsVariableRateShading = false, // Platform specific detection needed
                maxAnisotropyLevel = QualitySettings.anisotropicFiltering == AnisotropicFiltering.Enable ? 16 : 1,
                recommendedMSAALevel = DetermineRecommendedMSAA()
            };
            
            // Detect supported formats
            capabilities.supportedRenderTextureFormats = GetSupportedRenderTextureFormats();
            capabilities.supportedTextureFormats = GetSupportedTextureFormats();
            
            // Platform-specific capability detection
            DetectPlatformSpecificCapabilities(ref capabilities);
            
            return capabilities;
        }
        
        private static void DetectPlatformSpecificCapabilities(ref DeviceCapabilities capabilities)
        {
#if UNITY_IOS
            // iOS-specific detection
            capabilities.supportsVariableRateShading = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal &&
                                                      SystemInfo.graphicsDeviceName.Contains("A15") ||
                                                      SystemInfo.graphicsDeviceName.Contains("A16") ||
                                                      SystemInfo.graphicsDeviceName.Contains("A17");
#elif UNITY_ANDROID
            // Android-specific detection
            string gpuName = SystemInfo.graphicsDeviceName.ToLower();
            capabilities.supportsVariableRateShading = gpuName.Contains("adreno 730") ||
                                                      gpuName.Contains("adreno 740") ||
                                                      gpuName.Contains("mali-g715") ||
                                                      gpuName.Contains("xclipse");
#endif
        }
        
        private static DeviceTier DetermineDeviceTier(DeviceProfile profile, DeviceCapabilities capabilities)
        {
            int score = 0;
            
            // Memory score (0-30 points)
            if (profile.systemMemoryMB >= 8192) score += 30;
            else if (profile.systemMemoryMB >= 6144) score += 25;
            else if (profile.systemMemoryMB >= 4096) score += 20;
            else if (profile.systemMemoryMB >= 3072) score += 15;
            else if (profile.systemMemoryMB >= 2048) score += 10;
            else score += 5;
            
            // Graphics score (0-30 points)
            if (capabilities.supportsRayTracing) score += 30;
            else if (capabilities.supportsMeshShaders) score += 25;
            else if (capabilities.supportsComputeShaders && capabilities.maxTextureSize >= 4096) score += 20;
            else if (capabilities.supportsComputeShaders) score += 15;
            else if (capabilities.maxTextureSize >= 2048) score += 10;
            else score += 5;
            
            // Platform and GPU specific bonuses (0-20 points)
            string gpuName = profile.graphicsDevice.ToLower();
            if (IsHighEndGPU(gpuName)) score += 20;
            else if (IsMidRangeGPU(gpuName)) score += 15;
            else if (IsLowEndGPU(gpuName)) score += 10;
            else score += 5;
            
            // Screen resolution penalty/bonus (0-10 points)
            int pixelCount = profile.screenWidth * profile.screenHeight;
            if (pixelCount >= 3840 * 2160) score -= 5; // 4K penalty
            else if (pixelCount >= 2560 * 1440) score -= 2; // QHD penalty
            else if (pixelCount >= 1920 * 1080) score += 5; // FHD bonus
            else score += 10; // Lower res bonus
            
            // API level bonus (0-10 points)
            if (capabilities.graphicsDeviceType == GraphicsDeviceType.Metal ||
                capabilities.graphicsDeviceType == GraphicsDeviceType.Vulkan) score += 10;
            else if (capabilities.graphicsDeviceType == GraphicsDeviceType.OpenGLES3) score += 5;
            
            // Determine tier based on total score
            if (score >= 80) return DeviceTier.UltraHigh;
            else if (score >= 60) return DeviceTier.High;
            else if (score >= 40) return DeviceTier.Medium;
            else return DeviceTier.Low;
        }
        
        private static bool IsHighEndGPU(string gpuName)
        {
            string[] highEndGPUs = {
                "a17", "a16", "a15", "a14", // Apple
                "adreno 730", "adreno 740", "adreno 750", // Qualcomm
                "mali-g715", "mali-g720", "xclipse", // ARM/Samsung
                "rtx", "gtx 16", "gtx 20", "gtx 30", "gtx 40" // NVIDIA (for potential future support)
            };
            
            return Array.Exists(highEndGPUs, gpu => gpuName.Contains(gpu));
        }
        
        private static bool IsMidRangeGPU(string gpuName)
        {
            string[] midRangeGPUs = {
                "a12", "a13", "a11", // Apple
                "adreno 650", "adreno 660", "adreno 685", // Qualcomm
                "mali-g77", "mali-g78", "mali-g710", // ARM
                "tegra" // NVIDIA
            };
            
            return Array.Exists(midRangeGPUs, gpu => gpuName.Contains(gpu));
        }
        
        private static bool IsLowEndGPU(string gpuName)
        {
            string[] lowEndGPUs = {
                "a9", "a10", "a8", // Apple
                "adreno 530", "adreno 540", "adreno 620", "adreno 630", // Qualcomm
                "mali-g52", "mali-g57", "mali-g71", "mali-g72", // ARM
                "powervr" // PowerVR
            };
            
            return Array.Exists(lowEndGPUs, gpu => gpuName.Contains(gpu));
        }
        
        private static int DetermineRecommendedMSAA()
        {
            // Base on graphics memory and device capabilities
            if (SystemInfo.graphicsMemorySize >= 1024 && SystemInfo.maxTextureSize >= 4096)
                return 4;
            else if (SystemInfo.graphicsMemorySize >= 512)
                return 2;
            else
                return 0;
        }
        
        private static RenderTextureFormat[] GetSupportedRenderTextureFormats()
        {
            var supportedFormats = new List<RenderTextureFormat>();
            var formatsToTest = new RenderTextureFormat[]
            {
                RenderTextureFormat.ARGB32,
                RenderTextureFormat.RGB565,
                RenderTextureFormat.ARGB4444,
                RenderTextureFormat.ARGB1555,
                RenderTextureFormat.Default,
                RenderTextureFormat.ARGBHalf,
                RenderTextureFormat.RGHalf,
                RenderTextureFormat.RHalf,
                RenderTextureFormat.R8,
                RenderTextureFormat.ARGBFloat,
                RenderTextureFormat.RGFloat,
                RenderTextureFormat.RFloat,
                RenderTextureFormat.Depth,
                RenderTextureFormat.Shadowmap
            };
            
            foreach (var format in formatsToTest)
            {
                if (SystemInfo.SupportsRenderTextureFormat(format))
                {
                    supportedFormats.Add(format);
                }
            }
            
            return supportedFormats.ToArray();
        }
        
        private static TextureFormat[] GetSupportedTextureFormats()
        {
            var supportedFormats = new List<TextureFormat>();
            var formatsToTest = new TextureFormat[]
            {
                TextureFormat.RGB24,
                TextureFormat.RGBA32,
                TextureFormat.RGB565,
                TextureFormat.RGBA4444,
                TextureFormat.ARGB4444,
                TextureFormat.Alpha8,
                TextureFormat.DXT1,
                TextureFormat.DXT5,
                TextureFormat.BC4,
                TextureFormat.BC5,
                TextureFormat.BC6H,
                TextureFormat.BC7,
                TextureFormat.ETC_RGB4,
                TextureFormat.ETC2_RGB,
                TextureFormat.ETC2_RGBA8,
                TextureFormat.ASTC_4x4,
                TextureFormat.ASTC_6x6,
                TextureFormat.ASTC_8x8,
                TextureFormat.PVRTC_RGB2,
                TextureFormat.PVRTC_RGB4,
                TextureFormat.PVRTC_RGBA2,
                TextureFormat.PVRTC_RGBA4
            };
            
            foreach (var format in formatsToTest)
            {
                if (SystemInfo.SupportsTextureFormat(format))
                {
                    supportedFormats.Add(format);
                }
            }
            
            return supportedFormats.ToArray();
        }
        
        private System.Collections.IEnumerator RunPerformanceBenchmark()
        {
            yield return new WaitForSeconds(1.0f); // Let the system stabilize
            
            var benchmark = new PerformanceBenchmark
            {
                benchmarkedAt = DateTime.Now
            };
            
            float startTime = Time.realtimeSinceStartup;
            float frameTimeSum = 0f;
            float minFPS = float.MaxValue;
            float maxFPS = 0f;
            int frameCount = 0;
            int droppedFrames = 0;
            float lastFrameTime = Time.realtimeSinceStartup;
            
            while (Time.realtimeSinceStartup - startTime < benchmarkDuration)
            {
                float currentTime = Time.realtimeSinceStartup;
                float frameTime = currentTime - lastFrameTime;
                float fps = 1.0f / frameTime;
                
                frameTimeSum += frameTime;
                frameCount++;
                
                if (fps < minFPS) minFPS = fps;
                if (fps > maxFPS) maxFPS = fps;
                
                // Count dropped frames (assuming 60 FPS target)
                if (frameTime > 1.0f / 30.0f) // More than 33ms = dropped frame
                {
                    droppedFrames++;
                }
                
                lastFrameTime = currentTime;
                yield return null;
            }
            
            // Calculate results
            benchmark.averageFrameTime = frameTimeSum / frameCount;
            benchmark.averageFPS = 1.0f / benchmark.averageFrameTime;
            benchmark.minFPS = minFPS;
            benchmark.maxFPS = maxFPS;
            benchmark.frameTimeVariance = CalculateFrameTimeVariance(frameTimeSum, frameCount);
            benchmark.memoryUsageMB = (float)GC.GetTotalMemory(false) / (1024 * 1024);
            benchmark.droppedFrames = droppedFrames;
            
            // Calculate thermal state (platform specific)
#if UNITY_IOS && !UNITY_EDITOR
            benchmark.thermalState = GetIOSThermalState();
#elif UNITY_ANDROID && !UNITY_EDITOR
            benchmark.thermalState = GetAndroidThermalState();
#else
            benchmark.thermalState = 0.0f;
#endif
            
            // Calculate overall benchmark score
            benchmark.benchmarkScore = CalculateBenchmarkScore(benchmark);
            
            lastBenchmark = benchmark;
            OnBenchmarkCompleted?.Invoke(benchmark);
            
            Debug.Log($"Benchmark completed - Score: {benchmark.benchmarkScore:F1}, Avg FPS: {benchmark.averageFPS:F1}");
        }
        
        private float CalculateFrameTimeVariance(float frameTimeSum, int frameCount)
        {
            // Simplified variance calculation
            float avgFrameTime = frameTimeSum / frameCount;
            return Mathf.Abs(avgFrameTime - (1.0f / 60.0f)); // Variance from 60 FPS target
        }
        
        private float CalculateBenchmarkScore(PerformanceBenchmark benchmark)
        {
            float score = 0f;
            
            // FPS score (0-40 points)
            if (benchmark.averageFPS >= 60f) score += 40f;
            else if (benchmark.averageFPS >= 45f) score += 30f;
            else if (benchmark.averageFPS >= 30f) score += 20f;
            else if (benchmark.averageFPS >= 20f) score += 10f;
            
            // Stability score (0-30 points)
            float stabilityRatio = (benchmark.maxFPS - benchmark.minFPS) / benchmark.averageFPS;
            if (stabilityRatio <= 0.1f) score += 30f;
            else if (stabilityRatio <= 0.2f) score += 25f;
            else if (stabilityRatio <= 0.3f) score += 20f;
            else if (stabilityRatio <= 0.5f) score += 15f;
            else score += 10f;
            
            // Dropped frames penalty (0-20 points)
            int totalFrames = Mathf.RoundToInt(benchmarkDuration * benchmark.averageFPS);
            float dropRatio = (float)benchmark.droppedFrames / totalFrames;
            if (dropRatio <= 0.01f) score += 20f;
            else if (dropRatio <= 0.05f) score += 15f;
            else if (dropRatio <= 0.1f) score += 10f;
            else if (dropRatio <= 0.2f) score += 5f;
            
            // Thermal penalty (0-10 points)
            if (benchmark.thermalState <= 0.2f) score += 10f;
            else if (benchmark.thermalState <= 0.5f) score += 5f;
            
            return score;
        }
        
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern float _getIOSThermalState();
        
        private float GetIOSThermalState()
        {
            return _getIOSThermalState();
        }
#endif
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private float GetAndroidThermalState()
        {
            // Android thermal state detection would require native implementation
            return 0.0f;
        }
#endif
        
        private static void LogDetailedCapabilities()
        {
            var caps = CurrentCapabilities;
            Debug.Log($"Graphics Device: {caps.graphicsDeviceType} - {SystemInfo.graphicsDeviceName}");
            Debug.Log($"Max Texture Size: {caps.maxTextureSize}");
            Debug.Log($"Shader Level: {caps.shaderLevel}");
            Debug.Log($"Compute Shaders: {caps.supportsComputeShaders}");
            Debug.Log($"Ray Tracing: {caps.supportsRayTracing}");
            Debug.Log($"Mesh Shaders: {caps.supportsMeshShaders}");
            Debug.Log($"Variable Rate Shading: {caps.supportsVariableRateShading}");
            Debug.Log($"Supported Texture Formats: {string.Join(", ", caps.supportedTextureFormats)}");
        }
        
        // Public API methods
        public static DeviceProfile GetDeviceProfile()
        {
            if (!isProfiled) DetectDeviceCapabilities();
            return CurrentProfile;
        }
        
        public static DeviceTier GetDeviceTier()
        {
            if (!isProfiled) DetectDeviceCapabilities();
            return CurrentTier;
        }
        
        public static DeviceCapabilities GetDeviceCapabilities()
        {
            if (!isProfiled) DetectDeviceCapabilities();
            return CurrentCapabilities;
        }
        
        public static PerformanceBenchmark GetLastBenchmark()
        {
            return lastBenchmark;
        }
        
        public static bool IsHighEndDevice()
        {
            return GetDeviceTier() == DeviceTier.UltraHigh || GetDeviceTier() == DeviceTier.High;
        }
        
        public static bool ShouldUseAdvancedFeatures()
        {
            var tier = GetDeviceTier();
            var caps = GetDeviceCapabilities();
            return tier >= DeviceTier.High && caps.supportsComputeShaders;
        }
        
        public static int GetRecommendedTextureQuality()
        {
            return GetDeviceTier() switch
            {
                DeviceTier.UltraHigh => 4,
                DeviceTier.High => 3,
                DeviceTier.Medium => 2,
                DeviceTier.Low => 1,
                _ => 1
            };
        }
        
        public static int GetRecommendedShadowQuality()
        {
            return GetDeviceTier() switch
            {
                DeviceTier.UltraHigh => 4,
                DeviceTier.High => 3,
                DeviceTier.Medium => 2,
                DeviceTier.Low => 0,
                _ => 0
            };
        }
    }
}