# Clock Synchronization Pseudocode

## Overview

Network Time Protocol (NTP) style clock synchronization system with adaptive tolerance, drift compensation, and connection handover management for real-time multiplayer gaming.

## Data Structures

```
STRUCTURE ClockSyncState:
    localOffset: float              // Offset from server time (ms)
    roundTripTime: float           // Latest RTT measurement (ms)
    clockDrift: float              // Rate of clock drift (ms/s)
    lastSyncTime: timestamp        // When last sync occurred
    syncCount: integer             // Number of successful syncs
    jitterBuffer: CircularBuffer   // Recent RTT samples
    confidence: float              // Sync quality (0-1)

STRUCTURE ClockSample:
    clientSendTime: timestamp      // T1: Client sends request
    serverReceiveTime: timestamp   // T2: Server receives request
    serverSendTime: timestamp      // T3: Server sends response
    clientReceiveTime: timestamp   // T4: Client receives response
    roundTripTime: float           // Calculated RTT
    offset: float                  // Calculated offset
    quality: float                 // Sample quality metric

STRUCTURE JitterBuffer:
    samples: CircularBuffer<float> // Recent RTT measurements
    size: integer = 32             // Buffer capacity
    minRTT: float                  // Minimum observed RTT
    maxRTT: float                  // Maximum observed RTT
    avgRTT: float                  // Running average
    variance: float                // RTT variance

STRUCTURE AdaptiveToleranceConfig:
    baseToleranceMs: float = 100   // Base tolerance threshold
    minToleranceMs: float = 50     // Minimum allowed tolerance
    maxToleranceMs: float = 500    // Maximum allowed tolerance
    jitterMultiplier: float = 2.0  // Multiplier for jitter-based adjustment
    rttMultiplier: float = 1.5     // Multiplier for RTT-based adjustment

STRUCTURE ConnectionHandoverState:
    isHandoverInProgress: boolean
    handoverStartTime: timestamp
    cooldownPeriodMs: float = 2000 // 2 second cooldown
    preHandoverRTT: float
    postHandoverRTT: float
    connectionType: ConnectionType  // WIFI, CELLULAR, ETHERNET

CONSTANTS:
    SYNC_INTERVAL_MS = 5000        // Sync every 5 seconds
    FAST_SYNC_INTERVAL_MS = 1000   // Fast sync during handover
    MIN_SYNC_SAMPLES = 8           // Minimum samples before trusting
    MAX_CLOCK_JUMP_MS = 1000       // Maximum allowed time jump
    DRIFT_LEARNING_RATE = 0.95     // Exponential smoothing for drift
    OUTLIER_THRESHOLD = 3.0        // Standard deviations for outliers
    HANDOVER_DETECTION_THRESHOLD = 0.3  // 30% RTT change triggers detection
```

## Core Algorithms

### 1. Clock Synchronization (NTP-Style)

```
ALGORITHM: SynchronizeClock
INPUT: networkClient (NetworkClient)
OUTPUT: syncResult (ClockSyncState)

BEGIN
    // Phase 1: Create and send sync request
    sample ← CreateClockSample()
    sample.clientSendTime ← GetLocalTimestamp()

    // Send sync request to server
    request ← {
        type: "CLOCK_SYNC_REQUEST",
        clientTime: sample.clientSendTime,
        sequenceNumber: syncState.syncCount + 1
    }

    SendToServer(request)

    // Phase 2: Receive and process server response
    response ← WaitForResponse(timeout: 5000)

    IF response is null THEN
        LogWarning("Clock sync timeout")
        RETURN syncState  // Return existing state
    END IF

    sample.clientReceiveTime ← GetLocalTimestamp()
    sample.serverReceiveTime ← response.serverReceiveTime
    sample.serverSendTime ← response.serverSendTime

    // Phase 3: Calculate offset and RTT
    CalculateClockMetrics(sample)

    // Phase 4: Validate and filter sample
    IF IsValidSample(sample) THEN
        UpdateJitterBuffer(sample.roundTripTime)

        IF NOT IsOutlier(sample) THEN
            ApplyClockCorrection(sample)
            UpdateDriftEstimate(sample)

            syncState.lastSyncTime ← GetLocalTimestamp()
            syncState.syncCount ← syncState.syncCount + 1

            UpdateConfidence()
        ELSE
            LogWarning("Outlier detected, sample rejected")
        END IF
    END IF

    // Phase 5: Detect connection handover
    CheckForConnectionHandover()

    RETURN syncState
END

SUBROUTINE: CalculateClockMetrics
INPUT: sample (ClockSample)
OUTPUT: void (modifies sample)

BEGIN
    // NTP algorithm for offset and RTT calculation
    // RTT = (T4 - T1) - (T3 - T2)
    sample.roundTripTime ←
        (sample.clientReceiveTime - sample.clientSendTime) -
        (sample.serverSendTime - sample.serverReceiveTime)

    // Offset = ((T2 - T1) + (T3 - T4)) / 2
    sample.offset ←
        ((sample.serverReceiveTime - sample.clientSendTime) +
         (sample.serverSendTime - sample.clientReceiveTime)) / 2.0

    // Quality metric based on RTT (lower is better)
    IF sample.roundTripTime > 0 THEN
        sample.quality ← 1.0 / (1.0 + sample.roundTripTime / 100.0)
    ELSE
        sample.quality ← 0.0  // Invalid sample
    END IF
END
```

### 2. Round-Trip Time Measurement

```
ALGORITHM: MeasureRoundTripTime
INPUT: void
OUTPUT: rtt (float)

BEGIN
    startTime ← GetHighPrecisionTimestamp()

    // Send ping packet
    pingRequest ← {
        type: "PING",
        timestamp: startTime,
        sequence: GenerateSequenceNumber()
    }

    SendToServer(pingRequest)

    // Wait for pong response
    pongResponse ← WaitForPong(timeout: 2000)

    IF pongResponse is null THEN
        RETURN -1  // Timeout indicator
    END IF

    endTime ← GetHighPrecisionTimestamp()
    rtt ← endTime - startTime

    // Validate RTT is reasonable
    IF rtt < 0 OR rtt > 10000 THEN
        LogWarning("Invalid RTT detected: " + rtt)
        RETURN -1
    END IF

    RETURN rtt
END

SUBROUTINE: UpdateJitterBuffer
INPUT: newRTT (float)
OUTPUT: void

BEGIN
    // Add new sample to circular buffer
    jitterBuffer.samples.Push(newRTT)

    // Recalculate statistics
    IF jitterBuffer.samples.Count >= 3 THEN
        jitterBuffer.minRTT ← MIN(jitterBuffer.samples)
        jitterBuffer.maxRTT ← MAX(jitterBuffer.samples)
        jitterBuffer.avgRTT ← MEAN(jitterBuffer.samples)

        // Calculate variance for jitter estimation
        sumSquaredDiff ← 0
        FOR EACH rtt IN jitterBuffer.samples DO
            diff ← rtt - jitterBuffer.avgRTT
            sumSquaredDiff ← sumSquaredDiff + (diff * diff)
        END FOR

        jitterBuffer.variance ← sumSquaredDiff / jitterBuffer.samples.Count
    END IF
END
```

### 3. Clock Offset Calculation and Correction

```
ALGORITHM: ApplyClockCorrection
INPUT: sample (ClockSample)
OUTPUT: void (modifies syncState)

BEGIN
    newOffset ← sample.offset

    // Apply drift correction to offset
    IF syncState.syncCount > MIN_SYNC_SAMPLES THEN
        timeSinceLastSync ← GetLocalTimestamp() - syncState.lastSyncTime
        driftCorrection ← syncState.clockDrift * (timeSinceLastSync / 1000.0)
        newOffset ← newOffset - driftCorrection
    END IF

    // Calculate offset change
    offsetDelta ← ABS(newOffset - syncState.localOffset)

    // Apply correction based on magnitude
    IF offsetDelta < MAX_CLOCK_JUMP_MS THEN
        // Smooth correction using exponential moving average
        alpha ← CalculateSmoothingFactor(sample.quality)
        syncState.localOffset ←
            (alpha * newOffset) + ((1.0 - alpha) * syncState.localOffset)

        syncState.roundTripTime ← sample.roundTripTime
    ELSE
        // Large offset - immediate correction needed
        LogWarning("Large clock jump detected: " + offsetDelta + "ms")
        syncState.localOffset ← newOffset
        syncState.clockDrift ← 0  // Reset drift estimate
    END IF
END

SUBROUTINE: CalculateSmoothingFactor
INPUT: sampleQuality (float)
OUTPUT: alpha (float)

BEGIN
    // Higher quality samples get more weight
    baseAlpha ← 0.2

    // Adjust based on sample quality (0-1)
    alpha ← baseAlpha + (sampleQuality * 0.3)

    // Clamp to reasonable range
    alpha ← CLAMP(alpha, 0.1, 0.5)

    RETURN alpha
END

FUNCTION: GetServerTime
INPUT: void
OUTPUT: serverTimestamp (timestamp)

BEGIN
    localTime ← GetLocalTimestamp()

    // Apply offset correction
    serverTime ← localTime + syncState.localOffset

    // Apply drift correction if available
    IF syncState.syncCount > MIN_SYNC_SAMPLES THEN
        timeSinceSync ← localTime - syncState.lastSyncTime
        driftCorrection ← syncState.clockDrift * (timeSinceSync / 1000.0)
        serverTime ← serverTime + driftCorrection
    END IF

    RETURN serverTime
END
```

### 4. Clock Drift Compensation

```
ALGORITHM: UpdateDriftEstimate
INPUT: sample (ClockSample)
OUTPUT: void (modifies syncState)

BEGIN
    // Need sufficient samples to estimate drift
    IF syncState.syncCount < MIN_SYNC_SAMPLES THEN
        RETURN
    END IF

    // Calculate time elapsed since last sync
    timeSinceLastSync ← GetLocalTimestamp() - syncState.lastSyncTime

    IF timeSinceLastSync < 1000 THEN
        RETURN  // Too soon to estimate drift
    END IF

    // Calculate expected offset if drift is constant
    expectedOffset ← syncState.localOffset +
                     (syncState.clockDrift * (timeSinceLastSync / 1000.0))

    // Calculate observed offset change
    actualOffsetChange ← sample.offset - syncState.localOffset
    expectedOffsetChange ← syncState.clockDrift * (timeSinceLastSync / 1000.0)

    // Calculate new drift estimate (ms per second)
    observedDrift ← (actualOffsetChange / timeSinceLastSync) * 1000.0

    // Apply exponential smoothing to drift estimate
    IF syncState.clockDrift = 0 THEN
        syncState.clockDrift ← observedDrift
    ELSE
        syncState.clockDrift ←
            (DRIFT_LEARNING_RATE * syncState.clockDrift) +
            ((1.0 - DRIFT_LEARNING_RATE) * observedDrift)
    END IF

    // Clamp drift to reasonable bounds (-100ms/s to +100ms/s)
    syncState.clockDrift ← CLAMP(syncState.clockDrift, -100.0, 100.0)

    LogDebug("Clock drift updated: " + syncState.clockDrift + " ms/s")
END

SUBROUTINE: CompensateForDrift
INPUT: timestamp (timestamp)
OUTPUT: compensatedTimestamp (timestamp)

BEGIN
    IF syncState.syncCount < MIN_SYNC_SAMPLES THEN
        RETURN timestamp  // No drift compensation yet
    END IF

    // Calculate drift compensation
    timeSinceSync ← timestamp - syncState.lastSyncTime
    driftCompensation ← syncState.clockDrift * (timeSinceSync / 1000.0)

    compensatedTimestamp ← timestamp + driftCompensation

    RETURN compensatedTimestamp
END
```

### 5. Jitter Buffer Management

```
ALGORITHM: ManageJitterBuffer
INPUT: void
OUTPUT: jitterEstimate (float)

BEGIN
    IF jitterBuffer.samples.Count < 3 THEN
        RETURN 0.0  // Insufficient data
    END IF

    // Calculate jitter as standard deviation of RTT
    mean ← jitterBuffer.avgRTT
    variance ← jitterBuffer.variance
    jitter ← SQRT(variance)

    // Apply outlier filtering
    filteredSamples ← []
    FOR EACH rtt IN jitterBuffer.samples DO
        deviation ← ABS(rtt - mean) / SQRT(variance)
        IF deviation < OUTLIER_THRESHOLD THEN
            filteredSamples.Append(rtt)
        END IF
    END FOR

    // Recalculate with filtered samples
    IF filteredSamples.Count >= 3 THEN
        filteredMean ← MEAN(filteredSamples)
        filteredVariance ← VARIANCE(filteredSamples)
        jitter ← SQRT(filteredVariance)
    END IF

    RETURN jitter
END

FUNCTION: GetRecommendedBufferSize
INPUT: void
OUTPUT: bufferSizeMs (float)

BEGIN
    jitter ← ManageJitterBuffer()
    avgRTT ← jitterBuffer.avgRTT

    // Buffer size = average RTT + (2 * jitter) + base margin
    bufferSize ← avgRTT + (2.0 * jitter) + 50.0

    // Clamp to reasonable range
    bufferSize ← CLAMP(bufferSize, 100.0, 1000.0)

    RETURN bufferSize
END
```

### 6. Adaptive Tolerance System

```
ALGORITHM: CalculateAdaptiveTolerance
INPUT: config (AdaptiveToleranceConfig)
OUTPUT: toleranceMs (float)

BEGIN
    // Start with base tolerance
    tolerance ← config.baseToleranceMs

    // Adjust based on current network conditions
    IF jitterBuffer.samples.Count >= MIN_SYNC_SAMPLES THEN
        // Factor 1: Jitter-based adjustment
        jitter ← ManageJitterBuffer()
        jitterAdjustment ← jitter * config.jitterMultiplier

        // Factor 2: RTT-based adjustment
        rttAdjustment ← jitterBuffer.avgRTT * config.rttMultiplier

        // Factor 3: Confidence-based adjustment
        confidenceFactor ← 1.0 - syncState.confidence
        confidenceAdjustment ← tolerance * confidenceFactor * 0.5

        // Combine adjustments
        tolerance ← tolerance + jitterAdjustment +
                    (rttAdjustment * 0.1) + confidenceAdjustment
    END IF

    // Apply connection handover penalty
    IF handoverState.isHandoverInProgress THEN
        handoverPenalty ← tolerance * 0.5  // 50% increase during handover
        tolerance ← tolerance + handoverPenalty
    END IF

    // Clamp to configured bounds
    tolerance ← CLAMP(tolerance, config.minToleranceMs, config.maxToleranceMs)

    LogDebug("Adaptive tolerance: " + tolerance + "ms")

    RETURN tolerance
END

FUNCTION: IsTimestampValid
INPUT: receivedTimestamp (timestamp), tolerance (float)
OUTPUT: isValid (boolean)

BEGIN
    currentServerTime ← GetServerTime()
    timeDelta ← ABS(receivedTimestamp - currentServerTime)

    // Check if within tolerance
    IF timeDelta <= tolerance THEN
        RETURN true
    END IF

    // Log validation failure
    LogWarning("Timestamp out of tolerance: delta=" +
               timeDelta + "ms, tolerance=" + tolerance + "ms")

    RETURN false
END
```

### 7. Connection Handover Detection and Management

```
ALGORITHM: CheckForConnectionHandover
INPUT: void
OUTPUT: handoverDetected (boolean)

BEGIN
    currentRTT ← jitterBuffer.avgRTT

    // Skip if in cooldown period
    IF handoverState.isHandoverInProgress THEN
        timeSinceHandover ← GetLocalTimestamp() - handoverState.handoverStartTime

        IF timeSinceHandover >= handoverState.cooldownPeriodMs THEN
            // Exit cooldown period
            handoverState.isHandoverInProgress ← false
            handoverState.postHandoverRTT ← currentRTT

            LogInfo("Handover cooldown complete, RTT stabilized at " + currentRTT + "ms")
        END IF

        RETURN false
    END IF

    // Need baseline RTT to detect changes
    IF syncState.syncCount < MIN_SYNC_SAMPLES THEN
        RETURN false
    END IF

    // Detect significant RTT change
    previousRTT ← syncState.roundTripTime
    rttChange ← ABS(currentRTT - previousRTT) / previousRTT

    IF rttChange >= HANDOVER_DETECTION_THRESHOLD THEN
        // Connection handover detected
        LogWarning("Connection handover detected: RTT changed from " +
                   previousRTT + "ms to " + currentRTT + "ms")

        handoverState.isHandoverInProgress ← true
        handoverState.handoverStartTime ← GetLocalTimestamp()
        handoverState.preHandoverRTT ← previousRTT

        // Trigger rapid re-synchronization
        InitiateFastSync()

        // Clear jitter buffer to adapt quickly
        jitterBuffer.samples.Clear()

        RETURN true
    END IF

    RETURN false
END

SUBROUTINE: InitiateFastSync
INPUT: void
OUTPUT: void

BEGIN
    LogInfo("Initiating fast sync due to connection change")

    // Temporarily increase sync frequency
    syncCount ← 0

    WHILE syncCount < 5 DO
        result ← SynchronizeClock(networkClient)

        IF result.confidence > 0.7 THEN
            syncCount ← syncCount + 1
        END IF

        Sleep(FAST_SYNC_INTERVAL_MS)
    END WHILE

    LogInfo("Fast sync complete, confidence: " + syncState.confidence)
END

SUBROUTINE: HandleConnectionTypeChange
INPUT: newConnectionType (ConnectionType)
OUTPUT: void

BEGIN
    previousType ← handoverState.connectionType

    IF newConnectionType ≠ previousType THEN
        LogInfo("Connection type changed: " +
                previousType + " -> " + newConnectionType)

        handoverState.connectionType ← newConnectionType

        // Adjust expectations based on connection type
        SWITCH newConnectionType DO
            CASE WIFI:
                // Expect lower latency, tighter tolerance
                toleranceConfig.baseToleranceMs ← 100
            CASE CELLULAR:
                // Expect higher latency, looser tolerance
                toleranceConfig.baseToleranceMs ← 200
            CASE ETHERNET:
                // Expect lowest latency, tightest tolerance
                toleranceConfig.baseToleranceMs ← 75
        END SWITCH

        // Trigger resync
        CheckForConnectionHandover()
    END IF
END
```

### 8. Outlier Detection and Filtering

```
ALGORITHM: IsOutlier
INPUT: sample (ClockSample)
OUTPUT: isOutlier (boolean)

BEGIN
    // Need sufficient history for outlier detection
    IF syncState.syncCount < MIN_SYNC_SAMPLES THEN
        RETURN false  // Accept all samples during warmup
    END IF

    // Calculate Z-score for RTT
    mean ← jitterBuffer.avgRTT
    stdDev ← SQRT(jitterBuffer.variance)

    IF stdDev < 1.0 THEN
        stdDev ← 1.0  // Prevent division by very small numbers
    END IF

    zScore ← ABS(sample.roundTripTime - mean) / stdDev

    // Check if sample is an outlier
    IF zScore > OUTLIER_THRESHOLD THEN
        LogDebug("Outlier detected: RTT=" + sample.roundTripTime +
                 "ms, Z-score=" + zScore)
        RETURN true
    END IF

    RETURN false
END

SUBROUTINE: IsValidSample
INPUT: sample (ClockSample)
OUTPUT: isValid (boolean)

BEGIN
    // Validation checks
    validations ← [
        sample.roundTripTime > 0,
        sample.roundTripTime < 10000,  // 10 second max RTT
        sample.offset > -86400000,      // Within 24 hours
        sample.offset < 86400000,
        sample.quality > 0.0
    ]

    FOR EACH check IN validations DO
        IF NOT check THEN
            RETURN false
        END IF
    END FOR

    RETURN true
END
```

### 9. Confidence Tracking

```
ALGORITHM: UpdateConfidence
INPUT: void
OUTPUT: void (modifies syncState)

BEGIN
    confidence ← 0.0

    // Factor 1: Number of successful syncs
    syncFactor ← MIN(syncState.syncCount / 20.0, 1.0)
    confidence ← confidence + (syncFactor * 0.3)

    // Factor 2: RTT stability (low jitter is good)
    IF jitterBuffer.samples.Count >= MIN_SYNC_SAMPLES THEN
        jitter ← ManageJitterBuffer()
        avgRTT ← jitterBuffer.avgRTT

        jitterRatio ← jitter / MAX(avgRTT, 1.0)
        stabilityFactor ← 1.0 - MIN(jitterRatio, 1.0)

        confidence ← confidence + (stabilityFactor * 0.4)
    END IF

    // Factor 3: Recent success rate
    recentSyncs ← GetRecentSyncAttempts(count: 10)
    successRate ← recentSyncs.successCount / recentSyncs.totalCount
    confidence ← confidence + (successRate * 0.3)

    // Apply handover penalty
    IF handoverState.isHandoverInProgress THEN
        confidence ← confidence * 0.5
    END IF

    syncState.confidence ← CLAMP(confidence, 0.0, 1.0)
END
```

## Performance Characteristics

```
TIME COMPLEXITY:
    SynchronizeClock:
        - Best case: O(1) - immediate response
        - Average: O(1) - constant time operations
        - Worst case: O(n) - n = jitter buffer size for statistics

    UpdateJitterBuffer:
        - O(n) where n = buffer size (typically 32)

    CalculateAdaptiveTolerance:
        - O(n) where n = jitter buffer size

    CheckForConnectionHandover:
        - O(1) - constant time checks

SPACE COMPLEXITY:
    ClockSyncState: O(1) - fixed size structure
    JitterBuffer: O(n) - n = buffer capacity (32)
    Total: O(n) where n is bounded by buffer size

NETWORK OVERHEAD:
    Bandwidth per sync:
        - Request: ~50 bytes (timestamp + metadata)
        - Response: ~100 bytes (timestamps + server info)
        - Total per sync: ~150 bytes

    Frequency:
        - Normal: 5 seconds interval = 30 bytes/second
        - Fast sync: 1 second interval = 150 bytes/second
        - Negligible overhead for modern networks

LATENCY:
    Sync operation: ~RTT (round-trip time)
    Typical: 20-100ms for good connections
    Fast sync sequence: 5-10 seconds total

ACCURACY:
    Typical offset accuracy: ±10-50ms
    With good conditions: ±5-20ms
    During handover: ±50-200ms
    Drift compensation: <1ms/minute after warmup
```

## Integration Notes

```
INITIALIZATION:
    clockSync ← CreateClockSyncSystem()
    StartSyncLoop(interval: SYNC_INTERVAL_MS)

PERIODIC SYNC:
    EVERY SYNC_INTERVAL_MS:
        SynchronizeClock(networkClient)
        tolerance ← CalculateAdaptiveTolerance(config)
        UpdateConfidence()

EVENT HANDLING:
    ON CONNECTION_CHANGE:
        HandleConnectionTypeChange(newType)
        InitiateFastSync()

    ON NETWORK_DEGRADATION:
        IncreaseSyncFrequency()
        IncreaseToleranceTemporarily()

TIMESTAMP VALIDATION:
    receivedTime ← message.timestamp
    tolerance ← CalculateAdaptiveTolerance(config)

    IF IsTimestampValid(receivedTime, tolerance) THEN
        ProcessMessage(message)
    ELSE
        LogWarning("Rejected message with invalid timestamp")
        RequestResync()
    END IF
```

## Edge Cases and Error Handling

```
EDGE CASES:

1. Server Time Regression:
   IF newServerTime < previousServerTime THEN
       LogError("Server time moved backwards")
       RequestFullResync()
   END IF

2. Extreme Clock Drift:
   IF ABS(clockDrift) > 100 ms/s THEN
       LogWarning("Excessive clock drift detected")
       ResetDriftEstimate()
   END IF

3. Persistent Packet Loss:
   IF consecutiveFailedSyncs > 5 THEN
       IncreaseTolerance(factor: 2.0)
       SwitchToFallbackSync()
   END IF

4. Time Zone Changes:
   IF offsetDelta > 3600000 THEN  // 1 hour
       LogInfo("Large offset detected (possible timezone change)")
       AcceptLargeJump()
   END IF

5. Negative RTT:
   IF calculatedRTT < 0 THEN
       LogError("Negative RTT indicates clock issues")
       DiscardSample()
   END IF
```

## Testing Considerations

```
UNIT TESTS:
    - Clock offset calculation accuracy
    - RTT measurement precision
    - Drift compensation correctness
    - Jitter buffer statistics
    - Outlier detection sensitivity
    - Adaptive tolerance calculations

INTEGRATION TESTS:
    - Full sync cycle completion
    - Handover detection and recovery
    - Multi-client synchronization
    - Network condition adaptation

STRESS TESTS:
    - High packet loss scenarios (20-50%)
    - Variable latency (50-500ms swings)
    - Connection type switches
    - Sustained operation (hours/days)

ACCURACY TESTS:
    - Compare with authoritative time source
    - Measure drift over extended periods
    - Verify confidence metrics
    - Validate timestamp acceptance/rejection
```
