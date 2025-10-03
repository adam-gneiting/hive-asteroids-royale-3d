using NUnit.Framework;
using System;
using UnityEngine;

namespace HiveAsteroids.Tests.Core
{
    public class ObjectPoolTests
    {
        private class PoolableObject : IPoolable
        {
            public int Id { get; set; }
            public bool Active { get; set; }
            public int Value { get; set; }
        }

        [Test]
        public void ObjectPool_SpawnObject_ReturnsActiveObject()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());

            // Act
            var obj = pool.Spawn();

            // Assert
            Assert.IsNotNull(obj);
            Assert.IsTrue(obj.Active);
        }

        [Test]
        public void ObjectPool_DespawnObject_ReturnsToPool()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());
            var obj = pool.Spawn();

            // Act
            pool.Despawn(obj);

            // Assert
            Assert.IsFalse(obj.Active);
        }

        [Test]
        public void ObjectPool_SpawnWhenPoolEmpty_CreatesNewInstance()
        {
            // Arrange
            int createCount = 0;
            var pool = new ObjectPool<PoolableObject>(() =>
            {
                createCount++;
                return new PoolableObject { Id = createCount };
            });

            // Act
            var obj1 = pool.Spawn();
            var obj2 = pool.Spawn();

            // Assert
            Assert.AreEqual(2, createCount);
            Assert.AreEqual(1, obj1.Id);
            Assert.AreEqual(2, obj2.Id);
        }

        [Test]
        public void ObjectPool_SpawnAfterDespawn_ReusesObject()
        {
            // Arrange
            int createCount = 0;
            var pool = new ObjectPool<PoolableObject>(() =>
            {
                createCount++;
                return new PoolableObject { Id = createCount };
            });

            // Act
            var obj1 = pool.Spawn();
            pool.Despawn(obj1);
            var obj2 = pool.Spawn();

            // Assert
            Assert.AreSame(obj1, obj2); // Same object reused
            Assert.AreEqual(1, createCount); // Only created once
        }

        [Test]
        public void ObjectPool_MultipleDespawns_AllReused()
        {
            // Arrange
            int createCount = 0;
            var pool = new ObjectPool<PoolableObject>(() =>
            {
                createCount++;
                return new PoolableObject { Id = createCount };
            });

            var obj1 = pool.Spawn();
            var obj2 = pool.Spawn();
            var obj3 = pool.Spawn();

            pool.Despawn(obj1);
            pool.Despawn(obj2);
            pool.Despawn(obj3);

            // Act
            var reused1 = pool.Spawn();
            var reused2 = pool.Spawn();
            var reused3 = pool.Spawn();

            // Assert
            Assert.AreEqual(3, createCount); // Created 3, reused all 3
        }

        [Test]
        public void ObjectPool_WithInitialSize_PreallocatesObjects()
        {
            // Arrange
            int createCount = 0;
            var pool = new ObjectPool<PoolableObject>(
                () =>
                {
                    createCount++;
                    return new PoolableObject { Id = createCount };
                },
                initialSize: 5
            );

            // Assert
            Assert.AreEqual(5, createCount); // Preallocated 5 objects
        }

        [Test]
        public void ObjectPool_WithMaxSize_DoesNotExceedLimit()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(
                () => new PoolableObject(),
                maxSize: 3
            );

            // Act
            var obj1 = pool.Spawn();
            var obj2 = pool.Spawn();
            var obj3 = pool.Spawn();
            var obj4 = pool.Spawn(); // Should fail or return null

            // Assert
            Assert.IsNull(obj4);
        }

        [Test]
        public void ObjectPool_WithResetCallback_ResetsOnDespawn()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(
                () => new PoolableObject(),
                resetAction: (obj) => obj.Value = 0
            );

            var obj = pool.Spawn();
            obj.Value = 42;

            // Act
            pool.Despawn(obj);
            var reused = pool.Spawn();

            // Assert
            Assert.AreEqual(0, reused.Value); // Reset called
        }

        [Test]
        public void ObjectPool_GetActiveCount_ReturnsCorrectCount()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());

            pool.Spawn();
            pool.Spawn();
            var obj3 = pool.Spawn();

            // Assert
            Assert.AreEqual(3, pool.GetActiveCount());

            pool.Despawn(obj3);
            Assert.AreEqual(2, pool.GetActiveCount());
        }

        [Test]
        public void ObjectPool_GetAvailableCount_ReturnsCorrectCount()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject(), initialSize: 5);

            // Assert
            Assert.AreEqual(5, pool.GetAvailableCount());

            pool.Spawn();
            pool.Spawn();

            Assert.AreEqual(3, pool.GetAvailableCount());
        }

        [Test]
        public void ObjectPool_GetTotalCount_ReturnsCorrectCount()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject(), initialSize: 3);

            // Assert
            Assert.AreEqual(3, pool.GetTotalCount());

            pool.Spawn();
            pool.Spawn();
            pool.Spawn();
            pool.Spawn(); // Creates new one

            Assert.AreEqual(4, pool.GetTotalCount());
        }

        [Test]
        public void ObjectPool_DespawnNullObject_DoesNotThrow()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());

            // Act & Assert
            Assert.DoesNotThrow(() => pool.Despawn(null));
        }

        [Test]
        public void ObjectPool_DespawnUnpooledObject_DoesNotThrow()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());
            var unpooledObj = new PoolableObject { Id = 999, Active = true };

            // Act & Assert
            Assert.DoesNotThrow(() => pool.Despawn(unpooledObj));
        }

        [Test]
        public void ObjectPool_DespawnTwice_OnlyReturnsOnce()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject());
            var obj = pool.Spawn();

            // Act
            pool.Despawn(obj);
            pool.Despawn(obj); // Second despawn should be ignored

            // Assert
            Assert.AreEqual(1, pool.GetAvailableCount()); // Not 2
        }

        [Test]
        public void ObjectPool_Clear_RemovesAllObjects()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject(), initialSize: 5);

            pool.Spawn();
            pool.Spawn();

            // Act
            pool.Clear();

            // Assert
            Assert.AreEqual(0, pool.GetTotalCount());
            Assert.AreEqual(0, pool.GetActiveCount());
            Assert.AreEqual(0, pool.GetAvailableCount());
        }

        [Test]
        public void ObjectPool_1000SpawnDespawn_CompletesFast()
        {
            // Arrange
            var pool = new ObjectPool<PoolableObject>(() => new PoolableObject(), initialSize: 100);

            var startTime = Time.realtimeSinceStartup;

            // Act
            for (int i = 0; i < 1000; i++)
            {
                var obj = pool.Spawn();
                pool.Despawn(obj);
            }

            var duration = (Time.realtimeSinceStartup - startTime) * 1000; // Convert to ms

            // Assert
            Assert.Less(duration, 50); // Should complete in <50ms
        }
    }
}
