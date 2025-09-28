/**
 * Infinite Space Performance Optimizer
 * Hive Asteroids Royale 3D - Performance Management for Seamless Rendering
 *
 * Optimizes rendering performance for infinite space illusion through
 * advanced culling, LOD management, and adaptive quality systems.
 *
 * @version 1.0.0
 * @author SPARC Implementation Team
 */

using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Collections;
using System.Linq;

namespace HiveAsteroidsRoyale3D.Graphics
{
    /// <summary>
    /// Cull results for seamless rendering
    /// </summary>
    public class CullResults
    {
        public List<Renderer> visibleRenderers;
        public List<Renderer> continuationRenderers;
        public int totalObjects;
        public int culledObjects;
        public float cullTime;

        public CullResults()
        {
            visibleRenderers = new List<Renderer>();
            continuationRenderers = new List<Renderer>();
        }

        public void Merge(CullResults other)
        {
            visibleRenderers.AddRange(other.visibleRenderers);
            continuationRenderers.AddRange(other.continuationRenderers);
            totalObjects += other.totalObjects;
            culledObjects += other.culledObjects;
        }
    }

    /// <summary>
    /// LOD boundary rule for cross-boundary optimization
    /// </summary>
    [System.Serializable]
    public class LODBoundaryRule
    {
        public PortalAxis boundaryAxis;
        public float lodBias = 1.0f;
        public float distanceMultiplier = 1.0f;
        public bool enableEarlyTransition = true;
    }

    /// <summary>
    /// Performance render budget management
    /// </summary>
    [System.Serializable]
    public class PerformanceRenderBudget
    {
        [Header("Budget Limits")]
        public int maxDrawCalls = 1000;
        public int maxVertices = 500000;
        public int maxParticles = 10000;
        public float maxGPUTime = 16.0f; // milliseconds

        [Header("Current Usage")]
        public int currentDrawCalls;
        public int currentVertices;
        public int currentParticles;
        public float currentGPUTime;

        [Header("Adaptive Scaling")]
        public bool enableAdaptiveScaling = true;
        public float scalingFactor = 1.0f;
        public float minScalingFactor = 0.5f;
        public float maxScalingFactor = 1.5f;

        public bool IsWithinBudget()
        {
            return currentDrawCalls <= maxDrawCalls &&
                   currentVertices <= maxVertices &&
                   currentParticles <= maxParticles &&
                   currentGPUTime <= maxGPUTime;
        }

        public float GetBudgetUtilization()
        {
            var drawCallRatio = (float)currentDrawCalls / maxDrawCalls;
            var vertexRatio = (float)currentVertices / maxVertices;
            var particleRatio = (float)currentParticles / maxParticles;
            var gpuTimeRatio = currentGPUTime / maxGPUTime;

            return Mathf.Max(drawCallRatio, vertexRatio, particleRatio, gpuTimeRatio);
        }
    }

    /// <summary>
    /// Seamless culling system for infinite space
    /// </summary>
    [System.Serializable]
    public class SeamlessCullingSystem
    {
        [Header("Culling Configuration")]
        public LayerMask cullingLayers = -1;
        public float baseCullingDistance = 500f;
        public float continuationCullingDistance = 200f;
        public bool enableOcclusionCulling = true;
        public bool enableFrustumCulling = true;

        [Header("Cross-Boundary Culling")]
        public bool enableCrossBoundaryCulling = true;
        public float boundaryBlendDistance = 50f;

        private FrustumCuller[] frustumCullers;
        private OcclusionCuller[] occlusionCullers;
        private CrossBoundaryCuller crossBoundaryCuller;

        public void Initialize(Vector3 worldSize)
        {
            frustumCullers = new FrustumCuller[6]; // One per boundary
            occlusionCullers = new OcclusionCuller[6];

            for (int i = 0; i < 6; i++)
            {
                frustumCullers[i] = new FrustumCuller();
                occlusionCullers[i] = new OcclusionCuller();
            }

            crossBoundaryCuller = new CrossBoundaryCuller(worldSize);
        }

        public CullResults PerformSeamlessCulling(Camera camera, Vector3 worldSize)
        {
            var primaryResults = PerformPrimaryCulling(camera);
            var continuationResults = PerformContinuationCulling(camera, worldSize);

            var mergedResults = MergeCullResults(primaryResults, continuationResults);
            var optimizedResults = OptimizeCrossBoundaryRendering(mergedResults);

            return optimizedResults;
        }

        private CullResults PerformPrimaryCulling(Camera camera)
        {
            var results = new CullResults();
            var startTime = Time.realtimeSinceStartup;

            // Get all renderers in view
            var allRenderers = Object.FindObjectsOfType<Renderer>();
            results.totalObjects = allRenderers.Length;

            foreach (var renderer in allRenderers)
            {
                if (ShouldCullRenderer(renderer, camera))
                {
                    results.culledObjects++;
                }
                else
                {
                    results.visibleRenderers.Add(renderer);
                }
            }

            results.cullTime = Time.realtimeSinceStartup - startTime;
            return results;
        }

        private CullResults PerformContinuationCulling(Camera camera, Vector3 worldSize)
        {
            var results = new CullResults();

            if (!enableCrossBoundaryCulling) return results;

            var nearBoundaries = GetNearBoundaries(camera.transform.position, worldSize);

            foreach (var boundary in nearBoundaries)
            {
                var virtualCamera = CreateVirtualCamera(camera, boundary, worldSize);
                var boundaryResults = PerformBoundaryCulling(virtualCamera, boundary);
                results.Merge(boundaryResults);
            }

            return results;
        }

        private bool ShouldCullRenderer(Renderer renderer, Camera camera)
        {
            if (renderer == null || !renderer.enabled) return true;

            // Layer culling
            if ((cullingLayers.value & (1 << renderer.gameObject.layer)) == 0)
                return true;

            // Distance culling
            var distance = Vector3.Distance(renderer.transform.position, camera.transform.position);
            if (distance > baseCullingDistance)
                return true;

            // Frustum culling
            if (enableFrustumCulling && !IsInCameraFrustum(renderer, camera))
                return true;

            // Occlusion culling
            if (enableOcclusionCulling && IsOccluded(renderer, camera))
                return true;

            return false;
        }

        private bool IsInCameraFrustum(Renderer renderer, Camera camera)
        {
            var bounds = renderer.bounds;
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            return GeometryUtility.TestPlanesAABB(planes, bounds);
        }

        private bool IsOccluded(Renderer renderer, Camera camera)
        {
            // Simplified occlusion check using raycasting
            var directionToCamera = (camera.transform.position - renderer.transform.position).normalized;
            var distance = Vector3.Distance(renderer.transform.position, camera.transform.position);

            return Physics.Raycast(renderer.transform.position, directionToCamera, distance - 1f, cullingLayers);
        }

        private List<PortalAxis> GetNearBoundaries(Vector3 cameraPosition, Vector3 worldSize)
        {
            var nearBoundaries = new List<PortalAxis>();
            var halfSize = worldSize * 0.5f;

            // Check proximity to each boundary
            if (cameraPosition.x > halfSize.x - continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.XPositive);
            if (cameraPosition.x < -halfSize.x + continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.XNegative);
            if (cameraPosition.y > halfSize.y - continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.YPositive);
            if (cameraPosition.y < -halfSize.y + continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.YNegative);
            if (cameraPosition.z > halfSize.z - continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.ZPositive);
            if (cameraPosition.z < -halfSize.z + continuationCullingDistance)
                nearBoundaries.Add(PortalAxis.ZNegative);

            return nearBoundaries;
        }

        private Camera CreateVirtualCamera(Camera mainCamera, PortalAxis boundary, Vector3 worldSize)
        {
            // This would create a virtual camera for continuation rendering
            // Implementation depends on specific portal system
            return mainCamera; // Placeholder
        }

        private CullResults PerformBoundaryCulling(Camera virtualCamera, PortalAxis boundary)
        {
            // Perform culling for boundary continuation view
            return new CullResults(); // Placeholder
        }

        private CullResults MergeCullResults(CullResults primary, CullResults continuation)
        {
            var merged = new CullResults();
            merged.Merge(primary);
            merged.Merge(continuation);
            return merged;
        }

        private CullResults OptimizeCrossBoundaryRendering(CullResults results)
        {
            if (!enableCrossBoundaryCulling) return results;

            // Remove duplicate objects visible across boundaries
            var deduplicated = RemoveDuplicateObjects(results);

            // Optimize rendering order for minimal state changes
            var optimizedOrder = OptimizeRenderOrder(deduplicated);

            // Apply instancing for repeated objects
            var instanced = ApplyInstancing(optimizedOrder);

            return instanced;
        }

        private CullResults RemoveDuplicateObjects(CullResults results)
        {
            var uniqueRenderers = new HashSet<Renderer>();
            uniqueRenderers.UnionWith(results.visibleRenderers);
            uniqueRenderers.UnionWith(results.continuationRenderers);

            var optimized = new CullResults();
            optimized.visibleRenderers.AddRange(uniqueRenderers);
            optimized.totalObjects = results.totalObjects;
            optimized.culledObjects = results.culledObjects;

            return optimized;
        }

        private CullResults OptimizeRenderOrder(CullResults results)
        {
            // Sort renderers to minimize state changes
            results.visibleRenderers.Sort((a, b) =>
            {
                // Sort by material, then by distance
                var materialComparison = a.sharedMaterial.GetInstanceID().CompareTo(b.sharedMaterial.GetInstanceID());
                if (materialComparison != 0) return materialComparison;

                var distanceA = Vector3.Distance(a.transform.position, Camera.main.transform.position);
                var distanceB = Vector3.Distance(b.transform.position, Camera.main.transform.position);
                return distanceA.CompareTo(distanceB);
            });

            return results;
        }

        private CullResults ApplyInstancing(CullResults results)
        {
            // Group renderers by mesh and material for GPU instancing
            var instanceGroups = results.visibleRenderers
                .Where(r => r.GetComponent<MeshRenderer>() != null)
                .GroupBy(r => new { mesh = r.GetComponent<MeshFilter>()?.sharedMesh, material = r.sharedMaterial })
                .Where(g => g.Count() > 1);

            // This would set up GPU instancing for grouped objects
            // Implementation depends on specific rendering pipeline

            return results;
        }
    }

    /// <summary>
    /// Simple frustum culler implementation
    /// </summary>
    public class FrustumCuller
    {
        public bool IsVisible(Renderer renderer, Camera camera)
        {
            var bounds = renderer.bounds;
            var planes = GeometryUtility.CalculateFrustumPlanes(camera);
            return GeometryUtility.TestPlanesAABB(planes, bounds);
        }
    }

    /// <summary>
    /// Simple occlusion culler implementation
    /// </summary>
    public class OcclusionCuller
    {
        public bool IsOccluded(Renderer renderer, Camera camera)
        {
            // Simplified implementation
            return false;
        }
    }

    /// <summary>
    /// Cross-boundary culler for infinite space
    /// </summary>
    public class CrossBoundaryCuller
    {
        private Vector3 worldSize;

        public CrossBoundaryCuller(Vector3 size)
        {
            worldSize = size;
        }

        public bool ShouldRenderAcrossBoundary(Renderer renderer, Camera camera)
        {
            // Determine if object should be rendered in continuation view
            return true; // Placeholder
        }
    }

    /// <summary>
    /// Cross-boundary LOD manager
    /// </summary>
    [System.Serializable]
    public class CrossBoundaryLODManager
    {
        [Header("LOD Configuration")]
        public float[] lodDistances = { 50f, 150f, 300f, 500f };
        public LODBoundaryRule[] boundaryRules;

        private Dictionary<GameObject, int> lodLevels;
        private Dictionary<GameObject, float> lastLODUpdate;

        public void Initialize()
        {
            lodLevels = new Dictionary<GameObject, int>();
            lastLODUpdate = new Dictionary<GameObject, float>();

            if (boundaryRules == null || boundaryRules.Length == 0)
            {
                // Create default boundary rules
                boundaryRules = new LODBoundaryRule[6];
                for (int i = 0; i < 6; i++)
                {
                    boundaryRules[i] = new LODBoundaryRule
                    {
                        boundaryAxis = (PortalAxis)i,
                        lodBias = 1.0f,
                        distanceMultiplier = 1.0f,
                        enableEarlyTransition = true
                    };
                }
            }
        }

        public void UpdateLODForInfiniteSpace(List<GameObject> objects, Camera camera, Vector3 worldSize)
        {
            foreach (var obj in objects)
            {
                if (obj == null) continue;

                var effectiveDistance = CalculateEffectiveDistance(obj.transform.position, camera.transform.position, worldSize);
                var lodLevel = CalculateLODLevel(effectiveDistance);

                ApplyLOD(obj, lodLevel);
            }
        }

        private float CalculateEffectiveDistance(Vector3 objectPos, Vector3 cameraPos, Vector3 worldSize)
        {
            // Calculate primary distance
            var primaryDistance = Vector3.Distance(objectPos, cameraPos);

            // Calculate wrapped distances through portals
            var wrappedDistances = CalculateWrappedDistances(objectPos, cameraPos, worldSize);

            // Return shortest distance
            var allDistances = new List<float> { primaryDistance };
            allDistances.AddRange(wrappedDistances);

            return allDistances.Min();
        }

        private List<float> CalculateWrappedDistances(Vector3 objectPos, Vector3 cameraPos, Vector3 worldSize)
        {
            var distances = new List<float>();

            // X-axis wrapping
            var wrappedX1 = objectPos + new Vector3(worldSize.x, 0, 0);
            var wrappedX2 = objectPos - new Vector3(worldSize.x, 0, 0);
            distances.Add(Vector3.Distance(wrappedX1, cameraPos));
            distances.Add(Vector3.Distance(wrappedX2, cameraPos));

            // Y-axis wrapping
            var wrappedY1 = objectPos + new Vector3(0, worldSize.y, 0);
            var wrappedY2 = objectPos - new Vector3(0, worldSize.y, 0);
            distances.Add(Vector3.Distance(wrappedY1, cameraPos));
            distances.Add(Vector3.Distance(wrappedY2, cameraPos));

            // Z-axis wrapping
            var wrappedZ1 = objectPos + new Vector3(0, 0, worldSize.z);
            var wrappedZ2 = objectPos - new Vector3(0, 0, worldSize.z);
            distances.Add(Vector3.Distance(wrappedZ1, cameraPos));
            distances.Add(Vector3.Distance(wrappedZ2, cameraPos));

            return distances;
        }

        private int CalculateLODLevel(float distance)
        {
            for (int i = 0; i < lodDistances.Length; i++)
            {
                if (distance < lodDistances[i])
                {
                    return i;
                }
            }
            return lodDistances.Length; // Maximum LOD level
        }

        private void ApplyLOD(GameObject obj, int lodLevel)
        {
            var lodGroup = obj.GetComponent<LODGroup>();
            if (lodGroup != null)
            {
                lodGroup.ForceLOD(lodLevel);
            }

            // Store LOD level for tracking
            lodLevels[obj] = lodLevel;
            lastLODUpdate[obj] = Time.time;
        }
    }

    /// <summary>
    /// Mobile-specific optimizations for infinite space
    /// </summary>
    [System.Serializable]
    public class MobileInfiniteSpaceOptimizer
    {
        [Header("Mobile Configuration")]
        public DeviceTier deviceTier = DeviceTier.MidRange;
        public bool enableAdaptiveQuality = true;
        public float targetFrameTime = 0.0333f; // 30 FPS

        [Header("Quality Scaling")]
        public float continuationRenderingScale = 0.7f;
        public int maxContinuationBoundaries = 2;
        public bool enableSimplifiedTransitions = false;

        private MobileQualitySettings qualitySettings;
        private AdaptiveQualitySystem adaptiveQuality;

        public void Initialize(DeviceTier tier)
        {
            deviceTier = tier;
            qualitySettings = new MobileQualitySettings();
            adaptiveQuality = new AdaptiveQualitySystem();

            OptimizeForMobile();
        }

        public void OptimizeForMobile()
        {
            switch (deviceTier)
            {
                case DeviceTier.HighEnd:
                    ConfigureHighEndMobile();
                    break;
                case DeviceTier.MidRange:
                    ConfigureMidRangeMobile();
                    break;
                case DeviceTier.LowEnd:
                    ConfigureLowEndMobile();
                    break;
            }

            ConfigureMobileLODDistances();
            SetupAdaptiveQuality();
        }

        private void ConfigureHighEndMobile()
        {
            continuationRenderingScale = 0.8f;
            maxContinuationBoundaries = 4;
            enableSimplifiedTransitions = false;
        }

        private void ConfigureMidRangeMobile()
        {
            continuationRenderingScale = 0.7f;
            maxContinuationBoundaries = 2;
            enableSimplifiedTransitions = false;
        }

        private void ConfigureLowEndMobile()
        {
            continuationRenderingScale = 0.5f;
            maxContinuationBoundaries = 1;
            enableSimplifiedTransitions = true;
        }

        private void ConfigureMobileLODDistances()
        {
            // Adjusted LOD distances for mobile devices
            var lodManager = Object.FindObjectOfType<CrossBoundaryLODManager>();
            if (lodManager != null)
            {
                switch (deviceTier)
                {
                    case DeviceTier.HighEnd:
                        lodManager.lodDistances = new float[] { 50f, 150f, 300f, 500f };
                        break;
                    case DeviceTier.MidRange:
                        lodManager.lodDistances = new float[] { 35f, 100f, 200f, 350f };
                        break;
                    case DeviceTier.LowEnd:
                        lodManager.lodDistances = new float[] { 25f, 75f, 150f, 250f };
                        break;
                }
            }
        }

        private void SetupAdaptiveQuality()
        {
            if (enableAdaptiveQuality)
            {
                adaptiveQuality.Initialize(targetFrameTime);
            }
        }

        public void UpdateAdaptiveQuality(float frameTime)
        {
            if (!enableAdaptiveQuality) return;

            if (frameTime > targetFrameTime * 1.2f)
            {
                ReduceInfiniteSpaceQuality();
            }
            else if (frameTime < targetFrameTime * 0.8f)
            {
                IncreaseInfiniteSpaceQuality();
            }
        }

        private void ReduceInfiniteSpaceQuality()
        {
            continuationRenderingScale = Mathf.Max(continuationRenderingScale * 0.9f, 0.3f);
            maxContinuationBoundaries = Mathf.Max(maxContinuationBoundaries - 1, 1);
            enableSimplifiedTransitions = true;
        }

        private void IncreaseInfiniteSpaceQuality()
        {
            var maxScale = GetMaxScaleForTier();
            var maxBoundaries = GetMaxBoundariesForTier();

            continuationRenderingScale = Mathf.Min(continuationRenderingScale * 1.1f, maxScale);
            maxContinuationBoundaries = Mathf.Min(maxContinuationBoundaries + 1, maxBoundaries);
        }

        private float GetMaxScaleForTier()
        {
            switch (deviceTier)
            {
                case DeviceTier.HighEnd: return 0.8f;
                case DeviceTier.MidRange: return 0.7f;
                case DeviceTier.LowEnd: return 0.5f;
                default: return 0.7f;
            }
        }

        private int GetMaxBoundariesForTier()
        {
            switch (deviceTier)
            {
                case DeviceTier.HighEnd: return 4;
                case DeviceTier.MidRange: return 2;
                case DeviceTier.LowEnd: return 1;
                default: return 2;
            }
        }
    }

    /// <summary>
    /// Mobile quality settings
    /// </summary>
    public class MobileQualitySettings
    {
        public bool enableAtmosphericScattering = true;
        public bool enableVolumetricFog = true;
        public int shadowQuality = 2; // 0=off, 1=low, 2=medium, 3=high
        public float textureQuality = 1.0f;
        public bool enableAntiAliasing = true;
    }

    /// <summary>
    /// Adaptive quality system
    /// </summary>
    public class AdaptiveQualitySystem
    {
        private float targetFrameTime;
        private float averageFrameTime;
        private int frameCounter;

        public void Initialize(float target)
        {
            targetFrameTime = target;
        }

        public void UpdateFrameTime(float frameTime)
        {
            averageFrameTime = (averageFrameTime * frameCounter + frameTime) / (frameCounter + 1);
            frameCounter++;
        }

        public bool ShouldReduceQuality()
        {
            return averageFrameTime > targetFrameTime * 1.2f;
        }

        public bool ShouldIncreaseQuality()
        {
            return averageFrameTime < targetFrameTime * 0.8f;
        }
    }

    /// <summary>
    /// Main infinite space performance optimizer
    /// </summary>
    public class InfiniteSpacePerformanceOptimizer : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private SeamlessCullingSystem cullingSystem;
        [SerializeField] private CrossBoundaryLODManager lodManager;
        [SerializeField] private PerformanceRenderBudget renderBudget;
        [SerializeField] private MobileInfiniteSpaceOptimizer mobileOptimizer;

        [Header("Performance Monitoring")]
        [SerializeField] private float performanceUpdateInterval = 1.0f;
        [SerializeField] private bool enableDetailedProfiling = false;

        // Performance Data
        private float lastOptimizationTime;
        private PerformanceMetrics currentMetrics;

        private struct PerformanceMetrics
        {
            public float frameTime;
            public int drawCalls;
            public int vertices;
            public float gpuTime;
            public int culledObjects;
            public float cullTime;
        }

        /// <summary>
        /// Initialize performance optimizer
        /// </summary>
        public void Initialize(DeviceTier deviceTier, SeamlessRenderingConfig config)
        {
            InitializeSubsystems(deviceTier, config);
            StartPerformanceMonitoring();
        }

        /// <summary>
        /// Initialize subsystems
        /// </summary>
        private void InitializeSubsystems(DeviceTier deviceTier, SeamlessRenderingConfig config)
        {
            // Initialize culling system
            var worldSize = GetComponent<WorldContinuityManager>()?.GetWorldSize() ?? new Vector3(1000f, 500f, 1000f);
            cullingSystem.Initialize(worldSize);

            // Initialize LOD manager
            lodManager.Initialize();

            // Initialize mobile optimizer
            mobileOptimizer.Initialize(deviceTier);

            // Initialize render budget
            ConfigureRenderBudget(deviceTier);
        }

        /// <summary>
        /// Configure render budget based on device tier
        /// </summary>
        private void ConfigureRenderBudget(DeviceTier deviceTier)
        {
            switch (deviceTier)
            {
                case DeviceTier.HighEnd:
                    renderBudget.maxDrawCalls = 1500;
                    renderBudget.maxVertices = 750000;
                    renderBudget.maxParticles = 15000;
                    renderBudget.maxGPUTime = 16.0f;
                    break;

                case DeviceTier.MidRange:
                    renderBudget.maxDrawCalls = 1000;
                    renderBudget.maxVertices = 500000;
                    renderBudget.maxParticles = 10000;
                    renderBudget.maxGPUTime = 20.0f;
                    break;

                case DeviceTier.LowEnd:
                    renderBudget.maxDrawCalls = 500;
                    renderBudget.maxVertices = 250000;
                    renderBudget.maxParticles = 5000;
                    renderBudget.maxGPUTime = 33.0f;
                    break;

                case DeviceTier.Desktop:
                    renderBudget.maxDrawCalls = 2000;
                    renderBudget.maxVertices = 1000000;
                    renderBudget.maxParticles = 25000;
                    renderBudget.maxGPUTime = 8.0f;
                    break;
            }
        }

        /// <summary>
        /// Start performance monitoring
        /// </summary>
        private void StartPerformanceMonitoring()
        {
            InvokeRepeating(nameof(UpdatePerformanceMetrics), 0f, performanceUpdateInterval);
        }

        /// <summary>
        /// Optimize frame rendering
        /// </summary>
        public void OptimizeFrame()
        {
            var camera = Camera.main;
            if (camera == null) return;

            // Perform seamless culling
            var cullResults = cullingSystem.PerformSeamlessCulling(camera, GetWorldSize());

            // Update LOD for visible objects
            var visibleObjects = cullResults.visibleRenderers.Select(r => r.gameObject).ToList();
            lodManager.UpdateLODForInfiniteSpace(visibleObjects, camera, GetWorldSize());

            // Update render budget tracking
            UpdateRenderBudgetTracking(cullResults);

            // Apply mobile optimizations if needed
            if (Application.isMobilePlatform)
            {
                mobileOptimizer.UpdateAdaptiveQuality(Time.unscaledDeltaTime);
            }

            // Store metrics
            currentMetrics.cullTime = cullResults.cullTime;
            currentMetrics.culledObjects = cullResults.culledObjects;
        }

        /// <summary>
        /// Update render budget tracking
        /// </summary>
        private void UpdateRenderBudgetTracking(CullResults cullResults)
        {
            renderBudget.currentDrawCalls = cullResults.visibleRenderers.Count;
            renderBudget.currentVertices = CalculateVertexCount(cullResults.visibleRenderers);
            renderBudget.currentParticles = CalculateParticleCount();
            renderBudget.currentGPUTime = Time.unscaledDeltaTime * 1000f; // Convert to milliseconds

            // Apply adaptive scaling if over budget
            if (!renderBudget.IsWithinBudget() && renderBudget.enableAdaptiveScaling)
            {
                ApplyAdaptiveScaling();
            }
        }

        /// <summary>
        /// Calculate vertex count for budget tracking
        /// </summary>
        private int CalculateVertexCount(List<Renderer> renderers)
        {
            int totalVertices = 0;

            foreach (var renderer in renderers)
            {
                var meshFilter = renderer.GetComponent<MeshFilter>();
                if (meshFilter != null && meshFilter.sharedMesh != null)
                {
                    totalVertices += meshFilter.sharedMesh.vertexCount;
                }
            }

            return totalVertices;
        }

        /// <summary>
        /// Calculate particle count for budget tracking
        /// </summary>
        private int CalculateParticleCount()
        {
            var particleSystems = FindObjectsOfType<ParticleSystem>();
            int totalParticles = 0;

            foreach (var ps in particleSystems)
            {
                if (ps.isPlaying)
                {
                    totalParticles += ps.main.maxParticles;
                }
            }

            return totalParticles;
        }

        /// <summary>
        /// Apply adaptive scaling for budget management
        /// </summary>
        private void ApplyAdaptiveScaling()
        {
            var utilization = renderBudget.GetBudgetUtilization();

            if (utilization > 1.2f)
            {
                // Significantly over budget - aggressive scaling
                renderBudget.scalingFactor = Mathf.Max(renderBudget.scalingFactor * 0.8f, renderBudget.minScalingFactor);
            }
            else if (utilization > 1.0f)
            {
                // Slightly over budget - gentle scaling
                renderBudget.scalingFactor = Mathf.Max(renderBudget.scalingFactor * 0.95f, renderBudget.minScalingFactor);
            }
            else if (utilization < 0.8f)
            {
                // Under budget - can increase quality
                renderBudget.scalingFactor = Mathf.Min(renderBudget.scalingFactor * 1.05f, renderBudget.maxScalingFactor);
            }

            ApplyScalingToSystems();
        }

        /// <summary>
        /// Apply scaling factor to rendering systems
        /// </summary>
        private void ApplyScalingToSystems()
        {
            var factor = renderBudget.scalingFactor;

            // Scale culling distances
            cullingSystem.baseCullingDistance *= factor;
            cullingSystem.continuationCullingDistance *= factor;

            // Scale LOD distances
            for (int i = 0; i < lodManager.lodDistances.Length; i++)
            {
                lodManager.lodDistances[i] *= factor;
            }

            // Scale mobile optimizer settings
            mobileOptimizer.continuationRenderingScale *= factor;
        }

        /// <summary>
        /// Update performance metrics
        /// </summary>
        private void UpdatePerformanceMetrics()
        {
            currentMetrics.frameTime = Time.unscaledDeltaTime;
            currentMetrics.drawCalls = renderBudget.currentDrawCalls;
            currentMetrics.vertices = renderBudget.currentVertices;
            currentMetrics.gpuTime = renderBudget.currentGPUTime;

            if (enableDetailedProfiling)
            {
                LogPerformanceMetrics();
            }
        }

        /// <summary>
        /// Log performance metrics for debugging
        /// </summary>
        private void LogPerformanceMetrics()
        {
            Debug.Log($"Performance Metrics - Frame: {currentMetrics.frameTime:F3}ms, " +
                     $"Draw Calls: {currentMetrics.drawCalls}, " +
                     $"Vertices: {currentMetrics.vertices}, " +
                     $"GPU: {currentMetrics.gpuTime:F2}ms, " +
                     $"Culled: {currentMetrics.culledObjects}, " +
                     $"Cull Time: {currentMetrics.cullTime:F3}ms");
        }

        /// <summary>
        /// Get world size from world continuity manager
        /// </summary>
        private Vector3 GetWorldSize()
        {
            var worldManager = GetComponent<WorldContinuityManager>();
            return worldManager != null ? worldManager.GetWorldSize() : new Vector3(1000f, 500f, 1000f);
        }

        /// <summary>
        /// Public API: Get current performance metrics
        /// </summary>
        public PerformanceMetrics GetCurrentMetrics()
        {
            return currentMetrics;
        }

        /// <summary>
        /// Public API: Force budget recalculation
        /// </summary>
        public void RecalculateBudget(DeviceTier newTier)
        {
            ConfigureRenderBudget(newTier);
            mobileOptimizer.Initialize(newTier);
        }

        /// <summary>
        /// Public API: Get render budget utilization
        /// </summary>
        public float GetBudgetUtilization()
        {
            return renderBudget.GetBudgetUtilization();
        }
    }
}