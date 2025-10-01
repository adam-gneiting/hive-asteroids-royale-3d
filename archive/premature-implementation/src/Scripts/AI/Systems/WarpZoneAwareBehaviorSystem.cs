using System;
using System.Collections.Generic;
using UnityEngine;
using HiveAsteroids.AI.Algorithms;

namespace HiveAsteroids.AI.Systems
{
    /// <summary>
    /// Advanced behavior system that integrates warp zone awareness into AI decision making
    /// Handles tactical warp usage, prediction, and strategic positioning
    /// </summary>
    public class WarpZoneAwareBehaviorSystem : MonoBehaviour
    {
        [Header("Warp Zone Configuration")]
        [SerializeField] private bool enableWarpZoneAwareness = true;
        [SerializeField] private float warpPredictionRange = 150f;
        [SerializeField] private float warpCooldownTime = 2f;
        [SerializeField] private float warpSafetyDistance = 30f;

        [Header("Tactical Parameters")]
        [SerializeField] private float flankingWarpThreshold = 200f;
        [SerializeField] private float ambushWarpDistance = 100f;
        [SerializeField] private float escapeWarpHealthThreshold = 0.3f;

        // Core systems
        private SpatialReasoningSystem spatialReasoning;
        private DifficultyScalingSystem difficultySystem;
        private BehaviorTreeManager behaviorTreeManager;

        // Warp zone state
        private float lastWarpTime;
        private Vector3 lastWarpPosition;
        private List<Vector3> predictedEnemyWarpPositions;
        private Dictionary<GameObject, WarpBehaviorState> agentWarpStates;

        // Performance tracking
        private int warpUsageCount;
        private int successfulWarpTactics;
        private float warpSuccessRate;

        [Serializable]
        public struct WarpBehaviorState
        {
            public bool isWarpReady;
            public float lastWarpTime;
            public Vector3 preferredWarpDirection;
            public WarpTactic currentTactic;
            public float warpCooldownRemaining;
            public bool isTrackedByEnemies;
        }

        public enum WarpTactic
        {
            None,
            Flanking,
            Ambush,
            Escape,
            Repositioning,
            Baiting,
            Pursuit
        }

        [Serializable]
        public struct WarpDecision
        {
            public bool shouldWarp;
            public Vector3 warpDestination;
            public WarpTactic tactic;
            public float confidence;
            public string reasoning;
        }

        private void Awake()
        {
            InitializeComponents();
        }

        private void Start()
        {
            InitializeWarpBehaviorSystem();
        }

        private void Update()
        {
            if (enableWarpZoneAwareness)
            {
                UpdateWarpZoneAwareness();
                UpdateWarpCooldowns();
                PredictEnemyWarpMovement();
            }
        }

        private void InitializeComponents()
        {
            spatialReasoning = FindObjectOfType<SpatialReasoningSystem>();
            difficultySystem = FindObjectOfType<DifficultyScalingSystem>();
            behaviorTreeManager = GetComponent<BehaviorTreeManager>();

            predictedEnemyWarpPositions = new List<Vector3>();
            agentWarpStates = new Dictionary<GameObject, WarpBehaviorState>();
        }

        private void InitializeWarpBehaviorSystem()
        {
            // Initialize warp behavior state for this AI agent
            var initialState = new WarpBehaviorState
            {
                isWarpReady = true,
                lastWarpTime = 0f,
                preferredWarpDirection = Vector3.forward,
                currentTactic = WarpTactic.None,
                warpCooldownRemaining = 0f,
                isTrackedByEnemies = false
            };

            agentWarpStates[gameObject] = initialState;
        }

        /// <summary>
        /// Main warp zone awareness update loop
        /// </summary>
        private void UpdateWarpZoneAwareness()
        {
            // Update spatial awareness of warp zones
            AnalyzeWarpZoneEnvironment();

            // Evaluate current tactical situation
            var tacticalState = EvaluateTacticalSituation();

            // Make warp decisions based on difficulty and situation
            var warpDecision = EvaluateWarpUsage(tacticalState);

            // Execute warp decision if appropriate
            if (warpDecision.shouldWarp)
            {
                ExecuteWarpTactic(warpDecision);
            }
        }

        /// <summary>
        /// Analyze the current warp zone environment
        /// </summary>
        private void AnalyzeWarpZoneEnvironment()
        {
            Vector3 currentPosition = transform.position;

            // Check proximity to warp zone boundaries
            bool nearBoundary = spatialReasoning.IsNearWarpZoneBoundary(currentPosition, warpSafetyDistance);

            // Update agent state
            if (agentWarpStates.ContainsKey(gameObject))
            {
                var state = agentWarpStates[gameObject];
                state.isWarpReady = !nearBoundary && (Time.time - state.lastWarpTime) > warpCooldownTime;
                agentWarpStates[gameObject] = state;
            }
        }

        /// <summary>
        /// Evaluate the current tactical situation for warp decisions
        /// </summary>
        private TacticalSituation EvaluateTacticalSituation()
        {
            Vector3 currentPosition = transform.position;
            var situation = new TacticalSituation();

            // Find nearest target
            var nearestTarget = FindNearestTarget();
            if (nearestTarget != null)
            {
                situation.hasTarget = true;
                situation.targetPosition = nearestTarget.transform.position;
                situation.distanceToTarget = Vector3.Distance(currentPosition, situation.targetPosition);
                situation.targetThreatLevel = EvaluateTargetThreatLevel(nearestTarget);
            }

            // Evaluate health and resources
            situation.healthRatio = GetHealthRatio();
            situation.ammoRatio = GetAmmoRatio();
            situation.isInDanger = situation.healthRatio < escapeWarpHealthThreshold;

            // Analyze positional advantage
            situation.positionalAdvantage = CalculatePositionalAdvantage(currentPosition, situation.targetPosition);

            // Count nearby enemies and allies
            situation.nearbyEnemies = CountNearbyEnemies(currentPosition, warpPredictionRange);
            situation.nearbyAllies = CountNearbyAllies(currentPosition, warpPredictionRange);

            return situation;
        }

        /// <summary>
        /// Evaluate whether to use warp zones based on current situation
        /// </summary>
        private WarpDecision EvaluateWarpUsage(TacticalSituation situation)
        {
            var decision = new WarpDecision
            {
                shouldWarp = false,
                warpDestination = transform.position,
                tactic = WarpTactic.None,
                confidence = 0f,
                reasoning = "No tactical advantage"
            };

            if (!enableWarpZoneAwareness || !IsWarpReady()) return decision;

            var difficultyLevel = difficultySystem.GetGlobalDifficulty();
            var warpBehavior = difficultySystem.GetWarpZoneBehavior(difficultyLevel);

            // Escape warp (highest priority)
            if (situation.isInDanger && situation.nearbyEnemies > 0)
            {
                var escapeDecision = EvaluateEscapeWarp(situation);
                if (escapeDecision.shouldWarp) return escapeDecision;
            }

            // Flanking warp
            if (situation.hasTarget && situation.distanceToTarget > flankingWarpThreshold)
            {
                var flankingDecision = EvaluateFlankingWarp(situation);
                if (flankingDecision.shouldWarp && warpBehavior.tacticalWarpUsage > 0.5f) return flankingDecision;
            }

            // Ambush warp
            if (situation.hasTarget && situation.positionalAdvantage < 0.3f)
            {
                var ambushDecision = EvaluateAmbushWarp(situation);
                if (ambushDecision.shouldWarp && warpBehavior.tacticalWarpUsage > 0.7f) return ambushDecision;
            }

            // Repositioning warp
            if (situation.positionalAdvantage < 0.4f)
            {
                var repositionDecision = EvaluateRepositioningWarp(situation);
                if (repositionDecision.shouldWarp && warpBehavior.warpFrequency > 0.6f) return repositionDecision;
            }

            return decision;
        }

        /// <summary>
        /// Evaluate escape warp options
        /// </summary>
        private WarpDecision EvaluateEscapeWarp(TacticalSituation situation)
        {
            Vector3 currentPosition = transform.position;
            var safestWarpPosition = spatialReasoning.FindBestWarpPosition(currentPosition, currentPosition + Vector3.back * 200f);

            return new WarpDecision
            {
                shouldWarp = true,
                warpDestination = safestWarpPosition,
                tactic = WarpTactic.Escape,
                confidence = 0.9f,
                reasoning = "Health critical, escaping through warp zone"
            };
        }

        /// <summary>
        /// Evaluate flanking warp tactics
        /// </summary>
        private WarpDecision EvaluateFlankingWarp(TacticalSituation situation)
        {
            if (!situation.hasTarget) return new WarpDecision { shouldWarp = false };

            Vector3 currentPosition = transform.position;
            var flankingPositions = spatialReasoning.GetFlankingWarpPositions(situation.targetPosition, currentPosition);

            if (flankingPositions.Count > 0)
            {
                Vector3 bestFlankingPosition = flankingPositions[0];
                float bestScore = EvaluateFlankingScore(bestFlankingPosition, situation.targetPosition);

                foreach (var pos in flankingPositions)
                {
                    float score = EvaluateFlankingScore(pos, situation.targetPosition);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestFlankingPosition = pos;
                    }
                }

                return new WarpDecision
                {
                    shouldWarp = bestScore > 0.6f,
                    warpDestination = bestFlankingPosition,
                    tactic = WarpTactic.Flanking,
                    confidence = bestScore,
                    reasoning = $"Flanking maneuver with score {bestScore:F2}"
                };
            }

            return new WarpDecision { shouldWarp = false };
        }

        /// <summary>
        /// Evaluate ambush warp tactics
        /// </summary>
        private WarpDecision EvaluateAmbushWarp(TacticalSituation situation)
        {
            if (!situation.hasTarget) return new WarpDecision { shouldWarp = false };

            Vector3 currentPosition = transform.position;
            Vector3 ambushPosition = situation.targetPosition + UnityEngine.Random.insideUnitSphere * ambushWarpDistance;
            ambushPosition = spatialReasoning.FindBestWarpPosition(currentPosition, ambushPosition);

            float ambushScore = EvaluateAmbushScore(ambushPosition, situation.targetPosition);

            return new WarpDecision
            {
                shouldWarp = ambushScore > 0.7f,
                warpDestination = ambushPosition,
                tactic = WarpTactic.Ambush,
                confidence = ambushScore,
                reasoning = $"Ambush positioning with score {ambushScore:F2}"
            };
        }

        /// <summary>
        /// Evaluate repositioning warp options
        /// </summary>
        private WarpDecision EvaluateRepositioningWarp(TacticalSituation situation)
        {
            Vector3 currentPosition = transform.position;
            Vector3 optimalPosition = spatialReasoning.FindStrategicPosition(
                currentPosition,
                SpatialReasoningSystem.PositionType.HighGround,
                warpPredictionRange
            );

            Vector3 warpPosition = spatialReasoning.FindBestWarpPosition(currentPosition, optimalPosition);
            float repositionScore = situation.positionalAdvantage < 0.3f ? 0.8f : 0.4f;

            return new WarpDecision
            {
                shouldWarp = repositionScore > 0.6f,
                warpDestination = warpPosition,
                tactic = WarpTactic.Repositioning,
                confidence = repositionScore,
                reasoning = "Improving tactical position"
            };
        }

        /// <summary>
        /// Execute the chosen warp tactic
        /// </summary>
        private void ExecuteWarpTactic(WarpDecision decision)
        {
            // Update state
            if (agentWarpStates.ContainsKey(gameObject))
            {
                var state = agentWarpStates[gameObject];
                state.lastWarpTime = Time.time;
                state.currentTactic = decision.tactic;
                state.warpCooldownRemaining = warpCooldownTime;
                agentWarpStates[gameObject] = state;
            }

            // Execute warp movement
            StartCoroutine(ExecuteWarpMovement(decision.warpDestination));

            // Update statistics
            warpUsageCount++;
            if (decision.confidence > 0.7f)
            {
                successfulWarpTactics++;
            }

            Debug.Log($"AI Warp: {decision.tactic} to {decision.warpDestination} - {decision.reasoning}");
        }

        /// <summary>
        /// Predict enemy warp movements
        /// </summary>
        private void PredictEnemyWarpMovement()
        {
            predictedEnemyWarpPositions.Clear();

            var enemies = FindObjectsOfType<GameObject>().Where(go => go.CompareTag("Enemy"));
            foreach (var enemy in enemies)
            {
                if (enemy == gameObject) continue;

                Vector3 enemyPos = enemy.transform.position;
                if (spatialReasoning.IsNearWarpZoneBoundary(enemyPos, warpPredictionRange))
                {
                    var predictedPositions = PredictEnemyWarpDestinations(enemy);
                    predictedEnemyWarpPositions.AddRange(predictedPositions);
                }
            }
        }

        // Helper methods and calculations
        private void UpdateWarpCooldowns()
        {
            var keys = new List<GameObject>(agentWarpStates.Keys);
            foreach (var agent in keys)
            {
                if (agentWarpStates.ContainsKey(agent))
                {
                    var state = agentWarpStates[agent];
                    state.warpCooldownRemaining = Mathf.Max(0f, state.warpCooldownRemaining - Time.deltaTime);
                    agentWarpStates[agent] = state;
                }
            }
        }

        private bool IsWarpReady()
        {
            return agentWarpStates.ContainsKey(gameObject) &&
                   agentWarpStates[gameObject].isWarpReady &&
                   agentWarpStates[gameObject].warpCooldownRemaining <= 0f;
        }

        private GameObject FindNearestTarget() => null; // Implement based on game's target system
        private float EvaluateTargetThreatLevel(GameObject target) => 0.5f;
        private float GetHealthRatio() => 1.0f; // Implement based on health system
        private float GetAmmoRatio() => 1.0f; // Implement based on ammo system
        private float CalculatePositionalAdvantage(Vector3 pos1, Vector3 pos2) => 0.5f;
        private int CountNearbyEnemies(Vector3 position, float range) => 0;
        private int CountNearbyAllies(Vector3 position, float range) => 0;
        private float EvaluateFlankingScore(Vector3 flankPos, Vector3 targetPos) => 0.7f;
        private float EvaluateAmbushScore(Vector3 ambushPos, Vector3 targetPos) => 0.8f;
        private List<Vector3> PredictEnemyWarpDestinations(GameObject enemy) => new List<Vector3>();

        private System.Collections.IEnumerator ExecuteWarpMovement(Vector3 destination)
        {
            // Implement smooth warp transition
            Vector3 startPos = transform.position;
            float elapsed = 0f;
            float warpDuration = 0.2f;

            while (elapsed < warpDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / warpDuration;
                transform.position = Vector3.Lerp(startPos, destination, t);
                yield return null;
            }

            transform.position = destination;
        }

        // Data structures
        [Serializable]
        public struct TacticalSituation
        {
            public bool hasTarget;
            public Vector3 targetPosition;
            public float distanceToTarget;
            public float targetThreatLevel;
            public float healthRatio;
            public float ammoRatio;
            public bool isInDanger;
            public float positionalAdvantage;
            public int nearbyEnemies;
            public int nearbyAllies;
        }

        // Public interface
        public bool IsUsingWarpZones => enableWarpZoneAwareness;
        public float GetWarpSuccessRate() => warpUsageCount > 0 ? (float)successfulWarpTactics / warpUsageCount : 0f;
        public WarpBehaviorState GetWarpState() => agentWarpStates.ContainsKey(gameObject) ? agentWarpStates[gameObject] : new WarpBehaviorState();
        public List<Vector3> GetPredictedEnemyWarpPositions() => new List<Vector3>(predictedEnemyWarpPositions);
    }
}