using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.AI.Algorithms
{
    /// <summary>
    /// Main behavior tree manager for AI decision-making
    /// Implements behavioral tree architecture with difficulty scaling
    /// </summary>
    public class BehaviorTreeManager : MonoBehaviour
    {
        [Header("Behavior Tree Configuration")]
        [SerializeField] private DifficultyLevel difficultyLevel = DifficultyLevel.Veteran;
        [SerializeField] private float behaviorUpdateInterval = 0.1f;
        [SerializeField] private bool enableNeuralLearning = true;

        // Behavior tree components
        private BehaviorNode rootNode;
        private AIBlackboard blackboard;
        private DifficultySettings currentDifficulty;
        private float lastUpdateTime;

        // Performance optimization
        private readonly Dictionary<Type, object> nodeCache = new Dictionary<Type, object>();
        private readonly Queue<BehaviorNode> nodePool = new Queue<BehaviorNode>();

        public enum NodeStatus
        {
            Success,
            Failure,
            Running
        }

        public enum AIState
        {
            Patrol,
            Hunt,
            Combat,
            Flee,
            Resource,
            Ambush
        }

        [Serializable]
        public struct DifficultySettings
        {
            public float reactionTime;
            public float aimAccuracy;
            public float movementPrecision;
            public float decisionDelay;
            public float perceptionRange;
            public float aggressionLevel;
            public float learningRate;
            public float errorProbability;
        }

        private void Awake()
        {
            InitializeBehaviorTree();
            blackboard = GetComponent<AIBlackboard>() ?? gameObject.AddComponent<AIBlackboard>();
            currentDifficulty = GetDifficultySettings(difficultyLevel);
        }

        private void Update()
        {
            if (Time.time - lastUpdateTime >= behaviorUpdateInterval)
            {
                UpdateBehaviorTree();
                lastUpdateTime = Time.time;
            }
        }

        /// <summary>
        /// Initialize the complete behavior tree structure
        /// </summary>
        private void InitializeBehaviorTree()
        {
            // Create root selector node
            var rootSelector = new SelectorNode("MainBehavior");

            // Emergency response sequence
            var emergencySequence = new SequenceNode("Emergency_Response");
            emergencySequence.AddChild(new ConditionNode("IsHealthCritical", () => IsHealthCritical()));
            emergencySequence.AddChild(new ActionNode("SeekHealthPowerup", SeekHealthPowerup));
            emergencySequence.AddChild(new ActionNode("AvoidAllThreats", AvoidAllThreats));

            // Combat engagement sequence
            var combatSequence = new SequenceNode("Combat_Engagement");
            combatSequence.AddChild(new ConditionNode("HasValidTarget", () => HasValidTarget()));

            var combatTacticsSelector = new SelectorNode("CombatTactics");

            // Aggressive attack sequence
            var aggressiveAttack = new SequenceNode("AggressiveAttack");
            aggressiveAttack.AddChild(new ConditionNode("IsAdvantageousPosition", () => IsInAdvantageousPosition()));
            aggressiveAttack.AddChild(new ActionNode("MoveToOptimalRange", MoveToOptimalRange));
            aggressiveAttack.AddChild(new ActionNode("EngageTarget", EngageTarget));

            // Defensive maneuver sequence
            var defensiveManeuver = new SequenceNode("DefensiveManeuver");
            defensiveManeuver.AddChild(new ConditionNode("IsOutnumbered", () => IsOutnumbered()));
            defensiveManeuver.AddChild(new ActionNode("SeekCover", SeekCover));
            defensiveManeuver.AddChild(new ActionNode("ReturnFire", ReturnFire));

            // Tactical retreat sequence
            var tacticalRetreat = new SequenceNode("TacticalRetreat");
            tacticalRetreat.AddChild(new ConditionNode("IsOverwhelmed", () => IsOverwhelmed()));
            tacticalRetreat.AddChild(new ActionNode("DisengageTarget", DisengageTarget));
            tacticalRetreat.AddChild(new ActionNode("RetreatToSafeArea", RetreatToSafeArea));

            combatTacticsSelector.AddChild(aggressiveAttack);
            combatTacticsSelector.AddChild(defensiveManeuver);
            combatTacticsSelector.AddChild(tacticalRetreat);
            combatSequence.AddChild(combatTacticsSelector);

            // Resource management sequence
            var resourceSequence = new SequenceNode("Resource_Management");
            resourceSequence.AddChild(new ConditionNode("NeedsResources", () => NeedsResources()));

            var resourceSelector = new SelectorNode("ResourceAcquisition");
            resourceSelector.AddChild(new ActionNode("SeekAmmoPowerup", SeekAmmoPowerup));
            resourceSelector.AddChild(new ActionNode("SeekHealthPowerup", SeekHealthPowerup));
            resourceSelector.AddChild(new ActionNode("SeekShieldPowerup", SeekShieldPowerup));
            resourceSequence.AddChild(resourceSelector);

            // Exploration patrol sequence
            var explorationSequence = new SequenceNode("Exploration_Patrol");
            explorationSequence.AddChild(new ConditionNode("NoImmediateThreats", () => NoImmediateThreats()));
            explorationSequence.AddChild(new ActionNode("ScanForTargets", ScanForTargets));
            explorationSequence.AddChild(new ActionNode("PatrolArea", PatrolArea));
            explorationSequence.AddChild(new ActionNode("SeekAdvantageousPosition", SeekAdvantageousPosition));

            // Idle wander action
            var idleWander = new ActionNode("IdleWander", IdleWander);

            // Build complete tree
            rootSelector.AddChild(emergencySequence);
            rootSelector.AddChild(combatSequence);
            rootSelector.AddChild(resourceSequence);
            rootSelector.AddChild(explorationSequence);
            rootSelector.AddChild(idleWander);

            rootNode = rootSelector;
        }

        /// <summary>
        /// Main behavior tree update loop
        /// </summary>
        private void UpdateBehaviorTree()
        {
            // Update sensors and world state
            UpdateSensors();
            AnalyzeThreatLevel();
            AssessResources();

            // Execute behavioral tree with difficulty modifiers
            var result = ExecuteBehaviorTree(rootNode);
            ApplyDifficultyScaling();

            // Update movement and actions
            ExecuteMovementPlan();
            ExecuteActionPlan();

            // Learning and adaptation
            if (enableNeuralLearning)
            {
                UpdateNeuralPatterns();
            }
        }

        /// <summary>
        /// Execute behavior tree node recursively
        /// </summary>
        private NodeStatus ExecuteBehaviorTree(BehaviorNode node)
        {
            if (node == null) return NodeStatus.Failure;

            // Apply difficulty-based decision delay
            if (ShouldDelayDecision())
            {
                return NodeStatus.Running;
            }

            return node.Execute();
        }

        /// <summary>
        /// Get difficulty settings based on level
        /// </summary>
        private DifficultySettings GetDifficultySettings(DifficultyLevel level)
        {
            switch (level)
            {
                case DifficultyLevel.Rookie:
                    return new DifficultySettings
                    {
                        reactionTime = 0.8f,
                        aimAccuracy = 0.6f,
                        movementPrecision = 0.7f,
                        decisionDelay = 0.5f,
                        perceptionRange = 0.8f,
                        aggressionLevel = 0.4f,
                        learningRate = 0.1f,
                        errorProbability = 0.3f
                    };

                case DifficultyLevel.Veteran:
                    return new DifficultySettings
                    {
                        reactionTime = 0.4f,
                        aimAccuracy = 0.8f,
                        movementPrecision = 0.85f,
                        decisionDelay = 0.3f,
                        perceptionRange = 1.0f,
                        aggressionLevel = 0.7f,
                        learningRate = 0.3f,
                        errorProbability = 0.15f
                    };

                case DifficultyLevel.Ace:
                    return new DifficultySettings
                    {
                        reactionTime = 0.2f,
                        aimAccuracy = 0.95f,
                        movementPrecision = 0.95f,
                        decisionDelay = 0.1f,
                        perceptionRange = 1.2f,
                        aggressionLevel = 0.9f,
                        learningRate = 0.5f,
                        errorProbability = 0.05f
                    };

                case DifficultyLevel.Legend:
                    return new DifficultySettings
                    {
                        reactionTime = 0.1f,
                        aimAccuracy = 0.98f,
                        movementPrecision = 0.98f,
                        decisionDelay = 0.05f,
                        perceptionRange = 1.5f,
                        aggressionLevel = 0.95f,
                        learningRate = 0.8f,
                        errorProbability = 0.02f
                    };

                default:
                    return GetDifficultySettings(DifficultyLevel.Veteran);
            }
        }

        // Condition Methods
        private bool IsHealthCritical() => blackboard.GetFloat("health") < 0.2f;
        private bool HasValidTarget() => blackboard.GetGameObject("currentTarget") != null;
        private bool IsInAdvantageousPosition() => blackboard.GetFloat("positionalAdvantage") > 0.6f;
        private bool IsOutnumbered() => blackboard.GetInt("nearbyEnemies") > blackboard.GetInt("nearbyAllies");
        private bool IsOverwhelmed() => blackboard.GetFloat("threatLevel") > 0.8f;
        private bool NeedsResources() => blackboard.GetFloat("ammo") < 0.3f || blackboard.GetFloat("health") < 0.5f;
        private bool NoImmediateThreats() => blackboard.GetFloat("threatLevel") < 0.3f;

        // Action Methods
        private NodeStatus SeekHealthPowerup() => ExecuteSeekAction("healthPowerup");
        private NodeStatus AvoidAllThreats() => ExecuteAvoidanceAction();
        private NodeStatus MoveToOptimalRange() => ExecuteMovementAction("optimalRange");
        private NodeStatus EngageTarget() => ExecuteCombatAction();
        private NodeStatus SeekCover() => ExecuteSeekAction("cover");
        private NodeStatus ReturnFire() => ExecuteDefensiveCombat();
        private NodeStatus DisengageTarget() => ExecuteDisengageAction();
        private NodeStatus RetreatToSafeArea() => ExecuteRetreatAction();
        private NodeStatus SeekAmmoPowerup() => ExecuteSeekAction("ammoPowerup");
        private NodeStatus SeekShieldPowerup() => ExecuteSeekAction("shieldPowerup");
        private NodeStatus ScanForTargets() => ExecuteScanAction();
        private NodeStatus PatrolArea() => ExecutePatrolAction();
        private NodeStatus SeekAdvantageousPosition() => ExecutePositioningAction();
        private NodeStatus IdleWander() => ExecuteWanderAction();

        // Implementation stubs for action methods
        private NodeStatus ExecuteSeekAction(string targetType) => NodeStatus.Success;
        private NodeStatus ExecuteAvoidanceAction() => NodeStatus.Success;
        private NodeStatus ExecuteMovementAction(string moveType) => NodeStatus.Success;
        private NodeStatus ExecuteCombatAction() => NodeStatus.Success;
        private NodeStatus ExecuteDefensiveCombat() => NodeStatus.Success;
        private NodeStatus ExecuteDisengageAction() => NodeStatus.Success;
        private NodeStatus ExecuteRetreatAction() => NodeStatus.Success;
        private NodeStatus ExecuteScanAction() => NodeStatus.Success;
        private NodeStatus ExecutePatrolAction() => NodeStatus.Success;
        private NodeStatus ExecutePositioningAction() => NodeStatus.Success;
        private NodeStatus ExecuteWanderAction() => NodeStatus.Success;

        // System update methods
        private void UpdateSensors() { }
        private void AnalyzeThreatLevel() { }
        private void AssessResources() { }
        private void ApplyDifficultyScaling() { }
        private void ExecuteMovementPlan() { }
        private void ExecuteActionPlan() { }
        private void UpdateNeuralPatterns() { }

        private bool ShouldDelayDecision()
        {
            return UnityEngine.Random.value < currentDifficulty.decisionDelay;
        }

        // Public interface
        public void SetDifficultyLevel(DifficultyLevel level)
        {
            difficultyLevel = level;
            currentDifficulty = GetDifficultySettings(level);
        }

        public DifficultyLevel GetCurrentDifficulty() => difficultyLevel;
        public DifficultySettings GetCurrentDifficultySettings() => currentDifficulty;
    }

    public enum DifficultyLevel
    {
        Rookie,
        Veteran,
        Ace,
        Legend
    }
}