# Unity Component Architecture - Hive Asteroids Royale 3D

## Executive Summary

This document defines the comprehensive Unity component architecture for Hive Asteroids Royale 3D, a mobile-optimized multiplayer battle royale space shooter. The architecture follows Unity best practices with MonoBehaviour patterns, manager systems, ScriptableObject configurations, and mobile-first performance optimizations.

## Table of Contents

1. [System Architecture Overview](#system-architecture-overview)
2. [Component Hierarchy](#component-hierarchy)
3. [Manager Pattern Architecture](#manager-pattern-architecture)
4. [Component Communication Patterns](#component-communication-patterns)
5. [Lifecycle Management](#lifecycle-management)
6. [ScriptableObject Architecture](#scriptableobject-architecture)
7. [Prefab Organization](#prefab-organization)
8. [Scene Structure](#scene-structure)
9. [Component Dependencies](#component-dependencies)
10. [Mobile Optimization Considerations](#mobile-optimization-considerations)

---

## System Architecture Overview

### High-Level System Diagram

```mermaid
graph TB
    subgraph "Core Managers Layer"
        GM[GameManager<br/>Singleton]
        PM[PhysicsManager]
        NM[NetworkManager]
        IM[InputManager]
        AM[AIManager]
        PerM[PerformanceManager]
    end

    subgraph "Entity Component Layer"
        BE[BaseEntity<br/>Abstract]
        PC[PlayerController]
        AC[AsteroidController]
        PR[ProjectileController]
        PP[PowerUpController]
    end

    subgraph "System Components Layer"
        IS[InputSystem]
        PS[PhysicsSystem]
        NS[NetworkSystem]
        AS[AudioSystem]
        VS[VFXSystem]
        UI[UISystem]
    end

    subgraph "Utility Components Layer"
        OP[ObjectPool]
        SM[StateManager]
        EM[EventManager]
        DM[DataManager]
    end

    GM --> PM
    GM --> NM
    GM --> IM
    GM --> AM
    GM --> PerM

    PC --> BE
    AC --> BE
    PR --> BE
    PP --> BE

    PM --> PS
    NM --> NS
    IM --> IS

    BE --> EM
    PS --> OP
    NS --> OP
```

### Architecture Principles

1. **Single Responsibility**: Each component handles one specific concern
2. **Separation of Concerns**: Clear boundaries between systems
3. **Dependency Injection**: Components receive dependencies rather than creating them
4. **Event-Driven Communication**: Loose coupling through event system
5. **Object Pooling**: Reuse objects to minimize garbage collection
6. **Mobile-First Design**: Performance optimization at every layer

---

## Component Hierarchy

### Base Entity Architecture

```mermaid
classDiagram
    class BaseEntity {
        <<abstract>>
        +string entityId
        +Transform transform
        +Rigidbody rigidbody
        +Collider collider
        +EntityState currentState
        +OnEntitySpawned()
        +OnEntityDespawned()
        +TakeDamage(float amount)
        +OnDestroyed()
        #virtual Update()
        #virtual FixedUpdate()
    }

    class PlayerController {
        +PlayerInput input
        +PlayerStats stats
        +WeaponSystem weapons
        +ShieldSystem shields
        +MovementController movement
        +CameraController camera
        +HandleInput()
        +UpdateMovement()
        +FireWeapon()
        +ActivatePowerUp()
    }

    class AsteroidController {
        +AsteroidData data
        +AsteroidSize size
        +float rotationSpeed
        +List~AsteroidController~ fragments
        +UpdateRotation()
        +OnCollision()
        +Fragment()
        +ApplyFragmentForces()
    }

    class ProjectileController {
        +ProjectileData data
        +Vector3 velocity
        +float lifetime
        +GameObject owner
        +TrailRenderer trail
        +UpdateTrajectory()
        +OnHit()
        +Despawn()
    }

    class PowerUpController {
        +PowerUpType type
        +float duration
        +float spawnTime
        +bool isActive
        +Rotate()
        +OnCollected()
        +ApplyEffect()
        +Expire()
    }

    BaseEntity <|-- PlayerController
    BaseEntity <|-- AsteroidController
    BaseEntity <|-- ProjectileController
    BaseEntity <|-- PowerUpController
```

### Unity Component Implementation

```csharp
// BaseEntity.cs
using UnityEngine;
using System;

public abstract class BaseEntity : MonoBehaviour
{
    [Header("Entity Configuration")]
    [SerializeField] protected string entityId;
    [SerializeField] protected EntityData entityData;

    [Header("Components")]
    protected Rigidbody rb;
    protected Collider col;

    [Header("State")]
    protected EntityState currentState = EntityState.Idle;
    protected float health;
    protected bool isInitialized;

    // Events
    public event Action<BaseEntity> OnSpawned;
    public event Action<BaseEntity> OnDespawned;
    public event Action<float, BaseEntity> OnDamaged;
    public event Action<BaseEntity> OnDestroyed;

    // Lifecycle
    protected virtual void Awake()
    {
        // Cache component references
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        // Initialize entity ID
        if (string.IsNullOrEmpty(entityId))
        {
            entityId = System.Guid.NewGuid().ToString();
        }
    }

    protected virtual void Start()
    {
        Initialize();
    }

    protected virtual void OnEnable()
    {
        // Register with entity manager
        EntityManager.Instance?.RegisterEntity(this);
        OnSpawned?.Invoke(this);
    }

    protected virtual void OnDisable()
    {
        // Unregister from entity manager
        EntityManager.Instance?.UnregisterEntity(this);
        OnDespawned?.Invoke(this);
    }

    // Abstract methods
    protected abstract void Initialize();
    protected abstract void UpdateEntity(float deltaTime);

    // Virtual methods
    protected virtual void Update()
    {
        if (!isInitialized) return;
        UpdateEntity(Time.deltaTime);
    }

    protected virtual void FixedUpdate()
    {
        if (!isInitialized) return;
        FixedUpdateEntity(Time.fixedDeltaTime);
    }

    protected virtual void FixedUpdateEntity(float fixedDeltaTime)
    {
        // Override in derived classes for physics updates
    }

    // Public API
    public virtual void TakeDamage(float amount, BaseEntity source = null)
    {
        if (currentState == EntityState.Dead) return;

        health -= amount;
        OnDamaged?.Invoke(amount, source);

        if (health <= 0)
        {
            Die();
        }
    }

    protected virtual void Die()
    {
        currentState = EntityState.Dead;
        OnDestroyed?.Invoke(this);

        // Trigger death effects
        PlayDeathEffects();

        // Return to pool or destroy
        if (ObjectPoolManager.Instance != null)
        {
            ObjectPoolManager.Instance.ReturnToPool(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    protected abstract void PlayDeathEffects();

    // Getters
    public string EntityId => entityId;
    public EntityState CurrentState => currentState;
    public float Health => health;
    public Vector3 Position => transform.position;
    public Vector3 Velocity => rb != null ? rb.velocity : Vector3.zero;
}

public enum EntityState
{
    Idle,
    Active,
    Dead,
    Respawning
}
```

---

## Manager Pattern Architecture

### Core Manager System

```mermaid
classDiagram
    class GameManager {
        <<Singleton>>
        +GameState currentState
        +PhysicsManager physics
        +NetworkManager network
        +InputManager input
        +AIManager ai
        +PerformanceManager performance
        +Initialize()
        +StartGame()
        +PauseGame()
        +EndGame()
        +OnApplicationPause()
        +OnApplicationFocus()
    }

    class PhysicsManager {
        +float fixedTimestep
        +SpatialGrid spatialGrid
        +CollisionDetector detector
        +UpdatePhysics()
        +RegisterBody()
        +UnregisterBody()
        +GetCollisionPairs()
    }

    class NetworkManager {
        +bool isConnected
        +float latency
        +ProcessMessages()
        +SendStateUpdate()
        +SyncWithServer()
        +HandleDisconnect()
    }

    class InputManager {
        +InputScheme currentScheme
        +ProcessTouchInput()
        +ProcessKeyboardInput()
        +ProcessGamepadInput()
        +SendInputToNetwork()
    }

    class AIManager {
        +List~AIBot~ bots
        +DifficultySettings difficulty
        +UpdateBots()
        +SpawnBot()
        +RemoveBot()
        +ManageBotPopulation()
    }

    class PerformanceManager {
        +QualityLevel currentQuality
        +ThermalState thermalState
        +MonitorPerformance()
        +AdjustQuality()
        +HandleThermalThrottling()
    }

    GameManager --> PhysicsManager
    GameManager --> NetworkManager
    GameManager --> InputManager
    GameManager --> AIManager
    GameManager --> PerformanceManager
```

### GameManager Implementation

```csharp
// GameManager.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections;

public class GameManager : MonoBehaviour
{
    // Singleton instance
    private static GameManager instance;
    public static GameManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<GameManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    instance = go.AddComponent<GameManager>();
                }
            }
            return instance;
        }
    }

    [Header("Managers")]
    [SerializeField] private PhysicsManager physicsManager;
    [SerializeField] private NetworkManager networkManager;
    [SerializeField] private InputManager inputManager;
    [SerializeField] private AIManager aiManager;
    [SerializeField] private PerformanceManager performanceManager;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private UIManager uiManager;

    [Header("Game State")]
    [SerializeField] private GameState currentState = GameState.MainMenu;
    [SerializeField] private GameMode currentMode = GameMode.BattleRoyale;

    [Header("Configuration")]
    [SerializeField] private GameConfiguration gameConfig;

    // Events
    public event Action<GameState> OnGameStateChanged;
    public event Action OnGameStarted;
    public event Action OnGamePaused;
    public event Action OnGameResumed;
    public event Action OnGameEnded;

    // Properties
    public GameState CurrentState => currentState;
    public GameMode CurrentMode => currentMode;
    public bool IsPaused => currentState == GameState.Paused;

    private void Awake()
    {
        // Singleton pattern
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize managers
        InitializeManagers();
    }

    private void Start()
    {
        // Apply initial quality settings
        performanceManager?.ApplyInitialQualitySettings();

        // Start performance monitoring
        StartCoroutine(PerformanceMonitoringLoop());
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        // Update managers based on game state
        if (currentState == GameState.Playing)
        {
            inputManager?.ProcessInput(deltaTime);
            aiManager?.UpdateBots(deltaTime);
        }

        // Always update these
        performanceManager?.MonitorPerformance(deltaTime);
    }

    private void FixedUpdate()
    {
        if (currentState != GameState.Playing) return;

        float fixedDeltaTime = Time.fixedDeltaTime;

        // Fixed timestep physics
        physicsManager?.UpdatePhysics(fixedDeltaTime);

        // Network synchronization
        networkManager?.ProcessMessages();
    }

    private void InitializeManagers()
    {
        // Get or create managers
        if (physicsManager == null)
            physicsManager = GetComponentInChildren<PhysicsManager>() ?? gameObject.AddComponent<PhysicsManager>();

        if (networkManager == null)
            networkManager = GetComponentInChildren<NetworkManager>() ?? gameObject.AddComponent<NetworkManager>();

        if (inputManager == null)
            inputManager = GetComponentInChildren<InputManager>() ?? gameObject.AddComponent<InputManager>();

        if (aiManager == null)
            aiManager = GetComponentInChildren<AIManager>() ?? gameObject.AddComponent<AIManager>();

        if (performanceManager == null)
            performanceManager = GetComponentInChildren<PerformanceManager>() ?? gameObject.AddComponent<PerformanceManager>();

        if (audioManager == null)
            audioManager = GetComponentInChildren<AudioManager>() ?? gameObject.AddComponent<AudioManager>();

        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();

        // Initialize each manager
        physicsManager?.Initialize(gameConfig.physicsConfig);
        networkManager?.Initialize(gameConfig.networkConfig);
        inputManager?.Initialize(gameConfig.inputConfig);
        aiManager?.Initialize(gameConfig.aiConfig);
        performanceManager?.Initialize(gameConfig.performanceConfig);
        audioManager?.Initialize(gameConfig.audioConfig);
    }

    // Game state management
    public void StartGame(GameMode mode)
    {
        currentMode = mode;
        ChangeState(GameState.Loading);

        StartCoroutine(LoadGameScene());
    }

    private IEnumerator LoadGameScene()
    {
        // Load game scene
        AsyncOperation loadOp = SceneManager.LoadSceneAsync("GameScene", LoadSceneMode.Additive);

        while (!loadOp.isDone)
        {
            // Update loading progress
            uiManager?.UpdateLoadingProgress(loadOp.progress);
            yield return null;
        }

        // Initialize game
        InitializeGame();

        // Start playing
        ChangeState(GameState.Playing);
        OnGameStarted?.Invoke();
    }

    private void InitializeGame()
    {
        // Spawn player
        PlayerController player = SpawnPlayer();

        // Initialize network
        if (currentMode == GameMode.Multiplayer)
        {
            networkManager?.ConnectToServer();
        }

        // Spawn initial AI bots
        aiManager?.SpawnInitialBots();

        // Initialize battle royale manager
        BattleRoyaleManager.Instance?.Initialize();
    }

    public void PauseGame()
    {
        if (currentState != GameState.Playing) return;

        ChangeState(GameState.Paused);
        Time.timeScale = 0f;
        OnGamePaused?.Invoke();
    }

    public void ResumeGame()
    {
        if (currentState != GameState.Paused) return;

        ChangeState(GameState.Playing);
        Time.timeScale = 1f;
        OnGameResumed?.Invoke();
    }

    public void EndGame(GameEndReason reason)
    {
        ChangeState(GameState.GameOver);
        OnGameEnded?.Invoke();

        // Show results
        uiManager?.ShowGameResults(reason);
    }

    private void ChangeState(GameState newState)
    {
        if (currentState == newState) return;

        GameState previousState = currentState;
        currentState = newState;

        OnGameStateChanged?.Invoke(newState);

        // State-specific logic
        HandleStateChange(previousState, newState);
    }

    private void HandleStateChange(GameState from, GameState to)
    {
        switch (to)
        {
            case GameState.MainMenu:
                Time.timeScale = 1f;
                break;

            case GameState.Playing:
                Time.timeScale = 1f;
                break;

            case GameState.Paused:
                Time.timeScale = 0f;
                break;

            case GameState.GameOver:
                Time.timeScale = 0f;
                break;
        }
    }

    // Mobile lifecycle handling
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            // App going to background
            if (currentState == GameState.Playing)
            {
                PauseGame();
            }

            // Save game state
            SaveGameState();

            // Reduce performance
            performanceManager?.SetBackgroundPerformanceMode();
        }
        else
        {
            // App returning to foreground
            performanceManager?.RestoreNormalPerformanceMode();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && currentState == GameState.Playing)
        {
            PauseGame();
        }
    }

    // Performance monitoring
    private IEnumerator PerformanceMonitoringLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(1f);

        while (true)
        {
            yield return wait;

            // Check thermal state
            ThermalState thermalState = performanceManager.GetThermalState();
            if (thermalState == ThermalState.Critical)
            {
                // Emergency performance reduction
                performanceManager.EnableMinimalPerformanceMode();
            }

            // Check frame rate
            float fps = performanceManager.GetAverageFPS();
            if (fps < 30f)
            {
                // Reduce quality
                performanceManager.ReduceQuality();
            }
        }
    }

    private PlayerController SpawnPlayer()
    {
        // Implementation here
        return null;
    }

    private void SaveGameState()
    {
        // Implementation here
    }
}

public enum GameState
{
    MainMenu,
    Loading,
    Playing,
    Paused,
    GameOver
}

public enum GameMode
{
    BattleRoyale,
    Multiplayer,
    Practice
}

public enum GameEndReason
{
    Victory,
    Eliminated,
    Disconnect,
    Quit
}
```

---

## Component Communication Patterns

### Event System Architecture

```mermaid
graph LR
    subgraph "Event Publishers"
        P1[PlayerController]
        P2[AsteroidController]
        P3[PowerUpController]
    end

    subgraph "Event Manager"
        EM[EventManager<br/>Central Hub]
    end

    subgraph "Event Subscribers"
        S1[UIManager]
        S2[AudioManager]
        S3[VFXManager]
        S4[NetworkManager]
        S5[AIManager]
    end

    P1 -->|Fire Event| EM
    P2 -->|Fire Event| EM
    P3 -->|Fire Event| EM

    EM -->|Notify| S1
    EM -->|Notify| S2
    EM -->|Notify| S3
    EM -->|Notify| S4
    EM -->|Notify| S5
```

### EventManager Implementation

```csharp
// EventManager.cs
using UnityEngine;
using System;
using System.Collections.Generic;

public class EventManager : MonoBehaviour
{
    private static EventManager instance;
    public static EventManager Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("EventManager");
                instance = go.AddComponent<EventManager>();
            }
            return instance;
        }
    }

    // Event delegates
    private Dictionary<Type, Delegate> eventDelegates = new Dictionary<Type, Delegate>();

    // Subscribe to event
    public void Subscribe<T>(Action<T> listener) where T : GameEvent
    {
        Type eventType = typeof(T);

        if (eventDelegates.ContainsKey(eventType))
        {
            eventDelegates[eventType] = Delegate.Combine(eventDelegates[eventType], listener);
        }
        else
        {
            eventDelegates[eventType] = listener;
        }
    }

    // Unsubscribe from event
    public void Unsubscribe<T>(Action<T> listener) where T : GameEvent
    {
        Type eventType = typeof(T);

        if (eventDelegates.ContainsKey(eventType))
        {
            eventDelegates[eventType] = Delegate.Remove(eventDelegates[eventType], listener);

            if (eventDelegates[eventType] == null)
            {
                eventDelegates.Remove(eventType);
            }
        }
    }

    // Fire event
    public void Fire<T>(T gameEvent) where T : GameEvent
    {
        Type eventType = typeof(T);

        if (eventDelegates.ContainsKey(eventType))
        {
            (eventDelegates[eventType] as Action<T>)?.Invoke(gameEvent);
        }
    }

    // Clear all events
    public void ClearAll()
    {
        eventDelegates.Clear();
    }
}

// Base event class
public abstract class GameEvent
{
    public float timestamp;

    protected GameEvent()
    {
        timestamp = Time.time;
    }
}

// Event examples
public class PlayerDamagedEvent : GameEvent
{
    public PlayerController player;
    public float damage;
    public BaseEntity source;
}

public class AsteroidDestroyedEvent : GameEvent
{
    public AsteroidController asteroid;
    public Vector3 position;
    public bool shouldFragment;
}

public class PowerUpCollectedEvent : GameEvent
{
    public PowerUpController powerUp;
    public PlayerController collector;
    public PowerUpType type;
}

public class PlayerEliminatedEvent : GameEvent
{
    public PlayerController player;
    public BaseEntity killer;
    public int remainingPlayers;
}

// Usage example in component
public class PlayerController : BaseEntity
{
    protected override void TakeDamage(float amount, BaseEntity source = null)
    {
        base.TakeDamage(amount, source);

        // Fire event
        EventManager.Instance.Fire(new PlayerDamagedEvent
        {
            player = this,
            damage = amount,
            source = source
        });
    }
}

// Usage example in subscriber
public class UIManager : MonoBehaviour
{
    private void OnEnable()
    {
        EventManager.Instance.Subscribe<PlayerDamagedEvent>(OnPlayerDamaged);
    }

    private void OnDisable()
    {
        EventManager.Instance.Unsubscribe<PlayerDamagedEvent>(OnPlayerDamaged);
    }

    private void OnPlayerDamaged(PlayerDamagedEvent evt)
    {
        // Update health UI
        UpdateHealthBar(evt.player.Health);
    }
}
```

### Direct Reference Communication

```csharp
// For performance-critical components, use direct references
public class MovementController : MonoBehaviour
{
    [Header("Direct Component References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private PlayerInput input;
    [SerializeField] private CameraController camera;

    // Cached at Awake for performance
    private Transform cachedTransform;

    private void Awake()
    {
        cachedTransform = transform;

        // Auto-find if not assigned
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (input == null) input = GetComponent<PlayerInput>();
        if (camera == null) camera = GetComponentInChildren<CameraController>();
    }

    private void FixedUpdate()
    {
        // Direct access for performance
        Vector3 inputVector = input.GetMovementInput();
        Vector3 moveDirection = camera.TransformDirection(inputVector);

        rb.AddForce(moveDirection * moveSpeed);
    }
}
```

---

## Lifecycle Management

### Unity Lifecycle Order

```mermaid
sequenceDiagram
    participant Unity
    participant GameObject
    participant Component

    Unity->>GameObject: Instantiate
    GameObject->>Component: Awake()
    Note over Component: Cache references<br/>Initialize private data

    Unity->>Component: OnEnable()
    Note over Component: Subscribe to events<br/>Register with managers

    Unity->>Component: Start()
    Note over Component: Initialize public data<br/>Find dependencies

    loop Game Loop
        Unity->>Component: Update()
        Note over Component: Handle input<br/>Game logic

        Unity->>Component: FixedUpdate()
        Note over Component: Physics updates<br/>60Hz fixed timestep

        Unity->>Component: LateUpdate()
        Note over Component: Camera follow<br/>Post-processing
    end

    Unity->>Component: OnDisable()
    Note over Component: Unsubscribe events<br/>Cleanup

    Unity->>Component: OnDestroy()
    Note over Component: Final cleanup<br/>Release resources
```

### Initialization Pattern

```csharp
public class OptimizedComponent : MonoBehaviour
{
    // Serialized fields (Inspector-editable)
    [SerializeField] private ComponentData data;

    // Cached component references
    private Rigidbody rb;
    private Transform cachedTransform;

    // Private state
    private bool isInitialized;

    // === LIFECYCLE ORDER ===

    // 1. Awake - Cache component references, initialize private data
    private void Awake()
    {
        // Cache transform (expensive to access repeatedly)
        cachedTransform = transform;

        // Get required components
        rb = GetComponent<Rigidbody>();

        // Initialize private data structures
        InitializeDataStructures();
    }

    // 2. OnEnable - Subscribe to events, register with managers
    private void OnEnable()
    {
        // Subscribe to events
        EventManager.Instance?.Subscribe<GameEvent>(OnGameEvent);

        // Register with managers
        EntityManager.Instance?.RegisterEntity(this);
    }

    // 3. Start - Initialize public data, find dependencies
    private void Start()
    {
        // Find other components
        FindDependencies();

        // Initialize based on ScriptableObject data
        InitializeFromData();

        // Mark as initialized
        isInitialized = true;
    }

    // 4. Update - Variable timestep, handles input and game logic
    private void Update()
    {
        if (!isInitialized) return;

        // Handle input
        ProcessInput();

        // Update game logic
        UpdateLogic(Time.deltaTime);
    }

    // 5. FixedUpdate - Fixed timestep (60Hz), handles physics
    private void FixedUpdate()
    {
        if (!isInitialized) return;

        // Physics updates only
        UpdatePhysics(Time.fixedDeltaTime);
    }

    // 6. LateUpdate - After all Updates, for camera and post-processing
    private void LateUpdate()
    {
        if (!isInitialized) return;

        // Camera follow, smoothing, etc.
        UpdateCamera();
    }

    // 7. OnDisable - Unsubscribe events, cleanup
    private void OnDisable()
    {
        // Unsubscribe from events
        EventManager.Instance?.Unsubscribe<GameEvent>(OnGameEvent);

        // Unregister from managers
        EntityManager.Instance?.UnregisterEntity(this);
    }

    // 8. OnDestroy - Final cleanup
    private void OnDestroy()
    {
        // Release resources
        CleanupResources();
    }

    private void InitializeDataStructures() { }
    private void FindDependencies() { }
    private void InitializeFromData() { }
    private void ProcessInput() { }
    private void UpdateLogic(float deltaTime) { }
    private void UpdatePhysics(float fixedDeltaTime) { }
    private void UpdateCamera() { }
    private void OnGameEvent(GameEvent evt) { }
    private void CleanupResources() { }
}
```

---

## ScriptableObject Architecture

### Configuration Hierarchy

```mermaid
classDiagram
    class GameConfiguration {
        <<ScriptableObject>>
        +PhysicsConfig physicsConfig
        +NetworkConfig networkConfig
        +InputConfig inputConfig
        +AIConfig aiConfig
        +PerformanceConfig performanceConfig
        +AudioConfig audioConfig
    }

    class EntityData {
        <<ScriptableObject>>
        +string entityName
        +float maxHealth
        +float mass
        +GameObject prefab
    }

    class PlayerData {
        +float moveSpeed
        +float rotationSpeed
        +WeaponData[] weapons
        +float shieldCapacity
    }

    class AsteroidData {
        +AsteroidSize size
        +float minRotationSpeed
        +float maxRotationSpeed
        +AsteroidData[] fragments
        +int fragmentCount
    }

    class WeaponData {
        <<ScriptableObject>>
        +string weaponName
        +float damage
        +float fireRate
        +ProjectileData projectile
        +AudioClip fireSound
    }

    class PowerUpData {
        <<ScriptableObject>>
        +PowerUpType type
        +float duration
        +float effectStrength
        +GameObject visualPrefab
    }

    GameConfiguration --> EntityData
    EntityData <|-- PlayerData
    EntityData <|-- AsteroidData
    PlayerData --> WeaponData
    WeaponData --> ProjectileData
```

### ScriptableObject Implementation

```csharp
// GameConfiguration.cs
using UnityEngine;

[CreateAssetMenu(fileName = "GameConfiguration", menuName = "Game/Configuration")]
public class GameConfiguration : ScriptableObject
{
    [Header("System Configurations")]
    public PhysicsConfig physicsConfig;
    public NetworkConfig networkConfig;
    public InputConfig inputConfig;
    public AIConfig aiConfig;
    public PerformanceConfig performanceConfig;
    public AudioConfig audioConfig;

    [Header("Game Balance")]
    public GameBalanceConfig balanceConfig;
}

// EntityData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "EntityData", menuName = "Game/Entity Data")]
public class EntityData : ScriptableObject
{
    [Header("Basic Properties")]
    public string entityName;
    public EntityType entityType;

    [Header("Stats")]
    public float maxHealth = 100f;
    public float mass = 1f;

    [Header("Prefab")]
    public GameObject prefab;

    [Header("Visual")]
    public Material material;
    public ParticleSystem deathEffect;

    [Header("Audio")]
    public AudioClip spawnSound;
    public AudioClip deathSound;
}

// PlayerData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Game/Player Data")]
public class PlayerData : EntityData
{
    [Header("Movement")]
    [Range(1f, 20f)]
    public float moveSpeed = 10f;

    [Range(1f, 10f)]
    public float rotationSpeed = 5f;

    [Range(0f, 20f)]
    public float boostSpeed = 15f;

    [Header("Combat")]
    public WeaponData[] weapons;

    [Range(0f, 200f)]
    public float shieldCapacity = 100f;

    [Range(1f, 20f)]
    public float shieldRegenRate = 5f;

    [Header("Controls")]
    public InputConfig inputConfig;
}

// AsteroidData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "AsteroidData", menuName = "Game/Asteroid Data")]
public class AsteroidData : EntityData
{
    [Header("Asteroid Properties")]
    public AsteroidSize size = AsteroidSize.Medium;

    [Range(0f, 360f)]
    public float minRotationSpeed = 10f;

    [Range(0f, 360f)]
    public float maxRotationSpeed = 90f;

    [Header("Fragmentation")]
    public AsteroidData[] fragmentTypes;

    [Range(0, 10)]
    public int minFragmentCount = 2;

    [Range(0, 10)]
    public int maxFragmentCount = 4;

    [Range(0f, 100f)]
    public float fragmentForce = 50f;

    [Header("Scoring")]
    public int pointValue = 10;
}

// WeaponData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "WeaponData", menuName = "Game/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Weapon Properties")]
    public string weaponName;

    [Range(1f, 100f)]
    public float damage = 10f;

    [Range(0.1f, 10f)]
    public float fireRate = 1f; // Shots per second

    [Range(1, 10)]
    public int shotsPerFire = 1;

    [Header("Projectile")]
    public ProjectileData projectileData;

    [Header("Visual & Audio")]
    public GameObject muzzleFlashPrefab;
    public AudioClip fireSound;
    public AudioClip emptySound;

    [Header("Ammo (if applicable)")]
    public bool hasAmmo = false;
    public int maxAmmo = 100;
}

// PowerUpData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "PowerUpData", menuName = "Game/PowerUp Data")]
public class PowerUpData : ScriptableObject
{
    [Header("Power-Up Properties")]
    public PowerUpType type;
    public string powerUpName;
    public Sprite icon;

    [Header("Effects")]
    [Range(1f, 60f)]
    public float duration = 10f;

    [Range(0f, 10f)]
    public float effectStrength = 1.5f;

    [Header("Visual")]
    public GameObject visualPrefab;
    public Material glowMaterial;
    public Color effectColor = Color.cyan;

    [Header("Audio")]
    public AudioClip collectSound;
    public AudioClip activateSound;
    public AudioClip expireSound;

    [Header("Spawn")]
    [Range(0f, 1f)]
    public float spawnChance = 0.1f;

    [Range(1f, 300f)]
    public float lifetime = 30f;
}

public enum PowerUpType
{
    Shield,
    Weapon,
    Speed,
    Health,
    Invincibility
}

public enum AsteroidSize
{
    Small,
    Medium,
    Large
}

public enum EntityType
{
    Player,
    Asteroid,
    Projectile,
    PowerUp,
    AIBot
}
```

---

## Prefab Organization

### Prefab Hierarchy Structure

```
Assets/
├── Prefabs/
│   ├── Entities/
│   │   ├── Player/
│   │   │   ├── PlayerShip_Light.prefab
│   │   │   ├── PlayerShip_Medium.prefab
│   │   │   └── PlayerShip_Heavy.prefab
│   │   ├── Asteroids/
│   │   │   ├── Asteroid_Small.prefab
│   │   │   ├── Asteroid_Medium.prefab
│   │   │   └── Asteroid_Large.prefab
│   │   ├── Projectiles/
│   │   │   ├── Projectile_Basic.prefab
│   │   │   ├── Projectile_Heavy.prefab
│   │   │   └── Projectile_Missile.prefab
│   │   └── PowerUps/
│   │       ├── PowerUp_Shield.prefab
│   │       ├── PowerUp_Weapon.prefab
│   │       └── PowerUp_Speed.prefab
│   ├── Systems/
│   │   ├── GameManager.prefab
│   │   ├── NetworkManager.prefab
│   │   └── UIManager.prefab
│   ├── Effects/
│   │   ├── Explosion_Small.prefab
│   │   ├── Explosion_Medium.prefab
│   │   ├── Explosion_Large.prefab
│   │   ├── MuzzleFlash.prefab
│   │   └── HitSparks.prefab
│   └── UI/
│       ├── HUD.prefab
│       ├── MainMenu.prefab
│       └── PauseMenu.prefab
```

### Prefab Variant Pattern

```csharp
// Create base prefab with shared components
// Then create variants for different configurations

// Base: PlayerShip (shared components)
// - PlayerController (script)
// - Rigidbody (physics)
// - Collider (collision)
// - MeshRenderer (visual)
// - AudioSource (sound)

// Variant: PlayerShip_Light
// - Override: moveSpeed = 15
// - Override: health = 75
// - Override: mesh = LightShipMesh

// Variant: PlayerShip_Heavy
// - Override: moveSpeed = 8
// - Override: health = 150
// - Override: mesh = HeavyShipMesh
```

---

## Scene Structure

### Scene Hierarchy

```mermaid
graph TB
    subgraph "MainMenu Scene"
        MM[Canvas]
        MMC[Main Menu Controller]
        AC[Audio Controller]
    end

    subgraph "GameScene"
        PERSISTENT[--- Persistent ---]
        GM[GameManager]
        NM[NetworkManager]
        AM[AudioManager]

        LEVEL[--- Level ---]
        ENV[Environment]
        LT[Lighting]
        BS[Boundary System]

        GAMEPLAY[--- Gameplay ---]
        PM[Player Manager]
        AIM[AI Manager]
        AST[Asteroid Field]
        PU[PowerUp Spawner]

        UI_LAYER[--- UI ---]
        HUD[HUD Canvas]
        MINIMAP[Minimap]
    end

    subgraph "LoadingScene"
        LS[Loading Screen]
        PP[Progress Bar]
    end
```

### Scene Loading Strategy

```csharp
// SceneLoader.cs
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class SceneLoader : MonoBehaviour
{
    private static SceneLoader instance;
    public static SceneLoader Instance => instance;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuScene = "MainMenu";
    [SerializeField] private string loadingScene = "Loading";
    [SerializeField] private string gameScene = "GameScene";

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadMainMenu()
    {
        StartCoroutine(LoadSceneAsync(mainMenuScene));
    }

    public void LoadGame()
    {
        StartCoroutine(LoadGameWithLoading());
    }

    private IEnumerator LoadGameWithLoading()
    {
        // Load loading scene
        yield return SceneManager.LoadSceneAsync(loadingScene);

        // Unload previous scenes
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.name != loadingScene && scene.name != "PersistentScene")
            {
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        // Load game scene
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Additive);

        while (!loadOp.isDone)
        {
            // Update progress
            float progress = Mathf.Clamp01(loadOp.progress / 0.9f);
            UpdateLoadingProgress(progress);
            yield return null;
        }

        // Set game scene as active
        Scene gameSceneObj = SceneManager.GetSceneByName(gameScene);
        SceneManager.SetActiveScene(gameSceneObj);

        // Unload loading scene
        yield return SceneManager.UnloadSceneAsync(loadingScene);
    }

    private IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);

        while (!loadOp.isDone)
        {
            yield return null;
        }
    }

    private void UpdateLoadingProgress(float progress)
    {
        // Update UI
        LoadingScreen.Instance?.UpdateProgress(progress);
    }
}
```

---

## Component Dependencies

### Dependency Injection Pattern

```mermaid
graph TB
    subgraph "Dependency Container"
        DC[ServiceLocator]
    end

    subgraph "Services"
        PS[PhysicsService]
        NS[NetworkService]
        AS[AudioService]
        IS[InputService]
    end

    subgraph "Consumers"
        PC[PlayerController]
        AC[AsteroidController]
        AI[AIController]
    end

    DC --> PS
    DC --> NS
    DC --> AS
    DC --> IS

    PC -->|Request| DC
    AC -->|Request| DC
    AI -->|Request| DC
```

### Service Locator Implementation

```csharp
// ServiceLocator.cs
using UnityEngine;
using System;
using System.Collections.Generic;

public class ServiceLocator : MonoBehaviour
{
    private static ServiceLocator instance;
    public static ServiceLocator Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("ServiceLocator");
                instance = go.AddComponent<ServiceLocator>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    private Dictionary<Type, object> services = new Dictionary<Type, object>();

    // Register service
    public void Register<T>(T service)
    {
        Type type = typeof(T);

        if (services.ContainsKey(type))
        {
            Debug.LogWarning($"Service {type.Name} already registered. Replacing...");
            services[type] = service;
        }
        else
        {
            services.Add(type, service);
        }
    }

    // Get service
    public T Get<T>()
    {
        Type type = typeof(T);

        if (services.ContainsKey(type))
        {
            return (T)services[type];
        }
        else
        {
            Debug.LogError($"Service {type.Name} not found!");
            return default(T);
        }
    }

    // Check if service exists
    public bool Has<T>()
    {
        return services.ContainsKey(typeof(T));
    }

    // Unregister service
    public void Unregister<T>()
    {
        Type type = typeof(T);

        if (services.ContainsKey(type))
        {
            services.Remove(type);
        }
    }

    // Clear all services
    public void Clear()
    {
        services.Clear();
    }
}

// Usage in GameManager
public class GameManager : MonoBehaviour
{
    private void Awake()
    {
        // Register services
        ServiceLocator.Instance.Register<IPhysicsService>(physicsManager);
        ServiceLocator.Instance.Register<INetworkService>(networkManager);
        ServiceLocator.Instance.Register<IAudioService>(audioManager);
        ServiceLocator.Instance.Register<IInputService>(inputManager);
    }
}

// Usage in consumer
public class PlayerController : BaseEntity
{
    private IPhysicsService physics;
    private IInputService input;

    protected override void Awake()
    {
        base.Awake();

        // Get services
        physics = ServiceLocator.Instance.Get<IPhysicsService>();
        input = ServiceLocator.Instance.Get<IInputService>();
    }
}

// Service interfaces
public interface IPhysicsService
{
    void RegisterBody(Rigidbody rb);
    void UnregisterBody(Rigidbody rb);
    bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance);
}

public interface INetworkService
{
    bool IsConnected { get; }
    void SendMessage(NetworkMessage message);
    void RegisterNetworkEntity(NetworkIdentity identity);
}

public interface IAudioService
{
    void PlaySound(AudioClip clip, Vector3 position);
    void PlayMusic(AudioClip clip);
    void SetVolume(float volume);
}

public interface IInputService
{
    Vector2 GetMovementInput();
    bool GetFireInput();
    bool GetBoostInput();
}
```

### Initialization Order

```csharp
// Script Execution Order (Edit > Project Settings > Script Execution Order)
// -1000: ServiceLocator
//  -500: GameManager
//  -400: PhysicsManager
//  -300: NetworkManager
//  -200: InputManager
//  -100: AIManager
//     0: Default (all other scripts)
//   100: UIManager
//   200: CameraController (LateUpdate)
```

---

## Mobile Optimization Considerations

### Memory Management Architecture

```csharp
// ObjectPoolManager.cs
using UnityEngine;
using System.Collections.Generic;

public class ObjectPoolManager : MonoBehaviour
{
    private static ObjectPoolManager instance;
    public static ObjectPoolManager Instance => instance;

    [System.Serializable]
    public class Pool
    {
        public string tag;
        public GameObject prefab;
        public int initialSize = 10;
        public int maxSize = 100;
        public bool expandable = true;
    }

    [SerializeField] private List<Pool> pools = new List<Pool>();

    private Dictionary<string, Queue<GameObject>> poolDictionary;
    private Dictionary<string, Pool> poolConfigs;
    private Transform poolContainer;

    private void Awake()
    {
        instance = this;

        // Create container
        poolContainer = new GameObject("Pool Container").transform;
        poolContainer.SetParent(transform);

        // Initialize pools
        poolDictionary = new Dictionary<string, Queue<GameObject>>();
        poolConfigs = new Dictionary<string, Pool>();

        foreach (Pool pool in pools)
        {
            Queue<GameObject> objectPool = new Queue<GameObject>();

            for (int i = 0; i < pool.initialSize; i++)
            {
                GameObject obj = CreatePooledObject(pool.prefab);
                objectPool.Enqueue(obj);
            }

            poolDictionary.Add(pool.tag, objectPool);
            poolConfigs.Add(pool.tag, pool);
        }
    }

    public GameObject Spawn(string tag, Vector3 position, Quaternion rotation)
    {
        if (!poolDictionary.ContainsKey(tag))
        {
            Debug.LogWarning($"Pool with tag {tag} doesn't exist.");
            return null;
        }

        GameObject objectToSpawn;

        if (poolDictionary[tag].Count > 0)
        {
            // Get from pool
            objectToSpawn = poolDictionary[tag].Dequeue();
        }
        else
        {
            // Create new if expandable
            Pool pool = poolConfigs[tag];
            if (pool.expandable)
            {
                objectToSpawn = CreatePooledObject(pool.prefab);
            }
            else
            {
                Debug.LogWarning($"Pool {tag} is not expandable and empty.");
                return null;
            }
        }

        // Activate and position
        objectToSpawn.transform.position = position;
        objectToSpawn.transform.rotation = rotation;
        objectToSpawn.SetActive(true);

        return objectToSpawn;
    }

    public void ReturnToPool(GameObject obj)
    {
        // Find pool tag
        string tag = obj.GetComponent<PooledObject>()?.poolTag;

        if (string.IsNullOrEmpty(tag) || !poolDictionary.ContainsKey(tag))
        {
            Destroy(obj);
            return;
        }

        // Check pool size limit
        Pool pool = poolConfigs[tag];
        if (poolDictionary[tag].Count >= pool.maxSize)
        {
            Destroy(obj);
            return;
        }

        // Deactivate and return to pool
        obj.SetActive(false);
        obj.transform.SetParent(poolContainer);
        poolDictionary[tag].Enqueue(obj);
    }

    private GameObject CreatePooledObject(GameObject prefab)
    {
        GameObject obj = Instantiate(prefab, poolContainer);
        obj.SetActive(false);

        // Add pooled object component
        if (obj.GetComponent<PooledObject>() == null)
        {
            obj.AddComponent<PooledObject>();
        }

        return obj;
    }

    // Cleanup for memory management
    public void TrimPool(string tag, int targetSize)
    {
        if (!poolDictionary.ContainsKey(tag)) return;

        while (poolDictionary[tag].Count > targetSize)
        {
            GameObject obj = poolDictionary[tag].Dequeue();
            Destroy(obj);
        }
    }

    public void TrimAllPools()
    {
        foreach (var pool in pools)
        {
            TrimPool(pool.tag, pool.initialSize);
        }
    }
}

// PooledObject.cs
public class PooledObject : MonoBehaviour
{
    public string poolTag;

    public void ReturnToPool()
    {
        ObjectPoolManager.Instance?.ReturnToPool(gameObject);
    }
}
```

### Performance Profiling Component

```csharp
// PerformanceProfiler.cs
using UnityEngine;
using System.Collections.Generic;

public class PerformanceProfiler : MonoBehaviour
{
    private static PerformanceProfiler instance;
    public static PerformanceProfiler Instance => instance;

    [Header("Monitoring")]
    [SerializeField] private bool enableProfiling = true;
    [SerializeField] private float updateInterval = 1f;

    [Header("Display")]
    [SerializeField] private bool showDebugUI = false;
    [SerializeField] private GUIStyle debugStyle;

    // Metrics
    private float fps;
    private float frameTime;
    private float memoryUsage;
    private int drawCalls;
    private int triangles;

    // History
    private Queue<float> fpsHistory = new Queue<float>();
    private const int historySize = 60;

    private float updateTimer;

    private void Awake()
    {
        instance = this;
    }

    private void Update()
    {
        if (!enableProfiling) return;

        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            UpdateMetrics();
            updateTimer = 0f;
        }

        // Update FPS every frame for accuracy
        fps = 1f / Time.unscaledDeltaTime;
        frameTime = Time.unscaledDeltaTime * 1000f;

        // Add to history
        fpsHistory.Enqueue(fps);
        if (fpsHistory.Count > historySize)
        {
            fpsHistory.Dequeue();
        }
    }

    private void UpdateMetrics()
    {
        // Memory usage
        memoryUsage = System.GC.GetTotalMemory(false) / 1048576f; // MB

        // Rendering stats (Unity Pro only)
        #if UNITY_EDITOR
        drawCalls = UnityEditor.UnityStats.drawCalls;
        triangles = UnityEditor.UnityStats.triangles;
        #endif
    }

    private void OnGUI()
    {
        if (!showDebugUI) return;

        int yOffset = 10;
        int lineHeight = 20;

        GUI.Label(new Rect(10, yOffset, 200, lineHeight), $"FPS: {fps:F1}", debugStyle);
        yOffset += lineHeight;

        GUI.Label(new Rect(10, yOffset, 200, lineHeight), $"Frame Time: {frameTime:F2}ms", debugStyle);
        yOffset += lineHeight;

        GUI.Label(new Rect(10, yOffset, 200, lineHeight), $"Memory: {memoryUsage:F2}MB", debugStyle);
        yOffset += lineHeight;

        GUI.Label(new Rect(10, yOffset, 200, lineHeight), $"Draw Calls: {drawCalls}", debugStyle);
        yOffset += lineHeight;

        GUI.Label(new Rect(10, yOffset, 200, lineHeight), $"Triangles: {triangles:N0}", debugStyle);
    }

    // Public API
    public float GetAverageFPS()
    {
        if (fpsHistory.Count == 0) return fps;

        float sum = 0f;
        foreach (float f in fpsHistory)
        {
            sum += f;
        }
        return sum / fpsHistory.Count;
    }

    public float GetMemoryUsage()
    {
        return memoryUsage;
    }

    public bool IsPerformanceGood()
    {
        return GetAverageFPS() >= 55f && memoryUsage < 500f;
    }
}
```

### Mobile Input Optimization

```csharp
// TouchInputOptimizer.cs
using UnityEngine;
using UnityEngine.InputSystem;

public class TouchInputOptimizer : MonoBehaviour
{
    [Header("Touch Settings")]
    [SerializeField] private float touchSensitivity = 1f;
    [SerializeField] private float deadZone = 0.1f;

    [Header("Optimization")]
    [SerializeField] private int maxTouchesPerFrame = 5;
    [SerializeField] private bool processOnlyActiveTouches = true;

    private TouchControls touchControls;
    private Vector2 movementInput;
    private Vector2 aimInput;
    private bool fireInput;

    private void Awake()
    {
        touchControls = new TouchControls();

        // Optimize touch processing
        if (processOnlyActiveTouches)
        {
            Input.multiTouchEnabled = true;
            Input.simulateMouseWithTouches = false;
        }
    }

    private void OnEnable()
    {
        touchControls.Enable();
    }

    private void OnDisable()
    {
        touchControls.Disable();
    }

    private void Update()
    {
        ProcessTouchInput();
    }

    private void ProcessTouchInput()
    {
        // Limit touch processing for performance
        int touchCount = Mathf.Min(Input.touchCount, maxTouchesPerFrame);

        for (int i = 0; i < touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            ProcessTouch(touch);
        }

        // Apply dead zone
        if (movementInput.magnitude < deadZone)
        {
            movementInput = Vector2.zero;
        }
    }

    private void ProcessTouch(Touch touch)
    {
        // Process based on touch zone
        // Implementation here
    }

    public Vector2 GetMovementInput() => movementInput * touchSensitivity;
    public Vector2 GetAimInput() => aimInput * touchSensitivity;
    public bool GetFireInput() => fireInput;
}
```

---

## Conclusion

This Unity Component Architecture document provides a comprehensive framework for building Hive Asteroids Royale 3D with:

1. **Scalable Component Hierarchy**: Clear inheritance structure with BaseEntity abstract class
2. **Manager Pattern**: Centralized systems management for better organization
3. **Event-Driven Communication**: Loose coupling through EventManager
4. **Proper Lifecycle Management**: Optimized initialization and cleanup
5. **ScriptableObject Configuration**: Data-driven design for easy balancing
6. **Prefab Organization**: Structured asset management
7. **Scene Loading Strategy**: Efficient scene transitions
8. **Dependency Injection**: Service Locator pattern for clean dependencies
9. **Mobile Optimization**: Object pooling, memory management, and performance profiling
10. **Network-Ready Architecture**: Designed with multiplayer in mind

The architecture is designed to be:
- **Mobile-First**: Optimized for mobile performance from the ground up
- **Maintainable**: Clear separation of concerns and single responsibility
- **Extensible**: Easy to add new features and systems
- **Testable**: Components can be tested in isolation
- **Network-Ready**: Built for multiplayer synchronization

This architecture will support the seamless infinite space mechanics, 6DOF movement, multiplayer networking, AI bots, and all other features specified in the pseudocode phase while maintaining excellent performance on mobile devices.
