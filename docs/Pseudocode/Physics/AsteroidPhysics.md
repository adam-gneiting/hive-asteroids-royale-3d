# Asteroid Physics System

## Procedural Asteroid Movement and Rotation

### ALGORITHM: UpdateAsteroidPhysics
**INPUT:** deltaTime (float), asteroid (AsteroidState), gravitationalSources (Array<GravitySource>)
**OUTPUT:** updatedAsteroid (AsteroidState)

```
ALGORITHM: UpdateAsteroidPhysics
INPUT: deltaTime, asteroid, gravitationalSources
OUTPUT: updatedAsteroid

CONSTANTS:
    GRAVITY_CONSTANT = 6.67e-11  // Universal gravitational constant (scaled)
    MIN_GRAVITY_DISTANCE = 1.0   // Minimum distance for gravity calculation
    TUMBLE_DAMPENING = 0.999     // Slight dampening for realistic motion

BEGIN
    // Phase 1: Apply gravitational forces
    totalGravityForce ← Vector3.ZERO

    FOR EACH source IN gravitationalSources DO
        distance ← Distance(asteroid.position, source.position)

        IF distance > MIN_GRAVITY_DISTANCE THEN
            // F = G * m1 * m2 / r²
            gravityMagnitude ← (GRAVITY_CONSTANT * asteroid.mass * source.mass) / (distance * distance)
            gravityDirection ← Normalize(source.position - asteroid.position)
            gravityForce ← gravityDirection * gravityMagnitude
            totalGravityForce ← totalGravityForce + gravityForce
        END IF
    END FOR

    // Phase 2: Update linear motion
    acceleration ← totalGravityForce / asteroid.mass
    asteroid.velocity ← asteroid.velocity + (acceleration * deltaTime)
    asteroid.position ← asteroid.position + (asteroid.velocity * deltaTime)

    // Phase 3: Update rotational motion
    // Apply procedural tumbling motion
    asteroid.angularVelocity ← asteroid.angularVelocity * TUMBLE_DAMPENING

    // Update rotation using quaternion integration
    deltaRotation ← QuaternionFromEuler(asteroid.angularVelocity * deltaTime)
    asteroid.rotation ← asteroid.rotation * deltaRotation
    asteroid.rotation ← Normalize(asteroid.rotation)

    // Phase 4: Update bounding volumes for collision detection
    UpdateBoundingVolume(asteroid)

    RETURN asteroid
END
```

## Asteroid Fragmentation System

### ALGORITHM: FragmentAsteroid
**INPUT:** asteroid (AsteroidState), impactPoint (Vector3), impactForce (Vector3)
**OUTPUT:** fragments (Array<AsteroidState>)

```
ALGORITHM: FragmentAsteroid
INPUT: asteroid, impactPoint, impactForce
OUTPUT: fragments

CONSTANTS:
    MIN_FRAGMENT_SIZE = 0.5      // Minimum asteroid size for fragmentation
    FRAGMENT_COUNT_BASE = 3      // Base number of fragments
    FRAGMENT_COUNT_VARIANCE = 2  // Random variance in fragment count
    FRAGMENT_VELOCITY_SCALE = 2.0 // Velocity multiplier for fragments
    SIZE_REDUCTION_FACTOR = 0.6   // Size reduction per fragmentation

BEGIN
    fragments ← Array<AsteroidState>()

    // Check if asteroid is large enough to fragment
    IF asteroid.size < MIN_FRAGMENT_SIZE THEN
        RETURN fragments  // Empty array - no fragmentation
    END IF

    // Calculate number of fragments
    fragmentCount ← FRAGMENT_COUNT_BASE + Random(-FRAGMENT_COUNT_VARIANCE, FRAGMENT_COUNT_VARIANCE)
    fragmentCount ← MAX(2, fragmentCount)

    // Calculate fragment properties
    totalMass ← asteroid.mass
    fragmentMass ← totalMass / fragmentCount
    fragmentSize ← asteroid.size * SIZE_REDUCTION_FACTOR

    FOR i = 0 TO fragmentCount - 1 DO
        fragment ← CreateNewAsteroid()

        // Position fragments around impact point
        angle ← (i / fragmentCount) * 2 * PI
        offsetDistance ← asteroid.size * 0.5

        fragment.position ← impactPoint + Vector3(
            COS(angle) * offsetDistance,
            SIN(angle) * offsetDistance,
            Random(-offsetDistance, offsetDistance) * 0.5
        )

        // Inherit base velocity and add fragmentation velocity
        fragmentDirection ← Normalize(fragment.position - impactPoint)
        fragmentVelocity ← asteroid.velocity + (fragmentDirection * FRAGMENT_VELOCITY_SCALE)

        // Add some randomness
        randomVelocity ← Vector3(
            Random(-1.0, 1.0),
            Random(-1.0, 1.0),
            Random(-1.0, 1.0)
        ) * FRAGMENT_VELOCITY_SCALE * 0.5

        fragment.velocity ← fragmentVelocity + randomVelocity
        fragment.mass ← fragmentMass
        fragment.size ← fragmentSize + Random(-0.2, 0.2)  // Size variance

        // Random angular velocity for realistic tumbling
        fragment.angularVelocity ← Vector3(
            Random(-5.0, 5.0),
            Random(-5.0, 5.0),
            Random(-5.0, 5.0)
        )

        fragment.rotation ← RandomQuaternion()
        fragment.health ← CalculateHealthFromSize(fragment.size)

        fragments.Append(fragment)
    END FOR

    RETURN fragments
END
```

## Collision Detection Optimization

### ALGORITHM: OptimizedAsteroidCollision
**INPUT:** asteroids (Array<AsteroidState>), players (Array<PlayerState>), projectiles (Array<ProjectileState>)
**OUTPUT:** collisions (Array<CollisionData>)

```
ALGORITHM: OptimizedAsteroidCollision
INPUT: asteroids, players, projectiles
OUTPUT: collisions

CONSTANTS:
    SPATIAL_GRID_SIZE = 50.0     // Size of spatial grid cells
    MAX_OBJECTS_PER_CELL = 20    // Maximum objects per spatial cell

BEGIN
    collisions ← Array<CollisionData>()
    spatialGrid ← CreateSpatialGrid(SPATIAL_GRID_SIZE)

    // Phase 1: Populate spatial grid
    FOR EACH asteroid IN asteroids DO
        IF asteroid.isActive THEN
            cells ← GetOverlappingCells(spatialGrid, asteroid.boundingBox)
            FOR EACH cell IN cells DO
                cell.AddObject(asteroid, ObjectType.ASTEROID)
            END FOR
        END IF
    END FOR

    FOR EACH player IN players DO
        IF player.isActive THEN
            cells ← GetOverlappingCells(spatialGrid, player.boundingBox)
            FOR EACH cell IN cells DO
                cell.AddObject(player, ObjectType.PLAYER)
            END FOR
        END IF
    END FOR

    FOR EACH projectile IN projectiles DO
        IF projectile.isActive THEN
            cells ← GetOverlappingCells(spatialGrid, projectile.boundingBox)
            FOR EACH cell IN cells DO
                cell.AddObject(projectile, ObjectType.PROJECTILE)
            END FOR
        END IF
    END FOR

    // Phase 2: Check collisions within each cell
    FOR EACH cell IN spatialGrid.activeCells DO
        IF cell.objectCount > 1 THEN
            CheckCellCollisions(cell, collisions)
        END IF
    END FOR

    RETURN collisions
END

SUBROUTINE: CheckCellCollisions
INPUT: cell, collisions
BEGIN
    objects ← cell.objects

    FOR i = 0 TO objects.length - 2 DO
        FOR j = i + 1 TO objects.length - 1 DO
            obj1 ← objects[i]
            obj2 ← objects[j]

            // Skip invalid collision pairs
            IF NOT IsValidCollisionPair(obj1.type, obj2.type) THEN
                CONTINUE
            END IF

            // Broad phase: AABB collision
            IF NOT AABBIntersection(obj1.boundingBox, obj2.boundingBox) THEN
                CONTINUE
            END IF

            // Narrow phase: Sphere collision for performance
            distance ← Distance(obj1.position, obj2.position)
            combinedRadius ← obj1.radius + obj2.radius

            IF distance <= combinedRadius THEN
                collision ← CreateCollisionData(obj1, obj2, distance, combinedRadius)
                collisions.Append(collision)
            END IF
        END FOR
    END FOR
END
```

## Mobile Performance Optimization

### ALGORITHM: AdaptivePhysicsLOD
**INPUT:** asteroids (Array<AsteroidState>), cameraPosition (Vector3), performanceLevel (float)
**OUTPUT:** updatedAsteroids (Array<AsteroidState>)

```
ALGORITHM: AdaptivePhysicsLOD
INPUT: asteroids, cameraPosition, performanceLevel
OUTPUT: updatedAsteroids

CONSTANTS:
    LOD_DISTANCE_NEAR = 100.0    // Near LOD distance
    LOD_DISTANCE_FAR = 500.0     // Far LOD distance
    PERFORMANCE_THRESHOLDS = {
        low: 0.3,                // 30% performance = low detail
        medium: 0.6,             // 60% performance = medium detail
        high: 1.0                // 100% performance = high detail
    }

BEGIN
    updatedAsteroids ← Array<AsteroidState>()

    FOR EACH asteroid IN asteroids DO
        distance ← Distance(asteroid.position, cameraPosition)

        // Determine LOD level based on distance and performance
        lodLevel ← CalculateLODLevel(distance, performanceLevel)

        SWITCH lodLevel
            CASE LOD_HIGH:
                // Full physics simulation
                asteroid.updateFrequency ← 1.0  // Every frame
                asteroid.collisionDetail ← COLLISION_PRECISE
                asteroid.rotationSmoothing ← true

            CASE LOD_MEDIUM:
                // Reduced physics updates
                asteroid.updateFrequency ← 0.5  // Every other frame
                asteroid.collisionDetail ← COLLISION_SIMPLIFIED
                asteroid.rotationSmoothing ← true

            CASE LOD_LOW:
                // Minimal physics
                asteroid.updateFrequency ← 0.25 // Every 4th frame
                asteroid.collisionDetail ← COLLISION_SPHERE_ONLY
                asteroid.rotationSmoothing ← false

            CASE LOD_CULLED:
                // No physics updates
                asteroid.updateFrequency ← 0.0
                asteroid.collisionDetail ← COLLISION_NONE
                CONTINUE  // Skip this asteroid
        END SWITCH

        // Apply frame rate compensation
        IF asteroid.frameCounter % (1.0 / asteroid.updateFrequency) = 0 THEN
            compensatedDeltaTime ← deltaTime / asteroid.updateFrequency
            updatedAsteroid ← UpdateAsteroidPhysics(compensatedDeltaTime, asteroid, gravitationalSources)
            updatedAsteroids.Append(updatedAsteroid)
        ELSE
            // Use interpolated position for smooth movement
            updatedAsteroid ← InterpolateAsteroidState(asteroid, deltaTime)
            updatedAsteroids.Append(updatedAsteroid)
        END IF

        asteroid.frameCounter ← asteroid.frameCounter + 1
    END FOR

    RETURN updatedAsteroids
END

SUBROUTINE: CalculateLODLevel
INPUT: distance, performanceLevel
OUTPUT: lodLevel

BEGIN
    // Base LOD on distance
    baseLOD ← LOD_HIGH

    IF distance > LOD_DISTANCE_FAR THEN
        baseLOD ← LOD_CULLED
    ELSE IF distance > LOD_DISTANCE_NEAR THEN
        baseLOD ← LOD_LOW
    ELSE
        baseLOD ← LOD_MEDIUM
    END IF

    // Adjust based on performance
    IF performanceLevel < PERFORMANCE_THRESHOLDS.low THEN
        // Reduce LOD by one level
        baseLOD ← MIN(baseLOD + 1, LOD_CULLED)
    ELSE IF performanceLevel > PERFORMANCE_THRESHOLDS.high THEN
        // Increase LOD by one level
        baseLOD ← MAX(baseLOD - 1, LOD_HIGH)
    END IF

    RETURN baseLOD
END
```

## Complexity Analysis

### Time Complexity:
- **UpdateAsteroidPhysics**: O(g) where g = number of gravity sources
- **FragmentAsteroid**: O(f) where f = number of fragments created
- **OptimizedAsteroidCollision**: O(n/k + c) where n = total objects, k = average objects per cell, c = collision pairs
- **AdaptivePhysicsLOD**: O(n) where n = number of asteroids

### Space Complexity:
- **Spatial Grid**: O(w×h×d + n) where w,h,d = grid dimensions, n = total objects
- **Asteroid States**: O(a) where a = number of asteroids
- **Fragment Buffer**: O(f×a) where f = max fragments per asteroid

### Mobile Optimizations:
1. **Spatial Partitioning**: Reduces collision checks from O(n²) to O(n/k + c)
2. **LOD System**: Reduces physics updates by 50-75% on distant objects
3. **Frame Rate Compensation**: Maintains physics accuracy with reduced update frequency
4. **Memory Pooling**: Reuse asteroid and fragment objects to reduce GC pressure
5. **SIMD Operations**: Use vectorized operations for batch asteroid updates

## Data Structures

```
STRUCTURE: AsteroidState
    position: Vector3           // World position
    velocity: Vector3           // Linear velocity
    rotation: Quaternion        // Current rotation
    angularVelocity: Vector3    // Angular velocity (rad/s)
    mass: float                 // Asteroid mass
    size: float                 // Asteroid radius
    health: float               // Damage points
    boundingBox: AABB           // Axis-aligned bounding box
    boundingSphere: Sphere      // Bounding sphere
    lodLevel: LODLevel          // Current level of detail
    updateFrequency: float      // Physics update frequency multiplier
    frameCounter: integer       // Frame counter for LOD timing
    isActive: boolean           // Whether asteroid is active
    fragmentGeneration: integer // Fragmentation generation (0 = original)

STRUCTURE: GravitySource
    position: Vector3           // Source position
    mass: float                 // Gravitational mass
    radius: float               // Influence radius

STRUCTURE: CollisionData
    object1: GameObject         // First colliding object
    object2: GameObject         // Second colliding object
    contactPoint: Vector3       // Contact point in world space
    contactNormal: Vector3      // Contact normal
    penetrationDepth: float     // How deep objects are intersecting
    relativeVelocity: Vector3   // Relative velocity at contact

STRUCTURE: SpatialCell
    bounds: AABB                // Cell boundaries
    objects: Array<GameObject>  // Objects in this cell
    objectCount: integer        // Number of objects
    isActive: boolean           // Whether cell has objects

ENUMERATION: LODLevel
    LOD_HIGH = 0                // Full detail physics
    LOD_MEDIUM = 1              // Reduced detail physics
    LOD_LOW = 2                 // Minimal physics
    LOD_CULLED = 3              // No physics updates
```