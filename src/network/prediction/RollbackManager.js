import EventEmitter from 'events';

/**
 * RollbackManager
 * Manages rollback and replay for seamless portal transitions
 * Handles state synchronization and correction
 */
export class RollbackManager extends EventEmitter {
  constructor(options = {}) {
    super();
    
    this.options = {
      maxHistorySize: 300, // 5 seconds at 60 FPS
      rollbackThreshold: 50, // pixels
      maxRollbackTicks: 30, // Maximum ticks to rollback
      enableSmoothing: true,
      smoothingDuration: 200, // milliseconds
      portalRollbackThreshold: 20, // More sensitive for portals
      ...options
    };
    
    // State history for rollback
    this.stateHistory = [];
    this.inputHistory = [];
    this.rollbackHistory = [];
    
    // Current state tracking
    this.currentTick = 0;
    this.confirmedTick = 0;
    this.pendingInputs = [];
    
    // Portal-specific tracking
    this.portalTransitions = new Map();
    this.portalStates = new Map();
    
    // Rollback statistics
    this.rollbackStats = {
      totalRollbacks: 0,
      rollbackDistance: 0,
      averageRollbackTicks: 0,
      portalRollbacks: 0,
      successfulCorrections: 0
    };
    
    // Smoothing state
    this.smoothingActive = false;
    this.smoothingStart = 0;
    this.smoothingFrom = null;
    this.smoothingTo = null;
  }
  
  /**
   * Store state snapshot for potential rollback
   */
  storeStateSnapshot(state, tick, inputs = []) {
    const snapshot = {
      tick,
      timestamp: Date.now(),
      state: this.deepClone(state),
      inputs: this.deepClone(inputs),
      confirmed: false
    };
    
    this.stateHistory.push(snapshot);
    
    // Store inputs separately for faster access
    for (const input of inputs) {
      this.inputHistory.push({
        ...input,
        tick,
        timestamp: snapshot.timestamp
      });
    }
    
    // Maintain history size
    if (this.stateHistory.length > this.options.maxHistorySize) {
      this.stateHistory.shift();
    }
    
    // Clean old inputs
    const cutoffTime = Date.now() - 5000; // 5 seconds
    this.inputHistory = this.inputHistory.filter(
      input => input.timestamp > cutoffTime
    );
    
    this.currentTick = tick;
  }
  
  /**
   * Confirm server state and mark snapshots as authoritative
   */
  confirmServerState(serverState, serverTick, timestamp) {
    // Find the corresponding snapshot
    const snapshot = this.stateHistory.find(s => s.tick === serverTick);
    
    if (snapshot) {
      snapshot.confirmed = true;
      this.confirmedTick = serverTick;
    }
    
    // Check if rollback is needed
    const rollbackNeeded = this.checkRollbackNeeded(serverState, serverTick);
    
    if (rollbackNeeded) {
      return this.performRollback(serverState, serverTick, timestamp);
    } else {
      // Apply smooth correction if needed
      this.applySmoothCorrection(serverState, serverTick);
      return { rollbackPerformed: false, correctionApplied: true };
    }
  }
  
  /**
   * Check if rollback is necessary
   */
  checkRollbackNeeded(serverState, serverTick) {
    const currentSnapshot = this.stateHistory.find(s => s.tick === serverTick);
    
    if (!currentSnapshot) {
      // No local state for this tick, rollback needed
      return true;
    }
    
    const localState = currentSnapshot.state;
    
    // Check for significant differences
    return this.hasSignificantDifference(localState, serverState, serverTick);
  }
  
  /**
   * Check for significant state differences
   */
  hasSignificantDifference(localState, serverState, serverTick) {
    // Check players first (most important)
    if (this.hasPlayerDifferences(localState.players, serverState.players)) {
      return true;
    }
    
    // Check for portal-related differences (more sensitive)
    if (this.hasPortalDifferences(localState, serverState, serverTick)) {
      return true;
    }
    
    // Check projectiles
    if (this.hasProjectileDifferences(localState.projectiles, serverState.projectiles)) {
      return true;
    }
    
    return false;
  }
  
  /**
   * Check for player state differences
   */
  hasPlayerDifferences(localPlayers, serverPlayers) {
    if (!localPlayers || !serverPlayers) return true;
    
    for (const [playerId, serverPlayer] of Object.entries(serverPlayers)) {
      const localPlayer = localPlayers[playerId];
      
      if (!localPlayer) continue;
      
      // Check position differences
      if (serverPlayer.position && localPlayer.position) {
        const distance = Math.sqrt(
          Math.pow(serverPlayer.position.x - localPlayer.position.x, 2) +
          Math.pow(serverPlayer.position.y - localPlayer.position.y, 2)
        );
        
        if (distance > this.options.rollbackThreshold) {
          return true;
        }
      }
      
      // Check critical state differences
      if (serverPlayer.health !== localPlayer.health ||
          serverPlayer.ammo !== localPlayer.ammo ||
          Math.abs(serverPlayer.rotation - localPlayer.rotation) > 0.2) {
        return true;
      }
    }
    
    return false;
  }
  
  /**
   * Check for portal-related differences
   */
  hasPortalDifferences(localState, serverState, serverTick) {
    // Check if any recent portal transitions occurred
    const recentTransitions = Array.from(this.portalTransitions.values())
      .filter(transition => serverTick - transition.tick < 10); // Within 10 ticks
    
    if (recentTransitions.length === 0) return false;
    
    // For portal transitions, use more sensitive threshold
    const portalPlayers = recentTransitions.map(t => t.playerId);
    
    for (const playerId of portalPlayers) {
      const localPlayer = localState.players?.[playerId];
      const serverPlayer = serverState.players?.[playerId];
      
      if (!localPlayer || !serverPlayer) continue;
      
      if (localPlayer.position && serverPlayer.position) {
        const distance = Math.sqrt(
          Math.pow(serverPlayer.position.x - localPlayer.position.x, 2) +
          Math.pow(serverPlayer.position.y - localPlayer.position.y, 2)
        );
        
        if (distance > this.options.portalRollbackThreshold) {
          return true;
        }
      }
    }
    
    return false;
  }
  
  /**
   * Check for projectile differences
   */
  hasProjectileDifferences(localProjectiles, serverProjectiles) {
    if (!localProjectiles || !serverProjectiles) return false;
    
    // Check if server has projectiles that client doesn't
    for (const [projectileId, serverProjectile] of Object.entries(serverProjectiles)) {
      const localProjectile = localProjectiles[projectileId];
      
      if (!localProjectile && !serverProjectile.predicted) {
        // Server has a real projectile that client doesn't know about
        return true;
      }
    }
    
    return false;
  }
  
  /**
   * Perform rollback to server state and replay inputs
   */
  performRollback(serverState, serverTick, timestamp) {
    this.rollbackStats.totalRollbacks++;
    
    const rollbackTicks = this.currentTick - serverTick;
    this.rollbackStats.rollbackDistance += rollbackTicks;
    this.rollbackStats.averageRollbackTicks = 
      this.rollbackStats.rollbackDistance / this.rollbackStats.totalRollbacks;
    
    // Limit rollback distance
    if (rollbackTicks > this.options.maxRollbackTicks) {
      console.warn(`Rollback distance too large (${rollbackTicks} ticks), performing partial rollback`);
      return this.performPartialRollback(serverState, serverTick, timestamp);
    }
    
    console.log(`Performing rollback: ${rollbackTicks} ticks`);
    
    // Start from server state
    let currentState = this.deepClone(serverState);
    
    // Find inputs that need to be replayed
    const replayInputs = this.getInputsForReplay(serverTick, this.currentTick);
    
    // Replay inputs in chronological order
    const replayedStates = [currentState];
    
    for (const input of replayInputs) {
      currentState = this.replayInput(currentState, input);
      replayedStates.push(this.deepClone(currentState));
    }
    
    // Update state history with corrected states
    this.updateStateHistoryAfterRollback(serverState, serverTick, replayedStates, replayInputs);
    
    // Record rollback for analysis
    this.recordRollback(serverTick, rollbackTicks, replayInputs.length, timestamp);
    
    this.emit('rollbackPerformed', {
      serverTick,
      rollbackTicks,
      replayedInputs: replayInputs.length,
      finalState: currentState
    });
    
    return {
      rollbackPerformed: true,
      rollbackTicks,
      replayedInputs: replayInputs.length,
      correctedState: currentState
    };
  }
  
  /**
   * Perform partial rollback when distance is too large
   */
  performPartialRollback(serverState, serverTick, timestamp) {
    console.log('Performing partial rollback - snapping to server state');
    
    // Find the most recent snapshot and snap it to server state
    const recentSnapshot = this.stateHistory[this.stateHistory.length - 1];
    
    if (recentSnapshot) {
      // Apply server state with smoothing
      this.startSmoothCorrection(recentSnapshot.state, serverState);
      
      // Update the snapshot
      recentSnapshot.state = this.deepClone(serverState);
      recentSnapshot.confirmed = true;
    }
    
    this.confirmedTick = serverTick;
    
    return {
      rollbackPerformed: true,
      partialRollback: true,
      smoothingApplied: true
    };
  }
  
  /**
   * Get inputs that need to be replayed
   */
  getInputsForReplay(fromTick, toTick) {
    return this.inputHistory
      .filter(input => input.tick > fromTick && input.tick <= toTick)
      .sort((a, b) => a.tick - b.tick);
  }
  
  /**
   * Replay a single input on the state
   */
  replayInput(state, input) {
    const newState = this.deepClone(state);
    
    // Apply the input to the state
    if (input.type === 'move') {
      this.replayMovementInput(newState, input);
    } else if (input.type === 'shoot') {
      this.replayShootingInput(newState, input);
    } else if (input.type === 'portal') {
      this.replayPortalInput(newState, input);
    }
    
    return newState;
  }
  
  /**
   * Replay movement input
   */
  replayMovementInput(state, input) {
    const player = state.players?.[input.playerId];
    if (!player) return;
    
    if (input.data.position) {
      player.position = { ...input.data.position };
    }
    
    if (input.data.velocity) {
      player.velocity = { ...input.data.velocity };
    }
    
    if (input.data.rotation !== undefined) {
      player.rotation = input.data.rotation;
    }
  }
  
  /**
   * Replay shooting input
   */
  replayShootingInput(state, input) {
    const player = state.players?.[input.playerId];
    if (!player || !input.data.projectileVelocity) return;
    
    // Create projectile
    const projectileId = `replay_${input.tick}_${input.playerId}`;
    const projectile = {
      id: projectileId,
      playerId: input.playerId,
      position: { ...player.position },
      velocity: { ...input.data.projectileVelocity },
      damage: player.weaponDamage || 25,
      radius: 3,
      lifeTime: 3000,
      createdAt: input.timestamp
    };
    
    if (!state.projectiles) {
      state.projectiles = {};
    }
    
    state.projectiles[projectileId] = projectile;
    
    // Update ammo
    if (player.ammo > 0) {
      player.ammo--;
    }
  }
  
  /**
   * Replay portal input
   */
  replayPortalInput(state, input) {
    const player = state.players?.[input.playerId];
    const portal = state.portals?.[input.data.portalId];
    
    if (!player || !portal) return;
    
    // Apply portal transition
    if (portal.destination) {
      player.position = { ...portal.destination };
      player.velocity = { x: 0, y: 0 };
    }
    
    // Track portal transition for future rollback sensitivity
    this.portalTransitions.set(input.playerId, {
      tick: input.tick,
      portalId: input.data.portalId,
      playerId: input.playerId,
      timestamp: input.timestamp
    });
  }
  
  /**
   * Update state history after rollback
   */
  updateStateHistoryAfterRollback(serverState, serverTick, replayedStates, replayInputs) {
    // Find the rollback point in history
    const rollbackIndex = this.stateHistory.findIndex(s => s.tick === serverTick);
    
    if (rollbackIndex === -1) return;
    
    // Replace states from rollback point onward
    this.stateHistory.splice(rollbackIndex);
    
    // Add corrected states
    let tick = serverTick;
    for (let i = 0; i < replayedStates.length; i++) {
      const snapshot = {
        tick,
        timestamp: Date.now(),
        state: replayedStates[i],
        inputs: i > 0 ? [replayInputs[i - 1]] : [],
        confirmed: i === 0 // First state is confirmed server state
      };
      
      this.stateHistory.push(snapshot);
      tick++;
    }
  }
  
  /**
   * Apply smooth correction for minor differences
   */
  applySmoothCorrection(serverState, serverTick) {
    if (!this.options.enableSmoothing) return;
    
    const currentSnapshot = this.stateHistory.find(s => s.tick === serverTick);
    if (!currentSnapshot) return;
    
    const localState = currentSnapshot.state;
    
    // Check if smooth correction is beneficial
    if (this.shouldApplySmoothCorrection(localState, serverState)) {
      this.startSmoothCorrection(localState, serverState);
      this.rollbackStats.successfulCorrections++;
    }
  }
  
  /**
   * Check if smooth correction should be applied
   */
  shouldApplySmoothCorrection(localState, serverState) {
    // Only apply for small differences
    for (const [playerId, serverPlayer] of Object.entries(serverState.players || {})) {
      const localPlayer = localState.players?.[playerId];
      
      if (localPlayer && serverPlayer.position && localPlayer.position) {
        const distance = Math.sqrt(
          Math.pow(serverPlayer.position.x - localPlayer.position.x, 2) +
          Math.pow(serverPlayer.position.y - localPlayer.position.y, 2)
        );
        
        if (distance > 5 && distance <= this.options.rollbackThreshold) {
          return true; // Small but noticeable difference
        }
      }
    }
    
    return false;
  }
  
  /**
   * Start smooth correction animation
   */
  startSmoothCorrection(fromState, toState) {
    this.smoothingActive = true;
    this.smoothingStart = Date.now();
    this.smoothingFrom = this.deepClone(fromState);
    this.smoothingTo = this.deepClone(toState);
    
    this.emit('smoothCorrectionStarted', {
      duration: this.options.smoothingDuration,
      fromState,
      toState
    });
  }
  
  /**
   * Update smooth correction (call from render loop)
   */
  updateSmoothCorrection() {
    if (!this.smoothingActive) return null;
    
    const elapsed = Date.now() - this.smoothingStart;
    const progress = Math.min(elapsed / this.options.smoothingDuration, 1.0);
    
    // Easing function (ease-out)
    const easedProgress = 1 - Math.pow(1 - progress, 3);
    
    const interpolatedState = this.interpolateStates(
      this.smoothingFrom,
      this.smoothingTo,
      easedProgress
    );
    
    if (progress >= 1.0) {
      this.smoothingActive = false;
      this.emit('smoothCorrectionCompleted');
      return this.smoothingTo;
    }
    
    return interpolatedState;
  }
  
  /**
   * Interpolate between two states
   */
  interpolateStates(fromState, toState, progress) {
    const interpolated = this.deepClone(fromState);
    
    // Interpolate players
    for (const [playerId, toPlayer] of Object.entries(toState.players || {})) {
      const fromPlayer = fromState.players?.[playerId];
      
      if (fromPlayer && interpolated.players?.[playerId]) {
        const player = interpolated.players[playerId];
        
        // Interpolate position
        if (toPlayer.position && fromPlayer.position) {
          player.position.x = fromPlayer.position.x + 
            (toPlayer.position.x - fromPlayer.position.x) * progress;
          player.position.y = fromPlayer.position.y + 
            (toPlayer.position.y - fromPlayer.position.y) * progress;
        }
        
        // Interpolate rotation
        if (toPlayer.rotation !== undefined && fromPlayer.rotation !== undefined) {
          let rotDiff = toPlayer.rotation - fromPlayer.rotation;
          
          // Handle rotation wrapping
          if (rotDiff > Math.PI) rotDiff -= Math.PI * 2;
          if (rotDiff < -Math.PI) rotDiff += Math.PI * 2;
          
          player.rotation = fromPlayer.rotation + rotDiff * progress;
        }
      }
    }
    
    return interpolated;
  }
  
  /**
   * Record rollback for analysis
   */
  recordRollback(serverTick, rollbackTicks, replayedInputs, timestamp) {
    const rollbackRecord = {
      timestamp,
      serverTick,
      rollbackTicks,
      replayedInputs,
      reason: rollbackTicks > 10 ? 'large_difference' : 'minor_correction'
    };
    
    this.rollbackHistory.push(rollbackRecord);
    
    // Keep only recent rollback history
    const cutoffTime = timestamp - 60000; // 1 minute
    this.rollbackHistory = this.rollbackHistory.filter(
      record => record.timestamp > cutoffTime
    );
  }
  
  /**
   * Handle portal transition
   */
  handlePortalTransition(playerId, portalId, tick, timestamp) {
    this.rollbackStats.portalRollbacks++;
    
    this.portalTransitions.set(playerId, {
      tick,
      portalId,
      playerId,
      timestamp
    });
    
    // Store portal state for sensitive rollback checking
    this.portalStates.set(`${playerId}_${tick}`, {
      portalId,
      timestamp,
      tick
    });
    
    this.emit('portalTransitionTracked', {
      playerId,
      portalId,
      tick,
      timestamp
    });
  }
  
  /**
   * Get rollback statistics
   */
  getRollbackStats() {
    return {
      ...this.rollbackStats,
      historySize: this.stateHistory.length,
      inputHistorySize: this.inputHistory.length,
      rollbackHistorySize: this.rollbackHistory.length,
      currentTick: this.currentTick,
      confirmedTick: this.confirmedTick,
      pendingTicks: this.currentTick - this.confirmedTick,
      smoothingActive: this.smoothingActive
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
   * Clear history and reset
   */
  reset() {
    this.stateHistory = [];
    this.inputHistory = [];
    this.rollbackHistory = [];
    this.portalTransitions.clear();
    this.portalStates.clear();
    this.currentTick = 0;
    this.confirmedTick = 0;
    this.smoothingActive = false;
  }
}

export default RollbackManager;