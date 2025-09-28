# Gesture Recognition Algorithms
## Hive Asteroids Royale 3D - Advanced Gesture System

### Core Gesture Recognition Framework

```pseudocode
ENUM GestureType:
    Tap, DoubleTap, LongPress, Drag, Pinch, Rotation, Swipe, MultiFingerTap

STRUCTURE GestureRecognizer:
    type: GestureType
    state: GestureState (Possible, Began, Changed, Ended, Failed, Cancelled)
    requiredTouches: Integer
    allowedTouches: Integer
    minimumDuration: Float
    maximumDuration: Float
    threshold: Float

STRUCTURE GestureEvent:
    type: GestureType
    position: Vector2
    velocity: Vector2
    scale: Float
    rotation: Float
    touchCount: Integer
    timestamp: Long

FUNCTION ProcessGestures(touches: List<TouchPoint>):
    FOR each recognizer IN gestureRecognizers:
        previousState = recognizer.state

        // Update recognizer with current touches
        recognizer.Update(touches)

        // Check for state changes
        IF recognizer.state != previousState:
            HandleGestureStateChange(recognizer)

        // Process completed gestures
        IF recognizer.state == Ended:
            DispatchGestureEvent(recognizer.CreateEvent())
            recognizer.Reset()
```

### Tap and Double Tap Recognition

```pseudocode
STRUCTURE TapRecognizer EXTENDS GestureRecognizer:
    tapPosition: Vector2
    tapTime: Long
    tapCount: Integer = 0
    tapWindow: Float = 300.0 // milliseconds
    maxTapDistance: Float = 20.0 // pixels

FUNCTION TapRecognizer.Update(touches: List<TouchPoint>):
    currentTime = GetSystemTime()

    IF touches.Size() == 1:
        touch = touches[0]

        MATCH touch.phase:
            CASE Began:
                IF state == Possible:
                    tapPosition = touch.position
                    tapTime = currentTime
                    state = Began

            CASE Ended:
                IF state == Began:
                    tapDistance = Distance(touch.position, tapPosition)
                    tapDuration = currentTime - tapTime

                    IF tapDistance <= maxTapDistance AND tapDuration <= maximumDuration:
                        tapCount++

                        // Check for double tap
                        IF tapCount == 1:
                            StartDoubleTapTimer()
                            state = Ended
                        ELSE IF tapCount == 2:
                            DispatchDoubleTap()
                            Reset()
                    ELSE:
                        state = Failed

            CASE Moved:
                IF state == Began:
                    distance = Distance(touch.position, tapPosition)
                    IF distance > maxTapDistance:
                        state = Failed

    ELSE:
        state = Failed

FUNCTION HandleDoubleTapTimeout():
    IF tapCount == 1:
        DispatchSingleTap()
    Reset()
```

### Long Press Recognition

```pseudocode
STRUCTURE LongPressRecognizer EXTENDS GestureRecognizer:
    pressPosition: Vector2
    pressStartTime: Long
    allowableMovement: Float = 15.0 // pixels

FUNCTION LongPressRecognizer.Update(touches: List<TouchPoint>):
    currentTime = GetSystemTime()

    IF touches.Size() == 1:
        touch = touches[0]

        MATCH touch.phase:
            CASE Began:
                pressPosition = touch.position
                pressStartTime = currentTime
                state = Possible
                StartLongPressTimer()

            CASE Moved:
                IF state == Possible OR state == Began:
                    distance = Distance(touch.position, pressPosition)
                    IF distance > allowableMovement:
                        state = Failed
                        CancelLongPressTimer()

            CASE Ended OR Cancelled:
                IF state != Ended:
                    state = Failed
                CancelLongPressTimer()

    ELSE:
        state = Failed
        CancelLongPressTimer()

FUNCTION OnLongPressTimer():
    IF state == Possible:
        state = Began
        DispatchLongPressBegan()
```

### Pinch Gesture Recognition

```pseudocode
STRUCTURE PinchRecognizer EXTENDS GestureRecognizer:
    initialDistance: Float
    currentScale: Float = 1.0
    lastScale: Float = 1.0
    minimumPinchDistance: Float = 50.0

FUNCTION PinchRecognizer.Update(touches: List<TouchPoint>):
    IF touches.Size() == 2:
        touch1 = touches[0]
        touch2 = touches[1]

        distance = Distance(touch1.position, touch2.position)
        centerPoint = (touch1.position + touch2.position) / 2

        MATCH state:
            CASE Possible:
                IF touch1.phase == Began OR touch2.phase == Began:
                    IF distance >= minimumPinchDistance:
                        initialDistance = distance
                        state = Began
                    ELSE:
                        state = Failed

            CASE Began OR Changed:
                IF touch1.phase == Moved OR touch2.phase == Moved:
                    currentScale = distance / initialDistance
                    scaleChange = currentScale / lastScale

                    // Apply scale threshold to prevent jitter
                    IF Abs(scaleChange - 1.0) > 0.01:
                        state = Changed
                        DispatchPinchChanged(centerPoint, currentScale)
                        lastScale = currentScale

                IF touch1.phase == Ended OR touch2.phase == Ended:
                    state = Ended

    ELSE:
        IF state == Began OR state == Changed:
            state = Ended
        ELSE:
            state = Failed
```

### Rotation Gesture Recognition

```pseudocode
STRUCTURE RotationRecognizer EXTENDS GestureRecognizer:
    initialAngle: Float
    currentRotation: Float = 0.0
    lastRotation: Float = 0.0
    minimumRotationThreshold: Float = 5.0 // degrees

FUNCTION RotationRecognizer.Update(touches: List<TouchPoint>):
    IF touches.Size() == 2:
        touch1 = touches[0]
        touch2 = touches[1]

        currentAngle = CalculateAngle(touch1.position, touch2.position)
        centerPoint = (touch1.position + touch2.position) / 2

        MATCH state:
            CASE Possible:
                IF touch1.phase == Began OR touch2.phase == Began:
                    initialAngle = currentAngle
                    state = Began

            CASE Began OR Changed:
                IF touch1.phase == Moved OR touch2.phase == Moved:
                    angleDiff = NormalizeAngle(currentAngle - initialAngle)

                    IF Abs(angleDiff) > minimumRotationThreshold:
                        currentRotation = angleDiff
                        rotationChange = currentRotation - lastRotation

                        state = Changed
                        DispatchRotationChanged(centerPoint, currentRotation)
                        lastRotation = currentRotation

                IF touch1.phase == Ended OR touch2.phase == Ended:
                    state = Ended

FUNCTION CalculateAngle(point1: Vector2, point2: Vector2) -> Float:
    deltaY = point2.y - point1.y
    deltaX = point2.x - point1.x
    RETURN Atan2(deltaY, deltaX) * 180.0 / PI

FUNCTION NormalizeAngle(angle: Float) -> Float:
    WHILE angle > 180.0:
        angle -= 360.0
    WHILE angle < -180.0:
        angle += 360.0
    RETURN angle
```

### Swipe Gesture Recognition

```pseudocode
ENUM SwipeDirection:
    Up, Down, Left, Right, UpLeft, UpRight, DownLeft, DownRight

STRUCTURE SwipeRecognizer EXTENDS GestureRecognizer:
    startPosition: Vector2
    minimumDistance: Float = 100.0
    maximumDuration: Float = 500.0 // milliseconds
    minimumVelocity: Float = 200.0 // pixels/second
    directionTolerance: Float = 30.0 // degrees

FUNCTION SwipeRecognizer.Update(touches: List<TouchPoint>):
    IF touches.Size() == 1:
        touch = touches[0]

        MATCH touch.phase:
            CASE Began:
                startPosition = touch.position
                startTime = GetSystemTime()
                state = Possible

            CASE Moved:
                IF state == Possible:
                    distance = Distance(touch.position, startPosition)
                    IF distance >= minimumDistance:
                        velocity = CalculateVelocity(touch)

                        IF velocity.magnitude >= minimumVelocity:
                            direction = CalculateSwipeDirection(startPosition, touch.position)
                            state = Began
                            DispatchSwipeBegan(direction, velocity)

            CASE Ended:
                IF state == Began:
                    state = Ended
                ELSE:
                    state = Failed

    ELSE:
        state = Failed

FUNCTION CalculateSwipeDirection(start: Vector2, end: Vector2) -> SwipeDirection:
    delta = end - start
    angle = Atan2(delta.y, delta.x) * 180.0 / PI

    // Normalize to 0-360 degrees
    IF angle < 0:
        angle += 360.0

    // Determine direction based on angle
    IF angle >= 337.5 OR angle < 22.5:
        RETURN Right
    ELSE IF angle >= 22.5 AND angle < 67.5:
        RETURN DownRight
    ELSE IF angle >= 67.5 AND angle < 112.5:
        RETURN Down
    ELSE IF angle >= 112.5 AND angle < 157.5:
        RETURN DownLeft
    ELSE IF angle >= 157.5 AND angle < 202.5:
        RETURN Left
    ELSE IF angle >= 202.5 AND angle < 247.5:
        RETURN UpLeft
    ELSE IF angle >= 247.5 AND angle < 292.5:
        RETURN Up
    ELSE:
        RETURN UpRight
```

### Virtual Joystick Algorithm

```pseudocode
STRUCTURE VirtualJoystick:
    centerPosition: Vector2
    knobPosition: Vector2
    radius: Float = 100.0
    deadZone: Float = 0.1
    isActive: Boolean = false
    touchId: Integer = -1

FUNCTION VirtualJoystick.Update(touches: List<TouchPoint>):
    IF NOT isActive:
        // Look for new touch to activate joystick
        FOR each touch IN touches:
            IF touch.phase == Began AND IsInJoystickArea(touch.position):
                ActivateJoystick(touch)
                BREAK
    ELSE:
        // Update existing joystick
        activeTouchFound = false

        FOR each touch IN touches:
            IF touch.id == touchId:
                activeTouchFound = true
                UpdateJoystickPosition(touch)

                IF touch.phase == Ended OR touch.phase == Cancelled:
                    DeactivateJoystick()

                BREAK

        IF NOT activeTouchFound:
            DeactivateJoystick()

FUNCTION UpdateJoystickPosition(touch: TouchPoint):
    offset = touch.position - centerPosition
    distance = offset.magnitude

    IF distance <= radius:
        knobPosition = touch.position
    ELSE:
        // Clamp to circle boundary
        direction = offset.normalized
        knobPosition = centerPosition + (direction * radius)

    // Calculate normalized input value
    normalizedInput = (knobPosition - centerPosition) / radius

    // Apply dead zone
    IF normalizedInput.magnitude < deadZone:
        normalizedInput = Vector2.Zero

    DispatchJoystickInput(normalizedInput)

FUNCTION ActivateJoystick(touch: TouchPoint):
    isActive = true
    touchId = touch.id
    centerPosition = touch.position
    knobPosition = touch.position

    // Visual feedback
    ShowJoystickVisuals()

FUNCTION DeactivateJoystick():
    isActive = false
    touchId = -1

    // Visual feedback
    HideJoystickVisuals()
    DispatchJoystickInput(Vector2.Zero)
```