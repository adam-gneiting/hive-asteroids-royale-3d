using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.AI.Systems
{
    /// <summary>
    /// Neural learning system for AI pattern recognition and adaptation
    /// Implements reinforcement learning and behavioral adaptation
    /// </summary>
    public class NeuralLearningSystem : MonoBehaviour
    {
        [Header("Neural Network Configuration")]
        [SerializeField] private int inputLayerSize = 32;
        [SerializeField] private int hiddenLayerSize = 64;
        [SerializeField] private int outputLayerSize = 16;
        [SerializeField] private float learningRate = 0.001f;

        [Header("Learning Parameters")]
        [SerializeField] private bool enableReinforcementLearning = true;
        [SerializeField] private float explorationRate = 0.1f;
        [SerializeField] private float discountFactor = 0.95f;
        [SerializeField] private int memorySize = 10000;

        [Header("Pattern Recognition")]
        [SerializeField] private bool enablePatternRecognition = true;
        [SerializeField] private int patternHistorySize = 100;
        [SerializeField] private float patternSimilarityThreshold = 0.8f;

        [Header("Adaptive Behavior")]
        [SerializeField] private bool enableBehaviorAdaptation = true;
        [SerializeField] private float adaptationRate = 0.05f;
        [SerializeField] private int behaviorEvaluationInterval = 50;

        // Neural network components
        private NeuralNetwork neuralNetwork;
        private ReinforcementLearner reinforcementLearner;
        private PatternRecognizer patternRecognizer;
        private BehaviorAdaptationEngine adaptationEngine;

        // Learning data structures
        private readonly Queue<LearningExperience> experienceBuffer = new Queue<LearningExperience>();
        private readonly Dictionary<string, BehaviorPattern> recognizedPatterns = new Dictionary<string, BehaviorPattern>();
        private readonly Dictionary<uint, AgentLearningProfile> agentProfiles = new Dictionary<uint, AgentLearningProfile>();

        // Performance tracking
        private readonly Dictionary<string, float> learningMetrics = new Dictionary<string, float>();
        private int totalLearningIterations = 0;
        private float averageReward = 0f;

        [Serializable]
        public struct LearningExperience
        {
            public float[] state;
            public int action;
            public float reward;
            public float[] nextState;
            public bool isTerminal;
            public float timestamp;
            public uint agentId;
            public string context;
        }

        [Serializable]
        public struct BehaviorPattern
        {
            public string patternId;
            public float[] statePattern;
            public int[] actionSequence;
            public float successRate;
            public float frequency;
            public float lastUsed;
            public string description;
        }

        [Serializable]
        public struct AgentLearningProfile
        {
            public uint agentId;
            public float learningProgress;
            public float adaptationScore;
            public Dictionary<string, float> skillLevels;
            public List<string> masterPatterns;
            public float explorationTendency;
            public float experienceCount;
        }

        [Serializable]
        public struct NeuralNetworkWeights
        {
            public float[,] inputToHiddenWeights;
            public float[] hiddenBiases;
            public float[,] hiddenToOutputWeights;
            public float[] outputBiases;
        }

        private void Awake()
        {
            InitializeNeuralSystems();
        }

        private void Start()
        {
            StartCoroutine(LearningUpdateCoroutine());
            StartCoroutine(PatternAnalysisCoroutine());
        }

        /// <summary>
        /// Initialize all neural learning systems
        /// </summary>
        private void InitializeNeuralSystems()
        {
            // Initialize neural network
            neuralNetwork = new NeuralNetwork(inputLayerSize, hiddenLayerSize, outputLayerSize, learningRate);

            // Initialize reinforcement learning
            if (enableReinforcementLearning)
            {
                reinforcementLearner = new ReinforcementLearner(explorationRate, discountFactor, memorySize);
            }

            // Initialize pattern recognition
            if (enablePatternRecognition)
            {
                patternRecognizer = new PatternRecognizer(patternHistorySize, patternSimilarityThreshold);
            }

            // Initialize behavior adaptation
            if (enableBehaviorAdaptation)
            {
                adaptationEngine = new BehaviorAdaptationEngine(adaptationRate, behaviorEvaluationInterval);
            }

            Debug.Log("Neural Learning System initialized");
        }

        /// <summary>
        /// Record learning experience for neural network training
        /// </summary>
        public void RecordExperience(uint agentId, float[] state, int action, float reward, float[] nextState, bool isTerminal, string context = "")
        {
            var experience = new LearningExperience
            {
                state = state,
                action = action,
                reward = reward,
                nextState = nextState,
                isTerminal = isTerminal,
                timestamp = Time.time,
                agentId = agentId,
                context = context
            };

            experienceBuffer.Enqueue(experience);

            // Maintain buffer size
            while (experienceBuffer.Count > memorySize)
            {
                experienceBuffer.Dequeue();
            }

            // Update agent learning profile
            UpdateAgentLearningProfile(agentId, experience);

            // Immediate learning for high-value experiences
            if (Mathf.Abs(reward) > 0.5f)
            {
                ProcessImmediateLearning(experience);
            }
        }

        /// <summary>
        /// Get AI action recommendation based on current state
        /// </summary>
        public int GetRecommendedAction(uint agentId, float[] currentState, bool useExploration = true)
        {
            if (neuralNetwork == null) return 0;

            // Check for recognized patterns first
            if (enablePatternRecognition)
            {
                var patternAction = patternRecognizer.GetPatternBasedAction(currentState);
                if (patternAction >= 0)
                {
                    return patternAction;
                }
            }

            // Use neural network for action selection
            float[] actionValues = neuralNetwork.ForwardPass(currentState);

            // Apply exploration vs exploitation
            if (useExploration && enableReinforcementLearning)
            {
                return reinforcementLearner.SelectAction(actionValues, GetAgentExplorationRate(agentId));
            }
            else
            {
                // Select best action (exploitation)
                return GetBestAction(actionValues);
            }
        }

        /// <summary>
        /// Train neural network with accumulated experiences
        /// </summary>
        public void TrainNeuralNetwork(int batchSize = 32)
        {
            if (experienceBuffer.Count < batchSize) return;

            var batch = SampleExperienceBatch(batchSize);
            var trainingData = PrepareTrainingData(batch);

            float loss = neuralNetwork.Train(trainingData.inputs, trainingData.targets);

            // Update learning metrics
            learningMetrics["training_loss"] = loss;
            learningMetrics["experience_count"] = experienceBuffer.Count;
            totalLearningIterations++;

            // Adapt learning rate based on progress
            AdaptLearningRate(loss);

            Debug.Log($"Neural network trained - Loss: {loss:F4}, Iteration: {totalLearningIterations}");
        }

        /// <summary>
        /// Recognize and learn behavioral patterns
        /// </summary>
        public void AnalyzePatterns()
        {
            if (!enablePatternRecognition || experienceBuffer.Count < 50) return;

            var recentExperiences = experienceBuffer.TakeLast(patternHistorySize).ToList();
            var detectedPatterns = patternRecognizer.DetectPatterns(recentExperiences);

            foreach (var pattern in detectedPatterns)
            {
                if (!recognizedPatterns.ContainsKey(pattern.patternId))
                {
                    recognizedPatterns[pattern.patternId] = pattern;
                    Debug.Log($"New pattern recognized: {pattern.description}");
                }
                else
                {
                    // Update existing pattern
                    var existing = recognizedPatterns[pattern.patternId];
                    existing.frequency += 1;
                    existing.lastUsed = Time.time;
                    recognizedPatterns[pattern.patternId] = existing;
                }
            }

            // Prune old or ineffective patterns
            PrunePatterns();
        }

        /// <summary>
        /// Adapt agent behavior based on learning progress
        /// </summary>
        public void AdaptAgentBehavior(uint agentId)
        {
            if (!enableBehaviorAdaptation || !agentProfiles.ContainsKey(agentId)) return;

            var profile = agentProfiles[agentId];
            var adaptations = adaptationEngine.CalculateAdaptations(profile, recognizedPatterns.Values.ToList());

            // Apply adaptations to agent
            ApplyBehaviorAdaptations(agentId, adaptations);

            // Update adaptation score
            profile.adaptationScore = CalculateAdaptationScore(profile);
            agentProfiles[agentId] = profile;

            Debug.Log($"Agent {agentId} behavior adapted - Score: {profile.adaptationScore:F2}");
        }

        /// <summary>
        /// Update agent learning profile
        /// </summary>
        private void UpdateAgentLearningProfile(uint agentId, LearningExperience experience)
        {
            if (!agentProfiles.ContainsKey(agentId))
            {
                agentProfiles[agentId] = CreateNewLearningProfile(agentId);
            }

            var profile = agentProfiles[agentId];

            // Update experience count
            profile.experienceCount++;

            // Update learning progress based on reward
            float progressIncrease = experience.reward * 0.01f;
            profile.learningProgress = Mathf.Clamp01(profile.learningProgress + progressIncrease);

            // Update skill levels based on context
            if (!string.IsNullOrEmpty(experience.context))
            {
                if (!profile.skillLevels.ContainsKey(experience.context))
                {
                    profile.skillLevels[experience.context] = 0.5f;
                }

                float skillIncrease = experience.reward > 0 ? 0.02f : -0.01f;
                profile.skillLevels[experience.context] = Mathf.Clamp01(profile.skillLevels[experience.context] + skillIncrease);
            }

            // Update exploration tendency based on success
            if (experience.reward > 0.3f)
            {
                profile.explorationTendency *= 0.99f; // Reduce exploration when successful
            }
            else if (experience.reward < -0.3f)
            {
                profile.explorationTendency = Mathf.Min(profile.explorationTendency * 1.01f, 0.5f); // Increase exploration when failing
            }

            agentProfiles[agentId] = profile;
        }

        /// <summary>
        /// Process immediate learning for high-value experiences
        /// </summary>
        private void ProcessImmediateLearning(LearningExperience experience)
        {
            // Create mini-batch with just this experience
            var batch = new List<LearningExperience> { experience };
            var trainingData = PrepareTrainingData(batch);

            // Train with higher learning rate for important experiences
            float originalLearningRate = neuralNetwork.GetLearningRate();
            neuralNetwork.SetLearningRate(originalLearningRate * 2f);

            neuralNetwork.Train(trainingData.inputs, trainingData.targets);

            // Restore original learning rate
            neuralNetwork.SetLearningRate(originalLearningRate);
        }

        /// <summary>
        /// Sample batch of experiences for training
        /// </summary>
        private List<LearningExperience> SampleExperienceBatch(int batchSize)
        {
            var experiences = experienceBuffer.ToList();
            var batch = new List<LearningExperience>();

            // Prioritized sampling - prefer high-reward experiences
            var sortedExperiences = experiences.OrderByDescending(e => Mathf.Abs(e.reward)).ToList();

            // Take 70% from high-priority experiences, 30% random
            int priorityCount = Mathf.RoundToInt(batchSize * 0.7f);
            int randomCount = batchSize - priorityCount;

            // Add priority experiences
            for (int i = 0; i < priorityCount && i < sortedExperiences.Count; i++)
            {
                batch.Add(sortedExperiences[i]);
            }

            // Add random experiences
            for (int i = 0; i < randomCount; i++)
            {
                int randomIndex = UnityEngine.Random.Range(0, experiences.Count);
                batch.Add(experiences[randomIndex]);
            }

            return batch;
        }

        /// <summary>
        /// Prepare training data from experience batch
        /// </summary>
        private (float[,] inputs, float[,] targets) PrepareTrainingData(List<LearningExperience> batch)
        {
            int batchSize = batch.Count;
            float[,] inputs = new float[batchSize, inputLayerSize];
            float[,] targets = new float[batchSize, outputLayerSize];

            for (int i = 0; i < batchSize; i++)
            {
                var experience = batch[i];

                // Set input (current state)
                for (int j = 0; j < inputLayerSize && j < experience.state.Length; j++)
                {
                    inputs[i, j] = experience.state[j];
                }

                // Calculate target Q-values
                float[] currentQValues = neuralNetwork.ForwardPass(experience.state);
                float[] nextQValues = experience.isTerminal ? new float[outputLayerSize] : neuralNetwork.ForwardPass(experience.nextState);

                // Update Q-value for taken action using Bellman equation
                float targetQ = experience.reward;
                if (!experience.isTerminal)
                {
                    targetQ += discountFactor * GetMaxQValue(nextQValues);
                }

                // Set targets
                for (int j = 0; j < outputLayerSize; j++)
                {
                    targets[i, j] = j == experience.action ? targetQ : currentQValues[j];
                }
            }

            return (inputs, targets);
        }

        /// <summary>
        /// Coroutine for continuous learning updates
        /// </summary>
        private System.Collections.IEnumerator LearningUpdateCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);

                if (experienceBuffer.Count >= 32)
                {
                    TrainNeuralNetwork(32);
                }

                // Update average reward
                if (experienceBuffer.Count > 0)
                {
                    averageReward = experienceBuffer.Average(e => e.reward);
                    learningMetrics["average_reward"] = averageReward;
                }
            }
        }

        /// <summary>
        /// Coroutine for pattern analysis
        /// </summary>
        private System.Collections.IEnumerator PatternAnalysisCoroutine()
        {
            while (enablePatternRecognition)
            {
                yield return new WaitForSeconds(5f);
                AnalyzePatterns();
            }
        }

        // Utility methods
        private AgentLearningProfile CreateNewLearningProfile(uint agentId)
        {
            return new AgentLearningProfile
            {
                agentId = agentId,
                learningProgress = 0f,
                adaptationScore = 0.5f,
                skillLevels = new Dictionary<string, float>(),
                masterPatterns = new List<string>(),
                explorationTendency = explorationRate,
                experienceCount = 0
            };
        }

        private float GetAgentExplorationRate(uint agentId)
        {
            return agentProfiles.ContainsKey(agentId) ? agentProfiles[agentId].explorationTendency : explorationRate;
        }

        private int GetBestAction(float[] actionValues)
        {
            int bestAction = 0;
            float bestValue = actionValues[0];

            for (int i = 1; i < actionValues.Length; i++)
            {
                if (actionValues[i] > bestValue)
                {
                    bestValue = actionValues[i];
                    bestAction = i;
                }
            }

            return bestAction;
        }

        private float GetMaxQValue(float[] qValues)
        {
            return qValues.Max();
        }

        private void AdaptLearningRate(float loss)
        {
            // Adaptive learning rate based on loss
            if (loss > 1.0f)
            {
                neuralNetwork.SetLearningRate(neuralNetwork.GetLearningRate() * 0.95f);
            }
            else if (loss < 0.1f)
            {
                neuralNetwork.SetLearningRate(neuralNetwork.GetLearningRate() * 1.02f);
            }
        }

        private void PrunePatterns()
        {
            var patternsToRemove = new List<string>();

            foreach (var kvp in recognizedPatterns)
            {
                var pattern = kvp.Value;

                // Remove patterns with low success rate or not used recently
                if (pattern.successRate < 0.3f || (Time.time - pattern.lastUsed) > 300f)
                {
                    patternsToRemove.Add(kvp.Key);
                }
            }

            foreach (var patternId in patternsToRemove)
            {
                recognizedPatterns.Remove(patternId);
            }
        }

        private float CalculateAdaptationScore(AgentLearningProfile profile)
        {
            float skillAverage = profile.skillLevels.Count > 0 ? profile.skillLevels.Values.Average() : 0.5f;
            float progressWeight = profile.learningProgress * 0.4f;
            float skillWeight = skillAverage * 0.4f;
            float experienceWeight = Mathf.Min(profile.experienceCount / 1000f, 1f) * 0.2f;

            return progressWeight + skillWeight + experienceWeight;
        }

        private void ApplyBehaviorAdaptations(uint agentId, List<BehaviorAdaptation> adaptations)
        {
            // Implementation would apply adaptations to the actual AI agent
            // This is a placeholder for the behavior modification system
        }

        // Public interface
        public AgentLearningProfile GetAgentProfile(uint agentId) => agentProfiles.ContainsKey(agentId) ? agentProfiles[agentId] : new AgentLearningProfile();
        public Dictionary<string, float> GetLearningMetrics() => new Dictionary<string, float>(learningMetrics);
        public List<BehaviorPattern> GetRecognizedPatterns() => recognizedPatterns.Values.ToList();
        public void SetLearningRate(float rate) => neuralNetwork?.SetLearningRate(rate);
        public void SetExplorationRate(float rate) => explorationRate = rate;
        public void SaveNeuralWeights() => neuralNetwork?.SaveWeights();
        public void LoadNeuralWeights() => neuralNetwork?.LoadWeights();
    }

    // Supporting classes (implementation stubs for modularity)
    public class NeuralNetwork
    {
        private int inputSize, hiddenSize, outputSize;
        private float learningRate;

        public NeuralNetwork(int input, int hidden, int output, float lr)
        {
            inputSize = input; hiddenSize = hidden; outputSize = output; learningRate = lr;
        }

        public float[] ForwardPass(float[] input) => new float[outputSize];
        public float Train(float[,] inputs, float[,] targets) => 0.1f;
        public float GetLearningRate() => learningRate;
        public void SetLearningRate(float rate) => learningRate = rate;
        public void SaveWeights() { }
        public void LoadWeights() { }
    }

    public class ReinforcementLearner
    {
        private float explorationRate, discountFactor;
        private int memorySize;

        public ReinforcementLearner(float exploration, float discount, int memory)
        {
            explorationRate = exploration; discountFactor = discount; memorySize = memory;
        }

        public int SelectAction(float[] actionValues, float exploration) => 0;
    }

    public class PatternRecognizer
    {
        private int historySize;
        private float threshold;

        public PatternRecognizer(int history, float thresh)
        {
            historySize = history; threshold = thresh;
        }

        public List<BehaviorPattern> DetectPatterns(List<LearningExperience> experiences) => new List<BehaviorPattern>();
        public int GetPatternBasedAction(float[] state) => -1;
    }

    public class BehaviorAdaptationEngine
    {
        private float adaptationRate;
        private int evaluationInterval;

        public BehaviorAdaptationEngine(float rate, int interval)
        {
            adaptationRate = rate; evaluationInterval = interval;
        }

        public List<BehaviorAdaptation> CalculateAdaptations(AgentLearningProfile profile, List<BehaviorPattern> patterns) => new List<BehaviorAdaptation>();
    }

    public struct BehaviorAdaptation
    {
        public string adaptationType;
        public float intensity;
        public string description;
    }
}