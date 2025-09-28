using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.AI
{
    /// <summary>
    /// Advanced 3D spatial reasoning system for AI navigation and tactical positioning
    /// Handles pathfinding, obstacle avoidance, and strategic positioning in 3D space
    /// </summary>
    public class SpatialReasoningSystem : MonoBehaviour
    {
        [Header("Spatial Grid Configuration")]
        [SerializeField] private Vector3 worldBounds = new Vector3(1000f, 1000f, 1000f);
        [SerializeField] private float cellSize = 25f;
        [SerializeField] private LayerMask obstacleLayer = -1;
        [SerializeField] private LayerMask navigableLayer = -1;

        [Header("Looping Zone Configuration")]
        [SerializeField] private bool enableLoopingZones = true;
        [SerializeField] private Vector3 loopingZoneBounds = new Vector3(800f, 600f, 800f);
        [SerializeField] private float warpTransitionTime = 0.2f;
        [SerializeField] private LayerMask warpZoneLayer = -1;

        [Header("Pathfinding Settings")]
        [SerializeField] private float maxPathfindingDistance = 500f;
        [SerializeField] private int maxNodesPerFrame = 100;
        [SerializeField] private bool enableHierarchicalPathfinding = true;
        [SerializeField] private bool enableJumpPointSearch = true;

        [Header("Obstacle Avoidance")]
        [SerializeField] private float avoidanceRadius = 15f;
        [SerializeField] private float lookAheadDistance = 30f;
        [SerializeField] private int raycastSamples = 8;
        [SerializeField] private float dynamicObstacleWeight = 2f;

        [Header("Strategic Analysis")]
        [SerializeField] private bool enableCoverAnalysis = true;
        [SerializeField] private bool enableChokepointDetection = true;
        [SerializeField] private bool enableHighGroundAnalysis = true;
        [SerializeField] private float tacticalAnalysisRange = 100f;

        // Core Systems
        private SpatialGrid3D spatialGrid;
        private AStarPathfinder pathfinder;
        private ObstacleAvoidanceSystem obstacleAvoidance;
        private TacticalPositionAnalyzer tacticalAnalyzer;
        private LoopingZoneManager loopingZoneManager;

        // Spatial Data
        private Dictionary<Vector3Int, CellData> cellDatabase;
        private List<Vector3> coverPoints;
        private List<Vector3> chokepointPositions;
        private List<Vector3> highGroundPositions;
        private List<PowerUp> knownResources;

        // Performance Optimization
        private Queue<PathfindingRequest> pathfindingQueue;
        private float lastSpatialUpdate;
        private const float SPATIAL_UPDATE_INTERVAL = 0.2f;

        // Neural Learning
        private NeuralSpatialLearner spatialLearner;
        private bool enableNeuralLearning = true;

        public struct PathfindingRequest
        {
            public Vector3 start;
            public Vector3 goal;
            public PathfindingCallback callback;
            public float priority;
            public GameObject requester;
        }

        public delegate void PathfindingCallback(List<Vector3> path, bool success);

        public enum CoverQuality
        {
            None,
            Partial,
            Good,
            Excellent
        }

        public enum PositionType
        {
            Open,
            Cover,
            Chokepoint,
            HighGround,
            Ambush,
            Retreat,
            WarpZoneBoundary,
            WarpZoneInterior,
            WarpTransition
        }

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
            yield return StartCoroutine(ExecuteHook("pre-task", "Spatial reasoning system initialization"));

            InitializeSpatialGrid();
            InitializePathfinding();
            InitializeTacticalAnalysis();

            if (enableNeuralLearning)
            {
                InitializeNeuralLearning();
            }

            // Notify hook
            yield return StartCoroutine(ExecuteHook("notify", "Spatial reasoning system ready"));
        }

        private void InitializeComponents()
        {
            spatialGrid = new SpatialGrid3D();
            pathfinder = new AStarPathfinder();
            obstacleAvoidance = new ObstacleAvoidanceSystem();
            tacticalAnalyzer = new TacticalPositionAnalyzer();
            loopingZoneManager = new LoopingZoneManager();

            cellDatabase = new Dictionary<Vector3Int, CellData>();
            coverPoints = new List<Vector3>();
            chokepointPositions = new List<Vector3>();
            highGroundPositions = new List<Vector3>();
            knownResources = new List<PowerUp>();
            pathfindingQueue = new Queue<PathfindingRequest>();
        }

        private void InitializeSpatialGrid()
        {
            spatialGrid.Initialize(worldBounds, cellSize);

            // Initialize looping zone management
            if (enableLoopingZones)
            {
                loopingZoneManager.Initialize(loopingZoneBounds, warpTransitionTime);
            }

            // Build initial spatial data
            BuildSpatialDatabase();
        }

        private void InitializePathfinding()
        {
            pathfinder.Initialize(spatialGrid, maxNodesPerFrame);
            pathfinder.SetHeuristic(AStarPathfinder.HeuristicType.LoopingEuclidean3D);

            if (enableJumpPointSearch)
            {
                pathfinder.EnableJumpPointSearch();
            }

            if (enableHierarchicalPathfinding)
            {
                pathfinder.EnableHierarchicalSearch(cellSize * 4f); // Clusters are 4x cell size
            }

            // Configure looping zone pathfinding
            if (enableLoopingZones)
            {
                pathfinder.EnableLoopingZoneNavigation(loopingZoneManager);
            }
        }

        private void InitializeTacticalAnalysis()
        {
            tacticalAnalyzer.Initialize(spatialGrid, tacticalAnalysisRange);

            if (enableCoverAnalysis)
            {
                AnalyzeCoverPoints();
            }

            if (enableChokepointDetection)
            {
                DetectChokepoints();
            }

            if (enableHighGroundAnalysis)
            {
                AnalyzeHighGround();
            }
        }

        private void InitializeNeuralLearning()
        {
            spatialLearner = GetComponent<NeuralSpatialLearner>() ?? gameObject.AddComponent<NeuralSpatialLearner>();
            spatialLearner.Initialize(spatialGrid);
        }

        private void Update()
        {
            ProcessPathfindingQueue();

            if (Time.time - lastSpatialUpdate >= SPATIAL_UPDATE_INTERVAL)
            {
                UpdateSpatialData();
                lastSpatialUpdate = Time.time;
            }
        }

        private void BuildSpatialDatabase()
        {
            Vector3 minBounds = -worldBounds / 2f;
            Vector3 maxBounds = worldBounds / 2f;

            for (float x = minBounds.x; x < maxBounds.x; x += cellSize)
            {
                for (float y = minBounds.y; y < maxBounds.y; y += cellSize)
                {
                    for (float z = minBounds.z; z < maxBounds.z; z += cellSize)
                    {
                        Vector3 cellCenter = new Vector3(x, y, z);
                        Vector3Int cellCoord = spatialGrid.WorldToGrid(cellCenter);

                        var cellData = AnalyzeCell(cellCenter);
                        cellDatabase[cellCoord] = cellData;
                    }
                }
            }
        }

        private CellData AnalyzeCell(Vector3 position)
        {
            var cellData = new CellData
            {
                position = position,
                isNavigable = IsPositionNavigable(position),
                hasObstacle = HasObstacleAtPosition(position),
                coverQuality = AnalyzeCoverQuality(position),
                positionType = DeterminePositionType(position),
                threatLevel = 0f, // Updated dynamically
                lastUpdated = Time.time
            };

            // Analyze visibility from this position
            cellData.visibilityScore = CalculateVisibilityScore(position);

            // Analyze strategic value
            cellData.strategicValue = CalculateStrategicValue(position, cellData);

            return cellData;
        }

        private bool IsPositionNavigable(Vector3 position)
        {
            // Check if position is within navigable space
            Collider[] colliders = Physics.OverlapSphere(position, cellSize / 2f, navigableLayer);
            return colliders.Length > 0;
        }

        private bool HasObstacleAtPosition(Vector3 position)
        {
            // Check for static obstacles
            Collider[] obstacles = Physics.OverlapSphere(position, cellSize / 3f, obstacleLayer);
            return obstacles.Length > 0;
        }

        private CoverQuality AnalyzeCoverQuality(Vector3 position)
        {
            if (!enableCoverAnalysis) return CoverQuality.None;

            int coverDirections = 0;
            float[] angles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };

            foreach (float angle in angles)
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Ray ray = new Ray(position, direction);

                if (Physics.Raycast(ray, cellSize * 2f, obstacleLayer))
                {
                    coverDirections++;
                }
            }

            // Classify cover quality based on protected directions
            if (coverDirections >= 6) return CoverQuality.Excellent;
            if (coverDirections >= 4) return CoverQuality.Good;
            if (coverDirections >= 2) return CoverQuality.Partial;
            return CoverQuality.None;
        }

        private PositionType DeterminePositionType(Vector3 position)
        {
            var coverQuality = AnalyzeCoverQuality(position);

            if (coverQuality >= CoverQuality.Good)
            {
                return PositionType.Cover;
            }

            if (enableHighGroundAnalysis && IsHighGround(position))
            {
                return PositionType.HighGround;
            }

            if (enableChokepointDetection && IsChokepoint(position))
            {
                return PositionType.Chokepoint;
            }

            return PositionType.Open;
        }

        private bool IsHighGround(Vector3 position)
        {
            // Check if position is elevated compared to surrounding area
            float averageHeight = 0f;
            int samples = 0;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                Vector3 samplePos = position + direction * cellSize * 2f;

                RaycastHit hit;
                if (Physics.Raycast(samplePos + Vector3.up * 100f, Vector3.down, out hit, 200f))
                {
                    averageHeight += hit.point.y;
                    samples++;
                }
            }

            if (samples > 0)
            {
                averageHeight /= samples;
                return position.y > averageHeight + cellSize;
            }

            return false;
        }

        private bool IsChokepoint(Vector3 position)
        {
            // A chokepoint is a narrow passage between obstacles
            int blockedDirections = 0;
            float[] angles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };

            foreach (float angle in angles)
            {
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;

                if (Physics.Raycast(position, direction, cellSize * 3f, obstacleLayer))
                {
                    blockedDirections++;
                }
            }

            // Chokepoint if most directions are blocked but some are open
            return blockedDirections >= 5 && blockedDirections < 8;
        }

        private float CalculateVisibilityScore(Vector3 position)
        {
            float visibilityScore = 0f;
            int sampleCount = 16;

            for (int i = 0; i < sampleCount; i++)
            {
                float angle = (360f / sampleCount) * i;
                Vector3 direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;

                Ray ray = new Ray(position + Vector3.up, direction);
                float maxDistance = tacticalAnalysisRange;

                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, maxDistance, obstacleLayer))
                {
                    visibilityScore += hit.distance / maxDistance;
                }
                else
                {
                    visibilityScore += 1f; // Full visibility in this direction
                }
            }

            return visibilityScore / sampleCount;
        }

        private float CalculateStrategicValue(Vector3 position, CellData cellData)
        {
            float value = 0f;

            // Base navigability
            if (cellData.isNavigable) value += 1f;

            // Cover bonus
            value += (int)cellData.coverQuality * 0.5f;

            // Visibility bonus
            value += cellData.visibilityScore * 0.3f;

            // Position type bonuses
            switch (cellData.positionType)
            {
                case PositionType.HighGround:
                    value += 1.5f;
                    break;
                case PositionType.Cover:
                    value += 1.2f;
                    break;
                case PositionType.Chokepoint:
                    value += 0.8f;
                    break;
            }

            // Distance to resources
            float nearestResourceDistance = GetDistanceToNearestResource(position);
            if (nearestResourceDistance < 100f)
            {
                value += (100f - nearestResourceDistance) / 100f * 0.5f;
            }

            return value;
        }

        public void RequestPath(Vector3 start, Vector3 goal, PathfindingCallback callback, float priority = 1f, GameObject requester = null)
        {
            var request = new PathfindingRequest
            {
                start = start,
                goal = goal,
                callback = callback,
                priority = priority,
                requester = requester
            };

            pathfindingQueue.Enqueue(request);
        }

        private void ProcessPathfindingQueue()
        {
            if (pathfindingQueue.Count == 0) return;

            var request = pathfindingQueue.Dequeue();
            var path = pathfinder.FindPath(request.start, request.goal);

            bool success = path != null && path.Count > 0;
            request.callback?.Invoke(path, success);

            // Neural learning
            if (enableNeuralLearning && spatialLearner != null)
            {
                spatialLearner.LearnFromPath(request.start, request.goal, path, success);
            }
        }

        public Vector3 GetAvoidanceVector(Vector3 position, Vector3 velocity)
        {
            return obstacleAvoidance.GetAvoidanceVector(position, velocity, avoidanceRadius, lookAheadDistance);
        }

        public List<Vector3> GetNearbyResources(Vector3 position, float range)
        {
            var nearbyResources = new List<Vector3>();

            foreach (var resource in knownResources)
            {
                if (resource != null && Vector3.Distance(position, resource.transform.position) <= range)
                {
                    nearbyResources.Add(resource.transform.position);
                }
            }

            return nearbyResources;
        }

        public Vector3 FindBestCoverPosition(Vector3 fromPosition, Vector3 threatPosition, float searchRadius = 50f)
        {
            Vector3 bestPosition = fromPosition;
            float bestScore = -1f;

            var potentialPositions = GetPositionsInRadius(fromPosition, searchRadius);

            foreach (var position in potentialPositions)
            {
                var cellCoord = spatialGrid.WorldToGrid(position);
                if (!cellDatabase.ContainsKey(cellCoord)) continue;

                var cellData = cellDatabase[cellCoord];

                if (cellData.coverQuality < CoverQuality.Partial) continue;

                // Calculate cover score
                float coverScore = (int)cellData.coverQuality / 4f;

                // Distance penalty (closer to original position is better)
                float distancePenalty = Vector3.Distance(position, fromPosition) / searchRadius;

                // Threat visibility penalty
                float threatVisibilityPenalty = CanSeePosition(threatPosition, position) ? 0.5f : 0f;

                float totalScore = coverScore - distancePenalty - threatVisibilityPenalty;

                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    bestPosition = position;
                }
            }

            return bestPosition;
        }

        public Vector3 FindStrategicPosition(Vector3 currentPosition, PositionType preferredType, float searchRadius = 100f)
        {
            Vector3 bestPosition = currentPosition;
            float bestScore = -1f;

            var potentialPositions = GetPositionsInRadius(currentPosition, searchRadius);

            foreach (var position in potentialPositions)
            {
                var cellCoord = spatialGrid.WorldToGrid(position);
                if (!cellDatabase.ContainsKey(cellCoord)) continue;

                var cellData = cellDatabase[cellCoord];

                if (!cellData.isNavigable) continue;

                float score = cellData.strategicValue;

                // Bonus for preferred position type
                if (cellData.positionType == preferredType)
                {
                    score += 2f;
                }

                // Distance penalty
                float distance = Vector3.Distance(position, currentPosition);
                score -= distance / searchRadius;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestPosition = position;
                }
            }

            return bestPosition;
        }

        public void UpdateSpatialData()
        {
            // Update dynamic spatial information
            UpdateThreatLevels();
            UpdateResourceLocations();

            // Neural learning update
            if (enableNeuralLearning && spatialLearner != null)
            {
                spatialLearner.UpdateSpatialKnowledge(cellDatabase);
            }
        }

        private void UpdateThreatLevels()
        {
            // This would be called by the threat assessment system
            // to update threat levels in spatial cells
        }

        private void UpdateResourceLocations()
        {
            knownResources.Clear();
            var resources = FindObjectsOfType<PowerUp>();
            knownResources.AddRange(resources.Where(r => r != null));
        }

        private void AnalyzeCoverPoints()
        {
            coverPoints.Clear();

            foreach (var kvp in cellDatabase)
            {
                var cellData = kvp.Value;
                if (cellData.coverQuality >= CoverQuality.Good)
                {
                    coverPoints.Add(cellData.position);
                }
            }
        }

        private void DetectChokepoints()
        {
            chokepointPositions.Clear();

            foreach (var kvp in cellDatabase)
            {
                var cellData = kvp.Value;
                if (cellData.positionType == PositionType.Chokepoint)
                {
                    chokepointPositions.Add(cellData.position);
                }
            }
        }

        private void AnalyzeHighGround()
        {
            highGroundPositions.Clear();

            foreach (var kvp in cellDatabase)
            {
                var cellData = kvp.Value;
                if (cellData.positionType == PositionType.HighGround)
                {
                    highGroundPositions.Add(cellData.position);
                }
            }
        }

        private List<Vector3> GetPositionsInRadius(Vector3 center, float radius)
        {
            var positions = new List<Vector3>();
            var centerCell = spatialGrid.WorldToGrid(center);
            int cellRadius = Mathf.CeilToInt(radius / cellSize);

            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    for (int z = -cellRadius; z <= cellRadius; z++)
                    {
                        var cellCoord = centerCell + new Vector3Int(x, y, z);
                        if (cellDatabase.ContainsKey(cellCoord))
                        {
                            var position = cellDatabase[cellCoord].position;
                            if (Vector3.Distance(center, position) <= radius)
                            {
                                positions.Add(position);
                            }
                        }
                    }
                }
            }

            return positions;
        }

        private bool CanSeePosition(Vector3 from, Vector3 to)
        {
            Vector3 direction = (to - from).normalized;
            float distance = Vector3.Distance(from, to);

            Ray ray = new Ray(from + Vector3.up, direction);
            return !Physics.Raycast(ray, distance, obstacleLayer);
        }

        private float GetDistanceToNearestResource(Vector3 position)
        {
            float minDistance = float.MaxValue;

            foreach (var resource in knownResources)
            {
                if (resource != null)
                {
                    float distance = Vector3.Distance(position, resource.transform.position);
                    minDistance = Mathf.Min(minDistance, distance);
                }
            }

            return minDistance;
        }

        public List<Vector3> GetCoverPoints() => new List<Vector3>(coverPoints);
        public List<Vector3> GetChokepointPositions() => new List<Vector3>(chokepointPositions);
        public List<Vector3> GetHighGroundPositions() => new List<Vector3>(highGroundPositions);

        /// <summary>
        /// Calculate looping-aware distance between two points
        /// </summary>
        public float CalculateLoopingDistance(Vector3 from, Vector3 to)
        {
            if (!enableLoopingZones) return Vector3.Distance(from, to);
            return loopingZoneManager.CalculateLoopingDistance(from, to);
        }

        /// <summary>
        /// Find optimal warp zone usage for navigation
        /// </summary>
        public Vector3 FindBestWarpPosition(Vector3 currentPosition, Vector3 targetPosition)
        {
            if (!enableLoopingZones) return targetPosition;

            var warpPositions = loopingZoneManager.GetWarpPositions(currentPosition, targetPosition);
            if (warpPositions.Count == 0) return targetPosition;

            Vector3 bestWarpPosition = currentPosition;
            float bestScore = float.MaxValue;

            foreach (var warpPos in warpPositions)
            {
                float distanceToWarp = Vector3.Distance(currentPosition, warpPos);
                float distanceAfterWarp = loopingZoneManager.CalculateDistanceAfterWarp(warpPos, targetPosition);
                float totalDistance = distanceToWarp + distanceAfterWarp;

                // Consider threat levels in warp zones
                float threatScore = GetThreatLevelInPath(currentPosition, warpPos) * 10f;
                float totalScore = totalDistance + threatScore;

                if (totalScore < bestScore)
                {
                    bestScore = totalScore;
                    bestWarpPosition = warpPos;
                }
            }

            return bestWarpPosition;
        }

        /// <summary>
        /// Check if position is near a warp zone boundary
        /// </summary>
        public bool IsNearWarpZoneBoundary(Vector3 position, float threshold = 50f)
        {
            if (!enableLoopingZones) return false;
            return loopingZoneManager.IsNearBoundary(position, threshold);
        }

        /// <summary>
        /// Get strategic warp positions for flanking maneuvers
        /// </summary>
        public List<Vector3> GetFlankingWarpPositions(Vector3 targetPosition, Vector3 selfPosition)
        {
            if (!enableLoopingZones) return new List<Vector3>();
            return loopingZoneManager.GetFlankingPositions(targetPosition, selfPosition);
        }

        /// <summary>
        /// Calculate threat level along a path
        /// </summary>
        private float GetThreatLevelInPath(Vector3 start, Vector3 end)
        {
            // Sample threat levels along path
            int samples = 5;
            float totalThreat = 0f;

            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                Vector3 samplePos = Vector3.Lerp(start, end, t);

                var cellCoord = spatialGrid.WorldToGrid(samplePos);
                if (cellDatabase.ContainsKey(cellCoord))
                {
                    totalThreat += cellDatabase[cellCoord].threatLevel;
                }
            }

            return totalThreat / (samples + 1);
        }

        private System.Collections.IEnumerator ExecuteHook(string hookType, string message)
        {
            yield return new WaitForSeconds(0.01f);
            Debug.Log($"Spatial Reasoning Hook [{hookType}]: {message}");

            // Store spatial data in memory for swarm coordination
            var memoryKey = $"swarm/spatial/{hookType}";
            var spatialData = new SpatialReasoningData
            {
                coverPointCount = coverPoints.Count,
                chokepointCount = chokepointPositions.Count,
                highGroundCount = highGroundPositions.Count,
                knownResourceCount = knownResources.Count,
                timestamp = Time.time
            };
            // AIMemoryManager.Instance?.StoreSpatialData(memoryKey, spatialData);
        }

        private void OnDestroy()
        {
            StartCoroutine(ExecuteHook("session-end", "Spatial reasoning system destroyed"));
        }

        // Debug visualization
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;

            // Draw tactical analysis range
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, tacticalAnalysisRange);

            // Draw cover points
            Gizmos.color = Color.green;
            foreach (var coverPoint in coverPoints)
            {
                Gizmos.DrawWireCube(coverPoint, Vector3.one * 2f);
            }

            // Draw chokepoints
            Gizmos.color = Color.yellow;
            foreach (var chokepoint in chokepointPositions)
            {
                Gizmos.DrawWireCube(chokepoint, Vector3.one * 3f);
            }

            // Draw high ground
            Gizmos.color = Color.blue;
            foreach (var highGround in highGroundPositions)
            {
                Gizmos.DrawWireCube(highGround, Vector3.one * 2.5f);
            }
        }
    }

    [Serializable]
    public struct CellData
    {
        public Vector3 position;
        public bool isNavigable;
        public bool hasObstacle;
        public SpatialReasoningSystem.CoverQuality coverQuality;
        public SpatialReasoningSystem.PositionType positionType;
        public float threatLevel;
        public float visibilityScore;
        public float strategicValue;
        public float lastUpdated;
    }

    [Serializable]
    public class SpatialReasoningData
    {
        public int coverPointCount;
        public int chokepointCount;
        public int highGroundCount;
        public int knownResourceCount;
        public float timestamp;
    }

    /// <summary>
    /// Manages looping zone mechanics and warp navigation
    /// </summary>
    public class LoopingZoneManager
    {
        private Vector3 zoneBounds;
        private float transitionTime;
        private Vector3 zoneCenter;
        private List<Vector3> warpBoundaries;

        public void Initialize(Vector3 bounds, float warpTime)
        {
            zoneBounds = bounds;
            transitionTime = warpTime;
            zoneCenter = Vector3.zero; // Assumes zone is centered at origin

            // Calculate warp boundaries (edges of the looping zone)
            warpBoundaries = new List<Vector3>
            {
                new Vector3(bounds.x / 2, 0, 0),    // Right boundary
                new Vector3(-bounds.x / 2, 0, 0),   // Left boundary
                new Vector3(0, 0, bounds.z / 2),    // Front boundary
                new Vector3(0, 0, -bounds.z / 2),   // Back boundary
                new Vector3(0, bounds.y / 2, 0),    // Top boundary
                new Vector3(0, -bounds.y / 2, 0)    // Bottom boundary
            };
        }

        public float CalculateLoopingDistance(Vector3 from, Vector3 to)
        {
            // Calculate both direct distance and wrapped distance
            float directDistance = Vector3.Distance(from, to);

            // Calculate wrapped distances through each boundary
            float minWrappedDistance = directDistance;

            // Check X-axis wrapping
            Vector3 wrappedTo = to;
            if (Mathf.Abs(to.x - from.x) > zoneBounds.x / 2)
            {
                wrappedTo.x = to.x > from.x ? to.x - zoneBounds.x : to.x + zoneBounds.x;
                minWrappedDistance = Mathf.Min(minWrappedDistance, Vector3.Distance(from, wrappedTo));
            }

            // Check Z-axis wrapping
            wrappedTo = to;
            if (Mathf.Abs(to.z - from.z) > zoneBounds.z / 2)
            {
                wrappedTo.z = to.z > from.z ? to.z - zoneBounds.z : to.z + zoneBounds.z;
                minWrappedDistance = Mathf.Min(minWrappedDistance, Vector3.Distance(from, wrappedTo));
            }

            // Check Y-axis wrapping (if vertical looping is enabled)
            wrappedTo = to;
            if (Mathf.Abs(to.y - from.y) > zoneBounds.y / 2)
            {
                wrappedTo.y = to.y > from.y ? to.y - zoneBounds.y : to.y + zoneBounds.y;
                minWrappedDistance = Mathf.Min(minWrappedDistance, Vector3.Distance(from, wrappedTo));
            }

            return minWrappedDistance;
        }

        public List<Vector3> GetWarpPositions(Vector3 from, Vector3 to)
        {
            var warpPositions = new List<Vector3>();

            // Check if warping would be beneficial
            float directDistance = Vector3.Distance(from, to);

            foreach (var boundary in warpBoundaries)
            {
                Vector3 warpEntry = GetNearestPointOnBoundary(from, boundary);
                Vector3 warpExit = GetWarpExitPosition(warpEntry, to);

                float warpDistance = Vector3.Distance(from, warpEntry) + Vector3.Distance(warpExit, to);

                // Only consider warp if it's beneficial
                if (warpDistance < directDistance * 0.8f) // 20% improvement threshold
                {
                    warpPositions.Add(warpEntry);
                }
            }

            return warpPositions;
        }

        public bool IsNearBoundary(Vector3 position, float threshold)
        {
            return Mathf.Abs(position.x) > (zoneBounds.x / 2 - threshold) ||
                   Mathf.Abs(position.z) > (zoneBounds.z / 2 - threshold) ||
                   Mathf.Abs(position.y) > (zoneBounds.y / 2 - threshold);
        }

        public List<Vector3> GetFlankingPositions(Vector3 target, Vector3 self)
        {
            var flankingPositions = new List<Vector3>();

            // Calculate flanking positions using warp mechanics
            Vector3 toTarget = (target - self).normalized;
            Vector3 rightFlank = Vector3.Cross(toTarget, Vector3.up).normalized;
            Vector3 leftFlank = -rightFlank;

            // Generate flanking positions through warp zones
            foreach (var boundary in warpBoundaries)
            {
                Vector3 flankRight = target + rightFlank * 100f;
                Vector3 flankLeft = target + leftFlank * 100f;

                Vector3 warpFlankRight = GetWarpExitPosition(boundary, flankRight);
                Vector3 warpFlankLeft = GetWarpExitPosition(boundary, flankLeft);

                if (IsValidFlankingPosition(warpFlankRight, target, self))
                    flankingPositions.Add(warpFlankRight);

                if (IsValidFlankingPosition(warpFlankLeft, target, self))
                    flankingPositions.Add(warpFlankLeft);
            }

            return flankingPositions;
        }

        public float CalculateDistanceAfterWarp(Vector3 warpEntry, Vector3 target)
        {
            Vector3 warpExit = GetWarpExitPosition(warpEntry, target);
            return Vector3.Distance(warpExit, target);
        }

        private Vector3 GetNearestPointOnBoundary(Vector3 position, Vector3 boundary)
        {
            // Project position onto the boundary plane
            Vector3 projectedPos = position;

            if (Mathf.Abs(boundary.x) > 0.1f) // X boundary
            {
                projectedPos.x = boundary.x;
            }
            else if (Mathf.Abs(boundary.z) > 0.1f) // Z boundary
            {
                projectedPos.z = boundary.z;
            }
            else if (Mathf.Abs(boundary.y) > 0.1f) // Y boundary
            {
                projectedPos.y = boundary.y;
            }

            return projectedPos;
        }

        private Vector3 GetWarpExitPosition(Vector3 warpEntry, Vector3 target)
        {
            // Calculate where the entity would exit after warping
            Vector3 warpExit = warpEntry;

            // Apply looping zone transformation
            if (Mathf.Abs(warpEntry.x) > zoneBounds.x / 2 - 1f)
            {
                warpExit.x = -warpEntry.x;
            }
            if (Mathf.Abs(warpEntry.z) > zoneBounds.z / 2 - 1f)
            {
                warpExit.z = -warpEntry.z;
            }
            if (Mathf.Abs(warpEntry.y) > zoneBounds.y / 2 - 1f)
            {
                warpExit.y = -warpEntry.y;
            }

            return warpExit;
        }

        private bool IsValidFlankingPosition(Vector3 flankPos, Vector3 target, Vector3 self)
        {
            // Check if flanking position provides tactical advantage
            float distanceToTarget = Vector3.Distance(flankPos, target);
            float currentDistance = Vector3.Distance(self, target);

            // Should be within reasonable distance and provide angle advantage
            return distanceToTarget < currentDistance * 1.5f && distanceToTarget > 50f;
        }
    }
}