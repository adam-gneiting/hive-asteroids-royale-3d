# Game State Machine - Hive Asteroids Royale 3D

## Overview
State machine managing battle royale match phases, player lifecycle, and game progression.

## State Machine Architecture

```pseudocode
ENUMERATION: GamePhase
    INITIALIZING,
    LOBBY,
    MATCHMAKING,
    LOADING,
    WARMUP,
    BATTLE_ROYALE,
    SUDDEN_DEATH,
    MATCH_END,
    RESULTS,
    CLEANUP

CLASS: GameStateMachine
    currentPhase: GamePhase
    previousPhase: GamePhase
    phaseStartTime: float
    phaseData: Map<GamePhase, PhaseData>
    transitionQueue: Queue<StateTransition>

ALGORITHM: GameStateMachine.Update
INPUT: deltaTime (float)

BEGIN
    // Process queued transitions
    WHILE NOT transitionQueue.isEmpty() DO
        transition ← transitionQueue.dequeue()
        ExecuteTransition(transition)
    END WHILE

    // Update current phase
    SWITCH currentPhase
        CASE LOBBY:
            UpdateLobbyPhase(deltaTime)

        CASE MATCHMAKING:
            UpdateMatchmakingPhase(deltaTime)

        CASE LOADING:
            UpdateLoadingPhase(deltaTime)

        CASE WARMUP:
            UpdateWarmupPhase(deltaTime)

        CASE BATTLE_ROYALE:
            UpdateBattleRoyalePhase(deltaTime)

        CASE SUDDEN_DEATH:
            UpdateSuddenDeathPhase(deltaTime)

        CASE MATCH_END:
            UpdateMatchEndPhase(deltaTime)

        CASE RESULTS:
            UpdateResultsPhase(deltaTime)

        CASE CLEANUP:
            UpdateCleanupPhase(deltaTime)
    END SWITCH

    // Check for automatic transitions
    CheckPhaseTransitions()
END

SUBROUTINE: UpdateLobbyPhase
INPUT: deltaTime (float)

BEGIN
    // Update lobby UI
    LobbyUI.Update(deltaTime)

    // Handle player connections
    PlayerManager.ProcessConnections()

    // Check if ready to start matchmaking
    IF AllPlayersReady() AND GetPlayerCount() >= MIN_PLAYERS THEN
        QueueTransition(MATCHMAKING)
    END IF

    // Timeout handling
    IF GetPhaseTime() > LOBBY_TIMEOUT THEN
        QueueTransition(CLEANUP)
    END IF
END

SUBROUTINE: UpdateBattleRoyalePhase
INPUT: deltaTime (float)

BEGIN
    // Update shrinking play area
    PlayAreaManager.Update(deltaTime)

    // Spawn power-ups
    PowerUpSpawner.Update(deltaTime)

    // Update asteroid field
    AsteroidField.Update(deltaTime)

    // Check elimination conditions
    CheckPlayerEliminations()

    // Win condition check
    aliveCount ← PlayerManager.GetAlivePlayerCount()
    IF aliveCount <= 1 THEN
        QueueTransition(MATCH_END)
    ELSIF GetPhaseTime() > MAX_BATTLE_TIME THEN
        QueueTransition(SUDDEN_DEATH)
    END IF

    // Store phase progress for coordination
    npx claude-flow@alpha hooks post-edit --memory-key "gamestate/battle-progress"
END

SUBROUTINE: ExecuteTransition
INPUT: transition (StateTransition)

BEGIN
    // Exit current phase
    ExitPhase(currentPhase)

    // Store previous phase
    previousPhase ← currentPhase
    currentPhase ← transition.targetPhase

    // Enter new phase
    EnterPhase(currentPhase)

    // Reset phase timer
    phaseStartTime ← GetCurrentTime()

    // Notify systems of state change
    EventSystem.Broadcast(StateChangedEvent(previousPhase, currentPhase))

    // Coordination hook
    npx claude-flow@alpha hooks notify --message "State transition: " + previousPhase + " -> " + currentPhase
END

SUBROUTINE: EnterPhase
INPUT: phase (GamePhase)

BEGIN
    SWITCH phase
        CASE LOBBY:
            InitializeLobby()

        CASE MATCHMAKING:
            StartMatchmaking()

        CASE LOADING:
            BeginAssetLoading()

        CASE WARMUP:
            InitializeMatch()
            SpawnPlayers()

        CASE BATTLE_ROYALE:
            StartBattleRoyale()
            InitializePlayArea()
            SpawnInitialPowerUps()

        CASE SUDDEN_DEATH:
            AcceleratePlayAreaShrinking()
            IncreaseAsteroidDensity()

        CASE MATCH_END:
            DisablePlayerInput()
            BeginEndSequence()

        CASE RESULTS:
            CalculateScores()
            DisplayResults()

        CASE CLEANUP:
            CleanupMatch()
            PrepareForNextGame()
    END SWITCH
END
```

## Player Lifecycle Management

```pseudocode
CLASS: PlayerLifecycleManager
    players: Map<PlayerId, PlayerState>
    spectators: List<PlayerId>
    eliminatedPlayers: List<EliminatedPlayer>

ENUMERATION: PlayerStatus
    CONNECTING,
    LOBBY,
    LOADING,
    ALIVE,
    ELIMINATED,
    SPECTATING,
    DISCONNECTED

ALGORITHM: UpdatePlayerLifecycle
INPUT: deltaTime (float)

BEGIN
    FOR EACH player IN players.values() DO
        SWITCH player.status
            CASE CONNECTING:
                UpdateConnectingPlayer(player, deltaTime)

            CASE ALIVE:
                UpdateAlivePlayer(player, deltaTime)

            CASE ELIMINATED:
                UpdateEliminatedPlayer(player, deltaTime)

            CASE SPECTATING:
                UpdateSpectatingPlayer(player, deltaTime)

            CASE DISCONNECTED:
                HandleDisconnectedPlayer(player, deltaTime)
        END SWITCH
    END FOR

    // Clean up expired players
    CleanupExpiredPlayers()
END

SUBROUTINE: UpdateAlivePlayer
INPUT: player (PlayerState), deltaTime (float)

BEGIN
    // Check health
    IF player.health <= 0 THEN
        EliminatePlayer(player.id, ELIMINATION_HEALTH)
        RETURN
    END IF

    // Check play area bounds
    IF NOT PlayAreaManager.IsInBounds(player.position) THEN
        ApplyOutOfBoundsDamage(player)
    END IF

    // Update respawn protection
    IF player.hasRespawnProtection THEN
        player.respawnProtectionTime ← player.respawnProtectionTime - deltaTime
        IF player.respawnProtectionTime <= 0 THEN
            player.hasRespawnProtection ← false
        END IF
    END IF

    // Update player statistics
    UpdatePlayerStats(player, deltaTime)
END

SUBROUTINE: EliminatePlayer
INPUT: playerId (PlayerId), reason (EliminationReason)

BEGIN
    player ← players.get(playerId)

    // Create elimination record
    elimination ← EliminatedPlayer(
        playerId: playerId,
        eliminationTime: GetCurrentTime(),
        finalPosition: player.position,
        reason: reason,
        placement: CalculatePlacement()
    )

    // Update player status
    player.status ← ELIMINATED
    eliminatedPlayers.add(elimination)

    // Spawn death effects
    EffectSystem.SpawnDeathEffect(player.position)

    // Drop power-ups
    PowerUpSystem.DropPlayerPowerUps(player)

    // Transition to spectator if desired
    IF player.wantsToSpectate THEN
        spectators.add(playerId)
        player.status ← SPECTATING
    END IF

    // Broadcast elimination
    EventSystem.Broadcast(PlayerEliminatedEvent(elimination))

    // Network notification
    NetworkSystem.BroadcastElimination(elimination)
END
```

## Battle Royale Progression System

```pseudocode
CLASS: BattleRoyaleManager
    playAreaManager: PlayAreaManager
    powerUpSpawner: PowerUpSpawner
    asteroidField: AsteroidField
    progressionConfig: ProgressionConfig

ALGORITHM: UpdateBattleRoyale
INPUT: deltaTime (float)

BEGIN
    currentTime ← GetPhaseTime()

    // Update play area shrinking
    playAreaManager.Update(deltaTime, currentTime)

    // Dynamic power-up spawning based on player count
    aliveCount ← PlayerManager.GetAlivePlayerCount()
    powerUpDensity ← CalculatePowerUpDensity(aliveCount)
    powerUpSpawner.SetSpawnRate(powerUpDensity)
    powerUpSpawner.Update(deltaTime)

    // Evolve asteroid field
    asteroidDensity ← CalculateAsteroidDensity(currentTime, aliveCount)
    asteroidField.SetDensity(asteroidDensity)
    asteroidField.Update(deltaTime)

    // Check progression milestones
    CheckProgressionMilestones(currentTime)
END

SUBROUTINE: CalculatePowerUpDensity
INPUT: alivePlayerCount (integer)
OUTPUT: density (float)

BEGIN
    // Base density decreases as players are eliminated
    baseDensity ← 1.0 - (alivePlayerCount / MAX_PLAYERS) * 0.5

    // Increase density during final phases
    IF alivePlayerCount <= 5 THEN
        baseDensity ← baseDensity * 1.5
    ELSIF alivePlayerCount <= 10 THEN
        baseDensity ← baseDensity * 1.2
    END IF

    RETURN CLAMP(baseDensity, 0.1, 2.0)
END

SUBROUTINE: CheckProgressionMilestones
INPUT: currentTime (float)

BEGIN
    // Phase-based events
    IF currentTime >= progressionConfig.midGameTime THEN
        TriggerMidGameEvent()
    END IF

    IF currentTime >= progressionConfig.lateGameTime THEN
        TriggerLateGameEvent()
    END IF

    // Player count milestones
    aliveCount ← PlayerManager.GetAlivePlayerCount()

    IF aliveCount <= 10 AND NOT milestoneTriggers.finalTen THEN
        TriggerFinalTenEvent()
        milestoneTriggers.finalTen ← true
    END IF

    IF aliveCount <= 5 AND NOT milestoneTriggers.finalFive THEN
        TriggerFinalFiveEvent()
        milestoneTriggers.finalFive ← true
    END IF
END
```

## Performance Analysis

**Time Complexity:**
- State machine update: O(1)
- Player lifecycle: O(n) where n = player count
- Battle royale progression: O(1)
- Transition processing: O(t) where t = queued transitions

**Space Complexity:**
- Player states: O(n)
- Elimination records: O(e) where e = eliminated players
- Transition queue: O(t)
- Phase data: O(p) where p = phase count

## Integration Notes

- **Network Synchronization**: State changes broadcast to all clients
- **Save System**: Critical states persisted for reconnection
- **Analytics**: Phase transitions and player actions tracked
- **Coordination**: Memory storage for cross-system communication