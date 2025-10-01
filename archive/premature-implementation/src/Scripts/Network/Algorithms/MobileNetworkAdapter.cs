using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Network.Algorithms
{
    /// <summary>
    /// Mobile network adaptation system for optimizing performance on mobile devices
    /// Based on the pseudocode algorithms in docs/Pseudocode/Networking/05_MobileNetworkAdaptations.md
    /// </summary>
    public class MobileNetworkAdapter : MonoBehaviour
    {
        #region Constants
        private static readonly Dictionary<ConnectionType, float> QUALITY_FACTORS = new Dictionary<ConnectionType, float>
        {
            [ConnectionType.WiFi] = 1.0f,
            [ConnectionType.LTE5G] = 0.9f,
            [ConnectionType.LTE] = 0.8f,
            [ConnectionType.HSPA] = 0.6f,
            [ConnectionType.EDGE] = 0.3f,
            [ConnectionType.Unknown] = 0.5f
        };

        private static readonly Dictionary<BatteryLevel, float> BATTERY_THRESHOLDS = new Dictionary<BatteryLevel, float>
        {
            [BatteryLevel.Critical] = 0.1f,
            [BatteryLevel.Low] = 0.2f,
            [BatteryLevel.Moderate] = 0.5f,
            [BatteryLevel.High] = 0.8f
        };

        [Flags]
        public enum MobileOptimizations
        {
            ReduceUpdateRate = 1 << 0,
            CompressGraphics = 1 << 1,
            DisableParticles = 1 << 2,
            LowerAudioQuality = 1 << 3,
            AggressiveCulling = 1 << 4,
            BatterySaverMode = 1 << 5
        }
        #endregion

        #region Data Structures
        public enum ConnectionType
        {
            WiFi,
            LTE5G,
            LTE,
            HSPA,
            EDGE,
            Unknown
        }

        public enum BatteryLevel
        {
            Critical,
            Low,
            Moderate,
            High
        }

        public enum DeviceClass
        {
            HighEnd,
            MidRange,
            LowEnd
        }

        [Serializable]
        public class MobileConnectionProfile
        {
            public ConnectionType connectionType;
            public float qualityScore;
            public float stabilityIndex;
            public float batteryImpactLevel;
            public float dataUsageRate;
            public NetworkSettings recommendedSettings;
            public AdaptationStrategy adaptationStrategy;
        }

        [Serializable]
        public class NetworkSettings
        {
            public float maxUpdateRate = 30f;
            public int compressionLevel = 3;
            public MobileOptimizations enabledFeatures;
            public QoSLevel qosLevel = QoSLevel.Standard;
            public bool powerSavingMode = false;
        }

        public enum QoSLevel
        {
            Basic,
            Standard,
            High,
            Premium
        }

        [Serializable]
        public class AdaptationStrategy
        {
            public StrategyType type;
            public float aggressionLevel;
            public List<string> enabledOptimizations = new List<string>();
        }

        public enum StrategyType
        {
            Conservative,
            Balanced,
            Aggressive,
            Emergency
        }

        [Serializable]
        public class NetworkStatistics
        {
            public float averageLatency = 50f;
            public float throughput = 1000000f; // bytes per second
            public float jitter = 10f;
            public float packetLoss = 0.01f;
            public float signalStrength = 0.8f;
        }

        [Serializable]
        public class MobileDeviceInfo
        {
            public DeviceClass deviceClass;
            public float batteryLevel = 1.0f;
            public bool isLowEndDevice = false;
            public bool hasLimitedRAM = false;
            public ConnectionInfo connectionInfo;
        }

        [Serializable]
        public class ConnectionInfo
        {
            public string type = \"wifi\";
            public bool isMetered = false;
            public float estimatedBandwidth = 10000000f; // bytes per second
        }

        [Serializable]
        public class DataUsageStats
        {
            public long totalUsage = 0;
            public float currentRate = 0f;
            public Dictionary<string, long> usageByCategory = new Dictionary<string, long>();
        }

        [Serializable]
        public class DataLimits
        {
            public long monthlyLimit = 5000000000; // 5GB
            public long resetTime;
        }

        [Serializable]
        public class DataUsageControls
        {
            public long currentUsage;
            public long projectedUsage;
            public long remainingBudget;
            public float throttleLevel;
            public MobileOptimizations enabledOptimizations;
            public int warningLevel;
        }
        #endregion

        #region Private Fields
        private MobileConnectionProfile currentProfile;
        private NetworkStatistics networkStats = new NetworkStatistics();
        private MobileDeviceInfo deviceInfo = new MobileDeviceInfo();
        private DataUsageStats usageStats = new DataUsageStats();
        private DataLimits dataLimits = new DataLimits();
        #endregion

        #region Public Methods
        /// <summary>
        /// Assesses current mobile connection quality and generates optimization profile
        /// </summary>
        public MobileConnectionProfile AssessConnectionQuality()
        {
            var profile = new MobileConnectionProfile();

            // Detect connection type
            profile.connectionType = DetectConnectionType();

            // Calculate quality scores
            var latencyScore = CalculateLatencyScore(networkStats.averageLatency);
            var bandwidthScore = CalculateBandwidthScore(networkStats.throughput, profile.connectionType);
            var stabilityScore = CalculateStabilityScore(networkStats.jitter, networkStats.packetLoss);

            profile.qualityScore = (latencyScore * 0.4f) + (bandwidthScore * 0.4f) + (stabilityScore * 0.2f);
            profile.stabilityIndex = CalculateStabilityIndex();

            // Assess battery impact
            profile.batteryImpactLevel = CalculateBatteryImpact(profile.connectionType);

            // Estimate data usage rate
            profile.dataUsageRate = EstimateDataUsage(profile.connectionType, profile.qualityScore);

            // Generate recommended settings
            profile.recommendedSettings = GenerateRecommendedSettings(profile);

            // Determine adaptation strategy
            profile.adaptationStrategy = SelectAdaptationStrategy(profile);

            currentProfile = profile;
            return profile;
        }

        /// <summary>
        /// Adapts network settings based on current conditions
        /// </summary>
        public NetworkSettings AdaptNetworkSettings(UserPreferences userPreferences = null)
        {
            var profile = currentProfile ?? AssessConnectionQuality();
            var settings = new NetworkSettings();

            // Determine base quality from connection type
            var baseQuality = QUALITY_FACTORS[profile.connectionType];

            // Adjust for device capabilities
            var deviceQuality = CalculateDeviceQuality();
            var combinedQuality = Mathf.Min(baseQuality, deviceQuality);

            // Battery level adaptations
            var batteryMultiplier = CalculateBatteryMultiplier();
            var finalQuality = combinedQuality * batteryMultiplier;

            // Configure update rate based on quality
            if (finalQuality >= 0.8f)
                settings.maxUpdateRate = 30.0f; // Full rate
            else if (finalQuality >= 0.6f)
                settings.maxUpdateRate = 20.0f; // Reduced rate
            else if (finalQuality >= 0.4f)
                settings.maxUpdateRate = 15.0f; // Low rate
            else
            {
                settings.maxUpdateRate = 10.0f; // Minimum rate
                settings.enabledFeatures |= MobileOptimizations.ReduceUpdateRate;
            }

            // Configure compression level
            if (profile.connectionType == ConnectionType.EDGE)
            {
                settings.compressionLevel = 9; // Maximum compression
                settings.enabledFeatures |= MobileOptimizations.CompressGraphics;
            }
            else if (profile.connectionType == ConnectionType.HSPA || profile.connectionType == ConnectionType.LTE)
            {
                settings.compressionLevel = 6; // High compression
            }
            else
            {
                settings.compressionLevel = 3; // Light compression
            }

            // Device-specific optimizations
            if (deviceInfo.isLowEndDevice)
            {
                settings.enabledFeatures |= MobileOptimizations.DisableParticles;
                settings.enabledFeatures |= MobileOptimizations.AggressiveCulling;
                settings.maxUpdateRate = Mathf.Min(settings.maxUpdateRate, 15.0f);
            }

            if (deviceInfo.hasLimitedRAM)
            {
                settings.enabledFeatures |= MobileOptimizations.LowerAudioQuality;
                settings.compressionLevel = Mathf.Max(settings.compressionLevel, 6);
            }

            // Battery saving adaptations
            if (deviceInfo.batteryLevel <= BATTERY_THRESHOLDS[BatteryLevel.Low])
            {
                settings.powerSavingMode = true;
                settings.enabledFeatures |= MobileOptimizations.BatterySaverMode;
                settings.maxUpdateRate *= 0.7f;

                if (deviceInfo.batteryLevel <= BATTERY_THRESHOLDS[BatteryLevel.Critical])
                {
                    // Aggressive power saving
                    settings.maxUpdateRate = Mathf.Min(settings.maxUpdateRate, 10.0f);
                    settings.enabledFeatures |= MobileOptimizations.DisableParticles;
                    settings.enabledFeatures |= MobileOptimizations.LowerAudioQuality;
                }
            }

            // Data usage optimization for metered connections
            if (deviceInfo.connectionInfo.isMetered)
            {
                settings.compressionLevel = Mathf.Max(settings.compressionLevel, 7);
                settings.maxUpdateRate *= 0.8f;
            }

            return settings;
        }

        /// <summary>
        /// Monitors and controls data usage
        /// </summary>
        public DataUsageControls MonitorDataUsage()
        {
            var controls = new DataUsageControls();

            // Calculate current usage and projections
            controls.currentUsage = usageStats.totalUsage;
            var usageRate = CalculateCurrentUsageRate();
            var timeRemaining = dataLimits.resetTime - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            controls.projectedUsage = controls.currentUsage + (long)(usageRate * timeRemaining);
            controls.remainingBudget = dataLimits.monthlyLimit - controls.currentUsage;

            // Calculate usage ratio
            var usageRatio = (float)controls.currentUsage / dataLimits.monthlyLimit;
            var projectedRatio = (float)controls.projectedUsage / dataLimits.monthlyLimit;

            // Determine warning level
            controls.warningLevel = CalculateWarningLevel(usageRatio);

            // Apply throttling if approaching limits
            if (projectedRatio > 0.98f)
            {
                controls.throttleLevel = 0.8f; // Maximum throttling
                controls.enabledOptimizations = MobileOptimizations.ReduceUpdateRate |
                                              MobileOptimizations.CompressGraphics |
                                              MobileOptimizations.DisableParticles |
                                              MobileOptimizations.LowerAudioQuality |
                                              MobileOptimizations.AggressiveCulling;
            }
            else if (projectedRatio > 0.9f)
            {
                controls.throttleLevel = 0.5f;
                controls.enabledOptimizations = MobileOptimizations.ReduceUpdateRate |
                                              MobileOptimizations.CompressGraphics;
            }
            else if (projectedRatio > 0.8f)
            {
                controls.throttleLevel = 0.2f;
                controls.enabledOptimizations = MobileOptimizations.CompressGraphics;
            }
            else
            {
                controls.throttleLevel = 0.0f;
                controls.enabledOptimizations = 0;
            }

            return controls;
        }

        /// <summary>
        /// Performs adaptive data compression based on current conditions
        /// </summary>
        public byte[] CompressGameData(byte[] gameData, MobileConnectionProfile profile)
        {
            var compressionLevel = DetermineCompressionLevel(profile);

            // Apply mobile-specific optimizations
            var optimizations = SelectOptimizations(profile, compressionLevel);

            // Simulate compression (in real implementation, would use actual compression algorithms)
            var compressionRatio = CalculateCompressionRatio(compressionLevel);
            var compressedSize = (int)(gameData.Length * compressionRatio);

            var compressedData = new byte[compressedSize];
            Array.Copy(gameData, compressedData, Math.Min(gameData.Length, compressedSize));

            return compressedData;
        }
        #endregion

        #region Private Helper Methods
        private ConnectionType DetectConnectionType()
        {
            // Use device connection info if available
            if (!string.IsNullOrEmpty(deviceInfo.connectionInfo.type))
            {
                switch (deviceInfo.connectionInfo.type.ToLower())
                {
                    case \"wifi\":
                        return ConnectionType.WiFi;
                    case \"5g\":
                        return ConnectionType.LTE5G;
                    case \"lte\":
                    case \"4g\":
                        return ConnectionType.LTE;
                    case \"3g\":
                    case \"hspa\":
                        return ConnectionType.HSPA;
                    case \"2g\":
                    case \"edge\":
                        return ConnectionType.EDGE;
                }
            }

            // Fallback to bandwidth-based detection
            var bandwidth = networkStats.throughput;

            if (bandwidth > 50000000) return ConnectionType.WiFi; // > 50 Mbps
            if (bandwidth > 20000000) return ConnectionType.LTE5G; // > 20 Mbps
            if (bandwidth > 5000000) return ConnectionType.LTE; // > 5 Mbps
            if (bandwidth > 1000000) return ConnectionType.HSPA; // > 1 Mbps
            if (bandwidth > 100000) return ConnectionType.EDGE; // > 100 Kbps

            return ConnectionType.Unknown;
        }

        private float CalculateLatencyScore(float latency)
        {
            if (latency <= 50) return 1.0f;
            if (latency <= 100) return 1.0f - ((latency - 50) / 50) * 0.3f; // 0.7-1.0 range
            if (latency <= 200) return 0.7f - ((latency - 100) / 100) * 0.4f; // 0.3-0.7 range
            if (latency <= 500) return 0.3f - ((latency - 200) / 300) * 0.25f; // 0.05-0.3 range
            return 0.05f;
        }

        private float CalculateBandwidthScore(float throughput, ConnectionType connectionType)
        {
            var expectedBandwidth = GetExpectedBandwidth(connectionType);
            var ratio = throughput / expectedBandwidth;
            return Mathf.Clamp01(ratio);
        }

        private float CalculateStabilityScore(float jitter, float packetLoss)
        {
            var jitterScore = 1.0f - Mathf.Clamp01(jitter / 100f); // Normalize jitter to 0-100ms
            var lossScore = 1.0f - Mathf.Clamp01(packetLoss * 20f); // 5% loss = 0 score
            return (jitterScore + lossScore) / 2f;
        }

        private float CalculateStabilityIndex()
        {
            // Combine multiple stability metrics
            var variabilityScore = 1.0f - (networkStats.jitter / 100f);
            var reliabilityScore = 1.0f - (networkStats.packetLoss * 10f);
            var signalScore = networkStats.signalStrength;

            return (variabilityScore + reliabilityScore + signalScore) / 3f;
        }

        private float CalculateBatteryImpact(ConnectionType connectionType)
        {
            var baseImpact = GetBaseImpactForConnectionType(connectionType);
            var signalMultiplier = 1.0f + (1.0f - networkStats.signalStrength) * 0.5f;
            var impact = baseImpact * signalMultiplier;

            // Apply battery level consideration
            if (deviceInfo.batteryLevel <= BATTERY_THRESHOLDS[BatteryLevel.Critical])
                impact *= 1.5f; // More sensitive to impact when battery is critical
            else if (deviceInfo.batteryLevel <= BATTERY_THRESHOLDS[BatteryLevel.Low])
                impact *= 1.2f; // Moderately sensitive when battery is low

            return Mathf.Clamp01(impact);
        }

        private float EstimateDataUsage(ConnectionType connectionType, float qualityScore)
        {
            var baseUsage = GetBaseDataUsage(connectionType);
            return baseUsage * qualityScore;
        }

        private NetworkSettings GenerateRecommendedSettings(MobileConnectionProfile profile)
        {
            return AdaptNetworkSettings();
        }

        private AdaptationStrategy SelectAdaptationStrategy(MobileConnectionProfile profile)
        {
            var strategy = new AdaptationStrategy();

            if (profile.batteryImpactLevel > 0.8f || deviceInfo.batteryLevel < BATTERY_THRESHOLDS[BatteryLevel.Critical])
            {
                strategy.type = StrategyType.Emergency;
                strategy.aggressionLevel = 1.0f;
            }
            else if (profile.qualityScore < 0.4f || deviceInfo.isLowEndDevice)
            {
                strategy.type = StrategyType.Aggressive;
                strategy.aggressionLevel = 0.8f;
            }
            else if (profile.qualityScore < 0.7f)
            {
                strategy.type = StrategyType.Balanced;
                strategy.aggressionLevel = 0.5f;
            }
            else
            {
                strategy.type = StrategyType.Conservative;
                strategy.aggressionLevel = 0.2f;
            }

            return strategy;
        }

        private float CalculateDeviceQuality()
        {
            switch (deviceInfo.deviceClass)
            {
                case DeviceClass.HighEnd: return 1.0f;
                case DeviceClass.MidRange: return 0.7f;
                case DeviceClass.LowEnd: return 0.4f;
                default: return 0.6f;
            }
        }

        private float CalculateBatteryMultiplier()
        {
            if (deviceInfo.batteryLevel > BATTERY_THRESHOLDS[BatteryLevel.High]) return 1.0f;
            if (deviceInfo.batteryLevel > BATTERY_THRESHOLDS[BatteryLevel.Moderate]) return 0.9f;
            if (deviceInfo.batteryLevel > BATTERY_THRESHOLDS[BatteryLevel.Low]) return 0.7f;
            return 0.5f; // Critical battery
        }

        private float CalculateCurrentUsageRate()
        {
            // Calculate usage rate over recent period
            return usageStats.currentRate;
        }

        private int CalculateWarningLevel(float usageRatio)
        {
            if (usageRatio >= 0.95f) return 4; // Critical
            if (usageRatio >= 0.9f) return 3; // High
            if (usageRatio >= 0.8f) return 2; // Medium
            if (usageRatio >= 0.5f) return 1; // Low
            return 0; // No warning
        }

        private int DetermineCompressionLevel(MobileConnectionProfile profile)
        {
            if (profile.qualityScore >= 0.9f) return 3; // Light compression
            if (profile.qualityScore >= 0.7f) return 6; // Medium compression
            if (profile.qualityScore >= 0.5f) return 9; // Heavy compression
            return 12; // Extreme compression
        }

        private MobileOptimizations SelectOptimizations(MobileConnectionProfile profile, int compressionLevel)
        {
            var optimizations = MobileOptimizations.CompressGraphics;

            if (compressionLevel >= 6)
                optimizations |= MobileOptimizations.ReduceUpdateRate;

            if (compressionLevel >= 9)
            {
                optimizations |= MobileOptimizations.DisableParticles;
                optimizations |= MobileOptimizations.LowerAudioQuality;
            }

            if (profile.batteryImpactLevel > 0.7f)
                optimizations |= MobileOptimizations.BatterySaverMode;

            return optimizations;
        }

        private float CalculateCompressionRatio(int compressionLevel)
        {
            // Higher compression level = smaller output (lower ratio)
            return Mathf.Lerp(1.0f, 0.2f, compressionLevel / 12f);
        }

        private float GetExpectedBandwidth(ConnectionType connectionType)
        {
            switch (connectionType)
            {
                case ConnectionType.WiFi: return 50000000f; // 50 Mbps
                case ConnectionType.LTE5G: return 100000000f; // 100 Mbps
                case ConnectionType.LTE: return 10000000f; // 10 Mbps
                case ConnectionType.HSPA: return 2000000f; // 2 Mbps
                case ConnectionType.EDGE: return 200000f; // 200 Kbps
                default: return 1000000f; // 1 Mbps
            }
        }

        private float GetBaseImpactForConnectionType(ConnectionType connectionType)
        {
            switch (connectionType)
            {
                case ConnectionType.WiFi: return 0.1f;
                case ConnectionType.LTE5G: return 0.3f;
                case ConnectionType.LTE: return 0.5f;
                case ConnectionType.HSPA: return 0.7f;
                case ConnectionType.EDGE: return 0.9f;
                default: return 0.6f;
            }
        }

        private float GetBaseDataUsage(ConnectionType connectionType)
        {
            switch (connectionType)
            {
                case ConnectionType.WiFi: return 1000f; // KB/s
                case ConnectionType.LTE5G: return 800f;
                case ConnectionType.LTE: return 500f;
                case ConnectionType.HSPA: return 200f;
                case ConnectionType.EDGE: return 50f;
                default: return 300f;
            }
        }
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            // Initialize device info (in production, this would query actual device capabilities)
            InitializeDeviceInfo();

            // Start monitoring network conditions
            InvokeRepeating(nameof(UpdateNetworkMetrics), 1f, 1f);
        }

        private void InitializeDeviceInfo()
        {
            // Detect device capabilities
            deviceInfo.deviceClass = DetectDeviceClass();
            deviceInfo.batteryLevel = SystemInfo.batteryLevel > 0 ? SystemInfo.batteryLevel : 1.0f;
            deviceInfo.isLowEndDevice = SystemInfo.systemMemorySize < 3000; // Less than 3GB RAM
            deviceInfo.hasLimitedRAM = SystemInfo.systemMemorySize < 2000; // Less than 2GB RAM

            // Initialize connection info
            deviceInfo.connectionInfo = new ConnectionInfo
            {
                type = Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork ? \"lte\" : \"wifi\",
                isMetered = Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork
            };

            // Initialize data limits
            dataLimits.resetTime = DateTimeOffset.UtcNow.AddDays(30).ToUnixTimeMilliseconds();
        }

        private DeviceClass DetectDeviceClass()
        {
            // Simple device classification based on available metrics
            var ramGB = SystemInfo.systemMemorySize / 1024f;
            var processorCount = SystemInfo.processorCount;

            if (ramGB >= 6 && processorCount >= 8)
                return DeviceClass.HighEnd;
            else if (ramGB >= 3 && processorCount >= 4)
                return DeviceClass.MidRange;
            else
                return DeviceClass.LowEnd;
        }

        private void UpdateNetworkMetrics()
        {
            // Update network statistics (in production, this would come from actual network monitoring)
            networkStats.averageLatency = Mathf.Lerp(networkStats.averageLatency, UnityEngine.Random.Range(20f, 200f), 0.1f);
            networkStats.throughput = Mathf.Lerp(networkStats.throughput, UnityEngine.Random.Range(100000f, 50000000f), 0.1f);
            networkStats.jitter = Mathf.Lerp(networkStats.jitter, UnityEngine.Random.Range(5f, 50f), 0.1f);
            networkStats.packetLoss = Mathf.Lerp(networkStats.packetLoss, UnityEngine.Random.Range(0f, 0.05f), 0.1f);
            networkStats.signalStrength = Mathf.Lerp(networkStats.signalStrength, UnityEngine.Random.Range(0.5f, 1.0f), 0.1f);

            // Update battery level
            var systemBatteryLevel = SystemInfo.batteryLevel;
            if (systemBatteryLevel > 0)
                deviceInfo.batteryLevel = systemBatteryLevel;

            // Update data usage statistics
            usageStats.currentRate = UnityEngine.Random.Range(10f, 1000f); // KB/s
            usageStats.totalUsage += (long)(usageStats.currentRate * 1000); // Add to total usage
        }
        #endregion

        #region Additional Data Structures
        [Serializable]
        public class UserPreferences
        {
            public bool dataSavingEnabled = false;
            public bool batterySavingEnabled = false;
            public QoSLevel preferredQuality = QoSLevel.Standard;
            public float maxDataUsagePerSession = 100000000f; // 100MB
        }
        #endregion
    }
}