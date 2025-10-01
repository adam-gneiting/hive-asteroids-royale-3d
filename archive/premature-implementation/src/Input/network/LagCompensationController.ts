/**
 * Lag Compensation Controller
 * Handles network latency compensation for responsive networked input
 */

import {
  InputAction,
  NetworkInputAction,
  InputPrediction,
  InputState,
  Vector2,
  InputActionType
} from '../types/InputTypes';

export class LagCompensationController {
  private networkLatency: number = 0;
  private latencyHistory: number[] = [];
  private serverTime: number = 0;
  private timeOffset: number = 0;
  private inputBuffer: TimestampedInputAction[] = [];
  private serverStateBuffer: ServerState[] = [];
  private reconciliationQueue: ReconciliationEntry[] = [];
  private predictionSystem: InputPredictionSystem | null = null;

  // Configuration
  private maxBufferSize: number = 1000;
  private latencyHistorySize: number = 20;
  private reconciliationWindow: number = 2000; // ms
  private predictionEnabled: boolean = true;
  private rollbackEnabled: boolean = true;
  private interpolationEnabled: boolean = true;

  // Metrics
  private metrics: LagCompensationMetrics;

  constructor() {
    this.metrics = this.createInitialMetrics();
    this.startLatencyMeasurement();
  }

  /**
   * Set the prediction system for enhanced compensation
   */
  setPredictionSystem(predictionSystem: InputPredictionSystem): void {
    this.predictionSystem = predictionSystem;
  }

  /**
   * Process incoming input action with lag compensation
   */
  processInputAction(action: InputAction): CompensatedInputAction {
    const startTime = performance.now();
    const clientTime = Date.now();
    const compensatedTimestamp = this.compensateTimestamp(action.timestamp);

    // Store in buffer for reconciliation
    const timestampedAction: TimestampedInputAction = {
      action,
      clientTime,
      serverTime: compensatedTimestamp,
      processed: false,
      predicted: false
    };

    this.inputBuffer.push(timestampedAction);
    this.trimBuffer();

    // Apply lag compensation techniques
    const compensatedAction = this.applyLagCompensation(action, compensatedTimestamp);

    // Update metrics
    this.updateProcessingMetrics(performance.now() - startTime);

    return compensatedAction;
  }

  /**
   * Handle server state update and reconcile predictions
   */
  onServerStateUpdate(serverState: ServerState): void {
    this.serverStateBuffer.push(serverState);
    this.trimServerStateBuffer();

    // Update time synchronization
    this.updateTimeSync(serverState.timestamp);

    // Reconcile predictions with server state
    if (this.rollbackEnabled) {
      this.reconcileWithServerState(serverState);
    }

    // Update latency measurements
    this.updateLatencyMeasurement(serverState);
  }

  /**
   * Apply various lag compensation techniques
   */
  private applyLagCompensation(action: InputAction, compensatedTimestamp: number): CompensatedInputAction {
    let compensatedAction = { ...action };
    compensatedAction.timestamp = compensatedTimestamp;

    // Apply different compensation based on action type
    switch (action.type) {
      case InputActionType.MOVE:
        compensatedAction = this.compensateMovementAction(compensatedAction);
        break;

      case InputActionType.FIRE:
        compensatedAction = this.compensateInstantAction(compensatedAction);
        break;

      case InputActionType.CAMERA_CONTROL:
        compensatedAction = this.compensateCameraAction(compensatedAction);
        break;

      default:
        compensatedAction = this.compensateGenericAction(compensatedAction);
    }

    // Add compensation metadata
    compensatedAction.data.metadata = {
      ...compensatedAction.data.metadata,
      lagCompensation: {
        originalTimestamp: action.timestamp,
        compensatedTimestamp,
        latency: this.networkLatency,
        timeOffset: this.timeOffset,
        compensationType: this.getCompensationType(action.type)
      }
    };

    return compensatedAction as CompensatedInputAction;
  }

  /**
   * Compensate movement actions with prediction and interpolation
   */
  private compensateMovementAction(action: InputAction): InputAction {
    if (!action.data.position || !action.data.velocity) return action;

    const compensatedAction = { ...action };
    const latencySeconds = this.networkLatency / 1000;

    // Extrapolate position based on velocity and latency
    const extrapolatedPosition = {
      x: action.data.position.x + (action.data.velocity.x * latencySeconds),
      y: action.data.position.y + (action.data.velocity.y * latencySeconds)
    };

    // Apply smoothing to prevent jitter
    const smoothedPosition = this.smoothPosition(extrapolatedPosition, action.data.position);

    compensatedAction.data = {
      ...compensatedAction.data,
      position: smoothedPosition,
      extrapolated: true
    };

    return compensatedAction;
  }

  /**
   * Compensate instant actions (fire, etc.) with hit-scan compensation
   */
  private compensateInstantAction(action: InputAction): InputAction {
    const compensatedAction = { ...action };

    // For instant actions, we need to check what the game state was
    // at the time the action was initiated (minus latency)
    const correctedTimestamp = action.timestamp - this.networkLatency;
    const gameStateAtAction = this.getGameStateAtTime(correctedTimestamp);

    compensatedAction.data = {
      ...compensatedAction.data,
      gameStateSnapshot: gameStateAtAction,
      hitScanCompensated: true
    };

    return compensatedAction;
  }

  /**
   * Compensate camera control with prediction smoothing
   */
  private compensateCameraAction(action: InputAction): InputAction {
    if (!action.data.delta) return action;

    const compensatedAction = { ...action };
    const latencySeconds = this.networkLatency / 1000;

    // Apply acceleration prediction for smooth camera movement
    const predictedDelta = this.predictCameraDelta(action.data.delta, latencySeconds);

    compensatedAction.data = {
      ...compensatedAction.data,
      delta: predictedDelta,
      predicted: true
    };

    return compensatedAction;
  }

  /**
   * Generic compensation for other action types
   */
  private compensateGenericAction(action: InputAction): InputAction {
    // Apply basic timestamp compensation
    const compensatedAction = { ...action };

    compensatedAction.data = {
      ...compensatedAction.data,
      timestampCompensated: true
    };

    return compensatedAction;
  }

  /**
   * Reconcile client predictions with server authoritative state
   */
  private reconcileWithServerState(serverState: ServerState): void {
    const reconciliationTime = Date.now();

    // Find all unconfirmed actions within reconciliation window
    const unconfirmedActions = this.inputBuffer.filter(bufferedAction =>
      !bufferedAction.processed &&
      (reconciliationTime - bufferedAction.clientTime) < this.reconciliationWindow
    );

    for (const bufferedAction of unconfirmedActions) {
      const reconciliation = this.createReconciliationEntry(bufferedAction, serverState);

      if (reconciliation.errorMagnitude > this.getErrorThreshold(bufferedAction.action.type)) {
        // Significant error detected - add to reconciliation queue
        this.reconciliationQueue.push(reconciliation);
        this.metrics.reconciliationsRequired++;
      } else {
        // Action is close enough to server state
        bufferedAction.processed = true;
        this.metrics.successfulPredictions++;
      }
    }

    // Process reconciliation queue
    this.processReconciliationQueue();
  }

  /**
   * Create reconciliation entry comparing predicted vs actual state
   */
  private createReconciliationEntry(
    bufferedAction: TimestampedInputAction,
    serverState: ServerState
  ): ReconciliationEntry {
    const predictedState = this.calculatePredictedState(bufferedAction);
    const actualState = this.extractRelevantState(serverState, bufferedAction.action);

    const error = this.calculateStateError(predictedState, actualState);

    return {
      action: bufferedAction,
      predictedState,
      actualState,
      error,
      errorMagnitude: this.calculateErrorMagnitude(error),
      timestamp: Date.now()
    };
  }

  /**
   * Process the reconciliation queue to correct client state
   */
  private processReconciliationQueue(): void {
    // Sort by timestamp to process in order
    this.reconciliationQueue.sort((a, b) => a.timestamp - b.timestamp);

    for (const reconciliation of this.reconciliationQueue) {
      this.applyReconciliation(reconciliation);
    }

    // Clear processed reconciliations
    this.reconciliationQueue = [];
  }

  /**
   * Apply reconciliation to correct client state
   */
  private applyReconciliation(reconciliation: ReconciliationEntry): void {
    // Calculate correction needed
    const correction = this.calculateStateCorrection(reconciliation);

    // Apply correction based on action type
    switch (reconciliation.action.action.type) {
      case InputActionType.MOVE:
        this.applyMovementCorrection(correction);
        break;

      case InputActionType.FIRE:
        this.applyInstantActionCorrection(correction);
        break;

      default:
        this.applyGenericCorrection(correction);
    }

    // Mark as processed
    reconciliation.action.processed = true;
  }

  /**
   * Timestamp compensation utilities
   */
  private compensateTimestamp(clientTimestamp: number): number {
    return clientTimestamp + this.timeOffset - this.networkLatency;
  }

  private updateTimeSync(serverTimestamp: number): void {
    const clientTime = Date.now();
    const roundTripTime = this.networkLatency * 2;
    const estimatedServerTime = serverTimestamp + (roundTripTime / 2);

    // Update time offset with smoothing
    const newOffset = estimatedServerTime - clientTime;
    this.timeOffset = (this.timeOffset * 0.9) + (newOffset * 0.1);
  }

  /**
   * Latency measurement and tracking
   */
  private startLatencyMeasurement(): void {
    // Send periodic ping requests to measure latency
    setInterval(() => {
      this.sendLatencyPing();
    }, 1000);
  }

  private sendLatencyPing(): void {
    // This would send a ping to the server
    // For now, simulate latency measurement
    const simulatedLatency = 50 + Math.random() * 100; // 50-150ms
    this.updateLatency(simulatedLatency);
  }

  private updateLatency(newLatency: number): void {
    this.latencyHistory.push(newLatency);

    if (this.latencyHistory.length > this.latencyHistorySize) {
      this.latencyHistory.shift();
    }

    // Calculate smoothed latency
    this.networkLatency = this.latencyHistory.reduce((a, b) => a + b, 0) / this.latencyHistory.length;

    this.metrics.currentLatency = this.networkLatency;
    this.metrics.averageLatency = this.networkLatency;
  }

  private updateLatencyMeasurement(serverState: ServerState): void {
    // Update latency based on server state timing
    if (serverState.clientTimestamp) {
      const roundTripTime = Date.now() - serverState.clientTimestamp;
      const estimatedLatency = roundTripTime / 2;
      this.updateLatency(estimatedLatency);
    }
  }

  /**
   * Utility methods for state management
   */
  private smoothPosition(extrapolated: Vector2, original: Vector2): Vector2 {
    const smoothingFactor = 0.3;
    return {
      x: (extrapolated.x * smoothingFactor) + (original.x * (1 - smoothingFactor)),
      y: (extrapolated.y * smoothingFactor) + (original.y * (1 - smoothingFactor))
    };
  }

  private predictCameraDelta(delta: Vector2, latencySeconds: number): Vector2 {
    // Apply simple acceleration prediction
    const accelerationFactor = 1 + (latencySeconds * 0.5);
    return {
      x: delta.x * accelerationFactor,
      y: delta.y * accelerationFactor
    };
  }

  private getGameStateAtTime(timestamp: number): any {
    // Find the server state closest to the requested timestamp
    const targetState = this.serverStateBuffer.find(state =>
      Math.abs(state.timestamp - timestamp) < 100
    );

    return targetState || null;
  }

  private calculatePredictedState(bufferedAction: TimestampedInputAction): any {
    // Calculate what we predicted the state would be
    return {
      position: bufferedAction.action.data.position,
      velocity: bufferedAction.action.data.velocity,
      timestamp: bufferedAction.serverTime
    };
  }

  private extractRelevantState(serverState: ServerState, action: InputAction): any {
    // Extract the part of server state relevant to this action
    return {
      position: serverState.playerPosition,
      velocity: serverState.playerVelocity,
      timestamp: serverState.timestamp
    };
  }

  private calculateStateError(predicted: any, actual: any): StateError {
    const positionError = predicted.position && actual.position ? {
      x: predicted.position.x - actual.position.x,
      y: predicted.position.y - actual.position.y
    } : { x: 0, y: 0 };

    const velocityError = predicted.velocity && actual.velocity ? {
      x: predicted.velocity.x - actual.velocity.x,
      y: predicted.velocity.y - actual.velocity.y
    } : { x: 0, y: 0 };

    return {
      position: positionError,
      velocity: velocityError,
      timestamp: predicted.timestamp - actual.timestamp
    };
  }

  private calculateErrorMagnitude(error: StateError): number {
    const positionMagnitude = Math.sqrt(error.position.x ** 2 + error.position.y ** 2);
    const velocityMagnitude = Math.sqrt(error.velocity.x ** 2 + error.velocity.y ** 2);
    return positionMagnitude + (velocityMagnitude * 0.1); // Weight velocity error less
  }

  private calculateStateCorrection(reconciliation: ReconciliationEntry): StateCorrection {
    return {
      positionCorrection: {
        x: -reconciliation.error.position.x * 0.5, // Partial correction
        y: -reconciliation.error.position.y * 0.5
      },
      velocityCorrection: {
        x: -reconciliation.error.velocity.x * 0.3,
        y: -reconciliation.error.velocity.y * 0.3
      },
      strength: Math.min(reconciliation.errorMagnitude / 100, 1.0)
    };
  }

  /**
   * Correction application methods
   */
  private applyMovementCorrection(correction: StateCorrection): void {
    // Apply position and velocity corrections
    // This would update the game state
    console.log('Applying movement correction:', correction);
  }

  private applyInstantActionCorrection(correction: StateCorrection): void {
    // Handle corrections for instant actions
    console.log('Applying instant action correction:', correction);
  }

  private applyGenericCorrection(correction: StateCorrection): void {
    // Handle generic corrections
    console.log('Applying generic correction:', correction);
  }

  /**
   * Configuration and thresholds
   */
  private getErrorThreshold(actionType: InputActionType): number {
    switch (actionType) {
      case InputActionType.MOVE:
        return 20; // pixels
      case InputActionType.FIRE:
        return 10;
      case InputActionType.CAMERA_CONTROL:
        return 15;
      default:
        return 25;
    }
  }

  private getCompensationType(actionType: InputActionType): string {
    switch (actionType) {
      case InputActionType.MOVE:
        return 'extrapolation';
      case InputActionType.FIRE:
        return 'hit_scan';
      case InputActionType.CAMERA_CONTROL:
        return 'prediction';
      default:
        return 'timestamp';
    }
  }

  /**
   * Buffer management
   */
  private trimBuffer(): void {
    if (this.inputBuffer.length > this.maxBufferSize) {
      this.inputBuffer = this.inputBuffer.slice(-this.maxBufferSize);
    }

    // Remove old processed actions
    const cutoffTime = Date.now() - this.reconciliationWindow;
    this.inputBuffer = this.inputBuffer.filter(action =>
      action.clientTime > cutoffTime || !action.processed
    );
  }

  private trimServerStateBuffer(): void {
    if (this.serverStateBuffer.length > 100) {
      this.serverStateBuffer = this.serverStateBuffer.slice(-100);
    }
  }

  /**
   * Metrics and monitoring
   */
  private updateProcessingMetrics(processingTime: number): void {
    this.metrics.totalActionsProcessed++;
    this.metrics.averageProcessingTime =
      (this.metrics.averageProcessingTime * 0.9) + (processingTime * 0.1);
  }

  private createInitialMetrics(): LagCompensationMetrics {
    return {
      currentLatency: 0,
      averageLatency: 0,
      totalActionsProcessed: 0,
      successfulPredictions: 0,
      reconciliationsRequired: 0,
      averageProcessingTime: 0,
      predictionAccuracy: 0
    };
  }

  /**
   * Public API
   */
  getNetworkLatency(): number {
    return this.networkLatency;
  }

  getTimeOffset(): number {
    return this.timeOffset;
  }

  getMetrics(): LagCompensationMetrics {
    this.metrics.predictionAccuracy = this.metrics.totalActionsProcessed > 0 ?
      this.metrics.successfulPredictions / this.metrics.totalActionsProcessed : 0;

    return { ...this.metrics };
  }

  setPredictionEnabled(enabled: boolean): void {
    this.predictionEnabled = enabled;
  }

  setRollbackEnabled(enabled: boolean): void {
    this.rollbackEnabled = enabled;
  }

  setInterpolationEnabled(enabled: boolean): void {
    this.interpolationEnabled = enabled;
  }

  reset(): void {
    this.inputBuffer = [];
    this.serverStateBuffer = [];
    this.reconciliationQueue = [];
    this.latencyHistory = [];
    this.metrics = this.createInitialMetrics();
  }

  dispose(): void {
    this.reset();
  }
}

// Type definitions
interface TimestampedInputAction {
  action: InputAction;
  clientTime: number;
  serverTime: number;
  processed: boolean;
  predicted: boolean;
}

interface ServerState {
  timestamp: number;
  clientTimestamp?: number;
  playerPosition: Vector2;
  playerVelocity: Vector2;
  gameObjects: any[];
}

interface ReconciliationEntry {
  action: TimestampedInputAction;
  predictedState: any;
  actualState: any;
  error: StateError;
  errorMagnitude: number;
  timestamp: number;
}

interface StateError {
  position: Vector2;
  velocity: Vector2;
  timestamp: number;
}

interface StateCorrection {
  positionCorrection: Vector2;
  velocityCorrection: Vector2;
  strength: number;
}

interface CompensatedInputAction extends InputAction {
  data: InputAction['data'] & {
    metadata?: any;
  };
}

interface LagCompensationMetrics {
  currentLatency: number;
  averageLatency: number;
  totalActionsProcessed: number;
  successfulPredictions: number;
  reconciliationsRequired: number;
  averageProcessingTime: number;
  predictionAccuracy: number;
}