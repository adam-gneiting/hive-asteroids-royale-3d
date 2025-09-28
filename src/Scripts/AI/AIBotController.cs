using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace HiveAsteroids.AI
{
    /// <summary>
    /// Main AI controller that manages bot behavior, decision making, and coordination
    /// Integrates with Claude Flow hooks for swarm coordination
    /// </summary>
    public class AIBotController : MonoBehaviour
    {
        [Header("AI Configuration")]
        [SerializeField] private DifficultyTier currentTier = DifficultyTier.Rookie;
        [SerializeField] private float difficultyLevel = 1.0f;
        [SerializeField] private bool enableAdaptiveDifficulty = true;
        [SerializeField] private bool enableNeuralLearning = true;

        [Header("Performance Settings")]
        [SerializeField] private float updateFrequency = 30f; // Hz
        [SerializeField] private float maxCpuBudgetMs = 2f;
        [SerializeField] private bool enableLOD = true;

        // Core AI Components
        private BehaviorTreeComponent behaviorTree;
        private StateManager stateManager;
        private SpatialReasoningSystem spatialReasoning;
        private ThreatAssessmentModule threatAssessment;
        private PerformanceProfiler performanceProfiler;
        private NeuralPatternLearner neuralLearner;

        // Game State
        private AIBotStats currentStats;
        private Vector3 targetPosition;
        private GameObject currentTarget;
        private List<GameObject> detectedThreats;
        private List<PowerUp> availableResources;

        // Performance Optimization
        private float lastUpdateTime;
        private float updateInterval;
        private bool isInLODRange = true;
        private Coroutine aiUpdateCoroutine;

        // Adaptive Difficulty
        private float playerSkillEstimate = 1.0f;
        private Queue<float> recentPerformanceData;
        private const int PERFORMANCE_WINDOW_SIZE = 10;

        // Events
        public event Action<AIBotController, AIState> OnStateChanged;
        public event Action<AIBotController, float> OnDifficultyAdjusted;

        public enum DifficultyTier
        {
            Rookie,
            Veteran,
            Ace,
            Legend
        }

        public enum AIState
        {
            Idle,
            Patrolling,
            Investigating,
            Engaging,
            Retreating,
            Pursuing,
            Gathering
        }

        private void Awake()
        {
            InitializeComponents();
            InitializePerformanceTracking();
        }

        private void Start()
        {
            StartCoroutine(InitializeWithClaudeFlowHooks());
        }

        private IEnumerator InitializeWithClaudeFlowHooks()
        {
            // Pre-task hook for AI initialization
            yield return StartCoroutine(ExecuteClaudeFlowHook("pre-task", "AI bot initialization"));

            LoadDifficultyConfiguration();
            InitializeBehaviorTree();
            StartAIUpdateLoop();

            // Post-initialization hook
            yield return StartCoroutine(ExecuteClaudeFlowHook("notify", "AI bot initialized successfully"));
        }

        private void InitializeComponents()
        {
            behaviorTree = GetComponent<BehaviorTreeComponent>() ?? gameObject.AddComponent<BehaviorTreeComponent>();
            stateManager = GetComponent<StateManager>() ?? gameObject.AddComponent<StateManager>();
            spatialReasoning = GetComponent<SpatialReasoningSystem>() ?? gameObject.AddComponent<SpatialReasoningSystem>();
            threatAssessment = GetComponent<ThreatAssessmentModule>() ?? gameObject.AddComponent<ThreatAssessmentModule>();
            performanceProfiler = GetComponent<PerformanceProfiler>() ?? gameObject.AddComponent<PerformanceProfiler>();

            if (enableNeuralLearning)
            {
                neuralLearner = GetComponent<NeuralPatternLearner>() ?? gameObject.AddComponent<NeuralPatternLearner>();
            }

            detectedThreats = new List<GameObject>();
            availableResources = new List<PowerUp>();
            recentPerformanceData = new Queue<float>();
        }

        private void InitializePerformanceTracking()
        {
            updateInterval = 1f / updateFrequency;
            performanceProfiler.Initialize(maxCpuBudgetMs);
        }

        private void LoadDifficultyConfiguration()
        {
            var config = AIConfigurationManager.Instance.GetDifficultyConfig(currentTier);
            currentStats = new AIBotStats(config);

            // Apply difficulty-specific behavior modifications
            ApplyDifficultyModifiers();
        }

        private void ApplyDifficultyModifiers()
        {
            switch (currentTier)
            {
                case DifficultyTier.Rookie:
                    currentStats.reactionTimeMs = UnityEngine.Random.Range(800f, 1200f);
                    currentStats.accuracyPercent = UnityEngine.Random.Range(45f, 65f);
                    break;
                case DifficultyTier.Veteran:
                    currentStats.reactionTimeMs = UnityEngine.Random.Range(500f, 800f);
                    currentStats.accuracyPercent = UnityEngine.Random.Range(65f, 80f);
                    break;
                case DifficultyTier.Ace:
                    currentStats.reactionTimeMs = UnityEngine.Random.Range(300f, 500f);
                    currentStats.accuracyPercent = UnityEngine.Random.Range(80f, 90f);
                    break;
                case DifficultyTier.Legend:
                    currentStats.reactionTimeMs = UnityEngine.Random.Range(150f, 300f);
                    currentStats.accuracyPercent = UnityEngine.Random.Range(90f, 95f);
                    break;
            }
        }

        private void InitializeBehaviorTree()
        {
            var treeConfig = AIConfigurationManager.Instance.GetBehaviorTreeConfig(currentTier);
            behaviorTree.Initialize(treeConfig, this);
        }

        private void StartAIUpdateLoop()
        {
            if (aiUpdateCoroutine != null)
            {
                StopCoroutine(aiUpdateCoroutine);
            }
            aiUpdateCoroutine = StartCoroutine(AIUpdateCoroutine());
        }

        private IEnumerator AIUpdateCoroutine()
        {
            while (gameObject.activeInHierarchy)
            {
                float frameStartTime = Time.realtimeSinceStartup;

                // Check if we should update based on LOD
                if (ShouldUpdateAI())
                {
                    UpdateAILogic();
                }

                // Performance monitoring
                float frameTime = (Time.realtimeSinceStartup - frameStartTime) * 1000f; // Convert to ms
                performanceProfiler.RecordFrameTime(frameTime);

                // Adaptive update frequency based on performance
                if (frameTime > maxCpuBudgetMs)
                {
                    updateInterval = Mathf.Min(updateInterval * 1.1f, 1f / 15f); // Reduce frequency
                }
                else if (frameTime < maxCpuBudgetMs * 0.5f)
                {
                    updateInterval = Mathf.Max(updateInterval * 0.95f, 1f / 120f); // Increase frequency
                }

                yield return new WaitForSeconds(updateInterval);
            }
        }

        private bool ShouldUpdateAI()
        {
            if (!enableLOD) return true;

            // Distance-based LOD
            var playerCamera = Camera.main;
            if (playerCamera != null)
            {
                float distanceToCamera = Vector3.Distance(transform.position, playerCamera.transform.position);
                isInLODRange = distanceToCamera < AIConfigurationManager.Instance.GetLODDistance(currentTier);
            }

            return isInLODRange;
        }

        private void UpdateAILogic()
        {
            // Update spatial awareness
            spatialReasoning.UpdateSpatialData(transform.position);

            // Update threat assessment
            UpdateThreatAssessment();

            // Update resource awareness
            UpdateResourceAwareness();

            // Execute behavior tree
            behaviorTree.Execute();

            // Update state machine
            stateManager.UpdateState();

            // Adaptive difficulty adjustment
            if (enableAdaptiveDifficulty)
            {
                UpdateAdaptiveDifficulty();
            }

            // Neural learning
            if (enableNeuralLearning && neuralLearner != null)
            {
                neuralLearner.ProcessFrame(GetCurrentGameState());
            }
        }

        private void UpdateThreatAssessment()
        {
            detectedThreats.Clear();
            var threats = threatAssessment.DetectThreats(transform.position, currentStats.detectionRange);
            detectedThreats.AddRange(threats);
        }

        private void UpdateResourceAwareness()
        {
            availableResources.Clear();
            var resources = spatialReasoning.FindNearbyResources(transform.position, currentStats.resourceDetectionRange);
            availableResources.AddRange(resources);
        }

        private void UpdateAdaptiveDifficulty()
        {
            // Collect performance metrics
            float currentPerformance = CalculateCurrentPerformance();
            recentPerformanceData.Enqueue(currentPerformance);

            if (recentPerformanceData.Count > PERFORMANCE_WINDOW_SIZE)
            {
                recentPerformanceData.Dequeue();
            }

            // Adjust difficulty based on recent performance
            if (recentPerformanceData.Count >= PERFORMANCE_WINDOW_SIZE)
            {
                float averagePerformance = CalculateAveragePerformance();
                AdjustDifficulty(averagePerformance);
            }
        }

        private float CalculateCurrentPerformance()
        {
            // Simple performance metric based on kills, deaths, and accuracy
            var gameStats = GetComponent<BotGameStats>();
            if (gameStats != null)
            {
                float kdr = gameStats.Deaths > 0 ? (float)gameStats.Kills / gameStats.Deaths : gameStats.Kills;
                float accuracy = gameStats.ShotsFired > 0 ? (float)gameStats.ShotsHit / gameStats.ShotsFired : 0f;
                return (kdr * 0.6f) + (accuracy * 0.4f);
            }
            return 1.0f;
        }

        private float CalculateAveragePerformance()
        {
            float sum = 0f;
            foreach (float performance in recentPerformanceData)
            {
                sum += performance;
            }
            return sum / recentPerformanceData.Count;
        }

        private void AdjustDifficulty(float averagePerformance)
        {
            float targetPerformance = 1.0f; // Balanced performance
            float performanceDelta = averagePerformance - targetPerformance;

            // Adjust difficulty level
            float adjustment = performanceDelta * currentStats.adaptationRate;
            difficultyLevel = Mathf.Clamp(difficultyLevel + adjustment, 1.0f, 8.0f);

            // Update stats based on new difficulty level
            UpdateStatsForDifficultyLevel();

            OnDifficultyAdjusted?.Invoke(this, difficultyLevel);
        }

        private void UpdateStatsForDifficultyLevel()
        {
            // Interpolate stats based on difficulty level
            var baseConfig = AIConfigurationManager.Instance.GetDifficultyConfig(currentTier);
            float tierProgress = (difficultyLevel - (int)currentTier * 2) / 2f; // Normalize within tier

            currentStats.reactionTimeMs = Mathf.Lerp(baseConfig.reactionTimeRange.y, baseConfig.reactionTimeRange.x, tierProgress);
            currentStats.accuracyPercent = Mathf.Lerp(baseConfig.accuracyRange.x, baseConfig.accuracyRange.y, tierProgress);
        }

        private AIGameState GetCurrentGameState()
        {
            return new AIGameState
            {
                position = transform.position,
                rotation = transform.rotation,
                health = GetComponent<Health>()?.CurrentHealth ?? 100f,
                ammo = GetComponent<WeaponSystem>()?.CurrentAmmo ?? 100,
                threats = detectedThreats.ToArray(),
                resources = availableResources.ToArray(),
                currentState = stateManager.CurrentState
            };
        }

        private IEnumerator ExecuteClaudeFlowHook(string hookType, string message)
        {
            // Simulate Claude Flow hook execution
            // In a real implementation, this would interface with the actual hook system
            yield return new WaitForSeconds(0.01f); // Minimal delay for hook processing

            Debug.Log($"Claude Flow Hook [{hookType}]: {message} - Bot {gameObject.name}");

            // Store state in memory for swarm coordination
            var memoryKey = $"swarm/ai/{gameObject.name}/{hookType}";
            AIMemoryManager.Instance?.StoreState(memoryKey, GetCurrentGameState());
        }

        public void SetDifficultyTier(DifficultyTier tier)
        {
            currentTier = tier;
            LoadDifficultyConfiguration();
            InitializeBehaviorTree();
        }

        public void SetDifficultyLevel(float level)
        {
            difficultyLevel = Mathf.Clamp(level, 1.0f, 8.0f);

            // Determine tier based on level
            if (level <= 2.0f) currentTier = DifficultyTier.Rookie;
            else if (level <= 4.0f) currentTier = DifficultyTier.Veteran;
            else if (level <= 6.0f) currentTier = DifficultyTier.Ace;
            else currentTier = DifficultyTier.Legend;

            UpdateStatsForDifficultyLevel();
        }

        public void ForceStateChange(AIState newState)
        {
            stateManager.ChangeState(newState);
            OnStateChanged?.Invoke(this, newState);
        }

        public AIBotStats GetCurrentStats()
        {
            return currentStats;
        }

        public float GetCurrentDifficultyLevel()
        {
            return difficultyLevel;
        }

        public PerformanceMetrics GetPerformanceMetrics()
        {
            return performanceProfiler.GetMetrics();
        }

        private void OnDestroy()
        {
            if (aiUpdateCoroutine != null)
            {
                StopCoroutine(aiUpdateCoroutine);
            }

            // Cleanup hook
            StartCoroutine(ExecuteClaudeFlowHook("session-end", "AI bot destroyed"));
        }

        // Debug visualization
        private void OnDrawGizmos()
        {
            if (Application.isPlaying && currentStats != null)
            {
                // Draw detection range
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, currentStats.detectionRange);

                // Draw resource detection range
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position, currentStats.resourceDetectionRange);

                // Draw current target line
                if (currentTarget != null)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(transform.position, currentTarget.transform.position);
                }
            }
        }
    }

    [Serializable]
    public class AIBotStats
    {
        public float reactionTimeMs;
        public float accuracyPercent;
        public float movementSpeed;
        public float aggressionLevel;
        public float riskTolerance;
        public float learningRate;
        public float adaptationRate;
        public float detectionRange;
        public float resourceDetectionRange;

        public AIBotStats(DifficultyConfiguration config)
        {
            reactionTimeMs = config.reactionTimeRange.x;
            accuracyPercent = config.accuracyRange.x;
            movementSpeed = config.movementSpeed;
            aggressionLevel = config.aggressionLevel;
            riskTolerance = config.riskTolerance;
            learningRate = config.learningRate;
            adaptationRate = config.adaptationRate;
            detectionRange = config.detectionRange;
            resourceDetectionRange = config.resourceDetectionRange;
        }
    }

    [Serializable]
    public class AIGameState
    {
        public Vector3 position;
        public Quaternion rotation;
        public float health;
        public int ammo;
        public GameObject[] threats;
        public PowerUp[] resources;
        public AIBotController.AIState currentState;
    }
}