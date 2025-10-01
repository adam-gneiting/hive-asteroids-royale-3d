/**
 * Input Prediction System
 * Predicts player input to reduce perceived latency in networked environments
 */

import {
  InputAction,
  InputPrediction,
  NetworkInputAction,
  Vector2,
  InputActionType,
  InputMetrics
} from '../types/InputTypes';

export class InputPredictionSystem {
  private inputHistory: InputAction[] = [];
  private activePredictions: Map<string, InputPrediction> = new Map();
  private patternRecognizer: InputPatternRecognizer;
  private neuralPredictor: NeuralInputPredictor;
  private maxHistoryLength: number = 200;
  private predictionHorizon: number = 100; // ms into future
  private confidenceThreshold: number = 0.3;
  private enabled: boolean = true;
  private metrics: PredictionMetrics;

  constructor() {
    this.patternRecognizer = new InputPatternRecognizer();
    this.neuralPredictor = new NeuralInputPredictor();
    this.metrics = this.createInitialMetrics();
  }

  /**
   * Add input action to history and generate predictions
   */
  addInputAction(action: InputAction): InputPrediction[] {
    if (!this.enabled) return [];

    const startTime = performance.now();

    // Add to history
    this.inputHistory.push(action);
    this.trimHistory();

    // Update pattern recognizer
    this.patternRecognizer.addAction(action);

    // Generate predictions
    const predictions = this.generatePredictions(action);

    // Update metrics
    this.updateMetrics(performance.now() - startTime, predictions.length);

    // Store active predictions
    predictions.forEach(prediction => {
      this.activePredictions.set(prediction.id, prediction);
    });

    return predictions;
  }

  /**
   * Validate prediction against actual input
   */
  validatePrediction(predictionId: string, actualAction: InputAction): boolean {
    const prediction = this.activePredictions.get(predictionId);
    if (!prediction) return false;

    const isCorrect = this.isPredictionCorrect(prediction, actualAction);

    // Update metrics
    this.metrics.totalPredictions++;
    if (isCorrect) {
      this.metrics.correctPredictions++;
    }
    this.metrics.accuracy = this.metrics.correctPredictions / this.metrics.totalPredictions;

    // Learn from validation result
    this.neuralPredictor.trainFromValidation(prediction, actualAction, isCorrect);

    // Remove validated prediction
    this.activePredictions.delete(predictionId);

    return isCorrect;
  }

  /**
   * Get current predictions for a time offset
   */
  getPredictions(timeOffset: number = 0): InputPrediction[] {
    const currentTime = Date.now() + timeOffset;
    const validPredictions: InputPrediction[] = [];

    for (const prediction of this.activePredictions.values()) {
      if (prediction.validUntil > currentTime && prediction.confidence > this.confidenceThreshold) {
        validPredictions.push(prediction);
      }
    }

    return validPredictions.sort((a, b) => b.confidence - a.confidence);
  }

  /**
   * Generate predictions based on input history
   */
  private generatePredictions(lastAction: InputAction): InputPrediction[] {
    const predictions: InputPrediction[] = [];
    const currentTime = Date.now();

    // Movement prediction
    if (lastAction.type === InputActionType.MOVE) {
      const movementPrediction = this.predictMovement(lastAction, currentTime);
      if (movementPrediction) predictions.push(movementPrediction);
    }

    // Action pattern prediction
    const patternPredictions = this.predictFromPatterns(currentTime);
    predictions.push(...patternPredictions);

    // Neural network prediction
    const neuralPrediction = this.neuralPredictor.predict(this.inputHistory, currentTime);
    if (neuralPrediction) predictions.push(neuralPrediction);

    // Combo prediction
    const comboPrediction = this.predictCombos(currentTime);
    if (comboPrediction) predictions.push(comboPrediction);

    return predictions.filter(p => p.confidence > this.confidenceThreshold);
  }

  /**
   * Predict movement continuation
   */
  private predictMovement(lastAction: InputAction, currentTime: number): InputPrediction | null {
    if (!lastAction.data.velocity) return null;

    const recentMovements = this.getRecentMovements(5);
    if (recentMovements.length < 2) return null;

    // Calculate average velocity and acceleration
    const avgVelocity = this.calculateAverageVelocity(recentMovements);
    const acceleration = this.calculateAcceleration(recentMovements);

    // Predict next position
    const deltaTime = this.predictionHorizon / 1000; // Convert to seconds
    const predictedVelocity = {
      x: avgVelocity.x + acceleration.x * deltaTime,
      y: avgVelocity.y + acceleration.y * deltaTime
    };

    const predictedPosition = {
      x: (lastAction.data.position?.x || 0) + predictedVelocity.x * deltaTime,
      y: (lastAction.data.position?.y || 0) + predictedVelocity.y * deltaTime
    };

    // Calculate confidence based on velocity consistency
    const velocityConsistency = this.calculateVelocityConsistency(recentMovements);
    const confidence = Math.max(0.1, velocityConsistency);

    return {
      id: `movement_${currentTime}_${Math.random()}`,
      action: {
        id: `predicted_move_${currentTime}`,
        type: InputActionType.MOVE,
        priority: 1,
        timestamp: currentTime + this.predictionHorizon,
        predicted: true,
        data: {
          position: predictedPosition,
          velocity: predictedVelocity,
          delta: {
            x: predictedVelocity.x * deltaTime,
            y: predictedVelocity.y * deltaTime
          }
        }
      },
      confidence,
      validUntil: currentTime + this.predictionHorizon * 2
    };
  }

  /**
   * Predict based on recognized patterns
   */
  private predictFromPatterns(currentTime: number): InputPrediction[] {
    const patterns = this.patternRecognizer.getActivePatterns();
    const predictions: InputPrediction[] = [];

    for (const pattern of patterns) {
      const prediction = this.createPatternPrediction(pattern, currentTime);
      if (prediction) predictions.push(prediction);
    }

    return predictions;
  }

  /**
   * Predict combo actions
   */
  private predictCombos(currentTime: number): InputPrediction | null {
    const recentActions = this.getRecentActions(10);
    const combo = this.detectComboPattern(recentActions);

    if (combo && combo.nextAction) {
      return {
        id: `combo_${currentTime}_${Math.random()}`,
        action: {
          id: `predicted_combo_${currentTime}`,
          type: combo.nextAction.type,
          priority: 3,
          timestamp: currentTime + combo.nextAction.timing,
          predicted: true,
          data: combo.nextAction.data
        },
        confidence: combo.confidence,
        validUntil: currentTime + combo.nextAction.timing + 200
      };
    }

    return null;
  }

  /**
   * Helper methods for movement analysis
   */
  private getRecentMovements(count: number): InputAction[] {
    return this.inputHistory
      .filter(action => action.type === InputActionType.MOVE)
      .slice(-count);
  }

  private getRecentActions(count: number): InputAction[] {
    return this.inputHistory.slice(-count);
  }

  private calculateAverageVelocity(movements: InputAction[]): Vector2 {
    const velocities = movements
      .map(action => action.data.velocity)
      .filter(v => v) as Vector2[];

    if (velocities.length === 0) return { x: 0, y: 0 };

    return {
      x: velocities.reduce((sum, v) => sum + v.x, 0) / velocities.length,
      y: velocities.reduce((sum, v) => sum + v.y, 0) / velocities.length
    };
  }

  private calculateAcceleration(movements: InputAction[]): Vector2 {
    if (movements.length < 2) return { x: 0, y: 0 };

    const velocityChanges: Vector2[] = [];

    for (let i = 1; i < movements.length; i++) {
      const prev = movements[i - 1].data.velocity;
      const curr = movements[i].data.velocity;
      const timeDelta = movements[i].timestamp - movements[i - 1].timestamp;

      if (prev && curr && timeDelta > 0) {
        velocityChanges.push({
          x: (curr.x - prev.x) / timeDelta * 1000, // per second
          y: (curr.y - prev.y) / timeDelta * 1000
        });
      }
    }

    if (velocityChanges.length === 0) return { x: 0, y: 0 };

    return {
      x: velocityChanges.reduce((sum, v) => sum + v.x, 0) / velocityChanges.length,
      y: velocityChanges.reduce((sum, v) => sum + v.y, 0) / velocityChanges.length
    };
  }

  private calculateVelocityConsistency(movements: InputAction[]): number {
    if (movements.length < 2) return 0;

    const velocities = movements
      .map(action => action.data.velocity)
      .filter(v => v) as Vector2[];

    if (velocities.length < 2) return 0;

    // Calculate variance in velocity
    const avgVelocity = this.calculateAverageVelocity(movements);
    const variance = velocities.reduce((sum, v) => {
      const dx = v.x - avgVelocity.x;
      const dy = v.y - avgVelocity.y;
      return sum + (dx * dx + dy * dy);
    }, 0) / velocities.length;

    // Convert variance to consistency (lower variance = higher consistency)
    const maxVariance = 10000; // Tunable parameter
    return Math.max(0, 1 - (variance / maxVariance));
  }

  /**
   * Pattern and combo detection
   */
  private createPatternPrediction(pattern: InputPattern, currentTime: number): InputPrediction | null {
    // Implementation depends on pattern structure
    // This is a simplified version
    if (pattern.nextActionType && pattern.confidence > 0.5) {
      return {
        id: `pattern_${pattern.id}_${currentTime}`,
        action: {
          id: `predicted_pattern_${currentTime}`,
          type: pattern.nextActionType,
          priority: 2,
          timestamp: currentTime + pattern.predictedTiming,
          predicted: true,
          data: pattern.predictedData || {}
        },
        confidence: pattern.confidence * 0.8, // Reduce confidence for pattern predictions
        validUntil: currentTime + pattern.predictedTiming + 300
      };
    }

    return null;
  }

  private detectComboPattern(actions: InputAction[]): ComboPattern | null {
    // Look for known combo sequences
    const comboPatterns = [
      {
        sequence: [InputActionType.MOVE, InputActionType.FIRE, InputActionType.FIRE],
        nextAction: { type: InputActionType.SPECIAL, timing: 100, data: {} },
        confidence: 0.7
      },
      {
        sequence: [InputActionType.FIRE, InputActionType.MOVE, InputActionType.ROTATE],
        nextAction: { type: InputActionType.PORTAL_TRANSITION, timing: 150, data: {} },
        confidence: 0.6
      }
    ];

    for (const pattern of comboPatterns) {
      if (this.matchesSequence(actions, pattern.sequence)) {
        return pattern;
      }
    }

    return null;
  }

  private matchesSequence(actions: InputAction[], sequence: InputActionType[]): boolean {
    if (actions.length < sequence.length) return false;

    const recentActions = actions.slice(-sequence.length);
    return recentActions.every((action, index) => action.type === sequence[index]);
  }

  /**
   * Prediction validation
   */
  private isPredictionCorrect(prediction: InputPrediction, actualAction: InputAction): boolean {
    const predictedAction = prediction.action;

    // Check action type
    if (predictedAction.type !== actualAction.type) return false;

    // Check timing (within reasonable window)
    const timingError = Math.abs(actualAction.timestamp - predictedAction.timestamp);
    if (timingError > 200) return false; // 200ms tolerance

    // Type-specific validation
    switch (predictedAction.type) {
      case InputActionType.MOVE:
        return this.validateMovementPrediction(predictedAction, actualAction);

      case InputActionType.FIRE:
      case InputActionType.SPECIAL:
        return true; // Action type match is sufficient for discrete actions

      default:
        return true;
    }
  }

  private validateMovementPrediction(predicted: InputAction, actual: InputAction): boolean {
    const predPos = predicted.data.position;
    const actualPos = actual.data.position;

    if (!predPos || !actualPos) return false;

    const distance = Math.sqrt(
      Math.pow(predPos.x - actualPos.x, 2) +
      Math.pow(predPos.y - actualPos.y, 2)
    );

    // Allow 50 pixel tolerance for position prediction
    return distance < 50;
  }

  /**
   * Utility methods
   */
  private trimHistory(): void {
    if (this.inputHistory.length > this.maxHistoryLength) {
      this.inputHistory = this.inputHistory.slice(-this.maxHistoryLength);
    }
  }

  private cleanupOldPredictions(): void {
    const currentTime = Date.now();

    for (const [id, prediction] of this.activePredictions) {
      if (prediction.validUntil < currentTime) {
        this.activePredictions.delete(id);
      }
    }
  }

  private updateMetrics(processingTime: number, predictionCount: number): void {
    this.metrics.lastProcessingTime = processingTime;
    this.metrics.averageProcessingTime =
      (this.metrics.averageProcessingTime * 0.9) + (processingTime * 0.1);
    this.metrics.predictionsGenerated += predictionCount;
  }

  private createInitialMetrics(): PredictionMetrics {
    return {
      totalPredictions: 0,
      correctPredictions: 0,
      accuracy: 0,
      lastProcessingTime: 0,
      averageProcessingTime: 0,
      predictionsGenerated: 0
    };
  }

  /**
   * Public API
   */
  setEnabled(enabled: boolean): void {
    this.enabled = enabled;
  }

  setPredictionHorizon(horizon: number): void {
    this.predictionHorizon = Math.max(50, Math.min(500, horizon));
  }

  setConfidenceThreshold(threshold: number): void {
    this.confidenceThreshold = Math.max(0.1, Math.min(1.0, threshold));
  }

  getMetrics(): PredictionMetrics {
    return { ...this.metrics };
  }

  reset(): void {
    this.inputHistory = [];
    this.activePredictions.clear();
    this.patternRecognizer.reset();
    this.neuralPredictor.reset();
    this.metrics = this.createInitialMetrics();
  }

  dispose(): void {
    this.reset();
  }
}

/**
 * Input Pattern Recognizer
 * Detects recurring patterns in input sequences
 */
class InputPatternRecognizer {
  private patterns: Map<string, InputPattern> = new Map();
  private recentActions: InputAction[] = [];
  private maxPatternLength: number = 8;

  addAction(action: InputAction): void {
    this.recentActions.push(action);

    // Keep only recent actions
    if (this.recentActions.length > 20) {
      this.recentActions.shift();
    }

    // Update patterns
    this.updatePatterns();
  }

  private updatePatterns(): void {
    // Look for patterns of different lengths
    for (let length = 2; length <= Math.min(this.maxPatternLength, this.recentActions.length); length++) {
      const sequence = this.recentActions.slice(-length);
      const patternKey = this.createPatternKey(sequence);

      let pattern = this.patterns.get(patternKey);
      if (!pattern) {
        pattern = {
          id: patternKey,
          sequence: sequence.map(a => a.type),
          occurrences: 0,
          confidence: 0,
          nextActionType: null,
          predictedTiming: 0,
          predictedData: null
        };
        this.patterns.set(patternKey, pattern);
      }

      pattern.occurrences++;
      pattern.confidence = Math.min(1.0, pattern.occurrences / 10);
    }
  }

  private createPatternKey(actions: InputAction[]): string {
    return actions.map(a => a.type).join('->');
  }

  getActivePatterns(): InputPattern[] {
    return Array.from(this.patterns.values())
      .filter(p => p.confidence > 0.3)
      .sort((a, b) => b.confidence - a.confidence);
  }

  reset(): void {
    this.patterns.clear();
    this.recentActions = [];
  }
}

/**
 * Neural Input Predictor
 * Uses machine learning to predict input actions
 */
class NeuralInputPredictor {
  private trainingData: TrainingExample[] = [];
  private model: SimpleNeuralNetwork;

  constructor() {
    this.model = new SimpleNeuralNetwork();
  }

  predict(history: InputAction[], currentTime: number): InputPrediction | null {
    if (history.length < 5) return null;

    const features = this.extractFeatures(history);
    const prediction = this.model.predict(features);

    if (prediction.confidence > 0.4) {
      return {
        id: `neural_${currentTime}_${Math.random()}`,
        action: {
          id: `neural_prediction_${currentTime}`,
          type: prediction.actionType,
          priority: 2,
          timestamp: currentTime + prediction.timing,
          predicted: true,
          data: prediction.data
        },
        confidence: prediction.confidence,
        validUntil: currentTime + prediction.timing + 250
      };
    }

    return null;
  }

  trainFromValidation(prediction: InputPrediction, actual: InputAction, isCorrect: boolean): void {
    const example: TrainingExample = {
      features: this.extractFeatures([prediction.action]),
      target: actual.type,
      correct: isCorrect
    };

    this.trainingData.push(example);

    // Limit training data size
    if (this.trainingData.length > 1000) {
      this.trainingData.shift();
    }

    // Periodic retraining
    if (this.trainingData.length % 50 === 0) {
      this.retrain();
    }
  }

  private extractFeatures(history: InputAction[]): number[] {
    // Extract relevant features from input history
    // This is a simplified version
    const features: number[] = [];

    // Recent action types (one-hot encoded)
    const actionTypes = [InputActionType.MOVE, InputActionType.FIRE, InputActionType.SPECIAL];
    const recent = history.slice(-5);

    for (const actionType of actionTypes) {
      for (let i = 0; i < 5; i++) {
        features.push(recent[i]?.type === actionType ? 1 : 0);
      }
    }

    // Timing features
    if (recent.length >= 2) {
      const timings = [];
      for (let i = 1; i < recent.length; i++) {
        timings.push(recent[i].timestamp - recent[i-1].timestamp);
      }

      // Normalize timings
      const avgTiming = timings.reduce((a, b) => a + b, 0) / timings.length;
      features.push(avgTiming / 1000); // Convert to seconds
    } else {
      features.push(0);
    }

    return features;
  }

  private retrain(): void {
    // Simple retraining logic
    this.model.train(this.trainingData);
  }

  reset(): void {
    this.trainingData = [];
  }
}

/**
 * Simple Neural Network for predictions
 * This is a placeholder for a more sophisticated ML model
 */
class SimpleNeuralNetwork {
  predict(features: number[]): { actionType: InputActionType; timing: number; confidence: number; data: any } {
    // Placeholder implementation
    // In a real system, this would use a trained neural network

    const random = Math.random();
    const actionTypes = [InputActionType.MOVE, InputActionType.FIRE, InputActionType.SPECIAL];

    return {
      actionType: actionTypes[Math.floor(random * actionTypes.length)],
      timing: 100 + random * 200,
      confidence: random * 0.6 + 0.2, // 0.2 to 0.8
      data: {}
    };
  }

  train(examples: TrainingExample[]): void {
    // Placeholder training implementation
    console.log(`Training neural network with ${examples.length} examples`);
  }
}

// Type definitions
interface InputPattern {
  id: string;
  sequence: InputActionType[];
  occurrences: number;
  confidence: number;
  nextActionType: InputActionType | null;
  predictedTiming: number;
  predictedData: any;
}

interface ComboPattern {
  sequence: InputActionType[];
  nextAction: {
    type: InputActionType;
    timing: number;
    data: any;
  };
  confidence: number;
}

interface PredictionMetrics {
  totalPredictions: number;
  correctPredictions: number;
  accuracy: number;
  lastProcessingTime: number;
  averageProcessingTime: number;
  predictionsGenerated: number;
}

interface TrainingExample {
  features: number[];
  target: InputActionType;
  correct: boolean;
}