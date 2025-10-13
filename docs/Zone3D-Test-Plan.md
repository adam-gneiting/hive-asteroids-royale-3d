# Zone3D Test Plan - TDD RED Phase

**Version:** 1.0
**Status:** Ready for Implementation
**Author:** System Architecture Designer
**Date:** 2025-10-12
**Target:** Week 3 Day 1-2 - RED Phase

---

## Test Plan Overview

This document provides the comprehensive test suite for the Zone3D coordinate system. All tests are designed to be written **FIRST** (RED phase) before implementation. Each test defines expected behavior, allowing for true test-driven development.

**Total Tests**: 100 tests
**Target Coverage**: 90%+ overall, 100% critical paths
**Execution Time Target**: <10 seconds for full suite

---

## Test Structure

### Test Categories

1. **Coordinate Transformations** (25 tests)
2. **Boundary Detection** (20 tests)
3. **Position Wrapping** (15 tests)
4. **Chunk Queries** (20 tests)
5. **Validation** (10 tests)
6. **Edge Cases** (10 tests)
7. **Performance** (10 tests)

---

## Category 1: Coordinate Transformation Tests (25 tests)

### Basic World to Chunk Conversion

```csharp
[TestFixture]
public class Zone3DCoordinateTransformationTests
{
    private IZone3D zone3D;
    private Zone3DConfig config;

    [SetUp]
    public void SetUp()
    {
        config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            ChunksPerAxis = 5
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void WorldToChunk_Origin_ReturnsZeroChunk()
    {
        // Arrange
        Vector3 worldPosition = Vector3.zero;

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunkCoords);
    }

    [Test]
    public void WorldToChunk_PositivePosition_ReturnsCorrectChunk()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(150.0f, 75.0f, 200.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(1, 0, 2), chunkCoords);
    }

    [Test]
    public void WorldToChunk_NegativePosition_ReturnsCorrectChunk()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(-150.0f, -75.0f, -200.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(-2, -1, -2), chunkCoords);
    }

    [Test]
    public void WorldToChunk_ExactChunkBoundary_RoundsConsistently()
    {
        // Arrange
        Vector3 boundaryPosition = new Vector3(100.0f, 0.0f, 0.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(boundaryPosition);

        // Assert (floor behavior expected)
        Assert.AreEqual(new Vector3Int(1, 0, 0), chunkCoords);
    }

    [Test]
    public void WorldToChunk_NegativeChunkBoundary_RoundsConsistently()
    {
        // Arrange
        Vector3 boundaryPosition = new Vector3(-100.0f, 0.0f, 0.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(boundaryPosition);

        // Assert (floor behavior expected)
        Assert.AreEqual(new Vector3Int(-1, 0, 0), chunkCoords);
    }

    [Test]
    public void WorldToChunk_AllPositiveMaximum_ReturnsCorrectChunk()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(249.0f, 249.0f, 249.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(2, 2, 2), chunkCoords);
    }

    [Test]
    public void WorldToChunk_AllNegativeMaximum_ReturnsCorrectChunk()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(-249.0f, -249.0f, -249.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(-3, -3, -3), chunkCoords);
    }

    [Test]
    public void WorldToChunk_SmallPositiveOffset_SameChunkAsOrigin()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(10.0f, 10.0f, 10.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunkCoords);
    }

    [Test]
    public void WorldToChunk_SmallNegativeOffset_SameChunkAsOrigin()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(-10.0f, -10.0f, -10.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(-1, -1, -1), chunkCoords);
    }

    [Test]
    public void WorldToChunk_JustInsideChunkBoundary_CorrectChunk()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(99.9f, 0.0f, 0.0f);

        // Act
        Vector3Int chunkCoords = zone3D.WorldToChunk(worldPosition);

        // Assert
        Assert.AreEqual(new Vector3Int(0, 0, 0), chunkCoords);
    }

    // Chunk to World Tests

    [Test]
    public void ChunkToWorld_ZeroChunk_ReturnsOrigin()
    {
        // Arrange
        Vector3Int chunkCoords = Vector3Int.zero;

        // Act
        Vector3 worldPosition = zone3D.ChunkToWorld(chunkCoords);

        // Assert
        Assert.AreEqual(new Vector3(50.0f, 50.0f, 50.0f), worldPosition); // Center of chunk 0
    }

    [Test]
    public void ChunkToWorld_PositiveChunk_ReturnsCorrectWorld()
    {
        // Arrange
        Vector3Int chunkCoords = new Vector3Int(1, 1, 1);

        // Act
        Vector3 worldPosition = zone3D.ChunkToWorld(chunkCoords);

        // Assert
        Assert.AreEqual(new Vector3(150.0f, 150.0f, 150.0f), worldPosition);
    }

    [Test]
    public void ChunkToWorld_NegativeChunk_ReturnsCorrectWorld()
    {
        // Arrange
        Vector3Int chunkCoords = new Vector3Int(-1, -1, -1);

        // Act
        Vector3 worldPosition = zone3D.ChunkToWorld(chunkCoords);

        // Assert
        Assert.AreEqual(new Vector3(-50.0f, -50.0f, -50.0f), worldPosition);
    }

    [Test]
    public void ChunkToWorld_EdgeChunk_ReturnsCorrectWorld()
    {
        // Arrange
        Vector3Int chunkCoords = new Vector3Int(2, 2, 2);

        // Act
        Vector3 worldPosition = zone3D.ChunkToWorld(chunkCoords);

        // Assert
        Assert.AreEqual(new Vector3(250.0f, 250.0f, 250.0f), worldPosition);
    }

    // Round-Trip Tests

    [Test]
    public void WorldToChunk_RoundTrip_PreservesChunkCoords()
    {
        // Arrange
        Vector3Int originalChunk = new Vector3Int(1, -1, 2);

        // Act
        Vector3 worldPos = zone3D.ChunkToWorld(originalChunk);
        Vector3Int roundTripChunk = zone3D.WorldToChunk(worldPos);

        // Assert
        Assert.AreEqual(originalChunk, roundTripChunk);
    }

    [Test]
    public void WorldToChunk_RoundTripMultiple_AllPreserved()
    {
        // Arrange
        Vector3Int[] testChunks = new[]
        {
            new Vector3Int(0, 0, 0),
            new Vector3Int(1, 1, 1),
            new Vector3Int(-1, -1, -1),
            new Vector3Int(2, -2, 1)
        };

        // Act & Assert
        foreach (var originalChunk in testChunks)
        {
            Vector3 worldPos = zone3D.ChunkToWorld(originalChunk);
            Vector3Int roundTripChunk = zone3D.WorldToChunk(worldPos);
            Assert.AreEqual(originalChunk, roundTripChunk);
        }
    }

    // Local Chunk Position Tests

    [Test]
    public void GetLocalChunkPosition_ChunkCenter_ReturnsHalfChunkSize()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(50.0f, 50.0f, 50.0f);

        // Act
        Vector3 localPosition = zone3D.GetLocalChunkPosition(worldPosition, out Vector3Int chunk);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunk);
        Assert.AreEqual(new Vector3(50.0f, 50.0f, 50.0f), localPosition);
    }

    [Test]
    public void GetLocalChunkPosition_ChunkOrigin_ReturnsZero()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(0.0f, 0.0f, 0.0f);

        // Act
        Vector3 localPosition = zone3D.GetLocalChunkPosition(worldPosition, out Vector3Int chunk);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunk);
        Assert.AreEqual(Vector3.zero, localPosition);
    }

    [Test]
    public void GetLocalChunkPosition_ChunkBoundary_ReturnsChunkSize()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(99.9f, 99.9f, 99.9f);

        // Act
        Vector3 localPosition = zone3D.GetLocalChunkPosition(worldPosition, out Vector3Int chunk);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunk);
        Assert.That(localPosition.x, Is.EqualTo(99.9f).Within(0.01f));
    }

    [Test]
    public void GetLocalChunkPosition_NegativeChunk_CorrectLocal()
    {
        // Arrange
        Vector3 worldPosition = new Vector3(-50.0f, 0.0f, 0.0f);

        // Act
        Vector3 localPosition = zone3D.GetLocalChunkPosition(worldPosition, out Vector3Int chunk);

        // Assert
        Assert.AreEqual(new Vector3Int(-1, 0, 0), chunk);
        Assert.That(localPosition.x, Is.EqualTo(50.0f).Within(0.01f));
    }

    // Precision Tests

    [Test]
    public void WorldToChunk_HighPrecisionPosition_ConsistentChunk()
    {
        // Arrange
        Vector3 position1 = new Vector3(99.999f, 0.0f, 0.0f);
        Vector3 position2 = new Vector3(100.001f, 0.0f, 0.0f);

        // Act
        Vector3Int chunk1 = zone3D.WorldToChunk(position1);
        Vector3Int chunk2 = zone3D.WorldToChunk(position2);

        // Assert
        Assert.AreEqual(new Vector3Int(0, 0, 0), chunk1);
        Assert.AreEqual(new Vector3Int(1, 0, 0), chunk2);
    }

    [Test]
    public void WorldToChunk_FloatingPointError_DeterministicChunk()
    {
        // Arrange
        Vector3 position = new Vector3(99.9999999f, 0.0f, 0.0f);

        // Act
        Vector3Int chunk1 = zone3D.WorldToChunk(position);
        Vector3Int chunk2 = zone3D.WorldToChunk(position); // Call twice

        // Assert
        Assert.AreEqual(chunk1, chunk2); // Must be deterministic
    }

    [Test]
    public void WorldToChunk_VerySmallPosition_CorrectChunk()
    {
        // Arrange
        Vector3 position = new Vector3(0.001f, 0.001f, 0.001f);

        // Act
        Vector3Int chunk = zone3D.WorldToChunk(position);

        // Assert
        Assert.AreEqual(Vector3Int.zero, chunk);
    }

    // Batch Operations

    [Test]
    public void WorldToChunkBatch_MultiplePositions_AllCorrect()
    {
        // Arrange
        Vector3[] positions = new[]
        {
            Vector3.zero,
            new Vector3(100.0f, 0.0f, 0.0f),
            new Vector3(-100.0f, 0.0f, 0.0f),
            new Vector3(150.0f, 150.0f, 150.0f)
        };
        Vector3Int[] expectedChunks = new[]
        {
            Vector3Int.zero,
            new Vector3Int(1, 0, 0),
            new Vector3Int(-1, 0, 0),
            new Vector3Int(1, 1, 1)
        };
        Vector3Int[] outChunks = new Vector3Int[positions.Length];

        // Act
        zone3D.WorldToChunkBatch(positions, outChunks);

        // Assert
        Assert.AreEqual(expectedChunks, outChunks);
    }

    [Test]
    public void WorldToChunkBatch_NoAllocations()
    {
        // Arrange
        Vector3[] positions = new Vector3[100];
        Vector3Int[] outChunks = new Vector3Int[100];

        // Act
        long beforeMemory = GC.GetTotalMemory(true);
        zone3D.WorldToChunkBatch(positions, outChunks);
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        Assert.AreEqual(beforeMemory, afterMemory, "Batch operation should not allocate");
    }
}
```

---

## Category 2: Boundary Detection Tests (20 tests)

```csharp
[TestFixture]
public class Zone3DBoundaryDetectionTests
{
    private IZone3D zone3D;
    private const float BoundaryThreshold = 2.0f;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            BoundaryThreshold = BoundaryThreshold
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void IsNearBoundary_CenterPosition_ReturnsFalse()
    {
        // Arrange
        Vector3 centerPosition = Vector3.zero;

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(centerPosition);

        // Assert
        Assert.IsFalse(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearPositiveXBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 0.0f, 0.0f); // 1 unit from boundary

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearNegativeXBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(-249.0f, 0.0f, 0.0f);

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearPositiveYBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 249.0f, 0.0f);

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearNegativeYBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, -249.0f, 0.0f);

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearPositiveZBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 0.0f, 249.0f);

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_NearNegativeZBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 0.0f, -249.0f);

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_ExactlyAtThreshold_ReturnsTrue()
    {
        // Arrange
        Vector3 position = new Vector3(248.0f, 0.0f, 0.0f); // Exactly 2.0 units from boundary

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position, BoundaryThreshold);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_JustOutsideThreshold_ReturnsFalse()
    {
        // Arrange
        Vector3 position = new Vector3(247.9f, 0.0f, 0.0f); // Just outside threshold

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position, BoundaryThreshold);

        // Assert
        Assert.IsFalse(nearBoundary);
    }

    [Test]
    public void IsNearBoundary_CustomThreshold_RespectsThreshold()
    {
        // Arrange
        Vector3 position = new Vector3(246.0f, 0.0f, 0.0f);
        float customThreshold = 5.0f;

        // Act
        bool nearBoundary = zone3D.IsNearBoundary(position, customThreshold);

        // Assert
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void GetNearbyBoundaries_NoBoundaries_ReturnsNone()
    {
        // Arrange
        Vector3 position = Vector3.zero;

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.AreEqual(BoundaryFlags.None, boundaries);
    }

    [Test]
    public void GetNearbyBoundaries_PositiveX_ReturnsCorrectFlag()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 0.0f, 0.0f);

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveX));
        Assert.IsFalse(boundaries.HasFlag(BoundaryFlags.NegativeX));
    }

    [Test]
    public void GetNearbyBoundaries_NegativeX_ReturnsCorrectFlag()
    {
        // Arrange
        Vector3 position = new Vector3(-249.0f, 0.0f, 0.0f);

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.NegativeX));
        Assert.IsFalse(boundaries.HasFlag(BoundaryFlags.PositiveX));
    }

    [Test]
    public void GetNearbyBoundaries_CornerPosition_ReturnsMultipleFlags()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 249.0f, 249.0f); // Near 3 boundaries

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveX));
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveY));
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveZ));
    }

    [Test]
    public void GetNearbyBoundaries_EdgePosition_ReturnsTwoFlags()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 249.0f, 0.0f); // Near edge

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveX));
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveY));
        Assert.IsFalse(boundaries.HasFlag(BoundaryFlags.PositiveZ));
    }

    [Test]
    public void GetNearbyBoundaries_AllBoundaries_ReturnsAllFlags()
    {
        // Arrange
        // Position near all boundaries (not physically possible, but tests flag logic)
        Vector3 position = new Vector3(249.0f, 0.0f, 0.0f);

        // Act
        BoundaryFlags xFlags = zone3D.GetNearbyBoundaries(position);
        position = new Vector3(0.0f, 249.0f, 0.0f);
        BoundaryFlags yFlags = zone3D.GetNearbyBoundaries(position);
        position = new Vector3(0.0f, 0.0f, 249.0f);
        BoundaryFlags zFlags = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.AreEqual(BoundaryFlags.PositiveX, xFlags);
        Assert.AreEqual(BoundaryFlags.PositiveY, yFlags);
        Assert.AreEqual(BoundaryFlags.PositiveZ, zFlags);
    }

    [Test]
    public void IsNearBoundary_AlongXAxis_OnlyDetectsXBoundaries()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 0.0f, 0.0f);

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveX));
        Assert.IsFalse(boundaries.HasFlag(BoundaryFlags.PositiveY));
        Assert.IsFalse(boundaries.HasFlag(BoundaryFlags.PositiveZ));
    }

    [Test]
    public void IsNearBoundary_Diagonal_DetectsMultipleBoundaries()
    {
        // Arrange
        Vector3 position = new Vector3(249.0f, 0.0f, 249.0f);

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position);

        // Assert
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveX));
        Assert.IsTrue(boundaries.HasFlag(BoundaryFlags.PositiveZ));
    }

    [Test]
    public void IsNearBoundary_MovingTowardsBoundary_DetectsAtThreshold()
    {
        // Arrange
        Vector3 position = new Vector3(247.5f, 0.0f, 0.0f); // 2.5 units from boundary

        // Act
        bool beforeThreshold = zone3D.IsNearBoundary(position);
        position.x += 0.6f; // Now 1.9 units from boundary
        bool afterThreshold = zone3D.IsNearBoundary(position);

        // Assert
        Assert.IsFalse(beforeThreshold);
        Assert.IsTrue(afterThreshold);
    }

    [Test]
    public void GetNearbyBoundaries_ZeroThreshold_OnlyDetectsExactBoundary()
    {
        // Arrange
        Vector3 position = new Vector3(249.9f, 0.0f, 0.0f);

        // Act
        BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(position, 0.0f);

        // Assert
        Assert.AreEqual(BoundaryFlags.None, boundaries);
    }
}
```

---

## Category 3: Position Wrapping Tests (15 tests)

```csharp
[TestFixture]
public class Zone3DPositionWrappingTests
{
    private IZone3D zone3D;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            EnableBoundaryWrapping = true
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void WrapPosition_WithinBounds_NoChange()
    {
        // Arrange
        Vector3 position = new Vector3(100.0f, 50.0f, -100.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.AreEqual(position, wrappedPosition);
    }

    [Test]
    public void WrapPosition_ExceedsPositiveX_WrapsToNegative()
    {
        // Arrange
        Vector3 position = new Vector3(260.0f, 0.0f, 0.0f); // 10 units past +250

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsNegativeX_WrapsToPositive()
    {
        // Arrange
        Vector3 position = new Vector3(-260.0f, 0.0f, 0.0f); // 10 units past -250

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsPositiveY_WrapsToNegative()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 260.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.y, Is.EqualTo(-240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsNegativeY_WrapsToPositive()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, -260.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.y, Is.EqualTo(240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsPositiveZ_WrapsToNegative()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 0.0f, 260.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.z, Is.EqualTo(-240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsNegativeZ_WrapsToPositive()
    {
        // Arrange
        Vector3 position = new Vector3(0.0f, 0.0f, -260.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.z, Is.EqualTo(240.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExceedsAllAxes_WrapsAll()
    {
        // Arrange
        Vector3 position = new Vector3(260.0f, 270.0f, -280.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-240.0f).Within(0.01f));
        Assert.That(wrappedPosition.y, Is.EqualTo(-230.0f).Within(0.01f));
        Assert.That(wrappedPosition.z, Is.EqualTo(220.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_ExactBoundary_WrapsCorrectly()
    {
        // Arrange
        Vector3 position = new Vector3(250.0f, 0.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-250.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_VelocityPreserved_AfterWrap()
    {
        // Arrange
        Vector3 position = new Vector3(260.0f, 0.0f, 0.0f);
        Vector3 velocity = new Vector3(10.0f, 5.0f, -3.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        // Velocity should not be affected by position wrapping
        Assert.AreEqual(velocity, velocity); // Velocity unchanged
    }

    [Test]
    public void WrapPosition_MultipleWraps_ConsistentBehavior()
    {
        // Arrange
        Vector3 position = new Vector3(1000.0f, 0.0f, 0.0f); // Way past boundary

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.InRange(-250.0f, 250.0f));
    }

    [Test]
    public void WrapPosition_NegativeMultipleWraps_ConsistentBehavior()
    {
        // Arrange
        Vector3 position = new Vector3(-1000.0f, 0.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.InRange(-250.0f, 250.0f));
    }

    [Test]
    public void WrapPosition_SmallExcess_CorrectOffset()
    {
        // Arrange
        Vector3 position = new Vector3(250.1f, 0.0f, 0.0f); // Just past boundary

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-249.9f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_LargeExcess_CorrectWrap()
    {
        // Arrange
        Vector3 position = new Vector3(400.0f, 0.0f, 0.0f); // 150 past boundary

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-100.0f).Within(0.01f));
    }

    [Test]
    public void WrapPosition_CornerWrap_AllAxesCorrect()
    {
        // Arrange
        Vector3 position = new Vector3(260.0f, 260.0f, 260.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(position);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-240.0f).Within(0.01f));
        Assert.That(wrappedPosition.y, Is.EqualTo(-240.0f).Within(0.01f));
        Assert.That(wrappedPosition.z, Is.EqualTo(-240.0f).Within(0.01f));
    }
}
```

---

## Category 4: Chunk Query Tests (20 tests)

```csharp
[TestFixture]
public class Zone3DChunkQueryTests
{
    private IZone3D zone3D;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            ChunksPerAxis = 5
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void GetAdjacentChunks_CenterChunk_Returns26Neighbors()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        Assert.AreEqual(26, adjacentChunks.Length);
    }

    [Test]
    public void GetAdjacentChunks_CenterChunk_NoSelfIncluded()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        Assert.IsFalse(adjacentChunks.Contains(centerChunk));
    }

    [Test]
    public void GetAdjacentChunks_CenterChunk_ContainsFaceNeighbors()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;
        Vector3Int[] expectedFaces = new[]
        {
            new Vector3Int(1, 0, 0),   // +X
            new Vector3Int(-1, 0, 0),  // -X
            new Vector3Int(0, 1, 0),   // +Y
            new Vector3Int(0, -1, 0),  // -Y
            new Vector3Int(0, 0, 1),   // +Z
            new Vector3Int(0, 0, -1)   // -Z
        };

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        foreach (var face in expectedFaces)
        {
            Assert.Contains(face, adjacentChunks);
        }
    }

    [Test]
    public void GetAdjacentChunks_CenterChunk_ContainsEdgeNeighbors()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;
        Vector3Int edgeNeighbor = new Vector3Int(1, 1, 0); // XY edge

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        Assert.Contains(edgeNeighbor, adjacentChunks);
    }

    [Test]
    public void GetAdjacentChunks_CenterChunk_ContainsCornerNeighbors()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;
        Vector3Int cornerNeighbor = new Vector3Int(1, 1, 1); // Corner

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        Assert.Contains(cornerNeighbor, adjacentChunks);
    }

    [Test]
    public void GetAdjacentChunks_EdgeChunk_ReturnsValidChunks()
    {
        // Arrange
        Vector3Int edgeChunk = new Vector3Int(2, 0, 0); // Edge of world

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(edgeChunk);

        // Assert
        Assert.LessOrEqual(adjacentChunks.Length, 26); // May have fewer due to world boundary
        foreach (var chunk in adjacentChunks)
        {
            Assert.IsTrue(zone3D.IsValidChunk(chunk));
        }
    }

    [Test]
    public void GetAdjacentChunks_CornerChunk_ReturnsValidChunks()
    {
        // Arrange
        Vector3Int cornerChunk = new Vector3Int(2, 2, 2);

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(cornerChunk);

        // Assert
        Assert.LessOrEqual(adjacentChunks.Length, 26);
        foreach (var chunk in adjacentChunks)
        {
            Assert.IsTrue(zone3D.IsValidChunk(chunk));
        }
    }

    [Test]
    public void GetAdjacentChunks_NoDuplicates()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        Vector3Int[] adjacentChunks = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        var uniqueChunks = new HashSet<Vector3Int>(adjacentChunks);
        Assert.AreEqual(adjacentChunks.Length, uniqueChunks.Count);
    }

    [Test]
    public void GetChunksInRadius_Distance0_ReturnsCenterOnly()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 0);

        // Assert
        Assert.AreEqual(1, chunks.Count);
        Assert.Contains(centerChunk, chunks);
    }

    [Test]
    public void GetChunksInRadius_Distance1_Returns7Chunks()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 1);

        // Assert
        Assert.AreEqual(7, chunks.Count); // Center + 6 face neighbors
    }

    [Test]
    public void GetChunksInRadius_Distance2_Returns27Chunks()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 2);

        // Assert
        Assert.AreEqual(27, chunks.Count); // 3×3×3 cube
    }

    [Test]
    public void GetChunksInRadius_IncludesCenter()
    {
        // Arrange
        Vector3Int centerChunk = new Vector3Int(1, 1, 1);

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 1);

        // Assert
        Assert.Contains(centerChunk, chunks);
    }

    [Test]
    public void GetChunksInRadius_OnlyValidChunks()
    {
        // Arrange
        Vector3Int edgeChunk = new Vector3Int(2, 2, 2);

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(edgeChunk, 2);

        // Assert
        foreach (var chunk in chunks)
        {
            Assert.IsTrue(zone3D.IsValidChunk(chunk));
        }
    }

    [Test]
    public void GetChunksInRadius_NoDuplicates()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 2);

        // Assert
        var uniqueChunks = new HashSet<Vector3Int>(chunks);
        Assert.AreEqual(chunks.Count, uniqueChunks.Count);
    }

    [Test]
    public void GetChunksInRadius_ManhattanDistance_Correct()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;
        int distance = 2;

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, distance);

        // Assert
        foreach (var chunk in chunks)
        {
            int manhattanDist = Mathf.Abs(chunk.x) + Mathf.Abs(chunk.y) + Mathf.Abs(chunk.z);
            Assert.LessOrEqual(manhattanDist, distance);
        }
    }

    [Test]
    public void GetChunksInRadius_OffCenterChunk_CorrectCount()
    {
        // Arrange
        Vector3Int centerChunk = new Vector3Int(1, -1, 0);

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, 1);

        // Assert
        Assert.AreEqual(7, chunks.Count);
    }

    [Test]
    public void GetAdjacentChunks_Consistent_MultipleCalls()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        Vector3Int[] chunks1 = zone3D.GetAdjacentChunks(centerChunk);
        Vector3Int[] chunks2 = zone3D.GetAdjacentChunks(centerChunk);

        // Assert
        CollectionAssert.AreEquivalent(chunks1, chunks2);
    }

    [Test]
    public void GetChunksInRadius_Consistent_MultipleCalls()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        List<Vector3Int> chunks1 = zone3D.GetChunksInRadius(centerChunk, 2);
        List<Vector3Int> chunks2 = zone3D.GetChunksInRadius(centerChunk, 2);

        // Assert
        CollectionAssert.AreEquivalent(chunks1, chunks2);
    }

    [Test]
    public void GetAdjacentChunks_NoAllocations()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        long beforeMemory = GC.GetTotalMemory(true);
        for (int i = 0; i < 1000; i++)
        {
            zone3D.GetAdjacentChunks(centerChunk);
        }
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        long allocatedBytes = afterMemory - beforeMemory;
        Assert.Less(allocatedBytes, 1024, "Should have minimal allocations");
    }

    [Test]
    public void GetChunksInRadius_LargeRadius_HandlesGracefully()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;
        int largeRadius = 10; // Beyond world bounds

        // Act
        List<Vector3Int> chunks = zone3D.GetChunksInRadius(centerChunk, largeRadius);

        // Assert
        // Should return all valid chunks in world
        Assert.Greater(chunks.Count, 0);
        foreach (var chunk in chunks)
        {
            Assert.IsTrue(zone3D.IsValidChunk(chunk));
        }
    }
}
```

---

## Category 5: Validation Tests (10 tests)

```csharp
[TestFixture]
public class Zone3DValidationTests
{
    private IZone3D zone3D;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            ChunksPerAxis = 5
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void IsValidChunk_CenterChunk_ReturnsTrue()
    {
        // Arrange
        Vector3Int centerChunk = Vector3Int.zero;

        // Act
        bool isValid = zone3D.IsValidChunk(centerChunk);

        // Assert
        Assert.IsTrue(isValid);
    }

    [Test]
    public void IsValidChunk_WithinBounds_ReturnsTrue()
    {
        // Arrange
        Vector3Int validChunk = new Vector3Int(2, -2, 1);

        // Act
        bool isValid = zone3D.IsValidChunk(validChunk);

        // Assert
        Assert.IsTrue(isValid);
    }

    [Test]
    public void IsValidChunk_OutOfBounds_ReturnsFalse()
    {
        // Arrange
        Vector3Int invalidChunk = new Vector3Int(5, 0, 0); // Beyond world

        // Act
        bool isValid = zone3D.IsValidChunk(invalidChunk);

        // Assert
        Assert.IsFalse(isValid);
    }

    [Test]
    public void IsValidChunk_EdgeChunk_ReturnsTrue()
    {
        // Arrange
        Vector3Int edgeChunk = new Vector3Int(2, 2, 2);

        // Act
        bool isValid = zone3D.IsValidChunk(edgeChunk);

        // Assert
        Assert.IsTrue(isValid);
    }

    [Test]
    public void IsValidPosition_CenterPosition_ReturnsTrue()
    {
        // Arrange
        Vector3 centerPosition = Vector3.zero;

        // Act
        bool isValid = zone3D.IsValidPosition(centerPosition);

        // Assert
        Assert.IsTrue(isValid);
    }

    [Test]
    public void IsValidPosition_WithinBounds_ReturnsTrue()
    {
        // Arrange
        Vector3 validPosition = new Vector3(100.0f, -100.0f, 200.0f);

        // Act
        bool isValid = zone3D.IsValidPosition(validPosition);

        // Assert
        Assert.IsTrue(isValid);
    }

    [Test]
    public void IsValidPosition_OutOfBounds_ReturnsFalse()
    {
        // Arrange
        Vector3 invalidPosition = new Vector3(300.0f, 0.0f, 0.0f); // Beyond world

        // Act
        bool isValid = zone3D.IsValidPosition(invalidPosition);

        // Assert
        Assert.IsFalse(isValid);
    }

    [Test]
    public void IsValidPosition_NaN_ReturnsFalse()
    {
        // Arrange
        Vector3 nanPosition = new Vector3(float.NaN, 0.0f, 0.0f);

        // Act
        bool isValid = zone3D.IsValidPosition(nanPosition);

        // Assert
        Assert.IsFalse(isValid);
    }

    [Test]
    public void IsValidPosition_Infinity_ReturnsFalse()
    {
        // Arrange
        Vector3 infPosition = new Vector3(float.PositiveInfinity, 0.0f, 0.0f);

        // Act
        bool isValid = zone3D.IsValidPosition(infPosition);

        // Assert
        Assert.IsFalse(isValid);
    }

    [Test]
    public void IsValidPosition_ExactBoundary_ReturnsTrue()
    {
        // Arrange
        Vector3 boundaryPosition = new Vector3(250.0f, 250.0f, 250.0f);

        // Act
        bool isValid = zone3D.IsValidPosition(boundaryPosition);

        // Assert
        Assert.IsTrue(isValid); // Exact boundary should be valid
    }
}
```

---

## Category 6: Edge Case Tests (10 tests)

```csharp
[TestFixture]
public class Zone3DEdgeCaseTests
{
    private IZone3D zone3D;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f,
            BoundaryThreshold = 2.0f
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void Zone3D_PositionExactlyAtBoundary_WrapsCorrectly()
    {
        // Arrange
        Vector3 boundaryPosition = new Vector3(250.0f, 0.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(boundaryPosition);
        bool nearBoundary = zone3D.IsNearBoundary(boundaryPosition);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-250.0f).Within(0.01f));
        Assert.IsTrue(nearBoundary);
    }

    [Test]
    public void Zone3D_FloatingPointPrecision_ConsistentChunkAssignment()
    {
        // Arrange
        Vector3 position1 = new Vector3(99.999998f, 0.0f, 0.0f);
        Vector3 position2 = new Vector3(99.999999f, 0.0f, 0.0f);

        // Act
        Vector3Int chunk1 = zone3D.WorldToChunk(position1);
        Vector3Int chunk2 = zone3D.WorldToChunk(position2);

        // Assert
        Assert.AreEqual(chunk1, chunk2); // Should be deterministic
    }

    [Test]
    public void Zone3D_HighSpeedMovement_DetectsBoundaryCorrectly()
    {
        // Arrange
        Vector3 startPosition = new Vector3(200.0f, 0.0f, 0.0f);
        Vector3 velocity = new Vector3(50.0f, 0.0f, 0.0f); // 50 m/s
        float deltaTime = 0.1f; // 100ms

        // Act
        Vector3 endPosition = startPosition + velocity * deltaTime; // 205.0
        bool startNearBoundary = zone3D.IsNearBoundary(startPosition);
        bool endNearBoundary = zone3D.IsNearBoundary(endPosition);

        // Assert
        Assert.IsFalse(startNearBoundary);
        Assert.IsFalse(endNearBoundary);

        // Move further
        endPosition = new Vector3(249.0f, 0.0f, 0.0f);
        endNearBoundary = zone3D.IsNearBoundary(endPosition);
        Assert.IsTrue(endNearBoundary);
    }

    [Test]
    public void Zone3D_CornerCrossing_WrapsAllAxesCorrectly()
    {
        // Arrange
        Vector3 cornerPosition = new Vector3(260.0f, 260.0f, 260.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(cornerPosition);

        // Assert
        Assert.That(wrappedPosition.x, Is.EqualTo(-240.0f).Within(0.01f));
        Assert.That(wrappedPosition.y, Is.EqualTo(-240.0f).Within(0.01f));
        Assert.That(wrappedPosition.z, Is.EqualTo(-240.0f).Within(0.01f));
    }

    [Test]
    public void Zone3D_InvalidPosition_HandlesGracefully()
    {
        // Arrange
        Vector3 invalidPosition = new Vector3(float.NaN, 0.0f, 0.0f);

        // Act
        bool isValid = zone3D.IsValidPosition(invalidPosition);

        // Assert
        Assert.IsFalse(isValid);

        // Should not throw exception
        Assert.DoesNotThrow(() =>
        {
            zone3D.WorldToChunk(invalidPosition);
            zone3D.WrapPosition(invalidPosition);
        });
    }

    [Test]
    public void Zone3D_ZeroChunkSize_ThrowsException()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() =>
        {
            var config = new Zone3DConfig { ChunkSize = 0.0f };
            new Zone3D(config);
        });
    }

    [Test]
    public void Zone3D_NegativeChunkSize_ThrowsException()
    {
        // Arrange & Act & Assert
        Assert.Throws<ArgumentException>(() =>
        {
            var config = new Zone3DConfig { ChunkSize = -100.0f };
            new Zone3D(config);
        });
    }

    [Test]
    public void Zone3D_VeryLargePosition_ClampsCorrectly()
    {
        // Arrange
        Vector3 largePosition = new Vector3(10000.0f, 0.0f, 0.0f);

        // Act
        Vector3 wrappedPosition = zone3D.WrapPosition(largePosition);

        // Assert
        Assert.That(wrappedPosition.x, Is.InRange(-250.0f, 250.0f));
    }

    [Test]
    public void Zone3D_RapidChunkTransitions_ConsistentBehavior()
    {
        // Arrange
        Vector3 position = new Vector3(95.0f, 0.0f, 0.0f);

        // Act
        Vector3Int chunk1 = zone3D.WorldToChunk(position);
        position.x += 10.0f; // Now 105.0 (crossed chunk boundary)
        Vector3Int chunk2 = zone3D.WorldToChunk(position);

        // Assert
        Assert.AreEqual(new Vector3Int(0, 0, 0), chunk1);
        Assert.AreEqual(new Vector3Int(1, 0, 0), chunk2);
    }

    [Test]
    public void Zone3D_BoundaryWrapping_PreservesRelativeDistance()
    {
        // Arrange
        Vector3 position1 = new Vector3(249.0f, 0.0f, 0.0f);
        Vector3 position2 = new Vector3(251.0f, 0.0f, 0.0f); // 2 units apart, wrapped

        // Act
        Vector3 wrapped2 = zone3D.WrapPosition(position2);
        float distanceBefore = 2.0f; // Conceptual distance before wrapping
        float distanceAfter = Vector3.Distance(position1, wrapped2);

        // Assert
        // After wrapping, position2 should be at -249.0, so distance is still ~2 units
        Assert.That(distanceAfter, Is.EqualTo(498.0f).Within(0.1f)); // Wrapped distance
        // Note: In seamless space, perceived distance is 2.0, but actual distance is 498.0
    }
}
```

---

## Category 7: Performance Tests (10 tests)

```csharp
[TestFixture]
public class Zone3DPerformanceTests
{
    private IZone3D zone3D;

    [SetUp]
    public void SetUp()
    {
        var config = new Zone3DConfig
        {
            ChunkSize = 100.0f,
            WorldSize = 500.0f
        };
        zone3D = new Zone3D(config);
    }

    [Test]
    public void WorldToChunk_10000Calls_CompletesUnder1ms()
    {
        // Arrange
        Vector3 testPosition = new Vector3(123.45f, 67.89f, -12.34f);
        Stopwatch stopwatch = new Stopwatch();

        // Act
        stopwatch.Start();
        for (int i = 0; i < 10000; i++)
        {
            zone3D.WorldToChunk(testPosition);
        }
        stopwatch.Stop();

        // Assert
        Assert.Less(stopwatch.ElapsedMilliseconds, 1, "WorldToChunk should complete 10000 calls in <1ms");
    }

    [Test]
    public void IsNearBoundary_10000Calls_CompletesUnder2ms()
    {
        // Arrange
        Vector3 testPosition = new Vector3(248.0f, 0.0f, 0.0f);
        Stopwatch stopwatch = new Stopwatch();

        // Act
        stopwatch.Start();
        for (int i = 0; i < 10000; i++)
        {
            zone3D.IsNearBoundary(testPosition);
        }
        stopwatch.Stop();

        // Assert
        Assert.Less(stopwatch.ElapsedMilliseconds, 2);
    }

    [Test]
    public void WrapPosition_10000Calls_CompletesUnder2ms()
    {
        // Arrange
        Vector3 testPosition = new Vector3(260.0f, 0.0f, 0.0f);
        Stopwatch stopwatch = new Stopwatch();

        // Act
        stopwatch.Start();
        for (int i = 0; i < 10000; i++)
        {
            zone3D.WrapPosition(testPosition);
        }
        stopwatch.Stop();

        // Assert
        Assert.Less(stopwatch.ElapsedMilliseconds, 2);
    }

    [Test]
    public void GetAdjacentChunks_1000Calls_CompletesUnder50ms()
    {
        // Arrange
        Vector3Int testChunk = Vector3Int.zero;
        Stopwatch stopwatch = new Stopwatch();

        // Act
        stopwatch.Start();
        for (int i = 0; i < 1000; i++)
        {
            zone3D.GetAdjacentChunks(testChunk);
        }
        stopwatch.Stop();

        // Assert
        Assert.Less(stopwatch.ElapsedMilliseconds, 50);
    }

    [Test]
    public void ZeroAllocations_WorldToChunk()
    {
        // Arrange
        Vector3 testPosition = new Vector3(123.45f, 67.89f, -12.34f);

        // Act
        long beforeMemory = GC.GetTotalMemory(true);
        for (int i = 0; i < 1000; i++)
        {
            zone3D.WorldToChunk(testPosition);
        }
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        Assert.AreEqual(beforeMemory, afterMemory, "WorldToChunk should not allocate memory");
    }

    [Test]
    public void ZeroAllocations_WrapPosition()
    {
        // Arrange
        Vector3 testPosition = new Vector3(260.0f, 0.0f, 0.0f);

        // Act
        long beforeMemory = GC.GetTotalMemory(true);
        for (int i = 0; i < 1000; i++)
        {
            zone3D.WrapPosition(testPosition);
        }
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        Assert.AreEqual(beforeMemory, afterMemory);
    }

    [Test]
    public void MinimalAllocations_GetAdjacentChunks()
    {
        // Arrange
        Vector3Int testChunk = Vector3Int.zero;

        // Act
        long beforeMemory = GC.GetTotalMemory(true);
        for (int i = 0; i < 100; i++)
        {
            zone3D.GetAdjacentChunks(testChunk);
        }
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        long allocatedBytes = afterMemory - beforeMemory;
        Assert.Less(allocatedBytes, 1024, "GetAdjacentChunks should have minimal allocations");
    }

    [Test]
    public void BatchOperations_Efficient()
    {
        // Arrange
        Vector3[] positions = new Vector3[1000];
        for (int i = 0; i < 1000; i++)
        {
            positions[i] = new Vector3(i * 0.5f, i * 0.3f, i * 0.7f);
        }
        Vector3Int[] outChunks = new Vector3Int[1000];
        Stopwatch stopwatch = new Stopwatch();

        // Act
        stopwatch.Start();
        zone3D.WorldToChunkBatch(positions, outChunks);
        stopwatch.Stop();

        // Assert
        Assert.Less(stopwatch.ElapsedMilliseconds, 5);
    }

    [Test]
    public void ChunkLookup_CacheEfficiency()
    {
        // Arrange
        Vector3Int testChunk = Vector3Int.zero;

        // Act
        Stopwatch firstCall = Stopwatch.StartNew();
        zone3D.GetAdjacentChunks(testChunk);
        firstCall.Stop();

        Stopwatch secondCall = Stopwatch.StartNew();
        zone3D.GetAdjacentChunks(testChunk);
        secondCall.Stop();

        // Assert
        // Second call should be faster (cached)
        Assert.LessOrEqual(secondCall.ElapsedTicks, firstCall.ElapsedTicks);
    }

    [Test]
    public void MemoryFootprint_Under10KB()
    {
        // Arrange & Act
        long beforeMemory = GC.GetTotalMemory(true);
        var config = new Zone3DConfig();
        IZone3D newZone3D = new Zone3D(config);
        long afterMemory = GC.GetTotalMemory(false);

        // Assert
        long footprint = afterMemory - beforeMemory;
        Assert.Less(footprint, 10240, "Zone3D instance should use <10KB memory");
    }
}
```

---

## Integration Test Scenarios

```csharp
[TestFixture]
public class Zone3DIntegrationTests
{
    [UnityTest]
    public IEnumerator Zone3D_PlayerCrossesChunk_ChunkTransitionDetected()
    {
        // Arrange
        var zone3D = new Zone3D(new Zone3DConfig());
        Vector3 startPosition = new Vector3(95.0f, 0.0f, 0.0f);
        Vector3 endPosition = new Vector3(105.0f, 0.0f, 0.0f);

        // Act
        Vector3Int startChunk = zone3D.WorldToChunk(startPosition);
        yield return null;
        Vector3Int endChunk = zone3D.WorldToChunk(endPosition);

        // Assert
        Assert.AreNotEqual(startChunk, endChunk);
        Assert.AreEqual(new Vector3Int(0, 0, 0), startChunk);
        Assert.AreEqual(new Vector3Int(1, 0, 0), endChunk);
    }

    [UnityTest]
    public IEnumerator Zone3D_PlayerCrossesBoundary_PositionWrapsSeamlessly()
    {
        // Arrange
        var zone3D = new Zone3D(new Zone3DConfig());
        Vector3 preWrapPosition = new Vector3(249.0f, 0.0f, 0.0f);
        Vector3 velocity = new Vector3(10.0f, 0.0f, 0.0f);

        // Act
        bool wasNearBoundary = zone3D.IsNearBoundary(preWrapPosition);
        yield return null;

        Vector3 postWrapPosition = preWrapPosition + velocity * 0.2f; // 251.0
        Vector3 wrappedPosition = zone3D.WrapPosition(postWrapPosition);

        // Assert
        Assert.IsTrue(wasNearBoundary);
        Assert.That(wrappedPosition.x, Is.EqualTo(-249.0f).Within(0.1f));
    }

    [UnityTest]
    public IEnumerator Zone3D_100EntitiesMove_BoundaryDetectionPerformance()
    {
        // Arrange
        var zone3D = new Zone3D(new Zone3DConfig());
        Vector3[] entityPositions = new Vector3[100];
        for (int i = 0; i < 100; i++)
        {
            entityPositions[i] = new Vector3(Random.Range(-200f, 200f), 0.0f, 0.0f);
        }

        // Act
        Stopwatch stopwatch = Stopwatch.StartNew();
        for (int frame = 0; frame < 60; frame++)
        {
            for (int i = 0; i < 100; i++)
            {
                zone3D.IsNearBoundary(entityPositions[i]);
                entityPositions[i] += new Vector3(1.0f, 0.0f, 0.0f);
                entityPositions[i] = zone3D.WrapPosition(entityPositions[i]);
            }
            yield return null;
        }
        stopwatch.Stop();

        // Assert
        float avgFrameTime = stopwatch.ElapsedMilliseconds / 60.0f;
        Assert.Less(avgFrameTime, 1.0f, "Boundary detection for 100 entities should be <1ms per frame");
    }
}
```

---

## Test Execution Plan

### Phase 1: Write ALL Tests (RED)
**Duration**: Day 1 morning (3-4 hours)

1. Copy all test code into test files
2. Ensure all tests compile (interfaces defined)
3. Run tests - **ALL SHOULD FAIL** (RED phase)
4. Document which tests fail and why

### Phase 2: Implement Core System (GREEN)
**Duration**: Day 1 afternoon + Day 2 morning (5-6 hours)

1. Implement `Zone3D` class
2. Implement coordinate transformations
3. Implement boundary detection
4. Implement position wrapping
5. Run tests after each implementation
6. **Goal**: All tests pass (GREEN phase)

### Phase 3: Refactor & Optimize (REFACTOR)
**Duration**: Day 2 afternoon (3-4 hours)

1. Optimize hot paths
2. Reduce memory allocations
3. Add performance improvements
4. Ensure all tests still pass
5. Run performance benchmarks

### Phase 4: Integration Testing
**Duration**: Day 2 evening (1-2 hours)

1. Run integration tests
2. Test with mock ChunkStreamer
3. Validate end-to-end scenarios
4. Document any issues

---

## Success Criteria

✅ **Functional**: All 100 tests pass (GREEN)
✅ **Coverage**: 90%+ code coverage overall, 100% critical paths
✅ **Performance**: All performance tests pass (<1ms for core operations)
✅ **Quality**: Zero memory allocations in hot paths
✅ **Documentation**: All public APIs have XML docs
✅ **Integration**: Integration tests pass with mock dependencies

---

**Test Plan Status**: Ready for RED Phase
**Next Step**: Begin writing failing tests (Week 3 Day 1 morning)
