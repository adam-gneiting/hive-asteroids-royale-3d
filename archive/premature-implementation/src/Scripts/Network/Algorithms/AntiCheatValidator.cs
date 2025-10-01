using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Network.Algorithms
{
    /// <summary>
    /// Comprehensive anti-cheat validation system with statistical analysis
    /// Based on the pseudocode algorithms in docs/Pseudocode/Networking/04_AntiCheatValidation.md
    /// </summary>
    public class AntiCheatValidator : MonoBehaviour
    {
        #region Constants
        private const float MAX_SPEED = 50.0f; // m/s maximum player speed
        private const float MAX_ACCELERATION = 20.0f; // m/s² maximum acceleration
        private const float MAX_ANGULAR_VELOCITY = 3.14f; // rad/s maximum rotation speed
        private const float MAX_SHOT_FREQUENCY = 10.0f; // shots per second
        private const float PHYSICS_TOLERANCE = 0.1f; // 10% tolerance for physics calculations

        private const float STATISTICAL_THRESHOLD = 3.0f; // Standard deviations for outlier detection
        private const int MIN_SAMPLE_SIZE = 100; // Minimum data points for analysis
        private const float ANOMALY_CONFIDENCE_THRESHOLD = 0.8f;

        private static readonly Dictionary<string, float> VALIDATION_WEIGHTS = new Dictionary<string, float>
        {
            ["PHYSICS"] = 0.4f,
            ["TIMING"] = 0.3f,
            ["CONSISTENCY"] = 0.2f,
            ["CONTEXT"] = 0.1f
        };
        #endregion

        #region Data Structures
        [Serializable]
        public class ValidationResult
        {
            public bool isValid = true;
            public float confidence = 1.0f;
            public List<Violation> violations = new List<Violation>();
            public PlayerState correctedState;
            public float suspicionLevel = 0.0f;
        }

        [Serializable]
        public class Violation
        {
            public ViolationType type;
            public Severity severity;
            public string description;
            public ValidationEvidence evidence;
            public long timestamp;
        }

        public enum ViolationType
        {
            SpeedHack = 0,
            Teleport = 1,
            RateHack = 2,
            ImpossibleAction = 3,
            TimingAnomaly = 4,
            PhysicsViolation = 5
        }

        public enum Severity
        {
            Low,
            Medium,
            High,
            Critical
        }

        [Serializable]
        public class ValidationEvidence
        {
            public Vector3 expectedPosition;
            public Vector3 actualPosition;
            public float deltaExcess;
            public float currentValue;
            public float baselineMean;
            public float baselineStdDev;
            public float percentileRank;
        }

        [Serializable]
        public class PlayerInput
        {
            public Vector3 position;
            public Vector3 velocity;
            public Quaternion rotation;
            public long timestamp;
            public List<PlayerAction> actions = new List<PlayerAction>();
        }

        [Serializable]
        public class PlayerState
        {
            public Vector3 position;
            public Vector3 velocity;
            public Quaternion rotation;
            public long timestamp;
            public long lastShotTime;
            public float health = 100f;
        }

        public enum PlayerAction
        {
            Shoot,
            Boost,
            Shield,
            SpecialAbility
        }

        [Serializable]
        public class BehaviorMetrics
        {
            public float averageSpeed;
            public float maxSpeed;
            public float accuracyPercentage;
            public float reactionTime;
            public float inputFrequency;
            public List<MovementPattern> movementPatterns = new List<MovementPattern>();
        }

        [Serializable]
        public class MovementPattern
        {
            public Vector3[] positions;
            public float[] timestamps;
            public PatternType type;
        }

        public enum PatternType
        {
            Linear,
            Circular,
            Zigzag,
            Random,
            Erratic
        }

        [Serializable]
        public class StatisticalData
        {
            public float mean;
            public float standardDeviation;
            public int sampleSize;
            public float[] percentiles = new float[101]; // 0-100th percentiles
        }

        [Serializable]
        public class AnomalyReport
        {
            public List<Anomaly> detectedAnomalies = new List<Anomaly>();
            public float overallRiskScore;
            public Action recommendedAction;
            public float confidence;
        }

        [Serializable]
        public class Anomaly
        {
            public AnomalyType type;
            public float severity;
            public float zScore;
            public string description;
            public StatisticalEvidence evidence;
        }

        public enum AnomalyType
        {
            SpeedAnomaly,
            AccuracyAnomaly,
            ReactionAnomaly,
            PatternAnomaly
        }

        public enum Action
        {
            NoAction,
            StandardMonitoring,
            EnhancedMonitoring,
            ImmediateInvestigation
        }

        [Serializable]
        public class StatisticalEvidence
        {
            public float currentValue;
            public float baselineMean;
            public float baselineStdDev;
            public float percentileRank;
        }
        #endregion

        #region Private Fields
        private readonly Dictionary<string, List<BehaviorMetrics>> playerHistories = new Dictionary<string, List<BehaviorMetrics>>();
        private readonly Dictionary<string, StatisticalData> baselineMetrics = new Dictionary<string, StatisticalData>();
        #endregion

        #region Public Methods
        /// <summary>
        /// Performs comprehensive server-side validation of player input
        /// </summary>
        public ValidationResult ServerSideValidator(
            PlayerInput clientInput,
            PlayerState previousState,
            GameContext gameContext)
        {
            var result = new ValidationResult
            {
                isValid = true,
                confidence = 1.0f,
                violations = new List<Violation>()
            };

            // Physics validation
            var physicsScore = ValidatePhysics(clientInput, previousState, gameContext);

            // Timing validation
            var timingScore = ValidateTiming(clientInput, previousState);

            // Consistency validation
            var consistencyScore = ValidateConsistency(clientInput, previousState);

            // Context validation
            var contextScore = ValidateContext(clientInput, gameContext);

            // Calculate weighted validation score
            var totalScore = (physicsScore * VALIDATION_WEIGHTS["PHYSICS"]) +
                           (timingScore * VALIDATION_WEIGHTS["TIMING"]) +
                           (consistencyScore * VALIDATION_WEIGHTS["CONSISTENCY"]) +
                           (contextScore * VALIDATION_WEIGHTS["CONTEXT"]);

            result.confidence = totalScore;

            // Determine if input is valid
            if (totalScore < 0.7f)
            {
                result.isValid = false;
                result.suspicionLevel = 1.0f - totalScore;
                result.correctedState = GenerateCorrectedState(clientInput, previousState, result.violations);
            }
            else if (totalScore < 0.9f)
            {
                // Suspicious but acceptable
                result.suspicionLevel = (0.9f - totalScore) / 0.2f;
                result.correctedState = ApplyMinorCorrections(clientInput, previousState);
            }
            else
            {
                result.suspicionLevel = 0.0f;
                result.correctedState = ApplyInput(clientInput, previousState);
            }

            return result;
        }

        /// <summary>
        /// Detects statistical anomalies in player behavior
        /// </summary>
        public AnomalyReport StatisticalAnomalyDetector(
            string playerId,
            BehaviorMetrics currentBehavior)
        {
            var report = new AnomalyReport();

            // Get player history
            if (!playerHistories.TryGetValue(playerId, out var playerHistory))
            {
                playerHistory = new List<BehaviorMetrics>();
                playerHistories[playerId] = playerHistory;
            }

            // Calculate baseline metrics if we have enough data
            var baseline = CalculateBaselineMetrics(playerHistory);

            if (baseline == null || baseline.sampleSize < MIN_SAMPLE_SIZE)
            {
                // Insufficient data for statistical analysis
                report.confidence = 0.3f;
                return report;
            }

            // Analyze current behavior against baseline
            var speedAnomaly = DetectSpeedAnomaly(currentBehavior.averageSpeed, baseline);
            var accuracyAnomaly = DetectAccuracyAnomaly(currentBehavior.accuracyPercentage, baseline);
            var reactionAnomaly = DetectReactionAnomaly(currentBehavior.reactionTime, baseline);
            var patternAnomaly = DetectPatternAnomaly(currentBehavior.movementPatterns, baseline);

            // Add significant anomalies to report
            if (speedAnomaly.zScore > STATISTICAL_THRESHOLD)
                report.detectedAnomalies.Add(speedAnomaly);

            if (accuracyAnomaly.zScore > STATISTICAL_THRESHOLD)
                report.detectedAnomalies.Add(accuracyAnomaly);

            if (reactionAnomaly.zScore > STATISTICAL_THRESHOLD)
                report.detectedAnomalies.Add(reactionAnomaly);

            if (patternAnomaly.zScore > STATISTICAL_THRESHOLD)
                report.detectedAnomalies.Add(patternAnomaly);

            // Calculate overall risk score
            var totalZScore = report.detectedAnomalies.Sum(a => a.zScore);
            var maxPossibleZScore = STATISTICAL_THRESHOLD * 4; // Four metrics
            report.overallRiskScore = Mathf.Min(totalZScore / maxPossibleZScore, 1.0f);

            // Determine confidence and recommended action
            var sampleConfidence = Mathf.Min(baseline.sampleSize / 1000.0f, 1.0f);
            report.confidence = sampleConfidence;

            if (report.overallRiskScore > 0.8f && report.confidence > ANOMALY_CONFIDENCE_THRESHOLD)
                report.recommendedAction = Action.ImmediateInvestigation;
            else if (report.overallRiskScore > 0.6f)
                report.recommendedAction = Action.EnhancedMonitoring;
            else if (report.overallRiskScore > 0.4f)
                report.recommendedAction = Action.StandardMonitoring;
            else
                report.recommendedAction = Action.NoAction;

            // Update player history
            playerHistory.Add(currentBehavior);
            if (playerHistory.Count > 1000) // Limit history size
                playerHistory.RemoveAt(0);

            return report;
        }

        /// <summary>
        /// Sanitizes and validates input data
        /// </summary>
        public (PlayerInput sanitizedInput, List<string> modifications) InputSanitizer(
            PlayerInput rawInput,
            ValidationRules validationRules)
        {
            var sanitizedInput = new PlayerInput();
            var modifications = new List<string>();

            // Sanitize position coordinates
            sanitizedInput.position = SanitizeVector3(rawInput.position, new Vector2(-1000f, 1000f), \"position\", modifications);

            // Sanitize velocity
            sanitizedInput.velocity = SanitizeVector3(rawInput.velocity, new Vector2(-100f, 100f), \"velocity\", modifications);

            // Sanitize rotation (normalize quaternion)
            sanitizedInput.rotation = SanitizeQuaternion(rawInput.rotation, modifications);

            // Sanitize timestamp
            sanitizedInput.timestamp = SanitizeTimestamp(rawInput.timestamp, modifications);

            // Sanitize actions
            sanitizedInput.actions = SanitizeActions(rawInput.actions, validationRules.allowedActions, modifications);

            return (sanitizedInput, modifications);
        }
        #endregion

        #region Private Validation Methods
        private float ValidatePhysics(PlayerInput input, PlayerState previousState, GameContext gameContext)
        {
            var score = 1.0f;
            var deltaTime = (input.timestamp - previousState.timestamp) / 1000.0f;

            // Validate position change
            var expectedPosition = PredictPosition(previousState, input, deltaTime);
            var positionDelta = Vector3.Distance(input.position, expectedPosition);
            var maxAllowedDelta = MAX_SPEED * deltaTime * (1.0f + PHYSICS_TOLERANCE);

            if (positionDelta > maxAllowedDelta)
            {
                var violation = new Violation
                {
                    type = ViolationType.SpeedHack,
                    severity = Severity.High,
                    description = \"Position change exceeds physics limits\",
                    evidence = new ValidationEvidence
                    {
                        expectedPosition = expectedPosition,
                        actualPosition = input.position,
                        deltaExcess = positionDelta - maxAllowedDelta
                    },
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                };

                var excessRatio = positionDelta / maxAllowedDelta;
                var penalty = Mathf.Min(excessRatio - 1.0f, 0.8f);
                score -= penalty;
            }

            // Validate velocity changes
            var velocityChange = (input.velocity - previousState.velocity).magnitude;
            var maxVelocityChange = MAX_ACCELERATION * deltaTime * (1.0f + PHYSICS_TOLERANCE);

            if (velocityChange > maxVelocityChange)
            {
                score -= 0.3f;
            }

            // Check for teleportation
            if (positionDelta > MAX_SPEED * deltaTime * 3.0f)
            {
                score -= 0.8f;
            }

            return Mathf.Clamp01(score);
        }

        private float ValidateTiming(PlayerInput input, PlayerState previousState)
        {
            var score = 1.0f;
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // Check for input timestamp anomalies
            var inputAge = currentTime - input.timestamp;

            if (inputAge < 0)
            {
                // Future timestamp
                score -= 0.5f;
            }
            else if (inputAge > 500)
            {
                // Very old input (>500ms)
                score -= 0.3f;
            }

            // Validate action timing
            if (input.actions.Contains(PlayerAction.Shoot))
            {
                var timeSinceLastShot = input.timestamp - previousState.lastShotTime;
                var minShotInterval = 1000.0f / MAX_SHOT_FREQUENCY; // milliseconds

                if (timeSinceLastShot < minShotInterval)
                {
                    score -= 0.6f;
                }
            }

            // Check for input sequence consistency
            var deltaTime = input.timestamp - previousState.timestamp;
            if (deltaTime <= 0 || deltaTime > 200)
            {
                score -= 0.4f;
            }

            return Mathf.Clamp01(score);
        }

        private float ValidateConsistency(PlayerInput input, PlayerState previousState)
        {
            var score = 1.0f;

            // Check for impossible state transitions
            var deltaTime = (input.timestamp - previousState.timestamp) / 1000.0f;

            // Validate rotation consistency
            var rotationDelta = Quaternion.Angle(input.rotation, previousState.rotation) * Mathf.Deg2Rad;
            var maxRotation = MAX_ANGULAR_VELOCITY * deltaTime * (1.0f + PHYSICS_TOLERANCE);

            if (rotationDelta > maxRotation)
            {
                score -= 0.2f;
            }

            return Mathf.Clamp01(score);
        }

        private float ValidateContext(PlayerInput input, GameContext gameContext)
        {
            var score = 1.0f;

            // Validate input makes sense in current game context
            // This would include checks like:
            // - Can the player perform this action in their current state?
            // - Are there any environmental constraints?
            // - Is the action consistent with game rules?

            return score;
        }

        private Anomaly DetectSpeedAnomaly(float currentSpeed, StatisticalData speedStats)
        {
            var anomaly = new Anomaly
            {
                type = AnomalyType.SpeedAnomaly
            };

            // Calculate z-score
            var zScore = Mathf.Abs((currentSpeed - speedStats.mean) / speedStats.standardDeviation);
            anomaly.zScore = zScore;

            // Determine severity
            if (zScore > 4.0f)
            {
                anomaly.severity = 1.0f; // Critical
                anomaly.description = \"Extreme speed deviation detected\";
            }
            else if (zScore > 3.0f)
            {
                anomaly.severity = 0.8f; // High
                anomaly.description = \"Significant speed anomaly detected\";
            }
            else if (zScore > 2.0f)
            {
                anomaly.severity = 0.6f; // Medium
                anomaly.description = \"Moderate speed variation detected\";
            }
            else
            {
                anomaly.severity = 0.3f; // Low
                anomaly.description = \"Minor speed variation\";
            }

            // Add evidence
            anomaly.evidence = new StatisticalEvidence
            {
                currentValue = currentSpeed,
                baselineMean = speedStats.mean,
                baselineStdDev = speedStats.standardDeviation,
                percentileRank = CalculatePercentile(currentSpeed, speedStats)
            };

            return anomaly;
        }
        #endregion

        #region Helper Methods
        private Vector3 PredictPosition(PlayerState previousState, PlayerInput input, float deltaTime)
        {
            return previousState.position + (previousState.velocity * deltaTime);
        }

        private PlayerState GenerateCorrectedState(PlayerInput input, PlayerState previousState, List<Violation> violations)
        {
            var correctedState = new PlayerState
            {
                position = previousState.position,
                velocity = Vector3.zero,
                rotation = previousState.rotation,
                timestamp = input.timestamp,
                health = previousState.health
            };

            return correctedState;
        }

        private PlayerState ApplyMinorCorrections(PlayerInput input, PlayerState previousState)
        {
            return ApplyInput(input, previousState);
        }

        private PlayerState ApplyInput(PlayerInput input, PlayerState previousState)
        {
            return new PlayerState
            {
                position = input.position,
                velocity = input.velocity,
                rotation = input.rotation,
                timestamp = input.timestamp,
                health = previousState.health,
                lastShotTime = input.actions.Contains(PlayerAction.Shoot) ? input.timestamp : previousState.lastShotTime
            };
        }

        private StatisticalData CalculateBaselineMetrics(List<BehaviorMetrics> history)
        {
            if (history.Count < MIN_SAMPLE_SIZE)
                return null;

            var speeds = history.Select(h => h.averageSpeed).ToArray();

            return new StatisticalData
            {
                mean = speeds.Average(),
                standardDeviation = CalculateStandardDeviation(speeds),
                sampleSize = speeds.Length
            };
        }

        private float CalculateStandardDeviation(float[] values)
        {
            var mean = values.Average();
            var sumOfSquares = values.Sum(v => Mathf.Pow(v - mean, 2));
            return Mathf.Sqrt(sumOfSquares / values.Length);
        }

        private float CalculatePercentile(float value, StatisticalData stats)
        {
            // Simplified percentile calculation
            return (value - stats.mean) / stats.standardDeviation;
        }

        private Anomaly DetectAccuracyAnomaly(float accuracy, StatisticalData baseline)
        {
            return new Anomaly { type = AnomalyType.AccuracyAnomaly, zScore = 0, severity = 0 };
        }

        private Anomaly DetectReactionAnomaly(float reactionTime, StatisticalData baseline)
        {
            return new Anomaly { type = AnomalyType.ReactionAnomaly, zScore = 0, severity = 0 };
        }

        private Anomaly DetectPatternAnomaly(List<MovementPattern> patterns, StatisticalData baseline)
        {
            return new Anomaly { type = AnomalyType.PatternAnomaly, zScore = 0, severity = 0 };
        }

        private Vector3 SanitizeVector3(Vector3 vector, Vector2 bounds, string fieldName, List<string> modifications)
        {
            var sanitized = vector;

            if (vector.x < bounds.x || vector.x > bounds.y ||
                vector.y < bounds.x || vector.y > bounds.y ||
                vector.z < bounds.x || vector.z > bounds.y)
            {
                sanitized.x = Mathf.Clamp(vector.x, bounds.x, bounds.y);
                sanitized.y = Mathf.Clamp(vector.y, bounds.x, bounds.y);
                sanitized.z = Mathf.Clamp(vector.z, bounds.x, bounds.y);
                modifications.Add($\"Clamped {fieldName} to valid bounds\");
            }

            return sanitized;
        }

        private Quaternion SanitizeQuaternion(Quaternion rotation, List<string> modifications)
        {
            var normalized = rotation.normalized;
            if (Quaternion.Angle(rotation, normalized) > 0.1f)
            {
                modifications.Add(\"Normalized invalid quaternion\");
            }
            return normalized;
        }

        private long SanitizeTimestamp(long timestamp, List<string> modifications)
        {
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var maxAge = 1000; // 1 second

            if (timestamp > currentTime + maxAge)
            {
                modifications.Add(\"Adjusted future timestamp\");
                return currentTime;
            }

            if (timestamp < currentTime - maxAge * 10)
            {
                modifications.Add(\"Adjusted very old timestamp\");
                return currentTime - maxAge;
            }

            return timestamp;
        }

        private List<PlayerAction> SanitizeActions(List<PlayerAction> actions, List<PlayerAction> allowedActions, List<string> modifications)
        {
            var sanitized = actions.Where(allowedActions.Contains).ToList();

            if (sanitized.Count != actions.Count)
            {
                modifications.Add(\"Removed disallowed actions\");
            }

            return sanitized;
        }
        #endregion

        #region Additional Data Structures
        [Serializable]
        public class GameContext
        {
            public string gameMode;
            public int playerCount;
            public float gameTime;
            public bool isEndGame;
        }

        [Serializable]
        public class ValidationRules
        {
            public List<PlayerAction> allowedActions = new List<PlayerAction>();
            public Vector2 positionBounds = new Vector2(-1000f, 1000f);
            public Vector2 velocityBounds = new Vector2(-100f, 100f);
        }
        #endregion
    }
}