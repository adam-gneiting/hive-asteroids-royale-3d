using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Network.Mobile
{
    /// <summary>
    /// Mobile-specific network optimizations for battery conservation and adaptive quality
    /// Handles cellular vs WiFi optimization and background/foreground state management
    /// </summary>
    public class MobileNetworkOptimizer : MonoBehaviour
    {
        [Header("Mobile Configuration")]
        public MobileNetworkConfig config;

        [Header("Adaptive Settings")]
        public bool enableAdaptiveQuality = true;
        public bool enableBatteryOptimization = true;
        public bool enableDataSaving = false;

        // Network monitoring
        private NetworkReachability currentReachability;
        private ConnectionQuality currentQuality;
        private float batteryLevel;
        private bool isInBackground;

        // Optimization components
        private AdaptiveBandwidthController bandwidthController;
        private BatteryOptimizer batteryOptimizer;
        private DataUsageMonitor dataMonitor;
        private QualityScaler qualityScaler;

        // Performance tracking
        private NetworkPerformanceTracker performanceTracker;
        private List<LatencyMeasurement> latencyHistory;
        private List<BandwidthMeasurement> bandwidthHistory;

        // Optimization states
        private OptimizationLevel currentOptimizationLevel;
        private Dictionary<string, float> adaptiveSettings;

        // Events
        public event Action<ConnectionQuality> OnConnectionQualityChanged;
        public event Action<OptimizationLevel> OnOptimizationLevelChanged;
        public event Action<NetworkMetrics> OnMobileMetricsUpdated;

        private void Awake()
        {
            InitializeMobileOptimizations();
        }

        public void Initialize(MobileNetworkConfig mobileConfig)
        {
            config = mobileConfig;

            // Initialize components
            bandwidthController = new AdaptiveBandwidthController(config);
            batteryOptimizer = new BatteryOptimizer(config);
            dataMonitor = new DataUsageMonitor();
            qualityScaler = new QualityScaler();

            // Initialize tracking
            performanceTracker = new NetworkPerformanceTracker();
            latencyHistory = new List<LatencyMeasurement>();
            bandwidthHistory = new List<BandwidthMeasurement>();
            adaptiveSettings = new Dictionary<string, float>();

            // Set initial optimization level
            currentOptimizationLevel = OptimizationLevel.Balanced;

            Debug.Log("[MobileOptimizer] Mobile network optimizer initialized");
        }

        private void InitializeMobileOptimizations()
        {
            // Monitor network reachability
            currentReachability = Application.internetReachability;

            // Get initial battery level
            batteryLevel = SystemInfo.batteryLevel;

            // Initialize adaptive settings
            InitializeAdaptiveSettings();

            // Start monitoring coroutines
            StartCoroutine(MonitorNetworkConditions());
            StartCoroutine(MonitorBatteryLevel());
            StartCoroutine(MonitorDataUsage());
        }

        private void InitializeAdaptiveSettings()
        {
            adaptiveSettings = new Dictionary<string, float>
            {
                ["updateRate"] = 60f,
                ["compressionLevel"] = 0.7f,
                ["maxBandwidth"] = 50000f,
                ["qualityScale"] = 1.0f,
                ["bufferSize"] = 1024f
            };
        }

        private IEnumerator MonitorNetworkConditions()
        {
            while (enabled)
            {
                yield return new WaitForSeconds(1f);

                // Check network reachability changes
                var newReachability = Application.internetReachability;
                if (newReachability != currentReachability)
                {
                    HandleReachabilityChange(newReachability);
                    currentReachability = newReachability;
                }

                // Measure network performance
                yield return StartCoroutine(MeasureNetworkPerformance());

                // Update connection quality
                UpdateConnectionQuality();

                // Apply adaptive optimizations
                ApplyAdaptiveOptimizations();
            }
        }

        private IEnumerator MonitorBatteryLevel()
        {
            while (enabled)
            {
                yield return new WaitForSeconds(5f);

                var newBatteryLevel = SystemInfo.batteryLevel;
                if (Math.Abs(newBatteryLevel - batteryLevel) > 0.05f)
                {
                    HandleBatteryLevelChange(newBatteryLevel);
                    batteryLevel = newBatteryLevel;
                }
            }
        }

        private IEnumerator MonitorDataUsage()
        {
            while (enabled)
            {
                yield return new WaitForSeconds(10f);

                dataMonitor.UpdateUsage();

                // Check if we need to enable data saving mode
                if (dataMonitor.ShouldEnableDataSaving())
                {
                    EnableDataSavingMode();
                }
            }
        }

        private IEnumerator MeasureNetworkPerformance()
        {
            var latencyMeasurement = new LatencyMeasurement
            {
                Timestamp = DateTime.UtcNow
            };

            // Measure latency using ping
            var pingStartTime = Time.realtimeSinceStartup;
            yield return StartCoroutine(PingServer());
            latencyMeasurement.Latency = (Time.realtimeSinceStartup - pingStartTime) * 1000f;

            // Measure bandwidth
            var bandwidthMeasurement = yield return StartCoroutine(MeasureBandwidth());

            // Store measurements
            latencyHistory.Add(latencyMeasurement);
            bandwidthHistory.Add(bandwidthMeasurement);

            // Maintain history size
            if (latencyHistory.Count > 30)
                latencyHistory.RemoveAt(0);
            if (bandwidthHistory.Count > 30)
                bandwidthHistory.RemoveAt(0);

            // Update performance tracker
            performanceTracker.UpdateMeasurements(latencyMeasurement, bandwidthMeasurement);
        }

        private IEnumerator PingServer()
        {
            // Simplified ping implementation
            // In real implementation, use ICMP ping or HTTP request
            yield return new WaitForSeconds(0.05f); // Simulate ping time
        }

        private IEnumerator MeasureBandwidth()
        {
            // Simplified bandwidth measurement
            // In real implementation, download/upload test data
            yield return new WaitForSeconds(0.1f);

            return new BandwidthMeasurement
            {
                Timestamp = DateTime.UtcNow,
                DownloadSpeed = UnityEngine.Random.Range(1000000f, 10000000f), // 1-10 Mbps
                UploadSpeed = UnityEngine.Random.Range(500000f, 5000000f)     // 0.5-5 Mbps
            };
        }

        private void HandleReachabilityChange(NetworkReachability newReachability)
        {
            Debug.Log($"[MobileOptimizer] Network reachability changed: {currentReachability} -> {newReachability}");

            switch (newReachability)
            {
                case NetworkReachability.ReachableViaCarrierDataNetwork:
                    ApplyCellularOptimizations();
                    break;

                case NetworkReachability.ReachableViaLocalAreaNetwork:
                    ApplyWiFiOptimizations();
                    break;

                case NetworkReachability.NotReachable:
                    HandleOfflineMode();
                    break;
            }
        }

        private void ApplyCellularOptimizations()
        {
            Debug.Log("[MobileOptimizer] Applying cellular optimizations");

            // Reduce update rates
            adaptiveSettings["updateRate"] = 30f;

            // Increase compression
            adaptiveSettings["compressionLevel"] = 0.9f;

            // Reduce bandwidth
            adaptiveSettings["maxBandwidth"] = 25000f;

            // Lower quality
            adaptiveSettings["qualityScale"] = 0.7f;

            // Enable data saving features
            enableDataSaving = true;
        }

        private void ApplyWiFiOptimizations()
        {
            Debug.Log("[MobileOptimizer] Applying WiFi optimizations");

            // Restore higher update rates
            adaptiveSettings["updateRate"] = 60f;

            // Reduce compression
            adaptiveSettings["compressionLevel"] = 0.5f;

            // Increase bandwidth allowance
            adaptiveSettings["maxBandwidth"] = 75000f;

            // Restore quality
            adaptiveSettings["qualityScale"] = 1.0f;

            // Disable data saving
            enableDataSaving = false;
        }

        private void HandleOfflineMode()
        {
            Debug.Log("[MobileOptimizer] Entering offline mode");

            // Minimal network activity
            adaptiveSettings["updateRate"] = 5f;
            adaptiveSettings["maxBandwidth"] = 1000f;

            // Enable aggressive power saving
            batteryOptimizer.EnableAggressivePowerSaving();
        }

        private void HandleBatteryLevelChange(float newLevel)
        {
            Debug.Log($"[MobileOptimizer] Battery level changed: {batteryLevel:F2} -> {newLevel:F2}");

            if (enableBatteryOptimization)
            {
                if (newLevel < 0.2f) // Below 20%
                {
                    ApplyLowBatteryOptimizations();
                }
                else if (newLevel < 0.5f) // Below 50%
                {
                    ApplyModerateBatteryOptimizations();
                }
                else
                {
                    ApplyNormalBatterySettings();
                }
            }
        }

        private void ApplyLowBatteryOptimizations()
        {
            Debug.Log("[MobileOptimizer] Applying low battery optimizations");

            currentOptimizationLevel = OptimizationLevel.PowerSaver;

            // Drastically reduce update rate
            adaptiveSettings["updateRate"] = 15f;

            // Increase compression
            adaptiveSettings["compressionLevel"] = 0.95f;

            // Reduce quality significantly
            adaptiveSettings["qualityScale"] = 0.5f;

            // Minimize bandwidth
            adaptiveSettings["maxBandwidth"] = 15000f;

            OnOptimizationLevelChanged?.Invoke(currentOptimizationLevel);
        }

        private void ApplyModerateBatteryOptimizations()
        {
            Debug.Log("[MobileOptimizer] Applying moderate battery optimizations");

            currentOptimizationLevel = OptimizationLevel.Balanced;

            // Moderate reduction in update rate
            adaptiveSettings["updateRate"] = 45f;

            // Moderate compression
            adaptiveSettings["compressionLevel"] = 0.8f;

            // Slightly reduced quality
            adaptiveSettings["qualityScale"] = 0.8f;

            // Moderate bandwidth
            adaptiveSettings["maxBandwidth"] = 35000f;

            OnOptimizationLevelChanged?.Invoke(currentOptimizationLevel);
        }

        private void ApplyNormalBatterySettings()
        {
            Debug.Log("[MobileOptimizer] Applying normal battery settings");

            currentOptimizationLevel = OptimizationLevel.Performance;

            // Normal update rate
            adaptiveSettings["updateRate"] = 60f;

            // Normal compression
            adaptiveSettings["compressionLevel"] = 0.7f;

            // Full quality
            adaptiveSettings["qualityScale"] = 1.0f;

            // Full bandwidth
            adaptiveSettings["maxBandwidth"] = 50000f;

            OnOptimizationLevelChanged?.Invoke(currentOptimizationLevel);
        }

        private void UpdateConnectionQuality()
        {
            if (latencyHistory.Count == 0 || bandwidthHistory.Count == 0)
                return;

            var averageLatency = CalculateAverageLatency();
            var averageBandwidth = CalculateAverageBandwidth();
            var packetLoss = performanceTracker.GetPacketLossRate();

            var newQuality = DetermineConnectionQuality(averageLatency, averageBandwidth, packetLoss);

            if (newQuality != currentQuality)
            {
                currentQuality = newQuality;
                OnConnectionQualityChanged?.Invoke(currentQuality);

                Debug.Log($"[MobileOptimizer] Connection quality changed to: {currentQuality}");
            }
        }

        private ConnectionQuality DetermineConnectionQuality(float latency, float bandwidth, float packetLoss)
        {
            if (latency < 30f && bandwidth > 5000000f && packetLoss < 0.01f)
                return ConnectionQuality.Excellent;
            else if (latency < 60f && bandwidth > 2000000f && packetLoss < 0.03f)
                return ConnectionQuality.Good;
            else if (latency < 100f && bandwidth > 1000000f && packetLoss < 0.05f)
                return ConnectionQuality.Fair;
            else
                return ConnectionQuality.Poor;
        }

        private float CalculateAverageLatency()
        {
            if (latencyHistory.Count == 0) return 0f;

            var sum = 0f;
            foreach (var measurement in latencyHistory)
            {
                sum += measurement.Latency;
            }
            return sum / latencyHistory.Count;
        }

        private float CalculateAverageBandwidth()
        {
            if (bandwidthHistory.Count == 0) return 0f;

            var sum = 0f;
            foreach (var measurement in bandwidthHistory)
            {
                sum += measurement.DownloadSpeed;
            }
            return sum / bandwidthHistory.Count;
        }

        private void ApplyAdaptiveOptimizations()
        {
            if (!enableAdaptiveQuality)
                return;

            // Apply bandwidth control
            bandwidthController.SetMaxBandwidth(adaptiveSettings["maxBandwidth"]);

            // Apply quality scaling
            qualityScaler.SetQualityScale(adaptiveSettings["qualityScale"]);

            // Apply compression level
            // This would be applied to the protocol handlers

            // Apply update rate
            // This would be applied to the network manager
        }

        private void EnableDataSavingMode()
        {
            if (enableDataSaving) return;

            enableDataSaving = true;
            Debug.Log("[MobileOptimizer] Data saving mode enabled");

            // Further reduce bandwidth and quality
            adaptiveSettings["maxBandwidth"] *= 0.5f;
            adaptiveSettings["qualityScale"] *= 0.8f;
            adaptiveSettings["compressionLevel"] = Math.Min(adaptiveSettings["compressionLevel"] + 0.1f, 0.95f);
        }

        public void HandleApplicationPause(bool pauseStatus)
        {
            isInBackground = pauseStatus;

            if (isInBackground)
            {
                Debug.Log("[MobileOptimizer] Application paused - entering background mode");

                // Reduce network activity for background mode
                adaptiveSettings["updateRate"] = Math.Min(adaptiveSettings["updateRate"], 10f);
                adaptiveSettings["maxBandwidth"] *= 0.2f;

                // Enable aggressive power saving
                batteryOptimizer.EnableBackgroundMode();
            }
            else
            {
                Debug.Log("[MobileOptimizer] Application resumed - exiting background mode");

                // Restore network activity
                InitializeAdaptiveSettings();
                batteryOptimizer.DisableBackgroundMode();
            }
        }

        public void HandleApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !isInBackground)
            {
                // Application lost focus but not paused (e.g., notification overlay)
                adaptiveSettings["updateRate"] *= 0.7f;
            }
            else if (hasFocus && !isInBackground)
            {
                // Application regained focus
                InitializeAdaptiveSettings();
            }
        }

        public void StartOptimizations()
        {
            enabled = true;
            Debug.Log("[MobileOptimizer] Mobile optimizations started");
        }

        public void StopOptimizations()
        {
            enabled = false;
            Debug.Log("[MobileOptimizer] Mobile optimizations stopped");
        }

        public ConnectionQuality GetConnectionQuality()
        {
            return currentQuality;
        }

        public OptimizationLevel GetOptimizationLevel()
        {
            return currentOptimizationLevel;
        }

        public Dictionary<string, float> GetCurrentSettings()
        {
            return new Dictionary<string, float>(adaptiveSettings);
        }

        public MobileNetworkMetrics GetMetrics()
        {
            return new MobileNetworkMetrics
            {
                ConnectionQuality = currentQuality,
                OptimizationLevel = currentOptimizationLevel,
                AverageLatency = CalculateAverageLatency(),
                AverageBandwidth = CalculateAverageBandwidth(),
                BatteryLevel = batteryLevel,
                DataUsage = dataMonitor.GetUsage(),
                NetworkReachability = currentReachability
            };
        }

        private void Update()
        {
            if (enabled)
            {
                // Update mobile metrics
                var metrics = GetMetrics();
                OnMobileMetricsUpdated?.Invoke(metrics);
            }
        }
    }

    public enum OptimizationLevel
    {
        Performance,    // Full quality, high bandwidth
        Balanced,       // Moderate optimization
        PowerSaver,     // Aggressive optimization
        DataSaver      // Minimal data usage
    }

    [Serializable]
    public class MobileNetworkMetrics : NetworkMetrics
    {
        public ConnectionQuality ConnectionQuality;
        public OptimizationLevel OptimizationLevel;
        public float BatteryLevel;
        public DataUsageInfo DataUsage;
        public NetworkReachability NetworkReachability;
    }

    [Serializable]
    public class LatencyMeasurement
    {
        public DateTime Timestamp;
        public float Latency;
    }

    [Serializable]
    public class BandwidthMeasurement
    {
        public DateTime Timestamp;
        public float DownloadSpeed;
        public float UploadSpeed;
    }
}