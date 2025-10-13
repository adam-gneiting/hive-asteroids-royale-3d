using NUnit.Framework;
using UnityEngine;
using HiveAsteroids.Core.SeamlessSpace;
using System.Collections.Generic;
using System.Diagnostics;

namespace HiveAsteroids.Tests.EditMode.SpatialPartitioning
{
    /// <summary>
    /// Test suite for SpatialGrid spatial partitioning system.
    /// These tests follow TDD RED phase - they SHOULD FAIL with stub implementation.
    /// </summary>
    [TestFixture]
    public class SpatialGridTests
    {
        private SpatialGrid _grid;
        private List<GameObject> _testObjects;

        [SetUp]
        public void Setup()
        {
            _grid = new SpatialGrid(10f); // 10 unit cells
            _testObjects = new List<GameObject>();
        }

        [TearDown]
        public void Teardown()
        {
            // Clean up test objects
            foreach (var obj in _testObjects)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            _testObjects.Clear();
        }

        private GameObject CreateTestObject(string name, Vector3 position)
        {
            var obj = new GameObject(name);
            obj.transform.position = position;
            _testObjects.Add(obj);
            return obj;
        }

        #region Required Tests from TDD Plan

        /// <summary>
        /// Test from TDD-Vertical-Slice-Plan.md: Week 3 Day 5
        /// </summary>
        [Test]
        public void SpatialGrid_RegisterObject_AppearsInCorrectCell()
        {
            // Arrange
            var obj = CreateTestObject("TestObject", Vector3.zero);

            // Act
            _grid.RegisterObject(obj, Vector3.zero);

            // Assert
            var allObjects = _grid.GetAllObjects();
            Assert.Contains(obj, allObjects, "Registered object should appear in grid");
            Assert.AreEqual(1, _grid.GetObjectCount(), "Grid should contain exactly one object");
        }

        /// <summary>
        /// Test from TDD-Vertical-Slice-Plan.md: Week 3 Day 5
        /// </summary>
        [Test]
        public void SpatialGrid_ObjectMoves_UpdatesCellAssignment()
        {
            // Arrange
            var obj = CreateTestObject("MovingObject", Vector3.zero);
            _grid.RegisterObject(obj, Vector3.zero);

            // Act - Move to different cell (more than 10 units away)
            Vector3 oldPos = Vector3.zero;
            Vector3 newPos = new Vector3(15f, 0f, 0f);
            _grid.UpdateObjectPosition(obj, oldPos, newPos);

            // Assert - Object should still be queryable at new position
            var nearbyObjects = _grid.QueryRadius(newPos, 5f);
            Assert.Contains(obj, nearbyObjects, "Object should be found at new position");
        }

        /// <summary>
        /// Test from TDD-Vertical-Slice-Plan.md: Week 3 Day 5
        /// </summary>
        [Test]
        public void SpatialGrid_QueryRadius_ReturnsOnlyNearbyObjects()
        {
            // Arrange - Create objects at different distances
            var nearObj1 = CreateTestObject("Near1", new Vector3(2f, 0f, 0f));
            var nearObj2 = CreateTestObject("Near2", new Vector3(0f, 3f, 0f));
            var farObj = CreateTestObject("Far", new Vector3(100f, 100f, 100f));

            _grid.RegisterObject(nearObj1, nearObj1.transform.position);
            _grid.RegisterObject(nearObj2, nearObj2.transform.position);
            _grid.RegisterObject(farObj, farObj.transform.position);

            // Act - Query with radius 5 units from origin
            var results = _grid.QueryRadius(Vector3.zero, 5f);

            // Assert
            Assert.AreEqual(2, results.Count, "Should find exactly 2 nearby objects");
            Assert.Contains(nearObj1, results, "Should find near object 1");
            Assert.Contains(nearObj2, results, "Should find near object 2");
            Assert.IsFalse(results.Contains(farObj), "Should not find far object");
        }

        /// <summary>
        /// Test from TDD-Vertical-Slice-Plan.md: Week 3 Day 5
        /// Performance requirement: <1ms for 1000 objects
        /// </summary>
        [Test]
        public void SpatialGrid_1000Objects_QueryPerformsUnder1ms()
        {
            // Arrange - Create 1000 objects in a 100x100x100 space
            for (int i = 0; i < 1000; i++)
            {
                Vector3 pos = new Vector3(
                    Random.Range(-50f, 50f),
                    Random.Range(-50f, 50f),
                    Random.Range(-50f, 50f)
                );
                var obj = CreateTestObject($"Object_{i}", pos);
                _grid.RegisterObject(obj, pos);
            }

            // Act - Perform query and measure time
            var stopwatch = Stopwatch.StartNew();
            var results = _grid.QueryRadius(Vector3.zero, 10f);
            stopwatch.Stop();

            // Assert
            Assert.Less(stopwatch.Elapsed.TotalMilliseconds, 1.0,
                $"Query should complete in under 1ms, took {stopwatch.Elapsed.TotalMilliseconds:F3}ms");
            UnityEngine.Debug.Log($"Query with 1000 objects took {stopwatch.Elapsed.TotalMilliseconds:F3}ms");
        }

        #endregion

        #region Edge Cases - Cell Boundaries

        [Test]
        public void SpatialGrid_ObjectAtCellBoundary_RegistersCorrectly()
        {
            // Arrange - Object exactly at cell boundary (10, 0, 0)
            var obj = CreateTestObject("BoundaryObject", new Vector3(10f, 0f, 0f));

            // Act
            _grid.RegisterObject(obj, new Vector3(10f, 0f, 0f));

            // Assert
            Assert.AreEqual(1, _grid.GetObjectCount(), "Object at boundary should be registered");
            var results = _grid.QueryRadius(new Vector3(10f, 0f, 0f), 1f);
            Assert.Contains(obj, results, "Should find object at boundary");
        }

        [Test]
        public void SpatialGrid_ObjectCrossesCellBoundary_UpdatesCorrectly()
        {
            // Arrange
            var obj = CreateTestObject("CrossingObject", new Vector3(9.5f, 0f, 0f));
            _grid.RegisterObject(obj, new Vector3(9.5f, 0f, 0f));

            // Act - Move across boundary
            _grid.UpdateObjectPosition(obj, new Vector3(9.5f, 0f, 0f), new Vector3(10.5f, 0f, 0f));

            // Assert
            var results = _grid.QueryRadius(new Vector3(10.5f, 0f, 0f), 1f);
            Assert.Contains(obj, results, "Should find object after crossing boundary");
        }

        #endregion

        #region Multiple Objects in Same Cell

        [Test]
        public void SpatialGrid_MultipleObjectsSameCell_AllRegistered()
        {
            // Arrange - Create 5 objects in same cell
            var objects = new List<GameObject>();
            for (int i = 0; i < 5; i++)
            {
                var obj = CreateTestObject($"Object_{i}", new Vector3(i * 0.5f, 0f, 0f));
                objects.Add(obj);
                _grid.RegisterObject(obj, obj.transform.position);
            }

            // Act
            var results = _grid.QueryRadius(Vector3.zero, 3f);

            // Assert
            Assert.AreEqual(5, _grid.GetObjectCount(), "Should register all 5 objects");
            Assert.AreEqual(5, results.Count, "Query should find all 5 objects");
        }

        #endregion

        #region Object Removal/Deregistration

        [Test]
        public void SpatialGrid_UnregisterObject_RemovesFromGrid()
        {
            // Arrange
            var obj = CreateTestObject("ToRemove", Vector3.zero);
            _grid.RegisterObject(obj, Vector3.zero);
            Assert.AreEqual(1, _grid.GetObjectCount(), "Object should be registered");

            // Act
            _grid.UnregisterObject(obj, Vector3.zero);

            // Assert
            Assert.AreEqual(0, _grid.GetObjectCount(), "Object should be removed");
            var results = _grid.QueryRadius(Vector3.zero, 5f);
            Assert.AreEqual(0, results.Count, "Query should find no objects");
        }

        [Test]
        public void SpatialGrid_UnregisterMultipleObjects_RemovesAll()
        {
            // Arrange
            var obj1 = CreateTestObject("Obj1", Vector3.zero);
            var obj2 = CreateTestObject("Obj2", new Vector3(1f, 0f, 0f));
            _grid.RegisterObject(obj1, obj1.transform.position);
            _grid.RegisterObject(obj2, obj2.transform.position);

            // Act
            _grid.UnregisterObject(obj1, obj1.transform.position);
            _grid.UnregisterObject(obj2, obj2.transform.position);

            // Assert
            Assert.AreEqual(0, _grid.GetObjectCount(), "All objects should be removed");
        }

        #endregion

        #region Query with No Results

        [Test]
        public void SpatialGrid_QueryEmptyRegion_ReturnsEmptyList()
        {
            // Arrange - No objects registered
            // Act
            var results = _grid.QueryRadius(Vector3.zero, 10f);

            // Assert
            Assert.IsNotNull(results, "Result should not be null");
            Assert.AreEqual(0, results.Count, "Should return empty list");
        }

        [Test]
        public void SpatialGrid_QueryFarFromObjects_ReturnsEmptyList()
        {
            // Arrange
            var obj = CreateTestObject("NearObject", Vector3.zero);
            _grid.RegisterObject(obj, Vector3.zero);

            // Act - Query far away
            var results = _grid.QueryRadius(new Vector3(1000f, 1000f, 1000f), 10f);

            // Assert
            Assert.AreEqual(0, results.Count, "Should return empty list when querying far region");
        }

        #endregion

        #region Query Across Multiple Cells

        [Test]
        public void SpatialGrid_QuerySpansMultipleCells_ReturnsAllObjects()
        {
            // Arrange - Place objects in different cells
            var obj1 = CreateTestObject("Cell1", new Vector3(0f, 0f, 0f));
            var obj2 = CreateTestObject("Cell2", new Vector3(12f, 0f, 0f));
            var obj3 = CreateTestObject("Cell3", new Vector3(0f, 12f, 0f));

            _grid.RegisterObject(obj1, obj1.transform.position);
            _grid.RegisterObject(obj2, obj2.transform.position);
            _grid.RegisterObject(obj3, obj3.transform.position);

            // Act - Query with large radius spanning multiple cells
            var results = _grid.QueryRadius(new Vector3(6f, 6f, 0f), 15f);

            // Assert
            Assert.GreaterOrEqual(results.Count, 3, "Should find objects across multiple cells");
        }

        #endregion

        #region Grid Initialization

        [Test]
        public void SpatialGrid_Constructor_CreatesEmptyGrid()
        {
            // Arrange & Act
            var grid = new SpatialGrid(10f);

            // Assert
            Assert.IsNotNull(grid, "Grid should be created");
            Assert.AreEqual(0, grid.GetObjectCount(), "New grid should be empty");
        }

        [Test]
        public void SpatialGrid_Constructor_WithDifferentCellSizes_Works()
        {
            // Arrange & Act
            var smallCells = new SpatialGrid(1f);
            var largeCells = new SpatialGrid(100f);

            // Assert
            Assert.IsNotNull(smallCells, "Grid with small cells should be created");
            Assert.IsNotNull(largeCells, "Grid with large cells should be created");
        }

        #endregion

        #region Invalid Coordinates Handling

        [Test]
        public void SpatialGrid_NegativeCoordinates_HandlesCorrectly()
        {
            // Arrange
            var obj = CreateTestObject("NegativePos", new Vector3(-15f, -20f, -10f));

            // Act
            _grid.RegisterObject(obj, obj.transform.position);

            // Assert
            Assert.AreEqual(1, _grid.GetObjectCount(), "Should handle negative coordinates");
            var results = _grid.QueryRadius(new Vector3(-15f, -20f, -10f), 5f);
            Assert.Contains(obj, results, "Should find object at negative coordinates");
        }

        [Test]
        public void SpatialGrid_VeryLargeCoordinates_HandlesCorrectly()
        {
            // Arrange
            var obj = CreateTestObject("FarObject", new Vector3(10000f, 10000f, 10000f));

            // Act
            _grid.RegisterObject(obj, obj.transform.position);

            // Assert
            Assert.AreEqual(1, _grid.GetObjectCount(), "Should handle large coordinates");
            var results = _grid.QueryRadius(new Vector3(10000f, 10000f, 10000f), 5f);
            Assert.Contains(obj, results, "Should find object at large coordinates");
        }

        #endregion

        #region Box Query Tests

        [Test]
        public void SpatialGrid_QueryBox_ReturnsObjectsInBox()
        {
            // Arrange
            var insideObj = CreateTestObject("Inside", new Vector3(5f, 5f, 5f));
            var outsideObj = CreateTestObject("Outside", new Vector3(50f, 50f, 50f));

            _grid.RegisterObject(insideObj, insideObj.transform.position);
            _grid.RegisterObject(outsideObj, outsideObj.transform.position);

            // Act
            var results = _grid.QueryBox(Vector3.zero, new Vector3(10f, 10f, 10f));

            // Assert
            Assert.Contains(insideObj, results, "Should find object inside box");
            Assert.IsFalse(results.Contains(outsideObj), "Should not find object outside box");
        }

        #endregion

        #region Clear and Reset

        [Test]
        public void SpatialGrid_Clear_RemovesAllObjects()
        {
            // Arrange
            for (int i = 0; i < 10; i++)
            {
                var obj = CreateTestObject($"Obj_{i}", new Vector3(i * 2f, 0f, 0f));
                _grid.RegisterObject(obj, obj.transform.position);
            }
            Assert.AreEqual(10, _grid.GetObjectCount(), "Should have 10 objects");

            // Act
            _grid.Clear();

            // Assert
            Assert.AreEqual(0, _grid.GetObjectCount(), "Grid should be empty after clear");
        }

        #endregion

        #region Debug Info

        [Test]
        public void SpatialGrid_GetDebugInfo_ReturnsValidString()
        {
            // Arrange
            var obj = CreateTestObject("DebugTest", Vector3.zero);
            _grid.RegisterObject(obj, Vector3.zero);

            // Act
            string debugInfo = _grid.GetDebugInfo();

            // Assert
            Assert.IsNotNull(debugInfo, "Debug info should not be null");
            Assert.IsNotEmpty(debugInfo, "Debug info should not be empty");
        }

        #endregion

        #region Performance and Scale Tests

        [Test]
        public void SpatialGrid_100Objects_QueryPerformsEfficiently()
        {
            // Arrange
            for (int i = 0; i < 100; i++)
            {
                var pos = new Vector3(Random.Range(-25f, 25f), Random.Range(-25f, 25f), Random.Range(-25f, 25f));
                var obj = CreateTestObject($"Obj_{i}", pos);
                _grid.RegisterObject(obj, pos);
            }

            // Act
            var stopwatch = Stopwatch.StartNew();
            var results = _grid.QueryRadius(Vector3.zero, 10f);
            stopwatch.Stop();

            // Assert
            Assert.Less(stopwatch.Elapsed.TotalMilliseconds, 0.5,
                $"Query with 100 objects should be very fast, took {stopwatch.Elapsed.TotalMilliseconds:F3}ms");
        }

        [Test]
        public void SpatialGrid_MultipleQueries_ConsistentResults()
        {
            // Arrange
            var obj = CreateTestObject("Consistent", new Vector3(5f, 0f, 0f));
            _grid.RegisterObject(obj, obj.transform.position);

            // Act - Query multiple times
            var results1 = _grid.QueryRadius(Vector3.zero, 10f);
            var results2 = _grid.QueryRadius(Vector3.zero, 10f);
            var results3 = _grid.QueryRadius(Vector3.zero, 10f);

            // Assert
            Assert.AreEqual(results1.Count, results2.Count, "Results should be consistent");
            Assert.AreEqual(results2.Count, results3.Count, "Results should be consistent");
        }

        #endregion

        #region Update Position Edge Cases

        [Test]
        public void SpatialGrid_UpdatePosition_SameCell_MaintainsRegistration()
        {
            // Arrange
            var obj = CreateTestObject("SameCell", new Vector3(1f, 1f, 1f));
            _grid.RegisterObject(obj, obj.transform.position);

            // Act - Move within same cell
            _grid.UpdateObjectPosition(obj, new Vector3(1f, 1f, 1f), new Vector3(2f, 2f, 2f));

            // Assert
            Assert.AreEqual(1, _grid.GetObjectCount(), "Object should still be registered");
            var results = _grid.QueryRadius(new Vector3(2f, 2f, 2f), 1f);
            Assert.Contains(obj, results, "Should find object at new position");
        }

        [Test]
        public void SpatialGrid_UpdatePosition_NullObject_HandlesGracefully()
        {
            // Act & Assert - Should not throw exception
            Assert.DoesNotThrow(() =>
            {
                _grid.UpdateObjectPosition(null, Vector3.zero, Vector3.one);
            }, "Should handle null object gracefully");
        }

        #endregion
    }
}
