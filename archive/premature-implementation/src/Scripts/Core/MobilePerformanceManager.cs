using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HiveAsteroids.Core
{
    /// <summary>
    /// Manages mobile performance optimization including adaptive quality and thermal management
    /// </summary>
    public class MobilePerformanceManager : MonoBehaviour
    {
        [Header("Performance Settings")]
        [SerializeField] private bool enableAdaptivePerformance = true;
        [SerializeField] private float targetFrameRate = 60f;
        [SerializeField] private float thermalThrottleThreshold = 0.8f;

        [Header("Quality Levels")]
        [SerializeField] private QualityLevel[] qualityLevels;

        private int currentQualityIndex = 1;
        private float frameTimeAccumulator;
        private int frameCount;
        private bool isThermalThrottling;

        private UniversalRenderPipelineAsset urpAsset;

        [System.Serializable]
        public struct QualityLevel
        {
            public string name;
            public float renderScale;
            public int shadowDistance;
            public ShadowResolution shadowResolution;
            public bool enablePostProcessing;
            public int particleQuality;
        }

        private void Awake()
        {
            urpAsset = GraphicsSettings.renderPipelineAsset as UniversalRenderPipelineAsset;
            Application.targetFrameRate = (int)targetFrameRate;

            // Initialize with medium quality
            if (qualityLevels.Length > 0)
                ApplyQualityLevel(currentQualityIndex);
        }

        private void Update()
        {
            if (!enableAdaptivePerformance) return;

            MonitorPerformance();
            CheckThermalState();
            AdaptQuality();
        }

        private void MonitorPerformance()
        {
            frameTimeAccumulator += Time.unscaledDeltaTime;
            frameCount++;

            if (frameTimeAccumulator >= 1f)
            {
                float averageFPS = frameCount / frameTimeAccumulator;

                // Adjust quality based on performance
                if (averageFPS < targetFrameRate * 0.8f && currentQualityIndex > 0)
                {
                    DecreaseQuality();
                }
                else if (averageFPS > targetFrameRate * 0.95f && currentQualityIndex < qualityLevels.Length - 1)
                {
                    IncreaseQuality();
                }

                frameTimeAccumulator = 0f;
                frameCount = 0;
            }
        }

        private void CheckThermalState()
        {
            #if UNITY_ANDROID && !UNITY_EDITOR
            // Android thermal checking
            using (var thermalClass = new AndroidJavaClass("android.os.PowerManager"))
            {
                var thermalStatus = thermalClass.CallStatic<int>("getCurrentThermalStatus");
                isThermalThrottling = thermalStatus > 2; // THERMAL_STATUS_MODERATE
            }
            #elif UNITY_IOS && !UNITY_EDITOR
            // iOS thermal checking would require native plugin
            isThermalThrottling = false;
            #endif

            if (isThermalThrottling && currentQualityIndex > 0)
            {
                DecreaseQuality();
            }
        }

        private void AdaptQuality()
        {
            // Additional adaptive logic based on device capabilities
            if (SystemInfo.systemMemorySize < 3000 && currentQualityIndex > 1)
            {
                currentQualityIndex = 1; // Force medium quality on low-memory devices
                ApplyQualityLevel(currentQualityIndex);
            }
        }

        private void IncreaseQuality()
        {
            if (currentQualityIndex < qualityLevels.Length - 1)
            {
                currentQualityIndex++;
                ApplyQualityLevel(currentQualityIndex);
            }
        }

        private void DecreaseQuality()
        {
            if (currentQualityIndex > 0)
            {
                currentQualityIndex--;
                ApplyQualityLevel(currentQualityIndex);
            }
        }

        private void ApplyQualityLevel(int index)
        {
            if (index < 0 || index >= qualityLevels.Length || urpAsset == null) return;

            var quality = qualityLevels[index];

            // Apply URP settings
            urpAsset.renderScale = quality.renderScale;
            urpAsset.shadowDistance = quality.shadowDistance;
            urpAsset.mainLightShadowmapResolution = quality.shadowResolution;

            // Apply Unity quality settings
            QualitySettings.shadows = quality.shadowResolution != ShadowResolution.VeryHigh ?
                ShadowQuality.HardOnly : ShadowQuality.All;

            Debug.Log($"[MobilePerformance] Applied quality level: {quality.name}");
        }

        public void SetQualityLevel(int index)
        {
            currentQualityIndex = Mathf.Clamp(index, 0, qualityLevels.Length - 1);
            ApplyQualityLevel(currentQualityIndex);
        }

        public string GetCurrentQualityName()
        {
            return currentQualityIndex < qualityLevels.Length ?
                qualityLevels[currentQualityIndex].name : "Unknown";
        }
    }
}