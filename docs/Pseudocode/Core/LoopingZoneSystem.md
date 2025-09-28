# Looping Zone System Pseudocode
## Hive Asteroids Royale 3D - SPARC Methodology

### Document Information
- **Version**: 2.0.0
- **Date**: 2025-09-28
- **Author**: SPARC Pseudocode Agent
- **Status**: Updated Zone Mechanics Specification

## 1. Core Zone System Architecture

### 1.1 Enhanced 3D Looping Zone Controller

```
ALGORITHM: Enhanced3DLoopingZoneController
INPUT: none
OUTPUT: 3D zone state management with barriers

CONSTANTS:
    WARP_THRESHOLD_DISTANCE = 5.0          // Distance from boundary to trigger warp
    WARP_OFFSET = 10.0                     // Offset from opposite boundary after warp
    SHRINKING_GRACE_PERIOD = 3.0           // Seconds before damage begins during shrink
    MAX_WARP_COOLDOWN = 0.5                // Prevent rapid consecutive warps
    BARRIER_COUNTDOWN_DURATION = 10.0      // Warning countdown before barriers activate
    BARRIER_DAMAGE_PER_SECOND = 25.0       // Damage from barrier collision
    BARRIER_REBOUND_FORCE = 100.0          // Physics rebound force magnitude
    MIN_BARRIER_IMPACT_VELOCITY = 2.0      // Minimum velocity for barrier damage

DATA STRUCTURES:
    ZoneState: ENUM {STATIC, COUNTDOWN, SHRINKING, TRANSITIONING}
    BarrierState: ENUM {DISABLED, COUNTDOWN, ACTIVE}

    WarpPortal: STRUCT {
        position: Vector3,
        normal: Vector3,
        oppositePortal: WarpPortal,
        isActive: Boolean,
        portalType: PortalType  // X_AXIS, Y_AXIS, Z_AXIS
    }

    PortalType: ENUM {X_AXIS, Y_AXIS, Z_AXIS}

    BarrierWall: STRUCT {
        position: Vector3,
        normal: Vector3,
        size: Vector3,
        barrierState: BarrierState,
        countdownStartTime: Float,
        visualEffect: VisualEffect,
        collisionMesh: CollisionMesh
    }

GLOBAL VARIABLES:
    currentState: ZoneState = STATIC
    currentRadius: Float = INITIAL_RADIUS
    currentHeight: Float = INITIAL_HEIGHT
    zoneCenter: Vector3 = (0, 0, 0)
    warpPortals: Array<WarpPortal>[6]      // North, South, East, West, Top, Bottom
    barrierWalls: Array<BarrierWall>[6]    // Corresponding barrier walls
    shrinkStartTime: Float = 0
    countdownStartTime: Float = 0
    lastWarpTimes: Map<PlayerID, Float>
    playersInTransition: Set<PlayerID>
    barrierCollisionHistory: Map<PlayerID, Array<CollisionData>>

BEGIN Enhanced3DLoopingZoneController
    CALL Initialize3DWarpPortals()
    CALL InitializeBarrierWalls()

    WHILE gameActive DO
        CALL UpdateZoneState()
        CALL CheckPlayerPositions()
        CALL UpdateBarrierStates()
        CALL ProcessBarrierCollisions()
        CALL UpdateVisualEffects()

        SWITCH currentState
            CASE COUNTDOWN:
                CALL ProcessCountdownPhase()
            CASE SHRINKING:
                CALL ProcessShrinkingPhase()
        END SWITCH

        WAIT FOR next frame
    END WHILE
END

SUBROUTINE: Initialize3DWarpPortals()
BEGIN
    // Create six boundary portals for true 3D looping
    warpPortals[0] = Create3DPortal((0, 0, currentRadius), (0, 0, -1), Z_AXIS)      // North
    warpPortals[1] = Create3DPortal((0, 0, -currentRadius), (0, 0, 1), Z_AXIS)     // South
    warpPortals[2] = Create3DPortal((currentRadius, 0, 0), (-1, 0, 0), X_AXIS)      // East
    warpPortals[3] = Create3DPortal((-currentRadius, 0, 0), (1, 0, 0), X_AXIS)     // West
    warpPortals[4] = Create3DPortal((0, currentHeight, 0), (0, -1, 0), Y_AXIS)      // Top
    warpPortals[5] = Create3DPortal((0, -currentHeight, 0), (0, 1, 0), Y_AXIS)     // Bottom

    // Link opposite portals for seamless 3D transitions
    warpPortals[0].oppositePortal = warpPortals[1]  // North <-> South
    warpPortals[1].oppositePortal = warpPortals[0]  // South <-> North
    warpPortals[2].oppositePortal = warpPortals[3]  // East <-> West
    warpPortals[3].oppositePortal = warpPortals[2]  // West <-> East
    warpPortals[4].oppositePortal = warpPortals[5]  // Top <-> Bottom
    warpPortals[5].oppositePortal = warpPortals[4]  // Bottom <-> Top

    FOR EACH portal IN warpPortals DO
        portal.isActive = TRUE
    END FOR
END

SUBROUTINE: InitializeBarrierWalls()
BEGIN
    // Create corresponding barrier walls for each portal
    FOR i = 0 TO 5 DO
        portal = warpPortals[i]
        barrierWalls[i] = CreateBarrierWall(
            portal.position,
            portal.normal,
            CalculateBarrierSize(portal.portalType),
            DISABLED
        )
    END FOR
END
```

### 1.2 Boundary Detection and Warp Logic

```
ALGORITHM: CheckPlayerPositions
INPUT: none
OUTPUT: warp events triggered as needed

BEGIN
    FOR EACH player IN activePlayers DO
        distanceFromCenter = Distance(player.position, zoneCenter)

        IF distanceFromCenter > (currentRadius - WARP_THRESHOLD_DISTANCE) THEN
            IF currentState = STATIC THEN
                CALL ProcessWarpEvent(player)
            ELSE IF currentState = SHRINKING THEN
                CALL ProcessShrinkingDamage(player, distanceFromCenter)
            END IF
        END IF
    END FOR
END

ALGORITHM: Process3DWarpEvent
INPUT: player (Player object)
OUTPUT: 3D warp transition executed or denied

BEGIN
    currentTime = GetCurrentTime()

    // Check if barriers are blocking portals
    IF AnyBarrierIsActive() THEN
        RETURN  // No warping during active barrier phase
    END IF

    // Check warp cooldown
    IF lastWarpTimes.contains(player.id) THEN
        IF currentTime - lastWarpTimes[player.id] < MAX_WARP_COOLDOWN THEN
            RETURN  // Skip warp due to cooldown
        END IF
    END IF

    // Find closest active portal in 3D space
    closestPortal = NULL
    minDistance = INFINITY
    portalAxis = NULL

    FOR EACH portal IN warpPortals DO
        IF portal.isActive AND NOT IsPortalBlocked(portal) THEN
            distance = Distance(player.position, portal.position)
            IF distance < minDistance THEN
                minDistance = distance
                closestPortal = portal
                portalAxis = portal.portalType
            END IF
        END IF
    END FOR

    IF closestPortal != NULL THEN
        CALL Execute3DWarpTransition(player, closestPortal, portalAxis)
        lastWarpTimes[player.id] = currentTime
    END IF
END

ALGORITHM: Execute3DWarpTransition
INPUT: player (Player object), sourcePortal (WarpPortal), portalAxis (PortalType)
OUTPUT: player warped to opposite boundary in 3D space

PRECONDITIONS:
    - sourcePortal.isActive = TRUE
    - sourcePortal.oppositePortal != NULL
    - player not in playersInTransition
    - no barriers blocking portal access

BEGIN
    playersInTransition.add(player.id)

    // Calculate 3D warp destination with axis-specific logic
    oppositePortal = sourcePortal.oppositePortal
    warpDirection = oppositePortal.normal * WARP_OFFSET
    destinationPosition = oppositePortal.position + warpDirection

    // Preserve momentum in 3D space with axis transformation
    preservedVelocity = Transform3DVelocity(player.velocity, sourcePortal, oppositePortal)
    preservedAngularVelocity = Transform3DAngularVelocity(player.angularVelocity, portalAxis)

    // Trigger enhanced 3D warp effects
    CALL Trigger3DWarpEffects(player.position, destinationPosition, portalAxis)

    // Execute seamless 3D position translation
    player.position = destinationPosition
    player.velocity = preservedVelocity
    player.angularVelocity = preservedAngularVelocity

    // Adjust player orientation for 3D transition
    newOrientation = Calculate3DOrientationTransform(player.orientation, portalAxis)
    player.orientation = newOrientation

    // Network synchronization with 3D data
    CALL Broadcast3DWarpEvent(player.id, destinationPosition, preservedVelocity, newOrientation)

    // Enhanced visual feedback for 3D transitions
    CALL Show3DWarpTransitionEffect(player, portalAxis)

    // Remove from transition tracking after brief delay
    SCHEDULE RemoveFromTransition(player.id) IN 0.1 SECONDS
END

SUBROUTINE: RemoveFromTransition
INPUT: playerID (String)
BEGIN
    playersInTransition.remove(playerID)
END
```

### 1.3 Enhanced Barrier and Shrinking System

```
ALGORITHM: StartBarrierCountdownPhase
INPUT: newRadius (Float), newHeight (Float), shrinkDuration (Float), newCenter (Vector3)
OUTPUT: zone begins countdown with barrier warnings

BEGIN
    currentState = COUNTDOWN
    countdownStartTime = GetCurrentTime()
    targetRadius = newRadius
    targetHeight = newHeight
    targetCenter = newCenter
    shrinkDuration = shrinkDuration

    // Start barrier countdown (portals still active)
    FOR EACH barrier IN barrierWalls DO
        barrier.barrierState = COUNTDOWN
        barrier.countdownStartTime = countdownStartTime
        CALL ShowBarrierCountdownEffect(barrier)
    END FOR

    // Visual and audio warning effects
    CALL TriggerBarrierCountdownWarning()
    CALL ShowCountdownUI(BARRIER_COUNTDOWN_DURATION)

    // Notify all players of impending barrier activation
    CALL BroadcastBarrierCountdownEvent(BARRIER_COUNTDOWN_DURATION)

    SCHEDULE ActivateBarriersAndStartShrinking() IN BARRIER_COUNTDOWN_DURATION SECONDS
END

ALGORITHM: ActivateBarriersAndStartShrinking
INPUT: none
OUTPUT: barriers activated, portals disabled, shrinking begins

BEGIN
    currentState = SHRINKING
    shrinkStartTime = GetCurrentTime()

    // Activate all barriers - block portal access
    FOR EACH barrier IN barrierWalls DO
        barrier.barrierState = ACTIVE
        CALL ActivateBarrierCollision(barrier)
        CALL ShowActiveBarrierEffect(barrier)
    END FOR

    // Disable warp portals during shrinking
    FOR EACH portal IN warpPortals DO
        portal.isActive = FALSE
    END FOR

    // Enhanced visual warning effects
    CALL TriggerShrinkingWarning()
    CALL ShowShrinkingUI(shrinkDuration)

    // Notify all players
    CALL BroadcastShrinkingEvent(targetRadius, targetHeight, shrinkDuration, targetCenter)

    SCHEDULE CompleteShrinkingPhase() IN shrinkDuration SECONDS
END

ALGORITHM: ProcessShrinkingPhase
INPUT: none
OUTPUT: 3D zone dimensions interpolated, damage applied to players outside

BEGIN
    currentTime = GetCurrentTime()
    elapsedTime = currentTime - shrinkStartTime
    shrinkProgress = elapsedTime / shrinkDuration

    // Interpolate 3D zone properties
    currentRadius = Lerp(initialRadius, targetRadius, shrinkProgress)
    currentHeight = Lerp(initialHeight, targetHeight, shrinkProgress)
    zoneCenter = Lerp(initialCenter, targetCenter, shrinkProgress)

    // Update 3D portal and barrier positions
    CALL Update3DPortalPositions()
    CALL Update3DBarrierPositions()

    // Check for players outside 3D safe zone
    FOR EACH player IN activePlayers DO
        distance3D = Calculate3DDistanceFromZone(player.position, zoneCenter, currentRadius, currentHeight)

        IF distance3D > 0 THEN  // Player is outside safe zone
            IF elapsedTime > SHRINKING_GRACE_PERIOD THEN
                CALL ApplyShrinkingDamage(player, distance3D)
            END IF
        END IF
    END FOR
END

ALGORITHM: ProcessCountdownPhase
INPUT: none
OUTPUT: countdown effects updated, barriers prepared for activation

BEGIN
    currentTime = GetCurrentTime()
    elapsedTime = currentTime - countdownStartTime
    countdownProgress = elapsedTime / BARRIER_COUNTDOWN_DURATION
    remainingTime = BARRIER_COUNTDOWN_DURATION - elapsedTime

    // Update countdown visual effects
    FOR EACH barrier IN barrierWalls DO
        intensity = CalculatePulseIntensity(countdownProgress)
        CALL UpdateBarrierCountdownEffect(barrier, intensity, remainingTime)
    END FOR

    // Update countdown UI
    CALL UpdateCountdownUI(remainingTime)

    // Play warning sounds at intervals
    IF ShouldPlayWarningSound(remainingTime) THEN
        CALL PlayBarrierWarningSound(remainingTime)
    END IF
END

ALGORITHM: ApplyShrinkingDamage
INPUT: player (Player object), distanceFromCenter (Float)
OUTPUT: damage applied based on distance outside zone

CONSTANTS:
    BASE_DAMAGE_PER_SECOND = 10.0
    DISTANCE_DAMAGE_MULTIPLIER = 0.5

BEGIN
    excessDistance = distanceFromCenter - currentRadius
    damageMultiplier = 1.0 + (excessDistance * DISTANCE_DAMAGE_MULTIPLIER)
    damageAmount = BASE_DAMAGE_PER_SECOND * damageMultiplier * deltaTime

    // Create damage info
    damageInfo = DamageInfo {
        damage: damageAmount,
        source: ZONE_DAMAGE,
        position: player.position,
        direction: Normalize(zoneCenter - player.position),
        type: ENVIRONMENTAL,
        ignoreArmor: TRUE,
        ignoreShields: FALSE
    }

    CALL player.TakeDamage(damageInfo)
    CALL ShowZoneDamageEffect(player.position)
END

ALGORITHM: CompleteShrinkingPhase
INPUT: none
OUTPUT: zone returns to static state with updated 3D parameters

BEGIN
    currentState = STATIC
    initialRadius = targetRadius
    initialHeight = targetHeight
    initialCenter = targetCenter

    // Deactivate all barriers
    FOR EACH barrier IN barrierWalls DO
        barrier.barrierState = DISABLED
        CALL DeactivateBarrierCollision(barrier)
        CALL HideBarrierEffect(barrier)
    END FOR

    // Reactivate warp portals with new 3D positions
    CALL Update3DPortalPositions()
    FOR EACH portal IN warpPortals DO
        portal.isActive = TRUE
    END FOR

    CALL TriggerShrinkingComplete()
    CALL HideCountdownUI()
END

SUBROUTINE: Update3DPortalPositions()
BEGIN
    warpPortals[0].position = zoneCenter + (0, 0, currentRadius)      // North
    warpPortals[1].position = zoneCenter + (0, 0, -currentRadius)     // South
    warpPortals[2].position = zoneCenter + (currentRadius, 0, 0)      // East
    warpPortals[3].position = zoneCenter + (-currentRadius, 0, 0)     // West
    warpPortals[4].position = zoneCenter + (0, currentHeight, 0)      // Top
    warpPortals[5].position = zoneCenter + (0, -currentHeight, 0)     // Bottom
END

SUBROUTINE: Update3DBarrierPositions()
BEGIN
    FOR i = 0 TO 5 DO
        barrierWalls[i].position = warpPortals[i].position
        barrierWalls[i].size = CalculateBarrierSize(warpPortals[i].portalType)
    END FOR
END

## 1.4 Barrier Collision and Physics System

```
ALGORITHM: ProcessBarrierCollisions
INPUT: none
OUTPUT: barrier collisions detected and resolved

BEGIN
    FOR EACH player IN activePlayers DO
        FOR EACH barrier IN barrierWalls DO
            IF barrier.barrierState = ACTIVE THEN
                collision = CheckBarrierCollision(player, barrier)
                IF collision.hasCollision THEN
                    CALL ResolveBarrierCollision(player, barrier, collision)
                END IF
            END IF
        END FOR
    END FOR
END

ALGORITHM: CheckBarrierCollision
INPUT: player (Player object), barrier (BarrierWall)
OUTPUT: collision data with impact details

DATA STRUCTURES:
    CollisionData: STRUCT {
        hasCollision: Boolean,
        impactPoint: Vector3,
        impactNormal: Vector3,
        impactVelocity: Float,
        penetrationDepth: Float,
        collisionTime: Float
    }

BEGIN
    playerPosition = player.position
    playerVelocity = player.velocity
    playerRadius = player.colliderRadius

    // Check if player is intersecting with barrier plane
    distanceToPlane = CalculateDistanceToPlane(playerPosition, barrier.position, barrier.normal)

    IF Abs(distanceToPlane) <= playerRadius THEN
        // Calculate impact details
        impactPoint = ProjectPointOntoPlane(playerPosition, barrier.position, barrier.normal)
        impactNormal = barrier.normal
        impactVelocity = DotProduct(playerVelocity, barrier.normal)
        penetrationDepth = playerRadius - Abs(distanceToPlane)

        // Only process if moving toward barrier
        IF impactVelocity < -MIN_BARRIER_IMPACT_VELOCITY THEN
            RETURN CollisionData {
                hasCollision: TRUE,
                impactPoint: impactPoint,
                impactNormal: impactNormal,
                impactVelocity: Abs(impactVelocity),
                penetrationDepth: penetrationDepth,
                collisionTime: GetCurrentTime()
            }
        END IF
    END IF

    RETURN CollisionData { hasCollision: FALSE }
END

ALGORITHM: ResolveBarrierCollision
INPUT: player (Player object), barrier (BarrierWall), collision (CollisionData)
OUTPUT: physics rebound applied, damage dealt

BEGIN
    // Calculate rebound force based on impact velocity
    rebound = collision.impactNormal * BARRIER_REBOUND_FORCE * collision.impactVelocity

    // Apply physics rebound
    player.velocity = CalculateReflectedVelocity(player.velocity, collision.impactNormal)
    player.velocity = player.velocity + (rebound * Time.deltaTime)

    // Push player out of barrier
    correctionVector = collision.impactNormal * collision.penetrationDepth
    player.position = player.position + correctionVector

    // Calculate and apply damage
    velocityDamageMultiplier = Clamp(collision.impactVelocity / 20.0, 0.5, 3.0)
    damageAmount = BARRIER_DAMAGE_PER_SECOND * velocityDamageMultiplier * Time.deltaTime

    damageInfo = DamageInfo {
        damage: damageAmount,
        source: BARRIER_COLLISION,
        position: collision.impactPoint,
        direction: collision.impactNormal,
        type: PHYSICAL,
        ignoreArmor: FALSE,
        ignoreShields: TRUE
    }

    CALL player.TakeDamage(damageInfo)

    // Visual and audio feedback
    CALL ShowBarrierCollisionEffect(collision.impactPoint, collision.impactNormal, collision.impactVelocity)
    CALL PlayBarrierCollisionSound(collision.impactPoint, collision.impactVelocity)

    // Track collision history
    CALL RecordBarrierCollision(player.id, collision)
END

ALGORITHM: CalculateReflectedVelocity
INPUT: velocity (Vector3), surfaceNormal (Vector3)
OUTPUT: reflected velocity vector

BEGIN
    // Perfect elastic collision reflection
    normalComponent = DotProduct(velocity, surfaceNormal) * surfaceNormal
    tangentialComponent = velocity - normalComponent

    // Reflect normal component, preserve tangential
    reflectedVelocity = tangentialComponent - normalComponent

    // Apply energy loss factor for realistic physics
    energyRetention = 0.8  // 20% energy loss on collision
    reflectedVelocity = reflectedVelocity * energyRetention

    RETURN reflectedVelocity
END

ALGORITHM: Calculate3DDistanceFromZone
INPUT: position (Vector3), center (Vector3), radius (Float), height (Float)
OUTPUT: distance outside 3D safe zone (0 if inside)

BEGIN
    // Calculate horizontal distance from center
    horizontalOffset = Vector2(position.x - center.x, position.z - center.z)
    horizontalDistance = Length(horizontalOffset)

    // Calculate vertical distance from center
    verticalDistance = Abs(position.y - center.y)

    // Check if outside cylindrical safe zone
    horizontalExcess = Max(0, horizontalDistance - radius)
    verticalExcess = Max(0, verticalDistance - height)

    // Return 3D distance outside safe zone
    IF horizontalExcess > 0 OR verticalExcess > 0 THEN
        RETURN Sqrt(horizontalExcess^2 + verticalExcess^2)
    ELSE
        RETURN 0
    END IF
END
## 1.5 3D Momentum Transformation System

```
ALGORITHM: Transform3DVelocity
INPUT: velocity (Vector3), sourcePortal (WarpPortal), destinationPortal (WarpPortal)
OUTPUT: transformed velocity for seamless 3D transition

BEGIN
    SWITCH sourcePortal.portalType
        CASE X_AXIS:  // East-West portals
            transformedVelocity = Vector3(-velocity.x, velocity.y, velocity.z)
        CASE Y_AXIS:  // Top-Bottom portals
            transformedVelocity = Vector3(velocity.x, -velocity.y, velocity.z)
        CASE Z_AXIS:  // North-South portals
            transformedVelocity = Vector3(velocity.x, velocity.y, -velocity.z)
        DEFAULT:
            transformedVelocity = velocity
    END SWITCH

    RETURN transformedVelocity
END

ALGORITHM: Transform3DAngularVelocity
INPUT: angularVelocity (Vector3), portalAxis (PortalType)
OUTPUT: transformed angular velocity preserving rotation feel

BEGIN
    SWITCH portalAxis
        CASE X_AXIS:  // East-West portals - flip X rotation
            RETURN Vector3(-angularVelocity.x, angularVelocity.y, angularVelocity.z)
        CASE Y_AXIS:  // Top-Bottom portals - flip Y rotation
            RETURN Vector3(angularVelocity.x, -angularVelocity.y, angularVelocity.z)
        CASE Z_AXIS:  // North-South portals - flip Z rotation
            RETURN Vector3(angularVelocity.x, angularVelocity.y, -angularVelocity.z)
        DEFAULT:
            RETURN angularVelocity
    END SWITCH
END

ALGORITHM: Calculate3DOrientationTransform
INPUT: orientation (Quaternion), portalAxis (PortalType)
OUTPUT: transformed orientation for seamless view transition

BEGIN
    SWITCH portalAxis
        CASE X_AXIS:  // East-West portals - 180° Y rotation
            rotationAdjustment = QuaternionFromAxisAngle(Vector3.UP, 180.0)
        CASE Y_AXIS:  // Top-Bottom portals - 180° Z rotation
            rotationAdjustment = QuaternionFromAxisAngle(Vector3.FORWARD, 180.0)
        CASE Z_AXIS:  // North-South portals - 180° Y rotation
            rotationAdjustment = QuaternionFromAxisAngle(Vector3.UP, 180.0)
        DEFAULT:
            rotationAdjustment = QuaternionIdentity()
    END SWITCH

    RETURN orientation * rotationAdjustment
END
```

## 1.6 Visual Warning and Feedback System

```
ALGORITHM: ShowBarrierCountdownEffect
INPUT: barrier (BarrierWall)
OUTPUT: countdown visual effect displayed

BEGIN
    // Create pulsing barrier outline
    outlineEffect = CreateBarrierOutline(barrier.position, barrier.size)
    outlineEffect.color = COUNTDOWN_BARRIER_COLOR  // Orange/Yellow
    outlineEffect.opacity = 0.6

    // Add pulsing animation
    pulseAnimation = CreatePulseAnimation(0.5, 2.0)  // 0.5-2.0 scale
    outlineEffect.animation = pulseAnimation

    // Warning text overlay
    warningText = CreateWorldSpaceText("BARRIER ACTIVATING", barrier.position)
    warningText.color = WARNING_TEXT_COLOR
    warningText.scale = CalculateTextScale(barrier.size)

    // Particle warning effects
    warningParticles = CreateWarningParticles(barrier.position, barrier.normal)
    warningParticles.emissionRate = COUNTDOWN_PARTICLE_RATE

    barrier.visualEffect = CombineEffects(outlineEffect, warningText, warningParticles)
END

ALGORITHM: ShowActiveBarrierEffect
INPUT: barrier (BarrierWall)
OUTPUT: active barrier visual effect displayed

BEGIN
    // Solid barrier wall effect
    wallEffect = CreateBarrierWall(barrier.position, barrier.size, barrier.normal)
    wallEffect.color = ACTIVE_BARRIER_COLOR  // Red
    wallEffect.opacity = 0.8
    wallEffect.material = BARRIER_MATERIAL  // Energy/force field material

    // Electric/energy effects
    energyEffect = CreateEnergyField(barrier.position, barrier.size)
    energyEffect.intensity = ACTIVE_BARRIER_INTENSITY
    energyEffect.animation = ENERGY_FLOW_ANIMATION

    // Audio effect
    barrierHum = CreateLoopingAudio(BARRIER_HUM_SOUND, barrier.position)
    barrierHum.volume = BARRIER_AUDIO_VOLUME

    barrier.visualEffect = CombineEffects(wallEffect, energyEffect)
    barrier.audioEffect = barrierHum
END

ALGORITHM: UpdateBarrierCountdownEffect
INPUT: barrier (BarrierWall), intensity (Float), remainingTime (Float)
OUTPUT: countdown effect updated with current state

BEGIN
    // Increase pulse rate as countdown progresses
    pulseRate = Lerp(1.0, 5.0, 1.0 - (remainingTime / BARRIER_COUNTDOWN_DURATION))

    // Change color from orange to red
    countdownProgress = 1.0 - (remainingTime / BARRIER_COUNTDOWN_DURATION)
    currentColor = LerpColor(WARNING_COLOR, DANGER_COLOR, countdownProgress)

    // Update visual effects
    barrier.visualEffect.SetPulseRate(pulseRate)
    barrier.visualEffect.SetColor(currentColor)
    barrier.visualEffect.SetIntensity(intensity)

    // Update countdown timer display
    timeText = FormatTime(remainingTime)
    barrier.visualEffect.SetCountdownText(timeText)

    // Flash effect in final seconds
    IF remainingTime <= 3.0 THEN
        flashEffect = CreateFlashEffect(currentColor, 0.2)  // 200ms flash
        barrier.visualEffect.AddFlashEffect(flashEffect)
    END IF
END

ALGORITHM: ShowBarrierCollisionEffect
INPUT: impactPoint (Vector3), impactNormal (Vector3), impactVelocity (Float)
OUTPUT: collision visual and particle effects

BEGIN
    // Impact particle burst
    impactParticles = CreateImpactParticles(impactPoint, impactNormal)
    impactParticles.velocity = impactVelocity * IMPACT_PARTICLE_VELOCITY_MULTIPLIER
    impactParticles.count = CalculateParticleCount(impactVelocity)

    // Screen shake for impact
    shakeIntensity = Clamp(impactVelocity / 50.0, 0.1, 1.0)
    CALL TriggerScreenShake(shakeIntensity, 0.3)  // 300ms shake

    // Damage indicator
    damageUI = CreateDamageIndicator(impactPoint, "BARRIER IMPACT")
    damageUI.color = BARRIER_DAMAGE_COLOR
    damageUI.animation = DAMAGE_POPUP_ANIMATION

    // Electric arc effect
    electricArc = CreateElectricArc(impactPoint, impactNormal)
    electricArc.duration = 0.5
    electricArc.intensity = impactVelocity / 30.0

    SCHEDULE DestroyEffect(impactParticles) IN 2.0 SECONDS
    SCHEDULE DestroyEffect(electricArc) IN 0.5 SECONDS
    SCHEDULE DestroyEffect(damageUI) IN 1.5 SECONDS
END

ALGORITHM: Trigger3DWarpEffects
INPUT: sourcePos (Vector3), destPos (Vector3), portalAxis (PortalType)
OUTPUT: enhanced 3D warp visual effects

BEGIN
    // Create 3D portal ring effects
    sourceRing = Create3DPortalRing(sourcePos, portalAxis)
    destRing = Create3DPortalRing(destPos, portalAxis)

    // Axis-specific effects
    SWITCH portalAxis
        CASE X_AXIS:
            tunnelColor = HORIZONTAL_WARP_COLOR  // Blue
            particleDirection = Vector3.RIGHT
        CASE Y_AXIS:
            tunnelColor = VERTICAL_WARP_COLOR    // Green
            particleDirection = Vector3.UP
        CASE Z_AXIS:
            tunnelColor = DEPTH_WARP_COLOR       // Purple
            particleDirection = Vector3.FORWARD
    END SWITCH

    // 3D warp tunnel effect
    warpTunnel = Create3DWarpTunnel(sourcePos, destPos, tunnelColor)
    warpTunnel.axis = portalAxis
    warpTunnel.particleFlow = particleDirection

    // Enhanced audio with 3D spatial effects
    CALL Play3DAudio(WARP_SOUND_ENTRY, sourcePos, portalAxis)
    CALL Play3DAudio(WARP_SOUND_EXIT, destPos, portalAxis)

    // Screen distortion for player
    distortionEffect = Create3DWarpDistortion(portalAxis)
    CALL TriggerScreenEffect(distortionEffect)

    SCHEDULE DestroyWarpEffects(sourceRing, destRing, warpTunnel) IN WARP_EFFECT_DURATION
END

ALGORITHM: CalculateBarrierSize
INPUT: portalType (PortalType)
OUTPUT: barrier dimensions for portal type

BEGIN
    SWITCH portalType
        CASE X_AXIS:  // East-West barriers
            RETURN Vector3(BARRIER_THICKNESS, currentHeight * 2, currentRadius * 2)
        CASE Y_AXIS:  // Top-Bottom barriers
            RETURN Vector3(currentRadius * 2, BARRIER_THICKNESS, currentRadius * 2)
        CASE Z_AXIS:  // North-South barriers
            RETURN Vector3(currentRadius * 2, currentHeight * 2, BARRIER_THICKNESS)
        DEFAULT:
            RETURN Vector3(10, 10, 10)  // Default size
    END SWITCH
END
```

## 2. Enhanced Network Synchronization System

### 2.1 Warp Event Synchronization

```
ALGORITHM: BroadcastWarpEvent
INPUT: playerID (String), newPosition (Vector3), velocity (Vector3)
OUTPUT: network message sent to all clients

DATA STRUCTURES:
    WarpEventMessage: STRUCT {
        playerID: String,
        sourcePosition: Vector3,
        destinationPosition: Vector3,
        velocity: Vector3,
        angularVelocity: Vector3,
        timestamp: Long,
        sequenceNumber: Integer
    }

BEGIN
    message = WarpEventMessage {
        playerID: playerID,
        sourcePosition: player.previousPosition,
        destinationPosition: newPosition,
        velocity: velocity,
        angularVelocity: player.angularVelocity,
        timestamp: GetNetworkTime(),
        sequenceNumber: GetNextSequenceNumber()
    }

    // Send to all clients except the warping player
    FOR EACH client IN connectedClients DO
        IF client.playerID != playerID THEN
            CALL SendReliableMessage(client, WARP_EVENT, message)
        END IF
    END FOR

    // Store for lag compensation
    CALL StoreWarpEventForLagCompensation(message)
END

ALGORITHM: HandleWarpEventMessage
INPUT: message (WarpEventMessage), senderClient (Client)
OUTPUT: player position synchronized across network

BEGIN
    // Validate message authenticity and sequence
    IF NOT ValidateWarpMessage(message, senderClient) THEN
        RETURN  // Ignore invalid warp event
    END IF

    player = GetPlayerByID(message.playerID)
    IF player = NULL THEN
        RETURN  // Player not found
    END IF

    // Apply lag compensation
    compensatedPosition = ApplyLagCompensation(
        message.destinationPosition,
        message.velocity,
        message.timestamp
    )

    // Update player state
    player.position = compensatedPosition
    player.velocity = message.velocity
    player.angularVelocity = message.angularVelocity

    // Trigger visual effects on receiving clients
    CALL ShowWarpTransitionEffect(player)
END

ALGORITHM: ValidateWarpMessage
INPUT: message (WarpEventMessage), sender (Client)
OUTPUT: Boolean indicating message validity

BEGIN
    // Check sequence number for duplicates
    IF message.sequenceNumber <= sender.lastProcessedSequence THEN
        RETURN FALSE  // Duplicate or out-of-order message
    END IF

    // Verify warp is physically possible
    maxWarpDistance = ZONE_DIAMETER + 100.0  // Allow some tolerance
    warpDistance = Distance(message.sourcePosition, message.destinationPosition)

    IF warpDistance > maxWarpDistance THEN
        RETURN FALSE  // Impossible warp distance
    END IF

    // Check timestamp for reasonable network delay
    networkDelay = GetNetworkTime() - message.timestamp
    IF networkDelay > MAX_ACCEPTABLE_DELAY THEN
        RETURN FALSE  // Message too old
    END IF

    RETURN TRUE
END
```

### 2.2 Zone State Synchronization

```
ALGORITHM: SynchronizeZoneState
INPUT: none
OUTPUT: all clients updated with current zone state

DATA STRUCTURES:
    ZoneStateMessage: STRUCT {
        currentState: ZoneState,
        currentRadius: Float,
        zoneCenter: Vector3,
        targetRadius: Float,
        targetCenter: Vector3,
        shrinkProgress: Float,
        phaseEndTime: Long,
        portalStates: Array<Boolean>[4]
    }

BEGIN
    message = ZoneStateMessage {
        currentState: currentState,
        currentRadius: currentRadius,
        zoneCenter: zoneCenter,
        targetRadius: targetRadius,
        targetCenter: targetCenter,
        shrinkProgress: CalculateShrinkProgress(),
        phaseEndTime: shrinkStartTime + shrinkDuration,
        portalStates: ExtractPortalStates()
    }

    // Broadcast to all clients
    CALL BroadcastReliableMessage(ZONE_STATE_UPDATE, message)
END

ALGORITHM: HandleZoneStateUpdate
INPUT: message (ZoneStateMessage)
OUTPUT: client zone state synchronized

BEGIN
    // Update local zone state
    currentState = message.currentState
    currentRadius = message.currentRadius
    zoneCenter = message.zoneCenter
    targetRadius = message.targetRadius
    targetCenter = message.targetCenter

    // Update portal states
    FOR i = 0 TO 3 DO
        warpPortals[i].isActive = message.portalStates[i]
    END FOR

    // If shrinking, calculate local timeline
    IF currentState = SHRINKING THEN
        localShrinkStartTime = GetNetworkTime() -
            (message.shrinkProgress * (message.phaseEndTime - message.shrinkStartTime))
    END IF

    CALL UpdateZoneVisuals()
END
```

## 3. AI Navigation System

### 3.1 AI Boundary Awareness

```
ALGORITHM: AINavigationWithLooping
INPUT: aiAgent (AIController), targetPosition (Vector3)
OUTPUT: navigation path considering warp portals

DATA STRUCTURES:
    NavNode: STRUCT {
        position: Vector3,
        cost: Float,
        heuristic: Float,
        parent: NavNode,
        isWarpNode: Boolean,
        linkedWarpNode: NavNode
    }

GLOBAL VARIABLES:
    aiWarpCooldowns: Map<AIAgent, Float>

BEGIN
    currentTime = GetCurrentTime()

    // Check if AI can use warp portals
    canWarp = TRUE
    IF aiWarpCooldowns.contains(aiAgent) THEN
        IF currentTime - aiWarpCooldowns[aiAgent] < AI_WARP_COOLDOWN THEN
            canWarp = FALSE
        END IF
    END IF

    // Generate navigation options
    directPath = CalculateDirectPath(aiAgent.position, targetPosition)
    warpPaths = []

    IF canWarp AND currentState = STATIC THEN
        warpPaths = CalculateWarpPaths(aiAgent.position, targetPosition)
    END IF

    // Select optimal path
    bestPath = SelectOptimalPath(directPath, warpPaths)

    IF bestPath.usesWarp THEN
        CALL ExecuteAIWarp(aiAgent, bestPath.warpPortal)
        aiWarpCooldowns[aiAgent] = currentTime
    ELSE
        CALL FollowDirectPath(aiAgent, bestPath)
    END IF
END

ALGORITHM: CalculateWarpPaths
INPUT: startPos (Vector3), targetPos (Vector3)
OUTPUT: Array of possible warp-assisted paths

BEGIN
    warpPaths = []

    FOR EACH portal IN warpPortals DO
        IF portal.isActive THEN
            // Calculate path: start -> portal -> opposite portal -> target
            pathToPortal = Distance(startPos, portal.position)
            pathFromOpposite = Distance(portal.oppositePortal.position, targetPos)
            totalWarpPath = pathToPortal + pathFromOpposite

            // Add warp cost penalty for decision making
            warpCost = totalWarpPath + AI_WARP_COST_PENALTY

            warpPath = WarpPath {
                portal: portal,
                totalCost: warpCost,
                usesWarp: TRUE
            }

            warpPaths.append(warpPath)
        END IF
    END FOR

    RETURN warpPaths
END

ALGORITHM: SelectOptimalPath
INPUT: directPath (Path), warpPaths (Array<WarpPath>)
OUTPUT: optimal path considering cost and tactical advantage

BEGIN
    bestPath = directPath
    bestCost = directPath.cost

    FOR EACH warpPath IN warpPaths DO
        adjustedCost = warpPath.totalCost

        // Apply tactical modifiers
        IF IsTargetEnemyPlayer(targetPosition) THEN
            // Warp flanking maneuver bonus
            adjustedCost *= AI_FLANKING_BONUS
        END IF

        IF IsEscapingCombat(aiAgent) THEN
            // Warp escape bonus
            adjustedCost *= AI_ESCAPE_BONUS
        END IF

        IF adjustedCost < bestCost THEN
            bestCost = adjustedCost
            bestPath = warpPath
        END IF
    END FOR

    RETURN bestPath
END
```

### 3.2 AI Zone Damage Avoidance

```
ALGORITHM: AIZoneDamageAvoidance
INPUT: aiAgent (AIController)
OUTPUT: evasive maneuvers executed if necessary

BEGIN
    IF currentState = SHRINKING THEN
        distanceFromCenter = Distance(aiAgent.position, zoneCenter)

        IF distanceFromCenter > currentRadius THEN
            // Calculate escape vector
            escapeDirection = Normalize(zoneCenter - aiAgent.position)
            escapeTarget = zoneCenter + (escapeDirection * (currentRadius * 0.8))

            // Override current navigation with urgent escape
            CALL SetUrgentNavigation(aiAgent, escapeTarget, HIGH_PRIORITY)

            // Use emergency thrust if available
            IF aiAgent.hasEmergencyThrust THEN
                CALL ActivateEmergencyThrust(aiAgent)
            END IF
        ELSE IF distanceFromCenter > (currentRadius * 0.9) THEN
            // Proactive movement toward center
            centerDirection = Normalize(zoneCenter - aiAgent.position)
            proactiveTarget = aiAgent.position + (centerDirection * 50.0)

            CALL AdjustNavigation(aiAgent, proactiveTarget, MEDIUM_PRIORITY)
        END IF
    END IF
END
```

## 4. Visual Effects System

### 4.1 Warp Transition Effects

```
ALGORITHM: TriggerWarpEffects
INPUT: sourcePos (Vector3), destPos (Vector3)
OUTPUT: visual and audio effects for warp transition

DATA STRUCTURES:
    WarpEffect: STRUCT {
        sourceEffect: ParticleSystem,
        destinationEffect: ParticleSystem,
        tunnelEffect: LineRenderer,
        duration: Float
    }

BEGIN
    // Create source portal effect
    sourceEffect = CreateParticleEffect(WARP_PORTAL_ENTRY, sourcePos)
    sourceEffect.duration = WARP_EFFECT_DURATION

    // Create destination portal effect
    destEffect = CreateParticleEffect(WARP_PORTAL_EXIT, destPos)
    destEffect.duration = WARP_EFFECT_DURATION

    // Create tunnel visualization
    tunnelEffect = CreateWarpTunnel(sourcePos, destPos)
    tunnelEffect.duration = WARP_TUNNEL_DURATION

    // Audio effects
    CALL PlayAudioClip(WARP_SOUND_ENTRY, sourcePos)
    CALL PlayAudioClip(WARP_SOUND_EXIT, destPos)

    // Screen effects for warping player
    CALL TriggerScreenWarpEffect()

    SCHEDULE DestroyWarpEffects(sourceEffect, destEffect, tunnelEffect) IN WARP_EFFECT_DURATION
END

ALGORITHM: ShowWarpTransitionEffect
INPUT: player (Player object)
OUTPUT: first-person warp experience

BEGIN
    // Screen distortion effect
    warpDistortion = CreateScreenDistortion(WARP_DISTORTION_INTENSITY)
    warpDistortion.duration = WARP_SCREEN_DURATION

    // Tunnel vision effect
    tunnelVision = CreateTunnelVisionEffect()
    tunnelVision.duration = WARP_TUNNEL_VISION_DURATION

    // Energy particle trail
    energyTrail = CreateEnergyTrail(player.position)
    energyTrail.followPlayer = TRUE
    energyTrail.duration = WARP_ENERGY_TRAIL_DURATION

    // HUD notification
    CALL ShowHUDMessage("WARP TRANSLATION", WARP_HUD_DURATION)

    // Camera shake for emphasis
    CALL TriggerCameraShake(WARP_CAMERA_SHAKE_INTENSITY, WARP_CAMERA_SHAKE_DURATION)
END
```

### 4.2 Zone Boundary Visualization

```
ALGORITHM: UpdateZoneBoundaryVisuals
INPUT: none
OUTPUT: zone boundaries rendered with current state

DATA STRUCTURES:
    BoundaryVisual: STRUCT {
        lineRenderer: LineRenderer,
        portalEffects: Array<ParticleSystem>[4],
        colorGradient: Gradient,
        pulseAnimation: Animation
    }

BEGIN
    // Update boundary circle
    CALL UpdateBoundaryCircle(currentRadius, zoneCenter)

    // Update portal visualizations
    FOR i = 0 TO 3 DO
        portal = warpPortals[i]

        IF portal.isActive THEN
            CALL ShowActivePortal(portal, i)
        ELSE
            CALL ShowInactivePortal(portal, i)
        END IF
    END FOR

    // Color coding based on zone state
    boundaryColor = GetBoundaryColor(currentState)
    CALL SetBoundaryColor(boundaryColor)

    // Pulsing animation during transitions
    IF currentState = SHRINKING THEN
        CALL StartPulsingAnimation(DANGER_PULSE_RATE)
    ELSE
        CALL StartPulsingAnimation(SAFE_PULSE_RATE)
    END IF
END

ALGORITHM: ShowActivePortal
INPUT: portal (WarpPortal), portalIndex (Integer)
OUTPUT: active warp portal visualization

BEGIN
    portalPosition = portal.position

    // Create portal ring effect
    portalRing = CreatePortalRing(portalPosition, PORTAL_RING_SIZE)
    portalRing.color = ACTIVE_PORTAL_COLOR
    portalRing.animation = PORTAL_ROTATION_ANIMATION

    // Energy particles
    energyParticles = CreateEnergyParticles(portalPosition, portal.normal)
    energyParticles.emissionRate = ACTIVE_PORTAL_PARTICLE_RATE

    // Connection line to opposite portal
    connectionLine = CreateConnectionLine(portal.position, portal.oppositePortal.position)
    connectionLine.opacity = PORTAL_CONNECTION_OPACITY
    connectionLine.animation = ENERGY_FLOW_ANIMATION

    // Audio ambience
    CALL PlayLoopingAudio(PORTAL_AMBIENT_SOUND, portalPosition)
END

ALGORITHM: GetBoundaryColor
INPUT: state (ZoneState)
OUTPUT: Color for boundary visualization

BEGIN
    SWITCH state
        CASE STATIC:
            RETURN SAFE_ZONE_COLOR  // Green
        CASE SHRINKING:
            // Interpolate between yellow and red based on shrink progress
            progress = CalculateShrinkProgress()
            RETURN LerpColor(WARNING_COLOR, DANGER_COLOR, progress)
        CASE TRANSITIONING:
            RETURN TRANSITION_COLOR  // Blue
        DEFAULT:
            RETURN DEFAULT_ZONE_COLOR  // White
    END SWITCH
END
```

## 5. Mobile Performance Optimizations

### 5.1 Efficient Boundary Checking

```
ALGORITHM: OptimizedBoundaryCheck
INPUT: none
OUTPUT: boundary checks performed efficiently for mobile

CONSTANTS:
    BOUNDARY_CHECK_INTERVAL = 0.1  // Check every 100ms instead of every frame
    SPATIAL_GRID_SIZE = 100.0      // Grid cell size for spatial partitioning

DATA STRUCTURES:
    SpatialGrid: 2D Array of PlayerLists
    BoundaryCheckTimer: Float

GLOBAL VARIABLES:
    lastBoundaryCheck: Float = 0
    spatialGrid: SpatialGrid
    gridDirtyFlags: 2D Array of Boolean

BEGIN
    currentTime = GetCurrentTime()

    IF currentTime - lastBoundaryCheck < BOUNDARY_CHECK_INTERVAL THEN
        RETURN  // Skip check to maintain performance
    END IF

    lastBoundaryCheck = currentTime

    // Update spatial grid only for moved players
    CALL UpdateSpatialGrid()

    // Check only grid cells near zone boundary
    FOR EACH gridCell IN GetBoundaryGridCells() DO
        IF gridDirtyFlags[gridCell.x][gridCell.y] THEN
            FOR EACH player IN gridCell.players DO
                CALL CheckSinglePlayerBoundary(player)
            END FOR
            gridDirtyFlags[gridCell.x][gridCell.y] = FALSE
        END IF
    END FOR
END

ALGORITHM: UpdateSpatialGrid
INPUT: none
OUTPUT: spatial grid updated with current player positions

BEGIN
    FOR EACH player IN movedPlayers DO
        oldGridPos = player.lastGridPosition
        newGridPos = CalculateGridPosition(player.position)

        IF oldGridPos != newGridPos THEN
            // Remove from old grid cell
            spatialGrid[oldGridPos.x][oldGridPos.y].remove(player)
            gridDirtyFlags[oldGridPos.x][oldGridPos.y] = TRUE

            // Add to new grid cell
            spatialGrid[newGridPos.x][newGridPos.y].add(player)
            gridDirtyFlags[newGridPos.x][newGridPos.y] = TRUE

            player.lastGridPosition = newGridPos
        END IF
    END FOR

    movedPlayers.clear()
END

ALGORITHM: GetBoundaryGridCells
INPUT: none
OUTPUT: Array of grid cells near zone boundary

BEGIN
    boundaryCells = []
    gridRadius = (currentRadius + WARP_THRESHOLD_DISTANCE) / SPATIAL_GRID_SIZE

    centerGridPos = CalculateGridPosition(zoneCenter)

    FOR x = centerGridPos.x - gridRadius TO centerGridPos.x + gridRadius DO
        FOR y = centerGridPos.y - gridRadius TO centerGridPos.y + gridRadius DO
            IF IsValidGridPosition(x, y) THEN
                cellDistance = Distance(GridPositionToWorld(x, y), zoneCenter)
                IF cellDistance > (currentRadius - SPATIAL_GRID_SIZE) THEN
                    boundaryCells.append(GridCell(x, y))
                END IF
            END IF
        END FOR
    END FOR

    RETURN boundaryCells
END
```

### 5.2 Level-of-Detail for Effects

```
ALGORITHM: AdaptiveEffectLOD
INPUT: player (Player object), effectType (EffectType)
OUTPUT: appropriate effect quality based on device performance

DATA STRUCTURES:
    EffectLOD: ENUM {LOW, MEDIUM, HIGH, ULTRA}
    DeviceProfile: STRUCT {
        cpuTier: Integer,
        gpuTier: Integer,
        memoryMB: Integer,
        targetFrameRate: Integer
    }

GLOBAL VARIABLES:
    currentLOD: EffectLOD
    deviceProfile: DeviceProfile
    frameRateHistory: CircularBuffer<Float>

BEGIN
    // Adaptive LOD based on performance
    averageFrameRate = frameRateHistory.GetAverage()
    targetFrameRate = deviceProfile.targetFrameRate

    performanceRatio = averageFrameRate / targetFrameRate

    IF performanceRatio < 0.8 THEN
        // Performance issues, reduce effects
        IF currentLOD > LOW THEN
            currentLOD = currentLOD - 1
        END IF
    ELSE IF performanceRatio > 1.1 THEN
        // Good performance, increase effects if possible
        IF currentLOD < GetMaxLODForDevice() THEN
            currentLOD = currentLOD + 1
        END IF
    END IF

    // Apply LOD-specific effect settings
    SWITCH effectType
        CASE WARP_TRANSITION:
            RETURN CreateWarpEffect(currentLOD)
        CASE ZONE_BOUNDARY:
            RETURN CreateBoundaryEffect(currentLOD)
        CASE PORTAL_ANIMATION:
            RETURN CreatePortalEffect(currentLOD)
        DEFAULT:
            RETURN CreateDefaultEffect(currentLOD)
    END SWITCH
END

ALGORITHM: CreateWarpEffect
INPUT: lod (EffectLOD)
OUTPUT: warp effect configured for specified LOD

BEGIN
    SWITCH lod
        CASE LOW:
            particleCount = 50
            tunnelSegments = 8
            enableDistortion = FALSE
            enableBloom = FALSE
        CASE MEDIUM:
            particleCount = 150
            tunnelSegments = 16
            enableDistortion = TRUE
            enableBloom = FALSE
        CASE HIGH:
            particleCount = 300
            tunnelSegments = 32
            enableDistortion = TRUE
            enableBloom = TRUE
        CASE ULTRA:
            particleCount = 500
            tunnelSegments = 64
            enableDistortion = TRUE
            enableBloom = TRUE
    END SWITCH

    effect = WarpEffect {
        particleCount: particleCount,
        tunnelSegments: tunnelSegments,
        distortionEnabled: enableDistortion,
        bloomEnabled: enableBloom
    }

    RETURN effect
END
```

## 6. Complexity Analysis

### 6.1 Time Complexity Analysis

```
ANALYSIS: Looping Zone System Performance

Boundary Detection (Per Frame):
    - Spatial Grid Update: O(n) where n = moved players
    - Boundary Check: O(k) where k = players near boundary
    - Total: O(n + k), typically k << total players

Warp Event Processing:
    - Portal Distance Calculation: O(4) = O(1) for 4 portals
    - Warp Execution: O(1) per player
    - Network Broadcast: O(m) where m = connected clients
    - Total: O(m) per warp event

Zone Shrinking:
    - Position Interpolation: O(1)
    - Player Damage Check: O(n) where n = all players
    - Portal Updates: O(1) for 4 portals
    - Total: O(n) per shrinking frame

AI Navigation:
    - Direct Path: O(1)
    - Warp Path Calculation: O(4) = O(1)
    - Path Selection: O(1)
    - Total: O(1) per AI decision

Network Synchronization:
    - Warp Event Broadcast: O(m) where m = clients
    - Zone State Update: O(m)
    - Message Validation: O(1) per message
    - Total: O(m) per synchronization event
```

### 6.2 Space Complexity Analysis

```
ANALYSIS: Memory Usage

Core Data Structures:
    - WarpPortals: O(1) - Fixed 4 portals
    - SpatialGrid: O(g²) where g = grid dimensions
    - PlayerTransitions: O(p) where p = max concurrent players
    - NetworkMessages: O(b) where b = network buffer size

Mobile Optimizations:
    - LOD Effect Cache: O(e) where e = effect types
    - Frame Rate History: O(h) where h = history buffer size
    - Grid Dirty Flags: O(g²) boolean array

Worst Case Memory:
    - 16 players: ~2MB additional memory
    - 32 players: ~4MB additional memory
    - Spatial grid (100x100): ~400KB
    - Effect LOD cache: ~1MB

Total Additional Memory: ~8MB for 32-player session
```

## 7. Error Handling and Edge Cases

### 7.1 Warp Failure Recovery

```
ALGORITHM: HandleWarpFailure
INPUT: player (Player object), failureReason (ErrorType)
OUTPUT: graceful recovery or fallback behavior

BEGIN
    SWITCH failureReason
        CASE NETWORK_TIMEOUT:
            // Retry warp with exponential backoff
            retryDelay = CalculateBackoffDelay(player.warpRetryCount)
            SCHEDULE RetryWarp(player) IN retryDelay SECONDS

        CASE INVALID_DESTINATION:
            // Find safe fallback position
            safePosition = FindNearestSafePosition(player.position)
            CALL ForcePlayerPosition(player, safePosition)

        CASE PORTAL_COLLISION:
            // Move player slightly away from portal
            offsetPosition = player.position + (player.velocity.normalized * 5.0)
            CALL MovePlayerSafely(player, offsetPosition)

        CASE CONCURRENT_WARP:
            // Add to warp queue
            warpQueue.enqueue(player)
            CALL ShowWarpQueueUI(player, "Warp portal busy, queued for next available slot")

        DEFAULT:
            // General failure - teleport to zone center
            CALL EmergencyTeleport(player, zoneCenter)
            CALL LogWarpFailure(player.id, failureReason)
    END SWITCH
END

ALGORITHM: ValidateWarpDestination
INPUT: destination (Vector3), player (Player object)
OUTPUT: Boolean indicating if destination is safe

BEGIN
    // Check if destination is within world bounds
    IF NOT IsWithinWorldBounds(destination) THEN
        RETURN FALSE
    END IF

    // Check for collision with other objects
    IF HasCollisionAtPosition(destination, player.colliderSize) THEN
        RETURN FALSE
    END IF

    // Check if destination is in safe zone (during static phase)
    IF currentState = STATIC THEN
        distanceFromCenter = Distance(destination, zoneCenter)
        IF distanceFromCenter > (currentRadius * 0.95) THEN
            RETURN FALSE  // Too close to boundary
        END IF
    END IF

    // Check for concurrent warps to same area
    FOR EACH otherPlayer IN playersInTransition DO
        IF Distance(destination, otherPlayer.targetPosition) < MIN_WARP_SEPARATION THEN
            RETURN FALSE
        END IF
    END FOR

    RETURN TRUE
END
```

## 8. Performance Monitoring and Metrics

### 8.1 Zone System Metrics

```
ALGORITHM: CollectZoneMetrics
INPUT: none
OUTPUT: performance metrics for monitoring and optimization

DATA STRUCTURES:
    ZoneMetrics: STRUCT {
        warpsPerSecond: Float,
        averageWarpLatency: Float,
        boundaryCheckTime: Float,
        effectRenderTime: Float,
        networkBandwidth: Float,
        playerDistribution: Histogram
    }

GLOBAL VARIABLES:
    metricsCollector: ZoneMetrics
    metricsSampleCount: Integer
    lastMetricsReport: Float

BEGIN
    currentTime = GetCurrentTime()

    IF currentTime - lastMetricsReport > METRICS_REPORT_INTERVAL THEN
        // Calculate metrics
        metricsCollector.warpsPerSecond = CalculateWarpRate()
        metricsCollector.averageWarpLatency = CalculateAverageWarpLatency()
        metricsCollector.boundaryCheckTime = GetBoundaryCheckPerformance()
        metricsCollector.effectRenderTime = GetEffectRenderPerformance()
        metricsCollector.networkBandwidth = CalculateNetworkUsage()
        metricsCollector.playerDistribution = AnalyzePlayerDistribution()

        // Log metrics for analysis
        CALL LogMetrics(metricsCollector)

        // Auto-adjust LOD if needed
        CALL AutoAdjustLOD(metricsCollector)

        lastMetricsReport = currentTime
    END IF
END

ALGORITHM: AutoAdjustLOD
INPUT: metrics (ZoneMetrics)
OUTPUT: automatic LOD adjustment based on performance

BEGIN
    // Check for performance bottlenecks
    IF metrics.effectRenderTime > TARGET_EFFECT_TIME THEN
        CALL ReduceEffectLOD()
    END IF

    IF metrics.boundaryCheckTime > TARGET_BOUNDARY_TIME THEN
        CALL IncreaseBoundaryCheckInterval()
    END IF

    IF metrics.networkBandwidth > BANDWIDTH_THRESHOLD THEN
        CALL ReduceNetworkUpdateRate()
    END IF

    // Adaptive spatial grid sizing
    IF metrics.playerDistribution.variance > HIGH_VARIANCE_THRESHOLD THEN
        CALL OptimizeSpatialGridSize(metrics.playerDistribution)
    END IF
END
```

---

## Summary

This updated pseudocode implements a revolutionary looping zone system that transforms traditional battle royale boundaries into seamless warp portals. The system provides:

**Key Innovations:**
- **Looping Boundaries**: Players seamlessly warp from one side to the opposite side
- **Conditional Damage**: Zone only damages during active shrinking events
- **Momentum Preservation**: Physics properties maintained through warp transitions
- **Network Synchronization**: Robust multiplayer support for warp events
- **AI Awareness**: Bots can strategically use warp portals
- **Mobile Optimization**: Performance-conscious implementation

**Technical Excellence:**
- O(1) portal checking with spatial grid optimization
- Adaptive LOD system for mobile devices
- Comprehensive error handling and recovery
- Real-time performance monitoring and adjustment
- Network lag compensation for smooth multiplayer experience

The system maintains the competitive integrity of battle royale while adding a unique spatial dimension that encourages dynamic movement and strategic thinking.