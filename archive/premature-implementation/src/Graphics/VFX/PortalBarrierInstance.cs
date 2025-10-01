using UnityEngine;
using UnityEngine.VFX;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace HiveAsteroidsRoyale.Graphics.VFX
{
    /// <summary>
    /// Individual portal barrier instance with complete visual effects management
    /// Handles all visual states, transitions, and collision feedback
    /// </summary>
    public class PortalBarrierInstance : MonoBehaviour
    {
        [Header("Visual Components")]
        [SerializeField] private MeshRenderer barrierRenderer;
        [SerializeField] private ParticleSystem[] energyParticles;
        [SerializeField] private VisualEffect energyFieldVFX;
        [SerializeField] private Light[] barrierLights;
        [SerializeField] private AudioSource audioSource;

        [Header("Portal Ring Components")]
        [SerializeField] private Transform portalRing;
        [SerializeField] private MeshRenderer ringRenderer;
        [SerializeField] private ParticleSystem ringParticles;
        [SerializeField] private VisualEffect ringEnergyFlow;

        [Header("Collision Feedback")]
        [SerializeField] private ParticleSystem impactParticles;
        [SerializeField] private VisualEffect impactVFX;
        [SerializeField] private AudioClip[] impactSounds;

        [Header("Mobile Optimization")]
        [SerializeField] private LODGroup lodGroup;
        [SerializeField] private Renderer[] lodRenderers;

        // Instance data
        public int BarrierId { get; private set; }
        public BarrierState CurrentState { get; private set; }
        public PortalAxis Axis { get; private set; }
        public Vector3 Dimensions { get; private set; }

        // System references
        private PortalBarrierVFXSystem vfxSystem;
        private PortalBarrierDatabase database;
        private MaterialPropertyBlock propertyBlock;

        // State management
        private BarrierStateConfig currentStateConfig;
        private Coroutine stateTransitionCoroutine;
        private Coroutine countdownCoroutine;
        private float currentIntensity = 1f;
        private float countdownTimeRemaining = 0f;

        // Visual properties
        private Color axisColor;
        private Material barrierMaterial;
        private Material ringMaterial;
        private Vector4 originalShaderParams;

        // Performance tracking
        private int currentLODLevel = 0;
        private bool isVisible = true;
        private float lastUpdateTime;

        // Animation properties
        private float pulseTimer = 0f;
        private float energyFlowOffset = 0f;
        private Vector3 originalScale;

        public void Initialize(PortalBarrierVFXSystem system, PortalBarrierDatabase db)
        {
            vfxSystem = system;
            database = db;
            propertyBlock = new MaterialPropertyBlock();

            SetupComponents();
            CacheOriginalProperties();
        }

        private void SetupComponents()
        {
            // Auto-find components if not assigned
            if (barrierRenderer == null)
                barrierRenderer = GetComponent<MeshRenderer>();

            if (energyParticles == null || energyParticles.Length == 0)
                energyParticles = GetComponentsInChildren<ParticleSystem>();

            if (energyFieldVFX == null)
                energyFieldVFX = GetComponentInChildren<VisualEffect>();

            if (barrierLights == null || barrierLights.Length == 0)
                barrierLights = GetComponentsInChildren<Light>();

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            if (lodGroup == null)
                lodGroup = GetComponent<LODGroup>();

            // Create barrier material instance
            if (barrierRenderer != null && barrierRenderer.material != null)
            {
                barrierMaterial = new Material(barrierRenderer.material);
                barrierRenderer.material = barrierMaterial;
            }

            // Create ring material instance
            if (ringRenderer != null && ringRenderer.material != null)
            {
                ringMaterial = new Material(ringRenderer.material);
                ringRenderer.material = ringMaterial;
            }
        }

        private void CacheOriginalProperties()
        {
            originalScale = transform.localScale;

            if (barrierMaterial != null)
            {
                originalShaderParams = new Vector4(
                    barrierMaterial.GetFloat("_Opacity"),
                    barrierMaterial.GetFloat("_EnergyIntensity"),
                    barrierMaterial.GetFloat("_PulseSpeed"),
                    barrierMaterial.GetFloat("_DistortionStrength")
                );
            }
        }

        public void Setup(int id, Vector3 position, Quaternion rotation, PortalAxis axis, Vector3 dimensions)
        {
            BarrierId = id;
            Axis = axis;
            Dimensions = dimensions;

            transform.position = position;
            transform.rotation = rotation;
            transform.localScale = new Vector3(dimensions.x, dimensions.y, dimensions.z);

            // Set axis-specific properties
            ConfigureAxisVisuals();

            // Initialize state
            CurrentState = BarrierState.Disabled;
            gameObject.SetActive(true);
        }

        private void ConfigureAxisVisuals()
        {
            // Set axis-specific color and ring rotation
            switch (Axis)
            {
                case PortalAxis.X:
                    axisColor = Color.red;
                    if (portalRing != null)
                        portalRing.rotation = Quaternion.Euler(0, 0, 90);
                    break;
                case PortalAxis.Y:
                    axisColor = Color.green;
                    if (portalRing != null)
                        portalRing.rotation = Quaternion.identity;
                    break;
                case PortalAxis.Z:
                    axisColor = Color.blue;
                    if (portalRing != null)
                        portalRing.rotation = Quaternion.Euler(90, 0, 0);
                    break;
            }

            // Apply axis color to materials
            ApplyAxisColorToMaterials();
        }

        private void ApplyAxisColorToMaterials()
        {
            if (barrierMaterial != null)
            {
                barrierMaterial.SetColor("_AxisColor", axisColor);
            }

            if (ringMaterial != null)
            {
                ringMaterial.SetColor("_AxisColor", axisColor);
            }

            // Update particle systems
            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var main = ps.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(axisColor);
                }
            }

            // Update lights
            foreach (var light in barrierLights)
            {
                if (light != null)
                {
                    light.color = axisColor;
                }
            }
        }

        public void SetState(BarrierState newState, float intensity = 1f, float countdownTime = 0f)
        {
            if (CurrentState == newState && Mathf.Approximately(currentIntensity, intensity))
                return;

            var previousState = CurrentState;
            CurrentState = newState;
            currentIntensity = intensity;

            // Stop any ongoing transitions
            if (stateTransitionCoroutine != null)
            {
                StopCoroutine(stateTransitionCoroutine);
            }

            // Get state configuration
            currentStateConfig = GetStateConfig(newState);

            // Start state transition
            stateTransitionCoroutine = StartCoroutine(TransitionToState(previousState, newState, countdownTime));

            // Handle countdown timer
            if (newState == BarrierState.Countdown && countdownTime > 0)
            {
                countdownTimeRemaining = countdownTime;
                if (countdownCoroutine != null)
                    StopCoroutine(countdownCoroutine);
                countdownCoroutine = StartCoroutine(CountdownCoroutine());
            }
        }

        private BarrierStateConfig GetStateConfig(BarrierState state)
        {
            if (database == null) return new BarrierStateConfig();

            return state switch
            {
                BarrierState.Countdown => database.countdownState,
                BarrierState.Warning => database.warningState,
                BarrierState.Active => database.activeState,
                BarrierState.Transition => database.transitionState,
                _ => new BarrierStateConfig()
            };
        }

        private IEnumerator TransitionToState(BarrierState fromState, BarrierState toState, float duration = 1f)
        {
            float transitionDuration = 0.5f; // Default transition time

            // Adjust transition duration based on state change
            if (fromState == BarrierState.Disabled || toState == BarrierState.Disabled)
                transitionDuration = 0.3f;
            else if (fromState == BarrierState.Warning && toState == BarrierState.Active)
                transitionDuration = 0.1f; // Fast activation

            float elapsed = 0f;
            var startConfig = GetStateConfig(fromState);
            var endConfig = currentStateConfig;

            while (elapsed < transitionDuration)
            {
                float t = elapsed / transitionDuration;
                t = Mathf.SmoothStep(0f, 1f, t); // Smooth transition curve

                // Interpolate visual properties
                InterpolateVisualProperties(startConfig, endConfig, t);

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Ensure final state is applied
            ApplyStateConfiguration(endConfig);

            // Handle special state behaviors
            HandleStateSpecificBehavior(toState);
        }

        private void InterpolateVisualProperties(BarrierStateConfig from, BarrierStateConfig to, float t)
        {
            // Interpolate material properties
            if (barrierMaterial != null)
            {
                float opacity = Mathf.Lerp(from.opacity, to.opacity, t) * currentIntensity;
                float energyIntensity = Mathf.Lerp(from.energyFieldIntensity, to.energyFieldIntensity, t);
                float pulseSpeed = Mathf.Lerp(from.pulseSpeed, to.pulseSpeed, t);

                barrierMaterial.SetFloat("_Opacity", opacity);
                barrierMaterial.SetFloat("_EnergyIntensity", energyIntensity);
                barrierMaterial.SetFloat("_PulseSpeed", pulseSpeed);

                Color blendedColor = Color.Lerp(from.baseColor, to.baseColor, t);
                barrierMaterial.SetColor("_BaseColor", blendedColor * axisColor);
            }

            // Interpolate particle systems
            InterpolateParticleSystems(from, to, t);

            // Interpolate lights
            InterpolateLights(from, to, t);
        }

        private void InterpolateParticleSystems(BarrierStateConfig from, BarrierStateConfig to, float t)
        {
            float particleDensity = Mathf.Lerp(from.particleDensity, to.particleDensity, t);

            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier = particleDensity * currentIntensity;

                    var main = ps.main;
                    Color particleColor = Color.Lerp(from.baseColor, to.baseColor, t) * axisColor;
                    main.startColor = new ParticleSystem.MinMaxGradient(particleColor);
                }
            }

            // Update Visual Effect Graph
            if (energyFieldVFX != null)
            {
                energyFieldVFX.SetFloat("ParticleDensity", particleDensity);
                energyFieldVFX.SetFloat("EnergyIntensity", Mathf.Lerp(from.energyFieldIntensity, to.energyFieldIntensity, t));
                energyFieldVFX.SetVector3("AxisColor", axisColor);
            }
        }

        private void InterpolateLights(BarrierStateConfig from, BarrierStateConfig to, float t)
        {
            float lightIntensity = Mathf.Lerp(from.energyFieldIntensity, to.energyFieldIntensity, t) * currentIntensity;

            foreach (var light in barrierLights)
            {
                if (light != null)
                {
                    light.intensity = lightIntensity;
                    light.color = Color.Lerp(from.baseColor, to.baseColor, t) * axisColor;
                }
            }
        }

        private void ApplyStateConfiguration(BarrierStateConfig config)
        {
            // Final state application
            if (barrierMaterial != null)
            {
                barrierMaterial.SetFloat("_Opacity", config.opacity * currentIntensity);
                barrierMaterial.SetFloat("_EnergyIntensity", config.energyFieldIntensity);
                barrierMaterial.SetFloat("_PulseSpeed", config.pulseSpeed);
                barrierMaterial.SetColor("_BaseColor", config.baseColor * axisColor);
            }

            // Enable/disable components based on state
            bool isActive = CurrentState != BarrierState.Disabled;

            if (barrierRenderer != null)
                barrierRenderer.enabled = isActive;

            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    if (isActive && config.particleDensity > 0)
                        ps.Play();
                    else
                        ps.Stop();
                }
            }

            if (energyFieldVFX != null)
            {
                if (isActive)
                    energyFieldVFX.Play();
                else
                    energyFieldVFX.Stop();
            }
        }

        private void HandleStateSpecificBehavior(BarrierState state)
        {
            switch (state)
            {
                case BarrierState.Active:
                    // Play activation sound
                    PlaySound(database?.activationSound);
                    // Start energy field animation
                    StartEnergyFieldAnimation();
                    break;

                case BarrierState.Warning:
                    // Play warning sound
                    PlaySound(database?.warningSound);
                    break;

                case BarrierState.Transition:
                    // Play transition particles
                    if (impactVFX != null)
                        impactVFX.Play();
                    break;
            }
        }

        private IEnumerator CountdownCoroutine()
        {
            while (countdownTimeRemaining > 0)
            {
                countdownTimeRemaining -= Time.deltaTime;

                // Update countdown visuals
                float normalizedTime = 1f - (countdownTimeRemaining / (countdownTimeRemaining + Time.deltaTime));
                UpdateCountdownVisuals(normalizedTime);

                yield return null;
            }

            // Auto-transition to warning state when countdown ends
            vfxSystem?.UpdateBarrierState(BarrierId, BarrierState.Warning, 1f);
        }

        private void UpdateCountdownVisuals(float progress)
        {
            if (currentStateConfig == null) return;

            // Increase pulse speed as countdown progresses
            float pulseSpeed = Mathf.Lerp(currentStateConfig.pulseSpeed, currentStateConfig.pulseSpeed * 3f, progress);

            if (barrierMaterial != null)
            {
                barrierMaterial.SetFloat("_PulseSpeed", pulseSpeed);
                barrierMaterial.SetFloat("_CountdownProgress", progress);
            }

            // Color shift from green to red
            Color countdownColor = Color.Lerp(Color.green, Color.red, progress);
            foreach (var light in barrierLights)
            {
                if (light != null)
                {
                    light.color = countdownColor * axisColor;
                }
            }
        }

        private void StartEnergyFieldAnimation()
        {
            // Start continuous energy field effects
            StartCoroutine(EnergyFieldAnimationCoroutine());
        }

        private IEnumerator EnergyFieldAnimationCoroutine()
        {
            while (CurrentState == BarrierState.Active)
            {
                energyFlowOffset += Time.deltaTime * 2f;

                if (barrierMaterial != null)
                {
                    barrierMaterial.SetFloat("_EnergyFlowOffset", energyFlowOffset);
                }

                if (ringMaterial != null)
                {
                    ringMaterial.SetFloat("_EnergyFlowOffset", energyFlowOffset);
                }

                yield return null;
            }
        }

        public void PlayCollisionEffect(Vector3 impactPoint, Vector3 impactNormal, float impactForce, CollisionType collisionType)
        {
            // Position impact effects
            if (impactParticles != null)
            {
                impactParticles.transform.position = impactPoint;
                impactParticles.transform.LookAt(impactPoint + impactNormal);

                var main = impactParticles.main;
                main.startLifetime = Mathf.Clamp(impactForce * 0.1f, 0.1f, 2f);
                main.startSpeed = impactForce;

                impactParticles.Play();
            }

            if (impactVFX != null)
            {
                impactVFX.transform.position = impactPoint;
                impactVFX.SetFloat("ImpactForce", impactForce);
                impactVFX.SetVector3("ImpactNormal", impactNormal);
                impactVFX.Play();
            }

            // Play collision sound
            PlaySound(GetCollisionSound(collisionType));

            // Trigger material ripple effect
            StartCoroutine(RippleEffect(impactPoint, impactForce));
        }

        private AudioClip GetCollisionSound(CollisionType collisionType)
        {
            if (impactSounds == null || impactSounds.Length == 0) return null;

            return collisionType switch
            {
                CollisionType.PlayerShip => impactSounds[0],
                CollisionType.EnemyShip => impactSounds[1 % impactSounds.Length],
                CollisionType.Asteroid => impactSounds[2 % impactSounds.Length],
                _ => impactSounds[Random.Range(0, impactSounds.Length)]
            };
        }

        private IEnumerator RippleEffect(Vector3 impactPoint, float intensity)
        {
            if (barrierMaterial == null) yield break;

            // Convert world position to material UV coordinates
            Vector3 localImpact = transform.InverseTransformPoint(impactPoint);
            Vector2 rippleCenter = new Vector2(localImpact.x + 0.5f, localImpact.z + 0.5f);

            float rippleTime = 0f;
            float rippleDuration = 1f;

            while (rippleTime < rippleDuration)
            {
                float normalizedTime = rippleTime / rippleDuration;
                float rippleRadius = normalizedTime * 2f;
                float rippleStrength = (1f - normalizedTime) * intensity;

                barrierMaterial.SetVector("_RippleCenter", rippleCenter);
                barrierMaterial.SetFloat("_RippleRadius", rippleRadius);
                barrierMaterial.SetFloat("_RippleStrength", rippleStrength);

                rippleTime += Time.deltaTime;
                yield return null;
            }

            // Clear ripple effect
            barrierMaterial.SetFloat("_RippleStrength", 0f);
        }

        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        public void UpdateBarrier(float deltaTime)
        {
            lastUpdateTime = Time.time;

            // Update pulsing animation
            UpdatePulseAnimation(deltaTime);

            // Update energy flow effects
            UpdateEnergyFlow(deltaTime);

            // Update portal ring rotation
            UpdatePortalRing(deltaTime);
        }

        private void UpdatePulseAnimation(float deltaTime)
        {
            if (currentStateConfig == null || barrierMaterial == null) return;

            pulseTimer += deltaTime * currentStateConfig.pulseSpeed;
            float pulseValue = currentStateConfig.intensityCurve.Evaluate((Mathf.Sin(pulseTimer) + 1f) * 0.5f);

            barrierMaterial.SetFloat("_PulseValue", pulseValue);

            // Apply pulsing to lights
            foreach (var light in barrierLights)
            {
                if (light != null)
                {
                    light.intensity = currentStateConfig.energyFieldIntensity * (0.7f + pulseValue * 0.3f);
                }
            }
        }

        private void UpdateEnergyFlow(float deltaTime)
        {
            energyFlowOffset += deltaTime;

            if (energyFieldVFX != null)
            {
                energyFieldVFX.SetFloat("Time", energyFlowOffset);
            }

            if (ringEnergyFlow != null)
            {
                ringEnergyFlow.SetFloat("Time", energyFlowOffset);
            }
        }

        private void UpdatePortalRing(float deltaTime)
        {
            if (portalRing == null) return;

            // Rotate ring based on axis
            Vector3 rotationAxis = Axis switch
            {
                PortalAxis.X => Vector3.right,
                PortalAxis.Y => Vector3.up,
                PortalAxis.Z => Vector3.forward,
                _ => Vector3.up
            };

            portalRing.Rotate(rotationAxis, 30f * deltaTime);
        }

        public void SetLODLevel(int lodLevel)
        {
            if (currentLODLevel == lodLevel) return;

            currentLODLevel = lodLevel;

            if (lodGroup != null)
            {
                lodGroup.ForceLOD(lodLevel);
            }

            // Adjust quality based on LOD
            AdjustQualityForLOD(lodLevel);
        }

        private void AdjustQualityForLOD(int lodLevel)
        {
            float qualityMultiplier = 1f - (lodLevel * 0.25f); // Reduce quality by 25% per LOD level

            // Adjust particle systems
            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier *= qualityMultiplier;
                }
            }

            // Adjust VFX quality
            if (energyFieldVFX != null)
            {
                energyFieldVFX.SetFloat("QualityMultiplier", qualityMultiplier);
            }
        }

        public void SetVisible(bool visible)
        {
            if (isVisible == visible) return;

            isVisible = visible;
            gameObject.SetActive(visible);
        }

        public void SetQualityLevel(int qualityLevel)
        {
            // Adjust effects based on graphics quality
            float qualityScale = qualityLevel switch
            {
                0 => 0.5f,  // Low
                1 => 0.75f, // Medium
                2 => 1f,    // High
                _ => 1f
            };

            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var main = ps.main;
                    main.maxParticles = Mathf.RoundToInt(main.maxParticles * qualityScale);
                }
            }
        }

        public void ReduceQuality()
        {
            // Temporary quality reduction for performance
            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier *= 0.5f;
                }
            }

            foreach (var light in barrierLights)
            {
                if (light != null)
                {
                    light.intensity *= 0.7f;
                }
            }
        }

        public void IncreaseQuality()
        {
            // Restore quality when performance allows
            foreach (var ps in energyParticles)
            {
                if (ps != null)
                {
                    var emission = ps.emission;
                    emission.rateOverTimeMultiplier = Mathf.Min(emission.rateOverTimeMultiplier * 1.5f, 1f);
                }
            }
        }

        public void Cleanup()
        {
            // Stop all coroutines
            StopAllCoroutines();

            // Stop all effects
            foreach (var ps in energyParticles)
            {
                if (ps != null) ps.Stop();
            }

            if (energyFieldVFX != null)
                energyFieldVFX.Stop();

            if (impactVFX != null)
                impactVFX.Stop();

            // Reset state
            CurrentState = BarrierState.Disabled;
            currentIntensity = 0f;
        }

        private void OnDestroy()
        {
            // Clean up material instances
            if (barrierMaterial != null)
                DestroyImmediate(barrierMaterial);

            if (ringMaterial != null)
                DestroyImmediate(ringMaterial);
        }
    }
}