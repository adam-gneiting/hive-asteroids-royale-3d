# Enhanced Power-Up System - Hive Asteroids Royale 3D

## Overview
Comprehensive power-up system with asteroid-based drops, diverse power-up types (permanent, temporary, charge-based), stacking mechanics, visual feedback, and network synchronization.

## Power-Up Type Definitions

```pseudocode
ENUMERATION: PowerUpType
    // Weapon Enhancements
    SHOT_CAP_INCREASE,         // Permanent: +1-2 max projectiles
    SHOT_SPEED_BOOST,          // Temporary: 50% faster projectiles

    // Movement Enhancements
    MOVEMENT_SPEED_BOOST,      // Temporary: 30% faster movement
    WARP_ABILITY,              // Charge-based: Teleport forward

    // Defensive Enhancements
    ONE_TIME_SHIELD,           // Single-use: Absorbs next hit
    RECHARGING_SHIELD,         // Regenerating: Absorbs hits with cooldown

    // Legacy Power-Ups (from existing system)
    SHIELD_BOOST,
    SPEED_BOOST,
    WEAPON_UPGRADE,
    HEALTH_PACK,
    RADAR_BOOST,
    MAGNET_FIELD,
    TELEPORT,
    INVULNERABILITY

ENUMERATION: PowerUpCategory
    PERMANENT,      // Lasts entire match
    TEMPORARY,      // Duration-based
    CHARGE_BASED,   // Uses remaining
    INSTANT         // Immediate effect

ENUMERATION: DropRarity
    COMMON,         // 50-60% drop chance
    UNCOMMON,       // 30-40% drop chance
    RARE,           // 10-20% drop chance
    LEGENDARY       // 1-5% drop chance

CLASS: PowerUpDefinition
    type: PowerUpType
    category: PowerUpCategory
    rarity: DropRarity
    duration: float              // For temporary (seconds)
    maxCharges: integer          // For charge-based
    stackLimit: integer          // Max stacks (0 = infinite, 1 = no stack)
    conflictsWith: Set<PowerUpType>
    visualEffect: VisualEffectType
    uiIcon: IconType
    networkSyncFrequency: float  // Hz for network updates

CLASS: ActivePowerUp
    definition: PowerUpDefinition
    activationTime: float
    remainingDuration: float     // For temporary
    remainingCharges: integer    // For charge-based
    stackCount: integer
    ownerId: PlayerId
    isActive: boolean
    cooldownRemaining: float

CLASS: PowerUpPickup
    definition: PowerUpDefinition
    position: Vector3
    velocity: Vector3
    rotation: Quaternion
    spawnTime: float
    lifetime: float
    sourceAsteroid: AsteroidId   // Dropped from which asteroid
    glowIntensity: float
    bobPhase: float              // Floating animation
```

## Power-Up Configuration Data

```pseudocode
CONFIGURATION: PowerUpDefinitions

SHOT_CAP_INCREASE:
    category: PERMANENT
    rarity: RARE
    stackLimit: 3                // Max +6 shots (3 power-ups × +2)
    visualEffect: WEAPON_GLOW_GOLD
    uiIcon: ICON_WEAPON_PLUS
    networkSyncFrequency: 0      // Sync on pickup only

    // Implementation details
    shotIncrement: +2            // Adds 2 max projectiles
    balanceNote: "Powerful but rare. Allows aggressive play."

SHOT_SPEED_BOOST:
    category: TEMPORARY
    rarity: UNCOMMON
    duration: 20.0               // 20 seconds
    stackLimit: 1                // Cannot stack multiple boosts
    conflictsWith: {WEAPON_UPGRADE}
    visualEffect: PROJECTILE_TRAIL_BLUE
    uiIcon: ICON_SPEED_ARROW
    networkSyncFrequency: 0.5    // Sync 2x per second

    // Implementation details
    speedMultiplier: 1.5         // 50% faster projectiles
    balanceNote: "Strong offensive pressure, but telegraphs position."

MOVEMENT_SPEED_BOOST:
    category: TEMPORARY
    rarity: COMMON
    duration: 15.0               // 15 seconds
    stackLimit: 1                // Cannot stack
    conflictsWith: {SPEED_BOOST}
    visualEffect: SHIP_TRAIL_CYAN
    uiIcon: ICON_MOVEMENT_BOOST
    networkSyncFrequency: 2.0    // Sync 2Hz for movement prediction

    // Implementation details
    speedMultiplier: 1.3         // 30% faster movement
    balanceNote: "Common escape/chase tool. Good for repositioning."

ONE_TIME_SHIELD:
    category: TEMPORARY
    rarity: UNCOMMON
    duration: 30.0               // Expires after 30s if not used
    stackLimit: 2                // Can have 2 shield charges
    conflictsWith: {}            // Compatible with other shields
    visualEffect: SHIELD_BUBBLE_YELLOW
    uiIcon: ICON_SHIELD_SINGLE
    networkSyncFrequency: 0      // Sync on damage event only

    // Implementation details
    hitsAbsorbed: 1              // Absorbs exactly 1 hit
    balanceNote: "Safety net for risky plays. Expires if unused."

RECHARGING_SHIELD:
    category: PERMANENT
    rarity: RARE
    stackLimit: 1                // Only one recharging shield
    conflictsWith: {SHIELD_BOOST}
    visualEffect: SHIELD_PULSE_PURPLE
    uiIcon: ICON_SHIELD_REGEN
    networkSyncFrequency: 1.0    // Sync 1Hz for shield state

    // Implementation details
    hitsAbsorbed: 1              // Absorbs 1 hit at a time
    rechargeCooldown: 5.0        // 5 seconds without damage to recharge
    balanceNote: "Rewards skillful play and damage avoidance."

WARP_ABILITY:
    category: CHARGE_BASED
    rarity: UNCOMMON
    maxCharges: 3                // 3 uses
    stackLimit: 2                // Can collect 2 power-ups (6 charges max)
    conflictsWith: {}
    visualEffect: WARP_DISTORTION
    uiIcon: ICON_WARP
    networkSyncFrequency: 0      // Sync on use only

    // Implementation details
    warpDistance: 50.0           // Units forward
    cooldownPerCharge: 2.0       // 2 seconds between uses
    invulnerabilityFrames: 0.3   // Brief i-frames during warp
    balanceNote: "High skill ceiling. Can warp into danger."
```

## Asteroid-Based Drop System

```pseudocode
ALGORITHM: OnAsteroidDestroyed
INPUT: asteroid (Asteroid), killer (Player)
OUTPUT: powerUpPickup (PowerUpPickup or null)

BEGIN
    // Calculate drop chance based on asteroid size
    dropChance ← CalculateAsteroidDropChance(asteroid)

    IF RANDOM(0, 1) > dropChance THEN
        RETURN null  // No drop
    END IF

    // Determine power-up rarity tier
    rarityRoll ← RANDOM(0, 1)
    rarity ← DetermineDropRarity(rarityRoll, asteroid.size, killer)

    // Select power-up type from rarity tier
    powerUpType ← SelectPowerUpByRarity(rarity)

    // Create power-up pickup
    pickup ← CreatePowerUpPickup(powerUpType, asteroid.position)

    // Apply physics from asteroid destruction
    ApplyDropPhysics(pickup, asteroid)

    // Broadcast drop event
    EventSystem.Broadcast(PowerUpDroppedEvent(pickup))

    // Network sync
    NetworkSync.SendPowerUpSpawned(pickup)

    RETURN pickup
END

SUBROUTINE: CalculateAsteroidDropChance
INPUT: asteroid (Asteroid)
OUTPUT: dropChance (float)

BEGIN
    baseChance ← 0.0

    // Size-based drop rates
    SWITCH asteroid.size
        CASE SMALL:
            baseChance ← 0.10  // 10% drop chance

        CASE MEDIUM:
            baseChance ← 0.25  // 25% drop chance

        CASE LARGE:
            baseChance ← 0.45  // 45% drop chance

        CASE MEGA:
            baseChance ← 0.75  // 75% drop chance
    END SWITCH

    // Game phase modifiers
    currentPhase ← GameStateMachine.GetCurrentPhase()
    SWITCH currentPhase
        CASE WARMUP:
            baseChance ← baseChance * 1.2  // More drops early game

        CASE BATTLE_ROYALE:
            baseChance ← baseChance * 1.0  // Normal rates

        CASE SUDDEN_DEATH:
            baseChance ← baseChance * 1.5  // High drop rate for intensity
    END SWITCH

    // Player count modifier (fewer players = more drops)
    aliveCount ← PlayerManager.GetAlivePlayerCount()
    IF aliveCount <= 3 THEN
        baseChance ← baseChance * 1.3
    ELSIF aliveCount <= 6 THEN
        baseChance ← baseChance * 1.1
    END IF

    RETURN MIN(0.95, baseChance)  // Cap at 95%
END

SUBROUTINE: DetermineDropRarity
INPUT: roll (float), asteroidSize (AsteroidSize), killer (Player)
OUTPUT: rarity (DropRarity)

BEGIN
    // Base rarity thresholds
    rarityThresholds ← {
        COMMON: 0.60,      // 0.00 - 0.60 = Common (60%)
        UNCOMMON: 0.85,    // 0.60 - 0.85 = Uncommon (25%)
        RARE: 0.97,        // 0.85 - 0.97 = Rare (12%)
        LEGENDARY: 1.00    // 0.97 - 1.00 = Legendary (3%)
    }

    // Adjust thresholds based on asteroid size
    IF asteroidSize == LARGE OR asteroidSize == MEGA THEN
        // Shift distribution toward rarer drops
        rarityThresholds.COMMON ← 0.50
        rarityThresholds.UNCOMMON ← 0.75
        rarityThresholds.RARE ← 0.93
    END IF

    // Player performance bonus
    IF killer.killStreak >= 5 THEN
        roll ← roll + 0.05  // Slightly better drops on kill streak
    END IF

    // Determine final rarity
    IF roll < rarityThresholds.COMMON THEN
        RETURN COMMON
    ELSIF roll < rarityThresholds.UNCOMMON THEN
        RETURN UNCOMMON
    ELSIF roll < rarityThresholds.RARE THEN
        RETURN RARE
    ELSE
        RETURN LEGENDARY
    END IF
END

SUBROUTINE: SelectPowerUpByRarity
INPUT: rarity (DropRarity)
OUTPUT: powerUpType (PowerUpType)

BEGIN
    // Define power-up pools by rarity
    powerUpPools ← {
        COMMON: [
            MOVEMENT_SPEED_BOOST,
            HEALTH_PACK,
            SPEED_BOOST,
            RADAR_BOOST
        ],
        UNCOMMON: [
            SHOT_SPEED_BOOST,
            ONE_TIME_SHIELD,
            WARP_ABILITY,
            WEAPON_UPGRADE,
            MAGNET_FIELD
        ],
        RARE: [
            SHOT_CAP_INCREASE,
            RECHARGING_SHIELD,
            SHIELD_BOOST,
            TELEPORT
        ],
        LEGENDARY: [
            INVULNERABILITY
        ]
    }

    pool ← powerUpPools[rarity]

    // Weighted random selection from pool
    weights ← CalculatePowerUpWeights(pool)

    RETURN WeightedRandomSelection(pool, weights)
END

SUBROUTINE: CalculatePowerUpWeights
INPUT: powerUpPool (List<PowerUpType>)
OUTPUT: weights (List<float>)

BEGIN
    weights ← []

    FOR EACH powerUpType IN powerUpPool DO
        baseWeight ← 1.0

        // Check current distribution
        recentDrops ← GetRecentDropsOfType(powerUpType, 60.0)  // Last 60 seconds

        // Reduce weight if recently dropped frequently
        IF recentDrops > 3 THEN
            baseWeight ← baseWeight * 0.5
        ELSIF recentDrops > 1 THEN
            baseWeight ← baseWeight * 0.75
        END IF

        // Increase weight for needed power-ups
        IF IsNeededByPlayers(powerUpType) THEN
            baseWeight ← baseWeight * 1.5
        END IF

        weights.add(baseWeight)
    END FOR

    RETURN weights
END

SUBROUTINE: ApplyDropPhysics
INPUT: pickup (PowerUpPickup), asteroid (Asteroid)

BEGIN
    // Inherit some of asteroid's momentum
    pickup.velocity ← asteroid.velocity * 0.3

    // Add random outward velocity
    randomAngle ← RANDOM(0, 2 * PI)
    randomSpeed ← RANDOM(2.0, 5.0)

    pickup.velocity.x ← pickup.velocity.x + COS(randomAngle) * randomSpeed
    pickup.velocity.y ← pickup.velocity.y + SIN(randomAngle) * randomSpeed

    // Random rotation
    pickup.rotation ← RandomQuaternion()

    // Initialize bob animation
    pickup.bobPhase ← RANDOM(0, 2 * PI)
    pickup.glowIntensity ← 1.0
END
```

## Power-Up Collection and Activation

```pseudocode
ALGORITHM: OnPowerUpCollected
INPUT: pickup (PowerUpPickup), player (Player)
OUTPUT: success (boolean)

BEGIN
    definition ← pickup.definition

    // Check if player can collect this power-up
    IF NOT CanCollectPowerUp(player, definition) THEN
        RETURN false
    END IF

    // Check for conflicts with active power-ups
    IF HasConflictingPowerUp(player, definition) THEN
        ResolveConflict(player, definition)
    END IF

    // Apply power-up based on category
    SWITCH definition.category
        CASE PERMANENT:
            ApplyPermanentPowerUp(player, definition)

        CASE TEMPORARY:
            ApplyTemporaryPowerUp(player, definition)

        CASE CHARGE_BASED:
            ApplyChargePowerUp(player, definition)

        CASE INSTANT:
            ApplyInstantPowerUp(player, definition)
    END SWITCH

    // Visual and audio feedback
    SpawnCollectionEffects(player, definition)
    PlayCollectionSound(definition)

    // UI notification
    ShowPowerUpNotification(player, definition)

    // Network synchronization
    NetworkSync.SendPowerUpCollected(player.id, definition.type)

    // Store in coordination memory
    npx claude-flow@alpha hooks notify --message "Player " + player.id + " collected " + definition.type

    RETURN true
END

SUBROUTINE: CanCollectPowerUp
INPUT: player (Player), definition (PowerUpDefinition)
OUTPUT: canCollect (boolean)

BEGIN
    // Check stack limit
    existingCount ← CountActivePowerUps(player, definition.type)

    IF existingCount >= definition.stackLimit AND definition.stackLimit > 0 THEN
        RETURN false
    END IF

    // Check if player is alive
    IF NOT player.isAlive THEN
        RETURN false
    END IF

    // Check for cooldown (if applicable)
    IF HasCollectionCooldown(player, definition.type) THEN
        RETURN false
    END IF

    RETURN true
END

SUBROUTINE: HasConflictingPowerUp
INPUT: player (Player), definition (PowerUpDefinition)
OUTPUT: hasConflict (boolean)

BEGIN
    FOR EACH activePowerUp IN player.activePowerUps DO
        IF definition.conflictsWith.contains(activePowerUp.definition.type) THEN
            RETURN true
        END IF
    END FOR

    RETURN false
END

SUBROUTINE: ResolveConflict
INPUT: player (Player), newDefinition (PowerUpDefinition)

BEGIN
    conflictingPowerUps ← []

    // Find all conflicting power-ups
    FOR EACH activePowerUp IN player.activePowerUps DO
        IF newDefinition.conflictsWith.contains(activePowerUp.definition.type) THEN
            conflictingPowerUps.add(activePowerUp)
        END IF
    END FOR

    // Remove or replace conflicting power-ups
    FOR EACH conflicting IN conflictingPowerUps DO
        // Keep the more powerful effect
        IF IsBetterPowerUp(newDefinition, conflicting.definition) THEN
            RemovePowerUp(player, conflicting)
        ELSE
            // Show feedback that collection was blocked
            ShowPowerUpBlockedFeedback(player, newDefinition)
        END IF
    END FOR
END
```

## Power-Up Effect Application

```pseudocode
SUBROUTINE: ApplyPermanentPowerUp
INPUT: player (Player), definition (PowerUpDefinition)

BEGIN
    SWITCH definition.type
        CASE SHOT_CAP_INCREASE:
            // Permanently increase max projectiles
            player.maxProjectiles ← player.maxProjectiles + 2

            // Track for UI display
            player.permanentPowerUps.add(definition.type)

            // Visual feedback on ship
            AddPermanentVisualEffect(player, WEAPON_UPGRADE_GLOW)

        CASE RECHARGING_SHIELD:
            // Add recharging shield component
            shieldComponent ← RechargingShieldComponent(
                hitsAbsorbed: 1,
                rechargeCooldown: 5.0,
                isActive: true
            )
            player.AddComponent(shieldComponent)

            // Visual shield effect
            AddPermanentVisualEffect(player, SHIELD_PULSE_PURPLE)
    END SWITCH

    // Update player stats
    player.powerUpsCollected ← player.powerUpsCollected + 1
END

SUBROUTINE: ApplyTemporaryPowerUp
INPUT: player (Player), definition (PowerUpDefinition)

BEGIN
    // Check if already active (for stacking)
    existingPowerUp ← FindActivePowerUp(player, definition.type)

    IF existingPowerUp != null AND definition.stackLimit > 1 THEN
        // Stack the power-up
        existingPowerUp.stackCount ← existingPowerUp.stackCount + 1
        existingPowerUp.remainingDuration ← definition.duration  // Reset timer

        // Update effect strength
        UpdatePowerUpStrength(player, existingPowerUp)
    ELSE
        // Create new active power-up
        activePowerUp ← ActivePowerUp(
            definition: definition,
            activationTime: GetCurrentTime(),
            remainingDuration: definition.duration,
            stackCount: 1,
            ownerId: player.id,
            isActive: true,
            cooldownRemaining: 0
        )

        player.activePowerUps.add(activePowerUp)

        // Apply effect modifiers
        SWITCH definition.type
            CASE SHOT_SPEED_BOOST:
                player.projectileSpeedMultiplier ← player.projectileSpeedMultiplier * 1.5
                AddTemporaryVisualEffect(player, PROJECTILE_TRAIL_BLUE)

            CASE MOVEMENT_SPEED_BOOST:
                player.movementSpeedMultiplier ← player.movementSpeedMultiplier * 1.3
                AddTemporaryVisualEffect(player, SHIP_TRAIL_CYAN)

            CASE ONE_TIME_SHIELD:
                shieldComponent ← OneTimeShieldComponent(
                    hitsRemaining: 1,
                    expirationTime: GetCurrentTime() + definition.duration
                )
                player.AddComponent(shieldComponent)
                AddTemporaryVisualEffect(player, SHIELD_BUBBLE_YELLOW)
        END SWITCH
    END IF
END

SUBROUTINE: ApplyChargePowerUp
INPUT: player (Player), definition (PowerUpDefinition)

BEGIN
    // Find existing charge-based power-up
    existingPowerUp ← FindActivePowerUp(player, definition.type)

    IF existingPowerUp != null THEN
        // Add charges (respecting stack limit)
        maxCharges ← definition.maxCharges * definition.stackLimit
        existingPowerUp.remainingCharges ← MIN(
            existingPowerUp.remainingCharges + definition.maxCharges,
            maxCharges
        )
    ELSE
        // Create new charge-based power-up
        activePowerUp ← ActivePowerUp(
            definition: definition,
            activationTime: GetCurrentTime(),
            remainingCharges: definition.maxCharges,
            stackCount: 1,
            ownerId: player.id,
            isActive: true,
            cooldownRemaining: 0
        )

        player.activePowerUps.add(activePowerUp)

        // Apply ability based on type
        SWITCH definition.type
            CASE WARP_ABILITY:
                // Register warp ability input handler
                RegisterWarpAbilityInput(player, activePowerUp)
                AddUIChargeIndicator(player, activePowerUp)
        END SWITCH
    END IF
END

SUBROUTINE: ApplyInstantPowerUp
INPUT: player (Player), definition (PowerUpDefinition)

BEGIN
    // Instant power-ups take effect immediately
    SWITCH definition.type
        CASE HEALTH_PACK:
            player.health ← MIN(player.maxHealth, player.health + 75)

        CASE TELEPORT:
            ExecuteTeleport(player)

        CASE MAGNET_FIELD:
            // Pull nearby power-ups and collectibles
            ExecuteMagnetEffect(player, radius: 80.0, duration: 3.0)
    END SWITCH
END
```

## Power-Up Update and Management

```pseudocode
ALGORITHM: UpdatePlayerPowerUps
INPUT: player (Player), deltaTime (float)

BEGIN
    expiredPowerUps ← []

    FOR EACH activePowerUp IN player.activePowerUps DO
        // Update duration-based power-ups
        IF activePowerUp.definition.category == TEMPORARY THEN
            activePowerUp.remainingDuration ← activePowerUp.remainingDuration - deltaTime

            // Check expiration
            IF activePowerUp.remainingDuration <= 0 THEN
                expiredPowerUps.add(activePowerUp)
            END IF

            // Update expiration warning (last 3 seconds)
            IF activePowerUp.remainingDuration <= 3.0 THEN
                UpdateExpirationWarning(player, activePowerUp)
            END IF
        END IF

        // Update cooldowns
        IF activePowerUp.cooldownRemaining > 0 THEN
            activePowerUp.cooldownRemaining ← activePowerUp.cooldownRemaining - deltaTime
        END IF

        // Update charge-based depletion
        IF activePowerUp.definition.category == CHARGE_BASED THEN
            IF activePowerUp.remainingCharges <= 0 THEN
                expiredPowerUps.add(activePowerUp)
            END IF
        END IF
    END FOR

    // Remove expired power-ups
    FOR EACH expired IN expiredPowerUps DO
        RemovePowerUp(player, expired)
    END FOR

    // Update recharging shield
    UpdateRechargingShield(player, deltaTime)

    // Update one-time shield expiration
    UpdateOneTimeShields(player, deltaTime)

    // Network sync (if needed)
    IF ShouldSyncPowerUps(player) THEN
        NetworkSync.SendPowerUpState(player)
    END IF
END

SUBROUTINE: RemovePowerUp
INPUT: player (Player), activePowerUp (ActivePowerUp)

BEGIN
    // Revert effect modifiers
    SWITCH activePowerUp.definition.type
        CASE SHOT_SPEED_BOOST:
            player.projectileSpeedMultiplier ← player.projectileSpeedMultiplier / 1.5
            RemoveVisualEffect(player, PROJECTILE_TRAIL_BLUE)

        CASE MOVEMENT_SPEED_BOOST:
            player.movementSpeedMultiplier ← player.movementSpeedMultiplier / 1.3
            RemoveVisualEffect(player, SHIP_TRAIL_CYAN)

        CASE ONE_TIME_SHIELD:
            RemoveComponent(player, OneTimeShieldComponent)
            RemoveVisualEffect(player, SHIELD_BUBBLE_YELLOW)

        CASE WARP_ABILITY:
            UnregisterWarpAbilityInput(player)
            RemoveUIChargeIndicator(player)
    END SWITCH

    // Remove from active list
    player.activePowerUps.remove(activePowerUp)

    // Show expiration feedback
    ShowPowerUpExpiredFeedback(player, activePowerUp.definition)

    // Network sync
    NetworkSync.SendPowerUpExpired(player.id, activePowerUp.definition.type)
END

SUBROUTINE: UpdateRechargingShield
INPUT: player (Player), deltaTime (float)

BEGIN
    shieldComponent ← player.GetComponent(RechargingShieldComponent)

    IF shieldComponent == null THEN
        RETURN
    END IF

    // Check if shield is down
    IF NOT shieldComponent.isActive THEN
        shieldComponent.rechargeTimer ← shieldComponent.rechargeTimer + deltaTime

        // Recharge shield after cooldown
        IF shieldComponent.rechargeTimer >= shieldComponent.rechargeCooldown THEN
            shieldComponent.isActive ← true
            shieldComponent.rechargeTimer ← 0
            shieldComponent.hitsAbsorbed ← 1

            // Visual feedback
            PlayShieldRechargeEffect(player)
            PlaySound(SHIELD_RECHARGE_SOUND)

            // Network sync
            NetworkSync.SendShieldRecharged(player.id)
        END IF
    END IF
END

SUBROUTINE: UpdateOneTimeShields
INPUT: player (Player), deltaTime (float)

BEGIN
    shieldComponents ← player.GetComponents(OneTimeShieldComponent)

    FOR EACH shield IN shieldComponents DO
        currentTime ← GetCurrentTime()

        // Check expiration
        IF currentTime >= shield.expirationTime THEN
            RemoveComponent(player, shield)
            ShowPowerUpExpiredFeedback(player, ONE_TIME_SHIELD)
        END IF
    END FOR
END
```

## Ability Usage (Warp Example)

```pseudocode
ALGORITHM: OnWarpAbilityActivated
INPUT: player (Player)
OUTPUT: success (boolean)

BEGIN
    // Find warp ability power-up
    warpPowerUp ← FindActivePowerUp(player, WARP_ABILITY)

    IF warpPowerUp == null THEN
        RETURN false
    END IF

    // Check charges and cooldown
    IF warpPowerUp.remainingCharges <= 0 THEN
        PlaySound(ABILITY_NO_CHARGES_SOUND)
        RETURN false
    END IF

    IF warpPowerUp.cooldownRemaining > 0 THEN
        PlaySound(ABILITY_ON_COOLDOWN_SOUND)
        RETURN false
    END IF

    // Calculate warp destination
    warpDirection ← player.GetForwardVector()
    warpDestination ← player.position + (warpDirection * 50.0)

    // Validate destination
    IF NOT IsValidWarpDestination(warpDestination) THEN
        // Find nearest safe destination
        warpDestination ← FindNearestSafeWarpDestination(player.position, warpDirection)

        IF warpDestination == null THEN
            PlaySound(ABILITY_BLOCKED_SOUND)
            RETURN false
        END IF
    END IF

    // Store previous position for effects
    previousPosition ← player.position

    // Execute warp
    player.position ← warpDestination
    player.velocity ← player.velocity * 0.5  // Reduce momentum slightly

    // Apply invulnerability frames
    player.AddStatusEffect(WARP_INVULNERABILITY, 0.3)

    // Consume charge
    warpPowerUp.remainingCharges ← warpPowerUp.remainingCharges - 1
    warpPowerUp.cooldownRemaining ← 2.0  // 2 second cooldown

    // Visual and audio effects
    SpawnWarpEffect(previousPosition)
    SpawnWarpEffect(warpDestination)
    PlaySound(WARP_SOUND)

    // Camera shake for intensity
    CameraShake(intensity: 0.3, duration: 0.2)

    // Network sync
    NetworkSync.SendWarpActivated(player.id, previousPosition, warpDestination)

    // Update UI
    UpdateChargeIndicator(player, warpPowerUp)

    RETURN true
END

SUBROUTINE: IsValidWarpDestination
INPUT: destination (Vector3)
OUTPUT: valid (boolean)

BEGIN
    // Check if within play area
    IF NOT IsWithinPlayArea(destination) THEN
        RETURN false
    END IF

    // Check for collision with asteroids
    nearbyAsteroids ← SpatialGrid.GetNearbyAsteroids(destination, 5.0)
    IF nearbyAsteroids.size() > 0 THEN
        RETURN false
    END IF

    // Check for collision with players
    nearbyPlayers ← SpatialGrid.GetNearbyPlayers(destination, 8.0)
    IF nearbyPlayers.size() > 0 THEN
        RETURN false
    END IF

    RETURN true
END

SUBROUTINE: FindNearestSafeWarpDestination
INPUT: startPosition (Vector3), direction (Vector3)
OUTPUT: destination (Vector3 or null)

BEGIN
    maxAttempts ← 10
    baseDistance ← 50.0

    FOR distance FROM baseDistance TO 20.0 STEP -5.0 DO
        testPosition ← startPosition + (direction * distance)

        IF IsValidWarpDestination(testPosition) THEN
            RETURN testPosition
        END IF
    END FOR

    // No safe destination found
    RETURN null
END
```

## Damage Handling with Shields

```pseudocode
ALGORITHM: OnPlayerDamaged
INPUT: player (Player), damage (float), source (DamageSource)
OUTPUT: damageTaken (float)

BEGIN
    originalDamage ← damage
    actualDamage ← damage

    // Check one-time shields first (prioritize temporary protection)
    oneTimeShields ← player.GetComponents(OneTimeShieldComponent)
    oneTimeShields.SortBy(expirationTime)  // Use oldest first

    FOR EACH shield IN oneTimeShields DO
        IF shield.hitsRemaining > 0 THEN
            // Shield absorbs hit
            shield.hitsRemaining ← shield.hitsRemaining - 1
            actualDamage ← 0

            // Visual and audio feedback
            PlayShieldAbsorbEffect(player)
            PlaySound(SHIELD_ABSORB_SOUND)

            // Remove shield if depleted
            IF shield.hitsRemaining <= 0 THEN
                RemoveComponent(player, shield)
                ShowPowerUpDepletedFeedback(player, ONE_TIME_SHIELD)
            END IF

            // Network sync
            NetworkSync.SendShieldHit(player.id, ONE_TIME_SHIELD)

            RETURN actualDamage
        END IF
    END FOR

    // Check recharging shield
    rechargingShield ← player.GetComponent(RechargingShieldComponent)

    IF rechargingShield != null AND rechargingShield.isActive THEN
        // Shield absorbs hit
        rechargingShield.isActive ← false
        rechargingShield.hitsAbsorbed ← 0
        rechargingShield.rechargeTimer ← 0
        actualDamage ← 0

        // Visual and audio feedback
        PlayShieldAbsorbEffect(player)
        PlaySound(SHIELD_ABSORB_SOUND)

        // Show recharge timer UI
        ShowShieldRechargingIndicator(player)

        // Network sync
        NetworkSync.SendShieldHit(player.id, RECHARGING_SHIELD)

        RETURN actualDamage
    END IF

    // No shields - apply damage normally
    player.health ← player.health - actualDamage

    RETURN actualDamage
END
```

## Visual Indicators and UI

```pseudocode
ALGORITHM: RenderPowerUpUI
INPUT: player (Player)

BEGIN
    uiElements ← []

    // Active power-ups panel (top-right)
    yOffset ← 10.0

    FOR EACH activePowerUp IN player.activePowerUps DO
        definition ← activePowerUp.definition

        // Create UI element
        element ← CreatePowerUpUIElement(
            icon: definition.uiIcon,
            position: Vector2(SCREEN_WIDTH - 70, yOffset)
        )

        // Add duration/charge indicator
        SWITCH definition.category
            CASE TEMPORARY:
                // Progress bar showing remaining time
                progress ← activePowerUp.remainingDuration / definition.duration
                element.AddProgressBar(progress, color: GetRarityColor(definition.rarity))

                // Numerical countdown if < 10 seconds
                IF activePowerUp.remainingDuration < 10.0 THEN
                    element.AddText(FORMAT("{0:.1f}s", activePowerUp.remainingDuration))
                END IF

            CASE CHARGE_BASED:
                // Charge counter
                element.AddText("×" + activePowerUp.remainingCharges)

                // Cooldown overlay if applicable
                IF activePowerUp.cooldownRemaining > 0 THEN
                    element.AddCooldownOverlay(activePowerUp.cooldownRemaining / 2.0)
                END IF

            CASE PERMANENT:
                // Stack counter if applicable
                IF activePowerUp.stackCount > 1 THEN
                    element.AddText("×" + activePowerUp.stackCount)
                END IF
        END SWITCH

        // Expiration warning (pulsing animation)
        IF definition.category == TEMPORARY AND activePowerUp.remainingDuration < 3.0 THEN
            element.AddPulseAnimation(frequency: 2.0)
        END IF

        uiElements.add(element)
        yOffset ← yOffset + 60.0
    END FOR

    // Shield status indicator (near health bar)
    RenderShieldIndicators(player)

    // Permanent power-up summary (small icons below health)
    RenderPermanentPowerUps(player)

    RETURN uiElements
END

SUBROUTINE: RenderShieldIndicators
INPUT: player (Player)

BEGIN
    shieldIcons ← []
    xOffset ← 10.0

    // One-time shields
    oneTimeShields ← player.GetComponents(OneTimeShieldComponent)
    FOR EACH shield IN oneTimeShields DO
        icon ← CreateShieldIcon(
            type: ONE_TIME_SHIELD,
            position: Vector2(xOffset, SCREEN_HEIGHT - 100)
        )
        shieldIcons.add(icon)
        xOffset ← xOffset + 35.0
    END FOR

    // Recharging shield
    rechargingShield ← player.GetComponent(RechargingShieldComponent)
    IF rechargingShield != null THEN
        icon ← CreateShieldIcon(
            type: RECHARGING_SHIELD,
            position: Vector2(xOffset, SCREEN_HEIGHT - 100)
        )

        // Show recharge progress if shield is down
        IF NOT rechargingShield.isActive THEN
            progress ← rechargingShield.rechargeTimer / rechargingShield.rechargeCooldown
            icon.AddProgressRing(progress)
        END IF

        shieldIcons.add(icon)
    END IF
END

SUBROUTINE: RenderPermanentPowerUps
INPUT: player (Player)

BEGIN
    xOffset ← 10.0

    FOR EACH powerUpType IN player.permanentPowerUps DO
        definition ← GetPowerUpDefinition(powerUpType)

        icon ← CreateSmallIcon(
            icon: definition.uiIcon,
            position: Vector2(xOffset, SCREEN_HEIGHT - 140),
            size: 24
        )

        // Show count for stackable permanents
        IF powerUpType == SHOT_CAP_INCREASE THEN
            count ← CountPermanentPowerUps(player, powerUpType)
            icon.AddBadge("+" + (count * 2))  // +2 shots per pickup
        END IF

        xOffset ← xOffset + 30.0
    END FOR
END
```

## Network Synchronization

```pseudocode
ALGORITHM: SyncPowerUpState
INPUT: player (Player)

BEGIN
    // Prepare power-up state packet
    statePacket ← NetworkPacket(POWERUP_STATE)
    statePacket.playerId ← player.id
    statePacket.timestamp ← GetNetworkTime()

    // Serialize active power-ups
    activePowerUps ← []

    FOR EACH powerUp IN player.activePowerUps DO
        powerUpData ← {
            type: powerUp.definition.type,
            remainingDuration: powerUp.remainingDuration,
            remainingCharges: powerUp.remainingCharges,
            stackCount: powerUp.stackCount,
            isActive: powerUp.isActive,
            cooldownRemaining: powerUp.cooldownRemaining
        }
        activePowerUps.add(powerUpData)
    END FOR

    statePacket.activePowerUps ← activePowerUps

    // Serialize shield states
    oneTimeShieldCount ← CountComponents(player, OneTimeShieldComponent)
    rechargingShield ← player.GetComponent(RechargingShieldComponent)

    statePacket.shields ← {
        oneTimeShields: oneTimeShieldCount,
        rechargingShieldActive: rechargingShield?.isActive ?? false,
        rechargingShieldCooldown: rechargingShield?.rechargeTimer ?? 0
    }

    // Serialize permanent power-ups
    statePacket.permanentPowerUps ← player.permanentPowerUps
    statePacket.maxProjectiles ← player.maxProjectiles

    // Send to all clients
    NetworkManager.BroadcastReliable(statePacket)
END

ALGORITHM: OnPowerUpStateReceived
INPUT: statePacket (NetworkPacket)

BEGIN
    player ← PlayerManager.GetPlayer(statePacket.playerId)

    IF player == null OR player.isLocalPlayer THEN
        RETURN  // Ignore for local player or invalid player
    END IF

    // Update active power-ups (reconcile differences)
    ReconcileActivePowerUps(player, statePacket.activePowerUps)

    // Update shield states
    ReconcileShieldStates(player, statePacket.shields)

    // Update permanent power-ups
    player.permanentPowerUps ← statePacket.permanentPowerUps
    player.maxProjectiles ← statePacket.maxProjectiles

    // Update visual effects
    RefreshVisualEffects(player)
END

SUBROUTINE: ReconcileActivePowerUps
INPUT: player (Player), networkPowerUps (List<PowerUpData>)

BEGIN
    // Create lookup map of network power-ups
    networkMap ← Map()
    FOR EACH data IN networkPowerUps DO
        networkMap.set(data.type, data)
    END FOR

    // Remove power-ups that no longer exist
    toRemove ← []
    FOR EACH activePowerUp IN player.activePowerUps DO
        IF NOT networkMap.has(activePowerUp.definition.type) THEN
            toRemove.add(activePowerUp)
        END IF
    END FOR

    FOR EACH powerUp IN toRemove DO
        RemovePowerUp(player, powerUp)
    END FOR

    // Add or update power-ups from network
    FOR EACH data IN networkPowerUps DO
        existingPowerUp ← FindActivePowerUp(player, data.type)

        IF existingPowerUp != null THEN
            // Update existing power-up state
            existingPowerUp.remainingDuration ← data.remainingDuration
            existingPowerUp.remainingCharges ← data.remainingCharges
            existingPowerUp.stackCount ← data.stackCount
            existingPowerUp.cooldownRemaining ← data.cooldownRemaining
        ELSE
            // Add new power-up
            definition ← GetPowerUpDefinition(data.type)
            ApplyPowerUpFromNetwork(player, definition, data)
        END IF
    END FOR
END
```

## Balance Configuration

```pseudocode
CONFIGURATION: BalanceSettings

// Power-up spawn rates per game phase
POWER_UP_DENSITY:
    WARMUP: 0.12           // Power-ups per player per minute
    BATTLE_ROYALE: 0.08    // Reduced during main phase
    SUDDEN_DEATH: 0.15     // Increased for final showdown

// Drop rate multipliers by asteroid size
ASTEROID_DROP_RATES:
    SMALL: 0.10            // 10% base chance
    MEDIUM: 0.25           // 25% base chance
    LARGE: 0.45            // 45% base chance
    MEGA: 0.75             // 75% base chance

// Rarity distribution (base percentages)
RARITY_DISTRIBUTION:
    COMMON: 60%
    UNCOMMON: 25%
    RARE: 12%
    LEGENDARY: 3%

// Stack limits and balance notes
POWER_UP_STACK_LIMITS:
    SHOT_CAP_INCREASE: 3          // Max +6 shots total
    SHOT_SPEED_BOOST: 1           // No stacking
    MOVEMENT_SPEED_BOOST: 1       // No stacking
    ONE_TIME_SHIELD: 2            // Up to 2 shield charges
    RECHARGING_SHIELD: 1          // Only one
    WARP_ABILITY: 2               // Max 6 charges (3×2)

// Effect durations and values
EFFECT_VALUES:
    SHOT_SPEED_MULTIPLIER: 1.5    // 50% increase
    MOVEMENT_SPEED_MULTIPLIER: 1.3 // 30% increase
    WARP_DISTANCE: 50.0           // Units
    WARP_COOLDOWN: 2.0            // Seconds
    SHIELD_RECHARGE_TIME: 5.0     // Seconds
    ONE_TIME_SHIELD_DURATION: 30.0 // Seconds

// Network sync frequencies
NETWORK_SYNC:
    PERMANENT_POWERUPS: 0.0       // Only on change
    TEMPORARY_POWERUPS: 0.5       // 2 Hz
    CHARGE_POWERUPS: 0.0          // Only on use
    MOVEMENT_BOOST: 2.0           // 2 Hz for prediction
    SHIELDS: 0.0                  // Only on damage event
```

## Performance Analysis

**Time Complexity:**
- Power-up update: O(p) where p = active power-ups per player
- Asteroid drop calculation: O(1) per asteroid destroyed
- Collection detection: O(n * m) where n = pickups, m = nearby players
- Network reconciliation: O(p) per player update
- UI rendering: O(p) where p = active power-ups

**Space Complexity:**
- Active power-ups per player: O(p) where p ≤ 15 max
- Power-up pickups in world: O(n) where n = total pickups
- Network state packet: O(p) per player
- UI elements: O(p) per player

**Network Bandwidth:**
- Power-up spawn: ~50 bytes (position, type, velocity)
- Power-up collection: ~20 bytes (player ID, type)
- State sync: ~10 bytes per active power-up
- Shield events: ~15 bytes per event
- Warp activation: ~40 bytes (positions, player ID)

**Optimization Notes:**
1. Use object pooling for power-up pickups
2. Spatial partitioning for efficient collection detection
3. Delta compression for network state updates
4. Client-side prediction for temporary effects
5. Event-driven shield synchronization (not polling)
6. Batch UI updates to reduce draw calls
7. Cache power-up definitions (read-only data)
8. Use bit flags for permanent power-up tracking

## Integration Notes

**Dependencies:**
- `AsteroidSystem`: Drop triggers on destruction
- `PlayerController`: Input handling for abilities
- `NetworkManager`: State synchronization
- `EffectSystem`: Visual feedback
- `AudioSystem`: Sound effects
- `UISystem`: Power-up indicators
- `SpatialGrid`: Collection detection
- `GameStateMachine`: Phase-based balancing

**Balance Considerations:**
1. **Shot Cap Increase**: Most impactful permanent upgrade. Rare drop rate balances power.
2. **Shot Speed Boost**: Strong pressure tool but reveals position. No stacking prevents dominance.
3. **Movement Speed**: Common enough to promote active gameplay, short duration prevents abuse.
4. **One-Time Shield**: Safety net for risky plays. Stacking (×2) rewards collection but limited.
5. **Recharging Shield**: Rewards skillful damage avoidance. 5s recharge encourages hit-and-run.
6. **Warp Ability**: High skill ceiling. Can escape or engage. Cooldown prevents spam.

**Playtesting Metrics to Monitor:**
- Average power-ups collected per match
- Win rate correlation with specific power-ups
- Power-up availability vs. player density
- Shield usage patterns (one-time vs. recharging)
- Warp ability success rate and usage contexts
- Drop distribution by asteroid size and rarity
