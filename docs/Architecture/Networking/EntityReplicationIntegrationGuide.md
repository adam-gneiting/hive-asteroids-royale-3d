# Entity Replication Integration Guide

## Overview

This guide provides implementation guidance for integrating the networked entity replication system with existing game systems in Asteroids Royale 3D.

## System Integration Points

```
┌────────────────────────────────────────────────────────────────────┐
│                 ENTITY REPLICATION INTEGRATION                     │
└────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                         GAME SYSTEMS                                │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│   ┌──────────────┐      ┌──────────────┐      ┌──────────────┐    │
│   │   Physics    │◄────►│   Network    │◄────►│   Rendering  │    │
│   │   Engine     │      │   Entities   │      │   System     │    │
│   └──────────────┘      └──────┬───────┘      └──────────────┘    │
│                                │                                    │
│   ┌──────────────┐      ┌──────▼───────┐      ┌──────────────┐    │
│   │    Combat    │◄────►│   Network    │◄────►│     AI       │    │
│   │   System     │      │   Messages   │      │   System     │    │
│   └──────────────┘      └──────┬───────┘      └──────────────┘    │
│                                │                                    │
│   ┌──────────────┐      ┌──────▼───────┐      ┌──────────────┐    │
│   │   Spawning   │◄────►│   Object     │◄────►│   Memory     │    │
│   │   System     │      │   Pooling    │      │   Manager    │    │
│   └──────────────┘      └──────────────┘      └──────────────┘    │
│                                                                     │
└─────────────────────────────────────────────────────────────────────┘
```

## 1. Physics Engine Integration

### Server-Side Physics

**File**: `src/Physics/ServerPhysicsEngine.ts`

```typescript
import { INetworkedEntity } from '../Network/Entities';
import { ServerEntityManager } from '../Network/ServerEntityManager';

class ServerPhysicsEngine {
  private entityManager: ServerEntityManager;
  private physicsWorld: PhysicsWorld;

  /**
   * Register networked entity in physics simulation
   */
  registerNetworkedEntity(entity: INetworkedEntity): void {
    // Create physics body
    const physicsBody = this.physicsWorld.createBody({
      position: entity.transform.position,
      velocity: entity.physics.velocity,
      mass: this.calculateMass(entity),
      collisionLayer: this.getCollisionLayer(entity.entityType)
    });

    // Store bidirectional mapping
    this.entityToBody.set(entity.networkId, physicsBody);
    this.bodyToEntity.set(physicsBody.id, entity.networkId);

    // Register collision callbacks
    physicsBody.onCollision = (otherBody) => {
      this.handleCollision(entity, otherBody);
    };
  }

  /**
   * Simulate physics step (60 Hz server tick)
   */
  update(deltaTime: number): void {
    // Step physics simulation
    this.physicsWorld.step(deltaTime);

    // Sync physics state back to networked entities
    for (const [networkId, body] of this.entityToBody) {
      const entity = this.entityManager.getEntity(networkId);
      if (entity) {
        // Update entity transform from physics
        entity.transform.position.copy(body.position);
        entity.transform.rotation.copy(body.rotation);
        entity.physics.velocity.copy(body.velocity);
        entity.physics.angularVelocity.copy(body.angularVelocity);

        // Mark as dirty for network update
        this.entityManager.markDirty(networkId);
      }
    }
  }

  /**
   * Handle collision between entities
   */
  private handleCollision(
    entityA: INetworkedEntity,
    bodyB: PhysicsBody
  ): void {
    const entityBNetworkId = this.bodyToEntity.get(bodyB.id);
    if (!entityBNetworkId) return;

    const entityB = this.entityManager.getEntity(entityBNetworkId);
    if (!entityB) return;

    // Server validates and processes collision
    this.entityManager.handleCollision(entityA, entityB);
  }
}
```

### Client-Side Physics (Prediction)

**File**: `src/Physics/ClientPhysicsEngine.ts`

```typescript
class ClientPhysicsEngine {
  private entityManager: ClientEntityManager;
  private predictionEnabled: boolean = true;

  /**
   * Run predicted physics simulation
   */
  updatePredicted(deltaTime: number): void {
    if (!this.predictionEnabled) return;

    // Only predict entities we have authority over
    for (const entity of this.entityManager.getPredictedEntities()) {
      this.simulateEntityPhysics(entity, deltaTime);
    }
  }

  /**
   * Simulate entity physics locally
   */
  private simulateEntityPhysics(
    entity: INetworkedEntity,
    deltaTime: number
  ): void {
    // Apply velocity
    entity.transform.position.add(
      entity.physics.velocity.multiplyScalar(deltaTime)
    );

    // Apply angular velocity
    const deltaRotation = Quaternion.fromAngularVelocity(
      entity.physics.angularVelocity,
      deltaTime
    );
    entity.transform.rotation.multiply(deltaRotation);

    // Damping for realism
    entity.physics.velocity.multiplyScalar(0.99);
    entity.physics.angularVelocity.multiplyScalar(0.99);
  }

  /**
   * Reconcile predicted physics with server update
   */
  reconcileWithServer(
    entity: INetworkedEntity,
    serverState: EntityDeltaUpdate
  ): void {
    // Calculate prediction error
    const positionError = Vector3.distance(
      entity.transform.position,
      serverState.position
    );

    if (positionError > 5.0) {
      // Large error: snap to server position
      entity.transform.position.copy(serverState.position);
      entity.physics.velocity.copy(serverState.velocity);
    } else if (positionError > 0.5) {
      // Medium error: smooth correction over time
      entity.transform.position.lerp(serverState.position, 0.3);
      entity.physics.velocity.lerp(serverState.velocity, 0.5);
    }
    // Small error (<0.5m): ignore to avoid jitter
  }
}
```

## 2. Rendering System Integration

### Entity Renderer

**File**: `src/Rendering/NetworkEntityRenderer.ts`

```typescript
class NetworkEntityRenderer {
  private entityManager: ClientEntityManager;
  private sceneObjects: Map<NetworkId, SceneObject>;
  private interpolationBuffer: InterpolationBuffer;

  /**
   * Render all networked entities with interpolation
   */
  render(currentTime: number): void {
    for (const entity of this.entityManager.getAllEntities()) {
      const sceneObject = this.sceneObjects.get(entity.networkId);
      if (!sceneObject) continue;

      // Get interpolated state
      const interpolatedState = this.interpolationBuffer.getInterpolatedState(
        entity.networkId,
        currentTime
      );

      // Update visual representation
      sceneObject.position.copy(interpolatedState.position);
      sceneObject.rotation.copy(interpolatedState.rotation);
      sceneObject.updateMatrixWorld();
    }
  }

  /**
   * Create visual representation for entity
   */
  onEntitySpawned(entity: INetworkedEntity): void {
    const mesh = this.createMeshForEntityType(entity.entityType);

    // Position at entity location
    mesh.position.copy(entity.transform.position);
    mesh.rotation.copy(entity.transform.rotation);

    // Add to scene
    this.scene.add(mesh);
    this.sceneObjects.set(entity.networkId, mesh);

    // Play spawn VFX
    this.playSpawnEffect(entity);
  }

  /**
   * Destroy visual representation
   */
  onEntityDestroyed(networkId: NetworkId): void {
    const sceneObject = this.sceneObjects.get(networkId);
    if (!sceneObject) return;

    // Play destruction VFX
    this.playDestructionEffect(sceneObject);

    // Remove from scene
    this.scene.remove(sceneObject);
    this.sceneObjects.delete(networkId);

    // Cleanup resources
    sceneObject.geometry.dispose();
    sceneObject.material.dispose();
  }

  /**
   * Create mesh based on entity type
   */
  private createMeshForEntityType(entityType: EntityType): Mesh {
    switch (entityType) {
      case EntityType.ASTEROID_LARGE:
        return this.createAsteroidMesh(3.0);
      case EntityType.ASTEROID_MEDIUM:
        return this.createAsteroidMesh(1.5);
      case EntityType.ASTEROID_SMALL:
        return this.createAsteroidMesh(0.75);
      case EntityType.PROJECTILE_BULLET:
        return this.createProjectileMesh();
      case EntityType.POWERUP_SHIELD:
        return this.createPowerUpMesh(PowerUpType.SHIELD);
      default:
        return new Mesh();
    }
  }
}
```

### Interpolation System

**File**: `src/Rendering/InterpolationBuffer.ts`

```typescript
class InterpolationBuffer {
  private snapshots: Map<NetworkId, CircularBuffer<StateSnapshot>>;
  private interpolationDelay: number = 100; // ms

  /**
   * Add state snapshot for entity
   */
  addSnapshot(entity: INetworkedEntity, timestamp: number): void {
    const buffer = this.getOrCreateBuffer(entity.networkId);

    buffer.push({
      timestamp,
      position: entity.transform.position.clone(),
      rotation: entity.transform.rotation.clone(),
      velocity: entity.physics.velocity.clone()
    });
  }

  /**
   * Get interpolated state at specific time
   */
  getInterpolatedState(
    networkId: NetworkId,
    currentTime: number
  ): InterpolatedState {
    const buffer = this.snapshots.get(networkId);
    if (!buffer || buffer.length < 2) {
      return null; // Not enough data for interpolation
    }

    // Interpolate from past to hide latency
    const renderTime = currentTime - this.interpolationDelay;

    // Find surrounding snapshots
    const fromSnapshot = this.findSnapshotBefore(buffer, renderTime);
    const toSnapshot = this.findSnapshotAfter(buffer, renderTime);

    if (!fromSnapshot || !toSnapshot) {
      return this.getLatestSnapshot(buffer);
    }

    // Calculate interpolation factor
    const timeDelta = toSnapshot.timestamp - fromSnapshot.timestamp;
    const factor = (renderTime - fromSnapshot.timestamp) / timeDelta;

    // Interpolate position and rotation
    return {
      position: Vector3.lerp(
        fromSnapshot.position,
        toSnapshot.position,
        factor
      ),
      rotation: Quaternion.slerp(
        fromSnapshot.rotation,
        toSnapshot.rotation,
        factor
      )
    };
  }
}
```

## 3. Combat System Integration

### Server-Side Damage Processing

**File**: `src/Combat/ServerCombatSystem.ts`

```typescript
class ServerCombatSystem {
  private entityManager: ServerEntityManager;

  /**
   * Process projectile hit on asteroid
   */
  handleProjectileHit(
    projectile: ProjectileEntity,
    asteroid: AsteroidEntity
  ): void {
    const projectileData = projectile.customData as ProjectileNetworkData;
    const asteroidData = asteroid.customData as AsteroidNetworkData;

    // Apply damage
    const newHealth = Math.max(0, asteroidData.health - projectileData.damage);
    asteroidData.health = newHealth;

    // Mark asteroid as dirty for network update
    this.entityManager.markDirty(asteroid.networkId);

    // Destroy projectile
    this.entityManager.destroyEntity(projectile.networkId);

    // Check if asteroid destroyed
    if (newHealth === 0) {
      this.handleAsteroidDestruction(asteroid, projectile);
    }

    // Broadcast damage event
    this.broadcastDamageEvent(projectile, asteroid, projectileData.damage);
  }

  /**
   * Handle asteroid destruction
   */
  private handleAsteroidDestruction(
    asteroid: AsteroidEntity,
    source: ProjectileEntity
  ): void {
    // Award points to shooter
    const shooterId = (source.customData as ProjectileNetworkData).ownerId;
    this.awardPoints(shooterId, this.getPointsForSize(asteroid));

    // Spawn smaller asteroids if large/medium
    this.spawnFragments(asteroid);

    // Maybe spawn power-up
    const powerUp = this.entityManager.spawnPowerUpFromAsteroid(asteroid);
    if (powerUp) {
      this.broadcastPowerUpSpawn(powerUp);
    }

    // Destroy asteroid
    this.entityManager.destroyEntity(asteroid.networkId);
  }

  /**
   * Broadcast damage event to all clients
   */
  private broadcastDamageEvent(
    source: INetworkedEntity,
    target: INetworkedEntity,
    damage: number
  ): void {
    const message = {
      messageType: MessageType.ENTITY_DAMAGE,
      sourceId: source.networkId,
      targetId: target.networkId,
      damage,
      timestamp: this.getCurrentTick()
    };

    this.networkServer.broadcastToAll(message);
  }
}
```

## 4. Spawning System Integration

### Asteroid Spawner

**File**: `src/Spawning/AsteroidSpawner.ts`

```typescript
class AsteroidSpawner {
  private entityManager: ServerEntityManager;
  private spawnZones: SpawnZone[];
  private asteroidCount: number = 0;
  private maxAsteroids: number = 100;

  /**
   * Spawn wave of asteroids
   */
  spawnWave(count: number): void {
    for (let i = 0; i < count; i++) {
      if (this.asteroidCount >= this.maxAsteroids) {
        console.warn('Max asteroid count reached');
        break;
      }

      this.spawnRandomAsteroid();
    }
  }

  /**
   * Spawn single random asteroid
   */
  private spawnRandomAsteroid(): AsteroidEntity {
    // Random spawn zone
    const zone = this.spawnZones[
      Math.floor(Math.random() * this.spawnZones.length)
    ];

    // Random position in zone
    const position = zone.getRandomPosition();

    // Random velocity toward play area
    const velocity = this.calculateVelocityTowardCenter(position);

    // Random size
    const size = this.selectRandomSize();

    // Spawn via entity manager (handles networking)
    const asteroid = this.entityManager.spawnAsteroid(
      position,
      velocity,
      size
    );

    this.asteroidCount++;

    return asteroid;
  }

  /**
   * Handle asteroid destruction (update count)
   */
  onAsteroidDestroyed(asteroid: AsteroidEntity): void {
    this.asteroidCount--;

    // Maintain minimum asteroid count
    if (this.asteroidCount < this.maxAsteroids * 0.5) {
      this.spawnWave(5);
    }
  }
}
```

### Power-Up Spawner

**File**: `src/Spawning/PowerUpSpawner.ts`

```typescript
class PowerUpSpawner {
  private entityManager: ServerEntityManager;
  private activePowerUps: Set<NetworkId> = new Set();
  private maxPowerUps: number = 10;

  /**
   * Attempt to spawn power-up from destroyed asteroid
   */
  trySpawnPowerUp(asteroidPosition: Vector3): PowerUpEntity | null {
    if (this.activePowerUps.size >= this.maxPowerUps) {
      return null; // Max power-ups active
    }

    // 30% chance to drop power-up
    if (Math.random() > 0.3) {
      return null;
    }

    const powerUpType = this.selectRandomPowerUpType();

    const powerUp = this.entityManager.spawnPowerUp(
      asteroidPosition,
      powerUpType
    );

    this.activePowerUps.add(powerUp.networkId);

    // Auto-despawn after 30 seconds
    setTimeout(() => {
      this.despawnPowerUp(powerUp.networkId);
    }, 30000);

    return powerUp;
  }

  /**
   * Despawn power-up
   */
  private despawnPowerUp(networkId: NetworkId): void {
    this.entityManager.destroyEntity(networkId);
    this.activePowerUps.delete(networkId);
  }

  /**
   * Select random power-up type with weighted distribution
   */
  private selectRandomPowerUpType(): PowerUpType {
    const roll = Math.random();

    if (roll < 0.4) return PowerUpType.SHIELD;      // 40%
    if (roll < 0.7) return PowerUpType.WEAPON;      // 30%
    if (roll < 0.9) return PowerUpType.SPEED;       // 20%
    return PowerUpType.HEALTH;                      // 10%
  }
}
```

## 5. Anti-Cheat Integration

### Server-Side Validation

**File**: `src/AntiCheat/EntityValidator.ts`

```typescript
class EntityValidator {
  /**
   * Validate projectile firing
   */
  validateProjectileFire(
    clientId: ClientId,
    position: Vector3,
    direction: Vector3,
    projectileType: ProjectileType
  ): ValidationResult {
    const player = this.getPlayerEntity(clientId);

    // Check rate limit
    if (!this.checkFireRateLimit(clientId, projectileType)) {
      return { valid: false, reason: 'Fire rate exceeded' };
    }

    // Check ammo/energy
    if (!this.checkAmmoAvailable(player, projectileType)) {
      return { valid: false, reason: 'Insufficient ammo' };
    }

    // Check position validity (near player)
    const distanceFromPlayer = Vector3.distance(
      position,
      player.transform.position
    );
    if (distanceFromPlayer > 10.0) {
      return { valid: false, reason: 'Invalid spawn position' };
    }

    // Check direction validity (not impossible angle)
    const playerForward = player.transform.rotation.getForward();
    const angleToDirection = Vector3.angle(playerForward, direction);
    if (angleToDirection > 45) {
      return { valid: false, reason: 'Invalid firing direction' };
    }

    return { valid: true };
  }

  /**
   * Validate power-up pickup
   */
  validatePowerUpPickup(
    clientId: ClientId,
    powerUpId: NetworkId
  ): ValidationResult {
    const player = this.getPlayerEntity(clientId);
    const powerUp = this.entityManager.getEntity(powerUpId);

    if (!powerUp) {
      return { valid: false, reason: 'Power-up does not exist' };
    }

    // Check if already collected
    const powerUpData = powerUp.customData as PowerUpNetworkData;
    if (powerUpData.collectedBy !== 0) {
      return { valid: false, reason: 'Already collected' };
    }

    // Check proximity
    const distance = Vector3.distance(
      player.transform.position,
      powerUp.transform.position
    );
    if (distance > 20.0) {
      return { valid: false, reason: 'Too far from power-up' };
    }

    return { valid: true };
  }
}
```

## 6. Memory Management

### Object Pool Manager

**File**: `src/Memory/ObjectPoolManager.ts`

```typescript
class ObjectPoolManager {
  private pools: Map<EntityType, NetworkedEntityPool>;
  private poolStats: PoolStatistics;

  constructor() {
    this.initializePools();
    this.startMonitoring();
  }

  /**
   * Initialize entity pools
   */
  private initializePools(): void {
    // Asteroid pool
    this.pools.set(EntityType.ASTEROID_LARGE,
      new NetworkedEntityPool(100, 200, () => new AsteroidEntity())
    );

    // Projectile pool
    this.pools.set(EntityType.PROJECTILE_BULLET,
      new NetworkedEntityPool(50, 100, () => new ProjectileEntity())
    );

    // Power-up pool
    this.pools.set(EntityType.POWERUP_SHIELD,
      new NetworkedEntityPool(20, 50, () => new PowerUpEntity())
    );
  }

  /**
   * Monitor pool utilization
   */
  private startMonitoring(): void {
    setInterval(() => {
      for (const [type, pool] of this.pools) {
        const utilization = pool.getUtilization();

        if (utilization > 0.8) {
          console.warn(`Pool ${type} at ${utilization * 100}% capacity`);
        }

        this.poolStats.recordUtilization(type, utilization);
      }
    }, 5000); // Check every 5 seconds
  }

  /**
   * Get pool statistics
   */
  getStatistics(): PoolStatistics {
    return this.poolStats;
  }
}
```

## Implementation Checklist

### Phase 1: Core Integration
- [ ] Integrate NetworkedEntity interface with existing entity system
- [ ] Connect ServerEntityManager with physics engine
- [ ] Implement entity spawn callbacks to rendering system
- [ ] Set up object pools for each entity type
- [ ] Configure network message handlers

### Phase 2: Physics Integration
- [ ] Register networked entities in physics simulation
- [ ] Implement collision callbacks for entity interactions
- [ ] Set up client-side prediction for projectiles
- [ ] Implement reconciliation system for predicted entities

### Phase 3: Rendering Integration
- [ ] Create mesh factories for each entity type
- [ ] Implement interpolation buffer for smooth rendering
- [ ] Add VFX for entity spawn/destruction
- [ ] Set up LOD system based on distance

### Phase 4: Gameplay Integration
- [ ] Connect combat system to entity damage events
- [ ] Implement asteroid fragmentation on destruction
- [ ] Add power-up drop system
- [ ] Set up entity spawning zones

### Phase 5: Anti-Cheat Integration
- [ ] Add server-side validation for all entity operations
- [ ] Implement rate limiting for projectile firing
- [ ] Add proximity checks for power-up pickups
- [ ] Set up anomaly detection for suspicious patterns

### Phase 6: Optimization
- [ ] Implement relevance-based update rates
- [ ] Add delta compression for entity updates
- [ ] Set up batch update system
- [ ] Configure bandwidth budgets per client

### Phase 7: Testing
- [ ] Unit tests for entity pooling
- [ ] Integration tests for spawn/destroy cycles
- [ ] Network tests for prediction/reconciliation
- [ ] Performance tests for bandwidth usage
- [ ] Stress tests for maximum entity counts

## Monitoring and Debugging

### Network Debugging Tools

```typescript
class EntityReplicationDebugger {
  /**
   * Log entity spawn/destroy events
   */
  logEntityLifecycle(event: EntityLifecycleEvent): void {
    console.log(`[${event.timestamp}] ${event.type}:`, {
      networkId: event.networkId,
      entityType: event.entityType,
      position: event.position,
      clientId: event.clientId
    });
  }

  /**
   * Monitor bandwidth usage per entity type
   */
  monitorBandwidth(): void {
    const stats = this.networkManager.getBandwidthStats();

    console.table([
      { Type: 'Asteroids', Bandwidth: `${stats.asteroids} KB/s` },
      { Type: 'Projectiles', Bandwidth: `${stats.projectiles} KB/s` },
      { Type: 'Power-ups', Bandwidth: `${stats.powerUps} KB/s` },
      { Type: 'TOTAL', Bandwidth: `${stats.total} KB/s` }
    ]);
  }

  /**
   * Visualize entity positions and velocities
   */
  visualizeEntities(scene: Scene): void {
    for (const entity of this.entityManager.getAllEntities()) {
      // Draw position
      this.drawDebugSphere(entity.transform.position, 0.5);

      // Draw velocity vector
      this.drawDebugArrow(
        entity.transform.position,
        entity.physics.velocity,
        0x00FF00
      );
    }
  }
}
```

## Performance Tuning

### Recommended Settings

| Setting | Development | Production |
|---------|-------------|------------|
| Asteroid pool size | 50 | 200 |
| Projectile pool size | 30 | 100 |
| Power-up pool size | 10 | 50 |
| Update rate (asteroids) | 10 Hz | 5-15 Hz |
| Update rate (projectiles) | 20 Hz | 20 Hz |
| Interpolation delay | 100ms | 100ms |
| Delta compression | Disabled | Enabled |
| Batch updates | Disabled | Enabled |

## Conclusion

This integration guide provides the framework for connecting the networked entity replication system with all major game systems. Follow the implementation checklist to ensure proper integration, and use the debugging tools to validate correct operation.

For detailed technical specifications, refer to:
- [NetworkedEntityReplicationArchitecture.md](./NetworkedEntityReplicationArchitecture.md)
- [EntityReplicationDiagrams.md](./EntityReplicationDiagrams.md)
- [ADR-NetworkedEntityReplication.md](./ADR-NetworkedEntityReplication.md)
