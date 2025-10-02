# Networked Entity Replication Architecture

## Executive Summary

This document defines the architecture for replicating asteroids, projectiles, and power-ups across all clients in Asteroids Royale 3D. The system supports:

- **150+ networked entities** per match (50-100 asteroids, 20-30 projectiles, 5-10 power-ups)
- **Server-authoritative state management** with client-side prediction
- **70-85% bandwidth reduction** through optimized delta compression
- **Sub-20ms update latency** for critical entities
- **Scalable object pooling** with zero-allocation updates

## 1. Entity Replication Architecture

### 1.1 Entity Hierarchy

```
┌─────────────────────────────────────────────────────────────────┐
│                   NETWORKED ENTITY HIERARCHY                    │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                  NetworkedEntity (Base)                     │ │
│  │  • NetworkId (uint32)                                       │ │
│  │  • EntityType (enum)                                        │ │
│  │  • ReplicationPriority (enum)                               │ │
│  │  • LastUpdateTick (uint32)                                  │ │
│  │  • OwnerClientId (nullable)                                 │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                            │                                     │
│          ┌─────────────────┼─────────────────┐                  │
│          │                 │                 │                  │
│  ┌───────▼───────┐ ┌──────▼──────┐ ┌────────▼────────┐         │
│  │   Asteroid    │ │ Projectile  │ │    PowerUp      │         │
│  │               │ │             │ │                 │         │
│  │ • Size        │ │ • Damage    │ │ • PowerUpType   │         │
│  │ • Mass        │ │ • Speed     │ │ • Duration      │         │
│  │ • AngVelocity │ │ • OwnerId   │ │ • Value         │         │
│  │ • Health      │ │ • Lifetime  │ │ • RespawnTime   │         │
│  └───────────────┘ └─────────────┘ └─────────────────┘         │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

### 1.2 Entity State Components

```typescript
/**
 * Core networked entity interface
 */
interface INetworkedEntity {
  // Unique identifier assigned by server
  networkId: NetworkId;

  // Entity classification
  entityType: EntityType;

  // Transform data (optimized for network transmission)
  transform: NetworkTransform;

  // Physics state
  physics: NetworkPhysicsState;

  // Replication metadata
  replicationData: ReplicationMetadata;

  // Entity-specific data (polymorphic)
  customData: EntityCustomData;
}

/**
 * Optimized transform for network transmission
 * Uses 16-bit quantized positions and 10-bit quaternions
 */
interface NetworkTransform {
  // Position relative to space origin (16-bit fixed point)
  position: QuantizedVector3;  // 6 bytes (16 bits per component)

  // Rotation as smallest-three quaternion
  rotation: CompressedQuaternion;  // 4 bytes (10 bits per component + 2 bit index)

  // Local space bounds (for culling)
  localBounds: BoundingBox;  // 12 bytes
}

/**
 * Physics state optimized for prediction
 */
interface NetworkPhysicsState {
  // Linear velocity (12-bit precision)
  velocity: QuantizedVector3;  // 5 bytes

  // Angular velocity (8-bit precision)
  angularVelocity: QuantizedVector3;  // 3 bytes

  // Physics flags (collision layers, sleeping state, etc.)
  physicsFlags: PhysicsFlags;  // 1 byte

  // Last validated tick from server
  lastValidatedTick: uint32;  // 4 bytes
}

/**
 * Replication priority and update frequency
 */
interface ReplicationMetadata {
  // Update priority (affects bandwidth allocation)
  priority: ReplicationPriority;  // 1 byte

  // Update frequency in Hz (dynamic based on relevance)
  updateFrequency: uint8;  // 1 byte

  // Distance-based relevance
  relevanceRadius: float32;  // 4 bytes

  // Last update timestamp
  lastUpdateTime: uint32;  // 4 bytes

  // Prediction confidence (0-255)
  predictionConfidence: uint8;  // 1 byte
}

/**
 * Entity type enumeration
 */
enum EntityType {
  ASTEROID_SMALL = 0,
  ASTEROID_MEDIUM = 1,
  ASTEROID_LARGE = 2,
  PROJECTILE_BULLET = 3,
  PROJECTILE_MISSILE = 4,
  PROJECTILE_LASER = 5,
  POWERUP_SHIELD = 6,
  POWERUP_WEAPON = 7,
  POWERUP_SPEED = 8,
  POWERUP_HEALTH = 9
}

/**
 * Replication priority levels
 */
enum ReplicationPriority {
  CRITICAL = 0,    // Power-ups, player projectiles (20Hz)
  HIGH = 1,        // Near asteroids, active projectiles (15Hz)
  MEDIUM = 2,      // Mid-range asteroids (10Hz)
  LOW = 3,         // Far asteroids, inactive objects (5Hz)
  DORMANT = 4      // Out of range, no updates
}
```

### 1.3 Entity-Specific Data Structures

```typescript
/**
 * Asteroid-specific network data
 */
interface AsteroidNetworkData extends EntityCustomData {
  // Size classification
  sizeClass: AsteroidSize;  // 1 byte

  // Current health (8-bit)
  health: uint8;  // 1 byte

  // Mass for physics (16-bit fixed point)
  mass: uint16;  // 2 bytes

  // Rotation spin rate (8-bit)
  spinRate: uint8;  // 1 byte

  // Visual variant (for consistent appearance)
  visualVariant: uint8;  // 1 byte

  // Damage to player on collision
  collisionDamage: uint8;  // 1 byte

  // TOTAL: 7 bytes
}

/**
 * Projectile-specific network data
 */
interface ProjectileNetworkData extends EntityCustomData {
  // Projectile type/weapon
  projectileType: ProjectileType;  // 1 byte

  // Owner client ID (for hit attribution)
  ownerId: ClientId;  // 4 bytes

  // Damage value
  damage: uint16;  // 2 bytes

  // Time remaining before despawn (milliseconds)
  lifetime: uint16;  // 2 bytes

  // Speed multiplier (8-bit fixed point)
  speedMultiplier: uint8;  // 1 byte

  // Target tracking data (for missiles)
  targetId: NetworkId;  // 4 bytes (0 = no target)

  // TOTAL: 14 bytes
}

/**
 * Power-up specific network data
 */
interface PowerUpNetworkData extends EntityCustomData {
  // Power-up type
  powerUpType: PowerUpType;  // 1 byte

  // Value/magnitude of effect
  effectValue: uint16;  // 2 bytes

  // Duration in seconds (for timed power-ups)
  duration: uint16;  // 2 bytes

  // Dropped from entity ID (for attribution)
  droppedFrom: NetworkId;  // 4 bytes

  // Respawn timer (if applicable)
  respawnTimer: uint16;  // 2 bytes

  // Collection state
  collectedBy: ClientId;  // 4 bytes (0 = uncollected)

  // TOTAL: 15 bytes
}
```

## 2. Entity ID Management System

### 2.1 Network ID Allocation

```typescript
/**
 * Server-authoritative ID allocation
 * Ensures globally unique IDs across all clients
 */
class NetworkIdAllocator {
  private nextId: uint32 = 1;
  private freedIds: PriorityQueue<uint32>;
  private allocatedIds: Set<uint32>;

  // Entity type ranges for efficient filtering
  private readonly ID_RANGES = {
    ASTEROIDS: { start: 0x00000001, end: 0x0000FFFF },    // 65K asteroids
    PROJECTILES: { start: 0x00010000, end: 0x0001FFFF },  // 65K projectiles
    POWERUPS: { start: 0x00020000, end: 0x0002FFFF },     // 65K power-ups
    RESERVED: { start: 0x00030000, end: 0xFFFFFFFF }
  };

  /**
   * Allocate unique network ID for entity type
   */
  allocateId(entityType: EntityType): NetworkId {
    const range = this.getIdRangeForType(entityType);

    // Try to reuse freed ID first
    if (this.freedIds.size > 0) {
      const reusedId = this.freedIds.dequeue();
      if (this.isInRange(reusedId, range)) {
        this.allocatedIds.add(reusedId);
        return reusedId;
      }
    }

    // Allocate new ID within range
    while (this.nextId <= range.end) {
      const candidateId = this.nextId++;
      if (!this.allocatedIds.has(candidateId)) {
        this.allocatedIds.add(candidateId);
        return candidateId;
      }
    }

    throw new Error(`ID pool exhausted for entity type ${entityType}`);
  }

  /**
   * Free ID for reuse
   */
  freeId(networkId: NetworkId): void {
    this.allocatedIds.delete(networkId);
    this.freedIds.enqueue(networkId);
  }

  /**
   * Validate ID is allocated and in correct range
   */
  validateId(networkId: NetworkId, entityType: EntityType): boolean {
    const range = this.getIdRangeForType(entityType);
    return this.allocatedIds.has(networkId) &&
           this.isInRange(networkId, range);
  }
}

/**
 * Client-side prediction ID system
 * Uses negative IDs for predicted entities
 */
class ClientPredictedIdManager {
  private nextPredictedId: int32 = -1;
  private predictionMap: Map<int32, ServerConfirmation>;

  /**
   * Allocate temporary ID for client prediction
   */
  allocatePredictedId(): NetworkId {
    return this.nextPredictedId--;
  }

  /**
   * Map predicted ID to server-confirmed ID
   */
  confirmPredictedEntity(
    predictedId: NetworkId,
    serverId: NetworkId
  ): void {
    this.predictionMap.set(predictedId, {
      serverId,
      confirmationTime: Date.now()
    });
  }

  /**
   * Resolve ID (returns server ID if confirmed, prediction ID otherwise)
   */
  resolveId(id: NetworkId): NetworkId {
    if (id >= 0) return id;  // Already server ID

    const confirmation = this.predictionMap.get(id);
    return confirmation ? confirmation.serverId : id;
  }
}
```

### 2.2 Entity Ownership Model

```typescript
/**
 * Entity ownership determines authority for state updates
 */
interface EntityOwnership {
  // Server always owns physics and collision
  serverAuthority: ServerAuthority;

  // Client can predict certain entities
  clientPrediction: ClientPredictionRights;

  // Hybrid ownership for projectiles
  hybridOwnership: HybridOwnershipRules;
}

/**
 * Server authority configuration
 */
interface ServerAuthority {
  // Server-authoritative components
  components: AuthoritativeComponent[];

  // Validation rules
  validationRules: ValidationRule[];

  // Correction thresholds
  correctionThresholds: CorrectionThreshold[];
}

enum AuthoritativeComponent {
  POSITION = 1 << 0,
  VELOCITY = 1 << 1,
  ROTATION = 1 << 2,
  HEALTH = 1 << 3,
  COLLISION = 1 << 4,
  LIFETIME = 1 << 5,
  PICKUP = 1 << 6
}

/**
 * Client prediction rights by entity type
 */
const PREDICTION_RULES: Map<EntityType, ClientPredictionRights> = new Map([
  // Asteroids: Client predicts movement, server validates
  [EntityType.ASTEROID_LARGE, {
    canPredictMovement: true,
    canPredictRotation: true,
    canPredictCollision: false,
    canPredictDestruction: false,
    maxPredictionTime: 200  // ms
  }],

  // Projectiles: Client predicts own shots, server validates hits
  [EntityType.PROJECTILE_BULLET, {
    canPredictMovement: true,
    canPredictRotation: true,
    canPredictCollision: true,  // Predict hit, server confirms
    canPredictDestruction: false,
    maxPredictionTime: 100  // ms
  }],

  // Power-ups: Server-only, no client prediction
  [EntityType.POWERUP_SHIELD, {
    canPredictMovement: false,
    canPredictRotation: false,
    canPredictCollision: false,
    canPredictDestruction: false,
    maxPredictionTime: 0
  }]
]);
```

## 3. Network Message Protocol

### 3.1 Entity Message Types

```typescript
/**
 * Entity network message types
 */
enum EntityMessageType {
  // Lifecycle messages
  ENTITY_SPAWN = 0x10,
  ENTITY_DESTROY = 0x11,

  // Update messages
  ENTITY_UPDATE_FULL = 0x20,
  ENTITY_UPDATE_DELTA = 0x21,
  ENTITY_UPDATE_PHYSICS = 0x22,

  // Event messages
  ENTITY_COLLISION = 0x30,
  ENTITY_DAMAGE = 0x31,

  // Power-up messages
  POWERUP_SPAWN = 0x40,
  POWERUP_PICKUP = 0x41,

  // Batch messages
  ENTITY_BATCH_UPDATE = 0x50
}

/**
 * Entity spawn message (server to all clients)
 */
interface EntitySpawnMessage {
  messageType: EntityMessageType.ENTITY_SPAWN;  // 1 byte
  networkId: NetworkId;  // 4 bytes
  entityType: EntityType;  // 1 byte
  spawnTick: uint32;  // 4 bytes

  // Initial transform
  position: QuantizedVector3;  // 6 bytes
  rotation: CompressedQuaternion;  // 4 bytes

  // Initial physics
  velocity: QuantizedVector3;  // 5 bytes
  angularVelocity: QuantizedVector3;  // 3 bytes

  // Entity-specific data
  customData: EntityCustomData;  // Variable (7-15 bytes)

  // TOTAL: ~35-43 bytes per entity
}

/**
 * Entity delta update (optimized for bandwidth)
 */
interface EntityDeltaUpdate {
  messageType: EntityMessageType.ENTITY_UPDATE_DELTA;  // 1 byte
  networkId: NetworkId;  // 4 bytes
  updateTick: uint32;  // 4 bytes

  // Change flags (indicates which fields changed)
  changeFlags: EntityChangeFlags;  // 2 bytes

  // Delta-compressed fields (only if changed)
  positionDelta?: QuantizedVector3;  // 0-6 bytes
  rotationDelta?: CompressedQuaternion;  // 0-4 bytes
  velocityDelta?: QuantizedVector3;  // 0-5 bytes
  customDataDelta?: Partial<EntityCustomData>;  // 0-15 bytes

  // TOTAL: 11-36 bytes (average ~15 bytes with deltas)
}

/**
 * Batch update for multiple entities
 */
interface EntityBatchUpdate {
  messageType: EntityMessageType.ENTITY_BATCH_UPDATE;  // 1 byte
  updateTick: uint32;  // 4 bytes
  entityCount: uint16;  // 2 bytes

  // Packed entity updates
  entities: PackedEntityUpdate[];  // Variable

  // Compression metadata
  compressionMethod: CompressionMethod;  // 1 byte
  uncompressedSize: uint32;  // 4 bytes

  // TOTAL: 12 bytes + compressed entity data
}

/**
 * Packed entity update (minimal representation)
 */
interface PackedEntityUpdate {
  networkId: NetworkId;  // 4 bytes

  // Packed transform (position + rotation)
  packedTransform: PackedTransform;  // 10 bytes

  // Packed physics (velocity only, angular inferred)
  packedPhysics: PackedPhysics;  // 5 bytes

  // State flags (health, status effects)
  stateFlags: uint8;  // 1 byte

  // TOTAL: 20 bytes per entity
}
```

### 3.2 Message Encoding and Compression

```typescript
/**
 * Entity message encoder with compression
 */
class EntityMessageEncoder {
  private compressionEngine: DeltaCompressionEngine;
  private bitPacker: BitPackingUtility;

  /**
   * Encode entity spawn message
   */
  encodeSpawnMessage(entity: INetworkedEntity): ArrayBuffer {
    const writer = new BinaryWriter();

    // Header
    writer.writeUint8(EntityMessageType.ENTITY_SPAWN);
    writer.writeUint32(entity.networkId);
    writer.writeUint8(entity.entityType);
    writer.writeUint32(this.getCurrentTick());

    // Transform
    this.writeQuantizedVector3(writer, entity.transform.position);
    this.writeCompressedQuaternion(writer, entity.transform.rotation);

    // Physics
    this.writeQuantizedVector3(writer, entity.physics.velocity);
    this.writeQuantizedVector3(writer, entity.physics.angularVelocity);

    // Custom data
    this.writeEntityCustomData(writer, entity.customData, entity.entityType);

    return writer.getBuffer();
  }

  /**
   * Encode delta update with change detection
   */
  encodeDeltaUpdate(
    entity: INetworkedEntity,
    previousState: INetworkedEntity
  ): ArrayBuffer | null {
    const changes = this.detectChanges(entity, previousState);

    // No changes, skip update
    if (changes.isEmpty()) {
      return null;
    }

    const writer = new BinaryWriter();

    // Header
    writer.writeUint8(EntityMessageType.ENTITY_UPDATE_DELTA);
    writer.writeUint32(entity.networkId);
    writer.writeUint32(this.getCurrentTick());
    writer.writeUint16(changes.flags);

    // Write only changed fields
    if (changes.hasPositionChanged) {
      const delta = this.calculatePositionDelta(
        previousState.transform.position,
        entity.transform.position
      );
      this.writeQuantizedVector3(writer, delta);
    }

    if (changes.hasRotationChanged) {
      const delta = this.calculateRotationDelta(
        previousState.transform.rotation,
        entity.transform.rotation
      );
      this.writeCompressedQuaternion(writer, delta);
    }

    if (changes.hasVelocityChanged) {
      const delta = this.calculateVelocityDelta(
        previousState.physics.velocity,
        entity.physics.velocity
      );
      this.writeQuantizedVector3(writer, delta);
    }

    return writer.getBuffer();
  }

  /**
   * Encode batch update with aggressive compression
   */
  encodeBatchUpdate(entities: INetworkedEntity[]): ArrayBuffer {
    const writer = new BinaryWriter();

    // Header
    writer.writeUint8(EntityMessageType.ENTITY_BATCH_UPDATE);
    writer.writeUint32(this.getCurrentTick());
    writer.writeUint16(entities.length);

    // Pack all entities
    const uncompressedData = this.packEntities(entities);

    // Apply compression
    const compressed = this.compressionEngine.compress(uncompressedData);

    // Metadata
    writer.writeUint8(compressed.method);
    writer.writeUint32(uncompressedData.byteLength);

    // Compressed data
    writer.writeBytes(compressed.data);

    return writer.getBuffer();
  }

  /**
   * Quantize Vector3 to 16-bit fixed point
   */
  private writeQuantizedVector3(
    writer: BinaryWriter,
    vector: Vector3
  ): void {
    const quantized = this.quantizeVector3(vector, 16);
    writer.writeUint16(quantized.x);
    writer.writeUint16(quantized.y);
    writer.writeUint16(quantized.z);
  }

  /**
   * Compress quaternion using smallest-three method
   */
  private writeCompressedQuaternion(
    writer: BinaryWriter,
    quat: Quaternion
  ): void {
    const compressed = this.compressQuaternion(quat);
    writer.writeUint32(compressed);
  }
}
```

## 4. Bandwidth Optimization

### 4.1 Update Rate Configuration

```typescript
/**
 * Dynamic update rate controller
 */
class EntityUpdateRateController {
  // Update frequencies by entity type and distance
  private readonly UPDATE_RATES = {
    // Asteroids (distance-based)
    ASTEROID: {
      CLOSE: { distance: 0, frequency: 15 },    // <100m: 15Hz
      MEDIUM: { distance: 100, frequency: 10 },  // 100-300m: 10Hz
      FAR: { distance: 300, frequency: 5 },      // 300-500m: 5Hz
      VERY_FAR: { distance: 500, frequency: 2 }  // >500m: 2Hz
    },

    // Projectiles (always high frequency when active)
    PROJECTILE: {
      ACTIVE: { frequency: 20 },   // Moving: 20Hz
      IMPACT: { frequency: 30 },   // Hit detection: 30Hz
      DORMANT: { frequency: 0 }    // Despawned: 0Hz
    },

    // Power-ups (event-driven)
    POWERUP: {
      SPAWNED: { frequency: 5 },    // Idle: 5Hz
      NEAR_PLAYER: { frequency: 15 }, // <50m: 15Hz
      COLLECTED: { frequency: 1 }   // Despawn notification: 1Hz
    }
  };

  /**
   * Calculate optimal update frequency for entity
   */
  calculateUpdateFrequency(
    entity: INetworkedEntity,
    playerPosition: Vector3
  ): number {
    const distance = Vector3.distance(
      entity.transform.position,
      playerPosition
    );

    switch (entity.entityType) {
      case EntityType.ASTEROID_LARGE:
      case EntityType.ASTEROID_MEDIUM:
      case EntityType.ASTEROID_SMALL:
        return this.getAsteroidUpdateRate(distance);

      case EntityType.PROJECTILE_BULLET:
      case EntityType.PROJECTILE_MISSILE:
      case EntityType.PROJECTILE_LASER:
        return this.getProjectileUpdateRate(entity);

      case EntityType.POWERUP_SHIELD:
      case EntityType.POWERUP_WEAPON:
      case EntityType.POWERUP_SPEED:
      case EntityType.POWERUP_HEALTH:
        return this.getPowerUpUpdateRate(entity, distance);
    }
  }

  /**
   * Get asteroid update rate based on distance
   */
  private getAsteroidUpdateRate(distance: number): number {
    if (distance < 100) return 15;
    if (distance < 300) return 10;
    if (distance < 500) return 5;
    return 2;
  }

  /**
   * Get projectile update rate based on state
   */
  private getProjectileUpdateRate(entity: INetworkedEntity): number {
    const projectileData = entity.customData as ProjectileNetworkData;

    // High frequency during active flight
    if (projectileData.lifetime > 0) {
      return 20;
    }

    // No updates after despawn
    return 0;
  }

  /**
   * Get power-up update rate based on state and distance
   */
  private getPowerUpUpdateRate(
    entity: INetworkedEntity,
    distance: number
  ): number {
    const powerUpData = entity.customData as PowerUpNetworkData;

    // Collected power-ups need one final update
    if (powerUpData.collectedBy !== 0) {
      return 1;
    }

    // Higher frequency near players
    if (distance < 50) {
      return 15;
    }

    // Low frequency when idle
    return 5;
  }
}
```

### 4.2 Relevance and Prioritization

```typescript
/**
 * Entity relevance calculator for bandwidth allocation
 */
class EntityRelevanceSystem {
  /**
   * Calculate relevance score for entity to specific client
   */
  calculateRelevance(
    entity: INetworkedEntity,
    clientPosition: Vector3,
    clientVelocity: Vector3
  ): RelevanceScore {
    let score = 0;

    // Distance factor (closer = more relevant)
    const distance = Vector3.distance(
      entity.transform.position,
      clientPosition
    );
    const distanceScore = this.calculateDistanceScore(distance);
    score += distanceScore * 40;  // 40% weight

    // Velocity factor (faster = more relevant)
    const velocityMagnitude = entity.physics.velocity.magnitude();
    const velocityScore = velocityMagnitude / 100;  // Normalize
    score += Math.min(velocityScore, 1.0) * 20;  // 20% weight

    // Direction factor (moving toward player = more relevant)
    const directionScore = this.calculateDirectionScore(
      entity,
      clientPosition,
      clientVelocity
    );
    score += directionScore * 30;  // 30% weight

    // Type priority (power-ups > projectiles > asteroids)
    const typePriority = this.getTypePriority(entity.entityType);
    score += typePriority * 10;  // 10% weight

    return {
      score: Math.min(score, 100),
      priority: this.scoreToPriority(score),
      updateFrequency: this.scoreToUpdateFrequency(score)
    };
  }

  /**
   * Calculate distance-based relevance score
   */
  private calculateDistanceScore(distance: number): number {
    // Exponential falloff
    const maxDistance = 1000;  // meters
    return Math.exp(-distance / maxDistance);
  }

  /**
   * Calculate directional relevance (approaching vs. receding)
   */
  private calculateDirectionScore(
    entity: INetworkedEntity,
    clientPosition: Vector3,
    clientVelocity: Vector3
  ): number {
    const toEntity = Vector3.subtract(
      entity.transform.position,
      clientPosition
    ).normalized();

    const entityDirection = entity.physics.velocity.normalized();
    const clientDirection = clientVelocity.normalized();

    // Dot product for approach detection
    const approachScore = -Vector3.dot(entityDirection, toEntity);
    const clientApproachScore = Vector3.dot(clientDirection, toEntity);

    return (approachScore + clientApproachScore) * 0.5;
  }

  /**
   * Get priority multiplier by entity type
   */
  private getTypePriority(entityType: EntityType): number {
    switch (entityType) {
      case EntityType.POWERUP_SHIELD:
      case EntityType.POWERUP_WEAPON:
      case EntityType.POWERUP_SPEED:
      case EntityType.POWERUP_HEALTH:
        return 1.0;  // Highest

      case EntityType.PROJECTILE_BULLET:
      case EntityType.PROJECTILE_MISSILE:
      case EntityType.PROJECTILE_LASER:
        return 0.8;  // High

      case EntityType.ASTEROID_LARGE:
        return 0.6;  // Medium

      case EntityType.ASTEROID_MEDIUM:
        return 0.4;  // Low

      case EntityType.ASTEROID_SMALL:
        return 0.2;  // Lowest
    }
  }
}
```

### 4.3 Bandwidth Budget Management

```typescript
/**
 * Bandwidth budget allocator
 */
class EntityBandwidthManager {
  // Target bandwidth per client (bytes/second)
  private readonly TARGET_BANDWIDTH = 50000;  // 50 KB/s

  // Reserved bandwidth by message type
  private readonly BANDWIDTH_ALLOCATION = {
    PLAYER_UPDATES: 0.30,     // 30% for player state
    ENTITY_UPDATES: 0.50,     // 50% for entities
    EVENTS: 0.10,             // 10% for collision/damage
    OVERHEAD: 0.10            // 10% for protocol overhead
  };

  /**
   * Allocate bandwidth for entity updates
   */
  allocateBandwidth(
    entities: INetworkedEntity[],
    clientPosition: Vector3
  ): EntityUpdatePlan {
    const availableBandwidth =
      this.TARGET_BANDWIDTH * this.BANDWIDTH_ALLOCATION.ENTITY_UPDATES;

    // Calculate relevance for all entities
    const relevanceScores = entities.map(entity => ({
      entity,
      relevance: this.calculateRelevance(entity, clientPosition)
    }));

    // Sort by relevance (highest first)
    relevanceScores.sort((a, b) => b.relevance.score - a.relevance.score);

    // Allocate bandwidth by priority
    const updatePlan: EntityUpdatePlan = {
      entities: [],
      estimatedBandwidth: 0
    };

    for (const { entity, relevance } of relevanceScores) {
      const estimatedSize = this.estimateUpdateSize(entity, relevance);

      if (updatePlan.estimatedBandwidth + estimatedSize <= availableBandwidth) {
        updatePlan.entities.push({
          entity,
          relevance,
          updateType: this.selectUpdateType(entity, relevance)
        });
        updatePlan.estimatedBandwidth += estimatedSize;
      } else {
        // Bandwidth budget exhausted
        break;
      }
    }

    return updatePlan;
  }

  /**
   * Estimate update message size
   */
  private estimateUpdateSize(
    entity: INetworkedEntity,
    relevance: RelevanceScore
  ): number {
    switch (relevance.priority) {
      case ReplicationPriority.CRITICAL:
        return 36;  // Full update
      case ReplicationPriority.HIGH:
        return 20;  // Packed update
      case ReplicationPriority.MEDIUM:
        return 15;  // Delta update
      case ReplicationPriority.LOW:
        return 11;  // Minimal delta
      default:
        return 0;   // No update
    }
  }
}
```

## 5. Object Pooling System

### 5.1 Pool Architecture

```typescript
/**
 * Object pool for networked entities
 */
class NetworkedEntityPool<T extends INetworkedEntity> {
  private availableObjects: T[] = [];
  private activeObjects: Map<NetworkId, T> = new Map();
  private readonly maxPoolSize: number;
  private readonly entityFactory: () => T;

  constructor(
    initialSize: number,
    maxSize: number,
    factory: () => T
  ) {
    this.maxPoolSize = maxSize;
    this.entityFactory = factory;
    this.preallocate(initialSize);
  }

  /**
   * Preallocate pool objects
   */
  private preallocate(count: number): void {
    for (let i = 0; i < count; i++) {
      this.availableObjects.push(this.entityFactory());
    }
  }

  /**
   * Acquire entity from pool
   */
  acquire(networkId: NetworkId): T {
    let entity: T;

    if (this.availableObjects.length > 0) {
      // Reuse pooled object
      entity = this.availableObjects.pop()!;
    } else if (this.activeObjects.size < this.maxPoolSize) {
      // Create new object if pool not exhausted
      entity = this.entityFactory();
    } else {
      throw new Error('Entity pool exhausted');
    }

    // Initialize with network ID
    entity.networkId = networkId;
    this.activeObjects.set(networkId, entity);

    return entity;
  }

  /**
   * Release entity back to pool
   */
  release(networkId: NetworkId): void {
    const entity = this.activeObjects.get(networkId);
    if (!entity) return;

    // Reset entity state
    this.resetEntity(entity);

    // Return to available pool
    this.activeObjects.delete(networkId);
    this.availableObjects.push(entity);
  }

  /**
   * Reset entity to default state
   */
  private resetEntity(entity: T): void {
    entity.networkId = 0;
    entity.transform.position.set(0, 0, 0);
    entity.transform.rotation.identity();
    entity.physics.velocity.set(0, 0, 0);
    entity.physics.angularVelocity.set(0, 0, 0);
  }
}

/**
 * Pool manager for all entity types
 */
class EntityPoolManager {
  private asteroidPool: NetworkedEntityPool<AsteroidEntity>;
  private projectilePool: NetworkedEntityPool<ProjectileEntity>;
  private powerUpPool: NetworkedEntityPool<PowerUpEntity>;

  constructor() {
    // Asteroid pool (100 preallocated, 200 max)
    this.asteroidPool = new NetworkedEntityPool(
      100,
      200,
      () => new AsteroidEntity()
    );

    // Projectile pool (50 preallocated, 100 max)
    this.projectilePool = new NetworkedEntityPool(
      50,
      100,
      () => new ProjectileEntity()
    );

    // Power-up pool (20 preallocated, 50 max)
    this.powerUpPool = new NetworkedEntityPool(
      20,
      50,
      () => new PowerUpEntity()
    );
  }

  /**
   * Spawn entity of specified type
   */
  spawnEntity(
    entityType: EntityType,
    networkId: NetworkId
  ): INetworkedEntity {
    switch (entityType) {
      case EntityType.ASTEROID_SMALL:
      case EntityType.ASTEROID_MEDIUM:
      case EntityType.ASTEROID_LARGE:
        return this.asteroidPool.acquire(networkId);

      case EntityType.PROJECTILE_BULLET:
      case EntityType.PROJECTILE_MISSILE:
      case EntityType.PROJECTILE_LASER:
        return this.projectilePool.acquire(networkId);

      case EntityType.POWERUP_SHIELD:
      case EntityType.POWERUP_WEAPON:
      case EntityType.POWERUP_SPEED:
      case EntityType.POWERUP_HEALTH:
        return this.powerUpPool.acquire(networkId);

      default:
        throw new Error(`Unknown entity type: ${entityType}`);
    }
  }

  /**
   * Despawn entity and return to pool
   */
  despawnEntity(entity: INetworkedEntity): void {
    switch (entity.entityType) {
      case EntityType.ASTEROID_SMALL:
      case EntityType.ASTEROID_MEDIUM:
      case EntityType.ASTEROID_LARGE:
        this.asteroidPool.release(entity.networkId);
        break;

      case EntityType.PROJECTILE_BULLET:
      case EntityType.PROJECTILE_MISSILE:
      case EntityType.PROJECTILE_LASER:
        this.projectilePool.release(entity.networkId);
        break;

      case EntityType.POWERUP_SHIELD:
      case EntityType.POWERUP_WEAPON:
      case EntityType.POWERUP_SPEED:
      case EntityType.POWERUP_HEALTH:
        this.powerUpPool.release(entity.networkId);
        break;
    }
  }
}
```

## 6. Server-Client Authority Model

### 6.1 Server Authority

```typescript
/**
 * Server-side entity manager (authoritative)
 */
class ServerEntityManager {
  private entities: Map<NetworkId, INetworkedEntity> = new Map();
  private idAllocator: NetworkIdAllocator;
  private physicsEngine: PhysicsEngine;
  private collisionDetector: CollisionDetector;

  /**
   * Server spawns asteroid
   */
  spawnAsteroid(
    position: Vector3,
    velocity: Vector3,
    size: AsteroidSize
  ): AsteroidEntity {
    const networkId = this.idAllocator.allocateId(EntityType.ASTEROID_LARGE);
    const asteroid = this.poolManager.spawnEntity(
      this.sizeToEntityType(size),
      networkId
    ) as AsteroidEntity;

    // Initialize transform
    asteroid.transform.position.copy(position);
    asteroid.physics.velocity.copy(velocity);

    // Initialize asteroid data
    asteroid.customData = {
      sizeClass: size,
      health: this.getHealthForSize(size),
      mass: this.getMassForSize(size),
      spinRate: Math.random() * 255,
      visualVariant: Math.floor(Math.random() * 4),
      collisionDamage: this.getDamageForSize(size)
    };

    // Add to physics simulation
    this.physicsEngine.addEntity(asteroid);

    // Store in entity registry
    this.entities.set(networkId, asteroid);

    // Broadcast spawn to all clients
    this.broadcastEntitySpawn(asteroid);

    return asteroid;
  }

  /**
   * Server handles projectile firing
   */
  handleProjectileFired(
    clientId: ClientId,
    position: Vector3,
    direction: Vector3,
    projectileType: ProjectileType
  ): ProjectileEntity | null {
    // Validate firing (anti-cheat)
    if (!this.validateProjectileFire(clientId, projectileType)) {
      return null;
    }

    const networkId = this.idAllocator.allocateId(EntityType.PROJECTILE_BULLET);
    const projectile = this.poolManager.spawnEntity(
      projectileType,
      networkId
    ) as ProjectileEntity;

    // Initialize transform
    projectile.transform.position.copy(position);
    projectile.physics.velocity.copy(direction).multiplyScalar(
      this.getProjectileSpeed(projectileType)
    );

    // Initialize projectile data
    projectile.customData = {
      projectileType,
      ownerId: clientId,
      damage: this.getProjectileDamage(projectileType),
      lifetime: 5000,  // 5 seconds
      speedMultiplier: 255,
      targetId: 0
    };

    // Add to physics simulation
    this.physicsEngine.addEntity(projectile);

    // Store in entity registry
    this.entities.set(networkId, projectile);

    // Broadcast spawn to all clients
    this.broadcastEntitySpawn(projectile);

    return projectile;
  }

  /**
   * Server validates and handles collision
   */
  handleCollision(
    entityA: INetworkedEntity,
    entityB: INetworkedEntity
  ): void {
    // Validate collision (anti-cheat)
    if (!this.validateCollision(entityA, entityB)) {
      return;
    }

    // Apply collision effects
    this.applyCollisionDamage(entityA, entityB);

    // Check for destruction
    if (this.shouldDestroy(entityA)) {
      this.destroyEntity(entityA);
    }
    if (this.shouldDestroy(entityB)) {
      this.destroyEntity(entityB);
    }

    // Broadcast collision event
    this.broadcastCollisionEvent(entityA, entityB);
  }

  /**
   * Server spawns power-up from destroyed asteroid
   */
  spawnPowerUpFromAsteroid(
    asteroid: AsteroidEntity
  ): PowerUpEntity | null {
    // Random chance for power-up drop
    if (Math.random() > 0.3) {
      return null;
    }

    const networkId = this.idAllocator.allocateId(EntityType.POWERUP_SHIELD);
    const powerUpType = this.selectRandomPowerUp();
    const powerUp = this.poolManager.spawnEntity(
      powerUpType,
      networkId
    ) as PowerUpEntity;

    // Spawn at asteroid location
    powerUp.transform.position.copy(asteroid.transform.position);

    // Initialize power-up data
    powerUp.customData = {
      powerUpType,
      effectValue: this.getPowerUpValue(powerUpType),
      duration: this.getPowerUpDuration(powerUpType),
      droppedFrom: asteroid.networkId,
      respawnTimer: 0,
      collectedBy: 0
    };

    // Store in entity registry
    this.entities.set(networkId, powerUp);

    // Broadcast power-up spawn
    this.broadcastPowerUpSpawn(powerUp);

    return powerUp;
  }

  /**
   * Server validates power-up pickup
   */
  handlePowerUpPickup(
    clientId: ClientId,
    powerUpId: NetworkId
  ): boolean {
    const powerUp = this.entities.get(powerUpId) as PowerUpEntity;
    if (!powerUp) return false;

    const powerUpData = powerUp.customData as PowerUpNetworkData;

    // Validate pickup (not already collected)
    if (powerUpData.collectedBy !== 0) {
      return false;
    }

    // Validate proximity (anti-cheat)
    const player = this.getPlayerEntity(clientId);
    const distance = Vector3.distance(
      player.transform.position,
      powerUp.transform.position
    );

    if (distance > 20) {  // Max pickup range
      return false;
    }

    // Mark as collected
    powerUpData.collectedBy = clientId;

    // Apply power-up effect to player
    this.applyPowerUpEffect(player, powerUp);

    // Broadcast pickup event
    this.broadcastPowerUpPickup(clientId, powerUpId);

    // Schedule destruction
    setTimeout(() => this.destroyEntity(powerUp), 100);

    return true;
  }
}
```

### 6.2 Client-Side Prediction

```typescript
/**
 * Client-side entity manager with prediction
 */
class ClientEntityManager {
  private entities: Map<NetworkId, INetworkedEntity> = new Map();
  private predictedEntities: Map<NetworkId, PredictedEntity> = new Map();
  private predictionIdManager: ClientPredictedIdManager;

  /**
   * Client predicts projectile firing (immediate feedback)
   */
  predictProjectileFire(
    position: Vector3,
    direction: Vector3,
    projectileType: ProjectileType
  ): ProjectileEntity {
    // Allocate predicted ID (negative)
    const predictedId = this.predictionIdManager.allocatePredictedId();

    // Create predicted projectile
    const projectile = this.poolManager.spawnEntity(
      projectileType,
      predictedId
    ) as ProjectileEntity;

    // Initialize predicted state
    projectile.transform.position.copy(position);
    projectile.physics.velocity.copy(direction).multiplyScalar(
      this.getProjectileSpeed(projectileType)
    );

    // Mark as predicted
    this.predictedEntities.set(predictedId, {
      entity: projectile,
      predictionTime: Date.now(),
      confirmed: false
    });

    return projectile;
  }

  /**
   * Handle server confirmation of predicted entity
   */
  handleServerSpawnConfirmation(
    serverNetworkId: NetworkId,
    predictedClientId: NetworkId
  ): void {
    const predicted = this.predictedEntities.get(predictedClientId);
    if (!predicted) return;

    // Map predicted ID to server ID
    this.predictionIdManager.confirmPredictedEntity(
      predictedClientId,
      serverNetworkId
    );

    // Update entity with server ID
    const entity = predicted.entity;
    this.entities.delete(predictedClientId);
    entity.networkId = serverNetworkId;
    this.entities.set(serverNetworkId, entity);

    // Mark as confirmed
    predicted.confirmed = true;
  }

  /**
   * Handle server entity update (reconciliation)
   */
  handleServerEntityUpdate(
    networkId: NetworkId,
    serverState: EntityDeltaUpdate
  ): void {
    const entity = this.entities.get(networkId);
    if (!entity) return;

    // Check if this is a predicted entity
    const predicted = this.predictedEntities.get(networkId);

    if (predicted && !predicted.confirmed) {
      // Reconcile prediction with server state
      this.reconcilePrediction(entity, serverState);
    } else {
      // Apply server update directly
      this.applyServerUpdate(entity, serverState);
    }
  }

  /**
   * Reconcile predicted state with server authority
   */
  private reconcilePrediction(
    entity: INetworkedEntity,
    serverState: EntityDeltaUpdate
  ): void {
    // Calculate prediction error
    const positionError = Vector3.distance(
      entity.transform.position,
      serverState.positionDelta!
    );

    if (positionError > 1.0) {  // 1 meter threshold
      // Snap to server position (large error)
      entity.transform.position.copy(serverState.positionDelta!);
    } else {
      // Smooth correction (small error)
      entity.transform.position.lerp(serverState.positionDelta!, 0.3);
    }

    // Always trust server for velocity
    if (serverState.velocityDelta) {
      entity.physics.velocity.copy(serverState.velocityDelta);
    }
  }
}
```

## 7. Performance Specifications

### 7.1 Bandwidth Budget

| Entity Type | Count | Update Rate | Size/Update | Total Bandwidth |
|-------------|-------|-------------|-------------|-----------------|
| Players | 100 | 20 Hz | 40 bytes | 80 KB/s |
| Asteroids (close) | 20 | 15 Hz | 15 bytes | 4.5 KB/s |
| Asteroids (medium) | 30 | 10 Hz | 15 bytes | 4.5 KB/s |
| Asteroids (far) | 50 | 5 Hz | 15 bytes | 3.75 KB/s |
| Projectiles | 30 | 20 Hz | 20 bytes | 12 KB/s |
| Power-ups | 10 | 5 Hz | 15 bytes | 0.75 KB/s |
| **TOTAL** | **240** | - | - | **~106 KB/s** |

With delta compression (70% reduction): **~32 KB/s per client**

### 7.2 Latency Targets

- **Entity spawn**: <16ms notification to all clients
- **Entity update**: <50ms for critical entities, <100ms for non-critical
- **Collision detection**: <8ms server validation
- **Power-up pickup**: <20ms confirmation round-trip

### 7.3 Memory Allocation

- **Asteroid pool**: 200 entities × 128 bytes = 25.6 KB
- **Projectile pool**: 100 entities × 64 bytes = 6.4 KB
- **Power-up pool**: 50 entities × 96 bytes = 4.8 KB
- **Network buffers**: 512 KB send/receive
- **TOTAL**: ~550 KB for entity replication

## 8. Integration with Existing Systems

### 8.1 Physics Engine Integration

The networked entity system integrates with the authoritative physics engine:
- Server runs full physics simulation at 60 Hz
- Clients run predicted physics at 60 Hz locally
- Server sends physics corrections at 20 Hz
- Clients interpolate between server snapshots

### 8.2 Rendering Integration

Entity rendering synchronizes with network state:
- Entities rendered from pooled objects
- Visual interpolation between network updates
- Extrapolation for smooth motion prediction
- Level-of-detail based on distance/relevance

### 8.3 Anti-Cheat Integration

Entity operations validated by anti-cheat:
- All spawns server-authoritative
- Collision detection server-validated
- Power-up pickups range-checked
- Projectile firing rate-limited

## Conclusion

This networked entity replication architecture provides a robust foundation for synchronizing asteroids, projectiles, and power-ups across all clients while maintaining low bandwidth usage and high responsiveness. The system leverages server authority, client prediction, aggressive compression, and intelligent prioritization to support 100+ concurrent players with seamless gameplay.
