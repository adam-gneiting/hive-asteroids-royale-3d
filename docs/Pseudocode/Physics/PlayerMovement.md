# Player Ship Movement Physics Algorithm

## 6DOF Space Movement System

### ALGORITHM: Update6DOFMovement
**INPUT:** deltaTime (float), inputCommands (InputState), shipState (ShipPhysicsState)
**OUTPUT:** updatedShipState (ShipPhysicsState)

```
ALGORITHM: Update6DOFMovement
INPUT: deltaTime, inputCommands, shipState
OUTPUT: updatedShipState

CONSTANTS:
    MAX_THRUST = 100.0          // Maximum thrust force
    MAX_ANGULAR_THRUST = 50.0   // Maximum rotational thrust
    DRAG_COEFFICIENT = 0.98     // Linear drag factor
    ANGULAR_DRAG = 0.95         // Angular drag factor
    MASS = 1.0                  // Ship mass
    MOMENT_OF_INERTIA = 1.0     // Rotational inertia

BEGIN
    // Phase 1: Process thrust inputs
    thrustVector ← Vector3.ZERO
    angularThrustVector ← Vector3.ZERO

    // Linear thrust from input
    IF inputCommands.forward THEN
        thrustVector.z ← thrustVector.z + MAX_THRUST
    END IF

    IF inputCommands.backward THEN
        thrustVector.z ← thrustVector.z - MAX_THRUST * 0.5  // Reverse thrust is weaker
    END IF

    IF inputCommands.strafeLeft THEN
        thrustVector.x ← thrustVector.x - MAX_THRUST * 0.7
    END IF

    IF inputCommands.strafeRight THEN
        thrustVector.x ← thrustVector.x + MAX_THRUST * 0.7
    END IF

    IF inputCommands.strafeUp THEN
        thrustVector.y ← thrustVector.y + MAX_THRUST * 0.7
    END IF

    IF inputCommands.strafeDown THEN
        thrustVector.y ← thrustVector.y - MAX_THRUST * 0.7
    END IF

    // Angular thrust from input
    angularThrustVector.x ← inputCommands.pitch * MAX_ANGULAR_THRUST
    angularThrustVector.y ← inputCommands.yaw * MAX_ANGULAR_THRUST
    angularThrustVector.z ← inputCommands.roll * MAX_ANGULAR_THRUST

    // Phase 2: Transform thrust to world space
    worldThrustVector ← shipState.rotation * thrustVector

    // Phase 3: Apply Newtonian physics
    // F = ma, therefore a = F/m
    acceleration ← worldThrustVector / MASS

    // Update linear velocity
    shipState.velocity ← shipState.velocity + (acceleration * deltaTime)

    // Apply drag
    shipState.velocity ← shipState.velocity * DRAG_COEFFICIENT

    // Update position
    shipState.position ← shipState.position + (shipState.velocity * deltaTime)

    // Phase 4: Apply angular physics
    angularAcceleration ← angularThrustVector / MOMENT_OF_INERTIA

    // Update angular velocity
    shipState.angularVelocity ← shipState.angularVelocity + (angularAcceleration * deltaTime)

    // Apply angular drag
    shipState.angularVelocity ← shipState.angularVelocity * ANGULAR_DRAG

    // Update rotation using quaternion integration
    deltaRotation ← QuaternionFromEuler(shipState.angularVelocity * deltaTime)
    shipState.rotation ← shipState.rotation * deltaRotation
    shipState.rotation ← Normalize(shipState.rotation)

    RETURN shipState
END
```

## Mobile Touch Control Translation

### ALGORITHM: ProcessTouchInput
**INPUT:** touchData (TouchInputData), screenDimensions (Vector2)
**OUTPUT:** inputCommands (InputState)

```
ALGORITHM: ProcessTouchInput
INPUT: touchData, screenDimensions
OUTPUT: inputCommands

CONSTANTS:
    TOUCH_SENSITIVITY = 2.0
    DEAD_ZONE = 0.1
    TOUCH_ZONES = {
        movement: {x: 0, y: 0, width: 0.4, height: 1.0},
        look: {x: 0.6, y: 0, width: 0.4, height: 1.0}
    }

BEGIN
    inputCommands ← InitializeInputState()

    FOR EACH touch IN touchData.activeTouches DO
        // Normalize touch position to 0-1 range
        normalizedPos ← Vector2(
            touch.position.x / screenDimensions.x,
            touch.position.y / screenDimensions.y
        )

        // Determine which zone this touch belongs to
        IF IsInZone(normalizedPos, TOUCH_ZONES.movement) THEN
            ProcessMovementTouch(touch, inputCommands)
        ELSE IF IsInZone(normalizedPos, TOUCH_ZONES.look) THEN
            ProcessLookTouch(touch, inputCommands)
        END IF
    END FOR

    RETURN inputCommands
END

SUBROUTINE: ProcessMovementTouch
INPUT: touch, inputCommands
BEGIN
    // Convert touch position to movement vector relative to zone center
    zoneCenter ← Vector2(0.2, 0.5)  // Center of movement zone
    touchOffset ← touch.position - zoneCenter

    // Apply dead zone
    IF Length(touchOffset) < DEAD_ZONE THEN
        RETURN
    END IF

    // Normalize and apply sensitivity
    direction ← Normalize(touchOffset)
    magnitude ← MIN(Length(touchOffset), 1.0) * TOUCH_SENSITIVITY

    // Map to movement commands
    inputCommands.strafeRight ← MAX(0, direction.x * magnitude)
    inputCommands.strafeLeft ← MAX(0, -direction.x * magnitude)
    inputCommands.forward ← MAX(0, -direction.y * magnitude)
    inputCommands.backward ← MAX(0, direction.y * magnitude)
END

SUBROUTINE: ProcessLookTouch
INPUT: touch, inputCommands
BEGIN
    // Calculate delta from last frame
    IF touch.isNewTouch THEN
        touch.lastPosition ← touch.position
        RETURN
    END IF

    delta ← touch.position - touch.lastPosition
    touch.lastPosition ← touch.position

    // Convert to rotation commands
    inputCommands.yaw ← delta.x * TOUCH_SENSITIVITY
    inputCommands.pitch ← -delta.y * TOUCH_SENSITIVITY  // Invert Y axis

    // Clamp values
    inputCommands.yaw ← CLAMP(inputCommands.yaw, -1.0, 1.0)
    inputCommands.pitch ← CLAMP(inputCommands.pitch, -1.0, 1.0)
END
```

## Network Prediction and Interpolation

### ALGORITHM: PredictiveMovement
**INPUT:** lastKnownState (ShipState), inputBuffer (InputBuffer), currentTime (float)
**OUTPUT:** predictedState (ShipState)

```
ALGORITHM: PredictiveMovement
INPUT: lastKnownState, inputBuffer, currentTime
OUTPUT: predictedState

CONSTANTS:
    PREDICTION_TIME_LIMIT = 0.2  // Maximum prediction time in seconds

BEGIN
    predictedState ← lastKnownState
    startTime ← lastKnownState.timestamp
    predictionTime ← currentTime - startTime

    // Limit prediction to avoid excessive drift
    IF predictionTime > PREDICTION_TIME_LIMIT THEN
        predictionTime ← PREDICTION_TIME_LIMIT
    END IF

    // Apply buffered inputs chronologically
    FOR EACH input IN inputBuffer.getInputsSince(startTime) DO
        IF input.timestamp <= currentTime THEN
            deltaTime ← MIN(0.016, input.timestamp - predictedState.timestamp)  // Cap at 60fps
            predictedState ← Update6DOFMovement(deltaTime, input.commands, predictedState)
            predictedState.timestamp ← input.timestamp
        END IF
    END FOR

    // Predict forward to current time if needed
    remainingTime ← currentTime - predictedState.timestamp
    IF remainingTime > 0 THEN
        // Use last known input for prediction
        lastInput ← inputBuffer.getLatestInput()
        predictedState ← Update6DOFMovement(remainingTime, lastInput.commands, predictedState)
        predictedState.timestamp ← currentTime
    END IF

    RETURN predictedState
END
```

### ALGORITHM: SmoothStateInterpolation
**INPUT:** serverState (ShipState), clientState (ShipState), lerpFactor (float)
**OUTPUT:** interpolatedState (ShipState)

```
ALGORITHM: SmoothStateInterpolation
INPUT: serverState, clientState, lerpFactor
OUTPUT: interpolatedState

CONSTANTS:
    POSITION_TOLERANCE = 0.1     // Meters
    ROTATION_TOLERANCE = 0.05    // Radians
    SNAP_THRESHOLD = 5.0         // Distance threshold for snapping

BEGIN
    interpolatedState ← clientState

    // Calculate discrepancy
    positionDiff ← Distance(serverState.position, clientState.position)
    rotationDiff ← AngularDistance(serverState.rotation, clientState.rotation)

    // Snap if difference is too large (likely network hiccup)
    IF positionDiff > SNAP_THRESHOLD THEN
        interpolatedState.position ← serverState.position
        interpolatedState.velocity ← serverState.velocity
    ELSE
        // Smooth interpolation
        interpolatedState.position ← Lerp(clientState.position, serverState.position, lerpFactor)
        interpolatedState.velocity ← Lerp(clientState.velocity, serverState.velocity, lerpFactor)
    END IF

    // Rotation interpolation using quaternions
    IF rotationDiff > ROTATION_TOLERANCE THEN
        interpolatedState.rotation ← Slerp(clientState.rotation, serverState.rotation, lerpFactor)
        interpolatedState.angularVelocity ← Lerp(clientState.angularVelocity, serverState.angularVelocity, lerpFactor)
    END IF

    RETURN interpolatedState
END
```

## Complexity Analysis

### Time Complexity:
- **Update6DOFMovement**: O(1) - Constant time operations
- **ProcessTouchInput**: O(n) where n = number of active touches (typically ≤ 10)
- **PredictiveMovement**: O(m) where m = number of buffered inputs (typically ≤ 20)
- **SmoothStateInterpolation**: O(1) - Constant time operations

### Space Complexity:
- **Ship State**: O(1) - Fixed size state structure
- **Input Buffer**: O(k) where k = buffer size (typically 100-200 inputs)
- **Touch Data**: O(n) where n = maximum concurrent touches

### Performance Optimizations:
1. **Vector Operations**: Use SIMD instructions where available
2. **Quaternion Operations**: Cache normalized quaternions
3. **Input Processing**: Batch touch processing per frame
4. **Memory**: Pool allocation for temporary calculations
5. **Mobile**: Reduce calculation frequency on low-end devices

## Data Structures

```
STRUCTURE: ShipPhysicsState
    position: Vector3           // World position
    velocity: Vector3           // Linear velocity (m/s)
    rotation: Quaternion        // Orientation
    angularVelocity: Vector3    // Angular velocity (rad/s)
    timestamp: float            // State timestamp
    mass: float                 // Ship mass
    momentOfInertia: float      // Rotational inertia

STRUCTURE: InputState
    forward: float              // 0.0 to 1.0
    backward: float             // 0.0 to 1.0
    strafeLeft: float           // 0.0 to 1.0
    strafeRight: float          // 0.0 to 1.0
    strafeUp: float             // 0.0 to 1.0
    strafeDown: float           // 0.0 to 1.0
    pitch: float                // -1.0 to 1.0
    yaw: float                  // -1.0 to 1.0
    roll: float                 // -1.0 to 1.0

STRUCTURE: TouchData
    activeTouches: Array<Touch>
    gestureData: GestureInfo

STRUCTURE: Touch
    id: integer                 // Unique touch identifier
    position: Vector2           // Screen coordinates
    lastPosition: Vector2       // Previous frame position
    startTime: float            // When touch began
    isNewTouch: boolean         // First frame of this touch
```