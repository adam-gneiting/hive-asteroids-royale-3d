using UnityEngine;
using System.Collections.Generic;
using System.Collections;

namespace HiveAsteroidsRoyale.Physics
{
    /// <summary>
    /// Main physics system integration for Hive Asteroids Royale 3D
    /// Coordinates all physics subsystems and provides unified interface
    /// </summary>
    public class PhysicsSystemIntegration : MonoBehaviour
    {
        [Header("Physics Configuration")]
        [SerializeField] private PhysicsQualitySettings defaultQualitySettings;
        [SerializeField] private float targetFrameRate = 60f;
        [SerializeField] private float performanceCheckInterval = 1f;

        [Header("Spatial Partitioning")]
        [SerializeField] private Vector3 worldBounds = new Vector3(2000f, 500f, 2000f);
        [SerializeField] private float baseCellSize = 50f;

        [Header("Object Pooling")]
        [SerializeField] private int maxPooledObjects = 5000;
        [SerializeField] private ObjectPoolConfiguration[] poolConfigurations;

        // Subsystem Components
        private PlayerMovementSystem playerMovementSystem;
        private AsteroidPhysicsSystem asteroidPhysicsSystem;
        private ProjectileSystem projectileSystem;
        private CollisionDetectionSystem collisionSystem;
        private NetworkPredictionSystem networkPredictionSystem;
        private PerformanceScalingSystem performanceSystem;

        // Performance Management
        private PerformanceProfile devicePerformance;
        private PhysicsQualitySettings currentQualitySettings;
        private float lastPerformanceCheck;
        private Queue<float> frameTimeHistory = new Queue<float>();

        // Events
        public System.Action<CollisionData> OnCollisionDetected;
        public System.Action<PerformanceProfile> OnPerformanceProfileUpdated;

        #region Unity Lifecycle

        private void Awake()
        {
            InitializePhysicsSubsystems();
            ProfileDevicePerformance();
            SetupObjectPools();
        }

        private void Start()
        {
            StartCoroutine(PerformanceMonitoringCoroutine());
        }

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;

            // Apply frame rate compensation
            float compensatedDeltaTime = CalculateCompensatedDeltaTime(deltaTime);

            // Update all physics subsystems
            UpdatePhysicsSubsystems(compensatedDeltaTime);

            // Track frame performance
            TrackFramePerformance(deltaTime);
        }

        private void OnDrawGizmos()
        {
            if (collisionSystem != null)
            {
                collisionSystem.DrawDebugGizmos();
            }
        }

        #endregion

        #region Initialization

        private void InitializePhysicsSubsystems()
        {
            // Initialize player movement system
            playerMovementSystem = GetComponent<PlayerMovementSystem>();
            if (playerMovementSystem == null)
            {
                playerMovementSystem = gameObject.AddComponent<PlayerMovementSystem>();
            }

            // Initialize asteroid physics system
            asteroidPhysicsSystem = GetComponent<AsteroidPhysicsSystem>();
            if (asteroidPhysicsSystem == null)
            {
                asteroidPhysicsSystem = gameObject.AddComponent<AsteroidPhysicsSystem>();
            }

            // Initialize projectile system
            projectileSystem = GetComponent<ProjectileSystem>();
            if (projectileSystem == null)
            {
                projectileSystem = gameObject.AddComponent<ProjectileSystem>();
            }

            // Initialize collision detection system
            collisionSystem = GetComponent<CollisionDetectionSystem>();
            if (collisionSystem == null)
            {
                collisionSystem = gameObject.AddComponent<CollisionDetectionSystem>();
            }

            // Initialize network prediction system
            networkPredictionSystem = GetComponent<NetworkPredictionSystem>();
            if (networkPredictionSystem == null)
            {
                networkPredictionSystem = gameObject.AddComponent<NetworkPredictionSystem>();
            }

            // Initialize performance scaling system
            performanceSystem = GetComponent<PerformanceScalingSystem>();
            if (performanceSystem == null)
            {
                performanceSystem = gameObject.AddComponent<PerformanceScalingSystem>();
            }

            // Wire up event handlers
            if (collisionSystem != null)
            {
                collisionSystem.OnCollisionDetected += HandleCollisionDetected;
            }

            Debug.Log("Physics subsystems initialized successfully");
        }

        private void ProfileDevicePerformance()
        {
            devicePerformance = performanceSystem.ProfileDevice();
            currentQualitySettings = CalculateQualityFromProfile(devicePerformance);

            // Apply initial settings to all subsystems
            ApplyQualitySettings(currentQualitySettings);

            OnPerformanceProfileUpdated?.Invoke(devicePerformance);

            Debug.Log($"Device performance profiled: {devicePerformance.tier} (Score: {devicePerformance.overallScore:F2})");
        }

        private void SetupObjectPools()
        {
            if (poolConfigurations == null || poolConfigurations.Length == 0)
            {
                Debug.LogWarning("No object pool configurations specified");
                return;
            }

            foreach (var config in poolConfigurations)
            {
                ObjectPoolManager.Instance.CreatePool(config.objectType, config.initialSize, config.maxSize, config.prefab);
            }

            Debug.Log($"Object pools initialized for {poolConfigurations.Length} object types");
        }

        #endregion

        #region Physics Updates

        private void UpdatePhysicsSubsystems(float deltaTime)
        {
            // Update in dependency order

            // 1. Update input and player movement
            if (playerMovementSystem != null && playerMovementSystem.enabled)
            {
                playerMovementSystem.UpdateMovement(deltaTime);
            }

            // 2. Update asteroid physics
            if (asteroidPhysicsSystem != null && asteroidPhysicsSystem.enabled)
            {
                asteroidPhysicsSystem.UpdateAsteroids(deltaTime);
            }

            // 3. Update projectiles
            if (projectileSystem != null && projectileSystem.enabled)
            {
                projectileSystem.UpdateProjectiles(deltaTime);
            }

            // 4. Update collision detection
            if (collisionSystem != null && collisionSystem.enabled)
            {
                var collisions = collisionSystem.DetectCollisions();
                ProcessCollisions(collisions);
            }

            // 5. Update network prediction
            if (networkPredictionSystem != null && networkPredictionSystem.enabled)
            {
                networkPredictionSystem.UpdatePrediction(deltaTime);
            }
        }

        private void ProcessCollisions(List<CollisionData> collisions)
        {
            foreach (var collision in collisions)
            {
                // Handle collision based on object types
                HandleCollisionPhysics(collision);

                // Notify listeners
                OnCollisionDetected?.Invoke(collision);
            }
        }

        private void HandleCollisionPhysics(CollisionData collision)
        {
            // Apply collision response based on object types
            if (collision.object1.CompareTag("Player") && collision.object2.CompareTag("Asteroid"))
            {
                HandlePlayerAsteroidCollision(collision);
            }
            else if (collision.object1.CompareTag("Projectile") && collision.object2.CompareTag("Asteroid"))
            {
                HandleProjectileAsteroidCollision(collision);
            }
            else if (collision.object1.CompareTag("Player") && collision.object2.CompareTag("Player"))
            {
                HandlePlayerPlayerCollision(collision);
            }
        }

        #endregion

        #region Performance Management

        private IEnumerator PerformanceMonitoringCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(performanceCheckInterval);

                // Calculate average frame time
                float averageFrameTime = CalculateAverageFrameTime();
                float targetFrameTime = 1f / targetFrameRate;

                // Check if quality adjustment is needed
                if (averageFrameTime > targetFrameTime * 1.2f) // 20% tolerance
                {
                    ReducePhysicsQuality();
                }
                else if (averageFrameTime < targetFrameTime * 0.8f)
                {
                    IncreasePhysicsQuality();
                }
            }
        }

        private void TrackFramePerformance(float deltaTime)
        {
            frameTimeHistory.Enqueue(deltaTime);

            // Keep only recent frame times
            while (frameTimeHistory.Count > 60) // Last 60 frames
            {
                frameTimeHistory.Dequeue();
            }
        }

        private float CalculateAverageFrameTime()
        {
            if (frameTimeHistory.Count == 0) return 0f;

            float total = 0f;
            foreach (float frameTime in frameTimeHistory)
            {
                total += frameTime;
            }

            return total / frameTimeHistory.Count;
        }

        private void ReducePhysicsQuality()
        {
            float newQuality = Mathf.Max(currentQualitySettings.overallQuality - 0.1f, 0.1f);
            var newSettings = performanceSystem.CalculateSettingsFromQuality(newQuality, devicePerformance);
            ApplyQualitySettings(newSettings);

            Debug.Log($"Physics quality reduced to {newQuality:F1}");
        }

        private void IncreasePhysicsQuality()
        {
            float newQuality = Mathf.Min(currentQualitySettings.overallQuality + 0.05f, 1.0f);
            var newSettings = performanceSystem.CalculateSettingsFromQuality(newQuality, devicePerformance);
            ApplyQualitySettings(newSettings);

            Debug.Log($"Physics quality increased to {newQuality:F1}");
        }

        private void ApplyQualitySettings(PhysicsQualitySettings settings)
        {
            currentQualitySettings = settings;

            // Apply settings to each subsystem
            if (asteroidPhysicsSystem != null)
            {
                asteroidPhysicsSystem.ApplyQualitySettings(settings);
            }

            if (projectileSystem != null)
            {
                projectileSystem.ApplyQualitySettings(settings);
            }

            if (collisionSystem != null)
            {
                collisionSystem.ApplyQualitySettings(settings);
            }

            if (networkPredictionSystem != null)
            {
                networkPredictionSystem.ApplyQualitySettings(settings);
            }
        }

        #endregion

        #region Frame Rate Compensation

        private float CalculateCompensatedDeltaTime(float deltaTime)
        {
            const float MAX_DELTA_TIME = 0.033f; // 30 FPS cap
            const float MIN_DELTA_TIME = 0.008f; // 120 FPS cap

            float clampedDeltaTime = Mathf.Clamp(deltaTime, MIN_DELTA_TIME, MAX_DELTA_TIME);

            float actualFrameRate = 1f / clampedDeltaTime;
            float frameRateRatio = targetFrameRate / actualFrameRate;

            float compensatedDeltaTime;

            if (frameRateRatio > 1.2f)
            {
                // Running slower than target, need to catch up
                compensatedDeltaTime = clampedDeltaTime * Mathf.Min(frameRateRatio, 2.0f);
            }
            else if (frameRateRatio < 0.8f)
            {
                // Running faster than target, slow down physics
                compensatedDeltaTime = clampedDeltaTime * Mathf.Max(frameRateRatio, 0.5f);
            }
            else
            {
                // Close to target frame rate
                compensatedDeltaTime = clampedDeltaTime;
            }

            return compensatedDeltaTime;
        }

        #endregion

        #region Collision Handling

        private void HandlePlayerAsteroidCollision(CollisionData collision)
        {
            var player = collision.object1.GetComponent<PlayerController>();
            var asteroid = collision.object2.GetComponent<AsteroidController>();

            if (player != null && asteroid != null)
            {
                // Calculate collision impulse
                Vector3 collisionImpulse = CalculateCollisionImpulse(collision);

                // Apply damage to player
                float damage = CalculateCollisionDamage(collision);
                player.TakeDamage(damage);

                // Apply physics response
                player.ApplyImpulse(collisionImpulse);

                // Handle asteroid fragmentation if needed
                if (asteroid.CanFragment())
                {
                    var fragments = asteroidPhysicsSystem.FragmentAsteroid(asteroid, collision.contactPoint, collisionImpulse);
                    SpawnAsteroidFragments(fragments);
                }
            }
        }

        private void HandleProjectileAsteroidCollision(CollisionData collision)
        {
            var projectile = collision.object1.GetComponent<ProjectileController>();
            var asteroid = collision.object2.GetComponent<AsteroidController>();

            if (projectile != null && asteroid != null)
            {
                // Calculate impact force
                Vector3 impactForce = projectile.GetVelocity() * projectile.GetMass();

                // Apply damage to asteroid
                float damage = projectile.GetDamage();
                asteroid.TakeDamage(damage);

                // Fragment asteroid if destroyed
                if (asteroid.IsDestroyed() && asteroid.CanFragment())
                {
                    var fragments = asteroidPhysicsSystem.FragmentAsteroid(asteroid, collision.contactPoint, impactForce);
                    SpawnAsteroidFragments(fragments);
                }

                // Destroy projectile
                projectileSystem.DestroyProjectile(projectile);
            }
        }

        private void HandlePlayerPlayerCollision(CollisionData collision)
        {
            var player1 = collision.object1.GetComponent<PlayerController>();
            var player2 = collision.object2.GetComponent<PlayerController>();

            if (player1 != null && player2 != null)
            {
                // Calculate elastic collision response
                Vector3 impulse1, impulse2;
                CalculateElasticCollision(collision, out impulse1, out impulse2);

                // Apply impulses
                player1.ApplyImpulse(impulse1);
                player2.ApplyImpulse(impulse2);

                // Apply minor collision damage
                float collisionDamage = CalculatePlayerCollisionDamage(collision);
                player1.TakeDamage(collisionDamage);
                player2.TakeDamage(collisionDamage);
            }
        }

        private void HandleCollisionDetected(CollisionData collision)
        {
            // Handle collision effects, sounds, particles, etc.
            SpawnCollisionEffects(collision);
        }

        #endregion

        #region Physics Calculations

        private Vector3 CalculateCollisionImpulse(CollisionData collision)
        {
            var rb1 = collision.object1.GetComponent<Rigidbody>();
            var rb2 = collision.object2.GetComponent<Rigidbody>();

            if (rb1 == null || rb2 == null) return Vector3.zero;

            // Calculate relative velocity
            Vector3 relativeVelocity = rb2.velocity - rb1.velocity;

            // Calculate collision normal
            Vector3 normal = collision.contactNormal;

            // Calculate relative velocity in collision normal direction
            float velAlongNormal = Vector3.Dot(relativeVelocity, normal);

            // Do not resolve if velocities are separating
            if (velAlongNormal > 0) return Vector3.zero;

            // Calculate restitution (bounciness)
            float restitution = 0.3f; // Can be made configurable

            // Calculate impulse scalar
            float impulseScalar = -(1 + restitution) * velAlongNormal;
            impulseScalar /= (1 / rb1.mass) + (1 / rb2.mass);

            // Apply impulse
            Vector3 impulse = impulseScalar * normal;

            return impulse;
        }

        private float CalculateCollisionDamage(CollisionData collision)
        {
            var rb1 = collision.object1.GetComponent<Rigidbody>();
            var rb2 = collision.object2.GetComponent<Rigidbody>();

            if (rb1 == null || rb2 == null) return 0f;

            // Calculate impact velocity
            Vector3 relativeVelocity = rb2.velocity - rb1.velocity;
            float impactSpeed = relativeVelocity.magnitude;

            // Base damage on impact speed and masses
            float damage = impactSpeed * Mathf.Sqrt(rb1.mass * rb2.mass) * 0.1f;

            return Mathf.Clamp(damage, 0f, 100f);
        }

        private void CalculateElasticCollision(CollisionData collision, out Vector3 impulse1, out Vector3 impulse2)
        {
            var rb1 = collision.object1.GetComponent<Rigidbody>();
            var rb2 = collision.object2.GetComponent<Rigidbody>();

            impulse1 = Vector3.zero;
            impulse2 = Vector3.zero;

            if (rb1 == null || rb2 == null) return;

            float m1 = rb1.mass;
            float m2 = rb2.mass;
            Vector3 v1 = rb1.velocity;
            Vector3 v2 = rb2.velocity;

            // Elastic collision formula
            Vector3 newV1 = ((m1 - m2) * v1 + 2 * m2 * v2) / (m1 + m2);
            Vector3 newV2 = ((m2 - m1) * v2 + 2 * m1 * v1) / (m1 + m2);

            impulse1 = m1 * (newV1 - v1);
            impulse2 = m2 * (newV2 - v2);
        }

        private float CalculatePlayerCollisionDamage(CollisionData collision)
        {
            var rb1 = collision.object1.GetComponent<Rigidbody>();
            var rb2 = collision.object2.GetComponent<Rigidbody>();

            if (rb1 == null || rb2 == null) return 0f;

            Vector3 relativeVelocity = rb2.velocity - rb1.velocity;
            float impactSpeed = relativeVelocity.magnitude;

            // Light damage for player-player collisions
            return Mathf.Clamp(impactSpeed * 2f, 0f, 20f);
        }

        #endregion

        #region Helper Methods

        private PhysicsQualitySettings CalculateQualityFromProfile(PerformanceProfile profile)
        {
            return performanceSystem.CalculateSettingsFromQuality(profile.overallScore, profile);
        }

        private void SpawnAsteroidFragments(List<AsteroidFragment> fragments)
        {
            foreach (var fragment in fragments)
            {
                asteroidPhysicsSystem.SpawnFragmentAsteroid(fragment);
            }
        }

        private void SpawnCollisionEffects(CollisionData collision)
        {
            // Spawn particle effects, play sounds, etc.
            // This would integrate with the effects system
        }

        #endregion

        #region Public API

        public void SetTargetFrameRate(float frameRate)
        {
            targetFrameRate = frameRate;
        }

        public void ForceQualityLevel(float quality)
        {
            quality = Mathf.Clamp01(quality);
            var newSettings = performanceSystem.CalculateSettingsFromQuality(quality, devicePerformance);
            ApplyQualitySettings(newSettings);
        }

        public PhysicsQualitySettings GetCurrentQualitySettings()
        {
            return currentQualitySettings;
        }

        public PerformanceProfile GetDevicePerformance()
        {
            return devicePerformance;
        }

        public float GetAverageFrameTime()
        {
            return CalculateAverageFrameTime();
        }

        #endregion
    }

    #region Supporting Data Structures

    [System.Serializable]
    public class ObjectPoolConfiguration
    {
        public string objectType;
        public int initialSize = 10;
        public int maxSize = 100;
        public GameObject prefab;
    }

    [System.Serializable]
    public class PhysicsQualitySettings
    {
        [Range(0f, 1f)]
        public float overallQuality = 1f;

        [Range(10f, 120f)]
        public float physicsUpdateRate = 60f;

        [Range(1, 8)]
        public int maxPhysicsSubsteps = 4;

        public CollisionDetectionMode collisionDetectionMode = CollisionDetectionMode.Continuous;

        [Range(10f, 200f)]
        public float spatialGridCellSize = 50f;

        [Range(4, 32)]
        public int maxObjectsPerCell = 16;

        [Range(1, 20)]
        public int solverIterations = 8;

        [Range(50, 2000)]
        public int maxParticles = 1000;

        [Range(25f, 200f)]
        public float lodNearDistance = 100f;

        [Range(100f, 1000f)]
        public float lodFarDistance = 500f;
    }

    public enum CollisionDetectionMode
    {
        DiscreteBasic,
        DiscreteEnhanced,
        Continuous
    }

    public enum PerformanceTier
    {
        Low,
        Medium,
        High
    }

    [System.Serializable]
    public class PerformanceProfile
    {
        public PerformanceTier tier;
        public float cpuScore;
        public float memoryScore;
        public float gpuScore;
        public float collisionScore;
        public float overallScore;
    }

    public class CollisionData
    {
        public GameObject object1;
        public GameObject object2;
        public Vector3 contactPoint;
        public Vector3 contactNormal;
        public float penetrationDepth;
        public Vector3 relativeVelocity;
    }

    public class AsteroidFragment
    {
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public Quaternion rotation;
        public float mass;
        public float size;
        public float health;
    }

    #endregion
}