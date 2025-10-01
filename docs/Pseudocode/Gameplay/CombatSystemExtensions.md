# Combat System Extensions

## Shot Limit Management System

### ALGORITHM: ProjectileLimitManager
**INPUT:** playerId (string), action (ProjectileAction), projectileId (string)
**OUTPUT:** result (ProjectileLimitResult)

```
ALGORITHM: ProjectileLimitManager
INPUT: playerId, action, projectileId
OUTPUT: result

CONSTANTS:
    MAX_ACTIVE_PROJECTILES = 5      // Maximum active projectiles per player
    PROJECTILE_LIFETIME = 5.0       // Maximum projectile lifetime in seconds
    CLEANUP_INTERVAL = 0.5          // Interval for cleanup checks in seconds

BEGIN
    result ← InitializeProjectileLimitResult()

    // Get player's projectile tracker
    tracker ← GetPlayerProjectileTracker(playerId)

    IF tracker = null THEN
        tracker ← CreateProjectileTracker(playerId)
        RegisterPlayerTracker(playerId, tracker)
    END IF

    SWITCH action
        CASE ACTION_REQUEST_FIRE:
            result ← HandleFireRequest(tracker, playerId)

        CASE ACTION_REGISTER_PROJECTILE:
            result ← RegisterProjectile(tracker, projectileId)

        CASE ACTION_DESTROY_PROJECTILE:
            result ← RemoveProjectile(tracker, projectileId)

        CASE ACTION_CLEANUP_EXPIRED:
            result ← CleanupExpiredProjectiles(tracker)

        CASE ACTION_GET_COUNT:
            result.activeCount ← tracker.activeProjectiles.Count()
            result.canFire ← (result.activeCount < MAX_ACTIVE_PROJECTILES)
            result.success ← true

        DEFAULT:
            result.success ← false
            result.errorMessage ← "Invalid projectile action"
    END SWITCH

    RETURN result
END

SUBROUTINE: HandleFireRequest
INPUT: tracker, playerId
OUTPUT: result

BEGIN
    result ← InitializeProjectileLimitResult()

    // Cleanup expired projectiles first
    CleanupExpiredProjectiles(tracker)

    activeCount ← tracker.activeProjectiles.Count()

    IF activeCount >= MAX_ACTIVE_PROJECTILES THEN
        result.success ← false
        result.canFire ← false
        result.activeCount ← activeCount
        result.errorMessage ← "Maximum projectile limit reached"
        result.oldestProjectileId ← GetOldestProjectile(tracker)
        RETURN result
    END IF

    result.success ← true
    result.canFire ← true
    result.activeCount ← activeCount
    result.availableSlots ← MAX_ACTIVE_PROJECTILES - activeCount

    RETURN result
END

SUBROUTINE: RegisterProjectile
INPUT: tracker, projectileId
OUTPUT: result

BEGIN
    result ← InitializeProjectileLimitResult()

    // Create projectile tracking entry
    projectileEntry ← CreateProjectileEntry()
    projectileEntry.id ← projectileId
    projectileEntry.spawnTime ← GetCurrentTime()
    projectileEntry.expiryTime ← projectileEntry.spawnTime + PROJECTILE_LIFETIME
    projectileEntry.isActive ← true

    // Add to tracker
    tracker.activeProjectiles.Add(projectileId, projectileEntry)

    result.success ← true
    result.activeCount ← tracker.activeProjectiles.Count()
    result.canFire ← (result.activeCount < MAX_ACTIVE_PROJECTILES)

    RETURN result
END

SUBROUTINE: RemoveProjectile
INPUT: tracker, projectileId
OUTPUT: result

BEGIN
    result ← InitializeProjectileLimitResult()

    IF tracker.activeProjectiles.Contains(projectileId) THEN
        tracker.activeProjectiles.Remove(projectileId)
        result.success ← true
        result.removedCount ← 1
    ELSE
        result.success ← false
        result.errorMessage ← "Projectile not found in tracker"
    END IF

    result.activeCount ← tracker.activeProjectiles.Count()
    result.canFire ← (result.activeCount < MAX_ACTIVE_PROJECTILES)

    RETURN result
END

SUBROUTINE: CleanupExpiredProjectiles
INPUT: tracker
OUTPUT: result

BEGIN
    result ← InitializeProjectileLimitResult()
    currentTime ← GetCurrentTime()
    expiredProjectiles ← Array<string>()

    // Find all expired projectiles
    FOR EACH entry IN tracker.activeProjectiles DO
        IF currentTime >= entry.expiryTime THEN
            expiredProjectiles.Append(entry.id)
        END IF
    END FOR

    // Remove expired projectiles
    FOR EACH projectileId IN expiredProjectiles DO
        tracker.activeProjectiles.Remove(projectileId)

        // Trigger cleanup in projectile manager
        ProjectileManager.DestroyProjectile(projectileId, REASON_TIMEOUT)
    END FOR

    result.success ← true
    result.removedCount ← expiredProjectiles.Count()
    result.activeCount ← tracker.activeProjectiles.Count()
    result.canFire ← (result.activeCount < MAX_ACTIVE_PROJECTILES)

    RETURN result
END

SUBROUTINE: GetOldestProjectile
INPUT: tracker
OUTPUT: oldestProjectileId

BEGIN
    IF tracker.activeProjectiles.Count() = 0 THEN
        RETURN null
    END IF

    oldestTime ← INFINITY
    oldestProjectileId ← null

    FOR EACH entry IN tracker.activeProjectiles DO
        IF entry.spawnTime < oldestTime THEN
            oldestTime ← entry.spawnTime
            oldestProjectileId ← entry.id
        END IF
    END FOR

    RETURN oldestProjectileId
END
```

## Multi-Hit Health System

### ALGORITHM: HealthManagementSystem
**INPUT:** entityId (string), damageSource (DamageSource), damageAmount (float)
**OUTPUT:** healthResult (HealthResult)

```
ALGORITHM: HealthManagementSystem
INPUT: entityId, damageSource, damageAmount
OUTPUT: healthResult

CONSTANTS:
    BASE_HEALTH = 100.0              // Base player health
    ZONE_DAMAGE_PER_SECOND = 10.0    // Zone damage rate
    ASTEROID_COLLISION_DAMAGE = 20.0  // Asteroid collision damage
    PLAYER_SHOT_DAMAGE = 30.0        // Player projectile damage
    HEALTH_REGEN_RATE = 5.0          // Health regeneration per second
    HEALTH_REGEN_DELAY = 3.0         // Delay before regen starts
    INVULNERABILITY_TIME = 0.5       // Invulnerability after hit
    MIN_DAMAGE_FOR_REGEN_RESET = 5.0 // Minimum damage to reset regen

BEGIN
    healthResult ← InitializeHealthResult()

    // Get entity health component
    healthComponent ← GetHealthComponent(entityId)

    IF healthComponent = null THEN
        healthComponent ← CreateHealthComponent(entityId)
        RegisterHealthComponent(entityId, healthComponent)
    END IF

    currentTime ← GetCurrentTime()

    // Check if entity is in invulnerability period
    IF currentTime < healthComponent.invulnerableUntil THEN
        healthResult.damageApplied ← 0.0
        healthResult.isInvulnerable ← true
        healthResult.currentHealth ← healthComponent.currentHealth
        healthResult.success ← true
        RETURN healthResult
    END IF

    // Calculate actual damage based on source
    actualDamage ← CalculateDamageAmount(damageSource, damageAmount, healthComponent)

    // Apply damage
    previousHealth ← healthComponent.currentHealth
    healthComponent.currentHealth ← healthComponent.currentHealth - actualDamage
    healthComponent.currentHealth ← MAX(healthComponent.currentHealth, 0.0)

    // Reset health regeneration timer if significant damage
    IF actualDamage >= MIN_DAMAGE_FOR_REGEN_RESET THEN
        healthComponent.lastDamageTime ← currentTime
        healthComponent.isRegenerating ← false
    END IF

    // Grant invulnerability period for non-continuous damage
    IF damageSource.type ≠ DAMAGE_ZONE THEN
        healthComponent.invulnerableUntil ← currentTime + INVULNERABILITY_TIME
    END IF

    // Check for death
    IF healthComponent.currentHealth <= 0 THEN
        healthResult.isDead ← true
        HandleEntityDeath(entityId, damageSource)
    END IF

    // Update result
    healthResult.success ← true
    healthResult.damageApplied ← actualDamage
    healthResult.previousHealth ← previousHealth
    healthResult.currentHealth ← healthComponent.currentHealth
    healthResult.healthPercentage ← (healthComponent.currentHealth / healthComponent.maxHealth) * 100.0
    healthResult.wasKilled ← healthResult.isDead
    healthResult.killerId ← damageSource.sourceEntityId

    // Track damage statistics
    UpdateDamageStatistics(healthComponent, damageSource, actualDamage)

    RETURN healthResult
END

SUBROUTINE: CalculateDamageAmount
INPUT: damageSource, damageAmount, healthComponent
OUTPUT: actualDamage

BEGIN
    baseDamage ← damageAmount

    // Apply damage based on source type
    SWITCH damageSource.type
        CASE DAMAGE_ZONE:
            baseDamage ← ZONE_DAMAGE_PER_SECOND * damageSource.deltaTime

        CASE DAMAGE_ASTEROID:
            baseDamage ← ASTEROID_COLLISION_DAMAGE

        CASE DAMAGE_PLAYER_SHOT:
            baseDamage ← PLAYER_SHOT_DAMAGE

        CASE DAMAGE_CUSTOM:
            baseDamage ← damageAmount  // Use provided amount
    END SWITCH

    // Apply shield mitigation if active
    IF healthComponent.hasActiveShield THEN
        shieldAbsorption ← CalculateShieldAbsorption(healthComponent.shield, baseDamage)
        baseDamage ← baseDamage - shieldAbsorption
        healthComponent.shield.currentStrength ← healthComponent.shield.currentStrength - shieldAbsorption

        IF healthComponent.shield.currentStrength <= 0 THEN
            healthComponent.hasActiveShield ← false
            TriggerShieldBreakEvent(healthComponent.entityId)
        END IF

        baseDamage ← MAX(baseDamage, 0.0)
    END IF

    // Apply damage multipliers
    actualDamage ← baseDamage * damageSource.damageMultiplier

    // Apply armor/resistance
    IF healthComponent.armorValue > 0 THEN
        armorReduction ← healthComponent.armorValue / (healthComponent.armorValue + 100.0)
        actualDamage ← actualDamage * (1.0 - armorReduction)
    END IF

    RETURN actualDamage
END

SUBROUTINE: UpdateHealthRegeneration
INPUT: healthComponent, deltaTime
OUTPUT: regenApplied

BEGIN
    currentTime ← GetCurrentTime()
    regenApplied ← 0.0

    // Check if enough time has passed since last damage
    timeSinceLastDamage ← currentTime - healthComponent.lastDamageTime

    IF timeSinceLastDamage < HEALTH_REGEN_DELAY THEN
        healthComponent.isRegenerating ← false
        RETURN 0.0
    END IF

    // Start regeneration
    IF NOT healthComponent.isRegenerating THEN
        healthComponent.isRegenerating ← true
        healthComponent.regenStartTime ← currentTime
    END IF

    // Only regenerate if below max health
    IF healthComponent.currentHealth < healthComponent.maxHealth THEN
        regenApplied ← HEALTH_REGEN_RATE * deltaTime
        healthComponent.currentHealth ← healthComponent.currentHealth + regenApplied
        healthComponent.currentHealth ← MIN(healthComponent.currentHealth, healthComponent.maxHealth)

        // Stop regenerating when full
        IF healthComponent.currentHealth >= healthComponent.maxHealth THEN
            healthComponent.isRegenerating ← false
        END IF
    END IF

    RETURN regenApplied
END

SUBROUTINE: HandleEntityDeath
INPUT: entityId, damageSource
OUTPUT: none

BEGIN
    healthComponent ← GetHealthComponent(entityId)

    // Record death statistics
    deathRecord ← CreateDeathRecord()
    deathRecord.entityId ← entityId
    deathRecord.killerId ← damageSource.sourceEntityId
    deathRecord.damageSource ← damageSource.type
    deathRecord.timestamp ← GetCurrentTime()
    deathRecord.position ← GetEntityPosition(entityId)

    RecordDeath(deathRecord)

    // Trigger death effects
    TriggerDeathEffects(entityId, damageSource)

    // Handle respawn
    IF healthComponent.canRespawn THEN
        ScheduleRespawn(entityId, healthComponent.respawnDelay)
    END IF

    // Network synchronization
    IF IsServerAuthority() THEN
        BroadcastDeathEvent(deathRecord)
    END IF
END

SUBROUTINE: RespawnEntity
INPUT: entityId, respawnPosition (Vector3)
OUTPUT: respawnResult

BEGIN
    respawnResult ← InitializeRespawnResult()

    healthComponent ← GetHealthComponent(entityId)

    IF healthComponent = null THEN
        respawnResult.success ← false
        respawnResult.errorMessage ← "Health component not found"
        RETURN respawnResult
    END IF

    // Reset health to maximum
    healthComponent.currentHealth ← healthComponent.maxHealth
    healthComponent.isRegenerating ← false
    healthComponent.lastDamageTime ← GetCurrentTime() - HEALTH_REGEN_DELAY

    // Grant spawn invulnerability
    healthComponent.invulnerableUntil ← GetCurrentTime() + (INVULNERABILITY_TIME * 4.0)

    // Reset shield if applicable
    IF healthComponent.hasShieldSystem THEN
        healthComponent.shield.currentStrength ← healthComponent.shield.maxStrength
        healthComponent.hasActiveShield ← true
    END IF

    // Reset entity position and state
    SetEntityPosition(entityId, respawnPosition)
    SetEntityVelocity(entityId, Vector3.ZERO)
    SetEntityActive(entityId, true)

    // Trigger respawn effects
    TriggerRespawnEffects(entityId, respawnPosition)

    respawnResult.success ← true
    respawnResult.respawnPosition ← respawnPosition
    respawnResult.invulnerabilityDuration ← INVULNERABILITY_TIME * 4.0

    // Network synchronization
    IF IsServerAuthority() THEN
        BroadcastRespawnEvent(entityId, respawnPosition)
    END IF

    RETURN respawnResult
END
```

## Hit Detection and Feedback System

### ALGORITHM: HitDetectionAndFeedback
**INPUT:** projectileId (string), collisionData (CollisionData)
**OUTPUT:** hitFeedback (HitFeedbackResult)

```
ALGORITHM: HitDetectionAndFeedback
INPUT: projectileId, collisionData
OUTPUT: hitFeedback

CONSTANTS:
    HIT_MARKER_DURATION = 0.2        // Hit marker display time
    DAMAGE_NUMBER_DURATION = 1.0     // Damage number display time
    SCREEN_SHAKE_INTENSITY = 0.3     // Screen shake on hit
    HAPTIC_INTENSITY = 0.7           // Haptic feedback intensity

BEGIN
    hitFeedback ← InitializeHitFeedbackResult()

    // Get projectile data
    projectile ← ProjectileManager.GetProjectile(projectileId)

    IF projectile = null THEN
        hitFeedback.success ← false
        hitFeedback.errorMessage ← "Projectile not found"
        RETURN hitFeedback
    END IF

    // Determine what was hit
    hitEntity ← collisionData.hitEntity
    shooterId ← projectile.shooterId

    // Calculate hit information
    hitPoint ← collisionData.contactPoint
    hitNormal ← collisionData.contactNormal
    hitDistance ← Distance(projectile.spawnPosition, hitPoint)

    // Determine damage based on what was hit
    damage ← 0.0
    hitType ← DetermineHitType(hitEntity)

    SWITCH hitType
        CASE HIT_PLAYER:
            damage ← ApplyPlayerDamage(hitEntity.id, projectile, hitDistance)

        CASE HIT_ASTEROID:
            damage ← ApplyAsteroidDamage(hitEntity.id, projectile)

        CASE HIT_ENVIRONMENT:
            damage ← 0.0  // Environmental hits don't do damage

        DEFAULT:
            damage ← 0.0
    END SWITCH

    // Generate hit feedback
    GenerateVisualFeedback(shooterId, hitEntity, hitPoint, hitNormal, damage, hitType)
    GenerateAudioFeedback(shooterId, hitEntity, hitPoint, damage, hitType)
    GenerateHapticFeedback(shooterId, hitEntity, damage, hitType)

    // Remove projectile after hit
    ProjectileManager.DestroyProjectile(projectileId, REASON_COLLISION)

    // Remove from player's active projectile count
    ProjectileLimitManager(shooterId, ACTION_DESTROY_PROJECTILE, projectileId)

    // Update feedback result
    hitFeedback.success ← true
    hitFeedback.hitType ← hitType
    hitFeedback.damageDealt ← damage
    hitFeedback.hitPosition ← hitPoint
    hitFeedback.hitEntityId ← hitEntity.id
    hitFeedback.wasKill ← (hitEntity.currentHealth <= 0)

    // Network synchronization
    IF IsServerAuthority() THEN
        BroadcastHitEvent(shooterId, hitEntity.id, hitPoint, damage, hitType)
    END IF

    RETURN hitFeedback
END

SUBROUTINE: ApplyPlayerDamage
INPUT: targetId, projectile, hitDistance
OUTPUT: damageApplied

BEGIN
    // Create damage source
    damageSource ← CreateDamageSource()
    damageSource.type ← DAMAGE_PLAYER_SHOT
    damageSource.sourceEntityId ← projectile.shooterId
    damageSource.damageMultiplier ← 1.0
    damageSource.deltaTime ← 0.0

    // Apply distance-based damage falloff
    baseDamage ← PLAYER_SHOT_DAMAGE

    // Apply damage to target
    healthResult ← HealthManagementSystem(targetId, damageSource, baseDamage)

    RETURN healthResult.damageApplied
END

SUBROUTINE: ApplyAsteroidDamage
INPUT: asteroidId, projectile
OUTPUT: damageApplied

BEGIN
    // Get asteroid
    asteroid ← AsteroidManager.GetAsteroid(asteroidId)

    IF asteroid = null THEN
        RETURN 0.0
    END IF

    // Apply damage to asteroid
    asteroidDamage ← projectile.damage
    asteroid.health ← asteroid.health - asteroidDamage

    // Check if asteroid is destroyed
    IF asteroid.health <= 0 THEN
        // Award points to shooter
        ScoreManager.AddScore(projectile.shooterId, asteroid.scoreValue)

        // Destroy asteroid and create fragments
        AsteroidManager.DestroyAsteroid(asteroidId, projectile.shooterId)
    END IF

    RETURN asteroidDamage
END

SUBROUTINE: GenerateVisualFeedback
INPUT: shooterId, hitEntity, hitPoint, hitNormal, damage, hitType
OUTPUT: none

BEGIN
    // Create hit marker for shooter
    IF IsLocalPlayer(shooterId) THEN
        hitMarker ← CreateHitMarker()
        hitMarker.position ← ScreenProject(hitPoint)
        hitMarker.duration ← HIT_MARKER_DURATION
        hitMarker.color ← GetHitMarkerColor(hitType)
        hitMarker.size ← CalculateHitMarkerSize(damage)

        DisplayHitMarker(hitMarker)
    END IF

    // Create damage number at hit location
    IF damage > 0 THEN
        damageNumber ← CreateDamageNumber()
        damageNumber.value ← ROUND(damage)
        damageNumber.position ← hitPoint
        damageNumber.duration ← DAMAGE_NUMBER_DURATION
        damageNumber.color ← GetDamageNumberColor(hitType)
        damageNumber.velocity ← hitNormal * 2.0 + Vector3(0, 5, 0)

        SpawnDamageNumber(damageNumber)
    END IF

    // Create hit particle effect
    hitEffect ← CreateHitEffect()
    hitEffect.position ← hitPoint
    hitEffect.normal ← hitNormal
    hitEffect.type ← GetHitEffectType(hitType)
    hitEffect.intensity ← MIN(damage / PLAYER_SHOT_DAMAGE, 1.0)

    SpawnHitEffect(hitEffect)

    // Apply screen shake for shooter
    IF IsLocalPlayer(shooterId) THEN
        shakeAmount ← SCREEN_SHAKE_INTENSITY * (damage / PLAYER_SHOT_DAMAGE)
        ApplyScreenShake(shakeAmount, 0.1)
    END IF

    // Apply screen shake for hit player
    IF hitType = HIT_PLAYER AND IsLocalPlayer(hitEntity.id) THEN
        shakeAmount ← SCREEN_SHAKE_INTENSITY * 2.0 * (damage / PLAYER_SHOT_DAMAGE)
        ApplyScreenShake(shakeAmount, 0.2)

        // Add damage vignette effect
        damageVignette ← damage / BASE_HEALTH
        ApplyDamageVignette(damageVignette, 0.5)
    END IF
END

SUBROUTINE: GenerateAudioFeedback
INPUT: shooterId, hitEntity, hitPoint, damage, hitType
OUTPUT: none

BEGIN
    // Play hit sound at hit location
    hitSound ← GetHitSound(hitType)
    volume ← CalculateSoundVolume(hitPoint, damage)
    pitch ← 1.0 + (Random() * 0.2 - 0.1)  // Slight pitch variation

    PlaySoundAtPosition(hitSound, hitPoint, volume, pitch)

    // Play hit confirmation sound for shooter
    IF IsLocalPlayer(shooterId) THEN
        confirmSound ← GetHitConfirmationSound(hitType)
        PlaySound2D(confirmSound, 0.7)
    END IF

    // Play damage sound for hit player
    IF hitType = HIT_PLAYER AND IsLocalPlayer(hitEntity.id) THEN
        damageSound ← GetDamageReceivedSound(damage)
        PlaySound2D(damageSound, 0.8)
    END IF
END

SUBROUTINE: GenerateHapticFeedback
INPUT: shooterId, hitEntity, damage, hitType
OUTPUT: none

BEGIN
    // Haptic feedback for shooter (light pulse)
    IF IsLocalPlayer(shooterId) AND IsMobileDevice() THEN
        intensity ← HAPTIC_INTENSITY * 0.5
        duration ← 0.05
        TriggerHapticFeedback(intensity, duration)
    END IF

    // Haptic feedback for hit player (stronger pulse)
    IF hitType = HIT_PLAYER AND IsLocalPlayer(hitEntity.id) AND IsMobileDevice() THEN
        intensity ← HAPTIC_INTENSITY * (damage / PLAYER_SHOT_DAMAGE)
        duration ← 0.1 + (damage / PLAYER_SHOT_DAMAGE) * 0.1
        TriggerHapticFeedback(intensity, duration)
    END IF
END
```

## Integration with Physics System

### ALGORITHM: IntegrateProjectileCollision
**INPUT:** projectileId (string), deltaTime (float)
**OUTPUT:** collisionStatus (CollisionStatus)

```
ALGORITHM: IntegrateProjectileCollision
INPUT: projectileId, deltaTime
OUTPUT: collisionStatus

BEGIN
    collisionStatus ← InitializeCollisionStatus()

    // Get projectile from manager
    projectile ← ProjectileManager.GetProjectile(projectileId)

    IF projectile = null OR NOT projectile.isActive THEN
        collisionStatus.shouldDestroy ← true
        collisionStatus.reason ← "Projectile not active"
        RETURN collisionStatus
    END IF

    // Update projectile physics (from ProjectileSystems.md)
    environment ← GetEnvironmentData()
    projectile ← UpdateProjectilePhysics(deltaTime, projectile, environment)

    // Check if projectile expired
    IF NOT projectile.isActive THEN
        collisionStatus.shouldDestroy ← true
        collisionStatus.reason ← "Timeout or minimum speed"

        // Remove from shooter's active count
        ProjectileLimitManager(projectile.shooterId, ACTION_DESTROY_PROJECTILE, projectileId)

        RETURN collisionStatus
    END IF

    // Perform collision detection (from CollisionDetection.md)
    collisionResult ← PerformProjectileCollisionCheck(projectile)

    IF collisionResult.hasCollision THEN
        // Process hit and generate feedback
        hitFeedback ← HitDetectionAndFeedback(projectileId, collisionResult)

        collisionStatus.hadCollision ← true
        collisionStatus.shouldDestroy ← true
        collisionStatus.reason ← "Collision detected"
        collisionStatus.hitData ← hitFeedback
    ELSE
        collisionStatus.hadCollision ← false
        collisionStatus.shouldDestroy ← false
    END IF

    RETURN collisionStatus
END

SUBROUTINE: PerformProjectileCollisionCheck
INPUT: projectile
OUTPUT: collisionResult

BEGIN
    collisionResult ← InitializeCollisionResult()

    // Create collision shape for projectile
    projectileShape ← CreateSphereShape(projectile.position, projectile.radius)

    // Query spatial grid for potential collisions
    potentialCollisions ← SpatialGrid.QueryRadius(projectile.position, projectile.radius * 2.0)

    FOR EACH entity IN potentialCollisions DO
        // Skip shooter
        IF entity.id = projectile.shooterId THEN
            CONTINUE
        END IF

        // Skip recently spawned entities (grace period)
        IF entity.spawnTime + 0.1 > GetCurrentTime() THEN
            CONTINUE
        END IF

        // Check collision with entity
        entityShape ← GetEntityCollisionShape(entity)
        collision ← MobileCollisionDetection(projectileShape, entityShape, 0.0)

        IF collision.isColliding THEN
            collisionResult.hasCollision ← true
            collisionResult.hitEntity ← entity
            collisionResult.contactPoint ← collision.contactPoint
            collisionResult.contactNormal ← collision.contactNormal
            BREAK  // First collision wins
        END IF
    END FOR

    RETURN collisionResult
END
```

## Network Synchronization

### ALGORITHM: NetworkSyncCombatState
**INPUT:** playerId (string), combatState (CombatState)
**OUTPUT:** syncResult (SyncResult)

```
ALGORITHM: NetworkSyncCombatState
INPUT: playerId, combatState
OUTPUT: syncResult

CONSTANTS:
    HEALTH_SYNC_THRESHOLD = 5.0      // Sync when health changes by this amount
    PROJECTILE_SYNC_RATE = 0.1       // Sync projectiles every 100ms
    STATE_COMPRESSION_ENABLED = true  // Enable delta compression

BEGIN
    syncResult ← InitializeSyncResult()
    currentTime ← GetCurrentTime()

    IF NOT IsServerAuthority() THEN
        syncResult.success ← false
        syncResult.errorMessage ← "Only server can sync combat state"
        RETURN syncResult
    END IF

    // Prepare sync packet
    syncPacket ← CreateSyncPacket()
    syncPacket.playerId ← playerId
    syncPacket.timestamp ← currentTime
    syncPacket.sequenceNumber ← GetNextSequenceNumber()

    // Include health state if changed significantly
    healthComponent ← GetHealthComponent(playerId)
    IF healthComponent ≠ null THEN
        healthDelta ← ABS(healthComponent.currentHealth - healthComponent.lastSyncedHealth)

        IF healthDelta >= HEALTH_SYNC_THRESHOLD OR healthComponent.isDirty THEN
            syncPacket.healthUpdate ← CreateHealthUpdate()
            syncPacket.healthUpdate.currentHealth ← healthComponent.currentHealth
            syncPacket.healthUpdate.maxHealth ← healthComponent.maxHealth
            syncPacket.healthUpdate.isInvulnerable ← (currentTime < healthComponent.invulnerableUntil)
            syncPacket.healthUpdate.isRegenerating ← healthComponent.isRegenerating

            healthComponent.lastSyncedHealth ← healthComponent.currentHealth
            healthComponent.isDirty ← false

            syncResult.healthSynced ← true
        END IF
    END IF

    // Include projectile state updates
    tracker ← GetPlayerProjectileTracker(playerId)
    IF tracker ≠ null THEN
        timeSinceLastSync ← currentTime - tracker.lastSyncTime

        IF timeSinceLastSync >= PROJECTILE_SYNC_RATE THEN
            syncPacket.projectileUpdates ← Array<ProjectileUpdate>()

            FOR EACH entry IN tracker.activeProjectiles DO
                projectile ← ProjectileManager.GetProjectile(entry.id)

                IF projectile ≠ null AND projectile.isActive THEN
                    update ← CreateProjectileUpdate()
                    update.projectileId ← entry.id
                    update.position ← projectile.position
                    update.velocity ← projectile.velocity

                    // Use delta compression if enabled
                    IF STATE_COMPRESSION_ENABLED AND entry.lastSyncedState ≠ null THEN
                        update.positionDelta ← projectile.position - entry.lastSyncedState.position
                        update.velocityDelta ← projectile.velocity - entry.lastSyncedState.velocity
                        update.isCompressed ← true
                    ELSE
                        update.isCompressed ← false
                    END IF

                    syncPacket.projectileUpdates.Append(update)

                    // Update last synced state
                    entry.lastSyncedState ← CreateProjectileSnapshot(projectile)
                END IF
            END FOR

            tracker.lastSyncTime ← currentTime
            syncResult.projectilesSynced ← syncPacket.projectileUpdates.Count()
        END IF
    END IF

    // Broadcast sync packet if it has data
    IF syncPacket.healthUpdate ≠ null OR syncPacket.projectileUpdates.Count() > 0 THEN
        BroadcastToAllClients(syncPacket, CHANNEL_RELIABLE_ORDERED)
        syncResult.packetSent ← true
    END IF

    syncResult.success ← true
    RETURN syncResult
END
```

## Performance Optimization for Mobile

### ALGORITHM: OptimizeCombatSystemForMobile
**INPUT:** devicePerformance (PerformanceLevel), playerCount (integer)
**OUTPUT:** combatConfig (CombatConfiguration)

```
ALGORITHM: OptimizeCombatSystemForMobile
INPUT: devicePerformance, playerCount
OUTPUT: combatConfig

CONSTANTS:
    HIGH_END_CONFIG = {
        maxProjectilesPerPlayer: 5,
        hitEffectQuality: "high",
        damageNumbersEnabled: true,
        screenShakeEnabled: true,
        hapticEnabled: true,
        particleLimit: 100
    }
    MEDIUM_END_CONFIG = {
        maxProjectilesPerPlayer: 5,
        hitEffectQuality: "medium",
        damageNumbersEnabled: true,
        screenShakeEnabled: true,
        hapticEnabled: true,
        particleLimit: 50
    }
    LOW_END_CONFIG = {
        maxProjectilesPerPlayer: 3,
        hitEffectQuality: "low",
        damageNumbersEnabled: false,
        screenShakeEnabled: false,
        hapticEnabled: false,
        particleLimit: 20
    }

BEGIN
    combatConfig ← InitializeCombatConfig()

    // Select base configuration
    SWITCH devicePerformance
        CASE PERFORMANCE_HIGH:
            baseConfig ← HIGH_END_CONFIG
        CASE PERFORMANCE_MEDIUM:
            baseConfig ← MEDIUM_END_CONFIG
        CASE PERFORMANCE_LOW:
            baseConfig ← LOW_END_CONFIG
        DEFAULT:
            baseConfig ← MEDIUM_END_CONFIG
    END SWITCH

    // Apply base configuration
    combatConfig.maxProjectilesPerPlayer ← baseConfig.maxProjectilesPerPlayer
    combatConfig.hitEffectQuality ← baseConfig.hitEffectQuality
    combatConfig.damageNumbersEnabled ← baseConfig.damageNumbersEnabled
    combatConfig.screenShakeEnabled ← baseConfig.screenShakeEnabled
    combatConfig.hapticEnabled ← baseConfig.hapticEnabled
    combatConfig.particleLimit ← baseConfig.particleLimit

    // Adjust based on player count
    IF playerCount > 20 THEN
        // High player count - reduce effects
        combatConfig.particleLimit ← combatConfig.particleLimit * 0.5

        IF devicePerformance = PERFORMANCE_LOW THEN
            combatConfig.maxProjectilesPerPlayer ← 2
            combatConfig.damageNumbersEnabled ← false
        END IF
    END IF

    // Mobile-specific optimizations
    combatConfig.useObjectPooling ← true
    combatConfig.batchNetworkUpdates ← true
    combatConfig.predictiveCollision ← (devicePerformance ≠ PERFORMANCE_LOW)
    combatConfig.interpolationEnabled ← true
    combatConfig.lagCompensationEnabled ← true

    RETURN combatConfig
END
```

## Complexity Analysis

### Time Complexity:
- **ProjectileLimitManager**: O(1) for fire request, O(n) for cleanup where n = active projectiles
- **HealthManagementSystem**: O(1) for damage application
- **HitDetectionAndFeedback**: O(1) for feedback generation
- **IntegrateProjectileCollision**: O(k) where k = entities in collision radius
- **NetworkSyncCombatState**: O(p) where p = active projectiles per player

### Space Complexity:
- **Projectile Tracking**: O(n×p) where n = players, p = max projectiles per player
- **Health Components**: O(n) where n = total entities
- **Combat State Sync**: O(n×p) for network buffers
- **Feedback Effects**: O(e) where e = active effects

### Mobile Optimizations:
1. **Object Pooling**: Reuse projectile and effect objects
2. **Delta Compression**: Reduce network bandwidth by 60-80%
3. **Adaptive Quality**: Scale effects based on device performance
4. **Spatial Queries**: Use existing spatial grid for fast collision checks
5. **Batched Updates**: Group network updates to reduce packet count

## Data Structures

```
STRUCTURE: ProjectileTracker
    playerId: string                        // Owner player ID
    activeProjectiles: Map<string, ProjectileEntry>  // Active projectile entries
    lastSyncTime: float                     // Last network sync time

STRUCTURE: ProjectileEntry
    id: string                              // Projectile ID
    spawnTime: float                        // When projectile was created
    expiryTime: float                       // When projectile should be destroyed
    isActive: boolean                       // Whether projectile is active
    lastSyncedState: ProjectileSnapshot     // Last synced state for delta compression

STRUCTURE: HealthComponent
    entityId: string                        // Entity owner
    currentHealth: float                    // Current health value
    maxHealth: float                        // Maximum health value
    lastDamageTime: float                   // Time of last damage received
    invulnerableUntil: float                // Time until invulnerability expires
    isRegenerating: boolean                 // Whether health is regenerating
    regenStartTime: float                   // When regeneration started
    hasActiveShield: boolean                // Whether shield is active
    shield: ShieldComponent                 // Shield data
    armorValue: float                       // Armor/resistance value
    canRespawn: boolean                     // Whether entity can respawn
    respawnDelay: float                     // Delay before respawn
    lastSyncedHealth: float                 // Last synced health for network
    isDirty: boolean                        // Whether health needs sync

STRUCTURE: DamageSource
    type: DamageType                        // Type of damage
    sourceEntityId: string                  // Entity causing damage
    damageMultiplier: float                 // Damage multiplier
    deltaTime: float                        // Time delta for continuous damage

STRUCTURE: HitFeedbackResult
    success: boolean                        // Whether feedback was generated
    hitType: HitType                        // Type of entity hit
    damageDealt: float                      // Amount of damage dealt
    hitPosition: Vector3                    // World position of hit
    hitEntityId: string                     // Entity that was hit
    wasKill: boolean                        // Whether hit resulted in kill

STRUCTURE: CombatConfiguration
    maxProjectilesPerPlayer: integer        // Max active projectiles per player
    hitEffectQuality: string                // Quality level for hit effects
    damageNumbersEnabled: boolean           // Whether to show damage numbers
    screenShakeEnabled: boolean             // Whether to use screen shake
    hapticEnabled: boolean                  // Whether to use haptic feedback
    particleLimit: integer                  // Maximum active particles
    useObjectPooling: boolean               // Enable object pooling
    batchNetworkUpdates: boolean            // Batch network updates
    predictiveCollision: boolean            // Enable client prediction
    interpolationEnabled: boolean           // Enable entity interpolation
    lagCompensationEnabled: boolean         // Enable lag compensation

ENUMERATION: DamageType
    DAMAGE_ZONE = 0                         // Zone boundary damage
    DAMAGE_ASTEROID = 1                     // Asteroid collision
    DAMAGE_PLAYER_SHOT = 2                  // Player projectile
    DAMAGE_CUSTOM = 3                       // Custom damage source

ENUMERATION: HitType
    HIT_PLAYER = 0                          // Hit another player
    HIT_ASTEROID = 1                        // Hit an asteroid
    HIT_ENVIRONMENT = 2                     // Hit environment

ENUMERATION: ProjectileAction
    ACTION_REQUEST_FIRE = 0                 // Check if can fire
    ACTION_REGISTER_PROJECTILE = 1          // Register new projectile
    ACTION_DESTROY_PROJECTILE = 2           // Remove projectile
    ACTION_CLEANUP_EXPIRED = 3              // Clean up expired projectiles
    ACTION_GET_COUNT = 4                    // Get active projectile count
```

## Integration Points

### Dependencies:
1. **ProjectileSystems.md**: Uses `UpdateProjectilePhysics` for projectile movement
2. **CollisionDetection.md**: Uses `MobileCollisionDetection` and spatial grid queries
3. **Network Layer**: Requires reliable and unreliable channels for synchronization
4. **Effect System**: Integrates with particle, audio, and visual feedback systems
5. **Score System**: Reports kills and asteroid destructions for scoring

### Required Systems:
- Entity Management System
- Network Synchronization System
- Audio System
- Visual Effects System
- Input System (for haptic feedback)
- Performance Monitoring System
