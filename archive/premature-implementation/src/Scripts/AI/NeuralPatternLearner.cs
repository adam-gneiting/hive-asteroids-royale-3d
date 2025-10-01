using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.AI
{
    /// <summary>
    /// Neural pattern learning system for AI bots using WASM-accelerated neural networks
    /// Learns from player behavior, adapts strategies, and improves decision making
    /// </summary>
    public class NeuralPatternLearner : MonoBehaviour
    {
        [Header("Neural Network Configuration")]
        [SerializeField] private int inputLayerSize = 20;
        [SerializeField] private int[] hiddenLayers = { 32, 16, 8 };
        [SerializeField] private int outputLayerSize = 12;
        [SerializeField] private float learningRate = 0.001f;
        [SerializeField] private int batchSize = 32;

        [Header("Learning Parameters")]
        [SerializeField] private float explorationRate = 0.1f;
        [SerializeField] private float explorationDecay = 0.995f;
        [SerializeField] private float rewardDecayRate = 0.95f;
        [SerializeField] private int memoryCapacity = 10000;
        [SerializeField] private bool enableOnlineLearning = true;

        [Header("Pattern Types")]
        [SerializeField] private bool learnMovementPatterns = true;
        [SerializeField] private bool learnCombatPatterns = true;
        [SerializeField] private bool learnStrategicPatterns = true;
        [SerializeField] private bool learnPlayerBehavior = true;

        [Header("Performance Settings")]
        [SerializeField] private int trainingStepsPerFrame = 1;
        [SerializeField] private float trainingInterval = 0.1f;
        [SerializeField] private bool useWASMAcceleration = true;

        // Neural Networks
        private DeepQNetwork movementNetwork;
        private DeepQNetwork combatNetwork;
        private DeepQNetwork strategicNetwork;
        private PlayerBehaviorPredictor playerPredictor;

        // Experience Replay
        private ExperienceReplayBuffer experienceBuffer;
        private Queue<GameExperience> immediateExperiences;

        // Learning State
        private GameStateEncoder stateEncoder;
        private RewardCalculator rewardCalculator;
        private PatternDatabase patternDatabase;

        // Performance Tracking
        private LearningMetrics learningMetrics;
        private float lastTrainingTime;

        // WASM Integration
        private WASMNeuralEngine wasmEngine;
        private bool wasmInitialized = false;

        public enum ActionType
        {
            MoveForward,
            MoveBackward,
            MoveLeft,
            MoveRight,
            MoveUp,
            MoveDown,
            Shoot,
            Reload,
            UsePowerUp,
            TakeCover,
            Retreat,
            NoAction
        }

        public enum PatternType
        {
            Movement,
            Combat,
            Strategic,
            PlayerBehavior
        }

        // Events
        public event Action<PatternType, float> OnPatternLearned;
        public event Action<float> OnPerformanceImproved;
        public event Action<string> OnNewPatternDiscovered;

        private void Awake()
        {
            InitializeComponents();
        }

        private void Start()
        {
            StartCoroutine(InitializeWithHooks());
        }

        private System.Collections.IEnumerator InitializeWithHooks()
        {
            // Pre-task hook
            yield return StartCoroutine(ExecuteHook("pre-task", "Neural pattern learner initialization"));

            InitializeNeuralNetworks();
            InitializeLearningComponents();

            if (useWASMAcceleration)
            {
                yield return StartCoroutine(InitializeWASMEngine());
            }

            // Notify hook
            yield return StartCoroutine(ExecuteHook("notify", "Neural pattern learner ready"));
        }

        private void InitializeComponents()
        {
            experienceBuffer = new ExperienceReplayBuffer(memoryCapacity);
            immediateExperiences = new Queue<GameExperience>();
            stateEncoder = new GameStateEncoder(inputLayerSize);
            rewardCalculator = new RewardCalculator();
            patternDatabase = new PatternDatabase();
            learningMetrics = new LearningMetrics();
        }

        private void InitializeNeuralNetworks()
        {
            // Movement decision network
            if (learnMovementPatterns)
            {
                movementNetwork = new DeepQNetwork(
                    inputLayerSize,
                    hiddenLayers,
                    6, // 6 movement actions
                    learningRate
                );
            }

            // Combat decision network
            if (learnCombatPatterns)
            {
                combatNetwork = new DeepQNetwork(
                    inputLayerSize,
                    hiddenLayers,
                    4, // Shoot, Reload, UsePowerUp, TakeCover
                    learningRate
                );
            }

            // Strategic decision network
            if (learnStrategicPatterns)
            {
                strategicNetwork = new DeepQNetwork(
                    inputLayerSize,
                    hiddenLayers,
                    3, // Advance, Retreat, Hold
                    learningRate
                );
            }

            // Player behavior prediction network
            if (learnPlayerBehavior)
            {
                playerPredictor = new PlayerBehaviorPredictor(
                    inputLayerSize,
                    hiddenLayers,
                    outputLayerSize,
                    learningRate
                );
            }
        }

        private void InitializeLearningComponents()
        {
            stateEncoder.Initialize();
            rewardCalculator.Initialize();
            patternDatabase.Initialize();
        }

        private System.Collections.IEnumerator InitializeWASMEngine()
        {
            if (!useWASMAcceleration) yield break;

            wasmEngine = new WASMNeuralEngine();
            yield return StartCoroutine(wasmEngine.Initialize());

            wasmInitialized = wasmEngine.IsReady();

            if (wasmInitialized)
            {
                // Transfer networks to WASM for acceleration
                if (movementNetwork != null)
                    wasmEngine.LoadNetwork("movement", movementNetwork);
                if (combatNetwork != null)
                    wasmEngine.LoadNetwork("combat", combatNetwork);
                if (strategicNetwork != null)
                    wasmEngine.LoadNetwork("strategic", strategicNetwork);
            }
        }

        private void Update()
        {
            if (enableOnlineLearning && Time.time - lastTrainingTime >= trainingInterval)
            {
                PerformLearningStep();
                lastTrainingTime = Time.time;
            }

            ProcessImmediateExperiences();
            UpdateExplorationRate();
        }

        public void ProcessFrame(AIGameState gameState)
        {
            // Encode current state
            float[] encodedState = stateEncoder.Encode(gameState);

            // Make decisions using neural networks
            var decisions = MakeDecisions(encodedState);

            // Store experience for learning
            if (enableOnlineLearning)
            {
                var experience = new GameExperience
                {
                    state = encodedState,
                    actions = decisions,
                    timestamp = Time.time,
                    gameState = gameState
                };

                immediateExperiences.Enqueue(experience);
            }

            // Update pattern database
            patternDatabase.UpdatePatterns(gameState, decisions);
        }

        private ActionDecisions MakeDecisions(float[] state)
        {
            var decisions = new ActionDecisions();

            if (wasmInitialized && useWASMAcceleration)
            {
                // Use WASM-accelerated inference
                if (learnMovementPatterns)
                {
                    decisions.movementAction = wasmEngine.Predict("movement", state);
                }

                if (learnCombatPatterns)
                {
                    decisions.combatAction = wasmEngine.Predict("combat", state);
                }

                if (learnStrategicPatterns)
                {
                    decisions.strategicAction = wasmEngine.Predict("strategic", state);
                }
            }
            else
            {
                // Use standard neural network inference
                if (movementNetwork != null)
                {
                    decisions.movementAction = movementNetwork.Predict(state);
                }

                if (combatNetwork != null)
                {
                    decisions.combatAction = combatNetwork.Predict(state);
                }

                if (strategicNetwork != null)
                {
                    decisions.strategicAction = strategicNetwork.Predict(state);
                }
            }

            // Add exploration noise
            decisions = ApplyExploration(decisions);

            return decisions;
        }

        private ActionDecisions ApplyExploration(ActionDecisions decisions)
        {
            if (UnityEngine.Random.value < explorationRate)
            {
                // Random exploration
                if (learnMovementPatterns)
                {
                    decisions.movementAction = GetRandomAction(6);
                }

                if (learnCombatPatterns)
                {
                    decisions.combatAction = GetRandomAction(4);
                }

                if (learnStrategicPatterns)
                {
                    decisions.strategicAction = GetRandomAction(3);
                }
            }

            return decisions;
        }

        private int GetRandomAction(int actionCount)
        {
            return UnityEngine.Random.Range(0, actionCount);
        }

        private void ProcessImmediateExperiences()
        {
            while (immediateExperiences.Count > 0)
            {
                var experience = immediateExperiences.Dequeue();

                // Calculate reward for this experience
                float reward = rewardCalculator.CalculateReward(experience);
                experience.reward = reward;

                // Add to experience buffer
                experienceBuffer.Add(experience);

                // Update learning metrics
                learningMetrics.RecordExperience(experience);
            }
        }

        private void PerformLearningStep()
        {
            if (experienceBuffer.Count < batchSize) return;

            // Sample batch from experience buffer
            var batch = experienceBuffer.SampleBatch(batchSize);

            // Train networks
            for (int i = 0; i < trainingStepsPerFrame; i++)
            {
                TrainNetworks(batch);
            }

            // Update learning metrics
            learningMetrics.RecordTrainingStep();

            // Check for pattern discoveries
            CheckForNewPatterns();
        }

        private void TrainNetworks(List<GameExperience> batch)
        {
            if (wasmInitialized && useWASMAcceleration)
            {
                // Use WASM-accelerated training
                TrainWithWASM(batch);
            }
            else
            {
                // Standard training
                TrainWithCPU(batch);
            }
        }

        private void TrainWithWASM(List<GameExperience> batch)
        {
            // Prepare training data
            var states = batch.Select(e => e.state).ToArray();
            var rewards = batch.Select(e => e.reward).ToArray();

            if (learnMovementPatterns)
            {
                var actions = batch.Select(e => e.actions.movementAction).ToArray();
                wasmEngine.Train("movement", states, actions, rewards);
            }

            if (learnCombatPatterns)
            {
                var actions = batch.Select(e => e.actions.combatAction).ToArray();
                wasmEngine.Train("combat", states, actions, rewards);
            }

            if (learnStrategicPatterns)
            {
                var actions = batch.Select(e => e.actions.strategicAction).ToArray();
                wasmEngine.Train("strategic", states, actions, rewards);
            }
        }

        private void TrainWithCPU(List<GameExperience> batch)
        {
            foreach (var experience in batch)
            {
                if (movementNetwork != null)
                {
                    movementNetwork.Train(experience.state, experience.actions.movementAction, experience.reward);
                }

                if (combatNetwork != null)
                {
                    combatNetwork.Train(experience.state, experience.actions.combatAction, experience.reward);
                }

                if (strategicNetwork != null)
                {
                    strategicNetwork.Train(experience.state, experience.actions.strategicAction, experience.reward);
                }
            }
        }

        private void CheckForNewPatterns()
        {
            var discoveredPatterns = patternDatabase.AnalyzeForNewPatterns();

            foreach (var pattern in discoveredPatterns)
            {
                OnNewPatternDiscovered?.Invoke(pattern.description);

                // Emit pattern learned event
                OnPatternLearned?.Invoke(pattern.type, pattern.confidence);

                Debug.Log($"New pattern discovered: {pattern.description} (Confidence: {pattern.confidence:F2})");
            }
        }

        private void UpdateExplorationRate()
        {
            explorationRate *= explorationDecay;
            explorationRate = Mathf.Max(explorationRate, 0.01f); // Minimum exploration
        }

        public void LearnFromPlayerAction(Vector3 playerPosition, Vector3 playerVelocity, string actionType, float effectiveness)
        {
            if (!learnPlayerBehavior || playerPredictor == null) return;

            // Encode player state
            var playerState = stateEncoder.EncodePlayerState(playerPosition, playerVelocity);

            // Train player behavior predictor
            playerPredictor.LearnFromAction(playerState, actionType, effectiveness);

            // Store player pattern
            patternDatabase.RecordPlayerPattern(playerPosition, playerVelocity, actionType, effectiveness);
        }

        public Vector3 PredictPlayerMovement(Vector3 currentPosition, Vector3 currentVelocity, float predictionTime)
        {
            if (!learnPlayerBehavior || playerPredictor == null)
            {
                // Simple linear prediction
                return currentPosition + currentVelocity * predictionTime;
            }

            var playerState = stateEncoder.EncodePlayerState(currentPosition, currentVelocity);
            return playerPredictor.PredictNextPosition(playerState, predictionTime);
        }

        public float GetPatternConfidence(PatternType patternType)
        {
            return patternDatabase.GetPatternConfidence(patternType);
        }

        public LearningMetrics GetLearningMetrics()
        {
            return learningMetrics;
        }

        public void SaveNeuralNetworks(string path)
        {
            if (movementNetwork != null)
                movementNetwork.Save($"{path}/movement_network.dat");

            if (combatNetwork != null)
                combatNetwork.Save($"{path}/combat_network.dat");

            if (strategicNetwork != null)
                strategicNetwork.Save($"{path}/strategic_network.dat");

            if (playerPredictor != null)
                playerPredictor.Save($"{path}/player_predictor.dat");

            // Save pattern database
            patternDatabase.Save($"{path}/patterns.dat");
        }

        public void LoadNeuralNetworks(string path)
        {
            try
            {
                if (movementNetwork != null)
                    movementNetwork.Load($"{path}/movement_network.dat");

                if (combatNetwork != null)
                    combatNetwork.Load($"{path}/combat_network.dat");

                if (strategicNetwork != null)
                    strategicNetwork.Load($"{path}/strategic_network.dat");

                if (playerPredictor != null)
                    playerPredictor.Load($"{path}/player_predictor.dat");

                // Load pattern database
                patternDatabase.Load($"{path}/patterns.dat");

                Debug.Log("Neural networks loaded successfully");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load neural networks: {e.Message}");
            }
        }

        public void ResetLearning()
        {
            // Reset networks
            InitializeNeuralNetworks();

            // Clear experience buffer
            experienceBuffer.Clear();
            immediateExperiences.Clear();

            // Reset pattern database
            patternDatabase.Reset();

            // Reset metrics
            learningMetrics.Reset();

            // Reset exploration rate
            explorationRate = 0.1f;

            Debug.Log("Neural learning system reset");
        }

        private System.Collections.IEnumerator ExecuteHook(string hookType, string message)
        {
            yield return new WaitForSeconds(0.01f);
            Debug.Log($"Neural Pattern Learner Hook [{hookType}]: {message}");

            // Store learning metrics in memory for swarm coordination
            var memoryKey = $"swarm/neural/{hookType}";
            var neuralData = new NeuralLearningData
            {
                movementPatternConfidence = GetPatternConfidence(PatternType.Movement),
                combatPatternConfidence = GetPatternConfidence(PatternType.Combat),
                strategicPatternConfidence = GetPatternConfidence(PatternType.Strategic),
                totalExperiences = experienceBuffer.Count,
                explorationRate = this.explorationRate,
                timestamp = Time.time
            };
            // AIMemoryManager.Instance?.StoreNeuralData(memoryKey, neuralData);
        }

        private void OnDestroy()
        {
            // Cleanup WASM engine
            if (wasmInitialized)
            {
                wasmEngine?.Cleanup();
            }

            StartCoroutine(ExecuteHook("session-end", "Neural pattern learner destroyed"));
        }
    }

    [Serializable]
    public struct ActionDecisions
    {
        public int movementAction;
        public int combatAction;
        public int strategicAction;
    }

    [Serializable]
    public class GameExperience
    {
        public float[] state;
        public ActionDecisions actions;
        public float reward;
        public float timestamp;
        public AIGameState gameState;
    }

    [Serializable]
    public class NeuralLearningData
    {
        public float movementPatternConfidence;
        public float combatPatternConfidence;
        public float strategicPatternConfidence;
        public int totalExperiences;
        public float explorationRate;
        public float timestamp;
    }
}