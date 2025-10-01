using UnityEngine;
using UnityEngine.VFX;
using System.Collections.Generic;
using System.Collections;
using Unity.Collections;
using UnityEngine.Rendering;

namespace HiveAsteroidsRoyale.Graphics.VFX
{
    /// <summary>
    /// Comprehensive VFX system for 3D portal barriers in Hive Asteroids Royale
    /// Manages visual states, transitions, and mobile optimization for portal effects
    /// </summary>
    public class PortalBarrierVFXSystem : MonoBehaviour
    {
        [Header("Portal Barrier Configuration")]
        [SerializeField] private PortalBarrierDatabase barrierDatabase;
        [SerializeField] private float maxRenderDistance = 500f;
        [SerializeField] private bool enableDynamicLOD = true;
        [SerializeField] private bool enableMobileOptimizations = true;

        [Header("Visual State Settings")]
        [SerializeField] private BarrierStateConfig countdownState;
        [SerializeField] private BarrierStateConfig warningState;
        [SerializeField] private BarrierStateConfig activeState;
        [SerializeField] private BarrierStateConfig transitionState;

        [Header("Performance Configuration")]
        [SerializeField] private int maxActivePortalBarriers = 12;
        [SerializeField] private LODConfiguration[] lodLevels;
        [SerializeField] private MobileQualitySettings mobileSettings;

        // System components
        private Camera mainCamera;
        private VFXManager vfxManager;
        private Dictionary<int, PortalBarrierInstance> activeBarriers = new Dictionary<int, PortalBarrierInstance>();
        private Queue<PortalBarrierInstance> pooledBarriers = new Queue<PortalBarrierInstance>();

        // Performance tracking
        private int frameCount = 0;
        private float performanceTimer = 0f;
        private const float PERFORMANCE_CHECK_INTERVAL = 1f;

        public delegate void PortalBarrierEventHandler(int barrierId, BarrierState oldState, BarrierState newState);
        public static event PortalBarrierEventHandler OnBarrierStateChanged;

        private void Start()
        {
            InitializeSystem();
            InitializeBarrierPool();
        }

        private void InitializeSystem()
        {
            mainCamera = Camera.main;
            vfxManager = FindObjectOfType<VFXManager>();

            if (barrierDatabase == null)
            {
                barrierDatabase = Resources.Load<PortalBarrierDatabase>("VFX/PortalBarrierDatabase");
            }

            // Subscribe to graphics quality changes
            GraphicsManager.OnQualityChanged += OnGraphicsQualityChanged;
        }

        private void InitializeBarrierPool()
        {
            // Pre-populate barrier instance pool
            for (int i = 0; i < maxActivePortalBarriers * 2; i++)
            {
                var barrier = CreateBarrierInstance();
                pooledBarriers.Enqueue(barrier);
            }
        }

        private PortalBarrierInstance CreateBarrierInstance()
        {
            GameObject barrierObj = new GameObject("PortalBarrier_Pooled");
            barrierObj.transform.parent = transform;
            barrierObj.SetActive(false);

            var instance = barrierObj.AddComponent<PortalBarrierInstance>();
            instance.Initialize(this, barrierDatabase);

            return instance;
        }

        /// <summary>
        /// Creates a new portal barrier with specified configuration
        /// </summary>
        public int CreatePortalBarrier(Vector3 position, Quaternion rotation, PortalAxis axis,
                                     Vector3 dimensions, int portalId = -1)
        {
            if (portalId == -1)
            {
                portalId = GetNextBarrierId();
            }

            if (activeBarriers.ContainsKey(portalId))
            {
                Debug.LogWarning($"Portal barrier {portalId} already exists!");
                return portalId;
            }

            var barrier = GetPooledBarrier();
            if (barrier == null)
            {
                Debug.LogError("No available pooled barriers!");
                return -1;
            }

            barrier.Setup(portalId, position, rotation, axis, dimensions);
            barrier.SetState(BarrierState.Countdown, 0f);
            activeBarriers[portalId] = barrier;

            return portalId;
        }

        /// <summary>
        /// Updates the state of a portal barrier with smooth transitions
        /// </summary>
        public void UpdateBarrierState(int barrierId, BarrierState newState, float intensity = 1f,
                                     float countdownTime = 0f)
        {
            if (!activeBarriers.TryGetValue(barrierId, out var barrier))
            {
                Debug.LogWarning($"Portal barrier {barrierId} not found!");
                return;
            }

            var oldState = barrier.CurrentState;
            barrier.SetState(newState, intensity, countdownTime);

            OnBarrierStateChanged?.Invoke(barrierId, oldState, newState);
        }

        /// <summary>
        /// Removes a portal barrier and returns it to pool
        /// </summary>
        public void RemoveBarrier(int barrierId)
        {
            if (activeBarriers.TryGetValue(barrierId, out var barrier))
            {
                barrier.Cleanup();
                ReturnBarrierToPool(barrier);
                activeBarriers.Remove(barrierId);
            }
        }

        /// <summary>
        /// Triggers collision feedback effects on barrier impact
        /// </summary>
        public void TriggerCollisionFeedback(int barrierId, Vector3 impactPoint, Vector3 impactNormal,
                                           float impactForce, CollisionType collisionType)
        {
            if (!activeBarriers.TryGetValue(barrierId, out var barrier))
                return;

            barrier.PlayCollisionEffect(impactPoint, impactNormal, impactForce, collisionType);

            // Play additional screen effects for player ship collisions
            if (collisionType == CollisionType.PlayerShip)
            {
                TriggerScreenShakeEffect(impactForce);
                TriggerDamageIndicator(impactPoint);
            }
        }

        private void Update()
        {
            UpdatePerformanceMonitoring();
            UpdateLODSystem();
            UpdateActiveBarriers();
        }

        private void UpdatePerformanceMonitoring()
        {
            performanceTimer += Time.deltaTime;
            frameCount++;

            if (performanceTimer >= PERFORMANCE_CHECK_INTERVAL)
            {
                float fps = frameCount / performanceTimer;
                CheckPerformanceThresholds(fps);

                performanceTimer = 0f;
                frameCount = 0;
            }
        }

        private void CheckPerformanceThresholds(float currentFPS)
        {
            if (!enableMobileOptimizations) return;

            // Adaptive quality based on performance
            if (currentFPS < mobileSettings.minAcceptableFPS)
            {
                ReduceBarrierQuality();
            }
            else if (currentFPS > mobileSettings.targetFPS && CanIncreaseQuality())
            {
                IncreaseBarrierQuality();
            }
        }

        private void UpdateLODSystem()
        {
            if (!enableDynamicLOD || mainCamera == null) return;

            foreach (var barrier in activeBarriers.Values)
            {
                if (barrier != null && barrier.gameObject.activeInHierarchy)
                {
                    float distance = Vector3.Distance(mainCamera.transform.position, barrier.transform.position);
                    int lodLevel = CalculateLODLevel(distance);
                    barrier.SetLODLevel(lodLevel);
                }
            }
        }

        private int CalculateLODLevel(float distance)
        {
            for (int i = 0; i < lodLevels.Length; i++)
            {
                if (distance <= lodLevels[i].maxDistance)
                {
                    return i;
                }
            }
            return lodLevels.Length - 1; // Furthest LOD
        }

        private void UpdateActiveBarriers()
        {
            var barriersToRemove = new List<int>();

            foreach (var kvp in activeBarriers)
            {
                var barrier = kvp.Value;
                if (barrier == null || !barrier.gameObject.activeInHierarchy)
                {
                    barriersToRemove.Add(kvp.Key);
                    continue;
                }

                barrier.UpdateBarrier(Time.deltaTime);

                // Cull distant barriers
                if (mainCamera != null)
                {
                    float distance = Vector3.Distance(mainCamera.transform.position, barrier.transform.position);
                    barrier.SetVisible(distance <= maxRenderDistance);
                }
            }

            // Clean up removed barriers
            foreach (int id in barriersToRemove)
            {
                RemoveBarrier(id);
            }
        }

        private PortalBarrierInstance GetPooledBarrier()
        {
            if (pooledBarriers.Count > 0)
            {
                var barrier = pooledBarriers.Dequeue();
                barrier.gameObject.SetActive(true);
                return barrier;
            }

            // Create new instance if pool is empty
            return CreateBarrierInstance();
        }

        private void ReturnBarrierToPool(PortalBarrierInstance barrier)
        {
            if (barrier == null) return;

            barrier.gameObject.SetActive(false);
            barrier.transform.parent = transform;
            pooledBarriers.Enqueue(barrier);
        }

        private void TriggerScreenShakeEffect(float intensity)
        {
            // Integrate with camera shake system
            var cameraShake = mainCamera?.GetComponent<CameraShake>();
            if (cameraShake != null)
            {
                cameraShake.TriggerShake(intensity * 0.1f, 0.3f);
            }
        }

        private void TriggerDamageIndicator(Vector3 worldPosition)
        {
            // Show damage UI indicator at world position
            var uiManager = FindObjectOfType<UIManager>();
            if (uiManager != null)
            {
                uiManager.ShowDamageIndicator(worldPosition);
            }
        }

        private int nextBarrierId = 1;
        private int GetNextBarrierId() => nextBarrierId++;

        private void ReduceBarrierQuality()
        {
            foreach (var barrier in activeBarriers.Values)
            {
                barrier?.ReduceQuality();
            }
        }

        private void IncreaseBarrierQuality()
        {
            foreach (var barrier in activeBarriers.Values)
            {
                barrier?.IncreaseQuality();
            }
        }

        private bool CanIncreaseQuality()
        {
            // Check if we have performance headroom
            return activeBarriers.Count < maxActivePortalBarriers * 0.8f;
        }

        private void OnGraphicsQualityChanged(int qualityLevel, string levelName)
        {
            // Update all active barriers with new quality settings
            foreach (var barrier in activeBarriers.Values)
            {
                barrier?.SetQualityLevel(qualityLevel);
            }
        }

        // Public API
        public int GetActiveBarrierCount() => activeBarriers.Count;
        public PortalBarrierInstance GetBarrier(int barrierId) => activeBarriers.GetValueOrDefault(barrierId);
        public IReadOnlyDictionary<int, PortalBarrierInstance> GetActiveBarriers() => activeBarriers;

        public void SetMaxRenderDistance(float distance)
        {
            maxRenderDistance = distance;
        }

        public void EnableLOD(bool enable)
        {
            enableDynamicLOD = enable;
        }

        private void OnDestroy()
        {
            // Clean up all barriers
            foreach (var barrier in activeBarriers.Values)
            {
                if (barrier != null)
                {
                    DestroyImmediate(barrier.gameObject);
                }
            }

            while (pooledBarriers.Count > 0)
            {
                var barrier = pooledBarriers.Dequeue();
                if (barrier != null)
                {
                    DestroyImmediate(barrier.gameObject);
                }
            }

            GraphicsManager.OnQualityChanged -= OnGraphicsQualityChanged;
        }
    }

    /// <summary>
    /// Portal barrier visual states
    /// </summary>
    public enum BarrierState
    {
        Countdown,      // Semi-transparent with pulsing glow
        Warning,        // Increasing opacity with faster pulse
        Active,         // Solid barriers with energy field
        Transition,     // Smooth state changes with particles
        Disabled        // Invisible/inactive
    }

    /// <summary>
    /// Portal axis orientation for visual differentiation
    /// </summary>
    public enum PortalAxis
    {
        X,  // Red tinted portals
        Y,  // Green tinted portals
        Z   // Blue tinted portals
    }

    /// <summary>
    /// Types of collisions for different feedback effects
    /// </summary>
    public enum CollisionType
    {
        PlayerShip,
        EnemyShip,
        Asteroid,
        Projectile,
        Debris
    }

    /// <summary>
    /// Configuration for each barrier visual state
    /// </summary>
    [System.Serializable]
    public class BarrierStateConfig
    {
        public float opacity = 0.6f;
        public float pulseSpeed = 1f;
        public Color baseColor = Color.white;
        public float energyFieldIntensity = 1f;
        public float particleDensity = 1f;
        public bool enableShockwaves = false;
        public AnimationCurve intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);
    }

    /// <summary>
    /// LOD configuration for distance-based quality scaling
    /// </summary>
    [System.Serializable]
    public class LODConfiguration
    {
        public float maxDistance = 100f;
        public float particleMultiplier = 1f;
        public float shaderComplexity = 1f;
        public bool enableEnergyField = true;
        public bool enableParticles = true;
        public bool enableLighting = true;
        public int textureResolutionScale = 1; // 1 = full, 2 = half, 4 = quarter
    }

    /// <summary>
    /// Mobile-specific quality settings
    /// </summary>
    [System.Serializable]
    public class MobileQualitySettings
    {
        public float minAcceptableFPS = 30f;
        public float targetFPS = 60f;
        public int maxParticlesPerBarrier = 500;
        public bool enableShaderFallbacks = true;
        public bool enableBatchedRendering = true;
        public float batteryOptimizationThreshold = 0.2f; // Below 20% battery
    }
}