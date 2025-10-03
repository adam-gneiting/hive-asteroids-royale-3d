using System;
using System.Collections.Generic;

namespace HiveAsteroids
{
    /// <summary>
    /// Interface for objects that can be pooled
    /// Implement this interface to enable zero-overhead active state management
    /// </summary>
    public interface IPoolable
    {
        bool Active { get; set; }
    }

    /// <summary>
    /// ObjectPool - Memory-Efficient Object Reuse System
    /// Week 1 Day 3 - TDD Implementation (C# Port from JavaScript)
    ///
    /// Provides object pooling to reduce garbage collection and improve performance
    /// Essential for high-frequency object creation (projectiles, particles, etc.)
    /// </summary>
    public class ObjectPool<T> where T : class
    {
        private readonly Func<T> factory;
        private readonly Action<T> resetAction;
        private readonly int maxSize;

        private readonly List<T> available;
        private readonly HashSet<T> active;

        /// <summary>
        /// Create a new ObjectPool
        /// </summary>
        /// <param name="factory">Function that creates new objects</param>
        /// <param name="initialSize">Number of objects to preallocate</param>
        /// <param name="maxSize">Maximum pool size (Infinity equivalent: int.MaxValue)</param>
        /// <param name="resetAction">Callback to reset object state on despawn</param>
        public ObjectPool(
            Func<T> factory,
            int initialSize = 0,
            int maxSize = int.MaxValue,
            Action<T> resetAction = null)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory), "Factory cannot be null");
            }

            this.factory = factory;
            this.resetAction = resetAction;
            this.maxSize = maxSize;

            this.available = new List<T>();
            this.active = new HashSet<T>();

            // Preallocate if initial size specified
            for (int i = 0; i < initialSize; i++)
            {
                var obj = this.factory();
                SetActive(obj, false);
                this.available.Add(obj);
            }
        }

        /// <summary>
        /// Get an object from the pool (or create new if pool is empty)
        /// </summary>
        /// <returns>Pooled object or null if max size reached</returns>
        public T Spawn()
        {
            // Check if we've reached max size
            if (GetTotalCount() >= maxSize && available.Count == 0)
            {
                return null;
            }

            T obj;

            // Reuse from pool if available
            if (available.Count > 0)
            {
                obj = available[available.Count - 1];
                available.RemoveAt(available.Count - 1);
            }
            else
            {
                // Create new object
                obj = factory();
            }

            // Mark as active
            SetActive(obj, true);
            active.Add(obj);

            return obj;
        }

        /// <summary>
        /// Return an object to the pool for reuse
        /// </summary>
        /// <param name="obj">Object to return to pool</param>
        public void Despawn(T obj)
        {
            if (obj == null)
            {
                return; // Null is safe to ignore
            }

            // Only despawn if this object is actually in our active set
            if (!active.Contains(obj))
            {
                return; // Not our object, ignore
            }

            // Remove from active set
            active.Remove(obj);

            // Mark as inactive
            SetActive(obj, false);

            // Call reset callback if provided
            if (resetAction != null)
            {
                resetAction(obj);
            }

            // Return to pool
            available.Add(obj);
        }

        /// <summary>
        /// Get count of active (spawned) objects
        /// </summary>
        /// <returns>Number of active objects</returns>
        public int GetActiveCount()
        {
            return active.Count;
        }

        /// <summary>
        /// Get count of available (pooled) objects
        /// </summary>
        /// <returns>Number of available objects</returns>
        public int GetAvailableCount()
        {
            return available.Count;
        }

        /// <summary>
        /// Get total count of all objects (active + available)
        /// </summary>
        /// <returns>Total number of objects</returns>
        public int GetTotalCount()
        {
            return active.Count + available.Count;
        }

        /// <summary>
        /// Clear all objects from the pool
        /// </summary>
        public void Clear()
        {
            available.Clear();
            active.Clear();
        }

        /// <summary>
        /// Set the Active property on an object if it implements IPoolable
        /// Zero-overhead interface-based approach (no reflection)
        /// </summary>
        private void SetActive(T obj, bool value)
        {
            if (obj is IPoolable poolable)
            {
                poolable.Active = value;
            }
        }
    }
}
