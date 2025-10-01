# Component Architecture - Asteroids Royale 3D

## Overview

This document defines the detailed component architecture for Asteroids Royale 3D, including component relationships, interfaces, and integration patterns. The architecture follows Entity-Component-System (ECS) principles with clear separation of concerns.

## Core Component Hierarchy

```
┌─────────────────────────────────────────────────────────────────┐
│                    COMPONENT ARCHITECTURE                       │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   GAME ENGINE CORE                          │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │   Entity    │  │ Component   │  │      System         │ │ │
│  │  │  Manager    │  │  Registry   │  │     Manager         │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • Creation  │  │ • Storage   │  │ • Update Loop       │ │ │
│  │  │ • Lifecycle │  │ • Queries   │  │ • Dependencies      │ │ │
│  │  │ • IDs       │  │ • Events    │  │ • Scheduling        │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   CORE COMPONENTS                           │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │ Transform   │  │   Physics   │  │      Rendering      │ │ │
│  │  │ Component   │  │ Component   │  │     Component       │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • Position  │  │ • Velocity  │  │ • Mesh/Model        │ │ │
│  │  │ • Rotation  │  │ • Forces    │  │ • Materials         │ │ │
│  │  │ • Scale     │  │ • Mass      │  │ • Animations        │ │ │
│  │  │ • Matrix    │  │ • Collision │  │ • LOD Levels        │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   GAME COMPONENTS                           │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │   Player    │  │   Weapon    │  │      Health         │ │ │
│  │  │ Component   │  │ Component   │  │     Component       │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • ID        │  │ • Type      │  │ • Current HP        │ │ │
│  │  │ • Name      │  │ • Damage    │  │ • Max HP            │ │ │
│  │  │ • Score     │  │ • Range     │  │ • Regeneration      │ │ │
│  │  │ • Level     │  │ • Cooldown  │  │ • Shields           │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────────┐ │
│  │                   SYSTEM COMPONENTS                         │ │
│  │                                                             │ │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐ │ │
│  │  │  Network    │  │    Input    │  │      Audio          │ │ │
│  │  │ Component   │  │ Component   │  │     Component       │ │ │
│  │  │             │  │             │  │                     │ │ │
│  │  │ • Client ID │  │ • Commands  │  │ • Sound Effects     │ │ │
│  │  │ • State     │  │ • Gestures  │  │ • Music             │ │ │
│  │  │ • Sync      │  │ • Touch     │  │ • 3D Positioning    │ │ │
│  │  │ • Prediction│  │ • Haptic    │  │ • Volume Control    │ │ │
│  │  └─────────────┘  └─────────────┘  └─────────────────────┘ │ │
│  └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

## Component Definitions

### Core Engine Components

#### 1. Transform Component
```typescript
interface TransformComponent {
  position: Vector3;
  rotation: Quaternion;
  scale: Vector3;
  localMatrix: Matrix4x4;
  worldMatrix: Matrix4x4;
  parent?: EntityID;
  children: EntityID[];
  isDirty: boolean;
}
```

**Responsibilities:**
- Spatial positioning and orientation
- Hierarchical transformations
- Matrix calculations and caching
- Change detection for optimization

**Integration Points:**
- Physics System: Position/rotation updates
- Rendering System: World matrix for drawing
- Network System: Position synchronization

#### 2. Physics Component
```typescript
interface PhysicsComponent {
  velocity: Vector3;
  acceleration: Vector3;
  angularVelocity: Vector3;
  mass: number;
  drag: number;
  bounds: BoundingBox;
  collisionLayer: number;
  collisionMask: number;
  isStatic: boolean;
  isTrigger: boolean;
}
```

**Responsibilities:**
- Motion dynamics and forces
- Collision detection data
- Physics simulation parameters
- Spatial partitioning information

**Integration Points:**
- Transform Component: Position updates
- Collision System: Bounds checking
- Network System: Movement prediction

#### 3. Rendering Component
```typescript
interface RenderingComponent {
  mesh: MeshHandle;
  materials: MaterialHandle[];
  lodLevels: LODLevel[];
  currentLOD: number;
  cullingMask: number;
  renderQueue: number;
  isVisible: boolean;
  bounds: BoundingBox;
  animations?: AnimationController;
}
```

**Responsibilities:**
- Visual representation data
- Level-of-detail management
- Culling and optimization
- Animation state

**Integration Points:**
- Transform Component: World positioning
- Camera System: Visibility culling
- Performance Manager: LOD selection

### Game Logic Components

#### 4. Player Component
```typescript
interface PlayerComponent {
  playerID: string;
  displayName: string;
  score: number;
  level: number;
  experience: number;
  kills: number;
  deaths: number;
  isLocalPlayer: boolean;
  team?: TeamID;
  powerups: PowerupType[];
}
```

**Responsibilities:**
- Player identification and stats
- Progression tracking
- Team assignment
- Powerup management

**Integration Points:**
- Network System: Player synchronization
- UI System: Score/stats display
- Match System: Team balancing

#### 5. Weapon Component
```typescript
interface WeaponComponent {
  weaponType: WeaponType;
  damage: number;
  range: number;
  fireRate: number;
  ammunition: number;
  maxAmmo: number;
  reloadTime: number;
  lastFired: number;
  projectileSpeed: number;
  spread: number;
  isAutomatic: boolean;
}
```

**Responsibilities:**
- Weapon characteristics and state
- Ammunition management
- Firing mechanics
- Damage calculations

**Integration Points:**
- Input System: Fire commands
- Projectile System: Bullet creation
- Audio System: Weapon sounds

#### 6. Health Component
```typescript
interface HealthComponent {
  currentHealth: number;
  maxHealth: number;
  shields: number;
  maxShields: number;
  shieldRegenRate: number;
  lastDamageTime: number;
  isInvulnerable: boolean;
  damageReduction: number;
  deathEffects: EffectID[];
}
```

**Responsibilities:**
- Health and shield management
- Damage calculation and reduction
- Death state handling
- Defensive mechanics

**Integration Points:**
- Combat System: Damage application
- UI System: Health bar updates
- Effect System: Death animations

### System Integration Components

#### 7. Network Component
```typescript
interface NetworkComponent {
  networkID: NetworkID;
  ownerID: PlayerID;
  authority: AuthorityType;
  syncFrequency: number;
  lastSyncTime: number;
  predictedState?: ComponentState;
  confirmedState: ComponentState;
  interpolationBuffer: StateBuffer[];
  isDirty: boolean;
}
```

**Responsibilities:**
- Network synchronization state
- Client prediction data
- Authority management
- State interpolation

**Integration Points:**
- All Synchronized Components
- Prediction System: State forecasting
- Authority System: Ownership validation

#### 8. Input Component
```typescript
interface InputComponent {
  inputType: InputType;
  touchSensitivity: number;
  gestureThresholds: GestureConfig;
  commandBuffer: InputCommand[];
  lastInputTime: number;
  hapticFeedback: boolean;
  deadZones: DeadZoneConfig;
  customBindings: InputBinding[];
}
```

**Responsibilities:**
- Input configuration and state
- Command buffering
- Gesture recognition settings
- Haptic feedback control

**Integration Points:**
- Movement System: Navigation commands
- Weapon System: Fire commands
- UI System: Menu interactions

#### 9. Audio Component
```typescript
interface AudioComponent {
  audioSources: AudioSource[];
  volume: number;
  pitch: number;
  spatialBlend: number;
  dopplerLevel: number;
  rolloffMode: AudioRolloffMode;
  minDistance: number;
  maxDistance: number;
  priority: number;
  effects: AudioEffect[];
}
```

**Responsibilities:**
- 3D audio positioning
- Sound effect management
- Audio parameter control
- Distance-based attenuation

**Integration Points:**
- Transform Component: 3D positioning
- Event System: Audio triggers
- Performance Manager: Audio quality

## System Architecture

### Core Systems

#### 1. Entity Management System
```typescript
class EntityManager {
  private entities: Map<EntityID, Entity>;
  private componentStores: Map<ComponentType, ComponentStore>;
  private entityQueries: EntityQuery[];

  createEntity(): EntityID;
  destroyEntity(id: EntityID): void;
  addComponent<T>(id: EntityID, component: T): void;
  removeComponent<T>(id: EntityID, type: ComponentType): void;
  getComponent<T>(id: EntityID, type: ComponentType): T;
  query(filter: ComponentFilter): EntityID[];
}
```

#### 2. Physics System
```typescript
class PhysicsSystem {
  private spatialGrid: SpatialGrid;
  private broadPhase: BroadPhase;
  private narrowPhase: NarrowPhase;

  update(deltaTime: number): void;
  addRigidBody(entity: EntityID): void;
  removeRigidBody(entity: EntityID): void;
  raycast(origin: Vector3, direction: Vector3): RaycastHit[];
  checkCollisions(): CollisionPair[];
}
```

#### 3. Rendering System
```typescript
class RenderingSystem {
  private renderQueue: RenderCommand[];
  private frustumCuller: FrustumCuller;
  private lodManager: LODManager;

  update(camera: Camera): void;
  cullObjects(camera: Camera): EntityID[];
  sortByDistance(entities: EntityID[]): void;
  render(renderCommands: RenderCommand[]): void;
  updateLOD(entity: EntityID, distance: number): void;
}
```

## Component Communication Patterns

### 1. Event-Driven Communication
```typescript
interface GameEvent {
  type: EventType;
  source: EntityID;
  target?: EntityID;
  data: EventData;
  timestamp: number;
}

class EventSystem {
  private listeners: Map<EventType, EventListener[]>;
  private eventQueue: GameEvent[];

  emit(event: GameEvent): void;
  subscribe(type: EventType, listener: EventListener): void;
  unsubscribe(type: EventType, listener: EventListener): void;
  processEvents(): void;
}
```

### 2. Component Queries
```typescript
interface ComponentQuery {
  required: ComponentType[];
  optional: ComponentType[];
  excluded: ComponentType[];

  matches(entity: Entity): boolean;
  getEntities(): EntityID[];
}

// Usage Examples:
const movableEntities = query({
  required: [TransformComponent, PhysicsComponent],
  excluded: [StaticComponent]
});

const renderableEntities = query({
  required: [TransformComponent, RenderingComponent],
  optional: [AnimationComponent]
});
```

### 3. Component Dependencies
```typescript
interface ComponentDependency {
  component: ComponentType;
  requiredComponents: ComponentType[];
  optionalComponents: ComponentType[];

  validateDependencies(entity: Entity): boolean;
  autoAddDependencies(entity: Entity): void;
}

// Example: WeaponComponent requires TransformComponent
const weaponDependency: ComponentDependency = {
  component: WeaponComponent,
  requiredComponents: [TransformComponent],
  optionalComponents: [AudioComponent, EffectComponent]
};
```

## Performance Optimization

### 1. Component Pooling
```typescript
class ComponentPool<T> {
  private available: T[];
  private inUse: Set<T>;
  private factory: () => T;

  acquire(): T;
  release(component: T): void;
  preAllocate(count: number): void;
  cleanup(): void;
}
```

### 2. Batch Processing
```typescript
class BatchProcessor {
  private batches: Map<SystemType, EntityID[]>;
  private batchSize: number;

  addToBatch(system: SystemType, entity: EntityID): void;
  processBatch(system: SystemType): void;
  clearBatches(): void;
}
```

### 3. Memory Layout Optimization
```typescript
// Structure of Arrays (SoA) for cache efficiency
class TransformComponentStore {
  private positions: Float32Array;
  private rotations: Float32Array;
  private scales: Float32Array;
  private matrices: Float32Array;
  private entityCount: number;

  getPosition(index: number): Vector3;
  setPosition(index: number, pos: Vector3): void;
  updateMatrices(startIndex: number, count: number): void;
}
```

## Mobile-Specific Optimizations

### 1. Adaptive Component System
```typescript
class AdaptiveComponentManager {
  private performanceLevel: PerformanceLevel;
  private componentLimits: Map<ComponentType, number>;

  adjustComponentLimits(level: PerformanceLevel): void;
  prioritizeComponents(entities: EntityID[]): EntityID[];
  disableNonEssentialComponents(): void;
  enableComponentsGradually(): void;
}
```

### 2. Battery-Aware Processing
```typescript
class BatteryAwareSystem {
  private batteryLevel: number;
  private thermalState: ThermalState;
  private updateFrequencies: Map<SystemType, number>;

  adjustUpdateFrequency(system: SystemType): void;
  pauseNonCriticalSystems(): void;
  resumeAllSystems(): void;
  monitorThermalState(): void;
}
```

## Integration Patterns

### 1. Component Lifecycle
```typescript
interface ComponentLifecycle {
  onAdded(entity: EntityID): void;
  onRemoved(entity: EntityID): void;
  onEnabled(entity: EntityID): void;
  onDisabled(entity: EntityID): void;
  onDestroyed(entity: EntityID): void;
}
```

### 2. System Dependencies
```typescript
class SystemDependencyGraph {
  private dependencies: Map<SystemType, SystemType[]>;
  private executionOrder: SystemType[];

  addDependency(system: SystemType, dependency: SystemType): void;
  resolveExecutionOrder(): SystemType[];
  validateDependencies(): boolean;
}
```

### 3. Cross-System Communication
```typescript
interface SystemMessage {
  source: SystemType;
  target: SystemType;
  messageType: MessageType;
  data: MessageData;
}

class InterSystemCommunication {
  private messageQueue: SystemMessage[];
  private handlers: Map<MessageType, MessageHandler>;

  sendMessage(message: SystemMessage): void;
  registerHandler(type: MessageType, handler: MessageHandler): void;
  processMessages(): void;
}
```

## Component State Management

### 1. State Synchronization
```typescript
interface ComponentState {
  serialize(): Buffer;
  deserialize(buffer: Buffer): void;
  getDelta(previousState: ComponentState): Buffer;
  applyDelta(delta: Buffer): void;
  interpolate(targetState: ComponentState, alpha: number): void;
}
```

### 2. Rollback and Prediction
```typescript
class ComponentStateHistory {
  private stateHistory: Map<number, ComponentState>;
  private maxHistorySize: number;

  saveState(tick: number, state: ComponentState): void;
  getState(tick: number): ComponentState;
  rollbackToTick(tick: number): void;
  predictState(futureTick: number): ComponentState;
}
```

This component architecture provides a solid foundation for the modular, scalable design of Asteroids Royale 3D, ensuring clear separation of concerns while maintaining high performance on mobile devices.