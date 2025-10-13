# Spatial Partitioning System - Architecture Specification

**Version:** 1.0
**Status:** Design Phase
**Author:** System Architecture Designer
**Date:** 2025-10-13
**Target:** Week 3 Day 5 Implementation

---

## Executive Summary

The Spatial Partitioning System provides efficient collision detection and proximity queries by dividing 3D space into a grid of cells. Objects are registered in cells based on their position, enabling O(1) cell lookup and significant performance improvements for radius queries. This system is critical for scaling to 1000+ objects while maintaining stable frame rates on mobile devices.

### Key Design Goals

1. **Performance**: <1ms query time for radius queries with 1000 objects
2. **Scalability**: Support 1000+ dynamic objects
3. **Efficiency**: O(1) cell registration/deregistration
4. **Accuracy**: Return only objects within specified radius
5. **Integration**: Seamless integration with ChunkStreamer and collision systems

---

## System Architecture

### Architectural Overview

```
┌──────────────────────────────────────────────────────────────┐
│                     SpatialGrid                              │
│                                                              │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Cell Grid (Dictionary<GridCoordinate, GridCell>)     │ │
│  │  - Cell Size: 50 units (configurable)                 │ │
│  │  - Dynamic allocation: Only create occupied cells     │ │
│  └──────────┬───────────────────────────────────────────────┘ │
│             │                                                 │
│             ▼                                                 │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Object-to-Cell Mapping                                │ │
│  │  Dictionary<GameObject, GridCoordinate>                │ │
│  │  - Fast lookup: Which cell contains object?           │ │
│  │  - O(1) registration/deregistration                    │ │
│  └──────────┬───────────────────────────────────────────────┘ │
│             │                                                 │
│       ┌─────┴─────┐                                          │
│       │           │                                          │
│       ▼           ▼                                          │
│  ┌────────┐  ┌────────┐                                     │
│  │Register│  │ Query  │                                     │
│  │Update  │  │ Radius │                                     │
│  │Unreg.  │  │ Cell   │                                     │
│  └────────┘  └────────┘                                     │
└──────────────────────────────────────────────────────────────┘

         ┌────────────────────────────────┐
         │     Radius Query Process       │
         └────────────────────────────────┘
                      │
         ┌────────────▼────────────┐
         │ 1. Position → Cell      │
         │    Convert query center │
         │    to grid coordinate   │
         └────────────┬────────────┘
                      │
         ┌────────────▼────────────┐
         │ 2. Find Cells in Range  │
         │    Calculate cell range │
         │    from radius          │
         └────────────┬────────────┘
                      │
         ┌────────────▼────────────┐
         │ 3. Gather Objects       │
         │    Collect all objects  │
         │    from relevant cells  │
         └────────────┬────────────┘
                      │
         ┌────────────▼────────────┐
         │ 4. Precise Filtering    │
         │    Distance check each  │
         │    object vs. radius    │
         └────────────┬────────────┘
                      │
         ┌────────────▼────────────┐
         │ 5. Return Results       │
         │    List<GameObject>     │
         └─────────────────────────┘
```

### Cell Grid Structure

```
         Y-Axis (Vertical)
              ↑
              │
         ┌────┼────┐
        ╱ Cell(0,1,1)│
       ╱  ╱ │  ╱  ╱ │     Cell Size: 50 units
      ╱  ╱  │ ╱  ╱  │     Grid Coordinate: Integer (x, y, z)
     ╱  ╱   │╱  ╱   │     World Position → Grid Coordinate:
    ┌───────┼───┐   │       grid.X = floor(world.X / cellSize)
    │ Cell(0,1,0)│   │       grid.Y = floor(world.Y / cellSize)
    │   ╱───┼┐  │  ╱        grid.Z = floor(world.Z / cellSize)
    │  ╱ Cell(0,0,1) ╱
    │ ╱  │  ╱│╱ │╱──────→ X-Axis (Right)
    │╱   │ ╱ Cell(0,0,0)
    ┼────┼───┐ ╱│
    │Cell(0,0,-1)│
    │    │╱   │
    └────┼────┘
         │
         ↓
      Z-Axis (Forward)
```

---

## Core Components

### 1. SpatialGrid (Main Class)

**Purpose**: Manage spatial partitioning grid and provide query interface

**Responsibilities**:
- Initialize grid with configurable cell size
- Register objects at specific positions
- Update objects when they move
- Unregister objects when removed
- Query objects within radius
- Query all objects in specific cell
- Maintain object-to-cell mapping
- Handle edge cases (out-of-bounds, duplicates)

**Complete Public API**:

```csharp
/// <summary>
/// Spatial partitioning grid for efficient collision detection and proximity queries.
/// Divides 3D space into uniform cells, enabling O(1) registration and fast radius queries.
/// </summary>
public class SpatialGrid
{
    // ==================== CONSTRUCTOR ====================

    /// <summary>
    /// Create spatial grid with specified cell size.
    /// </summary>
    /// <param name="cellSize">Size of each grid cell in world units (default: 50)</param>
    public SpatialGrid(float cellSize = 50f) { }

    // ==================== CONFIGURATION ====================

    /// <summary>
    /// Size of each grid cell in world units.
    /// Recommended: 50 units (half of chunk size).
    /// </summary>
    public float CellSize { get; }

    /// <summary>
    /// Total number of cells currently allocated.
    /// Only occupied cells are created (sparse grid).
    /// </summary>
    public int CellCount { get; }

    /// <summary>
    /// Total number of objects registered in grid.
    /// </summary>
    public int ObjectCount { get; }

    // ==================== REGISTRATION ====================

    /// <summary>
    /// Register object at specified position.
    /// Object will be assigned to appropriate cell.
    /// </summary>
    /// <param name="obj">GameObject to register</param>
    /// <param name="position">World position of object</param>
    /// <exception cref="ArgumentNullException">If obj is null</exception>
    /// <exception cref="InvalidOperationException">If obj already registered</exception>
    public void RegisterObject(GameObject obj, Vector3 position) { }

    /// <summary>
    /// Unregister object from grid.
    /// Removes from cell and object-to-cell mapping.
    /// </summary>
    /// <param name="obj">GameObject to unregister</param>
    /// <returns>True if object was registered and removed, false otherwise</returns>
    public bool UnregisterObject(GameObject obj) { }

    /// <summary>
    /// Update object's position in grid.
    /// If object moved to different cell, updates cell assignment.
    /// </summary>
    /// <param name="obj">GameObject to update</param>
    /// <param name="newPosition">New world position</param>
    /// <exception cref="ArgumentNullException">If obj is null</exception>
    /// <exception cref="InvalidOperationException">If obj not registered</exception>
    public void UpdateObject(GameObject obj, Vector3 newPosition) { }

    /// <summary>
    /// Check if object is registered in grid.
    /// </summary>
    /// <param name="obj">GameObject to check</param>
    /// <returns>True if registered, false otherwise</returns>
    public bool IsRegistered(GameObject obj) { }

    /// <summary>
    /// Get grid coordinate for registered object.
    /// </summary>
    /// <param name="obj">GameObject to query</param>
    /// <returns>Grid coordinate, or null if not registered</returns>
    public GridCoordinate? GetObjectCell(GameObject obj) { }

    // ==================== QUERIES ====================

    /// <summary>
    /// Query all objects within radius of center position.
    /// Returns only objects where Distance(obj.position, center) <= radius.
    /// </summary>
    /// <param name="center">Center of query sphere</param>
    /// <param name="radius">Radius in world units</param>
    /// <returns>List of objects within radius (never null, may be empty)</returns>
    public List<GameObject> QueryRadius(Vector3 center, float radius) { }

    /// <summary>
    /// Query all objects in specific cell.
    /// </summary>
    /// <param name="coordinate">Grid coordinate to query</param>
    /// <returns>List of objects in cell (never null, may be empty)</returns>
    public List<GameObject> QueryCell(GridCoordinate coordinate) { }

    /// <summary>
    /// Query all objects in cells within Manhattan distance of center cell.
    /// </summary>
    /// <param name="center">Center world position</param>
    /// <param name="cellDistance">Manhattan distance in cells (1 = adjacent cells only)</param>
    /// <returns>List of all objects in range (never null, may be empty)</returns>
    public List<GameObject> QueryCellRange(Vector3 center, int cellDistance) { }

    /// <summary>
    /// Get all registered objects (expensive, use sparingly).
    /// </summary>
    /// <returns>List of all registered objects</returns>
    public List<GameObject> GetAllObjects() { }

    // ==================== COORDINATE CONVERSION ====================

    /// <summary>
    /// Convert world position to grid coordinate.
    /// </summary>
    /// <param name="worldPosition">Position in world space</param>
    /// <returns>Grid coordinate</returns>
    public GridCoordinate WorldToGrid(Vector3 worldPosition) { }

    /// <summary>
    /// Convert grid coordinate to world position (cell center).
    /// </summary>
    /// <param name="gridCoordinate">Grid coordinate</param>
    /// <returns>World position of cell center</returns>
    public Vector3 GridToWorld(GridCoordinate gridCoordinate) { }

    /// <summary>
    /// Get bounds of cell in world space.
    /// </summary>
    /// <param name="gridCoordinate">Grid coordinate</param>
    /// <returns>Bounds of cell</returns>
    public Bounds GetCellBounds(GridCoordinate gridCoordinate) { }

    // ==================== UTILITIES ====================

    /// <summary>
    /// Clear all objects from grid.
    /// Unregisters all objects and releases cells.
    /// </summary>
    public void Clear() { }

    /// <summary>
    /// Get cells that overlap with bounds.
    /// </summary>
    /// <param name="bounds">World space bounds</param>
    /// <returns>List of grid coordinates that overlap bounds</returns>
    public List<GridCoordinate> GetCellsInBounds(Bounds bounds) { }

    /// <summary>
    /// Get memory usage statistics.
    /// </summary>
    /// <returns>Memory stats for debugging</returns>
    public SpatialGridStats GetStats() { }

    // ==================== DEBUG ====================

    /// <summary>
    /// Draw debug visualization of grid cells.
    /// Only draws occupied cells for performance.
    /// </summary>
    /// <param name="color">Color for cell wireframes</param>
    /// <param name="duration">How long to draw (seconds)</param>
    public void DebugDrawCells(Color color, float duration = 0f) { }

    /// <summary>
    /// Draw debug visualization of radius query.
    /// </summary>
    /// <param name="center">Query center</param>
    /// <param name="radius">Query radius</param>
    /// <param name="results">Objects found by query</param>
    public void DebugDrawQuery(Vector3 center, float radius, List<GameObject> results) { }
}
```

---

### 2. GridCoordinate (Struct)

**Purpose**: Represent integer grid coordinate for cell lookup

**Responsibilities**:
- Store 3D integer coordinate
- Provide equality comparison
- Serve as dictionary key
- Compute hash code efficiently

**Complete Definition**:

```csharp
/// <summary>
/// Integer 3D coordinate for spatial grid cells.
/// Implements IEquatable for efficient dictionary lookups.
/// </summary>
public struct GridCoordinate : IEquatable<GridCoordinate>
{
    // ==================== FIELDS ====================

    /// <summary>X coordinate (right)</summary>
    public int X { get; }

    /// <summary>Y coordinate (up)</summary>
    public int Y { get; }

    /// <summary>Z coordinate (forward)</summary>
    public int Z { get; }

    // ==================== CONSTRUCTOR ====================

    /// <summary>
    /// Create grid coordinate.
    /// </summary>
    /// <param name="x">X coordinate</param>
    /// <param name="y">Y coordinate</param>
    /// <param name="z">Z coordinate</param>
    public GridCoordinate(int x, int y, int z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    // ==================== EQUALITY ====================

    /// <summary>
    /// Check equality with another GridCoordinate.
    /// </summary>
    public bool Equals(GridCoordinate other)
    {
        return X == other.X && Y == other.Y && Z == other.Z;
    }

    /// <summary>
    /// Check equality with object.
    /// </summary>
    public override bool Equals(object obj)
    {
        return obj is GridCoordinate other && Equals(other);
    }

    /// <summary>
    /// Compute hash code for dictionary key.
    /// Uses prime number multiplication for distribution.
    /// </summary>
    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + X;
            hash = hash * 31 + Y;
            hash = hash * 31 + Z;
            return hash;
        }
    }

    /// <summary>
    /// String representation for debugging.
    /// </summary>
    public override string ToString()
    {
        return $"GridCoordinate({X}, {Y}, {Z})";
    }

    // ==================== OPERATORS ====================

    /// <summary>Equality operator</summary>
    public static bool operator ==(GridCoordinate a, GridCoordinate b)
    {
        return a.Equals(b);
    }

    /// <summary>Inequality operator</summary>
    public static bool operator !=(GridCoordinate a, GridCoordinate b)
    {
        return !a.Equals(b);
    }

    // ==================== UTILITIES ====================

    /// <summary>
    /// Calculate Manhattan distance to another coordinate.
    /// </summary>
    /// <param name="other">Other coordinate</param>
    /// <returns>Manhattan distance (sum of absolute differences)</returns>
    public int ManhattanDistance(GridCoordinate other)
    {
        return Mathf.Abs(X - other.X) +
               Mathf.Abs(Y - other.Y) +
               Mathf.Abs(Z - other.Z);
    }

    /// <summary>
    /// Get adjacent coordinates (6 face neighbors).
    /// </summary>
    /// <returns>Array of 6 adjacent coordinates</returns>
    public GridCoordinate[] GetAdjacent()
    {
        return new[]
        {
            new GridCoordinate(X + 1, Y, Z),
            new GridCoordinate(X - 1, Y, Z),
            new GridCoordinate(X, Y + 1, Z),
            new GridCoordinate(X, Y - 1, Z),
            new GridCoordinate(X, Y, Z + 1),
            new GridCoordinate(X, Y, Z - 1)
        };
    }

    /// <summary>
    /// Get all coordinates within Manhattan distance.
    /// </summary>
    /// <param name="distance">Manhattan distance</param>
    /// <returns>List of coordinates within distance</returns>
    public List<GridCoordinate> GetWithinDistance(int distance)
    {
        var result = new List<GridCoordinate>();

        for (int dx = -distance; dx <= distance; dx++)
        {
            for (int dy = -distance; dy <= distance; dy++)
            {
                for (int dz = -distance; dz <= distance; dz++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) + Mathf.Abs(dz) <= distance)
                    {
                        result.Add(new GridCoordinate(X + dx, Y + dy, Z + dz));
                    }
                }
            }
        }

        return result;
    }
}
```

---

### 3. GridCell (Internal Class)

**Purpose**: Store objects in a single grid cell

**Responsibilities**:
- Maintain list of objects in cell
- Provide fast add/remove operations
- Track cell occupancy state

**Complete Definition**:

```csharp
/// <summary>
/// Internal class representing a single cell in spatial grid.
/// Stores list of objects within this cell.
/// </summary>
internal class GridCell
{
    // ==================== FIELDS ====================

    /// <summary>Coordinate of this cell</summary>
    public GridCoordinate Coordinate { get; }

    /// <summary>Objects in this cell</summary>
    private readonly List<GameObject> _objects;

    // ==================== CONSTRUCTOR ====================

    /// <summary>
    /// Create grid cell at coordinate.
    /// </summary>
    /// <param name="coordinate">Grid coordinate</param>
    public GridCell(GridCoordinate coordinate)
    {
        Coordinate = coordinate;
        _objects = new List<GameObject>(16); // Pre-allocate for typical capacity
    }

    // ==================== PROPERTIES ====================

    /// <summary>Number of objects in cell</summary>
    public int ObjectCount => _objects.Count;

    /// <summary>Check if cell is empty</summary>
    public bool IsEmpty => _objects.Count == 0;

    // ==================== OPERATIONS ====================

    /// <summary>
    /// Add object to cell.
    /// </summary>
    /// <param name="obj">GameObject to add</param>
    public void Add(GameObject obj)
    {
        _objects.Add(obj);
    }

    /// <summary>
    /// Remove object from cell.
    /// </summary>
    /// <param name="obj">GameObject to remove</param>
    /// <returns>True if removed, false if not found</returns>
    public bool Remove(GameObject obj)
    {
        return _objects.Remove(obj);
    }

    /// <summary>
    /// Check if cell contains object.
    /// </summary>
    /// <param name="obj">GameObject to check</param>
    /// <returns>True if contained, false otherwise</returns>
    public bool Contains(GameObject obj)
    {
        return _objects.Contains(obj);
    }

    /// <summary>
    /// Get all objects in cell.
    /// Returns internal list (do not modify).
    /// </summary>
    /// <returns>Read-only list of objects</returns>
    public IReadOnlyList<GameObject> GetObjects()
    {
        return _objects;
    }

    /// <summary>
    /// Clear all objects from cell.
    /// </summary>
    public void Clear()
    {
        _objects.Clear();
    }

    /// <summary>
    /// Get memory usage estimate.
    /// </summary>
    /// <returns>Approximate bytes used</returns>
    public long GetMemoryBytes()
    {
        // Reference size + list overhead + object references
        return 24 + (_objects.Capacity * 8);
    }
}
```

---

### 4. SpatialGridStats (Struct)

**Purpose**: Provide memory and performance statistics

**Complete Definition**:

```csharp
/// <summary>
/// Statistics for spatial grid memory and performance.
/// </summary>
public struct SpatialGridStats
{
    /// <summary>Total number of cells allocated</summary>
    public int CellCount { get; set; }

    /// <summary>Total number of objects registered</summary>
    public int ObjectCount { get; set; }

    /// <summary>Average objects per cell</summary>
    public float AverageObjectsPerCell { get; set; }

    /// <summary>Maximum objects in single cell</summary>
    public int MaxObjectsInCell { get; set; }

    /// <summary>Number of empty cells</summary>
    public int EmptyCellCount { get; set; }

    /// <summary>Estimated memory usage (bytes)</summary>
    public long EstimatedMemoryBytes { get; set; }

    /// <summary>Cell size in world units</summary>
    public float CellSize { get; set; }

    /// <summary>
    /// String representation for debugging.
    /// </summary>
    public override string ToString()
    {
        return $"SpatialGrid Stats: " +
               $"{ObjectCount} objects in {CellCount} cells, " +
               $"Avg {AverageObjectsPerCell:F1} objects/cell, " +
               $"Max {MaxObjectsInCell} in one cell, " +
               $"Memory ~{EstimatedMemoryBytes / 1024}KB";
    }
}
```

---

## Integration with ChunkStreamer

### Chunk-Based Grid Management

The SpatialGrid integrates with ChunkStreamer to automatically manage objects as chunks load/unload:

```csharp
/// <summary>
/// Example integration with ChunkStreamer.
/// Register objects when chunk loads, unregister when unloads.
/// </summary>
public class ChunkSpatialIntegration : MonoBehaviour
{
    private SpatialGrid _spatialGrid;
    private ChunkStreamer _chunkStreamer;

    void Awake()
    {
        _spatialGrid = new SpatialGrid(50f); // Cell size = half chunk size
        _chunkStreamer = ServiceLocator.Get<IChunkStreamer>();

        // Subscribe to chunk events
        EventBus.Subscribe<ChunkLoadedEvent>(OnChunkLoaded);
        EventBus.Subscribe<ChunkUnloadedEvent>(OnChunkUnloaded);
    }

    void OnChunkLoaded(ChunkLoadedEvent evt)
    {
        // Register all objects in loaded chunk
        var chunk = evt.Chunk;
        foreach (var obj in chunk.Objects)
        {
            Vector3 position = obj.transform.position;
            _spatialGrid.RegisterObject(obj, position);
        }
    }

    void OnChunkUnloaded(ChunkUnloadedEvent evt)
    {
        // Unregister all objects in unloaded chunk
        var chunk = evt.Chunk;
        foreach (var obj in chunk.Objects)
        {
            _spatialGrid.UnregisterObject(obj);
        }
    }

    void Update()
    {
        // Update moving objects in spatial grid
        // (Called by object movement scripts)
    }
}
```

---

## Radius Query Algorithm

### Step-by-Step Process

```csharp
/// <summary>
/// Internal implementation of radius query.
/// </summary>
private List<GameObject> QueryRadiusInternal(Vector3 center, float radius)
{
    // Step 1: Convert center position to grid coordinate
    GridCoordinate centerCell = WorldToGrid(center);

    // Step 2: Calculate cell range to check
    // Radius of 50 units with cell size 50 = check 1 cell in each direction
    // Radius of 100 units with cell size 50 = check 2 cells in each direction
    int cellRange = Mathf.CeilToInt(radius / CellSize);

    // Step 3: Get all cells within range
    List<GridCoordinate> cellsToCheck = centerCell.GetWithinDistance(cellRange);

    // Step 4: Gather objects from cells
    var candidates = new List<GameObject>(64); // Pre-allocate
    foreach (var coord in cellsToCheck)
    {
        if (_cells.TryGetValue(coord, out GridCell cell))
        {
            candidates.AddRange(cell.GetObjects());
        }
    }

    // Step 5: Precise distance filtering
    var results = new List<GameObject>(candidates.Count);
    float radiusSquared = radius * radius; // Avoid sqrt in loop

    foreach (var obj in candidates)
    {
        Vector3 position = obj.transform.position;
        float distanceSquared = (position - center).sqrMagnitude;

        if (distanceSquared <= radiusSquared)
        {
            results.Add(obj);
        }
    }

    return results;
}
```

### Query Performance

**Cell Range Calculation**:
- Radius = 25 units, Cell Size = 50 → Check 1 cell range (9 cells)
- Radius = 75 units, Cell Size = 50 → Check 2 cell range (27 cells)
- Radius = 125 units, Cell Size = 50 → Check 3 cell range (63 cells)

**Performance Targets**:
| Objects | Radius | Cells Checked | Objects Checked | Target Time |
|---------|--------|---------------|-----------------|-------------|
| 1000    | 50     | 9 cells       | ~90 objects     | <0.5ms      |
| 1000    | 100    | 27 cells      | ~270 objects    | <1.0ms      |
| 1000    | 150    | 63 cells      | ~630 objects    | <1.5ms      |

---

## Performance Considerations

### Memory Optimization

1. **Sparse Grid**:
   - Only allocate cells that contain objects
   - Empty regions use zero memory
   - Typical usage: 50-100 cells for 1000 objects

2. **Pre-allocation**:
   - GridCell pre-allocates List capacity (16 objects)
   - Reduces List resize operations
   - Amortized O(1) add/remove

3. **Memory Budget**:
   ```
   Memory per cell = 24 bytes (reference) + 128 bytes (List capacity) = ~152 bytes
   100 cells × 152 bytes = ~15 KB
   Object-to-cell map (1000 objects) = ~16 KB (Dictionary overhead)
   Total: ~31 KB for 1000 objects
   ```

### Performance Optimization

1. **Update Strategy**:
   - Only update objects that actually moved
   - Check if position change crosses cell boundary
   - Skip update if object still in same cell

```csharp
/// <summary>
/// Optimized update: only reassign if cell changed.
/// </summary>
public void UpdateObject(GameObject obj, Vector3 newPosition)
{
    if (!_objectToCell.TryGetValue(obj, out GridCoordinate oldCell))
        throw new InvalidOperationException("Object not registered");

    GridCoordinate newCell = WorldToGrid(newPosition);

    // Same cell? No update needed
    if (oldCell == newCell)
        return;

    // Different cell: remove from old, add to new
    _cells[oldCell].Remove(obj);
    if (_cells[oldCell].IsEmpty)
        _cells.Remove(oldCell); // Release empty cell

    if (!_cells.TryGetValue(newCell, out GridCell targetCell))
    {
        targetCell = new GridCell(newCell);
        _cells[newCell] = targetCell;
    }

    targetCell.Add(obj);
    _objectToCell[obj] = newCell;
}
```

2. **Query Optimization**:
   - Use `sqrMagnitude` instead of `Distance()` (avoid sqrt)
   - Pre-allocate result lists with estimated capacity
   - Early-out for cells outside radius bounds

3. **Cell Size Selection**:
   - Recommended: 50 units (half of chunk size)
   - Rationale: Average object radius ~10-20 units
   - Result: Most queries check 9-27 cells
   - Balance: Too small = more cells, too large = more candidates

---

## Edge Cases & Error Handling

### Edge Case 1: Object Outside World Bounds

**Scenario**: Object registered at position beyond expected world size

**Behavior**:
- Grid coordinate calculated normally (no bounds check)
- Negative coordinates supported
- Very large coordinates supported (limited by int32 range)
- Memory only allocated for occupied cells

**Test Case**: `SpatialGrid_ObjectOutsideBounds_RegistersCorrectly()`

---

### Edge Case 2: Duplicate Registration

**Scenario**: Attempt to register same object twice

**Behavior**:
- Throw `InvalidOperationException` with clear message
- Prevents duplicate entries in different cells
- Prevents corruption of object-to-cell mapping

**Test Case**: `SpatialGrid_RegisterDuplicate_ThrowsException()`

---

### Edge Case 3: Update Unregistered Object

**Scenario**: Call `UpdateObject()` on object not in grid

**Behavior**:
- Throw `InvalidOperationException` with clear message
- Suggest calling `RegisterObject()` first
- No corruption of grid state

**Test Case**: `SpatialGrid_UpdateUnregistered_ThrowsException()`

---

### Edge Case 4: Large Radius Query

**Scenario**: Query radius = 500 units (covers hundreds of cells)

**Behavior**:
- Calculate correct cell range (10 cell range = ~1331 cells)
- Skip empty cells (only check occupied cells)
- Return all objects within radius
- May take >1ms for very large queries
- Log warning if query exceeds performance target

**Test Case**: `SpatialGrid_LargeRadiusQuery_ReturnsCorrectObjects()`

---

### Edge Case 5: Query Empty Region

**Scenario**: Query radius in region with no objects/cells

**Behavior**:
- Return empty list (never null)
- Fast execution (<0.1ms) due to sparse grid
- No cells allocated, no objects checked

**Test Case**: `SpatialGrid_QueryEmptyRegion_ReturnsEmptyList()`

---

### Edge Case 6: Zero or Negative Radius

**Scenario**: Query with radius ≤ 0

**Behavior**:
- Treat as valid query (zero radius = no objects)
- Return empty list
- Do not throw exception

**Test Case**: `SpatialGrid_ZeroRadius_ReturnsEmptyList()`

---

### Edge Case 7: Null GameObject

**Scenario**: Register, update, or unregister with null object

**Behavior**:
- Throw `ArgumentNullException` with parameter name
- Clear error message: "obj cannot be null"
- No corruption of grid state

**Test Case**: `SpatialGrid_NullObject_ThrowsArgumentNullException()`

---

## Test Strategy

### Unit Test Requirements (Week 3 Day 5)

```csharp
// ==================== REGISTRATION TESTS (10 tests) ====================

[Test]
public void SpatialGrid_RegisterObject_AppearsInCorrectCell()
{
    // Arrange: Create grid, object at (0, 0, 0)
    // Act: Register object
    // Assert: Object in cell (0, 0, 0)
}

[Test]
public void SpatialGrid_RegisterMultipleObjects_AppearsInCorrectCells()
{
    // Arrange: Create grid, 5 objects at different positions
    // Act: Register all objects
    // Assert: Each object in correct cell
}

[Test]
public void SpatialGrid_RegisterDuplicate_ThrowsException()
{
    // Arrange: Register object once
    // Act: Attempt to register same object again
    // Assert: InvalidOperationException thrown
}

[Test]
public void SpatialGrid_UnregisterObject_RemovesFromCell()
{
    // Arrange: Register object
    // Act: Unregister object
    // Assert: Object not in grid, cell empty or removed
}

[Test]
public void SpatialGrid_UnregisterNonExistent_ReturnsFalse()
{
    // Arrange: Empty grid
    // Act: Unregister object
    // Assert: Returns false, no exception
}

// ==================== UPDATE TESTS (8 tests) ====================

[Test]
public void SpatialGrid_ObjectMoves_UpdatesCellAssignment()
{
    // Arrange: Register object at (0, 0, 0) [cell 0,0,0]
    // Act: Update object to (100, 0, 0) [cell 2,0,0]
    // Assert: Object in cell (2, 0, 0), removed from (0, 0, 0)
}

[Test]
public void SpatialGrid_ObjectMovesSameCell_NoReassignment()
{
    // Arrange: Register object at (0, 0, 0)
    // Act: Update object to (10, 10, 10) [still cell 0,0,0]
    // Assert: Object still in same cell, no cell change
}

[Test]
public void SpatialGrid_UpdateUnregistered_ThrowsException()
{
    // Arrange: Unregistered object
    // Act: Call UpdateObject
    // Assert: InvalidOperationException thrown
}

[Test]
public void SpatialGrid_UpdateToNegativePosition_WorksCorrectly()
{
    // Arrange: Register object at (0, 0, 0)
    // Act: Update object to (-50, -50, -50)
    // Assert: Object in cell (-1, -1, -1)
}

// ==================== QUERY TESTS (12 tests) ====================

[Test]
public void SpatialGrid_QueryRadius_ReturnsOnlyNearbyObjects()
{
    // Arrange: 10 objects, 3 within 50 units of (0,0,0), 7 outside
    // Act: QueryRadius((0,0,0), 50f)
    // Assert: Returns exactly 3 objects
}

[Test]
public void SpatialGrid_QueryRadius_ExactBoundary_IncludesObject()
{
    // Arrange: Object at exactly 50 units from center
    // Act: QueryRadius(center, 50f)
    // Assert: Object included in results
}

[Test]
public void SpatialGrid_QueryRadius_EmptyRegion_ReturnsEmptyList()
{
    // Arrange: Objects far away from query center
    // Act: QueryRadius((1000, 1000, 1000), 50f)
    // Assert: Empty list returned (not null)
}

[Test]
public void SpatialGrid_QueryRadius_ZeroRadius_ReturnsEmptyList()
{
    // Arrange: Objects at various positions
    // Act: QueryRadius(center, 0f)
    // Assert: Empty list returned
}

[Test]
public void SpatialGrid_QueryCell_ReturnsObjectsInCell()
{
    // Arrange: 3 objects in cell (0,0,0), 2 in cell (1,0,0)
    // Act: QueryCell((0, 0, 0))
    // Assert: Returns 3 objects from cell (0,0,0)
}

[Test]
public void SpatialGrid_QueryCell_EmptyCell_ReturnsEmptyList()
{
    // Arrange: No objects in cell (5, 5, 5)
    // Act: QueryCell((5, 5, 5))
    // Assert: Empty list returned
}

// ==================== PERFORMANCE TESTS (6 tests) ====================

[Test]
public void SpatialGrid_1000Objects_RegistersUnder10ms()
{
    // Arrange: 1000 objects at random positions
    // Act: Register all objects, measure time
    // Assert: Total time <10ms
}

[Test]
public void SpatialGrid_1000Objects_QueryPerformsUnder1ms()
{
    // Arrange: 1000 objects registered
    // Act: QueryRadius() with 100-unit radius, measure time
    // Assert: Query time <1ms
}

[Test]
public void SpatialGrid_1000Objects_UpdatePerformsUnder5ms()
{
    // Arrange: 1000 objects registered
    // Act: Update all 1000 objects to new positions, measure time
    // Assert: Total update time <5ms
}

[Test]
public void SpatialGrid_1000Objects_MemoryUnder50KB()
{
    // Arrange: 1000 objects registered in ~100 cells
    // Act: Get memory stats
    // Assert: EstimatedMemoryBytes <50,000
}

[Test]
public void SpatialGrid_10000Queries_AverageUnder1ms()
{
    // Arrange: 1000 objects registered
    // Act: Perform 10,000 radius queries at random positions
    // Assert: Average query time <1ms
}

[Test]
public void SpatialGrid_FrequentUpdates_NoMemoryLeaks()
{
    // Arrange: 100 objects
    // Act: Update each object 1000 times (100,000 updates)
    // Assert: Memory usage stable, no leaks
}

// ==================== COORDINATE TESTS (8 tests) ====================

[Test]
public void GridCoordinate_Equality_WorksCorrectly()
{
    // Arrange: Two coordinates (1, 2, 3)
    // Act: Compare with ==, Equals()
    // Assert: Both return true
}

[Test]
public void GridCoordinate_HashCode_ConsistentForSameValue()
{
    // Arrange: Two coordinates (1, 2, 3)
    // Act: Get hash codes
    // Assert: Hash codes identical
}

[Test]
public void GridCoordinate_ManhattanDistance_CalculatesCorrectly()
{
    // Arrange: (0,0,0) and (1,1,1)
    // Act: Calculate distance
    // Assert: Distance = 3
}

[Test]
public void GridCoordinate_GetAdjacent_Returns6Neighbors()
{
    // Arrange: Coordinate (0, 0, 0)
    // Act: GetAdjacent()
    // Assert: Returns 6 face-adjacent coordinates
}

[Test]
public void GridCoordinate_GetWithinDistance_ReturnsCorrectCount()
{
    // Arrange: Coordinate (0, 0, 0), distance 1
    // Act: GetWithinDistance(1)
    // Assert: Returns 7 coordinates (center + 6 adjacent)
}

[Test]
public void SpatialGrid_WorldToGrid_ConvertsCorrectly()
{
    // Arrange: Grid with cell size 50
    // Act: WorldToGrid((75, 125, -25))
    // Assert: Returns GridCoordinate(1, 2, -1)
}

[Test]
public void SpatialGrid_GridToWorld_ReturnsCenter()
{
    // Arrange: Grid with cell size 50
    // Act: GridToWorld((1, 2, -1))
    // Assert: Returns (75, 125, -25) [cell center]
}

[Test]
public void SpatialGrid_GetCellBounds_CalculatesCorrectBounds()
{
    // Arrange: Grid with cell size 50
    // Act: GetCellBounds((0, 0, 0))
    // Assert: Bounds center (25, 25, 25), size (50, 50, 50)
}

// ==================== EDGE CASE TESTS (10 tests) ====================

[Test]
public void SpatialGrid_NullObject_ThrowsArgumentNullException()
{
    // Arrange: Null GameObject
    // Act: RegisterObject(null, Vector3.zero)
    // Assert: ArgumentNullException thrown
}

[Test]
public void SpatialGrid_LargeRadiusQuery_ReturnsAllObjects()
{
    // Arrange: 100 objects spread across 1000 units
    // Act: QueryRadius((0,0,0), 1000f)
    // Assert: Returns all 100 objects
}

[Test]
public void SpatialGrid_NegativeCoordinates_WorkCorrectly()
{
    // Arrange: Objects at negative positions
    // Act: Register, query, update
    // Assert: All operations work correctly
}

[Test]
public void SpatialGrid_VeryLargeCoordinates_WorkCorrectly()
{
    // Arrange: Objects at (10000, 10000, 10000)
    // Act: Register and query
    // Assert: Correct cell assignment and query
}

[Test]
public void SpatialGrid_ClearAll_RemovesAllObjects()
{
    // Arrange: 100 objects registered
    // Act: Clear()
    // Assert: ObjectCount = 0, CellCount = 0
}

// ==================== INTEGRATION TESTS (6 tests) ====================

[UnityTest]
public IEnumerator SpatialGrid_IntegrateWithChunkStreamer_WorksCorrectly()
{
    // Arrange: ChunkStreamer + SpatialGrid
    // Act: Load chunk, register objects, unload chunk
    // Assert: Objects registered/unregistered correctly
}

[UnityTest]
public IEnumerator SpatialGrid_ObjectMovesAcrossChunks_UpdatesCorrectly()
{
    // Arrange: Object in chunk A, moves to chunk B
    // Act: Update position as chunk streams
    // Assert: Object in correct cell at all times
}

[UnityTest]
public IEnumerator SpatialGrid_CollisionDetection_UsesGrid()
{
    // Arrange: 100 objects, collision system
    // Act: Detect collisions using QueryRadius
    // Assert: Only nearby objects checked, performance target met
}
```

### Test Coverage Targets

- **Overall Coverage**: 90%+
- **Core Query Logic**: 95%+
- **Registration/Update**: 95%+
- **Edge Cases**: 90%+
- **Performance**: 100% (all benchmarks tested)

**Total Tests**: 60 comprehensive unit tests

---

## Performance Targets

### Time Targets

| Operation                  | Target Time | Critical Time | Notes |
|----------------------------|-------------|---------------|-------|
| RegisterObject()           | <0.01ms     | <0.05ms       | O(1) dictionary ops |
| UnregisterObject()         | <0.01ms     | <0.05ms       | O(1) dictionary ops |
| UpdateObject() (same cell) | <0.005ms    | <0.01ms       | Early-out optimization |
| UpdateObject() (move cell) | <0.02ms     | <0.05ms       | Remove + add |
| QueryRadius() (50 radius)  | <0.5ms      | <1.0ms        | ~90 objects checked |
| QueryRadius() (100 radius) | <1.0ms      | <2.0ms        | ~270 objects checked |
| WorldToGrid()              | <0.001ms    | <0.005ms      | Simple math |

### Memory Targets

| Resource                   | Target      | Maximum       | Notes |
|----------------------------|-------------|---------------|-------|
| Memory per cell            | ~152 bytes  | ~256 bytes    | List + overhead |
| Memory per object entry    | ~16 bytes   | ~32 bytes     | Dictionary entry |
| Total (1000 objects)       | ~31 KB      | ~50 KB        | 100 cells + map |
| Total (10000 objects)      | ~310 KB     | ~500 KB       | 1000 cells + map |

### Scalability Targets

| Object Count | Cell Count | Query Time (100 radius) | Memory Usage |
|--------------|------------|-------------------------|--------------|
| 100          | ~10        | <0.1ms                  | ~3 KB        |
| 1000         | ~100       | <1.0ms                  | ~31 KB       |
| 10000        | ~1000      | <10ms                   | ~310 KB      |

---

## Usage Examples

### Example 1: Basic Registration and Query

```csharp
// Create spatial grid with 50-unit cells
var grid = new SpatialGrid(50f);

// Register objects
foreach (var asteroid in asteroids)
{
    grid.RegisterObject(asteroid, asteroid.transform.position);
}

// Query for objects near player
Vector3 playerPos = player.transform.position;
List<GameObject> nearbyObjects = grid.QueryRadius(playerPos, 100f);

// Check for collisions only with nearby objects
foreach (var obj in nearbyObjects)
{
    float distance = Vector3.Distance(playerPos, obj.transform.position);
    if (distance < collisionRadius)
    {
        // Handle collision
    }
}
```

### Example 2: Update Moving Objects

```csharp
// Update moving objects every frame
void Update()
{
    foreach (var movingObj in movingObjects)
    {
        Vector3 newPosition = movingObj.transform.position;

        // Only update if position changed significantly
        if (Vector3.Distance(newPosition, movingObj.lastPosition) > 0.1f)
        {
            grid.UpdateObject(movingObj.gameObject, newPosition);
            movingObj.lastPosition = newPosition;
        }
    }
}
```

### Example 3: Integration with ChunkStreamer

```csharp
void OnChunkLoaded(ChunkLoadedEvent evt)
{
    // Register all objects from loaded chunk
    foreach (var obj in evt.Chunk.Objects)
    {
        Vector3 position = obj.transform.position;
        _spatialGrid.RegisterObject(obj, position);
    }
}

void OnChunkUnloaded(ChunkUnloadedEvent evt)
{
    // Unregister all objects from unloaded chunk
    foreach (var obj in evt.Chunk.Objects)
    {
        _spatialGrid.UnregisterObject(obj);
    }
}
```

### Example 4: Debug Visualization

```csharp
void OnDrawGizmos()
{
    if (_spatialGrid != null)
    {
        // Draw occupied cells
        _spatialGrid.DebugDrawCells(Color.green, 0f);

        // Draw query visualization
        if (_showQueryDebug)
        {
            var results = _spatialGrid.QueryRadius(queryCenter, queryRadius);
            _spatialGrid.DebugDrawQuery(queryCenter, queryRadius, results);
        }
    }
}
```

---

## Success Criteria

### Functional Requirements

- ✅ Register objects at any position (positive/negative coordinates)
- ✅ Unregister objects cleanly (no leaks)
- ✅ Update objects when they move
- ✅ Query objects within radius accurately
- ✅ Skip update if object stays in same cell
- ✅ Handle edge cases (null, duplicates, out-of-bounds)
- ✅ Provide coordinate conversion utilities
- ✅ Support debug visualization

### Performance Requirements

- ✅ Query 1000 objects: <1ms (100-unit radius)
- ✅ Register 1000 objects: <10ms total
- ✅ Update 1000 objects: <5ms total
- ✅ Memory: <50KB for 1000 objects
- ✅ Zero allocations per query (reuse lists)
- ✅ Sparse grid (only allocate occupied cells)

### Quality Requirements

- ✅ 90%+ overall code coverage
- ✅ 60+ comprehensive unit tests
- ✅ All edge cases tested
- ✅ Performance benchmarks documented
- ✅ Integration tests with ChunkStreamer
- ✅ XML documentation for all public APIs

---

## Implementation Guidelines

### Memory Optimization

1. **Sparse Grid**: Only allocate cells with objects
2. **Pre-allocation**: Pre-allocate List capacity in GridCell
3. **Reuse Collections**: Clear and reuse instead of allocating new
4. **Struct for Coordinate**: Avoid heap allocation for coordinates

### Performance Optimization

1. **Early-Out**: Skip update if object in same cell
2. **Square Distance**: Use `sqrMagnitude` to avoid sqrt
3. **Dictionary Lookup**: O(1) for object-to-cell mapping
4. **Cell Iteration**: Only check occupied cells

### Code Quality

1. **Null Checks**: Validate all input parameters
2. **Clear Exceptions**: Descriptive error messages
3. **XML Documentation**: Document all public APIs
4. **Debug Tools**: Visualization for debugging

---

## Next Steps (Implementation Phase)

### Week 3 Day 5 Tasks

1. **Create SpatialGrid Implementation** (`src/Core/SeamlessSpace/SpatialGrid.cs`)
2. **Create GridCoordinate Struct** (in same file)
3. **Create GridCell Internal Class** (in same file)
4. **Create SpatialGridStats Struct** (in same file)
5. **Create Test Suite** (`tests/Core/SeamlessSpace/SpatialGridTests.cs`)
6. **Write RED Tests** (60 failing tests covering all scenarios)
7. **Implement GREEN Phase** (Make all tests pass)
8. **REFACTOR** (Optimize for <1ms query performance)
9. **Integration Testing** (Test with ChunkStreamer)
10. **Performance Benchmarking** (Validate all performance targets)
11. **Documentation** (XML docs for all public APIs)

### Coordination with Other Agents

- **Tester Agent**: Create comprehensive test suite from test strategy
- **Coder Agent**: Implement SpatialGrid based on this specification
- **Reviewer Agent**: Review for performance and memory efficiency
- **Architect Agent** (this document): Design review and integration verification

---

## Appendix: Cell Size Selection

### Cell Size vs. Performance

| Cell Size | Typical Objects/Cell | Cells Checked (100 radius) | Query Time (1000 objects) |
|-----------|----------------------|----------------------------|---------------------------|
| 25 units  | 2-3                  | 63 cells                   | ~0.8ms                    |
| 50 units  | 8-10                 | 27 cells                   | ~1.0ms                    |
| 100 units | 32-40                | 9 cells                    | ~1.2ms                    |
| 200 units | 128-160              | 3 cells                    | ~2.0ms                    |

**Recommendation**: 50 units (half of chunk size)
- Balances cell count vs. objects per cell
- Aligns with chunk boundaries
- Optimal for typical query radius (50-100 units)

---

**Document Status**: Ready for Implementation
**Approval**: Architecture Design Complete
**Next Phase**: RED Phase - Test Writing (Week 3 Day 5)
**Dependencies**:
- Zone3D Implementation (Week 3 Day 1-2) ✅
- ChunkStreamer Implementation (Week 3 Day 3-4) ✅
