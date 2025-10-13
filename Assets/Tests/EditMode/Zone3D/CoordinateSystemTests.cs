using NUnit.Framework;
using UnityEngine;
using HiveAsteroids.Core.SeamlessSpace;

namespace HiveAsteroids.Tests.EditMode.Zone3DTests
{
    /// <summary>
    /// Week 3 Day 1-2: Zone3D Coordinate System Tests
    /// TDD RED Phase: All tests should fail until implementation is complete
    /// Target: 15-20 failing tests covering coordinate transformations, boundary detection, and chunk management
    /// </summary>
    [TestFixture]
    public class CoordinateSystemTests
    {
        private const float CHUNK_SIZE = 100f;
        private const float EPSILON = 0.001f;

        #region Coordinate Conversion Tests

        [Test]
        public void Zone3D_WorldToChunk_ConvertsCorrectly()
        {
            // Arrange
            Vector3 worldPos = new Vector3(250f, 150f, -350f);

            // Act
            ChunkCoordinate chunk = Zone3D.WorldToChunk(worldPos, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(2, chunk.X, "X coordinate should be 2 (250/100)");
            Assert.AreEqual(1, chunk.Y, "Y coordinate should be 1 (150/100)");
            Assert.AreEqual(-4, chunk.Z, "Z coordinate should be -4 (-350/100)");
        }

        [Test]
        public void Zone3D_WorldToChunk_NegativeCoordinates_ConvertsCorrectly()
        {
            // Arrange
            Vector3 worldPos = new Vector3(-250f, -150f, -50f);

            // Act
            ChunkCoordinate chunk = Zone3D.WorldToChunk(worldPos, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(-3, chunk.X, "Negative X should floor correctly");
            Assert.AreEqual(-2, chunk.Y, "Negative Y should floor correctly");
            Assert.AreEqual(-1, chunk.Z, "Negative Z should floor correctly");
        }

        [Test]
        public void Zone3D_ChunkToWorld_RoundTripsCorrectly()
        {
            // Arrange
            ChunkCoordinate chunk = new ChunkCoordinate(2, -1, 3);

            // Act
            Vector3 worldPos = Zone3D.ChunkToWorld(chunk, CHUNK_SIZE);
            ChunkCoordinate roundTrip = Zone3D.WorldToChunk(worldPos, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(chunk.X, roundTrip.X, "X should round-trip correctly");
            Assert.AreEqual(chunk.Y, roundTrip.Y, "Y should round-trip correctly");
            Assert.AreEqual(chunk.Z, roundTrip.Z, "Z should round-trip correctly");
        }

        [Test]
        public void Zone3D_ChunkToWorld_ReturnsChunkOrigin()
        {
            // Arrange
            ChunkCoordinate chunk = new ChunkCoordinate(2, -1, 3);

            // Act
            Vector3 worldPos = Zone3D.ChunkToWorld(chunk, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(200f, worldPos.x, EPSILON, "X should be chunk origin");
            Assert.AreEqual(-100f, worldPos.y, EPSILON, "Y should be chunk origin");
            Assert.AreEqual(300f, worldPos.z, EPSILON, "Z should be chunk origin");
        }

        [Test]
        public void Zone3D_GetChunkAtPosition_ReturnsCorrectChunk()
        {
            // Arrange
            Vector3 position = new Vector3(125f, 75f, -225f);

            // Act
            ChunkCoordinate chunk = Zone3D.GetChunkAtPosition(position, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(1, chunk.X);
            Assert.AreEqual(0, chunk.Y);
            Assert.AreEqual(-3, chunk.Z);
        }

        [Test]
        public void Zone3D_GetChunkAtPosition_BoundaryPosition_CorrectChunk()
        {
            // Arrange - position exactly on boundary
            Vector3 position = new Vector3(200f, 100f, -300f);

            // Act
            ChunkCoordinate chunk = Zone3D.GetChunkAtPosition(position, CHUNK_SIZE);

            // Assert - boundary belongs to the chunk starting at that position
            Assert.AreEqual(2, chunk.X);
            Assert.AreEqual(1, chunk.Y);
            Assert.AreEqual(-3, chunk.Z);
        }

        #endregion

        #region Chunk Adjacency Tests

        [Test]
        public void Zone3D_AdjacentChunks_CalculatesCorrectly()
        {
            // Arrange
            ChunkCoordinate center = new ChunkCoordinate(0, 0, 0);

            // Act
            var adjacentChunks = Zone3D.GetAdjacentChunks(center);

            // Assert
            Assert.AreEqual(26, adjacentChunks.Count, "Should have 26 adjacent chunks in 3D (3x3x3 - 1)");

            // Verify some specific adjacent chunks
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(1, 0, 0)), "Right chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(-1, 0, 0)), "Left chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(0, 1, 0)), "Up chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(0, -1, 0)), "Down chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(0, 0, 1)), "Forward chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(0, 0, -1)), "Back chunk");
            Assert.IsTrue(adjacentChunks.Contains(new ChunkCoordinate(1, 1, 1)), "Diagonal chunk");
        }

        [Test]
        public void Zone3D_GetNeighborInDirection_ReturnsCorrectChunk()
        {
            // Arrange
            ChunkCoordinate chunk = new ChunkCoordinate(5, 3, -2);

            // Act & Assert
            Assert.AreEqual(new ChunkCoordinate(6, 3, -2), Zone3D.GetNeighborInDirection(chunk, Vector3Int.right));
            Assert.AreEqual(new ChunkCoordinate(4, 3, -2), Zone3D.GetNeighborInDirection(chunk, Vector3Int.left));
            Assert.AreEqual(new ChunkCoordinate(5, 4, -2), Zone3D.GetNeighborInDirection(chunk, Vector3Int.up));
            Assert.AreEqual(new ChunkCoordinate(5, 2, -2), Zone3D.GetNeighborInDirection(chunk, Vector3Int.down));
            Assert.AreEqual(new ChunkCoordinate(5, 3, -1), Zone3D.GetNeighborInDirection(chunk, new Vector3Int(0, 0, 1)));
            Assert.AreEqual(new ChunkCoordinate(5, 3, -3), Zone3D.GetNeighborInDirection(chunk, new Vector3Int(0, 0, -1)));
        }

        #endregion

        #region Boundary Detection Tests

        [Test]
        public void Zone3D_PositionAtBoundary_DetectsBoundaryCorrectly()
        {
            // Arrange - position near boundary
            Vector3 nearBoundary = new Vector3(99.5f, 50f, 50f);
            Vector3 farFromBoundary = new Vector3(50f, 50f, 50f);
            float boundaryThreshold = 1f;

            // Act
            bool nearDetected = Zone3D.IsNearBoundary(nearBoundary, CHUNK_SIZE, boundaryThreshold);
            bool farDetected = Zone3D.IsNearBoundary(farFromBoundary, CHUNK_SIZE, boundaryThreshold);

            // Assert
            Assert.IsTrue(nearDetected, "Should detect position near boundary");
            Assert.IsFalse(farDetected, "Should not detect position far from boundary");
        }

        [Test]
        public void Zone3D_CrossesBoundary_ReturnsTrue()
        {
            // Arrange - movement crosses chunk boundary
            Vector3 startPos = new Vector3(95f, 50f, 50f);
            Vector3 endPos = new Vector3(105f, 50f, 50f);

            // Act
            bool crosses = Zone3D.CrossesBoundary(startPos, endPos, CHUNK_SIZE);

            // Assert
            Assert.IsTrue(crosses, "Movement should cross boundary at x=100");
        }

        [Test]
        public void Zone3D_WithinChunk_ReturnsFalse()
        {
            // Arrange - movement within same chunk
            Vector3 startPos = new Vector3(50f, 50f, 50f);
            Vector3 endPos = new Vector3(75f, 60f, 55f);

            // Act
            bool crosses = Zone3D.CrossesBoundary(startPos, endPos, CHUNK_SIZE);

            // Assert
            Assert.IsFalse(crosses, "Movement should stay within same chunk");
        }

        [Test]
        public void Zone3D_CrossesMultipleBoundaries_DetectsAll()
        {
            // Arrange - movement crosses multiple boundaries
            Vector3 startPos = new Vector3(95f, 95f, 95f);
            Vector3 endPos = new Vector3(205f, 205f, 205f);

            // Act
            var crossedBoundaries = Zone3D.GetCrossedBoundaries(startPos, endPos, CHUNK_SIZE);

            // Assert
            Assert.IsTrue(crossedBoundaries.Count > 0, "Should detect boundary crossings");
            Assert.IsTrue(crossedBoundaries.Contains(BoundaryDirection.XPositive), "Should cross X+ boundary");
            Assert.IsTrue(crossedBoundaries.Contains(BoundaryDirection.YPositive), "Should cross Y+ boundary");
            Assert.IsTrue(crossedBoundaries.Contains(BoundaryDirection.ZPositive), "Should cross Z+ boundary");
        }

        #endregion

        #region Local Position Tests

        [Test]
        public void Zone3D_GetLocalPosition_CalculatesCorrectly()
        {
            // Arrange
            Vector3 worldPos = new Vector3(225f, 150f, -325f);

            // Act
            Vector3 localPos = Zone3D.GetLocalPositionInChunk(worldPos, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(25f, localPos.x, EPSILON, "Local X should be 25");
            Assert.AreEqual(50f, localPos.y, EPSILON, "Local Y should be 50");
            Assert.AreEqual(75f, localPos.z, EPSILON, "Local Z should be 75");
        }

        [Test]
        public void Zone3D_GetLocalPosition_BoundaryPosition_ReturnsZero()
        {
            // Arrange - position exactly on chunk origin
            Vector3 worldPos = new Vector3(200f, -100f, 300f);

            // Act
            Vector3 localPos = Zone3D.GetLocalPositionInChunk(worldPos, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(0f, localPos.x, EPSILON, "Local X should be 0");
            Assert.AreEqual(0f, localPos.y, EPSILON, "Local Y should be 0");
            Assert.AreEqual(0f, localPos.z, EPSILON, "Local Z should be 0");
        }

        #endregion

        #region Distance Tests

        [Test]
        public void Zone3D_ManhattanDistance_CalculatesCorrectly()
        {
            // Arrange
            ChunkCoordinate chunk1 = new ChunkCoordinate(0, 0, 0);
            ChunkCoordinate chunk2 = new ChunkCoordinate(3, 2, -4);

            // Act
            int distance = Zone3D.ManhattanDistance(chunk1, chunk2);

            // Assert
            Assert.AreEqual(9, distance, "Manhattan distance should be |3-0| + |2-0| + |-4-0| = 9");
        }

        [Test]
        public void Zone3D_ChunkDistance_CalculatesCorrectly()
        {
            // Arrange
            ChunkCoordinate chunk1 = new ChunkCoordinate(0, 0, 0);
            ChunkCoordinate chunk2 = new ChunkCoordinate(3, 4, 0);

            // Act
            float distance = Zone3D.EuclideanDistance(chunk1, chunk2);

            // Assert
            Assert.AreEqual(5f, distance, EPSILON, "Euclidean distance should be sqrt(9 + 16) = 5");
        }

        #endregion

        #region Edge Cases

        [Test]
        public void Zone3D_ZeroChunkSize_ThrowsException()
        {
            // Arrange
            Vector3 position = Vector3.zero;

            // Act & Assert
            Assert.Throws<System.ArgumentException>(() => Zone3D.WorldToChunk(position, 0f));
        }

        [Test]
        public void Zone3D_NegativeChunkSize_ThrowsException()
        {
            // Arrange
            Vector3 position = Vector3.zero;

            // Act & Assert
            Assert.Throws<System.ArgumentException>(() => Zone3D.WorldToChunk(position, -100f));
        }

        [Test]
        public void Zone3D_VeryLargeCoordinates_HandlesCorrectly()
        {
            // Arrange
            Vector3 position = new Vector3(1000000f, -1000000f, 1000000f);

            // Act
            ChunkCoordinate chunk = Zone3D.WorldToChunk(position, CHUNK_SIZE);
            Vector3 roundTrip = Zone3D.ChunkToWorld(chunk, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(10000, chunk.X);
            Assert.AreEqual(-10000, chunk.Y);
            Assert.AreEqual(10000, chunk.Z);
            Assert.IsTrue((roundTrip - position).magnitude < CHUNK_SIZE, "Should handle large coordinates");
        }

        #endregion
    }
}
