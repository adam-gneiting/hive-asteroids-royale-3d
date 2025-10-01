using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.AI
{
    /// <summary>
    /// Advanced threat assessment system for AI bots with predictive analysis
    /// Evaluates multiple threat types and provides strategic recommendations
    /// </summary>
    public class ThreatAssessmentModule : MonoBehaviour
    {
        [Header("Detection Settings")]
        [SerializeField] private float maxDetectionRange = 200f;
        [SerializeField] private float threatUpdateInterval = 0.1f;
        [SerializeField] private LayerMask threatLayers = -1;
        [SerializeField] private int maxTrackedThreats = 10;

        [Header("Assessment Parameters")]
        [SerializeField] private float proximityWeight = 0.4f;
        [SerializeField] private float damageCapabilityWeight = 0.3f;
        [SerializeField] private float aggressionWeight = 0.2f;
        [SerializeField] private float predictiveWeight = 0.1f;

        [Header("Predictive Analysis")]
        [SerializeField] private float predictionTimeHorizon = 2f;
        [SerializeField] private bool enableTrajectoryPrediction = true;
        [SerializeField] private bool enableBehaviorPrediction = true;

        // Threat Tracking
        private Dictionary<GameObject, ThreatInfo> trackedThreats;
        private List<ThreatInfo> sortedThreats;
        private float lastAssessmentTime;

        // Spatial Analysis
        private SpatialGrid spatialGrid;
        private List<Vector3> dangerZones;
        private Dictionary<Vector3, float> heatMap;

        // Predictive Systems
        private Dictionary<GameObject, MovementPredictor> movementPredictors;
        private Dictionary<GameObject, BehaviorPattern> behaviorPatterns;

        // Neural Learning
        private NeuralThreatAnalyzer neuralAnalyzer;
        private bool enableNeuralLearning = true;

        public enum ThreatType
        {
            Player,
            Enemy,
            Environmental,
            Projectile,
            Explosive,
            Unknown
        }

        public enum ThreatLevel
        {
            Minimal,
            Low,
            Medium,
            High,
            Critical,
            Extreme
        }

        // Events
        public event Action<ThreatInfo> OnNewThreatDetected;
        public event Action<ThreatInfo> OnThreatLevelChanged;
        public event Action<Vector3> OnDangerZoneDetected;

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
            yield return StartCoroutine(ExecuteHook("pre-task", "Threat assessment initialization"));

            InitializeThreatTracking();
            InitializePredictiveSystems();

            if (enableNeuralLearning)
            {
                InitializeNeuralAnalyzer();
            }

            // Notify hook
            yield return StartCoroutine(ExecuteHook("notify", "Threat assessment system ready"));
        }

        private void InitializeComponents()
        {
            trackedThreats = new Dictionary<GameObject, ThreatInfo>();
            sortedThreats = new List<ThreatInfo>();
            dangerZones = new List<Vector3>();
            heatMap = new Dictionary<Vector3, float>();
            movementPredictors = new Dictionary<GameObject, MovementPredictor>();
            behaviorPatterns = new Dictionary<GameObject, BehaviorPattern>();

            spatialGrid = GetComponent<SpatialGrid>() ?? gameObject.AddComponent<SpatialGrid>();
        }

        private void InitializeThreatTracking()
        {
            // Initialize spatial grid for efficient threat detection
            spatialGrid.Initialize(1000f, 25f); // 1000x1000 world, 25 unit cells
        }

        private void InitializePredictiveSystems()
        {
            // Initialize movement prediction system
            foreach (var threat in trackedThreats.Keys)
            {
                if (!movementPredictors.ContainsKey(threat))
                {
                    movementPredictors[threat] = new MovementPredictor(threat.transform);
                }
            }
        }

        private void InitializeNeuralAnalyzer()
        {
            neuralAnalyzer = GetComponent<NeuralThreatAnalyzer>() ?? gameObject.AddComponent<NeuralThreatAnalyzer>();
            neuralAnalyzer.Initialize();
        }

        private void Update()
        {
            if (Time.time - lastAssessmentTime >= threatUpdateInterval)
            {
                UpdateThreatAssessment();
                lastAssessmentTime = Time.time;
            }
        }

        private void UpdateThreatAssessment()
        {
            // 1. Detect new threats and update existing ones
            DetectThreats();

            // 2. Update threat information
            UpdateThreatInfo();

            // 3. Predictive analysis
            UpdatePredictiveAnalysis();

            // 4. Calculate threat priorities
            CalculateThreatPriorities();

            // 5. Update danger zones
            UpdateDangerZones();

            // 6. Neural learning update
            if (enableNeuralLearning && neuralAnalyzer != null)
            {
                neuralAnalyzer.ProcessThreatData(trackedThreats.Values.ToArray());
            }
        }

        private void DetectThreats()
        {
            var nearbyObjects = spatialGrid.GetObjectsInRadius(transform.position, maxDetectionRange, threatLayers);
            var currentThreatIds = new HashSet<GameObject>();

            foreach (var obj in nearbyObjects)
            {
                if (obj == gameObject) continue; // Skip self

                currentThreatIds.Add(obj);

                if (!trackedThreats.ContainsKey(obj))
                {
                    // New threat detected
                    var threatInfo = CreateThreatInfo(obj);
                    trackedThreats[obj] = threatInfo;
                    OnNewThreatDetected?.Invoke(threatInfo);
                }
            }

            // Remove threats that are no longer in range
            var threatsToRemove = new List<GameObject>();
            foreach (var threatId in trackedThreats.Keys)
            {
                if (!currentThreatIds.Contains(threatId) || threatId == null)
                {
                    threatsToRemove.Add(threatId);
                }
            }

            foreach (var threatId in threatsToRemove)
            {
                RemoveThreat(threatId);
            }
        }

        private ThreatInfo CreateThreatInfo(GameObject threatObject)
        {
            var threatInfo = new ThreatInfo
            {
                threatObject = threatObject,
                threatType = DetermineThreatType(threatObject),
                firstDetectionTime = Time.time,
                lastUpdateTime = Time.time,
                position = threatObject.transform.position,
                velocity = Vector3.zero,
                threatLevel = ThreatLevel.Low
            };

            // Initialize predictors
            if (enableTrajectoryPrediction)
            {
                movementPredictors[threatObject] = new MovementPredictor(threatObject.transform);
            }

            if (enableBehaviorPrediction)
            {
                behaviorPatterns[threatObject] = new BehaviorPattern();
            }

            return threatInfo;
        }

        private ThreatType DetermineThreatType(GameObject obj)
        {
            // Determine threat type based on components and tags
            if (obj.CompareTag("Player")) return ThreatType.Player;
            if (obj.CompareTag("Enemy")) return ThreatType.Enemy;
            if (obj.GetComponent<Projectile>()) return ThreatType.Projectile;
            if (obj.GetComponent<Explosive>()) return ThreatType.Explosive;
            if (obj.GetComponent<EnvironmentalHazard>()) return ThreatType.Environmental;

            return ThreatType.Unknown;
        }

        private void UpdateThreatInfo()
        {
            foreach (var kvp in trackedThreats.ToList())
            {
                var threatObject = kvp.Key;
                var threatInfo = kvp.Value;

                if (threatObject == null)
                {
                    RemoveThreat(threatObject);
                    continue;
                }

                // Update basic info
                var newPosition = threatObject.transform.position;
                threatInfo.velocity = (newPosition - threatInfo.position) / threatUpdateInterval;
                threatInfo.position = newPosition;
                threatInfo.lastUpdateTime = Time.time;

                // Update distance
                threatInfo.distance = Vector3.Distance(transform.position, threatInfo.position);

                // Update movement predictors
                if (movementPredictors.ContainsKey(threatObject))
                {
                    movementPredictors[threatObject].UpdatePosition(newPosition, Time.time);
                }

                // Update behavior patterns
                if (behaviorPatterns.ContainsKey(threatObject))
                {
                    UpdateBehaviorPattern(threatObject, threatInfo);
                }
            }
        }

        private void UpdateBehaviorPattern(GameObject threatObject, ThreatInfo threatInfo)
        {
            var pattern = behaviorPatterns[threatObject];

            // Analyze movement patterns
            pattern.avgSpeed = (pattern.avgSpeed + threatInfo.velocity.magnitude) / 2f;
            pattern.isMovingTowardUs = Vector3.Dot(threatInfo.velocity.normalized,
                (transform.position - threatInfo.position).normalized) > 0.5f;

            // Analyze aggression patterns
            var weaponSystem = threatObject.GetComponent<WeaponSystem>();
            if (weaponSystem != null)
            {
                pattern.isShooting = weaponSystem.IsFiring;
                pattern.lastShootTime = weaponSystem.LastFireTime;
            }

            // Update aggression level
            if (pattern.isShooting && pattern.isMovingTowardUs)
            {
                pattern.aggressionLevel = Mathf.Min(1f, pattern.aggressionLevel + 0.1f);
            }
            else
            {
                pattern.aggressionLevel = Mathf.Max(0f, pattern.aggressionLevel - 0.05f);
            }
        }

        private void UpdatePredictiveAnalysis()
        {
            foreach (var kvp in trackedThreats)
            {
                var threatObject = kvp.Key;
                var threatInfo = kvp.Value;

                if (enableTrajectoryPrediction && movementPredictors.ContainsKey(threatObject))
                {
                    var predictor = movementPredictors[threatObject];
                    threatInfo.predictedPosition = predictor.PredictPosition(predictionTimeHorizon);
                    threatInfo.interceptTime = CalculateInterceptTime(threatInfo);
                }

                if (enableBehaviorPrediction && behaviorPatterns.ContainsKey(threatObject))
                {
                    var pattern = behaviorPatterns[threatObject];
                    threatInfo.predictedThreatLevel = PredictThreatLevel(threatInfo, pattern);
                }
            }
        }

        private float CalculateInterceptTime(ThreatInfo threatInfo)
        {
            if (threatInfo.velocity.magnitude < 0.1f) return float.MaxValue;

            var relativePosition = threatInfo.position - transform.position;
            var relativeVelocity = threatInfo.velocity;

            // Simple linear intercept calculation
            var timeToClosestApproach = -Vector3.Dot(relativePosition, relativeVelocity) / relativeVelocity.sqrMagnitude;
            return Mathf.Max(0f, timeToClosestApproach);
        }

        private ThreatLevel PredictThreatLevel(ThreatInfo threatInfo, BehaviorPattern pattern)
        {
            float threatScore = 0f;

            // Distance factor (closer = more threatening)
            threatScore += (1f - Mathf.Clamp01(threatInfo.distance / maxDetectionRange)) * proximityWeight;

            // Damage capability
            var weaponSystem = threatInfo.threatObject.GetComponent<WeaponSystem>();
            if (weaponSystem != null)
            {
                threatScore += (weaponSystem.GetDamageCapability() / 100f) * damageCapabilityWeight;
            }

            // Aggression level
            threatScore += pattern.aggressionLevel * aggressionWeight;

            // Predictive factors
            if (pattern.isMovingTowardUs && pattern.isShooting)
            {
                threatScore += predictiveWeight;
            }

            // Convert to threat level
            if (threatScore >= 0.9f) return ThreatLevel.Extreme;
            if (threatScore >= 0.75f) return ThreatLevel.Critical;
            if (threatScore >= 0.6f) return ThreatLevel.High;
            if (threatScore >= 0.4f) return ThreatLevel.Medium;
            if (threatScore >= 0.2f) return ThreatLevel.Low;
            return ThreatLevel.Minimal;
        }

        private void CalculateThreatPriorities()
        {
            // Sort threats by priority
            sortedThreats.Clear();
            sortedThreats.AddRange(trackedThreats.Values);

            sortedThreats.Sort((a, b) =>
            {
                // Primary sort: threat level
                int levelComparison = b.threatLevel.CompareTo(a.threatLevel);
                if (levelComparison != 0) return levelComparison;

                // Secondary sort: distance (closer first)
                return a.distance.CompareTo(b.distance);
            });

            // Limit to max tracked threats
            if (sortedThreats.Count > maxTrackedThreats)
            {
                sortedThreats.RemoveRange(maxTrackedThreats, sortedThreats.Count - maxTrackedThreats);
            }

            // Check for threat level changes
            foreach (var threat in sortedThreats)
            {
                var newLevel = PredictThreatLevel(threat, behaviorPatterns.GetValueOrDefault(threat.threatObject, new BehaviorPattern()));
                if (newLevel != threat.threatLevel)
                {
                    threat.threatLevel = newLevel;
                    OnThreatLevelChanged?.Invoke(threat);
                }
            }
        }

        private void UpdateDangerZones()
        {
            dangerZones.Clear();
            heatMap.Clear();

            // Calculate danger zones based on threat positions and predictions
            foreach (var threat in sortedThreats)
            {
                if (threat.threatLevel >= ThreatLevel.Medium)
                {
                    // Current position danger
                    AddDangerZone(threat.position, GetDangerRadius(threat));

                    // Predicted position danger
                    if (enableTrajectoryPrediction)
                    {
                        AddDangerZone(threat.predictedPosition, GetDangerRadius(threat) * 0.7f);
                    }
                }
            }

            // Emit events for new danger zones
            foreach (var zone in dangerZones)
            {
                OnDangerZoneDetected?.Invoke(zone);
            }
        }

        private void AddDangerZone(Vector3 center, float radius)
        {
            dangerZones.Add(center);

            // Add to heat map
            var gridKey = new Vector3(
                Mathf.Round(center.x / 10f) * 10f,
                Mathf.Round(center.y / 10f) * 10f,
                Mathf.Round(center.z / 10f) * 10f
            );

            if (!heatMap.ContainsKey(gridKey))
            {
                heatMap[gridKey] = 0f;
            }
            heatMap[gridKey] += radius;
        }

        private float GetDangerRadius(ThreatInfo threat)
        {
            float baseRadius = 20f;

            switch (threat.threatLevel)
            {
                case ThreatLevel.Critical:
                case ThreatLevel.Extreme:
                    return baseRadius * 2f;
                case ThreatLevel.High:
                    return baseRadius * 1.5f;
                case ThreatLevel.Medium:
                    return baseRadius;
                default:
                    return baseRadius * 0.5f;
            }
        }

        public List<GameObject> DetectThreats(Vector3 position, float range)
        {
            var threats = new List<GameObject>();
            foreach (var threat in trackedThreats.Values)
            {
                if (Vector3.Distance(position, threat.position) <= range)
                {
                    threats.Add(threat.threatObject);
                }
            }
            return threats;
        }

        public ThreatInfo GetHighestThreat()
        {
            return sortedThreats.Count > 0 ? sortedThreats[0] : null;
        }

        public List<ThreatInfo> GetThreatsInOrder()
        {
            return new List<ThreatInfo>(sortedThreats);
        }

        public float GetThreatLevelAtPosition(Vector3 position)
        {
            float totalThreat = 0f;

            foreach (var threat in trackedThreats.Values)
            {
                float distance = Vector3.Distance(position, threat.position);
                float threatContribution = Mathf.Max(0f, 1f - (distance / maxDetectionRange));
                threatContribution *= (int)threat.threatLevel / 5f; // Normalize threat level
                totalThreat += threatContribution;
            }

            return Mathf.Clamp01(totalThreat);
        }

        public bool IsPositionSafe(Vector3 position, float safetyRadius = 30f)
        {
            return GetThreatLevelAtPosition(position) < 0.3f;
        }

        private void RemoveThreat(GameObject threatObject)
        {
            trackedThreats.Remove(threatObject);
            movementPredictors.Remove(threatObject);
            behaviorPatterns.Remove(threatObject);
        }

        private System.Collections.IEnumerator ExecuteHook(string hookType, string message)
        {
            yield return new WaitForSeconds(0.01f);
            Debug.Log($"Threat Assessment Hook [{hookType}]: {message}");

            // Store threat data in memory for swarm coordination
            var memoryKey = $"swarm/threats/{hookType}";
            var threatData = new ThreatAssessmentData
            {
                totalThreats = trackedThreats.Count,
                highPriorityThreats = sortedThreats.Count(t => t.threatLevel >= ThreatLevel.High),
                dangerZoneCount = dangerZones.Count,
                timestamp = Time.time
            };
            // AIMemoryManager.Instance?.StoreThreatData(memoryKey, threatData);
        }

        private void OnDestroy()
        {
            StartCoroutine(ExecuteHook("session-end", "Threat assessment module destroyed"));
        }

        // Debug visualization
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;

            // Draw detection range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, maxDetectionRange);

            // Draw tracked threats
            foreach (var threat in trackedThreats.Values)
            {
                Color threatColor = GetThreatColor(threat.threatLevel);
                Gizmos.color = threatColor;
                Gizmos.DrawWireSphere(threat.position, 5f);

                // Draw predicted position
                if (enableTrajectoryPrediction)
                {
                    Gizmos.color = threatColor * 0.5f;
                    Gizmos.DrawWireSphere(threat.predictedPosition, 3f);
                    Gizmos.DrawLine(threat.position, threat.predictedPosition);
                }
            }

            // Draw danger zones
            Gizmos.color = Color.red;
            foreach (var zone in dangerZones)
            {
                Gizmos.DrawWireSphere(zone, 10f);
            }
        }

        private Color GetThreatColor(ThreatLevel level)
        {
            switch (level)
            {
                case ThreatLevel.Extreme: return Color.magenta;
                case ThreatLevel.Critical: return Color.red;
                case ThreatLevel.High: return Color.yellow;
                case ThreatLevel.Medium: return Color.orange;
                case ThreatLevel.Low: return Color.green;
                default: return Color.white;
            }
        }
    }

    [Serializable]
    public class ThreatInfo
    {
        public GameObject threatObject;
        public ThreatAssessmentModule.ThreatType threatType;
        public ThreatAssessmentModule.ThreatLevel threatLevel;
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 predictedPosition;
        public float distance;
        public float interceptTime;
        public float firstDetectionTime;
        public float lastUpdateTime;
        public ThreatAssessmentModule.ThreatLevel predictedThreatLevel;
    }

    [Serializable]
    public class BehaviorPattern
    {
        public float aggressionLevel = 0f;
        public float avgSpeed = 0f;
        public bool isMovingTowardUs = false;
        public bool isShooting = false;
        public float lastShootTime = 0f;
        public Vector3 lastKnownDirection = Vector3.zero;
    }

    [Serializable]
    public class ThreatAssessmentData
    {
        public int totalThreats;
        public int highPriorityThreats;
        public int dangerZoneCount;
        public float timestamp;
    }
}