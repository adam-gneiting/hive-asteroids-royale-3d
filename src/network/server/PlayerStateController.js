import EventEmitter from 'events';
import { createHash } from 'crypto';

/**
 * PlayerStateController
 * Server-side player state management with validation and anti-cheat
 */
export class PlayerStateController extends EventEmitter {
  constructor(gameStateManager) {
    super();
    this.gameStateManager = gameStateManager;
    this.playerSessions = new Map();
    this.suspiciousActivity = new Map();
    this.actionHistory = new Map();
    this.validationRules = new Map();
    
    // Initialize validation rules
    this.initializeValidationRules();
    
    // Bind to game state events
    this.gameStateManager.on('suspiciousActivity', this.handleSuspiciousActivity.bind(this));
  }
  
  /**
   * Initialize validation rules for different player actions
   */
  initializeValidationRules() {
    this.validationRules.set('movement', {
      maxSpeed: 250,
      maxAcceleration: 500,
      positionTolerance: 50,
      velocityTolerance: 25
    });
    
    this.validationRules.set('shooting', {
      minFireInterval: 150,
      maxFireRate: 10, // shots per second
      maxProjectileSpeed: 800,
      aimAssistThreshold: 0.95 // Suspiciously accurate aiming
    });
    
    this.validationRules.set('portal', {
      minCooldown: 1000,
      maxTeleportDistance: 100,
      positionVerificationRadius: 20
    });
    
    this.validationRules.set('pickup', {
      maxPickupDistance: 30,
      itemExistenceCheck: true,
      cooldownBetweenPickups: 100
    });
  }
  
  /**
   * Create new player session
   */
  createPlayerSession(playerId, connectionData) {
    const session = {
      playerId,
      connectionId: connectionData.connectionId,
      ipAddress: connectionData.ipAddress,
      userAgent: connectionData.userAgent,
      joinTime: Date.now(),
      lastHeartbeat: Date.now(),
      latency: 0,
      packetLoss: 0,
      
      // State tracking
      lastValidatedState: null,
      stateBuffer: [],
      actionQueue: [],
      
      // Anti-cheat data
      suspicionLevel: 0,
      flaggedActions: [],
      behaviorPattern: {
        averageReactionTime: 0,
        aimAccuracy: 0,
        movementPattern: [],
        inputFrequency: 0
      },
      
      // Performance metrics
      inputRate: 0,
      stateUpdateRate: 0,
      averageLatency: 0,
      jitter: 0
    };
    
    this.playerSessions.set(playerId, session);
    this.actionHistory.set(playerId, []);
    this.suspiciousActivity.set(playerId, []);
    
    // Add player to game state
    this.gameStateManager.addPlayer(playerId, {
      connectionId: connectionData.connectionId,
      ipAddress: connectionData.ipAddress
    });
    
    console.log(`Player session created for ${playerId}`);
    
    this.emit('playerSessionCreated', { playerId, session });
    
    return session;
  }
  
  /**
   * Process player input with validation
   */
  processPlayerInput(playerId, inputData, timestamp) {
    const session = this.playerSessions.get(playerId);
    if (!session) {
      return { success: false, reason: 'Session not found' };
    }
    
    // Update session heartbeat
    session.lastHeartbeat = Date.now();
    
    // Calculate latency
    const latency = Date.now() - timestamp;
    this.updateLatencyMetrics(session, latency);
    
    // Validate input rate
    if (!this.validateInputRate(session, inputData)) {
      this.flagSuspiciousActivity(playerId, 'input_rate_exceeded', 'high');
      return { success: false, reason: 'Input rate exceeded' };
    }
    
    // Process each action in the input
    const results = [];
    for (const action of inputData.actions) {
      const result = this.processPlayerAction(playerId, action, inputData.clientTick);
      results.push(result);
      
      // Track action history
      this.recordAction(playerId, action, result, timestamp);
    }
    
    // Update behavior patterns
    this.updateBehaviorPattern(session, inputData);
    
    return {
      success: true,
      results,
      serverTick: this.gameStateManager.currentTick,
      timestamp: Date.now()
    };
  }
  
  /**
   * Process individual player action
   */
  processPlayerAction(playerId, action, clientTick) {
    const session = this.playerSessions.get(playerId);
    
    // Validate action timing
    if (!this.validateActionTiming(session, action)) {
      this.flagSuspiciousActivity(playerId, 'invalid_timing', 'medium');
      return { success: false, reason: 'Invalid action timing' };
    }
    
    // Validate action data
    const validationResult = this.validateActionData(action);
    if (!validationResult.valid) {
      if (validationResult.suspicious) {
        this.flagSuspiciousActivity(playerId, validationResult.reason, validationResult.severity);
      }
      return { success: false, reason: validationResult.reason };
    }
    
    // Delegate to GameStateManager for actual processing
    return this.gameStateManager.processPlayerAction(playerId, action, clientTick);
  }
  
  /**
   * Validate input rate to prevent input flooding
   */
  validateInputRate(session, inputData) {
    const now = Date.now();
    const timeWindow = 1000; // 1 second
    
    // Initialize input tracking if needed
    if (!session.inputHistory) {
      session.inputHistory = [];
    }
    
    // Add current input
    session.inputHistory.push({
      timestamp: now,
      actionCount: inputData.actions.length
    });
    
    // Remove old inputs outside time window
    session.inputHistory = session.inputHistory.filter(
      input => now - input.timestamp < timeWindow
    );
    
    // Calculate input rate
    const totalActions = session.inputHistory.reduce(
      (sum, input) => sum + input.actionCount, 0
    );
    
    session.inputRate = totalActions;
    
    // Check against limits (reasonable for 60 FPS client)
    const maxInputRate = 120; // actions per second
    return totalActions <= maxInputRate;
  }
  
  /**
   * Validate action timing
   */
  validateActionTiming(session, action) {
    const now = Date.now();
    const rules = this.validationRules.get(action.type);
    
    if (!rules) return true;
    
    // Check minimum intervals for actions
    const lastActionTime = session.lastActionTime?.[action.type] || 0;
    const timeSinceLastAction = now - lastActionTime;
    
    if (action.type === 'shoot' && timeSinceLastAction < rules.minFireInterval) {
      return false;
    }
    
    if (action.type === 'portal' && timeSinceLastAction < rules.minCooldown) {
      return false;
    }
    
    if (action.type === 'pickup' && timeSinceLastAction < rules.cooldownBetweenPickups) {
      return false;
    }
    
    // Update last action time
    if (!session.lastActionTime) {
      session.lastActionTime = {};
    }
    session.lastActionTime[action.type] = now;
    
    return true;
  }
  
  /**
   * Validate action data against rules
   */
  validateActionData(action) {
    const rules = this.validationRules.get(action.type);
    if (!rules) return { valid: true };
    
    switch (action.type) {
      case 'move':
        return this.validateMovementData(action, rules);
      case 'shoot':
        return this.validateShootingData(action, rules);
      case 'portal':
        return this.validatePortalData(action, rules);
      case 'pickup':
        return this.validatePickupData(action, rules);
      default:
        return { valid: true };
    }
  }
  
  /**
   * Validate movement data
   */
  validateMovementData(action, rules) {
    const { position, velocity } = action.data;
    
    // Check velocity limits
    const speed = Math.sqrt(velocity.x * velocity.x + velocity.y * velocity.y);
    if (speed > rules.maxSpeed) {
      return {
        valid: false,
        suspicious: speed > rules.maxSpeed * 1.5,
        reason: 'Speed limit exceeded',
        severity: speed > rules.maxSpeed * 2 ? 'high' : 'medium'
      };
    }
    
    // Check for impossible movements (teleportation)
    if (action.previousPosition) {
      const distance = Math.sqrt(
        Math.pow(position.x - action.previousPosition.x, 2) +
        Math.pow(position.y - action.previousPosition.y, 2)
      );
      
      const maxDistance = rules.maxSpeed * (action.deltaTime / 1000) * 2; // Allow some tolerance
      
      if (distance > maxDistance) {
        return {
          valid: false,
          suspicious: true,
          reason: 'Impossible movement distance',
          severity: 'high'
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Validate shooting data
   */
  validateShootingData(action, rules) {
    const { target, aimVector } = action.data;
    
    // Check projectile speed
    if (action.data.projectileVelocity) {
      const speed = Math.sqrt(
        action.data.projectileVelocity.x ** 2 + action.data.projectileVelocity.y ** 2
      );
      
      if (speed > rules.maxProjectileSpeed) {
        return {
          valid: false,
          suspicious: true,
          reason: 'Projectile speed too high',
          severity: 'medium'
        };
      }
    }
    
    // Check for aim assistance (suspiciously accurate aiming)
    if (target && aimVector) {
      const accuracy = this.calculateAimAccuracy(aimVector, target);
      if (accuracy > rules.aimAssistThreshold) {
        return {
          valid: true, // Don't reject, but flag as suspicious
          suspicious: true,
          reason: 'Suspiciously accurate aiming',
          severity: 'low'
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Validate portal data
   */
  validatePortalData(action, rules) {
    const { portalId, expectedDestination } = action.data;
    
    // Verify portal exists in game state
    const portal = this.gameStateManager.gameState.portals.get(portalId);
    if (!portal) {
      return {
        valid: false,
        reason: 'Portal does not exist'
      };
    }
    
    // Check if destination matches server state
    if (expectedDestination && portal.destination) {
      const distance = Math.sqrt(
        Math.pow(expectedDestination.x - portal.destination.x, 2) +
        Math.pow(expectedDestination.y - portal.destination.y, 2)
      );
      
      if (distance > rules.positionVerificationRadius) {
        return {
          valid: false,
          suspicious: true,
          reason: 'Portal destination mismatch',
          severity: 'high'
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Validate pickup data
   */
  validatePickupData(action, rules) {
    const { itemId, playerPosition } = action.data;
    
    // Check if item exists
    if (rules.itemExistenceCheck) {
      const item = this.gameStateManager.gameState.powerups.get(itemId);
      if (!item) {
        return {
          valid: false,
          reason: 'Item does not exist'
        };
      }
      
      // Check pickup distance
      if (playerPosition) {
        const distance = Math.sqrt(
          Math.pow(playerPosition.x - item.position.x, 2) +
          Math.pow(playerPosition.y - item.position.y, 2)
        );
        
        if (distance > rules.maxPickupDistance) {
          return {
            valid: false,
            suspicious: distance > rules.maxPickupDistance * 2,
            reason: 'Too far from item',
            severity: 'medium'
          };
        }
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Calculate aim accuracy for aimbot detection
   */
  calculateAimAccuracy(aimVector, target) {
    const targetVector = {
      x: target.position.x - aimVector.origin.x,
      y: target.position.y - aimVector.origin.y
    };
    
    // Normalize vectors
    const aimMagnitude = Math.sqrt(aimVector.x ** 2 + aimVector.y ** 2);
    const targetMagnitude = Math.sqrt(targetVector.x ** 2 + targetVector.y ** 2);
    
    if (aimMagnitude === 0 || targetMagnitude === 0) return 0;
    
    const normalizedAim = {
      x: aimVector.x / aimMagnitude,
      y: aimVector.y / aimMagnitude
    };
    
    const normalizedTarget = {
      x: targetVector.x / targetMagnitude,
      y: targetVector.y / targetMagnitude
    };
    
    // Calculate dot product (cosine of angle)
    const dotProduct = normalizedAim.x * normalizedTarget.x + normalizedAim.y * normalizedTarget.y;
    
    // Return accuracy as value between 0 and 1
    return Math.max(0, dotProduct);
  }
  
  /**
   * Record action for history and analysis
   */
  recordAction(playerId, action, result, timestamp) {
    const history = this.actionHistory.get(playerId);
    
    const record = {
      timestamp,
      action: { ...action },
      result: { ...result },
      serverTick: this.gameStateManager.currentTick
    };
    
    history.push(record);
    
    // Keep only recent history (last 5 minutes)
    const cutoffTime = timestamp - 300000;
    this.actionHistory.set(
      playerId,
      history.filter(record => record.timestamp > cutoffTime)
    );
  }
  
  /**
   * Update player behavior pattern
   */
  updateBehaviorPattern(session, inputData) {
    const now = Date.now();
    
    // Update input frequency
    session.behaviorPattern.inputFrequency = session.inputRate;
    
    // Analyze movement patterns
    const moveActions = inputData.actions.filter(action => action.type === 'move');
    if (moveActions.length > 0) {
      const movement = moveActions[0].data;
      session.behaviorPattern.movementPattern.push({
        timestamp: now,
        velocity: movement.velocity,
        direction: Math.atan2(movement.velocity.y, movement.velocity.x)
      });
      
      // Keep only recent movement data
      session.behaviorPattern.movementPattern = session.behaviorPattern.movementPattern
        .filter(m => now - m.timestamp < 10000); // Last 10 seconds
    }
    
    // Update aim accuracy for shooting actions
    const shootActions = inputData.actions.filter(action => action.type === 'shoot');
    if (shootActions.length > 0) {
      const aimAccuracies = shootActions.map(action => {
        if (action.data.target && action.data.aimVector) {
          return this.calculateAimAccuracy(action.data.aimVector, action.data.target);
        }
        return 0;
      });
      
      const averageAccuracy = aimAccuracies.reduce((sum, acc) => sum + acc, 0) / aimAccuracies.length;
      session.behaviorPattern.aimAccuracy = 
        (session.behaviorPattern.aimAccuracy * 0.9) + (averageAccuracy * 0.1);
    }
    
    // Calculate reaction time
    if (inputData.reactionTime) {
      session.behaviorPattern.averageReactionTime = 
        (session.behaviorPattern.averageReactionTime * 0.9) + (inputData.reactionTime * 0.1);
    }
  }
  
  /**
   * Update latency metrics
   */
  updateLatencyMetrics(session, latency) {
    session.latency = latency;
    
    // Calculate rolling average latency
    if (!session.latencyHistory) {
      session.latencyHistory = [];
    }
    
    session.latencyHistory.push(latency);
    if (session.latencyHistory.length > 60) { // Keep last 60 samples
      session.latencyHistory.shift();
    }
    
    session.averageLatency = session.latencyHistory.reduce((sum, l) => sum + l, 0) / session.latencyHistory.length;
    
    // Calculate jitter
    if (session.latencyHistory.length > 1) {
      const variations = session.latencyHistory.slice(1).map((l, i) => 
        Math.abs(l - session.latencyHistory[i])
      );
      session.jitter = variations.reduce((sum, v) => sum + v, 0) / variations.length;
    }
  }
  
  /**
   * Flag suspicious activity
   */
  flagSuspiciousActivity(playerId, reason, severity) {
    const activity = {
      timestamp: Date.now(),
      reason,
      severity,
      serverTick: this.gameStateManager.currentTick
    };
    
    const suspiciousActivities = this.suspiciousActivity.get(playerId);
    suspiciousActivities.push(activity);
    
    // Update suspicion level
    const session = this.playerSessions.get(playerId);
    if (session) {
      const severityWeights = { low: 1, medium: 3, high: 5 };
      session.suspicionLevel += severityWeights[severity] || 1;
      session.flaggedActions.push(activity);
      
      // Check if suspicion level warrants action
      if (session.suspicionLevel >= 20) {
        this.emit('highSuspicionPlayer', {
          playerId,
          suspicionLevel: session.suspicionLevel,
          recentActivities: suspiciousActivities.slice(-10)
        });
      }
    }
    
    this.emit('suspiciousActivity', {
      playerId,
      activity,
      suspicionLevel: session?.suspicionLevel || 0
    });
    
    console.warn(`Suspicious activity flagged for player ${playerId}: ${reason} (${severity})`);
  }
  
  /**
   * Handle suspicious activity from GameStateManager
   */
  handleSuspiciousActivity(data) {
    this.flagSuspiciousActivity(data.playerId, data.reason, data.severity);
  }
  
  /**
   * Get player session data
   */
  getPlayerSession(playerId) {
    return this.playerSessions.get(playerId);
  }
  
  /**
   * Get player statistics
   */
  getPlayerStats(playerId) {
    const session = this.playerSessions.get(playerId);
    const history = this.actionHistory.get(playerId);
    const suspicious = this.suspiciousActivity.get(playerId);
    
    if (!session) return null;
    
    return {
      playerId,
      sessionDuration: Date.now() - session.joinTime,
      suspicionLevel: session.suspicionLevel,
      flaggedActionsCount: session.flaggedActions.length,
      averageLatency: session.averageLatency,
      jitter: session.jitter,
      inputRate: session.inputRate,
      behaviorPattern: session.behaviorPattern,
      totalActions: history?.length || 0,
      suspiciousActivities: suspicious?.length || 0
    };
  }
  
  /**
   * Remove player session
   */
  removePlayerSession(playerId) {
    const session = this.playerSessions.get(playerId);
    if (!session) return;
    
    // Remove from game state
    this.gameStateManager.removePlayer(playerId);
    
    // Clean up tracking data
    this.playerSessions.delete(playerId);
    this.actionHistory.delete(playerId);
    this.suspiciousActivity.delete(playerId);
    
    this.emit('playerSessionRemoved', { playerId, session });
    
    console.log(`Player session removed for ${playerId}`);
  }
  
  /**
   * Get all active sessions
   */
  getActiveSessions() {
    return Array.from(this.playerSessions.entries()).map(([playerId, session]) => ({
      playerId,
      ...this.getPlayerStats(playerId)
    }));
  }
  
  /**
   * Generate session report
   */
  generateSessionReport() {
    const activeSessions = this.getActiveSessions();
    const now = Date.now();
    
    return {
      timestamp: now,
      totalActivePlayers: activeSessions.length,
      averageLatency: activeSessions.reduce((sum, s) => sum + s.averageLatency, 0) / activeSessions.length || 0,
      highSuspicionPlayers: activeSessions.filter(s => s.suspicionLevel >= 10).length,
      totalSuspiciousActivities: activeSessions.reduce((sum, s) => sum + s.suspiciousActivities, 0),
      averageSessionDuration: activeSessions.reduce((sum, s) => sum + s.sessionDuration, 0) / activeSessions.length || 0,
      validationStats: this.gameStateManager.getValidationStats()
    };
  }
}

export default PlayerStateController;