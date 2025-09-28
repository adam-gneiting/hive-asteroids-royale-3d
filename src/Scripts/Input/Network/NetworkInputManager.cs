using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Input.Network
{
    /// <summary>
    /// Network input manager for multiplayer synchronization with lag compensation
    /// </summary>
    public class NetworkInputManager : MonoBehaviour
    {
        [Header("Network Settings")]
        [SerializeField] private float sendRate = 20f; // packets per second
        [SerializeField] private int bufferSize = 30; // frames
        [SerializeField] private int maxRollbackFrames = 8;
        [SerializeField] private float predictionAccuracyThreshold = 0.7f;

        [Header("Lag Compensation")]
        [SerializeField] private float maxCompensationTime = 200f; // milliseconds
        [SerializeField] private bool enablePrediction = true;
        [SerializeField] private bool enableRollback = true;

        // Input buffering
        private RingBuffer<NetworkInputFrame> inputBuffer;
        private Queue<NetworkInputPacket> sendQueue;
        private int lastSentFrameId = 0;
        private float lastSendTime = 0f;

        // Prediction and rollback
        private InputPredictor inputPredictor;
        private Dictionary<int, GameState> rollbackFrames;
        private RingBuffer<PredictionFrame> predictionHistory;

        // Validation and security
        private InputValidator inputValidator;
        private Dictionary<int, float> playerTrustScores;
        private Dictionary<int, float> playerLatencies;

        // Interpolation
        private InputInterpolator inputInterpolator;
        private float interpolationDelay = 50f; // milliseconds

        // Events
        public event System.Action<NetworkInputPacket> OnInputPacketReady;
        public event System.Action<int, PlayerInput> OnInputValidated;
        public event System.Action<int> OnMispredictionDetected;

        private void Awake()
        {
            InitializeComponents();
        }

        /// <summary>
        /// Initialize network input components
        /// </summary>
        private void InitializeComponents()
        {
            inputBuffer = new RingBuffer<NetworkInputFrame>(bufferSize);
            sendQueue = new Queue<NetworkInputPacket>();
            rollbackFrames = new Dictionary<int, GameState>();
            predictionHistory = new RingBuffer<PredictionFrame>(bufferSize);
            playerTrustScores = new Dictionary<int, float>();
            playerLatencies = new Dictionary<int, float>();

            inputPredictor = new InputPredictor(predictionHistory, rollbackFrames, maxRollbackFrames);
            inputValidator = new InputValidator();
            inputInterpolator = new InputInterpolator(interpolationDelay);

            // Initialize default trust scores
            for (int i = 0; i < 8; i++) // Support up to 8 players
            {
                playerTrustScores[i] = 1.0f;
                playerLatencies[i] = 50f; // Default 50ms latency
            }
        }

        /// <summary>
        /// Buffer local input for network transmission
        /// </summary>
        public void BufferLocalInput(PlayerInput localInput)
        {
            var currentFrameId = Time.frameCount;
            var frame = GetOrCreateFrame(currentFrameId);

            // Validate input before buffering
            var validation = inputValidator.ValidatePlayerInput(localInput);
            if (!validation.isValid)
            {
                Debug.LogWarning($"Invalid input detected from player {localInput.playerId}: {string.Join(", ", validation.violations)}");

                // Sanitize input
                localInput = inputValidator.SanitizeInput(localInput);
            }

            // Add to frame
            frame.playerInputs[localInput.playerId] = localInput;
            frame.checksum = CalculateChecksum(frame);

            // Add to buffer
            inputBuffer.Push(frame);

            // Check if we should send
            if (ShouldSendInput())
            {
                SendBufferedInputs();
            }
        }

        /// <summary>
        /// Process received network input from remote players
        /// </summary>
        public void ProcessNetworkInput(NetworkInputPacket packet)
        {
            foreach (var frame in packet.frames)
            {
                foreach (var playerInput in frame.playerInputs.Values)
                {
                    // Validate received input
                    var validation = inputValidator.ValidatePlayerInput(playerInput);
                    UpdatePlayerTrustScore(playerInput.playerId, validation);

                    if (validation.isValid)
                    {
                        // Apply lag compensation
                        var compensatedInput = ApplyLagCompensation(playerInput);

                        // Check prediction accuracy if we had one
                        if (enablePrediction)
                        {
                            ValidatePrediction(frame.frameId, compensatedInput);
                        }

                        // Store validated input
                        OnInputValidated?.Invoke(playerInput.playerId, compensatedInput);
                    }
                    else
                    {
                        Debug.LogWarning($"Rejected invalid network input from player {playerInput.playerId}");
                    }
                }
            }
        }

        /// <summary>
        /// Predict player input for responsive controls
        /// </summary>
        public PlayerInput PredictPlayerInput(int playerId, int targetFrame)
        {
            if (!enablePrediction)
            {
                return GetLastKnownInput(playerId);
            }

            return inputPredictor.PredictPlayerInput(playerId, targetFrame);
        }

        /// <summary>
        /// Apply lag compensation to input
        /// </summary>
        private PlayerInput ApplyLagCompensation(PlayerInput input)
        {
            var playerLatency = GetPlayerLatency(input.playerId);

            if (playerLatency <= 0 || playerLatency > maxCompensationTime)
            {
                return input; // No compensation needed or latency too high
            }

            // Calculate compensation time
            var compensationTime = Mathf.Min(playerLatency, maxCompensationTime);

            // Rewind to when player actually performed input
            var targetTime = input.timestamp - compensationTime;
            var rewindFrame = FindFrameAtTime(targetTime);

            if (rewindFrame != null)
            {
                // Apply input at rewound state
                return ApplyInputAtFrame(input, rewindFrame);
            }

            return input;
        }

        /// <summary>
        /// Validate prediction accuracy
        /// </summary>
        private void ValidatePrediction(int frameId, PlayerInput actualInput)
        {
            var prediction = inputPredictor.GetPrediction(frameId);

            if (prediction != null)
            {
                var accuracy = CalculatePredictionAccuracy(prediction, actualInput);

                var predictionFrame = new PredictionFrame
                {
                    frameId = frameId,
                    predictedInput = prediction,
                    actualInput = actualInput,
                    predictionAccuracy = accuracy
                };

                predictionHistory.Push(predictionFrame);

                // Trigger rollback if prediction was significantly wrong
                if (accuracy < predictionAccuracyThreshold)
                {
                    OnMispredictionDetected?.Invoke(frameId);

                    if (enableRollback)
                    {
                        TriggerRollback(frameId);
                    }
                }
            }
        }

        /// <summary>
        /// Trigger rollback to correct misprediction
        /// </summary>
        private void TriggerRollback(int frameId)
        {
            if (rollbackFrames.ContainsKey(frameId))
            {
                var correctedState = rollbackFrames[frameId];

                // Re-simulate from correction point
                ResimulateFromFrame(frameId, correctedState);

                Debug.Log($"Rollback triggered for frame {frameId}");
            }
        }

        /// <summary>
        /// Re-simulate game state from a specific frame
        /// </summary>
        private void ResimulateFromFrame(int startFrameId, GameState correctedState)
        {
            var currentState = correctedState;

            // Re-run simulation from correction point to present
            for (int frameId = startFrameId + 1; frameId <= Time.frameCount; frameId++)
            {
                var frameInputs = GetInputsForFrame(frameId);
                if (frameInputs != null)
                {
                    currentState = SimulateFrame(currentState, frameInputs);
                }
            }

            // Apply corrected state (would interface with game systems)
            // SetGameState(currentState);
        }

        /// <summary>
        /// Check if we should send input packet
        /// </summary>
        private bool ShouldSendInput()
        {
            var timeSinceLastSend = Time.time - lastSendTime;
            var sendInterval = 1f / sendRate;

            return timeSinceLastSend >= sendInterval;
        }

        /// <summary>
        /// Send buffered inputs over network
        /// </summary>
        private void SendBufferedInputs()
        {
            var framesToSend = new List<NetworkInputFrame>();

            // Collect frames to send
            for (int frameId = lastSentFrameId + 1; frameId <= Time.frameCount; frameId++)
            {
                var frame = GetFrame(frameId);
                if (frame != null)
                {
                    framesToSend.Add(frame);
                }
            }

            if (framesToSend.Count > 0)
            {
                // Create network packet
                var packet = new NetworkInputPacket
                {
                    frames = framesToSend,
                    timestamp = GetNetworkTime(),
                    reliability = PacketReliability.ReliableSequenced
                };

                // Queue for sending
                sendQueue.Enqueue(packet);
                OnInputPacketReady?.Invoke(packet);

                lastSentFrameId = Time.frameCount;
                lastSendTime = Time.time;
            }
        }

        /// <summary>
        /// Get interpolated input for smooth movement
        /// </summary>
        public PlayerInput GetInterpolatedInput(int playerId, float targetTime)
        {
            return inputInterpolator.InterpolatePlayerInput(playerId, (long)(targetTime * 1000));
        }

        /// <summary>
        /// Update player latency measurement
        /// </summary>
        public void UpdatePlayerLatency(int playerId, float latency)
        {
            playerLatencies[playerId] = latency;

            // Adjust interpolation delay based on network conditions
            var maxLatency = playerLatencies.Values.Max();
            var jitter = CalculateJitter(playerId);

            if (jitter > 20f)
            {
                interpolationDelay = maxLatency + (jitter * 2f);
            }
            else
            {
                interpolationDelay = maxLatency + 30f;
            }

            interpolationDelay = Mathf.Clamp(interpolationDelay, 20f, 150f);
        }

        /// <summary>
        /// Calculate prediction accuracy between inputs
        /// </summary>
        private float CalculatePredictionAccuracy(PlayerInput predicted, PlayerInput actual)
        {
            var joystickError = Vector2.Distance(predicted.data.joystickVector, actual.data.joystickVector);
            var buttonError = CountDifferentBits(predicted.data.buttonStates, actual.data.buttonStates);

            var joystickAccuracy = 1f - Mathf.Clamp01(joystickError / 2f);
            var buttonAccuracy = 1f - (buttonError / 8f); // Assuming 8 buttons

            return (joystickAccuracy + buttonAccuracy) / 2f;
        }

        /// <summary>
        /// Count different bits between button states
        /// </summary>
        private int CountDifferentBits(uint state1, uint state2)
        {
            uint xor = state1 ^ state2;
            int count = 0;

            while (xor != 0)
            {
                count += (int)(xor & 1);
                xor >>= 1;
            }

            return count;
        }

        /// <summary>
        /// Update player trust score based on validation results
        /// </summary>
        private void UpdatePlayerTrustScore(int playerId, ValidationResult result)
        {
            if (!playerTrustScores.ContainsKey(playerId))
            {
                playerTrustScores[playerId] = 1.0f;
            }

            var currentScore = playerTrustScores[playerId];

            if (result.isValid)
            {
                // Slowly increase trust for valid inputs
                currentScore = Mathf.Min(1.0f, currentScore + 0.001f);
            }
            else
            {
                // Decrease trust more quickly for invalid inputs
                var severityFactor = result.violations.Count * 0.1f;
                currentScore = Mathf.Max(0.0f, currentScore - severityFactor);
            }

            playerTrustScores[playerId] = currentScore;

            // Take action if trust score drops too low
            if (currentScore < 0.3f)
            {
                Debug.LogWarning($"Player {playerId} trust score critically low: {currentScore}");
                // Could trigger additional validation or reporting
            }
        }

        // Helper methods
        private NetworkInputFrame GetOrCreateFrame(int frameId)
        {
            var frame = inputBuffer.FirstOrDefault(f => f.frameId == frameId);
            if (frame == null)
            {
                frame = new NetworkInputFrame
                {
                    frameId = frameId,
                    timestamp = GetNetworkTime(),
                    playerInputs = new Dictionary<int, PlayerInput>()
                };
            }
            return frame;
        }

        private NetworkInputFrame GetFrame(int frameId)
        {
            return inputBuffer.FirstOrDefault(f => f.frameId == frameId);
        }

        private long GetNetworkTime()
        {
            return (long)(Time.realtimeSinceStartup * 1000); // Convert to milliseconds
        }

        private int CalculateChecksum(NetworkInputFrame frame)
        {
            // Simple checksum calculation
            int checksum = frame.frameId;
            foreach (var input in frame.playerInputs.Values)
            {
                checksum ^= input.GetHashCode();
            }
            return checksum;
        }

        private float GetPlayerLatency(int playerId)
        {
            return playerLatencies.ContainsKey(playerId) ? playerLatencies[playerId] : 50f;
        }

        private float CalculateJitter(int playerId)
        {
            // Calculate network jitter for player (simplified)
            return UnityEngine.Random.Range(5f, 25f); // Placeholder
        }

        private PlayerInput GetLastKnownInput(int playerId)
        {
            // Get most recent input for player
            for (int i = inputBuffer.Count - 1; i >= 0; i--)
            {
                var frame = inputBuffer[i];
                if (frame.playerInputs.ContainsKey(playerId))
                {
                    return frame.playerInputs[playerId];
                }
            }

            return CreateDefaultInput(playerId);
        }

        private PlayerInput CreateDefaultInput(int playerId)
        {
            return new PlayerInput
            {
                playerId = playerId,
                inputType = InputType.Joystick,
                data = new InputData
                {
                    joystickVector = Vector2.zero,
                    buttonStates = 0,
                    position = Vector2.zero
                },
                sequenceNumber = 0,
                timestamp = GetNetworkTime()
            };
        }

        private NetworkInputFrame FindFrameAtTime(long targetTime)
        {
            return inputBuffer.FirstOrDefault(f => Mathf.Abs(f.timestamp - targetTime) < 16); // 16ms tolerance
        }

        private PlayerInput ApplyInputAtFrame(PlayerInput input, NetworkInputFrame frame)
        {
            // Apply input compensation based on frame state
            return input; // Simplified for now
        }

        private Dictionary<int, PlayerInput> GetInputsForFrame(int frameId)
        {
            var frame = GetFrame(frameId);
            return frame?.playerInputs;
        }

        private GameState SimulateFrame(GameState state, Dictionary<int, PlayerInput> inputs)
        {
            // Simulate one frame of game logic with given inputs
            // This would interface with the game's simulation systems
            return state; // Placeholder
        }

        // Public API
        public void SetSendRate(float rate)
        {
            sendRate = Mathf.Clamp(rate, 10f, 60f);
        }

        public void EnableFeature(NetworkFeature feature, bool enabled)
        {
            switch (feature)
            {
                case NetworkFeature.Prediction:
                    enablePrediction = enabled;
                    break;
                case NetworkFeature.Rollback:
                    enableRollback = enabled;
                    break;
            }
        }

        public float GetPlayerTrustScore(int playerId)
        {
            return playerTrustScores.ContainsKey(playerId) ? playerTrustScores[playerId] : 1.0f;
        }

        public NetworkStats GetNetworkStats()
        {
            return new NetworkStats
            {
                averageLatency = playerLatencies.Values.Average(),
                packetsSent = lastSentFrameId,
                predictionAccuracy = predictionHistory.Count > 0 ?
                    predictionHistory.Average(p => p.predictionAccuracy) : 1.0f,
                rollbacksTriggered = 0 // Would track actual rollbacks
            };
        }
    }

    // Supporting classes
    public enum NetworkFeature
    {
        Prediction, Rollback, Interpolation, Validation
    }

    public enum PacketReliability
    {
        Unreliable, Reliable, ReliableSequenced
    }

    public enum InputType
    {
        Joystick, Button, Gesture, Touch, Controller, Hybrid
    }

    [System.Serializable]
    public class NetworkInputPacket
    {
        public List<NetworkInputFrame> frames;
        public long timestamp;
        public PacketReliability reliability;
    }

    [System.Serializable]
    public class NetworkInputFrame
    {
        public int frameId;
        public long timestamp;
        public Dictionary<int, PlayerInput> playerInputs;
        public int checksum;
    }

    [System.Serializable]
    public class PlayerInput
    {
        public int playerId;
        public InputType inputType;
        public InputData data;
        public int sequenceNumber;
        public long timestamp;

        public override int GetHashCode()
        {
            return playerId ^ inputType.GetHashCode() ^ data.GetHashCode() ^ sequenceNumber;
        }
    }

    [System.Serializable]
    public class InputData
    {
        public Vector2 joystickVector;
        public uint buttonStates;
        public Vector2 position;

        // Controller-specific fields
        public Vector2 leftStick;
        public Vector2 rightStick;
        public float leftTrigger;
        public float rightTrigger;
        public uint controllerButtonStates;
        public InputType sourceInputType; // Touch, Controller, or Hybrid
        public string controllerId;
        public bool isControllerInput;

        public override int GetHashCode()
        {
            var hash = joystickVector.GetHashCode() ^ buttonStates.GetHashCode() ^ position.GetHashCode();
            hash ^= leftStick.GetHashCode() ^ rightStick.GetHashCode();
            hash ^= leftTrigger.GetHashCode() ^ rightTrigger.GetHashCode();
            hash ^= controllerButtonStates.GetHashCode() ^ (controllerId?.GetHashCode() ?? 0);
            return hash;
        }
    }

    [System.Serializable]
    public class ValidationResult
    {
        public bool isValid;
        public List<ValidationViolation> violations;
        public float trustScore;
    }

    public enum ValidationViolation
    {
        ExcessiveMagnitude, ImpossiblePrecision, UnnaturalMovement, ExcessiveFrequency,
        InvalidControllerInput, SuspiciousDualInput, InconsistentInputSource
    }

    [System.Serializable]
    public class PredictionFrame
    {
        public int frameId;
        public PlayerInput predictedInput;
        public PlayerInput actualInput;
        public float predictionAccuracy;
    }

    [System.Serializable]
    public class GameState
    {
        // Game state data would go here
        public Dictionary<int, Vector3> playerPositions;
        public Dictionary<int, Quaternion> playerRotations;
        public float timestamp;
    }

    [System.Serializable]
    public class NetworkStats
    {
        public float averageLatency;
        public int packetsSent;
        public float predictionAccuracy;
        public int rollbacksTriggered;
    }

    /// <summary>
    /// Generic ring buffer implementation
    /// </summary>
    public class RingBuffer<T> : IEnumerable<T>
    {
        private T[] buffer;
        private int head = 0;
        private int tail = 0;
        private int size = 0;
        private int capacity;

        public int Count => size;
        public int Capacity => capacity;

        public RingBuffer(int capacity)
        {
            this.capacity = capacity;
            this.buffer = new T[capacity];
        }

        public void Push(T item)
        {
            buffer[head] = item;
            head = (head + 1) % capacity;

            if (size < capacity)
            {
                size++;
            }
            else
            {
                tail = (tail + 1) % capacity;
            }
        }

        public T this[int index]
        {
            get
            {
                if (index >= size) throw new IndexOutOfRangeException();
                return buffer[(tail + index) % capacity];
            }
        }

        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < size; i++)
            {
                yield return this[i];
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}