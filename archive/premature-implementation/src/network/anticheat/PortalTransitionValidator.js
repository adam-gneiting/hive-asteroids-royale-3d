import EventEmitter from 'events';
import { createHash } from 'crypto';

/**
 * PortalTransitionValidator
 * Specialized validator for secure portal transitions
 * Prevents portal exploits, unauthorized teleportation, and dimension abuse
 */
export class PortalTransitionValidator extends EventEmitter {
  constructor(options = {}) {
    super();
    
    this.options = {
      maxTransitionDistance: 100, // Max distance from portal
      transitionCooldown: 1000, // 1 second between transitions
      maxTransitionsPerMinute: 10,
      enableCryptographicValidation: true,
      enableSequenceValidation: true,
      enableStateValidation: true,
      portalActivationRadius: 50,
      destinationTolerance: 20,
      ...options
    };
    
    // Portal state tracking
    this.portalStates = new Map();
    this.playerPortalHistory = new Map();
    this.activeTransitions = new Map();
    
    // Cryptographic validation
    this.transitionTokens = new Map();
    this.sequenceCounters = new Map();
    
    // Security metrics
    this.securityStats = {
      totalTransitions: 0,
      blockedTransitions: 0,
      suspiciousTransitions: 0,
      exploitAttempts: 0,
      cryptographicFailures: 0
    };
    
    // Portal exploit patterns
    this.exploitPatterns = {
      rapidTransitions: {
        threshold: 5, // transitions per second
        severity: 'high'
      },
      invalidDestinations: {
        threshold: 3, // invalid destinations in short time
        severity: 'medium'
      },
      unauthorizedPortals: {
        threshold: 1, // any unauthorized portal use
        severity: 'severe'
      },
      sequenceManipulation: {
        threshold: 2, // sequence violations
        severity: 'high'
      }
    };
  }
  
  /**
   * Register a portal in the system
   */
  registerPortal(portalId, portalData) {
    const portal = {
      id: portalId,
      position: { ...portalData.position },
      destination: portalData.destination ? { ...portalData.destination } : null,
      targetDimension: portalData.targetDimension || 'main',
      active: portalData.active !== false,
      bidirectional: portalData.bidirectional !== false,
      permissionLevel: portalData.permissionLevel || 'public',
      activationRadius: portalData.activationRadius || this.options.portalActivationRadius,
      createdAt: Date.now(),
      lastUsed: null,
      usageCount: 0,
      
      // Security properties
      cryptographicKey: this.generatePortalKey(portalId),
      sequenceNumber: 0,
      authorizedUsers: new Set(portalData.authorizedUsers || []),
      
      // Validation state
      lastValidation: null,
      integrityHash: this.calculatePortalHash(portalData)
    };
    
    this.portalStates.set(portalId, portal);
    
    console.log(`Portal ${portalId} registered at (${portal.position.x}, ${portal.position.y})`);
    
    this.emit('portalRegistered', { portalId, portal });
  }
  
  /**
   * Validate portal transition request
   */
  validateTransition(playerId, transitionRequest, playerState, timestamp) {
    this.securityStats.totalTransitions++;
    
    const validation = {
      valid: false,
      reason: null,
      correctedDestination: null,
      securityFlags: [],
      trustScore: 1.0
    };
    
    // Basic request validation
    const basicValidation = this.validateBasicRequest(transitionRequest, playerState);
    if (!basicValidation.valid) {
      this.recordBlockedTransition(playerId, basicValidation, timestamp);
      return basicValidation;
    }
    
    // Portal existence and state validation
    const portalValidation = this.validatePortalState(transitionRequest.portalId, timestamp);
    if (!portalValidation.valid) {
      this.recordBlockedTransition(playerId, portalValidation, timestamp);
      return portalValidation;
    }
    
    // Player permission validation
    const permissionValidation = this.validatePlayerPermissions(playerId, transitionRequest.portalId);
    if (!permissionValidation.valid) {
      this.recordBlockedTransition(playerId, permissionValidation, timestamp);
      return permissionValidation;
    }
    
    // Spatial validation
    const spatialValidation = this.validateSpatialConstraints(playerState, transitionRequest, timestamp);
    if (!spatialValidation.valid) {
      this.recordBlockedTransition(playerId, spatialValidation, timestamp);
      return spatialValidation;
    }
    
    // Cooldown validation
    const cooldownValidation = this.validateTransitionCooldown(playerId, timestamp);
    if (!cooldownValidation.valid) {
      this.recordBlockedTransition(playerId, cooldownValidation, timestamp);
      return cooldownValidation;
    }
    
    // Rate limiting validation
    const rateLimitValidation = this.validateRateLimit(playerId, timestamp);
    if (!rateLimitValidation.valid) {
      this.recordBlockedTransition(playerId, rateLimitValidation, timestamp);
      return rateLimitValidation;
    }
    
    // Cryptographic validation
    if (this.options.enableCryptographicValidation) {
      const cryptoValidation = this.validateCryptographicToken(transitionRequest, timestamp);
      if (!cryptoValidation.valid) {
        this.recordBlockedTransition(playerId, cryptoValidation, timestamp);
        return cryptoValidation;
      }
    }
    
    // Sequence validation
    if (this.options.enableSequenceValidation) {
      const sequenceValidation = this.validateTransitionSequence(playerId, transitionRequest);
      if (!sequenceValidation.valid) {
        this.recordBlockedTransition(playerId, sequenceValidation, timestamp);
        return sequenceValidation;
      }
    }
    
    // State validation
    if (this.options.enableStateValidation) {
      const stateValidation = this.validateGameState(playerState, transitionRequest);
      if (!stateValidation.valid) {
        this.recordBlockedTransition(playerId, stateValidation, timestamp);
        return stateValidation;
      }
    }
    
    // All validations passed
    validation.valid = true;
    validation.reason = 'Transition approved';
    
    // Execute the transition
    const transitionResult = this.executeTransition(playerId, transitionRequest, timestamp);
    
    this.emit('transitionValidated', {
      playerId,
      transitionRequest,
      validation,
      transitionResult,
      timestamp
    });
    
    return { ...validation, ...transitionResult };
  }
  
  /**
   * Validate basic transition request
   */
  validateBasicRequest(request, playerState) {
    if (!request.portalId) {
      return { valid: false, reason: 'Missing portal ID' };
    }
    
    if (!playerState.position) {
      return { valid: false, reason: 'Invalid player position' };
    }
    
    if (!request.timestamp || Math.abs(Date.now() - request.timestamp) > 5000) {
      return {
        valid: false,
        reason: 'Invalid or stale timestamp',
        severity: 'medium'
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate portal state and availability
   */
  validatePortalState(portalId, timestamp) {
    const portal = this.portalStates.get(portalId);
    
    if (!portal) {
      return {
        valid: false,
        reason: 'Portal does not exist',
        severity: 'high'
      };
    }
    
    if (!portal.active) {
      return {
        valid: false,
        reason: 'Portal is not active'
      };
    }
    
    if (!portal.destination) {
      return {
        valid: false,
        reason: 'Portal has no valid destination'
      };
    }
    
    // Validate portal integrity
    const currentHash = this.calculatePortalHash(portal);
    if (portal.integrityHash !== currentHash) {
      return {
        valid: false,
        reason: 'Portal integrity compromised',
        severity: 'severe'
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate player permissions for portal
   */
  validatePlayerPermissions(playerId, portalId) {
    const portal = this.portalStates.get(portalId);
    
    if (portal.permissionLevel === 'private' && !portal.authorizedUsers.has(playerId)) {
      return {
        valid: false,
        reason: 'Insufficient permissions for portal',
        severity: 'medium'
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate spatial constraints
   */
  validateSpatialConstraints(playerState, request, timestamp) {
    const portal = this.portalStates.get(request.portalId);
    
    // Check distance to portal
    const distance = Math.sqrt(
      Math.pow(playerState.position.x - portal.position.x, 2) +
      Math.pow(playerState.position.y - portal.position.y, 2)
    );
    
    if (distance > portal.activationRadius) {
      return {
        valid: false,
        reason: 'Player too far from portal',
        distance,
        maxDistance: portal.activationRadius
      };
    }
    
    // Validate expected destination if provided
    if (request.expectedDestination) {
      const destinationDistance = Math.sqrt(
        Math.pow(request.expectedDestination.x - portal.destination.x, 2) +
        Math.pow(request.expectedDestination.y - portal.destination.y, 2)
      );
      
      if (destinationDistance > this.options.destinationTolerance) {
        return {
          valid: false,
          reason: 'Destination mismatch',
          severity: 'high',
          expectedDestination: request.expectedDestination,
          actualDestination: portal.destination
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Validate transition cooldown
   */
  validateTransitionCooldown(playerId, timestamp) {
    const history = this.playerPortalHistory.get(playerId);
    
    if (!history || history.length === 0) {
      return { valid: true };
    }
    
    const lastTransition = history[history.length - 1];
    const timeSinceLastTransition = timestamp - lastTransition.timestamp;
    
    if (timeSinceLastTransition < this.options.transitionCooldown) {
      return {
        valid: false,
        reason: 'Transition cooldown active',
        remainingCooldown: this.options.transitionCooldown - timeSinceLastTransition
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate rate limiting
   */
  validateRateLimit(playerId, timestamp) {
    const history = this.playerPortalHistory.get(playerId) || [];
    
    // Count transitions in the last minute
    const recentTransitions = history.filter(
      transition => timestamp - transition.timestamp < 60000
    );
    
    if (recentTransitions.length >= this.options.maxTransitionsPerMinute) {
      return {
        valid: false,
        reason: 'Rate limit exceeded',
        transitionsInLastMinute: recentTransitions.length,
        maxAllowed: this.options.maxTransitionsPerMinute
      };
    }
    
    // Check for rapid transition pattern
    if (recentTransitions.length >= 5) {
      const rapidTransitions = recentTransitions.filter(
        transition => timestamp - transition.timestamp < 5000
      );
      
      if (rapidTransitions.length >= this.exploitPatterns.rapidTransitions.threshold) {
        this.securityStats.exploitAttempts++;
        
        return {
          valid: false,
          reason: 'Rapid transition exploit detected',
          severity: this.exploitPatterns.rapidTransitions.severity
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Validate cryptographic token
   */
  validateCryptographicToken(request, timestamp) {
    if (!request.transitionToken) {
      return {
        valid: false,
        reason: 'Missing cryptographic token',
        severity: 'medium'
      };
    }
    
    const portal = this.portalStates.get(request.portalId);
    const expectedToken = this.generateTransitionToken(
      request.portalId,
      request.playerId,
      timestamp,
      portal.cryptographicKey
    );
    
    if (request.transitionToken !== expectedToken) {
      this.securityStats.cryptographicFailures++;
      
      return {
        valid: false,
        reason: 'Invalid cryptographic token',
        severity: 'high'
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate transition sequence
   */
  validateTransitionSequence(playerId, request) {
    if (!request.sequenceNumber) {
      return {
        valid: false,
        reason: 'Missing sequence number',
        severity: 'medium'
      };
    }
    
    const expectedSequence = this.getNextSequenceNumber(playerId);
    
    if (request.sequenceNumber !== expectedSequence) {
      return {
        valid: false,
        reason: 'Invalid sequence number',
        severity: 'high',
        expected: expectedSequence,
        received: request.sequenceNumber
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate game state consistency
   */
  validateGameState(playerState, request) {
    // Check player health (dead players can't use portals)
    if (playerState.health <= 0) {
      return {
        valid: false,
        reason: 'Dead players cannot use portals'
      };
    }
    
    // Check for status effects that prevent portal use
    if (playerState.statusEffects?.portalBlocked) {
      return {
        valid: false,
        reason: 'Portal use blocked by status effect'
      };
    }
    
    // Validate dimension compatibility
    const portal = this.portalStates.get(request.portalId);
    if (portal.targetDimension && playerState.dimension !== 'main' &&
        playerState.dimension !== portal.targetDimension) {
      return {
        valid: false,
        reason: 'Dimension incompatibility',
        playerDimension: playerState.dimension,
        portalDimension: portal.targetDimension
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Execute validated transition
   */
  executeTransition(playerId, request, timestamp) {
    const portal = this.portalStates.get(request.portalId);
    
    // Create transition record
    const transitionId = this.generateTransitionId(playerId, request.portalId, timestamp);
    
    const transition = {
      id: transitionId,
      playerId,
      portalId: request.portalId,
      timestamp,
      fromPosition: request.fromPosition,
      toPosition: portal.destination,
      fromDimension: request.fromDimension || 'main',
      toDimension: portal.targetDimension,
      sequenceNumber: request.sequenceNumber,
      completed: false
    };
    
    // Store active transition
    this.activeTransitions.set(transitionId, transition);
    
    // Update portal usage
    portal.lastUsed = timestamp;
    portal.usageCount++;
    portal.sequenceNumber++;
    
    // Record in player history
    this.recordPlayerTransition(playerId, transition);
    
    // Update sequence counter
    this.updateSequenceCounter(playerId);
    
    this.emit('transitionExecuted', {
      playerId,
      transition,
      portal,
      timestamp
    });
    
    return {
      transitionId,
      destination: portal.destination,
      targetDimension: portal.targetDimension,
      estimatedArrivalTime: timestamp + 100 // 100ms transition time
    };
  }
  
  /**
   * Complete transition (called when player arrives)
   */
  completeTransition(transitionId, actualPosition, timestamp) {
    const transition = this.activeTransitions.get(transitionId);
    
    if (!transition) {
      return {
        valid: false,
        reason: 'Unknown transition ID'
      };
    }
    
    // Validate arrival position
    const expectedPosition = transition.toPosition;
    const distance = Math.sqrt(
      Math.pow(actualPosition.x - expectedPosition.x, 2) +
      Math.pow(actualPosition.y - expectedPosition.y, 2)
    );
    
    if (distance > this.options.destinationTolerance) {
      this.securityStats.suspiciousTransitions++;
      
      return {
        valid: false,
        reason: 'Arrival position mismatch',
        severity: 'high',
        expected: expectedPosition,
        actual: actualPosition,
        distance
      };
    }
    
    // Mark transition as completed
    transition.completed = true;
    transition.completedAt = timestamp;
    transition.actualPosition = actualPosition;
    
    // Remove from active transitions
    this.activeTransitions.delete(transitionId);
    
    this.emit('transitionCompleted', {
      transition,
      timestamp
    });
    
    return {
      valid: true,
      transition
    };
  }
  
  /**
   * Generate cryptographic portal key
   */
  generatePortalKey(portalId) {
    const hash = createHash('sha256');
    hash.update(`portal_${portalId}_${Date.now()}_${Math.random()}`);
    return hash.digest('hex');
  }
  
  /**
   * Generate transition token
   */
  generateTransitionToken(portalId, playerId, timestamp, portalKey) {
    const hash = createHash('sha256');
    hash.update(`${portalId}_${playerId}_${timestamp}_${portalKey}`);
    return hash.digest('hex').substring(0, 16);
  }
  
  /**
   * Generate transition ID
   */
  generateTransitionId(playerId, portalId, timestamp) {
    const hash = createHash('md5');
    hash.update(`${playerId}_${portalId}_${timestamp}_${Math.random()}`);
    return hash.digest('hex').substring(0, 12);
  }
  
  /**
   * Calculate portal integrity hash
   */
  calculatePortalHash(portalData) {
    const hash = createHash('md5');
    const hashData = {
      position: portalData.position,
      destination: portalData.destination,
      targetDimension: portalData.targetDimension,
      permissionLevel: portalData.permissionLevel
    };
    hash.update(JSON.stringify(hashData));
    return hash.digest('hex');
  }
  
  /**
   * Get next sequence number for player
   */
  getNextSequenceNumber(playerId) {
    const current = this.sequenceCounters.get(playerId) || 0;
    return current + 1;
  }
  
  /**
   * Update sequence counter
   */
  updateSequenceCounter(playerId) {
    const current = this.sequenceCounters.get(playerId) || 0;
    this.sequenceCounters.set(playerId, current + 1);
  }
  
  /**
   * Record player transition in history
   */
  recordPlayerTransition(playerId, transition) {
    let history = this.playerPortalHistory.get(playerId);
    
    if (!history) {
      history = [];
      this.playerPortalHistory.set(playerId, history);
    }
    
    history.push({
      portalId: transition.portalId,
      timestamp: transition.timestamp,
      transitionId: transition.id,
      destination: transition.toPosition
    });
    
    // Keep only recent history
    if (history.length > 50) {
      history.shift();
    }
  }
  
  /**
   * Record blocked transition
   */
  recordBlockedTransition(playerId, validation, timestamp) {
    this.securityStats.blockedTransitions++;
    
    if (validation.severity) {
      if (validation.severity === 'high' || validation.severity === 'severe') {
        this.securityStats.suspiciousTransitions++;
      }
      
      if (validation.severity === 'severe') {
        this.securityStats.exploitAttempts++;
      }
    }
    
    this.emit('transitionBlocked', {
      playerId,
      validation,
      timestamp
    });
    
    console.warn(`Portal transition blocked for player ${playerId}: ${validation.reason}`);
  }
  
  /**
   * Update portal state
   */
  updatePortal(portalId, updates) {
    const portal = this.portalStates.get(portalId);
    if (!portal) return false;
    
    // Apply updates
    Object.assign(portal, updates);
    
    // Recalculate integrity hash
    portal.integrityHash = this.calculatePortalHash(portal);
    
    this.emit('portalUpdated', { portalId, portal, updates });
    
    return true;
  }
  
  /**
   * Deactivate portal
   */
  deactivatePortal(portalId) {
    const portal = this.portalStates.get(portalId);
    if (portal) {
      portal.active = false;
      this.emit('portalDeactivated', { portalId, portal });
    }
  }
  
  /**
   * Remove portal
   */
  removePortal(portalId) {
    const portal = this.portalStates.get(portalId);
    if (portal) {
      this.portalStates.delete(portalId);
      this.emit('portalRemoved', { portalId, portal });
    }
  }
  
  /**
   * Get player portal statistics
   */
  getPlayerStats(playerId) {
    const history = this.playerPortalHistory.get(playerId) || [];
    const sequenceNumber = this.sequenceCounters.get(playerId) || 0;
    
    const recentTransitions = history.filter(
      transition => Date.now() - transition.timestamp < 300000 // Last 5 minutes
    );
    
    return {
      playerId,
      totalTransitions: history.length,
      recentTransitions: recentTransitions.length,
      lastTransition: history[history.length - 1] || null,
      sequenceNumber,
      suspiciousActivity: this.checkPlayerSuspiciousActivity(playerId)
    };
  }
  
  /**
   * Check for suspicious activity patterns
   */
  checkPlayerSuspiciousActivity(playerId) {
    const history = this.playerPortalHistory.get(playerId) || [];
    const recentHistory = history.filter(
      transition => Date.now() - transition.timestamp < 60000
    );
    
    const suspiciousPatterns = [];
    
    // Check for rapid transitions
    if (recentHistory.length > this.exploitPatterns.rapidTransitions.threshold) {
      suspiciousPatterns.push({
        type: 'rapid_transitions',
        count: recentHistory.length,
        threshold: this.exploitPatterns.rapidTransitions.threshold
      });
    }
    
    // Check for repeated failed transitions (not directly tracked here but can be inferred)
    
    return {
      hasSuspiciousActivity: suspiciousPatterns.length > 0,
      patterns: suspiciousPatterns
    };
  }
  
  /**
   * Get portal statistics
   */
  getPortalStats(portalId) {
    const portal = this.portalStates.get(portalId);
    if (!portal) return null;
    
    return {
      portalId,
      active: portal.active,
      usageCount: portal.usageCount,
      lastUsed: portal.lastUsed,
      permissionLevel: portal.permissionLevel,
      authorizedUsers: portal.authorizedUsers.size,
      sequenceNumber: portal.sequenceNumber
    };
  }
  
  /**
   * Get overall security statistics
   */
  getSecurityStats() {
    const blockRate = this.securityStats.totalTransitions > 0 ?
      this.securityStats.blockedTransitions / this.securityStats.totalTransitions : 0;
    
    return {
      ...this.securityStats,
      blockRate,
      activePortals: this.portalStates.size,
      activeTransitions: this.activeTransitions.size,
      trackedPlayers: this.playerPortalHistory.size
    };
  }
  
  /**
   * Remove player from tracking
   */
  removePlayer(playerId) {
    this.playerPortalHistory.delete(playerId);
    this.sequenceCounters.delete(playerId);
    
    // Remove player from portal authorization lists
    for (const portal of this.portalStates.values()) {
      portal.authorizedUsers.delete(playerId);
    }
  }
  
  /**
   * Reset security statistics
   */
  resetStats() {
    this.securityStats = {
      totalTransitions: 0,
      blockedTransitions: 0,
      suspiciousTransitions: 0,
      exploitAttempts: 0,
      cryptographicFailures: 0
    };
  }
  
  /**
   * Export portal configuration
   */
  exportPortalConfig() {
    const portals = [];
    
    for (const [portalId, portal] of this.portalStates.entries()) {
      portals.push({
        id: portalId,
        position: portal.position,
        destination: portal.destination,
        targetDimension: portal.targetDimension,
        active: portal.active,
        permissionLevel: portal.permissionLevel,
        authorizedUsers: Array.from(portal.authorizedUsers)
      });
    }
    
    return {
      portals,
      exportedAt: Date.now(),
      version: '1.0'
    };
  }
  
  /**
   * Import portal configuration
   */
  importPortalConfig(config) {
    if (!config.portals || !Array.isArray(config.portals)) {
      throw new Error('Invalid portal configuration');
    }
    
    let importedCount = 0;
    
    for (const portalData of config.portals) {
      try {
        this.registerPortal(portalData.id, portalData);
        importedCount++;
      } catch (error) {
        console.warn(`Failed to import portal ${portalData.id}:`, error);
      }
    }
    
    console.log(`Imported ${importedCount} portals from configuration`);
    
    return { importedCount, totalPortals: config.portals.length };
  }
}

export default PortalTransitionValidator;