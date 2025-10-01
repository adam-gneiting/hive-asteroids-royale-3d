# Service Locator and Dependency Injection Architecture

**Project:** Asteroids Royale 3D
**Document Version:** 1.0
**Last Updated:** 2025-09-30
**Author:** System Architect

---

## Table of Contents

1. [Overview](#overview)
2. [Design Principles](#design-principles)
3. [Service Locator Pattern](#service-locator-pattern)
4. [Core Service Interfaces](#core-service-interfaces)
5. [Service Registration and Lifecycle](#service-registration-and-lifecycle)
6. [Dependency Injection for MonoBehaviours](#dependency-injection-for-monobehaviours)
7. [Bootstrapping and Initialization](#bootstrapping-and-initialization)
8. [Singleton Pattern Guidelines](#singleton-pattern-guidelines)
9. [Testing Support](#testing-support)
10. [Performance Considerations](#performance-considerations)
11. [Thread Safety](#thread-safety)
12. [Implementation Examples](#implementation-examples)

---

## Overview

This document defines the Service Locator and Dependency Injection architecture for Asteroids Royale 3D, a mobile-optimized Unity game. The architecture prioritizes:

- **Lightweight design** with minimal runtime overhead
- **Mobile-friendly** with zero reflection usage
- **Testability** through interface-based contracts
- **Maintainability** with clear service boundaries
- **Performance** with compile-time safety and AOT compatibility

### Architecture Goals

1. Decouple game systems through service interfaces
2. Enable easy testing with mock service implementations
3. Provide centralized service management
4. Minimize memory allocations and GC pressure
5. Support service lifecycle management
6. Ensure thread-safe service access where needed

---

## Design Principles

### 1. Interface Segregation
- Each service exposes a focused, single-responsibility interface
- Services depend on interfaces, not concrete implementations
- Interfaces are defined in their own files for clarity

### 2. Explicit Dependencies
- All dependencies declared through constructor injection or property injection
- No hidden dependencies through static access
- Clear service initialization order

### 3. Performance First
- **No reflection** - all service registration is explicit
- **Minimal allocations** - services reused across frames
- **Cache-friendly** - service references stored locally where frequently accessed
- **AOT-safe** - compatible with IL2CPP and mobile platforms

### 4. Testability
- All services implement interfaces
- Mock implementations for unit tests
- Service locator can be cleared/reset for test isolation

### 5. Mobile Optimization
- Lightweight service locator (single Dictionary lookup)
- Services lazy-initialized only when needed
- Memory-efficient service storage
- Thread-safe where required for background operations

---

## Service Locator Pattern

### Core Implementation

The Service Locator provides centralized service registration and retrieval:

```csharp
public static class ServiceLocator
{
    private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();
    private static readonly Dictionary<Type, Func<object>> factories = new Dictionary<Type, Func<object>>();
    private static bool isInitialized = false;

    // Register singleton service instance
    public static void Register<TService>(TService implementation) where TService : class
    {
        Type serviceType = typeof(TService);

        if (services.ContainsKey(serviceType))
        {
            Debug.LogWarning($"Service {serviceType.Name} already registered. Replacing...");
        }

        services[serviceType] = implementation;
    }

    // Register lazy service factory
    public static void RegisterLazy<TService>(Func<TService> factory) where TService : class
    {
        Type serviceType = typeof(TService);
        factories[serviceType] = () => factory();
    }

    // Retrieve service instance
    public static TService Get<TService>() where TService : class
    {
        Type serviceType = typeof(TService);

        // Check if already instantiated
        if (services.TryGetValue(serviceType, out object service))
        {
            return service as TService;
        }

        // Check if factory exists
        if (factories.TryGetValue(serviceType, out Func<object> factory))
        {
            TService instance = factory() as TService;
            services[serviceType] = instance;
            return instance;
        }

        Debug.LogError($"Service {serviceType.Name} not registered!");
        return null;
    }

    // Try to retrieve service (returns false if not found)
    public static bool TryGet<TService>(out TService service) where TService : class
    {
        service = Get<TService>();
        return service != null;
    }

    // Check if service is registered
    public static bool IsRegistered<TService>() where TService : class
    {
        Type serviceType = typeof(TService);
        return services.ContainsKey(serviceType) || factories.ContainsKey(serviceType);
    }

    // Unregister service (primarily for testing)
    public static void Unregister<TService>() where TService : class
    {
        Type serviceType = typeof(TService);
        services.Remove(serviceType);
        factories.Remove(serviceType);
    }

    // Clear all services (for testing and scene transitions)
    public static void Clear()
    {
        services.Clear();
        factories.Clear();
        isInitialized = false;
    }

    // Initialize flag for bootstrapper
    public static void MarkInitialized()
    {
        isInitialized = true;
    }

    public static bool IsInitialized => isInitialized;
}
```

### Design Rationale

1. **Generic Type Parameters**: Compile-time type safety, no casting needed
2. **Dictionary Storage**: O(1) lookup performance
3. **Lazy Initialization**: Services created only when first accessed
4. **No Reflection**: All registration and retrieval uses generics
5. **Simple API**: Register, Get, and Clear - easy to understand and use

---

## Core Service Interfaces

### 1. IPhysicsService

Manages physics simulation, collision detection, and spatial queries.

```csharp
public interface IPhysicsService
{
    // Physics simulation control
    void SetPhysicsTimeStep(float timeStep);
    void PausePhysics();
    void ResumePhysics();

    // Collision queries
    bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance, int layerMask);
    Collider[] OverlapSphere(Vector3 position, float radius, int layerMask);

    // Force application
    void ApplyForce(Rigidbody rb, Vector3 force, ForceMode mode);
    void ApplyExplosionForce(Vector3 explosionPosition, float explosionForce, float explosionRadius, int layerMask);

    // Spatial partitioning for performance
    List<Rigidbody> GetRigidBodiesInRadius(Vector3 position, float radius, int layerMask);

    // Performance metrics
    int GetActiveRigidbodyCount();
    float GetPhysicsFrameTime();
}
```

### 2. INetworkService

Handles network synchronization, matchmaking, and state replication.

```csharp
public interface INetworkService
{
    // Connection management
    bool IsConnected { get; }
    bool IsHost { get; }
    string LocalPlayerId { get; }

    void Connect(string serverAddress, int port);
    void Disconnect();
    void StartHost();

    // State synchronization
    void SendPlayerState(PlayerState state);
    void SendAsteroidState(AsteroidState state);
    void SendProjectileSpawn(ProjectileSpawnData data);

    // Events
    event Action<string> OnPlayerJoined;
    event Action<string> OnPlayerLeft;
    event Action<PlayerState> OnPlayerStateReceived;
    event Action<AsteroidState> OnAsteroidStateReceived;

    // Network statistics
    int GetPing();
    float GetPacketLoss();
    int GetConnectedPlayerCount();

    // Interpolation support
    void SetInterpolationDelay(float delaySeconds);
    float GetServerTime();
}
```

### 3. IAIService

Manages AI behavior, pathfinding, and decision-making for enemy asteroids.

```csharp
public interface IAIService
{
    // AI agent management
    void RegisterAIAgent(string agentId, IAIAgent agent);
    void UnregisterAIAgent(string agentId);

    // Behavior control
    void UpdateAI(float deltaTime);
    void SetGlobalAIEnabled(bool enabled);
    void SetAIUpdateRate(float updatesPerSecond);

    // Tactical queries
    Vector3 GetBestAttackPosition(Vector3 targetPosition, float minDistance, float maxDistance);
    bool IsPositionSafe(Vector3 position, float safetyRadius);
    List<Vector3> GetCoverPositions(Vector3 fromPosition, Vector3 threatPosition, float searchRadius);

    // Target selection
    Transform GetNearestPlayer(Vector3 fromPosition);
    Transform GetWeakestPlayer();
    Transform GetBestTarget(Vector3 fromPosition, AITargetingCriteria criteria);

    // Performance management
    void SetAIBudget(int maxAIUpdatesPerFrame);
    int GetActiveAICount();
    float GetAverageAIUpdateTime();
}
```

### 4. IInputService

Abstracts input handling for touch, gamepad, and keyboard/mouse.

```csharp
public interface IInputService
{
    // Input state queries
    Vector2 GetMovementInput();
    Vector2 GetAimInput();
    bool GetFireInput();
    bool GetFireInputDown();
    bool GetFireInputUp();

    // Touch-specific
    bool IsTouchActive();
    Vector2 GetTouchPosition(int touchIndex = 0);
    int GetTouchCount();

    // Gyroscope (mobile)
    bool IsGyroscopeAvailable();
    Vector3 GetGyroscopeRotationRate();
    Quaternion GetGyroscopeAttitude();

    // Input mode detection
    InputMode GetCurrentInputMode(); // Touch, Gamepad, KeyboardMouse
    event Action<InputMode> OnInputModeChanged;

    // Haptic feedback
    void TriggerHapticFeedback(HapticFeedbackType feedbackType);

    // Configuration
    void SetTouchSensitivity(float sensitivity);
    void SetGyroscopeEnabled(bool enabled);
}
```

### 5. IPerformanceMetricsService

Monitors and reports performance metrics for optimization.

```csharp
public interface IPerformanceMetricsService
{
    // Frame metrics
    float GetCurrentFPS();
    float GetAverageFPS();
    float GetMinFPS();
    float GetMaxFPS();
    float GetFrameTime();

    // Memory metrics
    long GetTotalMemoryUsage();
    long GetManagedMemoryUsage();
    long GetUnityMemoryUsage();
    int GetGCCollectionCount();

    // Rendering metrics
    int GetDrawCalls();
    int GetTriangleCount();
    int GetSetPassCalls();

    // Battery and thermal (mobile)
    float GetBatteryLevel();
    BatteryStatus GetBatteryStatus();
    ThermalState GetThermalState();

    // Performance level
    PerformanceLevel GetCurrentPerformanceLevel();
    void SetTargetPerformanceLevel(PerformanceLevel level);

    // Profiling markers
    void BeginSample(string sampleName);
    void EndSample();

    // Metrics reporting
    PerformanceReport GenerateReport();
    event Action<PerformanceLevel> OnPerformanceLevelChanged;
}
```

### 6. IResourceManager

Manages asset loading, unloading, and resource pools.

```csharp
public interface IResourceManager
{
    // Synchronous loading
    T Load<T>(string resourcePath) where T : UnityEngine.Object;
    GameObject Instantiate(string resourcePath, Vector3 position, Quaternion rotation);

    // Asynchronous loading
    void LoadAsync<T>(string resourcePath, Action<T> onLoaded) where T : UnityEngine.Object;
    void InstantiateAsync(string resourcePath, Vector3 position, Quaternion rotation, Action<GameObject> onInstantiated);

    // Resource unloading
    void Unload(string resourcePath);
    void UnloadUnusedAssets();

    // Preloading for performance
    void PreloadResources(string[] resourcePaths);
    bool IsResourceLoaded(string resourcePath);

    // Memory management
    long GetLoadedResourceMemoryUsage();
    void SetMemoryBudget(long maxBytes);

    // Addressables support (if using Unity Addressables)
    void LoadAddressable<T>(string address, Action<T> onLoaded) where T : UnityEngine.Object;
}
```

### 7. IPoolManager

Object pooling for frequently instantiated/destroyed objects.

```csharp
public interface IPoolManager
{
    // Pool creation
    void CreatePool(string poolName, GameObject prefab, int initialSize, int maxSize = -1);
    void CreatePool<T>(string poolName, T prefab, int initialSize, int maxSize = -1) where T : Component;

    // Object spawning
    GameObject Spawn(string poolName, Vector3 position, Quaternion rotation);
    T Spawn<T>(string poolName, Vector3 position, Quaternion rotation) where T : Component;

    // Object despawning
    void Despawn(GameObject obj, float delay = 0f);
    void DespawnAll(string poolName);

    // Pool management
    void WarmPool(string poolName, int count);
    void ClearPool(string poolName);
    void ClearAllPools();

    // Pool statistics
    int GetPoolSize(string poolName);
    int GetActiveCount(string poolName);
    int GetInactiveCount(string poolName);

    // Configuration
    void SetAutoExpand(string poolName, bool autoExpand);
    void SetCullDespawned(string poolName, int cullAbove, int cullDelay);
}
```

### 8. IAudioService

Audio playback and management.

```csharp
public interface IAudioService
{
    // Music control
    void PlayMusic(string musicName, bool loop = true, float fadeInTime = 0f);
    void StopMusic(float fadeOutTime = 0f);
    void PauseMusic();
    void ResumeMusic();

    // Sound effects
    void PlaySFX(string sfxName, Vector3 position = default);
    void PlaySFX(string sfxName, float volume, float pitch = 1f);
    void StopAllSFX();

    // 3D audio
    void Play3DAudio(string audioName, Vector3 position, float minDistance, float maxDistance);

    // Volume control
    void SetMasterVolume(float volume);
    void SetMusicVolume(float volume);
    void SetSFXVolume(float volume);
    float GetMasterVolume();
    float GetMusicVolume();
    float GetSFXVolume();

    // Audio mixing
    void SetAudioMixerParameter(string parameterName, float value);
}
```

### 9. ISaveService

Save/load game state and player progress.

```csharp
public interface ISaveService
{
    // Save data
    void Save(string key, object data);
    void SavePlayerData(PlayerData data);
    void SaveGameState(GameState state);

    // Load data
    T Load<T>(string key, T defaultValue = default);
    PlayerData LoadPlayerData();
    GameState LoadGameState();

    // Data management
    bool HasKey(string key);
    void DeleteKey(string key);
    void DeleteAll();

    // Auto-save
    void EnableAutoSave(float intervalSeconds);
    void DisableAutoSave();

    // Cloud sync (if supported)
    void SyncToCloud();
    void LoadFromCloud(Action<bool> onComplete);

    // Encryption
    void SetEncryptionKey(string key);
    bool IsEncryptionEnabled();
}
```

### 10. IUIService

UI management and navigation.

```csharp
public interface IUIService
{
    // Screen management
    void ShowScreen(string screenName);
    void HideScreen(string screenName);
    void HideAllScreens();
    T GetScreen<T>() where T : UIScreen;

    // Popup management
    void ShowPopup(string popupName, object data = null);
    void HidePopup(string popupName);
    void HideAllPopups();

    // HUD updates
    void UpdateHealth(float currentHealth, float maxHealth);
    void UpdateScore(int score);
    void UpdateAmmo(int currentAmmo, int maxAmmo);

    // Notifications
    void ShowNotification(string message, float duration = 3f);
    void ShowError(string errorMessage);

    // Loading screen
    void ShowLoadingScreen(string message = "Loading...");
    void HideLoadingScreen();
    void UpdateLoadingProgress(float progress);
}
```

---

## Service Registration and Lifecycle

### Lifecycle Stages

Services follow a defined lifecycle:

1. **Registration**: Service registered with ServiceLocator
2. **Lazy Creation**: Service instance created on first Get() call
3. **Initialization**: Service-specific initialization logic
4. **Runtime**: Service actively used by game systems
5. **Cleanup**: Service cleaned up on scene transition or app shutdown

### Service Lifecycle Interface

```csharp
public interface IServiceLifecycle
{
    // Called after service is created (before first use)
    void Initialize();

    // Called every frame (if service needs updates)
    void Update(float deltaTime);

    // Called when service should clean up resources
    void Cleanup();

    // Service initialization priority (lower = earlier)
    int InitializationPriority { get; }
}
```

### Service Registration Patterns

#### Pattern 1: Immediate Registration

```csharp
// Create and register service immediately
var physicsService = new PhysicsService();
ServiceLocator.Register<IPhysicsService>(physicsService);
```

#### Pattern 2: Lazy Registration

```csharp
// Register factory, service created when first requested
ServiceLocator.RegisterLazy<IPhysicsService>(() => new PhysicsService());
```

#### Pattern 3: MonoBehaviour Service

```csharp
// MonoBehaviour-based service (for Unity lifecycle hooks)
public class InputServiceProvider : MonoBehaviour
{
    private void Awake()
    {
        var inputService = new InputService();
        ServiceLocator.Register<IInputService>(inputService);
    }
}
```

### Service Initialization Order

Services must be initialized in dependency order:

```csharp
public static class ServiceInitializationOrder
{
    // Priority values (lower = earlier initialization)
    public const int RESOURCE_MANAGER = 0;      // First - loads assets
    public const int POOL_MANAGER = 10;         // Second - creates pools
    public const int SAVE_SERVICE = 20;         // Third - loads save data
    public const int AUDIO_SERVICE = 30;
    public const int INPUT_SERVICE = 40;
    public const int PHYSICS_SERVICE = 50;
    public const int NETWORK_SERVICE = 60;      // May depend on save service
    public const int AI_SERVICE = 70;           // Depends on physics
    public const int PERFORMANCE_METRICS = 80;
    public const int UI_SERVICE = 90;           // Last - displays UI
}
```

---

## Dependency Injection for MonoBehaviours

### Constructor Injection (Preferred)

Not directly supported by Unity MonoBehaviours, but can be simulated:

```csharp
public class PlayerController : MonoBehaviour
{
    private IInputService inputService;
    private IPhysicsService physicsService;
    private IAudioService audioService;

    // Called by dependency injection framework or manually
    public void Inject(IInputService input, IPhysicsService physics, IAudioService audio)
    {
        inputService = input;
        physicsService = physics;
        audioService = audio;
    }

    private void Awake()
    {
        // Fallback to service locator if not injected
        if (inputService == null)
        {
            inputService = ServiceLocator.Get<IInputService>();
            physicsService = ServiceLocator.Get<IPhysicsService>();
            audioService = ServiceLocator.Get<IAudioService>();
        }
    }
}
```

### Property Injection

```csharp
public class AsteroidSpawner : MonoBehaviour
{
    [Inject] public IPoolManager PoolManager { get; set; }
    [Inject] public INetworkService NetworkService { get; set; }

    private void Awake()
    {
        // DI framework can inject, or fallback to service locator
        DependencyInjector.Inject(this);
    }
}
```

### Service Locator Injection (Pragmatic Approach)

```csharp
public class ProjectileController : MonoBehaviour
{
    private IPhysicsService physics;
    private INetworkService network;
    private IPoolManager pool;

    private void Awake()
    {
        // Cache service references in Awake for performance
        physics = ServiceLocator.Get<IPhysicsService>();
        network = ServiceLocator.Get<INetworkService>();
        pool = ServiceLocator.Get<IPoolManager>();
    }

    private void OnEnable()
    {
        // Services ready to use
        physics.ApplyForce(GetComponent<Rigidbody>(), transform.forward * 1000f, ForceMode.Impulse);
    }
}
```

### Dependency Injection Helper

```csharp
public static class DependencyInjector
{
    public static void Inject(MonoBehaviour target)
    {
        Type targetType = target.GetType();

        // Find all properties with [Inject] attribute
        var properties = targetType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<InjectAttribute>() != null);

        foreach (var property in properties)
        {
            // Get service from locator
            var getMethod = typeof(ServiceLocator).GetMethod("Get").MakeGenericMethod(property.PropertyType);
            var service = getMethod.Invoke(null, null);

            if (service != null)
            {
                property.SetValue(target, service);
            }
            else
            {
                Debug.LogError($"Failed to inject {property.PropertyType.Name} into {targetType.Name}");
            }
        }
    }
}

[AttributeUsage(AttributeTargets.Property)]
public class InjectAttribute : Attribute { }
```

**Note**: The DependencyInjector uses reflection, so use sparingly. For mobile performance, prefer manual ServiceLocator.Get() in Awake().

---

## Bootstrapping and Initialization

### Game Bootstrapper

The bootstrapper initializes all services in the correct order:

```csharp
public class GameBootstrapper : MonoBehaviour
{
    [SerializeField] private bool initializeOnAwake = true;
    [SerializeField] private bool dontDestroyOnLoad = true;

    private void Awake()
    {
        if (dontDestroyOnLoad)
        {
            DontDestroyOnLoad(gameObject);
        }

        if (initializeOnAwake)
        {
            InitializeServices();
        }
    }

    public void InitializeServices()
    {
        if (ServiceLocator.IsInitialized)
        {
            Debug.LogWarning("Services already initialized!");
            return;
        }

        Debug.Log("Initializing game services...");

        // Register all services in dependency order
        RegisterCoreServices();
        RegisterGameServices();
        RegisterUIServices();

        // Initialize services that implement IServiceLifecycle
        InitializeLifecycleServices();

        ServiceLocator.MarkInitialized();
        Debug.Log("Service initialization complete!");
    }

    private void RegisterCoreServices()
    {
        // Priority 0-30: Core infrastructure
        ServiceLocator.RegisterLazy<IResourceManager>(() => new ResourceManager());
        ServiceLocator.RegisterLazy<IPoolManager>(() => new PoolManager());
        ServiceLocator.RegisterLazy<ISaveService>(() => new SaveService());
        ServiceLocator.RegisterLazy<IAudioService>(() => new AudioService());
    }

    private void RegisterGameServices()
    {
        // Priority 40-70: Game systems
        ServiceLocator.RegisterLazy<IInputService>(() => new InputService());
        ServiceLocator.RegisterLazy<IPhysicsService>(() => new PhysicsService());
        ServiceLocator.RegisterLazy<INetworkService>(() => new NetworkService());
        ServiceLocator.RegisterLazy<IAIService>(() => new AIService());
    }

    private void RegisterUIServices()
    {
        // Priority 80-90: UI and metrics
        ServiceLocator.RegisterLazy<IPerformanceMetricsService>(() => new PerformanceMetricsService());
        ServiceLocator.RegisterLazy<IUIService>(() => new UIService());
    }

    private void InitializeLifecycleServices()
    {
        // Get all registered services
        var services = GetAllRegisteredServices();

        // Sort by initialization priority
        var lifecycleServices = services
            .OfType<IServiceLifecycle>()
            .OrderBy(s => s.InitializationPriority)
            .ToList();

        // Initialize in order
        foreach (var service in lifecycleServices)
        {
            try
            {
                service.Initialize();
                Debug.Log($"Initialized {service.GetType().Name}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to initialize {service.GetType().Name}: {ex.Message}");
            }
        }
    }

    private void Update()
    {
        // Update services that need per-frame updates
        if (!ServiceLocator.IsInitialized) return;

        float deltaTime = Time.deltaTime;

        // Update lifecycle services
        if (ServiceLocator.TryGet<IPerformanceMetricsService>(out var perfService))
        {
            (perfService as IServiceLifecycle)?.Update(deltaTime);
        }

        if (ServiceLocator.TryGet<IAIService>(out var aiService))
        {
            aiService.UpdateAI(deltaTime);
        }
    }

    private void OnDestroy()
    {
        CleanupServices();
    }

    private void OnApplicationQuit()
    {
        CleanupServices();
    }

    private void CleanupServices()
    {
        if (!ServiceLocator.IsInitialized) return;

        Debug.Log("Cleaning up game services...");

        var services = GetAllRegisteredServices();
        var lifecycleServices = services.OfType<IServiceLifecycle>();

        foreach (var service in lifecycleServices)
        {
            try
            {
                service.Cleanup();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error cleaning up {service.GetType().Name}: {ex.Message}");
            }
        }

        ServiceLocator.Clear();
    }

    private List<object> GetAllRegisteredServices()
    {
        // Helper to get all registered services
        // Implementation depends on exposing services from ServiceLocator
        return new List<object>();
    }
}
```

### Scene-Specific Service Registration

```csharp
public class GameSceneInitializer : MonoBehaviour
{
    private void Awake()
    {
        // Register scene-specific services
        if (!ServiceLocator.IsRegistered<IGameModeService>())
        {
            var gameModeService = new BattleRoyaleGameMode();
            ServiceLocator.Register<IGameModeService>(gameModeService);
        }
    }

    private void OnDestroy()
    {
        // Unregister scene-specific services
        if (ServiceLocator.IsRegistered<IGameModeService>())
        {
            ServiceLocator.Unregister<IGameModeService>();
        }
    }
}
```

---

## Singleton Pattern Guidelines

### When to Use Singletons

**✅ Appropriate Uses:**
- Services that truly have one instance (SaveService, InputService)
- Services that need to persist across scenes
- Services that manage global state

**❌ Inappropriate Uses:**
- Game entities (Players, Asteroids) - use object pooling
- UI controllers - use instance references
- Components that should have multiple instances

### Singleton Implementation

```csharp
public class SingletonService<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T instance;
    private static readonly object lockObject = new object();
    private static bool isQuitting = false;

    public static T Instance
    {
        get
        {
            if (isQuitting)
            {
                Debug.LogWarning($"[Singleton] Instance of {typeof(T)} already destroyed. Returning null.");
                return null;
            }

            lock (lockObject)
            {
                if (instance == null)
                {
                    instance = FindObjectOfType<T>();

                    if (instance == null)
                    {
                        GameObject singleton = new GameObject($"{typeof(T).Name} (Singleton)");
                        instance = singleton.AddComponent<T>();
                        DontDestroyOnLoad(singleton);
                    }
                }

                return instance;
            }
        }
    }

    protected virtual void Awake()
    {
        if (instance == null)
        {
            instance = this as T;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Debug.LogWarning($"Duplicate singleton instance of {typeof(T).Name} destroyed.");
            Destroy(gameObject);
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
```

### Singleton vs Service Locator

**Use Singleton When:**
- MonoBehaviour lifecycle needed (Update, Coroutines)
- Scene persistence required
- Unity-specific features needed (DontDestroyOnLoad)

**Use Service Locator When:**
- Pure C# classes (no MonoBehaviour dependency)
- Better testability required
- Multiple implementations possible
- Dependency injection preferred

**Best Practice:** Use ServiceLocator for registration, Singleton for MonoBehaviour persistence:

```csharp
public class InputServiceProvider : SingletonService<InputServiceProvider>
{
    private InputService inputService;

    protected override void Awake()
    {
        base.Awake();

        // Create and register service
        inputService = new InputService();
        ServiceLocator.Register<IInputService>(inputService);
    }

    private void Update()
    {
        // MonoBehaviour-specific updates
        inputService?.Update(Time.deltaTime);
    }

    private void OnDestroy()
    {
        base.OnDestroy();

        // Cleanup and unregister
        inputService?.Cleanup();
        ServiceLocator.Unregister<IInputService>();
    }
}
```

---

## Testing Support

### Mock Service Implementation

```csharp
// Mock physics service for unit tests
public class MockPhysicsService : IPhysicsService
{
    public List<Vector3> AppliedForces { get; private set; } = new List<Vector3>();
    public int RaycastCallCount { get; private set; }

    public void ApplyForce(Rigidbody rb, Vector3 force, ForceMode mode)
    {
        AppliedForces.Add(force);
    }

    public bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance, int layerMask)
    {
        RaycastCallCount++;
        hit = default;
        return false; // Customize per test
    }

    // Implement other interface methods with test-friendly behavior
    public void SetPhysicsTimeStep(float timeStep) { }
    public void PausePhysics() { }
    public void ResumePhysics() { }
    public Collider[] OverlapSphere(Vector3 position, float radius, int layerMask) => new Collider[0];
    public void ApplyExplosionForce(Vector3 explosionPosition, float explosionForce, float explosionRadius, int layerMask) { }
    public List<Rigidbody> GetRigidBodiesInRadius(Vector3 position, float radius, int layerMask) => new List<Rigidbody>();
    public int GetActiveRigidbodyCount() => 0;
    public float GetPhysicsFrameTime() => 0.02f;
}
```

### Test Setup and Teardown

```csharp
[TestFixture]
public class PlayerControllerTests
{
    private MockPhysicsService mockPhysics;
    private MockInputService mockInput;
    private PlayerController player;

    [SetUp]
    public void Setup()
    {
        // Clear service locator
        ServiceLocator.Clear();

        // Register mock services
        mockPhysics = new MockPhysicsService();
        mockInput = new MockInputService();

        ServiceLocator.Register<IPhysicsService>(mockPhysics);
        ServiceLocator.Register<IInputService>(mockInput);

        // Create test object
        GameObject playerObj = new GameObject("TestPlayer");
        player = playerObj.AddComponent<PlayerController>();
    }

    [TearDown]
    public void Teardown()
    {
        // Clean up
        if (player != null)
        {
            Object.DestroyImmediate(player.gameObject);
        }

        ServiceLocator.Clear();
    }

    [Test]
    public void TestPlayerMovement()
    {
        // Arrange
        mockInput.SetMovementInput(Vector2.right);

        // Act
        player.ProcessMovement();

        // Assert
        Assert.AreEqual(1, mockPhysics.AppliedForces.Count);
        Assert.Greater(mockPhysics.AppliedForces[0].x, 0);
    }
}
```

### Spy Pattern for Verification

```csharp
public class SpyNetworkService : INetworkService
{
    public List<PlayerState> SentPlayerStates { get; } = new List<PlayerState>();
    public List<ProjectileSpawnData> SentProjectiles { get; } = new List<ProjectileSpawnData>();

    public bool IsConnected { get; set; } = true;
    public bool IsHost { get; set; } = false;
    public string LocalPlayerId { get; set; } = "test-player-123";

    public void SendPlayerState(PlayerState state)
    {
        SentPlayerStates.Add(state);
    }

    public void SendProjectileSpawn(ProjectileSpawnData data)
    {
        SentProjectiles.Add(data);
    }

    // Verification helpers
    public bool DidSendPlayerState(string playerId)
    {
        return SentPlayerStates.Any(s => s.PlayerId == playerId);
    }

    public int GetProjectileCount()
    {
        return SentProjectiles.Count;
    }

    // Stub remaining interface methods...
}
```

### Test Service Factory

```csharp
public static class TestServiceFactory
{
    public static void RegisterAllMockServices()
    {
        ServiceLocator.Register<IPhysicsService>(new MockPhysicsService());
        ServiceLocator.Register<INetworkService>(new MockNetworkService());
        ServiceLocator.Register<IAIService>(new MockAIService());
        ServiceLocator.Register<IInputService>(new MockInputService());
        ServiceLocator.Register<IPerformanceMetricsService>(new MockPerformanceMetricsService());
        ServiceLocator.Register<IResourceManager>(new MockResourceManager());
        ServiceLocator.Register<IPoolManager>(new MockPoolManager());
        ServiceLocator.Register<IAudioService>(new MockAudioService());
        ServiceLocator.Register<ISaveService>(new MockSaveService());
        ServiceLocator.Register<IUIService>(new MockUIService());
    }

    public static void RegisterProductionServices()
    {
        // Use real implementations for integration tests
        ServiceLocator.Register<IPhysicsService>(new PhysicsService());
        ServiceLocator.Register<IInputService>(new InputService());
        // etc...
    }
}
```

---

## Performance Considerations

### 1. Avoid Reflection at Runtime

**❌ BAD - Uses reflection:**
```csharp
public static object Get(Type serviceType)
{
    // Reflection is slow and not AOT-compatible
    return services[serviceType];
}
```

**✅ GOOD - Uses generics:**
```csharp
public static TService Get<TService>() where TService : class
{
    // Compile-time type safety, no reflection
    Type serviceType = typeof(TService);
    return services[serviceType] as TService;
}
```

### 2. Cache Service References

**❌ BAD - Retrieves every frame:**
```csharp
private void Update()
{
    // Service lookup every frame!
    var input = ServiceLocator.Get<IInputService>();
    ProcessInput(input);
}
```

**✅ GOOD - Cache in Awake:**
```csharp
private IInputService input;

private void Awake()
{
    // Retrieve once, cache forever
    input = ServiceLocator.Get<IInputService>();
}

private void Update()
{
    ProcessInput(input);
}
```

### 3. Minimize Allocations

**Service Locator Implementation:**
```csharp
// Pre-allocate dictionary with expected capacity
private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>(32);

// Reuse Type references (cached by CLR)
Type serviceType = typeof(TService);

// No boxing/unboxing with generics
return services[serviceType] as TService;
```

### 4. Lazy Initialization

```csharp
// Service created only when first needed
ServiceLocator.RegisterLazy<IPhysicsService>(() => {
    var service = new PhysicsService();
    service.Initialize();
    return service;
});
```

### 5. Service Update Budgeting

```csharp
public class PerformanceMetricsService : IPerformanceMetricsService, IServiceLifecycle
{
    private const int UPDATE_INTERVAL_FRAMES = 30; // Update every 30 frames
    private int frameCounter = 0;

    public void Update(float deltaTime)
    {
        frameCounter++;

        if (frameCounter >= UPDATE_INTERVAL_FRAMES)
        {
            // Expensive metrics calculation
            RecalculateMetrics();
            frameCounter = 0;
        }
    }
}
```

### 6. Struct-Based Data Transfer

```csharp
// Use structs for frequently passed data (no heap allocations)
public struct PlayerState
{
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector3 Velocity;
    public float Health;
    public int Ammo;
}

// Interface uses struct
public interface INetworkService
{
    void SendPlayerState(PlayerState state); // No allocation
}
```

### 7. Object Pooling for Services

```csharp
public interface IPoolManager
{
    // Reuse objects instead of creating/destroying
    T Spawn<T>(string poolName, Vector3 position, Quaternion rotation) where T : Component;
    void Despawn(GameObject obj, float delay = 0f);
}

// Usage
var projectile = poolManager.Spawn<Projectile>("Projectile", position, rotation);
// Later...
poolManager.Despawn(projectile.gameObject);
```

### Performance Budget Guidelines

| Operation | Target Time | Notes |
|-----------|-------------|-------|
| Service Registration | < 0.1ms | During initialization only |
| Service Retrieval (first) | < 0.01ms | Lazy instantiation |
| Service Retrieval (cached) | < 0.001ms | Dictionary lookup |
| Service Update | < 0.5ms | Per frame budget |
| Service Cleanup | < 1ms | On scene unload |

---

## Thread Safety

### Thread-Safe Service Access

```csharp
public static class ThreadSafeServiceLocator
{
    private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();
    private static readonly object lockObject = new object();

    public static void Register<TService>(TService implementation) where TService : class
    {
        lock (lockObject)
        {
            Type serviceType = typeof(TService);
            services[serviceType] = implementation;
        }
    }

    public static TService Get<TService>() where TService : class
    {
        lock (lockObject)
        {
            Type serviceType = typeof(TService);
            if (services.TryGetValue(serviceType, out object service))
            {
                return service as TService;
            }
            return null;
        }
    }
}
```

**Note:** Thread safety adds overhead. Only use for services accessed from background threads.

### Services with Async Operations

```csharp
public interface INetworkService
{
    // Async methods for network operations
    Task<bool> ConnectAsync(string serverAddress, int port);
    Task<PlayerState> GetPlayerStateAsync(string playerId);

    // Thread-safe state queries
    bool IsConnected { get; } // Volatile or locked
}

public class NetworkService : INetworkService
{
    private volatile bool isConnected;

    public bool IsConnected => isConnected;

    public async Task<bool> ConnectAsync(string serverAddress, int port)
    {
        // Background network operation
        await Task.Run(() => {
            // Connection logic
        });

        isConnected = true;
        return true;
    }
}
```

### Main Thread Marshalling

```csharp
public class UnityMainThreadDispatcher : MonoBehaviour
{
    private static readonly Queue<Action> executionQueue = new Queue<Action>();
    private static readonly object queueLock = new object();

    public static void Enqueue(Action action)
    {
        lock (queueLock)
        {
            executionQueue.Enqueue(action);
        }
    }

    private void Update()
    {
        // Execute queued actions on main thread
        lock (queueLock)
        {
            while (executionQueue.Count > 0)
            {
                executionQueue.Dequeue()?.Invoke();
            }
        }
    }
}

// Usage from background thread
Task.Run(() => {
    var data = PerformExpensiveCalculation();

    // Marshal back to main thread for Unity API calls
    UnityMainThreadDispatcher.Enqueue(() => {
        UpdateUI(data);
    });
});
```

### Thread-Safe Service Example

```csharp
public class PhysicsQueryService : IPhysicsService
{
    private readonly ConcurrentQueue<RaycastRequest> raycastQueue = new ConcurrentQueue<RaycastRequest>();
    private readonly ConcurrentQueue<RaycastResult> raycastResults = new ConcurrentQueue<RaycastResult>();

    // Called from background thread
    public void QueueRaycast(RaycastRequest request)
    {
        raycastQueue.Enqueue(request);
    }

    // Called from main thread (Update)
    public void ProcessRaycastQueue()
    {
        while (raycastQueue.TryDequeue(out RaycastRequest request))
        {
            // Physics queries must be on main thread in Unity
            bool hit = Physics.Raycast(request.Origin, request.Direction, out RaycastHit hitInfo);

            raycastResults.Enqueue(new RaycastResult {
                RequestId = request.Id,
                Hit = hit,
                HitInfo = hitInfo
            });
        }
    }

    // Called from background thread
    public bool TryGetRaycastResult(int requestId, out RaycastResult result)
    {
        // Check results queue
        // Implementation depends on specific needs
    }
}
```

### Thread Safety Guidelines

1. **Main Thread Only**: Unity API calls (GameObject, Transform, Physics, etc.)
2. **Background Thread Safe**: Pure C# logic, network operations, file I/O
3. **Synchronization Primitives**: Use `lock`, `ConcurrentQueue`, `Volatile` where needed
4. **Marshalling**: Use UnityMainThreadDispatcher for callbacks to main thread
5. **Read-Only Data**: Immutable data structures are inherently thread-safe

---

## Implementation Examples

### Example 1: Player Movement with Services

```csharp
public class PlayerMovementController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float rotationSpeed = 180f;

    // Cached service references
    private IInputService inputService;
    private IPhysicsService physicsService;
    private IAudioService audioService;

    private Rigidbody rb;

    private void Awake()
    {
        // Cache services once
        inputService = ServiceLocator.Get<IInputService>();
        physicsService = ServiceLocator.Get<IPhysicsService>();
        audioService = ServiceLocator.Get<IAudioService>();

        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        // Get input from service
        Vector2 moveInput = inputService.GetMovementInput();

        if (moveInput.sqrMagnitude > 0.01f)
        {
            // Calculate movement
            Vector3 moveDirection = new Vector3(moveInput.x, 0, moveInput.y);
            Vector3 force = moveDirection * moveSpeed;

            // Apply force through physics service
            physicsService.ApplyForce(rb, force, ForceMode.Force);

            // Play movement audio
            audioService.PlaySFX("PlayerThrust", 0.5f);
        }
    }
}
```

### Example 2: Asteroid Spawner with Pooling

```csharp
public class AsteroidSpawner : MonoBehaviour
{
    [SerializeField] private GameObject asteroidPrefab;
    [SerializeField] private int poolSize = 50;
    [SerializeField] private float spawnRadius = 100f;

    private IPoolManager poolManager;
    private INetworkService networkService;

    private void Awake()
    {
        poolManager = ServiceLocator.Get<IPoolManager>();
        networkService = ServiceLocator.Get<INetworkService>();

        // Create asteroid pool
        poolManager.CreatePool("Asteroid", asteroidPrefab, poolSize, maxSize: 200);
    }

    public void SpawnAsteroid(Vector3 position, Vector3 velocity)
    {
        // Spawn from pool
        var asteroid = poolManager.Spawn<Asteroid>("Asteroid", position, Quaternion.identity);

        if (asteroid != null)
        {
            asteroid.Initialize(velocity);

            // Notify network if host
            if (networkService.IsHost)
            {
                networkService.SendAsteroidState(new AsteroidState {
                    Position = position,
                    Velocity = velocity
                });
            }
        }
    }

    public void DespawnAsteroid(GameObject asteroid)
    {
        poolManager.Despawn(asteroid, delay: 0.1f);
    }
}
```

### Example 3: AI Enemy with Multiple Services

```csharp
public class AIEnemyController : MonoBehaviour, IAIAgent
{
    private IAIService aiService;
    private IPhysicsService physicsService;
    private INetworkService networkService;
    private IPoolManager poolManager;

    private string agentId;
    private Transform target;

    private void Awake()
    {
        // Cache all required services
        aiService = ServiceLocator.Get<IAIService>();
        physicsService = ServiceLocator.Get<IPhysicsService>();
        networkService = ServiceLocator.Get<INetworkService>();
        poolManager = ServiceLocator.Get<IPoolManager>();

        agentId = System.Guid.NewGuid().ToString();
    }

    private void OnEnable()
    {
        // Register with AI service
        aiService.RegisterAIAgent(agentId, this);
    }

    private void OnDisable()
    {
        // Unregister from AI service
        aiService.UnregisterAIAgent(agentId);
    }

    public void UpdateAI(float deltaTime)
    {
        // Called by AIService during its update

        // Find target
        target = aiService.GetNearestPlayer(transform.position);

        if (target != null)
        {
            // Get tactical position
            Vector3 attackPosition = aiService.GetBestAttackPosition(
                target.position,
                minDistance: 10f,
                maxDistance: 30f
            );

            // Move towards attack position
            Vector3 direction = (attackPosition - transform.position).normalized;
            physicsService.ApplyForce(GetComponent<Rigidbody>(), direction * 100f, ForceMode.Force);

            // Check if can fire
            if (CanFireAtTarget())
            {
                FireProjectile();
            }
        }
    }

    private bool CanFireAtTarget()
    {
        if (target == null) return false;

        // Raycast to check line of sight
        Vector3 directionToTarget = (target.position - transform.position).normalized;
        return physicsService.Raycast(
            transform.position,
            directionToTarget,
            out RaycastHit hit,
            maxDistance: 50f,
            layerMask: LayerMask.GetMask("Player")
        );
    }

    private void FireProjectile()
    {
        // Spawn projectile from pool
        var projectile = poolManager.Spawn<Projectile>(
            "EnemyProjectile",
            transform.position + transform.forward * 2f,
            transform.rotation
        );

        if (projectile != null && networkService.IsHost)
        {
            // Notify network
            networkService.SendProjectileSpawn(new ProjectileSpawnData {
                ProjectileType = "EnemyProjectile",
                Position = projectile.transform.position,
                Velocity = transform.forward * 50f
            });
        }
    }
}
```

### Example 4: Performance-Adaptive System

```csharp
public class AdaptiveQualityManager : MonoBehaviour
{
    private IPerformanceMetricsService perfMetrics;
    private PerformanceLevel currentLevel;

    private void Awake()
    {
        perfMetrics = ServiceLocator.Get<IPerformanceMetricsService>();

        // Subscribe to performance changes
        perfMetrics.OnPerformanceLevelChanged += OnPerformanceLevelChanged;
    }

    private void OnDestroy()
    {
        if (perfMetrics != null)
        {
            perfMetrics.OnPerformanceLevelChanged -= OnPerformanceLevelChanged;
        }
    }

    private void Update()
    {
        // Monitor performance
        float currentFPS = perfMetrics.GetCurrentFPS();
        ThermalState thermalState = perfMetrics.GetThermalState();

        // Adjust quality based on metrics
        if (currentFPS < 30f || thermalState == ThermalState.Critical)
        {
            perfMetrics.SetTargetPerformanceLevel(PerformanceLevel.Low);
        }
        else if (currentFPS > 55f && thermalState == ThermalState.Nominal)
        {
            perfMetrics.SetTargetPerformanceLevel(PerformanceLevel.High);
        }
    }

    private void OnPerformanceLevelChanged(PerformanceLevel newLevel)
    {
        currentLevel = newLevel;
        ApplyQualitySettings(newLevel);
    }

    private void ApplyQualitySettings(PerformanceLevel level)
    {
        switch (level)
        {
            case PerformanceLevel.Low:
                QualitySettings.shadowDistance = 20f;
                QualitySettings.particleRaycastBudget = 64;
                break;

            case PerformanceLevel.Medium:
                QualitySettings.shadowDistance = 50f;
                QualitySettings.particleRaycastBudget = 256;
                break;

            case PerformanceLevel.High:
                QualitySettings.shadowDistance = 100f;
                QualitySettings.particleRaycastBudget = 512;
                break;
        }
    }
}
```

---

## Summary

This Service Locator and Dependency Injection architecture provides:

1. **Lightweight, Mobile-Optimized Design**
   - No reflection at runtime
   - Minimal allocations
   - Fast dictionary lookups
   - AOT/IL2CPP compatible

2. **Clear Service Contracts**
   - 10 core service interfaces
   - Interface-based dependencies
   - Single responsibility per service

3. **Testability**
   - Mock service implementations
   - Service isolation in tests
   - Easy test setup/teardown

4. **Flexible Dependency Injection**
   - Constructor injection pattern
   - Property injection with attributes
   - Service Locator fallback

5. **Managed Lifecycle**
   - Ordered service initialization
   - Lazy service creation
   - Cleanup on shutdown

6. **Performance Optimized**
   - Cached service references
   - Struct-based data transfer
   - Update budgeting
   - Object pooling

7. **Thread Safety**
   - Thread-safe service access where needed
   - Main thread marshalling
   - Async operation support

### Next Steps

1. Implement core service interfaces in `src/Core/Services/`
2. Create ServiceLocator class in `src/Core/ServiceLocator.cs`
3. Build GameBootstrapper in `src/Core/GameBootstrapper.cs`
4. Develop mock services for testing in `tests/Core/Mocks/`
5. Integrate services into existing game systems

---

**Document Status:** Complete
**Ready for Implementation:** Yes
**Dependencies:** None - foundational architecture
