# Network Input Handling
## Hive Asteroids Royale 3D - Online Play Input Management

### Input Buffering and Network Send

```pseudocode
STRUCTURE NetworkInputManager:
    inputBuffer: RingBuffer<NetworkInputFrame>
    sendQueue: Queue<NetworkInputPacket>
    lastSentFrameId: Integer
    bufferSize: Integer = 30 // frames
    sendRate: Float = 20.0 // packets per second

STRUCTURE NetworkInputFrame:
    frameId: Integer
    timestamp: Long
    playerInputs: List<PlayerInput>
    checksum: Integer

STRUCTURE PlayerInput:
    playerId: Integer
    inputType: InputType
    data: InputData
    sequenceNumber: Integer

STRUCTURE InputData:
    joystickVector: Vector2
    buttonStates: BitMask
    gestureData: GestureData
    position: Vector2

FUNCTION BufferInputForNetwork(localInput: PlayerInput):
    currentFrameId = GetCurrentFrameId()

    // Get or create frame for current tick
    frame = GetOrCreateFrame(currentFrameId)

    // Add input to frame
    frame.playerInputs.Add(localInput)

    // Calculate checksum for integrity
    frame.checksum = CalculateChecksum(frame)

    // Add to buffer
    inputBuffer.Push(frame)

    // Send if ready
    IF ShouldSendInput():
        SendBufferedInputs()

FUNCTION ShouldSendInput() -> Boolean:
    timeSinceLastSend = GetTimeSinceLastSend()
    sendInterval = 1000.0 / sendRate // milliseconds

    RETURN timeSinceLastSend >= sendInterval

FUNCTION SendBufferedInputs():
    framesToSend = List<NetworkInputFrame>()

    // Collect frames to send
    FOR frameId = lastSentFrameId + 1 TO GetCurrentFrameId():
        frame = GetFrame(frameId)
        IF frame != null:
            framesToSend.Add(frame)

    // Create network packet
    packet = NetworkInputPacket{
        frames: framesToSend,
        timestamp: GetNetworkTime(),
        reliability: PacketReliability.ReliableSequenced
    }

    // Send packet
    networkManager.SendPacket(packet)
    lastSentFrameId = GetCurrentFrameId()
```

### Input Prediction for Responsive Controls

```pseudocode
STRUCTURE InputPredictor:
    predictionHistory: RingBuffer<PredictionFrame>
    rollbackFrames: Map<Integer, GameState>
    maxRollbackFrames: Integer = 8

STRUCTURE PredictionFrame:
    frameId: Integer
    predictedInput: PlayerInput
    actualInput: PlayerInput
    predictionAccuracy: Float

FUNCTION PredictPlayerInput(playerId: Integer, targetFrame: Integer) -> PlayerInput:
    recentInputs = GetRecentInputs(playerId, 5)

    IF recentInputs.Size() < 2:
        RETURN GetLastKnownInput(playerId)

    // Linear prediction based on recent inputs
    prediction = LinearPrediction(recentInputs)

    // Apply smoothing to reduce jitter
    smoothedPrediction = SmoothPrediction(prediction, playerId)

    // Store prediction for validation
    StorePrediction(targetFrame, smoothedPrediction)

    RETURN smoothedPrediction

FUNCTION LinearPrediction(inputs: List<PlayerInput>) -> PlayerInput:
    // Calculate velocity and acceleration
    latest = inputs[inputs.Size() - 1]
    previous = inputs[inputs.Size() - 2]

    deltaTime = latest.timestamp - previous.timestamp

    // Joystick prediction
    joystickVelocity = (latest.data.joystickVector - previous.data.joystickVector) / deltaTime
    predictedJoystick = latest.data.joystickVector + (joystickVelocity * GetFrameTime())

    // Button state prediction (maintain current state)
    predictedButtons = latest.data.buttonStates

    RETURN PlayerInput{
        playerId: latest.playerId,
        inputType: latest.inputType,
        data: InputData{
            joystickVector: ClampJoystick(predictedJoystick),
            buttonStates: predictedButtons,
            position: latest.data.position
        }
    }

FUNCTION ValidatePrediction(frameId: Integer, actualInput: PlayerInput):
    predictedInput = GetPrediction(frameId)

    IF predictedInput != null:
        accuracy = CalculatePredictionAccuracy(predictedInput, actualInput)

        predictionFrame = PredictionFrame{
            frameId: frameId,
            predictedInput: predictedInput,
            actualInput: actualInput,
            predictionAccuracy: accuracy
        }

        predictionHistory.Push(predictionFrame)

        // If prediction was significantly wrong, trigger rollback
        IF accuracy < 0.7:
            TriggerRollback(frameId)

FUNCTION CalculatePredictionAccuracy(predicted: PlayerInput, actual: PlayerInput) -> Float:
    joystickError = Distance(predicted.data.joystickVector, actual.data.joystickVector)
    buttonError = CountDifferentBits(predicted.data.buttonStates, actual.data.buttonStates)

    joystickAccuracy = 1.0 - Clamp(joystickError / 2.0, 0.0, 1.0)
    buttonAccuracy = 1.0 - (buttonError / 8.0) // Assuming 8 buttons

    RETURN (joystickAccuracy + buttonAccuracy) / 2.0
```

### Input Validation and Sanitization

```pseudocode
STRUCTURE InputValidator:
    validationRules: Map<InputType, ValidationRule>
    suspiciousActivityThreshold: Float = 0.8
    playerTrustScores: Map<Integer, Float>

STRUCTURE ValidationRule:
    maxMagnitude: Float
    maxChangeRate: Float
    allowedButtons: BitMask
    frequencyLimit: Float

FUNCTION ValidatePlayerInput(input: PlayerInput) -> ValidationResult:
    result = ValidationResult{
        isValid: true,
        violations: List<ValidationViolation>(),
        trustScore: GetPlayerTrustScore(input.playerId)
    }

    // Validate joystick input
    joystickValidation = ValidateJoystickInput(input.data.joystickVector)
    IF NOT joystickValidation.isValid:
        result.violations.AddAll(joystickValidation.violations)

    // Validate button inputs
    buttonValidation = ValidateButtonInput(input.data.buttonStates)
    IF NOT buttonValidation.isValid:
        result.violations.AddAll(buttonValidation.violations)

    // Validate input frequency
    frequencyValidation = ValidateInputFrequency(input)
    IF NOT frequencyValidation.isValid:
        result.violations.AddAll(frequencyValidation.violations)

    // Check for impossible input combinations
    combinationValidation = ValidateInputCombination(input)
    IF NOT combinationValidation.isValid:
        result.violations.AddAll(combinationValidation.violations)

    result.isValid = result.violations.Size() == 0

    // Update trust score
    UpdatePlayerTrustScore(input.playerId, result)

    RETURN result

FUNCTION ValidateJoystickInput(joystick: Vector2) -> ValidationResult:
    rule = validationRules[InputType.Joystick]

    violations = List<ValidationViolation>()

    // Check magnitude
    IF joystick.magnitude > rule.maxMagnitude:
        violations.Add(ValidationViolation.ExcessiveMagnitude)

    // Check for impossible precision (too many decimal places)
    IF HasExcessivePrecision(joystick):
        violations.Add(ValidationViolation.ImpossiblePrecision)

    // Check for unnatural movement patterns
    IF IsUnnatural(joystick):
        violations.Add(ValidationViolation.UnnaturalMovement)

    RETURN ValidationResult{
        isValid: violations.Size() == 0,
        violations: violations
    }

FUNCTION ValidateInputFrequency(input: PlayerInput) -> ValidationResult:
    playerId = input.playerId
    currentTime = GetNetworkTime()

    recentInputs = GetRecentInputs(playerId, 1000) // Last 1 second

    inputsPerSecond = recentInputs.Size()

    rule = validationRules[input.inputType]

    IF inputsPerSecond > rule.frequencyLimit:
        RETURN ValidationResult{
            isValid: false,
            violations: [ValidationViolation.ExcessiveFrequency]
        }

    RETURN ValidationResult{isValid: true, violations: []}

FUNCTION SanitizeInput(input: PlayerInput) -> PlayerInput:
    sanitized = input.Clone()

    // Clamp joystick to valid range
    sanitized.data.joystickVector = ClampVector(input.data.joystickVector, -1.0, 1.0)

    // Remove invalid button combinations
    sanitized.data.buttonStates = RemoveInvalidButtons(input.data.buttonStates)

    // Quantize to reduce precision exploits
    sanitized.data.joystickVector = QuantizeVector(sanitized.data.joystickVector, 0.01)

    RETURN sanitized
```

### Lag Compensation for Online Play

```pseudocode
STRUCTURE LagCompensator:
    playerLatencies: Map<Integer, Float>
    compensationHistory: RingBuffer<CompensationFrame>
    maxCompensationTime: Float = 200.0 // milliseconds

STRUCTURE CompensationFrame:
    frameId: Integer
    playerStates: Map<Integer, PlayerState>
    timestamp: Long

FUNCTION CompensateForLag(playerId: Integer, input: PlayerInput) -> PlayerInput:
    playerLatency = GetPlayerLatency(playerId)

    IF playerLatency <= 0:
        RETURN input // No compensation needed

    compensationTime = Min(playerLatency, maxCompensationTime)

    // Rewind game state to when player actually performed input
    targetTime = input.timestamp - compensationTime
    rewindFrame = FindFrameAtTime(targetTime)

    // Apply input at rewound state
    compensatedInput = ApplyInputAtFrame(input, rewindFrame)

    RETURN compensatedInput

FUNCTION CalculatePlayerLatency(playerId: Integer):
    // Use ping measurements and frame timing
    ping = GetPlayerPing(playerId)
    jitter = GetPlayerJitter(playerId)

    // Estimate one-way latency
    oneWayLatency = ping / 2.0

    // Add jitter buffer
    estimatedLatency = oneWayLatency + jitter

    playerLatencies[playerId] = estimatedLatency

FUNCTION SynchronizeInputTiming():
    // Collect all player inputs for current frame
    allInputs = CollectPlayerInputs()

    // Find the latest input timestamp
    latestTimestamp = 0
    FOR each input IN allInputs:
        latestTimestamp = Max(latestTimestamp, input.timestamp)

    // Adjust frame timing to accommodate slowest player
    frameAdjustment = CalculateFrameAdjustment(latestTimestamp)

    // Apply timing adjustment
    AdjustFrameTiming(frameAdjustment)
```

### Smooth Interpolation Algorithms

```pseudocode
STRUCTURE InputInterpolator:
    interpolationBuffer: RingBuffer<InterpolationFrame>
    interpolationDelay: Float = 50.0 // milliseconds

STRUCTURE InterpolationFrame:
    timestamp: Long
    inputs: Map<Integer, PlayerInput>

FUNCTION InterpolatePlayerInput(playerId: Integer, targetTime: Long) -> PlayerInput:
    // Find two frames to interpolate between
    beforeFrame = FindFrameBefore(targetTime)
    afterFrame = FindFrameAfter(targetTime)

    IF beforeFrame == null:
        RETURN GetLatestInput(playerId)

    IF afterFrame == null:
        RETURN beforeFrame.inputs[playerId]

    // Calculate interpolation factor
    timeDelta = afterFrame.timestamp - beforeFrame.timestamp
    t = (targetTime - beforeFrame.timestamp) / timeDelta

    // Interpolate between inputs
    beforeInput = beforeFrame.inputs[playerId]
    afterInput = afterFrame.inputs[playerId]

    RETURN InterpolateBetweenInputs(beforeInput, afterInput, t)

FUNCTION InterpolateBetweenInputs(input1: PlayerInput, input2: PlayerInput, t: Float) -> PlayerInput:
    interpolatedInput = PlayerInput{
        playerId: input1.playerId,
        inputType: input1.inputType,
        sequenceNumber: input1.sequenceNumber
    }

    // Interpolate joystick smoothly
    interpolatedInput.data.joystickVector = Vector2.Lerp(
        input1.data.joystickVector,
        input2.data.joystickVector,
        SmoothStep(t)
    )

    // Button states - use threshold for transition
    IF t < 0.5:
        interpolatedInput.data.buttonStates = input1.data.buttonStates
    ELSE:
        interpolatedInput.data.buttonStates = input2.data.buttonStates

    // Interpolate position
    interpolatedInput.data.position = Vector2.Lerp(
        input1.data.position,
        input2.data.position,
        SmoothStep(t)
    )

    RETURN interpolatedInput

FUNCTION SmoothStep(t: Float) -> Float:
    t = Clamp(t, 0.0, 1.0)
    RETURN t * t * (3.0 - 2.0 * t)

FUNCTION AdaptiveInterpolation(playerId: Integer):
    playerLatency = GetPlayerLatency(playerId)
    jitter = GetPlayerJitter(playerId)

    // Adjust interpolation delay based on network conditions
    IF jitter > 20.0:
        interpolationDelay = playerLatency + (jitter * 2.0)
    ELSE:
        interpolationDelay = playerLatency + 30.0

    // Clamp to reasonable range
    interpolationDelay = Clamp(interpolationDelay, 20.0, 150.0)
```

### Input Reconciliation System

```pseudocode
STRUCTURE InputReconciler:
    serverInputHistory: RingBuffer<ServerInputFrame>
    clientPredictionHistory: RingBuffer<ClientPredictionFrame>
    mispredictionThreshold: Float = 0.1

STRUCTURE ServerInputFrame:
    frameId: Integer
    authoritative: Boolean
    inputs: Map<Integer, PlayerInput>

FUNCTION ReconcileWithServer(serverFrame: ServerInputFrame):
    frameId = serverFrame.frameId

    // Find corresponding client prediction
    clientFrame = FindClientPrediction(frameId)

    IF clientFrame == null:
        RETURN // No prediction to reconcile

    // Compare server authoritative input with client prediction
    FOR each playerId IN serverFrame.inputs.Keys():
        serverInput = serverFrame.inputs[playerId]
        clientInput = clientFrame.predictedInputs[playerId]

        misprediction = CalculateMisprediction(serverInput, clientInput)

        IF misprediction > mispredictionThreshold:
            // Significant misprediction - need to correct
            CorrectPrediction(frameId, playerId, serverInput, clientInput)

FUNCTION CorrectPrediction(frameId: Integer, playerId: Integer,
                          serverInput: PlayerInput, clientInput: PlayerInput):
    // Apply server correction
    correctedState = ApplyServerCorrection(frameId, serverInput)

    // Re-simulate forward from correction point
    ResimulateFromFrame(frameId, correctedState)

    // Update prediction algorithm to reduce future mispredictions
    UpdatePredictionModel(playerId, serverInput, clientInput)

FUNCTION ResimulateFromFrame(startFrameId: Integer, correctedState: GameState):
    currentState = correctedState

    // Re-run simulation from correction point to present
    FOR frameId = startFrameId + 1 TO GetCurrentFrameId():
        frameInputs = GetInputsForFrame(frameId)
        currentState = SimulateFrame(currentState, frameInputs)

    // Apply corrected state
    SetGameState(currentState)

FUNCTION UpdatePredictionModel(playerId: Integer, actual: PlayerInput, predicted: PlayerInput):
    // Analyze prediction error
    error = AnalyzePredictionError(actual, predicted)

    // Adjust prediction parameters
    AdjustPredictionParameters(playerId, error)

    // Store for learning
    StorePredictionSample(playerId, actual, predicted, error)
```