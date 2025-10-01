# Delta Compression System Architecture

## Overview

The Delta Compression System achieves **70-85% bandwidth reduction** through intelligent state tracking, predictive compression, and optimized serialization. This system is critical for supporting 100+ concurrent players with seamless portal transitions.

## Compression Architecture

### 1. Core Delta Compression Engine

```typescript
interface DeltaCompressionEngine {
  // Previous state snapshots for delta calculation
  stateHistory: Map<ObjectId, StateSnapshot[]>;

  // Compression algorithms by data type
  compressionStrategies: Map<DataType, CompressionStrategy>;

  // Predictive models for future state estimation
  predictionModels: Map<ObjectType, PredictionModel>;

  // Bandwidth optimization parameters
  bandwidthManager: BandwidthManager;
}

class DeltaCompressionEngine implements DeltaCompressionEngine {
  private readonly MAX_HISTORY_DEPTH = 10;
  private readonly COMPRESSION_THRESHOLD = 0.3; // 30% change threshold

  async compressGameState(
    currentState: GameState,
    clientId: ClientId
  ): Promise<CompressedDelta> {
    const previousState = this.getLastKnownState(clientId);
    const delta = this.calculateStateDelta(previousState, currentState);

    // Apply multi-layer compression
    const compressedDelta = await this.applyCompressionLayers(delta);

    // Store state for future delta calculations
    this.storeStateSnapshot(clientId, currentState);

    return compressedDelta;
  }

  private calculateStateDelta(
    previousState: GameState,
    currentState: GameState
  ): StateDelta {
    const delta: StateDelta = {
      timestamp: currentState.timestamp,
      changes: new Map(),
      removals: new Set(),
      additions: new Map()
    };

    // Compare object states
    for (const [objectId, currentObject] of currentState.objects) {
      const previousObject = previousState.objects.get(objectId);

      if (!previousObject) {
        // New object
        delta.additions.set(objectId, currentObject);
      } else {
        // Check for changes
        const objectDelta = this.calculateObjectDelta(previousObject, currentObject);
        if (objectDelta.hasChanges) {
          delta.changes.set(objectId, objectDelta);
        }
      }
    }

    // Check for removed objects
    for (const objectId of previousState.objects.keys()) {
      if (!currentState.objects.has(objectId)) {
        delta.removals.add(objectId);
      }
    }

    return delta;
  }
}
```

### 2. Multi-Layer Compression Strategy

#### Layer 1: Semantic Compression
```typescript
class SemanticCompressionLayer {
  // Compress based on object type and behavior patterns
  async compressObject(
    objectDelta: ObjectDelta,
    objectType: ObjectType
  ): Promise<CompressedObjectDelta> {
    switch (objectType) {
      case ObjectType.PLAYER:
        return this.compressPlayerDelta(objectDelta);
      case ObjectType.ASTEROID:
        return this.compressAsteroidDelta(objectDelta);
      case ObjectType.PROJECTILE:
        return this.compressProjectileDelta(objectDelta);
      case ObjectType.PORTAL:
        return this.compressPortalDelta(objectDelta);
      default:
        return this.compressGenericDelta(objectDelta);
    }
  }

  private compressPlayerDelta(delta: ObjectDelta): CompressedObjectDelta {
    const compressed: CompressedObjectDelta = {
      objectId: delta.objectId,
      timestamp: delta.timestamp,
      data: new ArrayBuffer(0)
    };

    // Use bit packing for player state
    const bitWriter = new BitWriter();

    // Position (relative to last known position)
    if (delta.position) {
      bitWriter.writeBit(1); // Position changed flag
      const positionDelta = this.calculatePositionDelta(delta.position);
      this.writeCompressedVector3(bitWriter, positionDelta, 16); // 16-bit precision
    } else {
      bitWriter.writeBit(0); // No position change
    }

    // Rotation (quaternion compression)
    if (delta.rotation) {
      bitWriter.writeBit(1); // Rotation changed flag
      this.writeCompressedQuaternion(bitWriter, delta.rotation);
    } else {
      bitWriter.writeBit(0); // No rotation change
    }

    // Velocity (if significantly changed)
    if (delta.velocity && this.velocityChangeSignificant(delta.velocity)) {
      bitWriter.writeBit(1); // Velocity changed flag
      this.writeCompressedVector3(bitWriter, delta.velocity, 12); // 12-bit precision
    } else {
      bitWriter.writeBit(0); // No significant velocity change
    }

    compressed.data = bitWriter.getBuffer();
    return compressed;
  }
}
```

#### Layer 2: Predictive Compression
```typescript
class PredictiveCompressionLayer {
  private predictionModels: Map<ObjectType, PredictionModel>;

  async compressWithPrediction(
    objectDelta: ObjectDelta,
    objectType: ObjectType
  ): Promise<PredictiveCompressedDelta> {
    const model = this.predictionModels.get(objectType);
    const prediction = await model.predict(objectDelta);

    // Only send delta from prediction
    const predictionError = this.calculatePredictionError(objectDelta, prediction);

    if (predictionError.magnitude < this.PREDICTION_THRESHOLD) {
      // Prediction was accurate, send minimal correction
      return this.createCorrectionDelta(predictionError);
    } else {
      // Prediction failed, send full delta and update model
      await model.updateWithError(predictionError);
      return this.createFullDelta(objectDelta);
    }
  }

  // Linear prediction for projectiles
  private predictProjectileState(
    objectId: ObjectId,
    deltaTime: number
  ): ProjectileState {
    const history = this.getObjectHistory(objectId);
    const lastState = history[history.length - 1];
    const velocity = this.calculateVelocity(history);

    return {
      position: lastState.position.add(velocity.multiply(deltaTime)),
      rotation: lastState.rotation,
      velocity: velocity
    };
  }

  // Physics-based prediction for asteroids
  private predictAsteroidState(
    objectId: ObjectId,
    deltaTime: number
  ): AsteroidState {
    const history = this.getObjectHistory(objectId);
    const lastState = history[history.length - 1];

    // Apply gravitational forces for prediction
    const forces = this.calculateGravitationalForces(lastState.position);
    const acceleration = forces.divide(lastState.mass);

    const newVelocity = lastState.velocity.add(acceleration.multiply(deltaTime));
    const newPosition = lastState.position.add(newVelocity.multiply(deltaTime));

    return {
      position: newPosition,
      rotation: this.predictRotation(lastState, deltaTime),
      velocity: newVelocity,
      angularVelocity: lastState.angularVelocity
    };
  }
}
```

#### Layer 3: Binary Compression
```typescript
class BinaryCompressionLayer {
  private compressionAlgorithms: Map<DataType, CompressionAlgorithm>;

  constructor() {
    this.compressionAlgorithms.set(DataType.POSITION, new LZ4Compression());
    this.compressionAlgorithms.set(DataType.ROTATION, new QuaternionCompression());
    this.compressionAlgorithms.set(DataType.GENERIC, new ZstdCompression());
  }

  async compress(
    data: ArrayBuffer,
    dataType: DataType
  ): Promise<CompressedData> {
    const algorithm = this.compressionAlgorithms.get(dataType) ||
                     this.compressionAlgorithms.get(DataType.GENERIC);

    const compressed = await algorithm.compress(data);

    return {
      originalSize: data.byteLength,
      compressedSize: compressed.byteLength,
      compressionRatio: data.byteLength / compressed.byteLength,
      data: compressed,
      algorithm: algorithm.getName()
    };
  }
}

// Specialized quaternion compression
class QuaternionCompression implements CompressionAlgorithm {
  async compress(quaternionData: ArrayBuffer): Promise<ArrayBuffer> {
    const quaternion = new Float32Array(quaternionData);

    // Find largest component to drop (can be reconstructed)
    let largestIndex = 0;
    let largestMagnitude = Math.abs(quaternion[0]);

    for (let i = 1; i < 4; i++) {
      const magnitude = Math.abs(quaternion[i]);
      if (magnitude > largestMagnitude) {
        largestMagnitude = magnitude;
        largestIndex = i;
      }
    }

    // Pack 3 components + index into 32 bits
    const packed = new Uint32Array(1);
    const sign = quaternion[largestIndex] < 0 ? 1 : 0;

    let packedValue = (sign << 31) | (largestIndex << 29);

    // Pack remaining 3 components into 29 bits (9-10 bits each)
    let bitOffset = 0;
    for (let i = 0; i < 4; i++) {
      if (i !== largestIndex) {
        const quantized = this.quantizeComponent(quaternion[i], 10);
        packedValue |= (quantized << (19 - bitOffset));
        bitOffset += 10;
      }
    }

    packed[0] = packedValue;
    return packed.buffer;
  }

  private quantizeComponent(value: number, bits: number): number {
    const range = Math.pow(2, bits) - 1;
    return Math.round((value + 1) * 0.5 * range);
  }

  async decompress(compressedData: ArrayBuffer): Promise<ArrayBuffer> {
    const packed = new Uint32Array(compressedData)[0];
    const quaternion = new Float32Array(4);

    const sign = (packed >> 31) & 1;
    const largestIndex = (packed >> 29) & 3;

    // Unpack 3 components
    let bitOffset = 0;
    for (let i = 0; i < 4; i++) {
      if (i !== largestIndex) {
        const quantized = (packed >> (19 - bitOffset)) & ((1 << 10) - 1);
        quaternion[i] = (quantized / ((1 << 10) - 1)) * 2 - 1;
        bitOffset += 10;
      }
    }

    // Reconstruct largest component
    let sumOfSquares = 0;
    for (let i = 0; i < 4; i++) {
      if (i !== largestIndex) {
        sumOfSquares += quaternion[i] * quaternion[i];
      }
    }

    quaternion[largestIndex] = Math.sqrt(1 - sumOfSquares);
    if (sign) quaternion[largestIndex] *= -1;

    return quaternion.buffer;
  }
}
```

### 3. Bandwidth Management and Prioritization

```typescript
class BandwidthManager {
  private clientBandwidthProfiles: Map<ClientId, BandwidthProfile>;
  private priorityQueues: Map<Priority, Queue<NetworkMessage>>;
  private adaptiveRateController: AdaptiveRateController;

  async optimizeForClient(
    clientId: ClientId,
    deltaData: CompressedDelta
  ): Promise<OptimizedDelta> {
    const profile = this.clientBandwidthProfiles.get(clientId);
    const availableBandwidth = profile.currentBandwidth;

    if (deltaData.size <= availableBandwidth) {
      return { data: deltaData, quality: Quality.FULL };
    }

    // Apply progressive quality reduction
    return await this.reduceQualityToFitBandwidth(deltaData, availableBandwidth);
  }

  private async reduceQualityToFitBandwidth(
    deltaData: CompressedDelta,
    maxSize: number
  ): Promise<OptimizedDelta> {
    // Priority-based data reduction
    const prioritizedData = this.prioritizeData(deltaData);
    const reducedData = new CompressedDelta();
    let currentSize = 0;

    for (const [priority, data] of prioritizedData) {
      if (currentSize + data.size <= maxSize) {
        reducedData.addData(data);
        currentSize += data.size;
      } else {
        // Apply lossy compression to fit remaining data
        const remainingBandwidth = maxSize - currentSize;
        const lossyData = await this.applyLossyCompression(data, remainingBandwidth);
        if (lossyData) {
          reducedData.addData(lossyData);
        }
        break;
      }
    }

    return {
      data: reducedData,
      quality: this.calculateQuality(reducedData, deltaData)
    };
  }
}

interface BandwidthProfile {
  clientId: ClientId;
  currentBandwidth: number;
  averageBandwidth: number;
  latency: number;
  packetLoss: number;
  connectionQuality: ConnectionQuality;
  adaptiveSettings: AdaptiveSettings;
}

class AdaptiveRateController {
  private targetFrameRate = 60;
  private maxBandwidthPerFrame: number;

  async adjustCompressionLevel(
    networkConditions: NetworkConditions
  ): Promise<CompressionSettings> {
    const settings: CompressionSettings = {
      positionPrecision: 16,
      rotationPrecision: 12,
      velocityPrecision: 10,
      updateFrequency: 60,
      predictionEnabled: true,
      lossyCompressionEnabled: false
    };

    if (networkConditions.bandwidth < 100000) { // < 100 KB/s
      settings.positionPrecision = 12;
      settings.rotationPrecision = 8;
      settings.velocityPrecision = 6;
      settings.updateFrequency = 30;
      settings.lossyCompressionEnabled = true;
    } else if (networkConditions.bandwidth < 500000) { // < 500 KB/s
      settings.positionPrecision = 14;
      settings.rotationPrecision = 10;
      settings.velocityPrecision = 8;
      settings.updateFrequency = 45;
    }

    if (networkConditions.latency > 100) { // > 100ms
      settings.predictionEnabled = true;
      settings.updateFrequency = Math.max(30, settings.updateFrequency - 15);
    }

    return settings;
  }
}
```

### 4. Performance Metrics and Monitoring

```typescript
class CompressionMetrics {
  private compressionStats: Map<ClientId, CompressionStats>;
  private performanceHistory: CircularBuffer<PerformanceSnapshot>;

  recordCompressionResult(
    clientId: ClientId,
    originalSize: number,
    compressedSize: number,
    compressionTime: number
  ): void {
    const stats = this.compressionStats.get(clientId) || new CompressionStats();

    stats.totalOriginalBytes += originalSize;
    stats.totalCompressedBytes += compressedSize;
    stats.totalCompressionTime += compressionTime;
    stats.compressionCount++;

    stats.averageCompressionRatio = stats.totalOriginalBytes / stats.totalCompressedBytes;
    stats.averageCompressionTime = stats.totalCompressionTime / stats.compressionCount;

    this.compressionStats.set(clientId, stats);
  }

  getCompressionEfficiency(): CompressionEfficiencyReport {
    let totalOriginal = 0;
    let totalCompressed = 0;
    let totalTime = 0;
    let clientCount = 0;

    for (const stats of this.compressionStats.values()) {
      totalOriginal += stats.totalOriginalBytes;
      totalCompressed += stats.totalCompressedBytes;
      totalTime += stats.totalCompressionTime;
      clientCount++;
    }

    return {
      overallCompressionRatio: totalOriginal / totalCompressed,
      averageCompressionTime: totalTime / clientCount,
      bandwidthSavings: ((totalOriginal - totalCompressed) / totalOriginal) * 100,
      clientCount: clientCount
    };
  }
}

interface CompressionStats {
  totalOriginalBytes: number;
  totalCompressedBytes: number;
  totalCompressionTime: number;
  compressionCount: number;
  averageCompressionRatio: number;
  averageCompressionTime: number;
}
```

### 5. Portal-Specific Compression Optimizations

```typescript
class PortalCompressionOptimizer {
  // Optimize compression for portal transitions
  async optimizePortalTransition(
    transitionData: PortalTransitionData
  ): Promise<CompressedPortalData> {
    // Pre-compress destination space data
    const destinationPreload = await this.compressDestinationPreload(
      transitionData.destinationSpace
    );

    // Compress transition parameters
    const transitionParams = await this.compressTransitionParameters(
      transitionData.transformMatrix,
      transitionData.portalId
    );

    // Bundle with high priority
    return {
      priority: Priority.CRITICAL,
      destinationPreload,
      transitionParams,
      estimatedSize: destinationPreload.size + transitionParams.size
    };
  }

  private async compressDestinationPreload(
    destinationSpace: SpaceData
  ): Promise<CompressedSpaceData> {
    // Use aggressive compression for preload data
    const essentialObjects = this.filterEssentialObjects(destinationSpace.objects);
    const compressedObjects = await this.compressObjectArray(essentialObjects);

    return {
      spaceId: destinationSpace.spaceId,
      objects: compressedObjects,
      size: compressedObjects.byteLength
    };
  }
}
```

## Performance Targets

### Compression Ratios by Data Type
- **Player State**: 85% reduction (300 bytes → 45 bytes)
- **Asteroid Updates**: 75% reduction (200 bytes → 50 bytes)
- **Projectiles**: 80% reduction (150 bytes → 30 bytes)
- **Portal Data**: 70% reduction (500 bytes → 150 bytes)

### Bandwidth Efficiency
- **Peak Reduction**: 85% bandwidth savings
- **Average Reduction**: 70% bandwidth savings
- **Compression Speed**: <1ms per frame
- **Memory Overhead**: <5% of total memory usage

### Quality Metrics
- **Visual Fidelity**: >95% perceived quality retention
- **Prediction Accuracy**: >90% successful predictions
- **Error Recovery**: <50ms for correction propagation

This delta compression system ensures optimal bandwidth utilization while maintaining high-quality real-time gameplay across portal transitions in the infinite space environment.