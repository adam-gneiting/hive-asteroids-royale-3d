# Continuous Collision Detection (CCD) Pseudocode

## Overview

Continuous Collision Detection prevents tunneling when objects move at high velocities by detecting collisions along the entire trajectory between frames, rather than just checking discrete positions.

## Time Complexity Analysis

| Operation | Time Complexity | Space Complexity |
|-----------|----------------|------------------|
| Swept AABB vs AABB | O(1) | O(1) |
| Swept Sphere vs Sphere | O(1) | O(1) |
| Ray-Sphere TOI | O(1) | O(1) |
| Conservative Advancement | O(k) | O(1) |
| Broad Phase (Sweep) | O(n log n) | O(n) |

## Core Data Structures

```
STRUCTURE: SweptVolume
    startPosition: Vector3
    endPosition: Vector3
    boundingRadius: float
    velocity: Vector3

STRUCTURE: TimeOfImpact
    time: float           // [0, 1] normalized to time step
    point: Vector3        // World space collision point
    normal: Vector3       // Collision normal
    objectA: RigidBody
    objectB: RigidBody
    isValid: boolean

STRUCTURE: CCDConfig
    maxIterations: integer = 10
    timeEpsilon: float = 0.001
    distanceEpsilon: float = 0.01
    enableEarlyOut: boolean = true
    subdivisionThreshold: float = 0.5
```

## Main Algorithm: Continuous Collision Detection

```
ALGORITHM: ContinuousCollisionDetection
INPUT:
    objectA: RigidBody
    objectB: RigidBody
    deltaTime: float
    config: CCDConfig
OUTPUT:
    result: TimeOfImpact or null

BEGIN
    // Quick rejection using swept AABBs
    sweptA ← ComputeSweptAABB(objectA, deltaTime)
    sweptB ← ComputeSweptAABB(objectB, deltaTime)

    IF NOT AABBsIntersect(sweptA, sweptB) THEN
        RETURN null
    END IF

    // Select appropriate CCD method based on geometry
    IF objectA.shape IS Sphere AND objectB.shape IS Sphere THEN
        RETURN SphereSphereSweptTest(objectA, objectB, deltaTime)
    ELSE IF objectA.shape IS AABB AND objectB.shape IS AABB THEN
        RETURN AABBSweptTest(objectA, objectB, deltaTime, config)
    ELSE
        RETURN ConservativeAdvancement(objectA, objectB, deltaTime, config)
    END IF
END
```

## Swept AABB Algorithm

```
ALGORITHM: ComputeSweptAABB
INPUT:
    object: RigidBody
    deltaTime: float
OUTPUT:
    sweptBounds: AABB

BEGIN
    currentAABB ← object.getAABB()

    // Compute future position
    displacement ← object.velocity * deltaTime
    futurePosition ← object.position + displacement

    // Create AABB for future state
    futureAABB ← CreateAABB(futurePosition, object.halfExtents)

    // Merge current and future AABBs
    sweptBounds.min ← Vector3.Min(currentAABB.min, futureAABB.min)
    sweptBounds.max ← Vector3.Max(currentAABB.max, futureAABB.max)

    // Add velocity-based padding for continuous sweep
    velocityPadding ← Vector3.Abs(displacement) * 0.5
    sweptBounds.min ← sweptBounds.min - velocityPadding
    sweptBounds.max ← sweptBounds.max + velocityPadding

    RETURN sweptBounds
END
```

## Sphere-Sphere Swept Test

```
ALGORITHM: SphereSphereSweptTest
INPUT:
    sphereA: RigidBody (sphere)
    sphereB: RigidBody (sphere)
    deltaTime: float
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    // Positions at t=0
    posA0 ← sphereA.position
    posB0 ← sphereB.position

    // Velocities
    velA ← sphereA.velocity
    velB ← sphereB.velocity

    // Relative motion
    relativeVel ← velA - velB
    relativePos ← posA0 - posB0

    // Combined radius
    radiusSum ← sphereA.radius + sphereB.radius

    // Quadratic equation coefficients for ray-sphere intersection
    // ||P + V*t|| = R
    // (relativePos + relativeVel*t)² = radiusSum²

    a ← Dot(relativeVel, relativeVel)
    b ← 2.0 * Dot(relativePos, relativeVel)
    c ← Dot(relativePos, relativePos) - (radiusSum * radiusSum)

    discriminant ← b*b - 4*a*c

    // No collision if discriminant is negative
    IF discriminant < 0 THEN
        RETURN null
    END IF

    // Check if already intersecting (c < 0)
    IF c < 0 THEN
        toi.time ← 0
        toi.point ← posA0
        toi.normal ← Normalize(relativePos)
        toi.isValid ← true
        RETURN toi
    END IF

    // Calculate time of impact
    sqrtDisc ← Sqrt(discriminant)
    t ← (-b - sqrtDisc) / (2.0 * a)

    // Check if collision occurs within time step
    IF t < 0 OR t > deltaTime THEN
        RETURN null
    END IF

    // Calculate collision point and normal
    normalizedT ← t / deltaTime
    contactA ← posA0 + velA * t
    contactB ← posB0 + velB * t

    toi.time ← normalizedT
    toi.point ← (contactA + contactB) * 0.5
    toi.normal ← Normalize(contactA - contactB)
    toi.objectA ← sphereA
    toi.objectB ← sphereB
    toi.isValid ← true

    RETURN toi
END
```

## AABB Swept Test (Minkowski Sum Approach)

```
ALGORITHM: AABBSweptTest
INPUT:
    aabbA: RigidBody (box)
    aabbB: RigidBody (box)
    deltaTime: float
    config: CCDConfig
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    // Compute relative motion
    relativeVel ← aabbA.velocity - aabbB.velocity

    // Early exit if no relative motion
    IF relativeVel.LengthSquared() < EPSILON THEN
        RETURN null
    END IF

    // Minkowski difference (sum of half-extents)
    expandedBox.min ← aabbB.center - (aabbA.halfExtents + aabbB.halfExtents)
    expandedBox.max ← aabbB.center + (aabbA.halfExtents + aabbB.halfExtents)

    // Ray-AABB test with relative velocity as ray
    ray.origin ← aabbA.center
    ray.direction ← Normalize(relativeVel)
    rayLength ← Length(relativeVel * deltaTime)

    toi ← RayAABBIntersection(ray, expandedBox, rayLength)

    IF toi IS null OR toi.time > deltaTime THEN
        RETURN null
    END IF

    // Compute actual collision normal (not Minkowski space)
    normalizedT ← toi.time / deltaTime
    collisionPoint ← aabbA.center + relativeVel * toi.time

    // Determine collision normal based on closest face
    toi.normal ← DetermineAABBCollisionNormal(collisionPoint, aabbB)
    toi.point ← collisionPoint
    toi.objectA ← aabbA
    toi.objectB ← aabbB
    toi.isValid ← true

    RETURN toi
END

SUBROUTINE: RayAABBIntersection
INPUT:
    ray: Ray
    box: AABB
    maxDistance: float
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    tMin ← 0.0
    tMax ← maxDistance

    // Test each axis (X, Y, Z)
    FOR EACH axis IN [0, 1, 2] DO
        IF Abs(ray.direction[axis]) < EPSILON THEN
            // Ray parallel to slab
            IF ray.origin[axis] < box.min[axis] OR ray.origin[axis] > box.max[axis] THEN
                RETURN null
            END IF
        ELSE
            // Compute intersection distances
            ood ← 1.0 / ray.direction[axis]
            t1 ← (box.min[axis] - ray.origin[axis]) * ood
            t2 ← (box.max[axis] - ray.origin[axis]) * ood

            // Ensure t1 is entry, t2 is exit
            IF t1 > t2 THEN
                Swap(t1, t2)
            END IF

            tMin ← Max(tMin, t1)
            tMax ← Min(tMax, t2)

            // Early exit if no overlap
            IF tMin > tMax THEN
                RETURN null
            END IF
        END IF
    END FOR

    // Valid intersection found
    IF tMin >= 0 AND tMin <= maxDistance THEN
        toi.time ← tMin
        toi.isValid ← true
        RETURN toi
    END IF

    RETURN null
END
```

## Conservative Advancement Algorithm

Used for complex geometry where analytical solutions are impractical.

```
ALGORITHM: ConservativeAdvancement
INPUT:
    objectA: RigidBody
    objectB: RigidBody
    deltaTime: float
    config: CCDConfig
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    t ← 0.0
    iteration ← 0

    WHILE t < deltaTime AND iteration < config.maxIterations DO
        // Compute positions at current time
        posA ← objectA.position + objectA.velocity * t
        posB ← objectB.position + objectB.velocity * t

        // Calculate closest distance between objects
        distance ← ComputeMinimumDistance(objectA, objectB, posA, posB)

        // Check for collision
        IF distance < config.distanceEpsilon THEN
            // Compute collision details
            toi.time ← t / deltaTime
            toi.point ← ComputeContactPoint(objectA, objectB, posA, posB)
            toi.normal ← ComputeContactNormal(objectA, objectB, posA, posB)
            toi.objectA ← objectA
            toi.objectB ← objectB
            toi.isValid ← true
            RETURN toi
        END IF

        // Conservative time step based on distance and relative velocity
        relativeVel ← objectA.velocity - objectB.velocity
        speed ← Length(relativeVel)

        IF speed < EPSILON THEN
            BREAK
        END IF

        // Advance by conservative amount
        timeStep ← distance / speed
        t ← t + timeStep

        iteration ← iteration + 1
    END WHILE

    RETURN null
END

SUBROUTINE: ComputeMinimumDistance
INPUT:
    objectA: RigidBody
    objectB: RigidBody
    posA: Vector3
    posB: Vector3
OUTPUT:
    distance: float

BEGIN
    // Use GJK algorithm for general convex shapes
    simplex ← EmptySimplex()
    direction ← posB - posA

    WHILE true DO
        // Get support point in direction
        supportA ← objectA.GetSupportPoint(direction, posA)
        supportB ← objectB.GetSupportPoint(-direction, posB)
        support ← supportA - supportB

        // Check if we found the closest point
        IF Dot(support, direction) < 0 THEN
            RETURN Length(direction)
        END IF

        simplex.Add(support)

        // Update simplex and direction
        IF NOT UpdateSimplex(simplex, direction) THEN
            BREAK
        END IF
    END WHILE

    // Calculate final distance from simplex
    RETURN CalculateDistanceFromSimplex(simplex)
END
```

## Mobile Optimization Strategies

```
ALGORITHM: OptimizedCCDForMobile
INPUT:
    objects: Array<RigidBody>
    deltaTime: float
OUTPUT:
    collisions: Array<TimeOfImpact>

BEGIN
    collisions ← []

    // 1. Velocity-based culling
    fastObjects ← []
    FOR EACH object IN objects DO
        speed ← Length(object.velocity)
        displacement ← speed * deltaTime

        // Only use CCD for fast-moving objects
        IF displacement > object.boundingRadius * 0.5 THEN
            fastObjects.Add(object)
        END IF
    END FOR

    // 2. Spatial partitioning for broad phase
    grid ← CreateDynamicGrid(fastObjects)
    potentialPairs ← grid.GetPotentialCollisions()

    // 3. Batch processing with early termination
    FOR EACH (objA, objB) IN potentialPairs DO
        // Quick AABB sweep rejection
        IF NOT SweptAABBsOverlap(objA, objB, deltaTime) THEN
            CONTINUE
        END IF

        // Use simplified CCD for mobile
        toi ← SimplifiedCCD(objA, objB, deltaTime)

        IF toi IS NOT null AND toi.isValid THEN
            collisions.Add(toi)

            // Early termination for first collision per object
            IF collisions.Count >= MAX_COLLISIONS_PER_FRAME THEN
                BREAK
            END IF
        END IF
    END FOR

    // 4. Sort by time of impact
    collisions.SortBy(toi => toi.time)

    RETURN collisions
END

SUBROUTINE: SimplifiedCCD
INPUT:
    objA: RigidBody
    objB: RigidBody
    deltaTime: float
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    // Use simplified sphere-based CCD for performance
    // Approximate objects as bounding spheres

    sphereA.center ← objA.position
    sphereA.radius ← objA.boundingRadius

    sphereB.center ← objB.position
    sphereB.radius ← objB.boundingRadius

    // Fast sphere-sphere swept test
    RETURN SphereSphereSweptTest(sphereA, sphereB, deltaTime)
END
```

## Subdivision Strategy for Precise TOI

```
ALGORITHM: BinarySubdivisionCCD
INPUT:
    objectA: RigidBody
    objectB: RigidBody
    deltaTime: float
    config: CCDConfig
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    tMin ← 0.0
    tMax ← deltaTime
    iterations ← 0

    WHILE (tMax - tMin) > config.timeEpsilon AND iterations < config.maxIterations DO
        tMid ← (tMin + tMax) * 0.5

        // Test collision at midpoint
        posA ← objectA.position + objectA.velocity * tMid
        posB ← objectB.position + objectB.velocity * tMid

        intersects ← DiscreteCollisionTest(objectA, objectB, posA, posB)

        IF intersects THEN
            // Collision found, search earlier time
            tMax ← tMid
        ELSE
            // No collision, search later time
            tMin ← tMid
        END IF

        iterations ← iterations + 1
    END WHILE

    // Verify final collision
    posA ← objectA.position + objectA.velocity * tMax
    posB ← objectB.position + objectB.velocity * tMax

    IF DiscreteCollisionTest(objectA, objectB, posA, posB) THEN
        toi.time ← tMax / deltaTime
        toi.point ← ComputeContactPoint(objectA, objectB, posA, posB)
        toi.normal ← ComputeContactNormal(objectA, objectB, posA, posB)
        toi.objectA ← objectA
        toi.objectB ← objectB
        toi.isValid ← true
        RETURN toi
    END IF

    RETURN null
END
```

## Integration with Discrete Collision Detection

```
ALGORITHM: HybridCollisionPipeline
INPUT:
    objects: Array<RigidBody>
    deltaTime: float
    config: PhysicsConfig
OUTPUT:
    allCollisions: Array<CollisionManifold>

BEGIN
    allCollisions ← []

    // Phase 1: Identify fast-moving objects
    fastObjects ← []
    slowObjects ← []

    FOR EACH object IN objects DO
        velocityMagnitude ← Length(object.velocity)
        threshold ← config.ccdThreshold * object.boundingRadius

        IF velocityMagnitude * deltaTime > threshold THEN
            fastObjects.Add(object)
        ELSE
            slowObjects.Add(object)
        END IF
    END FOR

    // Phase 2: CCD for fast-moving objects
    ccdCollisions ← []
    FOR EACH fastObj IN fastObjects DO
        FOR EACH other IN objects DO
            IF fastObj IS other THEN
                CONTINUE
            END IF

            toi ← ContinuousCollisionDetection(fastObj, other, deltaTime, config)

            IF toi IS NOT null THEN
                ccdCollisions.Add(toi)
            END IF
        END FOR
    END FOR

    // Phase 3: Discrete collision detection for slow objects
    discreteCollisions ← []
    FOR EACH slowObj IN slowObjects DO
        FOR EACH other IN slowObjects DO
            IF slowObj.id >= other.id THEN
                CONTINUE
            END IF

            manifold ← DiscreteCollisionDetection(slowObj, other)

            IF manifold.hasCollision THEN
                discreteCollisions.Add(manifold)
            END IF
        END FOR
    END FOR

    // Phase 4: Handle earliest collisions first
    SortByTimeOfImpact(ccdCollisions)

    FOR EACH toi IN ccdCollisions DO
        manifold ← ConvertTOIToManifold(toi)
        allCollisions.Add(manifold)
    END FOR

    allCollisions.AddRange(discreteCollisions)

    RETURN allCollisions
END

SUBROUTINE: ConvertTOIToManifold
INPUT:
    toi: TimeOfImpact
OUTPUT:
    manifold: CollisionManifold

BEGIN
    manifold.objectA ← toi.objectA
    manifold.objectB ← toi.objectB
    manifold.normal ← toi.normal
    manifold.penetrationDepth ← 0  // TOI is at contact
    manifold.contactPoints ← [toi.point]
    manifold.timeOfImpact ← toi.time
    manifold.hasCollision ← true

    RETURN manifold
END
```

## Performance Characteristics

### Time Complexity
- **Swept Sphere-Sphere**: O(1) - Analytical solution
- **Swept AABB-AABB**: O(1) - Ray-box intersection
- **Conservative Advancement**: O(k) where k = iteration count (typically 5-10)
- **Binary Subdivision**: O(log(1/ε)) where ε = time epsilon
- **Full CCD Pipeline**: O(n²) worst case, O(n log n) with spatial partitioning

### Space Complexity
- **Per-object data**: O(1)
- **Collision results**: O(c) where c = collision count
- **Spatial grid**: O(n) where n = object count

### Mobile Optimization Metrics
- **CCD Threshold**: Use CCD only when displacement > 0.5 × boundingRadius
- **Max Iterations**: 10 for conservative advancement (mobile), 20 (desktop)
- **Time Epsilon**: 0.001 seconds (1ms precision)
- **Distance Epsilon**: 0.01 units
- **Early Termination**: Stop after finding first collision per object pair

## Error Handling and Edge Cases

```
ALGORITHM: RobustCCDWithFallbacks
INPUT:
    objectA: RigidBody
    objectB: RigidBody
    deltaTime: float
OUTPUT:
    toi: TimeOfImpact or null

BEGIN
    // Edge case 1: Zero or very small deltaTime
    IF deltaTime < EPSILON THEN
        RETURN DiscreteCollisionCheck(objectA, objectB)
    END IF

    // Edge case 2: Extremely high velocities
    maxDisplacement ← Max(
        Length(objectA.velocity * deltaTime),
        Length(objectB.velocity * deltaTime)
    )

    IF maxDisplacement > 1000.0 THEN
        // Subdivide time step
        subSteps ← Ceiling(maxDisplacement / 100.0)
        subDelta ← deltaTime / subSteps

        FOR i FROM 0 TO subSteps - 1 DO
            subTOI ← ContinuousCollisionDetection(
                objectA, objectB, subDelta, config
            )

            IF subTOI IS NOT null THEN
                subTOI.time ← (i + subTOI.time) / subSteps
                RETURN subTOI
            END IF

            // Advance objects for next substep
            objectA.position ← objectA.position + objectA.velocity * subDelta
            objectB.position ← objectB.position + objectB.velocity * subDelta
        END FOR

        RETURN null
    END IF

    // Edge case 3: Already intersecting at t=0
    IF DiscreteCollisionCheck(objectA, objectB) THEN
        toi.time ← 0
        toi.point ← (objectA.position + objectB.position) * 0.5
        toi.normal ← Normalize(objectA.position - objectB.position)
        toi.isValid ← true
        RETURN toi
    END IF

    // Normal CCD processing
    RETURN ContinuousCollisionDetection(objectA, objectB, deltaTime, config)
END
```

## Notes on Implementation

1. **Algorithm Selection**: Choose analytical methods (sphere-sphere) for simple shapes, conservative advancement for complex geometry
2. **Performance vs Accuracy**: Mobile devices should use simplified sphere-based CCD with lower iteration counts
3. **Integration**: CCD results must be processed before discrete collision detection in the same frame
4. **Tunneling Prevention**: Ensure all objects with velocity × deltaTime > boundingRadius use CCD
5. **Memory Management**: Reuse TimeOfImpact structures in object pools to minimize allocations
6. **Threading**: CCD pairs can be processed in parallel during broad phase
7. **Validation**: Always verify TOI results are within [0, deltaTime] range before returning

## Cross-References

- **DiscreteCollisionDetection.md**: Fallback collision detection for slow-moving objects
- **BroadPhase.md**: Spatial partitioning to reduce CCD pairs
- **PhysicsIntegration.md**: Time stepping and substep handling
- **RigidBodyDynamics.md**: Velocity and position integration
- **MobileOptimization.md**: Performance tuning for constrained devices
