# Network Prediction and Lag Compensation

## Client-Side Prediction

### ALGORITHM: ClientSidePrediction
**INPUT:** localInput (InputState), lastServerState (GameState), deltaTime (float)
**OUTPUT:** predictedState (GameState)

```
ALGORITHM: ClientSidePrediction
INPUT: localInput, lastServerState, deltaTime
OUTPUT: predictedState

CONSTANTS:
    MAX_PREDICTION_TIME = 0.5    // Maximum time to predict ahead
    INPUT_BUFFER_SIZE = 128      // Number of inputs to buffer
    ROLLBACK_THRESHOLD = 0.1     // Position difference threshold for rollback

BEGIN
    predictedState ← lastServerState

    // Get all unacknowledged inputs since last server state
    unacknowledgedInputs ← InputBuffer.GetInputsSince(lastServerState.inputSequence)

    // Apply each input in chronological order
    FOR EACH input IN unacknowledgedInputs DO
        // Limit prediction time to prevent excessive drift
        timeDelta ← MIN(input.deltaTime, MAX_PREDICTION_TIME / unacknowledgedInputs.length)

        // Apply physics simulation with this input
        predictedState ← SimulatePhysicsStep(predictedState, input, timeDelta)
        predictedState.inputSequence ← input.sequence
    END FOR

    // Store predicted state for later rollback if needed
    PredictionHistory.StoreState(predictedState)

    RETURN predictedState
END
```

## Server Reconciliation

### ALGORITHM: ServerReconciliation
**INPUT:** authorativeState (GameState), clientPredictedState (GameState)
**OUTPUT:** reconciledState (GameState)

```
ALGORITHM: ServerReconciliation
INPUT: authorativeState, clientPredictedState
OUTPUT: reconciledState

CONSTANTS:
    POSITION_TOLERANCE = 0.5     // Acceptable position difference in meters
    VELOCITY_TOLERANCE = 2.0     // Acceptable velocity difference in m/s
    SMOOTH_CORRECTION_TIME = 0.2 // Time to smoothly correct differences

BEGIN
    reconciledState ← clientPredictedState

    // Check for significant differences between server and client
    positionError ← Distance(authorativeState.position, clientPredictedState.position)
    velocityError ← Distance(authorativeState.velocity, clientPredictedState.velocity)

    IF positionError > POSITION_TOLERANCE OR velocityError > VELOCITY_TOLERANCE THEN
        // Significant difference detected, need to reconcile

        // Determine if we should snap or smooth the correction
        IF positionError > POSITION_TOLERANCE * 5 THEN
            // Large error, snap immediately
            reconciledState.position ← authorativeState.position
            reconciledState.velocity ← authorativeState.velocity

            // Clear prediction history as it's now invalid
            PredictionHistory.Clear()
        ELSE
            // Small error, smooth correction over time
            correctionFactor ← CalculateCorrectionFactor(positionError, velocityError)

            reconciledState.position ← Lerp(
                clientPredictedState.position,
                authorativeState.position,
                correctionFactor
            )

            reconciledState.velocity ← Lerp(
                clientPredictedState.velocity,
                authorativeState.velocity,
                correctionFactor
            )

            // Re-apply inputs from the corrected state
            reconciledState ← ReapplyInputsFromState(reconciledState, authorativeState.inputSequence)
        END IF
    END IF

    RETURN reconciledState
END

SUBROUTINE: ReapplyInputsFromState
INPUT: correctedState, serverInputSequence
OUTPUT: reappliedState

BEGIN
    reappliedState ← correctedState

    // Get all inputs that occurred after the server state
    inputsToReapply ← InputBuffer.GetInputsAfter(serverInputSequence)

    // Re-simulate physics with these inputs
    FOR EACH input IN inputsToReapply DO
        reappliedState ← SimulatePhysicsStep(reappliedState, input, input.deltaTime)
    END FOR

    RETURN reappliedState
END
```

## Lag Compensation for Hit Detection

### ALGORITHM: LagCompensatedHitRegistration
**INPUT:** hitRequest (HitRequest), serverTime (float), playerHistory (Array<PlayerStateHistory>)
**OUTPUT:** hitResult (HitValidationResult)

```
ALGORITHM: LagCompensatedHitRegistration
INPUT: hitRequest, serverTime, playerHistory
OUTPUT: hitResult

CONSTANTS:
    MAX_LAG_COMPENSATION = 0.3   // Maximum lag compensation in seconds
    ANTI_CHEAT_TOLERANCE = 0.05  // Additional tolerance for anti-cheat
    MIN_HIT_DISTANCE = 0.1       // Minimum distance for valid hit

BEGIN
    hitResult ← InitializeHitResult()

    // Calculate the compensation time
    clientLatency ← CalculateLatency(hitRequest.playerId)
    compensationTime ← MIN(clientLatency + ANTI_CHEAT_TOLERANCE, MAX_LAG_COMPENSATION)

    // Find the target's state at the time of the shot
    targetTime ← serverTime - compensationTime
    targetState ← InterpolatePlayerState(playerHistory, hitRequest.targetId, targetTime)

    IF targetState = null THEN
        hitResult.isValid ← false
        hitResult.reason ← "Unable to find target state"
        RETURN hitResult
    END IF

    // Validate the hit using the compensated target state
    isValidHit ← ValidateHitGeometry(hitRequest, targetState)

    IF isValidHit THEN
        // Calculate hit distance for damage calculation
        hitDistance ← Distance(hitRequest.shotOrigin, targetState.position)

        // Anti-cheat validation
        IF hitDistance < MIN_HIT_DISTANCE THEN
            hitResult.isValid ← false
            hitResult.reason ← "Hit distance too close (possible cheat)"
            RETURN hitResult
        END IF

        // Validate shot angle and timing
        IF ValidateShotTiming(hitRequest, targetState) AND
           ValidateShotAngle(hitRequest, targetState) THEN

            hitResult.isValid ← true
            hitResult.damage ← CalculateDamage(hitRequest.weaponType, hitDistance)
            hitResult.hitPosition ← CalculateHitPosition(hitRequest, targetState)
            hitResult.compensationApplied ← compensationTime
        ELSE
            hitResult.isValid ← false
            hitResult.reason ← "Shot validation failed"
        END IF
    ELSE
        hitResult.isValid ← false
        hitResult.reason ← "Hit geometry validation failed"
    END IF

    RETURN hitResult
END

SUBROUTINE: InterpolatePlayerState
INPUT: playerHistory, playerId, targetTime
OUTPUT: interpolatedState

BEGIN
    playerStates ← playerHistory.GetStatesForPlayer(playerId)

    // Find states before and after target time
    beforeState ← null
    afterState ← null

    FOR EACH state IN playerStates DO
        IF state.timestamp <= targetTime THEN
            beforeState ← state
        ELSE IF afterState = null THEN
            afterState ← state
            BREAK
        END IF
    END FOR

    IF beforeState = null OR afterState = null THEN
        RETURN null  // Unable to interpolate
    END IF

    // Calculate interpolation factor
    timeDiff ← afterState.timestamp - beforeState.timestamp
    IF timeDiff = 0 THEN
        RETURN beforeState
    END IF

    lerpFactor ← (targetTime - beforeState.timestamp) / timeDiff
    lerpFactor ← CLAMP(lerpFactor, 0.0, 1.0)

    // Interpolate between states
    interpolatedState ← CreatePlayerState()
    interpolatedState.position ← Lerp(beforeState.position, afterState.position, lerpFactor)
    interpolatedState.rotation ← Slerp(beforeState.rotation, afterState.rotation, lerpFactor)
    interpolatedState.velocity ← Lerp(beforeState.velocity, afterState.velocity, lerpFactor)
    interpolatedState.timestamp ← targetTime

    RETURN interpolatedState
END
```

## Smooth Interpolation for Remote Players

### ALGORITHM: SmoothRemotePlayerInterpolation
**INPUT:** remotePlayer (RemotePlayerState), targetState (PlayerState), deltaTime (float)
**OUTPUT:** interpolatedPlayer (RemotePlayerState)

```
ALGORITHM: SmoothRemotePlayerInterpolation
INPUT: remotePlayer, targetState, deltaTime
OUTPUT: interpolatedPlayer

CONSTANTS:
    INTERPOLATION_DELAY = 0.1    // Delay to ensure smooth interpolation
    MAX_EXTRAPOLATION_TIME = 0.05 // Maximum time to extrapolate
    SNAP_THRESHOLD = 5.0         // Distance threshold for snapping
    ROTATION_SNAP_THRESHOLD = 1.5 // Rotation threshold for snapping (radians)

BEGIN
    interpolatedPlayer ← remotePlayer

    // Calculate interpolation timestamp (slightly in the past for smoothness)
    renderTime ← GetCurrentTime() - INTERPOLATION_DELAY

    // Get two states to interpolate between
    stateBuffer ← remotePlayer.stateHistory
    state1 ← GetStateBeforeTime(stateBuffer, renderTime)
    state2 ← GetStateAfterTime(stateBuffer, renderTime)

    IF state1 = null AND state2 = null THEN
        // No states available, use current state
        RETURN interpolatedPlayer
    END IF

    IF state1 ≠ null AND state2 = null THEN
        // Only one state available, extrapolate if recent enough
        timeSinceState ← renderTime - state1.timestamp

        IF timeSinceState <= MAX_EXTRAPOLATION_TIME THEN
            // Extrapolate position using velocity
            extrapolatedPosition ← state1.position + (state1.velocity * timeSinceState)
            interpolatedPlayer.position ← extrapolatedPosition
            interpolatedPlayer.rotation ← state1.rotation
        ELSE
            // State too old, use as-is
            interpolatedPlayer.position ← state1.position
            interpolatedPlayer.rotation ← state1.rotation
        END IF
    ELSE IF state1 ≠ null AND state2 ≠ null THEN
        // Two states available, interpolate between them
        timeDiff ← state2.timestamp - state1.timestamp

        IF timeDiff > 0 THEN
            lerpFactor ← (renderTime - state1.timestamp) / timeDiff
            lerpFactor ← CLAMP(lerpFactor, 0.0, 1.0)

            // Check for large position differences (possible teleport)
            positionDiff ← Distance(state1.position, state2.position)

            IF positionDiff > SNAP_THRESHOLD THEN
                // Large movement, snap to newer state
                interpolatedPlayer.position ← state2.position
                interpolatedPlayer.rotation ← state2.rotation
            ELSE
                // Normal movement, interpolate smoothly
                interpolatedPlayer.position ← Lerp(state1.position, state2.position, lerpFactor)

                // Check rotation difference
                rotationDiff ← QuaternionAngle(state1.rotation, state2.rotation)

                IF rotationDiff > ROTATION_SNAP_THRESHOLD THEN
                    interpolatedPlayer.rotation ← state2.rotation
                ELSE
                    interpolatedPlayer.rotation ← Slerp(state1.rotation, state2.rotation, lerpFactor)
                END IF
            END IF
        ELSE
            // States have same timestamp, use newer one
            interpolatedPlayer.position ← state2.position
            interpolatedPlayer.rotation ← state2.rotation
        END IF
    END IF

    // Clean up old states from buffer
    CleanupOldStates(stateBuffer, renderTime - 1.0)  // Keep 1 second of history

    RETURN interpolatedPlayer
END
```

## Adaptive Network Synchronization

### ALGORITHM: AdaptiveNetworkSync
**INPUT:** networkConditions (NetworkStats), gameState (GameState)
**OUTPUT:** syncConfig (SynchronizationConfig)

```
ALGORITHM: AdaptiveNetworkSync
INPUT: networkConditions, gameState
OUTPUT: syncConfig

CONSTANTS:
    LOW_LATENCY_THRESHOLD = 50   // ms
    HIGH_LATENCY_THRESHOLD = 200 // ms
    LOW_PACKET_LOSS_THRESHOLD = 1.0  // %
    HIGH_PACKET_LOSS_THRESHOLD = 5.0 // %

BEGIN
    syncConfig ← InitializeSyncConfig()

    // Analyze network conditions
    avgLatency ← networkConditions.averageLatency
    packetLoss ← networkConditions.packetLossPercent
    jitter ← networkConditions.jitter

    // Adjust update frequency based on conditions
    IF avgLatency < LOW_LATENCY_THRESHOLD AND packetLoss < LOW_PACKET_LOSS_THRESHOLD THEN
        // Good network conditions - high frequency updates
        syncConfig.updateFrequency ← 60.0      // 60 Hz
        syncConfig.interpolationDelay ← 0.05   // 50ms delay
        syncConfig.predictionTime ← 0.1        // 100ms prediction
    ELSE IF avgLatency < HIGH_LATENCY_THRESHOLD AND packetLoss < HIGH_PACKET_LOSS_THRESHOLD THEN
        // Average network conditions - medium frequency
        syncConfig.updateFrequency ← 30.0      // 30 Hz
        syncConfig.interpolationDelay ← 0.1    // 100ms delay
        syncConfig.predictionTime ← 0.2        // 200ms prediction
    ELSE
        // Poor network conditions - low frequency, more buffering
        syncConfig.updateFrequency ← 15.0      // 15 Hz
        syncConfig.interpolationDelay ← 0.2    // 200ms delay
        syncConfig.predictionTime ← 0.3        // 300ms prediction
    END IF

    // Adjust compression based on bandwidth
    IF networkConditions.bandwidth < 1000000 THEN  // < 1 Mbps
        syncConfig.useCompression ← true
        syncConfig.compressionLevel ← HIGH_COMPRESSION
    ELSE IF networkConditions.bandwidth < 5000000 THEN  // < 5 Mbps
        syncConfig.useCompression ← true
        syncConfig.compressionLevel ← MEDIUM_COMPRESSION
    ELSE
        syncConfig.useCompression ← false
    END IF

    // Adjust delta compression based on jitter
    IF jitter > 50 THEN  // High jitter
        syncConfig.useDeltaCompression ← false  // More reliable
        syncConfig.sendRedundantData ← true
    ELSE
        syncConfig.useDeltaCompression ← true
        syncConfig.sendRedundantData ← false
    END IF

    // Adjust lag compensation based on latency
    syncConfig.maxLagCompensation ← MIN(avgLatency * 0.001 + 0.05, 0.5)

    RETURN syncConfig
END
```

## Complexity Analysis

### Time Complexity:
- **ClientSidePrediction**: O(n) where n = number of unacknowledged inputs
- **ServerReconciliation**: O(m) where m = number of inputs to reapply
- **LagCompensatedHitRegistration**: O(h) where h = history buffer size
- **SmoothRemotePlayerInterpolation**: O(1) - Constant time interpolation

### Space Complexity:
- **Input Buffer**: O(b) where b = buffer size (typically 128 inputs)
- **Player History**: O(p×h×f) where p = players, h = history length, f = frame rate
- **Prediction States**: O(s) where s = stored prediction states

### Network Optimizations:
1. **Adaptive Frequency**: Adjusts update rate based on network conditions
2. **Delta Compression**: Only sends changes since last acknowledged state
3. **Lag Compensation**: Validates hits using historical player positions
4. **Interpolation Buffering**: Smooth rendering despite network irregularities
5. **Prediction Rollback**: Maintains responsive controls with server validation

## Data Structures

```
STRUCTURE: NetworkStats
    averageLatency: float       // Average round-trip time in milliseconds
    packetLossPercent: float    // Packet loss percentage
    jitter: float               // Latency variation in milliseconds
    bandwidth: integer          // Available bandwidth in bits per second

STRUCTURE: SynchronizationConfig
    updateFrequency: float      // Network updates per second
    interpolationDelay: float   // Delay for smooth interpolation
    predictionTime: float       // Maximum prediction time
    maxLagCompensation: float   // Maximum lag compensation time
    useCompression: boolean     // Enable data compression
    compressionLevel: CompressionLevel
    useDeltaCompression: boolean // Enable delta compression
    sendRedundantData: boolean  // Send redundant data for reliability

STRUCTURE: HitRequest
    playerId: string            // ID of player making the hit
    targetId: string            // ID of target player
    shotOrigin: Vector3         // Origin point of shot
    shotDirection: Vector3      // Direction of shot
    weaponType: WeaponType      // Type of weapon used
    clientTime: float           // Client timestamp of shot

STRUCTURE: HitValidationResult
    isValid: boolean            // Whether hit is valid
    damage: float               // Calculated damage
    hitPosition: Vector3        // World position of hit
    compensationApplied: float  // Amount of lag compensation applied
    reason: string              // Reason for validation failure

STRUCTURE: PlayerStateHistory
    playerId: string            // Player identifier
    states: Array<PlayerState>  // Historical states
    maxHistoryLength: integer   // Maximum states to keep

STRUCTURE: InputBuffer
    inputs: Array<InputState>   // Buffered input states
    maxBufferSize: integer      // Maximum buffer size
    acknowledgedSequence: integer // Last acknowledged input sequence
```