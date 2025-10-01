# System Integration Diagrams
## Asteroids Royale 3D - Architecture Visualization

This document provides comprehensive architecture diagrams showing how all systems integrate and communicate within the Asteroids Royale 3D game.

---

## 1. High-Level System Architecture

```mermaid
graph TB
    subgraph "Core Systems"
        Bootstrap[Bootstrap Manager]
        ServiceLocator[Service Locator]
        EventBus[Event Bus]
        Memory[Memory Manager]
    end

    subgraph "Input Systems"
        InputManager[Input Manager]
        GestureSystem[Gesture System]
        MobileInput[Mobile Input]
        NetworkInput[Network Input Sync]
    end

    subgraph "Game Logic"
        GameManager[Game Manager]
        StateManager[State Manager]
        SpawnSystem[Spawn System]
        ScoreSystem[Score System]
    end

    subgraph "Physics & Simulation"
        PhysicsEngine[Physics Engine]
        CollisionSystem[Collision System]
        PortalSystem[Portal System]
        PredictionEngine[Client Prediction]
    end

    subgraph "Rendering"
        Zone3D[Zone3D Engine]
        CameraSystem[Camera System]
        VFXSystem[VFX System]
        UIRenderer[UI Renderer]
    end

    subgraph "AI Systems"
        AIManager[AI Manager]
        BehaviorTrees[Behavior Trees]
        NavigationSystem[Navigation System]
        TacticalSystem[Tactical AI]
    end

    subgraph "Network Layer"
        NetworkManager[Network Manager]
        StateSync[State Sync]
        Reconciliation[Reconciliation]
        InterpolationBuffer[Interpolation Buffer]
    end

    subgraph "Performance"
        MetricsCollector[Metrics Collector]
        PerformanceMonitor[Performance Monitor]
        AdaptiveQuality[Adaptive Quality]
        BatteryManager[Battery Manager]
    end

    Bootstrap --> ServiceLocator
    ServiceLocator --> GameManager
    ServiceLocator --> InputManager
    ServiceLocator --> PhysicsEngine
    ServiceLocator --> Zone3D
    ServiceLocator --> NetworkManager
    ServiceLocator --> AIManager
    ServiceLocator --> MetricsCollector

    EventBus <--> GameManager
    EventBus <--> InputManager
    EventBus <--> PhysicsEngine
    EventBus <--> NetworkManager
    EventBus <--> AIManager

    InputManager --> GestureSystem
    InputManager --> MobileInput
    InputManager --> NetworkInput

    GameManager --> StateManager
    GameManager --> SpawnSystem
    GameManager --> ScoreSystem

    PhysicsEngine --> CollisionSystem
    PhysicsEngine --> PortalSystem
    PhysicsEngine --> PredictionEngine

    Zone3D --> CameraSystem
    Zone3D --> VFXSystem
    Zone3D --> UIRenderer

    AIManager --> BehaviorTrees
    AIManager --> NavigationSystem
    AIManager --> TacticalSystem

    NetworkManager --> StateSync
    NetworkManager --> Reconciliation
    NetworkManager --> InterpolationBuffer

    MetricsCollector --> PerformanceMonitor
    PerformanceMonitor --> AdaptiveQuality
    PerformanceMonitor --> BatteryManager

    Memory -.->|"Pooling"| SpawnSystem
    Memory -.->|"Pooling"| VFXSystem
```

**Integration Points:**
- **ServiceLocator**: Central registry for all major systems
- **EventBus**: Decoupled communication between systems
- **Memory Manager**: Object pooling for performance optimization

**Performance Considerations:**
- Event bus prevents tight coupling and allows async communication
- Service locator enables lazy initialization
- Memory pooling reduces GC pressure

---

## 2. Component Hierarchy (Unity Structure)

```mermaid
graph TD
    subgraph "MonoBehaviour Components"
        Bootstrap[BootstrapManager<br/>MonoBehaviour]
        GameMgr[GameManager<br/>MonoBehaviour]
        InputMgr[InputManager<br/>MonoBehaviour]
        NetworkMgr[NetworkManager<br/>MonoBehaviour]
        AIMgr[AIManager<br/>MonoBehaviour]
    end

    subgraph "Pure C# Services"
        ServiceLoc[ServiceLocator<br/>Static]
        EventBus[EventBus<br/>Singleton]
        MemoryMgr[MemoryManager<br/>Service]
        PhysicsEng[PhysicsEngine<br/>Service]
        MetricsCol[MetricsCollector<br/>Service]
    end

    subgraph "Entity Components"
        PlayerController[PlayerController<br/>MonoBehaviour]
        AsteroidBehavior[AsteroidBehavior<br/>MonoBehaviour]
        ProjectileBehavior[ProjectileBehavior<br/>MonoBehaviour]
        AIController[AIController<br/>MonoBehaviour]
        PortalBehavior[PortalBehavior<br/>MonoBehaviour]
    end

    subgraph "UI Components"
        UIController[UIController<br/>MonoBehaviour]
        HUDManager[HUDManager<br/>MonoBehaviour]
        TouchControls[TouchControls<br/>MonoBehaviour]
        MenuSystem[MenuSystem<br/>MonoBehaviour]
    end

    Bootstrap --> ServiceLoc
    Bootstrap --> EventBus
    Bootstrap --> GameMgr

    GameMgr --> InputMgr
    GameMgr --> NetworkMgr
    GameMgr --> AIMgr

    ServiceLoc -.->|"Registers"| MemoryMgr
    ServiceLoc -.->|"Registers"| PhysicsEng
    ServiceLoc -.->|"Registers"| MetricsCol

    GameMgr --> PlayerController
    GameMgr --> AsteroidBehavior
    GameMgr --> PortalBehavior

    InputMgr --> TouchControls

    AIMgr --> AIController

    UIController --> HUDManager
    UIController --> MenuSystem

    PlayerController -.->|"Uses"| PhysicsEng
    AsteroidBehavior -.->|"Uses"| PhysicsEng
    ProjectileBehavior -.->|"Uses"| PhysicsEng
    AIController -.->|"Uses"| PhysicsEng

    EventBus -.->|"Events"| PlayerController
    EventBus -.->|"Events"| AsteroidBehavior
    EventBus -.->|"Events"| UIController
```

**Design Patterns:**
- **MonoBehaviour**: Unity lifecycle management
- **Service Locator**: Dependency injection pattern
- **Singleton**: Event bus for global communication
- **Component**: Entity-component separation

**Dependencies:**
- Entity components depend on services via ServiceLocator
- UI components listen to game events via EventBus
- All physics interactions go through PhysicsEngine service

---

## 3. Service Layer Architecture

```mermaid
graph LR
    subgraph "Service Locator"
        Registry[Service Registry<br/>Dictionary<Type, IService>]
    end

    subgraph "Core Services"
        IService[IService Interface]

        PhysicsSvc[PhysicsService<br/>IPhysicsService]
        NetworkSvc[NetworkService<br/>INetworkService]
        InputSvc[InputService<br/>IInputService]
        AudioSvc[AudioService<br/>IAudioService]
        MemorySvc[MemoryService<br/>IMemoryService]
    end

    subgraph "Specialized Services"
        MetricsSvc[MetricsService<br/>IMetricsService]
        PerformanceSvc[PerformanceService<br/>IPerformanceService]
        SaveSvc[SaveService<br/>ISaveService]
        AnalyticsSvc[AnalyticsService<br/>IAnalyticsService]
    end

    subgraph "Consumers"
        GameLogic[Game Logic]
        Entities[Entity Components]
        Systems[Game Systems]
    end

    Registry -->|"Register"| PhysicsSvc
    Registry -->|"Register"| NetworkSvc
    Registry -->|"Register"| InputSvc
    Registry -->|"Register"| AudioSvc
    Registry -->|"Register"| MemorySvc
    Registry -->|"Register"| MetricsSvc
    Registry -->|"Register"| PerformanceSvc
    Registry -->|"Register"| SaveSvc
    Registry -->|"Register"| AnalyticsSvc

    IService <|.. PhysicsSvc
    IService <|.. NetworkSvc
    IService <|.. InputSvc
    IService <|.. AudioSvc
    IService <|.. MemorySvc
    IService <|.. MetricsSvc
    IService <|.. PerformanceSvc
    IService <|.. SaveSvc
    IService <|.. AnalyticsSvc

    GameLogic -.->|"Get<IService>()"| Registry
    Entities -.->|"Get<IService>()"| Registry
    Systems -.->|"Get<IService>()"| Registry
```

**Service Lifecycle:**
1. **Registration**: Services register during bootstrap
2. **Resolution**: Consumers request services by interface
3. **Lazy Loading**: Services instantiated on first request
4. **Cleanup**: Services disposed in reverse registration order

**Benefits:**
- **Testability**: Mock services for unit tests
- **Decoupling**: Components depend on interfaces, not implementations
- **Flexibility**: Swap implementations without changing consumers

---

## 4. Event Flow Diagram

```mermaid
sequenceDiagram
    participant Player
    participant Input
    participant EventBus
    participant Physics
    participant Network
    participant AI
    participant UI

    Player->>Input: Touch/Keyboard Input
    Input->>EventBus: Publish(InputEvent)

    EventBus->>Physics: OnInputEvent
    Physics->>Physics: Apply Forces
    Physics->>EventBus: Publish(MovementEvent)

    EventBus->>Network: OnMovementEvent
    Network->>Network: Queue State Update
    Network->>EventBus: Publish(NetworkSyncEvent)

    EventBus->>AI: OnMovementEvent
    AI->>AI: Update Perception
    AI->>EventBus: Publish(AIActionEvent)

    EventBus->>UI: OnMovementEvent
    EventBus->>UI: OnNetworkSyncEvent
    UI->>UI: Update HUD

    Physics->>EventBus: Publish(CollisionEvent)
    EventBus->>Player: OnCollisionEvent
    EventBus->>Network: OnCollisionEvent
    EventBus->>UI: OnCollisionEvent
    EventBus->>AI: OnCollisionEvent

    Player->>EventBus: Publish(ScoreEvent)
    EventBus->>UI: OnScoreEvent
    EventBus->>Network: OnScoreEvent
```

**Event Types:**
- **InputEvent**: User input (touch, keyboard, gesture)
- **MovementEvent**: Entity position/rotation updates
- **CollisionEvent**: Physics collisions
- **NetworkSyncEvent**: Network state synchronization
- **AIActionEvent**: AI decisions and actions
- **ScoreEvent**: Score and game state changes
- **SystemEvent**: System lifecycle (pause, resume, quit)

**Event Flow Characteristics:**
- **Asynchronous**: Events processed in next frame
- **Decoupled**: Publishers don't know subscribers
- **Priority**: Critical events (collisions) processed first
- **Filtering**: Subscribers can filter by event type

---

## 5. Data Flow Diagram (Input → Rendering)

```mermaid
flowchart TD
    Start([User Input])

    subgraph "Input Layer"
        TouchInput[Touch Input]
        KeyboardInput[Keyboard Input]
        GestureRecognition[Gesture Recognition]
        InputNormalization[Input Normalization]
    end

    subgraph "Processing Layer"
        InputValidation[Input Validation]
        CommandQueue[Command Queue]
        NetworkSync[Network Sync]
    end

    subgraph "Physics Layer"
        PhysicsUpdate[Physics Update<br/>FixedUpdate]
        CollisionDetection[Collision Detection]
        PortalTransitions[Portal Transitions]
        StatePredict[Client Prediction]
    end

    subgraph "Game Logic"
        StateUpdate[State Update]
        ScoreCalc[Score Calculation]
        SpawnLogic[Spawn Logic]
        AIUpdate[AI Update]
    end

    subgraph "Network Layer"
        StatePack[State Packing]
        Compression[Compression]
        SendUpdate[Send Update]
        ReceiveUpdate[Receive Update]
        Reconciliation[Reconciliation]
        Interpolation[Interpolation]
    end

    subgraph "Rendering Layer"
        TransformUpdate[Transform Update]
        CameraUpdate[Camera Update]
        VFXUpdate[VFX Update]
        UIUpdate[UI Update]
        Render[Render Frame]
    end

    Start --> TouchInput
    Start --> KeyboardInput

    TouchInput --> GestureRecognition
    KeyboardInput --> InputNormalization
    GestureRecognition --> InputNormalization

    InputNormalization --> InputValidation
    InputValidation --> CommandQueue
    CommandQueue --> NetworkSync

    NetworkSync --> PhysicsUpdate
    PhysicsUpdate --> CollisionDetection
    CollisionDetection --> PortalTransitions
    PortalTransitions --> StatePredict

    StatePredict --> StateUpdate
    StateUpdate --> ScoreCalc
    StateUpdate --> SpawnLogic
    StateUpdate --> AIUpdate

    StateUpdate --> StatePack
    StatePack --> Compression
    Compression --> SendUpdate
    ReceiveUpdate --> Reconciliation
    Reconciliation --> Interpolation
    Interpolation --> StateUpdate

    StateUpdate --> TransformUpdate
    AIUpdate --> TransformUpdate
    TransformUpdate --> CameraUpdate
    TransformUpdate --> VFXUpdate
    TransformUpdate --> UIUpdate

    CameraUpdate --> Render
    VFXUpdate --> Render
    UIUpdate --> Render

    Render --> End([Display])
```

**Data Dependencies:**
- **Input → Physics**: Input commands drive physics simulation
- **Physics → Logic**: Physics state drives game logic
- **Logic → Network**: Game state synchronized over network
- **Network → Rendering**: Network state interpolated for smooth rendering
- **Rendering → Display**: Final frame presented to user

**Performance Optimization:**
- Input processed at 60Hz
- Physics at 50Hz (FixedUpdate)
- Network at 20Hz
- Rendering at 60Hz with interpolation

---

## 6. Network Architecture

```mermaid
graph TB
    subgraph "Client A"
        ClientInputA[Input System]
        ClientPredictA[Client Prediction]
        ClientStateA[Client State]
        ClientRenderA[Rendering]
    end

    subgraph "Client B"
        ClientInputB[Input System]
        ClientPredictB[Client Prediction]
        ClientStateB[Client State]
        ClientRenderB[Rendering]
    end

    subgraph "Server/Host"
        ServerInput[Input Receiver]
        ServerPhysics[Authoritative Physics]
        ServerState[Game State]
        ServerBroadcast[State Broadcaster]
        ServerValidation[Anti-Cheat Validation]
    end

    subgraph "Network Layer"
        Serialization[Serialization]
        Compression[Delta Compression]
        Transport[UDP Transport]
        Reliability[Reliability Layer]
    end

    ClientInputA -->|"Input Commands"| Serialization
    ClientInputB -->|"Input Commands"| Serialization

    Serialization --> Compression
    Compression --> Transport
    Transport --> Reliability

    Reliability --> ServerInput
    ServerInput --> ServerValidation
    ServerValidation --> ServerPhysics
    ServerPhysics --> ServerState

    ServerState --> ServerBroadcast
    ServerBroadcast --> Serialization

    Reliability -.->|"State Updates"| ClientStateA
    Reliability -.->|"State Updates"| ClientStateB

    ClientInputA --> ClientPredictA
    ClientPredictA --> ClientStateA
    ClientStateA -.->|"Reconcile"| ClientStateA
    ClientStateA --> ClientRenderA

    ClientInputB --> ClientPredictB
    ClientPredictB --> ClientStateB
    ClientStateB -.->|"Reconcile"| ClientStateB
    ClientStateB --> ClientRenderB

    subgraph "Interpolation Buffer"
        Buffer[Circular Buffer<br/>200ms]
    end

    ClientStateA --> Buffer
    ClientStateB --> Buffer
    Buffer --> ClientRenderA
    Buffer --> ClientRenderB
```

**Network Flow:**
1. **Client Input**: Local input immediately predicts movement
2. **Input Send**: Commands sent to server (20Hz)
3. **Server Validation**: Server validates and simulates authoritative state
4. **State Broadcast**: Server broadcasts state to all clients (20Hz)
5. **Client Reconciliation**: Clients reconcile predicted state with server state
6. **Interpolation**: Render other entities with 200ms interpolation buffer

**Latency Handling:**
- **Client Prediction**: Instant local response
- **Server Reconciliation**: Corrects mispredictions
- **Interpolation**: Smooth other entity movement
- **Lag Compensation**: Server rewinds time for hit detection

**Bandwidth Optimization:**
- **Delta Compression**: Only send changed state
- **Quantization**: Reduce precision for less critical data
- **Priority**: Critical entities updated more frequently

---

## 7. Physics Pipeline

```mermaid
flowchart TD
    FixedUpdateStart([FixedUpdate Start<br/>50Hz])

    subgraph "Pre-Physics"
        GatherInputs[Gather Input Commands]
        ApplyForces[Apply Forces & Torques]
        PrePhysicsCallbacks[Pre-Physics Callbacks]
    end

    subgraph "Physics Simulation"
        IntegrateVelocity[Integrate Velocity]
        BroadPhase[Broad Phase Collision]
        NarrowPhase[Narrow Phase Collision]
        SolveConstraints[Solve Constraints]
        IntegratePosition[Integrate Position]
    end

    subgraph "Collision Processing"
        CollisionCallbacks[Collision Callbacks]
        TriggerCallbacks[Trigger Callbacks]
        ContactEvents[Contact Events]
    end

    subgraph "Portal System"
        PortalDetection[Portal Detection]
        PortalTransition[Portal Transition]
        VelocityTransform[Velocity Transform]
        PositionWrap[Position Wrap]
    end

    subgraph "Post-Physics"
        UpdateTransforms[Update Transforms]
        NetworkStateCapture[Capture Network State]
        PhysicsMetrics[Collect Metrics]
        PostPhysicsCallbacks[Post-Physics Callbacks]
    end

    FixedUpdateStart --> GatherInputs
    GatherInputs --> ApplyForces
    ApplyForces --> PrePhysicsCallbacks

    PrePhysicsCallbacks --> IntegrateVelocity
    IntegrateVelocity --> BroadPhase
    BroadPhase --> NarrowPhase
    NarrowPhase --> SolveConstraints
    SolveConstraints --> IntegratePosition

    IntegratePosition --> CollisionCallbacks
    CollisionCallbacks --> TriggerCallbacks
    TriggerCallbacks --> ContactEvents

    ContactEvents --> PortalDetection
    PortalDetection -->|"Portal Contact"| PortalTransition
    PortalTransition --> VelocityTransform
    VelocityTransform --> PositionWrap

    ContactEvents -->|"No Portal"| UpdateTransforms
    PositionWrap --> UpdateTransforms

    UpdateTransforms --> NetworkStateCapture
    NetworkStateCapture --> PhysicsMetrics
    PhysicsMetrics --> PostPhysicsCallbacks

    PostPhysicsCallbacks --> FixedUpdateEnd([FixedUpdate End])
```

**Physics Timing:**
- **Fixed Timestep**: 0.02s (50Hz) for determinism
- **Substeps**: Up to 4 substeps for fast-moving objects
- **Interpolation**: Rendering interpolates between physics steps

**Collision Layers:**
- **Player**: Collides with asteroids, projectiles, portals
- **Asteroid**: Collides with players, projectiles, asteroids
- **Projectile**: Collides with players, asteroids
- **Portal**: Trigger only, no physical collision
- **Boundary**: Trigger for wrap detection

**Portal System Integration:**
- Portals detected as triggers in physics
- Position/velocity transformed during transition
- Smooth visual transition via rendering interpolation

---

## 8. AI Decision Pipeline

```mermaid
flowchart TD
    AIUpdateStart([AI Update Tick<br/>10Hz])

    subgraph "Perception"
        ScanEnvironment[Scan Environment<br/>Raycasts & Overlap]
        DetectThreats[Detect Threats<br/>Asteroids & Players]
        DetectOpportunities[Detect Opportunities<br/>Power-ups & Targets]
        UpdateMemory[Update Spatial Memory]
    end

    subgraph "Threat Assessment"
        CalculateDanger[Calculate Danger Levels]
        PredictTrajectories[Predict Trajectories]
        EvaluateEscape[Evaluate Escape Routes]
        AssessCombat[Assess Combat Viability]
    end

    subgraph "Decision Making"
        BehaviorTree[Behavior Tree Evaluation]

        subgraph "Tactical Decisions"
            SelectTarget[Select Target]
            ChooseManeuver[Choose Maneuver]
            DecideWeapon[Decide Weapon Use]
        end

        subgraph "Strategic Decisions"
            PositioningGoal[Positioning Goal]
            ResourceGoal[Resource Goal]
            CombatStyle[Combat Style]
        end
    end

    subgraph "Action Planning"
        PathPlanning[Path Planning<br/>Navigation Mesh]
        AvoidanceCalc[Collision Avoidance]
        AimCalculation[Aim Calculation<br/>Lead Target]
        ActionPriority[Action Prioritization]
    end

    subgraph "Execution"
        MovementCommand[Movement Command]
        RotationCommand[Rotation Command]
        FireCommand[Fire Command]
        InputSimulation[Input Simulation]
    end

    AIUpdateStart --> ScanEnvironment
    ScanEnvironment --> DetectThreats
    DetectThreats --> DetectOpportunities
    DetectOpportunities --> UpdateMemory

    UpdateMemory --> CalculateDanger
    CalculateDanger --> PredictTrajectories
    PredictTrajectories --> EvaluateEscape
    EvaluateEscape --> AssessCombat

    AssessCombat --> BehaviorTree

    BehaviorTree --> SelectTarget
    BehaviorTree --> PositioningGoal

    SelectTarget --> ChooseManeuver
    ChooseManeuver --> DecideWeapon

    PositioningGoal --> ResourceGoal
    ResourceGoal --> CombatStyle

    DecideWeapon --> PathPlanning
    CombatStyle --> PathPlanning

    PathPlanning --> AvoidanceCalc
    AvoidanceCalc --> AimCalculation
    AimCalculation --> ActionPriority

    ActionPriority --> MovementCommand
    ActionPriority --> RotationCommand
    ActionPriority --> FireCommand

    MovementCommand --> InputSimulation
    RotationCommand --> InputSimulation
    FireCommand --> InputSimulation

    InputSimulation --> AIUpdateEnd([AI Update End])
```

**AI Update Frequency:**
- **Perception**: 10Hz (every 0.1s)
- **Decision Making**: 5Hz (every 0.2s)
- **Action Execution**: 60Hz (continuous, based on current decision)

**Behavior Tree Structure:**
- **Root Selector**: Choose highest priority behavior
- **Combat Branch**: Engage targets when safe
- **Evasion Branch**: Avoid threats when endangered
- **Exploration Branch**: Navigate when no immediate goals
- **Tactical Branch**: Advanced maneuvers (flanking, ambush)

**Performance Optimization:**
- Staggered updates (AI agents update in rotation)
- Spatial hashing for environment queries
- Cached pathfinding results
- LOD for distant AI (simplified behavior)

---

## 9. Metrics Collection Flow

```mermaid
flowchart LR
    subgraph "Metric Sources"
        InputMetrics[Input System]
        PhysicsMetrics[Physics System]
        NetworkMetrics[Network System]
        RenderMetrics[Rendering System]
        AIMetrics[AI System]
        SystemMetrics[System Monitor]
    end

    subgraph "Collectors"
        InputCollector[Input Collector]
        PhysicsCollector[Physics Collector]
        NetworkCollector[Network Collector]
        RenderCollector[Render Collector]
        AICollector[AI Collector]
        SystemCollector[System Collector]
    end

    subgraph "Central Metrics Service"
        MetricRegistry[Metric Registry]
        Aggregation[Aggregation Engine]

        subgraph "Storage"
            RingBuffer[Ring Buffer<br/>60s]
            HistoricalDB[Historical DB<br/>10min]
        end

        subgraph "Analysis"
            StatCalc[Statistical Calculator]
            TrendDetector[Trend Detector]
            AnomalyDetector[Anomaly Detector]
        end
    end

    subgraph "Adaptive Systems"
        QualityManager[Quality Manager]
        PerformanceAdapter[Performance Adapter]
        BatteryOptimizer[Battery Optimizer]
    end

    subgraph "Visualization"
        RealtimeGraph[Real-time Graphs]
        DebugOverlay[Debug Overlay]
        PerformanceHUD[Performance HUD]
        LogExporter[Log Exporter]
    end

    InputMetrics --> InputCollector
    PhysicsMetrics --> PhysicsCollector
    NetworkMetrics --> NetworkCollector
    RenderMetrics --> RenderCollector
    AIMetrics --> AICollector
    SystemMetrics --> SystemCollector

    InputCollector --> MetricRegistry
    PhysicsCollector --> MetricRegistry
    NetworkCollector --> MetricRegistry
    RenderCollector --> MetricRegistry
    AICollector --> MetricRegistry
    SystemCollector --> MetricRegistry

    MetricRegistry --> Aggregation
    Aggregation --> RingBuffer
    RingBuffer --> HistoricalDB

    RingBuffer --> StatCalc
    StatCalc --> TrendDetector
    TrendDetector --> AnomalyDetector

    AnomalyDetector --> QualityManager
    AnomalyDetector --> PerformanceAdapter
    AnomalyDetector --> BatteryOptimizer

    QualityManager --> RealtimeGraph
    PerformanceAdapter --> DebugOverlay
    BatteryOptimizer --> PerformanceHUD

    HistoricalDB --> LogExporter
```

**Metric Categories:**

1. **Performance Metrics**
   - Frame time (ms)
   - FPS (frames per second)
   - CPU usage (%)
   - Memory usage (MB)
   - GC allocations (count)

2. **Network Metrics**
   - RTT (round-trip time)
   - Packet loss (%)
   - Bandwidth (kbps)
   - State sync rate (Hz)

3. **Physics Metrics**
   - Active bodies (count)
   - Collision checks (count)
   - Physics time (ms)

4. **AI Metrics**
   - Active AI (count)
   - Decision time (ms)
   - Pathfinding queries (count)

5. **System Metrics**
   - Battery level (%)
   - Thermal state
   - Device performance tier

**Adaptive Behavior:**
- **Quality Degradation**: Lower graphics when FPS < 30
- **AI Reduction**: Disable distant AI when CPU > 80%
- **Network Optimization**: Reduce update rate when bandwidth limited
- **Battery Saving**: Lower update rates when battery < 20%

---

## 10. Initialization Sequence

```mermaid
sequenceDiagram
    participant Unity
    participant Bootstrap
    participant ServiceLocator
    participant EventBus
    participant Memory
    participant Physics
    participant Network
    participant Input
    participant Zone3D
    participant AI
    participant Game
    participant UI

    Unity->>Bootstrap: Awake()

    Note over Bootstrap: Phase 1: Core Infrastructure
    Bootstrap->>ServiceLocator: Initialize()
    Bootstrap->>EventBus: Initialize()
    Bootstrap->>Memory: Initialize()
    ServiceLocator->>ServiceLocator: Register Core Services

    Note over Bootstrap: Phase 2: System Services
    Bootstrap->>Physics: Initialize()
    Physics->>ServiceLocator: Register(IPhysicsService)
    Physics->>EventBus: Subscribe(PhysicsEvents)

    Bootstrap->>Network: Initialize()
    Network->>ServiceLocator: Register(INetworkService)
    Network->>EventBus: Subscribe(NetworkEvents)

    Bootstrap->>Input: Initialize()
    Input->>ServiceLocator: Register(IInputService)
    Input->>EventBus: Subscribe(InputEvents)
    Input->>Input: Detect Platform (Mobile/Desktop)
    Input->>Input: Load Input Mappings

    Note over Bootstrap: Phase 3: Rendering & Graphics
    Bootstrap->>Zone3D: Initialize()
    Zone3D->>ServiceLocator: Register(IRenderService)
    Zone3D->>Zone3D: Setup Camera System
    Zone3D->>Zone3D: Initialize VFX Pools
    Zone3D->>Memory: Request Object Pools

    Note over Bootstrap: Phase 4: Game Systems
    Bootstrap->>AI: Initialize()
    AI->>ServiceLocator: Register(IAIService)
    AI->>EventBus: Subscribe(GameEvents)
    AI->>AI: Load Behavior Trees
    AI->>AI: Initialize Navigation

    Bootstrap->>Game: Initialize()
    Game->>ServiceLocator: Get All Services
    Game->>Game: Load Game Configuration
    Game->>Memory: Request Entity Pools
    Game->>EventBus: Publish(GameReadyEvent)

    Note over Bootstrap: Phase 5: UI & Final Setup
    Bootstrap->>UI: Initialize()
    UI->>ServiceLocator: Get Required Services
    UI->>EventBus: Subscribe(UIEvents)
    UI->>UI: Show Main Menu

    Note over Bootstrap: Phase 6: Post-Initialization
    Bootstrap->>EventBus: Publish(SystemsReadyEvent)
    EventBus->>Physics: OnSystemsReady()
    EventBus->>Network: OnSystemsReady()
    EventBus->>AI: OnSystemsReady()
    EventBus->>Game: OnSystemsReady()

    Game->>Network: CheckConnectionMode()
    alt Multiplayer
        Network->>Network: ConnectToServer()
        Network->>EventBus: Publish(ConnectedEvent)
    else Singleplayer
        Network->>Network: InitializeOfflineMode()
    end

    Game->>Game: TransitionToMainMenu()
    Game->>UI: ShowMainMenu()

    Note over Unity: Initialization Complete<br/>~200-500ms total
```

**Initialization Phases:**

**Phase 1: Core Infrastructure (0-50ms)**
- ServiceLocator singleton creation
- EventBus initialization
- Memory manager and object pools

**Phase 2: System Services (50-100ms)**
- Physics engine initialization
- Network stack setup
- Input system configuration

**Phase 3: Rendering & Graphics (100-200ms)**
- Zone3D engine startup
- Camera system setup
- VFX and particle pools
- Shader compilation (longest step)

**Phase 4: Game Systems (200-300ms)**
- AI system initialization
- Behavior tree loading
- Navigation mesh setup
- Game manager startup

**Phase 5: UI & Final Setup (300-400ms)**
- UI system initialization
- Asset loading
- Main menu display

**Phase 6: Post-Initialization (400-500ms)**
- Event subscription verification
- Connection mode detection
- Initial state synchronization

**Critical Paths:**
- **Fastest**: Core infrastructure (required first)
- **Slowest**: Shader compilation in Zone3D
- **Blocking**: ServiceLocator must complete before any service registration

**Optimization Strategies:**
- Parallel asset loading where possible
- Lazy initialization for non-critical systems
- Shader warm-up during splash screen
- Progressive enhancement (game playable before full initialization)

---

## Integration Summary

### Key Design Principles

1. **Separation of Concerns**
   - Each system has a single, well-defined responsibility
   - Systems communicate through interfaces, not direct dependencies

2. **Event-Driven Architecture**
   - Loose coupling via EventBus
   - Systems can be added/removed without affecting others
   - Asynchronous communication prevents blocking

3. **Service-Oriented Design**
   - All major systems exposed as services
   - Dependency injection via ServiceLocator
   - Facilitates testing with mock services

4. **Performance First**
   - Object pooling for frequently allocated objects
   - Fixed timestep physics for determinism
   - Adaptive quality based on performance metrics
   - Efficient network protocol with compression

5. **Network Transparency**
   - Client prediction for responsive gameplay
   - Server reconciliation for consistency
   - Interpolation for smooth rendering
   - Lag compensation for fairness

### System Dependencies Matrix

| System | Depends On | Depended By |
|--------|-----------|-------------|
| ServiceLocator | None | All Systems |
| EventBus | ServiceLocator | All Systems |
| Memory | ServiceLocator | Physics, Zone3D, Spawn |
| Physics | ServiceLocator, EventBus, Memory | Game, AI, Network |
| Network | ServiceLocator, EventBus, Physics | Game, AI, UI |
| Input | ServiceLocator, EventBus | Game, AI |
| Zone3D | ServiceLocator, EventBus, Memory | Game, UI |
| AI | ServiceLocator, EventBus, Physics | Game |
| Game | All Services | UI |
| UI | ServiceLocator, EventBus, Game | None |

### Performance Targets

- **Initialization**: < 500ms
- **Frame Time**: < 16.67ms (60 FPS)
- **Physics Update**: 20ms (50 Hz)
- **Network Update**: 50ms (20 Hz)
- **AI Update**: 100ms (10 Hz)
- **Input Latency**: < 20ms
- **Network RTT**: < 100ms (target)

### Scalability Considerations

- **Players**: Up to 100 per match (with LOD)
- **Asteroids**: Up to 500 active (with pooling)
- **AI Agents**: Up to 20 active (staggered updates)
- **Network Bandwidth**: < 100 kbps per client
- **Memory Budget**: < 512 MB (mobile), < 2 GB (desktop)

---

## Conclusion

This architecture provides:
- **Modularity**: Systems can be developed and tested independently
- **Scalability**: Performance-oriented design supports large player counts
- **Maintainability**: Clear separation of concerns and interfaces
- **Testability**: Service-based architecture enables comprehensive testing
- **Flexibility**: Event-driven communication allows easy feature additions

The integration points are well-defined, performance is optimized through pooling and adaptive systems, and the network architecture ensures smooth multiplayer gameplay despite latency.
