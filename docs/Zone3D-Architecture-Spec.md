# Zone3D Coordinate System - Architecture Specification

**Version:** 1.0
**Status:** Design Phase
**Author:** System Architecture Designer
**Date:** 2025-10-12
**Target:** Week 3 Day 1-2 Implementation

---

## Executive Summary

The Zone3D coordinate system is the foundational spatial management system for Hive Asteroids Royale 3D's seamless infinite 3D space. It provides efficient world-to-chunk coordinate transformations, boundary detection, and spatial partitioning to enable the illusion of an infinite game world while maintaining optimal performance on mobile devices.

### Key Design Goals

1. **Seamless Infinite Space**: Enable 6-directional portal-based world wrapping
2. **Performance**: O(1) coordinate transformations, sub-millisecond boundary checks
3. **Memory Efficiency**: Fixed memory footprint regardless of player position
4. **Testability**: 90%+ code coverage with comprehensive unit tests
5. **Mobile-First**: Optimized for mobile CPU/memory constraints

---

## System Architecture

### Coordinate System Overview

```
                                Seamless 3D Space
                    ┌──────────────────────────────────┐
                    │                                  │
                    │     Portal Boundary (Top)        │
                    │     ┌──────────────────┐         │
                    │     │                  │         │
  Portal (Left) ────┼─────│   Active Zone    │─────────┼──── Portal (Right)
                    │     │   (Player Space) │         │
                    │     │                  │         │
                    │     └──────────────────┘         │
                    │     Portal Boundary (Bottom)     │
                    │                                  │
                    └──────────────────────────────────┘
                       Portal (Front)     Portal (Back)

                         Chunk Grid Layout
        ┌────────┬────────┬────────┬────────┬────────┐
        │ (-2,2) │ (-1,2) │ (0,2)  │ (1,2)  │ (2,2)  │
        ├────────┼────────┼────────┼────────┼────────┤
        │ (-2,1) │ (-1,1) │ (0,1)  │ (1,1)  │ (2,1)  │
        ├────────┼────────┼────────┼────────┼────────┤
        │ (-2,0) │ (-1,0) │ (0,0)  │ (1,0)  │ (2,0)  │ Player in (0,0)
        ├────────┼────────┼────────┼────────┼────────┤
        │ (-2,-1)│ (-1,-1)│ (0,-1) │ (1,-1) │ (2,-1) │
        ├────────┼────────┼────────┼────────┼────────┤
        │ (-2,-2)│ (-1,-2)│ (0,-2) │ (1,-2) │ (2,-2) │
        └────────┴────────┴────────┴────────┴────────┘
```

### Core Components

#### 1. Zone3D Coordinate System

**Purpose**: Manage 3D spatial coordinates with chunk-based partitioning

**Key Responsibilities**:
- World coordinate to chunk coordinate conversion
- Chunk coordinate to world coordinate conversion
- Boundary detection (6 directions: +X, -X, +Y, -Y, +Z, -Z)
- Adjacent chunk calculation
- Position wrapping logic

#### 2. ChunkIdentifier

**Purpose**: Unique identification of spatial chunks

**Key Responsibilities**:
- Generate unique chunk IDs from coordinates
- Hash-based lookup for O(1) chunk retrieval
- Support for 3D chunk grid indexing

#### 3. BoundaryDetector

**Purpose**: Detect when entities cross chunk/world boundaries

**Key Responsibilities**:
- Proximity-based boundary detection
- Portal entrance/exit detection
- Threshold-based triggering for seamless transitions

#### 4. CoordinateTransformer

**Purpose**: High-performance coordinate space transformations

**Key Responsibilities**:
- Batch coordinate conversions
- Vectorized transformations (when available)
- Minimal memory allocations

---

## Design Decisions

### Decision 1: Chunk Size

**Choice**: 100 units × 100 units × 100 units (meters)

**Rationale**:
- **Player scale**: Typical player movement speed 10-20 m/s → 5-10 seconds to cross chunk
- **Memory efficiency**: 1000 unit³ volume balances object density with streaming frequency
- **Network sync**: Chunk-level relevance filtering reduces network updates
- **Mobile performance**: Manageable number of objects per chunk (target: <200 objects)

**Alternatives Considered**:
- 50 units: Too frequent chunk transitions (every 2-3 seconds)
- 200 units: Too few chunks loaded, less granular streaming control
- Variable size: Added complexity, no significant performance gain

**Test Coverage Target**: 95%

---

### Decision 2: World Bounds

**Choice**: 500 units × 500 units × 500 units (5×5×5 chunk grid)

**Rationale**:
- **Perception of infinity**: Large enough to feel infinite with portal wrapping
- **Memory footprint**: 125 chunks maximum (5³) = manageable on mobile (30-50MB chunk data)
- **Combat engagement distance**: 500 units allows for long-range engagements
- **Network visibility**: Limits maximum entity visibility/replication range

**Portal Wrapping**:
- Position ≥ +250: Wrap to -250
- Position ≤ -250: Wrap to +250
- All 6 axes independently wrapped

**Test Coverage Target**: 100% (critical path)

---

### Decision 3: Coordinate Representation

**Choice**: Floating-point (float32) for world coordinates, Integer (int32) for chunk indices

**Rationale**:
- **Precision**: Float32 provides ~1mm precision at scale of 500 units
- **Unity compatibility**: Native Vector3 type (float32)
- **Chunk indices**: Integer math for exact chunk identification (no floating-point error)
- **Performance**: Native CPU float operations, no conversion overhead

**Coordinate Ranges**:
- World: [-250.0f, 250.0f] per axis
- Chunk: [-2, 2] per axis (5 chunks per dimension)

**Test Coverage Target**: 90%

---

### Decision 4: Boundary Detection Threshold

**Choice**: 2.0 units (meters) proximity threshold for portal detection

**Rationale**:
- **Seamless transition**: Detects boundary crossing before visual boundary
- **Player speed**: At 20 m/s max speed, provides 0.1 second warning
- **Double buffering**: Allows pre-loading of wrapped entities before visual wrap
- **Network latency**: Compensates for 50-100ms network delay

**Implementation**:
```csharp
// Boundary detection example
float distanceToPositiveBoundary = 250.0f - position.x;
float distanceToNegativeBoundary = position.x - (-250.0f);
bool nearBoundary = (distanceToPositiveBoundary < 2.0f || distanceToNegativeBoundary < 2.0f);
```

**Test Coverage Target**: 100% (critical for portal system)

---

### Decision 5: Chunk Loading Strategy

**Choice**: Distance-based streaming with 3×3×3 active chunk grid (27 chunks)

**Rationale**:
- **View distance**: Player can see ~150 units → 1.5 chunk radius
- **Buffer zone**: 3×3×3 provides 1-chunk buffer in all directions
- **Memory**: 27 chunks × ~1-2MB per chunk = 27-54MB (acceptable on mobile)
- **Streaming frequency**: Load/unload 1-2 chunks per transition (0.5-1 second)

**Active Chunks**:
- **Origin**: Player's current chunk (0,0,0 relative)
- **Neighbors**: 26 adjacent chunks in 3D (faces + edges + corners)

**Unload Distance**: When chunk distance > 2 (Manhattan distance)

**Test Coverage Target**: 85%

---

## Interface Definitions

### IZone3D Interface

```csharp
/// <summary>
/// Core interface for Zone3D coordinate system operations.
/// All coordinate transformations and boundary detection go through this interface.
/// </summary>
public interface IZone3D
{
    // Coordinate Transformations

    /// <summary>
    /// Convert world position to chunk coordinates.
    /// </summary>
    /// <param name="worldPosition">Position in world space (-250 to 250)</param>
    /// <returns>Chunk coordinates as Vector3Int</returns>
    Vector3Int WorldToChunk(Vector3 worldPosition);

    /// <summary>
    /// Convert chunk coordinates to world position (chunk center).
    /// </summary>
    /// <param name="chunkCoords">Chunk coordinates</param>
    /// <returns>World position at chunk center</returns>
    Vector3 ChunkToWorld(Vector3Int chunkCoords);

    /// <summary>
    /// Get local position within a chunk (0-100 range).
    /// </summary>
    /// <param name="worldPosition">World position</param>
    /// <param name="chunkCoords">Chunk coordinates (output)</param>
    /// <returns>Local position within chunk (0-100)</returns>
    Vector3 GetLocalChunkPosition(Vector3 worldPosition, out Vector3Int chunkCoords);

    // Boundary Detection

    /// <summary>
    /// Check if position is near any world boundary.
    /// </summary>
    /// <param name="worldPosition">Position to check</param>
    /// <param name="threshold">Distance threshold (default 2.0)</param>
    /// <returns>True if within threshold of any boundary</returns>
    bool IsNearBoundary(Vector3 worldPosition, float threshold = 2.0f);

    /// <summary>
    /// Check which boundaries position is near.
    /// </summary>
    /// <param name="worldPosition">Position to check</param>
    /// <param name="threshold">Distance threshold (default 2.0)</param>
    /// <returns>Flags indicating which boundaries are near</returns>
    BoundaryFlags GetNearbyBoundaries(Vector3 worldPosition, float threshold = 2.0f);

    /// <summary>
    /// Wrap position if it exceeds world bounds.
    /// </summary>
    /// <param name="worldPosition">Position to wrap</param>
    /// <returns>Wrapped position (-250 to 250 per axis)</returns>
    Vector3 WrapPosition(Vector3 worldPosition);

    // Chunk Queries

    /// <summary>
    /// Get adjacent chunk coordinates in all 26 directions.
    /// </summary>
    /// <param name="centerChunk">Center chunk coordinates</param>
    /// <returns>Array of 26 adjacent chunk coordinates</returns>
    Vector3Int[] GetAdjacentChunks(Vector3Int centerChunk);

    /// <summary>
    /// Get chunks within Manhattan distance.
    /// </summary>
    /// <param name="centerChunk">Center chunk coordinates</param>
    /// <param name="distance">Manhattan distance (1 = faces only, 2 = +edges, 3 = +corners)</param>
    /// <returns>List of chunk coordinates within distance</returns>
    List<Vector3Int> GetChunksInRadius(Vector3Int centerChunk, int distance);

    // Validation

    /// <summary>
    /// Check if chunk coordinates are within valid world bounds.
    /// </summary>
    /// <param name="chunkCoords">Chunk coordinates to validate</param>
    /// <returns>True if chunk is within world bounds</returns>
    bool IsValidChunk(Vector3Int chunkCoords);

    /// <summary>
    /// Check if world position is within valid bounds.
    /// </summary>
    /// <param name="worldPosition">Position to validate</param>
    /// <returns>True if position is within world bounds</returns>
    bool IsValidPosition(Vector3 worldPosition);
}

/// <summary>
/// Flags indicating which world boundaries are nearby.
/// Can be combined with bitwise OR for multiple boundaries.
/// </summary>
[Flags]
public enum BoundaryFlags
{
    None = 0,
    PositiveX = 1 << 0,  // Right (+X)
    NegativeX = 1 << 1,  // Left (-X)
    PositiveY = 1 << 2,  // Top (+Y)
    NegativeY = 1 << 3,  // Bottom (-Y)
    PositiveZ = 1 << 4,  // Forward (+Z)
    NegativeZ = 1 << 5,  // Backward (-Z)
}

/// <summary>
/// Configuration for Zone3D coordinate system.
/// </summary>
public class Zone3DConfig
{
    public float ChunkSize { get; set; } = 100.0f;
    public float WorldSize { get; set; } = 500.0f;
    public float BoundaryThreshold { get; set; } = 2.0f;
    public int ChunksPerAxis { get; set; } = 5;
    public bool EnableBoundaryWrapping { get; set; } = true;
}
```

---

## Performance Characteristics

### Time Complexity

| Operation                | Complexity | Target Time | Notes |
|--------------------------|------------|-------------|-------|
| WorldToChunk             | O(1)       | <0.01ms     | Simple integer division |
| ChunkToWorld             | O(1)       | <0.01ms     | Multiply + offset |
| IsNearBoundary           | O(1)       | <0.02ms     | 6 comparisons max |
| WrapPosition             | O(1)       | <0.02ms     | 3 modulo operations |
| GetAdjacentChunks        | O(1)       | <0.05ms     | Fixed 26 elements |
| GetChunksInRadius(r)     | O(r³)      | <0.5ms      | Pre-computed for r≤3 |

### Space Complexity

| Data Structure           | Memory     | Growth     | Notes |
|--------------------------|------------|------------|-------|
| Zone3D Instance          | ~100 bytes | O(1)       | Configuration + state |
| Chunk Coordinate Cache   | ~2KB       | O(1)       | Pre-computed neighbors |
| Active Chunks Registry   | ~5KB       | O(n)       | n = active chunks (≤27) |
| Total Footprint          | ~10KB      | O(1)       | Fixed regardless of player position |

### Performance Targets

- **WorldToChunk**: 10,000+ operations per millisecond
- **Boundary Detection**: 5,000+ checks per millisecond
- **Chunk Streaming**: <1ms to determine load/unload list
- **Memory Allocations**: Zero per-frame allocations (all pre-allocated)
- **Cache Efficiency**: >95% hit rate for chunk coordinate lookups

---

## Edge Cases & Error Handling

### Edge Case 1: Exact Boundary Position

**Scenario**: Player position exactly at world boundary (x = 250.0)

**Behavior**:
- `IsNearBoundary()` returns true
- `WrapPosition()` wraps to -250.0
- Chunk assignment consistent (always rounds toward negative infinity)

**Test Case**: `Zone3D_PositionExactlyAtBoundary_WrapsCorrectly()`

---

### Edge Case 2: Floating-Point Precision

**Scenario**: Position very close to boundary due to floating-point error (x = 249.999998)

**Behavior**:
- Use epsilon comparison (1e-5) for boundary checks
- Graceful handling of rounding errors
- Deterministic chunk assignment (no jitter at boundaries)

**Test Case**: `Zone3D_FloatingPointPrecision_ConsistentChunkAssignment()`

---

### Edge Case 3: High-Speed Movement

**Scenario**: Player moving at 50 m/s (2.5× max speed, possible with boost)

**Behavior**:
- Boundary detection threshold (2.0 units) still provides 0.04s warning
- Multiple chunk crossings per frame handled correctly
- No missed boundary events

**Test Case**: `Zone3D_HighSpeedMovement_DetectsBoundaryCorrectly()`

---

### Edge Case 4: Corner/Edge Crossings

**Scenario**: Player crosses world corner (e.g., x=250, y=250, z=250 simultaneously)

**Behavior**:
- All 3 axes wrapped independently
- Position wraps to (-250, -250, -250)
- No special-case code required

**Test Case**: `Zone3D_CornerCrossing_WrapsAllAxesCorrectly()`

---

### Edge Case 5: Invalid Inputs

**Scenario**: NaN, Infinity, or out-of-range positions passed to API

**Behavior**:
- `IsValidPosition()` returns false for invalid inputs
- Coordinate transformations clamp to valid range
- Debug warning logged (not exception)

**Test Case**: `Zone3D_InvalidPosition_HandlesGracefully()`

---

## Implementation Guidelines

### Memory Optimization

```csharp
// Pre-allocate arrays to avoid per-frame allocations
private Vector3Int[] _adjacentChunksCache = new Vector3Int[26];
private List<Vector3Int> _chunksInRadiusCache = new List<Vector3Int>(125); // 5³ max

// Reuse allocated memory for batch operations
public void WorldToChunkBatch(Vector3[] worldPositions, Vector3Int[] outChunkCoords)
{
    // No allocations, operates on provided arrays
}
```

### Vectorization Opportunities

```csharp
// Use Unity's SIMD-optimized Vector3 operations
public Vector3 WrapPosition(Vector3 position)
{
    // Vectorized modulo operation (3 operations in parallel)
    return new Vector3(
        WrapAxis(position.x, worldSize),
        WrapAxis(position.y, worldSize),
        WrapAxis(position.z, worldSize)
    );
}
```

### Error Handling Strategy

- **Validation**: Use `IsValidPosition()` and `IsValidChunk()` for input validation
- **Clamping**: Silently clamp positions to valid range in production
- **Logging**: Debug-only warnings for edge cases
- **Exceptions**: Only throw for programmer errors (null arguments, invalid config)

---

## Testing Strategy

### Unit Test Categories

#### 1. Coordinate Transformation Tests (25 tests)

```csharp
[Test] public void WorldToChunk_Origin_ReturnsZeroChunk()
[Test] public void WorldToChunk_PositivePosition_ReturnsCorrectChunk()
[Test] public void WorldToChunk_NegativePosition_ReturnsCorrectChunk()
[Test] public void WorldToChunk_BoundaryPosition_HandlesCorrectly()
[Test] public void ChunkToWorld_ZeroChunk_ReturnsChunkCenter()
[Test] public void ChunkToWorld_PositiveChunk_ReturnsCorrectWorld()
[Test] public void ChunkToWorld_NegativeChunk_ReturnsCorrectWorld()
[Test] public void ChunkToWorld_RoundTrip_PreservesChunkCoords()
[Test] public void GetLocalChunkPosition_ReturnsCorrectLocal()
[Test] public void GetLocalChunkPosition_AtChunkBoundary_ConsistentBehavior()
```

#### 2. Boundary Detection Tests (20 tests)

```csharp
[Test] public void IsNearBoundary_CenterPosition_ReturnsFalse()
[Test] public void IsNearBoundary_NearPlusXBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_NearMinusXBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_NearPlusYBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_NearMinusYBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_NearPlusZBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_NearMinusZBoundary_ReturnsTrue()
[Test] public void IsNearBoundary_CustomThreshold_RespectsThreshold()
[Test] public void GetNearbyBoundaries_MultipleBoundaries_ReturnsFlags()
[Test] public void GetNearbyBoundaries_NoBoundaries_ReturnsNone()
```

#### 3. Position Wrapping Tests (15 tests)

```csharp
[Test] public void WrapPosition_ExceedsPlusX_WrapsToMinus()
[Test] public void WrapPosition_ExceedsMinusX_WrapsToPlus()
[Test] public void WrapPosition_ExceedsPlusY_WrapsToMinus()
[Test] public void WrapPosition_ExceedsMinusY_WrapsToPlus()
[Test] public void WrapPosition_ExceedsPlusZ_WrapsToMinus()
[Test] public void WrapPosition_ExceedsMinusZ_WrapsToPlus()
[Test] public void WrapPosition_AllAxesExceed_WrapsAll()
[Test] public void WrapPosition_WithinBounds_NoChange()
[Test] public void WrapPosition_VelocityPreserved_AfterWrap()
```

#### 4. Chunk Query Tests (20 tests)

```csharp
[Test] public void GetAdjacentChunks_CenterChunk_Returns26Neighbors()
[Test] public void GetAdjacentChunks_EdgeChunk_ReturnsValid()
[Test] public void GetAdjacentChunks_CornerChunk_ReturnsValid()
[Test] public void GetChunksInRadius_Distance1_ReturnsFaceNeighbors()
[Test] public void GetChunksInRadius_Distance2_IncludesEdges()
[Test] public void GetChunksInRadius_Distance3_IncludesCorners()
[Test] public void GetChunksInRadius_NoInvalidChunks()
```

#### 5. Validation Tests (10 tests)

```csharp
[Test] public void IsValidChunk_WithinBounds_ReturnsTrue()
[Test] public void IsValidChunk_OutOfBounds_ReturnsFalse()
[Test] public void IsValidPosition_WithinBounds_ReturnsTrue()
[Test] public void IsValidPosition_OutOfBounds_ReturnsFalse()
[Test] public void IsValidPosition_NaN_ReturnsFalse()
[Test] public void IsValidPosition_Infinity_ReturnsFalse()
```

#### 6. Performance Tests (10 tests)

```csharp
[Test] public void WorldToChunk_10000Calls_CompletesUnder1ms()
[Test] public void IsNearBoundary_10000Calls_CompletesUnder2ms()
[Test] public void WrapPosition_10000Calls_CompletesUnder2ms()
[Test] public void GetAdjacentChunks_1000Calls_CompletesUnder50ms()
[Test] public void ZeroAllocations_DuringNormalOperations()
```

### Integration Test Scenarios

```csharp
[UnityTest]
public IEnumerator Zone3D_PlayerCrossesChunk_ChunkTransitionDetected()

[UnityTest]
public IEnumerator Zone3D_PlayerCrossesBoundary_PositionWrapsSeamlessly()

[UnityTest]
public IEnumerator Zone3D_100EntitiesMove_BoundaryDetectionPerformance()
```

### Test Coverage Targets

- **Overall Coverage**: 90%+
- **Core Transformations**: 100%
- **Boundary Detection**: 100% (critical path)
- **Chunk Queries**: 90%
- **Edge Cases**: 95%

---

## Integration Points

### 1. ChunkStreamer System

**Interface**: `IZone3D.GetChunksInRadius()`

**Usage**: ChunkStreamer queries Zone3D to determine which chunks to load/unload based on player position.

```csharp
// ChunkStreamer uses Zone3D to determine active chunks
Vector3Int playerChunk = zone3D.WorldToChunk(playerPosition);
List<Vector3Int> activeChunks = zone3D.GetChunksInRadius(playerChunk, streamingDistance);
```

---

### 2. Portal System

**Interface**: `IZone3D.IsNearBoundary()`, `IZone3D.WrapPosition()`

**Usage**: PortalSystem detects boundary proximity and triggers seamless wrapping.

```csharp
// PortalSystem checks for boundary proximity
if (zone3D.IsNearBoundary(playerPosition, portalThreshold))
{
    BoundaryFlags boundaries = zone3D.GetNearbyBoundaries(playerPosition);
    // Prepare portal transition
}

// Apply wrapping when boundary crossed
Vector3 wrappedPosition = zone3D.WrapPosition(playerPosition);
```

---

### 3. Network Synchronization

**Interface**: `IZone3D.WorldToChunk()`

**Usage**: NetworkManager uses chunk-based relevance filtering to reduce bandwidth.

```csharp
// Only replicate entities in player's active chunks
Vector3Int playerChunk = zone3D.WorldToChunk(playerPosition);
List<Vector3Int> relevantChunks = zone3D.GetChunksInRadius(playerChunk, 2);
```

---

### 4. Spatial Partitioning

**Interface**: `IZone3D.WorldToChunk()`, `IZone3D.GetAdjacentChunks()`

**Usage**: SpatialGrid uses chunk-based partitioning for efficient collision queries.

```csharp
// Register entity in spatial grid by chunk
Vector3Int entityChunk = zone3D.WorldToChunk(entityPosition);
spatialGrid.RegisterEntity(entity, entityChunk);
```

---

## Success Criteria

### Functional Requirements

- ✅ World-to-chunk conversion accurate to 1mm precision
- ✅ Chunk-to-world round-trip preserves chunk coordinates
- ✅ Boundary detection within 2.0 unit threshold
- ✅ Position wrapping maintains velocity and direction
- ✅ All 6 boundaries detected independently
- ✅ Adjacent chunk calculation returns exactly 26 neighbors
- ✅ Chunk radius queries return correct count (27 for r=1)

### Performance Requirements

- ✅ WorldToChunk: >10,000 ops/ms
- ✅ IsNearBoundary: >5,000 ops/ms
- ✅ Zero per-frame memory allocations
- ✅ <10KB total memory footprint
- ✅ All operations complete in <0.1ms

### Quality Requirements

- ✅ 90%+ overall code coverage
- ✅ 100% coverage on critical paths
- ✅ 100 comprehensive unit tests
- ✅ 5+ integration tests
- ✅ All edge cases documented and tested
- ✅ Performance benchmarks pass on target mobile devices

---

## Next Steps (Implementation Phase)

### Week 3 Day 1-2 Tasks

1. **Create Zone3D Implementation** (src/Core/SeamlessSpace/Zone3D.cs)
2. **Create Test Suite** (tests/Core/SeamlessSpace/Zone3DTests.cs)
3. **Implement Core Interfaces** (IZone3D, BoundaryFlags, Zone3DConfig)
4. **Write RED Tests** (100 failing tests covering all scenarios)
5. **Implement GREEN Phase** (Make all tests pass)
6. **REFACTOR** (Optimize for performance and readability)
7. **Integration Testing** (Test with mock ChunkStreamer)
8. **Performance Benchmarking** (Validate all performance targets)
9. **Documentation** (XML docs for all public APIs)

### Coordination with Other Agents

- **Coder Agent**: Implement Zone3D class based on this specification
- **Tester Agent**: Create comprehensive test suite from test plan
- **Reviewer Agent**: Review implementation for performance and correctness
- **Architect Agent** (this document): Design review and integration verification

---

## Appendix A: Mathematical Formulas

### World to Chunk Conversion

```
chunkX = floor(worldX / chunkSize)
chunkY = floor(worldY / chunkSize)
chunkZ = floor(worldZ / chunkSize)
```

### Chunk to World Conversion

```
worldX = chunkX * chunkSize + (chunkSize / 2)
worldY = chunkY * chunkSize + (chunkSize / 2)
worldZ = chunkZ * chunkSize + (chunkSize / 2)
```

### Position Wrapping

```
wrappedX = ((worldX + worldSize/2) % worldSize) - worldSize/2
wrappedY = ((worldY + worldSize/2) % worldSize) - worldSize/2
wrappedZ = ((worldZ + worldSize/2) % worldSize) - worldSize/2
```

### Boundary Distance

```
distanceToBoundary = min(
    worldSize/2 - abs(worldX),
    worldSize/2 - abs(worldY),
    worldSize/2 - abs(worldZ)
)
```

---

## Appendix B: Configuration Examples

### Default Configuration

```csharp
var config = new Zone3DConfig
{
    ChunkSize = 100.0f,
    WorldSize = 500.0f,
    BoundaryThreshold = 2.0f,
    ChunksPerAxis = 5,
    EnableBoundaryWrapping = true
};
```

### Large World Configuration

```csharp
var config = new Zone3DConfig
{
    ChunkSize = 200.0f,
    WorldSize = 1000.0f,
    BoundaryThreshold = 5.0f,
    ChunksPerAxis = 5,
    EnableBoundaryWrapping = true
};
```

### Testing Configuration (Small World)

```csharp
var config = new Zone3DConfig
{
    ChunkSize = 10.0f,
    WorldSize = 50.0f,
    BoundaryThreshold = 1.0f,
    ChunksPerAxis = 5,
    EnableBoundaryWrapping = true
};
```

---

**Document Status**: Ready for Implementation
**Approval**: Architecture Design Complete
**Next Phase**: RED Phase - Test Writing (Week 3 Day 1)
