# Networking Architecture - Asteroids Royale 3D

## Overview

This document defines the comprehensive networking architecture for Asteroids Royale 3D, covering authoritative server design, client prediction systems, security protocols, and anti-cheat mechanisms optimized for mobile multiplayer gaming.

## Network Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                   NETWORK ARCHITECTURE OVERVIEW                 │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   CLIENT NETWORK STACK                      │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │   Network   │  │ Prediction  │  │    Interpolation    │ │ │
│  │  │   Client    │  │   Engine    │  │      System         │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • UDP Mgmt  │  │ • Local Sim │  │ • State Blending    │ │ │
│  │  │ • Reliability│  │ • Rollback  │  │ • Lag Compensation  │ │ │
│  │  │ • Compression│  │ • Validation│  │ • Entity Smoothing  │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   NETWORK TRANSPORT                         │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │     UDP     │  │ Reliability │  │     Security        │ │ │
│  │  │    Layer    │  │    Layer    │  │     Layer           │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • Fast Send │  │ • ACK/NACK  │  │ • Encryption        │ │ │
│  │  │ • Low Latency│  │ • Retrans.  │  │ • Authentication    │ │ │
│  │  │ • Mobile Opt │  │ • Ordering  │  │ • Integrity Check   │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   SERVER NETWORK STACK                      │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │Authoritative│  │ Anti-Cheat  │  │    Load Balancer    │ │ │
│  │  │Game Server  │  │   System    │  │                     │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • Game Logic│  │ • Validation│  │ • Connection Mgmt   │ │ │
│  │  │ • Physics   │  │ • Detection │  │ • Regional Routing  │ │ │
│  │  │ • State Mgmt│  │ • Reporting │  │ • Health Monitoring │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## Authoritative Server Architecture

### 1. Server Authority Model

```typescript
interface AuthoritativeServer {
  gameState: AuthoritativeGameState;
  physics: ServerPhysicsEngine;
  validator: CommandValidator;
  antiCheat: AntiCheatSystem;

  processClientCommand(command: ClientCommand): ServerResponse;
  validateGameState(): boolean;
  broadcastStateUpdates(): void;
  handleDisconnection(clientId: string): void;
}

class AuthoritativeGameServer {
  private gameWorld: GameWorld;
  private connectedClients: Map<string, ClientConnection>;
  private commandProcessor: CommandProcessor;
  private stateManager: StateManager;

  // Server tick rate: 60 Hz simulation, 20 Hz network updates
  private readonly SERVER_TICK_RATE = 60;
  private readonly NETWORK_UPDATE_RATE = 20;

  startServer(): void {
    setInterval(() => this.simulateGameTick(), 1000 / this.SERVER_TICK_RATE);
    setInterval(() => this.broadcastUpdates(), 1000 / this.NETWORK_UPDATE_RATE);
  }

  simulateGameTick(): void {
    this.processIncomingCommands();
    this.updatePhysics();
    this.validateGameState();
    this.detectCheating();
    this.saveStateSnapshot();
  }
}
```

### 2. Server State Management

```typescript
interface ServerGameState {
  tick: number;
  worldState: WorldState;
  entities: Map<EntityID, ServerEntity>;
  players: Map<PlayerID, PlayerState>;
  events: GameEvent[];

  // Authority tracking
  entityOwnership: Map<EntityID, PlayerID>;
  pendingCommands: Map<PlayerID, ClientCommand[]>;
  validatedActions: ValidatedAction[];
}

class ServerStateManager {
  private currentState: ServerGameState;
  private stateHistory: CircularBuffer<ServerGameState>;
  private conflictResolver: ConflictResolver;

  updateState(deltaTime: number): void {
    // Process validated commands
    this.applyValidatedCommands();

    // Run physics simulation
    this.physicsEngine.step(deltaTime);

    // Update game logic
    this.gameLogic.update(deltaTime);

    // Resolve conflicts
    this.conflictResolver.resolveConflicts();

    // Save state snapshot
    this.saveStateSnapshot();
  }
}
```

## Client Prediction System

### 1. Client-Side Prediction

```typescript
class ClientPredictionEngine {
  private predictedState: PredictedGameState;
  private confirmedState: ConfirmedGameState;
  private commandHistory: CircularBuffer<ClientCommand>;
  private rollbackManager: RollbackManager;

  predictCommand(command: ClientCommand): void {
    // Store command for rollback
    this.commandHistory.push(command);

    // Apply command locally for immediate response
    this.applyCommandLocally(command);

    // Send command to server
    this.networkClient.sendCommand(command);
  }

  handleServerUpdate(serverState: ServerState): void {
    // Find corresponding client state
    const clientTick = serverState.tick;
    const clientState = this.getStateAtTick(clientTick);

    if (this.statesDiffer(clientState, serverState)) {
      // Rollback and replay
      this.rollbackManager.rollbackToTick(clientTick);
      this.replayCommands(clientTick);
    }

    // Update confirmed state
    this.confirmedState.update(serverState);
  }
}
```

### 2. Rollback and Replay System

```typescript
class RollbackManager {
  private stateSnapshots: Map<number, GameState>;
  private commandBuffer: ClientCommand[];
  private maxRollbackTicks: number = 10;

  rollbackToTick(targetTick: number): void {
    if (targetTick < this.getOldestSnapshot()) {
      console.warn('Rollback too far, using oldest available state');
      targetTick = this.getOldestSnapshot();
    }

    // Restore game state to target tick
    const snapshot = this.stateSnapshots.get(targetTick);
    this.gameState.restore(snapshot);

    // Clear predicted states after rollback point
    this.clearFutureStates(targetTick);
  }

  replayCommands(fromTick: number): void {
    const commandsToReplay = this.commandBuffer.filter(
      cmd => cmd.tick > fromTick
    );

    for (const command of commandsToReplay) {
      this.gameLogic.applyCommand(command);
    }
  }
}
```

## Network Protocol Design

### 1. Custom UDP Protocol

```typescript
interface NetworkProtocol {
  // Packet structure
  header: PacketHeader;
  payload: PacketPayload;
  checksum: number;
}

interface PacketHeader {
  packetType: PacketType;
  sequenceNumber: number;
  acknowledgment: number;
  timestamp: number;
  clientId: string;
  flags: PacketFlags;
}

class UDPNetworkManager {
  private socket: UDPSocket;
  private reliability: ReliabilityLayer;
  private compression: CompressionEngine;
  private encryption: EncryptionLayer;

  sendPacket(packet: NetworkPacket): void {
    // Compress payload
    const compressed = this.compression.compress(packet.payload);

    // Encrypt if needed
    const encrypted = this.encryption.encrypt(compressed);

    // Add reliability if required
    const reliable = this.reliability.addReliability(encrypted);

    // Send via UDP
    this.socket.send(reliable);
  }

  receivePacket(): NetworkPacket {
    const rawPacket = this.socket.receive();

    // Decrypt
    const decrypted = this.encryption.decrypt(rawPacket);

    // Decompress
    const decompressed = this.compression.decompress(decrypted);

    // Process reliability
    return this.reliability.processIncoming(decompressed);
  }
}
```

### 2. Reliability Layer

```typescript
class ReliabilityLayer {
  private sentPackets: Map<number, SentPacket>;
  private receivedPackets: Set<number>;
  private ackBitfield: number;
  private retransmissionTimer: Timer;

  sendReliablePacket(packet: Packet): void {
    packet.sequenceNumber = this.getNextSequenceNumber();
    packet.flags |= PacketFlags.RELIABLE;

    // Store for potential retransmission
    this.sentPackets.set(packet.sequenceNumber, {
      packet: packet,
      timestamp: Date.now(),
      attempts: 1
    });

    this.sendPacket(packet);
    this.scheduleRetransmission(packet.sequenceNumber);
  }

  handleAcknowledgment(ack: number, ackBitfield: number): void {
    // Process acknowledged packets
    this.removeAcknowledgedPackets(ack, ackBitfield);

    // Calculate RTT
    this.updateRoundTripTime(ack);

    // Adjust retransmission timeout
    this.adjustRetransmissionTimeout();
  }
}
```

### 3. Delta Compression

```typescript
class DeltaCompressionEngine {
  private previousStates: Map<EntityID, EntitySnapshot>;
  private compressionConfig: CompressionConfig;

  compressState(currentState: GameState): CompressedUpdate {
    const deltaUpdate: DeltaUpdate = {
      tick: currentState.tick,
      entities: new Map()
    };

    for (const [entityId, entity] of currentState.entities) {
      const previousEntity = this.previousStates.get(entityId);

      if (!previousEntity) {
        // Full entity update for new entities
        deltaUpdate.entities.set(entityId, this.createFullUpdate(entity));
      } else {
        // Delta update for existing entities
        const delta = this.createDeltaUpdate(previousEntity, entity);
        if (delta.hasChanges()) {
          deltaUpdate.entities.set(entityId, delta);
        }
      }
    }

    // Compress the delta update
    return this.compressUpdate(deltaUpdate);
  }

  decompressUpdate(compressed: CompressedUpdate): GameState {
    const deltaUpdate = this.decompressUpdate(compressed);
    const currentState = this.getCurrentState();

    // Apply delta updates
    for (const [entityId, delta] of deltaUpdate.entities) {
      if (currentState.entities.has(entityId)) {
        this.applyDelta(currentState.entities.get(entityId), delta);
      } else {
        currentState.entities.set(entityId, this.createFromFull(delta));
      }
    }

    return currentState;
  }
}
```

## Lag Compensation

### 1. Interpolation System

```typescript
class InterpolationSystem {
  private interpolationBuffer: CircularBuffer<StateSnapshot>;
  private interpolationDelay: number = 100; // ms

  interpolateState(currentTime: number): GameState {
    const renderTime = currentTime - this.interpolationDelay;

    // Find surrounding snapshots
    const from = this.findSnapshotBefore(renderTime);
    const to = this.findSnapshotAfter(renderTime);

    if (!from || !to) {
      return this.getLatestSnapshot();
    }

    // Calculate interpolation factor
    const factor = (renderTime - from.timestamp) / (to.timestamp - from.timestamp);

    // Interpolate between states
    return this.interpolateStates(from.state, to.state, factor);
  }

  interpolateStates(fromState: GameState, toState: GameState, factor: number): GameState {
    const interpolatedState = fromState.clone();

    // Interpolate each entity
    for (const [entityId, fromEntity] of fromState.entities) {
      const toEntity = toState.entities.get(entityId);
      if (toEntity) {
        interpolatedState.entities.set(
          entityId,
          this.interpolateEntity(fromEntity, toEntity, factor)
        );
      }
    }

    return interpolatedState;
  }
}
```

### 2. Extrapolation for High Latency

```typescript
class ExtrapolationSystem {
  private velocityPredictor: VelocityPredictor;
  private maxExtrapolationTime: number = 200; // ms

  extrapolateState(lastKnownState: GameState, deltaTime: number): GameState {
    if (deltaTime > this.maxExtrapolationTime) {
      deltaTime = this.maxExtrapolationTime;
    }

    const extrapolatedState = lastKnownState.clone();

    for (const [entityId, entity] of extrapolatedState.entities) {
      if (entity.hasComponent(VelocityComponent)) {
        this.extrapolateEntity(entity, deltaTime);
      }
    }

    return extrapolatedState;
  }

  extrapolateEntity(entity: Entity, deltaTime: number): void {
    const transform = entity.getComponent(TransformComponent);
    const physics = entity.getComponent(PhysicsComponent);

    // Predict future position based on velocity
    const predictedVelocity = this.velocityPredictor.predict(
      physics.velocity,
      physics.acceleration,
      deltaTime
    );

    transform.position.add(
      predictedVelocity.multiply(deltaTime / 1000)
    );
  }
}
```

## Anti-Cheat Architecture

### 1. Server-Side Validation

```typescript
class AntiCheatSystem {
  private validators: Map<CommandType, CommandValidator>;
  private anomalyDetector: AnomalyDetector;
  private reportingSystem: CheatReportingSystem;

  validateCommand(command: ClientCommand, playerState: PlayerState): ValidationResult {
    const validator = this.validators.get(command.type);
    if (!validator) {
      return ValidationResult.UNKNOWN_COMMAND;
    }

    // Basic validation
    const basicResult = validator.validateBasic(command, playerState);
    if (basicResult !== ValidationResult.VALID) {
      return basicResult;
    }

    // Physics validation
    const physicsResult = this.validatePhysics(command, playerState);
    if (physicsResult !== ValidationResult.VALID) {
      return physicsResult;
    }

    // Timing validation
    const timingResult = this.validateTiming(command, playerState);
    if (timingResult !== ValidationResult.VALID) {
      return timingResult;
    }

    // Statistical anomaly detection
    this.anomalyDetector.recordCommand(command, playerState);

    return ValidationResult.VALID;
  }

  validatePhysics(command: ClientCommand, playerState: PlayerState): ValidationResult {
    if (command.type === CommandType.MOVE) {
      const moveCommand = command as MoveCommand;
      const maxSpeed = playerState.getMaxSpeed();
      const deltaTime = (command.timestamp - playerState.lastMoveTime) / 1000;

      const maxDistance = maxSpeed * deltaTime;
      const actualDistance = moveCommand.position.distance(playerState.position);

      if (actualDistance > maxDistance * 1.1) { // 10% tolerance
        return ValidationResult.SPEED_HACK;
      }
    }

    return ValidationResult.VALID;
  }
}
```

### 2. Anomaly Detection

```typescript
class AnomalyDetector {
  private playerProfiles: Map<PlayerID, PlayerProfile>;
  private suspicionThreshold: number = 0.8;

  recordCommand(command: ClientCommand, playerState: PlayerState): void {
    const profile = this.getOrCreateProfile(playerState.playerId);

    // Update command frequency statistics
    profile.commandFrequency.record(command.type, command.timestamp);

    // Update accuracy statistics
    if (command.type === CommandType.SHOOT) {
      profile.accuracy.record(command.hit);
    }

    // Update reaction time statistics
    profile.reactionTime.record(command.reactionTime);

    // Check for anomalies
    const suspicionLevel = this.calculateSuspicion(profile);
    if (suspicionLevel > this.suspicionThreshold) {
      this.flagPlayer(playerState.playerId, suspicionLevel);
    }
  }

  calculateSuspicion(profile: PlayerProfile): number {
    let suspicion = 0;

    // Check for inhuman accuracy
    if (profile.accuracy.getAverage() > 0.95) {
      suspicion += 0.3;
    }

    // Check for inhuman reaction times
    if (profile.reactionTime.getAverage() < 50) { // ms
      suspicion += 0.4;
    }

    // Check for impossible command frequency
    if (profile.commandFrequency.exceedsHumanLimits()) {
      suspicion += 0.5;
    }

    return Math.min(suspicion, 1.0);
  }
}
```

## Security Architecture

### 1. Encryption and Authentication

```typescript
class SecurityLayer {
  private keyExchange: KeyExchangeProtocol;
  private encryption: SymmetricEncryption;
  private authentication: AuthenticationProvider;

  establishSecureConnection(clientId: string): SecureConnection {
    // Perform key exchange
    const sharedSecret = this.keyExchange.performExchange(clientId);

    // Derive encryption keys
    const encryptionKey = this.deriveKey(sharedSecret, 'encryption');
    const authenticationKey = this.deriveKey(sharedSecret, 'authentication');

    // Create secure connection
    return new SecureConnection(clientId, encryptionKey, authenticationKey);
  }

  encryptPacket(packet: Packet, connection: SecureConnection): EncryptedPacket {
    // Add authentication tag
    const authTag = this.generateAuthTag(packet, connection.authKey);

    // Encrypt payload
    const encryptedPayload = this.encryption.encrypt(
      packet.payload,
      connection.encKey
    );

    return {
      header: packet.header,
      payload: encryptedPayload,
      authTag: authTag
    };
  }
}
```

### 2. DDoS Protection

```typescript
class DDoSProtection {
  private rateLimiter: RateLimiter;
  private connectionThrottler: ConnectionThrottler;
  private ipWhitelist: Set<string>;
  private ipBlacklist: Set<string>;

  shouldAcceptConnection(clientIP: string): boolean {
    // Check blacklist
    if (this.ipBlacklist.has(clientIP)) {
      return false;
    }

    // Check whitelist
    if (this.ipWhitelist.has(clientIP)) {
      return true;
    }

    // Check rate limits
    if (!this.rateLimiter.isAllowed(clientIP)) {
      this.temporaryBlock(clientIP);
      return false;
    }

    // Check connection count
    if (!this.connectionThrottler.canAccept(clientIP)) {
      return false;
    }

    return true;
  }

  detectDDoSAttack(): boolean {
    const connectionRate = this.connectionThrottler.getCurrentRate();
    const packetRate = this.rateLimiter.getCurrentPacketRate();

    return connectionRate > this.connectionThreshold ||
           packetRate > this.packetThreshold;
  }
}
```

## Mobile Network Optimization

### 1. Adaptive Bandwidth Management

```typescript
class AdaptiveBandwidthManager {
  private bandwidthMonitor: BandwidthMonitor;
  private qualityAdjuster: QualityAdjuster;
  private compressionLevel: number = 1;

  adjustForBandwidth(): void {
    const currentBandwidth = this.bandwidthMonitor.getCurrentBandwidth();
    const targetBandwidth = this.calculateTargetBandwidth();

    if (currentBandwidth < targetBandwidth * 0.8) {
      // Reduce quality to save bandwidth
      this.reduceNetworkQuality();
    } else if (currentBandwidth > targetBandwidth * 1.2) {
      // Increase quality if bandwidth allows
      this.increaseNetworkQuality();
    }
  }

  reduceNetworkQuality(): void {
    // Increase update intervals
    this.networkUpdateRate = Math.max(this.networkUpdateRate * 0.8, 10);

    // Increase compression
    this.compressionLevel = Math.min(this.compressionLevel + 1, 5);

    // Reduce precision of floating point values
    this.floatPrecision = Math.max(this.floatPrecision - 1, 1);

    // Reduce entity update range
    this.entityUpdateRange *= 0.9;
  }
}
```

### 2. Connection Recovery

```typescript
class ConnectionRecoverySystem {
  private reconnectionAttempts: number = 0;
  private maxReconnectionAttempts: number = 5;
  private backoffDelay: number = 1000; // ms

  handleConnectionLoss(): void {
    this.saveLocalState();
    this.attemptReconnection();
  }

  attemptReconnection(): void {
    if (this.reconnectionAttempts >= this.maxReconnectionAttempts) {
      this.handleReconnectionFailure();
      return;
    }

    this.reconnectionAttempts++;
    const delay = this.backoffDelay * Math.pow(2, this.reconnectionAttempts - 1);

    setTimeout(() => {
      this.networkClient.connect()
        .then(() => this.onReconnectionSuccess())
        .catch(() => this.attemptReconnection());
    }, delay);
  }

  onReconnectionSuccess(): void {
    this.reconnectionAttempts = 0;
    this.synchronizeState();
    this.resumeGameplay();
  }
}
```

This networking architecture ensures secure, efficient, and fair multiplayer gameplay while providing excellent performance on mobile devices and protecting against cheating and network attacks.