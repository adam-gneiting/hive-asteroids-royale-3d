# Projectile Systems and Ballistic Physics

## Ballistic Trajectory Calculation

### ALGORITHM: CalculateBallisticTrajectory
**INPUT:** startPosition (Vector3), targetPosition (Vector3), muzzleVelocity (float), gravity (Vector3)
**OUTPUT:** trajectory (TrajectoryData)

```
ALGORITHM: CalculateBallisticTrajectory
INPUT: startPosition, targetPosition, muzzleVelocity, gravity
OUTPUT: trajectory

CONSTANTS:
    MAX_TRAJECTORY_TIME = 10.0   // Maximum flight time in seconds
    TRAJECTORY_STEP_SIZE = 0.1   // Time step for trajectory calculation
    GRAVITY_MAGNITUDE = 9.81     // Standard gravity (adjust for game feel)

BEGIN
    trajectory ← InitializeTrajectoryData()

    // Calculate displacement
    displacement ← targetPosition - startPosition
    horizontalDistance ← Length(Vector2(displacement.x, displacement.z))
    verticalDistance ← displacement.y

    // Calculate required launch angle for given muzzle velocity
    // Using: tan(2θ) = (v²·sin(2θ)) / (g·x) - 2·y/x
    discriminant ← (muzzleVelocity^4) - (GRAVITY_MAGNITUDE *
                   (GRAVITY_MAGNITUDE * horizontalDistance^2 + 2 * verticalDistance * muzzleVelocity^2))

    IF discriminant < 0 THEN
        // Target is unreachable with given muzzle velocity
        trajectory.isValid ← false
        RETURN trajectory
    END IF

    // Calculate two possible firing angles (high and low trajectory)
    angle1 ← ATAN((muzzleVelocity^2 + SQRT(discriminant)) / (GRAVITY_MAGNITUDE * horizontalDistance))
    angle2 ← ATAN((muzzleVelocity^2 - SQRT(discriminant)) / (GRAVITY_MAGNITUDE * horizontalDistance))

    // Choose lower angle for faster projectile (typical for games)
    launchAngle ← MIN(angle1, angle2)

    // Calculate launch direction
    horizontalDirection ← Normalize(Vector2(displacement.x, displacement.z))
    launchDirection ← Vector3(
        horizontalDirection.x * COS(launchAngle),
        SIN(launchAngle),
        horizontalDirection.y * COS(launchAngle)
    )

    // Calculate initial velocity vector
    trajectory.initialVelocity ← launchDirection * muzzleVelocity
    trajectory.launchAngle ← launchAngle
    trajectory.timeToTarget ← horizontalDistance / (muzzleVelocity * COS(launchAngle))

    // Generate trajectory points for visualization/collision prediction
    GenerateTrajectoryPoints(trajectory, startPosition, gravity)

    trajectory.isValid ← true
    RETURN trajectory
END

SUBROUTINE: GenerateTrajectoryPoints
INPUT: trajectory, startPosition, gravity
BEGIN
    trajectory.points ← Array<Vector3>()
    currentPosition ← startPosition
    currentVelocity ← trajectory.initialVelocity
    currentTime ← 0.0

    WHILE currentTime <= trajectory.timeToTarget AND currentTime <= MAX_TRAJECTORY_TIME DO
        trajectory.points.Append(currentPosition)

        // Update position and velocity using kinematic equations
        // p = p₀ + v₀t + ½gt²
        currentPosition ← startPosition + (trajectory.initialVelocity * currentTime) +
                         (0.5 * gravity * currentTime * currentTime)

        // v = v₀ + gt
        currentVelocity ← trajectory.initialVelocity + (gravity * currentTime)

        currentTime ← currentTime + TRAJECTORY_STEP_SIZE
    END WHILE
END
```

## Projectile Physics Simulation

### ALGORITHM: UpdateProjectilePhysics
**INPUT:** deltaTime (float), projectile (ProjectileState), environment (EnvironmentData)
**OUTPUT:** updatedProjectile (ProjectileState)

```
ALGORITHM: UpdateProjectilePhysics
INPUT: deltaTime, projectile, environment
OUTPUT: updatedProjectile

CONSTANTS:
    AIR_DENSITY = 1.225          // kg/m³ (standard air density)
    DRAG_COEFFICIENT = 0.47      // Sphere drag coefficient
    WIND_EFFECT_FACTOR = 0.1     // How much wind affects projectile

BEGIN
    // Phase 1: Apply gravity
    gravityForce ← environment.gravity * projectile.mass

    // Phase 2: Calculate air resistance (drag)
    relativeVelocity ← projectile.velocity - environment.windVelocity
    speedSquared ← LengthSquared(relativeVelocity)

    IF speedSquared > 0 THEN
        dragMagnitude ← 0.5 * AIR_DENSITY * DRAG_COEFFICIENT *
                       projectile.crossSectionalArea * speedSquared
        dragDirection ← -Normalize(relativeVelocity)
        dragForce ← dragDirection * dragMagnitude
    ELSE
        dragForce ← Vector3.ZERO
    END IF

    // Phase 3: Calculate wind effect
    windForce ← environment.windVelocity * WIND_EFFECT_FACTOR * projectile.mass

    // Phase 4: Apply forces (F = ma, so a = F/m)
    totalForce ← gravityForce + dragForce + windForce
    acceleration ← totalForce / projectile.mass

    // Phase 5: Update velocity and position (Verlet integration for stability)
    newVelocity ← projectile.velocity + (acceleration * deltaTime)
    averageVelocity ← (projectile.velocity + newVelocity) * 0.5

    projectile.velocity ← newVelocity
    projectile.position ← projectile.position + (averageVelocity * deltaTime)

    // Phase 6: Update projectile lifetime
    projectile.timeAlive ← projectile.timeAlive + deltaTime

    // Phase 7: Check if projectile should be destroyed
    IF projectile.timeAlive > projectile.maxLifetime OR
       Length(projectile.velocity) < projectile.minimumSpeed THEN
        projectile.isActive ← false
    END IF

    RETURN projectile
END
```

## Hit Registration and Network Lag Compensation

### ALGORITHM: LagCompensatedHitDetection
**INPUT:** shotData (ShotData), serverTime (float), playerStates (Array<PlayerState>)
**OUTPUT:** hitResult (HitResult)

```
ALGORITHM: LagCompensatedHitDetection
INPUT: shotData, serverTime, playerStates
OUTPUT: hitResult

CONSTANTS:
    MAX_LAG_COMPENSATION = 0.2   // Maximum lag compensation in seconds
    HITBOX_EXPANSION = 0.1       // Slight hitbox expansion for mobile friendliness

BEGIN
    hitResult ← InitializeHitResult()

    // Calculate the time when the shot was fired on the client
    compensationTime ← serverTime - shotData.clientTime
    compensationTime ← MIN(compensationTime, MAX_LAG_COMPENSATION)

    // Rewind player states to the time of the shot
    rewindTime ← serverTime - compensationTime
    rewindedStates ← Array<PlayerState>()

    FOR EACH player IN playerStates DO
        IF player.id ≠ shotData.shooterId THEN
            rewindedState ← RewindPlayerState(player, rewindTime)
            rewindedStates.Append(rewindedState)
        END IF
    END FOR

    // Perform hit detection using rewinded states
    FOR EACH target IN rewindedStates DO
        IF RaycastHitDetection(shotData.rayOrigin, shotData.rayDirection,
                              target, HITBOX_EXPANSION) THEN

            // Calculate hit distance for damage falloff
            hitDistance ← Distance(shotData.rayOrigin, target.position)

            // Validate hit (prevent impossible shots)
            IF ValidateHitGeometry(shotData, target, hitDistance) THEN
                hitResult.isHit ← true
                hitResult.targetId ← target.id
                hitResult.hitPoint ← CalculateHitPoint(shotData, target)
                hitResult.damage ← CalculateDamage(shotData.weaponType, hitDistance)
                hitResult.compensationApplied ← compensationTime
                BREAK  // First valid hit wins
            END IF
        END IF
    END FOR

    RETURN hitResult
END

SUBROUTINE: RewindPlayerState
INPUT: currentState, targetTime
OUTPUT: rewindedState

BEGIN
    // Find the closest recorded states before and after target time
    beforeState ← GetStateBeforeTime(currentState.history, targetTime)
    afterState ← GetStateAfterTime(currentState.history, targetTime)

    IF beforeState = null OR afterState = null THEN
        RETURN currentState  // Cannot rewind, use current state
    END IF

    // Interpolate between the two states
    timeDiff ← afterState.timestamp - beforeState.timestamp
    IF timeDiff > 0 THEN
        lerpFactor ← (targetTime - beforeState.timestamp) / timeDiff
        rewindedState ← InterpolatePlayerStates(beforeState, afterState, lerpFactor)
    ELSE
        rewindedState ← beforeState
    END IF

    RETURN rewindedState
END
```

## Hitscan vs Projectile Weapon Types

### ALGORITHM: ProcessWeaponFire
**INPUT:** weaponData (WeaponData), firePosition (Vector3), fireDirection (Vector3), shooterId (string)
**OUTPUT:** fireResult (WeaponFireResult)

```
ALGORITHM: ProcessWeaponFire
INPUT: weaponData, firePosition, fireDirection, shooterId
OUTPUT: fireResult

BEGIN
    fireResult ← InitializeFireResult()

    SWITCH weaponData.type
        CASE WEAPON_HITSCAN:
            fireResult ← ProcessHitscanWeapon(weaponData, firePosition, fireDirection, shooterId)

        CASE WEAPON_PROJECTILE:
            fireResult ← ProcessProjectileWeapon(weaponData, firePosition, fireDirection, shooterId)

        CASE WEAPON_BEAM:
            fireResult ← ProcessBeamWeapon(weaponData, firePosition, fireDirection, shooterId)

        DEFAULT:
            fireResult.success ← false
            fireResult.errorMessage ← "Unknown weapon type"
    END SWITCH

    RETURN fireResult
END

SUBROUTINE: ProcessHitscanWeapon
INPUT: weaponData, firePosition, fireDirection, shooterId
OUTPUT: fireResult

CONSTANTS:
    MAX_HITSCAN_RANGE = 1000.0   // Maximum range for hitscan weapons

BEGIN
    fireResult ← InitializeFireResult()

    // Immediate hit detection using raycast
    hitData ← RaycastAll(firePosition, fireDirection, MAX_HITSCAN_RANGE)

    // Filter hits (ignore shooter, check for obstacles)
    validHits ← Array<HitData>()
    FOR EACH hit IN hitData DO
        IF hit.objectId ≠ shooterId AND IsValidTarget(hit.objectType) THEN
            validHits.Append(hit)
        END IF
    END FOR

    // Process hits in order of distance
    SortByDistance(validHits)

    FOR EACH hit IN validHits DO
        // Check for penetration
        IF weaponData.penetration > 0 THEN
            damage ← CalculatePenetratedDamage(weaponData.baseDamage, hit.materialDensity)
            weaponData.penetration ← weaponData.penetration - hit.materialDensity

            IF weaponData.penetration <= 0 THEN
                fireResult.hits.Append(CreateHitResult(hit, damage))
                BREAK  // No more penetration
            ELSE
                fireResult.hits.Append(CreateHitResult(hit, damage))
                CONTINUE  // Continue through target
            END IF
        ELSE
            // No penetration, stop at first hit
            damage ← CalculateDamage(weaponData.baseDamage, hit.distance)
            fireResult.hits.Append(CreateHitResult(hit, damage))
            BREAK
        END IF
    END FOR

    fireResult.success ← true
    fireResult.isInstantaneous ← true

    RETURN fireResult
END

SUBROUTINE: ProcessProjectileWeapon
INPUT: weaponData, firePosition, fireDirection, shooterId
OUTPUT: fireResult

BEGIN
    fireResult ← InitializeFireResult()

    // Create projectile entity
    projectile ← CreateProjectile()
    projectile.id ← GenerateUniqueId()
    projectile.shooterId ← shooterId
    projectile.position ← firePosition
    projectile.velocity ← fireDirection * weaponData.muzzleVelocity
    projectile.mass ← weaponData.projectileMass
    projectile.damage ← weaponData.baseDamage
    projectile.maxLifetime ← weaponData.maxRange / weaponData.muzzleVelocity
    projectile.crossSectionalArea ← PI * (weaponData.projectileRadius^2)

    // Add projectile to simulation
    ProjectileManager.AddProjectile(projectile)

    fireResult.success ← true
    fireResult.isInstantaneous ← false
    fireResult.projectileId ← projectile.id

    RETURN fireResult
END
```

## Damage Calculation and Application

### ALGORITHM: CalculateProjectileDamage
**INPUT:** weaponData (WeaponData), distance (float), hitLocation (string), armorValue (float)
**OUTPUT:** finalDamage (float)

```
ALGORITHM: CalculateProjectileDamage
INPUT: weaponData, distance, hitLocation, armorValue
OUTPUT: finalDamage

CONSTANTS:
    DAMAGE_FALLOFF_START = 100.0  // Distance where damage falloff begins
    DAMAGE_FALLOFF_END = 500.0    // Distance where minimum damage is reached
    MIN_DAMAGE_MULTIPLIER = 0.3   // Minimum damage at max range
    HEADSHOT_MULTIPLIER = 2.0     // Damage multiplier for headshots
    TORSO_MULTIPLIER = 1.0        // Damage multiplier for body shots
    LIMB_MULTIPLIER = 0.8         // Damage multiplier for limb shots

BEGIN
    baseDamage ← weaponData.baseDamage

    // Phase 1: Apply distance-based damage falloff
    distanceMultiplier ← 1.0
    IF distance > DAMAGE_FALLOFF_START THEN
        falloffRange ← DAMAGE_FALLOFF_END - DAMAGE_FALLOFF_START
        falloffDistance ← MIN(distance - DAMAGE_FALLOFF_START, falloffRange)
        falloffPercent ← falloffDistance / falloffRange

        distanceMultiplier ← Lerp(1.0, MIN_DAMAGE_MULTIPLIER, falloffPercent)
    END IF

    // Phase 2: Apply hit location multiplier
    locationMultiplier ← TORSO_MULTIPLIER  // Default

    SWITCH hitLocation
        CASE "head":
            locationMultiplier ← HEADSHOT_MULTIPLIER
        CASE "torso":
            locationMultiplier ← TORSO_MULTIPLIER
        CASE "arm", "leg":
            locationMultiplier ← LIMB_MULTIPLIER
    END SWITCH

    // Phase 3: Apply armor damage reduction
    armorMultiplier ← 1.0
    IF armorValue > 0 THEN
        // Armor reduces damage based on armor rating
        armorReduction ← armorValue / (armorValue + 100.0)  // Diminishing returns
        armorMultiplier ← 1.0 - armorReduction
    END IF

    // Phase 4: Calculate final damage
    finalDamage ← baseDamage * distanceMultiplier * locationMultiplier * armorMultiplier

    // Ensure minimum damage
    finalDamage ← MAX(finalDamage, 1.0)

    RETURN finalDamage
END
```

## Complexity Analysis

### Time Complexity:
- **CalculateBallisticTrajectory**: O(t/s) where t = flight time, s = step size
- **UpdateProjectilePhysics**: O(1) - Constant time per projectile
- **LagCompensatedHitDetection**: O(p×h) where p = players, h = history length
- **ProcessWeaponFire**: O(h) for hitscan, O(1) for projectile where h = hit count

### Space Complexity:
- **Trajectory Points**: O(t/s) where t = max trajectory time
- **Projectile States**: O(n) where n = active projectiles
- **Player History**: O(p×h×f) where p = players, h = history length, f = frame rate

### Network Optimizations:
1. **Lag Compensation**: Rewind states up to 200ms to account for network latency
2. **Hit Validation**: Server-side validation prevents cheating
3. **Prediction**: Client-side projectile prediction for responsive gameplay
4. **Batching**: Batch multiple projectile updates per network packet
5. **Compression**: Use delta compression for projectile state updates

## Data Structures

```
STRUCTURE: ProjectileState
    id: string                  // Unique projectile identifier
    shooterId: string           // Player who fired the projectile
    position: Vector3           // Current world position
    velocity: Vector3           // Current velocity vector
    mass: float                 // Projectile mass
    damage: float               // Base damage value
    timeAlive: float            // Time since creation
    maxLifetime: float          // Maximum lifetime before destruction
    crossSectionalArea: float   // Area for drag calculation
    minimumSpeed: float         // Speed below which projectile is destroyed
    isActive: boolean           // Whether projectile is active

STRUCTURE: TrajectoryData
    initialVelocity: Vector3    // Launch velocity vector
    launchAngle: float          // Launch angle in radians
    timeToTarget: float         // Time to reach target
    points: Array<Vector3>      // Trajectory points for visualization
    isValid: boolean            // Whether trajectory is possible

STRUCTURE: ShotData
    shooterId: string           // Player who fired
    clientTime: float           // Client timestamp of shot
    rayOrigin: Vector3          // Shot origin point
    rayDirection: Vector3       // Shot direction
    weaponType: WeaponType      // Type of weapon used

STRUCTURE: HitResult
    isHit: boolean              // Whether shot hit target
    targetId: string            // Target player ID
    hitPoint: Vector3           // World position of hit
    damage: float               // Calculated damage
    compensationApplied: float  // Amount of lag compensation applied

STRUCTURE: WeaponData
    type: WeaponType            // Hitscan, projectile, or beam
    baseDamage: float           // Base damage value
    muzzleVelocity: float       // Initial projectile velocity
    maxRange: float             // Maximum effective range
    penetration: float          // Penetration power
    projectileMass: float       // Mass of projectile
    projectileRadius: float     // Radius for drag calculation
```