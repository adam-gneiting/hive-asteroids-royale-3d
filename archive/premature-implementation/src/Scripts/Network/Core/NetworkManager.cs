using System;
using System.Collections.Generic;
using UnityEngine;
using System.Net;
using System.Threading.Tasks;

namespace HiveAsteroids.Network.Core
{
    /// <summary>
    /// Central network manager responsible for coordinating all networking systems
    /// Handles protocol selection, connection management, and service coordination
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        [Header("Network Configuration")]
        public NetworkConfig config;

        [Header("Service References")]
        public GameProtocolHandler gameProtocol;
        public ReliableProtocolHandler reliableProtocol;
        public MatchmakingService matchmaking;
        public MobileNetworkOptimizer mobileOptimizer;

        // Core networking components
        private NetworkMetrics metrics;
        private SecurityManager security;
        private ConnectionManager connectionManager;
        private MessagePriorityQueue messageQueue;

        // State management
        private NetworkState currentState = NetworkState.Disconnected;
        private ClientPrediction clientPrediction;
        private LagCompensation lagCompensation;
        private DeltaCompression deltaCompression;

        // Events
        public event Action<NetworkState> OnNetworkStateChanged;
        public event Action<float> OnLatencyUpdated;
        public event Action<NetworkMetrics> OnMetricsUpdated;

        public static NetworkManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeNetworking();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeNetworking()
        {
            // Load configuration
            config = NetworkConfig.Load();

            // Initialize core systems
            metrics = new NetworkMetrics();
            security = new SecurityManager(config.SecuritySettings);
            connectionManager = new ConnectionManager(config);
            messageQueue = new MessagePriorityQueue();

            // Initialize game systems
            clientPrediction = new ClientPrediction();
            lagCompensation = new LagCompensation();
            deltaCompression = new DeltaCompression();

            // Initialize mobile optimizations
            if (Application.isMobilePlatform)
            {
                mobileOptimizer.Initialize(config.MobileSettings);
            }

            Debug.Log("[NetworkManager] Networking systems initialized");
        }

        public async Task<bool> ConnectToServer(string endpoint)
        {
            try
            {
                SetNetworkState(NetworkState.Connecting);

                // Establish secure connection
                var connectionResult = await connectionManager.ConnectAsync(endpoint);
                if (!connectionResult.Success)
                {
                    SetNetworkState(NetworkState.ConnectionFailed);
                    return false;
                }

                // Initialize protocols
                await gameProtocol.InitializeAsync(connectionResult.GameSocket);
                await reliableProtocol.InitializeAsync(connectionResult.ReliableSocket);

                // Start network services
                StartNetworkServices();

                SetNetworkState(NetworkState.Connected);
                Debug.Log($"[NetworkManager] Connected to server: {endpoint}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NetworkManager] Connection failed: {ex.Message}");
                SetNetworkState(NetworkState.ConnectionFailed);
                return false;
            }
        }

        public void Disconnect()
        {
            if (currentState == NetworkState.Disconnected)
                return;

            SetNetworkState(NetworkState.Disconnecting);

            // Stop network services
            StopNetworkServices();

            // Close connections
            gameProtocol?.Shutdown();
            reliableProtocol?.Shutdown();
            connectionManager?.Disconnect();

            SetNetworkState(NetworkState.Disconnected);
            Debug.Log("[NetworkManager] Disconnected from server");
        }

        private void StartNetworkServices()
        {
            // Start message processing
            messageQueue.StartProcessing();

            // Start metrics collection
            metrics.StartCollection();

            // Start prediction systems
            clientPrediction.StartPrediction();
            lagCompensation.StartCompensation();

            // Start mobile optimizations if applicable
            if (Application.isMobilePlatform)
            {
                mobileOptimizer.StartOptimizations();
            }
        }

        private void StopNetworkServices()
        {
            messageQueue?.StopProcessing();
            metrics?.StopCollection();
            clientPrediction?.StopPrediction();
            lagCompensation?.StopCompensation();
            mobileOptimizer?.StopOptimizations();
        }

        public void SendGameMessage(GameMessage message)
        {
            if (currentState != NetworkState.Connected)
                return;

            // Apply client-side prediction
            clientPrediction.ProcessMessage(message);

            // Compress and queue message
            var compressedMessage = deltaCompression.CompressMessage(message);
            messageQueue.EnqueueMessage(compressedMessage, MessagePriority.Game);
        }

        public void SendReliableMessage(ReliableMessage message)
        {
            if (currentState != NetworkState.Connected)
                return;

            messageQueue.EnqueueMessage(message, MessagePriority.Reliable);
        }

        private void Update()
        {
            if (currentState != NetworkState.Connected)
                return;

            // Update network systems
            metrics.Update();
            clientPrediction.Update();
            lagCompensation.Update();

            // Update mobile optimizations
            if (Application.isMobilePlatform)
            {
                mobileOptimizer.Update();
            }

            // Broadcast metrics updates
            OnMetricsUpdated?.Invoke(metrics);
            OnLatencyUpdated?.Invoke(metrics.AverageLatency);
        }

        private void SetNetworkState(NetworkState newState)
        {
            if (currentState != newState)
            {
                var previousState = currentState;
                currentState = newState;

                Debug.Log($"[NetworkManager] State changed: {previousState} -> {newState}");
                OnNetworkStateChanged?.Invoke(newState);
            }
        }

        public NetworkDiagnostics GetDiagnostics()
        {
            return new NetworkDiagnostics
            {
                State = currentState,
                Metrics = metrics.GetSnapshot(),
                ConnectionQuality = mobileOptimizer?.GetConnectionQuality() ?? ConnectionQuality.Good,
                PredictionAccuracy = clientPrediction.GetAccuracy(),
                CompensationDelay = lagCompensation.GetAverageDelay()
            };
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (Application.isMobilePlatform)
            {
                mobileOptimizer?.HandleApplicationPause(pauseStatus);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (Application.isMobilePlatform)
            {
                mobileOptimizer?.HandleApplicationFocus(hasFocus);
            }
        }

        private void OnDestroy()
        {
            Disconnect();
        }
    }

    public enum NetworkState
    {
        Disconnected,
        Connecting,
        Connected,
        Disconnecting,
        ConnectionFailed,
        Reconnecting
    }

    public enum MessagePriority
    {
        Critical = 0,   // Player actions, collisions
        Game = 1,       // Game state updates
        Reliable = 2,   // Chat, UI updates
        Background = 3  // Analytics, telemetry
    }

    public enum ConnectionQuality
    {
        Excellent,  // < 30ms latency, < 1% loss
        Good,       // < 60ms latency, < 3% loss
        Fair,       // < 100ms latency, < 5% loss
        Poor        // > 100ms latency, > 5% loss
    }

    [Serializable]
    public class NetworkDiagnostics
    {
        public NetworkState State;
        public NetworkMetricsSnapshot Metrics;
        public ConnectionQuality ConnectionQuality;
        public float PredictionAccuracy;
        public float CompensationDelay;
    }
}