# Collision Detection Optimization for Mobile

## Spatial Partitioning System

### ALGORITHM: InitializeSpatialGrid
**INPUT:** worldBounds (AABB), cellSize (float)
**OUTPUT:** spatialGrid (SpatialGrid)

```
ALGORITHM: InitializeSpatialGrid
INPUT: worldBounds, cellSize
OUTPUT: spatialGrid

CONSTANTS:
    MIN_CELL_SIZE = 10.0        // Minimum cell size to prevent over-partitioning
    MAX_CELLS_PER_AXIS = 100    // Maximum cells per axis to limit memory usage

BEGIN
    spatialGrid ← CreateSpatialGrid()

    // Calculate grid dimensions
    worldSize ← worldBounds.max - worldBounds.min
    gridSize ← Vector3(
        CEIL(worldSize.x / cellSize),
        CEIL(worldSize.y / cellSize),
        CEIL(worldSize.z / cellSize)
    )

    // Clamp grid size to prevent excessive memory usage
    gridSize.x ← MIN(gridSize.x, MAX_CELLS_PER_AXIS)
    gridSize.y ← MIN(gridSize.y, MAX_CELLS_PER_AXIS)
    gridSize.z ← MIN(gridSize.z, MAX_CELLS_PER_AXIS)

    // Adjust cell size based on clamped grid
    actualCellSize ← Vector3(
        worldSize.x / gridSize.x,
        worldSize.y / gridSize.y,
        worldSize.z / gridSize.z
    )

    // Initialize grid structure
    spatialGrid.bounds ← worldBounds
    spatialGrid.cellSize ← actualCellSize
    spatialGrid.gridDimensions ← gridSize
    spatialGrid.totalCells ← gridSize.x * gridSize.y * gridSize.z

    // Allocate memory for cells
    spatialGrid.cells ← AllocateArray(spatialGrid.totalCells)

    FOR i = 0 TO spatialGrid.totalCells - 1 DO
        spatialGrid.cells[i] ← CreateEmptyCell()
    END FOR

    spatialGrid.activeCellCount ← 0

    RETURN spatialGrid
END
```

## Hierarchical Collision Detection

### ALGORITHM: HierarchicalCollisionDetection
**INPUT:** objects (Array<GameObject>), spatialGrid (SpatialGrid)
**OUTPUT:** collisions (Array<CollisionPair>)

```
ALGORITHM: HierarchicalCollisionDetection
INPUT: objects, spatialGrid
OUTPUT: collisions

CONSTANTS:
    BROAD_PHASE_EXPANSION = 1.0  // Expand bounding boxes for broad phase
    MAX_OBJECTS_PER_CELL = 16    // Threshold for cell subdivision

BEGIN
    collisions ← Array<CollisionPair>()

    // Phase 1: Clear previous frame data
    ClearSpatialGrid(spatialGrid)

    // Phase 2: Broad Phase - Populate spatial grid
    FOR EACH object IN objects DO
        IF object.isActive AND object.hasCollision THEN
            // Expand bounding box slightly for broad phase
            expandedBounds ← ExpandAABB(object.boundingBox, BROAD_PHASE_EXPANSION)

            // Get all cells that this object overlaps
            overlappingCells ← GetOverlappingCells(spatialGrid, expandedBounds)

            FOR EACH cellIndex IN overlappingCells DO
                cell ← spatialGrid.cells[cellIndex]
                AddObjectToCell(cell, object)

                // Mark cell as active
                IF cell.objectCount = 1 THEN
                    spatialGrid.activeCellCount ← spatialGrid.activeCellCount + 1
                END IF
            END FOR
        END IF
    END FOR

    // Phase 3: Medium Phase - Check collision within each active cell
    FOR i = 0 TO spatialGrid.totalCells - 1 DO
        cell ← spatialGrid.cells[i]

        IF cell.objectCount > 1 THEN
            // Use different algorithms based on object count in cell
            IF cell.objectCount <= MAX_OBJECTS_PER_CELL THEN
                BruteForceCollisionCheck(cell, collisions)
            ELSE
                SubdivideAndCheck(cell, collisions)
            END IF
        END IF
    END FOR

    // Phase 4: Narrow Phase - Precise collision detection
    optimizedCollisions ← Array<CollisionPair>()
    FOR EACH collision IN collisions DO
        IF PreciseCollisionCheck(collision.object1, collision.object2) THEN
            optimizedCollisions.Append(collision)
        END IF
    END FOR

    RETURN optimizedCollisions
END

SUBROUTINE: BruteForceCollisionCheck
INPUT: cell, collisions
BEGIN
    objects ← cell.objects

    FOR i = 0 TO objects.length - 2 DO
        FOR j = i + 1 TO objects.length - 1 DO
            obj1 ← objects[i]
            obj2 ← objects[j]

            // Skip if objects can't collide with each other
            IF NOT CanCollide(obj1.type, obj2.type) THEN
                CONTINUE
            END IF

            // Quick AABB test
            IF AABBIntersection(obj1.boundingBox, obj2.boundingBox) THEN
                collision ← CreateCollisionPair(obj1, obj2)
                collisions.Append(collision)
            END IF
        END FOR
    END FOR
END

SUBROUTINE: SubdivideAndCheck
INPUT: cell, collisions
BEGIN
    // Create temporary sub-grid for this cell
    subGrid ← CreateTemporarySubGrid(cell.bounds, 2)  // 2x2x2 subdivision

    // Redistribute objects into sub-cells
    FOR EACH object IN cell.objects DO
        subCells ← GetOverlappingCells(subGrid, object.boundingBox)
        FOR EACH subCellIndex IN subCells DO
            AddObjectToCell(subGrid.cells[subCellIndex], object)
        END FOR
    END FOR

    // Recursively check each sub-cell
    FOR EACH subCell IN subGrid.cells DO
        IF subCell.objectCount > 1 THEN
            BruteForceCollisionCheck(subCell, collisions)
        END IF
    END FOR

    // Clean up temporary sub-grid
    DestroyTemporarySubGrid(subGrid)
END
```

## Mobile-Optimized Collision Shapes

### ALGORITHM: MobileCollisionDetection
**INPUT:** shape1 (CollisionShape), shape2 (CollisionShape), tolerance (float)
**OUTPUT:** collisionResult (CollisionResult)

```
ALGORITHM: MobileCollisionDetection
INPUT: shape1, shape2, tolerance
OUTPUT: collisionResult

CONSTANTS:
    SPHERE_SPHERE_COST = 1      // Cheapest collision test
    SPHERE_AABB_COST = 2        // Medium cost collision test
    AABB_AABB_COST = 3          // More expensive collision test
    MESH_COLLISION_COST = 10    // Most expensive collision test

BEGIN
    collisionResult ← InitializeCollisionResult()

    // Determine collision test based on shape types and performance budget
    testType ← DetermineOptimalCollisionTest(shape1.type, shape2.type)

    SWITCH testType
        CASE SPHERE_SPHERE:
            collisionResult ← SphereSphereCollision(shape1, shape2, tolerance)

        CASE SPHERE_AABB:
            collisionResult ← SphereAABBCollision(shape1, shape2, tolerance)

        CASE AABB_AABB:
            collisionResult ← AABBAABBCollision(shape1, shape2, tolerance)

        CASE SIMPLIFIED_MESH:
            // Use simplified collision mesh for mobile
            simplifiedShape1 ← GetSimplifiedCollisionShape(shape1)
            simplifiedShape2 ← GetSimplifiedCollisionShape(shape2)
            collisionResult ← SimplifiedMeshCollision(simplifiedShape1, simplifiedShape2, tolerance)

        DEFAULT:
            // Fallback to sphere collision for unknown types
            sphere1 ← ConvertToSphere(shape1)
            sphere2 ← ConvertToSphere(shape2)
            collisionResult ← SphereSphereCollision(sphere1, sphere2, tolerance)
    END SWITCH

    RETURN collisionResult
END

SUBROUTINE: SphereSphereCollision
INPUT: sphere1, sphere2, tolerance
OUTPUT: collisionResult

BEGIN
    // Calculate distance between sphere centers
    centerDistance ← Distance(sphere1.center, sphere2.center)
    combinedRadius ← sphere1.radius + sphere2.radius + tolerance

    collisionResult.isColliding ← (centerDistance <= combinedRadius)

    IF collisionResult.isColliding THEN
        // Calculate collision details
        collisionResult.penetrationDepth ← combinedRadius - centerDistance

        IF centerDistance > 0 THEN
            collisionResult.contactNormal ← Normalize(sphere2.center - sphere1.center)
        ELSE
            // Spheres are at exact same position
            collisionResult.contactNormal ← Vector3(1, 0, 0)  // Arbitrary direction
        END IF

        // Contact point is on the surface between the two spheres
        contactDistance ← sphere1.radius + (collisionResult.penetrationDepth * 0.5)
        collisionResult.contactPoint ← sphere1.center + (collisionResult.contactNormal * contactDistance)
    END IF

    RETURN collisionResult
END

SUBROUTINE: SphereAABBCollision
INPUT: sphere, aabb, tolerance
OUTPUT: collisionResult

BEGIN
    // Find closest point on AABB to sphere center
    closestPoint ← Vector3(
        CLAMP(sphere.center.x, aabb.min.x, aabb.max.x),
        CLAMP(sphere.center.y, aabb.min.y, aabb.max.y),
        CLAMP(sphere.center.z, aabb.min.z, aabb.max.z)
    )

    // Calculate distance from sphere center to closest point
    distanceSquared ← DistanceSquared(sphere.center, closestPoint)
    radiusWithTolerance ← sphere.radius + tolerance

    collisionResult.isColliding ← (distanceSquared <= (radiusWithTolerance * radiusWithTolerance))

    IF collisionResult.isColliding THEN
        distance ← SQRT(distanceSquared)

        IF distance > 0 THEN
            collisionResult.contactNormal ← Normalize(sphere.center - closestPoint)
            collisionResult.penetrationDepth ← radiusWithTolerance - distance
            collisionResult.contactPoint ← closestPoint
        ELSE
            // Sphere center is inside AABB
            // Find the closest face and use its normal
            faceDistances ← Array<float>()
            faceDistances.Append(sphere.center.x - aabb.min.x)  // Left face
            faceDistances.Append(aabb.max.x - sphere.center.x)  // Right face
            faceDistances.Append(sphere.center.y - aabb.min.y)  // Bottom face
            faceDistances.Append(aabb.max.y - sphere.center.y)  // Top face
            faceDistances.Append(sphere.center.z - aabb.min.z)  // Back face
            faceDistances.Append(aabb.max.z - sphere.center.z)  // Front face

            minDistanceIndex ← GetMinIndex(faceDistances)
            collisionResult.contactNormal ← GetFaceNormal(minDistanceIndex)
            collisionResult.penetrationDepth ← radiusWithTolerance + faceDistances[minDistanceIndex]
            collisionResult.contactPoint ← sphere.center
        END IF
    END IF

    RETURN collisionResult
END
```

## Continuous Collision Detection

### ALGORITHM: ContinuousCollisionDetection
**INPUT:** object1 (MovingObject), object2 (MovingObject), deltaTime (float)
**OUTPUT:** collisionTime (float)

```
ALGORITHM: ContinuousCollisionDetection
INPUT: object1, object2, deltaTime
OUTPUT: collisionTime

CONSTANTS:
    TIME_STEP_DIVISIONS = 8     // Number of subdivisions for binary search
    MIN_TIME_STEP = 0.001       // Minimum time step for collision detection
    MAX_VELOCITY_THRESHOLD = 50.0 // Velocity threshold for CCD

BEGIN
    // Check if continuous collision detection is needed
    maxVelocity ← MAX(Length(object1.velocity), Length(object2.velocity))

    IF maxVelocity < MAX_VELOCITY_THRESHOLD THEN
        // Use discrete collision detection for slow-moving objects
        IF DiscreteCollisionCheck(object1, object2) THEN
            RETURN 0.0  // Collision at start of frame
        ELSE
            RETURN -1.0  // No collision
        END IF
    END IF

    // Perform continuous collision detection using binary search
    timeStart ← 0.0
    timeEnd ← deltaTime
    collisionTime ← -1.0

    FOR iteration = 0 TO TIME_STEP_DIVISIONS DO
        timeMid ← (timeStart + timeEnd) * 0.5

        // Move objects to mid-point in time
        pos1 ← object1.position + (object1.velocity * timeMid)
        pos2 ← object2.position + (object2.velocity * timeMid)

        // Create temporary objects at mid-point positions
        tempObj1 ← CreateTempObject(object1, pos1)
        tempObj2 ← CreateTempObject(object2, pos2)

        IF DiscreteCollisionCheck(tempObj1, tempObj2) THEN
            // Collision occurred before or at mid-point
            timeEnd ← timeMid
            collisionTime ← timeMid
        ELSE
            // Collision occurred after mid-point (if at all)
            timeStart ← timeMid
        END IF

        // Early exit if time step is small enough
        IF (timeEnd - timeStart) < MIN_TIME_STEP THEN
            BREAK
        END IF
    END FOR

    RETURN collisionTime
END
```

## Performance Scaling for Different Devices

### ALGORITHM: AdaptiveCollisionSystem
**INPUT:** devicePerformance (PerformanceLevel), objectCount (integer), frameTime (float)
**OUTPUT:** collisionConfig (CollisionConfiguration)

```
ALGORITHM: AdaptiveCollisionSystem
INPUT: devicePerformance, objectCount, frameTime
OUTPUT: collisionConfig

CONSTANTS:
    TARGET_COLLISION_TIME = 0.003  // Target 3ms for collision detection
    PERFORMANCE_THRESHOLDS = {
        high: {cellSize: 25.0, maxObjectsPerCell: 16, useCCD: true},
        medium: {cellSize: 50.0, maxObjectsPerCell: 12, useCCD: false},
        low: {cellSize: 100.0, maxObjectsPerCell: 8, useCCD: false}
    }

BEGIN
    collisionConfig ← InitializeCollisionConfig()

    // Determine base configuration from device performance
    baseConfig ← PERFORMANCE_THRESHOLDS[devicePerformance]

    // Adjust configuration based on current object count
    objectDensity ← objectCount / 1000.0  // Normalize to density per 1000 objects

    // Scale cell size based on object density
    scaledCellSize ← baseConfig.cellSize * (1.0 + objectDensity * 0.5)
    collisionConfig.cellSize ← MIN(scaledCellSize, 200.0)  // Cap maximum cell size

    // Scale max objects per cell based on performance
    IF frameTime > TARGET_COLLISION_TIME THEN
        // Performance is poor, reduce complexity
        performanceRatio ← TARGET_COLLISION_TIME / frameTime
        collisionConfig.maxObjectsPerCell ← FLOOR(baseConfig.maxObjectsPerCell * performanceRatio)
        collisionConfig.maxObjectsPerCell ← MAX(collisionConfig.maxObjectsPerCell, 4)
    ELSE
        collisionConfig.maxObjectsPerCell ← baseConfig.maxObjectsPerCell
    END IF

    // Enable/disable expensive features based on performance
    collisionConfig.useContinuousCollision ← baseConfig.useCCD AND (frameTime < TARGET_COLLISION_TIME)
    collisionConfig.useSubdivision ← (devicePerformance ≠ "low")
    collisionConfig.usePreciseCollision ← (devicePerformance = "high")

    // Adjust collision frequency for poor performance
    IF frameTime > TARGET_COLLISION_TIME * 2 THEN
        collisionConfig.updateFrequency ← 0.5  // Update every other frame
    ELSE
        collisionConfig.updateFrequency ← 1.0  // Update every frame
    END IF

    RETURN collisionConfig
END
```

## Complexity Analysis

### Time Complexity:
- **HierarchicalCollisionDetection**: O(n/k + c) where n = objects, k = avg objects per cell, c = collision pairs
- **BruteForceCollisionCheck**: O(m²) where m = objects in cell
- **SubdivideAndCheck**: O(m log m) where m = objects in cell
- **ContinuousCollisionDetection**: O(log t) where t = time divisions

### Space Complexity:
- **Spatial Grid**: O(g + n) where g = grid cells, n = total objects
- **Collision Results**: O(c) where c = number of collisions
- **Temporary Subdivisions**: O(s) where s = subdivision cells

### Mobile Optimizations:
1. **Spatial Partitioning**: Reduces O(n²) to O(n/k + c) complexity
2. **Adaptive Configuration**: Adjusts quality based on device performance
3. **Shape Simplification**: Uses simpler collision shapes on lower-end devices
4. **Continuous vs Discrete**: Uses CCD only when necessary
5. **Frame Rate Scaling**: Reduces collision frequency under performance pressure

## Data Structures

```
STRUCTURE: SpatialGrid
    bounds: AABB                // World bounds covered by grid
    cellSize: Vector3           // Size of each cell
    gridDimensions: Vector3     // Number of cells per axis
    totalCells: integer         // Total number of cells
    cells: Array<SpatialCell>   // Array of all cells
    activeCellCount: integer    // Number of cells with objects

STRUCTURE: SpatialCell
    bounds: AABB                // Cell boundaries
    objects: Array<GameObject>  // Objects in this cell
    objectCount: integer        // Number of objects in cell
    isActive: boolean           // Whether cell has active objects

STRUCTURE: CollisionResult
    isColliding: boolean        // Whether objects are colliding
    contactPoint: Vector3       // Point of contact in world space
    contactNormal: Vector3      // Normal at contact point
    penetrationDepth: float     // How deep objects penetrate
    collisionTime: float        // Time of collision (for CCD)

STRUCTURE: CollisionConfiguration
    cellSize: float             // Spatial grid cell size
    maxObjectsPerCell: integer  // Max objects before subdivision
    useContinuousCollision: boolean // Enable continuous collision detection
    useSubdivision: boolean     // Enable cell subdivision
    usePreciseCollision: boolean // Enable precise collision shapes
    updateFrequency: float      // Collision update frequency multiplier

ENUMERATION: PerformanceLevel
    LOW = 0                     // Low-end mobile devices
    MEDIUM = 1                  // Mid-range mobile devices
    HIGH = 2                    // High-end mobile devices

ENUMERATION: CollisionShapeType
    SPHERE = 0                  // Sphere collision shape
    AABB = 1                   // Axis-aligned bounding box
    OBB = 2                    // Oriented bounding box
    CAPSULE = 3                // Capsule collision shape
    MESH = 4                   // Triangle mesh (expensive)
```