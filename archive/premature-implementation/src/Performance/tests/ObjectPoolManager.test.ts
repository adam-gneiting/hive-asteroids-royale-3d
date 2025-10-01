import { ObjectPoolManager } from '../memory/ObjectPoolManager';
import { PoolableObject } from '../adaptive/types';

// Mock poolable object for testing
class MockPoolableObject implements PoolableObject {
  private active = false;
  public value = 0;

  reset(): void {
    this.value = 0;
    this.active = false;
  }

  isActive(): boolean {
    return this.active;
  }

  setActive(active: boolean): void {
    this.active = active;
  }

  setValue(value: number): void {
    this.value = value;
  }

  getValue(): number {
    return this.value;
  }
}

describe('ObjectPoolManager', () => {
  let poolManager: ObjectPoolManager;

  beforeEach(() => {
    poolManager = new ObjectPoolManager();
  });

  afterEach(() => {
    poolManager.clear();
  });

  describe('Pool Creation and Management', () => {
    it('should create a new pool when requested', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      expect(pool).toBeDefined();
      expect(poolManager.getPoolCount()).toBe(1);
    });

    it('should return existing pool for same type', () => {
      const factory = () => new MockPoolableObject();
      const pool1 = poolManager.getPool('test', factory);
      const pool2 = poolManager.getPool('test', factory);

      expect(pool1).toBe(pool2);
      expect(poolManager.getPoolCount()).toBe(1);
    });

    it('should create separate pools for different types', () => {
      const factory1 = () => new MockPoolableObject();
      const factory2 = () => new MockPoolableObject();

      const pool1 = poolManager.getPool('type1', factory1);
      const pool2 = poolManager.getPool('type2', factory2);

      expect(pool1).not.toBe(pool2);
      expect(poolManager.getPoolCount()).toBe(2);
    });
  });

  describe('Object Acquisition and Release', () => {
    it('should acquire objects from pool', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const obj = pool.acquire();
      expect(obj).toBeInstanceOf(MockPoolableObject);
      expect(obj.isActive()).toBe(true);
    });

    it('should release objects back to pool', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const obj = pool.acquire();
      obj.setValue(42);

      pool.release(obj);

      expect(obj.isActive()).toBe(false);
      expect(obj.getValue()).toBe(0); // Should be reset
    });

    it('should reuse released objects', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const obj1 = pool.acquire();
      pool.release(obj1);

      const obj2 = pool.acquire();
      expect(obj1).toBe(obj2); // Should be the same object reused
    });

    it('should create new objects when pool is empty', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const obj1 = pool.acquire();
      const obj2 = pool.acquire();

      expect(obj1).not.toBe(obj2);
      expect(pool.getActiveCount()).toBe(2);
    });
  });

  describe('Pre-allocation', () => {
    it('should pre-allocate objects in pool', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(10);

      expect(pool.getAvailableCount()).toBe(10);
      expect(pool.getActiveCount()).toBe(0);
    });

    it('should use pre-allocated objects', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(5);
      const initialAvailable = pool.getAvailableCount();

      const obj = pool.acquire();

      expect(pool.getAvailableCount()).toBe(initialAvailable - 1);
      expect(pool.getActiveCount()).toBe(1);
    });
  });

  describe('Pool Statistics', () => {
    it('should track active object count', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      expect(pool.getActiveCount()).toBe(0);

      const obj1 = pool.acquire();
      expect(pool.getActiveCount()).toBe(1);

      const obj2 = pool.acquire();
      expect(pool.getActiveCount()).toBe(2);

      pool.release(obj1);
      expect(pool.getActiveCount()).toBe(1);
    });

    it('should track available object count', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(5);
      expect(pool.getAvailableCount()).toBe(5);

      const obj = pool.acquire();
      expect(pool.getAvailableCount()).toBe(4);

      pool.release(obj);
      expect(pool.getAvailableCount()).toBe(5);
    });

    it('should track total object count', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(3);
      const obj1 = pool.acquire();
      const obj2 = pool.acquire();

      expect(pool.getTotalCount()).toBe(5); // 3 pre-allocated + 2 created
    });
  });

  describe('Global Pool Management', () => {
    it('should pre-warm common object types', () => {
      poolManager.preWarmPools();

      expect(poolManager.getPoolCount()).toBeGreaterThan(0);

      // Check that common pools exist
      const asteroidPool = poolManager.getPool('asteroid', () => new MockPoolableObject());
      const bulletPool = poolManager.getPool('bullet', () => new MockPoolableObject());
      const particlePool = poolManager.getPool('particle', () => new MockPoolableObject());

      expect(asteroidPool.getAvailableCount()).toBeGreaterThan(0);
      expect(bulletPool.getAvailableCount()).toBeGreaterThan(0);
      expect(particlePool.getAvailableCount()).toBeGreaterThan(0);
    });

    it('should provide global statistics', () => {
      const factory = () => new MockPoolableObject();

      poolManager.getPool('type1', factory).preAllocate(10);
      poolManager.getPool('type2', factory).preAllocate(5);

      const stats = poolManager.getGlobalStats();

      expect(stats.totalPools).toBe(2);
      expect(stats.totalObjects).toBe(15);
      expect(stats.activeObjects).toBe(0);
      expect(stats.availableObjects).toBe(15);
    });

    it('should clear all pools', () => {
      const factory = () => new MockPoolableObject();

      poolManager.getPool('type1', factory);
      poolManager.getPool('type2', factory);

      expect(poolManager.getPoolCount()).toBe(2);

      poolManager.clear();

      expect(poolManager.getPoolCount()).toBe(0);
    });
  });

  describe('Memory Management', () => {
    it('should trim excess objects from pools', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      // Create many objects
      pool.preAllocate(100);
      expect(pool.getAvailableCount()).toBe(100);

      // Trim to reasonable size
      pool.trim(10);
      expect(pool.getAvailableCount()).toBe(10);
    });

    it('should not trim below minimum pool size', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(5);
      pool.trim(0); // Try to trim everything

      expect(pool.getAvailableCount()).toBeGreaterThan(0); // Should maintain minimum
    });

    it('should estimate memory usage', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory, 64); // 64 bytes per object

      pool.preAllocate(100);

      const memUsage = pool.getMemoryUsage();
      expect(memUsage).toBeGreaterThan(0);
      expect(memUsage).toBe(100 * 64); // 100 objects * 64 bytes
    });
  });

  describe('Pool Lifecycle', () => {
    it('should initialize pool with custom configuration', () => {
      const factory = () => new MockPoolableObject();
      const config = {
        initialSize: 20,
        maxSize: 100,
        trimThreshold: 50
      };

      const pool = poolManager.getPool('test', factory, 64, config);

      expect(pool.getAvailableCount()).toBe(20);
    });

    it('should enforce maximum pool size', () => {
      const factory = () => new MockPoolableObject();
      const config = { maxSize: 5 };

      const pool = poolManager.getPool('test', factory, 64, config);

      // Try to pre-allocate more than max
      pool.preAllocate(10);

      expect(pool.getTotalCount()).toBeLessThanOrEqual(5);
    });

    it('should auto-trim when threshold is reached', () => {
      const factory = () => new MockPoolableObject();
      const config = {
        maxSize: 100,
        trimThreshold: 20
      };

      const pool = poolManager.getPool('test', factory, 64, config);

      // Create many objects and release them
      const objects = [];
      for (let i = 0; i < 30; i++) {
        objects.push(pool.acquire());
      }

      for (const obj of objects) {
        pool.release(obj);
      }

      // Should auto-trim after threshold
      expect(pool.getAvailableCount()).toBeLessThanOrEqual(20);
    });
  });

  describe('Error Handling', () => {
    it('should handle factory function errors gracefully', () => {
      const errorFactory = () => {
        throw new Error('Factory error');
      };

      expect(() => {
        const pool = poolManager.getPool('error', errorFactory);
        pool.acquire();
      }).toThrow('Factory error');
    });

    it('should handle release of non-pooled objects', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const externalObj = new MockPoolableObject();

      // Should not throw when releasing non-pooled object
      expect(() => {
        pool.release(externalObj);
      }).not.toThrow();

      expect(pool.getActiveCount()).toBe(0);
    });

    it('should handle double release gracefully', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const obj = pool.acquire();
      pool.release(obj);

      // Second release should be ignored
      expect(() => {
        pool.release(obj);
      }).not.toThrow();

      expect(pool.getActiveCount()).toBe(0);
    });
  });

  describe('Performance Optimization', () => {
    it('should have fast object acquisition', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      pool.preAllocate(1000);

      const startTime = performance.now();

      // Acquire many objects
      for (let i = 0; i < 1000; i++) {
        pool.acquire();
      }

      const duration = performance.now() - startTime;

      // Should be fast (less than 10ms for 1000 acquisitions)
      expect(duration).toBeLessThan(10);
    });

    it('should batch operations efficiently', () => {
      const factory = () => new MockPoolableObject();
      const pool = poolManager.getPool('test', factory);

      const startTime = performance.now();

      // Batch acquire
      const objects = pool.acquireBatch(100);
      expect(objects.length).toBe(100);

      // Batch release
      pool.releaseBatch(objects);

      const duration = performance.now() - startTime;

      // Batch operations should be faster than individual calls
      expect(duration).toBeLessThan(5);
    });
  });

  describe('Integration with Game Systems', () => {
    it('should work with asteroid objects', () => {
      const asteroidFactory = () => ({
        position: { x: 0, y: 0, z: 0 },
        velocity: { x: 0, y: 0, z: 0 },
        rotation: 0,
        size: 1,
        health: 100,
        reset() {
          this.position = { x: 0, y: 0, z: 0 };
          this.velocity = { x: 0, y: 0, z: 0 };
          this.rotation = 0;
          this.size = 1;
          this.health = 100;
          this.active = false;
        },
        isActive() { return this.active; },
        setActive(active: boolean) { this.active = active; },
        active: false
      });

      const pool = poolManager.getPool('asteroid', asteroidFactory);
      pool.preAllocate(50);

      const asteroid = pool.acquire();
      asteroid.position.x = 100;
      asteroid.health = 50;

      pool.release(asteroid);

      // Should be reset
      expect(asteroid.position.x).toBe(0);
      expect(asteroid.health).toBe(100);
      expect(asteroid.isActive()).toBe(false);
    });
  });
});