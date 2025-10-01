/**
 * Tactical Flanking System
 * Hive Asteroids Royale 3D - Infinite Space Tactical Mechanics
 *
 * Manages tactical flanking opportunities through invisible portal boundaries
 * enabling strategic gameplay in infinite space environments.
 *
 * @version 1.0.0
 * @author SPARC Implementation Team
 */

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroidsRoyale3D.Graphics
{
    /// <summary>
    /// Flanking route data structure
    /// </summary>
    [System.Serializable]
    public class FlankingRoute
    {
        public Vector3 startPosition;
        public Vector3 flankingPosition;
        public Transform exitBoundary;
        public Transform entryBoundary;
        public PortalAxis exitAxis;
        public PortalAxis entryAxis;
        public float tacticalAdvantage;
        public float estimatedTime;
        public float distance;
        public bool requiresMultiplePortals;
        public List<Vector3> waypoints;
        public FlankingType flankingType;

        public FlankingRoute()
        {
            waypoints = new List<Vector3>();
        }
    }

    /// <summary>
    /// Types of flanking maneuvers
    /// </summary>
    public enum FlankingType
    {
        DirectFlanking,      // Simple single-portal flanking
        WraparoundFlanking,  // Multiple portal flanking
        VerticalFlanking,    // Using Y-axis portals for height advantage
        PincerMovement,      // Coordinated multi-direction flanking
        AmbushPositioning    // Hidden approach positioning
    }

    /// <summary>
    /// Tactical advantage calculation parameters
    /// </summary>
    [System.Serializable]
    public class TacticalParameters
    {
        [Header("Angle Advantage")]
        public float optimalFlankingAngle = 90f;
        public float angleAdvantageWeight = 0.4f;

        [Header("Distance Advantage")]
        public float minimumFlankingDistance = 50f;
        public float maximumFlankingDistance = 200f;
        public float distanceAdvantageWeight = 0.3f;

        [Header("Cover Disruption")]
        public float coverDisruptionWeight = 0.3f;
        public LayerMask coverLayers = -1;

        [Header("Time Considerations")]
        public float timeAdvantageWeight = 0.2f;
        public float maximumFlankingTime = 10f;

        [Header("Height Advantage")]
        public float heightAdvantageMultiplier = 1.5f;
        public float minimumHeightDifference = 25f;
    }

    /// <summary>
    /// AI flanking behavior data
    /// </summary>
    [System.Serializable]
    public class AIFlankingBehavior
    {
        public float flankingFrequency = 0.3f;
        public float minimumTacticalAdvantage = 0.4f;
        public bool preferVerticalFlanking = false;
        public bool coordinateWithAllies = true;
        public float flankingDecisionCooldown = 5f;

        [Header("Threat Assessment")]
        public bool considerPlayerSkillLevel = true;
        public bool adaptToPlayerBehavior = true;
        public float threatRadius = 100f;

        private Dictionary<string, float> lastFlankingAttempt;

        public AIFlankingBehavior()
        {
            lastFlankingAttempt = new Dictionary<string, float>();
        }

        public bool CanAttemptFlanking(string aiId)
        {
            if (!lastFlankingAttempt.ContainsKey(aiId))
                return true;

            return Time.time - lastFlankingAttempt[aiId] > flankingDecisionCooldown;
        }

        public void RecordFlankingAttempt(string aiId)
        {
            lastFlankingAttempt[aiId] = Time.time;
        }
    }

    /// <summary>
    /// Tactical flanking system for infinite space combat
    /// </summary>
    public class TacticalFlankingSystem : MonoBehaviour
    {
        [Header("Flanking Configuration")]
        [SerializeField] private TacticalParameters tacticalParams;
        [SerializeField] private AIFlankingBehavior aiFlankingBehavior;
        [SerializeField] private float updateFrequency = 0.5f;
        [SerializeField] private int maxFlankingRoutes = 10;

        [Header("World Configuration")]
        [SerializeField] private Vector3 worldSize = new Vector3(1000f, 500f, 1000f);
        [SerializeField] private bool enableVerticalFlanking = true;
        [SerializeField] private bool enableMultiPortalFlanking = true;

        [Header("Debug Visualization")]
        [SerializeField] private bool visualizeFlankingRoutes = false;
        [SerializeField] private bool logFlankingDecisions = false;
        [SerializeField] private Color flankingRouteColor = Color.green;

        // Core Data
        private Transform[] portalBoundaries;
        private Dictionary<string, List<FlankingRoute>> cachedFlankingRoutes;
        private Dictionary<string, Vector3> lastKnownPositions;
        private List<FlankingRoute> activeFlankingRoutes;

        // Performance Optimization
        private float lastUpdateTime;
        private Queue<FlankingCalculationRequest> calculationQueue;

        // AI Integration
        private Dictionary<string, AIFlankingState> aiFlankingStates;

        /// <summary>
        /// AI flanking state tracking
        /// </summary>
        private class AIFlankingState
        {
            public string aiId;
            public FlankingRoute currentRoute;
            public Vector3 targetPosition;
            public float routeStartTime;
            public bool isExecutingFlanking;
            public float lastDecisionTime;
        }

        /// <summary>
        /// Flanking calculation request for queued processing
        /// </summary>
        private class FlankingCalculationRequest
        {
            public Vector3 attackerPos;
            public Vector3 targetPos;
            public string requestId;
            public System.Action<List<FlankingRoute>> callback;
        }

        void Awake()
        {
            InitializeFlankingSystem();
        }

        void Start()
        {
            StartFlankingUpdates();
        }

        void Update()
        {
            ProcessFlankingCalculations();
            UpdateAIFlankingBehavior();
        }

        /// <summary>
        /// Initialize the tactical flanking system
        /// </summary>
        public void Initialize(Transform[] boundaries)
        {
            portalBoundaries = boundaries;
            InitializeFlankingSystem();
        }

        /// <summary>
        /// Initialize core flanking system components
        /// </summary>
        private void InitializeFlankingSystem()
        {
            if (tacticalParams == null)
            {
                tacticalParams = new TacticalParameters();
            }

            if (aiFlankingBehavior == null)
            {
                aiFlankingBehavior = new AIFlankingBehavior();
            }

            cachedFlankingRoutes = new Dictionary<string, List<FlankingRoute>>();
            lastKnownPositions = new Dictionary<string, Vector3>();
            activeFlankingRoutes = new List<FlankingRoute>();
            calculationQueue = new Queue<FlankingCalculationRequest>();
            aiFlankingStates = new Dictionary<string, AIFlankingState>();
        }

        /// <summary>
        /// Start flanking opportunity updates
        /// </summary>
        private void StartFlankingUpdates()
        {
            InvokeRepeating(nameof(UpdateFlankingOpportunities), 0f, updateFrequency);
        }

        /// <summary>
        /// Calculate flanking opportunities for given positions
        /// </summary>
        public List<FlankingRoute> CalculateFlankingOpportunities(Vector3 attackerPos, Vector3 targetPos)
        {
            var routes = new List<FlankingRoute>();

            if (portalBoundaries == null || portalBoundaries.Length == 0)
            {
                Debug.LogWarning("Portal boundaries not configured for flanking system");
                return routes;
            }

            // Calculate direct flanking routes
            routes.AddRange(CalculateDirectFlankingRoutes(attackerPos, targetPos));

            // Calculate vertical flanking routes if enabled
            if (enableVerticalFlanking)
            {
                routes.AddRange(CalculateVerticalFlankingRoutes(attackerPos, targetPos));
            }

            // Calculate multi-portal flanking routes if enabled
            if (enableMultiPortalFlanking)
            {
                routes.AddRange(CalculateMultiPortalFlankingRoutes(attackerPos, targetPos));
            }

            // Sort by tactical advantage
            routes = routes.OrderByDescending(route => route.tacticalAdvantage).ToList();

            // Limit to maximum routes
            if (routes.Count > maxFlankingRoutes)
            {
                routes = routes.Take(maxFlankingRoutes).ToList();
            }

            return routes;
        }

        /// <summary>
        /// Calculate direct flanking routes through single portals
        /// </summary>
        private List<FlankingRoute> CalculateDirectFlankingRoutes(Vector3 attackerPos, Vector3 targetPos)
        {
            var routes = new List<FlankingRoute>();

            foreach (var boundary in portalBoundaries)
            {
                if (boundary == null) continue;

                var boundaryAxis = GetPortalAxis(boundary);
                var flankingPos = CalculateFlankingPosition(attackerPos, targetPos, boundary, boundaryAxis);

                if (IsValidFlankingPosition(flankingPos, attackerPos, targetPos))
                {
                    var route = CreateFlankingRoute(attackerPos, flankingPos, boundary, boundaryAxis, FlankingType.DirectFlanking);
                    routes.Add(route);
                }
            }

            return routes;
        }

        /// <summary>
        /// Calculate vertical flanking routes using Y-axis portals
        /// </summary>
        private List<FlankingRoute> CalculateVerticalFlankingRoutes(Vector3 attackerPos, Vector3 targetPos)
        {
            var routes = new List<FlankingRoute>();

            // Find Y-axis portals
            var yPortals = portalBoundaries.Where(b => b != null && IsYAxisPortal(b)).ToArray();

            foreach (var portal in yPortals)
            {
                var boundaryAxis = GetPortalAxis(portal);
                var flankingPos = CalculateVerticalFlankingPosition(attackerPos, targetPos, portal, boundaryAxis);

                if (IsValidFlankingPosition(flankingPos, attackerPos, targetPos))
                {
                    var route = CreateFlankingRoute(attackerPos, flankingPos, portal, boundaryAxis, FlankingType.VerticalFlanking);

                    // Apply height advantage multiplier
                    route.tacticalAdvantage *= tacticalParams.heightAdvantageMultiplier;

                    routes.Add(route);
                }
            }

            return routes;
        }

        /// <summary>
        /// Calculate multi-portal flanking routes
        /// </summary>
        private List<FlankingRoute> CalculateMultiPortalFlankingRoutes(Vector3 attackerPos, Vector3 targetPos)
        {
            var routes = new List<FlankingRoute>();

            // This would implement complex multi-portal flanking
            // For now, return empty list as this is computationally expensive
            // TODO: Implement multi-portal flanking for advanced tactics

            return routes;
        }

        /// <summary>
        /// Calculate flanking position through portal
        /// </summary>
        private Vector3 CalculateFlankingPosition(Vector3 attackerPos, Vector3 targetPos, Transform boundary, PortalAxis axis)
        {
            // Calculate optimal flanking angle
            var toTarget = (targetPos - attackerPos).normalized;
            var flankingAngle = CalculateOptimalFlankingAngle(toTarget, boundary.forward, axis);

            // Project through portal to opposite side
            var exitPos = ProjectThroughPortal(attackerPos, boundary, axis);

            // Calculate flanking position for maximum tactical advantage
            var flankingDirection = RotateVector(toTarget, flankingAngle);
            var flankingDistance = CalculateOptimalFlankingDistance(attackerPos, targetPos);
            var flankingPos = exitPos + flankingDirection * flankingDistance;

            return flankingPos;
        }

        /// <summary>
        /// Calculate vertical flanking position
        /// </summary>
        private Vector3 CalculateVerticalFlankingPosition(Vector3 attackerPos, Vector3 targetPos, Transform boundary, PortalAxis axis)
        {
            var exitPos = ProjectThroughPortal(attackerPos, boundary, axis);

            // Add height advantage calculation
            var heightDifference = Mathf.Abs(exitPos.y - targetPos.y);
            if (heightDifference < tacticalParams.minimumHeightDifference)
            {
                // Adjust Y position for better height advantage
                exitPos.y += (axis == PortalAxis.YPositive) ?
                    tacticalParams.minimumHeightDifference :
                    -tacticalParams.minimumHeightDifference;
            }

            return exitPos;
        }

        /// <summary>
        /// Project position through portal to opposite side
        /// </summary>
        private Vector3 ProjectThroughPortal(Vector3 position, Transform boundary, PortalAxis axis)
        {
            Vector3 projectedPos = position;

            switch (axis)
            {
                case PortalAxis.XPositive:
                    projectedPos.x = position.x - worldSize.x;
                    break;
                case PortalAxis.XNegative:
                    projectedPos.x = position.x + worldSize.x;
                    break;
                case PortalAxis.YPositive:
                    projectedPos.y = position.y - worldSize.y;
                    break;
                case PortalAxis.YNegative:
                    projectedPos.y = position.y + worldSize.y;
                    break;
                case PortalAxis.ZPositive:
                    projectedPos.z = position.z - worldSize.z;
                    break;
                case PortalAxis.ZNegative:
                    projectedPos.z = position.z + worldSize.z;
                    break;
            }

            return projectedPos;
        }

        /// <summary>
        /// Calculate optimal flanking angle
        /// </summary>
        private float CalculateOptimalFlankingAngle(Vector3 attackVector, Vector3 boundaryNormal, PortalAxis axis)
        {
            // Calculate angle based on portal axis and tactical parameters
            float baseAngle = tacticalParams.optimalFlankingAngle;

            // Adjust angle based on boundary normal
            var angleToNormal = Vector3.Angle(attackVector, boundaryNormal);
            if (angleToNormal < 45f)
            {
                baseAngle *= 1.2f; // Increase angle for better flanking
            }

            return baseAngle * Mathf.Deg2Rad;
        }

        /// <summary>
        /// Calculate optimal flanking distance
        /// </summary>
        private float CalculateOptimalFlankingDistance(Vector3 attackerPos, Vector3 targetPos)
        {
            var baseDistance = Vector3.Distance(attackerPos, targetPos);
            var optimalDistance = Mathf.Clamp(baseDistance * 0.8f,
                                             tacticalParams.minimumFlankingDistance,
                                             tacticalParams.maximumFlankingDistance);
            return optimalDistance;
        }

        /// <summary>
        /// Rotate vector by angle around Y axis
        /// </summary>
        private Vector3 RotateVector(Vector3 vector, float angle)
        {
            var rotation = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.up);
            return rotation * vector;
        }

        /// <summary>
        /// Check if flanking position is valid
        /// </summary>
        private bool IsValidFlankingPosition(Vector3 flankingPos, Vector3 attackerPos, Vector3 targetPos)
        {
            // Check distance constraints
            var distanceToTarget = Vector3.Distance(flankingPos, targetPos);
            if (distanceToTarget < tacticalParams.minimumFlankingDistance ||
                distanceToTarget > tacticalParams.maximumFlankingDistance)
            {
                return false;
            }

            // Check for obstacles (simplified)
            if (Physics.Linecast(flankingPos, targetPos, tacticalParams.coverLayers))
            {
                return false;
            }

            // Check tactical advantage threshold
            var advantage = EvaluateTacticalAdvantage(flankingPos, targetPos, attackerPos);
            return advantage > 0.2f; // Minimum viable advantage
        }

        /// <summary>
        /// Create flanking route object
        /// </summary>
        private FlankingRoute CreateFlankingRoute(Vector3 startPos, Vector3 flankingPos, Transform boundary,
                                                PortalAxis axis, FlankingType type)
        {
            var route = new FlankingRoute
            {
                startPosition = startPos,
                flankingPosition = flankingPos,
                exitBoundary = boundary,
                exitAxis = axis,
                flankingType = type,
                distance = Vector3.Distance(startPos, flankingPos),
                estimatedTime = CalculateFlankingTime(startPos, flankingPos),
                tacticalAdvantage = EvaluateTacticalAdvantage(flankingPos, Vector3.zero, startPos) // Target pos to be set by caller
            };

            // Calculate waypoints
            route.waypoints = CalculateFlankingWaypoints(startPos, flankingPos, boundary);

            return route;
        }

        /// <summary>
        /// Calculate flanking waypoints for navigation
        /// </summary>
        private List<Vector3> CalculateFlankingWaypoints(Vector3 start, Vector3 end, Transform boundary)
        {
            var waypoints = new List<Vector3>();

            // Add start position
            waypoints.Add(start);

            // Add boundary approach point
            var approachPoint = boundary.position + boundary.forward * 10f;
            waypoints.Add(approachPoint);

            // Add end position
            waypoints.Add(end);

            return waypoints;
        }

        /// <summary>
        /// Calculate time required for flanking maneuver
        /// </summary>
        private float CalculateFlankingTime(Vector3 startPos, Vector3 flankingPos)
        {
            var distance = Vector3.Distance(startPos, flankingPos);
            var averageSpeed = 50f; // Units per second
            return distance / averageSpeed;
        }

        /// <summary>
        /// Evaluate tactical advantage of flanking position
        /// </summary>
        private float EvaluateTacticalAdvantage(Vector3 flankingPos, Vector3 targetPos, Vector3 originalPos)
        {
            if (targetPos == Vector3.zero) return 0.5f; // Default moderate advantage

            // Calculate angle advantage
            var originalVector = (targetPos - originalPos).normalized;
            var flankingVector = (targetPos - flankingPos).normalized;
            var angle = Vector3.Angle(originalVector, flankingVector);
            var angleAdvantage = Mathf.Clamp01(angle / 180f);

            // Calculate distance advantage
            var originalDistance = Vector3.Distance(originalPos, targetPos);
            var flankingDistance = Vector3.Distance(flankingPos, targetPos);
            var distanceAdvantage = Mathf.Clamp01((originalDistance - flankingDistance) / originalDistance);

            // Calculate cover disruption
            var coverDisruption = CalculateCoverDisruption(flankingPos, targetPos, originalPos);

            // Calculate height advantage
            var heightAdvantage = CalculateHeightAdvantage(flankingPos, targetPos);

            // Combined tactical score
            var tacticalScore = (angleAdvantage * tacticalParams.angleAdvantageWeight) +
                               (distanceAdvantage * tacticalParams.distanceAdvantageWeight) +
                               (coverDisruption * tacticalParams.coverDisruptionWeight) +
                               (heightAdvantage * 0.1f);

            return Mathf.Clamp01(tacticalScore);
        }

        /// <summary>
        /// Calculate cover disruption advantage
        /// </summary>
        private float CalculateCoverDisruption(Vector3 flankingPos, Vector3 targetPos, Vector3 originalPos)
        {
            // Check if original position had cover
            bool originalHadCover = Physics.Linecast(originalPos, targetPos, tacticalParams.coverLayers);

            // Check if flanking position bypasses cover
            bool flankingHasCover = Physics.Linecast(flankingPos, targetPos, tacticalParams.coverLayers);

            if (originalHadCover && !flankingHasCover)
            {
                return 1.0f; // Maximum cover disruption
            }
            else if (!originalHadCover && !flankingHasCover)
            {
                return 0.5f; // No change in cover situation
            }
            else
            {
                return 0.0f; // No advantage or worse position
            }
        }

        /// <summary>
        /// Calculate height advantage
        /// </summary>
        private float CalculateHeightAdvantage(Vector3 flankingPos, Vector3 targetPos)
        {
            var heightDifference = flankingPos.y - targetPos.y;

            if (heightDifference > tacticalParams.minimumHeightDifference)
            {
                return Mathf.Clamp01(heightDifference / 100f); // Normalize to 0-1 range
            }

            return 0f;
        }

        /// <summary>
        /// Get portal axis from boundary transform
        /// </summary>
        private PortalAxis GetPortalAxis(Transform boundary)
        {
            // This is a simplified implementation
            // In practice, this would be determined by the boundary's configuration
            var forward = boundary.forward;

            if (Mathf.Abs(forward.x) > 0.8f)
            {
                return forward.x > 0 ? PortalAxis.XPositive : PortalAxis.XNegative;
            }
            else if (Mathf.Abs(forward.y) > 0.8f)
            {
                return forward.y > 0 ? PortalAxis.YPositive : PortalAxis.YNegative;
            }
            else
            {
                return forward.z > 0 ? PortalAxis.ZPositive : PortalAxis.ZNegative;
            }
        }

        /// <summary>
        /// Check if portal is Y-axis (vertical)
        /// </summary>
        private bool IsYAxisPortal(Transform boundary)
        {
            var axis = GetPortalAxis(boundary);
            return axis == PortalAxis.YPositive || axis == PortalAxis.YNegative;
        }

        /// <summary>
        /// Update flanking opportunities (called via InvokeRepeating)
        /// </summary>
        public void UpdateFlankingOpportunities()
        {
            // This would be called periodically to update AI flanking decisions
            // Implementation depends on game's AI system
        }

        /// <summary>
        /// Process queued flanking calculations
        /// </summary>
        private void ProcessFlankingCalculations()
        {
            int processedThisFrame = 0;
            const int maxCalculationsPerFrame = 2;

            while (calculationQueue.Count > 0 && processedThisFrame < maxCalculationsPerFrame)
            {
                var request = calculationQueue.Dequeue();
                var routes = CalculateFlankingOpportunities(request.attackerPos, request.targetPos);
                request.callback?.Invoke(routes);
                processedThisFrame++;
            }
        }

        /// <summary>
        /// Update AI flanking behavior
        /// </summary>
        private void UpdateAIFlankingBehavior()
        {
            // Update AI flanking states
            foreach (var kvp in aiFlankingStates)
            {
                var state = kvp.Value;
                if (state.isExecutingFlanking)
                {
                    UpdateAIFlankingExecution(state);
                }
            }
        }

        /// <summary>
        /// Update AI flanking execution
        /// </summary>
        private void UpdateAIFlankingExecution(AIFlankingState state)
        {
            // Check if AI has reached flanking position
            var aiTransform = GameObject.Find(state.aiId)?.transform;
            if (aiTransform != null)
            {
                var distanceToTarget = Vector3.Distance(aiTransform.position, state.currentRoute.flankingPosition);
                if (distanceToTarget < 10f) // Close enough to flanking position
                {
                    state.isExecutingFlanking = false;

                    if (logFlankingDecisions)
                    {
                        Debug.Log($"AI {state.aiId} completed flanking maneuver");
                    }
                }
            }
        }

        /// <summary>
        /// Public API: Request flanking calculation (async)
        /// </summary>
        public void RequestFlankingCalculation(Vector3 attackerPos, Vector3 targetPos, string requestId,
                                              System.Action<List<FlankingRoute>> callback)
        {
            var request = new FlankingCalculationRequest
            {
                attackerPos = attackerPos,
                targetPos = targetPos,
                requestId = requestId,
                callback = callback
            };

            calculationQueue.Enqueue(request);
        }

        /// <summary>
        /// Public API: Get best flanking route for AI
        /// </summary>
        public FlankingRoute GetBestFlankingRouteForAI(string aiId, Vector3 aiPos, Vector3 targetPos)
        {
            if (!aiFlankingBehavior.CanAttemptFlanking(aiId))
            {
                return null;
            }

            var routes = CalculateFlankingOpportunities(aiPos, targetPos);
            var bestRoute = routes.FirstOrDefault(r => r.tacticalAdvantage >= aiFlankingBehavior.minimumTacticalAdvantage);

            if (bestRoute != null)
            {
                aiFlankingBehavior.RecordFlankingAttempt(aiId);

                // Create or update AI state
                if (!aiFlankingStates.ContainsKey(aiId))
                {
                    aiFlankingStates[aiId] = new AIFlankingState { aiId = aiId };
                }

                var state = aiFlankingStates[aiId];
                state.currentRoute = bestRoute;
                state.targetPosition = targetPos;
                state.routeStartTime = Time.time;
                state.isExecutingFlanking = true;

                if (logFlankingDecisions)
                {
                    Debug.Log($"AI {aiId} starting flanking maneuver with advantage: {bestRoute.tacticalAdvantage:F2}");
                }
            }

            return bestRoute;
        }

        /// <summary>
        /// Public API: Check if position provides flanking advantage
        /// </summary>
        public bool ProvidesFlankingAdvantage(Vector3 currentPos, Vector3 targetPos, Vector3 originalPos)
        {
            var advantage = EvaluateTacticalAdvantage(currentPos, targetPos, originalPos);
            return advantage > 0.4f;
        }

        void OnDrawGizmos()
        {
            if (!visualizeFlankingRoutes || activeFlankingRoutes == null) return;

            Gizmos.color = flankingRouteColor;
            foreach (var route in activeFlankingRoutes)
            {
                if (route.waypoints != null && route.waypoints.Count > 1)
                {
                    for (int i = 0; i < route.waypoints.Count - 1; i++)
                    {
                        Gizmos.DrawLine(route.waypoints[i], route.waypoints[i + 1]);
                    }
                }

                // Draw flanking position
                Gizmos.DrawWireSphere(route.flankingPosition, 5f);
            }
        }
    }
}