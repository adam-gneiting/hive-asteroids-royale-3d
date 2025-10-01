/**
 * Seamless Camera Transition System
 * Hive Asteroids Royale 3D - Invisible Portal Camera Management
 *
 * Handles smooth, invisible camera transitions through portal boundaries
 * with sophisticated blending and motion smoothing.
 *
 * @version 1.0.0
 * @author SPARC Implementation Team
 */

using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Collections;

namespace HiveAsteroidsRoyale3D.Graphics
{
    /// <summary>
    /// Camera transition state data
    /// </summary>
    [System.Serializable]
    public class CameraTransitionState
    {
        public string playerId;
        public bool isTransitioning;
        public Vector3 sourcePosition;
        public Vector3 targetPosition;
        public Quaternion sourceRotation;
        public Quaternion targetRotation;
        public float blendFactor;
        public float transitionDuration;
        public float startTime;
        public AnimationCurve easingCurve;
        public RenderTexture sourceView;
        public RenderTexture targetView;
        public Texture2D blendMask;
        public BlendMode blendMode;
    }

    /// <summary>
    /// Blend modes for camera transitions
    /// </summary>
    public enum BlendMode
    {
        SeamlessCrossfade,
        MotionBlur,
        DistanceBasedFade,
        DirectionalWipe,
        GradientFade
    }

    /// <summary>
    /// Easing functions for smooth transitions
    /// </summary>
    public static class EasingFunctions
    {
        public static float CubicBezierSmooth(float t)
        {
            return t * t * (3.0f - 2.0f * t);
        }

        public static float QuadraticEaseInOut(float t)
        {
            return t < 0.5f ? 2.0f * t * t : -1.0f + (4.0f - 2.0f * t) * t;
        }

        public static float ExponentialEaseOut(float t)
        {
            return t == 1.0f ? 1.0f : 1.0f - Mathf.Pow(2.0f, -10.0f * t);
        }

        public static float ElasticEaseOut(float t)
        {
            if (t == 0.0f || t == 1.0f) return t;
            return Mathf.Pow(2.0f, -10.0f * t) * Mathf.Sin((t - 0.1f) * (2.0f * Mathf.PI) / 0.4f) + 1.0f;
        }
    }

    /// <summary>
    /// Seamless camera transition system
    /// </summary>
    public class SeamlessCameraTransition : MonoBehaviour
    {
        [Header("Transition Configuration")]
        [SerializeField] private float defaultTransitionDuration = 0.15f;
        [SerializeField] private BlendMode defaultBlendMode = BlendMode.SeamlessCrossfade;
        [SerializeField] private AnimationCurve defaultEasingCurve;
        [SerializeField] private bool enableMotionPrediction = true;

        [Header("Rendering Settings")]
        [SerializeField] private RenderTextureFormat transitionTextureFormat = RenderTextureFormat.ARGB32;
        [SerializeField] private int transitionTextureDownscale = 1;
        [SerializeField] private bool useTemporalUpsampling = false;

        [Header("Performance Settings")]
        [SerializeField] private int maxConcurrentTransitions = 4;
        [SerializeField] private bool enableAdaptiveQuality = true;
        [SerializeField] private float performanceThreshold = 0.0166f; // 60 FPS

        [Header("Debug Settings")]
        [SerializeField] private bool visualizeTransitions = false;
        [SerializeField] private bool logTransitionDetails = false;

        // Core Components
        private Camera mainCamera;
        private Material seamlessBlendMaterial;
        private CommandBuffer transitionBuffer;

        // Transition Management
        private Dictionary<string, CameraTransitionState> activeTransitions;
        private Queue<CameraTransitionState> transitionPool;
        private List<Camera> virtualCameras;

        // Rendering Resources
        private RenderTexture[] transitionTextures;
        private Material[] blendMaterials;
        private Shader seamlessTransitionShader;

        // Performance Monitoring
        private float averageFrameTime;
        private int frameCounter;
        private bool qualityReduced;

        void Awake()
        {
            InitializeTransitionSystem();
        }

        void Start()
        {
            SetupRenderingPipeline();
        }

        void Update()
        {
            UpdateTransitions(Time.deltaTime);
            MonitorPerformance();
        }

        void OnDestroy()
        {
            CleanupResources();
        }

        /// <summary>
        /// Initialize the camera transition system
        /// </summary>
        public void Initialize(Camera camera, Material transitionMaterial)
        {
            mainCamera = camera;
            seamlessBlendMaterial = transitionMaterial;

            if (defaultEasingCurve == null)
            {
                defaultEasingCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            }

            CreateRenderingResources();
            InitializeTransitionPool();
        }

        /// <summary>
        /// Initialize core transition system components
        /// </summary>
        private void InitializeTransitionSystem()
        {
            activeTransitions = new Dictionary<string, CameraTransitionState>();
            transitionPool = new Queue<CameraTransitionState>();
            virtualCameras = new List<Camera>();

            // Pre-allocate transition states
            for (int i = 0; i < maxConcurrentTransitions; i++)
            {
                var state = new CameraTransitionState();
                transitionPool.Enqueue(state);
            }
        }

        /// <summary>
        /// Create rendering resources for transitions
        /// </summary>
        private void CreateRenderingResources()
        {
            // Find or create transition shader
            seamlessTransitionShader = Shader.Find("HiveAsteroids/SeamlessTransition");
            if (seamlessTransitionShader == null)
            {
                seamlessTransitionShader = Shader.Find("Standard");
                Debug.LogWarning("SeamlessTransition shader not found, using Standard shader");
            }

            // Create transition textures
            transitionTextures = new RenderTexture[maxConcurrentTransitions * 2]; // Source and target for each
            for (int i = 0; i < transitionTextures.Length; i++)
            {
                transitionTextures[i] = CreateTransitionTexture();
            }

            // Create blend materials
            blendMaterials = new Material[maxConcurrentTransitions];
            for (int i = 0; i < blendMaterials.Length; i++)
            {
                blendMaterials[i] = CreateBlendMaterial();
            }

            // Create command buffer
            transitionBuffer = new CommandBuffer();
            transitionBuffer.name = "Seamless Camera Transitions";
        }

        /// <summary>
        /// Create transition render texture
        /// </summary>
        private RenderTexture CreateTransitionTexture()
        {
            int width = Screen.width / transitionTextureDownscale;
            int height = Screen.height / transitionTextureDownscale;

            var texture = new RenderTexture(width, height, 24, transitionTextureFormat);
            texture.name = "Transition_Texture";
            texture.useMipMap = false;
            texture.autoGenerateMips = false;
            texture.filterMode = FilterMode.Bilinear;
            texture.Create();

            return texture;
        }

        /// <summary>
        /// Create blend material for transitions
        /// </summary>
        private Material CreateBlendMaterial()
        {
            var material = new Material(seamlessTransitionShader);
            material.name = "Seamless_Blend_Material";
            return material;
        }

        /// <summary>
        /// Initialize transition state pool
        /// </summary>
        private void InitializeTransitionPool()
        {
            // Pool is already initialized in InitializeTransitionSystem
            // This method can be expanded for more sophisticated pooling
        }

        /// <summary>
        /// Setup rendering pipeline for transitions
        /// </summary>
        private void SetupRenderingPipeline()
        {
            if (mainCamera != null && transitionBuffer != null)
            {
                mainCamera.AddCommandBuffer(CameraEvent.BeforeImageEffects, transitionBuffer);
            }
        }

        /// <summary>
        /// Process camera transition for player
        /// </summary>
        public void ProcessCameraTransition(string playerId, Vector3 sourcePos, Vector3 targetPos,
                                          Quaternion sourceRot, Quaternion targetRot, float duration = -1f)
        {
            if (activeTransitions.ContainsKey(playerId))
            {
                // Update existing transition
                UpdateExistingTransition(playerId, targetPos, targetRot);
                return;
            }

            if (activeTransitions.Count >= maxConcurrentTransitions)
            {
                // Skip transition if at capacity
                Debug.LogWarning("Maximum concurrent transitions reached, skipping transition for " + playerId);
                return;
            }

            var transitionState = GetTransitionStateFromPool();
            if (transitionState == null) return;

            ConfigureTransitionState(transitionState, playerId, sourcePos, targetPos, sourceRot, targetRot, duration);
            StartTransition(transitionState);
        }

        /// <summary>
        /// Get transition state from pool
        /// </summary>
        private CameraTransitionState GetTransitionStateFromPool()
        {
            if (transitionPool.Count > 0)
            {
                return transitionPool.Dequeue();
            }

            // Create new state if pool is empty
            return new CameraTransitionState();
        }

        /// <summary>
        /// Configure transition state parameters
        /// </summary>
        private void ConfigureTransitionState(CameraTransitionState state, string playerId,
                                            Vector3 sourcePos, Vector3 targetPos,
                                            Quaternion sourceRot, Quaternion targetRot, float duration)
        {
            state.playerId = playerId;
            state.sourcePosition = sourcePos;
            state.targetPosition = targetPos;
            state.sourceRotation = sourceRot;
            state.targetRotation = targetRot;
            state.transitionDuration = duration > 0 ? duration : defaultTransitionDuration;
            state.startTime = Time.time;
            state.blendFactor = 0f;
            state.isTransitioning = true;
            state.blendMode = defaultBlendMode;
            state.easingCurve = defaultEasingCurve;

            // Predict motion if enabled
            if (enableMotionPrediction)
            {
                PredictAndAdjustTransition(state);
            }
        }

        /// <summary>
        /// Predict motion and adjust transition parameters
        /// </summary>
        private void PredictAndAdjustTransition(CameraTransitionState state)
        {
            // Calculate velocity and adjust target position
            var velocity = (state.targetPosition - state.sourcePosition) / state.transitionDuration;
            var predictedOffset = velocity * 0.1f; // Predict 100ms ahead

            state.targetPosition += predictedOffset;

            // Adjust duration based on distance
            var distance = Vector3.Distance(state.sourcePosition, state.targetPosition);
            if (distance > 100f)
            {
                state.transitionDuration *= 1.2f; // Longer transitions for greater distances
            }
        }

        /// <summary>
        /// Start camera transition
        /// </summary>
        private void StartTransition(CameraTransitionState state)
        {
            // Setup transition blending
            SetupTransitionBlending(state);

            // Add to active transitions
            activeTransitions[state.playerId] = state;

            if (logTransitionDetails)
            {
                Debug.Log($"Started camera transition for {state.playerId}: {state.sourcePosition} -> {state.targetPosition}");
            }
        }

        /// <summary>
        /// Setup transition blending resources
        /// </summary>
        private void SetupTransitionBlending(CameraTransitionState state)
        {
            // Get available render textures
            int textureIndex = GetAvailableTextureIndex();
            if (textureIndex >= 0)
            {
                state.sourceView = transitionTextures[textureIndex * 2];
                state.targetView = transitionTextures[textureIndex * 2 + 1];

                // Pre-render source view
                RenderSourceView(state);

                // Pre-render target view
                RenderTargetView(state);

                // Generate blend mask
                state.blendMask = GenerateTransitionMask(state);
            }
        }

        /// <summary>
        /// Get available texture index for transition
        /// </summary>
        private int GetAvailableTextureIndex()
        {
            for (int i = 0; i < maxConcurrentTransitions; i++)
            {
                bool inUse = false;
                foreach (var transition in activeTransitions.Values)
                {
                    if (transition.sourceView == transitionTextures[i * 2])
                    {
                        inUse = true;
                        break;
                    }
                }

                if (!inUse)
                {
                    return i;
                }
            }

            return -1; // No available textures
        }

        /// <summary>
        /// Render source view for transition
        /// </summary>
        private void RenderSourceView(CameraTransitionState state)
        {
            var virtualCamera = GetOrCreateVirtualCamera();
            ConfigureVirtualCamera(virtualCamera, state.sourcePosition, state.sourceRotation);

            virtualCamera.targetTexture = state.sourceView;
            virtualCamera.Render();
            virtualCamera.targetTexture = null;
        }

        /// <summary>
        /// Render target view for transition
        /// </summary>
        private void RenderTargetView(CameraTransitionState state)
        {
            var virtualCamera = GetOrCreateVirtualCamera();
            ConfigureVirtualCamera(virtualCamera, state.targetPosition, state.targetRotation);

            virtualCamera.targetTexture = state.targetView;
            virtualCamera.Render();
            virtualCamera.targetTexture = null;
        }

        /// <summary>
        /// Get or create virtual camera for rendering
        /// </summary>
        private Camera GetOrCreateVirtualCamera()
        {
            // Find unused virtual camera
            foreach (var camera in virtualCameras)
            {
                if (camera != null && camera.targetTexture == null)
                {
                    return camera;
                }
            }

            // Create new virtual camera
            var cameraGO = new GameObject("Virtual_Camera_Transition");
            var virtualCamera = cameraGO.AddComponent<Camera>();
            ConfigureVirtualCameraDefaults(virtualCamera);
            virtualCameras.Add(virtualCamera);

            return virtualCamera;
        }

        /// <summary>
        /// Configure virtual camera with main camera settings
        /// </summary>
        private void ConfigureVirtualCamera(Camera virtualCamera, Vector3 position, Quaternion rotation)
        {
            virtualCamera.transform.position = position;
            virtualCamera.transform.rotation = rotation;
        }

        /// <summary>
        /// Configure virtual camera default settings
        /// </summary>
        private void ConfigureVirtualCameraDefaults(Camera virtualCamera)
        {
            if (mainCamera != null)
            {
                virtualCamera.fieldOfView = mainCamera.fieldOfView;
                virtualCamera.nearClipPlane = mainCamera.nearClipPlane;
                virtualCamera.farClipPlane = mainCamera.farClipPlane;
                virtualCamera.cullingMask = mainCamera.cullingMask;
                virtualCamera.clearFlags = mainCamera.clearFlags;
                virtualCamera.backgroundColor = mainCamera.backgroundColor;
            }

            virtualCamera.enabled = false; // Manual rendering only
        }

        /// <summary>
        /// Generate transition mask for blending
        /// </summary>
        private Texture2D GenerateTransitionMask(CameraTransitionState state)
        {
            int width = 256;
            int height = 256;
            var mask = new Texture2D(width, height, TextureFormat.Alpha8, false);

            var pixels = new Color32[width * height];

            switch (state.blendMode)
            {
                case BlendMode.SeamlessCrossfade:
                    GenerateCrossfadeMask(pixels, width, height);
                    break;

                case BlendMode.GradientFade:
                    GenerateGradientMask(pixels, width, height, state);
                    break;

                case BlendMode.DirectionalWipe:
                    GenerateDirectionalMask(pixels, width, height, state);
                    break;

                default:
                    GenerateCrossfadeMask(pixels, width, height);
                    break;
            }

            mask.SetPixels32(pixels);
            mask.Apply();
            return mask;
        }

        /// <summary>
        /// Generate crossfade mask
        /// </summary>
        private void GenerateCrossfadeMask(Color32[] pixels, int width, int height)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 128); // 50% blend
            }
        }

        /// <summary>
        /// Generate gradient mask
        /// </summary>
        private void GenerateGradientMask(Color32[] pixels, int width, int height, CameraTransitionState state)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float gradient = (float)x / width;
                    byte alpha = (byte)(gradient * 255);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }
        }

        /// <summary>
        /// Generate directional mask
        /// </summary>
        private void GenerateDirectionalMask(Color32[] pixels, int width, int height, CameraTransitionState state)
        {
            var direction = (state.targetPosition - state.sourcePosition).normalized;
            var angle = Mathf.Atan2(direction.z, direction.x);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (float)x / width - 0.5f;
                    float ny = (float)y / height - 0.5f;

                    float rotatedX = nx * Mathf.Cos(angle) - ny * Mathf.Sin(angle);
                    float alpha = Mathf.Clamp01(rotatedX + 0.5f);

                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }
        }

        /// <summary>
        /// Update existing transition
        /// </summary>
        private void UpdateExistingTransition(string playerId, Vector3 newTarget, Quaternion newRotation)
        {
            if (!activeTransitions.ContainsKey(playerId)) return;

            var state = activeTransitions[playerId];
            state.targetPosition = newTarget;
            state.targetRotation = newRotation;

            // Re-render target view with new position
            RenderTargetView(state);
        }

        /// <summary>
        /// Update all active transitions
        /// </summary>
        public void UpdateTransitions(float deltaTime)
        {
            transitionBuffer.Clear();

            var completedTransitions = new List<string>();

            foreach (var kvp in activeTransitions)
            {
                var state = kvp.Value;
                UpdateTransition(state, deltaTime);

                if (!state.isTransitioning)
                {
                    completedTransitions.Add(kvp.Key);
                }
                else
                {
                    AddTransitionToRenderBuffer(state);
                }
            }

            // Clean up completed transitions
            foreach (var playerId in completedTransitions)
            {
                CompleteTransition(playerId);
            }
        }

        /// <summary>
        /// Update individual transition
        /// </summary>
        private void UpdateTransition(CameraTransitionState state, float deltaTime)
        {
            if (!state.isTransitioning) return;

            // Calculate transition progress
            float elapsed = Time.time - state.startTime;
            float progress = Mathf.Clamp01(elapsed / state.transitionDuration);

            // Apply easing
            float easedProgress = state.easingCurve.Evaluate(progress);
            state.blendFactor = easedProgress;

            // Update camera position (if this is the main camera transition)
            if (state.playerId == "main_camera" && mainCamera != null)
            {
                mainCamera.transform.position = Vector3.Lerp(state.sourcePosition, state.targetPosition, easedProgress);
                mainCamera.transform.rotation = Quaternion.Lerp(state.sourceRotation, state.targetRotation, easedProgress);
            }

            // Check if transition is complete
            if (progress >= 1.0f)
            {
                state.isTransitioning = false;
            }
        }

        /// <summary>
        /// Add transition to render buffer
        /// </summary>
        private void AddTransitionToRenderBuffer(CameraTransitionState state)
        {
            if (state.sourceView == null || state.targetView == null) return;

            int materialIndex = GetMaterialIndexForState(state);
            if (materialIndex < 0) return;

            var blendMaterial = blendMaterials[materialIndex];
            ConfigureBlendMaterial(blendMaterial, state);

            // Add blend pass to command buffer
            transitionBuffer.Blit(BuiltinRenderTextureType.CameraTarget,
                                BuiltinRenderTextureType.CameraTarget,
                                blendMaterial);
        }

        /// <summary>
        /// Get material index for transition state
        /// </summary>
        private int GetMaterialIndexForState(CameraTransitionState state)
        {
            // Simple mapping - this could be more sophisticated
            return Mathf.Abs(state.playerId.GetHashCode()) % blendMaterials.Length;
        }

        /// <summary>
        /// Configure blend material for transition
        /// </summary>
        private void ConfigureBlendMaterial(Material material, CameraTransitionState state)
        {
            material.SetTexture("_SourceTex", state.sourceView);
            material.SetTexture("_TargetTex", state.targetView);
            material.SetTexture("_BlendMask", state.blendMask);
            material.SetFloat("_BlendFactor", state.blendFactor);
            material.SetInt("_BlendMode", (int)state.blendMode);
        }

        /// <summary>
        /// Complete transition and cleanup
        /// </summary>
        private void CompleteTransition(string playerId)
        {
            if (!activeTransitions.ContainsKey(playerId)) return;

            var state = activeTransitions[playerId];

            // Return transition state to pool
            ReturnTransitionStateToPool(state);

            // Remove from active transitions
            activeTransitions.Remove(playerId);

            if (logTransitionDetails)
            {
                Debug.Log($"Completed camera transition for {playerId}");
            }
        }

        /// <summary>
        /// Return transition state to pool
        /// </summary>
        private void ReturnTransitionStateToPool(CameraTransitionState state)
        {
            // Clean up state
            state.playerId = null;
            state.isTransitioning = false;
            state.sourceView = null;
            state.targetView = null;
            state.blendMask = null;

            // Return to pool
            if (transitionPool.Count < maxConcurrentTransitions)
            {
                transitionPool.Enqueue(state);
            }
        }

        /// <summary>
        /// Monitor performance and adjust quality
        /// </summary>
        private void MonitorPerformance()
        {
            averageFrameTime = (averageFrameTime * frameCounter + Time.unscaledDeltaTime) / (frameCounter + 1);
            frameCounter++;

            if (enableAdaptiveQuality && frameCounter % 60 == 0) // Check every 60 frames
            {
                if (averageFrameTime > performanceThreshold && !qualityReduced)
                {
                    ReduceTransitionQuality();
                }
                else if (averageFrameTime < performanceThreshold * 0.8f && qualityReduced)
                {
                    RestoreTransitionQuality();
                }
            }
        }

        /// <summary>
        /// Reduce transition quality for better performance
        /// </summary>
        private void ReduceTransitionQuality()
        {
            transitionTextureDownscale = Mathf.Min(transitionTextureDownscale * 2, 4);
            defaultTransitionDuration *= 0.8f; // Faster transitions

            // Recreate textures with lower resolution
            RecreateTransitionTextures();

            qualityReduced = true;
            Debug.Log("Reduced camera transition quality for better performance");
        }

        /// <summary>
        /// Restore transition quality
        /// </summary>
        private void RestoreTransitionQuality()
        {
            transitionTextureDownscale = Mathf.Max(transitionTextureDownscale / 2, 1);
            defaultTransitionDuration /= 0.8f; // Restore transition duration

            // Recreate textures with higher resolution
            RecreateTransitionTextures();

            qualityReduced = false;
            Debug.Log("Restored camera transition quality");
        }

        /// <summary>
        /// Recreate transition textures with new settings
        /// </summary>
        private void RecreateTransitionTextures()
        {
            // Release existing textures
            foreach (var texture in transitionTextures)
            {
                if (texture != null)
                {
                    texture.Release();
                }
            }

            // Create new textures
            for (int i = 0; i < transitionTextures.Length; i++)
            {
                transitionTextures[i] = CreateTransitionTexture();
            }
        }

        /// <summary>
        /// Cleanup resources
        /// </summary>
        private void CleanupResources()
        {
            // Remove command buffer
            if (mainCamera != null && transitionBuffer != null)
            {
                mainCamera.RemoveCommandBuffer(CameraEvent.BeforeImageEffects, transitionBuffer);
            }

            // Release command buffer
            if (transitionBuffer != null)
            {
                transitionBuffer.Release();
            }

            // Release render textures
            if (transitionTextures != null)
            {
                foreach (var texture in transitionTextures)
                {
                    if (texture != null)
                    {
                        texture.Release();
                    }
                }
            }

            // Destroy materials
            if (blendMaterials != null)
            {
                foreach (var material in blendMaterials)
                {
                    if (material != null)
                    {
                        DestroyImmediate(material);
                    }
                }
            }

            // Destroy virtual cameras
            foreach (var camera in virtualCameras)
            {
                if (camera != null)
                {
                    DestroyImmediate(camera.gameObject);
                }
            }
        }

        /// <summary>
        /// Public API: Check if player has active transition
        /// </summary>
        public bool HasActiveTransition(string playerId)
        {
            return activeTransitions.ContainsKey(playerId);
        }

        /// <summary>
        /// Public API: Force complete transition for player
        /// </summary>
        public void ForceCompleteTransition(string playerId)
        {
            if (activeTransitions.ContainsKey(playerId))
            {
                var state = activeTransitions[playerId];
                state.isTransitioning = false;
                CompleteTransition(playerId);
            }
        }

        /// <summary>
        /// Public API: Get transition progress for player
        /// </summary>
        public float GetTransitionProgress(string playerId)
        {
            if (activeTransitions.ContainsKey(playerId))
            {
                return activeTransitions[playerId].blendFactor;
            }
            return 0f;
        }

        void OnDrawGizmos()
        {
            if (!visualizeTransitions) return;

            Gizmos.color = Color.yellow;
            foreach (var state in activeTransitions.Values)
            {
                Gizmos.DrawLine(state.sourcePosition, state.targetPosition);
                Gizmos.DrawWireSphere(state.sourcePosition, 2f);
                Gizmos.DrawWireSphere(state.targetPosition, 2f);
            }
        }
    }
}