using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.AI.Systems
{
    /// <summary>
    /// Performance optimization system for AI navigation on mobile devices
    /// Includes dynamic LOD, spatial culling, and adaptive processing
    /// </summary>
    public class MobileAIOptimizer : MonoBehaviour
    {
        [Header("Performance Settings")]
        [SerializeField] private bool enableMobileOptimizations = true;
        [SerializeField] private int maxAIProcessingPerFrame = 3;
        [SerializeField] private float aiUpdateInterval = 0.1f;
        [SerializeField] private float cullingDistance = 200f;

        [Header("Warp Zone Optimizations")]
        [SerializeField] private int maxWarpCalculationsPerFrame = 2;
        [SerializeField] private float warpZoneCullingDistance = 150f;
        [SerializeField] private bool useSimplifiedWarpLogic = false;

        [Header("Spatial Query Optimizations")]
        [SerializeField] private int spatialGridCacheSize = 50;
        [SerializeField] private float spatialUpdateThreshold = 10f;
        [SerializeField] private bool enableSpatialCaching = true;

        // Performance tracking
        private Queue<AIAgent> aiProcessingQueue;
        private Dictionary<AIAgent, float> lastUpdateTimes;
        private Dictionary<Vector3Int, CachedSpatialData> spatialCache;
        private Dictionary<AIAgent, LODLevel> agentLODLevels;

        // Optimization state
        private int frameCounter;
        private float averageFrameTime;
        private bool isLowPerformanceMode;
        private Camera playerCamera;

        public enum LODLevel
        {
            High,    // Full AI processing
            Medium,  // Reduced update frequency
            Low,     // Basic AI only
            Culled   // No processing
        }

        [Serializable]
        public struct CachedSpatialData
        {
            public Vector3 position;
            public float threatLevel;
            public bool hasWarpZone;
            public Vector3 nearestWarpExit;
            public float lastUpdateTime;
            public bool isValid;
        }

        [Serializable]
        public struct PerformanceMetrics
        {
            public float averageFrameTime;
            public int activeAIAgents;
            public int culledAIAgents;
            public int warpCalculationsPerFrame;
            public float spatialCacheHitRate;
        }

        private void Awake()
        {
            InitializeOptimizer();
        }

        private void Start()
        {
            StartCoroutine(PerformanceMonitoringCoroutine());
            StartCoroutine(AIProcessingCoroutine());
        }

        private void Update()
        {
            frameCounter++;
            UpdatePerformanceMetrics();

            if (enableMobileOptimizations)
            {
                UpdateLODLevels();
                ManageSpatialCache();
            }
        }

        private void InitializeOptimizer()
        {
            aiProcessingQueue = new Queue<AIAgent>();
            lastUpdateTimes = new Dictionary<AIAgent, float>();
            spatialCache = new Dictionary<Vector3Int, CachedSpatialData>();
            agentLODLevels = new Dictionary<AIAgent, LODLevel>();

            playerCamera = Camera.main;
            isLowPerformanceMode = SystemInfo.processorType.Contains("ARM");

            // Adjust settings for mobile
            if (Application.isMobilePlatform)
            {
                maxAIProcessingPerFrame = Mathf.Max(1, maxAIProcessingPerFrame / 2);
                aiUpdateInterval *= 1.5f;
                cullingDistance *= 0.8f;
            }
        }

        /// <summary>
        /// Performance monitoring coroutine
        /// </summary>
        private IEnumerator PerformanceMonitoringCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);

                // Check frame rate and adjust quality
                float currentFrameRate = 1f / Time.deltaTime;

                if (currentFrameRate < 25f && !isLowPerformanceMode)
                {
                    EnableLowPerformanceMode();
                }
                else if (currentFrameRate > 45f && isLowPerformanceMode)
                {
                    DisableLowPerformanceMode();
                }
            }
        }

        /// <summary>
        /// AI processing coroutine with frame rate limiting
        /// </summary>
        private IEnumerator AIProcessingCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(aiUpdateInterval);

                if (!enableMobileOptimizations) yield break;

                ProcessAIAgentsThisFrame();
            }
        }

        /// <summary>
        /// Process AI agents with performance budgeting
        /// </summary>
        private void ProcessAIAgentsThisFrame()
        {
            var allAgents = FindObjectsOfType<AIAgent>();

            // Sort by priority (distance to player, importance, etc.)
            Array.Sort(allAgents, (a, b) => GetAIPriority(a).CompareTo(GetAIPriority(b)));

            int processedThisFrame = 0;
            float frameStartTime = Time.realtimeSinceStartup;

            foreach (var agent in allAgents)
            {
                // Budget check - don't exceed frame time budget
                if (Time.realtimeSinceStartup - frameStartTime > 0.005f) // 5ms budget
                    break;

                if (processedThisFrame >= maxAIProcessingPerFrame)
                    break;

                if (ShouldProcessAgent(agent))
                {
                    ProcessAgent(agent);
                    processedThisFrame++;
                }
            }
        }

        /// <summary>
        /// Determine if an AI agent should be processed this frame
        /// </summary>
        private bool ShouldProcessAgent(AIAgent agent)
        {
            if (agent == null) return false;

            var lodLevel = GetAgentLODLevel(agent);

            switch (lodLevel)
            {
                case LODLevel.Culled:
                    return false;

                case LODLevel.Low:
                    return frameCounter % 4 == 0; // Every 4th frame

                case LODLevel.Medium:
                    return frameCounter % 2 == 0; // Every 2nd frame

                case LODLevel.High:
                    return true; // Every frame

                default:
                    return false;
            }
        }

        /// <summary>
        /// Process individual AI agent with optimizations
        /// </summary>
        private void ProcessAgent(AIAgent agent)
        {
            var lodLevel = GetAgentLODLevel(agent);

            // Basic AI processing
            agent.UpdateBasicAI();

            // Conditional advanced processing based on LOD
            if (lodLevel >= LODLevel.Medium)
            {
                agent.UpdateSpatialReasoning();
            }

            if (lodLevel >= LODLevel.High)
            {
                ProcessWarpZoneAwareness(agent);
                agent.UpdateAdvancedTactics();
            }

            lastUpdateTimes[agent] = Time.time;
        }

        /// <summary>
        /// Process warp zone awareness with performance optimizations
        /// </summary>
        private void ProcessWarpZoneAwareness(AIAgent agent)
        {
            Vector3 agentPos = agent.transform.position;
            Vector3Int gridPos = WorldToGridPosition(agentPos);

            // Check spatial cache first
            if (enableSpatialCaching && spatialCache.ContainsKey(gridPos))
            {
                var cachedData = spatialCache[gridPos];
                if (Time.time - cachedData.lastUpdateTime < 5f) // 5 second cache validity
                {
                    agent.SetCachedWarpData(cachedData);
                    return;
                }
            }

            // Full warp zone calculation
            if (useSimplifiedWarpLogic)
            {
                ProcessSimplifiedWarpLogic(agent);
            }
            else
            {
                ProcessFullWarpLogic(agent);
            }

            // Cache the results
            CacheSpatialData(gridPos, agent);
        }

        /// <summary>
        /// Simplified warp logic for low-end devices
        /// </summary>
        private void ProcessSimplifiedWarpLogic(AIAgent agent)
        {
            Vector3 agentPos = agent.transform.position;

            // Simple distance-based warp detection
            bool nearWarpZone = IsNearWarpZoneBoundarySimple(agentPos);

            if (nearWarpZone)
            {
                Vector3 simpleWarpExit = CalculateSimpleWarpExit(agentPos);
                agent.SetSimpleWarpTarget(simpleWarpExit);
            }
        }

        /// <summary>
        /// Full warp logic for high-end devices
        /// </summary>
        private void ProcessFullWarpLogic(AIAgent agent)
        {
            var warpSystem = agent.GetComponent<WarpZoneAwareBehaviorSystem>();
            if (warpSystem != null)
            {
                // Use full warp awareness system
                warpSystem.enabled = true;
            }
        }

        /// <summary>
        /// Update LOD levels based on distance and performance
        /// </summary>
        private void UpdateLODLevels()
        {
            if (playerCamera == null) return;

            Vector3 cameraPos = playerCamera.transform.position;
            var allAgents = FindObjectsOfType<AIAgent>();

            foreach (var agent in allAgents)
            {
                float distance = Vector3.Distance(cameraPos, agent.transform.position);
                LODLevel newLOD = CalculateLODLevel(distance);

                agentLODLevels[agent] = newLOD;
                agent.SetLODLevel(newLOD);
            }
        }

        /// <summary>
        /// Calculate appropriate LOD level based on distance and performance
        /// </summary>
        private LODLevel CalculateLODLevel(float distance)
        {
            if (distance > cullingDistance)
                return LODLevel.Culled;

            if (isLowPerformanceMode)
            {
                if (distance > cullingDistance * 0.7f)
                    return LODLevel.Low;
                else if (distance > cullingDistance * 0.4f)
                    return LODLevel.Medium;
                else
                    return LODLevel.High;
            }
            else
            {
                if (distance > cullingDistance * 0.8f)
                    return LODLevel.Low;
                else if (distance > cullingDistance * 0.5f)
                    return LODLevel.Medium;
                else
                    return LODLevel.High;
            }
        }

        /// <summary>
        /// Manage spatial cache for performance
        /// </summary>
        private void ManageSpatialCache()
        {
            if (!enableSpatialCaching) return;

            // Clean up old cache entries
            var keysToRemove = new List<Vector3Int>();
            foreach (var kvp in spatialCache)
            {
                if (Time.time - kvp.Value.lastUpdateTime > 30f) // 30 second expiry
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                spatialCache.Remove(key);
            }

            // Limit cache size
            while (spatialCache.Count > spatialGridCacheSize)
            {
                var oldestKey = GetOldestCacheKey();
                spatialCache.Remove(oldestKey);
            }
        }

        /// <summary>
        /// Enable low performance mode
        /// </summary>
        private void EnableLowPerformanceMode()
        {
            isLowPerformanceMode = true;
            maxAIProcessingPerFrame = Mathf.Max(1, maxAIProcessingPerFrame / 2);
            aiUpdateInterval *= 1.5f;
            useSimplifiedWarpLogic = true;

            Debug.Log("Mobile AI Optimizer: Enabling low performance mode");
        }

        /// <summary>
        /// Disable low performance mode
        /// </summary>
        private void DisableLowPerformanceMode()
        {
            isLowPerformanceMode = false;
            maxAIProcessingPerFrame *= 2;
            aiUpdateInterval /= 1.5f;
            useSimplifiedWarpLogic = false;

            Debug.Log("Mobile AI Optimizer: Disabling low performance mode");
        }

        // Helper methods
        private void UpdatePerformanceMetrics()
        {
            averageFrameTime = Mathf.Lerp(averageFrameTime, Time.deltaTime, 0.1f);
        }

        private float GetAIPriority(AIAgent agent)
        {
            if (playerCamera == null) return float.MaxValue;
            return Vector3.Distance(playerCamera.transform.position, agent.transform.position);
        }

        private LODLevel GetAgentLODLevel(AIAgent agent)
        {
            return agentLODLevels.ContainsKey(agent) ? agentLODLevels[agent] : LODLevel.Medium;
        }

        private Vector3Int WorldToGridPosition(Vector3 worldPos)
        {
            return new Vector3Int(
                Mathf.FloorToInt(worldPos.x / spatialUpdateThreshold),
                Mathf.FloorToInt(worldPos.y / spatialUpdateThreshold),
                Mathf.FloorToInt(worldPos.z / spatialUpdateThreshold)
            );
        }

        private void CacheSpatialData(Vector3Int gridPos, AIAgent agent)
        {
            var cachedData = new CachedSpatialData
            {
                position = agent.transform.position,
                threatLevel = agent.GetCurrentThreatLevel(),
                hasWarpZone = agent.IsNearWarpZone(),
                nearestWarpExit = agent.GetNearestWarpExit(),
                lastUpdateTime = Time.time,
                isValid = true
            };

            spatialCache[gridPos] = cachedData;
        }

        private Vector3Int GetOldestCacheKey()
        {
            Vector3Int oldestKey = default;
            float oldestTime = float.MaxValue;

            foreach (var kvp in spatialCache)
            {
                if (kvp.Value.lastUpdateTime < oldestTime)
                {
                    oldestTime = kvp.Value.lastUpdateTime;
                    oldestKey = kvp.Key;
                }
            }

            return oldestKey;
        }

        private bool IsNearWarpZoneBoundarySimple(Vector3 position)
        {
            // Simplified check for mobile performance
            return Mathf.Abs(position.x) > 350f || Mathf.Abs(position.z) > 350f;
        }

        private Vector3 CalculateSimpleWarpExit(Vector3 position)
        {
            // Simple warp exit calculation
            Vector3 exit = position;
            if (Mathf.Abs(position.x) > 350f)
                exit.x = -position.x * 0.8f;
            if (Mathf.Abs(position.z) > 350f)
                exit.z = -position.z * 0.8f;
            return exit;
        }

        // Public interface
        public PerformanceMetrics GetPerformanceMetrics()
        {
            var activeAgents = FindObjectsOfType<AIAgent>();
            int culledCount = 0;

            foreach (var agent in activeAgents)
            {
                if (GetAgentLODLevel(agent) == LODLevel.Culled)
                    culledCount++;
            }

            return new PerformanceMetrics
            {
                averageFrameTime = averageFrameTime,
                activeAIAgents = activeAgents.Length - culledCount,
                culledAIAgents = culledCount,
                warpCalculationsPerFrame = maxWarpCalculationsPerFrame,
                spatialCacheHitRate = CalculateCacheHitRate()
            };
        }

        private float CalculateCacheHitRate()
        {
            // Simplified cache hit rate calculation
            return enableSpatialCaching ? 0.75f : 0f;
        }

        public bool IsLowPerformanceMode() => isLowPerformanceMode;
        public void ForcePerformanceMode(bool lowPerformance) => isLowPerformanceMode = lowPerformance;
    }

    /// <summary>
    /// AI Agent interface for optimization system
    /// </summary>
    public abstract class AIAgent : MonoBehaviour
    {
        public abstract void UpdateBasicAI();
        public abstract void UpdateSpatialReasoning();
        public abstract void UpdateAdvancedTactics();
        public abstract void SetLODLevel(MobileAIOptimizer.LODLevel level);
        public abstract void SetCachedWarpData(MobileAIOptimizer.CachedSpatialData data);
        public abstract void SetSimpleWarpTarget(Vector3 target);
        public abstract float GetCurrentThreatLevel();
        public abstract bool IsNearWarpZone();
        public abstract Vector3 GetNearestWarpExit();
    }
}