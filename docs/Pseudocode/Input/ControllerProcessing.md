# Mobile Controller Input Processing
## Hive Asteroids Royale 3D - Controller Support System

### Controller Input Processing Algorithms

```pseudocode
ENUM ControllerType:
    Xbox360, XboxOne, PlayStation4, PlayStation5, Switch, Generic, MFi, AndroidHID

ENUM ControllerConnectionType:
    Bluetooth, USB, Wireless, Unknown

ENUM ControllerButton:
    A, B, X, Y, Start, Select, LeftBumper, RightBumper,
    LeftStick, RightStick, DPadUp, DPadDown, DPadLeft, DPadRight,
    Home, Share, Touchpad

STRUCTURE ControllerState:
    leftStick: Vector2
    rightStick: Vector2
    leftTrigger: Float
    rightTrigger: Float
    buttonStates: BitMask<ControllerButton>
    batteryLevel: Float
    isConnected: Boolean
    connectionStrength: Float
    vibrationEnabled: Boolean

STRUCTURE ControllerInput:
    controllerId: Integer
    controllerType: ControllerType
    currentState: ControllerState
    previousState: ControllerState
    inputTimestamp: Long
    deadZones: ControllerDeadZones
    sensitivity: ControllerSensitivity

STRUCTURE ControllerDeadZones:
    leftStickDeadZone: Float = 0.15
    rightStickDeadZone: Float = 0.15
    leftTriggerDeadZone: Float = 0.05
    rightTriggerDeadZone: Float = 0.05

STRUCTURE ControllerSensitivity:
    leftStickSensitivity: Float = 1.0
    rightStickSensitivity: Float = 1.0
    triggerSensitivity: Float = 1.0
    buttonResponseCurve: ResponseCurve = Linear

ENUM ResponseCurve:
    Linear, Exponential, Logarithmic, Custom

FUNCTION ProcessControllerInput(rawInput: RawControllerData) -> ControllerInput:
    // Detect controller type and connection
    controllerType = DetectControllerType(rawInput.deviceInfo)
    connectionType = DetectConnectionType(rawInput.connectionInfo)

    // Create controller input structure
    controllerInput = ControllerInput{
        controllerId: rawInput.deviceId,
        controllerType: controllerType,
        inputTimestamp: GetCurrentTime()
    }

    // Process analog inputs
    controllerInput.currentState.leftStick = ProcessAnalogStick(
        rawInput.leftStickX, rawInput.leftStickY,
        controllerInput.deadZones.leftStickDeadZone,
        controllerInput.sensitivity.leftStickSensitivity
    )

    controllerInput.currentState.rightStick = ProcessAnalogStick(
        rawInput.rightStickX, rawInput.rightStickY,
        controllerInput.deadZones.rightStickDeadZone,
        controllerInput.sensitivity.rightStickSensitivity
    )

    // Process triggers
    controllerInput.currentState.leftTrigger = ProcessTrigger(
        rawInput.leftTrigger,
        controllerInput.deadZones.leftTriggerDeadZone,
        controllerInput.sensitivity.triggerSensitivity
    )

    controllerInput.currentState.rightTrigger = ProcessTrigger(
        rawInput.rightTrigger,
        controllerInput.deadZones.rightTriggerDeadZone,
        controllerInput.sensitivity.triggerSensitivity
    )

    // Process button states
    controllerInput.currentState.buttonStates = ProcessButtons(
        rawInput.buttonData,
        controllerType
    )

    // Update battery and connection info
    controllerInput.currentState.batteryLevel = rawInput.batteryLevel
    controllerInput.currentState.isConnected = rawInput.isConnected
    controllerInput.currentState.connectionStrength = rawInput.signalStrength

    RETURN controllerInput

FUNCTION ProcessAnalogStick(rawX: Float, rawY: Float, deadZone: Float, sensitivity: Float) -> Vector2:
    // Normalize raw input (-1 to 1)
    normalizedInput = Vector2(rawX, rawY)

    // Calculate magnitude for radial deadzone
    magnitude = Length(normalizedInput)

    IF magnitude < deadZone:
        RETURN Vector2.Zero

    // Apply radial deadzone
    adjustedMagnitude = (magnitude - deadZone) / (1.0 - deadZone)
    adjustedMagnitude = Clamp(adjustedMagnitude, 0.0, 1.0)

    // Preserve direction
    direction = Normalize(normalizedInput)

    // Apply sensitivity
    finalInput = direction * adjustedMagnitude * sensitivity

    RETURN finalInput

FUNCTION ProcessTrigger(rawValue: Float, deadZone: Float, sensitivity: Float) -> Float:
    // Normalize trigger input (0 to 1)
    normalizedValue = Clamp(rawValue, 0.0, 1.0)

    IF normalizedValue < deadZone:
        RETURN 0.0

    // Apply linear deadzone
    adjustedValue = (normalizedValue - deadZone) / (1.0 - deadZone)

    // Apply sensitivity
    finalValue = adjustedValue * sensitivity

    RETURN Clamp(finalValue, 0.0, 1.0)

FUNCTION ProcessButtons(rawButtonData: Integer, controllerType: ControllerType) -> BitMask<ControllerButton>:
    buttonStates = BitMask<ControllerButton>()

    // Map raw button data based on controller type
    buttonMapping = GetButtonMapping(controllerType)

    FOR each buttonBit IN buttonMapping:
        IF (rawButtonData & buttonBit.mask) != 0:
            buttonStates.Set(buttonBit.button)

    RETURN buttonStates
```

### Controller Detection and Management

```pseudocode
STRUCTURE ControllerDetectionSystem:
    connectedControllers: List<DetectedController>
    supportedControllers: List<ControllerProfile>
    detectionCallbacks: List<ControllerEventCallback>
    scanInterval: Float = 1.0
    lastScanTime: Float = 0.0

STRUCTURE DetectedController:
    deviceId: String
    deviceName: String
    controllerType: ControllerType
    connectionType: ControllerConnectionType
    vendorId: Integer
    productId: Integer
    profile: ControllerProfile
    isAuthenticated: Boolean
    batterySupported: Boolean
    hapticSupported: Boolean

STRUCTURE ControllerProfile:
    name: String
    controllerType: ControllerType
    buttonLayout: ButtonLayoutConfig
    analogLayout: AnalogLayoutConfig
    hapticCapabilities: HapticCapabilities
    batteryCapabilities: BatteryCapabilities

FUNCTION DetectAvailableControllers() -> List<DetectedController>:
    detectedControllers = List<DetectedController>()

    // Platform-specific detection
    MATCH CurrentPlatform():
        CASE iOS:
            detectedControllers.AddRange(DetectMFiControllers())
        CASE Android:
            detectedControllers.AddRange(DetectHIDControllers())
            detectedControllers.AddRange(DetectBluetoothControllers())
        CASE Windows:
            detectedControllers.AddRange(DetectXInputControllers())
            detectedControllers.AddRange(DetectDirectInputControllers())

    // Filter and validate controllers
    validatedControllers = List<DetectedController>()
    FOR each controller IN detectedControllers:
        IF ValidateController(controller):
            validatedControllers.Add(controller)

    RETURN validatedControllers

FUNCTION DetectMFiControllers() -> List<DetectedController>:
    controllers = List<DetectedController>()

    // Use iOS Game Controller framework
    mfiControllers = GCController.GetConnectedControllers()

    FOR each gcController IN mfiControllers:
        controller = DetectedController{
            deviceId: gcController.deviceHash,
            deviceName: gcController.vendorName,
            controllerType: DetermineMFiControllerType(gcController),
            connectionType: gcController.isAttachedToDevice ? USB : Bluetooth,
            profile: GetMFiProfile(gcController)
        }

        controllers.Add(controller)

    RETURN controllers

FUNCTION DetectHIDControllers() -> List<DetectedController>:
    controllers = List<DetectedController>()

    // Use Android HID API
    hidDevices = InputManager.GetInputDevices()

    FOR each device IN hidDevices:
        IF device.supportsSource(InputDevice.SOURCE_GAMEPAD):
            controller = DetectedController{
                deviceId: device.descriptor,
                deviceName: device.name,
                controllerType: DetermineHIDControllerType(device),
                connectionType: DetermineHIDConnectionType(device),
                vendorId: device.vendorId,
                productId: device.productId,
                profile: GetHIDProfile(device)
            }

            controllers.Add(controller)

    RETURN controllers

FUNCTION ValidateController(controller: DetectedController) -> Boolean:
    // Check if controller is in supported list
    supportedProfile = FindSupportedProfile(controller.vendorId, controller.productId)
    IF supportedProfile == null:
        RETURN false

    // Verify controller capabilities
    IF NOT HasRequiredInputs(controller):
        RETURN false

    // Test basic connectivity
    IF NOT TestControllerConnection(controller):
        RETURN false

    RETURN true

FUNCTION HasRequiredInputs(controller: DetectedController) -> Boolean:
    profile = controller.profile

    // Minimum required inputs for game
    requiredInputs = [
        AnalogInput.LeftStick,
        AnalogInput.RightStick,
        ButtonInput.PrimaryAction,
        ButtonInput.SecondaryAction
    ]

    FOR each input IN requiredInputs:
        IF NOT profile.HasInput(input):
            RETURN false

    RETURN true
```

### Dual Analog Stick Implementation

```pseudocode
STRUCTURE DualAnalogConfiguration:
    leftStickFunction: StickFunction
    rightStickFunction: StickFunction
    stickSwapEnabled: Boolean = false
    simultaneousInputEnabled: Boolean = true
    crossStickDeadZone: Float = 0.1

ENUM StickFunction:
    Movement, Camera, Weapon, Menu, Custom

STRUCTURE StickInput:
    stickType: StickType
    rawInput: Vector2
    processedInput: Vector2
    magnitude: Float
    angle: Float
    deltaFromPrevious: Vector2
    inputVelocity: Vector2

ENUM StickType:
    LeftStick, RightStick

FUNCTION ProcessDualAnalogInput(controllerInput: ControllerInput) -> DualAnalogResult:
    leftStick = ProcessStickInput(
        controllerInput.currentState.leftStick,
        StickType.LeftStick,
        controllerInput.deadZones.leftStickDeadZone
    )

    rightStick = ProcessStickInput(
        controllerInput.currentState.rightStick,
        StickType.RightStick,
        controllerInput.deadZones.rightStickDeadZone
    )

    // Handle stick swapping if enabled
    IF dualAnalogConfig.stickSwapEnabled:
        Swap(leftStick, rightStick)

    // Process stick functions
    movementInput = ProcessMovementStick(leftStick)
    cameraInput = ProcessCameraStick(rightStick)

    // Handle simultaneous input
    IF dualAnalogConfig.simultaneousInputEnabled:
        combinedInput = ProcessSimultaneousInput(leftStick, rightStick)
    ELSE:
        combinedInput = ProcessExclusiveInput(leftStick, rightStick)

    RETURN DualAnalogResult{
        leftStick: leftStick,
        rightStick: rightStick,
        movementVector: movementInput,
        cameraVector: cameraInput,
        combinedInput: combinedInput
    }

FUNCTION ProcessStickInput(rawInput: Vector2, stickType: StickType, deadZone: Float) -> StickInput:
    // Calculate magnitude and angle
    magnitude = Length(rawInput)
    angle = Atan2(rawInput.y, rawInput.x)

    // Apply deadzone
    processedInput = rawInput
    IF magnitude < deadZone:
        processedInput = Vector2.Zero
        magnitude = 0.0
    ELSE:
        // Normalize beyond deadzone
        normalizedMagnitude = (magnitude - deadZone) / (1.0 - deadZone)
        direction = Normalize(rawInput)
        processedInput = direction * normalizedMagnitude

    // Calculate velocity (for gesture detection)
    deltaFromPrevious = processedInput - GetPreviousStickInput(stickType)
    inputVelocity = deltaFromPrevious / GetDeltaTime()

    RETURN StickInput{
        stickType: stickType,
        rawInput: rawInput,
        processedInput: processedInput,
        magnitude: magnitude,
        angle: angle,
        deltaFromPrevious: deltaFromPrevious,
        inputVelocity: inputVelocity
    }

FUNCTION ProcessMovementStick(stickInput: StickInput) -> Vector3:
    // Convert 2D stick input to 3D movement
    movementVector = Vector3(
        stickInput.processedInput.x,
        0.0,
        stickInput.processedInput.y
    )

    // Apply movement curves and modifiers
    movementVector = ApplyMovementCurve(movementVector)
    movementVector = ApplyMovementModifiers(movementVector)

    RETURN movementVector

FUNCTION ProcessCameraStick(stickInput: StickInput) -> Vector2:
    // Process camera input with sensitivity
    cameraInput = stickInput.processedInput

    // Apply camera sensitivity curves
    cameraInput.x *= GetCameraSensitivity().horizontal
    cameraInput.y *= GetCameraSensitivity().vertical

    // Apply camera acceleration
    IF stickInput.magnitude > 0.8:
        accelerationFactor = 1.0 + (stickInput.magnitude - 0.8) * 2.0
        cameraInput *= accelerationFactor

    // Invert Y axis if enabled
    IF GetCameraSettings().invertY:
        cameraInput.y *= -1.0

    RETURN cameraInput

FUNCTION ProcessSimultaneousInput(leftStick: StickInput, rightStick: StickInput) -> CombinedInput:
    // Allow both sticks to be used simultaneously
    combinedMagnitude = (leftStick.magnitude + rightStick.magnitude) / 2.0

    // Detect combined gestures
    gestureType = DetectDualStickGesture(leftStick, rightStick)

    RETURN CombinedInput{
        combinedMagnitude: combinedMagnitude,
        gestureType: gestureType,
        leftContribution: leftStick.magnitude / (leftStick.magnitude + rightStick.magnitude),
        rightContribution: rightStick.magnitude / (leftStick.magnitude + rightStick.magnitude)
    }

FUNCTION DetectDualStickGesture(leftStick: StickInput, rightStick: StickInput) -> GestureType:
    // Detect common dual-stick gestures

    // Both sticks pushed forward - boost/dash
    IF leftStick.processedInput.y > 0.7 AND rightStick.processedInput.y > 0.7:
        RETURN GestureType.DualForward

    // Sticks pushed in opposite directions - spin/rotation
    angleDifference = Abs(leftStick.angle - rightStick.angle)
    IF angleDifference > 160 AND angleDifference < 200:
        RETURN GestureType.OppositeDirection

    // Synchronized circular motion - special ability
    IF DetectCircularMotion(leftStick) AND DetectCircularMotion(rightStick):
        RETURN GestureType.DualCircular

    RETURN GestureType.None
```

### Button Mapping and Customization

```pseudocode
STRUCTURE ButtonMappingSystem:
    currentMapping: ControllerButtonMapping
    customMappings: List<CustomButtonMapping>
    defaultMappings: Map<ControllerType, ControllerButtonMapping>
    bindingMode: Boolean = false

STRUCTURE ControllerButtonMapping:
    primaryAction: ControllerButton
    secondaryAction: ControllerButton
    specialAction: ControllerButton
    menuAction: ControllerButton
    pauseAction: ControllerButton
    leftBumperAction: GameAction
    rightBumperAction: GameAction
    leftTriggerAction: GameAction
    rightTriggerAction: GameAction
    dpadMappings: Map<DPadDirection, GameAction>
    stickClickMappings: Map<StickType, GameAction>

ENUM GameAction:
    Fire, Shield, Boost, SpecialAttack, Dodge, Menu, Pause,
    Thrust, Brake, TargetLock, WeaponSwitch, AbilityActivate,
    CameraReset, ZoomIn, ZoomOut, Map, Scoreboard

STRUCTURE CustomButtonMapping:
    name: String
    controllerType: ControllerType
    mapping: ControllerButtonMapping
    userId: String
    creationDate: Long
    isDefault: Boolean

FUNCTION CreateButtonMapping(controllerType: ControllerType) -> ControllerButtonMapping:
    // Create default mapping based on controller type
    MATCH controllerType:
        CASE Xbox360, XboxOne:
            RETURN CreateXboxMapping()
        CASE PlayStation4, PlayStation5:
            RETURN CreatePlayStationMapping()
        CASE Switch:
            RETURN CreateSwitchMapping()
        DEFAULT:
            RETURN CreateGenericMapping()

FUNCTION CreateXboxMapping() -> ControllerButtonMapping:
    RETURN ControllerButtonMapping{
        primaryAction: ControllerButton.A,
        secondaryAction: ControllerButton.B,
        specialAction: ControllerButton.X,
        menuAction: ControllerButton.Y,
        pauseAction: ControllerButton.Start,
        leftBumperAction: GameAction.Shield,
        rightBumperAction: GameAction.Boost,
        leftTriggerAction: GameAction.Brake,
        rightTriggerAction: GameAction.Fire,
        dpadMappings: {
            DPadDirection.Up: GameAction.WeaponSwitch,
            DPadDirection.Down: GameAction.SpecialAttack,
            DPadDirection.Left: GameAction.Dodge,
            DPadDirection.Right: GameAction.TargetLock
        },
        stickClickMappings: {
            StickType.LeftStick: GameAction.CameraReset,
            StickType.RightStick: GameAction.ZoomIn
        }
    }

FUNCTION CreatePlayStationMapping() -> ControllerButtonMapping:
    RETURN ControllerButtonMapping{
        primaryAction: ControllerButton.X,
        secondaryAction: ControllerButton.A, // Circle
        specialAction: ControllerButton.Y, // Square
        menuAction: ControllerButton.B, // Triangle
        pauseAction: ControllerButton.Start, // Options
        leftBumperAction: GameAction.Shield,
        rightBumperAction: GameAction.Boost,
        leftTriggerAction: GameAction.Brake,
        rightTriggerAction: GameAction.Fire,
        dpadMappings: {
            DPadDirection.Up: GameAction.WeaponSwitch,
            DPadDirection.Down: GameAction.SpecialAttack,
            DPadDirection.Left: GameAction.Dodge,
            DPadDirection.Right: GameAction.TargetLock
        },
        stickClickMappings: {
            StickType.LeftStick: GameAction.CameraReset,
            StickType.RightStick: GameAction.ZoomIn
        }
    }

FUNCTION ProcessButtonInput(controllerInput: ControllerInput, mapping: ControllerButtonMapping) -> List<GameActionInput>:
    actionInputs = List<GameActionInput>()

    // Process digital buttons
    IF controllerInput.currentState.buttonStates.IsSet(mapping.primaryAction):
        actionInputs.Add(CreateActionInput(GameAction.Fire, 1.0, controllerInput.inputTimestamp))

    IF controllerInput.currentState.buttonStates.IsSet(mapping.secondaryAction):
        actionInputs.Add(CreateActionInput(GameAction.Shield, 1.0, controllerInput.inputTimestamp))

    // Process analog triggers as variable inputs
    IF controllerInput.currentState.leftTrigger > 0.0:
        actionInputs.Add(CreateActionInput(
            mapping.leftTriggerAction,
            controllerInput.currentState.leftTrigger,
            controllerInput.inputTimestamp
        ))

    IF controllerInput.currentState.rightTrigger > 0.0:
        actionInputs.Add(CreateActionInput(
            mapping.rightTriggerAction,
            controllerInput.currentState.rightTrigger,
            controllerInput.inputTimestamp
        ))

    // Process D-pad
    dpadDirection = GetDPadDirection(controllerInput.currentState.buttonStates)
    IF dpadDirection != DPadDirection.None:
        action = mapping.dpadMappings.Get(dpadDirection)
        IF action != null:
            actionInputs.Add(CreateActionInput(action, 1.0, controllerInput.inputTimestamp))

    RETURN actionInputs

FUNCTION StartButtonCustomization():
    bindingMode = true
    currentMappingIndex = 0
    ShowCustomizationUI()

FUNCTION ProcessButtonCustomization(controllerInput: ControllerInput):
    IF NOT bindingMode:
        RETURN

    // Wait for button press
    pressedButtons = GetPressedButtons(controllerInput)
    IF pressedButtons.Count == 1:
        newButton = pressedButtons[0]
        actionToBind = GetCurrentActionToBind()

        // Update mapping
        UpdateButtonMapping(actionToBind, newButton)

        // Move to next action
        currentMappingIndex++
        IF currentMappingIndex >= GetTotalActionsCount():
            FinishCustomization()
        ELSE:
            ShowNextActionToBind()

FUNCTION SaveCustomMapping(name: String, mapping: ControllerButtonMapping):
    customMapping = CustomButtonMapping{
        name: name,
        controllerType: GetCurrentControllerType(),
        mapping: mapping,
        userId: GetCurrentUserId(),
        creationDate: GetCurrentTime(),
        isDefault: false
    }

    customMappings.Add(customMapping)
    SaveMappingToFile(customMapping)

FUNCTION LoadCustomMapping(name: String) -> Boolean:
    FOR each mapping IN customMappings:
        IF mapping.name == name:
            currentMapping = mapping.mapping
            RETURN true

    RETURN false
```

### Haptic Feedback Integration

```pseudocode
STRUCTURE HapticFeedbackSystem:
    hapticEnabled: Boolean = true
    hapticIntensity: Float = 1.0
    hapticPatterns: Map<GameEvent, HapticPattern>
    motorCapabilities: MotorCapabilities
    feedbackQueue: Queue<HapticCommand>

STRUCTURE HapticPattern:
    leftMotorIntensity: Float
    rightMotorIntensity: Float
    duration: Integer // milliseconds
    fadeIn: Integer
    fadeOut: Integer
    repeatCount: Integer = 1
    patternType: HapticPatternType

ENUM HapticPatternType:
    Constant, Pulse, Ramp, Custom, Impact, Rumble

STRUCTURE MotorCapabilities:
    hasLeftMotor: Boolean
    hasRightMotor: Boolean
    supportsVariableIntensity: Boolean
    maxFrequency: Float
    latency: Integer // milliseconds

ENUM GameEvent:
    WeaponFire, Hit, Shield, Boost, Explosion, Collision,
    LowHealth, PowerUp, Achievement, MenuSelect

FUNCTION InitializeHapticSystem(controller: DetectedController):
    motorCapabilities = DetectMotorCapabilities(controller)
    CreateDefaultHapticPatterns()
    EnableHapticFeedback(true)

FUNCTION CreateDefaultHapticPatterns():
    hapticPatterns[GameEvent.WeaponFire] = HapticPattern{
        leftMotorIntensity: 0.3,
        rightMotorIntensity: 0.8,
        duration: 100,
        fadeIn: 0,
        fadeOut: 50,
        patternType: HapticPatternType.Impact
    }

    hapticPatterns[GameEvent.Hit] = HapticPattern{
        leftMotorIntensity: 0.8,
        rightMotorIntensity: 0.8,
        duration: 200,
        fadeIn: 0,
        fadeOut: 100,
        patternType: HapticPatternType.Pulse
    }

    hapticPatterns[GameEvent.Shield] = HapticPattern{
        leftMotorIntensity: 0.5,
        rightMotorIntensity: 0.2,
        duration: 300,
        fadeIn: 50,
        fadeOut: 100,
        patternType: HapticPatternType.Constant
    }

    hapticPatterns[GameEvent.Boost] = HapticPattern{
        leftMotorIntensity: 0.6,
        rightMotorIntensity: 0.6,
        duration: 500,
        fadeIn: 100,
        fadeOut: 200,
        patternType: HapticPatternType.Ramp
    }

    hapticPatterns[GameEvent.Explosion] = HapticPattern{
        leftMotorIntensity: 1.0,
        rightMotorIntensity: 1.0,
        duration: 400,
        fadeIn: 0,
        fadeOut: 300,
        patternType: HapticPatternType.Impact
    }

FUNCTION TriggerHapticFeedback(gameEvent: GameEvent, intensity: Float = 1.0):
    IF NOT hapticEnabled:
        RETURN

    pattern = hapticPatterns.Get(gameEvent)
    IF pattern == null:
        RETURN

    // Scale pattern by global intensity and event intensity
    scaledPattern = ScaleHapticPattern(pattern, hapticIntensity * intensity)

    // Create haptic command
    command = HapticCommand{
        pattern: scaledPattern,
        startTime: GetCurrentTime(),
        priority: GetEventPriority(gameEvent)
    }

    // Queue or execute immediately based on priority
    IF command.priority >= HapticPriority.High:
        ExecuteHapticCommand(command)
    ELSE:
        feedbackQueue.Enqueue(command)

FUNCTION ProcessHapticQueue():
    currentTime = GetCurrentTime()

    // Process queued haptic commands
    WHILE feedbackQueue.Count > 0:
        command = feedbackQueue.Peek()

        // Check if it's time to execute
        IF currentTime >= command.startTime:
            feedbackQueue.Dequeue()
            ExecuteHapticCommand(command)
        ELSE:
            BREAK // Commands are ordered by time

FUNCTION ExecuteHapticCommand(command: HapticCommand):
    pattern = command.pattern

    // Send to platform-specific haptic API
    MATCH GetCurrentPlatform():
        CASE iOS:
            ExecuteiOSHaptic(pattern)
        CASE Android:
            ExecuteAndroidHaptic(pattern)
        CASE Windows:
            ExecuteXInputHaptic(pattern)

FUNCTION ScaleHapticPattern(pattern: HapticPattern, scale: Float) -> HapticPattern:
    RETURN HapticPattern{
        leftMotorIntensity: Clamp(pattern.leftMotorIntensity * scale, 0.0, 1.0),
        rightMotorIntensity: Clamp(pattern.rightMotorIntensity * scale, 0.0, 1.0),
        duration: pattern.duration,
        fadeIn: pattern.fadeIn,
        fadeOut: pattern.fadeOut,
        repeatCount: pattern.repeatCount,
        patternType: pattern.patternType
    }
```

### Hybrid Input Management

```pseudocode
STRUCTURE HybridInputManager:
    currentInputMode: InputMode
    lastActiveInputMode: InputMode
    inputModeTimeout: Float = 2.0 // seconds
    lastInputTime: Map<InputMode, Float>
    seamlessSwitching: Boolean = true
    inputPriority: Map<InputMode, Integer>

ENUM InputMode:
    Touch, Controller, Hybrid, Disabled

STRUCTURE HybridInputState:
    touchActive: Boolean
    controllerActive: Boolean
    primaryInputMode: InputMode
    inputTransition: InputTransition
    uiAdaptation: UIAdaptationState

STRUCTURE InputTransition:
    isTransitioning: Boolean
    fromMode: InputMode
    toMode: InputMode
    transitionProgress: Float
    transitionDuration: Float = 0.3

FUNCTION ProcessHybridInput(touchInput: TouchInput, controllerInput: ControllerInput) -> HybridInputState:
    currentTime = GetCurrentTime()

    // Detect active input methods
    touchActive = IsTouchInputActive(touchInput)
    controllerActive = IsControllerInputActive(controllerInput)

    // Update last active times
    IF touchActive:
        lastInputTime[InputMode.Touch] = currentTime

    IF controllerActive:
        lastInputTime[InputMode.Controller] = currentTime

    // Determine primary input mode
    newInputMode = DeterminePrimaryInputMode(touchActive, controllerActive, currentTime)

    // Handle input mode transition
    inputTransition = ProcessInputModeTransition(currentInputMode, newInputMode)

    // Update UI adaptation
    uiAdaptation = UpdateUIForInputMode(newInputMode, inputTransition)

    // Update current mode
    IF NOT inputTransition.isTransitioning:
        currentInputMode = newInputMode

    RETURN HybridInputState{
        touchActive: touchActive,
        controllerActive: controllerActive,
        primaryInputMode: currentInputMode,
        inputTransition: inputTransition,
        uiAdaptation: uiAdaptation
    }

FUNCTION DeterminePrimaryInputMode(touchActive: Boolean, controllerActive: Boolean, currentTime: Float) -> InputMode:
    // Both inputs active - use priority system
    IF touchActive AND controllerActive:
        IF seamlessSwitching:
            // Use most recently active input
            touchLastTime = lastInputTime.Get(InputMode.Touch, 0.0)
            controllerLastTime = lastInputTime.Get(InputMode.Controller, 0.0)

            IF Abs(touchLastTime - controllerLastTime) < 0.1: // Very close timing
                RETURN InputMode.Hybrid
            ELSE IF touchLastTime > controllerLastTime:
                RETURN InputMode.Touch
            ELSE:
                RETURN InputMode.Controller
        ELSE:
            // Use priority-based selection
            touchPriority = inputPriority.Get(InputMode.Touch, 1)
            controllerPriority = inputPriority.Get(InputMode.Controller, 2)

            IF controllerPriority > touchPriority:
                RETURN InputMode.Controller
            ELSE:
                RETURN InputMode.Touch

    // Only one input active
    ELSE IF touchActive:
        RETURN InputMode.Touch
    ELSE IF controllerActive:
        RETURN InputMode.Controller

    // No input active - check timeout
    ELSE:
        timeSinceTouch = currentTime - lastInputTime.Get(InputMode.Touch, 0.0)
        timeSinceController = currentTime - lastInputTime.Get(InputMode.Controller, 0.0)

        IF timeSinceTouch < inputModeTimeout:
            RETURN InputMode.Touch
        ELSE IF timeSinceController < inputModeTimeout:
            RETURN InputMode.Controller
        ELSE:
            RETURN currentInputMode // Keep current mode

FUNCTION ProcessInputModeTransition(fromMode: InputMode, toMode: InputMode) -> InputTransition:
    // No transition needed
    IF fromMode == toMode:
        RETURN InputTransition{
            isTransitioning: false,
            fromMode: fromMode,
            toMode: toMode,
            transitionProgress: 1.0
        }

    // Start new transition
    transitionDuration = GetTransitionDuration(fromMode, toMode)

    RETURN InputTransition{
        isTransitioning: true,
        fromMode: fromMode,
        toMode: toMode,
        transitionProgress: 0.0,
        transitionDuration: transitionDuration
    }

FUNCTION UpdateUIForInputMode(inputMode: InputMode, transition: InputTransition) -> UIAdaptationState:
    adaptation = UIAdaptationState{}

    // Update UI elements based on input mode
    MATCH inputMode:
        CASE Touch:
            adaptation.showTouchControls = true
            adaptation.showControllerPrompts = false
            adaptation.cursorVisible = false

        CASE Controller:
            adaptation.showTouchControls = false
            adaptation.showControllerPrompts = true
            adaptation.cursorVisible = true

        CASE Hybrid:
            adaptation.showTouchControls = true
            adaptation.showControllerPrompts = true
            adaptation.cursorVisible = true

    // Apply transition effects
    IF transition.isTransitioning:
        progress = transition.transitionProgress
        adaptation = InterpolateUIStates(GetUIStateForMode(transition.fromMode), adaptation, progress)

    RETURN adaptation

FUNCTION HandleControllerDisconnection():
    // Gracefully fall back to touch input
    IF currentInputMode == InputMode.Controller:
        TriggerInputModeTransition(InputMode.Controller, InputMode.Touch)
        ShowControllerDisconnectedMessage()
        SaveControllerSettings() // Preserve settings for reconnection

FUNCTION HandleControllerReconnection(controller: DetectedController):
    // Restore controller input mode if it was active
    IF lastActiveInputMode == InputMode.Controller:
        RestoreControllerSettings(controller)
        TriggerInputModeTransition(currentInputMode, InputMode.Controller)
        ShowControllerReconnectedMessage()
```