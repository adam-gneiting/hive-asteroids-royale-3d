using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System;

namespace HiveAsteroids.Core
{
    /// <summary>
    /// High-performance object pooling system optimized for mobile
    /// Reduces garbage collection and improves memory management
    /// </summary>
    public class ObjectPoolManager : MonoBehaviour
    {
        [Header("Pool Configuration")]
        [SerializeField] private PoolConfig[] poolConfigs;
        [SerializeField] private int defaultPoolSize = 20;
        [SerializeField] private bool allowGrowth = true;
        [SerializeField] private int maxPoolSize = 100;
        
        [Header("Memory Management")]
        [SerializeField] private bool enableAutoCleanup = true;
        [SerializeField] private float cleanupInterval = 30f;
        [SerializeField] private float unusedThreshold = 60f;
        
        [Header("Performance Monitoring")]
        [SerializeField] private bool enableProfiling = false;
        [SerializeField] private bool logPoolStatistics = false;
        
        // Pool storage
        private Dictionary<string, ObjectPool> pools = new Dictionary<string, ObjectPool>();
        private Dictionary<GameObject, ObjectPool> objectToPool = new Dictionary<GameObject, ObjectPool>();
        
        // Statistics
        private Dictionary<string, PoolStatistics> statistics = new Dictionary<string, PoolStatistics>();
        
        // Cleanup coroutine
        private Coroutine cleanupCoroutine;
        
        [System.Serializable]
        public class PoolConfig
        {
            public string poolName;
            public GameObject prefab;
            public int initialSize = 10;
            public int maxSize = 50;
            public bool preWarm = true;
            public bool allowGrowth = true;
            public Transform parentTransform;
        }
        
        public class ObjectPool
        {
            public string name;
            public GameObject prefab;
            public Queue<GameObject> available = new Queue<GameObject>();
            public HashSet<GameObject> inUse = new HashSet<GameObject>();
            public int maxSize;
            public bool allowGrowth;
            public Transform parent;
            public float lastUsed;
            
            public int TotalCount => available.Count + inUse.Count;
            public int AvailableCount => available.Count;
            public int InUseCount => inUse.Count;
        }
        
        public struct PoolStatistics
        {
            public int totalCreated;
            public int totalDestroyed;
            public int peakUsage;
            public float averageUsage;
            public long totalRequestTime; // microseconds
            public int requestCount;
        }
        
        private static ObjectPoolManager instance;
        public static ObjectPoolManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<ObjectPoolManager>();
                    if (instance == null)
                    {
                        GameObject go = new GameObject("ObjectPoolManager");
                        instance = go.AddComponent<ObjectPoolManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return instance;
            }
        }
        
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                InitializePools();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            if (enableAutoCleanup)
            {
                cleanupCoroutine = StartCoroutine(AutoCleanupRoutine());
            }
        }
        
        private void InitializePools()
        {
            foreach (var config in poolConfigs)
            {
                CreatePool(config);
            }
        }
        
        public void CreatePool(PoolConfig config)
        {
            if (pools.ContainsKey(config.poolName))
            {
                Debug.LogWarning($"Pool '{config.poolName}' already exists!");
                return;
            }
            
            var pool = new ObjectPool
            {
                name = config.poolName,
                prefab = config.prefab,
                maxSize = config.maxSize,
                allowGrowth = config.allowGrowth,
                parent = config.parentTransform != null ? config.parentTransform : transform,
                lastUsed = Time.time
            };
            
            pools[config.poolName] = pool;
            statistics[config.poolName] = new PoolStatistics();
            
            if (config.preWarm)
            {
                PreWarmPool(config.poolName, config.initialSize);
            }
            
            Debug.Log($"Created pool '{config.poolName}' with {config.initialSize} pre-warmed objects");
        }
        
        public void PreWarmPool(string poolName, int count)
        {
            if (!pools.ContainsKey(poolName))
            {
                Debug.LogError($"Pool '{poolName}' does not exist!");
                return;
            }
            
            var pool = pools[poolName];
            
            for (int i = 0; i < count; i++)
            {
                if (pool.TotalCount >= pool.maxSize) break;
                
                GameObject obj = CreateNewObject(pool);
                obj.SetActive(false);
                pool.available.Enqueue(obj);
            }
        }
        
        public GameObject Spawn(string poolName, Vector3 position = default, Quaternion rotation = default)
        {
            var startTime = System.Diagnostics.Stopwatch.StartNew();
            
            if (!pools.ContainsKey(poolName))
            {
                Debug.LogError($"Pool '{poolName}' does not exist!");
                return null;
            }
            
            var pool = pools[poolName];
            pool.lastUsed = Time.time;
            
            GameObject obj = GetOrCreateObject(pool);
            
            if (obj != null)
            {
                // Setup object
                obj.transform.position = position;
                obj.transform.rotation = rotation;
                obj.SetActive(true);
                
                // Track usage
                pool.inUse.Add(obj);
                objectToPool[obj] = pool;
                
                // Update statistics
                UpdateStatistics(poolName, startTime.Elapsed.Ticks / 10); // Convert to microseconds
                
                // Notify poolable object
                var poolable = obj.GetComponent<IPoolable>();
                poolable?.OnSpawn();
            }
            
            return obj;
        }
        
        public GameObject Spawn(GameObject prefab, Vector3 position = default, Quaternion rotation = default)
        {
            string poolName = GetPoolNameForPrefab(prefab);
            if (poolName == null)
            {
                // Create temporary pool for this prefab
                poolName = prefab.name + "_AutoPool";
                CreatePool(new PoolConfig
                {
                    poolName = poolName,
                    prefab = prefab,
                    initialSize = defaultPoolSize,
                    maxSize = maxPoolSize,
                    allowGrowth = allowGrowth,
                    preWarm = false
                });
            }
            
            return Spawn(poolName, position, rotation);
        }
        
        public void Despawn(GameObject obj)
        {
            if (!objectToPool.ContainsKey(obj))
            {
                Debug.LogWarning($"Object {obj.name} is not from a pool!");
                return;
            }
            
            var pool = objectToPool[obj];
            
            // Notify poolable object
            var poolable = obj.GetComponent<IPoolable>();
            poolable?.OnDespawn();
            
            // Reset object
            obj.SetActive(false);
            obj.transform.SetParent(pool.parent);
            
            // Return to pool
            pool.inUse.Remove(obj);
            pool.available.Enqueue(obj);
            objectToPool.Remove(obj);
        }
        
        public void DespawnAfterDelay(GameObject obj, float delay)
        {
            StartCoroutine(DespawnDelayed(obj, delay));
        }
        
        private IEnumerator DespawnDelayed(GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            Despawn(obj);
        }
        
        private GameObject GetOrCreateObject(ObjectPool pool)
        {
            GameObject obj;
            
            if (pool.available.Count > 0)
            {
                obj = pool.available.Dequeue();
            }
            else if (pool.allowGrowth && pool.TotalCount < pool.maxSize)
            {
                obj = CreateNewObject(pool);
                
                var stats = statistics[pool.name];
                stats.totalCreated++;
                statistics[pool.name] = stats;
            }
            else
            {
                Debug.LogWarning($"Pool '{pool.name}' is at maximum capacity and growth is disabled!");
                return null;
            }
            
            return obj;
        }
        
        private GameObject CreateNewObject(ObjectPool pool)
        {
            GameObject obj = Instantiate(pool.prefab, pool.parent);
            obj.name = pool.prefab.name + "_Pooled";
            
            // Add poolable component if it doesn't exist
            if (obj.GetComponent<IPoolable>() == null)
            {
                obj.AddComponent<PoolableObject>();
            }
            
            return obj;
        }
        
        private void UpdateStatistics(string poolName, long requestTime)
        {
            if (!enableProfiling) return;
            
            var stats = statistics[poolName];
            var pool = pools[poolName];
            
            stats.requestCount++;
            stats.totalRequestTime += requestTime;
            stats.peakUsage = Mathf.Max(stats.peakUsage, pool.InUseCount);
            stats.averageUsage = (stats.averageUsage * (stats.requestCount - 1) + pool.InUseCount) / stats.requestCount;
            
            statistics[poolName] = stats;
        }
        
        private string GetPoolNameForPrefab(GameObject prefab)
        {
            foreach (var kvp in pools)
            {
                if (kvp.Value.prefab == prefab)
                {
                    return kvp.Key;
                }
            }
            return null;
        }
        
        private IEnumerator AutoCleanupRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(cleanupInterval);
                PerformCleanup();
            }
        }
        
        private void PerformCleanup()
        {
            float currentTime = Time.time;
            
            foreach (var kvp in pools)
            {
                var pool = kvp.Value;
                
                // Skip recently used pools
                if (currentTime - pool.lastUsed < unusedThreshold)
                    continue;
                
                // Remove excess objects
                int targetSize = Mathf.Max(1, pool.TotalCount / 2);
                int toRemove = pool.available.Count - targetSize;
                
                for (int i = 0; i < toRemove; i++)
                {
                    if (pool.available.Count == 0) break;
                    
                    GameObject obj = pool.available.Dequeue();
                    Destroy(obj);
                    
                    var stats = statistics[kvp.Key];
                    stats.totalDestroyed++;
                    statistics[kvp.Key] = stats;
                }
                
                if (toRemove > 0)
                {
                    Debug.Log($"Cleaned up {toRemove} objects from pool '{kvp.Key}'");
                }
            }
        }
        
        public void ClearPool(string poolName)
        {
            if (!pools.ContainsKey(poolName))
            {
                Debug.LogError($"Pool '{poolName}' does not exist!");
                return;
            }
            
            var pool = pools[poolName];
            
            // Despawn all in-use objects
            var inUseObjects = new List<GameObject>(pool.inUse);
            foreach (var obj in inUseObjects)
            {
                Despawn(obj);
            }
            
            // Destroy all available objects
            while (pool.available.Count > 0)
            {
                GameObject obj = pool.available.Dequeue();
                Destroy(obj);
            }
            
            Debug.Log($"Cleared pool '{poolName}'");
        }
        
        public void ClearAllPools()
        {
            foreach (var poolName in new List<string>(pools.Keys))
            {
                ClearPool(poolName);
            }
        }
        
        public PoolStatistics GetPoolStatistics(string poolName)
        {
            return statistics.ContainsKey(poolName) ? statistics[poolName] : default;
        }
        
        public ObjectPool GetPoolInfo(string poolName)
        {
            return pools.ContainsKey(poolName) ? pools[poolName] : null;
        }
        
        [ContextMenu("Log Pool Statistics")]
        public void LogPoolStatistics()
        {
            if (!logPoolStatistics) return;
            
            Debug.Log("=== Object Pool Statistics ===");
            
            foreach (var kvp in pools)
            {
                var pool = kvp.Value;
                var stats = statistics[kvp.Key];
                
                Debug.Log($"Pool '{kvp.Key}':\n" +
                         $"  Available: {pool.AvailableCount}, In Use: {pool.InUseCount}, Total: {pool.TotalCount}\n" +
                         $"  Created: {stats.totalCreated}, Destroyed: {stats.totalDestroyed}\n" +
                         $"  Peak Usage: {stats.peakUsage}, Average Usage: {stats.averageUsage:F1}\n" +
                         $"  Average Request Time: {(stats.requestCount > 0 ? stats.totalRequestTime / stats.requestCount : 0)} μs");
            }
        }
        
        private void OnDestroy()
        {
            if (cleanupCoroutine != null)
            {
                StopCoroutine(cleanupCoroutine);
            }
        }
    }
    
    /// <summary>
    /// Interface for objects that need pool lifecycle notifications
    /// </summary>
    public interface IPoolable
    {
        void OnSpawn();
        void OnDespawn();
    }
    
    /// <summary>
    /// Default poolable component for objects without custom pooling logic
    /// </summary>
    public class PoolableObject : MonoBehaviour, IPoolable
    {
        public virtual void OnSpawn()
        {
            // Override in derived classes for custom spawn behavior
        }
        
        public virtual void OnDespawn()
        {
            // Override in derived classes for custom despawn behavior
            // Reset any runtime state here
        }
    }
}