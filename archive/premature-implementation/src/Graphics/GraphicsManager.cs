using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using System.Collections;

namespace HiveAsteroidsRoyale.Graphics
{
    /// <summary>
    /// Core graphics management system for Hive Asteroids Royale 3D
    /// Handles dynamic quality adjustment, performance monitoring, and platform-specific optimizations
    /// </summary>
    public class GraphicsManager : MonoBehaviour
    {
        [Header("URP Asset References")]
        [SerializeField] private UniversalRenderPipelineAsset[] qualityLevelAssets;
        [SerializeField] private UniversalRendererData universalRenderer;

        [Header("Performance Monitoring")]
        [SerializeField] private bool enablePerformanceMonitoring = true;
        [SerializeField] private float performanceCheckInterval = 1.0f;
        [SerializeField] private int frameHistorySize = 60;

        [Header("Adaptive Quality Settings")]
        [SerializeField] private float targetFrameRate = 60f;
        [SerializeField] private float minFrameRate = 30f;
        [SerializeField] private float qualityAdjustmentThreshold = 5f;
        [SerializeField] private float thermalThrottleThreshold = 0.8f;

        // Performance tracking
        private Queue<float> frameTimeHistory = new Queue<float>();
        private float lastFrameTime;
        private float averageFrameTime;
        private int currentQualityLevel = 2; // Start at Medium quality
        private bool isAdjustingQuality = false;

        // Platform detection
        private bool isIOSDevice;
        private bool isAndroidDevice;
        private bool supportsVulkan;
        private bool supportsMetal;

        // Thermal monitoring
        private float thermalState = 0f;
        private bool thermalThrottlingActive = false;

        // Quality level names for debugging
        private readonly string[] qualityLevelNames = { "Ultra", "High", "Medium", "Low", "VeryLow" };

        public delegate void QualityChangedEventHandler(int newQualityLevel, string levelName);
        public static event QualityChangedEventHandler OnQualityChanged;

        public delegate void PerformanceMetricsUpdatedEventHandler(float fps, float frameTime, float memoryUsage);
        public static event PerformanceMetricsUpdatedEventHandler OnPerformanceMetricsUpdated;

        private void Start()
        {
            InitializePlatformDetection();
            InitializeGraphicsSettings();
            StartPerformanceMonitoring();
            ApplyInitialQualitySettings();
        }

        private void InitializePlatformDetection()
        {
            isIOSDevice = Application.platform == RuntimePlatform.IPhonePlayer;
            isAndroidDevice = Application.platform == RuntimePlatform.Android;

            // Check for advanced graphics API support
            supportsMetal = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Metal;
            supportsVulkan = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Vulkan;

            Debug.Log($"Platform: {Application.platform}, Graphics API: {SystemInfo.graphicsDeviceType}");
            Debug.Log($"GPU: {SystemInfo.graphicsDeviceName}, Memory: {SystemInfo.graphicsMemorySize}MB");
        }

        private void InitializeGraphicsSettings()
        {
            // Set platform-specific optimizations
            if (isIOSDevice)
            {
                // iOS Metal optimizations
                QualitySettings.vSyncCount = 0; // Let Metal handle VSync
                Application.targetFrameRate = 60;
            }
            else if (isAndroidDevice)
            {
                // Android optimizations
                Application.targetFrameRate = 60;
                QualitySettings.vSyncCount = 1;
            }

            // Configure URP settings
            if (GraphicsSettings.renderPipelineAsset is UniversalRenderPipelineAsset urpAsset)
            {
                // Enable SRP Batcher for performance
                GraphicsSettings.useScriptableRenderPipelineBatching = true;
            }
        }

        private void ApplyInitialQualitySettings()
        {
            // Determine initial quality level based on device capabilities
            int initialQuality = DetermineInitialQualityLevel();
            SetQualityLevel(initialQuality);
        }

        private int DetermineInitialQualityLevel()
        {
            // Base quality determination on GPU memory and performance class
            int gpuMemoryMB = SystemInfo.graphicsMemorySize;
            string gpuName = SystemInfo.graphicsDeviceName.ToLower();

            // High-end device detection
            if (gpuMemoryMB >= 8192 || gpuName.Contains("a15") || gpuName.Contains("a16") ||
                gpuName.Contains("adreno 730") || gpuName.Contains("mali-g710"))
            {
                return 0; // Ultra
            }

            // Mid-high range devices
            if (gpuMemoryMB >= 4096 || gpuName.Contains("a14") || gpuName.Contains("a13") ||
                gpuName.Contains("adreno 640") || gpuName.Contains("mali-g76"))
            {
                return 1; // High
            }

            // Mid-range devices
            if (gpuMemoryMB >= 2048 || gpuName.Contains("a12") || gpuName.Contains("adreno 530"))
            {
                return 2; // Medium
            }

            // Entry-level devices
            if (gpuMemoryMB >= 1024)
            {
                return 3; // Low
            }

            // Very low-end devices
            return 4; // VeryLow
        }

        private void StartPerformanceMonitoring()
        {
            if (enablePerformanceMonitoring)
            {
                StartCoroutine(PerformanceMonitoringCoroutine());
                StartCoroutine(ThermalMonitoringCoroutine());
            }
        }

        private IEnumerator PerformanceMonitoringCoroutine()
        {
            while (enablePerformanceMonitoring)
            {
                yield return new WaitForSeconds(performanceCheckInterval);

                UpdatePerformanceMetrics();
                CheckForQualityAdjustment();
            }
        }

        private IEnumerator ThermalMonitoringCoroutine()
        {
            while (enablePerformanceMonitoring)
            {
                yield return new WaitForSeconds(2.0f); // Check thermal state less frequently

                UpdateThermalState();
            }
        }

        private void UpdatePerformanceMetrics()
        {
            float currentFrameTime = Time.unscaledDeltaTime;

            // Add to frame time history
            frameTimeHistory.Enqueue(currentFrameTime);
            if (frameTimeHistory.Count > frameHistorySize)
            {
                frameTimeHistory.Dequeue();
            }

            // Calculate average frame time
            float sum = 0f;
            foreach (float frameTime in frameTimeHistory)
            {
                sum += frameTime;
            }
            averageFrameTime = sum / frameTimeHistory.Count;

            float fps = 1f / averageFrameTime;
            float memoryUsage = (float)System.GC.GetTotalMemory(false) / (1024f * 1024f); // MB

            OnPerformanceMetricsUpdated?.Invoke(fps, averageFrameTime * 1000f, memoryUsage);
        }

        private void UpdateThermalState()
        {
            #if UNITY_IOS && !UNITY_EDITOR
            // iOS thermal state detection
            var thermalState = UnityEngine.iOS.Device.thermalState;
            this.thermalState = (float)thermalState / 3f; // Normalize to 0-1
            #elif UNITY_ANDROID && !UNITY_EDITOR
            // Android thermal throttling detection (simplified)
            float currentFPS = 1f / averageFrameTime;
            if (currentFPS < targetFrameRate * 0.7f)
            {
                thermalState = Mathf.Min(1f, thermalState + 0.1f);
            }
            else
            {
                thermalState = Mathf.Max(0f, thermalState - 0.05f);
            }
            #endif

            thermalThrottlingActive = thermalState > thermalThrottleThreshold;
        }

        private void CheckForQualityAdjustment()
        {
            if (isAdjustingQuality) return;

            float currentFPS = 1f / averageFrameTime;

            // Check if we need to reduce quality
            if (currentFPS < minFrameRate - qualityAdjustmentThreshold || thermalThrottlingActive)
            {
                if (currentQualityLevel < qualityLevelAssets.Length - 1)
                {
                    StartCoroutine(AdjustQualityLevel(currentQualityLevel + 1, "Performance below threshold"));
                }
            }
            // Check if we can increase quality
            else if (currentFPS > targetFrameRate + qualityAdjustmentThreshold && !thermalThrottlingActive)
            {
                if (currentQualityLevel > 0)
                {
                    StartCoroutine(AdjustQualityLevel(currentQualityLevel - 1, "Performance above threshold"));
                }
            }
        }

        private IEnumerator AdjustQualityLevel(int newQualityLevel, string reason)
        {
            isAdjustingQuality = true;

            // Wait a frame to ensure stable performance reading
            yield return new WaitForSeconds(0.5f);

            SetQualityLevel(newQualityLevel);
            Debug.Log($"Quality adjusted to {qualityLevelNames[newQualityLevel]} - Reason: {reason}");

            // Wait before allowing another adjustment
            yield return new WaitForSeconds(3f);
            isAdjustingQuality = false;
        }

        public void SetQualityLevel(int qualityLevel)
        {
            qualityLevel = Mathf.Clamp(qualityLevel, 0, qualityLevelAssets.Length - 1);

            if (qualityLevel != currentQualityLevel)
            {
                currentQualityLevel = qualityLevel;

                // Apply URP asset for the quality level
                if (qualityLevelAssets[qualityLevel] != null)
                {
                    GraphicsSettings.renderPipelineAsset = qualityLevelAssets[qualityLevel];
                    QualitySettings.renderPipeline = qualityLevelAssets[qualityLevel];
                }

                ApplyQualitySpecificSettings(qualityLevel);
                OnQualityChanged?.Invoke(qualityLevel, qualityLevelNames[qualityLevel]);
            }
        }

        private void ApplyQualitySpecificSettings(int qualityLevel)
        {
            switch (qualityLevel)
            {
                case 0: // Ultra
                    Application.targetFrameRate = 60;
                    QualitySettings.particleRaycastBudget = 4096;
                    break;

                case 1: // High
                    Application.targetFrameRate = 60;
                    QualitySettings.particleRaycastBudget = 2048;
                    break;

                case 2: // Medium
                    Application.targetFrameRate = 60;
                    QualitySettings.particleRaycastBudget = 1024;
                    break;

                case 3: // Low
                    Application.targetFrameRate = 45;
                    QualitySettings.particleRaycastBudget = 512;
                    break;

                case 4: // VeryLow
                    Application.targetFrameRate = 30;
                    QualitySettings.particleRaycastBudget = 256;
                    break;
            }
        }

        // Public API
        public int GetCurrentQualityLevel() => currentQualityLevel;
        public string GetCurrentQualityLevelName() => qualityLevelNames[currentQualityLevel];
        public float GetAverageFrameRate() => 1f / averageFrameTime;
        public float GetThermalState() => thermalState;
        public bool IsThermalThrottling() => thermalThrottlingActive;

        public void ForceQualityLevel(int qualityLevel)
        {
            enablePerformanceMonitoring = false;
            SetQualityLevel(qualityLevel);
        }

        public void EnableAdaptiveQuality()
        {
            enablePerformanceMonitoring = true;
            StartPerformanceMonitoring();
        }

        // GPU Profiling Helpers
        public void StartGPUProfiling()
        {
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            Profiler.BeginSample("GPU Frame");
            #endif
        }

        public void EndGPUProfiling()
        {
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            Profiler.EndSample();
            #endif
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
        }

        #if UNITY_EDITOR
        [Header("Debug")]
        [SerializeField] private bool showDebugInfo = true;

        private void OnGUI()
        {
            if (!showDebugInfo) return;

            float fps = GetAverageFrameRate();
            string info = $"FPS: {fps:F1}\n" +
                         $"Quality: {GetCurrentQualityLevelName()}\n" +
                         $"Thermal: {thermalState:F2}\n" +
                         $"GPU: {SystemInfo.graphicsDeviceName}\n" +
                         $"Memory: {SystemInfo.graphicsMemorySize}MB";

            GUI.Box(new Rect(10, 10, 200, 100), info);
        }
        #endif
    }
}