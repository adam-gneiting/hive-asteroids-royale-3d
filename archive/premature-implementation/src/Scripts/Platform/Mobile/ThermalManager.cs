using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Platform.Mobile
{
    /// <summary>
    /// Manages thermal state monitoring and performance throttling
    /// </summary>
    public class ThermalManager : MonoBehaviour
    {
        [Header("Thermal Monitoring")]
        [SerializeField] private bool enableThermalMonitoring = true;
        [SerializeField] private float monitoringInterval = 1.0f;
        [SerializeField] private int thermalHistorySize = 60;
        
        [Header("Thermal Thresholds")]
        [SerializeField] private ThermalThresholds thresholds;
        
        [Header("Performance Adaptation")]
        [SerializeField] private bool enableAutomaticAdaptation = true;
        [SerializeField] private float adaptationDelay = 2.0f;
        [SerializeField] private PerformanceReduction[] performanceReductions;
        
        [Header("CPU/GPU Throttling")]
        [SerializeField] private bool enableCPUThrottling = true;
        [SerializeField] private bool enableGPUThrottling = true;
        [SerializeField] private float throttlingRecoveryTime = 5.0f;
        
        // Thermal state tracking
        private Queue<ThermalReading> thermalHistory;
        private ThermalState currentThermalState;
        private ThermalState previousThermalState;
        private float lastStateChangeTime;
        private bool isThrottling;
        private float throttlingStartTime;
        
        // Performance monitoring
        private float baselineFrameRate;
        private int originalQualityLevel;
        private Dictionary<string, object> originalSettings;
        
        // Events
        public static event Action<ThermalState> OnThermalStateChanged;
        public static event Action<ThermalReading> OnThermalReadingUpdated;
        public static event Action<bool> OnThrottlingStateChanged;
        public static event Action<float> OnPerformanceReduced;
        
        public enum ThermalState
        {
            Nominal,
            Fair,
            Serious,
            Critical
        }
        
        [Serializable]
        public class ThermalThresholds
        {
            [Range(0f, 1f)] public float fairThreshold = 0.33f;
            [Range(0f, 1f)] public float seriousThreshold = 0.66f;
            [Range(0f, 1f)] public float criticalThreshold = 0.9f;
            [Range(0f, 100f)] public float temperatureThresholdCelsius = 85f;
            [Range(0f, 100f)] public float cpuUsageThreshold = 80f;
            [Range(0f, 100f)] public float gpuUsageThreshold = 90f;
        }
        
        [Serializable]
        public class PerformanceReduction
        {
            public ThermalState thermalState;
            [Range(0f, 1f)] public float qualityReduction = 0.2f;
            [Range(0f, 1f)] public float frameRateReduction = 0.1f;
            [Range(0f, 1f)] public float renderScaleReduction = 0.1f;
            public bool disablePostProcessing = false;
            public bool disableParticles = false;
            public bool disableShadows = false;
            public bool reduceLOD = false;
        }
        
        [Serializable]
        public class ThermalReading
        {
            public float timestamp;
            public float thermalValue;
            public float cpuTemperature;
            public float gpuTemperature;
            public float batteryTemperature;
            public float cpuUsage;
            public float gpuUsage;
            public float frameRate;
            public ThermalState state;
        }
        
        void Awake()
        {
            thermalHistory = new Queue<ThermalReading>();
            originalSettings = new Dictionary<string, object>();
            InitializeThresholds();
        }
        
        void Start()
        {
            if (enableThermalMonitoring)
            {
                StartThermalMonitoring();
            }
            
            // Store baseline performance metrics
            baselineFrameRate = Application.targetFrameRate > 0 ? Application.targetFrameRate : 60f;
            originalQualityLevel = QualitySettings.GetQualityLevel();
            StoreOriginalSettings();
        }
        
        void OnDestroy()
        {
            StopThermalMonitoring();
        }
        
        private void InitializeThresholds()
        {
            if (thresholds == null)
            {
                thresholds = new ThermalThresholds();
            }
        }
        
        private void StoreOriginalSettings()
        {
            originalSettings["targetFrameRate"] = Application.targetFrameRate;
            originalSettings["vSyncCount"] = QualitySettings.vSyncCount;
            originalSettings["qualityLevel"] = QualitySettings.GetQualityLevel();
            originalSettings["pixelLightCount"] = QualitySettings.pixelLightCount;
            originalSettings["shadowDistance"] = QualitySettings.shadowDistance;
            originalSettings["lodBias"] = QualitySettings.lodBias;
        }
        
        public void StartThermalMonitoring()
        {
            if (!enableThermalMonitoring) return;
            
            InvokeRepeating(nameof(UpdateThermalReading), 0f, monitoringInterval);
            Debug.Log("Thermal monitoring started");
        }
        
        public void StopThermalMonitoring()
        {
            CancelInvoke(nameof(UpdateThermalReading));
            Debug.Log("Thermal monitoring stopped");
        }
        
        private void UpdateThermalReading()
        {
            var reading = GetCurrentThermalReading();
            
            // Add to history
            thermalHistory.Enqueue(reading);
            if (thermalHistory.Count > thermalHistorySize)
            {
                thermalHistory.Dequeue();
            }
            
            // Update thermal state
            var newThermalState = DetermineThermalState(reading);
            if (newThermalState != currentThermalState)
            {
                previousThermalState = currentThermalState;
                currentThermalState = newThermalState;
                lastStateChangeTime = Time.time;
                
                OnThermalStateChanged?.Invoke(currentThermalState);
                
                if (enableAutomaticAdaptation)
                {
                    StartCoroutine(AdaptPerformanceWithDelay());
                }
            }
            
            OnThermalReadingUpdated?.Invoke(reading);
        }
        
        private ThermalReading GetCurrentThermalReading()
        {
            var reading = new ThermalReading
            {
                timestamp = Time.time,
                frameRate = GetCurrentFrameRate()
            };
            
#if UNITY_IOS && !UNITY_EDITOR
            GetIOSThermalData(ref reading);
#elif UNITY_ANDROID && !UNITY_EDITOR
            GetAndroidThermalData(ref reading);
#else
            // Editor simulation
            GetSimulatedThermalData(ref reading);
#endif
            
            return reading;
        }
        
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float _getIOSThermalState();
        
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float _getCPUTemperature();
        
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float _getCPUUsage();
        
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern float _getBatteryTemperature();
        
        private void GetIOSThermalData(ref ThermalReading reading)
        {
            reading.thermalValue = _getIOSThermalState();
            reading.cpuTemperature = _getCPUTemperature();
            reading.cpuUsage = _getCPUUsage();
            reading.batteryTemperature = _getBatteryTemperature();
            reading.gpuTemperature = reading.cpuTemperature; // iOS doesn't separate GPU temp
            reading.gpuUsage = EstimateGPUUsage();
        }
#endif
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private void GetAndroidThermalData(ref ThermalReading reading)
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    // Get thermal service if available (API 29+)
                    var thermalService = GetAndroidThermalService(currentActivity);
                    if (thermalService != null)
                    {
                        reading.thermalValue = GetAndroidThermalState(thermalService);
                    }
                    
                    // Get CPU temperature from thermal zones
                    reading.cpuTemperature = GetAndroidCPUTemperature();
                    reading.gpuTemperature = GetAndroidGPUTemperature();
                    reading.batteryTemperature = GetAndroidBatteryTemperature(currentActivity);
                    
                    // Estimate CPU/GPU usage
                    reading.cpuUsage = GetAndroidCPUUsage();
                    reading.gpuUsage = EstimateGPUUsage();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Failed to get Android thermal data: {e.Message}");
                GetSimulatedThermalData(ref reading);
            }
        }
        
        private AndroidJavaObject GetAndroidThermalService(AndroidJavaObject activity)
        {
            try
            {
                using (AndroidJavaClass contextClass = new AndroidJavaClass("android.content.Context"))
                {
                    string thermalService = "thermal";
                    return activity.Call<AndroidJavaObject>("getSystemService", thermalService);
                }
            }
            catch
            {
                return null;
            }
        }
        
        private float GetAndroidThermalState(AndroidJavaObject thermalService)
        {
            try
            {
                int thermalStatus = thermalService.Call<int>("getCurrentThermalStatus");
                return thermalStatus / 6.0f; // Android thermal status ranges from 0-6
            }
            catch
            {
                return 0f;
            }
        }
        
        private float GetAndroidCPUTemperature()
        {
            // Read from thermal zone files
            try
            {
                string[] thermalPaths = {
                    "/sys/class/thermal/thermal_zone0/temp",
                    "/sys/class/thermal/thermal_zone1/temp",
                    "/sys/devices/virtual/thermal/thermal_zone0/temp"
                };
                
                foreach (string path in thermalPaths)
                {
                    if (System.IO.File.Exists(path))
                    {
                        string tempStr = System.IO.File.ReadAllText(path).Trim();
                        if (float.TryParse(tempStr, out float temp))
                        {
                            return temp > 1000 ? temp / 1000f : temp; // Convert millidegrees to degrees
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Failed to read CPU temperature: {e.Message}");
            }
            
            return 0f;
        }
        
        private float GetAndroidGPUTemperature()
        {
            // GPU temperature is often not directly available on Android
            // Estimate based on CPU temperature and GPU usage
            float cpuTemp = GetAndroidCPUTemperature();
            float gpuUsage = EstimateGPUUsage();
            return cpuTemp + (gpuUsage * 0.1f); // Rough estimation
        }
        
        private float GetAndroidBatteryTemperature(AndroidJavaObject activity)
        {
            try
            {
                using (AndroidJavaObject batteryManager = activity.Call<AndroidJavaObject>("getSystemService", "batterymanager"))
                {
                    int temp = batteryManager.Call<int>("getIntProperty", 4); // BATTERY_PROPERTY_TEMPERATURE
                    return temp / 10.0f; // Convert from decidegrees to degrees
                }
            }
            catch
            {
                return 0f;
            }
        }
        
        private float GetAndroidCPUUsage()
        {
            // CPU usage estimation - would need native implementation for accuracy
            return Mathf.Clamp01(1.0f - (Time.deltaTime * 60f)) * 100f;
        }
#endif
        
        private void GetSimulatedThermalData(ref ThermalReading reading)
        {
            // Simulate thermal data in editor
            float frameRateRatio = reading.frameRate / baselineFrameRate;
            reading.thermalValue = Mathf.Clamp01(1.0f - frameRateRatio);
            reading.cpuTemperature = 40f + (reading.thermalValue * 40f);
            reading.gpuTemperature = 45f + (reading.thermalValue * 35f);
            reading.batteryTemperature = 35f + (reading.thermalValue * 20f);
            reading.cpuUsage = reading.thermalValue * 100f;
            reading.gpuUsage = EstimateGPUUsage();
        }
        
        private float EstimateGPUUsage()
        {
            // Estimate GPU usage based on render statistics
            float drawCalls = UnityEngine.Rendering.RenderPipelineManager.currentPipeline != null ? 
                             100f : 50f; // Simplified estimation
            float vertexCount = 1000f; // Would need actual render stats
            
            return Mathf.Clamp01((drawCalls / 500f + vertexCount / 50000f) * 0.5f) * 100f;
        }
        
        private float GetCurrentFrameRate()
        {
            return 1.0f / Time.smoothDeltaTime;
        }
        
        private ThermalState DetermineThermalState(ThermalReading reading)
        {
            float maxValue = Mathf.Max(
                reading.thermalValue,
                reading.cpuTemperature / 100f,
                reading.cpuUsage / 100f
            );
            
            if (maxValue >= thresholds.criticalThreshold) return ThermalState.Critical;
            if (maxValue >= thresholds.seriousThreshold) return ThermalState.Serious;
            if (maxValue >= thresholds.fairThreshold) return ThermalState.Fair;
            return ThermalState.Nominal;
        }
        
        private IEnumerator AdaptPerformanceWithDelay()
        {
            yield return new WaitForSeconds(adaptationDelay);
            AdaptPerformance(currentThermalState);
        }
        
        private void AdaptPerformance(ThermalState state)
        {
            var reduction = Array.Find(performanceReductions, r => r.thermalState == state);
            if (reduction == null && state != ThermalState.Nominal)
            {
                // Create default reduction if not configured
                reduction = CreateDefaultReduction(state);
            }
            
            if (state == ThermalState.Nominal)
            {
                RestoreOriginalPerformance();
            }
            else
            {
                ApplyPerformanceReduction(reduction);
            }
        }
        
        private PerformanceReduction CreateDefaultReduction(ThermalState state)
        {
            return state switch
            {
                ThermalState.Fair => new PerformanceReduction
                {
                    thermalState = state,
                    qualityReduction = 0.1f,
                    frameRateReduction = 0.05f,
                    renderScaleReduction = 0.05f
                },
                ThermalState.Serious => new PerformanceReduction
                {
                    thermalState = state,
                    qualityReduction = 0.3f,
                    frameRateReduction = 0.2f,
                    renderScaleReduction = 0.2f,
                    disablePostProcessing = true
                },
                ThermalState.Critical => new PerformanceReduction
                {
                    thermalState = state,
                    qualityReduction = 0.5f,
                    frameRateReduction = 0.5f,
                    renderScaleReduction = 0.4f,
                    disablePostProcessing = true,
                    disableParticles = true,
                    disableShadows = true,
                    reduceLOD = true
                },
                _ => null
            };
        }
        
        private void ApplyPerformanceReduction(PerformanceReduction reduction)
        {
            if (reduction == null) return;
            
            isThrottling = true;
            throttlingStartTime = Time.time;
            
            // Reduce frame rate
            if (reduction.frameRateReduction > 0)
            {
                int targetFrameRate = Mathf.RoundToInt(baselineFrameRate * (1f - reduction.frameRateReduction));
                Application.targetFrameRate = Mathf.Max(targetFrameRate, 15); // Minimum 15 FPS
            }
            
            // Reduce quality level
            if (reduction.qualityReduction > 0)
            {
                int currentLevel = QualitySettings.GetQualityLevel();
                int reductionSteps = Mathf.RoundToInt(reduction.qualityReduction * QualitySettings.names.Length);
                int newLevel = Mathf.Max(0, currentLevel - reductionSteps);
                QualitySettings.SetQualityLevel(newLevel, true);
            }
            
            // Apply specific reductions
            if (reduction.disablePostProcessing)
            {
                // Disable post-processing (would need integration with render pipeline)
            }
            
            if (reduction.disableParticles)
            {
                QualitySettings.particleRaycastBudget = 0;
            }
            
            if (reduction.disableShadows)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
            }
            
            if (reduction.reduceLOD)
            {
                QualitySettings.lodBias = 0.5f;
            }
            
            OnThrottlingStateChanged?.Invoke(true);
            OnPerformanceReduced?.Invoke(reduction.qualityReduction);
            
            Debug.Log($"Performance reduced for thermal state: {reduction.thermalState}");
        }
        
        private void RestoreOriginalPerformance()
        {
            if (!isThrottling) return;
            
            // Wait for thermal recovery period
            if (Time.time - throttlingStartTime < throttlingRecoveryTime) return;
            
            isThrottling = false;
            
            // Restore original settings
            if (originalSettings.ContainsKey("targetFrameRate"))
            {
                Application.targetFrameRate = (int)originalSettings["targetFrameRate"];
            }
            
            if (originalSettings.ContainsKey("qualityLevel"))
            {
                QualitySettings.SetQualityLevel((int)originalSettings["qualityLevel"], true);
            }
            
            if (originalSettings.ContainsKey("pixelLightCount"))
            {
                QualitySettings.pixelLightCount = (int)originalSettings["pixelLightCount"];
            }
            
            if (originalSettings.ContainsKey("shadowDistance"))
            {
                QualitySettings.shadowDistance = (float)originalSettings["shadowDistance"];
            }
            
            if (originalSettings.ContainsKey("lodBias"))
            {
                QualitySettings.lodBias = (float)originalSettings["lodBias"];
            }
            
            OnThrottlingStateChanged?.Invoke(false);
            
            Debug.Log("Performance restored to original settings");
        }
        
        // Public API
        public ThermalState GetCurrentThermalState()
        {
            return currentThermalState;
        }
        
        public ThermalReading GetLatestReading()
        {
            return thermalHistory.Count > 0 ? 
                   System.Linq.Enumerable.Last(thermalHistory) : 
                   new ThermalReading();
        }
        
        public ThermalReading[] GetThermalHistory()
        {
            return thermalHistory.ToArray();
        }
        
        public bool IsThrottling()
        {
            return isThrottling;
        }
        
        public float GetThrottlingDuration()
        {
            return isThrottling ? Time.time - throttlingStartTime : 0f;
        }
        
        public void SetThermalThresholds(ThermalThresholds newThresholds)
        {
            thresholds = newThresholds;
        }
        
        public void ForcePerformanceReduction(ThermalState state)
        {
            AdaptPerformance(state);
        }
        
        public void ForcePerformanceRestore()
        {
            RestoreOriginalPerformance();
        }
        
        public Dictionary<string, float> GetCurrentMetrics()
        {
            var reading = GetLatestReading();
            return new Dictionary<string, float>
            {
                ["thermalValue"] = reading.thermalValue,
                ["cpuTemperature"] = reading.cpuTemperature,
                ["gpuTemperature"] = reading.gpuTemperature,
                ["batteryTemperature"] = reading.batteryTemperature,
                ["cpuUsage"] = reading.cpuUsage,
                ["gpuUsage"] = reading.gpuUsage,
                ["frameRate"] = reading.frameRate,
                ["thermalState"] = (float)reading.state
            };
        }
    }
}