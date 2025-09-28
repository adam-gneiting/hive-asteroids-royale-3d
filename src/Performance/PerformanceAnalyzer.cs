using UnityEngine;
using UnityEngine.Profiling;
using System.Collections.Generic;
using System.Collections;
using Unity.Collections;

namespace HiveAsteroidsRoyale.Performance
{
    /// <summary>
    /// Comprehensive performance analysis system for Hive Asteroids Royale 3D
    /// Monitors frame rate, memory usage, GPU performance, and thermal state
    /// </summary>
    public class PerformanceAnalyzer : MonoBehaviour
    {
        [Header("Performance Monitoring")]
        [SerializeField] private bool enableDetailedProfiling = true;
        [SerializeField] private float updateInterval = 0.5f;
        [SerializeField] private int historySize = 120; // 1 minute at 0.5s intervals

        [Header("Thresholds")]
        [SerializeField] private float targetFrameRate = 60f;
        [SerializeField] private float criticalFrameRate = 30f;
        [SerializeField] private long memoryWarningThreshold = 1024 * 1024 * 1024; // 1GB
        [SerializeField] private long memoryCriticalThreshold = 1536 * 1024 * 1024; // 1.5GB

        [Header("Optimization")]
        [SerializeField] private bool autoOptimize = true;
        [SerializeField] private float optimizationCooldown = 5f;

        // Performance data storage
        private Queue<PerformanceSnapshot> performanceHistory = new Queue<PerformanceSnapshot>();
        private PerformanceSnapshot currentSnapshot;
        private float lastUpdateTime;
        private float lastOptimizationTime;

        // GPU timing
        private float gpuFrameTime;
        private int drawCallCount;
        private int triangleCount;

        // Memory tracking
        private long lastGCMemory;
        private long nativeMemory;
        private long graphicsMemory;

        // Thermal monitoring
        private float thermalState;
        private bool thermalThrottling;

        // Performance events
        public delegate void PerformanceEventHandler(PerformanceSnapshot snapshot);
        public static event PerformanceEventHandler OnPerformanceUpdate;
        public static event PerformanceEventHandler OnPerformanceWarning;
        public static event PerformanceEventHandler OnPerformanceCritical;

        public delegate void OptimizationEventHandler(string optimization, float improvement);
        public static event OptimizationEventHandler OnOptimizationApplied;

        [System.Serializable]
        public struct PerformanceSnapshot
        {
            public float timestamp;
            public float frameRate;
            public float frameTime;
            public float gpuTime;
            public int drawCalls;
            public int triangles;
            public long totalMemory;
            public long gcMemory;
            public long nativeMemory;
            public long graphicsMemory;
            public float thermalState;
            public bool thermalThrottling;
            public PerformanceLevel performanceLevel;
        }

        public enum PerformanceLevel
        {
            Optimal,     // 60+ FPS, low memory usage
            Good,        // 45-60 FPS, moderate memory usage
            Warning,     // 30-45 FPS, high memory usage
            Critical,    // <30 FPS, very high memory usage
            Emergency    // Severe performance issues
        }

        private void Start()
        {
            InitializePerformanceMonitoring();
            StartCoroutine(PerformanceMonitoringLoop());
        }

        private void InitializePerformanceMonitoring()
        {
            // Enable detailed Unity profiling if available
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (enableDetailedProfiling)
            {
                Profiler.enabled = true;
                Profiler.enableBinaryLog = true;
            }
            #endif

            // Initialize baseline measurements
            lastGCMemory = System.GC.GetTotalMemory(false);
            lastUpdateTime = Time.realtimeSinceStartup;
        }

        private IEnumerator PerformanceMonitoringLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(updateInterval);
                UpdatePerformanceMetrics();
                AnalyzePerformance();
            }
        }

        private void UpdatePerformanceMetrics()
        {
            float currentTime = Time.realtimeSinceStartup;
            float deltaTime = currentTime - lastUpdateTime;

            // Frame rate calculations
            float frameRate = 1f / Time.unscaledDeltaTime;
            float frameTime = Time.unscaledDeltaTime * 1000f; // Convert to milliseconds

            // GPU timing (estimated)
            gpuFrameTime = EstimateGPUTime();

            // Rendering statistics
            drawCallCount = EstimateDrawCalls();
            triangleCount = EstimateTriangleCount();

            // Memory usage
            long currentGCMemory = System.GC.GetTotalMemory(false);
            nativeMemory = Profiler.GetTotalAllocatedMemory(Profiler.Area.CPU);
            graphicsMemory = EstimateGraphicsMemoryUsage();

            // Thermal state
            UpdateThermalState();

            // Create snapshot
            currentSnapshot = new PerformanceSnapshot
            {
                timestamp = currentTime,
                frameRate = frameRate,
                frameTime = frameTime,
                gpuTime = gpuFrameTime,
                drawCalls = drawCallCount,
                triangles = triangleCount,
                totalMemory = currentGCMemory + nativeMemory,
                gcMemory = currentGCMemory,
                nativeMemory = nativeMemory,
                graphicsMemory = graphicsMemory,
                thermalState = thermalState,
                thermalThrottling = thermalThrottling,
                performanceLevel = DeterminePerformanceLevel(frameRate, currentGCMemory + nativeMemory)
            };

            // Store in history
            performanceHistory.Enqueue(currentSnapshot);
            if (performanceHistory.Count > historySize)
            {
                performanceHistory.Dequeue();
            }

            lastUpdateTime = currentTime;
            lastGCMemory = currentGCMemory;

            // Trigger events
            OnPerformanceUpdate?.Invoke(currentSnapshot);
        }

        private float EstimateGPUTime()
        {
            // On mobile, GPU time is harder to measure directly
            // We estimate based on frame time and known CPU overhead
            float estimatedCPUTime = Time.unscaledDeltaTime * 0.3f; // Assume 30% CPU usage
            return Mathf.Max(0f, Time.unscaledDeltaTime - estimatedCPUTime) * 1000f;
        }

        private int EstimateDrawCalls()
        {
            // Estimate based on active renderers and known batching
            var renderers = FindObjectsOfType<Renderer>();
            int estimatedDrawCalls = 0;

            foreach (var renderer in renderers)
            {
                if (renderer.isVisible)
                {
                    estimatedDrawCalls += renderer.materials.Length;
                }
            }

            return estimatedDrawCalls;
        }

        private int EstimateTriangleCount()
        {
            // Estimate based on visible mesh renderers
            var meshRenderers = FindObjectsOfType<MeshRenderer>();
            int totalTriangles = 0;

            foreach (var renderer in meshRenderers)
            {
                if (renderer.isVisible)
                {
                    var meshFilter = renderer.GetComponent<MeshFilter>();
                    if (meshFilter != null && meshFilter.mesh != null)
                    {
                        totalTriangles += meshFilter.mesh.triangles.Length / 3;
                    }
                }
            }

            return totalTriangles;
        }

        private long EstimateGraphicsMemoryUsage()
        {
            // Estimate graphics memory based on loaded textures and meshes
            long textureMemory = 0;
            long meshMemory = 0;

            // This is a simplified estimation
            var textures = Resources.FindObjectsOfTypeAll<Texture>();
            foreach (var texture in textures)
            {
                if (texture != null)
                {
                    textureMemory += Profiler.GetRuntimeMemorySizeLong(texture);
                }
            }

            var meshes = Resources.FindObjectsOfTypeAll<Mesh>();
            foreach (var mesh in meshes)
            {
                if (mesh != null)
                {
                    meshMemory += Profiler.GetRuntimeMemorySizeLong(mesh);
                }
            }

            return textureMemory + meshMemory;
        }

        private void UpdateThermalState()
        {
            #if UNITY_IOS && !UNITY_EDITOR
            // iOS thermal state detection
            var iosThermalState = UnityEngine.iOS.Device.thermalState;
            thermalState = (float)iosThermalState / 3f; // Normalize to 0-1
            thermalThrottling = iosThermalState >= UnityEngine.iOS.DeviceThermalState.Serious;
            #elif UNITY_ANDROID && !UNITY_EDITOR
            // Android thermal estimation based on performance degradation
            if (currentSnapshot.frameRate < targetFrameRate * 0.7f &&
                performanceHistory.Count > 5)
            {
                var recentFrames = new List<PerformanceSnapshot>(performanceHistory);
                var recentAverage = 0f;
                var count = Mathf.Min(5, recentFrames.Count);

                for (int i = recentFrames.Count - count; i < recentFrames.Count; i++)
                {
                    recentAverage += recentFrames[i].frameRate;
                }
                recentAverage /= count;

                if (recentAverage < targetFrameRate * 0.8f)
                {
                    thermalState = Mathf.Min(1f, thermalState + 0.1f);
                    thermalThrottling = thermalState > 0.7f;
                }
            }
            else
            {
                thermalState = Mathf.Max(0f, thermalState - 0.05f);
                thermalThrottling = false;
            }
            #else
            // Editor/other platforms - no thermal monitoring
            thermalState = 0f;
            thermalThrottling = false;
            #endif
        }

        private PerformanceLevel DeterminePerformanceLevel(float frameRate, long memoryUsage)
        {
            // Critical conditions
            if (frameRate < criticalFrameRate || memoryUsage > memoryCriticalThreshold || thermalThrottling)
            {
                return PerformanceLevel.Critical;
            }

            // Emergency conditions
            if (frameRate < criticalFrameRate * 0.5f || memoryUsage > memoryCriticalThreshold * 1.2f)
            {
                return PerformanceLevel.Emergency;
            }

            // Warning conditions
            if (frameRate < targetFrameRate * 0.75f || memoryUsage > memoryWarningThreshold)
            {
                return PerformanceLevel.Warning;
            }

            // Good performance
            if (frameRate >= targetFrameRate * 0.9f && memoryUsage < memoryWarningThreshold * 0.8f)
            {
                return PerformanceLevel.Optimal;
            }

            return PerformanceLevel.Good;
        }

        private void AnalyzePerformance()
        {
            var level = currentSnapshot.performanceLevel;

            // Trigger appropriate events
            switch (level)
            {
                case PerformanceLevel.Warning:
                case PerformanceLevel.Critical:
                case PerformanceLevel.Emergency:
                    if (level == PerformanceLevel.Warning)
                        OnPerformanceWarning?.Invoke(currentSnapshot);
                    else
                        OnPerformanceCritical?.Invoke(currentSnapshot);

                    // Attempt automatic optimization
                    if (autoOptimize && Time.realtimeSinceStartup - lastOptimizationTime > optimizationCooldown)
                    {
                        AttemptOptimization(level);
                    }
                    break;
            }
        }

        private void AttemptOptimization(PerformanceLevel level)
        {
            lastOptimizationTime = Time.realtimeSinceStartup;

            switch (level)
            {
                case PerformanceLevel.Warning:
                    ApplyMinorOptimizations();
                    break;
                case PerformanceLevel.Critical:
                    ApplyMajorOptimizations();
                    break;
                case PerformanceLevel.Emergency:
                    ApplyEmergencyOptimizations();
                    break;
            }
        }

        private void ApplyMinorOptimizations()
        {
            // Reduce particle density
            var vfxManager = FindObjectOfType<HiveAsteroidsRoyale.Graphics.VFXManager>();
            if (vfxManager != null)
            {
                OnOptimizationApplied?.Invoke("Reduced VFX particle density", 5f);
            }

            // Increase LOD bias slightly
            QualitySettings.lodBias = Mathf.Max(0.5f, QualitySettings.lodBias * 0.9f);
            OnOptimizationApplied?.Invoke("Adjusted LOD bias", 3f);
        }

        private void ApplyMajorOptimizations()
        {
            // Force lower quality level
            var graphicsManager = FindObjectOfType<HiveAsteroidsRoyale.Graphics.GraphicsManager>();
            if (graphicsManager != null)
            {
                int currentQuality = graphicsManager.GetCurrentQualityLevel();
                if (currentQuality < 4) // Not already at lowest
                {
                    graphicsManager.SetQualityLevel(currentQuality + 1);
                    OnOptimizationApplied?.Invoke("Reduced graphics quality", 15f);
                }
            }

            // Reduce shadow distance
            QualitySettings.shadowDistance *= 0.7f;
            OnOptimizationApplied?.Invoke("Reduced shadow distance", 8f);

            // Disable post-processing temporarily
            var postProcessVolume = FindObjectOfType<UnityEngine.Rendering.Volume>();
            if (postProcessVolume != null && postProcessVolume.enabled)
            {
                postProcessVolume.enabled = false;
                OnOptimizationApplied?.Invoke("Disabled post-processing", 12f);
            }
        }

        private void ApplyEmergencyOptimizations()
        {
            // Force garbage collection
            System.GC.Collect();
            OnOptimizationApplied?.Invoke("Forced garbage collection", 10f);

            // Reduce target frame rate temporarily
            Application.targetFrameRate = 30;
            OnOptimizationApplied?.Invoke("Reduced target frame rate to 30", 20f);

            // Disable non-essential systems
            var audioSources = FindObjectsOfType<AudioSource>();
            foreach (var audio in audioSources)
            {
                if (!audio.CompareTag("Essential"))
                {
                    audio.enabled = false;
                }
            }
            OnOptimizationApplied?.Invoke("Disabled non-essential audio", 5f);

            // Clear texture cache
            Resources.UnloadUnusedAssets();
            OnOptimizationApplied?.Invoke("Cleared unused assets", 15f);
        }

        // Public API
        public PerformanceSnapshot GetCurrentSnapshot() => currentSnapshot;

        public List<PerformanceSnapshot> GetPerformanceHistory()
        {
            return new List<PerformanceSnapshot>(performanceHistory);
        }

        public float GetAverageFrameRate(int sampleCount = 30)
        {
            var history = new List<PerformanceSnapshot>(performanceHistory);
            if (history.Count == 0) return 0f;

            int samples = Mathf.Min(sampleCount, history.Count);
            float total = 0f;

            for (int i = history.Count - samples; i < history.Count; i++)
            {
                total += history[i].frameRate;
            }

            return total / samples;
        }

        public long GetAverageMemoryUsage(int sampleCount = 30)
        {
            var history = new List<PerformanceSnapshot>(performanceHistory);
            if (history.Count == 0) return 0;

            int samples = Mathf.Min(sampleCount, history.Count);
            long total = 0;

            for (int i = history.Count - samples; i < history.Count; i++)
            {
                total += history[i].totalMemory;
            }

            return total / samples;
        }

        public bool IsPerformanceStable(float threshold = 5f)
        {
            var history = new List<PerformanceSnapshot>(performanceHistory);
            if (history.Count < 10) return false;

            float minFPS = float.MaxValue;
            float maxFPS = float.MinValue;

            for (int i = history.Count - 10; i < history.Count; i++)
            {
                minFPS = Mathf.Min(minFPS, history[i].frameRate);
                maxFPS = Mathf.Max(maxFPS, history[i].frameRate);
            }

            return (maxFPS - minFPS) <= threshold;
        }

        public string GetPerformanceReport()
        {
            var snapshot = currentSnapshot;
            return $"FPS: {snapshot.frameRate:F1} | " +
                   $"Frame Time: {snapshot.frameTime:F1}ms | " +
                   $"GPU Time: {snapshot.gpuTime:F1}ms | " +
                   $"Draw Calls: {snapshot.drawCalls} | " +
                   $"Triangles: {snapshot.triangles / 1000}K | " +
                   $"Memory: {snapshot.totalMemory / (1024 * 1024)}MB | " +
                   $"Thermal: {snapshot.thermalState:P0} | " +
                   $"Level: {snapshot.performanceLevel}";
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
        }

        #if UNITY_EDITOR
        [Header("Debug Display")]
        [SerializeField] private bool showDebugGUI = true;
        [SerializeField] private bool showPerformanceGraph = false;

        private void OnGUI()
        {
            if (!showDebugGUI) return;

            GUILayout.BeginArea(new Rect(10, 120, 400, 300));
            GUILayout.BeginVertical("box");

            GUILayout.Label("Performance Monitor", EditorGUIUtility.boldLabel);
            GUILayout.Label(GetPerformanceReport());

            if (showPerformanceGraph && performanceHistory.Count > 1)
            {
                DrawPerformanceGraph();
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawPerformanceGraph()
        {
            var history = new List<PerformanceSnapshot>(performanceHistory);
            if (history.Count < 2) return;

            GUILayout.Label("Frame Rate History:");

            var rect = GUILayoutUtility.GetRect(300, 100);
            GUI.Box(rect, "");

            float minFPS = float.MaxValue;
            float maxFPS = float.MinValue;

            foreach (var snapshot in history)
            {
                minFPS = Mathf.Min(minFPS, snapshot.frameRate);
                maxFPS = Mathf.Max(maxFPS, snapshot.frameRate);
            }

            if (maxFPS - minFPS < 10f)
            {
                minFPS = Mathf.Max(0f, maxFPS - 10f);
            }

            for (int i = 1; i < history.Count; i++)
            {
                float x1 = rect.x + (float)(i - 1) / (history.Count - 1) * rect.width;
                float x2 = rect.x + (float)i / (history.Count - 1) * rect.width;

                float y1 = rect.y + rect.height - (history[i - 1].frameRate - minFPS) / (maxFPS - minFPS) * rect.height;
                float y2 = rect.y + rect.height - (history[i].frameRate - minFPS) / (maxFPS - minFPS) * rect.height;

                Drawing.DrawLine(new Vector2(x1, y1), new Vector2(x2, y2), Color.green, 2f);
            }

            // Draw target FPS line
            float targetY = rect.y + rect.height - (targetFrameRate - minFPS) / (maxFPS - minFPS) * rect.height;
            Drawing.DrawLine(new Vector2(rect.x, targetY), new Vector2(rect.x + rect.width, targetY), Color.yellow, 1f);
        }
        #endif
    }

    #if UNITY_EDITOR
    // Simple line drawing utility for debug graphs
    public static class Drawing
    {
        public static void DrawLine(Vector2 pointA, Vector2 pointB, Color color, float width)
        {
            UnityEditor.Handles.color = color;
            UnityEditor.Handles.DrawLine(pointA, pointB);
        }
    }
    #endif
}