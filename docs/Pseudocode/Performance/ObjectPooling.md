# Object Pooling System - Pseudocode

## Overview

Object pooling reduces garbage collection overhead by reusing objects instead of creating and destroying them. This is critical for performance in high-frequency scenarios like projectiles, particle effects, and enemy spawning.

---

## 1. Generic Object Pool

### 1.1 Core Pool Structure

```
CLASS: ObjectPool<T>
PROPERTIES:
    available: Stack<T>          // Free objects ready for use
    active: Set<T>              // Currently used objects
    factory: () => T            // Function to create new instances
    reset: (T) => void          // Function to reset object state
    maxSize: integer            // Maximum pool capacity
    minSize: integer            // Minimum objects to keep
    currentSize: integer        // Total objects (available + active)
    autoScale: boolean          // Enable dynamic size adjustment
    metrics: PoolMetrics        // Usage statistics

CONSTANTS:
    DEFAULT_MIN_SIZE = 10
    DEFAULT_MAX_SIZE = 100
    SCALE_UP_THRESHOLD = 0.9    // 90% utilization triggers growth
    SCALE_DOWN_THRESHOLD = 0.3  // 30% utilization triggers shrink
    TRIM_CHECK_INTERVAL = 5000  // ms between trim checks

CONSTRUCTOR: ObjectPool(factory, reset, options)
INPUT:
    factory: () => T            // Object creation function
    reset: (T) => void          // Object reset function
    options: PoolOptions        // Configuration
OUTPUT: ObjectPool instance

BEGIN
    this.factory ← factory
    this.reset ← reset
    this.available ← NEW Stack<T>()
    this.active ← NEW Set<T>()
    this.maxSize ← options.maxSize OR DEFAULT_MAX_SIZE
    this.minSize ← options.minSize OR DEFAULT_MIN_SIZE
    this.autoScale ← options.autoScale OR true
    this.currentSize ← 0
    this.metrics ← NEW PoolMetrics()

    // Prewarm the pool
    IF options.prewarm THEN
        Prewarm(this.minSize)
    END IF

    // Start trim timer if auto-scaling
    IF this.autoScale THEN
        StartTrimTimer()
    END IF
END
```

### 1.2 Allocate Algorithm

```
ALGORITHM: Allocate
INPUT: none
OUTPUT: object (T) or null

BEGIN
    metrics.allocationAttempts ← metrics.allocationAttempts + 1

    // Try to get from available pool
    IF available.size > 0 THEN
        object ← available.pop()
        active.add(object)
        metrics.allocationsFromPool ← metrics.allocationsFromPool + 1
        RETURN object
    END IF

    // Pool exhausted - check if we can create new
    IF currentSize < maxSize THEN
        // Create new object
        object ← factory()
        currentSize ← currentSize + 1
        active.add(object)
        metrics.allocationsCreated ← metrics.allocationsCreated + 1

        // Log if near capacity
        IF currentSize / maxSize > SCALE_UP_THRESHOLD THEN
            LogWarning("Pool near capacity: " + currentSize + "/" + maxSize)
        END IF

        RETURN object
    ELSE
        // Pool at maximum capacity
        metrics.allocationFailures ← metrics.allocationFailures + 1
        LogError("Pool exhausted - cannot allocate")
        RETURN null
    END IF
END

Time Complexity: O(1)
Space Complexity: O(1)
```

### 1.3 Release Algorithm

```
ALGORITHM: Release
INPUT: object (T)
OUTPUT: void

BEGIN
    // Validate object is from this pool
    IF NOT active.has(object) THEN
        LogError("Attempting to release object not from this pool")
        RETURN
    END IF

    // Remove from active set
    active.delete(object)

    // Reset object state
    reset(object)

    // Return to available pool
    available.push(object)

    metrics.releases ← metrics.releases + 1

    // Check if we should trim the pool
    IF autoScale AND ShouldTrim() THEN
        ScheduleTrim()
    END IF
END

Time Complexity: O(1)
Space Complexity: O(1)
```

### 1.4 Prewarm Algorithm

```
ALGORITHM: Prewarm
INPUT: count (integer)
OUTPUT: void

BEGIN
    created ← 0

    WHILE created < count AND currentSize < maxSize DO
        object ← factory()
        reset(object)
        available.push(object)
        currentSize ← currentSize + 1
        created ← created + 1
    END WHILE

    metrics.prewarmedObjects ← metrics.prewarmedObjects + created

    LogInfo("Prewarmed pool with " + created + " objects")
END

Time Complexity: O(n) where n = count
Space Complexity: O(n)
```

### 1.5 Trim Algorithm

```
ALGORITHM: Trim
INPUT: none
OUTPUT: trimmedCount (integer)

BEGIN
    targetSize ← CalculateOptimalSize()
    currentAvailable ← available.size
    excessCount ← currentAvailable - (targetSize - active.size)

    IF excessCount <= 0 THEN
        RETURN 0
    END IF

    trimmed ← 0

    WHILE trimmed < excessCount AND available.size > 0 DO
        object ← available.pop()

        // Allow garbage collection
        object ← null

        currentSize ← currentSize - 1
        trimmed ← trimmed + 1
    END WHILE

    metrics.trimOperations ← metrics.trimOperations + 1
    metrics.objectsTrimmed ← metrics.objectsTrimmed + trimmed

    LogInfo("Trimmed " + trimmed + " objects from pool")

    RETURN trimmed
END

Time Complexity: O(k) where k = objects trimmed
Space Complexity: O(1)
```

---

## 2. Pool Size Management

### 2.1 Calculate Optimal Size

```
ALGORITHM: CalculateOptimalSize
INPUT: none
OUTPUT: optimalSize (integer)

BEGIN
    // Calculate recent usage statistics
    recentUsage ← CalculateRecentUsage()
    utilizationRate ← active.size / currentSize

    // Determine trend
    IF utilizationRate > SCALE_UP_THRESHOLD THEN
        // High utilization - increase capacity
        optimalSize ← MIN(currentSize * 1.5, maxSize)
    ELSE IF utilizationRate < SCALE_DOWN_THRESHOLD THEN
        // Low utilization - decrease capacity
        optimalSize ← MAX(currentSize * 0.7, minSize)
    ELSE
        // Maintain current size
        optimalSize ← currentSize
    END IF

    // Round to reasonable increment
    optimalSize ← RoundToIncrement(optimalSize, 10)

    RETURN optimalSize
END

Time Complexity: O(1)
Space Complexity: O(1)
```

### 2.2 Should Trim Check

```
ALGORITHM: ShouldTrim
INPUT: none
OUTPUT: shouldTrim (boolean)

BEGIN
    currentTime ← GetCurrentTime()
    timeSinceLastTrim ← currentTime - metrics.lastTrimTime

    // Check trim interval
    IF timeSinceLastTrim < TRIM_CHECK_INTERVAL THEN
        RETURN false
    END IF

    // Calculate utilization
    utilizationRate ← active.size / currentSize
    availableRatio ← available.size / currentSize

    // Trim conditions
    shouldTrim ← (
        utilizationRate < SCALE_DOWN_THRESHOLD AND
        availableRatio > 0.5 AND
        currentSize > minSize
    )

    RETURN shouldTrim
END

Time Complexity: O(1)
Space Complexity: O(1)
```

### 2.3 Auto-Scale Algorithm

```
ALGORITHM: AutoScale
INPUT: none
OUTPUT: void

BEGIN
    utilizationRate ← active.size / currentSize

    // Scale up if near capacity
    IF utilizationRate > SCALE_UP_THRESHOLD THEN
        increaseCount ← FLOOR(currentSize * 0.25)
        increaseCount ← MIN(increaseCount, maxSize - currentSize)

        IF increaseCount > 0 THEN
            Prewarm(increaseCount)
            LogInfo("Auto-scaled up by " + increaseCount + " objects")
        END IF
    END IF

    // Scale down if underutilized
    IF utilizationRate < SCALE_DOWN_THRESHOLD THEN
        Trim()
    END IF
END

Time Complexity: O(n) for scale up, O(k) for scale down
Space Complexity: O(n) for scale up, O(1) for scale down
```

---

## 3. Type-Specific Pools

### 3.1 Projectile Pool

```
CLASS: ProjectilePool EXTENDS ObjectPool<Projectile>

CONSTANTS:
    MIN_PROJECTILES = 50
    MAX_PROJECTILES = 500
    PREWARM_COUNT = 100

CONSTRUCTOR: ProjectilePool()
BEGIN
    factory ← () => CreateProjectile()
    reset ← (projectile) => ResetProjectile(projectile)

    options ← {
        minSize: MIN_PROJECTILES,
        maxSize: MAX_PROJECTILES,
        prewarm: true,
        autoScale: true
    }

    SUPER(factory, reset, options)
END

FUNCTION: CreateProjectile
OUTPUT: Projectile

BEGIN
    projectile ← NEW Projectile()
    projectile.mesh ← CreateProjectileMesh()
    projectile.collider ← CreateCollider()
    projectile.trailEffect ← CreateTrailEffect()
    projectile.pooled ← true

    RETURN projectile
END

FUNCTION: ResetProjectile
INPUT: projectile (Projectile)
OUTPUT: void

BEGIN
    // Reset transform
    projectile.position ← Vector3.ZERO
    projectile.velocity ← Vector3.ZERO
    projectile.rotation ← Quaternion.IDENTITY

    // Reset state
    projectile.active ← false
    projectile.lifetime ← 0
    projectile.damage ← 0
    projectile.owner ← null

    // Reset visual
    projectile.mesh.visible ← false
    projectile.trailEffect.clear()

    // Reset physics
    projectile.collider.enabled ← false
END
```

### 3.2 Particle Effect Pool

```
CLASS: ParticleEffectPool EXTENDS ObjectPool<ParticleEffect>

CONSTANTS:
    MIN_EFFECTS = 30
    MAX_EFFECTS = 300
    EFFECT_TYPES = ["explosion", "thrust", "impact", "debris"]

CONSTRUCTOR: ParticleEffectPool()
BEGIN
    factory ← () => CreateParticleEffect()
    reset ← (effect) => ResetParticleEffect(effect)

    options ← {
        minSize: MIN_EFFECTS,
        maxSize: MAX_EFFECTS,
        prewarm: true,
        autoScale: true
    }

    SUPER(factory, reset, options)
END

FUNCTION: CreateParticleEffect
OUTPUT: ParticleEffect

BEGIN
    effect ← NEW ParticleEffect()
    effect.emitter ← CreateParticleEmitter()
    effect.particles ← NEW Array(100)  // Max particles per effect
    effect.pooled ← true

    // Preallocate particle data
    FOR i ← 0 TO effect.particles.length - 1 DO
        effect.particles[i] ← {
            position: Vector3.ZERO,
            velocity: Vector3.ZERO,
            lifetime: 0,
            maxLifetime: 0,
            size: 0,
            color: Color.WHITE,
            active: false
        }
    END FOR

    RETURN effect
END

FUNCTION: ResetParticleEffect
INPUT: effect (ParticleEffect)
OUTPUT: void

BEGIN
    // Clear all particles
    FOR EACH particle IN effect.particles DO
        particle.active ← false
        particle.lifetime ← 0
    END FOR

    // Reset emitter
    effect.emitter.stop()
    effect.emitter.clear()
    effect.position ← Vector3.ZERO
    effect.active ← false
    effect.effectType ← null
END
```

### 3.3 Asteroid Pool

```
CLASS: AsteroidPool EXTENDS ObjectPool<Asteroid>

CONSTANTS:
    MIN_ASTEROIDS = 20
    MAX_ASTEROIDS = 200
    SIZE_VARIANTS = 3  // Large, medium, small

PROPERTIES:
    meshVariants: Array<Mesh>
    materialVariants: Array<Material>

CONSTRUCTOR: AsteroidPool()
BEGIN
    factory ← () => CreateAsteroid()
    reset ← (asteroid) => ResetAsteroid(asteroid)

    options ← {
        minSize: MIN_ASTEROIDS,
        maxSize: MAX_ASTEROIDS,
        prewarm: true,
        autoScale: true
    }

    SUPER(factory, reset, options)

    // Preload mesh and material variants
    PreloadVariants()
END

FUNCTION: CreateAsteroid
OUTPUT: Asteroid

BEGIN
    asteroid ← NEW Asteroid()
    asteroid.mesh ← null  // Will be assigned from variants
    asteroid.material ← null  // Will be assigned from variants
    asteroid.collider ← CreateCollider()
    asteroid.rigidbody ← CreateRigidbody()
    asteroid.pooled ← true

    RETURN asteroid
END

FUNCTION: ResetAsteroid
INPUT: asteroid (Asteroid)
OUTPUT: void

BEGIN
    // Reset transform
    asteroid.position ← Vector3.ZERO
    asteroid.velocity ← Vector3.ZERO
    asteroid.angularVelocity ← Vector3.ZERO
    asteroid.rotation ← Quaternion.IDENTITY

    // Reset state
    asteroid.active ← false
    asteroid.health ← 0
    asteroid.size ← 0
    asteroid.scoreValue ← 0

    // Reset visual
    asteroid.mesh.visible ← false
    asteroid.mesh ← null
    asteroid.material ← null

    // Reset physics
    asteroid.collider.enabled ← false
    asteroid.rigidbody.sleep()
END

FUNCTION: AllocateAsteroid
INPUT: size (AsteroidSize)
OUTPUT: asteroid (Asteroid) or null

BEGIN
    asteroid ← Allocate()

    IF asteroid IS null THEN
        RETURN null
    END IF

    // Assign appropriate mesh and material variant
    variantIndex ← RandomInt(0, meshVariants.length - 1)
    asteroid.mesh ← meshVariants[size][variantIndex]
    asteroid.material ← materialVariants[size][variantIndex]
    asteroid.size ← size

    RETURN asteroid
END
```

---

## 4. Integration with ResourceManager

### 4.1 Pool Registry

```
STRUCTURE: PoolRegistry

PROPERTIES:
    pools: Map<string, ObjectPool>
    metrics: GlobalPoolMetrics

ALGORITHM: RegisterPool
INPUT: name (string), pool (ObjectPool)
OUTPUT: void

BEGIN
    IF pools.has(name) THEN
        LogWarning("Pool already registered: " + name)
        RETURN
    END IF

    pools.set(name, pool)
    LogInfo("Registered pool: " + name)
END

ALGORITHM: GetPool
INPUT: name (string)
OUTPUT: pool (ObjectPool) or null

BEGIN
    IF pools.has(name) THEN
        RETURN pools.get(name)
    ELSE
        LogError("Pool not found: " + name)
        RETURN null
    END IF
END

ALGORITHM: GetGlobalMetrics
INPUT: none
OUTPUT: metrics (GlobalPoolMetrics)

BEGIN
    totalAllocations ← 0
    totalReleases ← 0
    totalActiveObjects ← 0
    totalAvailableObjects ← 0

    FOR EACH [name, pool] IN pools DO
        totalAllocations ← totalAllocations + pool.metrics.allocationsFromPool
        totalReleases ← totalReleases + pool.metrics.releases
        totalActiveObjects ← totalActiveObjects + pool.active.size
        totalAvailableObjects ← totalAvailableObjects + pool.available.size
    END FOR

    RETURN {
        totalPools: pools.size,
        totalAllocations: totalAllocations,
        totalReleases: totalReleases,
        totalActiveObjects: totalActiveObjects,
        totalAvailableObjects: totalAvailableObjects,
        memoryEstimate: EstimatePoolMemory()
    }
END
```

### 4.2 Resource Manager Integration

```
ALGORITHM: InitializePools (in ResourceManager)
INPUT: none
OUTPUT: void

BEGIN
    poolRegistry ← NEW PoolRegistry()

    // Register all pool types
    poolRegistry.RegisterPool("projectiles", NEW ProjectilePool())
    poolRegistry.RegisterPool("particles", NEW ParticleEffectPool())
    poolRegistry.RegisterPool("asteroids", NEW AsteroidPool())
    poolRegistry.RegisterPool("enemies", NEW EnemyPool())

    LogInfo("All object pools initialized")
END

ALGORITHM: AllocateFromPool
INPUT: poolName (string), params (object)
OUTPUT: object (T) or null

BEGIN
    pool ← poolRegistry.GetPool(poolName)

    IF pool IS null THEN
        RETURN null
    END IF

    object ← pool.Allocate()

    IF object IS null THEN
        LogWarning("Failed to allocate from pool: " + poolName)
        RETURN null
    END IF

    // Apply initialization parameters
    IF params IS NOT null THEN
        ApplyParameters(object, params)
    END IF

    RETURN object
END

ALGORITHM: ReleaseToPool
INPUT: poolName (string), object (T)
OUTPUT: void

BEGIN
    pool ← poolRegistry.GetPool(poolName)

    IF pool IS null THEN
        LogError("Cannot release to unknown pool: " + poolName)
        RETURN
    END IF

    pool.Release(object)
END
```

---

## 5. Mobile Memory Considerations

### 5.1 Memory Budget Management

```
STRUCTURE: PoolMemoryBudget

CONSTANTS:
    // Memory limits per device tier (in MB)
    LOW_END_BUDGET = 50
    MID_END_BUDGET = 100
    HIGH_END_BUDGET = 200

PROPERTIES:
    deviceTier: DeviceTier
    totalBudget: integer
    usedMemory: integer
    pools: Map<string, PoolMemoryInfo>

ALGORITHM: CalculatePoolMemory
INPUT: pool (ObjectPool)
OUTPUT: memoryMB (float)

BEGIN
    // Estimate memory per object type
    objectSize ← EstimateObjectSize(pool)
    totalObjects ← pool.currentSize

    memoryBytes ← objectSize * totalObjects
    memoryMB ← memoryBytes / (1024 * 1024)

    RETURN memoryMB
END

ALGORITHM: AdjustPoolSizes
INPUT: deviceTier (DeviceTier)
OUTPUT: void

BEGIN
    budget ← GetBudgetForTier(deviceTier)

    CASE deviceTier OF
        LOW_END:
            // Reduce all pool sizes
            ProjectilePool.maxSize ← 200
            ParticleEffectPool.maxSize ← 100
            AsteroidPool.maxSize ← 100

        MID_END:
            // Default sizes
            ProjectilePool.maxSize ← 500
            ParticleEffectPool.maxSize ← 300
            AsteroidPool.maxSize ← 200

        HIGH_END:
            // Maximum sizes
            ProjectilePool.maxSize ← 1000
            ParticleEffectPool.maxSize ← 500
            AsteroidPool.maxSize ← 300
    END CASE

    LogInfo("Adjusted pool sizes for " + deviceTier + " tier")
END
```

### 5.2 Memory Pressure Response

```
ALGORITHM: HandleMemoryWarning
INPUT: warningLevel (MemoryWarningLevel)
OUTPUT: void

BEGIN
    CASE warningLevel OF
        LOW:
            // Trim excess objects from all pools
            FOR EACH pool IN poolRegistry.pools DO
                pool.Trim()
            END FOR

        MEDIUM:
            // Aggressive trimming and disable auto-scale
            FOR EACH pool IN poolRegistry.pools DO
                pool.autoScale ← false
                pool.Trim()

                // Trim to minimum size
                WHILE pool.available.size > pool.minSize DO
                    pool.Trim()
                END WHILE
            END FOR

        HIGH:
            // Emergency cleanup
            FOR EACH pool IN poolRegistry.pools DO
                // Release all available objects
                WHILE pool.available.size > 0 DO
                    object ← pool.available.pop()
                    object ← null
                    pool.currentSize ← pool.currentSize - 1
                END WHILE

                pool.autoScale ← false
            END FOR

            // Request garbage collection
            RequestGarbageCollection()

            LogWarning("Emergency memory cleanup performed")
    END CASE
END

Time Complexity: O(n) where n = total pooled objects
Space Complexity: O(1)
```

### 5.3 Lazy Initialization

```
ALGORITHM: LazyPoolInitialization
INPUT: poolName (string)
OUTPUT: pool (ObjectPool)

BEGIN
    IF poolRegistry.has(poolName) THEN
        RETURN poolRegistry.get(poolName)
    END IF

    // Create pool on first access
    pool ← CreatePoolByName(poolName)

    IF pool IS null THEN
        LogError("Failed to create pool: " + poolName)
        RETURN null
    END IF

    // Don't prewarm on mobile to save memory
    IF IsMobileDevice() THEN
        pool.minSize ← 5  // Minimal initial size
        // Prewarm is skipped
    ELSE
        pool.Prewarm(pool.minSize)
    END IF

    poolRegistry.RegisterPool(poolName, pool)

    RETURN pool
END
```

---

## 6. Performance Characteristics

### 6.1 Time Complexity Analysis

```
OPERATION ANALYSIS:

Allocate:
    Best Case:  O(1) - Object available in pool
    Worst Case: O(1) - Create new object
    Average:    O(1)

Release:
    Best Case:  O(1) - Direct stack push
    Worst Case: O(1) - With reset function
    Average:    O(1)

Prewarm:
    Best Case:  O(n) - n = count
    Worst Case: O(n)
    Average:    O(n)

Trim:
    Best Case:  O(1) - No trimming needed
    Worst Case: O(k) - k = objects to trim
    Average:    O(k)

GetMetrics:
    Best Case:  O(1) - Single pool
    Worst Case: O(p) - p = number of pools
    Average:    O(p)
```

### 6.2 Space Complexity Analysis

```
MEMORY ANALYSIS:

Per Pool Overhead:
    - Available stack: O(n) where n = available objects
    - Active set: O(m) where m = active objects
    - Metrics: O(1)
    - Total: O(n + m)

Per Object Overhead:
    - Reference in pool: ~8 bytes (pointer)
    - Object data: Varies by type
        - Projectile: ~200 bytes
        - Particle: ~100 bytes
        - Asteroid: ~300 bytes

Total System Memory:
    Formula: Σ(poolSize × objectSize + poolOverhead)

    Example (default pools):
        Projectiles: 500 × 200 = 100 KB
        Particles:   300 × 100 = 30 KB
        Asteroids:   200 × 300 = 60 KB
        Total: ~190 KB + overhead
```

### 6.3 Performance Benchmarks

```
BENCHMARK TARGETS:

Allocation Performance:
    - Target: < 0.01ms per allocation
    - Method: Pre-allocated stack pop
    - Achievable: 100,000+ allocations/sec

Release Performance:
    - Target: < 0.01ms per release
    - Method: Simple stack push + reset
    - Achievable: 100,000+ releases/sec

Prewarm Performance:
    - Target: < 100ms for 100 objects
    - Method: Batch creation
    - Achievable: 1000+ objects/sec

Trim Performance:
    - Target: < 50ms for 50 objects
    - Method: Batch removal
    - Achievable: 1000+ objects/sec

Memory Efficiency:
    - Target: < 1MB per pool type
    - Method: Lazy initialization + trimming
    - Achievable: 200KB - 1MB range
```

### 6.4 Optimization Strategies

```
OPTIMIZATION: Batch Operations

ALGORITHM: BatchAllocate
INPUT: poolName (string), count (integer)
OUTPUT: objects (Array<T>)

BEGIN
    pool ← poolRegistry.GetPool(poolName)
    objects ← NEW Array(count)

    FOR i ← 0 TO count - 1 DO
        objects[i] ← pool.Allocate()

        IF objects[i] IS null THEN
            // Allocation failed - release already allocated
            FOR j ← 0 TO i - 1 DO
                pool.Release(objects[j])
            END FOR
            RETURN null
        END IF
    END FOR

    RETURN objects
END

OPTIMIZATION: Zero-Allocation Reset

ALGORITHM: FastReset
INPUT: object (Poolable)
OUTPUT: void

BEGIN
    // Use typed arrays for numeric properties (no allocation)
    object.positionArray[0] ← 0
    object.positionArray[1] ← 0
    object.positionArray[2] ← 0

    // Reuse existing objects instead of creating new ones
    object.velocity.set(0, 0, 0)  // Modifies existing Vector3

    // Boolean and numeric assignments (no allocation)
    object.active ← false
    object.lifetime ← 0

    // Object reference nulling (allows GC of previous reference)
    object.target ← null
END

OPTIMIZATION: Warm-Up Period

ALGORITHM: GradualWarmUp
INPUT: pool (ObjectPool), targetSize (integer), duration (float)
OUTPUT: void

BEGIN
    objectsPerFrame ← CEIL(targetSize / (duration * 60))  // 60 FPS
    currentWarmupCount ← 0

    SCHEDULE_REPEATED(duration * 1000, () => {
        IF currentWarmupCount < targetSize THEN
            batch ← MIN(objectsPerFrame, targetSize - currentWarmupCount)
            pool.Prewarm(batch)
            currentWarmupCount ← currentWarmupCount + batch
        ELSE
            CANCEL_SCHEDULE()
        END IF
    })
END
```

---

## 7. Usage Examples

### 7.1 Projectile Lifecycle

```
EXAMPLE: Firing Projectile

BEGIN
    // Allocate from pool
    projectile ← poolRegistry.GetPool("projectiles").Allocate()

    IF projectile IS null THEN
        LogWarning("No projectiles available")
        RETURN
    END IF

    // Initialize projectile
    projectile.position ← playerPosition
    projectile.velocity ← aimDirection * PROJECTILE_SPEED
    projectile.damage ← weaponDamage
    projectile.owner ← player
    projectile.active ← true

    // Enable visual and physics
    projectile.mesh.visible ← true
    projectile.collider.enabled ← true
    projectile.trailEffect.start()

    // Add to active projectiles list
    activeProjectiles.add(projectile)
END

EXAMPLE: Projectile Impact

BEGIN
    // Handle collision
    ApplyDamage(target, projectile.damage)

    // Spawn impact effect
    effect ← poolRegistry.GetPool("particles").Allocate()
    effect.position ← projectile.position
    effect.effectType ← "impact"
    effect.Play()

    // Return projectile to pool
    activeProjectiles.remove(projectile)
    poolRegistry.GetPool("projectiles").Release(projectile)
END
```

### 7.2 Particle Effect Management

```
EXAMPLE: Explosion Effect

BEGIN
    // Allocate particle effect
    explosion ← poolRegistry.GetPool("particles").Allocate()

    IF explosion IS null THEN
        RETURN  // Skip effect if pool exhausted
    END IF

    // Configure explosion
    explosion.position ← explosionPosition
    explosion.effectType ← "explosion"
    explosion.emitter.particleCount ← 50
    explosion.emitter.lifetime ← 2.0
    explosion.emitter.size ← explosionRadius

    // Start emission
    explosion.Play()

    // Auto-release after completion
    SCHEDULE_ONCE(explosion.emitter.lifetime * 1000, () => {
        poolRegistry.GetPool("particles").Release(explosion)
    })
END
```

---

## Summary

This object pooling system provides:

1. **Generic Pool Framework**: Reusable for any object type
2. **Automatic Memory Management**: Dynamic sizing and trimming
3. **Type-Specific Optimizations**: Specialized pools for game objects
4. **Mobile-Friendly**: Memory budget awareness and lazy initialization
5. **Performance Monitoring**: Built-in metrics and analytics
6. **Resource Integration**: Seamless ResourceManager coordination

**Key Performance Benefits**:
- O(1) allocation and release operations
- Eliminates garbage collection pauses
- Reduces memory fragmentation
- Enables burst spawning scenarios
- Mobile device optimization

**File**: /Users/symphony/workspaces/emerson/spec-kit-test/hive-asteriods-royal-3d/docs/Pseudocode/Performance/ObjectPooling.md
