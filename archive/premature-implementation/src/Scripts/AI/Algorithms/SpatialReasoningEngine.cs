using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.AI.Algorithms
{
    /// <summary>
    /// Advanced 3D spatial reasoning engine for AI navigation and positioning
    /// Implements pathfinding, threat assessment, and tactical positioning
    /// </summary>
    public class SpatialReasoningEngine : MonoBehaviour
    {
        [Header("Pathfinding Configuration")]
        [SerializeField] private float nodeSpacing = 2.0f;
        [SerializeField] private int maxPathLength = 100;
        [SerializeField] private float threatFalloffDistance = 20.0f;
        [SerializeField] private LayerMask obstacleLayer = -1;

        [Header("Looping Zone Configuration")]
        [SerializeField] private bool enableLoopingZones = true;
        [SerializeField] private Vector3 loopingZoneBounds = new Vector3(800f, 600f, 800f);
        [SerializeField] private float warpCostMultiplier = 0.8f;
        [SerializeField] private float warpDetectionRange = 100f;

        [Header("Threat Assessment")]
        [SerializeField] private float threatUpdateInterval = 0.5f;
        [SerializeField] private Vector3 threatGridSize = new Vector3(100, 50, 100);
        [SerializeField] private float threatResolution = 2.0f;

        [Header("Performance Optimization")]
        [SerializeField] private int maxNodesPerFrame = 50;
        [SerializeField] private bool enableHierarchicalPathfinding = true;
        [SerializeField] private bool enablePathSmoothing = true;

        // Core systems
        private ThreatField threatField;
        private NavigationGrid navigationGrid;
        private WarpZoneDetector warpZoneDetector;
        private readonly Dictionary<Vector3, PathNode> nodeCache = new Dictionary<Vector3, PathNode>();
        private readonly Queue<PathfindingRequest> pathfindingQueue = new Queue<PathfindingRequest>();
        private readonly Dictionary<Vector3, Vector3> warpConnections = new Dictionary<Vector3, Vector3>();

        // Performance tracking
        private int nodesProcessedThisFrame = 0;
        private float lastThreatUpdate = 0f;

        [Serializable]
        public struct PathfindingRequest
        {
            public Vector3 start;
            public Vector3 goal;
            public Action<List<Vector3>> callback;
            public float priority;
            public bool considerThreats;
        }

        [Serializable]
        public struct PathNode
        {
            public Vector3 position;
            public float gCost;
            public float hCost;
            public float fCost;
            public PathNode parent;
            public bool isBlocked;
            public float threatLevel;
        }

        [Serializable]
        public struct ThreatField
        {
            public float[,,] grid;
            public Vector3 bounds;
            public float resolution;
            public Vector3 origin;
            public float lastUpdate;
        }

        private void Awake()
        {
            InitializeThreatField();
            InitializeNavigationGrid();
            if (enableLoopingZones)
            {
                InitializeWarpZoneDetection();
            }
        }

        private void Update()
        {
            ProcessPathfindingQueue();
            UpdateThreatFieldIfNeeded();
        }

        /// <summary>
        /// Initialize the 3D threat assessment grid
        /// </summary>
        private void InitializeThreatField()
        {
            int gridX = Mathf.RoundToInt(threatGridSize.x / threatResolution);
            int gridY = Mathf.RoundToInt(threatGridSize.y / threatResolution);
            int gridZ = Mathf.RoundToInt(threatGridSize.z / threatResolution);

            threatField = new ThreatField
            {
                grid = new float[gridX, gridY, gridZ],
                bounds = threatGridSize,
                resolution = threatResolution,
                origin = transform.position - threatGridSize * 0.5f,
                lastUpdate = 0f
            };
        }

        /// <summary>
        /// Initialize navigation grid for pathfinding
        /// </summary>
        private void InitializeNavigationGrid()
        {
            // Initialize hierarchical navigation clusters if enabled
            if (enableHierarchicalPathfinding)
            {
                // Implementation for navigation clusters
            }
        }

        /// <summary>
        /// Main pathfinding method using A* algorithm with threat consideration
        /// </summary>
        public void FindPath(Vector3 start, Vector3 goal, Action<List<Vector3>> callback, bool considerThreats = true, float priority = 1.0f)
        {
            var request = new PathfindingRequest
            {
                start = start,
                goal = goal,
                callback = callback,
                priority = priority,
                considerThreats = considerThreats
            };

            // Insert based on priority
            var tempQueue = new Queue<PathfindingRequest>();
            bool inserted = false;

            while (pathfindingQueue.Count > 0)
            {
                var existing = pathfindingQueue.Dequeue();
                if (!inserted && priority > existing.priority)
                {
                    tempQueue.Enqueue(request);
                    inserted = true;
                }
                tempQueue.Enqueue(existing);
            }

            if (!inserted)
                tempQueue.Enqueue(request);

            while (tempQueue.Count > 0)
                pathfindingQueue.Enqueue(tempQueue.Dequeue());
        }

        /// <summary>
        /// Process pathfinding requests with frame rate limiting
        /// </summary>
        private void ProcessPathfindingQueue()
        {
            nodesProcessedThisFrame = 0;

            while (pathfindingQueue.Count > 0 && nodesProcessedThisFrame < maxNodesPerFrame)
            {
                var request = pathfindingQueue.Dequeue();
                var path = FindPath3D(request.start, request.goal, request.considerThreats);
                request.callback?.Invoke(path);
            }
        }

        /// <summary>
        /// Core A* pathfinding implementation
        /// </summary>
        private List<Vector3> FindPath3D(Vector3 start, Vector3 goal, bool considerThreats)
        {
            var openSet = new SortedSet<PathNode>(new PathNodeComparer());
            var closedSet = new HashSet<Vector3>();
            var nodeMap = new Dictionary<Vector3, PathNode>();

            var startNode = new PathNode
            {
                position = start,
                gCost = 0f,
                hCost = CalculateHeuristic3D(start, goal),
                fCost = 0f
            };
            startNode.fCost = startNode.gCost + startNode.hCost;

            openSet.Add(startNode);
            nodeMap[start] = startNode;

            while (openSet.Count > 0 && nodesProcessedThisFrame < maxNodesPerFrame)
            {
                var currentNode = openSet.Min;
                openSet.Remove(currentNode);
                closedSet.Add(currentNode.position);
                nodesProcessedThisFrame++;

                if (Vector3.Distance(currentNode.position, goal) < nodeSpacing)
                {
                    return ReconstructPath(currentNode, nodeMap);
                }

                foreach (var neighbor in GetNeighbors3D(currentNode.position))
                {
                    if (closedSet.Contains(neighbor) || IsObstructed(neighbor))
                        continue;

                    float tentativeGCost = currentNode.gCost + CalculateMovementCost(currentNode.position, neighbor, considerThreats);

                    if (!nodeMap.ContainsKey(neighbor))
                    {
                        var neighborNode = new PathNode
                        {
                            position = neighbor,
                            gCost = tentativeGCost,
                            hCost = CalculateHeuristic3D(neighbor, goal),
                            parent = currentNode
                        };
                        neighborNode.fCost = neighborNode.gCost + neighborNode.hCost;

                        openSet.Add(neighborNode);
                        nodeMap[neighbor] = neighborNode;
                    }
                    else if (tentativeGCost < nodeMap[neighbor].gCost)
                    {
                        var existingNode = nodeMap[neighbor];
                        openSet.Remove(existingNode);

                        existingNode.gCost = tentativeGCost;
                        existingNode.fCost = existingNode.gCost + existingNode.hCost;
                        existingNode.parent = currentNode;

                        openSet.Add(existingNode);
                        nodeMap[neighbor] = existingNode;
                    }
                }
            }

            return new List<Vector3>(); // No path found
        }

        /// <summary>
        /// Calculate 3D heuristic with environmental considerations and looping zones
        /// </summary>
        private float CalculateHeuristic3D(Vector3 from, Vector3 to)
        {
            float baseDistance = CalculateLoopingAwareDistance(from, to);

            // Asteroid density penalty
            float asteroidDensity = SampleAsteroidDensity(from, to);
            float densityPenalty = asteroidDensity * 1.5f;

            // Exposure risk penalty
            float exposurePenalty = CalculateExposureRisk(from, to);

            // Warp zone bonus (encourage strategic warp usage)
            float warpBonus = 0f;
            if (enableLoopingZones && warpZoneDetector.CanUseWarpZone(from, to))
            {
                warpBonus = -baseDistance * 0.2f; // 20% bonus for warp routes
            }

            return baseDistance + densityPenalty + exposurePenalty + warpBonus;
        }

        /// <summary>
        /// Calculate movement cost between two nodes with looping zone considerations
        /// </summary>
        private float CalculateMovementCost(Vector3 from, Vector3 to, bool considerThreats)
        {
            float baseCost = CalculateLoopingAwareDistance(from, to);

            // Check if this is a warp transition
            if (enableLoopingZones && IsWarpTransition(from, to))
            {
                baseCost *= warpCostMultiplier; // Reduce cost for warp transitions
            }

            if (considerThreats)
            {
                float avgThreat = (GetThreatLevel(from) + GetThreatLevel(to)) * 0.5f;
                float threatCost = avgThreat * 50.0f;
                baseCost += threatCost;
            }

            return baseCost;
        }

        /// <summary>
        /// Get neighboring positions in 3D space including warp connections
        /// </summary>
        private List<Vector3> GetNeighbors3D(Vector3 position)
        {
            var neighbors = new List<Vector3>();

            // 26 directions in 3D space (excluding center)
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        if (x == 0 && y == 0 && z == 0) continue;

                        Vector3 neighbor = position + new Vector3(x, y, z) * nodeSpacing;
                        neighbors.Add(neighbor);
                    }
                }
            }

            // Add warp zone connections if enabled
            if (enableLoopingZones)
            {
                var warpNeighbors = GetWarpZoneNeighbors(position);
                neighbors.AddRange(warpNeighbors);
            }

            return neighbors;
        }

        /// <summary>
        /// Check if position is obstructed by obstacles
        /// </summary>
        private bool IsObstructed(Vector3 position)
        {
            return Physics.CheckSphere(position, nodeSpacing * 0.4f, obstacleLayer);
        }

        /// <summary>
        /// Reconstruct path from goal to start
        /// </summary>
        private List<Vector3> ReconstructPath(PathNode goalNode, Dictionary<Vector3, PathNode> nodeMap)
        {
            var path = new List<Vector3>();
            var currentNode = goalNode;

            while (nodeMap.ContainsKey(currentNode.position))
            {
                path.Add(currentNode.position);
                if (currentNode.parent.position == Vector3.zero) break;
                currentNode = currentNode.parent;
            }

            path.Reverse();

            if (enablePathSmoothing)
            {
                path = SmoothPath3D(path);
            }

            return path;
        }

        /// <summary>
        /// Smooth path using line-of-sight optimization
        /// </summary>
        private List<Vector3> SmoothPath3D(List<Vector3> rawPath)
        {
            if (rawPath.Count <= 2) return rawPath;

            var smoothedPath = new List<Vector3> { rawPath[0] };
            int i = 0;

            while (i < rawPath.Count - 1)
            {
                int j = i + 1;
                while (j < rawPath.Count && HasClearLineOfSight3D(rawPath[i], rawPath[j]))
                {
                    j++;
                }
                smoothedPath.Add(rawPath[j - 1]);
                i = j - 1;
            }

            return smoothedPath;
        }

        /// <summary>
        /// Check for clear line of sight between two points
        /// </summary>
        private bool HasClearLineOfSight3D(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from, to, obstacleLayer);
        }

        /// <summary>
        /// Update threat field based on current enemies and hazards
        /// </summary>
        private void UpdateThreatFieldIfNeeded()
        {
            if (Time.time - lastThreatUpdate < threatUpdateInterval) return;

            UpdateThreatField();
            lastThreatUpdate = Time.time;
        }

        /// <summary>
        /// Comprehensive threat field update
        /// </summary>
        private void UpdateThreatField()
        {
            // Clear existing threats
            Array.Clear(threatField.grid, 0, threatField.grid.Length);

            // Add enemy threats
            var enemies = FindObjectsOfType<GameObject>().Where(go => go.CompareTag("Enemy"));
            foreach (var enemy in enemies)
            {
                AddEnemyThreat(enemy);
            }

            // Add environmental threats
            var asteroids = FindObjectsOfType<GameObject>().Where(go => go.CompareTag("Asteroid"));
            foreach (var asteroid in asteroids)
            {
                AddEnvironmentalThreat(asteroid);
            }

            // Add projectile threats
            var projectiles = FindObjectsOfType<GameObject>().Where(go => go.CompareTag("Projectile"));
            foreach (var projectile in projectiles)
            {
                AddProjectileThreat(projectile);
            }

            threatField.lastUpdate = Time.time;
        }

        /// <summary>
        /// Add enemy threat to the field
        /// </summary>
        private void AddEnemyThreat(GameObject enemy)
        {
            var enemyAI = enemy.GetComponent<IEnemyAI>();
            if (enemyAI == null) return;

            float weaponRange = enemyAI.GetWeaponRange();
            float dangerRadius = weaponRange * 1.2f;
            float dangerRating = enemyAI.GetDangerRating();

            AddThreatToField(enemy.transform.position, dangerRadius, dangerRating);
        }

        /// <summary>
        /// Add environmental threat (moving asteroids) to the field
        /// </summary>
        private void AddEnvironmentalThreat(GameObject asteroid)
        {
            var rigidBody = asteroid.GetComponent<Rigidbody>();
            if (rigidBody == null || rigidBody.velocity.magnitude < 0.1f) return;

            float asteroidRadius = asteroid.transform.localScale.x * 0.5f;
            float dangerRadius = asteroidRadius * 2.0f;
            float threatValue = 0.8f;

            // Predict asteroid path
            var predictedPositions = PredictAsteroidPath(asteroid, 5.0f);
            foreach (var position in predictedPositions)
            {
                AddThreatToField(position, dangerRadius, threatValue);
            }
        }

        /// <summary>
        /// Add projectile threat to the field
        /// </summary>
        private void AddProjectileThreat(GameObject projectile)
        {
            var projectileComponent = projectile.GetComponent<IProjectile>();
            if (projectileComponent == null) return;

            Vector3 impactPoint = PredictImpact(projectile);
            float explosionRadius = projectileComponent.GetExplosionRadius();
            float threatValue = 1.0f;

            AddThreatToField(impactPoint, explosionRadius, threatValue);
        }

        /// <summary>
        /// Add threat value to specific field location
        /// </summary>
        private void AddThreatToField(Vector3 worldPosition, float radius, float threatValue)
        {
            Vector3 gridPosition = WorldToGridPosition(worldPosition);
            int centerX = Mathf.RoundToInt(gridPosition.x);
            int centerY = Mathf.RoundToInt(gridPosition.y);
            int centerZ = Mathf.RoundToInt(gridPosition.z);

            int radiusInCells = Mathf.RoundToInt(radius / threatResolution);

            for (int x = centerX - radiusInCells; x <= centerX + radiusInCells; x++)
            {
                for (int y = centerY - radiusInCells; y <= centerY + radiusInCells; y++)
                {
                    for (int z = centerZ - radiusInCells; z <= centerZ + radiusInCells; z++)
                    {
                        if (IsValidGridPosition(x, y, z))
                        {
                            float distance = Vector3.Distance(new Vector3(x, y, z), gridPosition);
                            if (distance <= radiusInCells)
                            {
                                float falloff = 1.0f - (distance / radiusInCells);
                                float currentThreat = threatField.grid[x, y, z];
                                threatField.grid[x, y, z] = Mathf.Max(currentThreat, threatValue * falloff);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Get threat level at world position
        /// </summary>
        public float GetThreatLevel(Vector3 worldPosition)
        {
            Vector3 gridPosition = WorldToGridPosition(worldPosition);
            int x = Mathf.RoundToInt(gridPosition.x);
            int y = Mathf.RoundToInt(gridPosition.y);
            int z = Mathf.RoundToInt(gridPosition.z);

            if (IsValidGridPosition(x, y, z))
            {
                return threatField.grid[x, y, z];
            }

            return 0f;
        }

        /// <summary>
        /// Convert world position to grid coordinates
        /// </summary>
        private Vector3 WorldToGridPosition(Vector3 worldPosition)
        {
            Vector3 relative = worldPosition - threatField.origin;
            return new Vector3(
                relative.x / threatResolution,
                relative.y / threatResolution,
                relative.z / threatResolution
            );
        }

        /// <summary>
        /// Check if grid position is valid
        /// </summary>
        private bool IsValidGridPosition(int x, int y, int z)
        {
            return x >= 0 && x < threatField.grid.GetLength(0) &&
                   y >= 0 && y < threatField.grid.GetLength(1) &&
                   z >= 0 && z < threatField.grid.GetLength(2);
        }

        /// <summary>
        /// Initialize warp zone detection system
        /// </summary>
        private void InitializeWarpZoneDetection()
        {
            warpZoneDetector = new WarpZoneDetector();
            warpZoneDetector.Initialize(loopingZoneBounds, warpDetectionRange);

            // Build warp connection mappings
            BuildWarpConnections();
        }

        /// <summary>
        /// Calculate distance considering looping zone mechanics
        /// </summary>
        private float CalculateLoopingAwareDistance(Vector3 from, Vector3 to)
        {
            if (!enableLoopingZones) return Vector3.Distance(from, to);

            float directDistance = Vector3.Distance(from, to);
            float wrapDistance = CalculateWrapAroundDistance(from, to);

            return Mathf.Min(directDistance, wrapDistance);
        }

        /// <summary>
        /// Calculate wrap-around distance through looping zones
        /// </summary>
        private float CalculateWrapAroundDistance(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            Vector3 wrappedDelta = delta;

            // Check each axis for wrap-around opportunity
            if (Mathf.Abs(delta.x) > loopingZoneBounds.x / 2)
            {
                wrappedDelta.x = delta.x > 0 ? delta.x - loopingZoneBounds.x : delta.x + loopingZoneBounds.x;
            }

            if (Mathf.Abs(delta.z) > loopingZoneBounds.z / 2)
            {
                wrappedDelta.z = delta.z > 0 ? delta.z - loopingZoneBounds.z : delta.z + loopingZoneBounds.z;
            }

            if (Mathf.Abs(delta.y) > loopingZoneBounds.y / 2)
            {
                wrappedDelta.y = delta.y > 0 ? delta.y - loopingZoneBounds.y : delta.y + loopingZoneBounds.y;
            }

            return wrappedDelta.magnitude;
        }

        /// <summary>
        /// Check if movement between two points is a warp transition
        /// </summary>
        private bool IsWarpTransition(Vector3 from, Vector3 to)
        {
            return warpZoneDetector.IsWarpTransition(from, to);
        }

        /// <summary>
        /// Get warp zone neighbors for pathfinding
        /// </summary>
        private List<Vector3> GetWarpZoneNeighbors(Vector3 position)
        {
            var warpNeighbors = new List<Vector3>();

            // Check if position is near any warp zone boundary
            if (warpZoneDetector.IsNearWarpBoundary(position, warpDetectionRange))
            {
                var warpPositions = warpZoneDetector.GetWarpExitPositions(position);
                warpNeighbors.AddRange(warpPositions);
            }

            return warpNeighbors;
        }

        /// <summary>
        /// Build connections between warp entry and exit points
        /// </summary>
        private void BuildWarpConnections()
        {
            warpConnections.Clear();

            // Create bidirectional warp connections
            var boundaries = warpZoneDetector.GetWarpBoundaries();

            foreach (var boundary in boundaries)
            {
                Vector3 exitPoint = warpZoneDetector.GetCorrespondingExit(boundary);
                warpConnections[boundary] = exitPoint;
                warpConnections[exitPoint] = boundary;
            }
        }

        // Utility methods (implementation stubs)
        private float SampleAsteroidDensity(Vector3 from, Vector3 to) => 0f;
        private float CalculateExposureRisk(Vector3 from, Vector3 to) => 0f;
        private List<Vector3> PredictAsteroidPath(GameObject asteroid, float timeAhead) => new List<Vector3>();
        private Vector3 PredictImpact(GameObject projectile) => Vector3.zero;

        // Interface definitions for external components
        public interface IEnemyAI
        {
            float GetWeaponRange();
            float GetDangerRating();
        }

        public interface IProjectile
        {
            float GetExplosionRadius();
        }

        /// <summary>
        /// Comparer for PathNode priority queue
        /// </summary>
        private class PathNodeComparer : IComparer<PathNode>
        {
            public int Compare(PathNode x, PathNode y)
            {
                int compare = x.fCost.CompareTo(y.fCost);
                if (compare == 0)
                    compare = x.hCost.CompareTo(y.hCost);
                return compare;
            }
        }
    }

    /// <summary>
    /// Detects and manages warp zone boundaries and transitions
    /// </summary>
    public class WarpZoneDetector
    {
        private Vector3 zoneBounds;
        private float detectionRange;
        private List<Vector3> warpBoundaries;
        private Dictionary<Vector3, Vector3> boundaryExitMap;

        public void Initialize(Vector3 bounds, float range)
        {
            zoneBounds = bounds;
            detectionRange = range;
            warpBoundaries = new List<Vector3>();
            boundaryExitMap = new Dictionary<Vector3, Vector3>();

            BuildWarpBoundaries();
        }

        private void BuildWarpBoundaries()
        {
            // Create warp boundary positions
            float halfX = zoneBounds.x / 2;
            float halfY = zoneBounds.y / 2;
            float halfZ = zoneBounds.z / 2;

            // X-axis boundaries
            var rightBoundary = new Vector3(halfX, 0, 0);
            var leftBoundary = new Vector3(-halfX, 0, 0);
            warpBoundaries.Add(rightBoundary);
            warpBoundaries.Add(leftBoundary);
            boundaryExitMap[rightBoundary] = leftBoundary;
            boundaryExitMap[leftBoundary] = rightBoundary;

            // Z-axis boundaries
            var frontBoundary = new Vector3(0, 0, halfZ);
            var backBoundary = new Vector3(0, 0, -halfZ);
            warpBoundaries.Add(frontBoundary);
            warpBoundaries.Add(backBoundary);
            boundaryExitMap[frontBoundary] = backBoundary;
            boundaryExitMap[backBoundary] = frontBoundary;

            // Y-axis boundaries (if vertical warping is enabled)
            var topBoundary = new Vector3(0, halfY, 0);
            var bottomBoundary = new Vector3(0, -halfY, 0);
            warpBoundaries.Add(topBoundary);
            warpBoundaries.Add(bottomBoundary);
            boundaryExitMap[topBoundary] = bottomBoundary;
            boundaryExitMap[bottomBoundary] = topBoundary;
        }

        public bool CanUseWarpZone(Vector3 from, Vector3 to)
        {
            // Check if using warp zone would provide advantage
            float directDistance = Vector3.Distance(from, to);
            float minWarpDistance = float.MaxValue;

            foreach (var boundary in warpBoundaries)
            {
                if (IsNearWarpBoundary(from, detectionRange))
                {
                    Vector3 exitPoint = GetCorrespondingExit(boundary);
                    float warpDistance = Vector3.Distance(from, boundary) + Vector3.Distance(exitPoint, to);
                    minWarpDistance = Mathf.Min(minWarpDistance, warpDistance);
                }
            }

            return minWarpDistance < directDistance * 0.9f; // 10% improvement threshold
        }

        public bool IsWarpTransition(Vector3 from, Vector3 to)
        {
            // Check if this move crosses a warp boundary
            foreach (var boundary in warpBoundaries)
            {
                if (Vector3.Distance(from, boundary) < detectionRange &&
                    Vector3.Distance(to, GetCorrespondingExit(boundary)) < detectionRange)
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsNearWarpBoundary(Vector3 position, float range)
        {
            foreach (var boundary in warpBoundaries)
            {
                if (Vector3.Distance(position, boundary) <= range)
                {
                    return true;
                }
            }
            return false;
        }

        public List<Vector3> GetWarpExitPositions(Vector3 position)
        {
            var exitPositions = new List<Vector3>();

            foreach (var boundary in warpBoundaries)
            {
                if (Vector3.Distance(position, boundary) <= detectionRange)
                {
                    Vector3 exitPosition = GetCorrespondingExit(boundary);
                    exitPositions.Add(exitPosition);
                }
            }

            return exitPositions;
        }

        public Vector3 GetCorrespondingExit(Vector3 boundary)
        {
            return boundaryExitMap.ContainsKey(boundary) ? boundaryExitMap[boundary] : boundary;
        }

        public List<Vector3> GetWarpBoundaries()
        {
            return new List<Vector3>(warpBoundaries);
        }
    }
}