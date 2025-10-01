using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiveAsteroidsRoyale.Performance.Rendering
{
    public enum ShadowQuality
    {
        Disabled,
        Low,
        Medium,
        High
    }

    public enum TextureQuality
    {
        Low,
        Medium,
        High
    }

    [System.Serializable]
    public class LODLevel
    {
        public float distance;
        public int meshIndex;
        public int vertexCount;
        public float quality;
    }

    [System.Serializable]
    public class LODObject
    {
        public GameObject gameObject;
        public LODLevel[] lodLevels;
        public int currentLOD;
        public float lastLODChange;
        public float importance = 1.0f;
    }

    public class RenderBatch
    {
        public Material material;
        public Mesh mesh;
        public List<Matrix4x4> instanceMatrices = new List<Matrix4x4>();
        public List<Vector4> instanceColors = new List<Vector4>();
        public int instanceCount => instanceMatrices.Count;
    }

    public class RenderingOptimizer : MonoBehaviour
    {
        [Header(\"Configuration\")]
        [SerializeField] private int maxDrawCallsPerFrame = 200;
        [SerializeField] private int occlusionQueryThreshold = 100;
        [SerializeField] private float[] lodDistanceMultiplier = { 1.0f, 2.0f, 4.0f, 8.0f };
        [SerializeField] private int batchSizeThreshold = 16;

        [Header(\"Current State\")]
        [SerializeField] private int currentDrawCalls = 0;
        [SerializeField] private int culledObjects = 0;
        [SerializeField] private float lodBias = 1.0f;

        private Dictionary<int, LODObject> lodObjects = new Dictionary<int, LODObject>();
        private List<RenderBatch> currentBatches = new List<RenderBatch>();
        private Camera mainCamera;
        private Plane[] frustumPlanes = new Plane[6];

        // Occlusion culling
        private Dictionary<int, int> occlusionQueryResults = new Dictionary<int, int>();
        private bool occlusionCullingEnabled = false;

        // Particle optimization
        private List<ParticleSystem> particleSystems = new List<ParticleSystem>();
        private float currentQuality = 1.0f;

        public int CurrentDrawCalls => currentDrawCalls;
        public int CulledObjects => culledObjects;
        public float LODBias => lodBias;

        private void Awake()
        {
            mainCamera = Camera.main ?? FindObjectOfType<Camera>();
            InitializeOcclusionCulling();
            FindParticleSystems();
        }

        private void Start()
        {
            // Register for quality changes
            var qualityManager = FindObjectOfType<Adaptive.AdaptiveQualityManager>();
            if (qualityManager != null)
            {
                qualityManager.RegisterHook(new RenderingPerformanceHook(this));
            }
        }

        private void Update()
        {
            OptimizeFrame();
        }

        #region Main Optimization Pipeline

        public void OptimizeFrame()
        {
            if (mainCamera == null) return;

            var renderables = FindRenderableObjects();

            // Phase 1: Culling
            var visibleObjects = CullObjects(renderables);
            culledObjects = renderables.Count - visibleObjects.Count;

            // Phase 2: LOD Selection
            var lodObjects = SelectLODs(visibleObjects);

            // Phase 3: Batching
            var batches = CreateBatches(lodObjects);
            currentDrawCalls = batches.Count;

            // Phase 4: Shader Optimization
            var optimizedBatches = OptimizeBatches(batches);

            // Phase 5: Particle Optimization
            OptimizeParticles();

            // Store current batches for debugging
            currentBatches = optimizedBatches;
        }

        private List<Renderer> FindRenderableObjects()
        {
            // Get all active renderers in the scene
            return FindObjectsOfType<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy)
                .ToList();
        }

        #endregion

        #region Culling System

        private List<Renderer> CullObjects(List<Renderer> objects)
        {
            var visibleObjects = new List<Renderer>();

            // Update frustum planes
            GeometryUtility.CalculateFrustumPlanes(mainCamera, frustumPlanes);

            foreach (var obj in objects)
            {
                // Frustum culling
                if (!IsInFrustum(obj.bounds))
                    continue;

                // Distance culling
                float distance = Vector3.Distance(mainCamera.transform.position, obj.transform.position);
                if (distance > GetMaxRenderDistance())
                    continue;

                // Occlusion culling (if enabled)
                if (occlusionCullingEnabled && IsOccluded(obj))
                    continue;

                visibleObjects.Add(obj);
            }

            return visibleObjects;
        }

        private bool IsInFrustum(Bounds bounds)
        {
            foreach (var plane in frustumPlanes)
            {
                if (GeometryUtility.TestPlanesAABB(new Plane[] { plane }, bounds) == false)
                    return false;
            }
            return true;
        }

        private bool IsOccluded(Renderer renderer)
        {
            // Simplified occlusion test
            // In a full implementation, this would use GPU occlusion queries
            int objectId = renderer.GetInstanceID();

            if (occlusionQueryResults.ContainsKey(objectId))
            {
                return occlusionQueryResults[objectId] < occlusionQueryThreshold;
            }

            // Assume visible if no data
            return false;
        }

        private float GetMaxRenderDistance()
        {
            // Adjust max render distance based on quality settings
            float baseDistance = 100f;
            return baseDistance * currentQuality;
        }

        #endregion

        #region LOD Management

        private List<Renderer> SelectLODs(List<Renderer> objects)
        {
            var result = new List<Renderer>();
            var cameraPosition = mainCamera.transform.position;

            foreach (var renderer in objects)
            {
                var lodObj = GetOrCreateLODObject(renderer.gameObject);
                float distance = Vector3.Distance(cameraPosition, renderer.transform.position);

                // Calculate optimal LOD level
                int optimalLOD = CalculateOptimalLOD(distance, lodObj.importance);

                // Apply smooth LOD transitions
                int newLOD = SmoothLODTransition(lodObj, optimalLOD);

                if (newLOD != lodObj.currentLOD)
                {
                    lodObj.currentLOD = newLOD;
                    lodObj.lastLODChange = Time.unscaledTime;
                    ApplyLODLevel(renderer.gameObject, newLOD);
                }

                result.Add(renderer);
            }

            return result;
        }

        private LODObject GetOrCreateLODObject(GameObject obj)
        {
            int instanceId = obj.GetInstanceID();

            if (!lodObjects.ContainsKey(instanceId))
            {
                lodObjects[instanceId] = CreateLODObject(obj);
            }

            return lodObjects[instanceId];
        }

        private LODObject CreateLODObject(GameObject obj)
        {
            var lodObj = new LODObject
            {
                gameObject = obj,
                currentLOD = 0,
                lastLODChange = Time.unscaledTime
            };

            // Set up LOD levels based on object type
            lodObj.lodLevels = GenerateLODLevels(obj);

            return lodObj;
        }

        private LODLevel[] GenerateLODLevels(GameObject obj)
        {
            // Generate default LOD levels
            return new LODLevel[]
            {
                new LODLevel { distance = 10f, meshIndex = 0, quality = 1.0f },
                new LODLevel { distance = 25f, meshIndex = 1, quality = 0.7f },
                new LODLevel { distance = 50f, meshIndex = 2, quality = 0.4f },
                new LODLevel { distance = 100f, meshIndex = 3, quality = 0.2f }
            };
        }

        private int CalculateOptimalLOD(float distance, float importance)
        {
            float adjustedDistance = distance / (importance * lodBias);

            var lodLevels = new float[] { 10f, 25f, 50f, 100f };

            for (int i = 0; i < lodLevels.Length; i++)
            {
                if (adjustedDistance <= lodLevels[i] * lodDistanceMultiplier[Math.Min(i, lodDistanceMultiplier.Length - 1)])
                {
                    return i;
                }
            }

            return lodLevels.Length - 1; // Lowest detail
        }

        private int SmoothLODTransition(LODObject lodObj, int targetLOD)
        {
            float timeSinceChange = Time.unscaledTime - lodObj.lastLODChange;
            float transitionSpeed = 2.0f;

            // Prevent rapid LOD switching
            if (timeSinceChange < (1.0f / transitionSpeed))
            {
                return lodObj.currentLOD;
            }

            // Allow one level change at a time for smooth transitions
            if (targetLOD > lodObj.currentLOD)
            {
                return lodObj.currentLOD + 1;
            }
            else if (targetLOD < lodObj.currentLOD)
            {
                return lodObj.currentLOD - 1;
            }
            else
            {
                return targetLOD;
            }
        }

        private void ApplyLODLevel(GameObject obj, int lodLevel)
        {
            // Apply LOD level to object
            var lodGroup = obj.GetComponent<LODGroup>();
            if (lodGroup != null)
            {
                // Use Unity's LODGroup if available
                lodGroup.ForceLOD(lodLevel);
            }
            else
            {
                // Manual LOD implementation
                ApplyManualLOD(obj, lodLevel);
            }
        }

        private void ApplyManualLOD(GameObject obj, int lodLevel)
        {
            // Simplified manual LOD implementation
            var renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                // Adjust material quality based on LOD level
                if (lodLevel >= 2)
                {
                    // Disable expensive rendering features for distant objects
                    var material = renderer.material;
                    if (material.HasProperty(\"_DetailAlbedoMap\"))
                        material.SetTexture(\"_DetailAlbedoMap\", null);
                }
            }
        }

        #endregion

        #region Draw Call Batching

        private List<RenderBatch> CreateBatches(List<Renderer> objects)
        {
            var batches = new List<RenderBatch>();
            var sortedObjects = SortForBatching(objects);

            RenderBatch currentBatch = null;

            foreach (var renderer in sortedObjects)
            {
                if (CanBatchWith(currentBatch, renderer))
                {
                    AddToBatch(currentBatch, renderer);
                }
                else
                {
                    if (currentBatch != null)
                    {
                        batches.Add(currentBatch);
                    }

                    currentBatch = CreateNewBatch(renderer);
                }

                // Prevent too many draw calls
                if (batches.Count >= maxDrawCallsPerFrame)
                {
                    break;
                }
            }

            if (currentBatch != null)
            {
                batches.Add(currentBatch);
            }

            return batches;
        }

        private List<Renderer> SortForBatching(List<Renderer> objects)
        {
            return objects.OrderBy(r => GetMaterialSortKey(r.material))
                         .ThenBy(r => GetMeshSortKey(r))
                         .ToList();
        }

        private string GetMaterialSortKey(Material material)
        {
            if (material == null) return \"null\";
            return $\"{material.shader.name}_{material.mainTexture?.GetInstanceID()}\";
        }

        private string GetMeshSortKey(Renderer renderer)
        {
            var meshFilter = renderer.GetComponent<MeshFilter>();
            if (meshFilter?.sharedMesh == null) return \"null\";
            return meshFilter.sharedMesh.GetInstanceID().ToString();
        }

        private bool CanBatchWith(RenderBatch batch, Renderer renderer)
        {
            if (batch == null) return false;
            if (batch.instanceCount >= batchSizeThreshold) return false;

            // Check material compatibility
            if (!AreMaterialsCompatible(batch.material, renderer.material))
                return false;

            // Check mesh compatibility
            var meshFilter = renderer.GetComponent<MeshFilter>();
            if (meshFilter?.sharedMesh != batch.mesh)
                return false;

            return true;
        }

        private bool AreMaterialsCompatible(Material mat1, Material mat2)
        {
            if (mat1 == null || mat2 == null) return false;
            if (mat1.shader != mat2.shader) return false;
            if (mat1.mainTexture != mat2.mainTexture) return false;

            return true;
        }

        private void AddToBatch(RenderBatch batch, Renderer renderer)
        {
            batch.instanceMatrices.Add(renderer.transform.localToWorldMatrix);

            // Add color if available
            var propertyBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(propertyBlock);

            if (propertyBlock.HasProperty(\"_Color\"))
            {
                batch.instanceColors.Add(propertyBlock.GetVector(\"_Color\"));
            }
            else
            {
                batch.instanceColors.Add(Vector4.one);
            }
        }

        private RenderBatch CreateNewBatch(Renderer renderer)
        {
            var batch = new RenderBatch
            {
                material = renderer.material
            };

            var meshFilter = renderer.GetComponent<MeshFilter>();
            if (meshFilter != null)
            {
                batch.mesh = meshFilter.sharedMesh;
            }

            AddToBatch(batch, renderer);
            return batch;
        }

        private List<RenderBatch> OptimizeBatches(List<RenderBatch> batches)
        {
            // Sort batches to minimize state changes
            return batches.OrderBy(b => GetBatchSortKey(b)).ToList();
        }

        private string GetBatchSortKey(RenderBatch batch)
        {
            return $\"{batch.material?.shader?.name ?? \"null\"}_{batch.material?.GetInstanceID() ?? 0}\";
        }

        #endregion

        #region Particle Optimization

        private void FindParticleSystems()
        {
            particleSystems.Clear();
            particleSystems.AddRange(FindObjectsOfType<ParticleSystem>());
        }

        private void OptimizeParticles()
        {
            var cameraPosition = mainCamera.transform.position;

            foreach (var system in particleSystems)
            {
                if (system == null || !system.gameObject.activeInHierarchy)
                    continue;

                float distance = Vector3.Distance(cameraPosition, system.transform.position);

                // Distance-based optimization
                OptimizeSystemByDistance(system, distance);

                // Performance-based optimization
                OptimizeSystemByPerformance(system);
            }
        }

        private void OptimizeSystemByDistance(ParticleSystem system, float distance)
        {
            var main = system.main;
            var emission = system.emission;

            // Calculate distance-based quality multiplier
            float distanceQuality = CalculateDistanceQuality(distance);

            // Adjust max particles
            int originalMaxParticles = main.maxParticles;
            main.maxParticles = Mathf.RoundToInt(originalMaxParticles * distanceQuality * currentQuality);

            // Adjust emission rate
            var rateOverTime = emission.rateOverTime;
            rateOverTime.constant *= distanceQuality;
            emission.rateOverTime = rateOverTime;

            // Simplify physics for distant particles
            if (distance > 50.0f)
            {
                var velocityOverLifetime = system.velocityOverLifetime;
                velocityOverLifetime.enabled = false;

                var collision = system.collision;
                collision.enabled = false;
            }
        }

        private float CalculateDistanceQuality(float distance)
        {
            if (distance < 10.0f) return 1.0f;
            else if (distance < 25.0f) return Mathf.Lerp(1.0f, 0.7f, (distance - 10.0f) / 15.0f);
            else if (distance < 50.0f) return Mathf.Lerp(0.7f, 0.3f, (distance - 25.0f) / 25.0f);
            else return 0.1f;
        }

        private void OptimizeSystemByPerformance(ParticleSystem system)
        {
            float currentFPS = 1.0f / Time.unscaledDeltaTime;
            float targetFPS = Application.targetFrameRate > 0 ? Application.targetFrameRate : 60f;

            var main = system.main;

            // If performance is suffering, reduce particle quality
            if (currentFPS < targetFPS * 0.9f)
            {
                // Reduce max particles
                main.maxParticles = Mathf.RoundToInt(main.maxParticles * 0.95f);
                main.maxParticles = Mathf.Max(main.maxParticles, 10);
            }
            else if (currentFPS > targetFPS * 1.05f)
            {
                // Can increase quality slightly
                main.maxParticles = Mathf.RoundToInt(main.maxParticles * 1.02f);
            }
        }

        #endregion

        #region Quality Management

        public void SetGlobalQuality(float quality)
        {
            currentQuality = Mathf.Clamp01(quality);
            UpdateLODBias(quality);
            UpdateParticleQuality(quality);
        }

        public void UpdateLODBias(float qualityLevel)
        {
            lodBias = Mathf.Lerp(0.5f, 1.5f, qualityLevel);
        }

        private void UpdateParticleQuality(float quality)
        {
            foreach (var system in particleSystems)
            {
                if (system != null)
                {
                    var main = system.main;

                    if (quality < 0.3f)
                    {
                        // Very low quality
                        main.maxParticles = Mathf.Min(main.maxParticles, 10);
                    }
                    else if (quality < 0.6f)
                    {
                        // Low quality
                        main.maxParticles = Mathf.Min(main.maxParticles, 50);
                    }
                    else if (quality < 0.8f)
                    {
                        // Medium quality
                        main.maxParticles = Mathf.Min(main.maxParticles, 200);
                    }
                    // High quality - no additional restrictions
                }
            }
        }

        #endregion

        #region Initialization

        private void InitializeOcclusionCulling()
        {
            // Check if platform supports occlusion culling
            occlusionCullingEnabled = SystemInfo.supportsComputeShaders;
        }

        #endregion

        #region Debug and Statistics

        private void OnGUI()
        {
            if (Application.isEditor)
            {
                GUI.Label(new Rect(10, 10, 200, 20), $\"Draw Calls: {currentDrawCalls}\");
                GUI.Label(new Rect(10, 30, 200, 20), $\"Culled Objects: {culledObjects}\");
                GUI.Label(new Rect(10, 50, 200, 20), $\"LOD Bias: {lodBias:F2}\");
                GUI.Label(new Rect(10, 70, 200, 20), $\"Quality: {currentQuality:F2}\");
            }
        }

        #endregion
    }

    // Performance hook implementation
    public class RenderingPerformanceHook : Adaptive.IPerformanceHook
    {
        private RenderingOptimizer optimizer;

        public RenderingPerformanceHook(RenderingOptimizer optimizer)
        {
            this.optimizer = optimizer;
        }

        public void OnQualityChanged(float oldLevel, float newLevel)
        {
            optimizer.SetGlobalQuality(newLevel);
        }

        public void OnFPSTargetChanged(int oldTarget, int newTarget)
        {
            // Adjust rendering settings based on FPS target
        }

        public void OnThermalStateChanged(Adaptive.ThermalState state)
        {
            // Adjust rendering based on thermal state
            switch (state)
            {
                case Adaptive.ThermalState.Heavy:
                    optimizer.UpdateLODBias(0.5f);
                    break;
                case Adaptive.ThermalState.Critical:
                    optimizer.UpdateLODBias(0.3f);
                    break;
                default:
                    optimizer.UpdateLODBias(1.0f);
                    break;
            }
        }

        public void OnBatteryStateChanged(float level)
        {
            // Adjust rendering based on battery level
            if (level < 0.2f)
            {
                optimizer.SetGlobalQuality(0.5f);
            }
        }
    }
}