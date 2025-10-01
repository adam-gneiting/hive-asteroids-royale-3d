using System;
using System.Collections.Generic;
using UnityEngine;
using HiveAsteroidsRoyale.Performance.Adaptive;
using HiveAsteroidsRoyale.Performance.Resource;
using HiveAsteroidsRoyale.Performance.Rendering;
using HiveAsteroidsRoyale.Performance.Network;
using HiveAsteroidsRoyale.Performance.Device;

namespace HiveAsteroidsRoyale.Performance
{
    /// <summary>
    /// Main performance optimization manager that coordinates all performance subsystems
    /// for Hive Asteroids Royale 3D mobile platform optimization.
    /// </summary>
    [System.Serializable]
    public class PerformanceMetrics
    {
        public float currentFPS;
        public float averageFPS;
        public float cpuUsage;
        public float gpuUsage;
        public float memoryUsage;
        public float networkLatency;
        public float batteryLevel;
        public float deviceTemperature;
        public int drawCalls;
        public int culledObjects;
        public float compressionRatio;
        public string deviceTier;
        public string thermalState;
        public string connectionQuality;
    }

    public enum OptimizationMode
    {
        Balanced,
        Performance,
        Quality,
        BatterySaver,
        Adaptive
    }

    public class PerformanceManager : MonoBehaviour
    {
        [Header(\"Configuration\")]
        [SerializeField] private OptimizationMode optimizationMode = OptimizationMode.Adaptive;
        [SerializeField] private bool enablePerformanceHooks = true;
        [SerializeField] private bool enablePredictiveOptimization = true;
        [SerializeField] private float metricsUpdateInterval = 1.0f;

        [Header(\"Performance Targets\")]
        [SerializeField] private int targetFPS = 60;
        [SerializeField] private float maxMemoryUsage = 0.8f; // 80% of available memory
        [SerializeField] private float maxCPUUsage = 0.7f; // 70% CPU usage
        [SerializeField] private float maxGPUUsage = 0.8f; // 80% GPU usage

        [Header(\"Current Metrics\")]
        [SerializeField] private PerformanceMetrics currentMetrics = new PerformanceMetrics();

        // Core subsystems
        private AdaptiveQualityManager adaptiveQualityManager;
        private AdvancedResourceManager resourceManager;
        private RenderingOptimizer renderingOptimizer;
        private NetworkOptimizer networkOptimizer;
        private DevicePerformanceTuner deviceTuner;

        // Performance hooks integration
        private List<IPerformanceHook> globalHooks = new List<IPerformanceHook>();
        private PerformanceHooksCoordinator hooksCoordinator;

        // Events
        public event Action<PerformanceMetrics> OnPerformanceMetricsUpdated;
        public event Action<OptimizationMode> OnOptimizationModeChanged;
        public event Action<string> OnPerformanceWarning;
        public event Action<string> OnPerformanceAlert;

        public PerformanceMetrics CurrentMetrics => currentMetrics;
        public OptimizationMode CurrentMode => optimizationMode;
        public bool IsInitialized { get; private set; } = false;

        #region Initialization

        private void Awake()
        {
            // Ensure singleton pattern
            if (FindObjectsOfType<PerformanceManager>().Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            InitializePerformanceManager();
        }

        private void Start()
        {
            StartCoroutine(InitializationSequence());
        }

        private void InitializePerformanceManager()
        {
            // Initialize hooks coordinator
            hooksCoordinator = new PerformanceHooksCoordinator();

            // Find or create subsystem components
            InitializeSubsystems();

            // Setup performance hooks if enabled
            if (enablePerformanceHooks)
            {
                SetupPerformanceHooks();
            }
        }

        private void InitializeSubsystems()
        {
            // Adaptive Quality Manager
            adaptiveQualityManager = GetComponent<AdaptiveQualityManager>();
            if (adaptiveQualityManager == null)
            {
                adaptiveQualityManager = gameObject.AddComponent<AdaptiveQualityManager>();
            }

            // Advanced Resource Manager
            resourceManager = GetComponent<AdvancedResourceManager>();
            if (resourceManager == null)
            {
                resourceManager = gameObject.AddComponent<AdvancedResourceManager>();
            }

            // Rendering Optimizer
            renderingOptimizer = GetComponent<RenderingOptimizer>();
            if (renderingOptimizer == null)
            {
                renderingOptimizer = gameObject.AddComponent<RenderingOptimizer>();
            }

            // Network Optimizer
            networkOptimizer = GetComponent<NetworkOptimizer>();
            if (networkOptimizer == null)
            {
                networkOptimizer = gameObject.AddComponent<NetworkOptimizer>();
            }

            // Device Performance Tuner
            deviceTuner = GetComponent<DevicePerformanceTuner>();
            if (deviceTuner == null)
            {
                deviceTuner = gameObject.AddComponent<DevicePerformanceTuner>();
            }
        }

        private System.Collections.IEnumerator InitializationSequence()
        {
            Debug.Log(\"[PerformanceManager] Starting initialization sequence...\");

            // Wait for device detection to complete
            while (deviceTuner.CurrentCapabilities == null)
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Wait for device tier classification
            while (deviceTuner.CurrentTier == null)
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Apply initial optimization mode based on device tier
            ApplyInitialOptimizations();

            // Start performance monitoring
            InvokeRepeating(nameof(UpdatePerformanceMetrics), 0f, metricsUpdateInterval);
            InvokeRepeating(nameof(MonitorPerformanceThresholds), 1f, 1f);

            // Subscribe to subsystem events
            SubscribeToSubsystemEvents();

            IsInitialized = true;
            Debug.Log(\"[PerformanceManager] Initialization complete\");
        }

        #endregion

        #region Performance Hooks Integration

        private void SetupPerformanceHooks()
        {
            // Register main performance manager as a hook
            var mainHook = new MainPerformanceHook(this);
            RegisterGlobalHook(mainHook);

            // Register subsystem hooks
            adaptiveQualityManager.RegisterHook(mainHook);

            // Setup resource manager hooks
            resourceManager.OnMemoryPressureChanged += OnMemoryPressureChanged;

            // Setup network optimizer hooks
            networkOptimizer.OnBandwidthChanged += OnBandwidthChanged;
            networkOptimizer.OnLatencyChanged += OnLatencyChanged;
            networkOptimizer.OnConnectionQualityChanged += OnConnectionQualityChanged;

            // Setup device tuner hooks
            deviceTuner.OnDeviceTierChanged += OnDeviceTierChanged;
            deviceTuner.OnThermalStateChanged += OnThermalStateChanged;
            deviceTuner.OnBatteryLevelChanged += OnBatteryLevelChanged;
        }

        public void RegisterGlobalHook(IPerformanceHook hook)
        {
            if (!globalHooks.Contains(hook))
            {
                globalHooks.Add(hook);
            }
        }

        public void UnregisterGlobalHook(IPerformanceHook hook)
        {
            globalHooks.Remove(hook);
        }

        #endregion

        #region Performance Monitoring

        private void Update()
        {
            if (!IsInitialized) return;

            // Handle optimization mode changes
            if (enablePredictiveOptimization)
            {
                UpdatePredictiveOptimizations();
            }
        }

        private void UpdatePerformanceMetrics()
        {
            if (!IsInitialized) return;

            // Collect metrics from all subsystems
            currentMetrics.currentFPS = 1.0f / Time.unscaledDeltaTime;
            currentMetrics.averageFPS = CalculateAverageFPS();
            currentMetrics.cpuUsage = GetCPUUsage();
            currentMetrics.gpuUsage = GetGPUUsage();
            currentMetrics.memoryUsage = GetMemoryUsage();
            currentMetrics.batteryLevel = SystemInfo.batteryLevel;
            currentMetrics.deviceTemperature = GetDeviceTemperature();

            // Rendering metrics
            if (renderingOptimizer != null)
            {
                currentMetrics.drawCalls = renderingOptimizer.CurrentDrawCalls;
                currentMetrics.culledObjects = renderingOptimizer.CulledObjects;
            }

            // Network metrics
            if (networkOptimizer != null)
            {
                currentMetrics.networkLatency = networkOptimizer.CurrentConnectionQuality.averageLatency;
                currentMetrics.connectionQuality = networkOptimizer.CurrentConnectionQuality.quality.ToString();
            }

            // Device metrics
            if (deviceTuner != null)
            {
                currentMetrics.deviceTier = deviceTuner.CurrentTier?.name ?? \"Unknown\";
            }

            // Adaptive quality metrics
            if (adaptiveQualityManager != null)
            {
                currentMetrics.thermalState = adaptiveQualityManager.CurrentThermalState.ToString();
            }

            // Notify listeners
            OnPerformanceMetricsUpdated?.Invoke(currentMetrics);
        }

        private void MonitorPerformanceThresholds()
        {
            if (!IsInitialized) return;

            // Check performance thresholds and issue warnings/alerts
            CheckFPSThresholds();
            CheckMemoryThresholds();
            CheckCPUThresholds();
            CheckGPUThresholds();
            CheckThermalThresholds();
            CheckBatteryThresholds();
        }

        #endregion

        #region Optimization Mode Management

        public void SetOptimizationMode(OptimizationMode mode)
        {
            if (optimizationMode == mode) return;

            var oldMode = optimizationMode;
            optimizationMode = mode;

            ApplyOptimizationMode(mode);
            OnOptimizationModeChanged?.Invoke(mode);

            Debug.Log($\"[PerformanceManager] Optimization mode changed from {oldMode} to {mode}\");
        }

        private void ApplyOptimizationMode(OptimizationMode mode)
        {
            switch (mode)
            {
                case OptimizationMode.Performance:
                    ApplyPerformanceMode();
                    break;

                case OptimizationMode.Quality:
                    ApplyQualityMode();
                    break;

                case OptimizationMode.BatterySaver:
                    ApplyBatterySaverMode();
                    break;

                case OptimizationMode.Balanced:
                    ApplyBalancedMode();
                    break;

                case OptimizationMode.Adaptive:
                    ApplyAdaptiveMode();
                    break;
            }
        }

        private void ApplyPerformanceMode()
        {
            // Prioritize frame rate over visual quality
            if (adaptiveQualityManager != null)
            {
                // Force lower quality for higher performance
                var qualityHook = new QualityOverrideHook(0.6f);
                adaptiveQualityManager.RegisterHook(qualityHook);
            }

            if (renderingOptimizer != null)
            {
                renderingOptimizer.SetGlobalQuality(0.6f);
            }

            Debug.Log(\"[PerformanceManager] Applied Performance mode\");
        }

        private void ApplyQualityMode()
        {
            // Prioritize visual quality over frame rate
            if (adaptiveQualityManager != null)
            {
                var qualityHook = new QualityOverrideHook(1.0f);
                adaptiveQualityManager.RegisterHook(qualityHook);
            }

            if (renderingOptimizer != null)
            {
                renderingOptimizer.SetGlobalQuality(1.0f);
            }

            Debug.Log(\"[PerformanceManager] Applied Quality mode\");
        }

        private void ApplyBatterySaverMode()
        {
            // Minimize power consumption
            if (adaptiveQualityManager != null)
            {
                var qualityHook = new QualityOverrideHook(0.3f);
                adaptiveQualityManager.RegisterHook(qualityHook);
            }

            if (renderingOptimizer != null)
            {
                renderingOptimizer.SetGlobalQuality(0.3f);
            }

            if (networkOptimizer != null)
            {
                // Reduce network activity in battery saver mode
                // This would be implemented in the network optimizer
            }

            Debug.Log(\"[PerformanceManager] Applied Battery Saver mode\");
        }

        private void ApplyBalancedMode()
        {
            // Balance between performance and quality
            if (adaptiveQualityManager != null)
            {
                var qualityHook = new QualityOverrideHook(0.75f);
                adaptiveQualityManager.RegisterHook(qualityHook);
            }

            if (renderingOptimizer != null)
            {
                renderingOptimizer.SetGlobalQuality(0.75f);
            }

            Debug.Log(\"[PerformanceManager] Applied Balanced mode\");
        }

        private void ApplyAdaptiveMode()
        {
            // Let the adaptive quality manager handle optimization automatically
            // Remove any quality overrides
            Debug.Log(\"[PerformanceManager] Applied Adaptive mode\");
        }

        private void ApplyInitialOptimizations()
        {
            if (deviceTuner?.CurrentTier == null) return;

            // Set initial optimization mode based on device tier
            switch (deviceTuner.CurrentTier.tier)
            {
                case DeviceTier.HighEnd:
                case DeviceTier.UpperMidRange:
                    SetOptimizationMode(OptimizationMode.Adaptive);
                    break;

                case DeviceTier.MidRange:
                    SetOptimizationMode(OptimizationMode.Balanced);
                    break;

                case DeviceTier.LowerMidRange:
                case DeviceTier.LowEnd:
                    SetOptimizationMode(OptimizationMode.Performance);
                    break;
            }
        }

        #endregion

        #region Predictive Optimization

        private void UpdatePredictiveOptimizations()
        {
            // This would implement cross-system predictive optimization
            // based on patterns from all subsystems

            if (ShouldTriggerPreventiveOptimization())
            {
                TriggerPreventiveOptimization();
            }
        }

        private bool ShouldTriggerPreventiveOptimization()
        {
            // Check if we're approaching performance thresholds
            return currentMetrics.currentFPS < targetFPS * 0.9f ||
                   currentMetrics.memoryUsage > maxMemoryUsage * 0.9f ||
                   currentMetrics.cpuUsage > maxCPUUsage * 0.9f;
        }

        private void TriggerPreventiveOptimization()
        {
            Debug.Log(\"[PerformanceManager] Triggering preventive optimization\");

            // Temporarily reduce quality to maintain performance
            if (adaptiveQualityManager != null)
            {
                var currentQuality = adaptiveQualityManager.CurrentQualityLevel;
                var reducedQuality = Mathf.Max(currentQuality * 0.9f, 0.3f);

                var preventiveHook = new TemporaryQualityHook(reducedQuality, 10f); // 10 seconds
                adaptiveQualityManager.RegisterHook(preventiveHook);
            }
        }

        #endregion

        #region Event Handlers

        private void SubscribeToSubsystemEvents()
        {
            // Subscribe to various subsystem events for coordinated optimization
        }

        private void OnMemoryPressureChanged(MemoryPressure pressure)
        {
            switch (pressure)
            {
                case MemoryPressure.Warning:
                    OnPerformanceWarning?.Invoke($\"Memory pressure warning: {pressure}\");
                    break;
                case MemoryPressure.Critical:
                    OnPerformanceAlert?.Invoke($\"Critical memory pressure: {pressure}\");
                    TriggerEmergencyOptimization();
                    break;
            }
        }

        private void OnBandwidthChanged(float newBandwidth, float oldBandwidth)
        {
            float changeRatio = newBandwidth / oldBandwidth;
            if (changeRatio < 0.5f)
            {
                OnPerformanceWarning?.Invoke($\"Significant bandwidth reduction: {oldBandwidth:F1} -> {newBandwidth:F1} KB/s\");
            }
        }

        private void OnLatencyChanged(float newLatency, float oldLatency)
        {
            if (newLatency > oldLatency * 2f)
            {
                OnPerformanceWarning?.Invoke($\"Latency spike detected: {oldLatency:F1} -> {newLatency:F1} ms\");
            }
        }

        private void OnConnectionQualityChanged(ConnectionQualityLevel quality)
        {
            if (quality <= ConnectionQualityLevel.Poor)
            {
                OnPerformanceWarning?.Invoke($\"Poor connection quality: {quality}\");
            }
        }

        private void OnDeviceTierChanged(DeviceTier oldTier, DeviceTier newTier)
        {
            Debug.Log($\"[PerformanceManager] Device tier changed: {oldTier} -> {newTier}\");
            ApplyInitialOptimizations();
        }

        private void OnThermalStateChanged(ThermalState state)
        {
            switch (state)
            {
                case ThermalState.Heavy:
                    OnPerformanceWarning?.Invoke($\"Heavy thermal throttling detected\");
                    SetOptimizationMode(OptimizationMode.Performance);
                    break;
                case ThermalState.Critical:
                    OnPerformanceAlert?.Invoke($\"Critical thermal state\");
                    TriggerEmergencyOptimization();
                    break;
            }
        }

        private void OnBatteryLevelChanged(float level)
        {
            if (level < 0.2f) // Below 20%
            {
                OnPerformanceWarning?.Invoke($\"Low battery: {level * 100f:F0}%\");
                SetOptimizationMode(OptimizationMode.BatterySaver);
            }
        }

        #endregion

        #region Emergency Optimization

        private void TriggerEmergencyOptimization()
        {
            Debug.LogWarning(\"[PerformanceManager] Triggering emergency optimization\");

            // Aggressive optimization to maintain stability
            if (adaptiveQualityManager != null)
            {
                var emergencyHook = new QualityOverrideHook(0.2f);
                adaptiveQualityManager.RegisterHook(emergencyHook);
            }

            if (renderingOptimizer != null)
            {
                renderingOptimizer.SetGlobalQuality(0.2f);
            }

            // Trigger emergency cleanup in resource manager
            if (resourceManager != null)
            {
                // This would trigger emergency cleanup
            }
        }

        #endregion

        #region Threshold Monitoring

        private void CheckFPSThresholds()
        {
            if (currentMetrics.currentFPS < targetFPS * 0.7f)
            {
                OnPerformanceAlert?.Invoke($\"Critical FPS: {currentMetrics.currentFPS:F1} (target: {targetFPS})\");
            }
            else if (currentMetrics.currentFPS < targetFPS * 0.85f)
            {
                OnPerformanceWarning?.Invoke($\"Low FPS: {currentMetrics.currentFPS:F1} (target: {targetFPS})\");
            }
        }

        private void CheckMemoryThresholds()
        {
            if (currentMetrics.memoryUsage > maxMemoryUsage)
            {
                OnPerformanceAlert?.Invoke($\"High memory usage: {currentMetrics.memoryUsage * 100f:F1}%\");
            }
            else if (currentMetrics.memoryUsage > maxMemoryUsage * 0.9f)
            {
                OnPerformanceWarning?.Invoke($\"Memory warning: {currentMetrics.memoryUsage * 100f:F1}%\");
            }
        }

        private void CheckCPUThresholds()
        {
            if (currentMetrics.cpuUsage > maxCPUUsage)
            {
                OnPerformanceAlert?.Invoke($\"High CPU usage: {currentMetrics.cpuUsage * 100f:F1}%\");
            }
        }

        private void CheckGPUThresholds()
        {
            if (currentMetrics.gpuUsage > maxGPUUsage)
            {
                OnPerformanceAlert?.Invoke($\"High GPU usage: {currentMetrics.gpuUsage * 100f:F1}%\");
            }
        }

        private void CheckThermalThresholds()
        {
            if (currentMetrics.deviceTemperature > 85f)
            {
                OnPerformanceAlert?.Invoke($\"High device temperature: {currentMetrics.deviceTemperature:F1}°C\");
            }
        }

        private void CheckBatteryThresholds()
        {
            if (currentMetrics.batteryLevel < 0.15f)
            {
                OnPerformanceWarning?.Invoke($\"Critical battery: {currentMetrics.batteryLevel * 100f:F0}%\");
            }
        }

        #endregion

        #region Utility Methods

        private float CalculateAverageFPS()
        {
            // This would calculate average FPS over a window
            return currentMetrics.currentFPS; // Simplified
        }

        private float GetCPUUsage()
        {
            // Platform-specific CPU usage detection would be implemented here
            return UnityEngine.Random.Range(0.3f, 0.8f); // Placeholder
        }

        private float GetGPUUsage()
        {
            // Platform-specific GPU usage detection would be implemented here
            return UnityEngine.Random.Range(0.4f, 0.9f); // Placeholder
        }

        private float GetMemoryUsage()
        {
            long totalMemory = deviceTuner?.CurrentCapabilities?.totalMemory ?? 4096;
            long currentMemory = GC.GetTotalMemory(false) / (1024 * 1024); // MB
            return (float)currentMemory / totalMemory;
        }

        private float GetDeviceTemperature()
        {
            // Platform-specific temperature detection would be implemented here
            return 45f; // Placeholder
        }

        #endregion

        #region Public API

        /// <summary>
        /// Get current performance report
        /// </summary>
        public string GetPerformanceReport()
        {
            if (!IsInitialized)
                return \"Performance Manager not initialized\";

            return $@\"Performance Report:
FPS: {currentMetrics.currentFPS:F1} (avg: {currentMetrics.averageFPS:F1})
CPU: {currentMetrics.cpuUsage * 100f:F1}%
GPU: {currentMetrics.gpuUsage * 100f:F1}%
Memory: {currentMetrics.memoryUsage * 100f:F1}%
Draw Calls: {currentMetrics.drawCalls}
Network Latency: {currentMetrics.networkLatency:F1}ms
Device Tier: {currentMetrics.deviceTier}
Thermal State: {currentMetrics.thermalState}
Battery: {currentMetrics.batteryLevel * 100f:F0}%
Optimization Mode: {optimizationMode}\";
        }

        /// <summary>
        /// Force a performance optimization cycle
        /// </summary>
        public void ForceOptimization()
        {
            if (!IsInitialized) return;

            Debug.Log(\"[PerformanceManager] Forcing optimization cycle\");
            UpdatePredictiveOptimizations();
            UpdatePerformanceMetrics();
        }

        /// <summary>
        /// Reset all performance optimizations to default
        /// </summary>
        public void ResetOptimizations()
        {
            if (!IsInitialized) return;

            Debug.Log(\"[PerformanceManager] Resetting optimizations to default\");
            SetOptimizationMode(OptimizationMode.Adaptive);
        }

        #endregion

        private void OnDestroy()
        {
            // Cleanup
            globalHooks.Clear();
        }
    }

    #region Performance Hook Implementations

    public class MainPerformanceHook : IPerformanceHook
    {
        private PerformanceManager manager;

        public MainPerformanceHook(PerformanceManager manager)
        {
            this.manager = manager;
        }

        public void OnQualityChanged(float oldLevel, float newLevel)
        {
            Debug.Log($\"[PerformanceManager] Quality changed: {oldLevel:F2} -> {newLevel:F2}\");
        }

        public void OnFPSTargetChanged(int oldTarget, int newTarget)
        {
            Debug.Log($\"[PerformanceManager] FPS target changed: {oldTarget} -> {newTarget}\");
        }

        public void OnThermalStateChanged(ThermalState state)
        {
            Debug.Log($\"[PerformanceManager] Thermal state changed: {state}\");
        }

        public void OnBatteryStateChanged(float level)
        {
            Debug.Log($\"[PerformanceManager] Battery level changed: {level * 100f:F0}%\");
        }
    }

    public class QualityOverrideHook : IPerformanceHook
    {
        private float overrideQuality;

        public QualityOverrideHook(float quality)
        {
            overrideQuality = quality;
        }

        public void OnQualityChanged(float oldLevel, float newLevel)
        {
            // Override quality level
        }

        public void OnFPSTargetChanged(int oldTarget, int newTarget) { }
        public void OnThermalStateChanged(ThermalState state) { }
        public void OnBatteryStateChanged(float level) { }
    }

    public class TemporaryQualityHook : IPerformanceHook
    {
        private float targetQuality;
        private float duration;
        private float startTime;

        public TemporaryQualityHook(float quality, float duration)
        {
            targetQuality = quality;
            this.duration = duration;
            startTime = Time.unscaledTime;
        }

        public bool IsExpired => (Time.unscaledTime - startTime) > duration;

        public void OnQualityChanged(float oldLevel, float newLevel) { }
        public void OnFPSTargetChanged(int oldTarget, int newTarget) { }
        public void OnThermalStateChanged(ThermalState state) { }
        public void OnBatteryStateChanged(float level) { }
    }

    public class PerformanceHooksCoordinator
    {
        private List<IPerformanceHook> hooks = new List<IPerformanceHook>();

        public void RegisterHook(IPerformanceHook hook)
        {
            if (!hooks.Contains(hook))
                hooks.Add(hook);
        }

        public void UnregisterHook(IPerformanceHook hook)
        {
            hooks.Remove(hook);
        }

        public void NotifyQualityChanged(float oldLevel, float newLevel)
        {
            foreach (var hook in hooks)
            {
                hook.OnQualityChanged(oldLevel, newLevel);
            }
        }

        public void NotifyFPSTargetChanged(int oldTarget, int newTarget)
        {
            foreach (var hook in hooks)
            {
                hook.OnFPSTargetChanged(oldTarget, newTarget);
            }
        }

        public void NotifyThermalStateChanged(ThermalState state)
        {
            foreach (var hook in hooks)
            {
                hook.OnThermalStateChanged(state);
            }
        }

        public void NotifyBatteryStateChanged(float level)
        {
            foreach (var hook in hooks)
            {
                hook.OnBatteryStateChanged(level);
            }
        }
    }

    #endregion
}