using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;

namespace HiveAsteroids.AI
{
    /// <summary>
    /// Performance optimization system for AI bots with mobile-first design
    /// Implements LOD, batching, and adaptive frequency scaling
    /// </summary>
    public class PerformanceOptimizer : MonoBehaviour
    {
        [Header("Performance Budgets")]
        [SerializeField] private float totalCpuBudgetMs = 5f;
        [SerializeField] private float memoryBudgetMB = 16f;
        [SerializeField] private int maxActiveBots = 16;

        [Header("LOD Settings")]
        [SerializeField] private float[] lodDistances = { 50f, 100f, 200f, 400f };
        [SerializeField] private float[] lodUpdateFrequencies = { 120f, 60f, 30f, 15f };
        [SerializeField] private bool enableLODCulling = true;

        [Header("Batching Configuration")]
        [SerializeField] private int batchSize = 4;
        [SerializeField] private float batchInterval = 0.016f; // ~60 FPS
        [SerializeField] private bool enableBatchedUpdates = true;

        // Performance Monitoring
        private PerformanceProfiler performanceProfiler;
        private float currentFrameTime;
        private float averageFrameTime;
        private Queue<float> frameTimes;
        private const int FRAME_HISTORY_SIZE = 60;

        // AI Bot Management
        private List<AIBotController> activeBots;
        private Dictionary<AIBotController, LODLevel> botLODLevels;
        private Queue<AIBotController> updateQueue;
        private Coroutine batchUpdateCoroutine;

        // Memory Management
        private MemoryProfiler memoryProfiler;
        private float lastMemoryCheck;
        private const float MEMORY_CHECK_INTERVAL = 1f;

        // Spatial Optimization
        private SpatialGrid spatialGrid;
        private Camera mainCamera;

        public enum LODLevel
        {
            High = 0,    // Full AI processing
            Medium = 1,  // Reduced complexity
            Low = 2,     // Basic behavior only
            Culled = 3   // No processing
        }

        // Events
        public event Action<PerformanceMetrics> OnPerformanceMetricsUpdated;
        public event Action<float> OnCpuBudgetExceeded;
        public event Action<float> OnMemoryBudgetExceeded;

        private void Awake()
        {
            InitializeComponents();
        }

        private void Start()
        {
            StartCoroutine(InitializeWithHooks());
        }

        private IEnumerator InitializeWithHooks()
        {
            // Pre-task hook
            yield return StartCoroutine(ExecuteHook("pre-task", "Performance optimizer initialization"));

            InitializePerformanceTracking();
            StartBatchedUpdates();

            // Notify hook
            yield return StartCoroutine(ExecuteHook("notify", "Performance optimizer ready"));
        }

        private void InitializeComponents()
        {
            performanceProfiler = GetComponent<PerformanceProfiler>() ?? gameObject.AddComponent<PerformanceProfiler>();
            memoryProfiler = GetComponent<MemoryProfiler>() ?? gameObject.AddComponent<MemoryProfiler>();
            spatialGrid = GetComponent<SpatialGrid>() ?? gameObject.AddComponent<SpatialGrid>();

            activeBots = new List<AIBotController>();
            botLODLevels = new Dictionary<AIBotController, LODLevel>();
            updateQueue = new Queue<AIBotController>();
            frameTimes = new Queue<float>();

            mainCamera = Camera.main;
        }

        private void InitializePerformanceTracking()
        {
            performanceProfiler.Initialize(totalCpuBudgetMs);
            memoryProfiler.Initialize(memoryBudgetMB);

            // Initialize spatial grid for efficient distance calculations
            spatialGrid.Initialize(1000f, 50f); // 1000x1000 world, 50 unit cells
        }

        private void StartBatchedUpdates()
        {
            if (enableBatchedUpdates && batchUpdateCoroutine == null)
            {
                batchUpdateCoroutine = StartCoroutine(BatchedUpdateCoroutine());
            }
        }

        private IEnumerator BatchedUpdateCoroutine()
        {
            while (gameObject.activeInHierarchy)
            {
                float batchStartTime = Time.realtimeSinceStartup;

                // Process a batch of AI bots
                int botsProcessed = 0;
                while (updateQueue.Count > 0 && botsProcessed < batchSize)
                {
                    var bot = updateQueue.Dequeue();
                    if (bot != null && bot.gameObject.activeInHierarchy)
                    {
                        ProcessBotUpdate(bot);
                        botsProcessed++;
                    }
                }

                // Re-queue all active bots if queue is empty
                if (updateQueue.Count == 0)
                {
                    RefillUpdateQueue();
                }

                // Performance monitoring
                float batchTime = (Time.realtimeSinceStartup - batchStartTime) * 1000f;
                RecordFrameTime(batchTime);

                // Adaptive batch size based on performance
                AdaptBatchParameters(batchTime);

                yield return new WaitForSeconds(batchInterval);
            }
        }

        private void ProcessBotUpdate(AIBotController bot)
        {
            if (bot == null) return;

            float botStartTime = Time.realtimeSinceStartup;

            // Update LOD level
            UpdateBotLOD(bot);

            // Only process if not culled
            if (botLODLevels.ContainsKey(bot) && botLODLevels[bot] != LODLevel.Culled)
            {
                // AI processing would happen here
                // This is handled by the individual AIBotController based on LOD level
            }

            float botTime = (Time.realtimeSinceStartup - botStartTime) * 1000f;
            performanceProfiler.RecordBotProcessingTime(bot, botTime);
        }

        private void UpdateBotLOD(AIBotController bot)
        {
            if (mainCamera == null || !enableLODCulling)
            {
                botLODLevels[bot] = LODLevel.High;
                return;
            }

            float distance = Vector3.Distance(bot.transform.position, mainCamera.transform.position);
            LODLevel newLOD = CalculateLODLevel(distance);

            if (!botLODLevels.ContainsKey(bot) || botLODLevels[bot] != newLOD)
            {
                botLODLevels[bot] = newLOD;
                ApplyLODSettings(bot, newLOD);
            }
        }

        private LODLevel CalculateLODLevel(float distance)
        {
            for (int i = 0; i < lodDistances.Length; i++)
            {
                if (distance <= lodDistances[i])
                {
                    return (LODLevel)i;
                }
            }
            return LODLevel.Culled;
        }

        private void ApplyLODSettings(AIBotController bot, LODLevel lodLevel)
        {
            switch (lodLevel)
            {
                case LODLevel.High:
                    // Full AI processing, highest update frequency
                    bot.SetUpdateFrequency(lodUpdateFrequencies[0]);
                    bot.SetAIComplexity(1.0f);
                    break;

                case LODLevel.Medium:
                    // Reduced AI complexity, medium update frequency
                    bot.SetUpdateFrequency(lodUpdateFrequencies[1]);
                    bot.SetAIComplexity(0.7f);
                    break;

                case LODLevel.Low:
                    // Basic AI only, low update frequency
                    bot.SetUpdateFrequency(lodUpdateFrequencies[2]);
                    bot.SetAIComplexity(0.4f);
                    break;

                case LODLevel.Culled:
                    // No AI processing
                    bot.SetUpdateFrequency(lodUpdateFrequencies[3]);
                    bot.SetAIComplexity(0.1f);
                    break;
            }
        }

        private void RefillUpdateQueue()
        {
            // Sort bots by priority/distance for better batching
            var sortedBots = new List<AIBotController>(activeBots);

            if (mainCamera != null)
            {
                sortedBots.Sort((a, b) =>
                {
                    float distA = Vector3.Distance(a.transform.position, mainCamera.transform.position);
                    float distB = Vector3.Distance(b.transform.position, mainCamera.transform.position);
                    return distA.CompareTo(distB);
                });
            }

            foreach (var bot in sortedBots)
            {
                updateQueue.Enqueue(bot);
            }
        }

        private void RecordFrameTime(float frameTimeMs)
        {
            frameTimes.Enqueue(frameTimeMs);
            if (frameTimes.Count > FRAME_HISTORY_SIZE)
            {
                frameTimes.Dequeue();
            }

            // Calculate average
            float sum = 0f;
            foreach (float time in frameTimes)
            {
                sum += time;
            }
            averageFrameTime = sum / frameTimes.Count;
            currentFrameTime = frameTimeMs;

            // Check for budget violations
            if (currentFrameTime > totalCpuBudgetMs)
            {
                OnCpuBudgetExceeded?.Invoke(currentFrameTime);
                HandleCpuBudgetExceeded();
            }
        }

        private void AdaptBatchParameters(float batchTime)
        {
            // Adjust batch size based on performance
            if (batchTime > totalCpuBudgetMs * 0.8f)
            {
                // Reduce batch size if approaching budget limit
                batchSize = Mathf.Max(1, batchSize - 1);
                batchInterval = Mathf.Min(batchInterval * 1.1f, 0.033f); // Max 30 FPS
            }
            else if (batchTime < totalCpuBudgetMs * 0.4f)
            {
                // Increase batch size if we have headroom
                batchSize = Mathf.Min(maxActiveBots, batchSize + 1);
                batchInterval = Mathf.Max(batchInterval * 0.95f, 0.008f); // Min 120 FPS
            }
        }

        private void HandleCpuBudgetExceeded()
        {
            // Emergency performance recovery measures

            // 1. Reduce update frequencies across all bots
            foreach (var bot in activeBots)
            {
                if (botLODLevels.ContainsKey(bot))
                {
                    var currentLOD = botLODLevels[bot];
                    var reducedLOD = (LODLevel)Mathf.Min((int)currentLOD + 1, 3);
                    ApplyLODSettings(bot, reducedLOD);
                }
            }

            // 2. Increase batch interval
            batchInterval = Mathf.Min(batchInterval * 1.2f, 0.05f);

            // 3. Reduce batch size
            batchSize = Mathf.Max(1, batchSize / 2);
        }

        private void Update()
        {
            // Memory monitoring
            if (Time.time - lastMemoryCheck > MEMORY_CHECK_INTERVAL)
            {
                CheckMemoryUsage();
                lastMemoryCheck = Time.time;
            }

            // Emit performance metrics
            var metrics = GetCurrentMetrics();
            OnPerformanceMetricsUpdated?.Invoke(metrics);
        }

        private void CheckMemoryUsage()
        {
            float currentMemoryMB = memoryProfiler.GetCurrentMemoryUsageMB();

            if (currentMemoryMB > memoryBudgetMB)
            {
                OnMemoryBudgetExceeded?.Invoke(currentMemoryMB);
                HandleMemoryBudgetExceeded();
            }
        }

        private void HandleMemoryBudgetExceeded()
        {
            // Memory cleanup strategies

            // 1. Clear cached data in AI systems
            foreach (var bot in activeBots)
            {
                bot.ClearCache();
            }

            // 2. Force garbage collection
            GC.Collect();

            // 3. Reduce memory-intensive features
            spatialGrid.ReduceGridResolution();
        }

        public void RegisterBot(AIBotController bot)
        {
            if (!activeBots.Contains(bot))
            {
                activeBots.Add(bot);
                botLODLevels[bot] = LODLevel.High;
                updateQueue.Enqueue(bot);

                // Update spatial grid
                spatialGrid.AddBot(bot);
            }
        }

        public void UnregisterBot(AIBotController bot)
        {
            activeBots.Remove(bot);
            botLODLevels.Remove(bot);

            // Remove from spatial grid
            spatialGrid.RemoveBot(bot);
        }

        public PerformanceMetrics GetCurrentMetrics()
        {
            return new PerformanceMetrics
            {
                currentFrameTimeMs = currentFrameTime,
                averageFrameTimeMs = averageFrameTime,
                activeBotCount = activeBots.Count,
                currentMemoryUsageMB = memoryProfiler.GetCurrentMemoryUsageMB(),
                cpuBudgetUtilization = currentFrameTime / totalCpuBudgetMs,
                memoryBudgetUtilization = memoryProfiler.GetCurrentMemoryUsageMB() / memoryBudgetMB,
                batchSize = this.batchSize,
                batchInterval = this.batchInterval
            };
        }

        public void SetCpuBudget(float budgetMs)
        {
            totalCpuBudgetMs = budgetMs;
            performanceProfiler.SetBudget(budgetMs);
        }

        public void SetMemoryBudget(float budgetMB)
        {
            memoryBudgetMB = budgetMB;
            memoryProfiler.SetBudget(budgetMB);
        }

        public void SetMaxActiveBots(int maxBots)
        {
            maxActiveBots = maxBots;

            // If we're over the limit, cull excess bots
            while (activeBots.Count > maxActiveBots)
            {
                var furthestBot = FindFurthestBot();
                if (furthestBot != null)
                {
                    ApplyLODSettings(furthestBot, LODLevel.Culled);
                }
            }
        }

        private AIBotController FindFurthestBot()
        {
            if (mainCamera == null || activeBots.Count == 0) return null;

            AIBotController furthest = null;
            float maxDistance = 0f;

            foreach (var bot in activeBots)
            {
                float distance = Vector3.Distance(bot.transform.position, mainCamera.transform.position);
                if (distance > maxDistance)
                {
                    maxDistance = distance;
                    furthest = bot;
                }
            }

            return furthest;
        }

        private IEnumerator ExecuteHook(string hookType, string message)
        {
            yield return new WaitForSeconds(0.01f);
            Debug.Log($"Performance Optimizer Hook [{hookType}]: {message}");

            // Store performance metrics in memory for swarm coordination
            var memoryKey = $"swarm/performance/{hookType}";
            var metrics = GetCurrentMetrics();
            // AIMemoryManager.Instance?.StorePerformanceMetrics(memoryKey, metrics);
        }

        private void OnDestroy()
        {
            if (batchUpdateCoroutine != null)
            {
                StopCoroutine(batchUpdateCoroutine);
            }

            StartCoroutine(ExecuteHook("session-end", "Performance optimizer destroyed"));
        }
    }

    [Serializable]
    public class PerformanceMetrics
    {
        public float currentFrameTimeMs;
        public float averageFrameTimeMs;
        public int activeBotCount;
        public float currentMemoryUsageMB;
        public float cpuBudgetUtilization;
        public float memoryBudgetUtilization;
        public int batchSize;
        public float batchInterval;
        public DateTime timestamp = DateTime.Now;
    }
}