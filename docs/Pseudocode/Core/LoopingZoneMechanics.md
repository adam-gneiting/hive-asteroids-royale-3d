# Enhanced 3D Looping Zone Mechanics with Barrier System - Pseudocode

## Overview
The shrinking zone in Hive Asteroids Royale 3D uses a revolutionary 3D looping mechanism with six-portal configuration and dynamic barrier system. During static phases, boundaries act as seamless 3D warp portals. During shrinking phases, physical barriers block portal access while causing collision damage and physics rebound.

## Core Algorithm

### Enhanced Zone State Management
```pseudocode
ENUM ZoneState {
    STABLE,      // Zone is static, warping enabled
    COUNTDOWN,   // Barrier countdown phase, warping still enabled with warnings
    SHRINKING,   // Zone is contracting, barriers active, damage enabled
    TRANSITIONING // Brief transition between states
}

ENUM BarrierState {
    DISABLED,    // Barriers inactive, portals fully functional
    COUNTDOWN,   // Barriers visible but passable, warning effects active
    ACTIVE       // Barriers solid, cause damage and rebound on collision
}

ENUM PortalType {
    X_AXIS,      // East-West portal pair
    Y_AXIS,      // Top-Bottom portal pair
    Z_AXIS       // North-South portal pair
}

CLASS Enhanced3DLoopingZone {
    zoneState: ZoneState
    currentRadius: Float
    currentHeight: Float
    targetRadius: Float
    targetHeight: Float
    shrinkSpeed: Float
    damagePerSecond: Float
    warpEnabled: Boolean
    barrierCollisionDamage: Float
    countdownDuration: Float

    FUNCTION Update(deltaTime) {
        SWITCH zoneState {
            CASE STABLE:
                Handle3DWarpDetection()
                CheckShrinkTrigger()
                UpdatePortalEffects()

            CASE COUNTDOWN:
                UpdateCountdownEffects(deltaTime)
                Handle3DWarpDetection()  // Still allow warping
                ProcessBarrierWarnings()

            CASE SHRINKING:
                Update3DShrinking(deltaTime)
                ProcessBarrierCollisions()
                ApplyDamageToPlayersOutside()
                ProcessShrinkingEffects()

            CASE TRANSITIONING:
                HandleTransition(deltaTime)
        }
    }
}
```

### Enhanced 3D Warp Portal System
```pseudocode
STRUCT WarpPortal {
    position: Vector3
    normal: Vector3
    exitPortal: WarpPortal
    isActive: Boolean
    effectRadius: Float
    portalType: PortalType
    visualEffect: PortalEffect
    audioEffect: AudioSource
}

STRUCT BarrierWall {
    position: Vector3
    normal: Vector3
    size: Vector3
    barrierState: BarrierState
    countdownStartTime: Float
    visualEffect: BarrierEffect
    audioEffect: AudioSource
    collisionMesh: CollisionMesh
    damagePerSecond: Float
    reboundForce: Float
}

FUNCTION Detect3DWarpProximity(player: Player) -> WarpPortal {
    closestPortal = NULL
    minDistance = INFINITY

    FOR each portal IN activePortals {
        // Check if barriers are blocking this portal
        IF IsPortalBlockedByBarrier(portal) {
            CONTINUE
        }

        distance = CalculateDistance(player.position, portal.position)

        IF distance <= portal.effectRadius AND portal.isActive {
            IF distance < minDistance {
                minDistance = distance
                closestPortal = portal
            }
        }
    }
    RETURN closestPortal
}

FUNCTION IsPortalBlockedByBarrier(portal: WarpPortal) -> Boolean {
    correspondingBarrier = GetCorrespondingBarrier(portal)
    RETURN correspondingBarrier.barrierState == ACTIVE
}

FUNCTION Execute3DWarp(player: Player, entryPortal: WarpPortal) {
    // Calculate 3D exit position with axis-specific logic
    exitPosition = Calculate3DExitPosition(entryPortal, player.position)
    exitVelocity = Preserve3DMomentum(player.velocity, entryPortal)
    exitAngularVelocity = Transform3DAngularVelocity(player.angularVelocity, entryPortal.portalType)
    exitOrientation = Calculate3DOrientationTransform(player.orientation, entryPortal.portalType)

    // Enhanced 3D transition effects
    Play3DWarpEffect(player.position, exitPosition, entryPortal.portalType)

    // Seamless 3D teleport
    player.position = exitPosition
    player.velocity = exitVelocity
    player.angularVelocity = exitAngularVelocity
    player.orientation = exitOrientation

    // Enhanced network synchronization with 3D data
    Broadcast3DWarpEvent(player.id, exitPosition, exitVelocity, exitOrientation)

    // 3D camera transition
    Smooth3DCameraTransition(player.camera, exitPosition, exitOrientation)
}
```

### Enhanced 3D Position Translation Mathematics
```pseudocode
FUNCTION Calculate3DExitPosition(entryPortal: WarpPortal, playerPos: Vector3) -> Vector3 {
    // Get relative position from entry portal
    relativePos = playerPos - entryPortal.position

    // Apply 3D transformation based on portal axis
    exitPortal = entryPortal.exitPortal

    SWITCH entryPortal.portalType {
        CASE X_AXIS:  // East-West portals
            // Flip X coordinate, preserve Y and Z
            transformedOffset = Vector3(-relativePos.x, relativePos.y, relativePos.z)
        CASE Y_AXIS:  // Top-Bottom portals
            // Flip Y coordinate, preserve X and Z
            transformedOffset = Vector3(relativePos.x, -relativePos.y, relativePos.z)
        CASE Z_AXIS:  // North-South portals
            // Flip Z coordinate, preserve X and Y
            transformedOffset = Vector3(relativePos.x, relativePos.y, -relativePos.z)
    }

    RETURN exitPortal.position + transformedOffset
}

FUNCTION Preserve3DMomentum(velocity: Vector3, entryPortal: WarpPortal) -> Vector3 {
    // Apply 3D momentum transformation based on portal axis
    SWITCH entryPortal.portalType {
        CASE X_AXIS:  // East-West portals
            RETURN Vector3(-velocity.x, velocity.y, velocity.z)
        CASE Y_AXIS:  // Top-Bottom portals
            RETURN Vector3(velocity.x, -velocity.y, velocity.z)
        CASE Z_AXIS:  // North-South portals
            RETURN Vector3(velocity.x, velocity.y, -velocity.z)
        DEFAULT:
            RETURN velocity
    }
}
```

### Enhanced 3D Zone Shrinking Algorithm
```pseudocode
FUNCTION Update3DShrinking(deltaTime: Float) {
    IF currentRadius > targetRadius OR currentHeight > targetHeight {
        // Calculate 3D shrink amounts
        radiusShrinkAmount = shrinkSpeed * deltaTime
        heightShrinkAmount = shrinkSpeed * deltaTime

        currentRadius = Max(currentRadius - radiusShrinkAmount, targetRadius)
        currentHeight = Max(currentHeight - heightShrinkAmount, targetHeight)

        // Update 3D portal and barrier positions
        Update3DPortalPositions(currentRadius, currentHeight)
        Update3DBarrierPositions(currentRadius, currentHeight)

        // Check if shrinking complete
        IF currentRadius <= targetRadius AND currentHeight <= targetHeight {
            zoneState = TRANSITIONING
            StartTransitionToStable()
        }
    }
}

FUNCTION ProcessBarrierCollisions() {
    FOR each player IN activePlayers {
        FOR each barrier IN barrierWalls {
            IF barrier.barrierState == ACTIVE {
                collision = CheckBarrierCollision(player, barrier)
                IF collision.hasCollision {
                    ResolveBarrierCollision(player, barrier, collision)
                }
            }
        }
    }
}

FUNCTION ApplyDamageToPlayersOutside() {
    FOR each player IN activePlayers {
        distance3D = Calculate3DDistanceFromZone(player.position, zoneCenter, currentRadius, currentHeight)

        IF distance3D > 0 {  // Player is outside 3D safe zone
            // Scale damage based on 3D distance
            damageMultiplier = 1.0 + (distance3D * 0.1)
            damageAmount = damagePerSecond * damageMultiplier * Time.deltaTime
            player.TakeDamage(damageAmount, DamageType.ZONE)

            // Enhanced visual feedback for 3D zone damage
            Show3DZoneDamageEffect(player, distance3D)
        }
    }
}

FUNCTION Calculate3DDistanceFromZone(position: Vector3, center: Vector3, radius: Float, height: Float) -> Float {
    // Calculate horizontal distance from center
    horizontalOffset = Vector2(position.x - center.x, position.z - center.z)
    horizontalDistance = Length(horizontalOffset)

    // Calculate vertical distance from center
    verticalDistance = Abs(position.y - center.y)

    // Check if outside cylindrical safe zone
    horizontalExcess = Max(0, horizontalDistance - radius)
    verticalExcess = Max(0, verticalDistance - height)

    // Return 3D distance outside safe zone
    IF horizontalExcess > 0 OR verticalExcess > 0 {
        RETURN Sqrt(horizontalExcess^2 + verticalExcess^2)
    } ELSE {
        RETURN 0
    }
}
```

### Enhanced 3D Boundary Detection
```pseudocode
FUNCTION Handle3DWarpDetection() {
    FOR each player IN activePlayers {
        closestPortal = Detect3DWarpProximity(player)

        IF closestPortal != NULL {
            // Check if player is moving toward portal
            velocity = player.velocity
            toPortal = Normalize(closestPortal.position - player.position)

            IF DotProduct(velocity, toPortal) > 0.1 {
                Execute3DWarp(player, closestPortal)
                BREAK // Only one warp per frame
            }
        }
    }
}

FUNCTION CheckBarrierCollision(player: Player, barrier: BarrierWall) -> CollisionData {
    playerPosition = player.position
    playerVelocity = player.velocity
    playerRadius = player.colliderRadius

    // Check if player is intersecting with barrier plane
    distanceToPlane = CalculateDistanceToPlane(playerPosition, barrier.position, barrier.normal)

    IF Abs(distanceToPlane) <= playerRadius {
        // Calculate impact details
        impactPoint = ProjectPointOntoPlane(playerPosition, barrier.position, barrier.normal)
        impactNormal = barrier.normal
        impactVelocity = DotProduct(playerVelocity, barrier.normal)
        penetrationDepth = playerRadius - Abs(distanceToPlane)

        // Only process if moving toward barrier with sufficient velocity
        IF impactVelocity < -2.0 {  // Minimum impact velocity
            RETURN CollisionData {
                hasCollision: TRUE,
                impactPoint: impactPoint,
                impactNormal: impactNormal,
                impactVelocity: Abs(impactVelocity),
                penetrationDepth: penetrationDepth
            }
        }
    }

    RETURN CollisionData { hasCollision: FALSE }
}

FUNCTION ResolveBarrierCollision(player: Player, barrier: BarrierWall, collision: CollisionData) {
    // Calculate rebound force based on impact velocity
    reboundForce = collision.impactNormal * barrier.reboundForce * collision.impactVelocity

    // Apply physics rebound with energy loss
    player.velocity = CalculateReflectedVelocity(player.velocity, collision.impactNormal)
    player.velocity += reboundForce * Time.deltaTime

    // Push player out of barrier
    correctionVector = collision.impactNormal * collision.penetrationDepth
    player.position += correctionVector

    // Apply collision damage
    velocityDamageMultiplier = Clamp(collision.impactVelocity / 20.0, 0.5, 3.0)
    damageAmount = barrier.damagePerSecond * velocityDamageMultiplier * Time.deltaTime
    player.TakeDamage(damageAmount, DamageType.BARRIER)

    // Visual and audio feedback
    ShowBarrierCollisionEffect(collision.impactPoint, collision.impactNormal, collision.impactVelocity)
    PlayBarrierCollisionSound(collision.impactPoint, collision.impactVelocity)
}
```

### Enhanced 3D Visual Feedback System
```pseudocode
FUNCTION Show3DWarpZoneEffects() {
    FOR each portal IN activePortals {
        IF portal.isActive {
            // Render 3D portal boundary effect with axis-specific colors
            color = GetPortalAxisColor(portal.portalType)
            Render3DPortalBoundary(portal.position, portal.effectRadius, color, portal.portalType)

            // Show axis-specific warp distortion effect
            Show3DDistortionEffect(portal.position, portal.normal, portal.portalType)

            // 3D spatial audio feedback
            Play3DProximityAudio(portal.position, portal.portalType)
        }
    }
}

FUNCTION ShowBarrierEffects() {
    FOR each barrier IN barrierWalls {
        SWITCH barrier.barrierState {
            CASE COUNTDOWN:
                ShowBarrierCountdownEffect(barrier)
            CASE ACTIVE:
                ShowActiveBarrierEffect(barrier)
            CASE DISABLED:
                HideBarrierEffect(barrier)
        }
    }
}

FUNCTION GetPortalAxisColor(portalType: PortalType) -> Color {
    SWITCH portalType {
        CASE X_AXIS:  // East-West
            RETURN BLUE
        CASE Y_AXIS:  // Top-Bottom
            RETURN GREEN
        CASE Z_AXIS:  // North-South
            RETURN PURPLE
        DEFAULT:
            RETURN WHITE
    }
}

FUNCTION Play3DWarpEffect(startPos: Vector3, endPos: Vector3, portalType: PortalType) {
    // Enhanced 3D particle effects with axis-specific properties
    SpawnAxisParticles("WarpEntry", startPos, portalType)
    SpawnAxisParticles("WarpExit", endPos, portalType)

    // Create 3D warp tunnel effect
    tunnelColor = GetPortalAxisColor(portalType)
    Create3DWarpTunnel(startPos, endPos, tunnelColor, portalType)

    // Enhanced screen effect for 3D transitions
    Trigger3DScreenWarpEffect(portalType)

    // 3D spatial audio with axis-specific frequencies
    Play3DSpatialAudio("WarpTransition", startPos, endPos, portalType)
}

FUNCTION ShowBarrierCountdownEffect(barrier: BarrierWall) {
    // Pulsing outline effect
    CreatePulsingOutline(barrier.position, barrier.size, COUNTDOWN_COLOR)

    // Warning text and countdown timer
    ShowWarningText("BARRIER ACTIVATING", barrier.position)
    ShowCountdownTimer(barrier.countdownStartTime, barrier.position)

    // Warning particles
    SpawnWarningParticles(barrier.position, barrier.normal)

    // Audio warning
    PlayWarningAudio(barrier.position)
}

FUNCTION ShowActiveBarrierEffect(barrier: BarrierWall) {
    // Solid barrier wall with energy field
    CreateEnergyWall(barrier.position, barrier.size, barrier.normal, ACTIVE_BARRIER_COLOR)

    // Electric field effects
    CreateElectricField(barrier.position, barrier.size)

    // Continuous humming audio
    PlayLoopingAudio("BarrierHum", barrier.position)
}
```

### Network Synchronization
```pseudocode
STRUCT WarpEvent {
    playerId: Int
    timestamp: Float
    entryPosition: Vector3
    exitPosition: Vector3
    velocity: Vector3
}

FUNCTION BroadcastWarpEvent(playerId: Int, exitPos: Vector3, velocity: Vector3) {
    warpEvent = WarpEvent {
        playerId: playerId,
        timestamp: NetworkTime.Now(),
        exitPosition: exitPos,
        velocity: velocity
    }

    // Send to all clients
    NetworkManager.Broadcast(warpEvent, ReliabilityMode.RELIABLE)
}

FUNCTION ReceiveWarpEvent(event: WarpEvent) {
    player = GetPlayerById(event.playerId)

    IF player != NULL {
        // Apply lag compensation
        compensatedTime = event.timestamp - NetworkLatency

        // Interpolate to current time
        InterpolatePlayerToPosition(player, event.exitPosition, compensatedTime)

        // Apply velocity
        player.velocity = event.velocity

        // Play effects for other players
        PlayWarpEffect(player.position, event.exitPosition)
    }
}
```

### Performance Optimization
```pseudocode
FUNCTION OptimizeForMobile() {
    // Reduce portal detection frequency on low-end devices
    detectionFrequency = GetDevicePerformanceTier() match {
        LOW => 30,     // 30 Hz
        MEDIUM => 60,  // 60 Hz
        HIGH => 120    // 120 Hz
    }

    // LOD for portal effects
    portalEffectQuality = GetGraphicsQuality() match {
        LOW => BasicPortalEffect,
        MEDIUM => StandardPortalEffect,
        HIGH => AdvancedPortalEffect
    }

    // Spatial optimization
    UseOctree(activePortals, PORTAL_OCTREE_DEPTH)
}
```

## Integration Points

### Physics System
- Collision detection with portal boundaries
- Momentum preservation calculations
- Smooth position transitions

### AI System
- Pathfinding awareness of looping space
- Strategic warp usage by bots
- Spatial reasoning updates

### Networking
- Warp event synchronization
- Lag compensation for transitions
- Anti-cheat validation

### Audio/Visual
- Portal boundary effects
- Warp transition animations
- Spatial audio through portals

This enhanced 3D looping zone system with dynamic barriers creates revolutionary tactical gameplay where:

- **Strategic 3D Movement**: Players can use six-directional warp portals (North↔South, East↔West, Top↔Bottom) for complex tactical positioning
- **Barrier Countdown Phase**: Warning period where barriers are visible but passable, allowing strategic preparation
- **Active Barrier Phase**: Physical barriers block portal access, forcing players to adapt movement strategies
- **Collision Physics**: Realistic rebound mechanics and velocity-based damage from barrier impacts
- **Seamless 3D Transitions**: Momentum preservation across all three axes with proper orientation handling
- **Visual Communication**: Clear state indication through color-coded effects and countdown timers

The system maintains competitive integrity while adding unprecedented spatial complexity and strategic depth to battle royale gameplay.