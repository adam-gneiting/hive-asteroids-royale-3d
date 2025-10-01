using UnityEngine;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Core.Algorithms
{
    /// <summary>
    /// Game state machine controller implementing battle royale match phases
    /// Based on the pseudocode design for state management
    /// </summary>
    public class StateMachineController : MonoBehaviour
    {
        [Header("State Configuration")]
        [SerializeField] private float lobbyTimeout = 120f; // 2 minutes
        [SerializeField] private float maxBattleTime = 600f; // 10 minutes
        [SerializeField] private int minPlayers = 4;

        [Header("Debug")]
        [SerializeField] private bool enableDebugLogging = true;

        // State machine data
        private GamePhase currentPhase = GamePhase.Initializing;
        private GamePhase previousPhase = GamePhase.Initializing;
        private float phaseStartTime;
        private Dictionary<GamePhase, PhaseData> phaseData = new Dictionary<GamePhase, PhaseData>();
        private Queue<StateTransition> transitionQueue = new Queue<StateTransition>();

        // Events
        public event Action<GamePhase, GamePhase> OnPhaseChanged;
        public event Action<GamePhase> OnPhaseEntered;
        public event Action<GamePhase> OnPhaseExited;

        // System references
        private IPlayerManager playerManager;
        private ILobbyUI lobbyUI;
        private IPlayAreaManager playAreaManager;
        private IPowerUpSpawner powerUpSpawner;
        private IAsteroidField asteroidField;
        private IEventSystem eventSystem;
        private INetworkSystem networkSystem;

        private void Start()
        {
            InitializeStateMachine();
            ExecuteCoordinationHook("State machine initialized");
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            // Process queued transitions
            ProcessTransitionQueue();

            // Update current phase
            UpdateCurrentPhase(deltaTime);

            // Check for automatic transitions
            CheckPhaseTransitions();
        }

        private void InitializeStateMachine()
        {
            phaseStartTime = Time.time;

            // Initialize phase data
            InitializePhaseData();

            // Start with lobby phase
            QueueTransition(GamePhase.Lobby);
        }

        private void InitializePhaseData()
        {
            phaseData[GamePhase.Lobby] = new PhaseData { maxDuration = lobbyTimeout };
            phaseData[GamePhase.Matchmaking] = new PhaseData { maxDuration = 30f };
            phaseData[GamePhase.Loading] = new PhaseData { maxDuration = 60f };
            phaseData[GamePhase.Warmup] = new PhaseData { maxDuration = 15f };
            phaseData[GamePhase.BattleRoyale] = new PhaseData { maxDuration = maxBattleTime };
            phaseData[GamePhase.SuddenDeath] = new PhaseData { maxDuration = 120f };
            phaseData[GamePhase.MatchEnd] = new PhaseData { maxDuration = 10f };
            phaseData[GamePhase.Results] = new PhaseData { maxDuration = 30f };
            phaseData[GamePhase.Cleanup] = new PhaseData { maxDuration = 15f };
        }

        private void ProcessTransitionQueue()
        {
            while (transitionQueue.Count > 0)
            {
                StateTransition transition = transitionQueue.Dequeue();
                ExecuteTransition(transition);
            }
        }

        private void UpdateCurrentPhase(float deltaTime)
        {
            switch (currentPhase)
            {
                case GamePhase.Lobby:
                    UpdateLobbyPhase(deltaTime);
                    break;

                case GamePhase.Matchmaking:
                    UpdateMatchmakingPhase(deltaTime);
                    break;

                case GamePhase.Loading:
                    UpdateLoadingPhase(deltaTime);
                    break;

                case GamePhase.Warmup:
                    UpdateWarmupPhase(deltaTime);
                    break;

                case GamePhase.BattleRoyale:
                    UpdateBattleRoyalePhase(deltaTime);
                    break;

                case GamePhase.SuddenDeath:
                    UpdateSuddenDeathPhase(deltaTime);
                    break;

                case GamePhase.MatchEnd:
                    UpdateMatchEndPhase(deltaTime);
                    break;

                case GamePhase.Results:
                    UpdateResultsPhase(deltaTime);
                    break;

                case GamePhase.Cleanup:
                    UpdateCleanupPhase(deltaTime);
                    break;
            }
        }

        private void UpdateLobbyPhase(float deltaTime)
        {
            // Update lobby UI
            lobbyUI?.Update(deltaTime);

            // Handle player connections
            playerManager?.ProcessConnections();

            // Check if ready to start matchmaking
            if (AllPlayersReady() && GetPlayerCount() >= minPlayers)
            {
                QueueTransition(GamePhase.Matchmaking);
            }

            // Timeout handling
            if (GetPhaseTime() > lobbyTimeout)
            {
                QueueTransition(GamePhase.Cleanup);
            }
        }

        private void UpdateMatchmakingPhase(float deltaTime)
        {
            // Matchmaking logic would go here
            // For now, transition directly to loading
            if (GetPhaseTime() > 5f) // Simulate matchmaking time
            {
                QueueTransition(GamePhase.Loading);
            }
        }

        private void UpdateLoadingPhase(float deltaTime)
        {
            // Asset loading progress
            // For now, simulate loading time
            if (GetPhaseTime() > 10f) // Simulate loading time
            {
                QueueTransition(GamePhase.Warmup);
            }
        }

        private void UpdateWarmupPhase(float deltaTime)
        {
            // Warmup countdown
            if (GetPhaseTime() > 15f)
            {
                QueueTransition(GamePhase.BattleRoyale);
            }
        }

        private void UpdateBattleRoyalePhase(float deltaTime)
        {
            // Update shrinking play area
            playAreaManager?.Update(deltaTime);

            // Spawn power-ups
            powerUpSpawner?.Update(deltaTime);

            // Update asteroid field
            asteroidField?.Update(deltaTime);

            // Check elimination conditions
            CheckPlayerEliminations();

            // Win condition check
            int aliveCount = playerManager?.GetAlivePlayerCount() ?? 0;
            if (aliveCount <= 1)
            {
                QueueTransition(GamePhase.MatchEnd);
            }
            else if (GetPhaseTime() > maxBattleTime)
            {
                QueueTransition(GamePhase.SuddenDeath);
            }

            // Store phase progress for coordination
            ExecuteCoordinationMemoryHook("gamestate/battle-progress");
        }

        private void UpdateSuddenDeathPhase(float deltaTime)
        {
            // Accelerated gameplay logic
            // Check for win condition more frequently
            int aliveCount = playerManager?.GetAlivePlayerCount() ?? 0;
            if (aliveCount <= 1)
            {
                QueueTransition(GamePhase.MatchEnd);
            }
        }

        private void UpdateMatchEndPhase(float deltaTime)
        {
            // End sequence logic
            if (GetPhaseTime() > 5f)
            {
                QueueTransition(GamePhase.Results);
            }
        }

        private void UpdateResultsPhase(float deltaTime)
        {
            // Display results
            if (GetPhaseTime() > 20f)
            {
                QueueTransition(GamePhase.Cleanup);
            }
        }

        private void UpdateCleanupPhase(float deltaTime)
        {
            // Cleanup and prepare for next game
            if (GetPhaseTime() > 5f)
            {
                QueueTransition(GamePhase.Lobby);
            }
        }

        private void ExecuteTransition(StateTransition transition)
        {
            // Exit current phase
            ExitPhase(currentPhase);

            // Store previous phase
            previousPhase = currentPhase;
            currentPhase = transition.targetPhase;

            // Enter new phase
            EnterPhase(currentPhase);

            // Reset phase timer
            phaseStartTime = Time.time;

            // Notify systems of state change
            OnPhaseChanged?.Invoke(previousPhase, currentPhase);
            eventSystem?.Broadcast(new StateChangedEvent(previousPhase, currentPhase));

            // Coordination hook
            ExecuteCoordinationHook($"State transition: {previousPhase} -> {currentPhase}");

            if (enableDebugLogging)
            {
                Debug.Log($"State Machine: Transitioned from {previousPhase} to {currentPhase}");
            }
        }

        private void EnterPhase(GamePhase phase)
        {
            OnPhaseEntered?.Invoke(phase);

            switch (phase)
            {
                case GamePhase.Lobby:
                    InitializeLobby();
                    break;

                case GamePhase.Matchmaking:
                    StartMatchmaking();
                    break;

                case GamePhase.Loading:
                    BeginAssetLoading();
                    break;

                case GamePhase.Warmup:
                    InitializeMatch();
                    SpawnPlayers();
                    break;

                case GamePhase.BattleRoyale:
                    StartBattleRoyale();
                    InitializePlayArea();
                    SpawnInitialPowerUps();
                    break;

                case GamePhase.SuddenDeath:
                    AcceleratePlayAreaShrinking();
                    IncreaseAsteroidDensity();
                    break;

                case GamePhase.MatchEnd:
                    DisablePlayerInput();
                    BeginEndSequence();
                    break;

                case GamePhase.Results:
                    CalculateScores();
                    DisplayResults();
                    break;

                case GamePhase.Cleanup:
                    CleanupMatch();
                    PrepareForNextGame();
                    break;
            }
        }

        private void ExitPhase(GamePhase phase)
        {
            OnPhaseExited?.Invoke(phase);

            // Phase-specific cleanup
            switch (phase)
            {
                case GamePhase.BattleRoyale:
                    // Save battle statistics
                    break;

                case GamePhase.Results:
                    // Clear result displays
                    break;
            }
        }

        private void CheckPhaseTransitions()
        {
            // Automatic transition conditions based on current phase
            float phaseTime = GetPhaseTime();

            if (phaseData.ContainsKey(currentPhase))
            {
                PhaseData data = phaseData[currentPhase];
                if (data.maxDuration > 0 && phaseTime > data.maxDuration)
                {
                    // Force transition due to timeout
                    GamePhase nextPhase = GetNextPhaseOnTimeout(currentPhase);
                    if (nextPhase != currentPhase)
                    {
                        QueueTransition(nextPhase);
                    }
                }
            }
        }

        private GamePhase GetNextPhaseOnTimeout(GamePhase currentPhase)
        {
            switch (currentPhase)
            {
                case GamePhase.Lobby: return GamePhase.Cleanup;
                case GamePhase.Matchmaking: return GamePhase.Lobby;
                case GamePhase.Loading: return GamePhase.Lobby;
                case GamePhase.Warmup: return GamePhase.BattleRoyale;
                case GamePhase.BattleRoyale: return GamePhase.SuddenDeath;
                case GamePhase.SuddenDeath: return GamePhase.MatchEnd;
                case GamePhase.MatchEnd: return GamePhase.Results;
                case GamePhase.Results: return GamePhase.Cleanup;
                case GamePhase.Cleanup: return GamePhase.Lobby;
                default: return currentPhase;
            }
        }

        // Public interface
        public void QueueTransition(GamePhase targetPhase)
        {
            transitionQueue.Enqueue(new StateTransition { targetPhase = targetPhase });
        }

        public GamePhase GetCurrentPhase() => currentPhase;
        public GamePhase GetPreviousPhase() => previousPhase;
        public float GetPhaseTime() => Time.time - phaseStartTime;

        // Helper methods
        private bool AllPlayersReady()
        {
            return playerManager?.AllPlayersReady() ?? false;
        }

        private int GetPlayerCount()
        {
            return playerManager?.GetPlayerCount() ?? 0;
        }

        private void CheckPlayerEliminations()
        {
            playerManager?.CheckEliminations();
        }

        // Phase implementation methods (to be implemented based on specific game needs)
        private void InitializeLobby() { }
        private void StartMatchmaking() { }
        private void BeginAssetLoading() { }
        private void InitializeMatch() { }
        private void SpawnPlayers() { }
        private void StartBattleRoyale() { }
        private void InitializePlayArea() { }
        private void SpawnInitialPowerUps() { }
        private void AcceleratePlayAreaShrinking() { }
        private void IncreaseAsteroidDensity() { }
        private void DisablePlayerInput() { }
        private void BeginEndSequence() { }
        private void CalculateScores() { }
        private void DisplayResults() { }
        private void CleanupMatch() { }
        private void PrepareForNextGame() { }

        // Coordination hooks
        private void ExecuteCoordinationHook(string message)
        {
            Debug.Log($"StateMachine: {message}");
        }

        private void ExecuteCoordinationMemoryHook(string memoryKey)
        {
            Debug.Log($"StateMachine: Storing data in memory key: {memoryKey}");
        }
    }

    // Data structures
    [Serializable]
    public enum GamePhase
    {
        Initializing,
        Lobby,
        Matchmaking,
        Loading,
        Warmup,
        BattleRoyale,
        SuddenDeath,
        MatchEnd,
        Results,
        Cleanup
    }

    [Serializable]
    public class PhaseData
    {
        public float maxDuration;
        public Dictionary<string, object> customData = new Dictionary<string, object>();
    }

    public struct StateTransition
    {
        public GamePhase targetPhase;
    }

    public class StateChangedEvent
    {
        public GamePhase previousPhase;
        public GamePhase currentPhase;

        public StateChangedEvent(GamePhase previous, GamePhase current)
        {
            previousPhase = previous;
            currentPhase = current;
        }
    }

    // System interfaces (to be implemented by actual systems)
    public interface IPlayerManager
    {
        void ProcessConnections();
        bool AllPlayersReady();
        int GetPlayerCount();
        int GetAlivePlayerCount();
        void CheckEliminations();
    }

    public interface ILobbyUI { void Update(float deltaTime); }
    public interface IPlayAreaManager { void Update(float deltaTime); }
    public interface IPowerUpSpawner { void Update(float deltaTime); }
    public interface IAsteroidField { void Update(float deltaTime); }
    public interface IEventSystem { void Broadcast(object eventData); }
}