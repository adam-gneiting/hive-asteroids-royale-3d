/**
 * ObjectPool Tests - Week 1 Day 3
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 85%+
 */

describe('ObjectPool', () => {
  let objectPool;

  beforeEach(() => {
    // Clean slate for each test
    objectPool = null;
  });

  describe('Basic Pooling', () => {
    test('ObjectPool_SpawnObject_ReturnsActiveObject', () => {
    // Arrange
    const factory = () => ({ id: Math.random(), active: false });

    // Act & Assert - Should fail (RED phase)
    objectPool = createPool(factory);
      const obj = objectPool.spawn();

      expect(obj).toBeDefined();
      expect(obj.active).toBe(true);
    
    });

    test('ObjectPool_DespawnObject_ReturnsToPool', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory);

      const obj = objectPool.spawn();
      objectPool.despawn(obj);

      expect(obj.active).toBe(false);
    
    });

    test('ObjectPool_SpawnWhenPoolEmpty_CreatesNewInstance', () => {
    let createCount = 0;
      const factory = () => {
        createCount++;
        return { id: createCount, active: false };
      };

      objectPool = createPool(factory);

      const obj1 = objectPool.spawn();
      const obj2 = objectPool.spawn();

      expect(createCount).toBe(2);
      expect(obj1.id).toBe(1);
      expect(obj2.id).toBe(2);
    
    });
  });

  describe('Pool Reuse', () => {
    test('ObjectPool_SpawnAfterDespawn_ReusesObject', () => {
    let createCount = 0;
      const factory = () => {
        createCount++;
        return { id: createCount, active: false };
      };

      objectPool = createPool(factory);

      const obj1 = objectPool.spawn();
      objectPool.despawn(obj1);
      const obj2 = objectPool.spawn();

      expect(obj1).toBe(obj2); // Same object reused
      expect(createCount).toBe(1); // Only created once
    
    });

    test('ObjectPool_MultipleDespawns_AllReused', () => {
    let createCount = 0;
      const factory = () => ({ id: createCount++, active: false });

      objectPool = createPool(factory);

      const obj1 = objectPool.spawn();
      const obj2 = objectPool.spawn();
      const obj3 = objectPool.spawn();

      objectPool.despawn(obj1);
      objectPool.despawn(obj2);
      objectPool.despawn(obj3);

      const reused1 = objectPool.spawn();
      const reused2 = objectPool.spawn();
      const reused3 = objectPool.spawn();

      expect(createCount).toBe(3); // Created 3, reused all 3
    
    });
  });

  describe('Pool Configuration', () => {
    test('ObjectPool_WithInitialSize_PreallocatesObjects', () => {
    let createCount = 0;
      const factory = () => ({ id: createCount++, active: false });

      objectPool = createPool(factory, { initialSize: 5 });

      expect(createCount).toBe(5); // Preallocated 5 objects
    
    });

    test('ObjectPool_WithMaxSize_DoesNotExceedLimit', () => {
    const factory = () => ({ id: Math.random(), active: false });

      objectPool = createPool(factory, { maxSize: 3 });

      const obj1 = objectPool.spawn();
      const obj2 = objectPool.spawn();
      const obj3 = objectPool.spawn();
      const obj4 = objectPool.spawn(); // Should fail or return null

      expect(obj4).toBeNull();
    
    });

    test('ObjectPool_WithResetCallback_ResetsOnDespawn', () => {
    const factory = () => ({ value: 0, active: false });
      const reset = (obj) => { obj.value = 0; };

      objectPool = createPool(factory, { reset });

      const obj = objectPool.spawn();
      obj.value = 42;
      objectPool.despawn(obj);

      const reused = objectPool.spawn();
      expect(reused.value).toBe(0); // Reset called
    
    });
  });

  describe('Pool Statistics', () => {
    test('ObjectPool_GetActiveCount_ReturnsCorrectCount', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory);

      objectPool.spawn();
      objectPool.spawn();
      const obj3 = objectPool.spawn();

      expect(objectPool.getActiveCount()).toBe(3);

      objectPool.despawn(obj3);
      expect(objectPool.getActiveCount()).toBe(2);
    
    });

    test('ObjectPool_GetAvailableCount_ReturnsCorrectCount', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory, { initialSize: 5 });

      expect(objectPool.getAvailableCount()).toBe(5);

      objectPool.spawn();
      objectPool.spawn();

      expect(objectPool.getAvailableCount()).toBe(3);
    
    });

    test('ObjectPool_GetTotalCount_ReturnsCorrectCount', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory, { initialSize: 3 });

      expect(objectPool.getTotalCount()).toBe(3);

      objectPool.spawn();
      objectPool.spawn();
      objectPool.spawn();
      objectPool.spawn(); // Creates new one

      expect(objectPool.getTotalCount()).toBe(4);
    
    });
  });

  describe('Edge Cases', () => {
    test('ObjectPool_DespawnNullObject_DoesNotThrow', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory);

      objectPool.despawn(null);
    
    });

    test('ObjectPool_DespawnUnpooledObject_DoesNotThrow', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory);

      const unpooledObj = { id: 999, active: true };
      objectPool.despawn(unpooledObj);
    
    });

    test('ObjectPool_DespawnTwice_OnlyReturnsOnce', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory);

      const obj = objectPool.spawn();
      objectPool.despawn(obj);
      objectPool.despawn(obj); // Second despawn should be ignored

      expect(objectPool.getAvailableCount()).toBe(1); // Not 2
    
    });
  });

  describe('Clear and Reset', () => {
    test('ObjectPool_Clear_RemovesAllObjects', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory, { initialSize: 5 });

      objectPool.spawn();
      objectPool.spawn();

      objectPool.clear();

      expect(objectPool.getTotalCount()).toBe(0);
      expect(objectPool.getActiveCount()).toBe(0);
      expect(objectPool.getAvailableCount()).toBe(0);
    
    });
  });

  describe('Performance', () => {
    test('ObjectPool_1000SpawnDespawn_CompletesFast', () => {
    const factory = () => ({ id: Math.random(), active: false });
      objectPool = createPool(factory, { initialSize: 100 });

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        const obj = objectPool.spawn();
        objectPool.despawn(obj);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    
    });
  });
});

const { createPool } = require('../../../../src/Core/Infrastructure/ObjectPool');
