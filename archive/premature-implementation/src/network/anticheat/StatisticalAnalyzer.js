import EventEmitter from 'events';

/**
 * StatisticalAnalyzer
 * Advanced behavioral anomaly detection using statistical analysis
 * Detects aimbots, reaction time anomalies, and suspicious patterns
 */
export class StatisticalAnalyzer extends EventEmitter {
  constructor(options = {}) {
    super();
    
    this.options = {
      sampleSize: 50, // Number of actions to analyze
      aimAccuracyThreshold: 0.95, // Suspiciously high accuracy
      reactionTimeThreshold: 50, // Impossibly fast reaction (ms)
      consistencyThreshold: 0.9, // Too consistent behavior
      analysisInterval: 10000, // Analyze every 10 seconds
      enableAimbotDetection: true,
      enableReactionAnalysis: true,
      enablePatternAnalysis: true,
      enableInputAnalysis: true,
      ...options
    };
    
    // Player data tracking
    this.playerData = new Map();
    this.behaviorProfiles = new Map();
    
    // Statistical models
    this.baselineMetrics = {
      averageAimAccuracy: 0.3,
      averageReactionTime: 200,
      typicalInputFrequency: 15,
      normalMovementVariance: 0.7
    };
    
    // Detection statistics
    this.detectionStats = {
      totalAnalyses: 0,
      aimbotDetections: 0,
      reactionAnomalies: 0,
      patternAnomalies: 0,
      inputAnomalies: 0,
      suspiciousPlayers: new Set()
    };
    
    // Analysis intervals
    this.analysisTimer = null;
    
    this.startAnalysis();
  }
  
  /**
   * Start periodic analysis
   */
  startAnalysis() {
    if (this.analysisTimer) return;
    
    this.analysisTimer = setInterval(() => {
      this.performPeriodicAnalysis();
    }, this.options.analysisInterval);
    
    console.log('StatisticalAnalyzer: Periodic analysis started');
  }
  
  /**
   * Stop periodic analysis
   */
  stopAnalysis() {
    if (this.analysisTimer) {
      clearInterval(this.analysisTimer);
      this.analysisTimer = null;
    }
  }
  
  /**
   * Record player action for analysis
   */
  recordAction(playerId, action, timestamp, context = {}) {
    let playerData = this.playerData.get(playerId);
    
    if (!playerData) {
      playerData = this.createPlayerData(playerId);
      this.playerData.set(playerId, playerData);
    }
    
    // Record action based on type
    switch (action.type) {
      case 'shoot':
        this.recordShootingAction(playerData, action, timestamp, context);
        break;
      case 'move':
        this.recordMovementAction(playerData, action, timestamp, context);
        break;
      case 'input':
        this.recordInputAction(playerData, action, timestamp, context);
        break;
    }
    
    // Update player behavior profile
    this.updateBehaviorProfile(playerId, playerData);
  }
  
  /**
   * Record shooting action for aimbot detection
   */
  recordShootingAction(playerData, action, timestamp, context) {
    const shootingData = {
      timestamp,
      playerPosition: action.playerPosition,
      targetPosition: action.targetPosition,
      aimVector: action.aimVector,
      hit: context.hit || false,
      targetId: context.targetId,
      distance: context.distance,
      reactionTime: context.reactionTime
    };
    
    playerData.shootingHistory.push(shootingData);
    
    // Calculate aim accuracy
    if (action.targetPosition && action.aimVector) {
      const accuracy = this.calculateAimAccuracy(action.aimVector, action.targetPosition);
      playerData.aimAccuracies.push(accuracy);
    }
    
    // Record reaction time if available
    if (context.reactionTime) {
      playerData.reactionTimes.push(context.reactionTime);
    }
    
    // Maintain history size
    this.trimHistoryArrays(playerData);
  }
  
  /**
   * Record movement action for pattern analysis
   */
  recordMovementAction(playerData, action, timestamp, context) {
    const movementData = {
      timestamp,
      position: action.position,
      velocity: action.velocity,
      acceleration: action.acceleration,
      direction: Math.atan2(action.velocity.y, action.velocity.x),
      speed: Math.sqrt(action.velocity.x ** 2 + action.velocity.y ** 2)
    };
    
    playerData.movementHistory.push(movementData);
    
    // Calculate movement variance
    if (playerData.movementHistory.length >= 10) {
      const variance = this.calculateMovementVariance(playerData.movementHistory.slice(-10));
      playerData.movementVariances.push(variance);
    }
    
    this.trimHistoryArrays(playerData);
  }
  
  /**
   * Record input action for input pattern analysis
   */
  recordInputAction(playerData, action, timestamp, context) {
    const inputData = {
      timestamp,
      inputType: action.inputType,
      frequency: context.frequency,
      sequence: context.sequence,
      timing: context.timing
    };
    
    playerData.inputHistory.push(inputData);
    
    // Calculate input frequency
    const recentInputs = playerData.inputHistory.filter(
      input => timestamp - input.timestamp < 1000
    );
    
    playerData.inputFrequencies.push(recentInputs.length);
    
    this.trimHistoryArrays(playerData);
  }
  
  /**
   * Perform periodic analysis on all players
   */
  performPeriodicAnalysis() {
    this.detectionStats.totalAnalyses++;
    
    for (const [playerId, playerData] of this.playerData.entries()) {
      const analysisResult = this.analyzePlayer(playerId, playerData);
      
      if (analysisResult.suspicious) {
        this.handleSuspiciousPlayer(playerId, analysisResult);
      }
    }
    
    this.emit('analysisCompleted', {
      analyzedPlayers: this.playerData.size,
      suspiciousPlayers: this.detectionStats.suspiciousPlayers.size,
      timestamp: Date.now()
    });
  }
  
  /**
   * Analyze individual player for anomalies
   */
  analyzePlayer(playerId, playerData) {
    const analysis = {
      playerId,
      suspicious: false,
      anomalies: [],
      confidence: 0,
      riskLevel: 'low'
    };
    
    // Aimbot detection
    if (this.options.enableAimbotDetection) {
      const aimbotResult = this.detectAimbot(playerData);
      if (aimbotResult.detected) {
        analysis.anomalies.push(aimbotResult);
        analysis.suspicious = true;
      }
    }
    
    // Reaction time analysis
    if (this.options.enableReactionAnalysis) {
      const reactionResult = this.analyzeReactionTimes(playerData);
      if (reactionResult.anomalous) {
        analysis.anomalies.push(reactionResult);
        analysis.suspicious = true;
      }
    }
    
    // Pattern analysis
    if (this.options.enablePatternAnalysis) {
      const patternResult = this.analyzeMovementPatterns(playerData);
      if (patternResult.anomalous) {
        analysis.anomalies.push(patternResult);
        analysis.suspicious = true;
      }
    }
    
    // Input analysis
    if (this.options.enableInputAnalysis) {
      const inputResult = this.analyzeInputPatterns(playerData);
      if (inputResult.anomalous) {
        analysis.anomalies.push(inputResult);
        analysis.suspicious = true;
      }
    }
    
    // Calculate overall confidence and risk level
    if (analysis.suspicious) {
      analysis.confidence = this.calculateConfidence(analysis.anomalies);
      analysis.riskLevel = this.calculateRiskLevel(analysis.confidence, analysis.anomalies);
    }
    
    return analysis;
  }
  
  /**
   * Detect aimbot usage
   */
  detectAimbot(playerData) {
    if (playerData.aimAccuracies.length < 20) {
      return { detected: false, reason: 'Insufficient data' };
    }
    
    const recentAccuracies = playerData.aimAccuracies.slice(-this.options.sampleSize);
    
    // Calculate statistics
    const averageAccuracy = recentAccuracies.reduce((sum, acc) => sum + acc, 0) / recentAccuracies.length;
    const variance = this.calculateVariance(recentAccuracies);
    const standardDeviation = Math.sqrt(variance);
    
    // Detect suspiciously high accuracy
    if (averageAccuracy > this.options.aimAccuracyThreshold) {
      this.detectionStats.aimbotDetections++;
      
      return {
        detected: true,
        type: 'aimbot',
        reason: 'Suspiciously high aim accuracy',
        confidence: Math.min((averageAccuracy - this.baselineMetrics.averageAimAccuracy) / 0.5, 1.0),
        metrics: {
          averageAccuracy,
          standardDeviation,
          sampleSize: recentAccuracies.length,
          threshold: this.options.aimAccuracyThreshold
        }
      };
    }
    
    // Detect low variance (too consistent)
    if (standardDeviation < 0.05 && averageAccuracy > 0.7) {
      this.detectionStats.aimbotDetections++;
      
      return {
        detected: true,
        type: 'aimbot',
        reason: 'Unnaturally consistent aiming',
        confidence: Math.min((0.1 - standardDeviation) / 0.05, 1.0),
        metrics: {
          averageAccuracy,
          standardDeviation,
          consistencyThreshold: 0.05
        }
      };
    }
    
    // Check for perfect accuracy streaks
    const perfectStreaks = this.findPerfectAccuracyStreaks(recentAccuracies);
    if (perfectStreaks.maxStreak > 10) {
      this.detectionStats.aimbotDetections++;
      
      return {
        detected: true,
        type: 'aimbot',
        reason: 'Perfect accuracy streak detected',
        confidence: Math.min(perfectStreaks.maxStreak / 20, 1.0),
        metrics: {
          maxStreak: perfectStreaks.maxStreak,
          totalPerfectShots: perfectStreaks.totalPerfect
        }
      };
    }
    
    return { detected: false };
  }
  
  /**
   * Analyze reaction times for anomalies
   */
  analyzeReactionTimes(playerData) {
    if (playerData.reactionTimes.length < 10) {
      return { anomalous: false, reason: 'Insufficient data' };
    }
    
    const recentTimes = playerData.reactionTimes.slice(-this.options.sampleSize);
    const averageReaction = recentTimes.reduce((sum, time) => sum + time, 0) / recentTimes.length;
    
    // Check for impossibly fast reactions
    const fastReactions = recentTimes.filter(time => time < this.options.reactionTimeThreshold);
    
    if (fastReactions.length > recentTimes.length * 0.3) { // 30% of reactions are too fast
      this.detectionStats.reactionAnomalies++;
      
      return {
        anomalous: true,
        type: 'reaction_time',
        reason: 'Impossibly fast reaction times',
        confidence: fastReactions.length / recentTimes.length,
        metrics: {
          averageReaction,
          fastReactionCount: fastReactions.length,
          threshold: this.options.reactionTimeThreshold,
          percentage: (fastReactions.length / recentTimes.length) * 100
        }
      };
    }
    
    // Check for unnaturally consistent reaction times
    const variance = this.calculateVariance(recentTimes);
    const standardDeviation = Math.sqrt(variance);
    
    if (standardDeviation < 10 && averageReaction < 150) { // Very consistent and fast
      this.detectionStats.reactionAnomalies++;
      
      return {
        anomalous: true,
        type: 'reaction_time',
        reason: 'Unnaturally consistent reaction times',
        confidence: Math.min((20 - standardDeviation) / 20, 1.0),
        metrics: {
          averageReaction,
          standardDeviation,
          consistencyThreshold: 10
        }
      };
    }
    
    return { anomalous: false };
  }
  
  /**
   * Analyze movement patterns for anomalies
   */
  analyzeMovementPatterns(playerData) {
    if (playerData.movementVariances.length < 10) {
      return { anomalous: false, reason: 'Insufficient data' };
    }
    
    const recentVariances = playerData.movementVariances.slice(-20);
    const averageVariance = recentVariances.reduce((sum, v) => sum + v, 0) / recentVariances.length;
    
    // Check for robotic movement (too low variance)
    if (averageVariance < 0.1) {
      this.detectionStats.patternAnomalies++;
      
      return {
        anomalous: true,
        type: 'movement_pattern',
        reason: 'Robotic movement pattern detected',
        confidence: Math.min((0.3 - averageVariance) / 0.3, 1.0),
        metrics: {
          averageVariance,
          threshold: 0.1,
          sampleSize: recentVariances.length
        }
      };
    }
    
    // Check for periodic patterns
    const periodicity = this.detectPeriodicMovement(playerData.movementHistory.slice(-50));
    if (periodicity.score > 0.8) {
      this.detectionStats.patternAnomalies++;
      
      return {
        anomalous: true,
        type: 'movement_pattern',
        reason: 'Periodic movement pattern detected',
        confidence: periodicity.score,
        metrics: {
          periodicityScore: periodicity.score,
          detectedPeriod: periodicity.period
        }
      };
    }
    
    return { anomalous: false };
  }
  
  /**
   * Analyze input patterns for anomalies
   */
  analyzeInputPatterns(playerData) {
    if (playerData.inputFrequencies.length < 10) {
      return { anomalous: false, reason: 'Insufficient data' };
    }
    
    const recentFrequencies = playerData.inputFrequencies.slice(-20);
    const averageFrequency = recentFrequencies.reduce((sum, f) => sum + f, 0) / recentFrequencies.length;
    
    // Check for inhuman input frequency
    if (averageFrequency > 50) { // More than 50 inputs per second
      this.detectionStats.inputAnomalies++;
      
      return {
        anomalous: true,
        type: 'input_pattern',
        reason: 'Inhuman input frequency',
        confidence: Math.min((averageFrequency - 30) / 50, 1.0),
        metrics: {
          averageFrequency,
          threshold: 50,
          maxFrequency: Math.max(...recentFrequencies)
        }
      };
    }
    
    // Check for perfect timing consistency
    const frequencyVariance = this.calculateVariance(recentFrequencies);
    if (frequencyVariance < 1 && averageFrequency > 10) {
      this.detectionStats.inputAnomalies++;
      
      return {
        anomalous: true,
        type: 'input_pattern',
        reason: 'Unnaturally consistent input timing',
        confidence: Math.min((2 - frequencyVariance) / 2, 1.0),
        metrics: {
          averageFrequency,
          variance: frequencyVariance
        }
      };
    }
    
    return { anomalous: false };
  }
  
  /**
   * Calculate aim accuracy
   */
  calculateAimAccuracy(aimVector, targetPosition) {
    if (!aimVector.origin) return 0;
    
    const targetVector = {
      x: targetPosition.x - aimVector.origin.x,
      y: targetPosition.y - aimVector.origin.y
    };
    
    const aimMagnitude = Math.sqrt(aimVector.x ** 2 + aimVector.y ** 2);
    const targetMagnitude = Math.sqrt(targetVector.x ** 2 + targetVector.y ** 2);
    
    if (aimMagnitude === 0 || targetMagnitude === 0) return 0;
    
    const dotProduct = (aimVector.x * targetVector.x + aimVector.y * targetVector.y) /
                      (aimMagnitude * targetMagnitude);
    
    return Math.max(0, dotProduct);
  }
  
  /**
   * Calculate variance of an array
   */
  calculateVariance(values) {
    if (values.length === 0) return 0;
    
    const mean = values.reduce((sum, value) => sum + value, 0) / values.length;
    const squaredDifferences = values.map(value => Math.pow(value - mean, 2));
    
    return squaredDifferences.reduce((sum, diff) => sum + diff, 0) / values.length;
  }
  
  /**
   * Calculate movement variance
   */
  calculateMovementVariance(movements) {
    if (movements.length < 2) return 0;
    
    const directions = movements.map(m => m.direction);
    const speeds = movements.map(m => m.speed);
    
    const directionVariance = this.calculateVariance(directions);
    const speedVariance = this.calculateVariance(speeds);
    
    return (directionVariance + speedVariance) / 2;
  }
  
  /**
   * Find perfect accuracy streaks
   */
  findPerfectAccuracyStreaks(accuracies) {
    let maxStreak = 0;
    let currentStreak = 0;
    let totalPerfect = 0;
    
    for (const accuracy of accuracies) {
      if (accuracy >= 0.99) { // Consider 99%+ as "perfect"
        currentStreak++;
        totalPerfect++;
        maxStreak = Math.max(maxStreak, currentStreak);
      } else {
        currentStreak = 0;
      }
    }
    
    return { maxStreak, totalPerfect };
  }
  
  /**
   * Detect periodic movement patterns
   */
  detectPeriodicMovement(movements) {
    if (movements.length < 20) return { score: 0, period: 0 };
    
    let maxScore = 0;
    let bestPeriod = 0;
    
    // Test different periods
    for (let period = 3; period <= Math.floor(movements.length / 4); period++) {
      let correlationSum = 0;
      let samples = 0;
      
      for (let i = period; i < movements.length; i++) {
        const current = movements[i];
        const previous = movements[i - period];
        
        // Compare directions and speeds
        const directionDiff = Math.abs(current.direction - previous.direction);
        const speedDiff = Math.abs(current.speed - previous.speed);
        
        const directionSimilarity = 1 - Math.min(directionDiff / Math.PI, 1);
        const speedSimilarity = 1 - Math.min(speedDiff / 200, 1);
        
        correlationSum += (directionSimilarity + speedSimilarity) / 2;
        samples++;
      }
      
      const averageCorrelation = samples > 0 ? correlationSum / samples : 0;
      
      if (averageCorrelation > maxScore) {
        maxScore = averageCorrelation;
        bestPeriod = period;
      }
    }
    
    return { score: maxScore, period: bestPeriod };
  }
  
  /**
   * Calculate overall confidence from anomalies
   */
  calculateConfidence(anomalies) {
    if (anomalies.length === 0) return 0;
    
    const totalConfidence = anomalies.reduce((sum, anomaly) => sum + anomaly.confidence, 0);
    const averageConfidence = totalConfidence / anomalies.length;
    
    // Weight by number of different anomaly types
    const typeWeight = Math.min(anomalies.length / 3, 1);
    
    return averageConfidence * (0.7 + typeWeight * 0.3);
  }
  
  /**
   * Calculate risk level from confidence and anomalies
   */
  calculateRiskLevel(confidence, anomalies) {
    const severeCheats = anomalies.filter(a => a.type === 'aimbot').length;
    
    if (confidence > 0.8 || severeCheats > 0) {
      return 'high';
    } else if (confidence > 0.5 || anomalies.length > 2) {
      return 'medium';
    } else {
      return 'low';
    }
  }
  
  /**
   * Handle suspicious player detection
   */
  handleSuspiciousPlayer(playerId, analysis) {
    this.detectionStats.suspiciousPlayers.add(playerId);
    
    // Update behavior profile
    let profile = this.behaviorProfiles.get(playerId);
    if (!profile) {
      profile = this.createBehaviorProfile(playerId);
      this.behaviorProfiles.set(playerId, profile);
    }
    
    profile.suspicionLevel = Math.min(1.0, profile.suspicionLevel + analysis.confidence * 0.1);
    profile.lastSuspiciousActivity = Date.now();
    profile.anomalies.push(...analysis.anomalies);
    
    // Keep only recent anomalies
    profile.anomalies = profile.anomalies.slice(-20);
    
    this.emit('suspiciousPlayerDetected', {
      playerId,
      analysis,
      profile,
      timestamp: Date.now()
    });
    
    console.warn(`Suspicious player detected: ${playerId} (${analysis.riskLevel} risk, ${Math.round(analysis.confidence * 100)}% confidence)`);
  }
  
  /**
   * Create new player data structure
   */
  createPlayerData(playerId) {
    return {
      playerId,
      shootingHistory: [],
      movementHistory: [],
      inputHistory: [],
      aimAccuracies: [],
      reactionTimes: [],
      movementVariances: [],
      inputFrequencies: [],
      createdAt: Date.now()
    };
  }
  
  /**
   * Create behavior profile
   */
  createBehaviorProfile(playerId) {
    return {
      playerId,
      suspicionLevel: 0,
      lastSuspiciousActivity: null,
      anomalies: [],
      createdAt: Date.now()
    };
  }
  
  /**
   * Update behavior profile
   */
  updateBehaviorProfile(playerId, playerData) {
    let profile = this.behaviorProfiles.get(playerId);
    if (!profile) {
      profile = this.createBehaviorProfile(playerId);
      this.behaviorProfiles.set(playerId, profile);
    }
    
    // Gradually reduce suspicion level over time
    const timeSinceLastActivity = profile.lastSuspiciousActivity ?
      Date.now() - profile.lastSuspiciousActivity : 0;
    
    if (timeSinceLastActivity > 300000) { // 5 minutes
      profile.suspicionLevel = Math.max(0, profile.suspicionLevel - 0.01);
    }
  }
  
  /**
   * Trim history arrays to maintain size
   */
  trimHistoryArrays(playerData) {
    const maxSize = this.options.sampleSize * 2;
    
    if (playerData.shootingHistory.length > maxSize) {
      playerData.shootingHistory = playerData.shootingHistory.slice(-maxSize);
    }
    
    if (playerData.movementHistory.length > maxSize) {
      playerData.movementHistory = playerData.movementHistory.slice(-maxSize);
    }
    
    if (playerData.inputHistory.length > maxSize) {
      playerData.inputHistory = playerData.inputHistory.slice(-maxSize);
    }
    
    if (playerData.aimAccuracies.length > maxSize) {
      playerData.aimAccuracies = playerData.aimAccuracies.slice(-maxSize);
    }
    
    if (playerData.reactionTimes.length > maxSize) {
      playerData.reactionTimes = playerData.reactionTimes.slice(-maxSize);
    }
    
    if (playerData.movementVariances.length > maxSize) {
      playerData.movementVariances = playerData.movementVariances.slice(-maxSize);
    }
    
    if (playerData.inputFrequencies.length > maxSize) {
      playerData.inputFrequencies = playerData.inputFrequencies.slice(-maxSize);
    }
  }
  
  /**
   * Get player statistics
   */
  getPlayerStats(playerId) {
    const playerData = this.playerData.get(playerId);
    const profile = this.behaviorProfiles.get(playerId);
    
    if (!playerData) return null;
    
    const stats = {
      playerId,
      suspicionLevel: profile?.suspicionLevel || 0,
      totalActions: playerData.shootingHistory.length + playerData.movementHistory.length,
      recentAnomalies: profile?.anomalies.slice(-5) || []
    };
    
    // Calculate current averages
    if (playerData.aimAccuracies.length > 0) {
      stats.averageAimAccuracy = playerData.aimAccuracies.reduce((sum, acc) => sum + acc, 0) / playerData.aimAccuracies.length;
    }
    
    if (playerData.reactionTimes.length > 0) {
      stats.averageReactionTime = playerData.reactionTimes.reduce((sum, time) => sum + time, 0) / playerData.reactionTimes.length;
    }
    
    return stats;
  }
  
  /**
   * Get overall detection statistics
   */
  getDetectionStats() {
    return {
      ...this.detectionStats,
      suspiciousPlayerCount: this.detectionStats.suspiciousPlayers.size,
      totalPlayers: this.playerData.size,
      suspicionRate: this.playerData.size > 0 ? 
        this.detectionStats.suspiciousPlayers.size / this.playerData.size : 0
    };
  }
  
  /**
   * Remove player from analysis
   */
  removePlayer(playerId) {
    this.playerData.delete(playerId);
    this.behaviorProfiles.delete(playerId);
    this.detectionStats.suspiciousPlayers.delete(playerId);
  }
  
  /**
   * Reset detection statistics
   */
  resetStats() {
    this.detectionStats = {
      totalAnalyses: 0,
      aimbotDetections: 0,
      reactionAnomalies: 0,
      patternAnomalies: 0,
      inputAnomalies: 0,
      suspiciousPlayers: new Set()
    };
  }
  
  /**
   * Cleanup
   */
  destroy() {
    this.stopAnalysis();
    this.playerData.clear();
    this.behaviorProfiles.clear();
  }
}

export default StatisticalAnalyzer;