using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace HiveAsteroidsRoyale.Performance.Resource
{
    public enum MemoryPressure
    {
        Normal,
        Warning,
        Critical
    }

    public class MemoryBudget
    {
        public string category;
        public long maxSize;
        public long currentSize;
        public int priority;
    }

    public class AssetRequest
    {
        public string assetId;
        public int priority;
        public float distanceToPlayer;
        public int lodLevel;
        public float timestamp;
    }

    public class StreamingZone
    {
        public Vector3 center;
        public float radius;
        public List<string> assets;
        public int priority;
    }

    public class TextureEntry
    {
        public Texture2D originalTexture;
        public Dictionary<float, Texture2D> scaledVersions = new Dictionary<float, Texture2D>();
        public float lastAccessTime;
        public long memoryUsage;
        public int priority;
    }

    public interface IPoolable
    {
        void OnPoolGet();
        void OnPoolReturn();
        void OnPoolDestroy();
    }

    public class ObjectPool<T> where T : Component, IPoolable
    {
        private readonly Stack<T> inactive = new Stack<T>();
        private readonly HashSet<T> active = new HashSet<T>();
        private readonly Func<T> factory;
        private readonly int capacity;

        public int ActiveCount => active.Count;
        public int InactiveCount => inactive.Count;

        public ObjectPool(Func<T> factory, int capacity)
        {
            this.factory = factory;
            this.capacity = capacity;
        }

        public T Get()
        {
            T obj;

            if (inactive.Count > 0)
            {
                obj = inactive.Pop();
            }
            else if (active.Count < capacity)
            {
                obj = factory();
            }
            else
            {
                // Pool exhausted, reuse oldest active object
                obj = active.First();
                Return(obj);
                obj = Get(); // Recursive call
            }

            active.Add(obj);
            obj.OnPoolGet();
            return obj;
        }

        public void Return(T obj)
        {
            if (active.Remove(obj))
            {
                obj.OnPoolReturn();
                inactive.Push(obj);
            }
        }

        public void Clear()
        {
            foreach (var obj in active.ToList())
            {
                obj.OnPoolDestroy();
                if (obj != null)
                    UnityEngine.Object.Destroy(obj.gameObject);
            }

            foreach (var obj in inactive)
            {
                obj.OnPoolDestroy();
                if (obj != null)
                    UnityEngine.Object.Destroy(obj.gameObject);
            }

            active.Clear();
            inactive.Clear();
        }
    }

    public class AdvancedResourceManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private float memoryWarningThreshold = 0.8f;
        [SerializeField] private float memoryCriticalThreshold = 0.9f;
        [SerializeField] private long gcPressureThreshold = 50 * 1024 * 1024; // 50MB
        [SerializeField] private long assetCacheSize = 256 * 1024 * 1024; // 256MB
        [SerializeField] private long texturePoolSize = 128 * 1024 * 1024; // 128MB

        private Dictionary<string, MemoryBudget> memoryBudgets;
        private Queue<AssetRequest> streamingQueue;
        private Dictionary<string, UnityEngine.Object> loadedAssets;
        private List<StreamingZone> streamingZones;
        private ConcurrentDictionary<string, Task> loadingTasks;
        private Dictionary<string, TextureEntry> textureCache;
        private Dictionary<string, object> objectPools;

        private Vector3 playerPosition = Vector3.zero;
        private long currentCacheSize = 0;
        private long maxCacheSize;

        public event Action<MemoryPressure> OnMemoryPressureChanged;

        private void Awake()
        {
            InitializeMemoryBudgets();
            InitializeAssetStreaming();
            InitializeObjectPools();
            InitializeTextureManager();
        }

        private void Start()
        {
            InvokeRepeating(nameof(UpdateMemoryPressure), 1f, 1f);
            InvokeRepeating(nameof(ProcessStreamingQueue), 0f, 0.1f);
            InvokeRepeating(nameof(CleanupDistantAssets), 5f, 5f);
        }

        private void Update()
        {
            UpdatePlayerPosition();
            UpdateStreamingZones();
        }

        #region Memory Management

        private void InitializeMemoryBudgets()
        {
            long totalMemory = GC.GetTotalMemory(false);
            memoryBudgets = CalculateMemoryBudgets(totalMemory);
        }

        private Dictionary<string, MemoryBudget> CalculateMemoryBudgets(long totalMemory)
        {
            var budgets = new Dictionary<string, MemoryBudget>();

            // Base allocations as percentage of total memory
            budgets[\"Textures\"] = new MemoryBudget { category = \"Textures\", maxSize = (long)(totalMemory * 0.35f), priority = 1 };
            budgets[\"Meshes\"] = new MemoryBudget { category = \"Meshes\", maxSize = (long)(totalMemory * 0.20f), priority = 2 };
            budgets[\"Audio\"] = new MemoryBudget { category = \"Audio\", maxSize = (long)(totalMemory * 0.15f), priority = 3 };
            budgets[\"Scripts\"] = new MemoryBudget { category = \"Scripts\", maxSize = (long)(totalMemory * 0.10f), priority = 4 };
            budgets[\"UI\"] = new MemoryBudget { category = \"UI\", maxSize = (long)(totalMemory * 0.08f), priority = 5 };
            budgets[\"Effects\"] = new MemoryBudget { category = \"Effects\", maxSize = (long)(totalMemory * 0.07f), priority = 6 };
            budgets[\"System\"] = new MemoryBudget { category = \"System\", maxSize = (long)(totalMemory * 0.05f), priority = 7 };

            return budgets;
        }

        private void UpdateMemoryPressure()
        {
            long currentMemory = GC.GetTotalMemory(false);
            long totalMemory = memoryBudgets.Values.Sum(b => b.maxSize);
            float memoryPressure = (float)currentMemory / totalMemory;

            MemoryPressure pressure;
            if (memoryPressure > memoryCriticalThreshold)
                pressure = MemoryPressure.Critical;
            else if (memoryPressure > memoryWarningThreshold)
                pressure = MemoryPressure.Warning;
            else
                pressure = MemoryPressure.Normal;

            OnMemoryPressureChanged?.Invoke(pressure);

            if (pressure == MemoryPressure.Critical)
            {
                ExecuteEmergencyCleanup();
            }
            else if (pressure == MemoryPressure.Warning)
            {
                ExecutePreventiveCleanup();
            }
        }

        private void ExecuteEmergencyCleanup()
        {
            // Aggressive cleanup
            Resources.UnloadUnusedAssets();
            GC.Collect();
            CleanupTextureCache(0.5f); // Remove 50% of cached textures
            CleanupAssetCache(0.7f);   // Remove 70% of cached assets
        }

        private void ExecutePreventiveCleanup()
        {
            // Gentle cleanup
            CleanupTextureCache(0.2f); // Remove 20% of cached textures
            CleanupAssetCache(0.3f);   // Remove 30% of cached assets
        }

        #endregion

        #region Asset Streaming

        private void InitializeAssetStreaming()
        {
            streamingQueue = new Queue<AssetRequest>();
            loadedAssets = new Dictionary<string, UnityEngine.Object>();
            streamingZones = new List<StreamingZone>();
            loadingTasks = new ConcurrentDictionary<string, Task>();
            maxCacheSize = assetCacheSize;

            CreateStreamingZones();
        }

        private void CreateStreamingZones()
        {
            // Create streaming zones around key areas
            // This would be populated based on level design
            streamingZones.Add(new StreamingZone
            {
                center = Vector3.zero,
                radius = 50f,
                assets = new List<string> { \"core_asteroids\", \"core_effects\" },
                priority = 10
            });
        }

        public T RequestAsset<T>(string assetId, int priority, Vector3 position) where T : UnityEngine.Object
        {
            // Check if already loaded
            if (loadedAssets.ContainsKey(assetId))
            {
                var asset = loadedAssets[assetId] as T;
                if (asset != null)
                    return asset;
            }

            // Check if currently loading
            if (loadingTasks.ContainsKey(assetId))
                return null; // Still loading

            // Add to streaming queue
            var request = new AssetRequest
            {
                assetId = assetId,
                priority = priority,
                distanceToPlayer = Vector3.Distance(playerPosition, position),
                lodLevel = CalculateLODLevel(Vector3.Distance(playerPosition, position)),
                timestamp = Time.unscaledTime
            };

            streamingQueue.Enqueue(request);
            return null;
        }

        private void ProcessStreamingQueue()
        {
            int processedCount = 0;
            int maxProcessPerFrame = 5;

            while (streamingQueue.Count > 0 && processedCount < maxProcessPerFrame && CanLoadMoreAssets())
            {
                var request = streamingQueue.Dequeue();
                var task = LoadAssetAsync(request);
                loadingTasks[request.assetId] = task;
                processedCount++;
            }
        }

        private async Task LoadAssetAsync(AssetRequest request)
        {
            try
            {
                var resourceRequest = Resources.LoadAsync(request.assetId);
                while (!resourceRequest.isDone)
                {
                    await Task.Yield();
                }

                var asset = resourceRequest.asset;
                if (asset != null)
                {
                    OptimizeAssetForDistance(asset, request.distanceToPlayer);
                    loadedAssets[request.assetId] = asset;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($\"Failed to load asset: {request.assetId} - {ex.Message}\");
            }
            finally
            {
                loadingTasks.TryRemove(request.assetId, out _);
            }
        }

        private void OptimizeAssetForDistance(UnityEngine.Object asset, float distance)
        {
            // Apply distance-based optimizations
            if (asset is Texture2D texture)
            {
                float scaleFactor = CalculateOptimalScaleFactor(distance, 1.0f);
                if (scaleFactor < 1.0f)
                {
                    // Would implement texture scaling here
                }
            }
        }

        private int CalculateLODLevel(float distance)
        {
            if (distance < 10f) return 0;      // High detail
            else if (distance < 25f) return 1; // Medium detail
            else if (distance < 50f) return 2; // Low detail
            else return 3;                     // Minimal detail
        }

        private bool CanLoadMoreAssets()
        {
            return currentCacheSize < maxCacheSize && loadingTasks.Count < 10;
        }

        private void CleanupDistantAssets()
        {
            var assetsToRemove = new List<string>();

            foreach (var kvp in loadedAssets)
            {
                // Remove assets that are far from player and not recently used
                // Implementation would check distance and usage time
                bool shouldRemove = false; // Placeholder logic

                if (shouldRemove)
                    assetsToRemove.Add(kvp.Key);
            }

            foreach (var assetId in assetsToRemove)
            {
                if (loadedAssets.ContainsKey(assetId))
                {
                    Resources.UnloadAsset(loadedAssets[assetId]);
                    loadedAssets.Remove(assetId);
                }
            }
        }

        private void CleanupAssetCache(float percentage)
        {
            int removeCount = Mathf.RoundToInt(loadedAssets.Count * percentage);
            var assetsToRemove = loadedAssets.Keys.Take(removeCount).ToList();

            foreach (var assetId in assetsToRemove)
            {
                if (loadedAssets.ContainsKey(assetId))
                {
                    Resources.UnloadAsset(loadedAssets[assetId]);
                    loadedAssets.Remove(assetId);
                }
            }
        }

        #endregion

        #region Object Pooling

        private void InitializeObjectPools()
        {
            objectPools = new Dictionary<string, object>();

            // Initialize common pools
            // These would be set up based on game object types
        }

        public ObjectPool<T> GetPool<T>(string poolName, Func<T> factory, int capacity) where T : Component, IPoolable
        {
            if (!objectPools.ContainsKey(poolName))
            {
                objectPools[poolName] = new ObjectPool<T>(factory, capacity);
            }

            return objectPools[poolName] as ObjectPool<T>;
        }

        #endregion

        #region Texture Management

        private void InitializeTextureManager()
        {
            textureCache = new Dictionary<string, TextureEntry>();
            maxCacheSize = texturePoolSize;
        }

        public Texture2D GetTexture(string textureId, float scaleFactor = 1.0f)
        {
            if (!textureCache.ContainsKey(textureId))
            {
                var entry = LoadTextureEntry(textureId);
                if (entry != null)
                    textureCache[textureId] = entry;
                else
                    return null;
            }

            var textureEntry = textureCache[textureId];
            textureEntry.lastAccessTime = Time.unscaledTime;

            // Check if scaled version exists
            if (textureEntry.scaledVersions.ContainsKey(scaleFactor))
            {
                return textureEntry.scaledVersions[scaleFactor];
            }

            // Generate scaled version
            if (Mathf.Approximately(scaleFactor, 1.0f))
            {
                return textureEntry.originalTexture;
            }
            else
            {
                var scaledTexture = CreateScaledTexture(textureEntry.originalTexture, scaleFactor);
                textureEntry.scaledVersions[scaleFactor] = scaledTexture;
                currentCacheSize += GetTextureMemorySize(scaledTexture);

                // Check memory pressure
                if (currentCacheSize > maxCacheSize)
                {
                    CleanupTextureCache(0.3f);
                }

                return scaledTexture;
            }
        }

        private TextureEntry LoadTextureEntry(string textureId)
        {
            var texture = Resources.Load<Texture2D>(textureId);
            if (texture == null) return null;

            return new TextureEntry
            {
                originalTexture = texture,
                lastAccessTime = Time.unscaledTime,
                memoryUsage = GetTextureMemorySize(texture),
                priority = 1
            };
        }

        private Texture2D CreateScaledTexture(Texture2D original, float scaleFactor)
        {
            int newWidth = Mathf.RoundToInt(original.width * scaleFactor);
            int newHeight = Mathf.RoundToInt(original.height * scaleFactor);

            // Create new texture with scaled dimensions
            var scaledTexture = new Texture2D(newWidth, newHeight, original.format, false);

            // Simple scaling implementation (would use more sophisticated filtering in production)
            var originalPixels = original.GetPixels();
            var scaledPixels = new Color[newWidth * newHeight];

            for (int y = 0; y < newHeight; y++)
            {
                for (int x = 0; x < newWidth; x++)
                {
                    float originalX = (float)x / newWidth * original.width;
                    float originalY = (float)y / newHeight * original.height;

                    int pixelIndex = Mathf.FloorToInt(originalY) * original.width + Mathf.FloorToInt(originalX);
                    if (pixelIndex < originalPixels.Length)
                    {
                        scaledPixels[y * newWidth + x] = originalPixels[pixelIndex];
                    }
                }
            }

            scaledTexture.SetPixels(scaledPixels);
            scaledTexture.Apply();

            return scaledTexture;
        }

        private float CalculateOptimalScaleFactor(float distance, float quality)
        {
            float distanceScale = Mathf.Clamp(10.0f / distance, 0.25f, 1.0f);
            float qualityScale = quality;

            float rawScale = distanceScale * qualityScale;

            // Round to common scale factors for better caching
            if (rawScale >= 0.9f) return 1.0f;
            else if (rawScale >= 0.7f) return 0.75f;
            else if (rawScale >= 0.45f) return 0.5f;
            else return 0.25f;
        }

        private void CleanupTextureCache(float percentage)
        {
            // Sort by last access time and priority
            var entries = textureCache.Values
                .OrderBy(e => e.priority)
                .ThenBy(e => e.lastAccessTime)
                .ToList();

            int removeCount = Mathf.RoundToInt(entries.Count * percentage);
            long freedMemory = 0;

            for (int i = 0; i < removeCount && i < entries.Count; i++)
            {
                var entry = entries[i];

                // Remove scaled versions first
                foreach (var scaledVersion in entry.scaledVersions.ToList())
                {
                    if (!Mathf.Approximately(scaledVersion.Key, 1.0f))
                    {
                        freedMemory += GetTextureMemorySize(scaledVersion.Value);
                        DestroyImmediate(scaledVersion.Value);
                        entry.scaledVersions.Remove(scaledVersion.Key);
                    }
                }
            }

            currentCacheSize -= freedMemory;
        }

        private long GetTextureMemorySize(Texture2D texture)
        {
            if (texture == null) return 0;
            return texture.width * texture.height * 4; // Assuming RGBA32 format
        }

        #endregion

        #region Utility Methods

        private void UpdatePlayerPosition()
        {
            // Update player position for distance calculations
            var player = GameObject.FindGameObjectWithTag(\"Player\");
            if (player != null)
            {
                playerPosition = player.transform.position;
            }
        }

        private void UpdateStreamingZones()
        {
            // Update streaming zones based on player movement
            foreach (var zone in streamingZones)
            {
                float distance = Vector3.Distance(playerPosition, zone.center);
                if (distance < zone.radius)
                {
                    // Player is in zone, prioritize assets
                    foreach (var assetId in zone.assets)
                    {
                        RequestAsset<UnityEngine.Object>(assetId, zone.priority, zone.center);
                    }
                }
            }
        }

        #endregion

        private void OnDestroy()
        {
            // Cleanup all pools
            foreach (var pool in objectPools.Values)
            {
                if (pool is ObjectPool<Component> componentPool)
                {
                    componentPool.Clear();
                }
            }

            // Cleanup texture cache
            foreach (var entry in textureCache.Values)
            {
                foreach (var scaledTexture in entry.scaledVersions.Values)
                {
                    if (scaledTexture != null)
                        DestroyImmediate(scaledTexture);
                }
            }
        }
    }
}