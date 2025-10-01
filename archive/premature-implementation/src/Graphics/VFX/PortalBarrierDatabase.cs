using UnityEngine;
using System.Collections.Generic;

namespace HiveAsteroidsRoyale.Graphics.VFX
{
    /// <summary>
    /// Database containing all portal barrier visual configurations and assets
    /// Manages prefabs, materials, sounds, and state configurations
    /// </summary>
    [CreateAssetMenu(fileName = "PortalBarrierDatabase", menuName = "Hive Asteroids/VFX/Portal Barrier Database")]
    public class PortalBarrierDatabase : ScriptableObject
    {
        [Header("Portal Barrier Prefabs")]
        [SerializeField] public GameObject xAxisBarrierPrefab;
        [SerializeField] public GameObject yAxisBarrierPrefab;
        [SerializeField] public GameObject zAxisBarrierPrefab;
        [SerializeField] public GameObject genericBarrierPrefab;

        [Header("State Configurations")]
        public BarrierStateConfig countdownState = new BarrierStateConfig
        {
            opacity = 0.6f,
            pulseSpeed = 1f,
            baseColor = Color.green,
            energyFieldIntensity = 0.5f,
            particleDensity = 0.7f,
            enableShockwaves = false
        };

        public BarrierStateConfig warningState = new BarrierStateConfig
        {
            opacity = 0.8f,
            pulseSpeed = 2f,
            baseColor = Color.yellow,
            energyFieldIntensity = 0.8f,
            particleDensity = 1f,
            enableShockwaves = false
        };

        public BarrierStateConfig activeState = new BarrierStateConfig
        {
            opacity = 1f,
            pulseSpeed = 0.5f,
            baseColor = Color.red,
            energyFieldIntensity = 1f,
            particleDensity = 1.2f,
            enableShockwaves = true
        };

        public BarrierStateConfig transitionState = new BarrierStateConfig
        {
            opacity = 0.9f,
            pulseSpeed = 3f,
            baseColor = Color.white,
            energyFieldIntensity = 1.5f,
            particleDensity = 2f,
            enableShockwaves = true
        };

        [Header("Audio Assets")]
        [SerializeField] public AudioClip activationSound;
        [SerializeField] public AudioClip warningSound;
        [SerializeField] public AudioClip countdownSound;
        [SerializeField] public AudioClip deactivationSound;

        [Header("Collision Audio")]
        [SerializeField] public AudioClip[] playerCollisionSounds;
        [SerializeField] public AudioClip[] enemyCollisionSounds;
        [SerializeField] public AudioClip[] asteroidCollisionSounds;
        [SerializeField] public AudioClip[] projectileCollisionSounds;

        [Header("Material Templates")]
        [SerializeField] public Material barrierMaterialTemplate;
        [SerializeField] public Material ringMaterialTemplate;
        [SerializeField] public Material energyFieldMaterialTemplate;

        [Header("Shader Variants")]
        [SerializeField] public Shader highQualityBarrierShader;
        [SerializeField] public Shader mediumQualityBarrierShader;
        [SerializeField] public Shader lowQualityBarrierShader;
        [SerializeField] public Shader mobileOptimizedShader;

        [Header("Particle Effect Templates")]
        [SerializeField] public GameObject energyParticlesPrefab;
        [SerializeField] public GameObject impactParticlesPrefab;
        [SerializeField] public GameObject shockwaveParticlesPrefab;
        [SerializeField] public GameObject ringEnergyFlowPrefab;

        [Header("Visual Effect Graph Assets")]
        [SerializeField] public UnityEngine.VFX.VisualEffectAsset energyFieldVFX;
        [SerializeField] public UnityEngine.VFX.VisualEffectAsset impactVFX;
        [SerializeField] public UnityEngine.VFX.VisualEffectAsset transitionVFX;
        [SerializeField] public UnityEngine.VFX.VisualEffectAsset portalRingVFX;

        [Header("LOD Configurations")]
        [SerializeField] public LODConfiguration[] lodConfigurations = new LODConfiguration[]
        {
            new LODConfiguration
            {
                maxDistance = 50f,
                particleMultiplier = 1f,
                shaderComplexity = 1f,
                enableEnergyField = true,
                enableParticles = true,
                enableLighting = true,
                textureResolutionScale = 1
            },
            new LODConfiguration
            {
                maxDistance = 150f,
                particleMultiplier = 0.7f,
                shaderComplexity = 0.8f,
                enableEnergyField = true,
                enableParticles = true,
                enableLighting = true,
                textureResolutionScale = 2
            },
            new LODConfiguration
            {
                maxDistance = 300f,
                particleMultiplier = 0.4f,
                shaderComplexity = 0.5f,
                enableEnergyField = false,
                enableParticles = true,
                enableLighting = false,
                textureResolutionScale = 4
            },
            new LODConfiguration
            {
                maxDistance = float.MaxValue,
                particleMultiplier = 0.1f,
                shaderComplexity = 0.2f,
                enableEnergyField = false,
                enableParticles = false,
                enableLighting = false,
                textureResolutionScale = 4
            }
        };

        [Header("Mobile Quality Profiles")]
        [SerializeField] public MobileQualityProfile[] mobileProfiles = new MobileQualityProfile[]
        {
            new MobileQualityProfile
            {
                profileName = "High-End Mobile",
                maxParticlesPerBarrier = 1000,
                useHighQualityShaders = true,
                enableVFXGraph = true,
                enableRealTimeLighting = true,
                textureResolution = TextureResolution.Full,
                particleQualityMultiplier = 1f
            },
            new MobileQualityProfile
            {
                profileName = "Mid-Range Mobile",
                maxParticlesPerBarrier = 500,
                useHighQualityShaders = false,
                enableVFXGraph = true,
                enableRealTimeLighting = false,
                textureResolution = TextureResolution.Half,
                particleQualityMultiplier = 0.7f
            },
            new MobileQualityProfile
            {
                profileName = "Low-End Mobile",
                maxParticlesPerBarrier = 200,
                useHighQualityShaders = false,
                enableVFXGraph = false,
                enableRealTimeLighting = false,
                textureResolution = TextureResolution.Quarter,
                particleQualityMultiplier = 0.3f
            }
        };

        [Header("Performance Thresholds")]
        [SerializeField] public PerformanceThresholds performanceSettings = new PerformanceThresholds
        {
            targetFrameRate = 60f,
            minimumFrameRate = 30f,
            maxActiveBarriers = 12,
            performanceCheckInterval = 1f,
            adaptiveQualityEnabled = true,
            batteryOptimizationThreshold = 0.2f
        };

        [Header("Axis Color Schemes")]
        [SerializeField] public AxisColorScheme[] axisColorSchemes = new AxisColorScheme[]
        {
            new AxisColorScheme
            {
                axis = PortalAxis.X,
                primaryColor = Color.red,
                secondaryColor = new Color(1f, 0.5f, 0.5f),
                emissionColor = new Color(2f, 0.2f, 0.2f),
                particleGradient = CreateGradient(Color.red, new Color(1f, 0.8f, 0.8f))
            },
            new AxisColorScheme
            {
                axis = PortalAxis.Y,
                primaryColor = Color.green,
                secondaryColor = new Color(0.5f, 1f, 0.5f),
                emissionColor = new Color(0.2f, 2f, 0.2f),
                particleGradient = CreateGradient(Color.green, new Color(0.8f, 1f, 0.8f))
            },
            new AxisColorScheme
            {
                axis = PortalAxis.Z,
                primaryColor = Color.blue,
                secondaryColor = new Color(0.5f, 0.5f, 1f),
                emissionColor = new Color(0.2f, 0.2f, 2f),
                particleGradient = CreateGradient(Color.blue, new Color(0.8f, 0.8f, 1f))
            }
        };

        /// <summary>
        /// Gets the appropriate barrier prefab for the specified axis
        /// </summary>
        public GameObject GetBarrierPrefab(PortalAxis axis)
        {
            return axis switch
            {
                PortalAxis.X => xAxisBarrierPrefab ?? genericBarrierPrefab,
                PortalAxis.Y => yAxisBarrierPrefab ?? genericBarrierPrefab,
                PortalAxis.Z => zAxisBarrierPrefab ?? genericBarrierPrefab,
                _ => genericBarrierPrefab
            };
        }

        /// <summary>
        /// Gets the color scheme for the specified axis
        /// </summary>
        public AxisColorScheme GetAxisColorScheme(PortalAxis axis)
        {
            foreach (var scheme in axisColorSchemes)
            {
                if (scheme.axis == axis)
                    return scheme;
            }

            // Return default red scheme if not found
            return axisColorSchemes[0];
        }

        /// <summary>
        /// Gets the appropriate shader based on quality level
        /// </summary>
        public Shader GetShaderForQuality(int qualityLevel)
        {
            return qualityLevel switch
            {
                0 => lowQualityBarrierShader ?? mobileOptimizedShader,
                1 => mediumQualityBarrierShader ?? highQualityBarrierShader,
                2 => highQualityBarrierShader,
                _ => mobileOptimizedShader
            };
        }

        /// <summary>
        /// Gets mobile quality profile based on device capabilities
        /// </summary>
        public MobileQualityProfile GetMobileProfile(int deviceTier)
        {
            deviceTier = Mathf.Clamp(deviceTier, 0, mobileProfiles.Length - 1);
            return mobileProfiles[deviceTier];
        }

        /// <summary>
        /// Gets LOD configuration for the specified level
        /// </summary>
        public LODConfiguration GetLODConfiguration(int lodLevel)
        {
            lodLevel = Mathf.Clamp(lodLevel, 0, lodConfigurations.Length - 1);
            return lodConfigurations[lodLevel];
        }

        /// <summary>
        /// Gets collision audio for the specified collision type
        /// </summary>
        public AudioClip GetCollisionAudio(CollisionType collisionType)
        {
            AudioClip[] clips = collisionType switch
            {
                CollisionType.PlayerShip => playerCollisionSounds,
                CollisionType.EnemyShip => enemyCollisionSounds,
                CollisionType.Asteroid => asteroidCollisionSounds,
                CollisionType.Projectile => projectileCollisionSounds,
                _ => playerCollisionSounds
            };

            if (clips == null || clips.Length == 0)
                return null;

            return clips[Random.Range(0, clips.Length)];
        }

        /// <summary>
        /// Validates all database assets and reports any missing components
        /// </summary>
        public void ValidateDatabase()
        {
            List<string> issues = new List<string>();

            // Check prefabs
            if (genericBarrierPrefab == null)
                issues.Add("Generic barrier prefab is missing");

            // Check materials
            if (barrierMaterialTemplate == null)
                issues.Add("Barrier material template is missing");

            // Check shaders
            if (highQualityBarrierShader == null)
                issues.Add("High quality barrier shader is missing");

            // Check audio
            if (activationSound == null)
                issues.Add("Activation sound is missing");

            if (issues.Count > 0)
            {
                Debug.LogWarning($"Portal Barrier Database validation found {issues.Count} issues:\n" +
                               string.Join("\n", issues));
            }
            else
            {
                Debug.Log("Portal Barrier Database validation passed successfully!");
            }
        }

        private static Gradient CreateGradient(Color startColor, Color endColor)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            return gradient;
        }

        private void OnValidate()
        {
            // Ensure state configurations have valid curves
            if (countdownState.intensityCurve == null || countdownState.intensityCurve.keys.Length == 0)
                countdownState.intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);

            if (warningState.intensityCurve == null || warningState.intensityCurve.keys.Length == 0)
                warningState.intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);

            if (activeState.intensityCurve == null || activeState.intensityCurve.keys.Length == 0)
                activeState.intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);

            if (transitionState.intensityCurve == null || transitionState.intensityCurve.keys.Length == 0)
                transitionState.intensityCurve = AnimationCurve.Linear(0, 0, 1, 1);
        }
    }

    /// <summary>
    /// Color scheme configuration for different portal axes
    /// </summary>
    [System.Serializable]
    public class AxisColorScheme
    {
        public PortalAxis axis;
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public Color emissionColor = Color.white;
        public Gradient particleGradient;
    }

    /// <summary>
    /// Mobile device quality profile
    /// </summary>
    [System.Serializable]
    public class MobileQualityProfile
    {
        public string profileName;
        public int maxParticlesPerBarrier = 500;
        public bool useHighQualityShaders = true;
        public bool enableVFXGraph = true;
        public bool enableRealTimeLighting = true;
        public TextureResolution textureResolution = TextureResolution.Full;
        public float particleQualityMultiplier = 1f;
    }

    /// <summary>
    /// Performance monitoring thresholds
    /// </summary>
    [System.Serializable]
    public class PerformanceThresholds
    {
        public float targetFrameRate = 60f;
        public float minimumFrameRate = 30f;
        public int maxActiveBarriers = 12;
        public float performanceCheckInterval = 1f;
        public bool adaptiveQualityEnabled = true;
        public float batteryOptimizationThreshold = 0.2f;
    }

    /// <summary>
    /// Texture resolution options for mobile optimization
    /// </summary>
    public enum TextureResolution
    {
        Quarter = 4,
        Half = 2,
        Full = 1
    }
}