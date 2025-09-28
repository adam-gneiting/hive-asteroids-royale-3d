# Power-Up Spawning and Despawning System - Hive Asteroids Royale 3D

## Overview
Dynamic power-up management system that handles spawning, lifecycle, collection, and strategic placement based on game state and player behavior.

## Core Power-Up System

```pseudocode
CLASS: PowerUpSystem
    activePowerUps: List<PowerUp>
    spawnPoints: List<SpawnPoint>
    powerUpPool: ObjectPool<PowerUp>
    spawnConfig: SpawnConfiguration
    spatialGrid: SpatialGrid
    collectionHistory: CircularBuffer<CollectionEvent>

ENUMERATION: PowerUpType
    SHIELD_BOOST,
    SPEED_BOOST,
    WEAPON_UPGRADE,
    HEALTH_PACK,
    RADAR_BOOST,
    MAGNET_FIELD,
    TELEPORT,
    INVULNERABILITY

ALGORITHM: UpdatePowerUpSystem
INPUT: deltaTime (float)

BEGIN
    // Update existing power-ups
    UpdateActivePowerUps(deltaTime)

    // Handle spawning logic
    ProcessSpawning(deltaTime)

    // Check for collections
    ProcessCollisions()

    // Cleanup expired power-ups
    CleanupExpiredPowerUps()

    // Update spatial partitioning
    spatialGrid.Update()

    // Store power-up state for coordination
    npx claude-flow@alpha hooks post-edit --memory-key "powerups/system-state"
END

SUBROUTINE: UpdateActivePowerUps
INPUT: deltaTime (float)

BEGIN
    FOR EACH powerUp IN activePowerUps DO
        // Update lifetime
        powerUp.age ← powerUp.age + deltaTime

        // Update position (if moving)
        IF powerUp.hasMovement THEN
            UpdatePowerUpMovement(powerUp, deltaTime)
        END IF

        // Update visual effects
        UpdatePowerUpEffects(powerUp, deltaTime)

        // Check expiration
        IF powerUp.age >= powerUp.maxLifetime THEN
            MarkForExpiration(powerUp)
        END IF

        // Update warning state for soon-to-expire power-ups
        remainingTime ← powerUp.maxLifetime - powerUp.age
        IF remainingTime < 10.0 AND remainingTime > 8.0 THEN
            powerUp.StartExpirationWarning()
        END IF
    END FOR
END

SUBROUTINE: ProcessSpawning
INPUT: deltaTime (float)

BEGIN
    // Get current game state
    gamePhase ← GameStateMachine.GetCurrentPhase()
    alivePlayerCount ← PlayerManager.GetAlivePlayerCount()
    playAreaRadius ← PlayAreaManager.GetCurrentRadius()

    // Calculate spawn parameters
    spawnRate ← CalculateSpawnRate(gamePhase, alivePlayerCount, playAreaRadius)
    targetCount ← CalculateTargetPowerUpCount(alivePlayerCount)

    // Spawn new power-ups if needed
    currentCount ← activePowerUps.size()
    IF currentCount < targetCount AND ShouldSpawn(spawnRate, deltaTime) THEN
        SpawnPowerUp()
    END IF
END

SUBROUTINE: CalculateSpawnRate
INPUT: phase (GamePhase), playerCount (integer), playAreaRadius (float)
OUTPUT: spawnRate (float)

BEGIN
    baseRate ← spawnConfig.baseSpawnRate

    // Phase-based adjustments
    SWITCH phase
        CASE WARMUP:
            phaseMultiplier ← 1.5  // More power-ups during warmup

        CASE BATTLE_ROYALE:
            // Increase spawn rate as play area shrinks
            areaRatio ← playAreaRadius / MAX_PLAY_AREA_RADIUS
            phaseMultiplier ← 1.0 + (1.0 - areaRatio) * 0.8

        CASE SUDDEN_DEATH:
            phaseMultiplier ← 2.0  // High spawn rate for intense gameplay

        DEFAULT:
            phaseMultiplier ← 1.0
    END SWITCH

    // Player count influence
    playerMultiplier ← CalculatePlayerCountMultiplier(playerCount)

    spawnRate ← baseRate * phaseMultiplier * playerMultiplier

    RETURN spawnRate
END

SUBROUTINE: CalculatePlayerCountMultiplier
INPUT: playerCount (integer)
OUTPUT: multiplier (float)

BEGIN
    // More power-ups with more players, but with diminishing returns
    IF playerCount >= 15 THEN
        RETURN 1.3
    ELSIF playerCount >= 10 THEN
        RETURN 1.1
    ELSIF playerCount >= 5 THEN
        RETURN 1.0
    ELSE
        // Increase spawn rate for final players to maintain excitement
        RETURN 1.2
    END IF
END

SUBROUTINE: SpawnPowerUp
BEGIN
    // Select spawn location
    spawnPoint ← SelectOptimalSpawnPoint()

    // Determine power-up type
    powerUpType ← DeterminePowerUpType(spawnPoint)

    // Create power-up
    powerUp ← CreatePowerUp(powerUpType, spawnPoint.position)

    // Validate spawn location
    IF IsSpawnLocationSafe(spawnPoint.position) THEN
        // Add to active list
        activePowerUps.add(powerUp)
        spatialGrid.Insert(powerUp)

        // Trigger spawn effects
        EffectSystem.SpawnPowerUpEffect(powerUp)

        // Broadcast spawn event
        EventSystem.Broadcast(PowerUpSpawnedEvent(powerUp))
    ELSE
        // Return to pool if spawn location is unsafe
        powerUpPool.Return(powerUp)
    END IF
END

SUBROUTINE: SelectOptimalSpawnPoint
OUTPUT: spawnPoint (SpawnPoint)

BEGIN
    candidatePoints ← []

    FOR EACH point IN spawnPoints DO
        // Check if point is within play area
        IF IsWithinPlayArea(point.position) THEN
            score ← CalculateSpawnPointScore(point)
            IF score > 0 THEN
                candidatePoints.add({point: point, score: score})
            END IF
        END IF
    END FOR

    // Sort by score and select best point
    candidatePoints.sortByDescending(score)

    IF candidatePoints.isEmpty() THEN
        // Generate random safe point if no predefined points available
        RETURN GenerateRandomSafeSpawnPoint()
    ELSE
        // Use weighted random selection from top candidates
        RETURN WeightedRandomSelection(candidatePoints)
    END IF
END

SUBROUTINE: CalculateSpawnPointScore
INPUT: point (SpawnPoint)
OUTPUT: score (float)

BEGIN
    score ← 100.0  // Base score

    // Distance from players (prefer moderate distance)
    nearestPlayerDistance ← GetNearestPlayerDistance(point.position)
    IF nearestPlayerDistance < 30.0 THEN
        score ← score - 50.0  // Too close to players
    ELSIF nearestPlayerDistance > 100.0 THEN
        score ← score - 20.0  // Too far from action
    ELSE
        score ← score + 10.0  // Good distance
    END IF

    // Existing power-up density
    nearbyPowerUpCount ← GetNearbyPowerUpCount(point.position, 50.0)
    score ← score - (nearbyPowerUpCount * 20.0)

    // Strategic value (near cover, choke points)
    strategicValue ← CalculateStrategicValue(point.position)
    score ← score + strategicValue

    // Accessibility (not blocked by asteroids)
    IF IsAccessible(point.position) THEN
        score ← score + 15.0
    ELSE
        score ← score - 30.0
    END IF

    // Distance from play area center (prefer edge for better visibility)
    centerDistance ← Distance(point.position, playAreaCenter)
    edgeBonus ← (centerDistance / playAreaRadius) * 10.0
    score ← score + edgeBonus

    RETURN MAX(0, score)
END

SUBROUTINE: DeterminePowerUpType
INPUT: spawnPoint (SpawnPoint)
OUTPUT: powerUpType (PowerUpType)

BEGIN
    // Analyze current game state
    playerStates ← AnalyzePlayerStates()
    gameIntensity ← CalculateGameIntensity()

    // Calculate probabilities for each power-up type
    probabilities ← CalculatePowerUpProbabilities(playerStates, gameIntensity)

    // Use weighted random selection
    RETURN WeightedRandomPowerUpType(probabilities)
END

SUBROUTINE: CalculatePowerUpProbabilities
INPUT: playerStates (PlayerStates), intensity (float)
OUTPUT: probabilities (Map<PowerUpType, float>)

BEGIN
    probabilities ← Map()

    // Base probabilities
    probabilities.set(SHIELD_BOOST, 0.20)
    probabilities.set(SPEED_BOOST, 0.15)
    probabilities.set(WEAPON_UPGRADE, 0.18)
    probabilities.set(HEALTH_PACK, 0.15)
    probabilities.set(RADAR_BOOST, 0.12)
    probabilities.set(MAGNET_FIELD, 0.08)
    probabilities.set(TELEPORT, 0.07)
    probabilities.set(INVULNERABILITY, 0.05)

    // Adjust based on player health levels
    averageHealth ← playerStates.averageHealth
    IF averageHealth < 0.5 THEN
        probabilities.set(HEALTH_PACK, probabilities.get(HEALTH_PACK) * 2.0)
        probabilities.set(SHIELD_BOOST, probabilities.get(SHIELD_BOOST) * 1.5)
    END IF

    // Adjust based on game intensity
    IF intensity > 0.8 THEN
        // High intensity - more powerful power-ups
        probabilities.set(INVULNERABILITY, probabilities.get(INVULNERABILITY) * 2.0)
        probabilities.set(TELEPORT, probabilities.get(TELEPORT) * 1.5)
    ELSIF intensity < 0.4 THEN
        // Low intensity - more basic power-ups
        probabilities.set(SPEED_BOOST, probabilities.get(SPEED_BOOST) * 1.5)
        probabilities.set(RADAR_BOOST, probabilities.get(RADAR_BOOST) * 1.3)
    END IF

    // Normalize probabilities
    NormalizeProbabilities(probabilities)

    RETURN probabilities
END

SUBROUTINE: ProcessCollisions
BEGIN
    FOR EACH powerUp IN activePowerUps DO
        // Get nearby players
        nearbyPlayers ← spatialGrid.GetNearbyPlayers(powerUp.position, powerUp.collectionRadius)

        FOR EACH player IN nearbyPlayers DO
            IF IsColliding(powerUp, player) THEN
                CollectPowerUp(powerUp, player)
                BREAK  // Power-up can only be collected once
            END IF
        END FOR
    END FOR
END

SUBROUTINE: CollectPowerUp
INPUT: powerUp (PowerUp), player (Player)

BEGIN
    // Apply power-up effect to player
    ApplyPowerUpEffect(powerUp, player)

    // Record collection event
    collectionEvent ← CollectionEvent(
        powerUpType: powerUp.type,
        playerId: player.id,
        position: powerUp.position,
        timestamp: GetCurrentTime()
    )
    collectionHistory.add(collectionEvent)

    // Spawn collection effects
    EffectSystem.SpawnCollectionEffect(powerUp.position, powerUp.type)

    // Play collection sound
    AudioSystem.PlayPowerUpCollectionSound(powerUp.type)

    // Broadcast collection event
    EventSystem.Broadcast(PowerUpCollectedEvent(collectionEvent))

    // Remove power-up from active list
    RemovePowerUp(powerUp)

    // Update player statistics
    player.powerUpsCollected ← player.powerUpsCollected + 1

    // Store collection data for coordination
    npx claude-flow@alpha hooks notify --message "PowerUp collected: " + powerUp.type + " by player " + player.id
END

SUBROUTINE: ApplyPowerUpEffect
INPUT: powerUp (PowerUp), player (Player)

BEGIN
    SWITCH powerUp.type
        CASE SHIELD_BOOST:
            player.shield ← MIN(player.maxShield, player.shield + 50)
            player.AddStatusEffect(SHIELD_BOOST_EFFECT, 15.0)

        CASE SPEED_BOOST:
            player.AddStatusEffect(SPEED_BOOST_EFFECT, 10.0)

        CASE WEAPON_UPGRADE:
            player.UpgradeWeapon(1)  // Upgrade weapon level
            player.AddStatusEffect(WEAPON_UPGRADE_EFFECT, 20.0)

        CASE HEALTH_PACK:
            player.health ← MIN(player.maxHealth, player.health + 75)

        CASE RADAR_BOOST:
            player.AddStatusEffect(RADAR_BOOST_EFFECT, 30.0)

        CASE MAGNET_FIELD:
            player.AddStatusEffect(MAGNET_FIELD_EFFECT, 8.0)

        CASE TELEPORT:
            ExecuteTeleport(player)

        CASE INVULNERABILITY:
            player.AddStatusEffect(INVULNERABILITY_EFFECT, 3.0)
    END SWITCH
END

SUBROUTINE: ExecuteTeleport
INPUT: player (Player)

BEGIN
    // Find safe teleport location
    maxAttempts ← 10
    attempts ← 0

    REPEAT
        randomPosition ← GenerateRandomPositionInPlayArea()
        IF IsTeleportLocationSafe(randomPosition) THEN
            // Teleport player
            player.position ← randomPosition

            // Spawn teleport effects
            EffectSystem.SpawnTeleportEffect(player.previousPosition)
            EffectSystem.SpawnTeleportEffect(player.position)

            // Brief invulnerability after teleport
            player.AddStatusEffect(TELEPORT_PROTECTION, 1.0)

            BREAK
        END IF

        attempts ← attempts + 1
    UNTIL attempts >= maxAttempts

    // If no safe location found, give shield boost instead
    IF attempts >= maxAttempts THEN
        player.shield ← MIN(player.maxShield, player.shield + 25)
    END IF
END

SUBROUTINE: CleanupExpiredPowerUps
BEGIN
    expiredPowerUps ← []

    FOR EACH powerUp IN activePowerUps DO
        IF powerUp.isMarkedForExpiration OR powerUp.age >= powerUp.maxLifetime THEN
            expiredPowerUps.add(powerUp)
        END IF
    END FOR

    FOR EACH expiredPowerUp IN expiredPowerUps DO
        RemovePowerUp(expiredPowerUp)

        // Spawn expiration effect
        EffectSystem.SpawnExpirationEffect(expiredPowerUp.position)
    END FOR
END

SUBROUTINE: RemovePowerUp
INPUT: powerUp (PowerUp)

BEGIN
    // Remove from active list
    activePowerUps.remove(powerUp)

    // Remove from spatial grid
    spatialGrid.Remove(powerUp)

    // Return to object pool
    powerUpPool.Return(powerUp)
END
```

## Strategic Power-Up Placement

```pseudocode
SUBROUTINE: CalculateStrategicValue
INPUT: position (Vector3)
OUTPUT: value (float)

BEGIN
    value ← 0.0

    // Near asteroid clusters (cover opportunities)
    nearbyAsteroidCount ← GetNearbyAsteroidCount(position, 40.0)
    value ← value + (nearbyAsteroidCount * 2.0)

    // Choke points in asteroid field
    IF IsChokePoint(position) THEN
        value ← value + 15.0
    END IF

    // High traffic areas (based on player movement history)
    trafficDensity ← GetHistoricalTrafficDensity(position)
    value ← value + (trafficDensity * 10.0)

    // Escape routes from play area center
    IF IsOnEscapeRoute(position) THEN
        value ← value + 8.0
    END IF

    // Balance between accessibility and strategic value
    accessibility ← CalculateAccessibility(position)
    value ← value + (accessibility * 5.0)

    RETURN value
END

SUBROUTINE: GenerateRandomSafeSpawnPoint
OUTPUT: spawnPoint (SpawnPoint)

BEGIN
    maxAttempts ← 20
    attempts ← 0

    REPEAT
        // Generate random position within play area
        angle ← RANDOM(0, 2 * PI)
        distance ← RANDOM(0.3, 0.9) * playAreaRadius  // Avoid center and edge

        x ← playAreaCenter.x + COS(angle) * distance
        y ← playAreaCenter.y + SIN(angle) * distance
        z ← playAreaCenter.z

        candidatePosition ← Vector3(x, y, z)

        // Check if position is safe
        IF IsSafeSpawnLocation(candidatePosition) THEN
            RETURN SpawnPoint(candidatePosition)
        END IF

        attempts ← attempts + 1
    UNTIL attempts >= maxAttempts

    // Fallback to play area center if no safe location found
    RETURN SpawnPoint(playAreaCenter)
END

SUBROUTINE: IsSafeSpawnLocation
INPUT: position (Vector3)
OUTPUT: safe (boolean)

BEGIN
    // Check minimum distance from players
    nearestPlayerDistance ← GetNearestPlayerDistance(position)
    IF nearestPlayerDistance < 20.0 THEN
        RETURN false
    END IF

    // Check for collisions with asteroids
    IF IsCollidingWithAsteroid(position) THEN
        RETURN false
    END IF

    // Check for existing power-ups nearby
    nearbyPowerUpCount ← GetNearbyPowerUpCount(position, 25.0)
    IF nearbyPowerUpCount > 0 THEN
        RETURN false
    END IF

    // Check if within play area
    IF NOT IsWithinPlayArea(position) THEN
        RETURN false
    END IF

    RETURN true
END
```

## Performance Analysis

**Time Complexity:**
- Power-up update: O(n) where n = active power-ups
- Spawn point selection: O(s log s) where s = spawn points
- Collision detection: O(n * p) where p = nearby players
- Strategic value calculation: O(a) where a = nearby asteroids

**Space Complexity:**
- Active power-ups: O(n)
- Spawn points: O(s)
- Collection history: O(h)
- Spatial grid: O(g)

**Optimization Notes:**
1. Use object pooling to minimize allocation overhead
2. Spatial partitioning for efficient collision detection
3. Cached strategic value calculations for frequently used positions
4. Adaptive spawn rates based on game intensity
5. Predictive spawning to maintain optimal power-up density