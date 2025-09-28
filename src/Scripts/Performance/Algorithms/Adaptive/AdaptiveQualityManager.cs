using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroidsRoyale.Performance.Adaptive
{
    public enum ThermalState
    {
        Normal,
        Light,
        Moderate,
        Heavy,
        Critical
    }

    public class PerformanceMetrics
    {
        public float frameTime;
        public float cpuUsage;
        public float gpuUsage;
        public float memoryUsage;
        public float temperature;
        public float batteryLevel;
        public float timestamp;
    }

    public class QualitySettings
    {
        public float renderScale = 1.0f;
        public ShadowQuality shadowQuality = ShadowQuality.All;
        public int particleQuality = 100;
        public int effectsQuality = 100;
        public float lodBias = 1.0f;
        public int maxLODLevel = 0;
        public int textureQuality = 0;
        public int anisotropicFiltering = 2;
    }

    public interface IPerformanceHook
    {
        void OnQualityChanged(float oldLevel, float newLevel);
        void OnFPSTargetChanged(int oldTarget, int newTarget);
        void OnThermalStateChanged(ThermalState state);
        void OnBatteryStateChanged(float level);
    }

    public class AdaptiveQualityManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private int[] targetFPSOptions = { 30, 60, 90, 120 };
        [SerializeField] private float[] qualityLevels = { 0.25f, 0.5f, 0.75f, 1.0f };
        [SerializeField] private float thermalThreshold = 85f;
        [SerializeField] private float batteryCritical = 0.15f;
        [SerializeField] private int performanceHistorySize = 300;

        [Header("Current State")]
        [SerializeField] private float currentQualityLevel = 1.0f;
        [SerializeField] private int targetFPS = 60;
        [SerializeField] private ThermalState thermalState = ThermalState.Normal;
        [SerializeField] private float batteryLevel = 1.0f;

        private Queue<PerformanceMetrics> performanceHistory;
        private float adaptationCooldown = 0f;
        private List<IPerformanceHook> hooks = new List<IPerformanceHook>();

        public float CurrentQualityLevel => currentQualityLevel;
        public int TargetFPS => targetFPS;
        public ThermalState CurrentThermalState => thermalState;

        private void Awake()
        {
            performanceHistory = new Queue<PerformanceMetrics>(performanceHistorySize);
            InitializeDeviceCapabilities();
        }

        private void Start()
        {
            StartPerformanceMonitoring();
        }

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;

            // Collect performance metrics
            var currentMetrics = GatherPerformanceMetrics();
            AddPerformanceMetrics(currentMetrics);

            // Update thermal and battery state
            UpdateThermalState();
            UpdateBatteryState();

            // Adaptive quality adjustment
            if (adaptationCooldown <= 0f)
            {
                float newQualityLevel = CalculateOptimalQuality();
                if (Mathf.Abs(newQualityLevel - currentQualityLevel) > 0.05f)
                {
                    ApplyQualityChange(newQualityLevel);
                    adaptationCooldown = GetAdaptationCooldown();
                }
            }
            else
            {
                adaptationCooldown -= deltaTime;
            }
        }

        public void RegisterHook(IPerformanceHook hook)
        {
            if (!hooks.Contains(hook))
                hooks.Add(hook);
        }

        public void UnregisterHook(IPerformanceHook hook)
        {
            hooks.Remove(hook);
        }

        private void InitializeDeviceCapabilities()
        {
            // Determine optimal initial FPS based on device capabilities
            targetFPS = DetermineOptimalFPS();
            currentQualityLevel = DetermineInitialQuality();
        }

        private int DetermineOptimalFPS()
        {
            // Check device performance tier
            int memoryGB = SystemInfo.systemMemorySize / 1024;
            int processorCount = SystemInfo.processorCount;

            if (memoryGB >= 6 && processorCount >= 8)
                return 60;
            else if (memoryGB >= 4 && processorCount >= 6)
                return 60;
            else
                return 30;
        }

        private float DetermineInitialQuality()
        {
            // Base initial quality on device tier
            int gpuMemory = SystemInfo.graphicsMemorySize;

            if (gpuMemory >= 4096) // 4GB+ GPU memory
                return 1.0f;
            else if (gpuMemory >= 2048) // 2GB+ GPU memory
                return 0.75f;
            else if (gpuMemory >= 1024) // 1GB+ GPU memory
                return 0.5f;
            else
                return 0.25f;
        }

        private PerformanceMetrics GatherPerformanceMetrics()
        {
            return new PerformanceMetrics
            {
                frameTime = Time.unscaledDeltaTime * 1000f, // Convert to milliseconds
                cpuUsage = GetCPUUsage(),
                gpuUsage = GetGPUUsage(),
                memoryUsage = GetMemoryUsage(),
                temperature = GetDeviceTemperature(),
                batteryLevel = GetBatteryLevel(),
                timestamp = Time.unscaledTime
            };
        }

        private void AddPerformanceMetrics(PerformanceMetrics metrics)
        {
            performanceHistory.Enqueue(metrics);

            while (performanceHistory.Count > performanceHistorySize)
            {
                performanceHistory.Dequeue();
            }
        }

        private float CalculateOptimalQuality()
        {
            // Performance analysis
            float avgFPS = CalculateAverageFPS(60); // Last 1 second
            float fpsStability = CalculateFPSStability();
            float frameTimePrediction = PredictFrameTime();

            // Thermal considerations
            float thermalPressure = GetThermalPressure();

            // Battery considerations
            float batteryPressure = GetBatteryPressure();

            // Calculate quality adjustment
            float performanceScore = EvaluatePerformanceScore(avgFPS, fpsStability, frameTimePrediction);
            float thermalScore = EvaluateThermalScore(thermalPressure);
            float batteryScore = EvaluateBatteryScore(batteryPressure);

            // Weighted scoring
            float finalScore = (performanceScore * 0.6f) + (thermalScore * 0.25f) + (batteryScore * 0.15f);

            return ClampQualityLevel(finalScore);
        }

        private float CalculateAverageFPS(int sampleCount)
        {
            if (performanceHistory.Count == 0) return targetFPS;

            var recentMetrics = performanceHistory.TakeLast(Mathf.Min(sampleCount, performanceHistory.Count));
            float avgFrameTime = recentMetrics.Average(m => m.frameTime);

            return avgFrameTime > 0 ? 1000f / avgFrameTime : targetFPS;
        }

        private float CalculateFPSStability()
        {
            if (performanceHistory.Count < 10) return 0f;

            var recentFrameTimes = performanceHistory.TakeLast(60).Select(m => m.frameTime);
            float mean = recentFrameTimes.Average();
            float variance = recentFrameTimes.Sum(ft => Mathf.Pow(ft - mean, 2)) / recentFrameTimes.Count();

            return Mathf.Sqrt(variance);
        }

        private float PredictFrameTime()
        {
            if (performanceHistory.Count < 5) return 1000f / targetFPS;

            var recentFrames = performanceHistory.TakeLast(30).Select(m => m.frameTime).ToArray();

            // Exponential moving average with trend analysis
            float weightedAvg = 0f;
            float totalWeight = 0f;

            for (int i = 0; i < recentFrames.Length; i++)
            {
                float weight = Mathf.Pow(0.9f, i);
                weightedAvg += recentFrames[recentFrames.Length - 1 - i] * weight;
                totalWeight += weight;
            }

            float predictedFrameTime = weightedAvg / totalWeight;

            // Apply trend correction
            float trend = CalculateTrend(recentFrames);
            predictedFrameTime += trend * 0.3f;

            return predictedFrameTime;
        }

        private float CalculateTrend(float[] values)
        {
            if (values.Length < 2) return 0f;

            float sumX = 0f, sumY = 0f, sumXY = 0f, sumXX = 0f;
            int n = values.Length;

            for (int i = 0; i < n; i++)
            {
                sumX += i;
                sumY += values[i];
                sumXY += i * values[i];
                sumXX += i * i;
            }

            return (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
        }

        private float EvaluatePerformanceScore(float avgFPS, float stability, float prediction)
        {
            // FPS scoring
            float fpsRatio = avgFPS / targetFPS;
            float fpsScore = SmoothStep(0.8f, 1.2f, fpsRatio);

            // Stability scoring (lower variance is better)
            float stabilityScore = 1.0f - Mathf.Clamp01(stability / targetFPS);

            // Prediction scoring
            float targetFrameTime = 1000f / targetFPS;
            float predictionScore = prediction < targetFrameTime ? 1.0f : 0.5f;

            return (fpsScore * 0.5f) + (stabilityScore * 0.3f) + (predictionScore * 0.2f);
        }

        private float EvaluateThermalScore(float thermalPressure)
        {
            switch (thermalState)
            {
                case ThermalState.Normal: return 1.0f;
                case ThermalState.Light: return 0.8f;
                case ThermalState.Moderate: return 0.6f;
                case ThermalState.Heavy: return 0.3f;
                case ThermalState.Critical: return 0.1f;
                default: return 1.0f;
            }
        }

        private float EvaluateBatteryScore(float batteryPressure)
        {
            if (batteryLevel > 0.5f) return 1.0f;
            else if (batteryLevel > 0.25f) return 0.8f;
            else if (batteryLevel > 0.15f) return 0.5f;
            else return 0.2f;
        }

        private float ClampQualityLevel(float score)
        {
            return Mathf.Clamp(score * currentQualityLevel, 0.1f, 1.0f);
        }

        private void ApplyQualityChange(float newQuality)
        {
            float oldQuality = currentQualityLevel;
            currentQualityLevel = newQuality;

            // Apply quality settings
            var settings = MapQualityToSettings(newQuality);
            ApplyQualitySettings(settings);

            // Notify hooks
            foreach (var hook in hooks)
            {
                hook.OnQualityChanged(oldQuality, newQuality);
            }
        }

        private QualitySettings MapQualityToSettings(float qualityLevel)
        {
            var settings = new QualitySettings();

            settings.renderScale = Mathf.Lerp(0.5f, 1.0f, qualityLevel);
            settings.shadowQuality = GetShadowQuality(qualityLevel);
            settings.particleQuality = Mathf.RoundToInt(Mathf.Lerp(25, 100, qualityLevel));
            settings.effectsQuality = Mathf.RoundToInt(Mathf.Lerp(25, 100, qualityLevel));
            settings.lodBias = Mathf.Lerp(2.0f, 0.5f, qualityLevel);
            settings.textureQuality = GetTextureQuality(qualityLevel);
            settings.anisotropicFiltering = GetAnisotropicLevel(qualityLevel);

            return settings;
        }

        private ShadowQuality GetShadowQuality(float quality)
        {
            if (quality >= 0.8f) return ShadowQuality.All;
            else if (quality >= 0.6f) return ShadowQuality.HardOnly;
            else if (quality >= 0.3f) return ShadowQuality.Disable;
            else return ShadowQuality.Disable;
        }

        private int GetTextureQuality(float quality)
        {
            if (quality >= 0.8f) return 0; // Full resolution
            else if (quality >= 0.6f) return 1; // Half resolution
            else if (quality >= 0.3f) return 2; // Quarter resolution
            else return 3; // Eighth resolution
        }

        private int GetAnisotropicLevel(float quality)
        {
            if (quality >= 0.8f) return 16;
            else if (quality >= 0.6f) return 8;
            else if (quality >= 0.3f) return 4;
            else return 0;
        }

        private void ApplyQualitySettings(QualitySettings settings)
        {
            // Apply render scale
            if (Camera.main != null)
            {
                Camera.main.GetComponent<Camera>().allowHDR = settings.renderScale > 0.8f;
            }

            // Apply Unity quality settings
            QualitySettings.shadows = settings.shadowQuality;
            QualitySettings.anisotropicFiltering = settings.anisotropicFiltering > 0 ?
                AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.lodBias = settings.lodBias;
        }

        private void UpdateThermalState()
        {
            float temperature = GetDeviceTemperature();
            ThermalState newState = thermalState;

            if (temperature > 90f) newState = ThermalState.Critical;
            else if (temperature > 85f) newState = ThermalState.Heavy;
            else if (temperature > 80f) newState = ThermalState.Moderate;
            else if (temperature > 75f) newState = ThermalState.Light;
            else newState = ThermalState.Normal;

            if (newState != thermalState)
            {
                thermalState = newState;
                foreach (var hook in hooks)
                {
                    hook.OnThermalStateChanged(newState);
                }
            }
        }

        private void UpdateBatteryState()
        {
            float newBatteryLevel = GetBatteryLevel();

            if (Mathf.Abs(newBatteryLevel - batteryLevel) > 0.01f)
            {
                batteryLevel = newBatteryLevel;
                foreach (var hook in hooks)
                {
                    hook.OnBatteryStateChanged(newBatteryLevel);
                }
            }
        }

        private float GetAdaptationCooldown()
        {
            // Longer cooldown for quality reductions to prevent oscillation
            return currentQualityLevel < 0.5f ? 3.0f : 1.5f;
        }

        private void StartPerformanceMonitoring()
        {
            // Start monitoring subsystems
            InvokeRepeating(nameof(CollectMetrics), 0f, 0.1f); // 10Hz monitoring
        }

        private void CollectMetrics()
        {
            // This method is called regularly to collect performance data
            // Implementation would depend on platform-specific APIs
        }

        // Platform-specific implementations (would need native plugins)
        private float GetCPUUsage() => 0.5f; // Placeholder
        private float GetGPUUsage() => 0.5f; // Placeholder
        private float GetMemoryUsage() => (float)GC.GetTotalMemory(false) / (1024 * 1024 * 1024); // GB
        private float GetDeviceTemperature() => 45f; // Placeholder - would use native plugins
        private float GetBatteryLevel() => SystemInfo.batteryLevel;
        private float GetThermalPressure() => (GetDeviceTemperature() - 30f) / 60f;
        private float GetBatteryPressure() => 1.0f - batteryLevel;

        private float SmoothStep(float min, float max, float value)
        {
            float t = Mathf.Clamp01((value - min) / (max - min));
            return t * t * (3f - 2f * t);
        }
    }
}