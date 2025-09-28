# 3D Portal Physics System
## Hive Asteroids Royale 3D - SPARC Methodology

### Document Information
- **Version**: 3.0.0
- **Date**: 2025-09-28
- **Author**: SPARC Pseudocode Agent
- **Status**: 3D Portal Physics with Barrier Collision System

## 1. 3D Portal Physics Architecture

### 1.1 Enhanced Portal System for 3D Space

```
ALGORITHM: Portal3DPhysicsSystem
INPUT: none
OUTPUT: comprehensive 3D portal physics management

CONSTANTS:
    PORTAL_BOUNDARY_COUNT = 6              // Top, Bottom, North, South, East, West
    VERTICAL_GRAVITY_FACTOR = 0.8          // Gravity compensation for Y-axis portals
    ANGULAR_MOMENTUM_DAMPENING = 0.95      // Slight dampening to prevent infinite spin
    PORTAL_TRANSITION_TIME = 0.15          // Smooth transition duration
    COLLISION_PREDICTION_TIME = 0.3        // Predict collisions this far ahead

DATA STRUCTURES:
    Portal3D: STRUCT {
        position: Vector3,
        normal: Vector3,
        tangent: Vector3,
        bitangent: Vector3,
        oppositePortal: Portal3D,
        portalType: PortalType,
        isActive: Boolean,
        collisionBarrier: CollisionBarrier
    }

    PortalType: ENUM {
        HORIZONTAL_X_POS,    // East boundary
        HORIZONTAL_X_NEG,    // West boundary
        HORIZONTAL_Z_POS,    // North boundary
        HORIZONTAL_Z_NEG,    // South boundary
        VERTICAL_Y_POS,      // Top boundary
        VERTICAL_Y_NEG       // Bottom boundary
    }

    MomentumState: STRUCT {
        linearVelocity: Vector3,
        angularVelocity: Vector3,
        linearMomentum: Vector3,
        angularMomentum: Vector3,
        kineticEnergy: Float,
        rotationalEnergy: Float
    }

GLOBAL VARIABLES:
    portals3D: Array<Portal3D>[6]
    activeCollisionBarriers: Array<CollisionBarrier>
    portalTransitions: Map<PlayerID, PortalTransition>
    gravitationalField: Vector3 = (0, -9.81, 0)

BEGIN Portal3DPhysicsSystem
    CALL Initialize3DPortals()
    CALL InitializeCollisionBarriers()

    WHILE gameActive DO
        CALL UpdatePortalStates()
        CALL ProcessPortalCollisions()
        CALL UpdateBarrierCollisions()
        CALL ApplyGravitationalEffects()

        WAIT FOR next physics frame
    END WHILE
END

SUBROUTINE: Initialize3DPortals()
BEGIN
    // Create six boundary portals for full 3D space
    portals3D[0] = CreatePortal3D((zoneRadius, 0, 0), (-1, 0, 0), HORIZONTAL_X_POS)    // East
    portals3D[1] = CreatePortal3D((-zoneRadius, 0, 0), (1, 0, 0), HORIZONTAL_X_NEG)   // West
    portals3D[2] = CreatePortal3D((0, 0, zoneRadius), (0, 0, -1), HORIZONTAL_Z_POS)   // North
    portals3D[3] = CreatePortal3D((0, 0, -zoneRadius), (0, 0, 1), HORIZONTAL_Z_NEG)   // South
    portals3D[4] = CreatePortal3D((0, zoneHeight/2, 0), (0, -1, 0), VERTICAL_Y_POS)   // Top
    portals3D[5] = CreatePortal3D((0, -zoneHeight/2, 0), (0, 1, 0), VERTICAL_Y_NEG)   // Bottom

    // Link opposite portals
    portals3D[0].oppositePortal = portals3D[1]  // East <-> West
    portals3D[1].oppositePortal = portals3D[0]
    portals3D[2].oppositePortal = portals3D[3]  // North <-> South
    portals3D[3].oppositePortal = portals3D[2]
    portals3D[4].oppositePortal = portals3D[5]  // Top <-> Bottom
    portals3D[5].oppositePortal = portals3D[4]

    // Calculate tangent and bitangent vectors for each portal
    FOR EACH portal IN portals3D DO
        CALL CalculatePortalTangents(portal)
        portal.isActive = TRUE
    END FOR
END

SUBROUTINE: CalculatePortalTangents
INPUT: portal (Portal3D)
BEGIN
    // Calculate orthogonal tangent vectors for portal plane
    IF portal.normal.y > 0.8 OR portal.normal.y < -0.8 THEN
        // Vertical portal (top/bottom)
        portal.tangent = (1, 0, 0)
        portal.bitangent = CrossProduct(portal.normal, portal.tangent)
    ELSE
        // Horizontal portal (sides)
        portal.tangent = (0, 1, 0)
        portal.bitangent = CrossProduct(portal.normal, portal.tangent)
    END IF

    // Normalize vectors
    portal.tangent = Normalize(portal.tangent)
    portal.bitangent = Normalize(portal.bitangent)
END
```

### 1.2 Vertical Portal Momentum Preservation

```
ALGORITHM: ProcessVerticalPortalTransition
INPUT: player (Player), sourcePortal (Portal3D), targetPortal (Portal3D)
OUTPUT: player state updated with gravitational considerations

PRECONDITIONS:
    - sourcePortal.portalType = VERTICAL_Y_POS OR VERTICAL_Y_NEG
    - targetPortal = sourcePortal.oppositePortal

BEGIN
    // Capture current momentum state
    currentMomentum = CaptureMomentumState(player)

    // Apply gravitational compensation
    IF sourcePortal.portalType = VERTICAL_Y_POS THEN
        // Falling through top portal
        gravitationalBonus = CalculateGravitationalBonus(player.velocity.y)
        currentMomentum.linearVelocity.y *= VERTICAL_GRAVITY_FACTOR
        currentMomentum.kineticEnergy += gravitationalBonus
    ELSE IF sourcePortal.portalType = VERTICAL_Y_NEG THEN
        // Rising through bottom portal
        gravitationalPenalty = CalculateGravitationalPenalty(player.velocity.y)
        currentMomentum.linearVelocity.y *= VERTICAL_GRAVITY_FACTOR
        currentMomentum.kineticEnergy -= gravitationalPenalty
    END IF

    // Preserve angular momentum through vertical transitions
    preservedAngularMomentum = currentMomentum.angularMomentum * ANGULAR_MOMENTUM_DAMPENING

    // Calculate destination position
    destinationPosition = CalculateVerticalPortalDestination(
        sourcePortal,
        targetPortal,
        player.position
    )

    // Apply smooth transition
    CALL ExecutePortalTransition(player, destinationPosition, currentMomentum)

    // Apply preserved angular momentum
    player.angularVelocity = preservedAngularMomentum / player.momentOfInertia
END

ALGORITHM: CalculateGravitationalBonus
INPUT: verticalVelocity (Float)
OUTPUT: energy bonus from gravitational acceleration

BEGIN
    // Energy gained from falling (converted to kinetic energy)
    timeInFreefall = Abs(verticalVelocity) / Abs(gravitationalField.y)
    gravitationalWork = 0.5 * player.mass * gravitationalField.y * timeInFreefall

    RETURN gravitationalWork
END

ALGORITHM: CalculateVerticalPortalDestination
INPUT: source (Portal3D), target (Portal3D), playerPos (Vector3)
OUTPUT: destination position accounting for portal orientation

BEGIN
    // Calculate relative position from source portal
    relativePos = playerPos - source.position

    // Project onto portal plane
    tangentComponent = DotProduct(relativePos, source.tangent)
    bitangentComponent = DotProduct(relativePos, source.bitangent)

    // Reconstruct position at target portal
    destinationPos = target.position +
                    (tangentComponent * target.tangent) +
                    (bitangentComponent * target.bitangent)

    // Add offset from portal surface
    destinationPos += target.normal * PORTAL_EXIT_OFFSET

    RETURN destinationPos
END
```

### 1.3 Angular Momentum Conservation

```
ALGORITHM: ConserveAngularMomentum
INPUT: player (Player), sourcePortal (Portal3D), targetPortal (Portal3D)
OUTPUT: angular velocity adjusted for portal transition

DATA STRUCTURES:
    AngularMomentumVector: STRUCT {
        localX: Float,      // Roll relative to portal
        localY: Float,      // Pitch relative to portal
        localZ: Float       // Yaw relative to portal
    }

BEGIN
    // Capture current angular velocity in world space
    worldAngularVelocity = player.angularVelocity

    // Transform to source portal local space
    sourceLocalAngular = TransformToPortalSpace(worldAngularVelocity, sourcePortal)

    // Apply conservation laws with dampening
    conservedAngular = AngularMomentumVector {
        localX: sourceLocalAngular.x * ANGULAR_MOMENTUM_DAMPENING,
        localY: sourceLocalAngular.y * ANGULAR_MOMENTUM_DAMPENING,
        localZ: sourceLocalAngular.z * ANGULAR_MOMENTUM_DAMPENING
    }

    // Transform back to world space at target portal
    targetWorldAngular = TransformFromPortalSpace(conservedAngular, targetPortal)

    // Apply to player
    player.angularVelocity = targetWorldAngular

    // Update angular momentum for physics consistency
    player.angularMomentum = player.momentOfInertia * player.angularVelocity
END

ALGORITHM: TransformToPortalSpace
INPUT: worldVector (Vector3), portal (Portal3D)
OUTPUT: vector in portal local coordinate system

BEGIN
    // Create transformation matrix from portal orientation
    transformMatrix = CreateMatrixFromVectors(
        portal.tangent,
        portal.bitangent,
        portal.normal
    )

    // Transform world vector to portal space
    localVector = TransformVector(worldVector, transformMatrix)

    RETURN localVector
END

ALGORITHM: TransformFromPortalSpace
INPUT: localVector (AngularMomentumVector), portal (Portal3D)
OUTPUT: vector in world coordinate system

BEGIN
    // Create inverse transformation matrix
    inverseMatrix = CreateMatrixFromVectors(
        portal.tangent,
        portal.bitangent,
        portal.normal
    ).Inverse()

    // Convert local angular momentum to Vector3
    localVector3 = Vector3(
        localVector.localX,
        localVector.localY,
        localVector.localZ
    )

    // Transform to world space
    worldVector = TransformVector(localVector3, inverseMatrix)

    RETURN worldVector
END
```

## 2. Barrier Collision Detection System

### 2.1 Dynamic Collision Shapes

```
ALGORITHM: BarrierCollisionDetectionSystem
INPUT: none
OUTPUT: collision detection for all barrier states

DATA STRUCTURES:
    CollisionBarrier: STRUCT {
        barrierID: String,
        position: Vector3,
        orientation: Quaternion,
        collisionShape: CollisionShape,
        barrierState: BarrierState,
        health: Float,
        maxHealth: Float,
        damageThreshold: Float,
        isDestructible: Boolean
    }

    CollisionShape: UNION {
        boxShape: BoxCollider,
        sphereShape: SphereCollider,
        meshShape: MeshCollider,
        convexShape: ConvexCollider
    }

    BarrierState: ENUM {
        SOLID,              // Full collision, no deformation
        CRACKED,           // Partial collision, reduced strength
        WEAKENED,          // High collision response, low threshold
        ENERGY_BARRIER,    // Special collision with energy properties
        DESTROYED          // No collision, visual debris only
    }

    CollisionInfo: STRUCT {
        impactPoint: Vector3,
        impactNormal: Vector3,
        impactVelocity: Float,
        relativeVelocity: Vector3,
        penetrationDepth: Float,
        collisionTime: Float
    }

GLOBAL VARIABLES:
    barrierColliders: Array<CollisionBarrier>
    collisionGrid: SpatialHashGrid
    activeCollisions: Array<CollisionInfo>

BEGIN BarrierCollisionDetectionSystem
    CALL InitializeBarrierColliders()
    CALL BuildSpatialGrid()

    WHILE gameActive DO
        CALL UpdateSpatialGrid()
        CALL DetectCollisions()
        CALL ProcessCollisionResponses()
        CALL UpdateBarrierStates()

        WAIT FOR next physics frame
    END WHILE
END

ALGORITHM: DetectCollisions
INPUT: none
OUTPUT: all collisions detected and stored

BEGIN
    activeCollisions.clear()

    FOR EACH player IN activePlayers DO
        // Get potential collision candidates from spatial grid
        candidates = collisionGrid.GetCandidates(player.position, player.boundingRadius)

        FOR EACH barrier IN candidates DO
            IF barrier.barrierState != DESTROYED THEN
                collision = TestCollision(player, barrier)

                IF collision.hasCollision THEN
                    collisionInfo = CalculateCollisionInfo(player, barrier, collision)
                    activeCollisions.append(collisionInfo)

                    // Predict future collision for smooth response
                    futureCollision = PredictCollision(player, barrier, COLLISION_PREDICTION_TIME)
                    IF futureCollision.hasCollision THEN
                        CALL PrepareCollisionResponse(player, barrier, futureCollision)
                    END IF
                END IF
            END IF
        END FOR
    END FOR
END

ALGORITHM: TestCollision
INPUT: player (Player), barrier (CollisionBarrier)
OUTPUT: collision test result with penetration data

BEGIN
    collisionResult = CollisionResult {
        hasCollision: FALSE,
        penetrationDepth: 0.0,
        contactPoint: Vector3.ZERO,
        contactNormal: Vector3.ZERO
    }

    SWITCH barrier.collisionShape.type
        CASE BOX_COLLIDER:
            collisionResult = TestBoxCollision(player.collider, barrier.collisionShape.boxShape)
        CASE SPHERE_COLLIDER:
            collisionResult = TestSphereCollision(player.collider, barrier.collisionShape.sphereShape)
        CASE MESH_COLLIDER:
            collisionResult = TestMeshCollision(player.collider, barrier.collisionShape.meshShape)
        CASE CONVEX_COLLIDER:
            collisionResult = TestConvexCollision(player.collider, barrier.collisionShape.convexShape)
    END SWITCH

    RETURN collisionResult
END

ALGORITHM: CalculateCollisionInfo
INPUT: player (Player), barrier (CollisionBarrier), collision (CollisionResult)
OUTPUT: comprehensive collision information

BEGIN
    // Calculate impact velocity
    relativeVelocity = player.velocity - barrier.velocity
    impactVelocity = DotProduct(relativeVelocity, collision.contactNormal)

    collisionInfo = CollisionInfo {
        impactPoint: collision.contactPoint,
        impactNormal: collision.contactNormal,
        impactVelocity: Abs(impactVelocity),
        relativeVelocity: relativeVelocity,
        penetrationDepth: collision.penetrationDepth,
        collisionTime: GetCurrentTime()
    }

    RETURN collisionInfo
END
```

### 2.2 Velocity-Based Damage Calculation

```
ALGORITHM: CalculateCollisionDamage
INPUT: player (Player), barrier (CollisionBarrier), collision (CollisionInfo)
OUTPUT: damage amount and type applied to player

CONSTANTS:
    MIN_DAMAGE_VELOCITY = 5.0          // Minimum velocity for damage
    MAX_DAMAGE_VELOCITY = 50.0         // Velocity for maximum damage
    BASE_DAMAGE_MULTIPLIER = 2.0       // Base damage scaling
    MASS_DAMAGE_FACTOR = 0.1           // How much mass affects damage
    ANGLE_DAMAGE_MODIFIER = 0.8        // Damage reduction for glancing blows

DATA STRUCTURES:
    DamageInfo: STRUCT {
        damageAmount: Float,
        damageType: DamageType,
        impactForce: Vector3,
        impactPoint: Vector3,
        penetration: Float,
        causedByBarrier: Boolean
    }

    DamageType: ENUM {
        COLLISION_IMPACT,      // Direct collision damage
        PENETRATION_TRAUMA,    // Damage from deep penetration
        VELOCITY_SHOCK,        // High-speed impact damage
        BARRIER_ENERGY,        // Energy barrier specific damage
        SECONDARY_DEBRIS       // Damage from barrier fragments
    }

BEGIN
    // Check if velocity exceeds minimum threshold
    IF collision.impactVelocity < MIN_DAMAGE_VELOCITY THEN
        RETURN NoDamage()
    END IF

    // Calculate base damage from velocity
    velocityRatio = Clamp(
        collision.impactVelocity / MAX_DAMAGE_VELOCITY,
        0.0, 1.0
    )

    baseDamage = velocityRatio * BASE_DAMAGE_MULTIPLIER * player.maxHealth * 0.1

    // Apply mass-based scaling
    massMultiplier = 1.0 + (player.mass * MASS_DAMAGE_FACTOR)
    massDamage = baseDamage * massMultiplier

    // Apply angle-based damage modification
    impactAngle = CalculateImpactAngle(collision.relativeVelocity, collision.impactNormal)
    angleMultiplier = Lerp(ANGLE_DAMAGE_MODIFIER, 1.0, impactAngle)
    angleDamage = massDamage * angleMultiplier

    // Apply barrier-specific modifiers
    barrierDamage = ApplyBarrierDamageModifiers(angleDamage, barrier, collision)

    // Apply penetration-based damage
    penetrationDamage = CalculatePenetrationDamage(collision.penetrationDepth, barrier)

    totalDamage = barrierDamage + penetrationDamage

    // Determine damage type
    damageType = DetermineDamageType(collision, barrier)

    damageInfo = DamageInfo {
        damageAmount: totalDamage,
        damageType: damageType,
        impactForce: collision.relativeVelocity * player.mass,
        impactPoint: collision.impactPoint,
        penetration: collision.penetrationDepth,
        causedByBarrier: TRUE
    }

    RETURN damageInfo
END

ALGORITHM: ApplyBarrierDamageModifiers
INPUT: damage (Float), barrier (CollisionBarrier), collision (CollisionInfo)
OUTPUT: damage modified by barrier properties

BEGIN
    modifiedDamage = damage

    SWITCH barrier.barrierState
        CASE SOLID:
            modifiedDamage *= 1.0      // Full damage
        CASE CRACKED:
            modifiedDamage *= 0.8      // Reduced damage
        CASE WEAKENED:
            modifiedDamage *= 1.2      // Increased damage due to sharp edges
        CASE ENERGY_BARRIER:
            modifiedDamage *= 0.6      // Energy barriers are softer
            modifiedDamage += CalculateEnergyDamage(collision)
        CASE DESTROYED:
            modifiedDamage = 0.0       // No damage from destroyed barriers
    END SWITCH

    // Apply barrier health as damage modifier
    healthRatio = barrier.health / barrier.maxHealth
    modifiedDamage *= (0.5 + (healthRatio * 0.5))  // 50-100% damage based on health

    RETURN modifiedDamage
END

ALGORITHM: CalculatePenetrationDamage
INPUT: penetrationDepth (Float), barrier (CollisionBarrier)
OUTPUT: additional damage from deep penetration

CONSTANTS:
    PENETRATION_DAMAGE_THRESHOLD = 0.5  // Minimum penetration for damage
    MAX_PENETRATION_DAMAGE = 20.0       // Maximum penetration damage

BEGIN
    IF penetrationDepth < PENETRATION_DAMAGE_THRESHOLD THEN
        RETURN 0.0
    END IF

    penetrationRatio = Clamp(
        penetrationDepth / barrier.thickness,
        0.0, 1.0
    )

    penetrationDamage = penetrationRatio * MAX_PENETRATION_DAMAGE

    RETURN penetrationDamage
END

ALGORITHM: DetermineDamageType
INPUT: collision (CollisionInfo), barrier (CollisionBarrier)
OUTPUT: appropriate damage type for the collision

BEGIN
    IF collision.impactVelocity > 30.0 THEN
        RETURN VELOCITY_SHOCK
    ELSE IF collision.penetrationDepth > 1.0 THEN
        RETURN PENETRATION_TRAUMA
    ELSE IF barrier.barrierState = ENERGY_BARRIER THEN
        RETURN BARRIER_ENERGY
    ELSE IF barrier.barrierState = DESTROYED THEN
        RETURN SECONDARY_DEBRIS
    ELSE
        RETURN COLLISION_IMPACT
    END IF
END
```

## 3. Rebound Physics System

### 3.1 Elastic Collision Response

```
ALGORITHM: CalculateElasticRebound
INPUT: player (Player), barrier (CollisionBarrier), collision (CollisionInfo)
OUTPUT: rebound velocity and angular effects applied

CONSTANTS:
    COEFFICIENT_OF_RESTITUTION = 0.7   // Energy retention in bounce
    FRICTION_COEFFICIENT = 0.3         // Surface friction
    SPIN_TRANSFER_FACTOR = 0.2         // How much spin transfers from collision
    ENERGY_LOSS_FACTOR = 0.1           // Energy lost to deformation/sound

DATA STRUCTURES:
    ReboundResult: STRUCT {
        newVelocity: Vector3,
        newAngularVelocity: Vector3,
        energyLoss: Float,
        reboundForce: Vector3,
        spinTransfer: Vector3
    }

BEGIN
    // Separate velocity components
    normalVelocity = DotProduct(collision.relativeVelocity, collision.impactNormal)
    tangentialVelocity = collision.relativeVelocity - (normalVelocity * collision.impactNormal)

    // Calculate elastic rebound in normal direction
    reboundNormalVelocity = -normalVelocity * COEFFICIENT_OF_RESTITUTION

    // Apply friction to tangential velocity
    frictionForce = tangentialVelocity * FRICTION_COEFFICIENT
    reboundTangentialVelocity = tangentialVelocity - frictionForce

    // Combine velocities
    reboundVelocity = (reboundNormalVelocity * collision.impactNormal) + reboundTangentialVelocity

    // Apply energy conservation
    originalKineticEnergy = 0.5 * player.mass * MagnitudeSquared(collision.relativeVelocity)
    newKineticEnergy = 0.5 * player.mass * MagnitudeSquared(reboundVelocity)
    energyLoss = originalKineticEnergy - newKineticEnergy

    // Adjust for energy loss
    energyScale = Sqrt((originalKineticEnergy - (energyLoss * ENERGY_LOSS_FACTOR)) / newKineticEnergy)
    finalReboundVelocity = reboundVelocity * energyScale

    // Calculate angular effects from off-center impacts
    reboundAngularVelocity = CalculateReboundAngularVelocity(player, collision)

    reboundResult = ReboundResult {
        newVelocity: finalReboundVelocity,
        newAngularVelocity: reboundAngularVelocity,
        energyLoss: energyLoss,
        reboundForce: finalReboundVelocity * player.mass,
        spinTransfer: CalculateSpinTransfer(collision, barrier)
    }

    RETURN reboundResult
END

ALGORITHM: CalculateReboundAngularVelocity
INPUT: player (Player), collision (CollisionInfo)
OUTPUT: angular velocity from collision impact

BEGIN
    // Calculate impact moment arm
    centerOfMass = player.position
    impactArm = collision.impactPoint - centerOfMass

    // Calculate torque from impact
    impactTorque = CrossProduct(impactArm, collision.relativeVelocity * player.mass)

    // Apply torque to angular velocity
    angularImpulse = impactTorque / player.momentOfInertia
    newAngularVelocity = player.angularVelocity + angularImpulse

    // Limit angular velocity to prevent excessive spinning
    maxAngularVelocity = 10.0  // radians per second
    newAngularVelocity = ClampMagnitude(newAngularVelocity, maxAngularVelocity)

    RETURN newAngularVelocity
END

ALGORITHM: ApplyReboundEffects
INPUT: player (Player), reboundResult (ReboundResult), collision (CollisionInfo)
OUTPUT: player state updated with rebound physics

BEGIN
    // Apply new velocities
    player.velocity = reboundResult.newVelocity
    player.angularVelocity = reboundResult.newAngularVelocity

    // Update momentum for consistency
    player.linearMomentum = player.velocity * player.mass
    player.angularMomentum = player.angularVelocity * player.momentOfInertia

    // Apply spin transfer effects
    player.angularVelocity += reboundResult.spinTransfer * SPIN_TRANSFER_FACTOR

    // Create rebound force effects
    CALL TriggerReboundEffects(collision.impactPoint, reboundResult.reboundForce)

    // Update player stability
    stabilityLoss = CalculateStabilityLoss(reboundResult.energyLoss, collision.impactVelocity)
    player.stability -= stabilityLoss

    // Apply temporary disorientation effect
    disorientation = CalculateDisorientation(reboundResult.energyLoss)
    CALL ApplyDisorientationEffect(player, disorientation)
END

ALGORITHM: CalculateStabilityLoss
INPUT: energyLoss (Float), impactVelocity (Float)
OUTPUT: stability reduction from collision

CONSTANTS:
    STABILITY_LOSS_FACTOR = 0.1
    MAX_STABILITY_LOSS = 30.0

BEGIN
    baseLoss = energyLoss * STABILITY_LOSS_FACTOR
    velocityMultiplier = Clamp(impactVelocity / MAX_DAMAGE_VELOCITY, 0.0, 1.0)
    totalLoss = baseLoss * velocityMultiplier

    RETURN Clamp(totalLoss, 0.0, MAX_STABILITY_LOSS)
END
```

### 3.2 Ship Rotation Effects

```
ALGORITHM: ProcessOffCenterImpacts
INPUT: player (Player), collision (CollisionInfo), barrier (CollisionBarrier)
OUTPUT: realistic rotation effects from impact location

DATA STRUCTURES:
    RotationEffect: STRUCT {
        rollTorque: Float,      // Rotation around forward axis
        pitchTorque: Float,     // Rotation around side axis
        yawTorque: Float,       // Rotation around vertical axis
        momentArm: Vector3,     // Distance from center of mass
        impactStrength: Float   // Intensity of rotational effect
    }

BEGIN
    // Calculate impact relative to center of mass
    centerOfMass = player.GetCenterOfMass()
    impactOffset = collision.impactPoint - centerOfMass

    // Transform impact to local player coordinates
    localImpact = TransformToLocalSpace(impactOffset, player.orientation)

    // Calculate rotational effects in local space
    rollTorque = CalculateRollFromImpact(localImpact, collision.impactVelocity)
    pitchTorque = CalculatePitchFromImpact(localImpact, collision.impactVelocity)
    yawTorque = CalculateYawFromImpact(localImpact, collision.impactVelocity)

    rotationEffect = RotationEffect {
        rollTorque: rollTorque,
        pitchTorque: pitchTorque,
        yawTorque: yawTorque,
        momentArm: impactOffset,
        impactStrength: collision.impactVelocity / MAX_DAMAGE_VELOCITY
    }

    // Apply rotation effects to player
    CALL ApplyRotationEffects(player, rotationEffect)

    // Add visual feedback for off-center impacts
    CALL TriggerOffCenterImpactEffects(collision.impactPoint, rotationEffect)
END

ALGORITHM: CalculateRollFromImpact
INPUT: localImpact (Vector3), impactVelocity (Float)
OUTPUT: roll torque around forward axis

BEGIN
    // Roll is caused by vertical offset from center line
    rollArm = localImpact.y  // Vertical offset
    rollDirection = Sign(rollArm)

    rollTorque = rollDirection * impactVelocity * Abs(rollArm) * 0.1

    RETURN rollTorque
END

ALGORITHM: CalculatePitchFromImpact
INPUT: localImpact (Vector3), impactVelocity (Float)
OUTPUT: pitch torque around side axis

BEGIN
    // Pitch is caused by forward/backward offset
    pitchArm = localImpact.z  // Forward/backward offset
    pitchDirection = Sign(pitchArm)

    pitchTorque = pitchDirection * impactVelocity * Abs(pitchArm) * 0.15

    RETURN pitchTorque
END

ALGORITHM: CalculateYawFromImpact
INPUT: localImpact (Vector3), impactVelocity (Float)
OUTPUT: yaw torque around vertical axis

BEGIN
    // Yaw is caused by side offset from centerline
    yawArm = localImpact.x  // Side offset
    yawDirection = Sign(yawArm)

    yawTorque = yawDirection * impactVelocity * Abs(yawArm) * 0.12

    RETURN yawTorque
END

ALGORITHM: ApplyRotationEffects
INPUT: player (Player), effect (RotationEffect)
OUTPUT: player rotation state updated

BEGIN
    // Convert torques to angular acceleration
    rollAcceleration = effect.rollTorque / player.momentOfInertia
    pitchAcceleration = effect.pitchTorque / player.momentOfInertia
    yawAcceleration = effect.yawTorque / player.momentOfInertia

    // Apply angular accelerations
    player.angularVelocity.x += rollAcceleration * deltaTime
    player.angularVelocity.y += pitchAcceleration * deltaTime
    player.angularVelocity.z += yawAcceleration * deltaTime

    // Add stabilization forces to prevent excessive spinning
    stabilizationForce = CalculateStabilizationForce(player.angularVelocity)
    player.angularVelocity += stabilizationForce * deltaTime

    // Apply rotational dampening
    player.angularVelocity *= ANGULAR_DAMPENING_FACTOR
END

ALGORITHM: CalculateStabilizationForce
INPUT: currentAngularVelocity (Vector3)
OUTPUT: force to stabilize excessive rotation

CONSTANTS:
    MAX_SAFE_ANGULAR_VELOCITY = 5.0
    STABILIZATION_STRENGTH = 2.0

BEGIN
    stabilizationForce = Vector3.ZERO
    angularMagnitude = Magnitude(currentAngularVelocity)

    IF angularMagnitude > MAX_SAFE_ANGULAR_VELOCITY THEN
        // Apply counter-rotation force
        excessRotation = angularMagnitude - MAX_SAFE_ANGULAR_VELOCITY
        stabilizationDirection = -Normalize(currentAngularVelocity)
        stabilizationForce = stabilizationDirection * excessRotation * STABILIZATION_STRENGTH
    END IF

    RETURN stabilizationForce
END
```

## 4. Mobile Performance Optimization

### 4.1 Efficient Collision Detection

```
ALGORITHM: MobileOptimizedCollisionDetection
INPUT: none
OUTPUT: collision detection optimized for mobile devices

CONSTANTS:
    COLLISION_CHECK_INTERVAL_MS = 16    // ~60 FPS collision checks
    LOD_DISTANCE_NEAR = 50.0           // Full detail collision
    LOD_DISTANCE_MEDIUM = 150.0        // Reduced detail collision
    LOD_DISTANCE_FAR = 300.0           // Simplified collision
    MAX_COLLISION_CHECKS_PER_FRAME = 20 // Limit checks per frame

DATA STRUCTURES:
    CollisionLOD: ENUM {
        FULL_DETAIL,        // Full mesh collision
        MEDIUM_DETAIL,      // Simplified convex collision
        LOW_DETAIL,         // Sphere/box collision only
        DISABLED            // No collision checking
    }

    MobileCollisionGrid: STRUCT {
        cellSize: Float,
        grid: 2D Array of CollisionCell,
        updateQueue: Queue<CollisionCell>,
        frameCollisionCount: Integer
    }

GLOBAL VARIABLES:
    mobileGrid: MobileCollisionGrid
    lastCollisionUpdate: Long
    collisionBudget: Integer

BEGIN MobileOptimizedCollisionDetection
    currentTime = GetCurrentTimeMS()

    IF currentTime - lastCollisionUpdate < COLLISION_CHECK_INTERVAL_MS THEN
        RETURN  // Skip frame to maintain performance
    END IF

    lastCollisionUpdate = currentTime
    collisionBudget = MAX_COLLISION_CHECKS_PER_FRAME

    // Process collision grid by priority
    CALL ProcessHighPriorityCollisions()
    CALL ProcessMediumPriorityCollisions()
    CALL ProcessLowPriorityCollisions()
END

ALGORITHM: ProcessHighPriorityCollisions
INPUT: none
OUTPUT: critical collisions processed first

BEGIN
    FOR EACH player IN activePlayers DO
        IF collisionBudget <= 0 THEN BREAK

        // Always check player-barrier collisions at full detail
        nearbyBarriers = GetNearbyBarriers(player.position, LOD_DISTANCE_NEAR)

        FOR EACH barrier IN nearbyBarriers DO
            IF collisionBudget <= 0 THEN BREAK

            collision = TestCollisionLOD(player, barrier, FULL_DETAIL)
            IF collision.hasCollision THEN
                CALL ProcessCollisionImmediate(player, barrier, collision)
            END IF

            collisionBudget--
        END FOR
    END FOR
END

ALGORITHM: TestCollisionLOD
INPUT: player (Player), barrier (CollisionBarrier), lod (CollisionLOD)
OUTPUT: collision result at specified detail level

BEGIN
    SWITCH lod
        CASE FULL_DETAIL:
            RETURN TestPreciseCollision(player, barrier)
        CASE MEDIUM_DETAIL:
            RETURN TestConvexCollision(player, barrier)
        CASE LOW_DETAIL:
            RETURN TestBoundingBoxCollision(player, barrier)
        CASE DISABLED:
            RETURN NoCollision()
    END SWITCH
END

ALGORITHM: DetermineLODLevel
INPUT: playerPosition (Vector3), barrierPosition (Vector3)
OUTPUT: appropriate LOD level based on distance

BEGIN
    distance = Distance(playerPosition, barrierPosition)

    IF distance <= LOD_DISTANCE_NEAR THEN
        RETURN FULL_DETAIL
    ELSE IF distance <= LOD_DISTANCE_MEDIUM THEN
        RETURN MEDIUM_DETAIL
    ELSE IF distance <= LOD_DISTANCE_FAR THEN
        RETURN LOW_DETAIL
    ELSE
        RETURN DISABLED
    END IF
END
```

### 4.2 Memory-Efficient Collision Shape Management

```
ALGORITHM: CollisionShapeMemoryManager
INPUT: none
OUTPUT: optimized memory usage for collision shapes

DATA STRUCTURES:
    ShapePool: STRUCT {
        availableShapes: Array<CollisionShape>,
        usedShapes: Array<CollisionShape>,
        memoryUsed: Integer,
        memoryLimit: Integer
    }

    CollisionShapeCache: STRUCT {
        shapesByLOD: Map<LODLevel, Array<CollisionShape>>,
        memoryFootprint: Map<CollisionShape, Integer>,
        accessFrequency: Map<CollisionShape, Integer>
    }

GLOBAL VARIABLES:
    shapePool: ShapePool
    shapeCache: CollisionShapeCache
    memoryPressure: Float

BEGIN CollisionShapeMemoryManager
    // Monitor memory pressure
    currentMemory = GetCurrentMemoryUsage()
    memoryPressure = currentMemory / MEMORY_LIMIT

    IF memoryPressure > 0.8 THEN
        CALL TrimCollisionShapes()
    END IF

    // Update shape cache based on usage
    CALL UpdateShapeCache()

    // Preload shapes for next frame
    CALL PreloadNearbyShapes()
END

ALGORITHM: TrimCollisionShapes
INPUT: none
OUTPUT: memory freed by removing unused shapes

BEGIN
    memoryToFree = (memoryPressure - 0.7) * MEMORY_LIMIT
    memoryFreed = 0

    // Sort shapes by access frequency (LRU)
    sortedShapes = SortByAccessFrequency(shapeCache.usedShapes)

    FOR EACH shape IN sortedShapes DO
        IF memoryFreed >= memoryToFree THEN BREAK

        IF shape.lastAccess < GetCurrentTime() - SHAPE_TIMEOUT THEN
            memorySize = shapeCache.memoryFootprint[shape]
            CALL FreeCollisionShape(shape)
            memoryFreed += memorySize
        END IF
    END FOR

    // Update memory tracking
    shapePool.memoryUsed -= memoryFreed
END

ALGORITHM: GetOptimalCollisionShape
INPUT: barrier (CollisionBarrier), requiredLOD (CollisionLOD)
OUTPUT: best collision shape for current conditions

BEGIN
    // Check cache first
    cachedShape = shapeCache.shapesByLOD[requiredLOD].Find(barrier.barrierID)

    IF cachedShape != NULL THEN
        // Update access frequency
        shapeCache.accessFrequency[cachedShape]++
        RETURN cachedShape
    END IF

    // Generate shape if not cached
    generatedShape = GenerateCollisionShape(barrier, requiredLOD)

    // Cache if memory allows
    IF shapePool.memoryUsed < shapePool.memoryLimit THEN
        CALL CacheCollisionShape(generatedShape, requiredLOD)
    END IF

    RETURN generatedShape
END

ALGORITHM: GenerateCollisionShape
INPUT: barrier (CollisionBarrier), lod (CollisionLOD)
OUTPUT: collision shape optimized for LOD level

BEGIN
    SWITCH lod
        CASE FULL_DETAIL:
            RETURN CreateMeshCollider(barrier.mesh)
        CASE MEDIUM_DETAIL:
            RETURN CreateConvexHull(barrier.mesh, MEDIUM_VERTEX_COUNT)
        CASE LOW_DETAIL:
            bounds = CalculateBounds(barrier.mesh)
            RETURN CreateBoxCollider(bounds)
        CASE DISABLED:
            RETURN NULL
    END SWITCH
END
```

## 5. Integration with Zone Mechanics

### 5.1 Portal-Barrier Interaction

```
ALGORITHM: PortalBarrierIntegration
INPUT: none
OUTPUT: seamless integration between portals and barriers

DATA STRUCTURES:
    PortalBarrierZone: STRUCT {
        portal: Portal3D,
        associatedBarriers: Array<CollisionBarrier>,
        barrierStates: Array<BarrierState>,
        transitionEffects: Array<VisualEffect>
    }

BEGIN
    FOR EACH portalZone IN portalBarrierZones DO
        // Update barrier states based on portal activity
        IF portalZone.portal.isActive THEN
            CALL EnableBarrierCollisions(portalZone.associatedBarriers)
        ELSE
            CALL DisableBarrierCollisions(portalZone.associatedBarriers)
        END IF

        // Handle players transitioning through portal barriers
        FOR EACH player IN GetPlayersNearPortal(portalZone.portal) DO
            CALL ProcessPortalBarrierTransition(player, portalZone)
        END FOR
    END FOR
END

ALGORITHM: ProcessPortalBarrierTransition
INPUT: player (Player), portalZone (PortalBarrierZone)
OUTPUT: player safely transitioned through portal with barrier collision

BEGIN
    // Check if player is colliding with portal barriers
    FOR EACH barrier IN portalZone.associatedBarriers DO
        collision = TestCollision(player, barrier)

        IF collision.hasCollision THEN
            // Calculate damage from barrier collision
            damageInfo = CalculateCollisionDamage(player, barrier, collision)

            // Apply damage before portal transition
            CALL ApplyDamage(player, damageInfo)

            // Calculate rebound effects
            reboundResult = CalculateElasticRebound(player, barrier, collision)

            // Check if player still has enough velocity for portal transition
            IF Magnitude(reboundResult.newVelocity) > MIN_PORTAL_VELOCITY THEN
                // Proceed with portal transition
                CALL ExecutePortalTransition(player, portalZone.portal.oppositePortal)
            ELSE
                // Apply rebound without portal transition
                CALL ApplyReboundEffects(player, reboundResult, collision)
            END IF
        END IF
    END FOR
END
```

## 6. Performance Metrics and Analysis

### 6.1 Physics Performance Monitoring

```
ALGORITHM: PhysicsPerformanceMonitor
INPUT: none
OUTPUT: comprehensive performance metrics

DATA STRUCTURES:
    PhysicsMetrics: STRUCT {
        portalTransitionsPerSecond: Float,
        collisionDetectionTime: Float,
        reboundCalculationTime: Float,
        memoryUsage: Integer,
        frameTimeAverage: Float,
        physicsTimePercentage: Float
    }

BEGIN
    metrics = PhysicsMetrics()

    // Collect timing data
    metrics.collisionDetectionTime = MeasureCollisionDetectionTime()
    metrics.reboundCalculationTime = MeasureReboundCalculationTime()
    metrics.frameTimeAverage = CalculateFrameTimeAverage()

    // Calculate performance ratios
    metrics.physicsTimePercentage =
        (metrics.collisionDetectionTime + metrics.reboundCalculationTime) /
        metrics.frameTimeAverage * 100.0

    // Monitor memory usage
    metrics.memoryUsage = GetPhysicsMemoryUsage()

    // Log metrics for analysis
    CALL LogPhysicsMetrics(metrics)

    // Auto-optimize if performance degrades
    IF metrics.physicsTimePercentage > 30.0 THEN
        CALL OptimizePhysicsPerformance()
    END IF
END
```

## Summary

This comprehensive 3D Portal Physics System provides:

**Key Features:**
- **Full 3D Portal Support**: Six boundary portals covering all spatial directions
- **Momentum Conservation**: Complete preservation of linear and angular momentum
- **Gravitational Effects**: Realistic handling of vertical portal transitions
- **Dynamic Barrier Collision**: Velocity-based damage and realistic rebound physics
- **Mobile Optimization**: LOD collision detection and memory management
- **Seamless Integration**: Coordinated portal and barrier mechanics

**Performance Benefits:**
- O(1) portal transition processing
- Adaptive LOD collision detection
- Memory-efficient collision shape management
- <30% physics frame time target
- Mobile-optimized spatial grid system

**Physics Accuracy:**
- Realistic elastic collision response
- Conservation of energy and momentum
- Off-center impact rotation effects
- Penetration-based damage calculation
- Gravitational compensation for vertical portals

The system ensures smooth, realistic physics interactions while maintaining high performance across a wide range of mobile devices.