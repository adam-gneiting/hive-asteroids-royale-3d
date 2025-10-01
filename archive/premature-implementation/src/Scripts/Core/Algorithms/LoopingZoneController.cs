using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace HiveAsteroids.Core.Algorithms
{
    /// <summary>
    /// Looping Zone Controller implementing seamless boundary warping for Hive Asteroids Royale 3D
    /// Based on SPARC Pseudocode Specification v2.0.0
    /// </summary>
    public class LoopingZoneController : MonoBehaviour
    {
        #region Data Structures

        public enum ZoneState
        {
            Static,
            Shrinking,
            Transitioning
        }

        [System.Serializable]
        public struct WarpPortal
        {
            public Vector3 position;
            public Vector3 normal;
            public int oppositePortalIndex;
            public bool isActive;
            public GameObject visualEffect;
            public ParticleSystem portalParticles;
        }

        [System.Serializable]
        public struct ZonePhase
        {
            public float startTime;
            public float duration;
            public float finalRadius;
            public float damagePerSecond;
            public Vector3 centerOffset;
        }

        [System.Serializable]
        public struct PlayerWarpData
        {
            public string playerId;
            public Vector3 sourcePosition;
            public Vector3 destinationPosition;
            public Vector3 velocity;
            public Vector3 angularVelocity;
            public float timestamp;
            public int sequenceNumber;
        }

        #endregion

        #region Constants

        private const float WARP_THRESHOLD_DISTANCE = 5.0f;
        private const float WARP_OFFSET = 10.0f;
        private const float SHRINKING_GRACE_PERIOD = 3.0f;
        private const float MAX_WARP_COOLDOWN = 0.5f;
        private const float AI_WARP_COOLDOWN = 2.0f;
        private const float BOUNDARY_CHECK_INTERVAL = 0.1f;
        private const float SPATIAL_GRID_SIZE = 100.0f;
        private const float BASE_DAMAGE_PER_SECOND = 10.0f;
        private const float DISTANCE_DAMAGE_MULTIPLIER = 0.5f;
        private const float MIN_WARP_SEPARATION = 15.0f;
        private const float METRICS_REPORT_INTERVAL = 5.0f;

        #endregion

        #region Inspector Fields

        [Header(\"Zone Configuration\")]
        [SerializeField] private float initialRadius = 1000f;
        [SerializeField] private float initialHeight = 500f;
        [SerializeField] private Transform zoneCenter;
        [SerializeField] private ZonePhase[] zonePhases;
        [SerializeField] private LayerMask playerLayers = -1;

        [Header(\"Barrier System\")]
        [SerializeField] private GameObject barrierWallPrefab;
        [SerializeField] private Material countdownBarrierMaterial;
        [SerializeField] private Material activeBarrierMaterial;
        [SerializeField] private Color countdownBarrierColor = Color.yellow;
        [SerializeField] private Color activeBarrierColor = Color.red;
        [SerializeField] private AudioClip barrierActivationSound;
        [SerializeField] private AudioClip barrierCollisionSound;
        [SerializeField] private AudioClip barrierHumSound;

        [Header(\"Visual Effects\")]
        [SerializeField] private LineRenderer zoneIndicator;
        [SerializeField] private int zoneSegments = 64;
        [SerializeField] private Color safeZoneColor = Color.green;
        [SerializeField] private Color dangerZoneColor = Color.red;
        [SerializeField] private GameObject warpPortalPrefab;
        [SerializeField] private GameObject zoneDamageEffectPrefab;

        [Header(\"Audio\")]
        [SerializeField] private AudioClip warpSoundEntry;
        [SerializeField] private AudioClip warpSoundExit;
        [SerializeField] private AudioClip zoneShrinkingWarning;

        [Header(\"Performance\")]
        [SerializeField] private bool enableSpatialOptimization = true;
        [SerializeField] private bool enableAdaptiveLOD = true;
        [SerializeField] private int maxConcurrentWarpEffects = 8;

        #endregion

        #region Private Fields

        // Core State
        private ZoneState currentState = ZoneState.Static;
        private float currentRadius;
        private Vector3 currentCenter;
        private int currentPhase = -1;
        private float shrinkStartTime;
        private float shrinkDuration;
        private float targetRadius;
        private Vector3 targetCenter;

        // Warp Portals
        private WarpPortal[] warpPortals = new WarpPortal[4];
        private Dictionary<string, float> lastWarpTimes = new Dictionary<string, float>();
        private HashSet<string> playersInTransition = new HashSet<string>();
        private Queue<PlayerController> warpQueue = new Queue<PlayerController>();

        // Spatial Optimization
        private Dictionary<Vector2Int, List<PlayerController>> spatialGrid;
        private bool[,] gridDirtyFlags;
        private float lastBoundaryCheck = 0f;
        private List<PlayerController> movedPlayers = new List<PlayerController>();

        // Network and Performance
        private Dictionary<string, PlayerWarpData> pendingWarps = new Dictionary<string, PlayerWarpData>();
        private int nextSequenceNumber = 0;
        private ZoneMetrics currentMetrics = new ZoneMetrics();

        // Events
        public UnityEvent<PlayerController> OnPlayerWarped;
        public UnityEvent<ZoneState> OnZoneStateChanged;
        public UnityEvent<float> OnZoneShrinkStarted;
        public UnityEvent OnZoneShrinkCompleted;

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            InitializeZoneSystem();
        }

        private void Update()
        {
            UpdateZoneState();

            if (enableSpatialOptimization)
            {
                OptimizedBoundaryCheck();
            }
            else
            {
                StandardBoundaryCheck();
            }

            UpdateVisualEffects();
            ProcessWarpQueue();

            if (currentState == ZoneState.Shrinking)
            {
                ProcessShrinkingPhase();
            }

            CollectPerformanceMetrics();
        }

        private void FixedUpdate()
        {
            // Physics-based updates for smooth warp transitions
            ProcessPendingWarps();
        }

        #endregion

        #region Initialization

        private void InitializeZoneSystem()
        {
            currentRadius = initialRadius;
            currentCenter = zoneCenter ? zoneCenter.position : Vector3.zero;

            InitializeWarpPortals();
            InitializeSpatialGrid();
            UpdateZoneVisuals();

            OnZoneStateChanged?.Invoke(currentState);
        }

        private void InitializeWarpPortals()
        {
            // Create four boundary portals: North, East, South, West
            warpPortals[0] = CreatePortal(new Vector3(0, 0, currentRadius), Vector3.back, 2);      // North
            warpPortals[1] = CreatePortal(new Vector3(currentRadius, 0, 0), Vector3.left, 3);     // East
            warpPortals[2] = CreatePortal(new Vector3(0, 0, -currentRadius), Vector3.forward, 0); // South
            warpPortals[3] = CreatePortal(new Vector3(-currentRadius, 0, 0), Vector3.right, 1);   // West

            // Activate all portals initially
            for (int i = 0; i < warpPortals.Length; i++)
            {
                warpPortals[i].isActive = true;
                CreatePortalVisualEffects(i);
            }
        }

        private WarpPortal CreatePortal(Vector3 localPosition, Vector3 normal, int oppositeIndex)
        {
            return new WarpPortal
            {
                position = currentCenter + localPosition,
                normal = normal,
                oppositePortalIndex = oppositeIndex,
                isActive = true,
                visualEffect = null,
                portalParticles = null
            };
        }

        private void InitializeSpatialGrid()
        {
            if (!enableSpatialOptimization) return;

            int gridSize = Mathf.CeilToInt((initialRadius * 2f) / SPATIAL_GRID_SIZE);
            spatialGrid = new Dictionary<Vector2Int, List<PlayerController>>();
            gridDirtyFlags = new bool[gridSize, gridSize];

            // Initialize grid cells
            for (int x = 0; x < gridSize; x++)
            {
                for (int y = 0; y < gridSize; y++)
                {
                    spatialGrid[new Vector2Int(x, y)] = new List<PlayerController>();
                    gridDirtyFlags[x, y] = true;
                }
            }
        }

        #endregion

        #region Boundary Detection and Warp Processing

        private void OptimizedBoundaryCheck()
        {
            float currentTime = Time.time;

            if (currentTime - lastBoundaryCheck < BOUNDARY_CHECK_INTERVAL)
                return;

            lastBoundaryCheck = currentTime;
            UpdateSpatialGrid();

            var boundaryCells = GetBoundaryGridCells();
            foreach (var cell in boundaryCells)
            {
                if (gridDirtyFlags[cell.x, cell.y])
                {
                    if (spatialGrid.TryGetValue(cell, out var players))
                    {
                        foreach (var player in players)
                        {
                            CheckSinglePlayerBoundary(player);
                        }
                    }
                    gridDirtyFlags[cell.x, cell.y] = false;
                }
            }
        }

        private void StandardBoundaryCheck()
        {
            var allPlayers = FindObjectsOfType<PlayerController>();
            foreach (var player in allPlayers)
            {
                CheckSinglePlayerBoundary(player);
            }
        }

        private void CheckSinglePlayerBoundary(PlayerController player)
        {
            if (player == null) return;

            float distanceFromCenter = Vector3.Distance(player.transform.position, currentCenter);

            if (distanceFromCenter > (currentRadius - WARP_THRESHOLD_DISTANCE))
            {
                if (currentState == ZoneState.Static)
                {
                    ProcessWarpEvent(player);
                }
                else if (currentState == ZoneState.Shrinking)
                {
                    ProcessShrinkingDamage(player, distanceFromCenter);
                }
            }
        }

        private void ProcessWarpEvent(PlayerController player)
        {
            float currentTime = Time.time;
            string playerId = player.GetPlayerId();

            // Check warp cooldown
            if (lastWarpTimes.TryGetValue(playerId, out float lastWarpTime))
            {
                if (currentTime - lastWarpTime < MAX_WARP_COOLDOWN)
                    return;
            }

            // Check if player is already in transition
            if (playersInTransition.Contains(playerId))
                return;

            // Find closest active portal
            var closestPortal = FindClosestActivePortal(player.transform.position);
            if (closestPortal.HasValue)
            {
                ExecuteWarpTransition(player, closestPortal.Value);
                lastWarpTimes[playerId] = currentTime;
            }
        }

        private (WarpPortal portal, int index)? FindClosestActivePortal(Vector3 position)
        {
            float minDistance = float.MaxValue;
            int closestIndex = -1;

            for (int i = 0; i < warpPortals.Length; i++)
            {
                if (warpPortals[i].isActive)
                {
                    float distance = Vector3.Distance(position, warpPortals[i].position);
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closestIndex = i;
                    }
                }
            }

            return closestIndex >= 0 ? (warpPortals[closestIndex], closestIndex) : null;
        }

        private void ExecuteWarpTransition(PlayerController player, (WarpPortal portal, int index) sourcePortal)
        {
            string playerId = player.GetPlayerId();
            playersInTransition.Add(playerId);

            // Calculate warp destination
            var oppositePortal = warpPortals[sourcePortal.portal.oppositePortalIndex];
            Vector3 warpDirection = oppositePortal.normal * WARP_OFFSET;
            Vector3 destinationPosition = oppositePortal.position + warpDirection;

            // Validate destination
            if (!ValidateWarpDestination(destinationPosition, player))
            {
                playersInTransition.Remove(playerId);
                warpQueue.Enqueue(player);
                return;
            }

            // Preserve physics state
            var rigidbody = player.GetComponent<Rigidbody>();
            Vector3 preservedVelocity = rigidbody ? rigidbody.velocity : Vector3.zero;
            Vector3 preservedAngularVelocity = rigidbody ? rigidbody.angularVelocity : Vector3.zero;

            // Create warp data for network synchronization
            var warpData = new PlayerWarpData
            {
                playerId = playerId,
                sourcePosition = player.transform.position,
                destinationPosition = destinationPosition,
                velocity = preservedVelocity,
                angularVelocity = preservedAngularVelocity,
                timestamp = Time.time,
                sequenceNumber = nextSequenceNumber++
            };

            // Store for processing in FixedUpdate
            pendingWarps[playerId] = warpData;

            // Trigger effects
            StartCoroutine(ProcessWarpEffects(sourcePortal.portal.position, destinationPosition));

            // Network broadcast (if multiplayer)
            BroadcastWarpEvent(warpData);

            // Schedule cleanup
            StartCoroutine(RemoveFromTransitionAfterDelay(playerId, 0.1f));

            OnPlayerWarped?.Invoke(player);
        }

        private void ProcessPendingWarps()
        {
            foreach (var kvp in pendingWarps.ToList())
            {
                var playerId = kvp.Key;
                var warpData = kvp.Value;
                var player = FindPlayerById(playerId);

                if (player != null)
                {
                    // Execute position change in FixedUpdate for physics consistency
                    player.transform.position = warpData.destinationPosition;

                    var rigidbody = player.GetComponent<Rigidbody>();
                    if (rigidbody != null)
                    {
                        rigidbody.velocity = warpData.velocity;
                        rigidbody.angularVelocity = warpData.angularVelocity;
                    }

                    ShowPlayerWarpEffect(player);
                }

                pendingWarps.Remove(playerId);
            }
        }

        private bool ValidateWarpDestination(Vector3 destination, PlayerController player)
        {
            // Check world bounds
            if (!IsWithinWorldBounds(destination))
                return false;

            // Check for collisions
            if (Physics.CheckSphere(destination, player.GetColliderRadius(), ~playerLayers))
                return false;

            // Check safe zone during static phase
            if (currentState == ZoneState.Static)
            {
                float distanceFromCenter = Vector3.Distance(destination, currentCenter);
                if (distanceFromCenter > (currentRadius * 0.95f))
                    return false;
            }

            // Check separation from other warping players
            foreach (var otherWarp in pendingWarps.Values)
            {
                if (Vector3.Distance(destination, otherWarp.destinationPosition) < MIN_WARP_SEPARATION)
                    return false;
            }

            return true;
        }

        #endregion

        #region Zone Shrinking System

        public void StartShrinkingPhase(int phaseIndex)
        {
            if (phaseIndex >= zonePhases.Length)
            {
                Debug.LogWarning($\"Invalid phase index: {phaseIndex}\");
                return;
            }

            currentPhase = phaseIndex;
            var phase = zonePhases[phaseIndex];

            currentState = ZoneState.Shrinking;
            shrinkStartTime = Time.time;
            shrinkDuration = phase.duration;
            targetRadius = phase.finalRadius;
            targetCenter = currentCenter + phase.centerOffset;

            // Disable warp portals during shrinking
            for (int i = 0; i < warpPortals.Length; i++)
            {
                warpPortals[i].isActive = false;
                if (warpPortals[i].visualEffect != null)
                {
                    warpPortals[i].visualEffect.SetActive(false);
                }
            }

            TriggerShrinkingWarning();
            OnZoneStateChanged?.Invoke(currentState);
            OnZoneShrinkStarted?.Invoke(shrinkDuration);

            StartCoroutine(CompleteShrinkingAfterDelay(shrinkDuration));
        }

        private void ProcessShrinkingPhase()
        {
            float currentTime = Time.time;
            float elapsedTime = currentTime - shrinkStartTime;
            float shrinkProgress = Mathf.Clamp01(elapsedTime / shrinkDuration);

            // Interpolate zone properties
            currentRadius = Mathf.Lerp(initialRadius, targetRadius, shrinkProgress);
            currentCenter = Vector3.Lerp(zoneCenter.position, targetCenter, shrinkProgress);

            UpdatePortalPositions();

            // Apply damage to players outside safe zone
            if (elapsedTime > SHRINKING_GRACE_PERIOD)
            {
                var allPlayers = FindObjectsOfType<PlayerController>();
                foreach (var player in allPlayers)
                {
                    float distanceFromCenter = Vector3.Distance(player.transform.position, currentCenter);
                    if (distanceFromCenter > currentRadius)
                    {
                        ApplyShrinkingDamage(player, distanceFromCenter);
                    }
                }
            }
        }

        private void ApplyShrinkingDamage(PlayerController player, float distanceFromCenter)
        {
            float excessDistance = distanceFromCenter - currentRadius;
            float damageMultiplier = 1.0f + (excessDistance * DISTANCE_DAMAGE_MULTIPLIER);
            float damageAmount = BASE_DAMAGE_PER_SECOND * damageMultiplier * Time.deltaTime;

            // Apply damage through player's health system
            var healthSystem = player.GetComponent<HealthSystem>();
            if (healthSystem != null)
            {
                var damageInfo = new DamageInfo
                {
                    damage = damageAmount,
                    source = null, // Environmental damage
                    hitPoint = player.transform.position,
                    hitDirection = (currentCenter - player.transform.position).normalized,
                    weaponType = WeaponType.Environmental,
                    ignoreArmor = true,
                    shieldPenetration = 0.5f
                };

                healthSystem.TakeDamage(damageInfo);
            }

            ShowZoneDamageEffect(player.transform.position);
        }

        private IEnumerator CompleteShrinkingAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            CompleteShrinkingPhase();
        }

        private void CompleteShrinkingPhase()
        {
            currentState = ZoneState.Static;
            initialRadius = targetRadius;
            zoneCenter.position = targetCenter;

            // Reactivate warp portals with new positions
            UpdatePortalPositions();
            for (int i = 0; i < warpPortals.Length; i++)
            {
                warpPortals[i].isActive = true;
                if (warpPortals[i].visualEffect != null)
                {
                    warpPortals[i].visualEffect.SetActive(true);
                }
            }

            OnZoneStateChanged?.Invoke(currentState);
            OnZoneShrinkCompleted?.Invoke();
        }

        #endregion

        #region Visual Effects

        private void UpdateVisualEffects()
        {
            UpdateZoneVisuals();
            UpdatePortalVisuals();
        }

        private void UpdateZoneVisuals()
        {
            if (zoneIndicator != null)
            {
                UpdateBoundaryCircle();
                UpdateBoundaryColor();
            }
        }

        private void UpdateBoundaryCircle()
        {
            Vector3[] positions = new Vector3[zoneSegments + 1];

            for (int i = 0; i <= zoneSegments; i++)
            {
                float angle = (float)i / zoneSegments * 2f * Mathf.PI;
                Vector3 position = currentCenter + new Vector3(
                    Mathf.Cos(angle) * currentRadius,
                    0f,
                    Mathf.Sin(angle) * currentRadius
                );
                positions[i] = position;
            }

            zoneIndicator.positionCount = zoneSegments + 1;
            zoneIndicator.SetPositions(positions);
        }

        private void UpdateBoundaryColor()
        {
            Color boundaryColor = GetBoundaryColor();
            if (zoneIndicator != null)
            {
                zoneIndicator.color = boundaryColor;
            }
        }

        private Color GetBoundaryColor()
        {
            switch (currentState)
            {
                case ZoneState.Static:
                    return safeZoneColor;
                case ZoneState.Shrinking:
                    float progress = CalculateShrinkProgress();
                    return Color.Lerp(Color.yellow, dangerZoneColor, progress);
                case ZoneState.Transitioning:
                    return Color.blue;
                default:
                    return Color.white;
            }
        }

        private void UpdatePortalVisuals()
        {
            for (int i = 0; i < warpPortals.Length; i++)
            {
                if (warpPortals[i].isActive)
                {
                    ShowActivePortal(i);
                }
                else
                {
                    ShowInactivePortal(i);
                }
            }
        }

        private void ShowActivePortal(int portalIndex)
        {
            if (warpPortals[portalIndex].visualEffect != null)
            {
                warpPortals[portalIndex].visualEffect.SetActive(true);
            }

            if (warpPortals[portalIndex].portalParticles != null)
            {
                var emission = warpPortals[portalIndex].portalParticles.emission;
                emission.enabled = true;
            }
        }

        private void ShowInactivePortal(int portalIndex)
        {
            if (warpPortals[portalIndex].visualEffect != null)
            {
                warpPortals[portalIndex].visualEffect.SetActive(false);
            }

            if (warpPortals[portalIndex].portalParticles != null)
            {
                var emission = warpPortals[portalIndex].portalParticles.emission;
                emission.enabled = false;
            }
        }

        private void CreatePortalVisualEffects(int portalIndex)
        {
            if (warpPortalPrefab == null) return;

            var portal = warpPortals[portalIndex];
            GameObject portalEffect = Instantiate(warpPortalPrefab, portal.position, Quaternion.LookRotation(portal.normal));

            warpPortals[portalIndex].visualEffect = portalEffect;
            warpPortals[portalIndex].portalParticles = portalEffect.GetComponent<ParticleSystem>();
        }

        private IEnumerator ProcessWarpEffects(Vector3 sourcePos, Vector3 destPos)
        {
            TriggerWarpEffects(sourcePos, destPos);
            yield return new WaitForSeconds(0.5f); // Effect duration
        }

        private void TriggerWarpEffects(Vector3 sourcePos, Vector3 destPos)
        {
            // Audio effects
            if (warpSoundEntry != null)
                AudioSource.PlayClipAtPoint(warpSoundEntry, sourcePos);

            if (warpSoundExit != null)
                AudioSource.PlayClipAtPoint(warpSoundExit, destPos);

            // Visual effects would be handled by dedicated VFX manager
            currentMetrics.warpEffectsTriggered++;
        }

        private void ShowPlayerWarpEffect(PlayerController player)
        {
            // Screen effects for the warping player
            // This would integrate with camera effects system
        }

        private void ShowZoneDamageEffect(Vector3 position)
        {
            if (zoneDamageEffectPrefab != null)
            {
                var effect = Instantiate(zoneDamageEffectPrefab, position, Quaternion.identity);
                Destroy(effect, 2f);
            }
        }

        private void TriggerShrinkingWarning()
        {
            if (zoneShrinkingWarning != null)
            {
                AudioSource.PlayClipAtPoint(zoneShrinkingWarning, currentCenter);
            }
        }

        #endregion

        #region Utility Methods

        private void UpdatePortalPositions()
        {
            warpPortals[0].position = currentCenter + new Vector3(0, 0, currentRadius);      // North
            warpPortals[1].position = currentCenter + new Vector3(currentRadius, 0, 0);      // East
            warpPortals[2].position = currentCenter + new Vector3(0, 0, -currentRadius);     // South
            warpPortals[3].position = currentCenter + new Vector3(-currentRadius, 0, 0);     // West

            // Update visual effect positions
            for (int i = 0; i < warpPortals.Length; i++)
            {
                if (warpPortals[i].visualEffect != null)
                {
                    warpPortals[i].visualEffect.transform.position = warpPortals[i].position;
                }
            }
        }

        private void ProcessWarpQueue()
        {
            if (warpQueue.Count > 0 && currentState == ZoneState.Static)
            {
                var player = warpQueue.Dequeue();
                if (player != null)
                {
                    ProcessWarpEvent(player);
                }
            }
        }

        private float CalculateShrinkProgress()
        {
            if (currentState != ZoneState.Shrinking) return 0f;

            float elapsedTime = Time.time - shrinkStartTime;
            return Mathf.Clamp01(elapsedTime / shrinkDuration);
        }

        private PlayerController FindPlayerById(string playerId)
        {
            var allPlayers = FindObjectsOfType<PlayerController>();
            return allPlayers.FirstOrDefault(p => p.GetPlayerId() == playerId);
        }

        private bool IsWithinWorldBounds(Vector3 position)
        {
            // Implement world bounds checking based on your game's constraints
            return true; // Placeholder
        }

        private IEnumerator RemoveFromTransitionAfterDelay(string playerId, float delay)
        {
            yield return new WaitForSeconds(delay);
            playersInTransition.Remove(playerId);
        }

        #endregion

        #region Spatial Grid Optimization

        private void UpdateSpatialGrid()
        {
            if (!enableSpatialOptimization) return;

            foreach (var player in movedPlayers)
            {
                var oldGridPos = CalculateGridPosition(player.GetLastKnownPosition());
                var newGridPos = CalculateGridPosition(player.transform.position);

                if (oldGridPos != newGridPos)
                {
                    // Remove from old cell
                    if (spatialGrid.TryGetValue(oldGridPos, out var oldCell))
                    {
                        oldCell.Remove(player);
                        if (oldGridPos.x >= 0 && oldGridPos.y >= 0 &&
                            oldGridPos.x < gridDirtyFlags.GetLength(0) &&
                            oldGridPos.y < gridDirtyFlags.GetLength(1))
                        {
                            gridDirtyFlags[oldGridPos.x, oldGridPos.y] = true;
                        }
                    }

                    // Add to new cell
                    if (!spatialGrid.TryGetValue(newGridPos, out var newCell))
                    {
                        newCell = new List<PlayerController>();
                        spatialGrid[newGridPos] = newCell;
                    }

                    newCell.Add(player);
                    if (newGridPos.x >= 0 && newGridPos.y >= 0 &&
                        newGridPos.x < gridDirtyFlags.GetLength(0) &&
                        newGridPos.y < gridDirtyFlags.GetLength(1))
                    {
                        gridDirtyFlags[newGridPos.x, newGridPos.y] = true;
                    }

                    player.SetLastKnownPosition(player.transform.position);
                }
            }

            movedPlayers.Clear();
        }

        private Vector2Int CalculateGridPosition(Vector3 worldPosition)
        {
            Vector3 localPos = worldPosition - currentCenter;
            int x = Mathf.FloorToInt((localPos.x + currentRadius) / SPATIAL_GRID_SIZE);
            int y = Mathf.FloorToInt((localPos.z + currentRadius) / SPATIAL_GRID_SIZE);
            return new Vector2Int(x, y);
        }

        private List<Vector2Int> GetBoundaryGridCells()
        {
            var boundaryCells = new List<Vector2Int>();
            float gridRadius = (currentRadius + WARP_THRESHOLD_DISTANCE) / SPATIAL_GRID_SIZE;
            var centerGridPos = CalculateGridPosition(currentCenter);

            for (int x = centerGridPos.x - Mathf.CeilToInt(gridRadius);
                 x <= centerGridPos.x + Mathf.CeilToInt(gridRadius); x++)
            {
                for (int y = centerGridPos.y - Mathf.CeilToInt(gridRadius);
                     y <= centerGridPos.y + Mathf.CeilToInt(gridRadius); y++)
                {
                    if (IsValidGridPosition(x, y))
                    {
                        Vector3 cellWorldPos = GridPositionToWorld(new Vector2Int(x, y));
                        float cellDistance = Vector3.Distance(cellWorldPos, currentCenter);

                        if (cellDistance > (currentRadius - SPATIAL_GRID_SIZE))
                        {
                            boundaryCells.Add(new Vector2Int(x, y));
                        }
                    }
                }
            }

            return boundaryCells;
        }

        private bool IsValidGridPosition(int x, int y)
        {
            return x >= 0 && y >= 0 &&
                   x < gridDirtyFlags.GetLength(0) &&
                   y < gridDirtyFlags.GetLength(1);
        }

        private Vector3 GridPositionToWorld(Vector2Int gridPos)
        {
            float worldX = (gridPos.x * SPATIAL_GRID_SIZE) - currentRadius + currentCenter.x;
            float worldZ = (gridPos.y * SPATIAL_GRID_SIZE) - currentRadius + currentCenter.z;
            return new Vector3(worldX, currentCenter.y, worldZ);
        }

        #endregion

        #region Network Synchronization

        private void BroadcastWarpEvent(PlayerWarpData warpData)
        {
            // Network broadcast implementation would go here
            // For now, we'll just log the event
            Debug.Log($\"Warp Event: Player {warpData.playerId} from {warpData.sourcePosition} to {warpData.destinationPosition}\");
        }

        public void HandleWarpEventMessage(PlayerWarpData message)
        {
            // Validate and process incoming warp events from network
            if (ValidateWarpMessage(message))
            {
                var player = FindPlayerById(message.playerId);
                if (player != null)
                {
                    // Apply lag compensation
                    Vector3 compensatedPosition = ApplyLagCompensation(message);

                    player.transform.position = compensatedPosition;
                    var rigidbody = player.GetComponent<Rigidbody>();
                    if (rigidbody != null)
                    {
                        rigidbody.velocity = message.velocity;
                        rigidbody.angularVelocity = message.angularVelocity;
                    }

                    ShowPlayerWarpEffect(player);
                }
            }
        }

        private bool ValidateWarpMessage(PlayerWarpData message)
        {
            // Implement message validation logic
            float warpDistance = Vector3.Distance(message.sourcePosition, message.destinationPosition);
            float maxWarpDistance = currentRadius * 2f + 100f; // Allow some tolerance

            return warpDistance <= maxWarpDistance;
        }

        private Vector3 ApplyLagCompensation(PlayerWarpData message)
        {
            // Apply lag compensation based on timestamp
            float networkDelay = Time.time - message.timestamp;
            return message.destinationPosition + (message.velocity * networkDelay);
        }

        #endregion

        #region Performance Monitoring

        [System.Serializable]
        private struct ZoneMetrics
        {
            public float warpsPerSecond;
            public float averageWarpLatency;
            public float boundaryCheckTime;
            public float effectRenderTime;
            public int warpEffectsTriggered;
            public int activePlayers;
        }

        private void CollectPerformanceMetrics()
        {
            // Update metrics periodically for monitoring
            currentMetrics.activePlayers = FindObjectsOfType<PlayerController>().Length;

            // Additional metrics collection would be implemented here
        }

        #endregion

        #region Public API

        public bool IsPositionInSafeZone(Vector3 position)
        {
            float distance = Vector3.Distance(position, currentCenter);
            return distance <= currentRadius;
        }

        public float GetDistanceToSafeZone(Vector3 position)
        {
            float distance = Vector3.Distance(position, currentCenter);
            return Mathf.Max(0f, distance - currentRadius);
        }

        public Vector3 GetNearestSafePosition(Vector3 position)
        {
            Vector3 direction = (position - currentCenter).normalized;
            return currentCenter + direction * (currentRadius * 0.9f);
        }

        public float GetCurrentDamagePerSecond()
        {
            if (currentPhase >= 0 && currentPhase < zonePhases.Length)
            {
                return zonePhases[currentPhase].damagePerSecond;
            }
            return 0f;
        }

        public float GetTimeToNextPhase()
        {
            if (currentPhase + 1 >= zonePhases.Length) return -1f;
            return zonePhases[currentPhase + 1].startTime - Time.time;
        }

        public ZoneState GetCurrentState() => currentState;
        public float GetCurrentRadius() => currentRadius;
        public Vector3 GetCurrentCenter() => currentCenter;

        public void RegisterPlayerMovement(PlayerController player)
        {
            if (enableSpatialOptimization && !movedPlayers.Contains(player))
            {
                movedPlayers.Add(player);
            }
        }

        #endregion
    }

    #region Helper Classes and Extensions

    public static class PlayerControllerExtensions
    {
        private static Dictionary<PlayerController, Vector3> lastKnownPositions =
            new Dictionary<PlayerController, Vector3>();

        public static string GetPlayerId(this PlayerController player)
        {
            // Implementation depends on your player ID system
            return player.gameObject.GetInstanceID().ToString();
        }

        public static float GetColliderRadius(this PlayerController player)
        {
            var collider = player.GetComponent<Collider>();
            if (collider is SphereCollider sphere)
                return sphere.radius * player.transform.localScale.x;
            else if (collider is CapsuleCollider capsule)
                return capsule.radius * player.transform.localScale.x;
            else
                return 1f; // Default radius
        }

        public static Vector3 GetLastKnownPosition(this PlayerController player)
        {
            return lastKnownPositions.TryGetValue(player, out Vector3 pos) ? pos : player.transform.position;
        }

        public static void SetLastKnownPosition(this PlayerController player, Vector3 position)
        {
            lastKnownPositions[player] = position;
        }
    }

    #endregion
}