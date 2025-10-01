using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace HiveAsteroids.AI.Systems
{
    /// <summary>
    /// Performance optimization system for AI processing
    /// Manages LOD, batching, caching, and mobile optimization
    /// </summary>
    public class PerformanceOptimizer : MonoBehaviour
    {
        [Header("Performance Settings")]
        [SerializeField] private int maxAIUpdatesPerFrame = 8;
        [SerializeField] private float aiUpdateInterval = 0.1f;
        [SerializeField] private bool enableLODSystem = true;
        [SerializeField] private bool enableBatchProcessing = true;

        [Header("LOD Configuration")]
        [SerializeField] private float highDetailDistance = 30f;
        [SerializeField] private float mediumDetailDistance = 60f;
        [SerializeField] private float lowDetailDistance = 100f;
        [SerializeField] private float cullingDistance = 150f;

        [Header("Mobile Optimization")]
        [SerializeField] private bool mobileOptimizationMode = false;
        [SerializeField] private int maxMobileAICount = 12;
        [SerializeField] private float mobileUpdateInterval = 0.2f;

        [Header("Memory Management")]
        [SerializeField] private bool enableObjectPooling = true;
        [SerializeField] private int initialPoolSize = 50;
        [SerializeField] private bool enableGarbageCollection = true;
        [SerializeField] private float gcInterval = 30f;

        [Header("Networking")]
        [SerializeField] private bool enableNetworkOptimization = true;
        [SerializeField] private float networkUpdateRate = 20f;
        [SerializeField] private bool compressNetworkData = true;

        // Core systems
        private AILevelOfDetail lodSystem;
        private BatchProcessor batchProcessor;
        private ObjectPoolManager poolManager;
        private NetworkOptimizer networkOptimizer;
        private PerformanceMonitor performanceMonitor;

        // AI management
        private readonly List<IAIAgent> registeredAgents = new List<IAIAgent>();
        private readonly Queue<IAIAgent> updateQueue = new Queue<IAIAgent>();
        private readonly Dictionary<IAIAgent, LODLevel> agentLODLevels = new Dictionary<IAIAgent, LODLevel>();

        // Performance tracking
        private float frameTime = 0f;
        private int aiUpdatesThisFrame = 0;
        private float lastGCTime = 0f;
        private readonly Dictionary<string, float> performanceMetrics = new Dictionary<string, float>();

        public enum LODLevel
        {
            HighDetail,     // Full AI processing
            MediumDetail,   // Reduced frequency
            LowDetail,      // Basic processing only
            Culled          // No processing
        }

        [Serializable]
        public struct PerformanceMetrics
        {
            public float averageFrameTime;
            public float aiProcessingTime;
            public int activeAICount;
            public float memoryUsage;
            public float cpuUsage;
            public int networkPacketsPerSecond;
        }

        private void Awake()
        {
            InitializeSystems();
            DetectPlatformOptimizations();
        }

        private void Start()
        {
            StartCoroutine(PerformanceMonitoringCoroutine());
            if (enableGarbageCollection)
            {
                StartCoroutine(GarbageCollectionCoroutine());
            }
        }

        private void Update()
        {
            frameTime = Time.unscaledDeltaTime;
            ProcessAIUpdates();
            UpdateLODSystem();
            UpdatePerformanceMetrics();
        }

        /// <summary>
        /// Initialize all optimization systems
        /// </summary>
        private void InitializeSystems()
        {
            lodSystem = new AILevelOfDetail(this);
            batchProcessor = new BatchProcessor(maxAIUpdatesPerFrame);

            if (enableObjectPooling)
            {
                poolManager = new ObjectPoolManager(initialPoolSize);
            }

            if (enableNetworkOptimization)
            {
                networkOptimizer = new NetworkOptimizer(networkUpdateRate, compressNetworkData);
            }

            performanceMonitor = new PerformanceMonitor();
        }

        /// <summary>
        /// Detect platform and apply appropriate optimizations
        /// </summary>
        private void DetectPlatformOptimizations()
        {
            // Mobile platform detection
            if (Application.isMobilePlatform)
            {
                mobileOptimizationMode = true;
                maxAIUpdatesPerFrame = Mathf.Min(maxAIUpdatesPerFrame, 4);
                aiUpdateInterval = Mathf.Max(aiUpdateInterval, mobileUpdateInterval);

                // Reduce LOD distances for mobile
                highDetailDistance *= 0.7f;
                mediumDetailDistance *= 0.7f;
                lowDetailDistance *= 0.7f;
                cullingDistance *= 0.7f;
            }

            // Low-end device detection
            if (SystemInfo.systemMemorySize < 3000) // Less than 3GB RAM
            {
                maxAIUpdatesPerFrame = Mathf.Min(maxAIUpdatesPerFrame, 3);
                enableBatchProcessing = true;
                enableObjectPooling = true;
            }

            // GPU-based optimizations
            if (SystemInfo.graphicsMemorySize < 1000) // Less than 1GB VRAM
            {
                cullingDistance *= 0.8f;
            }
        }

        /// <summary>
        /// Register AI agent for performance management
        /// </summary>
        public void RegisterAIAgent(IAIAgent agent)
        {
            if (!registeredAgents.Contains(agent))
            {
                registeredAgents.Add(agent);
                updateQueue.Enqueue(agent);
                agentLODLevels[agent] = LODLevel.HighDetail;

                // Enforce mobile AI limits
                if (mobileOptimizationMode && registeredAgents.Count > maxMobileAICount)
                {
                    CullExcessiveAI();
                }
            }
        }

        /// <summary>
        /// Unregister AI agent from performance management
        /// </summary>
        public void UnregisterAIAgent(IAIAgent agent)
        {
            registeredAgents.Remove(agent);
            agentLODLevels.Remove(agent);

            // Remove from update queue if present
            var tempQueue = new Queue<IAIAgent>();
            while (updateQueue.Count > 0)
            {
                var queuedAgent = updateQueue.Dequeue();
                if (queuedAgent != agent)
                {
                    tempQueue.Enqueue(queuedAgent);
                }
            }

            while (tempQueue.Count > 0)
            {
                updateQueue.Enqueue(tempQueue.Dequeue());
            }
        }

        /// <summary>
        /// Process AI updates with frame rate limiting
        /// </summary>
        private void ProcessAIUpdates()
        {
            aiUpdatesThisFrame = 0;
            float startTime = Time.realtimeSinceStartup;

            while (updateQueue.Count > 0 && aiUpdatesThisFrame < maxAIUpdatesPerFrame)
            {
                var agent = updateQueue.Dequeue();

                if (agent != null && registeredAgents.Contains(agent))
                {
                    var lodLevel = agentLODLevels[agent];

                    if (lodLevel != LODLevel.Culled && ShouldUpdateAgent(agent, lodLevel))
                    {
                        ProcessAgentUpdate(agent, lodLevel);
                        aiUpdatesThisFrame++;
                    }

                    // Re-queue for next update cycle
                    updateQueue.Enqueue(agent);
                }
            }

            float processingTime = (Time.realtimeSinceStartup - startTime) * 1000f;
            performanceMetrics["aiProcessingTime"] = processingTime;
        }

        /// <summary>
        /// Determine if agent should be updated based on LOD and timing
        /// </summary>
        private bool ShouldUpdateAgent(IAIAgent agent, LODLevel lodLevel)
        {
            float timeSinceLastUpdate = Time.time - agent.GetLastUpdateTime();

            switch (lodLevel)
            {
                case LODLevel.HighDetail:
                    return timeSinceLastUpdate >= aiUpdateInterval;
                case LODLevel.MediumDetail:
                    return timeSinceLastUpdate >= aiUpdateInterval * 2f;
                case LODLevel.LowDetail:
                    return timeSinceLastUpdate >= aiUpdateInterval * 4f;
                case LODLevel.Culled:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Process individual agent update based on LOD level
        /// </summary>
        private void ProcessAgentUpdate(IAIAgent agent, LODLevel lodLevel)
        {
            switch (lodLevel)
            {
                case LODLevel.HighDetail:
                    agent.FullUpdate();
                    break;
                case LODLevel.MediumDetail:
                    agent.ReducedUpdate();
                    break;
                case LODLevel.LowDetail:
                    agent.BasicUpdate();
                    break;
            }

            agent.SetLastUpdateTime(Time.time);
        }

        /// <summary>
        /// Update LOD system based on distance and performance
        /// </summary>
        private void UpdateLODSystem()
        {
            if (!enableLODSystem) return;

            var playerPosition = GetPlayerPosition();
            float currentFrameTime = Time.unscaledDeltaTime;
            bool performanceStress = currentFrameTime > (1f / 30f); // Below 30 FPS

            foreach (var agent in registeredAgents.ToList())
            {
                if (agent == null) continue;

                float distance = Vector3.Distance(agent.GetPosition(), playerPosition);
                LODLevel newLODLevel = CalculateLODLevel(distance, performanceStress);

                if (agentLODLevels[agent] != newLODLevel)
                {
                    agentLODLevels[agent] = newLODLevel;
                    agent.OnLODChanged(newLODLevel);
                }
            }
        }

        /// <summary>
        /// Calculate appropriate LOD level based on distance and performance
        /// </summary>
        private LODLevel CalculateLODLevel(float distance, bool performanceStress)
        {
            // Adjust distances based on performance stress
            float highDist = performanceStress ? highDetailDistance * 0.7f : highDetailDistance;
            float mediumDist = performanceStress ? mediumDetailDistance * 0.7f : mediumDetailDistance;
            float lowDist = performanceStress ? lowDetailDistance * 0.7f : lowDetailDistance;
            float cullDist = performanceStress ? cullingDistance * 0.7f : cullingDistance;

            if (distance <= highDist)
                return LODLevel.HighDetail;
            else if (distance <= mediumDist)
                return LODLevel.MediumDetail;
            else if (distance <= lowDist)
                return LODLevel.LowDetail;
            else if (distance <= cullDist)
                return LODLevel.Culled;
            else
                return LODLevel.Culled;
        }

        /// <summary>
        /// Cull excessive AI agents on mobile platforms
        /// </summary>
        private void CullExcessiveAI()
        {
            if (registeredAgents.Count <= maxMobileAICount) return;

            var playerPosition = GetPlayerPosition();
            var agentsByDistance = registeredAgents
                .OrderByDescending(agent => Vector3.Distance(agent.GetPosition(), playerPosition))
                .ToList();

            // Cull furthest agents
            for (int i = maxMobileAICount; i < agentsByDistance.Count; i++)
            {
                var agent = agentsByDistance[i];
                agentLODLevels[agent] = LODLevel.Culled;
                agent.OnCulled();
            }
        }

        /// <summary>
        /// Update performance metrics for monitoring
        /// </summary>
        private void UpdatePerformanceMetrics()
        {
            performanceMetrics["frameTime"] = frameTime * 1000f; // Convert to milliseconds
            performanceMetrics["activeAICount"] = registeredAgents.Count(agent => agentLODLevels[agent] != LODLevel.Culled);
            performanceMetrics["memoryUsage"] = Profiler.GetTotalAllocatedMemory(false) / (1024f * 1024f); // MB
            performanceMetrics["totalRegisteredAI"] = registeredAgents.Count;
        }

        /// <summary>
        /// Performance monitoring coroutine
        /// </summary>
        private IEnumerator PerformanceMonitoringCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);

                // Adaptive optimization based on performance
                float averageFrameTime = performanceMetrics.ContainsKey("frameTime") ? performanceMetrics["frameTime"] : 16.67f;

                if (averageFrameTime > 33.33f) // Below 30 FPS
                {
                    ApplyPerformanceOptimizations();
                }
                else if (averageFrameTime < 16.67f) // Above 60 FPS
                {
                    RelaxPerformanceOptimizations();
                }
            }
        }

        /// <summary>
        /// Apply aggressive optimizations when performance is poor
        /// </summary>
        private void ApplyPerformanceOptimizations()
        {
            maxAIUpdatesPerFrame = Mathf.Max(maxAIUpdatesPerFrame - 1, 2);
            aiUpdateInterval = Mathf.Min(aiUpdateInterval * 1.1f, 0.5f);

            // Reduce LOD distances
            highDetailDistance *= 0.9f;
            mediumDetailDistance *= 0.9f;
            lowDetailDistance *= 0.9f;

            Debug.Log("Applied performance optimizations due to low frame rate");
        }

        /// <summary>
        /// Relax optimizations when performance is good
        /// </summary>
        private void RelaxPerformanceOptimizations()
        {
            maxAIUpdatesPerFrame = Mathf.Min(maxAIUpdatesPerFrame + 1, mobileOptimizationMode ? 6 : 12);
            aiUpdateInterval = Mathf.Max(aiUpdateInterval * 0.95f, mobileOptimizationMode ? 0.15f : 0.05f);

            // Increase LOD distances
            highDetailDistance = Mathf.Min(highDetailDistance * 1.05f, 35f);
            mediumDetailDistance = Mathf.Min(mediumDetailDistance * 1.05f, 70f);
            lowDetailDistance = Mathf.Min(lowDetailDistance * 1.05f, 120f);
        }

        /// <summary>
        /// Garbage collection coroutine for memory management
        /// </summary>
        private IEnumerator GarbageCollectionCoroutine()
        {
            while (enableGarbageCollection)
            {
                yield return new WaitForSeconds(gcInterval);

                if (Time.time - lastGCTime >= gcInterval)
                {
                    // Force garbage collection during low activity
                    if (Time.frameCount % 300 == 0) // Every ~5 seconds at 60fps
                    {
                        GC.Collect();
                        lastGCTime = Time.time;
                    }
                }
            }
        }

        /// <summary>
        /// Get current performance metrics
        /// </summary>
        public PerformanceMetrics GetPerformanceMetrics()
        {
            return new PerformanceMetrics
            {
                averageFrameTime = performanceMetrics.ContainsKey("frameTime") ? performanceMetrics["frameTime"] : 0f,
                aiProcessingTime = performanceMetrics.ContainsKey("aiProcessingTime") ? performanceMetrics["aiProcessingTime"] : 0f,
                activeAICount = (int)(performanceMetrics.ContainsKey("activeAICount") ? performanceMetrics["activeAICount"] : 0f),
                memoryUsage = performanceMetrics.ContainsKey("memoryUsage") ? performanceMetrics["memoryUsage"] : 0f,
                cpuUsage = SystemInfo.processorCount > 0 ? (performanceMetrics.ContainsKey("frameTime") ? performanceMetrics["frameTime"] : 0f) / 16.67f : 0f,
                networkPacketsPerSecond = networkOptimizer?.GetPacketsPerSecond() ?? 0
            };
        }

        // Utility methods
        private Vector3 GetPlayerPosition()
        {
            var player = GameObject.FindWithTag("Player");
            return player != null ? player.transform.position : Vector3.zero;
        }

        // Public interface
        public void SetMobileOptimization(bool enabled) => mobileOptimizationMode = enabled;
        public void SetLODDistances(float high, float medium, float low, float cull)
        {
            highDetailDistance = high;
            mediumDetailDistance = medium;
            lowDetailDistance = low;
            cullingDistance = cull;
        }

        public LODLevel GetAgentLOD(IAIAgent agent) => agentLODLevels.ContainsKey(agent) ? agentLODLevels[agent] : LODLevel.HighDetail;
        public int GetActiveAICount() => registeredAgents.Count(agent => agentLODLevels[agent] != LODLevel.Culled);
        public bool IsPerformanceStressed() => frameTime > (1f / 30f);
    }

    // Supporting interfaces and classes
    public interface IAIAgent
    {
        Vector3 GetPosition();
        float GetLastUpdateTime();
        void SetLastUpdateTime(float time);
        void FullUpdate();
        void ReducedUpdate();
        void BasicUpdate();
        void OnLODChanged(PerformanceOptimizer.LODLevel newLOD);
        void OnCulled();
    }

    // Additional optimization systems (implementation stubs)
    public class AILevelOfDetail
    {
        private PerformanceOptimizer optimizer;
        public AILevelOfDetail(PerformanceOptimizer opt) { optimizer = opt; }
    }

    public class BatchProcessor
    {
        private int maxUpdates;
        public BatchProcessor(int max) { maxUpdates = max; }
    }

    public class ObjectPoolManager
    {
        private int poolSize;
        public ObjectPoolManager(int size) { poolSize = size; }
    }

    public class NetworkOptimizer
    {
        private float updateRate;
        private bool compression;
        public NetworkOptimizer(float rate, bool compress) { updateRate = rate; compression = compress; }
        public int GetPacketsPerSecond() => 0;
    }

    public class PerformanceMonitor
    {
        public void RecordMetric(string name, float value) { }
    }
}