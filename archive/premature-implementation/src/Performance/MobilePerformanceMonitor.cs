using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using System;
using System.Collections;
using System.Collections.Generic;

namespace HiveAsteroids.Performance
{
    /// <summary>
    /// Comprehensive mobile performance monitoring and adaptive quality system
    /// Prevents thermal throttling and optimizes battery usage
    /// </summary>
    public class MobilePerformanceMonitor : MonoBehaviour
    {
        [Header("Performance Thresholds")]
        [SerializeField] private float targetFrameRate = 60f;
        [SerializeField] private float lowFrameRateThreshold = 45f;
        [SerializeField] private float criticalFrameRateThreshold = 30f;
        
        [Header("Memory Thresholds (MB)")]
        [SerializeField] private float memoryWarningThreshold = 500f;
        [SerializeField] private float memoryCriticalThreshold = 800f;
        
        [Header("Thermal Management")]
        [SerializeField] private bool enableThermalMonitoring = true;
        [SerializeField] private float thermalCheckInterval = 2f;
        
        [Header("Battery Optimization")]
        [SerializeField] private bool enableBatteryOptimization = true;
        [SerializeField] private float batteryCheckInterval = 5f;
        
        // Performance metrics
        private Queue<float> frameTimeHistory = new Queue<float>();
        private const int FRAME_HISTORY_SIZE = 120; // 2 seconds at 60fps
        
        private float averageFrameTime;
        private float averageFPS;
        private long currentMemoryUsage;
        private long peakMemoryUsage;
        
        // Quality management
        private int currentQualityLevel = 3; // Start at medium-high
        private const int MAX_QUALITY_LEVELS = 5;
        
        // Thermal state
        public enum ThermalState
        {
            Nominal,
            Fair,
            Serious,
            Critical
        }
        
        private ThermalState currentThermalState = ThermalState.Nominal;
        
        // Events
        public static event Action<float> OnFrameRateChanged;
        public static event Action<long> OnMemoryUsageChanged;
        public static event Action<ThermalState> OnThermalStateChanged;
        public static event Action<int> OnQualityLevelChanged;
        
        // Performance statistics
        public struct PerformanceStats
        {
            public float averageFPS;
            public float minFPS;
            public float maxFPS;
            public long memoryUsage;
            public long peakMemory;
            public ThermalState thermalState;
            public int qualityLevel;
            public float batteryLevel;
        }
        
        private void Start()
        {
            InitializePerformanceMonitoring();
            StartCoroutine(MonitorPerformance());
            
            if (enableThermalMonitoring)
                StartCoroutine(MonitorThermalState());
                
            if (enableBatteryOptimization)
                StartCoroutine(MonitorBatteryState());
        }
        
        private void InitializePerformanceMonitoring()
        {
            // Set initial quality based on device capabilities
            SetInitialQualityLevel();
            
            // Configure profiler for mobile
            Profiler.logFile = "";
            Profiler.enableBinaryLog = false;
            Profiler.enabled = Application.isEditor;
            
            // Set target frame rate
            Application.targetFrameRate = (int)targetFrameRate;
            QualitySettings.vSyncCount = 0;
            
            Debug.Log($"Performance monitoring initialized. Target FPS: {targetFrameRate}");
        }
        
        private void SetInitialQualityLevel()
        {
            // Determine initial quality based on device specs
            int deviceRAM = SystemInfo.systemMemorySize;
            int processorCount = SystemInfo.processorCount;
            
            if (deviceRAM >= 8192 && processorCount >= 8) // High-end device
            {
                currentQualityLevel = 4;
            }
            else if (deviceRAM >= 4096 && processorCount >= 6) // Mid-range device
            {
                currentQualityLevel = 3;
            }
            else if (deviceRAM >= 3072 && processorCount >= 4) // Lower mid-range
            {
                currentQualityLevel = 2;
            }
            else // Low-end device
            {
                currentQualityLevel = 1;
            }
            
            ApplyQualitySettings(currentQualityLevel);
        }
        
        private void Update()
        {
            UpdateFrameTimeHistory();
            UpdateMemoryUsage();
        }
        
        private void UpdateFrameTimeHistory()
        {
            float frameTime = Time.unscaledDeltaTime;
            frameTimeHistory.Enqueue(frameTime);
            
            if (frameTimeHistory.Count > FRAME_HISTORY_SIZE)
            {
                frameTimeHistory.Dequeue();
            }
            
            // Calculate averages
            if (frameTimeHistory.Count > 0)
            {
                float sum = 0;
                foreach (float time in frameTimeHistory)
                {
                    sum += time;
                }
                averageFrameTime = sum / frameTimeHistory.Count;
                averageFPS = 1f / averageFrameTime;
                
                OnFrameRateChanged?.Invoke(averageFPS);
            }
        }
        
        private void UpdateMemoryUsage()
        {
            currentMemoryUsage = Profiler.GetTotalAllocatedMemory(false) / (1024 * 1024); // Convert to MB
            
            if (currentMemoryUsage > peakMemoryUsage)
            {
                peakMemoryUsage = currentMemoryUsage;
            }
            
            OnMemoryUsageChanged?.Invoke(currentMemoryUsage);
        }
        
        private IEnumerator MonitorPerformance()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f); // Check every second
                
                AnalyzePerformance();
                
                if (ShouldAdjustQuality())
                {
                    AdjustQualityLevel();
                }
            }
        }
        
        private void AnalyzePerformance()
        {
            // Check for frame rate issues
            if (averageFPS < criticalFrameRateThreshold)
            {
                Debug.LogWarning($"Critical frame rate detected: {averageFPS:F1} FPS");
            }
            else if (averageFPS < lowFrameRateThreshold)
            {
                Debug.LogWarning($"Low frame rate detected: {averageFPS:F1} FPS");
            }
            
            // Check for memory issues
            if (currentMemoryUsage > memoryCriticalThreshold)
            {
                Debug.LogWarning($"Critical memory usage: {currentMemoryUsage} MB");
                ForceGarbageCollection();
            }
            else if (currentMemoryUsage > memoryWarningThreshold)
            {
                Debug.LogWarning($"High memory usage: {currentMemoryUsage} MB");
            }
        }
        
        private bool ShouldAdjustQuality()
        {
            // Adjust quality based on performance metrics
            bool shouldDecrease = averageFPS < lowFrameRateThreshold || 
                                currentMemoryUsage > memoryWarningThreshold ||
                                currentThermalState >= ThermalState.Serious;
                                
            bool shouldIncrease = averageFPS > targetFrameRate * 0.95f && 
                                currentMemoryUsage < memoryWarningThreshold * 0.8f &&
                                currentThermalState == ThermalState.Nominal;
                                
            return shouldDecrease || shouldIncrease;
        }
        
        private void AdjustQualityLevel()
        {
            int newQualityLevel = currentQualityLevel;
            
            if (averageFPS < criticalFrameRateThreshold || currentThermalState == ThermalState.Critical)
            {
                newQualityLevel = Mathf.Max(0, currentQualityLevel - 2);
            }
            else if (averageFPS < lowFrameRateThreshold || currentThermalState >= ThermalState.Serious)
            {
                newQualityLevel = Mathf.Max(0, currentQualityLevel - 1);
            }
            else if (averageFPS > targetFrameRate * 0.95f && currentThermalState == ThermalState.Nominal)
            {
                newQualityLevel = Mathf.Min(MAX_QUALITY_LEVELS - 1, currentQualityLevel + 1);
            }
            
            if (newQualityLevel != currentQualityLevel)
            {
                currentQualityLevel = newQualityLevel;
                ApplyQualitySettings(currentQualityLevel);
                OnQualityLevelChanged?.Invoke(currentQualityLevel);
                
                Debug.Log($"Quality level adjusted to: {currentQualityLevel}");
            }
        }
        
        private void ApplyQualitySettings(int qualityLevel)
        {
            switch (qualityLevel)
            {
                case 0: // Ultra Low
                    QualitySettings.renderPipeline = null;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = 10f;
                    QualitySettings.lodBias = 0.3f;
                    break;
                    
                case 1: // Low
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = 20f;
                    QualitySettings.lodBias = 0.5f;
                    break;
                    
                case 2: // Medium
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = 40f;
                    QualitySettings.lodBias = 0.7f;
                    break;
                    
                case 3: // High
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.lodBias = 1f;
                    break;
                    
                case 4: // Ultra
                    QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                    QualitySettings.shadowDistance = 80f;
                    QualitySettings.lodBias = 1.5f;
                    break;
            }
        }
        
        private IEnumerator MonitorThermalState()
        {
            while (true)
            {
                yield return new WaitForSeconds(thermalCheckInterval);
                
                #if UNITY_IOS && !UNITY_EDITOR
                // iOS thermal state monitoring
                var thermalState = UnityEngine.iOS.Device.thermalState;
                currentThermalState = (ThermalState)((int)thermalState);
                #elif UNITY_ANDROID && !UNITY_EDITOR
                // Android thermal monitoring (simplified)
                if (averageFPS < criticalFrameRateThreshold)
                {
                    currentThermalState = ThermalState.Critical;
                }
                else if (averageFPS < lowFrameRateThreshold)
                {
                    currentThermalState = ThermalState.Serious;
                }
                else
                {
                    currentThermalState = ThermalState.Nominal;
                }
                #endif
                
                OnThermalStateChanged?.Invoke(currentThermalState);
            }
        }
        
        private IEnumerator MonitorBatteryState()
        {
            while (true)
            {
                yield return new WaitForSeconds(batteryCheckInterval);
                
                float batteryLevel = SystemInfo.batteryLevel;
                
                // Adjust performance based on battery level
                if (batteryLevel < 0.2f && batteryLevel > 0f) // Below 20%
                {
                    // Reduce target frame rate to conserve battery
                    Application.targetFrameRate = 30;
                    
                    // Force lower quality
                    if (currentQualityLevel > 1)
                    {
                        currentQualityLevel = 1;
                        ApplyQualitySettings(currentQualityLevel);
                    }
                }
                else if (batteryLevel > 0.5f) // Above 50%
                {
                    // Restore normal frame rate
                    Application.targetFrameRate = (int)targetFrameRate;
                }
            }
        }
        
        private void ForceGarbageCollection()
        {
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
            Debug.Log("Forced garbage collection due to high memory usage");
        }
        
        public PerformanceStats GetCurrentStats()
        {
            return new PerformanceStats
            {
                averageFPS = averageFPS,
                minFPS = GetMinFPS(),
                maxFPS = GetMaxFPS(),
                memoryUsage = currentMemoryUsage,
                peakMemory = peakMemoryUsage,
                thermalState = currentThermalState,
                qualityLevel = currentQualityLevel,
                batteryLevel = SystemInfo.batteryLevel
            };
        }
        
        private float GetMinFPS()
        {
            if (frameTimeHistory.Count == 0) return 0f;
            
            float maxFrameTime = 0f;
            foreach (float time in frameTimeHistory)
            {
                if (time > maxFrameTime) maxFrameTime = time;
            }
            return 1f / maxFrameTime;
        }
        
        private float GetMaxFPS()
        {
            if (frameTimeHistory.Count == 0) return 0f;
            
            float minFrameTime = float.MaxValue;
            foreach (float time in frameTimeHistory)
            {
                if (time < minFrameTime) minFrameTime = time;
            }
            return 1f / minFrameTime;
        }
        
        [ContextMenu("Log Performance Stats")]
        public void LogPerformanceStats()
        {
            var stats = GetCurrentStats();
            Debug.Log($"Performance Stats:\n" +
                     $"FPS: {stats.averageFPS:F1} (min: {stats.minFPS:F1}, max: {stats.maxFPS:F1})\n" +
                     $"Memory: {stats.memoryUsage} MB (peak: {stats.peakMemory} MB)\n" +
                     $"Thermal: {stats.thermalState}\n" +
                     $"Quality: {stats.qualityLevel}\n" +
                     $"Battery: {stats.batteryLevel:P0}");
        }
    }
}