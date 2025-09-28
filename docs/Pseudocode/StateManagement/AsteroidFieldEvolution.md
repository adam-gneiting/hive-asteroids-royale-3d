# Asteroid Field Evolution Algorithm - Hive Asteroids Royale 3D

## Overview
Dynamic asteroid field evolution system that adapts density, positioning, and behavior based on game progression and player interactions.

## Core Algorithm

```pseudocode
CLASS: AsteroidField
    asteroids: List<Asteroid>
    spatialGrid: SpatialGrid
    evolutionConfig: EvolutionConfig
    densityMap: DensityMap
    spawnZones: List<SpawnZone>

ALGORITHM: UpdateAsteroidField
INPUT: deltaTime (float)

BEGIN
    // Update existing asteroids
    UpdateExistingAsteroids(deltaTime)

    // Evolution based on game state
    gamePhase ← GameStateMachine.GetCurrentPhase()
    alivePlayerCount ← PlayerManager.GetAlivePlayerCount()
    playAreaRadius ← PlayAreaManager.GetCurrentRadius()

    // Calculate target density
    targetDensity ← CalculateTargetDensity(gamePhase, alivePlayerCount, playAreaRadius)

    // Evolve field to match target
    EvolveFieldDensity(targetDensity, deltaTime)

    // Update spatial partitioning
    spatialGrid.Update()

    // Spawn new asteroids if needed
    SpawnAsteroidsIfNeeded(deltaTime)

    // Remove out-of-bounds asteroids
    CleanupOutOfBoundsAsteroids()

    // Store evolution data for coordination
    npx claude-flow@alpha hooks post-edit --memory-key "asteroid-field/evolution-state"
END

SUBROUTINE: CalculateTargetDensity
INPUT: phase (GamePhase), playerCount (integer), playAreaRadius (float)
OUTPUT: density (float)

BEGIN
    baseDensity ← evolutionConfig.baseDensity

    // Phase-based adjustments
    SWITCH phase
        CASE WARMUP:
            densityMultiplier ← 0.5  // Sparse for initial learning

        CASE BATTLE_ROYALE:
            // Progressive density increase
            phaseProgress ← GetPhaseProgress()
            densityMultiplier ← 0.7 + (phaseProgress * 0.4)

        CASE SUDDEN_DEATH:
            densityMultiplier ← 1.5  // High density for intense gameplay

        DEFAULT:
            densityMultiplier ← 1.0
    END SWITCH

    // Player count influence
    playerDensityFactor ← CalculatePlayerDensityFactor(playerCount)

    // Play area influence (higher density in smaller areas)
    areaDensityFactor ← MAX_PLAY_AREA / playAreaRadius

    targetDensity ← baseDensity * densityMultiplier * playerDensityFactor * areaDensityFactor

    RETURN CLAMP(targetDensity, 0.1, 3.0)
END

SUBROUTINE: CalculatePlayerDensityFactor
INPUT: playerCount (integer)
OUTPUT: factor (float)

BEGIN
    // More asteroids with more players for increased challenge
    IF playerCount > 15 THEN
        RETURN 1.3
    ELSIF playerCount > 10 THEN
        RETURN 1.1
    ELSIF playerCount > 5 THEN
        RETURN 1.0
    ELSE
        RETURN 0.8  // Fewer asteroids for final players
    END IF
END

SUBROUTINE: EvolveFieldDensity
INPUT: targetDensity (float), deltaTime (float)

BEGIN
    currentDensity ← CalculateCurrentDensity()
    densityDifference ← targetDensity - currentDensity

    // Gradual evolution to prevent sudden changes
    evolutionRate ← evolutionConfig.evolutionRate * deltaTime
    actualChange ← densityDifference * evolutionRate

    IF actualChange > 0 THEN
        // Need to spawn more asteroids
        asteroidsToSpawn ← CEIL(actualChange * GetPlayAreaSize())
        SpawnAsteroids(asteroidsToSpawn)
    ELSIF actualChange < 0 THEN
        // Need to remove asteroids
        asteroidsToRemove ← CEIL(-actualChange * GetPlayAreaSize())
        RemoveAsteroids(asteroidsToRemove)
    END IF
END

SUBROUTINE: SpawnAsteroids
INPUT: count (integer)

BEGIN
    FOR i ← 1 TO count DO
        // Select spawn zone based on strategic considerations
        spawnZone ← SelectOptimalSpawnZone()

        // Generate asteroid properties
        position ← GenerateSpawnPosition(spawnZone)
        size ← GenerateAsteroidSize()
        velocity ← GenerateInitialVelocity(position)
        rotationSpeed ← GenerateRotationSpeed()

        // Create asteroid
        asteroid ← Asteroid(
            position: position,
            size: size,
            velocity: velocity,
            rotationSpeed: rotationSpeed,
            type: SelectAsteroidType(spawnZone)
        )

        // Add to field
        asteroids.add(asteroid)
        spatialGrid.Insert(asteroid)

        // Validate spawn (ensure not too close to players)
        IF IsSpawnPositionSafe(position) THEN
            asteroid.isActive ← true
        ELSE
            asteroid.spawnDelay ← RANDOM(1.0, 3.0)  // Delay spawn
        END IF
    END FOR
END

SUBROUTINE: SelectOptimalSpawnZone
OUTPUT: spawnZone (SpawnZone)

BEGIN
    // Analyze current asteroid distribution
    distributionMap ← AnalyzeCurrentDistribution()

    // Find areas with low asteroid density
    candidateZones ← []
    FOR EACH zone IN spawnZones DO
        IF distributionMap.GetDensity(zone) < averageDensity THEN
            candidateZones.add(zone)
        END IF
    END FOR

    // Prefer zones near play area edge but not in center
    scoredZones ← []
    FOR EACH zone IN candidateZones DO
        score ← CalculateZoneScore(zone)
        scoredZones.add({zone: zone, score: score})
    END FOR

    // Sort by score and select best zone
    scoredZones.sortByDescending(score)
    RETURN scoredZones[0].zone
END

SUBROUTINE: CalculateZoneScore
INPUT: zone (SpawnZone)
OUTPUT: score (float)

BEGIN
    score ← 0.0

    // Distance from play area center (prefer edge spawns)
    centerDistance ← Distance(zone.center, playAreaCenter)
    edgeBonus ← centerDistance / playAreaRadius
    score ← score + edgeBonus * 10.0

    // Current density (prefer low density areas)
    currentDensity ← distributionMap.GetDensity(zone)
    densityPenalty ← currentDensity * 5.0
    score ← score - densityPenalty

    // Player proximity (avoid spawning too close to players)
    nearestPlayerDistance ← GetNearestPlayerDistance(zone.center)
    IF nearestPlayerDistance < MIN_SPAWN_DISTANCE THEN
        score ← score - 20.0  // Heavy penalty
    END IF

    // Strategic value (near power-ups, choke points)
    strategicValue ← CalculateStrategicValue(zone)
    score ← score + strategicValue

    RETURN score
END

SUBROUTINE: UpdateExistingAsteroids
INPUT: deltaTime (float)

BEGIN
    FOR EACH asteroid IN asteroids DO
        // Physics update
        asteroid.position ← asteroid.position + (asteroid.velocity * deltaTime)
        asteroid.rotation ← asteroid.rotation + (asteroid.rotationSpeed * deltaTime)

        // Collision response
        IF asteroid.hasCollided THEN
            HandleAsteroidCollision(asteroid)
        END IF

        // Gravitational effects (if enabled)
        IF evolutionConfig.hasGravity THEN
            ApplyGravitationalForces(asteroid, deltaTime)
        END IF

        // Lifecycle management
        asteroid.age ← asteroid.age + deltaTime
        IF asteroid.age > asteroid.maxLifetime THEN
            MarkForRemoval(asteroid)
        END IF

        // Spawn delay handling
        IF asteroid.spawnDelay > 0 THEN
            asteroid.spawnDelay ← asteroid.spawnDelay - deltaTime
            IF asteroid.spawnDelay <= 0 THEN
                asteroid.isActive ← true
            END IF
        END IF
    END FOR

    // Remove marked asteroids
    RemoveMarkedAsteroids()
END

SUBROUTINE: ApplyGravitationalForces
INPUT: asteroid (Asteroid), deltaTime (float)

BEGIN
    totalForce ← Vector3.ZERO

    // Gravitational attraction to large objects
    FOR EACH largeAsteroid IN GetLargeAsteroids() DO
        IF largeAsteroid != asteroid THEN
            direction ← largeAsteroid.position - asteroid.position
            distance ← direction.magnitude

            IF distance > 0 AND distance < GRAVITY_RANGE THEN
                forceMagnitude ← GRAVITY_CONSTANT * largeAsteroid.mass / (distance * distance)
                force ← direction.normalized * forceMagnitude
                totalForce ← totalForce + force
            END IF
        END IF
    END FOR

    // Apply forces
    IF totalForce.magnitude > 0 THEN
        acceleration ← totalForce / asteroid.mass
        asteroid.velocity ← asteroid.velocity + (acceleration * deltaTime)

        // Clamp velocity to prevent runaway acceleration
        IF asteroid.velocity.magnitude > MAX_ASTEROID_VELOCITY THEN
            asteroid.velocity ← asteroid.velocity.normalized * MAX_ASTEROID_VELOCITY
        END IF
    END IF
END
```

## Shrinking Play Area Algorithm

```pseudocode
CLASS: PlayAreaManager
    currentRadius: float
    targetRadius: float
    shrinkRate: float
    center: Vector3
    shrinkPhases: List<ShrinkPhase>
    currentPhaseIndex: integer

ALGORITHM: UpdatePlayArea
INPUT: deltaTime (float)

BEGIN
    // Get current game state
    gamePhase ← GameStateMachine.GetCurrentPhase()
    phaseTime ← GameStateMachine.GetPhaseTime()
    alivePlayerCount ← PlayerManager.GetAlivePlayerCount()

    // Update shrink parameters based on game state
    UpdateShrinkParameters(gamePhase, phaseTime, alivePlayerCount)

    // Execute shrinking
    ExecuteShrinking(deltaTime)

    // Update damage zones
    UpdateDamageZones()

    // Visual effects
    UpdateAreaEffects()

    // Store area data for coordination
    npx claude-flow@alpha hooks post-edit --memory-key "play-area/shrink-state"
END

SUBROUTINE: UpdateShrinkParameters
INPUT: phase (GamePhase), time (float), playerCount (integer)

BEGIN
    SWITCH phase
        CASE BATTLE_ROYALE:
            // Progressive shrinking based on time and player count
            SetShrinkPhaseFromTime(time)
            AdjustShrinkRateForPlayerCount(playerCount)

        CASE SUDDEN_DEATH:
            // Aggressive shrinking
            shrinkRate ← shrinkRate * 2.0
            SetMinimumTargetRadius()

        DEFAULT:
            // No shrinking in other phases
            shrinkRate ← 0.0
    END SWITCH
END

SUBROUTINE: SetShrinkPhaseFromTime
INPUT: phaseTime (float)

BEGIN
    // Predefined shrink phases with different rates and target sizes
    FOR i ← 0 TO shrinkPhases.length - 1 DO
        phase ← shrinkPhases[i]
        IF phaseTime >= phase.startTime AND phaseTime < phase.endTime THEN
            currentPhaseIndex ← i
            targetRadius ← phase.targetRadius
            shrinkRate ← phase.shrinkRate
            BREAK
        END IF
    END FOR
END

SUBROUTINE: AdjustShrinkRateForPlayerCount
INPUT: playerCount (integer)

BEGIN
    // Faster shrinking with fewer players to maintain tension
    IF playerCount <= 5 THEN
        shrinkRate ← shrinkRate * 1.5
    ELSIF playerCount <= 10 THEN
        shrinkRate ← shrinkRate * 1.2
    ELSIF playerCount >= 15 THEN
        // Slower shrinking with many players to prevent chaos
        shrinkRate ← shrinkRate * 0.8
    END IF
END

SUBROUTINE: ExecuteShrinking
INPUT: deltaTime (float)

BEGIN
    IF currentRadius > targetRadius THEN
        // Calculate shrink amount
        shrinkAmount ← shrinkRate * deltaTime

        // Apply shrinking
        newRadius ← currentRadius - shrinkAmount

        // Don't overshoot target
        IF newRadius < targetRadius THEN
            newRadius ← targetRadius
        END IF

        currentRadius ← newRadius

        // Notify systems of area change
        EventSystem.Broadcast(PlayAreaChangedEvent(currentRadius, center))
    END IF
END

SUBROUTINE: UpdateDamageZones
BEGIN
    damageZoneRadius ← currentRadius + DAMAGE_ZONE_WIDTH

    // Apply damage to players outside play area
    FOR EACH player IN PlayerManager.GetAlivePlayers() DO
        playerDistance ← Distance(player.position, center)

        IF playerDistance > currentRadius THEN
            // Player is outside safe zone
            IF playerDistance > damageZoneRadius THEN
                // Instant death zone
                PlayerManager.EliminatePlayer(player.id, ELIMINATION_OUT_OF_BOUNDS)
            ELSE
                // Damage zone
                damageAmount ← CalculateOutOfBoundsDamage(playerDistance, currentRadius)
                PlayerManager.ApplyDamage(player.id, damageAmount)
            END IF
        END IF
    END FOR
END

SUBROUTINE: CalculateOutOfBoundsDamage
INPUT: playerDistance (float), safeRadius (float)
OUTPUT: damage (float)

BEGIN
    // Linear damage increase based on distance from safe zone
    distanceOutside ← playerDistance - safeRadius
    damagePerUnit ← 10.0  // Damage per unit distance per second

    damage ← distanceOutside * damagePerUnit

    // Cap damage to prevent instant death from slight overstep
    RETURN MIN(damage, 50.0)
END
```

## Performance Analysis

**Time Complexity:**
- Asteroid field update: O(n) where n = asteroid count
- Density calculation: O(1)
- Spawn zone selection: O(z log z) where z = zone count
- Play area shrinking: O(p) where p = player count
- Gravitational forces: O(n²) for n asteroids with gravity

**Space Complexity:**
- Asteroid storage: O(n)
- Spatial grid: O(g) where g = grid cells
- Density map: O(m) where m = map resolution
- Spawn zones: O(z)

**Optimization Notes:**
1. Use spatial partitioning for collision detection
2. Limit gravitational calculations to nearby objects
3. Batch asteroid spawning to reduce allocation overhead
4. Use object pooling for asteroids to minimize GC pressure
5. LOD system for distant asteroids to reduce rendering cost