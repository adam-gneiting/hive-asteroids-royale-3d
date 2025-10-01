using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.AI.Algorithms
{
    /// <summary>
    /// Comprehensive difficulty scaling system with adaptive AI behavior
    /// Manages four difficulty levels: Rookie, Veteran, Ace, Legend
    /// </summary>
    public class DifficultyScalingSystem : MonoBehaviour
    {
        [Header("Difficulty Configuration")]
        [SerializeField] private DifficultyLevel globalDifficultyLevel = DifficultyLevel.Veteran;
        [SerializeField] private bool enableAdaptiveDifficulty = true;
        [SerializeField] private float adaptationRate = 0.1f;
        [SerializeField] private float performanceEvaluationInterval = 30f;

        [Header("Human-like Behavior")]
        [SerializeField] private bool enablePersonalityVariation = true;
        [SerializeField] private bool enableLearningBehavior = true;
        [SerializeField] private float personalityInfluence = 0.3f;

        [Header("Performance Monitoring")]
        [SerializeField] private bool enablePerformanceTracking = true;
        [SerializeField] private int performanceHistorySize = 100;

        // Core systems
        private readonly Dictionary<DifficultyLevel, DifficultyProfile> difficultyProfiles;
        private readonly Dictionary<GameObject, PersonalityProfile> personalityProfiles;
        private readonly Queue<PerformanceMetric> performanceHistory;
        private AdaptiveDifficultyState adaptiveState;

        // Events
        public event Action<DifficultyLevel, DifficultyLevel> OnDifficultyChanged;
        public event Action<float> OnPerformanceEvaluated;

        [Serializable]
        public struct DifficultyProfile
        {
            [Header("Core Stats")]
            public float reactionTime;
            public float aimAccuracy;
            public float movementPrecision;
            public float decisionDelay;

            [Header("Awareness")]
            public float perceptionRange;
            public float perceptionAccuracy;
            public float situationalAwareness;

            [Header("Combat Behavior")]
            public float aggressionLevel;
            public float retreatThreshold;
            public float coverUsage;
            public float teamworkLevel;

            [Header("Learning & Adaptation")]
            public float learningRate;
            public float adaptationSpeed;
            public float memoryRetention;

            [Header("Human-like Traits")]
            public float errorProbability;
            public float hesitationChance;
            public float impulsiveness;
            public float consistencyLevel;

            [Header("Tactical Abilities")]
            public float tacticalThinking;
            public float predictiveSkill;
            public float resourceManagement;
            public float positioningSkill;

            [Header("Warp Zone Usage")]
            public float warpZoneAwareness;
            public float warpTimingAccuracy;
            public float warpStrategicUsage;
            public float warpPredictionSkill;
        }

        [Serializable]
        public struct PersonalityProfile
        {
            public float aggressiveness;    // 0.0 = Defensive, 1.0 = Aggressive
            public float caution;          // 0.0 = Reckless, 1.0 = Cautious
            public float exploration;      // 0.0 = Conservative, 1.0 = Exploratory
            public float teamwork;         // 0.0 = Solo, 1.0 = Team-oriented
            public float patience;         // 0.0 = Impatient, 1.0 = Patient
            public float creativity;       // 0.0 = Predictable, 1.0 = Creative

            // Behavioral tendencies
            public float preferredRange;   // Combat range preference
            public float riskTolerance;    // Risk-taking tendency
            public float adaptability;     // Change adaptation rate
        }

        [Serializable]
        public struct AdaptiveDifficultyState
        {
            public float currentPerformanceScore;
            public float targetPerformanceScore;
            public float adaptationProgress;
            public DifficultyLevel recommendedLevel;
            public bool isAdapting;
        }

        [Serializable]
        public struct PerformanceMetric
        {
            public float timestamp;
            public float accuracy;
            public float survivalTime;
            public float damageDealt;
            public float damageTaken;
            public float objectivesCompleted;
            public float decisionSpeed;
        }

        public DifficultyScalingSystem()
        {
            difficultyProfiles = new Dictionary<DifficultyLevel, DifficultyProfile>();
            personalityProfiles = new Dictionary<GameObject, PersonalityProfile>();
            performanceHistory = new Queue<PerformanceMetric>();
            InitializeDifficultyProfiles();
        }

        private void Awake()
        {
            InitializeAdaptiveSystem();
        }

        private void Start()
        {
            if (enableAdaptiveDifficulty)
            {
                StartCoroutine(AdaptiveDifficultyCoroutine());
            }
        }

        /// <summary>
        /// Initialize all difficulty profiles with balanced parameters
        /// </summary>
        private void InitializeDifficultyProfiles()
        {
            // Rookie Level - Beginner friendly
            difficultyProfiles[DifficultyLevel.Rookie] = new DifficultyProfile
            {
                reactionTime = 0.8f,
                aimAccuracy = 0.6f,
                movementPrecision = 0.7f,
                decisionDelay = 0.5f,
                perceptionRange = 0.8f,
                perceptionAccuracy = 0.6f,
                situationalAwareness = 0.5f,
                aggressionLevel = 0.4f,
                retreatThreshold = 0.7f,
                coverUsage = 0.3f,
                teamworkLevel = 0.4f,
                learningRate = 0.1f,
                adaptationSpeed = 0.2f,
                memoryRetention = 0.5f,
                errorProbability = 0.3f,
                hesitationChance = 0.4f,
                impulsiveness = 0.6f,
                consistencyLevel = 0.5f,
                tacticalThinking = 0.3f,
                predictiveSkill = 0.2f,
                resourceManagement = 0.4f,
                positioningSkill = 0.3f,
                warpZoneAwareness = 0.2f,
                warpTimingAccuracy = 0.1f,
                warpStrategicUsage = 0.1f,
                warpPredictionSkill = 0.1f
            };

            // Veteran Level - Balanced challenge
            difficultyProfiles[DifficultyLevel.Veteran] = new DifficultyProfile
            {
                reactionTime = 0.4f,
                aimAccuracy = 0.8f,
                movementPrecision = 0.85f,
                decisionDelay = 0.3f,
                perceptionRange = 1.0f,
                perceptionAccuracy = 0.8f,
                situationalAwareness = 0.7f,
                aggressionLevel = 0.7f,
                retreatThreshold = 0.5f,
                coverUsage = 0.6f,
                teamworkLevel = 0.7f,
                learningRate = 0.3f,
                adaptationSpeed = 0.4f,
                memoryRetention = 0.7f,
                errorProbability = 0.15f,
                hesitationChance = 0.2f,
                impulsiveness = 0.4f,
                consistencyLevel = 0.7f,
                tacticalThinking = 0.6f,
                predictiveSkill = 0.5f,
                resourceManagement = 0.7f,
                positioningSkill = 0.6f,
                warpZoneAwareness = 0.6f,
                warpTimingAccuracy = 0.5f,
                warpStrategicUsage = 0.4f,
                warpPredictionSkill = 0.4f
            };

            // Ace Level - Advanced challenge
            difficultyProfiles[DifficultyLevel.Ace] = new DifficultyProfile
            {
                reactionTime = 0.2f,
                aimAccuracy = 0.95f,
                movementPrecision = 0.95f,
                decisionDelay = 0.1f,
                perceptionRange = 1.2f,
                perceptionAccuracy = 0.95f,
                situationalAwareness = 0.9f,
                aggressionLevel = 0.9f,
                retreatThreshold = 0.3f,
                coverUsage = 0.8f,
                teamworkLevel = 0.9f,
                learningRate = 0.5f,
                adaptationSpeed = 0.7f,
                memoryRetention = 0.9f,
                errorProbability = 0.05f,
                hesitationChance = 0.1f,
                impulsiveness = 0.2f,
                consistencyLevel = 0.9f,
                tacticalThinking = 0.9f,
                predictiveSkill = 0.8f,
                resourceManagement = 0.9f,
                positioningSkill = 0.9f,
                warpZoneAwareness = 0.9f,
                warpTimingAccuracy = 0.8f,
                warpStrategicUsage = 0.8f,
                warpPredictionSkill = 0.8f
            };

            // Legend Level - Expert challenge
            difficultyProfiles[DifficultyLevel.Legend] = new DifficultyProfile
            {
                reactionTime = 0.1f,
                aimAccuracy = 0.98f,
                movementPrecision = 0.98f,
                decisionDelay = 0.05f,
                perceptionRange = 1.5f,
                perceptionAccuracy = 0.98f,
                situationalAwareness = 0.95f,
                aggressionLevel = 0.95f,
                retreatThreshold = 0.2f,
                coverUsage = 0.95f,
                teamworkLevel = 0.95f,
                learningRate = 0.8f,
                adaptationSpeed = 0.9f,
                memoryRetention = 0.95f,
                errorProbability = 0.02f,
                hesitationChance = 0.05f,
                impulsiveness = 0.1f,
                consistencyLevel = 0.95f,
                tacticalThinking = 0.95f,
                predictiveSkill = 0.95f,
                resourceManagement = 0.98f,
                positioningSkill = 0.95f,
                warpZoneAwareness = 0.98f,
                warpTimingAccuracy = 0.95f,
                warpStrategicUsage = 0.95f,
                warpPredictionSkill = 0.95f
            };
        }

        /// <summary>
        /// Initialize adaptive difficulty system
        /// </summary>
        private void InitializeAdaptiveSystem()
        {
            adaptiveState = new AdaptiveDifficultyState
            {
                currentPerformanceScore = 0.5f,
                targetPerformanceScore = 0.6f,
                adaptationProgress = 0f,
                recommendedLevel = globalDifficultyLevel,
                isAdapting = false
            };
        }

        /// <summary>
        /// Get current difficulty profile for specified level
        /// </summary>
        public DifficultyProfile GetDifficultyProfile(DifficultyLevel level)
        {
            return difficultyProfiles.ContainsKey(level) ? difficultyProfiles[level] : difficultyProfiles[DifficultyLevel.Veteran];
        }

        /// <summary>
        /// Apply difficulty modifiers to AI behavior
        /// </summary>
        public DifficultyProfile ApplyDifficultyModifiers(GameObject aiAgent, DifficultyLevel level)
        {
            var baseProfile = GetDifficultyProfile(level);

            if (enablePersonalityVariation && personalityProfiles.ContainsKey(aiAgent))
            {
                var personality = personalityProfiles[aiAgent];
                baseProfile = ApplyPersonalityModifiers(baseProfile, personality);
            }

            // Add human-like uncertainty
            baseProfile = AddHumanLikeVariation(baseProfile);

            return baseProfile;
        }

        /// <summary>
        /// Generate random personality for an AI agent
        /// </summary>
        public PersonalityProfile GeneratePersonality(GameObject aiAgent)
        {
            var personality = new PersonalityProfile
            {
                aggressiveness = UnityEngine.Random.Range(0.3f, 1.0f),
                caution = UnityEngine.Random.Range(0.2f, 0.9f),
                exploration = UnityEngine.Random.Range(0.2f, 0.8f),
                teamwork = UnityEngine.Random.Range(0.4f, 0.9f),
                patience = UnityEngine.Random.Range(0.3f, 0.8f),
                creativity = UnityEngine.Random.Range(0.2f, 0.7f),
                preferredRange = UnityEngine.Random.Range(0.2f, 0.8f),
                riskTolerance = UnityEngine.Random.Range(0.1f, 0.7f),
                adaptability = UnityEngine.Random.Range(0.3f, 0.8f)
            };

            // Ensure caution and aggressiveness are inversely related
            personality.caution = 1.0f - personality.aggressiveness * 0.7f;

            personalityProfiles[aiAgent] = personality;
            return personality;
        }

        /// <summary>
        /// Apply personality modifiers to difficulty profile
        /// </summary>
        private DifficultyProfile ApplyPersonalityModifiers(DifficultyProfile baseProfile, PersonalityProfile personality)
        {
            var modifiedProfile = baseProfile;

            // Apply personality influences
            modifiedProfile.aggressionLevel = Mathf.Lerp(modifiedProfile.aggressionLevel, personality.aggressiveness, personalityInfluence);
            modifiedProfile.retreatThreshold = Mathf.Lerp(modifiedProfile.retreatThreshold, personality.caution, personalityInfluence);
            modifiedProfile.teamworkLevel = Mathf.Lerp(modifiedProfile.teamworkLevel, personality.teamwork, personalityInfluence);
            modifiedProfile.impulsiveness = Mathf.Lerp(modifiedProfile.impulsiveness, 1.0f - personality.patience, personalityInfluence);

            // Adjust tactical behavior based on creativity
            modifiedProfile.tacticalThinking *= (1.0f + personality.creativity * 0.3f);
            modifiedProfile.predictiveSkill *= (1.0f + personality.creativity * 0.2f);

            // Risk tolerance affects decision making
            modifiedProfile.hesitationChance *= (1.0f - personality.riskTolerance);
            modifiedProfile.errorProbability *= (1.0f + (1.0f - personality.riskTolerance) * 0.2f);

            return modifiedProfile;
        }

        /// <summary>
        /// Add human-like variation and uncertainty to behavior
        /// </summary>
        private DifficultyProfile AddHumanLikeVariation(DifficultyProfile profile)
        {
            var variationAmount = 0.1f; // 10% variation

            // Add slight randomness to timing
            profile.reactionTime *= UnityEngine.Random.Range(1.0f - variationAmount, 1.0f + variationAmount);
            profile.decisionDelay *= UnityEngine.Random.Range(1.0f - variationAmount, 1.0f + variationAmount);

            // Accuracy variation based on stress or fatigue
            profile.aimAccuracy *= UnityEngine.Random.Range(1.0f - variationAmount * 0.5f, 1.0f);

            // Occasional lapses in judgment
            if (UnityEngine.Random.value < profile.errorProbability)
            {
                profile.tacticalThinking *= 0.7f;
                profile.situationalAwareness *= 0.8f;
            }

            return profile;
        }

        /// <summary>
        /// Adaptive difficulty coroutine
        /// </summary>
        private IEnumerator AdaptiveDifficultyCoroutine()
        {
            while (enableAdaptiveDifficulty)
            {
                yield return new WaitForSeconds(performanceEvaluationInterval);
                EvaluatePerformanceAndAdapt();
            }
        }

        /// <summary>
        /// Evaluate player performance and adapt difficulty
        /// </summary>
        private void EvaluatePerformanceAndAdapt()
        {
            if (performanceHistory.Count < 5) return; // Need minimum data

            float averagePerformance = CalculateAveragePerformance();
            adaptiveState.currentPerformanceScore = averagePerformance;

            // Determine if adjustment is needed
            float performanceDelta = averagePerformance - adaptiveState.targetPerformanceScore;

            if (Mathf.Abs(performanceDelta) > 0.15f) // Significant difference
            {
                DifficultyLevel newLevel = CalculateRecommendedDifficulty(performanceDelta);

                if (newLevel != globalDifficultyLevel)
                {
                    AdaptDifficulty(newLevel);
                }
            }

            OnPerformanceEvaluated?.Invoke(averagePerformance);
        }

        /// <summary>
        /// Calculate average performance from recent history
        /// </summary>
        private float CalculateAveragePerformance()
        {
            if (performanceHistory.Count == 0) return 0.5f;

            float totalScore = 0f;
            int count = 0;

            foreach (var metric in performanceHistory)
            {
                // Weighted performance calculation
                float score = (metric.accuracy * 0.3f) +
                             (metric.survivalTime * 0.2f) +
                             (metric.objectivesCompleted * 0.3f) +
                             (metric.decisionSpeed * 0.2f);

                totalScore += score;
                count++;
            }

            return totalScore / count;
        }

        /// <summary>
        /// Calculate recommended difficulty based on performance delta
        /// </summary>
        private DifficultyLevel CalculateRecommendedDifficulty(float performanceDelta)
        {
            if (performanceDelta > 0.2f) // Player performing too well
            {
                return (DifficultyLevel)Mathf.Min((int)globalDifficultyLevel + 1, 3);
            }
            else if (performanceDelta < -0.2f) // Player struggling
            {
                return (DifficultyLevel)Mathf.Max((int)globalDifficultyLevel - 1, 0);
            }

            return globalDifficultyLevel;
        }

        /// <summary>
        /// Adapt difficulty to new level
        /// </summary>
        private void AdaptDifficulty(DifficultyLevel newLevel)
        {
            var oldLevel = globalDifficultyLevel;
            globalDifficultyLevel = newLevel;
            adaptiveState.recommendedLevel = newLevel;
            adaptiveState.isAdapting = true;

            OnDifficultyChanged?.Invoke(oldLevel, newLevel);

            Debug.Log($"Difficulty adapted from {oldLevel} to {newLevel}");
        }

        /// <summary>
        /// Record performance metric for adaptive system
        /// </summary>
        public void RecordPerformanceMetric(PerformanceMetric metric)
        {
            if (!enablePerformanceTracking) return;

            performanceHistory.Enqueue(metric);

            // Maintain history size limit
            while (performanceHistory.Count > performanceHistorySize)
            {
                performanceHistory.Dequeue();
            }
        }

        /// <summary>
        /// Create performance metric from current game state
        /// </summary>
        public PerformanceMetric CreatePerformanceMetric(float accuracy, float survivalTime, float damageDealt, float damageTaken, float objectivesCompleted, float decisionSpeed)
        {
            return new PerformanceMetric
            {
                timestamp = Time.time,
                accuracy = Mathf.Clamp01(accuracy),
                survivalTime = Mathf.Clamp01(survivalTime / 300f), // Normalize to 5 minutes
                damageDealt = Mathf.Clamp01(damageDealt / 1000f),
                damageTaken = Mathf.Clamp01(1.0f - (damageTaken / 1000f)),
                objectivesCompleted = Mathf.Clamp01(objectivesCompleted),
                decisionSpeed = Mathf.Clamp01(decisionSpeed)
            };
        }

        // Public interface
        public void SetGlobalDifficulty(DifficultyLevel level)
        {
            var oldLevel = globalDifficultyLevel;
            globalDifficultyLevel = level;
            OnDifficultyChanged?.Invoke(oldLevel, level);
        }

        public DifficultyLevel GetGlobalDifficulty() => globalDifficultyLevel;
        public PersonalityProfile GetPersonality(GameObject aiAgent) => personalityProfiles.ContainsKey(aiAgent) ? personalityProfiles[aiAgent] : new PersonalityProfile();
        public AdaptiveDifficultyState GetAdaptiveState() => adaptiveState;
        public float GetCurrentPerformanceScore() => adaptiveState.currentPerformanceScore;

        /// <summary>
        /// Get warp zone usage behavior based on difficulty level
        /// </summary>
        public WarpZoneBehavior GetWarpZoneBehavior(DifficultyLevel level)
        {
            var profile = GetDifficultyProfile(level);

            return new WarpZoneBehavior
            {
                useWarpZones = profile.warpZoneAwareness > 0.5f,
                warpFrequency = profile.warpStrategicUsage,
                warpAccuracy = profile.warpTimingAccuracy,
                warpPrediction = profile.warpPredictionSkill,
                tacticalWarpUsage = profile.tacticalThinking * profile.warpStrategicUsage,
                accidentalWarpChance = 1.0f - profile.warpZoneAwareness
            };
        }

        /// <summary>
        /// Determine if AI should use warp zone based on difficulty and situation
        /// </summary>
        public bool ShouldUseWarpZone(GameObject aiAgent, Vector3 currentPosition, Vector3 targetPosition, float tacticalAdvantage)
        {
            var profile = ApplyDifficultyModifiers(aiAgent, globalDifficultyLevel);
            var warpBehavior = GetWarpZoneBehavior(globalDifficultyLevel);

            // Basic awareness check
            if (!warpBehavior.useWarpZones) return false;

            // Difficulty-based decision making
            switch (globalDifficultyLevel)
            {
                case DifficultyLevel.Rookie:
                    // Rookies rarely use warps strategically, mostly accidental
                    return UnityEngine.Random.value < 0.1f || UnityEngine.Random.value < warpBehavior.accidentalWarpChance;

                case DifficultyLevel.Veteran:
                    // Veterans use warps for positioning and tactical advantage
                    return tacticalAdvantage > 0.3f && UnityEngine.Random.value < warpBehavior.warpFrequency;

                case DifficultyLevel.Ace:
                    // Aces use warps strategically for flanking and ambush tactics
                    return (tacticalAdvantage > 0.2f || Vector3.Distance(currentPosition, targetPosition) > 200f)
                           && UnityEngine.Random.value < warpBehavior.warpFrequency;

                case DifficultyLevel.Legend:
                    // Legends use warps masterfully for complex maneuvers
                    return (tacticalAdvantage > 0.1f || ShouldUseWarpForComplexManeuver(currentPosition, targetPosition))
                           && UnityEngine.Random.value < warpBehavior.warpFrequency;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Check if AI should use warp for complex tactical maneuvers
        /// </summary>
        private bool ShouldUseWarpForComplexManeuver(Vector3 current, Vector3 target)
        {
            // Legend-level AI uses warps for advanced tactics like:
            // - Baiting enemies into warp zones
            // - Creating unpredictable movement patterns
            // - Flanking through unexpected angles

            float distance = Vector3.Distance(current, target);

            // Use warp for long-distance engagement
            if (distance > 300f) return true;

            // Use warp for unpredictable positioning
            if (UnityEngine.Random.value < 0.3f) return true;

            return false;
        }

        [Serializable]
        public struct WarpZoneBehavior
        {
            public bool useWarpZones;
            public float warpFrequency;        // How often to use warps
            public float warpAccuracy;         // Timing accuracy
            public float warpPrediction;       // Ability to predict enemy warp usage
            public float tacticalWarpUsage;    // Strategic warp usage
            public float accidentalWarpChance; // Chance of accidental warping
        }
    }
}