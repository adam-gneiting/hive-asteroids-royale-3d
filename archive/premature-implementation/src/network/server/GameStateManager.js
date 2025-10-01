import EventEmitter from 'events';
import { validatePosition, validateAction } from '../validation/Validators.js';
import { createHash } from 'crypto';

/**
 * Authoritative GameStateManager
 * Maintains server-side truth for all game state
 * Validates all client actions before applying changes
 */
export class GameStateManager extends EventEmitter {
  constructor(tickRate = 60) {
    super();
    this.tickRate = tickRate;
    this.tickInterval = 1000 / tickRate;
    this.currentTick = 0;
    this.lastUpdate = Date.now();
    
    // Game state storage
    this.gameState = {
      players: new Map(),
      asteroids: new Map(),
      projectiles: new Map(),
      portals: new Map(),
      powerups: new Map(),
      dimensions: new Map()
    };
    
    // State history for rollback
    this.stateHistory = [];
    this.maxHistorySize = 300; // 5 seconds at 60 FPS
    
    // Validation metrics
    this.validationStats = {
      totalActions: 0,
      rejectedActions: 0,
      suspiciousActions: 0
    };
    
    this.isRunning = false;
    this.gameLoop = null;
  }
  
  /**
   * Start the authoritative game loop
   */
  start() {
    if (this.isRunning) return;
    
    this.isRunning = true;
    this.lastUpdate = Date.now();
    
    this.gameLoop = setInterval(() => {
      this.tick();
    }, this.tickInterval);
    
    console.log(`GameStateManager started with ${this.tickRate} tick rate`);
  }
  
  /**
   * Stop the game loop
   */
  stop() {
    if (!this.isRunning) return;
    
    this.isRunning = false;
    if (this.gameLoop) {
      clearInterval(this.gameLoop);
      this.gameLoop = null;
    }
    
    console.log('GameStateManager stopped');
  }
  
  /**
   * Main game tick - process all updates
   */
  tick() {
    const now = Date.now();
    const deltaTime = now - this.lastUpdate;
    this.lastUpdate = now;
    this.currentTick++;
    
    // Update all game objects
    this.updatePlayers(deltaTime);
    this.updateAsteroids(deltaTime);
    this.updateProjectiles(deltaTime);
    this.updatePortals(deltaTime);
    this.updatePowerups(deltaTime);
    
    // Store state snapshot for rollback
    this.storeStateSnapshot();
    
    // Emit state update for networking
    this.emit('stateUpdate', {
      tick: this.currentTick,
      timestamp: now,
      state: this.getGameState()
    });
  }
  
  /**
   * Process validated player action
   */
  processPlayerAction(playerId, action, clientTick) {
    this.validationStats.totalActions++;
    
    const player = this.gameState.players.get(playerId);
    if (!player) {
      this.validationStats.rejectedActions++;
      return { success: false, reason: 'Player not found' };
    }
    
    // Validate action timing
    const tickDifference = Math.abs(this.currentTick - clientTick);
    if (tickDifference > 10) { // Allow 10 ticks of lag compensation
      this.validationStats.rejectedActions++;
      return { success: false, reason: 'Action too old or from future' };
    }
    
    // Validate action based on type
    const validationResult = this.validateAction(player, action);
    if (!validationResult.valid) {
      this.validationStats.rejectedActions++;
      if (validationResult.suspicious) {
        this.validationStats.suspiciousActions++;
        this.emit('suspiciousActivity', {
          playerId,
          action,
          reason: validationResult.reason,
          severity: validationResult.severity
        });
      }
      return { success: false, reason: validationResult.reason };
    }
    
    // Apply the action
    this.applyPlayerAction(player, action);
    
    return { success: true, tick: this.currentTick };
  }
  
  /**
   * Validate player action against game rules
   */
  validateAction(player, action) {
    switch (action.type) {
      case 'move':
        return this.validateMovement(player, action);
      case 'shoot':
        return this.validateShooting(player, action);
      case 'portal':
        return this.validatePortalUsage(player, action);
      case 'pickup':
        return this.validatePickup(player, action);
      default:
        return { valid: false, reason: 'Unknown action type' };
    }
  }
  
  /**
   * Validate player movement
   */
  validateMovement(player, action) {
    const { position, velocity } = action.data;
    const deltaTime = action.deltaTime || this.tickInterval;
    
    // Check maximum speed
    const speed = Math.sqrt(velocity.x * velocity.x + velocity.y * velocity.y);
    if (speed > player.maxSpeed * 1.1) { // Allow 10% tolerance
      return {
        valid: false,
        suspicious: true,
        reason: 'Speed too high',
        severity: 'medium'
      };
    }
    
    // Check position delta
    const expectedPosition = {
      x: player.position.x + velocity.x * deltaTime,
      y: player.position.y + velocity.y * deltaTime
    };
    
    const positionDelta = Math.sqrt(
      Math.pow(position.x - expectedPosition.x, 2) +
      Math.pow(position.y - expectedPosition.y, 2)
    );
    
    if (positionDelta > player.maxSpeed * deltaTime * 1.5) {
      return {
        valid: false,
        suspicious: true,
        reason: 'Position delta too large',
        severity: 'high'
      };
    }
    
    // Check bounds
    if (!this.isPositionInBounds(position)) {
      return { valid: false, reason: 'Position out of bounds' };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate shooting action
   */
  validateShooting(player, action) {
    const now = Date.now();
    
    // Check fire rate
    if (now - player.lastShot < player.fireRate) {
      return {
        valid: false,
        suspicious: now - player.lastShot < player.fireRate * 0.5,
        reason: 'Fire rate exceeded',
        severity: 'low'
      };
    }
    
    // Check ammo
    if (player.ammo <= 0) {
      return { valid: false, reason: 'No ammo' };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate portal usage
   */
  validatePortalUsage(player, action) {
    const { portalId } = action.data;
    const portal = this.gameState.portals.get(portalId);
    
    if (!portal) {
      return { valid: false, reason: 'Portal not found' };
    }
    
    if (!portal.active) {
      return { valid: false, reason: 'Portal not active' };
    }
    
    // Check distance to portal
    const distance = Math.sqrt(
      Math.pow(player.position.x - portal.position.x, 2) +
      Math.pow(player.position.y - portal.position.y, 2)
    );
    
    if (distance > portal.radius * 1.2) {
      return {
        valid: false,
        suspicious: true,
        reason: 'Too far from portal',
        severity: 'medium'
      };
    }
    
    // Check portal cooldown
    if (Date.now() - player.lastPortalUse < 1000) {
      return { valid: false, reason: 'Portal cooldown active' };
    }
    
    return { valid: true };
  }
  
  /**
   * Validate pickup action
   */
  validatePickup(player, action) {
    const { itemId } = action.data;
    const item = this.gameState.powerups.get(itemId);
    
    if (!item) {
      return { valid: false, reason: 'Item not found' };
    }
    
    // Check distance to item
    const distance = Math.sqrt(
      Math.pow(player.position.x - item.position.x, 2) +
      Math.pow(player.position.y - item.position.y, 2)
    );
    
    if (distance > item.pickupRadius * 1.2) {
      return {
        valid: false,
        suspicious: true,
        reason: 'Too far from item',
        severity: 'low'
      };
    }
    
    return { valid: true };
  }
  
  /**
   * Apply validated action to game state
   */
  applyPlayerAction(player, action) {
    switch (action.type) {
      case 'move':
        player.position = action.data.position;
        player.velocity = action.data.velocity;
        player.rotation = action.data.rotation;
        break;
        
      case 'shoot':
        this.createProjectile(player, action.data);
        player.lastShot = Date.now();
        player.ammo--;
        break;
        
      case 'portal':
        this.handlePortalTransition(player, action.data);
        player.lastPortalUse = Date.now();
        break;
        
      case 'pickup':
        this.handleItemPickup(player, action.data);
        break;
    }
    
    player.lastUpdate = Date.now();
  }
  
  /**
   * Create projectile from player action
   */
  createProjectile(player, data) {
    const projectileId = this.generateId();
    const projectile = {
      id: projectileId,
      playerId: player.id,
      position: { ...player.position },
      velocity: data.velocity,
      damage: player.weaponDamage,
      lifeTime: 3000,
      createdAt: Date.now()
    };
    
    this.gameState.projectiles.set(projectileId, projectile);
  }
  
  /**
   * Handle portal transition
   */
  handlePortalTransition(player, data) {
    const portal = this.gameState.portals.get(data.portalId);
    if (!portal) return;
    
    // Move player to destination
    if (portal.destination) {
      player.position = { ...portal.destination };
      player.dimension = portal.targetDimension || player.dimension;
    }
    
    this.emit('portalTransition', {
      playerId: player.id,
      portalId: data.portalId,
      newPosition: player.position,
      newDimension: player.dimension
    });
  }
  
  /**
   * Handle item pickup
   */
  handleItemPickup(player, data) {
    const item = this.gameState.powerups.get(data.itemId);
    if (!item) return;
    
    // Apply item effect
    this.applyItemEffect(player, item);
    
    // Remove item from game
    this.gameState.powerups.delete(data.itemId);
    
    this.emit('itemPickup', {
      playerId: player.id,
      itemId: data.itemId,
      itemType: item.type
    });
  }
  
  /**
   * Apply item effect to player
   */
  applyItemEffect(player, item) {
    switch (item.type) {
      case 'health':
        player.health = Math.min(player.maxHealth, player.health + item.value);
        break;
      case 'ammo':
        player.ammo = Math.min(player.maxAmmo, player.ammo + item.value);
        break;
      case 'speed':
        player.maxSpeed *= item.multiplier;
        player.speedBoostEnd = Date.now() + item.duration;
        break;
    }
  }
  
  /**
   * Update all players
   */
  updatePlayers(deltaTime) {
    for (const [playerId, player] of this.gameState.players) {
      // Remove expired speed boosts
      if (player.speedBoostEnd && Date.now() > player.speedBoostEnd) {
        player.maxSpeed = player.baseSpeed;
        player.speedBoostEnd = null;
      }
      
      // Check for inactive players
      if (Date.now() - player.lastUpdate > 5000) {
        this.emit('playerInactive', { playerId, lastUpdate: player.lastUpdate });
      }
    }
  }
  
  /**
   * Update asteroids
   */
  updateAsteroids(deltaTime) {
    for (const [asteroidId, asteroid] of this.gameState.asteroids) {
      asteroid.position.x += asteroid.velocity.x * deltaTime;
      asteroid.position.y += asteroid.velocity.y * deltaTime;
      asteroid.rotation += asteroid.angularVelocity * deltaTime;
      
      // Wrap around screen bounds
      this.wrapPosition(asteroid.position);
    }
  }
  
  /**
   * Update projectiles
   */
  updateProjectiles(deltaTime) {
    const now = Date.now();
    const projectilesToRemove = [];
    
    for (const [projectileId, projectile] of this.gameState.projectiles) {
      // Check lifetime
      if (now - projectile.createdAt > projectile.lifeTime) {
        projectilesToRemove.push(projectileId);
        continue;
      }
      
      // Update position
      projectile.position.x += projectile.velocity.x * deltaTime;
      projectile.position.y += projectile.velocity.y * deltaTime;
      
      // Check collisions
      this.checkProjectileCollisions(projectile);
    }
    
    // Remove expired projectiles
    projectilesToRemove.forEach(id => {
      this.gameState.projectiles.delete(id);
    });
  }
  
  /**
   * Update portals
   */
  updatePortals(deltaTime) {
    for (const [portalId, portal] of this.gameState.portals) {
      if (portal.animationPhase !== undefined) {
        portal.animationPhase += deltaTime * 0.01;
      }
    }
  }
  
  /**
   * Update powerups
   */
  updatePowerups(deltaTime) {
    const now = Date.now();
    const itemsToRemove = [];
    
    for (const [itemId, item] of this.gameState.powerups) {
      if (item.expiresAt && now > item.expiresAt) {
        itemsToRemove.push(itemId);
      }
    }
    
    itemsToRemove.forEach(id => {
      this.gameState.powerups.delete(id);
    });
  }
  
  /**
   * Check projectile collisions
   */
  checkProjectileCollisions(projectile) {
    // Check player collisions
    for (const [playerId, player] of this.gameState.players) {
      if (playerId === projectile.playerId) continue;
      
      const distance = Math.sqrt(
        Math.pow(projectile.position.x - player.position.x, 2) +
        Math.pow(projectile.position.y - player.position.y, 2)
      );
      
      if (distance < player.radius + projectile.radius) {
        this.handlePlayerHit(player, projectile);
        this.gameState.projectiles.delete(projectile.id);
        return;
      }
    }
    
    // Check asteroid collisions
    for (const [asteroidId, asteroid] of this.gameState.asteroids) {
      const distance = Math.sqrt(
        Math.pow(projectile.position.x - asteroid.position.x, 2) +
        Math.pow(projectile.position.y - asteroid.position.y, 2)
      );
      
      if (distance < asteroid.radius + projectile.radius) {
        this.handleAsteroidHit(asteroid, projectile);
        this.gameState.projectiles.delete(projectile.id);
        return;
      }
    }
  }
  
  /**
   * Handle player hit by projectile
   */
  handlePlayerHit(player, projectile) {
    player.health -= projectile.damage;
    
    if (player.health <= 0) {
      this.handlePlayerDeath(player, projectile.playerId);
    }
    
    this.emit('playerHit', {
      playerId: player.id,
      attackerId: projectile.playerId,
      damage: projectile.damage,
      health: player.health
    });
  }
  
  /**
   * Handle asteroid hit by projectile
   */
  handleAsteroidHit(asteroid, projectile) {
    asteroid.health -= projectile.damage;
    
    if (asteroid.health <= 0) {
      this.destroyAsteroid(asteroid.id, projectile.playerId);
    }
    
    this.emit('asteroidHit', {
      asteroidId: asteroid.id,
      attackerId: projectile.playerId,
      damage: projectile.damage,
      health: asteroid.health
    });
  }
  
  /**
   * Handle player death
   */
  handlePlayerDeath(player, killerId) {
    // Respawn player
    player.health = player.maxHealth;
    player.position = this.getRandomSpawnPosition();
    player.velocity = { x: 0, y: 0 };
    
    this.emit('playerDeath', {
      playerId: player.id,
      killerId,
      respawnPosition: player.position
    });
  }
  
  /**
   * Destroy asteroid and create fragments
   */
  destroyAsteroid(asteroidId, attackerId) {
    const asteroid = this.gameState.asteroids.get(asteroidId);
    if (!asteroid) return;
    
    // Create smaller asteroids if large enough
    if (asteroid.size > 1) {
      this.createAsteroidFragments(asteroid);
    }
    
    // Remove original asteroid
    this.gameState.asteroids.delete(asteroidId);
    
    this.emit('asteroidDestroyed', {
      asteroidId,
      attackerId,
      position: asteroid.position,
      size: asteroid.size
    });
  }
  
  /**
   * Create asteroid fragments
   */
  createAsteroidFragments(asteroid) {
    const fragmentCount = 2 + Math.floor(Math.random() * 2);
    
    for (let i = 0; i < fragmentCount; i++) {
      const fragmentId = this.generateId();
      const angle = (Math.PI * 2 * i) / fragmentCount + Math.random() * 0.5;
      
      const fragment = {
        id: fragmentId,
        position: {
          x: asteroid.position.x + Math.cos(angle) * 20,
          y: asteroid.position.y + Math.sin(angle) * 20
        },
        velocity: {
          x: Math.cos(angle) * (50 + Math.random() * 50),
          y: Math.sin(angle) * (50 + Math.random() * 50)
        },
        size: asteroid.size - 1,
        radius: asteroid.radius * 0.6,
        health: asteroid.health * 0.5,
        angularVelocity: (Math.random() - 0.5) * 0.01
      };
      
      this.gameState.asteroids.set(fragmentId, fragment);
    }
  }
  
  /**
   * Store state snapshot for rollback
   */
  storeStateSnapshot() {
    const snapshot = {
      tick: this.currentTick,
      timestamp: Date.now(),
      state: this.serializeGameState()
    };
    
    this.stateHistory.push(snapshot);
    
    // Keep only recent history
    if (this.stateHistory.length > this.maxHistorySize) {
      this.stateHistory.shift();
    }
  }
  
  /**
   * Rollback to specific tick
   */
  rollbackToTick(targetTick) {
    const snapshot = this.stateHistory.find(s => s.tick === targetTick);
    if (!snapshot) {
      console.warn(`No snapshot found for tick ${targetTick}`);
      return false;
    }
    
    this.gameState = this.deserializeGameState(snapshot.state);
    this.currentTick = targetTick;
    
    this.emit('rollback', {
      targetTick,
      currentTick: this.currentTick
    });
    
    return true;
  }
  
  /**
   * Add player to game
   */
  addPlayer(playerId, playerData) {
    const player = {
      id: playerId,
      position: playerData.position || this.getRandomSpawnPosition(),
      velocity: { x: 0, y: 0 },
      rotation: 0,
      health: 100,
      maxHealth: 100,
      ammo: 50,
      maxAmmo: 100,
      maxSpeed: 200,
      baseSpeed: 200,
      radius: 15,
      weaponDamage: 25,
      fireRate: 200,
      lastShot: 0,
      lastUpdate: Date.now(),
      lastPortalUse: 0,
      dimension: 'main',
      speedBoostEnd: null,
      ...playerData
    };
    
    this.gameState.players.set(playerId, player);
    
    this.emit('playerAdded', { playerId, player });
    
    console.log(`Player ${playerId} added to game`);
  }
  
  /**
   * Remove player from game
   */
  removePlayer(playerId) {
    const player = this.gameState.players.get(playerId);
    if (!player) return;
    
    this.gameState.players.delete(playerId);
    
    this.emit('playerRemoved', { playerId, player });
    
    console.log(`Player ${playerId} removed from game`);
  }
  
  /**
   * Get current game state
   */
  getGameState() {
    return {
      tick: this.currentTick,
      timestamp: Date.now(),
      players: Object.fromEntries(this.gameState.players),
      asteroids: Object.fromEntries(this.gameState.asteroids),
      projectiles: Object.fromEntries(this.gameState.projectiles),
      portals: Object.fromEntries(this.gameState.portals),
      powerups: Object.fromEntries(this.gameState.powerups)
    };
  }
  
  /**
   * Get player state
   */
  getPlayerState(playerId) {
    return this.gameState.players.get(playerId);
  }
  
  /**
   * Get validation statistics
   */
  getValidationStats() {
    return {
      ...this.validationStats,
      rejectionRate: this.validationStats.rejectedActions / this.validationStats.totalActions,
      suspicionRate: this.validationStats.suspiciousActions / this.validationStats.totalActions
    };
  }
  
  /**
   * Serialize game state for storage
   */
  serializeGameState() {
    return JSON.stringify({
      players: Array.from(this.gameState.players.entries()),
      asteroids: Array.from(this.gameState.asteroids.entries()),
      projectiles: Array.from(this.gameState.projectiles.entries()),
      portals: Array.from(this.gameState.portals.entries()),
      powerups: Array.from(this.gameState.powerups.entries())
    });
  }
  
  /**
   * Deserialize game state from storage
   */
  deserializeGameState(serializedState) {
    const data = JSON.parse(serializedState);
    
    return {
      players: new Map(data.players),
      asteroids: new Map(data.asteroids),
      projectiles: new Map(data.projectiles),
      portals: new Map(data.portals),
      powerups: new Map(data.powerups)
    };
  }
  
  /**
   * Utility methods
   */
  
  generateId() {
    return `${Date.now()}-${Math.random().toString(36).substr(2, 9)}`;
  }
  
  getRandomSpawnPosition() {
    return {
      x: Math.random() * 1920,
      y: Math.random() * 1080
    };
  }
  
  isPositionInBounds(position) {
    return position.x >= 0 && position.x <= 1920 &&
           position.y >= 0 && position.y <= 1080;
  }
  
  wrapPosition(position) {
    if (position.x < 0) position.x = 1920;
    if (position.x > 1920) position.x = 0;
    if (position.y < 0) position.y = 1080;
    if (position.y > 1080) position.y = 0;
  }
  
  /**
   * Create secure state hash for verification
   */
  createStateHash() {
    const stateString = this.serializeGameState();
    return createHash('sha256').update(stateString).digest('hex');
  }
}

export default GameStateManager;