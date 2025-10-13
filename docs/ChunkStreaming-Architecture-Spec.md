# Chunk Streaming System - Architecture Specification

**Version:** 1.0
**Status:** Design Phase
**Author:** System Architecture Designer
**Date:** 2025-10-13
**Target:** Week 3 Day 3-4 Implementation

---

## Executive Summary

The Chunk Streaming System provides dynamic loading and unloading of spatial chunks based on player position, enabling seamless infinite 3D space with optimal memory usage. Built on top of the Zone3D coordinate system (Week 3 Day 1-2), this system ensures only relevant chunks are loaded, maintaining stable performance on mobile devices.

### Key Design Goals

1. **Dynamic Memory Management**: Load only visible chunks (27 maximum for 3×3×3 around player)
2. **Seamless Experience**: No stuttering during chunk load/unload operations
3. **Performance**: <50ms per chunk load, <10ms per chunk unload
4. **Predictable Behavior**: LRU eviction policy when max chunks reached
5. **Mobile-First**: Target 30-60 FPS on mid-range devices with chunk streaming

---

## System Architecture

### Architectural Overview

```
┌──────────────────────────────────────────────────────────┐
│                   ChunkStreamer                          │
│  ┌────────────────────────────────────────────────────┐  │
│  │  Player Position Tracking (every 0.5s)             │  │
│  └──────────┬─────────────────────────────────────────┘  │
│             │                                             │
│             ▼                                             │
│  ┌────────────────────────────────────────────────────┐  │
│  │  Distance Calculation (Manhattan)                  │  │
│  │  - Load within 2 chunks                            │  │
│  │  - Unload beyond 3 chunks                          │  │
│  └──────────┬─────────────────────────────────────────┘  │
│             │                                             │
│       ┌─────┴─────┐                                       │
│       │           │                                       │
│       ▼           ▼                                       │
│  ┌────────┐  ┌────────┐                                  │
│  │  Load  │  │ Unload │                                  │
│  │ Queue  │  │ Queue  │                                  │
│  └───┬────┘  └────┬───┘                                  │
│      │            │                                       │
│      ▼            ▼                                       │
│  ┌────────────────────────────────────────────────────┐  │
│  │  Chunk Lifecycle Manager                           │  │
│  │  - LRU Eviction (max 27 chunks)                    │  │
│  │  - 3 simultaneous loads per frame                  │  │
│  │  - EventBus notifications                          │  │
│  └────────────────────────────────────────────────────┘  │
└───────────────────────┬──────────────────────────────────┘
                        │
           ┌────────────┼────────────┐
           │            │            │
           ▼            ▼            ▼
    ┌──────────┐ ┌──────────┐ ┌──────────┐
    │  Chunk   │ │  Chunk   │ │  Chunk   │
    │ (Loaded) │ │(Loading) │ │(Unloaded)│
    └──────────┘ └──────────┘ └──────────┘
           │            │            │
           └────────────┼────────────┘
                        │
           ┌────────────▼────────────┐
           │   IChunkLoader          │
           │  (Content Generator)    │
           └─────────────────────────┘
```

### Active Chunk Grid (3×3×3)

```
         Y-Axis (Vertical)
              ↑
              │
         ┌────┼────┐
        ╱ (0,1,1)  ╱│
       ╱  ╱ │  ╱  ╱ │
      ╱  ╱  │ ╱  ╱  │     Player at (0,0,0)
     ╱  ╱   │╱  ╱   │     Load Distance: 2
    ┌───────┼───┐   │     Unload Distance: 3
    │ (0,1,0)│   │   │     Max Loaded: 27 chunks
    │   ╱───┼┐  │  ╱
    │  ╱ (0,0,1) │ ╱
    │ ╱  │  ╱│╱ │╱──────→ X-Axis (Right)
    │╱   │ ╱ (0,0,0) Player
    ┼────┼───┐ ╱│
    │(0,0,-1) │╱
    │    │╱   │
    └────┼────┘
         │
         ↓
      Z-Axis (Forward)
```

---

## Core Components

### 1. ChunkStreamer

**Purpose**: Orchestrate dynamic chunk loading/unloading based on player movement

**Responsibilities**:
- Track player position (polled every 0.5 seconds)
- Calculate chunks to load/unload based on distance
- Manage chunk lifecycle (loading, loaded, unloading)
- Enforce maximum loaded chunk limit (27 chunks)
- Apply LRU eviction policy when limit reached
- Coordinate with IChunkLoader for content generation
- Fire events via EventBus for chunk state changes

**Public API**:

```csharp
/// <summary>
/// Main chunk streaming controller.
/// Manages dynamic loading/unloading based on player position.
/// </summary>
public class ChunkStreamer : MonoBehaviour
{
    // Configuration
    public float LoadDistance { get; set; } = 2.0f;      // Manhattan distance
    public float UnloadDistance { get; set; } = 3.0f;    // Manhattan distance
    public int MaxLoadedChunks { get; set; } = 27;       // 3×3×3 cube
    public int MaxSimultaneousLoads { get; set; } = 3;   // Per frame
    public float UpdateInterval { get; set; } = 0.5f;    // Seconds

    // State Queries
    public List<ChunkCoordinate> GetLoadedChunks();
    public bool IsChunkLoaded(ChunkCoordinate chunk);
    public bool IsChunkLoading(ChunkCoordinate chunk);
    public int LoadedChunkCount { get; }

    // Manual Control
    public void ForceLoadChunk(ChunkCoordinate chunk);
    public void ForceUnloadChunk(ChunkCoordinate chunk);
    public void UnloadAllChunks();

    // Player Position Tracking
    public void UpdatePlayerPosition(Vector3 worldPosition);
    public ChunkCoordinate CurrentPlayerChunk { get; }

    // Lifecycle
    public void Initialize(IChunkLoader loader, Zone3DConfig config);
    public void Shutdown();
}
```

---

### 2. Chunk

**Purpose**: Represent a single spatial chunk with lifecycle management

**Responsibilities**:
- Hold chunk coordinate and state
- Manage GameObject container for chunk content
- Track last access time (for LRU eviction)
- Handle load/unload operations
- Provide object registry for chunk contents

**Structure**:

```csharp
/// <summary>
/// Represents a single loaded chunk with lifecycle management.
/// </summary>
public class Chunk
{
    // Identity
    public ChunkCoordinate Coordinate { get; }
    public string ChunkID { get; }  // Format: "chunk_x_y_z"

    // State
    public ChunkState State { get; private set; }
    public bool IsLoaded => State == ChunkState.Loaded;
    public bool IsLoading => State == ChunkState.Loading;

    // Content
    public GameObject Container { get; private set; }
    public List<GameObject> Objects { get; }
    public int ObjectCount => Objects.Count;

    // LRU Tracking
    public float LastAccessTime { get; private set; }
    public void MarkAccessed();

    // Lifecycle
    public void Load(IChunkLoader loader);
    public void Unload();

    // Memory Stats
    public long EstimatedMemoryBytes { get; }
}

/// <summary>
/// Chunk lifecycle states.
/// </summary>
public enum ChunkState
{
    Unloaded,   // Not in memory
    Loading,    // Content being generated
    Loaded,     // Active and ready
    Unloading   // Being removed from memory
}
```

---

### 3. IChunkLoader (Interface)

**Purpose**: Abstract interface for chunk content generation

**Responsibilities**:
- Generate game objects for a given chunk coordinate
- Support asynchronous loading (avoid frame stutters)
- Clean up resources when chunk is unloaded
- Provide estimated load times for scheduling

**Interface Definition**:

```csharp
/// <summary>
/// Interface for chunk content generation.
/// Implementations define what objects appear in each chunk.
/// </summary>
public interface IChunkLoader
{
    /// <summary>
    /// Load content for a chunk asynchronously.
    /// </summary>
    /// <param name="chunk">Chunk coordinate to load</param>
    /// <returns>Array of GameObjects to populate chunk</returns>
    Task<GameObject[]> LoadChunkContentAsync(ChunkCoordinate chunk);

    /// <summary>
    /// Unload/cleanup chunk content.
    /// </summary>
    /// <param name="chunk">Chunk coordinate to unload</param>
    void UnloadChunkContent(ChunkCoordinate chunk);

    /// <summary>
    /// Estimate load time for scheduling (milliseconds).
    /// </summary>
    float EstimatedLoadTime { get; }

    /// <summary>
    /// Check if loader supports a specific chunk coordinate.
    /// </summary>
    bool SupportsChunk(ChunkCoordinate chunk);
}
```

**Example Implementation**:

```csharp
/// <summary>
/// Procedural asteroid field chunk loader.
/// Generates asteroids based on chunk coordinate seed.
/// </summary>
public class AsteroidFieldChunkLoader : IChunkLoader
{
    private readonly int _asteroidsPerChunk = 10;
    private readonly ObjectPool _asteroidPool;

    public float EstimatedLoadTime => 25.0f; // 25ms average

    public async Task<GameObject[]> LoadChunkContentAsync(ChunkCoordinate chunk)
    {
        // Use chunk coordinates as procedural seed
        int seed = chunk.GetHashCode();
        Random.InitState(seed);

        var asteroids = new GameObject[_asteroidsPerChunk];

        for (int i = 0; i < _asteroidsPerChunk; i++)
        {
            // Spawn from pool (no allocations)
            asteroids[i] = _asteroidPool.Spawn();

            // Position within chunk bounds
            Vector3 localPos = new Vector3(
                Random.Range(0f, 100f),
                Random.Range(0f, 100f),
                Random.Range(0f, 100f)
            );

            Vector3 worldPos = Zone3D.ChunkToWorld(chunk, 100f) + localPos;
            asteroids[i].transform.position = worldPos;
        }

        // Simulate async loading (don't block main thread)
        await Task.Yield();

        return asteroids;
    }

    public void UnloadChunkContent(ChunkCoordinate chunk)
    {
        // Return asteroids to pool
        // Actual implementation in ChunkStreamer
    }

    public bool SupportsChunk(ChunkCoordinate chunk) => true;
}
```

---

## Streaming Algorithm

### Distance-Based Loading

The streaming algorithm uses **Manhattan distance** for efficient chunk prioritization:

```
Manhattan Distance = |playerChunk.X - chunk.X| +
                     |playerChunk.Y - chunk.Y| +
                     |playerChunk.Z - chunk.Z|
```

**Load Distance**: Load chunks with `ManhattanDistance <= 2`

- Distance 0: Player's current chunk (1 chunk)
- Distance 1: Face-adjacent chunks (6 chunks)
- Distance 2: Edge and corner adjacent (20 chunks)
- **Total: 27 chunks (3×3×3 cube)**

**Unload Distance**: Unload chunks with `ManhattanDistance > 3`

- Provides 1-chunk hysteresis buffer
- Prevents thrashing at chunk boundaries
- Player must move 2+ chunks away before unload

### Update Frequency

**Polling Interval**: 0.5 seconds (500ms)

**Rationale**:
- Player at 20 m/s covers 10 units in 0.5s (10% of chunk size)
- Sufficient warning before chunk boundary crossing
- Reduces CPU overhead (2 checks per second vs 60 per second)
- Aligns with network update rate

**Frame-Rate Independent**:
```csharp
private float _timeSinceLastUpdate = 0f;

void Update()
{
    _timeSinceLastUpdate += Time.deltaTime;

    if (_timeSinceLastUpdate >= UpdateInterval)
    {
        _timeSinceLastUpdate = 0f;
        CheckPlayerPosition();
    }
}
```

---

### LRU Eviction Policy

When `LoadedChunkCount >= MaxLoadedChunks` and new chunk needs loading:

1. **Find Least Recently Used (LRU) Chunk**:
   - Sort loaded chunks by `LastAccessTime`
   - Select oldest accessed chunk

2. **Validate Eviction Candidate**:
   - Must not be within `LoadDistance` of player
   - Must not be currently `Loading` state
   - Must not contain critical objects (player, active combat)

3. **Evict and Load**:
   - Unload LRU chunk first
   - Then load new chunk
   - Update access times

**Access Time Tracking**:
```csharp
// Update access time when:
// 1. Chunk loaded
// 2. Chunk enters player's load distance
// 3. Player enters chunk
chunk.MarkAccessed();
```

**Edge Case**: All 27 chunks recently used

- **Behavior**: Skip loading new chunk until player moves
- **Rationale**: Player is at center of 3×3×3 grid, all chunks are valid
- **Recovery**: Next update cycle will retry after player moves

---

### Max Simultaneous Loads

**Limit**: 3 chunks per frame

**Rationale**:
- Average load time: 25ms per chunk
- 3 chunks × 25ms = 75ms total (amortized over multiple frames via async)
- Prevents frame spikes >16.67ms (60 FPS target)
- Mobile-friendly for 30 FPS target (33.33ms frame budget)

**Load Prioritization**:
1. **High Priority**: Chunks player is moving toward (direction-based)
2. **Medium Priority**: Face-adjacent chunks (distance 1)
3. **Low Priority**: Edge/corner chunks (distance 2)

**Implementation**:
```csharp
// Process load queue with priority
var loadQueue = _pendingLoads
    .OrderBy(c => CalculatePriority(c, playerVelocity))
    .Take(MaxSimultaneousLoads);

foreach (var chunk in loadQueue)
{
    StartCoroutine(LoadChunkAsync(chunk));
}
```

---

## Performance Targets

### Time Budgets

| Operation                | Target Time | Critical Time | Notes |
|--------------------------|-------------|---------------|-------|
| Chunk Load (total)       | <50ms       | <100ms        | Async, multi-frame |
| Chunk Unload             | <10ms       | <20ms         | Synchronous, single frame |
| Distance Check (per chunk)| <0.05ms    | <0.1ms        | 27 chunks = 1.35ms total |
| LRU Search               | <0.5ms      | <1.0ms        | Sort 27 chunks |
| Update Cycle (total)     | <5ms        | <10ms         | Every 0.5 seconds |

### Memory Targets

| Resource                 | Target      | Maximum       | Notes |
|--------------------------|-------------|---------------|-------|
| Memory per chunk         | 2 MB        | 5 MB          | Average 200 objects |
| Total chunk memory       | 54 MB       | 135 MB        | 27 chunks maximum |
| ChunkStreamer overhead   | 100 KB      | 500 KB        | Data structures |
| Total streaming memory   | ~55 MB      | ~140 MB       | Acceptable on mobile |

### Performance Requirements

- **No frame drops**: Maintain 30-60 FPS during streaming
- **Chunk transitions**: Seamless with no visible pop-in
- **Load distribution**: Spread over multiple frames
- **Memory stability**: No leaks after 100 chunk transitions
- **Zero allocations**: Use object pooling for chunk contents

---

## Edge Cases & Error Handling

### Edge Case 1: Rapid Player Movement

**Scenario**: Player moves at 50 m/s (boosting), crossing multiple chunks per update

**Behavior**:
- Multiple chunks queued for loading in single update
- Load queue prioritized by player velocity direction
- Max 3 simultaneous loads enforced
- Remaining chunks loaded in subsequent updates

**Test Case**: `ChunkStreamer_RapidMovement_LoadsChunksInOrder()`

---

### Edge Case 2: Chunk Already Loading

**Scenario**: Player moves toward chunk that is currently in `Loading` state

**Behavior**:
- Do not queue duplicate load request
- Update priority if player gets closer
- Allow existing async load to complete
- Mark accessed when load completes

**Test Case**: `ChunkStreamer_ChunkLoading_NoDuplicateLoad()`

---

### Edge Case 3: Max Chunks Reached, All Recently Used

**Scenario**: Player at center of 3×3×3 grid, all 27 chunks accessed within last 1 second

**Behavior**:
- Skip loading chunks beyond grid
- Wait for next update cycle (0.5s later)
- Player movement will naturally age some chunks
- Log warning if this persists >5 seconds (indicates config issue)

**Test Case**: `ChunkStreamer_AllChunksRecent_DelaysLoading()`

---

### Edge Case 4: Player Crosses Portal (Coordinate Wrap)

**Scenario**: Player crosses world boundary, position wraps from +250 to -250

**Behavior**:
- Unload all chunks (position discontinuity detected)
- Clear load/unload queues
- Immediately load 27 chunks around new position
- Use portal event to trigger unload/reload
- Prioritize closest chunks first (face-adjacent)

**Test Case**: `ChunkStreamer_PortalCross_UnloadsAndReloads()`

**Detection**:
```csharp
// Detect large position jump (portal cross)
float distanceMoved = Vector3.Distance(oldPosition, newPosition);
const float PORTAL_THRESHOLD = 400f; // >80% of world size

if (distanceMoved > PORTAL_THRESHOLD)
{
    // Player likely crossed portal
    UnloadAllChunks();
    LoadChunksAroundPosition(newPosition);
}
```

---

### Edge Case 5: Player Teleports Far Away

**Scenario**: Player teleports >200 units (via debug or game mechanic)

**Behavior**:
- Same as portal crossing
- Unload all chunks
- Reload around new position
- Fire `ChunkStreamerResetEvent`

**Test Case**: `ChunkStreamer_Teleport_ResetsChunks()`

---

### Edge Case 6: Chunk Load Failure

**Scenario**: `IChunkLoader.LoadChunkContentAsync()` throws exception or returns null

**Behavior**:
- Log error with chunk coordinate
- Mark chunk as `ChunkState.Unloaded`
- Remove from load queue
- Do not retry automatically (avoid infinite loop)
- Fire `ChunkLoadFailedEvent` with details

**Test Case**: `ChunkStreamer_LoadFailure_HandlesGracefully()`

---

### Edge Case 7: Low Memory Condition

**Scenario**: System reports low memory (iOS/Android warning)

**Behavior**:
- Reduce `MaxLoadedChunks` from 27 to 19 (2×2×2 + current)
- Aggressively unload edge chunks
- Disable loading until memory stabilizes
- Fire `ChunkStreamerLowMemoryEvent`

**Test Case**: `ChunkStreamer_LowMemory_ReducesLoadedChunks()`

---

## Integration Points

### 1. Zone3D Coordinate System

**Integration**: Use Zone3D for all coordinate transformations

**API Usage**:
```csharp
// Convert player position to chunk
ChunkCoordinate playerChunk = Zone3D.WorldToChunk(playerPosition, chunkSize);

// Calculate distance to chunk
int distance = Zone3D.ManhattanDistance(playerChunk, targetChunk);

// Get chunks in load radius
List<ChunkCoordinate> toLoad = Zone3D.GetChunksInRadius(playerChunk, loadDistance);
```

**Dependencies**:
- `Zone3D.WorldToChunk()` - Player position to chunk
- `Zone3D.ManhattanDistance()` - Distance calculations
- `Zone3D.GetAdjacentChunks()` - Neighbor queries
- `ChunkCoordinate` - Shared data structure

---

### 2. ObjectPool System

**Integration**: Reuse chunk GameObjects and contents to avoid allocations

**API Usage**:
```csharp
// Spawn chunk container from pool
GameObject chunkContainer = _objectPool.Spawn("ChunkContainer");
chunkContainer.name = $"Chunk_{chunk.X}_{chunk.Y}_{chunk.Z}";

// Spawn chunk contents (asteroids, etc.) from pool
GameObject[] contents = _chunkLoader.LoadChunkContentAsync(chunk);

// Despawn to pool when unloading
_objectPool.Despawn(chunkContainer);
foreach (var obj in contents)
{
    _objectPool.Despawn(obj);
}
```

**Pool Configuration**:
- `ChunkContainer` pool: 30 pre-allocated (27 max + 3 buffer)
- Content pools managed by `IChunkLoader` implementation

---

### 3. EventBus System

**Integration**: Broadcast chunk lifecycle events for observers

**Events Fired**:

```csharp
/// <summary>
/// Fired when chunk loading begins.
/// </summary>
public class ChunkLoadingEvent : GameEvent
{
    public ChunkCoordinate Chunk { get; set; }
    public float EstimatedLoadTime { get; set; }
}

/// <summary>
/// Fired when chunk loading completes.
/// </summary>
public class ChunkLoadedEvent : GameEvent
{
    public ChunkCoordinate Chunk { get; set; }
    public int ObjectCount { get; set; }
    public float ActualLoadTime { get; set; }
}

/// <summary>
/// Fired when chunk is unloaded.
/// </summary>
public class ChunkUnloadedEvent : GameEvent
{
    public ChunkCoordinate Chunk { get; set; }
}

/// <summary>
/// Fired when chunk load fails.
/// </summary>
public class ChunkLoadFailedEvent : GameEvent
{
    public ChunkCoordinate Chunk { get; set; }
    public string ErrorMessage { get; set; }
}

/// <summary>
/// Fired when streamer resets (portal cross, teleport).
/// </summary>
public class ChunkStreamerResetEvent : GameEvent
{
    public Vector3 NewPlayerPosition { get; set; }
}
```

**Subscribers**:
- **NetworkManager**: Notify clients of chunk visibility changes
- **MiniMap**: Update visible chunk boundaries
- **PerformanceMonitor**: Track streaming performance
- **DebugUI**: Display chunk loading state

---

### 4. ServiceLocator Pattern

**Integration**: Register ChunkStreamer as singleton service

**Registration**:
```csharp
// Startup initialization
void Awake()
{
    var chunkStreamer = GetComponent<ChunkStreamer>();
    ServiceLocator.Register<IChunkStreamer>(chunkStreamer);
}

// Access from other systems
var streamer = ServiceLocator.Get<IChunkStreamer>();
List<ChunkCoordinate> loadedChunks = streamer.GetLoadedChunks();
```

**Interface**:
```csharp
public interface IChunkStreamer
{
    void UpdatePlayerPosition(Vector3 worldPosition);
    List<ChunkCoordinate> GetLoadedChunks();
    bool IsChunkLoaded(ChunkCoordinate chunk);
    void ForceLoadChunk(ChunkCoordinate chunk);
    void ForceUnloadChunk(ChunkCoordinate chunk);
}
```

---

## Test Strategy

### Unit Test Categories

#### 1. Distance Calculation Tests (15 tests)

```csharp
[Test] public void ChunkStreamer_PlayerInChunk_CalculatesDistanceZero()
[Test] public void ChunkStreamer_AdjacentChunk_CalculatesDistanceOne()
[Test] public void ChunkStreamer_DiagonalChunk_CalculatesCorrectManhattan()
[Test] public void ChunkStreamer_WithinLoadDistance_ReturnsTrue()
[Test] public void ChunkStreamer_BeyondUnloadDistance_ReturnsTrue()
[Test] public void ChunkStreamer_HysteresisBand_BehavesCorrectly()
```

#### 2. Load/Unload Logic Tests (20 tests)

```csharp
[Test] public void ChunkStreamer_PlayerMoves_LoadsSurroundingChunks()
[Test] public void ChunkStreamer_PlayerMovesAway_UnloadsDistantChunks()
[Test] public void ChunkStreamer_ChunkAlreadyLoaded_DoesNotReload()
[Test] public void ChunkStreamer_ChunkInLoadQueue_NoDuplicates()
[Test] public void ChunkStreamer_MaxChunksLoaded_EvictsLRU()
[Test] public void ChunkStreamer_LoadPriority_ProcessesHighestFirst()
[Test] public void ChunkStreamer_UnloadImmediate_CompletesInOneFrame()
```

#### 3. LRU Eviction Tests (10 tests)

```csharp
[Test] public void ChunkStreamer_MaxReached_EvictsOldest()
[Test] public void ChunkStreamer_RecentlyAccessed_NotEvicted()
[Test] public void ChunkStreamer_AllRecentlyUsed_DelaysLoad()
[Test] public void ChunkStreamer_LRUSearch_FindsCorrectChunk()
[Test] public void ChunkStreamer_EvictAndLoad_MaintainsMaxCount()
```

#### 4. Edge Case Tests (15 tests)

```csharp
[Test] public void ChunkStreamer_RapidMovement_LoadsMultipleChunks()
[Test] public void ChunkStreamer_ChunkLoading_NoDuplicateRequest()
[Test] public void ChunkStreamer_PortalCross_UnloadsAll()
[Test] public void ChunkStreamer_Teleport_ResetsState()
[Test] public void ChunkStreamer_LoadFailure_HandlesGracefully()
[Test] public void ChunkStreamer_LowMemory_ReducesChunks()
```

#### 5. Integration Tests (10 tests)

```csharp
[UnityTest]
public IEnumerator ChunkStreamer_PlayerWalksAcrossChunks_SeamlessTransition()

[UnityTest]
public IEnumerator ChunkStreamer_100Transitions_NoMemoryLeaks()

[UnityTest]
public IEnumerator ChunkStreamer_AsyncLoad_DoesNotBlockMainThread()

[UnityTest]
public IEnumerator ChunkStreamer_EventsFired_CorrectlyTimed()
```

#### 6. Performance Tests (10 tests)

```csharp
[Test] public void ChunkStreamer_DistanceCheck_CompletesUnder1ms()
[Test] public void ChunkStreamer_LRUEviction_CompletesUnder1ms()
[Test] public void ChunkStreamer_UpdateCycle_CompletesUnder5ms()
[Test] public void ChunkStreamer_ChunkLoad_CompletesUnder50ms()
[Test] public void ChunkStreamer_ChunkUnload_CompletesUnder10ms()
[Test] public void ChunkStreamer_27ChunksLoaded_UsesUnder60MB()
[Test] public void ChunkStreamer_ZeroAllocations_DuringUpdate()

[UnityTest]
public IEnumerator ChunkStreamer_100Transitions_Maintains60FPS()
```

### Test Coverage Targets

- **Overall Coverage**: 85%+
- **Core Algorithm (distance, LRU)**: 95%+
- **Load/Unload Logic**: 90%+
- **Edge Cases**: 90%+
- **Integration Points**: 80%+

### Mock Dependencies

```csharp
/// <summary>
/// Mock chunk loader for testing (instant, predictable).
/// </summary>
public class MockChunkLoader : IChunkLoader
{
    public float EstimatedLoadTime => 0.01f; // 10μs for testing

    public async Task<GameObject[]> LoadChunkContentAsync(ChunkCoordinate chunk)
    {
        // Instant load for testing
        return new GameObject[] { new GameObject($"TestObject_{chunk}") };
    }

    public void UnloadChunkContent(ChunkCoordinate chunk)
    {
        // No-op for testing
    }

    public bool SupportsChunk(ChunkCoordinate chunk) => true;
}
```

---

## Success Criteria

### Functional Requirements

- ✅ Loads chunks within 2 Manhattan distance of player
- ✅ Unloads chunks beyond 3 Manhattan distance
- ✅ Maintains maximum 27 loaded chunks
- ✅ LRU eviction when max reached
- ✅ Handles portal crossing (unload/reload all)
- ✅ Handles teleportation (reset state)
- ✅ No duplicate loads for same chunk
- ✅ Fires events for chunk lifecycle

### Performance Requirements

- ✅ Chunk load: <50ms average
- ✅ Chunk unload: <10ms average
- ✅ Update cycle: <5ms (every 0.5s)
- ✅ Memory per chunk: <5MB
- ✅ Total memory: <140MB (27 chunks)
- ✅ Max 3 simultaneous loads per frame
- ✅ Zero per-frame allocations
- ✅ 30-60 FPS maintained during streaming

### Quality Requirements

- ✅ 85%+ overall code coverage
- ✅ 95%+ coverage on core algorithm
- ✅ 80+ comprehensive unit tests
- ✅ 10+ integration tests
- ✅ All edge cases tested
- ✅ No frame drops during 100 chunk transitions

---

## Implementation Guidelines

### Memory Optimization

```csharp
// Pre-allocate collections to avoid runtime allocations
private List<ChunkCoordinate> _loadQueue = new List<ChunkCoordinate>(27);
private List<ChunkCoordinate> _unloadQueue = new List<ChunkCoordinate>(27);
private Dictionary<ChunkCoordinate, Chunk> _loadedChunks = new Dictionary<ChunkCoordinate, Chunk>(27);

// Reuse lists instead of creating new ones
_loadQueue.Clear();
foreach (var chunk in chunksToLoad)
{
    _loadQueue.Add(chunk);
}
```

### Async Loading Pattern

```csharp
private async void LoadChunkAsync(ChunkCoordinate coord)
{
    Chunk chunk = new Chunk(coord);
    chunk.State = ChunkState.Loading;

    EventBus.Fire(new ChunkLoadingEvent { Chunk = coord });

    float startTime = Time.realtimeSinceStartup;

    try
    {
        // Async load (don't block main thread)
        GameObject[] contents = await _chunkLoader.LoadChunkContentAsync(coord);

        // Back on main thread, assign contents
        chunk.Objects.AddRange(contents);
        chunk.State = ChunkState.Loaded;
        chunk.MarkAccessed();

        _loadedChunks[coord] = chunk;

        float loadTime = (Time.realtimeSinceStartup - startTime) * 1000f; // ms

        EventBus.Fire(new ChunkLoadedEvent
        {
            Chunk = coord,
            ObjectCount = contents.Length,
            ActualLoadTime = loadTime
        });
    }
    catch (Exception ex)
    {
        Debug.LogError($"Failed to load chunk {coord}: {ex.Message}");
        EventBus.Fire(new ChunkLoadFailedEvent
        {
            Chunk = coord,
            ErrorMessage = ex.Message
        });
    }
}
```

### LRU Implementation

```csharp
private Chunk FindLRUChunk()
{
    Chunk lruChunk = null;
    float oldestTime = float.MaxValue;

    foreach (var chunk in _loadedChunks.Values)
    {
        // Skip chunks near player (within load distance)
        int distance = Zone3D.ManhattanDistance(_currentPlayerChunk, chunk.Coordinate);
        if (distance <= LoadDistance)
            continue;

        // Skip chunks currently loading
        if (chunk.IsLoading)
            continue;

        // Find oldest accessed chunk
        if (chunk.LastAccessTime < oldestTime)
        {
            oldestTime = chunk.LastAccessTime;
            lruChunk = chunk;
        }
    }

    return lruChunk;
}
```

---

## Next Steps (Implementation Phase)

### Week 3 Day 3-4 Tasks

1. **Create ChunkStreamer Implementation** (`src/Core/SeamlessSpace/ChunkStreamer.cs`)
2. **Create Chunk Class** (`src/Core/SeamlessSpace/Chunk.cs`)
3. **Create IChunkLoader Interface** (`src/Core/SeamlessSpace/IChunkLoader.cs`)
4. **Create Test Suite** (`tests/Core/SeamlessSpace/ChunkStreamerTests.cs`)
5. **Write RED Tests** (80 failing tests covering all scenarios)
6. **Implement GREEN Phase** (Make all tests pass)
7. **REFACTOR** (Optimize for performance)
8. **Integration Testing** (Test with Zone3D + mock loader)
9. **Performance Benchmarking** (Validate all performance targets)
10. **Documentation** (XML docs for all public APIs)

### Coordination with Other Agents

- **Tester Agent**: Create comprehensive test suite from test strategy
- **Coder Agent**: Implement ChunkStreamer based on this specification
- **Reviewer Agent**: Review for performance and memory efficiency
- **Architect Agent** (this document): Design review and integration verification

---

## Appendix A: Chunk Priority Algorithm

### Direction-Based Priority

```csharp
/// <summary>
/// Calculate chunk load priority based on player velocity.
/// Higher priority = load sooner.
/// </summary>
private float CalculatePriority(ChunkCoordinate chunk, Vector3 playerVelocity)
{
    // Base priority by distance (closer = higher)
    int distance = Zone3D.ManhattanDistance(_currentPlayerChunk, chunk);
    float basePriority = 10.0f - distance;

    // Direction bonus: chunks in direction of movement
    Vector3 chunkDirection = (Zone3D.ChunkToWorld(chunk, _chunkSize) - _playerPosition).normalized;
    float velocityDot = Vector3.Dot(playerVelocity.normalized, chunkDirection);
    float directionBonus = Mathf.Max(0f, velocityDot) * 5.0f; // 0-5 bonus

    return basePriority + directionBonus;
}
```

### Priority Ranges

- **High (15-10)**: Face-adjacent chunks in direction of movement
- **Medium (10-5)**: Face-adjacent chunks perpendicular to movement
- **Low (5-0)**: Edge/corner chunks, or opposite direction

---

## Appendix B: Configuration Examples

### Default Configuration (Mobile-Optimized)

```csharp
var streamerConfig = new ChunkStreamerConfig
{
    LoadDistance = 2.0f,           // 27 chunks (3×3×3)
    UnloadDistance = 3.0f,         // 1-chunk hysteresis
    MaxLoadedChunks = 27,          // 3×3×3 cube
    MaxSimultaneousLoads = 3,      // 3 chunks per frame
    UpdateInterval = 0.5f,         // 500ms update
    ChunkSize = 100.0f             // From Zone3D
};
```

### High-End Device Configuration

```csharp
var streamerConfig = new ChunkStreamerConfig
{
    LoadDistance = 3.0f,           // 125 chunks (5×5×5)
    UnloadDistance = 4.0f,
    MaxLoadedChunks = 125,         // Larger view distance
    MaxSimultaneousLoads = 5,      // More concurrent loads
    UpdateInterval = 0.25f,        // 250ms update
    ChunkSize = 100.0f
};
```

### Testing Configuration (Fast Iteration)

```csharp
var streamerConfig = new ChunkStreamerConfig
{
    LoadDistance = 1.0f,           // 7 chunks (minimal)
    UnloadDistance = 2.0f,
    MaxLoadedChunks = 9,           // Small set for testing
    MaxSimultaneousLoads = 1,      // Sequential loading
    UpdateInterval = 0.1f,         // 100ms for fast testing
    ChunkSize = 10.0f              // Small chunks
};
```

---

**Document Status**: Ready for Implementation
**Approval**: Architecture Design Complete
**Next Phase**: RED Phase - Test Writing (Week 3 Day 3)
**Dependencies**: Zone3D Implementation (Week 3 Day 1-2) ✅
