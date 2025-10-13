# Spatial Partitioning - TDD RED State Documentation

**Status:** RED Phase Complete - Awaiting GREEN Implementation
**Week:** 3 Day 5
**Date:** 2025-10-13
**Agent:** Tester

## Summary

Created stub implementation and comprehensive test suite for the SpatialGrid spatial partitioning system. Following proper TDD methodology, all 23 tests are expected to FAIL because the stub implementation returns wrong values intentionally.

## Deliverables Created

### 1. Stub Implementation
**File:** `Assets/Scripts/Core/SeamlessSpace/SpatialGrid.cs`
- **Lines of Code:** 135
- **Methods:** 10 public methods (all stubs)
- **Status:** Compiles successfully, but returns incorrect values

### 2. Test Suite
**File:** `Assets/Tests/EditMode/SpatialPartitioning/SpatialGridTests.cs`
- **Lines of Code:** 490
- **Test Methods:** 23
- **Expected Status:** ALL FAILING (RED state)

## Test Coverage

### Required Tests from TDD Plan (4 tests)
1. ✅ `SpatialGrid_RegisterObject_AppearsInCorrectCell`
2. ✅ `SpatialGrid_ObjectMoves_UpdatesCellAssignment`
3. ✅ `SpatialGrid_QueryRadius_ReturnsOnlyNearbyObjects`
4. ✅ `SpatialGrid_1000Objects_QueryPerformsUnder1ms` (Performance test)

### Additional Test Categories (19 tests)

#### Edge Cases - Cell Boundaries (2 tests)
- Object at cell boundary registration
- Object crossing cell boundary

#### Multiple Objects in Same Cell (1 test)
- Multiple objects in same cell handling

#### Object Removal/Deregistration (2 tests)
- Single object unregistration
- Multiple object unregistration

#### Query with No Results (2 tests)
- Query empty region
- Query far from objects

#### Query Across Multiple Cells (1 test)
- Query spanning multiple cells

#### Grid Initialization (2 tests)
- Constructor creates empty grid
- Different cell sizes

#### Invalid Coordinates Handling (2 tests)
- Negative coordinates
- Very large coordinates

#### Box Query Tests (1 test)
- Box query returns correct objects

#### Clear and Reset (1 test)
- Clear removes all objects

#### Debug Info (1 test)
- GetDebugInfo returns valid string

#### Performance and Scale Tests (2 tests)
- 100 objects query performance
- Multiple queries consistent results

#### Update Position Edge Cases (2 tests)
- Update within same cell
- Null object handling

## Stub Methods - Implementation Required by Coder

### Constructor
```csharp
public SpatialGrid(float cellSize)
```
**Expected Behavior:**
- Initialize grid with given cell size
- Prepare data structures for object storage (Dictionary<Vector3Int, HashSet<GameObject>> recommended)

### Register/Unregister
```csharp
public void RegisterObject(GameObject obj, Vector3 position)
public void UnregisterObject(GameObject obj, Vector3 position)
public void UpdateObjectPosition(GameObject obj, Vector3 oldPosition, Vector3 newPosition)
```
**Expected Behavior:**
- Calculate cell coordinates from world position
- Add/remove objects from cell collections
- Handle cell transitions on updates

### Query Methods
```csharp
public List<GameObject> QueryRadius(Vector3 center, float radius)
public List<GameObject> QueryBox(Vector3 min, Vector3 max)
```
**Expected Behavior:**
- Determine which cells overlap with query region
- Collect objects from those cells
- Filter by actual distance/bounds
- **Performance target:** <1ms for 1000 objects

### Utility Methods
```csharp
public List<GameObject> GetAllObjects()
public int GetObjectCount()
public void Clear()
public string GetDebugInfo()
```

## Why Tests WILL FAIL (RED State)

All query methods return empty lists:
```csharp
public List<GameObject> QueryRadius(Vector3 center, float radius)
{
    return new List<GameObject>(); // WRONG: should return registered objects
}
```

GetObjectCount returns 0:
```csharp
public int GetObjectCount()
{
    return 0; // WRONG: should return actual count
}
```

This ensures proper RED state - tests define expected behavior, implementation doesn't satisfy it yet.

## Performance Requirements

From TDD-Vertical-Slice-Plan.md Week 3 Day 5:
- **1000 objects:** Query must complete in <1ms
- **Spatial queries:** Should be O(log n) or better
- **Memory:** Minimal overhead per object

## Implementation Strategy for Coder

### Recommended Data Structure
```csharp
private float _cellSize;
private Dictionary<Vector3Int, HashSet<GameObject>> _cells;
private Dictionary<GameObject, Vector3Int> _objectToCellMap;
```

### Cell Coordinate Calculation
```csharp
private Vector3Int WorldToCell(Vector3 position)
{
    return new Vector3Int(
        Mathf.FloorToInt(position.x / _cellSize),
        Mathf.FloorToInt(position.y / _cellSize),
        Mathf.FloorToInt(position.z / _cellSize)
    );
}
```

### Query Optimization
1. Calculate affected cells from query bounds
2. Only iterate objects in those cells
3. Filter by actual distance (for radius queries)
4. Use squared distance to avoid Sqrt calls

## Next Steps for GREEN Phase

1. **Coder Agent:** Implement actual logic for all stub methods
2. **Run Tests:** Verify all 23 tests pass
3. **Performance Validation:** Ensure <1ms query time with 1000 objects
4. **Refactor:** Clean up implementation while keeping tests green

## Coordination via Hooks

Hooks executed:
```bash
npx claude-flow@alpha hooks post-edit --file "Assets/Scripts/Core/SeamlessSpace/SpatialGrid.cs" --memory-key "swarm/tester/spatial-stubs"
npx claude-flow@alpha hooks post-edit --file "Assets/Tests/EditMode/SpatialPartitioning/SpatialGridTests.cs" --memory-key "swarm/tester/spatial-tests"
```

## File Locations

- **Stub:** `/Assets/Scripts/Core/SeamlessSpace/SpatialGrid.cs`
- **Tests:** `/Assets/Tests/EditMode/SpatialPartitioning/SpatialGridTests.cs`
- **Documentation:** `/docs/SpatialPartitioning-TDD-RED-State.md`

---

**Ready for Coder Agent to implement GREEN phase.**
