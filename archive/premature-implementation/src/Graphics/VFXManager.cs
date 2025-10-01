using UnityEngine;
using UnityEngine.VFX;
using System.Collections.Generic;
using System.Collections;
using Unity.Collections;

namespace HiveAsteroidsRoyale.Graphics
{
    /// <summary>
    /// Centralized VFX management system for Hive Asteroids Royale 3D
    /// Handles particle effects, pooling, and mobile optimization
    /// </summary>
    public class VFXManager : MonoBehaviour
    {
        [Header("VFX Configuration")]
        [SerializeField] private VFXEffectDatabase effectDatabase;
        [SerializeField] private int maxActiveEffects = 50;
        [SerializeField] private float cullingDistance = 200f;
        [SerializeField] private bool enableMobileOptimizations = true;

        [Header("Quality Scaling")]
        [SerializeField] private float[] qualityMultipliers = { 1.0f, 0.75f, 0.5f, 0.25f, 0.1f };
        [SerializeField] private int[] maxParticlesPerQuality = { 10000, 7500, 5000, 2500, 1000 };

        [Header("Performance Monitoring")]
        [SerializeField] private bool enablePerformanceTracking = true;
        [SerializeField] private float performanceCheckInterval = 1f;

        // Pooling system
        private Dictionary<VFXEffectType, Queue<PooledVFXEffect>> effectPools =
            new Dictionary<VFXEffectType, Queue<PooledVFXEffect>>();
        private List<PooledVFXEffect> activeEffects = new List<PooledVFXEffect>();

        // Performance tracking
        private int currentParticleCount = 0;
        private int maxParticleCount = 10000;
        private float lastPerformanceCheck = 0f;
        private Camera mainCamera;

        // Quality management
        private int currentQualityLevel = 2; // Medium by default

        public delegate void VFXPerformanceHandler(int particleCount, int activeEffects, float gpuTime);
        public static event VFXPerformanceHandler OnVFXPerformanceUpdate;

        private void Start()
        {
            InitializeVFXSystem();
            SetupEffectPools();
            StartPerformanceMonitoring();
        }

        private void InitializeVFXSystem()
        {
            mainCamera = Camera.main;
            maxParticleCount = maxParticlesPerQuality[currentQualityLevel];

            // Subscribe to graphics quality changes
            GraphicsManager.OnQualityChanged += OnQualityLevelChanged;

            // Initialize effect database if not assigned
            if (effectDatabase == null)
            {
                effectDatabase = Resources.Load<VFXEffectDatabase>("VFX/EffectDatabase");
            }
        }

        private void SetupEffectPools()
        {
            if (effectDatabase == null) return;

            foreach (var effectType in System.Enum.GetValues(typeof(VFXEffectType)))
            {
                var type = (VFXEffectType)effectType;
                effectPools[type] = new Queue<PooledVFXEffect>();

                // Pre-populate pools
                int poolSize = GetPoolSizeForEffect(type);
                for (int i = 0; i < poolSize; i++)
                {
                    var effect = CreatePooledEffect(type);
                    if (effect != null)
                    {
                        effectPools[type].Enqueue(effect);
                    }
                }
            }
        }

        private int GetPoolSizeForEffect(VFXEffectType effectType)
        {
            return effectType switch
            {
                VFXEffectType.Explosion => 10,
                VFXEffectType.EngineTrail => 20,
                VFXEffectType.WeaponFire => 15,
                VFXEffectType.ShieldHit => 8,
                VFXEffectType.AsteroidDestruction => 5,
                VFXEffectType.SpaceDust => 2,
                VFXEffectType.ThrusterGlow => 10,
                VFXEffectType.WarpEffect => 3,
                _ => 5
            };
        }

        private PooledVFXEffect CreatePooledEffect(VFXEffectType effectType)
        {
            var effectData = effectDatabase.GetEffect(effectType);
            if (effectData == null || effectData.prefab == null) return null;

            GameObject effectObj = Instantiate(effectData.prefab, transform);
            effectObj.SetActive(false);

            var pooledEffect = effectObj.GetComponent<PooledVFXEffect>();
            if (pooledEffect == null)
            {
                pooledEffect = effectObj.AddComponent<PooledVFXEffect>();
            }

            pooledEffect.Initialize(effectType, this);
            return pooledEffect;
        }

        public PooledVFXEffect PlayEffect(VFXEffectType effectType, Vector3 position,
                                         Quaternion rotation = default, Transform parent = null,
                                         float intensity = 1f, float duration = -1f)
        {
            // Check if we're over the particle limit
            if (currentParticleCount >= maxParticleCount && enableMobileOptimizations)
            {
                return null;
            }

            // Check distance culling
            if (mainCamera != null &&
                Vector3.Distance(position, mainCamera.transform.position) > cullingDistance)
            {
                return null;
            }

            var effect = GetPooledEffect(effectType);
            if (effect == null) return null;

            // Configure effect
            effect.transform.position = position;
            effect.transform.rotation = rotation == default ? Quaternion.identity : rotation;
            effect.transform.parent = parent;

            // Apply quality scaling
            float qualityScale = qualityMultipliers[currentQualityLevel];
            effect.SetIntensity(intensity * qualityScale);

            if (duration > 0)
            {
                effect.SetDuration(duration);
            }

            // Activate and track
            effect.gameObject.SetActive(true);
            effect.Play();
            activeEffects.Add(effect);

            return effect;
        }

        private PooledVFXEffect GetPooledEffect(VFXEffectType effectType)
        {
            if (!effectPools.ContainsKey(effectType) || effectPools[effectType].Count == 0)
            {
                // Create new effect if pool is empty
                return CreatePooledEffect(effectType);
            }

            return effectPools[effectType].Dequeue();
        }

        public void ReturnEffectToPool(PooledVFXEffect effect)
        {
            if (effect == null) return;

            effect.gameObject.SetActive(false);
            effect.transform.parent = transform;
            activeEffects.Remove(effect);

            if (effectPools.ContainsKey(effect.EffectType))
            {
                effectPools[effect.EffectType].Enqueue(effect);
            }
        }

        private void StartPerformanceMonitoring()
        {
            if (enablePerformanceTracking)
            {
                StartCoroutine(PerformanceMonitoringCoroutine());
            }
        }

        private IEnumerator PerformanceMonitoringCoroutine()
        {
            while (enablePerformanceTracking)
            {
                yield return new WaitForSeconds(performanceCheckInterval);
                UpdatePerformanceMetrics();
            }
        }

        private void UpdatePerformanceMetrics()
        {
            // Count active particles
            currentParticleCount = 0;
            foreach (var effect in activeEffects)
            {
                if (effect != null && effect.IsPlaying())
                {
                    currentParticleCount += effect.GetParticleCount();
                }
            }

            // Clean up finished effects
            for (int i = activeEffects.Count - 1; i >= 0; i--)
            {
                if (activeEffects[i] == null || !activeEffects[i].IsPlaying())
                {
                    if (activeEffects[i] != null)
                    {
                        ReturnEffectToPool(activeEffects[i]);
                    }
                    else
                    {
                        activeEffects.RemoveAt(i);
                    }
                }
            }

            OnVFXPerformanceUpdate?.Invoke(currentParticleCount, activeEffects.Count, 0f);

            // Adaptive quality adjustment
            if (enableMobileOptimizations)
            {
                AdaptiveQualityAdjustment();
            }
        }

        private void AdaptiveQualityAdjustment()
        {
            // If we're consistently over particle budget, reduce quality temporarily
            if (currentParticleCount > maxParticleCount * 0.9f)
            {
                ReduceEffectQuality();
            }
            else if (currentParticleCount < maxParticleCount * 0.5f)
            {
                RestoreEffectQuality();
            }
        }

        private void ReduceEffectQuality()
        {
            foreach (var effect in activeEffects)
            {
                if (effect != null && effect.IsPlaying())
                {
                    effect.ReduceQuality();
                }
            }
        }

        private void RestoreEffectQuality()
        {
            foreach (var effect in activeEffects)
            {
                if (effect != null && effect.IsPlaying())
                {
                    effect.RestoreQuality();
                }
            }
        }

        private void OnQualityLevelChanged(int newQualityLevel, string levelName)
        {
            currentQualityLevel = newQualityLevel;
            maxParticleCount = maxParticlesPerQuality[currentQualityLevel];

            // Update all active effects
            foreach (var effect in activeEffects)
            {
                if (effect != null)
                {
                    effect.SetQualityLevel(currentQualityLevel);
                }
            }
        }

        // Public API
        public void StopAllEffects()
        {
            foreach (var effect in activeEffects)
            {
                if (effect != null)
                {
                    effect.Stop();
                }
            }
        }

        public void StopEffectsByType(VFXEffectType effectType)
        {
            foreach (var effect in activeEffects)
            {
                if (effect != null && effect.EffectType == effectType)
                {
                    effect.Stop();
                }
            }
        }

        public int GetActiveEffectCount() => activeEffects.Count;
        public int GetCurrentParticleCount() => currentParticleCount;
        public float GetParticleUtilization() => (float)currentParticleCount / maxParticleCount;

        public void SetCullingDistance(float distance)
        {
            cullingDistance = distance;
        }

        public void SetMaxParticleCount(int count)
        {
            maxParticleCount = count;
        }

        private void OnDestroy()
        {
            StopAllCoroutines();

            // Clean up all pooled effects
            foreach (var pool in effectPools.Values)
            {
                while (pool.Count > 0)
                {
                    var effect = pool.Dequeue();
                    if (effect != null)
                    {
                        DestroyImmediate(effect.gameObject);
                    }
                }
            }

            GraphicsManager.OnQualityChanged -= OnQualityLevelChanged;
        }
    }

    /// <summary>
    /// Effect types supported by the VFX system
    /// </summary>
    public enum VFXEffectType
    {
        Explosion,
        EngineTrail,
        WeaponFire,
        ShieldHit,
        AsteroidDestruction,
        SpaceDust,
        ThrusterGlow,
        WarpEffect,
        LaserBeam,
        PlasmaCharge,
        ImpactSpark,
        DebrisField
    }

    /// <summary>
    /// Individual pooled VFX effect component
    /// </summary>
    public class PooledVFXEffect : MonoBehaviour
    {
        [Header("Effect Settings")]
        [SerializeField] private ParticleSystem[] particleSystems;
        [SerializeField] private VisualEffect visualEffect;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Light effectLight;

        [Header("Mobile Optimization")]
        [SerializeField] private int[] qualityParticleCounts = { 1000, 750, 500, 250, 100 };
        [SerializeField] private float[] qualityIntensities = { 1.0f, 0.8f, 0.6f, 0.4f, 0.2f };

        public VFXEffectType EffectType { get; private set; }

        private VFXManager manager;
        private float originalIntensity = 1f;
        private int originalParticleCount;
        private bool isPlaying = false;
        private Coroutine durationCoroutine;

        public void Initialize(VFXEffectType effectType, VFXManager vfxManager)
        {
            EffectType = effectType;
            manager = vfxManager;

            // Cache original settings
            if (particleSystems == null || particleSystems.Length == 0)
            {
                particleSystems = GetComponentsInChildren<ParticleSystem>();
            }

            if (visualEffect == null)
            {
                visualEffect = GetComponent<VisualEffect>();
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (effectLight == null)
            {
                effectLight = GetComponent<Light>();
            }

            // Store original particle count
            if (particleSystems.Length > 0)
            {
                var main = particleSystems[0].main;
                originalParticleCount = main.maxParticles;
            }
        }

        public void Play()
        {
            isPlaying = true;

            // Start particle systems
            foreach (var ps in particleSystems)
            {
                if (ps != null) ps.Play();
            }

            // Start visual effect
            if (visualEffect != null)
            {
                visualEffect.Play();
            }

            // Play audio
            if (audioSource != null && !audioSource.isPlaying)
            {
                audioSource.Play();
            }

            // Enable light
            if (effectLight != null)
            {
                effectLight.enabled = true;
            }
        }

        public void Stop()
        {
            isPlaying = false;

            // Stop particle systems
            foreach (var ps in particleSystems)
            {
                if (ps != null) ps.Stop();
            }

            // Stop visual effect
            if (visualEffect != null)
            {
                visualEffect.Stop();
            }

            // Stop audio
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
            }

            // Disable light
            if (effectLight != null)
            {
                effectLight.enabled = false;
            }

            if (durationCoroutine != null)
            {
                StopCoroutine(durationCoroutine);
                durationCoroutine = null;
            }

            // Return to pool after a delay to allow particles to finish
            StartCoroutine(ReturnToPoolDelayed());
        }

        private IEnumerator ReturnToPoolDelayed()
        {
            yield return new WaitForSeconds(2f);

            if (manager != null)
            {
                manager.ReturnEffectToPool(this);
            }
        }

        public void SetIntensity(float intensity)
        {
            originalIntensity = intensity;

            // Adjust particle emission
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier = intensity;
                }
            }

            // Adjust visual effect intensity
            if (visualEffect != null && visualEffect.HasFloat("Intensity"))
            {
                visualEffect.SetFloat("Intensity", intensity);
            }

            // Adjust light intensity
            if (effectLight != null)
            {
                effectLight.intensity = intensity;
            }

            // Adjust audio volume
            if (audioSource != null)
            {
                audioSource.volume = Mathf.Clamp01(intensity);
            }
        }

        public void SetDuration(float duration)
        {
            if (durationCoroutine != null)
            {
                StopCoroutine(durationCoroutine);
            }

            durationCoroutine = StartCoroutine(DurationCoroutine(duration));
        }

        private IEnumerator DurationCoroutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            Stop();
        }

        public void SetQualityLevel(int qualityLevel)
        {
            qualityLevel = Mathf.Clamp(qualityLevel, 0, qualityParticleCounts.Length - 1);

            // Adjust particle count
            int targetParticleCount = qualityParticleCounts[qualityLevel];
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    var main = ps.main;
                    main.maxParticles = targetParticleCount;
                }
            }

            // Adjust intensity
            float qualityIntensity = qualityIntensities[qualityLevel];
            SetIntensity(originalIntensity * qualityIntensity);
        }

        public void ReduceQuality()
        {
            // Temporarily reduce particle count and intensity
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    var main = ps.main;
                    main.maxParticles = Mathf.Max(10, main.maxParticles / 2);

                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier *= 0.5f;
                }
            }
        }

        public void RestoreQuality()
        {
            // Restore original settings
            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    var main = ps.main;
                    main.maxParticles = originalParticleCount;
                }
            }

            SetIntensity(originalIntensity);
        }

        public bool IsPlaying()
        {
            if (!isPlaying) return false;

            // Check if any particle system is still alive
            foreach (var ps in particleSystems)
            {
                if (ps != null && (ps.isPlaying || ps.particleCount > 0))
                {
                    return true;
                }
            }

            // Check visual effect
            if (visualEffect != null && visualEffect.aliveParticleCount > 0)
            {
                return true;
            }

            return false;
        }

        public int GetParticleCount()
        {
            int count = 0;

            foreach (var ps in particleSystems)
            {
                if (ps != null)
                {
                    count += ps.particleCount;
                }
            }

            if (visualEffect != null)
            {
                count += (int)visualEffect.aliveParticleCount;
            }

            return count;
        }
    }
}