import EventEmitter from 'events';

/**
 * SpatialValidator
 * Advanced spatial validation for position and movement anti-cheat
 * Detects teleportation, speed hacks, and impossible movements
 */
export class SpatialValidator extends EventEmitter {
  constructor(options = {}) {
    super();
    
    this.options = {
      maxSpeed: 250, // pixels per second
      maxAcceleration: 500, // pixels per second squared
      teleportThreshold: 200, // pixels
      wallClipThreshold: 5, // pixels into wall
      enablePhysicsValidation: true,
      enableCollisionValidation: true,
      enableBoundaryValidation: true,
      validationFrequency: 10, // Every 10 updates
      ...options
    };
    
    // Player tracking
    this.playerStates = new Map();
    this.validationHistory = new Map();
    
    // World boundaries and collision data
    this.worldBounds = {
      minX: 0,
      minY: 0,
      maxX: 1920,
      maxY: 1080
    };
    
    this.collisionMap = null;
    this.portalZones = new Map();
    
    // Validation statistics
    this.validationStats = {
      totalValidations: 0,
      failedValidations: 0,
      teleportDetections: 0,
      speedHackDetections: 0,
      wallClipDetections: 0,
      boundaryViolations: 0
    };
    
    // Detection thresholds (escalating severity)
    this.detectionThresholds = {
      minor: {
        teleportDistance: 100,
        speedMultiplier: 1.2,
        consecutiveViolations: 3
      },
      moderate: {
        teleportDistance: 200,
        speedMultiplier: 1.5,
        consecutiveViolations: 5
      },
      severe: {
        teleportDistance: 500,
        speedMultiplier: 2.0,
        consecutiveViolations: 8
      }
    };
    
    this.validationCounter = 0;
  }
  
  /**
   * Initialize collision map for wall clipping detection
   */
  setCollisionMap(collisionMap) {
    this.collisionMap = collisionMap;
    console.log('SpatialValidator: Collision map loaded');
  }
  
  /**
   * Register portal zones for legitimate teleportation
   */
  registerPortalZone(portalId, position, radius) {
    this.portalZones.set(portalId, {
      position: { ...position },
      radius,
      active: true
    });
  }
  
  /**
   * Remove portal zone
   */
  removePortalZone(portalId) {
    this.portalZones.delete(portalId);
  }
  
  /**
   * Validate player movement
   */
  validateMovement(playerId, newPosition, velocity, deltaTime, previousPosition) {
    this.validationStats.totalValidations++;
    this.validationCounter++;
    
    // Get or create player state
    let playerState = this.playerStates.get(playerId);
    if (!playerState) {
      playerState = this.createPlayerState(playerId, newPosition);
      this.playerStates.set(playerId, playerState);
      return { valid: true, reason: 'Initial position' };
    }
    
    const validationResult = {
      valid: true,
      violations: [],
      severity: 'none',
      correctedPosition: null
    };
    
    // Skip detailed validation on some updates for performance
    const shouldSkipDetailed = this.validationCounter % this.options.validationFrequency !== 0;
    
    // Always check critical violations
    const criticalResult = this.validateCriticalMovement(
      playerState, newPosition, velocity, deltaTime
    );
    
    if (!criticalResult.valid) {
      this.recordViolation(playerId, criticalResult);
      return criticalResult;
    }
    
    // Detailed validation (less frequent)
    if (!shouldSkipDetailed) {
      const detailedResult = this.validateDetailedMovement(
        playerState, newPosition, velocity, deltaTime, previousPosition
      );
      
      if (!detailedResult.valid) {
        this.recordViolation(playerId, detailedResult);
        return detailedResult;
      }
    }
    
    // Update player state
    this.updatePlayerState(playerState, newPosition, velocity, deltaTime);
    
    return validationResult;
  }
  
  /**
   * Validate critical movement (always checked)
   */
  validateCriticalMovement(playerState, newPosition, velocity, deltaTime) {
    // Check for teleportation
    const teleportResult = this.checkTeleportation(playerState, newPosition, deltaTime);
    if (!teleportResult.valid) {
      return teleportResult;
    }
    
    // Check speed limits
    const speedResult = this.checkSpeedLimits(velocity);
    if (!speedResult.valid) {
      return speedResult;
    }
    
    // Check world boundaries
    const boundaryResult = this.checkWorldBoundaries(newPosition);
    if (!boundaryResult.valid) {
      return boundaryResult;
    }
    
    return { valid: true };
  }
  
  /**
   * Validate detailed movement (performance-optimized)
   */
  validateDetailedMovement(playerState, newPosition, velocity, deltaTime, previousPosition) {
    // Check physics consistency
    if (this.options.enablePhysicsValidation) {
      const physicsResult = this.validatePhysics(playerState, newPosition, velocity, deltaTime);
      if (!physicsResult.valid) {
        return physicsResult;
      }
    }
    
    // Check collision with walls
    if (this.options.enableCollisionValidation && this.collisionMap) {
      const collisionResult = this.checkWallCollision(playerState, newPosition);
      if (!collisionResult.valid) {
        return collisionResult;
      }
    }
    
    // Check movement pattern anomalies
    const patternResult = this.checkMovementPattern(playerState, newPosition, velocity);
    if (!patternResult.valid) {
      return patternResult;
    }
    
    return { valid: true };
  }
  
  /**
   * Check for teleportation
   */
  checkTeleportation(playerState, newPosition, deltaTime) {
    const lastPosition = playerState.position;
    const distance = Math.sqrt(
      Math.pow(newPosition.x - lastPosition.x, 2) +
      Math.pow(newPosition.y - lastPosition.y, 2)
    );
    
    // Calculate maximum possible distance
    const maxDistance = this.options.maxSpeed * (deltaTime / 1000) * 1.5; // 50% tolerance
    
    if (distance > maxDistance && distance > this.options.teleportThreshold) {
      // Check if player is near a portal
      const nearPortal = this.isNearActivePortal(lastPosition) || this.isNearActivePortal(newPosition);
      
      if (!nearPortal) {
        const severity = this.calculateTeleportSeverity(distance);
        this.validationStats.teleportDetections++;
        
        return {
          valid: false,
          reason: 'Teleportation detected',
          severity,
          violation: {
            type: 'teleportation',
            distance,
            maxAllowed: maxDistance,
            positions: { from: lastPosition, to: newPosition }
          },
          correctedPosition: this.calculateCorrectedPosition(playerState, newPosition, maxDistance)
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Check speed limits
   */
  checkSpeedLimits(velocity) {
    const speed = Math.sqrt(velocity.x * velocity.x + velocity.y * velocity.y);
    const maxSpeed = this.options.maxSpeed;
    
    if (speed > maxSpeed * 1.1) { // 10% tolerance
      const severity = this.calculateSpeedSeverity(speed, maxSpeed);
      this.validationStats.speedHackDetections++;
      
      return {
        valid: false,
        reason: 'Speed limit exceeded',
        severity,
        violation: {
          type: 'speed_hack',
          speed,
          maxAllowed: maxSpeed,
          velocity
        }
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Check world boundaries
   */
  checkWorldBoundaries(position) {
    const { minX, minY, maxX, maxY } = this.worldBounds;
    
    if (position.x < minX || position.x > maxX ||
        position.y < minY || position.y > maxY) {
      
      this.validationStats.boundaryViolations++;
      
      return {
        valid: false,
        reason: 'World boundary violation',
        severity: 'moderate',
        violation: {
          type: 'boundary_violation',
          position,
          bounds: this.worldBounds
        },
        correctedPosition: this.clampToBounds(position)
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate physics consistency
   */
  validatePhysics(playerState, newPosition, velocity, deltaTime) {
    const lastVelocity = playerState.velocity;
    const dt = deltaTime / 1000;
    
    // Calculate expected position based on physics
    const expectedPosition = {
      x: playerState.position.x + lastVelocity.x * dt,
      y: playerState.position.y + lastVelocity.y * dt
    };
    
    // Check acceleration limits
    const accelerationX = Math.abs(velocity.x - lastVelocity.x) / dt;
    const accelerationY = Math.abs(velocity.y - lastVelocity.y) / dt;
    const acceleration = Math.sqrt(accelerationX * accelerationX + accelerationY * accelerationY);
    
    if (acceleration > this.options.maxAcceleration) {
      return {
        valid: false,
        reason: 'Acceleration limit exceeded',
        severity: 'moderate',
        violation: {
          type: 'physics_violation',
          acceleration,
          maxAllowed: this.options.maxAcceleration,
          velocityChange: {
            from: lastVelocity,
            to: velocity
          }
        }
      };
    }
    
    // Check position consistency
    const positionError = Math.sqrt(
      Math.pow(newPosition.x - expectedPosition.x, 2) +
      Math.pow(newPosition.y - expectedPosition.y, 2)
    );
    
    const maxPositionError = this.options.maxSpeed * dt * 0.5; // 50% tolerance
    
    if (positionError > maxPositionError && positionError > 30) {
      return {
        valid: false,
        reason: 'Physics inconsistency',
        severity: 'minor',
        violation: {
          type: 'physics_inconsistency',
          positionError,
          expected: expectedPosition,
          actual: newPosition
        }
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Check wall collision
   */
  checkWallCollision(playerState, newPosition) {
    if (!this.collisionMap) return { valid: true };
    
    // Sample points around player position
    const playerRadius = 15; // Player collision radius
    const samplePoints = [
      { x: newPosition.x, y: newPosition.y }, // Center
      { x: newPosition.x - playerRadius, y: newPosition.y }, // Left
      { x: newPosition.x + playerRadius, y: newPosition.y }, // Right
      { x: newPosition.x, y: newPosition.y - playerRadius }, // Top
      { x: newPosition.x, y: newPosition.y + playerRadius }  // Bottom
    ];
    
    for (const point of samplePoints) {
      if (this.isPositionInWall(point)) {
        this.validationStats.wallClipDetections++;
        
        return {
          valid: false,
          reason: 'Wall clipping detected',
          severity: 'severe',
          violation: {
            type: 'wall_clipping',
            position: newPosition,
            collisionPoint: point
          },
          correctedPosition: this.findNearestValidPosition(newPosition, playerRadius)
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Check movement pattern anomalies
   */
  checkMovementPattern(playerState, newPosition, velocity) {
    // Add position to movement history
    playerState.movementHistory.push({
      position: { ...newPosition },
      velocity: { ...velocity },
      timestamp: Date.now()
    });
    
    // Keep only recent history
    if (playerState.movementHistory.length > 30) {
      playerState.movementHistory.shift();
    }
    
    // Analyze movement pattern
    if (playerState.movementHistory.length >= 10) {
      const patternAnalysis = this.analyzeMovementPattern(playerState.movementHistory);
      
      if (patternAnalysis.suspicious) {
        return {
          valid: false,
          reason: patternAnalysis.reason,
          severity: 'minor',
          violation: {
            type: 'suspicious_pattern',
            pattern: patternAnalysis.pattern,
            confidence: patternAnalysis.confidence
          }
        };
      }
    }
    
    return { valid: true };
  }
  
  /**
   * Analyze movement pattern for anomalies
   */
  analyzeMovementPattern(history) {
    // Check for perfect straight lines (possible automation)
    const straightLineCount = this.countStraightLines(history);
    if (straightLineCount > 5) {
      return {
        suspicious: true,
        reason: 'Robotic movement pattern',
        pattern: 'straight_lines',
        confidence: Math.min(straightLineCount / 10, 1.0)
      };
    }
    
    // Check for periodic movement (possible bot)
    const periodicityScore = this.calculatePeriodicity(history);
    if (periodicityScore > 0.8) {
      return {
        suspicious: true,
        reason: 'Periodic movement pattern',
        pattern: 'periodic',
        confidence: periodicityScore
      };
    }
    
    // Check for impossible direction changes
    const sharpTurns = this.countSharpDirectionChanges(history);
    if (sharpTurns > 3) {
      return {
        suspicious: true,
        reason: 'Impossible direction changes',
        pattern: 'sharp_turns',
        confidence: Math.min(sharpTurns / 5, 1.0)
      };
    }
    
    return { suspicious: false };
  }
  
  /**
   * Count straight line movements
   */
  countStraightLines(history) {
    let straightLines = 0;
    
    for (let i = 2; i < history.length; i++) {
      const p1 = history[i - 2].position;
      const p2 = history[i - 1].position;
      const p3 = history[i].position;
      
      // Calculate angle deviation
      const angle1 = Math.atan2(p2.y - p1.y, p2.x - p1.x);
      const angle2 = Math.atan2(p3.y - p2.y, p3.x - p2.x);
      
      let angleDiff = Math.abs(angle2 - angle1);
      if (angleDiff > Math.PI) angleDiff = Math.PI * 2 - angleDiff;
      
      if (angleDiff < 0.1) { // Very small angle change
        straightLines++;
      }
    }
    
    return straightLines;
  }
  
  /**
   * Calculate movement periodicity
   */
  calculatePeriodicity(history) {
    if (history.length < 10) return 0;
    
    const positions = history.map(h => h.position);
    let maxCorrelation = 0;
    
    // Check for repeating patterns with different periods
    for (let period = 3; period <= Math.floor(positions.length / 2); period++) {
      let correlation = 0;
      let samples = 0;
      
      for (let i = period; i < positions.length; i++) {
        const current = positions[i];
        const previous = positions[i - period];
        
        const distance = Math.sqrt(
          Math.pow(current.x - previous.x, 2) +
          Math.pow(current.y - previous.y, 2)
        );
        
        if (distance < 50) { // Similar positions
          correlation++;
        }
        samples++;
      }
      
      const correlationRatio = correlation / samples;
      maxCorrelation = Math.max(maxCorrelation, correlationRatio);
    }
    
    return maxCorrelation;
  }
  
  /**
   * Count sharp direction changes
   */
  countSharpDirectionChanges(history) {
    let sharpTurns = 0;
    
    for (let i = 1; i < history.length - 1; i++) {
      const v1 = history[i].velocity;
      const v2 = history[i + 1].velocity;
      
      const speed1 = Math.sqrt(v1.x * v1.x + v1.y * v1.y);
      const speed2 = Math.sqrt(v2.x * v2.x + v2.y * v2.y);
      
      if (speed1 > 50 && speed2 > 50) { // Only check if moving fast
        const dotProduct = (v1.x * v2.x + v1.y * v2.y) / (speed1 * speed2);
        const angle = Math.acos(Math.max(-1, Math.min(1, dotProduct)));
        
        if (angle > Math.PI * 0.7) { // > 126 degrees
          sharpTurns++;
        }
      }
    }
    
    return sharpTurns;
  }
  
  /**
   * Check if position is near an active portal
   */
  isNearActivePortal(position) {
    for (const [portalId, portal] of this.portalZones.entries()) {
      if (!portal.active) continue;
      
      const distance = Math.sqrt(
        Math.pow(position.x - portal.position.x, 2) +
        Math.pow(position.y - portal.position.y, 2)
      );
      
      if (distance <= portal.radius * 1.5) { // 50% tolerance
        return true;
      }
    }
    
    return false;
  }
  
  /**
   * Check if position is in a wall
   */
  isPositionInWall(position) {
    if (!this.collisionMap) return false;
    
    // Simple grid-based collision check
    const gridX = Math.floor(position.x / 32); // 32px tiles
    const gridY = Math.floor(position.y / 32);
    
    return this.collisionMap[gridY]?.[gridX] === 1; // 1 = wall
  }
  
  /**
   * Find nearest valid position
   */
  findNearestValidPosition(position, radius) {
    // Simple approach: move back towards center of world
    const centerX = this.worldBounds.maxX / 2;
    const centerY = this.worldBounds.maxY / 2;
    
    const directionX = centerX - position.x;
    const directionY = centerY - position.y;
    const distance = Math.sqrt(directionX * directionX + directionY * directionY);
    
    if (distance === 0) {
      return { x: centerX, y: centerY };
    }
    
    const normalizedX = directionX / distance;
    const normalizedY = directionY / distance;
    
    // Move in small steps towards center until valid position found
    for (let step = radius; step < 200; step += 10) {
      const testPosition = {
        x: position.x + normalizedX * step,
        y: position.y + normalizedY * step
      };
      
      if (!this.isPositionInWall(testPosition)) {
        return this.clampToBounds(testPosition);
      }
    }
    
    return this.clampToBounds({ x: centerX, y: centerY });
  }
  
  /**
   * Calculate corrected position for teleportation
   */
  calculateCorrectedPosition(playerState, invalidPosition, maxDistance) {
    const direction = {
      x: invalidPosition.x - playerState.position.x,
      y: invalidPosition.y - playerState.position.y
    };
    
    const distance = Math.sqrt(direction.x * direction.x + direction.y * direction.y);
    
    if (distance === 0) {
      return playerState.position;
    }
    
    const normalizedDirection = {
      x: direction.x / distance,
      y: direction.y / distance
    };
    
    return {
      x: playerState.position.x + normalizedDirection.x * maxDistance,
      y: playerState.position.y + normalizedDirection.y * maxDistance
    };
  }
  
  /**
   * Clamp position to world bounds
   */
  clampToBounds(position) {
    return {
      x: Math.max(this.worldBounds.minX, Math.min(this.worldBounds.maxX, position.x)),
      y: Math.max(this.worldBounds.minY, Math.min(this.worldBounds.maxY, position.y))
    };
  }
  
  /**
   * Calculate teleportation severity
   */
  calculateTeleportSeverity(distance) {
    if (distance > this.detectionThresholds.severe.teleportDistance) {
      return 'severe';
    } else if (distance > this.detectionThresholds.moderate.teleportDistance) {
      return 'moderate';
    } else {
      return 'minor';
    }
  }
  
  /**
   * Calculate speed hack severity
   */
  calculateSpeedSeverity(speed, maxSpeed) {
    const multiplier = speed / maxSpeed;
    
    if (multiplier > this.detectionThresholds.severe.speedMultiplier) {
      return 'severe';
    } else if (multiplier > this.detectionThresholds.moderate.speedMultiplier) {
      return 'moderate';
    } else {
      return 'minor';
    }
  }
  
  /**
   * Create new player state tracking
   */
  createPlayerState(playerId, initialPosition) {
    return {
      playerId,
      position: { ...initialPosition },
      velocity: { x: 0, y: 0 },
      lastUpdate: Date.now(),
      violationCount: 0,
      consecutiveViolations: 0,
      lastViolation: null,
      movementHistory: [],
      trustScore: 1.0
    };
  }
  
  /**
   * Update player state after successful validation
   */
  updatePlayerState(playerState, position, velocity, deltaTime) {
    playerState.position = { ...position };
    playerState.velocity = { ...velocity };
    playerState.lastUpdate = Date.now();
    
    // Reduce consecutive violations on successful validation
    if (playerState.consecutiveViolations > 0) {
      playerState.consecutiveViolations = Math.max(0, playerState.consecutiveViolations - 1);
    }
    
    // Slowly restore trust score
    playerState.trustScore = Math.min(1.0, playerState.trustScore + 0.001);
  }
  
  /**
   * Record validation violation
   */
  recordViolation(playerId, validationResult) {
    const playerState = this.playerStates.get(playerId);
    if (!playerState) return;
    
    playerState.violationCount++;
    playerState.consecutiveViolations++;
    playerState.lastViolation = {
      timestamp: Date.now(),
      ...validationResult
    };
    
    // Reduce trust score
    const severityMultiplier = {
      minor: 0.05,
      moderate: 0.1,
      severe: 0.2
    };
    
    playerState.trustScore = Math.max(0, 
      playerState.trustScore - severityMultiplier[validationResult.severity || 'minor']
    );
    
    this.validationStats.failedValidations++;
    
    // Store in validation history
    let history = this.validationHistory.get(playerId);
    if (!history) {
      history = [];
      this.validationHistory.set(playerId, history);
    }
    
    history.push({
      timestamp: Date.now(),
      violation: validationResult.violation,
      severity: validationResult.severity
    });
    
    // Keep only recent history
    if (history.length > 100) {
      history.shift();
    }
    
    this.emit('violationDetected', {
      playerId,
      violation: validationResult,
      playerState,
      consecutiveViolations: playerState.consecutiveViolations
    });
  }
  
  /**
   * Get player validation stats
   */
  getPlayerStats(playerId) {
    const playerState = this.playerStates.get(playerId);
    const history = this.validationHistory.get(playerId) || [];
    
    if (!playerState) return null;
    
    return {
      playerId,
      violationCount: playerState.violationCount,
      consecutiveViolations: playerState.consecutiveViolations,
      trustScore: playerState.trustScore,
      lastViolation: playerState.lastViolation,
      recentViolations: history.slice(-10),
      position: playerState.position,
      velocity: playerState.velocity
    };
  }
  
  /**
   * Get overall validation statistics
   */
  getValidationStats() {
    const failureRate = this.validationStats.totalValidations > 0 ?
      this.validationStats.failedValidations / this.validationStats.totalValidations : 0;
    
    return {
      ...this.validationStats,
      failureRate,
      activePlayers: this.playerStates.size,
      averageTrustScore: this.calculateAverageTrustScore()
    };
  }
  
  /**
   * Calculate average trust score
   */
  calculateAverageTrustScore() {
    if (this.playerStates.size === 0) return 1.0;
    
    let totalTrust = 0;
    for (const playerState of this.playerStates.values()) {
      totalTrust += playerState.trustScore;
    }
    
    return totalTrust / this.playerStates.size;
  }
  
  /**
   * Remove player from tracking
   */
  removePlayer(playerId) {
    this.playerStates.delete(playerId);
    this.validationHistory.delete(playerId);
  }
  
  /**
   * Reset validation statistics
   */
  resetStats() {
    this.validationStats = {
      totalValidations: 0,
      failedValidations: 0,
      teleportDetections: 0,
      speedHackDetections: 0,
      wallClipDetections: 0,
      boundaryViolations: 0
    };
  }
}

export default SpatialValidator;