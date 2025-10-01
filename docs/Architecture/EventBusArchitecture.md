# Event Bus Architecture
## Asteroids Royale 3D - Decoupled Communication System

**Version:** 1.0.0
**Date:** 2025-09-30
**Status:** Design Complete
**Architect:** System Architecture Designer

---

## Executive Summary

This document defines the event-driven architecture for Asteroids Royale 3D, providing a decoupled, performant, and scalable communication system between game subsystems. The event bus enables loose coupling while maintaining high performance through object pooling, priority-based execution, and optimized memory management.

### Key Design Goals

1. **Decoupling:** Minimize dependencies between subsystems
2. **Performance:** Zero-allocation event dispatch for critical paths
3. **Type Safety:** Compile-time type checking for event handlers
4. **Debuggability:** Comprehensive event flow tracking
5. **Scalability:** Support for 60+ concurrent players in battle royale mode
6. **Thread Safety:** Safe multi-threaded event dispatch
7. **Unity Integration:** Seamless integration with Unity's event system

---

## Table of Contents

1. [System Overview](#system-overview)
2. [Event Type Hierarchy](#event-type-hierarchy)
3. [Event Bus Pattern](#event-bus-pattern)
4. [Subscription Management](#subscription-management)
5. [Event Priorities and Execution Order](#event-priorities-and-execution-order)
6. [Event Filtering and Routing](#event-filtering-and-routing)
7. [Performance Optimization](#performance-optimization)
8. [Thread Safety](#thread-safety)
9. [Debug and Logging Support](#debug-and-logging-support)
10. [Unity Integration](#unity-integration)
11. [Event Taxonomy](#event-taxonomy)
12. [Architecture Decision Records](#architecture-decision-records)

---

## System Overview

### Architecture Pattern

The Event Bus implements a **centralized mediator pattern** with the following characteristics:

- **Single Global Instance:** Accessible via singleton or dependency injection
- **Type-Safe Subscriptions:** Generic event handlers with compile-time type checking
- **Priority Queuing:** Multiple event queues based on priority levels
- **Object Pooling:** Pre-allocated event instances for hot paths
- **Async Dispatch:** Non-blocking event delivery with optional synchronous mode

### Component Interaction Diagram (C4 Level 3)

```
┌─────────────────────────────────────────────────────────────────┐
│                        Event Bus Core                            │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐          │
│  │  Event Queue │  │ Subscription │  │ Event Pool   │          │
│  │  Manager     │  │ Registry     │  │ Manager      │          │
│  └──────────────┘  └──────────────┘  └──────────────┘          │
│         │                 │                 │                    │
│         └─────────────────┴─────────────────┘                    │
│                           │                                      │
└───────────────────────────┼──────────────────────────────────────┘
                            │
          ┌─────────────────┼─────────────────┐
          │                 │                 │
    ┌─────▼─────┐    ┌─────▼─────┐    ┌─────▼─────┐
    │  Physics  │    │  Network  │    │    AI     │
    │  System   │    │  System   │    │  System   │
    └───────────┘    └───────────┘    └───────────┘
          │                 │                 │
    ┌─────▼─────┐    ┌─────▼─────┐    ┌─────▼─────┐
    │   Input   │    │   Game    │    │Performance│
    │  System   │    │  State    │    │  Monitor  │
    └───────────┘    └───────────┘    └───────────┘
```

### Data Flow

```
Publisher                Event Bus                 Subscribers
   │                        │                          │
   │──Publish(event)───────>│                          │
   │                        │──Type Check──>           │
   │                        │──Priority Queue──>       │
   │                        │──Filter Match──>         │
   │                        │──Dispatch───────────────>│
   │                        │                          │──Handle
   │                        │                          │──Update State
   │                        │<─────Optional Response───│
   │<──Event Completed──────│                          │
```

---

## Event Type Hierarchy

### Base Event Interface

```csharp
/// <summary>
/// Base interface for all events in the system
/// </summary>
public interface IEvent
{
    /// <summary>Unique identifier for this event instance</summary>
    string EventId { get; }

    /// <summary>Timestamp when event was created (Unity Time.time)</summary>
    float Timestamp { get; }

    /// <summary>Priority level for event processing</summary>
    EventPriority Priority { get; }

    /// <summary>Event type identifier for filtering</summary>
    EventType Type { get; }

    /// <summary>Source component/system that generated the event</summary>
    string Source { get; }

    /// <summary>Whether this event should be logged for debugging</summary>
    bool IsLoggable { get; }

    /// <summary>Whether this event can be cancelled by handlers</summary>
    bool IsCancellable { get; }

    /// <summary>Whether this event has been cancelled</summary>
    bool IsCancelled { get; set; }

    /// <summary>Reset event state for object pooling</summary>
    void Reset();
}
```

### Event Type Enumeration

```csharp
[Flags]
public enum EventType
{
    None            = 0,

    // Game State Events (0x0001 - 0x00FF)
    GameState       = 0x0001,
    MatchStart      = 0x0002 | GameState,
    PhaseTransition = 0x0004 | GameState,
    GameOver        = 0x0008 | GameState,
    PlayerEliminated= 0x0010 | GameState,

    // Physics Events (0x0100 - 0x01FF)
    Physics         = 0x0100,
    Collision       = 0x0200 | Physics,
    PortalCrossing  = 0x0400 | Physics,
    BarrierHit      = 0x0800 | Physics,
    ZoneBoundary    = 0x1000 | Physics,

    // Network Events (0x0200 - 0x02FF)
    Network         = 0x0200,
    PlayerConnected = 0x0400 | Network,
    PlayerDisconnected = 0x0800 | Network,
    StateSync       = 0x1000 | Network,
    LagSpike        = 0x2000 | Network,

    // AI Events (0x0400 - 0x04FF)
    AI              = 0x0400,
    TargetAcquired  = 0x0800 | AI,
    BehaviorChange  = 0x1000 | AI,
    PathfindingComplete = 0x2000 | AI,
    ThreatDetected  = 0x4000 | AI,

    // Input Events (0x0800 - 0x08FF)
    Input           = 0x0800,
    GestureDetected = 0x1000 | Input,
    ControllerConnected = 0x2000 | Input,
    TouchInput      = 0x4000 | Input,

    // Performance Events (0x1000 - 0x10FF)
    Performance     = 0x1000,
    FPSDrop         = 0x2000 | Performance,
    ThermalWarning  = 0x4000 | Performance,
    MemoryPressure  = 0x8000 | Performance,

    // All categories mask
    All             = 0xFFFF
}
```

### Event Priority Levels

```csharp
public enum EventPriority
{
    /// <summary>
    /// Critical events that must be processed immediately
    /// Examples: Player death, game over, critical errors
    /// Processing time: < 1ms
    /// </summary>
    Critical = 0,

    /// <summary>
    /// High priority events for gameplay-critical updates
    /// Examples: Collisions, input events, state changes
    /// Processing time: < 5ms
    /// </summary>
    High = 1,

    /// <summary>
    /// Normal priority for standard game events
    /// Examples: AI updates, non-critical network messages
    /// Processing time: < 16ms (1 frame)
    /// </summary>
    Normal = 2,

    /// <summary>
    /// Low priority for non-critical background events
    /// Examples: Analytics, debug logging, UI updates
    /// Processing time: Can span multiple frames
    /// </summary>
    Low = 3,

    /// <summary>
    /// Deferred events processed during idle time
    /// Examples: Statistics updates, async file operations
    /// Processing time: No time constraint
    /// </summary>
    Deferred = 4
}
```

### Concrete Event Classes

```csharp
// Game State Events
public class GameEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public GamePhase CurrentPhase { get; set; }
    public GamePhase NextPhase { get; set; }
    public int PlayersRemaining { get; set; }
    public int ZoneRadius { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        CurrentPhase = GamePhase.None;
        NextPhase = GamePhase.None;
        PlayersRemaining = 0;
        ZoneRadius = 0;
    }
}

// Physics Events
public class PhysicsEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public GameObject EntityA { get; set; }
    public GameObject EntityB { get; set; }
    public Vector3 CollisionPoint { get; set; }
    public Vector3 CollisionNormal { get; set; }
    public float CollisionImpulse { get; set; }
    public int PortalId { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        EntityA = null;
        EntityB = null;
        CollisionPoint = Vector3.zero;
        CollisionNormal = Vector3.zero;
        CollisionImpulse = 0f;
        PortalId = -1;
    }
}

// Network Events
public class NetworkEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public int PlayerId { get; set; }
    public string PlayerName { get; set; }
    public int Ping { get; set; }
    public float PacketLoss { get; set; }
    public byte[] StateData { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        PlayerId = -1;
        PlayerName = string.Empty;
        Ping = 0;
        PacketLoss = 0f;
        StateData = null;
    }
}

// AI Events
public class AIEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public int AgentId { get; set; }
    public AIBehaviorState CurrentBehavior { get; set; }
    public AIBehaviorState NextBehavior { get; set; }
    public GameObject Target { get; set; }
    public Vector3[] Path { get; set; }
    public float ThreatLevel { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        AgentId = -1;
        CurrentBehavior = AIBehaviorState.Idle;
        NextBehavior = AIBehaviorState.Idle;
        Target = null;
        Path = null;
        ThreatLevel = 0f;
    }
}

// Input Events
public class InputEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public GestureType Gesture { get; set; }
    public Vector2 TouchPosition { get; set; }
    public Vector2 SwipeDirection { get; set; }
    public float SwipeVelocity { get; set; }
    public int ControllerId { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        Gesture = GestureType.None;
        TouchPosition = Vector2.zero;
        SwipeDirection = Vector2.zero;
        SwipeVelocity = 0f;
        ControllerId = -1;
    }
}

// Performance Events
public class PerformanceEvent : IEvent
{
    public string EventId { get; set; }
    public float Timestamp { get; set; }
    public EventPriority Priority { get; set; }
    public EventType Type { get; set; }
    public string Source { get; set; }
    public bool IsLoggable { get; set; }
    public bool IsCancellable { get; set; }
    public bool IsCancelled { get; set; }

    public float CurrentFPS { get; set; }
    public float TargetFPS { get; set; }
    public float MemoryUsageMB { get; set; }
    public float ThermalState { get; set; }
    public PerformanceTier RecommendedTier { get; set; }

    public void Reset()
    {
        EventId = string.Empty;
        Timestamp = 0f;
        IsCancelled = false;
        CurrentFPS = 0f;
        TargetFPS = 60f;
        MemoryUsageMB = 0f;
        ThermalState = 0f;
        RecommendedTier = PerformanceTier.Medium;
    }
}
```

---

## Event Bus Pattern

### Core Interface

```csharp
/// <summary>
/// Central event bus for decoupled communication between systems
/// </summary>
public interface IEventBus
{
    // Subscription Management
    IEventSubscription Subscribe<T>(Action<T> handler, EventPriority priority = EventPriority.Normal) where T : IEvent;
    IEventSubscription Subscribe<T>(Action<T> handler, Predicate<T> filter, EventPriority priority = EventPriority.Normal) where T : IEvent;
    void Unsubscribe<T>(IEventSubscription subscription) where T : IEvent;
    void UnsubscribeAll(object subscriber);

    // Event Publishing
    void Publish<T>(T eventData) where T : IEvent;
    void PublishImmediate<T>(T eventData) where T : IEvent;
    void PublishDeferred<T>(T eventData, float delaySeconds) where T : IEvent;

    // Event Pooling
    T GetPooledEvent<T>() where T : IEvent, new();
    void ReturnPooledEvent<T>(T eventData) where T : IEvent;

    // System Control
    void SetEnabled(bool enabled);
    void Clear();
    void ProcessEvents(float maxProcessingTimeMs = 5f);

    // Debug Support
    IEnumerable<EventDebugInfo> GetEventHistory(int maxCount = 100);
    IEnumerable<SubscriptionDebugInfo> GetActiveSubscriptions();
    void SetEventLogging(EventType types, bool enabled);
}
```

### Implementation Structure

```csharp
public class EventBus : IEventBus
{
    // Internal Data Structures
    private readonly Dictionary<Type, List<WeakSubscription>> _subscriptions;
    private readonly PriorityQueue<QueuedEvent>[] _eventQueues; // One per priority
    private readonly Dictionary<Type, ObjectPool<IEvent>> _eventPools;
    private readonly List<EventDebugInfo> _eventHistory;
    private readonly object _lockObject = new object();

    // Configuration
    private bool _isEnabled = true;
    private EventType _loggingMask = EventType.None;
    private int _maxHistorySize = 100;

    // Performance Metrics
    private PerformanceMetrics _metrics;

    // Singleton Instance (optional - prefer DI)
    public static EventBus Instance { get; private set; }

    public EventBus()
    {
        _subscriptions = new Dictionary<Type, List<WeakSubscription>>(32);
        _eventQueues = new PriorityQueue<QueuedEvent>[5]; // One per EventPriority
        for (int i = 0; i < _eventQueues.Length; i++)
        {
            _eventQueues[i] = new PriorityQueue<QueuedEvent>();
        }
        _eventPools = new Dictionary<Type, ObjectPool<IEvent>>(16);
        _eventHistory = new List<EventDebugInfo>(_maxHistorySize);
        _metrics = new PerformanceMetrics();

        Instance = this;
    }

    // Implementation details follow in subsequent sections...
}
```

### Subscription Class

```csharp
/// <summary>
/// Represents an active event subscription
/// </summary>
public interface IEventSubscription : IDisposable
{
    string SubscriptionId { get; }
    Type EventType { get; }
    EventPriority Priority { get; }
    bool IsActive { get; }
    void Unsubscribe();
}

internal class WeakSubscription : IEventSubscription
{
    public string SubscriptionId { get; private set; }
    public Type EventType { get; private set; }
    public EventPriority Priority { get; private set; }
    public bool IsActive { get; private set; }

    private WeakReference _handlerRef;
    private Predicate<IEvent> _filter;
    private readonly IEventBus _eventBus;

    public WeakSubscription(Delegate handler, Predicate<IEvent> filter, Type eventType, EventPriority priority, IEventBus eventBus)
    {
        SubscriptionId = Guid.NewGuid().ToString();
        EventType = eventType;
        Priority = priority;
        _handlerRef = new WeakReference(handler);
        _filter = filter;
        _eventBus = eventBus;
        IsActive = true;
    }

    public bool TryInvoke(IEvent eventData)
    {
        if (!IsActive) return false;

        var handler = _handlerRef.Target as Delegate;
        if (handler == null)
        {
            IsActive = false;
            return false;
        }

        if (_filter != null && !_filter(eventData))
            return true;

        try
        {
            handler.DynamicInvoke(eventData);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Event handler exception: {ex}");
            return false;
        }
    }

    public void Unsubscribe()
    {
        IsActive = false;
        _handlerRef = null;
        _filter = null;
    }

    public void Dispose()
    {
        Unsubscribe();
    }
}
```

---

## Subscription Management

### Strong vs Weak References

**Decision:** Use weak references by default to prevent memory leaks from forgotten subscriptions.

```csharp
public IEventSubscription Subscribe<T>(Action<T> handler, EventPriority priority = EventPriority.Normal) where T : IEvent
{
    if (handler == null)
        throw new ArgumentNullException(nameof(handler));

    lock (_lockObject)
    {
        var eventType = typeof(T);
        if (!_subscriptions.TryGetValue(eventType, out var subscriptionList))
        {
            subscriptionList = new List<WeakSubscription>(8);
            _subscriptions[eventType] = subscriptionList;
        }

        var subscription = new WeakSubscription(handler, null, eventType, priority, this);
        subscriptionList.Add(subscription);

        _metrics.SubscriptionCount++;

        return subscription;
    }
}

public IEventSubscription Subscribe<T>(Action<T> handler, Predicate<T> filter, EventPriority priority = EventPriority.Normal) where T : IEvent
{
    if (handler == null)
        throw new ArgumentNullException(nameof(handler));

    lock (_lockObject)
    {
        var eventType = typeof(T);
        if (!_subscriptions.TryGetValue(eventType, out var subscriptionList))
        {
            subscriptionList = new List<WeakSubscription>(8);
            _subscriptions[eventType] = subscriptionList;
        }

        Predicate<IEvent> wrappedFilter = filter != null ?
            (evt) => filter((T)evt) : null;

        var subscription = new WeakSubscription(handler, wrappedFilter, eventType, priority, this);
        subscriptionList.Add(subscription);

        _metrics.SubscriptionCount++;

        return subscription;
    }
}
```

### Automatic Cleanup

```csharp
/// <summary>
/// Remove dead subscriptions (garbage collected handlers)
/// Called automatically during event processing
/// </summary>
private void CleanupDeadSubscriptions()
{
    lock (_lockObject)
    {
        int removedCount = 0;

        foreach (var kvp in _subscriptions)
        {
            var subscriptionList = kvp.Value;
            for (int i = subscriptionList.Count - 1; i >= 0; i--)
            {
                if (!subscriptionList[i].IsActive)
                {
                    subscriptionList.RemoveAt(i);
                    removedCount++;
                }
            }
        }

        _metrics.SubscriptionCount -= removedCount;

        if (removedCount > 0)
        {
            Debug.Log($"EventBus: Cleaned up {removedCount} dead subscriptions");
        }
    }
}

/// <summary>
/// Unsubscribe all events for a specific subscriber object
/// Useful for cleanup in MonoBehaviour.OnDestroy()
/// </summary>
public void UnsubscribeAll(object subscriber)
{
    if (subscriber == null)
        throw new ArgumentNullException(nameof(subscriber));

    lock (_lockObject)
    {
        int removedCount = 0;

        foreach (var subscriptionList in _subscriptions.Values)
        {
            for (int i = subscriptionList.Count - 1; i >= 0; i--)
            {
                var subscription = subscriptionList[i];
                if (subscription._handlerRef?.Target == subscriber)
                {
                    subscription.Unsubscribe();
                    subscriptionList.RemoveAt(i);
                    removedCount++;
                }
            }
        }

        _metrics.SubscriptionCount -= removedCount;
    }
}
```

---

## Event Priorities and Execution Order

### Priority Queue Implementation

```csharp
internal struct QueuedEvent : IComparable<QueuedEvent>
{
    public IEvent Event;
    public float EnqueueTime;
    public int SequenceNumber;

    public int CompareTo(QueuedEvent other)
    {
        // Earlier enqueue time = higher priority
        int timeCompare = EnqueueTime.CompareTo(other.EnqueueTime);
        if (timeCompare != 0) return timeCompare;

        // If same time, use sequence number
        return SequenceNumber.CompareTo(other.SequenceNumber);
    }
}

public void Publish<T>(T eventData) where T : IEvent
{
    if (!_isEnabled) return;
    if (eventData == null)
        throw new ArgumentNullException(nameof(eventData));

    // Assign metadata
    if (string.IsNullOrEmpty(eventData.EventId))
        eventData.EventId = Guid.NewGuid().ToString();
    if (eventData.Timestamp == 0f)
        eventData.Timestamp = Time.time;

    // Add to appropriate priority queue
    int priorityIndex = (int)eventData.Priority;
    var queuedEvent = new QueuedEvent
    {
        Event = eventData,
        EnqueueTime = Time.time,
        SequenceNumber = _metrics.TotalEventsPublished
    };

    lock (_lockObject)
    {
        _eventQueues[priorityIndex].Enqueue(queuedEvent);
        _metrics.TotalEventsPublished++;
    }

    // Log if enabled
    if ((_loggingMask & eventData.Type) != 0 && eventData.IsLoggable)
    {
        LogEvent(eventData);
    }
}
```

### Event Processing Loop

```csharp
/// <summary>
/// Process queued events with time budget
/// Called from main game loop (Update or FixedUpdate)
/// </summary>
/// <param name="maxProcessingTimeMs">Maximum time to spend processing events</param>
public void ProcessEvents(float maxProcessingTimeMs = 5f)
{
    if (!_isEnabled) return;

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    int eventsProcessed = 0;

    // Process events in priority order: Critical -> High -> Normal -> Low -> Deferred
    for (int priority = 0; priority < _eventQueues.Length; priority++)
    {
        var queue = _eventQueues[priority];

        // Critical events must be processed immediately, regardless of time budget
        bool isCritical = priority == (int)EventPriority.Critical;

        lock (_lockObject)
        {
            while (queue.Count > 0)
            {
                // Check time budget (except for critical events)
                if (!isCritical && stopwatch.ElapsedMilliseconds > maxProcessingTimeMs)
                {
                    break;
                }

                var queuedEvent = queue.Dequeue();
                DispatchEvent(queuedEvent.Event);
                eventsProcessed++;
            }
        }

        // If we've exceeded time budget, skip lower priority queues
        if (stopwatch.ElapsedMilliseconds > maxProcessingTimeMs)
        {
            break;
        }
    }

    stopwatch.Stop();
    _metrics.LastProcessingTimeMs = (float)stopwatch.Elapsed.TotalMilliseconds;
    _metrics.TotalEventsProcessed += eventsProcessed;

    // Cleanup dead subscriptions periodically
    if (_metrics.TotalEventsProcessed % 100 == 0)
    {
        CleanupDeadSubscriptions();
    }
}
```

---

## Event Filtering and Routing

### Filter Predicates

```csharp
/// <summary>
/// Subscribe to events with custom filtering logic
/// </summary>
public IEventSubscription Subscribe<T>(Action<T> handler, Predicate<T> filter, EventPriority priority = EventPriority.Normal) where T : IEvent
{
    // Implementation shown in Subscription Management section
}

// Example usage:
eventBus.Subscribe<PhysicsEvent>(
    handler: OnCollision,
    filter: evt => evt.Type == EventType.Collision && evt.CollisionImpulse > 10f,
    priority: EventPriority.High
);
```

### Type-Based Routing

```csharp
/// <summary>
/// Subscribe to multiple event types using flags
/// </summary>
public IEventSubscription SubscribeToTypes(EventType typeMask, Action<IEvent> handler, EventPriority priority = EventPriority.Normal)
{
    return Subscribe<IEvent>(handler, evt => (evt.Type & typeMask) != 0, priority);
}

// Example: Subscribe to all physics events
eventBus.SubscribeToTypes(
    EventType.Physics,
    evt => Debug.Log($"Physics event: {evt.Type}"),
    EventPriority.Normal
);
```

### Channel-Based Routing

```csharp
/// <summary>
/// Event channels for logical grouping
/// </summary>
public enum EventChannel
{
    Gameplay,
    UI,
    Audio,
    Network,
    Debug
}

public class ChanneledEvent : IEvent
{
    public EventChannel Channel { get; set; }
    // ... other IEvent properties
}

// Subscribe to specific channel
eventBus.Subscribe<ChanneledEvent>(
    OnGameplayEvent,
    filter: evt => evt.Channel == EventChannel.Gameplay
);
```

---

## Performance Optimization

### Object Pooling for Events

```csharp
/// <summary>
/// Object pool for frequently allocated event types
/// </summary>
private class EventPool<T> where T : IEvent, new()
{
    private readonly Stack<T> _pool;
    private readonly int _maxPoolSize;
    private int _totalCreated;

    public EventPool(int initialSize = 32, int maxSize = 256)
    {
        _pool = new Stack<T>(initialSize);
        _maxPoolSize = maxSize;

        // Pre-warm pool
        for (int i = 0; i < initialSize; i++)
        {
            _pool.Push(new T());
            _totalCreated++;
        }
    }

    public T Get()
    {
        lock (_pool)
        {
            if (_pool.Count > 0)
            {
                var evt = _pool.Pop();
                evt.Reset();
                return evt;
            }
        }

        _totalCreated++;
        return new T();
    }

    public void Return(T evt)
    {
        if (evt == null) return;

        evt.Reset();

        lock (_pool)
        {
            if (_pool.Count < _maxPoolSize)
            {
                _pool.Push(evt);
            }
        }
    }

    public int PoolSize => _pool.Count;
    public int TotalCreated => _totalCreated;
}

// EventBus implementation
public T GetPooledEvent<T>() where T : IEvent, new()
{
    var eventType = typeof(T);

    lock (_lockObject)
    {
        if (!_eventPools.TryGetValue(eventType, out var pool))
        {
            pool = new ObjectPool<IEvent>(() => new T(), evt => evt.Reset());
            _eventPools[eventType] = pool;
        }

        return (T)pool.Get();
    }
}

public void ReturnPooledEvent<T>(T eventData) where T : IEvent
{
    if (eventData == null) return;

    var eventType = typeof(T);

    lock (_lockObject)
    {
        if (_eventPools.TryGetValue(eventType, out var pool))
        {
            pool.Return(eventData);
        }
    }
}
```

### Minimal Allocation Strategies

```csharp
// ✅ GOOD: Use pooled events for hot paths
var collision = eventBus.GetPooledEvent<PhysicsEvent>();
collision.Type = EventType.Collision;
collision.EntityA = player;
collision.EntityB = asteroid;
collision.Priority = EventPriority.High;
eventBus.PublishImmediate(collision);
eventBus.ReturnPooledEvent(collision);

// ❌ BAD: Allocate new events every frame
eventBus.Publish(new PhysicsEvent
{
    Type = EventType.Collision,
    EntityA = player,
    EntityB = asteroid
});

// Performance guideline: < 100 bytes allocated per frame in critical paths
```

### Batch Processing

```csharp
/// <summary>
/// Publish multiple events in a batch for efficiency
/// </summary>
public void PublishBatch<T>(IEnumerable<T> events) where T : IEvent
{
    lock (_lockObject)
    {
        foreach (var evt in events)
        {
            if (string.IsNullOrEmpty(evt.EventId))
                evt.EventId = Guid.NewGuid().ToString();
            if (evt.Timestamp == 0f)
                evt.Timestamp = Time.time;

            int priorityIndex = (int)evt.Priority;
            var queuedEvent = new QueuedEvent
            {
                Event = evt,
                EnqueueTime = Time.time,
                SequenceNumber = _metrics.TotalEventsPublished++
            };

            _eventQueues[priorityIndex].Enqueue(queuedEvent);
        }
    }
}
```

---

## Thread Safety

### Lock Strategy

```csharp
/// <summary>
/// Thread-safe event publishing from background threads
/// </summary>
public void PublishFromBackgroundThread<T>(T eventData) where T : IEvent
{
    // Queue event for processing on main thread
    lock (_lockObject)
    {
        if (string.IsNullOrEmpty(eventData.EventId))
            eventData.EventId = Guid.NewGuid().ToString();

        // Use Time.realtimeSinceStartup for background threads
        if (eventData.Timestamp == 0f)
            eventData.Timestamp = Time.realtimeSinceStartup;

        int priorityIndex = (int)eventData.Priority;
        var queuedEvent = new QueuedEvent
        {
            Event = eventData,
            EnqueueTime = Time.realtimeSinceStartup,
            SequenceNumber = System.Threading.Interlocked.Increment(ref _metrics.TotalEventsPublished) - 1
        };

        _eventQueues[priorityIndex].Enqueue(queuedEvent);
    }
}
```

### Main Thread Dispatch

```csharp
/// <summary>
/// Ensure event handlers are always invoked on Unity main thread
/// </summary>
private void DispatchEvent(IEvent eventData)
{
    if (!UnityEngine.Application.isPlaying)
        return;

    var eventType = eventData.GetType();

    lock (_lockObject)
    {
        if (!_subscriptions.TryGetValue(eventType, out var subscriptionList))
            return;

        // Process on main thread
        foreach (var subscription in subscriptionList)
        {
            if (!subscription.IsActive)
                continue;

            try
            {
                subscription.TryInvoke(eventData);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Event handler exception for {eventType.Name}: {ex}");
            }
        }
    }

    // Track processed event
    AddToHistory(eventData);
}
```

### Concurrent Collection Usage

```csharp
// For high-performance scenarios, consider using ConcurrentQueue
using System.Collections.Concurrent;

private readonly ConcurrentQueue<QueuedEvent>[] _concurrentQueues;

public void PublishConcurrent<T>(T eventData) where T : IEvent
{
    // No lock needed with ConcurrentQueue
    if (string.IsNullOrEmpty(eventData.EventId))
        eventData.EventId = Guid.NewGuid().ToString();
    if (eventData.Timestamp == 0f)
        eventData.Timestamp = Time.realtimeSinceStartup;

    int priorityIndex = (int)eventData.Priority;
    var queuedEvent = new QueuedEvent
    {
        Event = eventData,
        EnqueueTime = Time.realtimeSinceStartup,
        SequenceNumber = System.Threading.Interlocked.Increment(ref _metrics.TotalEventsPublished) - 1
    };

    _concurrentQueues[priorityIndex].Enqueue(queuedEvent);
}
```

---

## Debug and Logging Support

### Event History Tracking

```csharp
public struct EventDebugInfo
{
    public string EventId;
    public string EventType;
    public float Timestamp;
    public EventPriority Priority;
    public string Source;
    public float ProcessingTimeMs;
    public int SubscriberCount;
    public bool WasCancelled;
}

private readonly CircularBuffer<EventDebugInfo> _eventHistory;

private void AddToHistory(IEvent eventData)
{
    if (_eventHistory.Capacity == 0)
        return;

    var debugInfo = new EventDebugInfo
    {
        EventId = eventData.EventId,
        EventType = eventData.GetType().Name,
        Timestamp = eventData.Timestamp,
        Priority = eventData.Priority,
        Source = eventData.Source,
        SubscriberCount = GetSubscriberCount(eventData.GetType()),
        WasCancelled = eventData.IsCancelled
    };

    _eventHistory.Add(debugInfo);
}

public IEnumerable<EventDebugInfo> GetEventHistory(int maxCount = 100)
{
    return _eventHistory.GetLatest(maxCount);
}
```

### Event Flow Visualization

```csharp
/// <summary>
/// Generate event flow diagram for debugging
/// </summary>
public string GenerateEventFlowDiagram(float timeWindowSeconds = 1f)
{
    var sb = new StringBuilder();
    sb.AppendLine("=== Event Flow Diagram ===");
    sb.AppendLine($"Time Window: {timeWindowSeconds}s");
    sb.AppendLine();

    var recentEvents = _eventHistory.GetLatest(1000)
        .Where(e => Time.time - e.Timestamp <= timeWindowSeconds)
        .OrderBy(e => e.Timestamp);

    foreach (var evt in recentEvents)
    {
        var indent = new string(' ', (int)evt.Priority * 2);
        sb.AppendLine($"{indent}[{evt.Timestamp:F3}] {evt.EventType} ({evt.Priority}) -> {evt.SubscriberCount} subscribers");
    }

    return sb.ToString();
}
```

### Performance Profiling

```csharp
public struct PerformanceMetrics
{
    public int TotalEventsPublished;
    public int TotalEventsProcessed;
    public int SubscriptionCount;
    public float LastProcessingTimeMs;
    public float AverageProcessingTimeMs;
    public int EventsInQueue;

    public Dictionary<Type, int> EventCountByType;
    public Dictionary<Type, float> AverageHandlingTimeByType;
}

public PerformanceMetrics GetMetrics()
{
    lock (_lockObject)
    {
        _metrics.EventsInQueue = 0;
        for (int i = 0; i < _eventQueues.Length; i++)
        {
            _metrics.EventsInQueue += _eventQueues[i].Count;
        }

        return _metrics;
    }
}

/// <summary>
/// Enable performance profiling for event handlers
/// </summary>
public void EnableProfiling(bool enabled)
{
    _profilingEnabled = enabled;

    if (enabled)
    {
        _eventHandlerStopwatch = new System.Diagnostics.Stopwatch();
    }
}
```

### Conditional Logging

```csharp
public void SetEventLogging(EventType types, bool enabled)
{
    if (enabled)
    {
        _loggingMask |= types;
    }
    else
    {
        _loggingMask &= ~types;
    }
}

private void LogEvent(IEvent eventData)
{
    Debug.Log($"[EventBus] {eventData.Type} | Source: {eventData.Source} | Priority: {eventData.Priority} | Time: {eventData.Timestamp:F3}");
}

// Example: Enable logging for specific event types
eventBus.SetEventLogging(EventType.Physics | EventType.Network, true);
```

---

## Unity Integration

### Unity Event Adapter

```csharp
/// <summary>
/// Adapter to bridge EventBus with Unity's UnityEvent system
/// </summary>
[Serializable]
public class UnityEventAdapter<T> where T : IEvent
{
    [SerializeField]
    private UnityEvent<T> _unityEvent;

    private IEventSubscription _subscription;
    private IEventBus _eventBus;

    public void Initialize(IEventBus eventBus, EventPriority priority = EventPriority.Normal)
    {
        _eventBus = eventBus;
        _subscription = eventBus.Subscribe<T>(OnEvent, priority);
    }

    private void OnEvent(T eventData)
    {
        _unityEvent?.Invoke(eventData);
    }

    public void Cleanup()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    public UnityEvent<T> UnityEvent => _unityEvent;
}
```

### MonoBehaviour Integration

```csharp
/// <summary>
/// Base MonoBehaviour class with automatic event bus cleanup
/// </summary>
public abstract class EventAwareMonoBehaviour : MonoBehaviour
{
    protected IEventBus EventBus => EventBus.Instance;

    private readonly List<IEventSubscription> _subscriptions = new List<IEventSubscription>();

    protected IEventSubscription Subscribe<T>(Action<T> handler, EventPriority priority = EventPriority.Normal) where T : IEvent
    {
        var subscription = EventBus.Subscribe(handler, priority);
        _subscriptions.Add(subscription);
        return subscription;
    }

    protected IEventSubscription Subscribe<T>(Action<T> handler, Predicate<T> filter, EventPriority priority = EventPriority.Normal) where T : IEvent
    {
        var subscription = EventBus.Subscribe(handler, filter, priority);
        _subscriptions.Add(subscription);
        return subscription;
    }

    protected virtual void OnDestroy()
    {
        // Automatic cleanup
        foreach (var subscription in _subscriptions)
        {
            subscription?.Dispose();
        }
        _subscriptions.Clear();
    }
}

// Usage example
public class PlayerController : EventAwareMonoBehaviour
{
    private void Start()
    {
        // Subscriptions automatically cleaned up in OnDestroy
        Subscribe<InputEvent>(OnInput, evt => evt.Gesture == GestureType.Swipe);
        Subscribe<PhysicsEvent>(OnCollision, evt => evt.Type == EventType.Collision);
    }

    private void OnInput(InputEvent evt)
    {
        // Handle input
    }

    private void OnCollision(PhysicsEvent evt)
    {
        // Handle collision
    }
}
```

### ScriptableObject Configuration

```csharp
/// <summary>
/// Event bus configuration asset
/// </summary>
[CreateAssetMenu(fileName = "EventBusConfig", menuName = "Game/Event Bus Configuration")]
public class EventBusConfig : ScriptableObject
{
    [Header("Performance")]
    public float maxProcessingTimeMs = 5f;
    public int maxHistorySize = 100;

    [Header("Pooling")]
    public int defaultPoolSize = 32;
    public int maxPoolSize = 256;

    [Header("Logging")]
    public EventType loggingMask = EventType.None;
    public bool enableProfiling = false;

    [Header("Threading")]
    public bool allowBackgroundThreadPublish = true;
}
```

---

## Event Taxonomy

### Game State Events

```csharp
// Match lifecycle events
public class MatchStartEvent : GameEvent
{
    public int TotalPlayers { get; set; }
    public GameMode Mode { get; set; }
    public int InitialZoneRadius { get; set; }
}

public class PhaseTransitionEvent : GameEvent
{
    public GamePhase FromPhase { get; set; }
    public GamePhase ToPhase { get; set; }
    public float NextZoneShrinkTime { get; set; }
}

public class GameOverEvent : GameEvent
{
    public int WinnerPlayerId { get; set; }
    public string WinnerName { get; set; }
    public int FinalScore { get; set; }
    public float MatchDuration { get; set; }
}

public class PlayerEliminatedEvent : GameEvent
{
    public int PlayerId { get; set; }
    public int EliminatedByPlayerId { get; set; }
    public int PlacementRank { get; set; }
    public int KillCount { get; set; }
}
```

### Physics Events

```csharp
public class CollisionEvent : PhysicsEvent
{
    public CollisionType CollisionType { get; set; } // Ship-Ship, Ship-Asteroid, etc.
    public float DamageAmount { get; set; }
}

public class PortalCrossingEvent : PhysicsEvent
{
    public int SourceZone { get; set; }
    public int DestinationZone { get; set; }
    public Vector3 ExitVelocity { get; set; }
}

public class BarrierHitEvent : PhysicsEvent
{
    public int BarrierId { get; set; }
    public float BarrierHealth { get; set; }
}

public class ZoneBoundaryEvent : PhysicsEvent
{
    public bool IsEntering { get; set; }
    public int ZoneId { get; set; }
    public float DistanceFromCenter { get; set; }
}
```

### Network Events

```csharp
public class PlayerConnectedEvent : NetworkEvent
{
    public string IPAddress { get; set; }
    public bool IsReconnection { get; set; }
}

public class PlayerDisconnectedEvent : NetworkEvent
{
    public DisconnectReason Reason { get; set; }
    public bool CanRejoin { get; set; }
}

public class StateSyncEvent : NetworkEvent
{
    public int FrameNumber { get; set; }
    public int StateHash { get; set; }
}

public class LagSpikeEvent : NetworkEvent
{
    public float DurationSeconds { get; set; }
    public int DroppedPackets { get; set; }
}
```

### AI Events

```csharp
public class TargetAcquiredEvent : AIEvent
{
    public int TargetId { get; set; }
    public float TargetDistance { get; set; }
    public float ConfidenceScore { get; set; }
}

public class BehaviorChangeEvent : AIEvent
{
    public AIBehaviorState PreviousState { get; set; }
    public AIBehaviorState NewState { get; set; }
    public string ChangeReason { get; set; }
}

public class PathfindingCompleteEvent : AIEvent
{
    public Vector3[] Path { get; set; }
    public float PathLength { get; set; }
    public float ComputationTimeMs { get; set; }
}

public class ThreatDetectedEvent : AIEvent
{
    public int ThreatId { get; set; }
    public float ThreatLevel { get; set; } // 0-1
    public Vector3 ThreatPosition { get; set; }
}
```

### Input Events

```csharp
public class GestureDetectedEvent : InputEvent
{
    public GestureType Gesture { get; set; }
    public float Confidence { get; set; }
    public float Duration { get; set; }
}

public class ControllerConnectedEvent : InputEvent
{
    public string ControllerName { get; set; }
    public bool IsWireless { get; set; }
    public float BatteryLevel { get; set; }
}

public class TouchInputEvent : InputEvent
{
    public int TouchId { get; set; }
    public TouchPhase Phase { get; set; }
    public Vector2 Position { get; set; }
    public Vector2 DeltaPosition { get; set; }
}
```

### Performance Events

```csharp
public class FPSDropEvent : PerformanceEvent
{
    public float DropPercentage { get; set; }
    public string LikelyCause { get; set; }
}

public class ThermalWarningEvent : PerformanceEvent
{
    public ThermalState State { get; set; }
    public float Temperature { get; set; }
}

public class MemoryPressureEvent : PerformanceEvent
{
    public float MemoryUsagePercentage { get; set; }
    public bool IsApproachingLimit { get; set; }
    public string RecommendedAction { get; set; }
}
```

---

## Architecture Decision Records

### ADR-001: Weak References for Subscriptions

**Status:** Accepted
**Date:** 2025-09-30
**Context:** Need to prevent memory leaks from forgotten event subscriptions
**Decision:** Use weak references by default for all event subscriptions
**Consequences:**
- **Positive:** Automatic cleanup of dead subscribers, reduced memory leak risk
- **Negative:** Slight overhead for weak reference dereferencing
- **Mitigation:** Provide strong reference option for performance-critical paths

### ADR-002: Priority-Based Event Queues

**Status:** Accepted
**Date:** 2025-09-30
**Context:** Need to ensure critical events are processed even under heavy load
**Decision:** Use separate queues for each priority level
**Consequences:**
- **Positive:** Guaranteed processing of critical events, predictable behavior
- **Negative:** More complex queue management
- **Mitigation:** Limit number of priority levels to 5

### ADR-003: Object Pooling for Hot Path Events

**Status:** Accepted
**Date:** 2025-09-30
**Context:** Event allocation can cause GC pressure at 60 FPS
**Decision:** Implement object pooling for frequently allocated event types
**Consequences:**
- **Positive:** Reduced GC allocations, improved frame stability
- **Negative:** Requires manual return of pooled events
- **Mitigation:** Provide convenience methods and documentation

### ADR-004: Main Thread Event Dispatch

**Status:** Accepted
**Date:** 2025-09-30
**Context:** Unity APIs can only be called from main thread
**Decision:** Always dispatch events on Unity main thread, queue from background
**Consequences:**
- **Positive:** Safe Unity API access, no threading issues
- **Negative:** Background thread events must wait for main thread processing
- **Mitigation:** Use priority queues to minimize latency

### ADR-005: Event Type Flags for Filtering

**Status:** Accepted
**Date:** 2025-09-30
**Context:** Need efficient event filtering without string comparisons
**Decision:** Use bitwise flags for event types
**Consequences:**
- **Positive:** Fast filtering, supports multi-type subscriptions
- **Negative:** Limited to 64 event types with long flags
- **Mitigation:** Use hierarchical type organization

---

## Performance Benchmarks

### Target Metrics

| Metric | Target | Critical Threshold |
|--------|--------|-------------------|
| Event publish latency | < 0.1ms | 1ms |
| Event dispatch latency | < 1ms | 5ms |
| Memory per event (pooled) | 0 bytes | 100 bytes |
| Memory per event (unpooled) | < 200 bytes | 500 bytes |
| Subscription lookup | < 0.01ms | 0.1ms |
| Event queue size | < 100 events | 500 events |

### Optimization Guidelines

1. **Use pooled events for all hot paths** (input, physics, network state sync)
2. **Batch publish multiple events** when possible
3. **Limit event handler complexity** to < 1ms processing time
4. **Use filters to reduce unnecessary handler invocations**
5. **Profile regularly** to identify bottlenecks

---

## Integration Examples

### Example 1: Physics System Integration

```csharp
public class PhysicsSystem : MonoBehaviour
{
    private IEventBus _eventBus;

    private void Awake()
    {
        _eventBus = EventBus.Instance;
    }

    private void OnCollisionEnter(Collision collision)
    {
        // Use pooled event for hot path
        var evt = _eventBus.GetPooledEvent<PhysicsEvent>();
        evt.Type = EventType.Collision;
        evt.Priority = EventPriority.High;
        evt.Source = "PhysicsSystem";
        evt.EntityA = gameObject;
        evt.EntityB = collision.gameObject;
        evt.CollisionPoint = collision.contacts[0].point;
        evt.CollisionNormal = collision.contacts[0].normal;
        evt.CollisionImpulse = collision.impulse.magnitude;

        _eventBus.PublishImmediate(evt);
        _eventBus.ReturnPooledEvent(evt);
    }
}
```

### Example 2: Game State Manager Integration

```csharp
public class GameStateManager : EventAwareMonoBehaviour
{
    private GamePhase _currentPhase;

    private void Start()
    {
        // Subscribe to relevant events
        Subscribe<PlayerEliminatedEvent>(OnPlayerEliminated, EventPriority.Critical);
        Subscribe<ZoneBoundaryEvent>(OnZoneBoundary, EventPriority.High);
    }

    private void OnPlayerEliminated(PlayerEliminatedEvent evt)
    {
        if (GetRemainingPlayerCount() <= 1)
        {
            // Publish game over event
            var gameOver = new GameOverEvent
            {
                Type = EventType.GameOver,
                Priority = EventPriority.Critical,
                Source = "GameStateManager",
                WinnerPlayerId = GetLastPlayerStanding(),
                MatchDuration = Time.time - _matchStartTime
            };

            EventBus.Publish(gameOver);
        }
    }

    private void OnZoneBoundary(ZoneBoundaryEvent evt)
    {
        // Check if zone should shrink
        if (ShouldShrinkZone())
        {
            var transition = new PhaseTransitionEvent
            {
                Type = EventType.PhaseTransition,
                Priority = EventPriority.High,
                Source = "GameStateManager",
                FromPhase = _currentPhase,
                ToPhase = GetNextPhase(),
                NextZoneShrinkTime = CalculateNextShrinkTime()
            };

            EventBus.Publish(transition);
        }
    }
}
```

---

## Testing Strategy

### Unit Tests

```csharp
[TestFixture]
public class EventBusTests
{
    private IEventBus _eventBus;

    [SetUp]
    public void SetUp()
    {
        _eventBus = new EventBus();
    }

    [Test]
    public void Publish_WhenSubscribed_InvokesHandler()
    {
        // Arrange
        bool handlerInvoked = false;
        _eventBus.Subscribe<GameEvent>(evt => handlerInvoked = true);

        // Act
        _eventBus.Publish(new GameEvent { Type = EventType.GameState });
        _eventBus.ProcessEvents();

        // Assert
        Assert.IsTrue(handlerInvoked);
    }

    [Test]
    public void Subscribe_WithFilter_OnlyInvokesWhenFilterMatches()
    {
        // Arrange
        int invokeCount = 0;
        _eventBus.Subscribe<GameEvent>(
            evt => invokeCount++,
            filter: evt => evt.Type == EventType.GameOver
        );

        // Act
        _eventBus.Publish(new GameEvent { Type = EventType.MatchStart });
        _eventBus.Publish(new GameEvent { Type = EventType.GameOver });
        _eventBus.ProcessEvents();

        // Assert
        Assert.AreEqual(1, invokeCount);
    }
}
```

### Integration Tests

```csharp
[TestFixture]
public class EventBusIntegrationTests
{
    [Test]
    public void PhysicsCollision_TriggersGameStateChange()
    {
        // Test full event flow from physics to game state
    }

    [Test]
    public void NetworkLagSpike_TriggersPerformanceAdjustment()
    {
        // Test performance adaptation based on network events
    }
}
```

---

## Conclusion

This event bus architecture provides a robust, performant, and scalable foundation for Asteroids Royale 3D. Key features include:

- **Type-safe event handling** with compile-time checking
- **Priority-based execution** for critical event processing
- **Object pooling** for zero-allocation hot paths
- **Weak references** for automatic memory management
- **Thread-safe** multi-threaded event publishing
- **Comprehensive debugging** and profiling support
- **Unity integration** with UnityEvent adapters

### Next Steps

1. Implement core EventBus class in `src/Core/EventBus/`
2. Create concrete event classes for each subsystem
3. Integrate with existing Unity systems
4. Add performance monitoring and profiling
5. Write comprehensive unit and integration tests

### Related Documents

- `/docs/Architecture/SystemArchitecture.md` - Overall system design
- `/docs/Pseudocode/NetworkingPseudocode.md` - Network event specifications
- `/docs/Pseudocode/PhysicsPseudocode.md` - Physics event specifications
- `/docs/Pseudocode/AIPseudocode.md` - AI event specifications

---

**Document Version:** 1.0.0
**Last Updated:** 2025-09-30
**Author:** System Architecture Designer
**Review Status:** Ready for Implementation
