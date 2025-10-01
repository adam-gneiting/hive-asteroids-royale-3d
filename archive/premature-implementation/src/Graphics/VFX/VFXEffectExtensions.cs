using UnityEngine;
using UnityEngine.VFX;

namespace HiveAsteroidsRoyale.Graphics.VFX
{
    /// <summary>
    /// Extension to the existing VFX system to integrate Portal Barrier effects
    /// Extends VFXEffectType enum and adds portal barrier specific effects
    /// </summary>
    public static class VFXEffectExtensions
    {
        // Extended effect types for portal barriers
        public enum PortalBarrierVFXType
        {
            // Portal Barrier States
            BarrierCountdown = 1000,
            BarrierWarning = 1001,
            BarrierActive = 1002,
            BarrierTransition = 1003,

            // Portal Ring Effects
            PortalRingIdle = 1010,
            PortalRingActive = 1011,
            PortalRingConnection = 1012,
            PortalEnergyFlow = 1013,

            // Collision Effects
            BarrierImpact = 1020,
            BarrierRipple = 1021,
            BarrierShockwave = 1022,
            BarrierSpark = 1023,

            // Axis-Specific Effects
            XAxisPortal = 1030,
            YAxisPortal = 1031,
            ZAxisPortal = 1032,

            // Warning and Alert Effects
            CountdownAlert = 1040,
            CriticalWarning = 1041,
            ActivationFlash = 1042
        }

        /// <summary>
        /// Converts PortalBarrierVFXType to base VFXEffectType for compatibility
        /// </summary>
        public static VFXEffectType ToVFXEffectType(this PortalBarrierVFXType portalType)
        {
            return (VFXEffectType)(int)portalType;
        }

        /// <summary>
        /// Checks if a VFXEffectType is a portal barrier effect
        /// </summary>
        public static bool IsPortalBarrierEffect(this VFXEffectType effectType)
        {
            int value = (int)effectType;
            return value >= 1000 && value < 2000;
        }

        /// <summary>
        /// Gets the portal axis from an effect type
        /// </summary>
        public static PortalAxis GetPortalAxis(this VFXEffectType effectType)
        {
            return effectType switch
            {
                VFXEffectType.XAxisPortal => PortalAxis.X,
                VFXEffectType.YAxisPortal => PortalAxis.Y,
                VFXEffectType.ZAxisPortal => PortalAxis.Z,
                _ => PortalAxis.X // Default to X axis
            };
        }
    }

    /// <summary>
    /// Extended VFX effect database for portal barrier effects
    /// </summary>
    [CreateAssetMenu(fileName = "ExtendedVFXEffectDatabase", menuName = "Hive Asteroids/VFX/Extended Effect Database")]
    public class ExtendedVFXEffectDatabase : ScriptableObject
    {
        [Header("Portal Barrier Effects")]
        [SerializeField] private VFXEffectData[] portalBarrierEffects;

        [Header("Integration Settings")]
        [SerializeField] private VFXEffectDatabase baseDatabase;
        [SerializeField] private bool enableExtendedEffects = true;

        /// <summary>
        /// Gets effect data for portal barrier effects or falls back to base database
        /// </summary>
        public VFXEffectData GetEffect(VFXEffectType effectType)
        {
            if (enableExtendedEffects && effectType.IsPortalBarrierEffect())
            {
                foreach (var effect in portalBarrierEffects)
                {
                    if (effect.effectType == effectType)
                        return effect;
                }
            }

            // Fall back to base database
            if (baseDatabase != null)
                return baseDatabase.GetEffect(effectType);

            return null;
        }

        /// <summary>
        /// Gets all available portal barrier effects
        /// </summary>
        public VFXEffectData[] GetPortalBarrierEffects()
        {
            return portalBarrierEffects ?? new VFXEffectData[0];
        }

        /// <summary>
        /// Validates that all portal barrier effects are properly configured
        /// </summary>
        public void ValidateEffects()
        {
            if (portalBarrierEffects == null) return;

            foreach (var effect in portalBarrierEffects)
            {
                if (effect.prefab == null)
                {
                    Debug.LogWarning($"Portal barrier effect {effect.effectType} is missing prefab!");
                }

                if (effect.audioClip == null)
                {
                    Debug.LogWarning($"Portal barrier effect {effect.effectType} is missing audio clip!");
                }
            }
        }

        private void OnValidate()
        {
            ValidateEffects();
        }
    }

    /// <summary>
    /// Portal barrier specific effect data
    /// </summary>
    [System.Serializable]
    public class PortalBarrierEffectData : VFXEffectData
    {
        [Header("Portal Barrier Specific")]
        public PortalAxis supportedAxes = PortalAxis.X | PortalAxis.Y | PortalAxis.Z;
        public BarrierState[] supportedStates;
        public bool requiresLighting = true;
        public bool supportsLOD = true;
        public int minimumQualityLevel = 0;

        [Header("Mobile Optimization")]
        public GameObject mobilePrefab;
        public bool enableOnMobile = true;
        public float mobileIntensityMultiplier = 0.7f;
    }

    /// <summary>
    /// Manager for portal barrier specific effects integration with base VFX system
    /// </summary>
    public class PortalBarrierVFXIntegration : MonoBehaviour
    {
        [Header("Integration Configuration")]
        [SerializeField] private VFXManager baseVFXManager;
        [SerializeField] private PortalBarrierVFXSystem portalBarrierSystem;
        [SerializeField] private ExtendedVFXEffectDatabase extendedDatabase;

        [Header("Effect Mapping")]
        [SerializeField] private bool autoMapEffects = true;
        [SerializeField] private EffectMapping[] customMappings;

        private void Start()
        {
            InitializeIntegration();
        }

        private void InitializeIntegration()
        {
            if (baseVFXManager == null)
                baseVFXManager = FindObjectOfType<VFXManager>();

            if (portalBarrierSystem == null)
                portalBarrierSystem = FindObjectOfType<PortalBarrierVFXSystem>();

            if (autoMapEffects)
            {
                SetupAutomaticEffectMapping();
            }

            SetupCustomMappings();
        }

        private void SetupAutomaticEffectMapping()
        {
            // Map portal barrier collision effects to base VFX system
            MapEffect(VFXEffectExtensions.PortalBarrierVFXType.BarrierImpact.ToVFXEffectType(), VFXEffectType.ImpactSpark);
            MapEffect(VFXEffectExtensions.PortalBarrierVFXType.BarrierShockwave.ToVFXEffectType(), VFXEffectType.Explosion);
            MapEffect(VFXEffectExtensions.PortalBarrierVFXType.BarrierSpark.ToVFXEffectType(), VFXEffectType.WeaponFire);
        }

        private void SetupCustomMappings()
        {
            if (customMappings == null) return;

            foreach (var mapping in customMappings)
            {
                MapEffect(mapping.portalEffect, mapping.baseEffect);
            }
        }

        private void MapEffect(VFXEffectType portalEffect, VFXEffectType baseEffect)
        {
            // This would integrate with the base VFX system to ensure
            // portal barrier effects can trigger base system effects when needed
            Debug.Log($"Mapped portal effect {portalEffect} to base effect {baseEffect}");
        }

        /// <summary>
        /// Plays a portal barrier effect through the integrated system
        /// </summary>
        public void PlayPortalBarrierEffect(VFXEffectExtensions.PortalBarrierVFXType effectType,
                                          Vector3 position, Quaternion rotation = default,
                                          float intensity = 1f, int barrierId = -1)
        {
            var vfxType = effectType.ToVFXEffectType();

            if (extendedDatabase != null)
            {
                var effectData = extendedDatabase.GetEffect(vfxType);
                if (effectData != null)
                {
                    // Use portal barrier system for portal-specific effects
                    if (portalBarrierSystem != null && barrierId != -1)
                    {
                        var barrier = portalBarrierSystem.GetBarrier(barrierId);
                        if (barrier != null)
                        {
                            PlayBarrierSpecificEffect(barrier, effectType, position, intensity);
                            return;
                        }
                    }
                }
            }

            // Fall back to base VFX system
            if (baseVFXManager != null)
            {
                baseVFXManager.PlayEffect(vfxType, position, rotation, null, intensity);
            }
        }

        private void PlayBarrierSpecificEffect(PortalBarrierInstance barrier,
                                             VFXEffectExtensions.PortalBarrierVFXType effectType,
                                             Vector3 position, float intensity)
        {
            // Handle portal barrier specific effects
            switch (effectType)
            {
                case VFXEffectExtensions.PortalBarrierVFXType.BarrierImpact:
                    Vector3 impactNormal = (position - barrier.transform.position).normalized;
                    barrier.PlayCollisionEffect(position, impactNormal, intensity, CollisionType.Projectile);
                    break;

                case VFXEffectExtensions.PortalBarrierVFXType.BarrierShockwave:
                    // Trigger shockwave effect
                    TriggerShockwave(barrier, position, intensity);
                    break;

                case VFXEffectExtensions.PortalBarrierVFXType.CountdownAlert:
                    // Trigger countdown warning
                    TriggerCountdownAlert(barrier, intensity);
                    break;
            }
        }

        private void TriggerShockwave(PortalBarrierInstance barrier, Vector3 center, float intensity)
        {
            // Implementation for shockwave effect
            if (baseVFXManager != null)
            {
                baseVFXManager.PlayEffect(VFXEffectType.Explosion, center,
                                        Quaternion.identity, null, intensity * 0.5f);
            }
        }

        private void TriggerCountdownAlert(PortalBarrierInstance barrier, float urgency)
        {
            // Implementation for countdown alert
            var uiController = FindObjectOfType<PortalBarrierUIController>();
            if (uiController != null)
            {
                uiController.ShowCountdownTimer(barrier.BarrierId, 30f * urgency);
            }
        }

        /// <summary>
        /// Gets the appropriate effect intensity based on device performance
        /// </summary>
        public float GetOptimizedIntensity(float baseIntensity)
        {
            if (portalBarrierSystem == null) return baseIntensity;

            int qualityLevel = QualitySettings.GetQualityLevel();
            float qualityMultiplier = qualityLevel switch
            {
                0 => 0.3f,  // Low
                1 => 0.6f,  // Medium
                2 => 1.0f,  // High
                _ => 1.0f
            };

            return baseIntensity * qualityMultiplier;
        }

        [System.Serializable]
        public class EffectMapping
        {
            public VFXEffectType portalEffect;
            public VFXEffectType baseEffect;
            public float intensityMultiplier = 1f;
        }
    }
}

// Add new effect types to the existing VFXEffectType enum
namespace HiveAsteroidsRoyale.Graphics
{
    public static class VFXEffectTypeExtensions
    {
        // Portal Barrier Effects
        public const VFXEffectType BarrierCountdown = (VFXEffectType)1000;
        public const VFXEffectType BarrierWarning = (VFXEffectType)1001;
        public const VFXEffectType BarrierActive = (VFXEffectType)1002;
        public const VFXEffectType BarrierTransition = (VFXEffectType)1003;
        public const VFXEffectType PortalRingIdle = (VFXEffectType)1010;
        public const VFXEffectType PortalRingActive = (VFXEffectType)1011;
        public const VFXEffectType BarrierImpact = (VFXEffectType)1020;
        public const VFXEffectType XAxisPortal = (VFXEffectType)1030;
        public const VFXEffectType YAxisPortal = (VFXEffectType)1031;
        public const VFXEffectType ZAxisPortal = (VFXEffectType)1032;
    }
}