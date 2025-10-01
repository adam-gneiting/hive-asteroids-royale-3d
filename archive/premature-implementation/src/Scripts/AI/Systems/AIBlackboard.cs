using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.AI.Systems
{
    /// <summary>
    /// AI Blackboard system for shared knowledge and communication between AI components
    /// Provides centralized data storage and retrieval for AI decision-making
    /// </summary>
    public class AIBlackboard : MonoBehaviour
    {
        [Header("Blackboard Configuration")]
        [SerializeField] private bool enablePersistence = true;
        [SerializeField] private float dataExpirationTime = 30f;
        [SerializeField] private int maxEntries = 1000;
        [SerializeField] private bool enableCompression = true;

        // Core data storage
        private readonly Dictionary<string, BlackboardEntry> data = new Dictionary<string, BlackboardEntry>();
        private readonly Dictionary<string, List<Action<object>>> subscribers = new Dictionary<string, List<Action<object>>>();

        // Performance optimization
        private readonly Queue<string> expirationQueue = new Queue<string>();
        private float lastCleanupTime = 0f;
        private const float CLEANUP_INTERVAL = 5f;

        [Serializable]
        public struct BlackboardEntry
        {
            public object value;
            public Type valueType;
            public float timestamp;
            public float expirationTime;
            public bool isPersistent;
            public int priority;
            public string source;
        }

        public enum BlackboardKey
        {
            // Agent State
            Position,
            Velocity,
            Health,
            Ammo,
            Shield,
            CurrentTarget,
            LastKnownTargetPosition,

            // Environmental Data
            NearbyEnemies,
            NearbyAllies,
            NearbyPowerUps,
            ThreatLevel,
            SafeZones,

            // Combat Data
            WeaponCooldown,
            LastShotTime,
            HitAccuracy,
            DamageDealt,
            DamageTaken,

            // Behavioral Data
            CurrentState,
            PreviousState,
            StateChangeTime,
            DecisionConfidence,

            // Learning Data
            LearningProgress,
            SuccessfulPatterns,
            FailedAttempts,
            AdaptationScore,

            // Performance Data
            LODLevel,
            UpdateFrequency,
            ProcessingBudget,

            // Network Data
            NetworkLatency,
            PacketLoss,
            ClientPrediction,

            // Mission Data
            Objectives,
            ObjectiveProgress,
            MissionTime,
            Score
        }

        private void Update()
        {
            if (Time.time - lastCleanupTime >= CLEANUP_INTERVAL)
            {
                CleanupExpiredEntries();
                lastCleanupTime = Time.time;
            }
        }

        /// <summary>
        /// Set a value in the blackboard with automatic type detection
        /// </summary>
        public void SetValue<T>(string key, T value, float expirationTime = -1f, bool isPersistent = false, int priority = 0, string source = "")
        {
            var entry = new BlackboardEntry
            {
                value = value,
                valueType = typeof(T),
                timestamp = Time.time,
                expirationTime = expirationTime > 0 ? expirationTime : dataExpirationTime,
                isPersistent = isPersistent,
                priority = priority,
                source = source
            };

            data[key] = entry;

            // Queue for expiration if not persistent
            if (!isPersistent && expirationTime > 0)
            {
                expirationQueue.Enqueue(key);
            }

            // Notify subscribers
            NotifySubscribers(key, value);

            // Manage memory usage
            if (data.Count > maxEntries)
            {
                RemoveLowestPriorityEntries();
            }
        }

        /// <summary>
        /// Set value using blackboard key enum
        /// </summary>
        public void SetValue<T>(BlackboardKey key, T value, float expirationTime = -1f, bool isPersistent = false, int priority = 0, string source = "")
        {
            SetValue(key.ToString(), value, expirationTime, isPersistent, priority, source);
        }

        /// <summary>
        /// Get a value from the blackboard with type safety
        /// </summary>
        public T GetValue<T>(string key, T defaultValue = default(T))
        {
            if (data.ContainsKey(key))
            {
                var entry = data[key];

                // Check expiration
                if (!entry.isPersistent && Time.time - entry.timestamp > entry.expirationTime)
                {
                    data.Remove(key);
                    return defaultValue;
                }

                // Type safety check
                if (entry.valueType == typeof(T))
                {
                    return (T)entry.value;
                }
                else
                {
                    Debug.LogWarning($"Type mismatch for blackboard key '{key}'. Expected {typeof(T)}, got {entry.valueType}");
                    return defaultValue;
                }
            }

            return defaultValue;
        }

        /// <summary>
        /// Get value using blackboard key enum
        /// </summary>
        public T GetValue<T>(BlackboardKey key, T defaultValue = default(T))
        {
            return GetValue(key.ToString(), defaultValue);
        }

        /// <summary>
        /// Convenience methods for common data types
        /// </summary>
        public void SetFloat(string key, float value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public float GetFloat(string key, float defaultValue = 0f)
        {
            return GetValue(key, defaultValue);
        }

        public void SetInt(string key, int value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public int GetInt(string key, int defaultValue = 0)
        {
            return GetValue(key, defaultValue);
        }

        public void SetBool(string key, bool value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public bool GetBool(string key, bool defaultValue = false)
        {
            return GetValue(key, defaultValue);
        }

        public void SetVector3(string key, Vector3 value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public Vector3 GetVector3(string key, Vector3 defaultValue = default(Vector3))
        {
            return GetValue(key, defaultValue);
        }

        public void SetGameObject(string key, GameObject value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public GameObject GetGameObject(string key, GameObject defaultValue = null)
        {
            return GetValue(key, defaultValue);
        }

        public void SetString(string key, string value, float expiration = -1f, bool persistent = false)
        {
            SetValue(key, value, expiration, persistent);
        }

        public string GetString(string key, string defaultValue = "")
        {
            return GetValue(key, defaultValue);
        }

        /// <summary>
        /// Subscribe to value changes for specific keys
        /// </summary>
        public void Subscribe(string key, Action<object> callback)
        {
            if (!subscribers.ContainsKey(key))
            {
                subscribers[key] = new List<Action<object>>();
            }

            subscribers[key].Add(callback);
        }

        /// <summary>
        /// Unsubscribe from value changes
        /// </summary>
        public void Unsubscribe(string key, Action<object> callback)
        {
            if (subscribers.ContainsKey(key))
            {
                subscribers[key].Remove(callback);

                if (subscribers[key].Count == 0)
                {
                    subscribers.Remove(key);
                }
            }
        }

        /// <summary>
        /// Check if a key exists in the blackboard
        /// </summary>
        public bool HasKey(string key)
        {
            if (!data.ContainsKey(key))
                return false;

            var entry = data[key];

            // Check if expired
            if (!entry.isPersistent && Time.time - entry.timestamp > entry.expirationTime)
            {
                data.Remove(key);
                return false;
            }

            return true;
        }

        /// <summary>
        /// Remove a key from the blackboard
        /// </summary>
        public void RemoveKey(string key)
        {
            data.Remove(key);
        }

        /// <summary>
        /// Clear all non-persistent data
        /// </summary>
        public void ClearNonPersistent()
        {
            var keysToRemove = new List<string>();

            foreach (var kvp in data)
            {
                if (!kvp.Value.isPersistent)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                data.Remove(key);
            }
        }

        /// <summary>
        /// Clear all data
        /// </summary>
        public void ClearAll()
        {
            data.Clear();
            expirationQueue.Clear();
        }

        /// <summary>
        /// Get all keys matching a pattern
        /// </summary>
        public List<string> GetKeysMatchingPattern(string pattern)
        {
            var matchingKeys = new List<string>();

            foreach (var key in data.Keys)
            {
                if (key.Contains(pattern))
                {
                    matchingKeys.Add(key);
                }
            }

            return matchingKeys;
        }

        /// <summary>
        /// Get blackboard statistics
        /// </summary>
        public BlackboardStats GetStats()
        {
            int persistentCount = 0;
            int temporaryCount = 0;
            int expiredCount = 0;

            foreach (var entry in data.Values)
            {
                if (entry.isPersistent)
                {
                    persistentCount++;
                }
                else
                {
                    if (Time.time - entry.timestamp > entry.expirationTime)
                    {
                        expiredCount++;
                    }
                    else
                    {
                        temporaryCount++;
                    }
                }
            }

            return new BlackboardStats
            {
                totalEntries = data.Count,
                persistentEntries = persistentCount,
                temporaryEntries = temporaryCount,
                expiredEntries = expiredCount,
                subscriberCount = subscribers.Count,
                memoryUsageKB = EstimateMemoryUsage()
            };
        }

        /// <summary>
        /// Copy data to another blackboard
        /// </summary>
        public void CopyTo(AIBlackboard targetBlackboard, bool copyPersistentOnly = false)
        {
            foreach (var kvp in data)
            {
                var entry = kvp.Value;

                if (copyPersistentOnly && !entry.isPersistent)
                    continue;

                if (!entry.isPersistent && Time.time - entry.timestamp > entry.expirationTime)
                    continue;

                targetBlackboard.data[kvp.Key] = entry;
            }
        }

        /// <summary>
        /// Merge data from another blackboard
        /// </summary>
        public void MergeFrom(AIBlackboard sourceBlackboard, bool overwriteExisting = false)
        {
            foreach (var kvp in sourceBlackboard.data)
            {
                var entry = kvp.Value;

                // Skip expired entries
                if (!entry.isPersistent && Time.time - entry.timestamp > entry.expirationTime)
                    continue;

                // Check if we should overwrite
                if (data.ContainsKey(kvp.Key) && !overwriteExisting)
                {
                    // Keep higher priority entry
                    if (data[kvp.Key].priority >= entry.priority)
                        continue;
                }

                data[kvp.Key] = entry;
            }
        }

        /// <summary>
        /// Serialize blackboard data for network transmission
        /// </summary>
        public byte[] SerializeForNetwork()
        {
            // Implementation would serialize only necessary data for network transmission
            // This is a placeholder for the actual serialization logic
            return new byte[0];
        }

        /// <summary>
        /// Deserialize blackboard data from network
        /// </summary>
        public void DeserializeFromNetwork(byte[] data)
        {
            // Implementation would deserialize network data
            // This is a placeholder for the actual deserialization logic
        }

        /// <summary>
        /// Clean up expired entries
        /// </summary>
        private void CleanupExpiredEntries()
        {
            var keysToRemove = new List<string>();

            foreach (var kvp in data)
            {
                var entry = kvp.Value;

                if (!entry.isPersistent && Time.time - entry.timestamp > entry.expirationTime)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                data.Remove(key);
            }
        }

        /// <summary>
        /// Remove lowest priority entries when memory limit is reached
        /// </summary>
        private void RemoveLowestPriorityEntries()
        {
            var entriesByPriority = new List<KeyValuePair<string, BlackboardEntry>>();

            foreach (var kvp in data)
            {
                if (!kvp.Value.isPersistent)
                {
                    entriesByPriority.Add(kvp);
                }
            }

            // Sort by priority (lowest first)
            entriesByPriority.Sort((a, b) => a.Value.priority.CompareTo(b.Value.priority));

            // Remove lowest priority entries until we're under the limit
            int entriesToRemove = data.Count - maxEntries + 100; // Remove extra to avoid frequent cleanup

            for (int i = 0; i < entriesToRemove && i < entriesByPriority.Count; i++)
            {
                data.Remove(entriesByPriority[i].Key);
            }
        }

        /// <summary>
        /// Notify subscribers of value changes
        /// </summary>
        private void NotifySubscribers(string key, object value)
        {
            if (subscribers.ContainsKey(key))
            {
                foreach (var callback in subscribers[key])
                {
                    try
                    {
                        callback?.Invoke(value);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Error in blackboard subscriber for key '{key}': {e.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// Estimate memory usage in KB
        /// </summary>
        private float EstimateMemoryUsage()
        {
            float totalSize = 0f;

            foreach (var entry in data.Values)
            {
                // Rough estimation based on common types
                if (entry.valueType == typeof(float) || entry.valueType == typeof(int) || entry.valueType == typeof(bool))
                {
                    totalSize += 4f; // 4 bytes
                }
                else if (entry.valueType == typeof(Vector3))
                {
                    totalSize += 12f; // 12 bytes
                }
                else if (entry.valueType == typeof(string))
                {
                    totalSize += ((string)entry.value).Length * 2f; // Rough string size
                }
                else
                {
                    totalSize += 8f; // Reference size
                }
            }

            return totalSize / 1024f; // Convert to KB
        }

        [Serializable]
        public struct BlackboardStats
        {
            public int totalEntries;
            public int persistentEntries;
            public int temporaryEntries;
            public int expiredEntries;
            public int subscriberCount;
            public float memoryUsageKB;
        }
    }
}