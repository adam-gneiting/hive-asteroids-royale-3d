# Main Game Loop Architecture - Hive Asteroids Royale 3D

## Overview
Fixed timestep physics with variable rendering game loop optimized for mobile battle royale gameplay.

## Core Algorithm

```pseudocode
ALGORITHM: MainGameLoop
INPUT: targetFrameRate (float), physicsTimestep (float)
OUTPUT: Continuous game execution

CONSTANTS:
    PHYSICS_TIMESTEP = 1.0 / 60.0     // 60Hz physics
    MAX_FRAME_TIME = 1.0 / 30.0       // Minimum 30fps fallback
    ACCUMULATOR_LIMIT = 0.25          // Maximum accumulated time

GLOBAL_VARIABLES:
    currentTime: float
    accumulator: float
    frameTime: float
    gameState: GameState
    performanceMonitor: PerformanceMonitor

BEGIN
    // Initialize timing
    currentTime ← GetCurrentTime()
    accumulator ← 0.0

    WHILE gameState.isRunning DO
        newTime ← GetCurrentTime()
        frameTime ← newTime - currentTime
        currentTime ← newTime

        // Clamp frame time to prevent spiral of death
        IF frameTime > MAX_FRAME_TIME THEN
            frameTime ← MAX_FRAME_TIME
        END IF

        accumulator ← accumulator + frameTime

        // Fixed timestep physics updates
        WHILE accumulator >= PHYSICS_TIMESTEP DO
            // Pre-physics hooks
            ExecutePrePhysicsHooks()

            // Core physics simulation
            PhysicsSystem.Update(PHYSICS_TIMESTEP)

            // Game logic updates
            UpdateGameLogic(PHYSICS_TIMESTEP)

            // Network synchronization
            NetworkSystem.ProcessIncomingMessages()
            NetworkSystem.SendStateUpdates()

            // Post-physics hooks
            ExecutePostPhysicsHooks()

            accumulator ← accumulator - PHYSICS_TIMESTEP
        END WHILE

        // Interpolation factor for smooth rendering
        interpolation ← accumulator / PHYSICS_TIMESTEP

        // Variable timestep rendering
        RenderFrame(interpolation)

        // Performance monitoring
        performanceMonitor.RecordFrame(frameTime)

        // Mobile lifecycle checks
        HandleMobileLifecycle()

        // Memory management
        IF ShouldRunGarbageCollection() THEN
            TriggerGarbageCollection()
        END IF

        // Thermal throttling response
        AdjustPerformanceForThermalState()

    END WHILE
END

SUBROUTINE: UpdateGameLogic
INPUT: deltaTime (float)

BEGIN
    // Update game state machine
    gameState.Update(deltaTime)

    // Process input events
    InputSystem.ProcessEvents()

    // Update game entities
    EntityManager.UpdateEntities(deltaTime)

    // Update battle royale systems
    BattleRoyaleManager.Update(deltaTime)

    // Update AI bots
    AISystem.UpdateBots(deltaTime)

    // Update power-ups
    PowerUpSystem.Update(deltaTime)

    // Check win/lose conditions
    CheckGameEndConditions()
END

SUBROUTINE: ExecutePrePhysicsHooks
BEGIN
    // Coordination with other systems
    npx claude-flow@alpha hooks notify --message "Pre-physics update starting"

    // Validate system states
    ValidateSystemStates()

    // Prepare collision detection
    CollisionSystem.PrepareFrame()

    // Update spatial partitioning
    SpatialGrid.Update()
END

SUBROUTINE: ExecutePostPhysicsHooks
BEGIN
    // Process collision results
    CollisionSystem.ProcessResults()

    // Update audio system
    AudioSystem.Update()

    // Trigger events
    EventSystem.ProcessQueue()

    // Store frame data for coordination
    npx claude-flow@alpha hooks post-edit --memory-key "gameloop/frame-data"
END

SUBROUTINE: HandleMobileLifecycle
BEGIN
    currentState ← GetApplicationState()

    SWITCH currentState
        CASE APP_STATE_ACTIVE:
            // Normal operation
            targetFrameRate ← 60

        CASE APP_STATE_INACTIVE:
            // Reduce performance
            targetFrameRate ← 30

        CASE APP_STATE_BACKGROUND:
            // Minimal updates only
            targetFrameRate ← 5
            PauseNonEssentialSystems()

        CASE APP_STATE_SUSPENDED:
            // Save state and suspend
            SaveGameState()
            SuspendAllSystems()
    END SWITCH
END

SUBROUTINE: AdjustPerformanceForThermalState
BEGIN
    thermalState ← GetThermalState()

    SWITCH thermalState
        CASE THERMAL_NOMINAL:
            // Full performance
            EnableAllFeatures()

        CASE THERMAL_FAIR:
            // Slight reduction
            ReduceParticleEffects(0.8)

        CASE THERMAL_SERIOUS:
            // Significant reduction
            ReduceParticleEffects(0.5)
            LowerRenderQuality()

        CASE THERMAL_CRITICAL:
            // Emergency throttling
            EnableMinimalPerformanceMode()
            ForceGarbageCollection()
    END SWITCH
END
```

## Performance Characteristics

**Time Complexity:**
- Physics update: O(n) where n = active entities
- Collision detection: O(n log n) with spatial partitioning
- Rendering: O(m) where m = visible objects
- Network processing: O(k) where k = message count

**Space Complexity:**
- Entity storage: O(n)
- Spatial grid: O(g) where g = grid cells
- Message buffers: O(k)
- Interpolation data: O(n)

## Mobile Optimization Notes

1. **Frame Rate Adaptation**: Dynamic quality adjustment based on performance
2. **Memory Management**: Predictive garbage collection scheduling
3. **Thermal Management**: Proactive feature reduction
4. **Battery Optimization**: Background processing minimization
5. **Network Efficiency**: Batched message processing

## Integration Points

- **Physics Engine**: Box2D or Unity Physics integration
- **Rendering**: Unity HDRP/URP pipeline hooks
- **Networking**: Mirror or Netcode for GameObjects
- **Input**: New Input System integration
- **Audio**: FMOD or Unity Audio integration