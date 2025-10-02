/**
 * ObjectPool - Memory-Efficient Object Reuse System
 * Week 1 Day 3 - TDD Implementation
 *
 * Provides object pooling to reduce garbage collection and improve performance
 * Essential for high-frequency object creation (projectiles, particles, etc.)
 */

class ObjectPool {
  constructor(factory, options = {}) {
    this.factory = factory;
    this.reset = options.reset || null;
    this.maxSize = options.maxSize || Infinity;

    this.available = [];
    this.active = new Set();

    // Preallocate if initial size specified
    if (options.initialSize) {
      for (let i = 0; i < options.initialSize; i++) {
        const obj = this.factory();
        this.available.push(obj);
      }
    }
  }

  /**
   * Get an object from the pool (or create new if pool is empty)
   * @returns {object|null} Pooled object or null if max size reached
   */
  spawn() {
    // Check if we've reached max size
    if (this.getTotalCount() >= this.maxSize && this.available.length === 0) {
      return null;
    }

    let obj;

    // Reuse from pool if available
    if (this.available.length > 0) {
      obj = this.available.pop();
    } else {
      // Create new object
      obj = this.factory();
    }

    // Mark as active
    obj.active = true;
    this.active.add(obj);

    return obj;
  }

  /**
   * Return an object to the pool for reuse
   * @param {object} obj - Object to return to pool
   */
  despawn(obj) {
    if (!obj) {
      return; // Null/undefined is safe to ignore
    }

    // Only despawn if this object is actually in our active set
    if (!this.active.has(obj)) {
      return; // Not our object, ignore
    }

    // Remove from active set
    this.active.delete(obj);

    // Mark as inactive
    obj.active = false;

    // Call reset callback if provided
    if (this.reset) {
      this.reset(obj);
    }

    // Return to pool
    this.available.push(obj);
  }

  /**
   * Get count of active (spawned) objects
   * @returns {number} Number of active objects
   */
  getActiveCount() {
    return this.active.size;
  }

  /**
   * Get count of available (pooled) objects
   * @returns {number} Number of available objects
   */
  getAvailableCount() {
    return this.available.length;
  }

  /**
   * Get total count of all objects (active + available)
   * @returns {number} Total number of objects
   */
  getTotalCount() {
    return this.active.size + this.available.length;
  }

  /**
   * Clear all objects from the pool
   */
  clear() {
    this.available = [];
    this.active.clear();
  }
}

/**
 * Factory function to create an ObjectPool
 * @param {Function} factory - Function that creates new objects
 * @param {Object} options - Pool configuration
 * @param {number} options.initialSize - Number of objects to preallocate
 * @param {number} options.maxSize - Maximum pool size
 * @param {Function} options.reset - Callback to reset object state
 * @returns {ObjectPool} New object pool instance
 */
function createPool(factory, options = {}) {
  return new ObjectPool(factory, options);
}

module.exports = { ObjectPool, createPool };
