import EventEmitter from 'events';

/**
 * LocalStatePredictor
 * Client-side prediction system for seamless gameplay
 * Handles input prediction, state interpolation, and lag compensation
 */
export class LocalStatePredictor extends EventEmitter {
  constructor(options = {}) {
    super();
    
    this.options = {
      predictionTime: 100, // milliseconds to predict ahead
      maxPredictionSteps: 10,
      interpolationFactor: 0.1,
      enableSmoothing: true,
      smoothingFactor: 0.15,
      maxCorrectionDistance: 100,
      rollbackThreshold: 50,
      ...options
    };
    
    // Prediction state
    this.clientState = null;
    this.serverState = null;
    this.predictedState = null;
    
    // Input and state history
    this.inputHistory = [];
    this.stateHistory = [];
    this.predictionHistory = [];
    
    // Timing information
    this.clientTick = 0;
    this.serverTick = 0;
    this.lastServerUpdate = 0;
    this.roundTripTime = 50;
    
    // Prediction accuracy tracking
    this.predictionAccuracy = {
      totalPredictions: 0,
      correctPredictions: 0,
      averageError: 0,
      maxError: 0
    };
    
    // Entity prediction configs
    this.predictionConfigs = {
      player: {
        position: true,
        velocity: true,
        rotation: true,
        health: false, // Don't predict health changes
        ammo: false,
        predictMovement: true,
        predictActions: true
      },
      projectile: {
        position: true,
        velocity: true,
        rotation: false,
        predictMovement: true,
        predictActions: false
      },
      asteroid: {
        position: true,
        velocity: true,
        rotation: true,
        predictMovement: true,
        predictActions: false
      },
      portal: {
        position: false,
        velocity: false,
        rotation: false,
        animationPhase: true,
        predictMovement: false,
        predictActions: false
      }
    };
    
    this.isRunning = false;
    this.predictionLoop = null;
  }
  
  /**
   * Start the prediction system
   */
  start() {
    if (this.isRunning) return;
    
    this.isRunning = true;
    this.clientTick = 0;
    
    // Run prediction at 60 FPS
    this.predictionLoop = setInterval(() => {
      this.tick();
    }, 1000 / 60);
    
    console.log('LocalStatePredictor started');
  }
  
  /**
   * Stop the prediction system
   */
  stop() {
    if (!this.isRunning) return;
    
    this.isRunning = false;
    if (this.predictionLoop) {
      clearInterval(this.predictionLoop);
      this.predictionLoop = null;
    }
    
    console.log('LocalStatePredictor stopped');
  }
  
  /**
   * Main prediction tick
   */
  tick() {
    this.clientTick++;
    const now = Date.now();
    
    if (this.clientState) {
      // Predict state forward
      this.predictedState = this.predictState(this.clientState, this.options.predictionTime);
      
      // Store prediction history
      this.storePredictionHistory(now);
      
      // Emit predicted state for rendering
      this.emit('stateUpdated', {
        state: this.predictedState,
        tick: this.clientTick,
        timestamp: now,
        predicted: true
      });
    }
  }
  
  /**
   * Process local input immediately with prediction
   */
  processLocalInput(input, timestamp = Date.now()) {
    if (!this.clientState) return;
    
    // Store input in history
    const inputRecord = {
      input,
      timestamp,
      clientTick: this.clientTick,
      processed: false
    };
    
    this.inputHistory.push(inputRecord);
    
    // Keep input history manageable
    if (this.inputHistory.length > 300) { // 5 seconds at 60 FPS
      this.inputHistory.shift();
    }
    
    // Apply input immediately to client state
    this.applyInputToState(this.clientState, input, timestamp);
    
    // Mark input as processed locally
    inputRecord.processed = true;
    
    this.emit('inputProcessed', {
      input,
      clientTick: this.clientTick,
      timestamp
    });
    
    return inputRecord;
  }
  
  /**
   * Receive authoritative state from server
   */
  receiveServerState(serverState, serverTick, timestamp) {
    this.serverState = serverState;
    this.serverTick = serverTick;
    this.lastServerUpdate = timestamp;
    
    // Calculate round trip time
    this.updateRoundTripTime(timestamp);
    
    // Check if we need to perform rollback and replay
    const needsRollback = this.checkForRollback(serverState, serverTick);
    
    if (needsRollback) {
      this.performRollbackAndReplay(serverState, serverTick, timestamp);
    } else {
      // Smooth interpolation to server state
      this.interpolateToServerState(serverState);
    }
    
    // Update prediction accuracy
    this.updatePredictionAccuracy(serverState, serverTick);
    
    this.emit('serverStateReceived', {
      serverState,
      serverTick,
      timestamp,
      needsRollback
    });
  }
  
  /**
   * Predict state forward in time
   */
  predictState(baseState, deltaTime) {
    const predicted = this.deepClone(baseState);
    
    // Predict each entity type
    for (const [entityType, entities] of Object.entries(predicted)) {
      if (typeof entities !== 'object' || !entities) continue;
      
      const config = this.predictionConfigs[entityType];
      if (!config) continue;
      
      for (const [id, entity] of Object.entries(entities)) {
        this.predictEntity(entity, config, deltaTime);
      }
    }
    
    return predicted;
  }
  
  /**
   * Predict individual entity
   */
  predictEntity(entity, config, deltaTime) {
    const dt = deltaTime / 1000; // Convert to seconds
    
    // Predict position based on velocity
    if (config.predictMovement && config.position && entity.position && entity.velocity) {
      entity.position.x += entity.velocity.x * dt;
      entity.position.y += entity.velocity.y * dt;
    }
    
    // Predict rotation
    if (config.rotation && entity.rotation !== undefined && entity.angularVelocity !== undefined) {
      entity.rotation += entity.angularVelocity * dt;
    }
    
    // Apply physics constraints
    this.applyPhysicsConstraints(entity);
    
    // Predict animation phases
    if (entity.animationPhase !== undefined) {
      entity.animationPhase += dt * 0.01; // Adjust based on animation speed
    }
  }
  
  /**
   * Apply physics constraints to predicted entity
   */
  applyPhysicsConstraints(entity) {
    // Apply drag/friction
    if (entity.velocity) {
      const drag = 0.98; // Slight drag
      entity.velocity.x *= drag;
      entity.velocity.y *= drag;
    }
    
    // Wrap positions around world bounds
    if (entity.position) {
      if (entity.position.x < 0) entity.position.x = 1920;
      if (entity.position.x > 1920) entity.position.x = 0;
      if (entity.position.y < 0) entity.position.y = 1080;
      if (entity.position.y > 1080) entity.position.y = 0;
    }
    
    // Normalize rotation
    if (entity.rotation !== undefined) {
      while (entity.rotation > Math.PI * 2) entity.rotation -= Math.PI * 2;
      while (entity.rotation < 0) entity.rotation += Math.PI * 2;
    }
  }
  
  /**
   * Apply input to state for prediction
   */
  applyInputToState(state, input, timestamp) {
    for (const action of input.actions) {
      this.applyActionToState(state, action, timestamp);
    }
  }
  
  /**
   * Apply individual action to state
   */
  applyActionToState(state, action, timestamp) {
    switch (action.type) {
      case 'move':
        this.applyMovementAction(state, action);
        break;
      case 'shoot':
        this.applyShootingAction(state, action, timestamp);
        break;
      case 'portal':
        this.applyPortalAction(state, action);
        break;
      default:
        // Unknown action type
        break;
    }
  }
  
  /**
   * Apply movement action to predicted state
   */
  applyMovementAction(state, action) {
    const playerId = action.playerId;
    const player = state.players?.[playerId];
    
    if (!player) return;
    
    // Update player state with movement data
    if (action.data.position) {
      player.position = { ...action.data.position };
    }
    
    if (action.data.velocity) {
      player.velocity = { ...action.data.velocity };
    }
    
    if (action.data.rotation !== undefined) {
      player.rotation = action.data.rotation;
    }
  }
  
  /**
   * Apply shooting action to predicted state
   */
  applyShootingAction(state, action, timestamp) {
    const playerId = action.playerId;
    const player = state.players?.[playerId];
    
    if (!player || !action.data.projectileVelocity) return;
    
    // Create predicted projectile
    const projectileId = `predicted_${timestamp}_${Math.random()}`;
    const projectile = {
      id: projectileId,
      playerId,
      position: { ...player.position },
      velocity: { ...action.data.projectileVelocity },
      damage: player.weaponDamage || 25,
      radius: 3,
      lifeTime: 3000,
      createdAt: timestamp,
      predicted: true
    };
    
    if (!state.projectiles) {
      state.projectiles = {};
    }
    
    state.projectiles[projectileId] = projectile;
    
    // Update player ammo (predicted)
    if (player.ammo > 0) {
      player.ammo--;
    }
  }
  
  /**
   * Apply portal action to predicted state
   */
  applyPortalAction(state, action) {
    const playerId = action.playerId;
    const player = state.players?.[playerId];
    const portal = state.portals?.[action.data.portalId];
    
    if (!player || !portal) return;
    
    // Predict portal transition
    if (portal.destination) {
      player.position = { ...portal.destination };
      player.velocity = { x: 0, y: 0 }; // Reset velocity after portal
    }
  }
  
  /**
   * Check if rollback is needed
   */
  checkForRollback(serverState, serverTick) {
    if (!this.clientState) return false;
    
    // Check if server state differs significantly from predicted state
    const tickDifference = this.clientTick - serverTick;
    
    if (tickDifference > this.options.maxPredictionSteps) {
      return true; // Too far ahead, need rollback
    }
    
    // Check for significant position differences in players
    for (const [playerId, serverPlayer] of Object.entries(serverState.players || {})) {
      const clientPlayer = this.clientState.players?.[playerId];
      
      if (clientPlayer && serverPlayer.position && clientPlayer.position) {
        const distance = Math.sqrt(
          Math.pow(serverPlayer.position.x - clientPlayer.position.x, 2) +
          Math.pow(serverPlayer.position.y - clientPlayer.position.y, 2)
        );
        
        if (distance > this.options.rollbackThreshold) {
          return true; // Significant difference, need rollback
        }
      }
    }
    
    return false;
  }
  
  /**
   * Perform rollback and replay of inputs
   */
  performRollbackAndReplay(serverState, serverTick, timestamp) {
    console.log(`Performing rollback to server tick ${serverTick}`);
    
    // Set client state to server state
    this.clientState = this.deepClone(serverState);
    
    // Find inputs that occurred after the server tick
    const replayInputs = this.inputHistory.filter(inputRecord => 
      inputRecord.timestamp > timestamp - this.roundTripTime
    );
    
    // Replay inputs in chronological order
    for (const inputRecord of replayInputs) {
      this.applyInputToState(this.clientState, inputRecord.input, inputRecord.timestamp);
    }
    
    this.emit('rollbackPerformed', {
      serverTick,
      replayedInputs: replayInputs.length,
      rollbackDistance: this.clientTick - serverTick
    });
  }
  
  /**
   * Smoothly interpolate to server state
   */
  interpolateToServerState(serverState) {
    if (!this.clientState || !this.options.enableSmoothing) {
      this.clientState = this.deepClone(serverState);
      return;
    }
    
    const factor = this.options.smoothingFactor;
    
    // Interpolate each entity type
    for (const [entityType, serverEntities] of Object.entries(serverState)) {
      if (typeof serverEntities !== 'object' || !serverEntities) continue;
      
      const clientEntities = this.clientState[entityType] || {};
      
      for (const [id, serverEntity] of Object.entries(serverEntities)) {
        const clientEntity = clientEntities[id];
        
        if (!clientEntity) {
          // New entity, add it directly
          clientEntities[id] = this.deepClone(serverEntity);
        } else {
          // Interpolate existing entity
          this.interpolateEntity(clientEntity, serverEntity, factor);
        }
      }
      
      // Remove entities that no longer exist on server
      for (const id of Object.keys(clientEntities)) {
        if (!serverEntities[id]) {
          delete clientEntities[id];
        }
      }
      
      this.clientState[entityType] = clientEntities;
    }
  }
  
  /**
   * Interpolate individual entity properties
   */
  interpolateEntity(clientEntity, serverEntity, factor) {
    // Interpolate position
    if (serverEntity.position && clientEntity.position) {
      const distance = Math.sqrt(
        Math.pow(serverEntity.position.x - clientEntity.position.x, 2) +
        Math.pow(serverEntity.position.y - clientEntity.position.y, 2)
      );
      
      if (distance > this.options.maxCorrectionDistance) {
        // Large correction, snap to server position
        clientEntity.position = { ...serverEntity.position };
      } else {
        // Smooth interpolation
        clientEntity.position.x += (serverEntity.position.x - clientEntity.position.x) * factor;
        clientEntity.position.y += (serverEntity.position.y - clientEntity.position.y) * factor;
      }
    }
    
    // Interpolate velocity
    if (serverEntity.velocity && clientEntity.velocity) {
      clientEntity.velocity.x += (serverEntity.velocity.x - clientEntity.velocity.x) * factor;
      clientEntity.velocity.y += (serverEntity.velocity.y - clientEntity.velocity.y) * factor;
    }
    
    // Interpolate rotation
    if (serverEntity.rotation !== undefined && clientEntity.rotation !== undefined) {
      let rotationDiff = serverEntity.rotation - clientEntity.rotation;
      
      // Handle rotation wrapping
      if (rotationDiff > Math.PI) rotationDiff -= Math.PI * 2;
      if (rotationDiff < -Math.PI) rotationDiff += Math.PI * 2;
      
      clientEntity.rotation += rotationDiff * factor;
    }
    
    // Copy authoritative properties directly
    const authoritativeProps = ['health', 'ammo', 'id', 'playerId'];
    for (const prop of authoritativeProps) {
      if (serverEntity[prop] !== undefined) {
        clientEntity[prop] = serverEntity[prop];
      }
    }
  }
  
  /**
   * Update round trip time estimation
   */
  updateRoundTripTime(timestamp) {
    // Simple RTT estimation based on state timestamps
    const estimatedRTT = Date.now() - timestamp;
    
    // Smooth RTT with moving average
    this.roundTripTime = (this.roundTripTime * 0.8) + (estimatedRTT * 0.2);
  }
  
  /**
   * Update prediction accuracy metrics
   */
  updatePredictionAccuracy(serverState, serverTick) {
    // Find corresponding prediction in history
    const prediction = this.predictionHistory.find(p => p.tick === serverTick);
    
    if (!prediction) return;
    
    this.predictionAccuracy.totalPredictions++;
    
    // Calculate prediction error for players
    let totalError = 0;
    let errorCount = 0;
    
    for (const [playerId, serverPlayer] of Object.entries(serverState.players || {})) {
      const predictedPlayer = prediction.state.players?.[playerId];
      
      if (predictedPlayer && serverPlayer.position && predictedPlayer.position) {
        const error = Math.sqrt(
          Math.pow(serverPlayer.position.x - predictedPlayer.position.x, 2) +
          Math.pow(serverPlayer.position.y - predictedPlayer.position.y, 2)
        );
        
        totalError += error;
        errorCount++;
        
        if (error > this.predictionAccuracy.maxError) {
          this.predictionAccuracy.maxError = error;
        }
        
        // Consider prediction correct if error is small
        if (error < 20) { // 20 pixels tolerance
          this.predictionAccuracy.correctPredictions++;
        }
      }
    }
    
    if (errorCount > 0) {
      const averageError = totalError / errorCount;
      this.predictionAccuracy.averageError = 
        (this.predictionAccuracy.averageError * 0.9) + (averageError * 0.1);
    }
  }
  
  /**
   * Store prediction in history
   */
  storePredictionHistory(timestamp) {
    if (!this.predictedState) return;
    
    this.predictionHistory.push({
      tick: this.clientTick,
      timestamp,
      state: this.deepClone(this.predictedState)
    });
    
    // Keep only recent predictions
    const cutoffTime = timestamp - 5000; // 5 seconds
    this.predictionHistory = this.predictionHistory.filter(
      p => p.timestamp > cutoffTime
    );
  }
  
  /**
   * Set initial client state
   */
  setClientState(state) {
    this.clientState = this.deepClone(state);
    
    this.emit('clientStateSet', {
      state: this.clientState,
      timestamp: Date.now()
    });
  }
  
  /**
   * Get current predicted state for rendering
   */
  getPredictedState() {
    return this.predictedState || this.clientState;
  }
  
  /**
   * Get prediction statistics
   */
  getPredictionStats() {
    const accuracy = this.predictionAccuracy.totalPredictions > 0 ?
      this.predictionAccuracy.correctPredictions / this.predictionAccuracy.totalPredictions : 0;
    
    return {
      ...this.predictionAccuracy,
      accuracyPercentage: accuracy * 100,
      roundTripTime: this.roundTripTime,
      inputHistorySize: this.inputHistory.length,
      predictionHistorySize: this.predictionHistory.length,
      clientTick: this.clientTick,
      serverTick: this.serverTick
    };
  }
  
  /**
   * Deep clone utility
   */
  deepClone(obj) {
    if (obj === null || typeof obj !== 'object') {
      return obj;
    }
    
    if (obj instanceof Array) {
      return obj.map(item => this.deepClone(item));
    }
    
    if (typeof obj === 'object') {
      const cloned = {};
      for (const [key, value] of Object.entries(obj)) {
        cloned[key] = this.deepClone(value);
      }
      return cloned;
    }
    
    return obj;
  }
  
  /**
   * Reset prediction state
   */
  reset() {
    this.clientState = null;
    this.serverState = null;
    this.predictedState = null;
    this.inputHistory = [];
    this.predictionHistory = [];
    this.clientTick = 0;
    this.serverTick = 0;
    
    this.predictionAccuracy = {
      totalPredictions: 0,
      correctPredictions: 0,
      averageError: 0,
      maxError: 0
    };
  }
}

export default LocalStatePredictor;