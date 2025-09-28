using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Network.Algorithms
{
    /// <summary>
    /// Client-side prediction protocol implementation with rollback support
    /// Based on the pseudocode algorithms in docs/Pseudocode/Networking/01_ClientServerPrediction.md
    /// </summary>
    public class ClientPredictionProtocol : MonoBehaviour
    {
        #region Constants
        private const int MAX_PREDICTION_FRAMES = 10;
        private const int ROLLBACK_BUFFER_SIZE = 60; // 1 second at 60fps
        private const float PREDICTION_CONFIDENCE_THRESHOLD = 0.85f;
        private const float POSITION_TOLERANCE = 0.5f; // meters
        private const float VELOCITY_TOLERANCE = 2.0f; // m/s
        private const float ANGULAR_TOLERANCE = 0.1f; // radians
        private const float MAX_CORRECTION_DISTANCE = 10.0f; // meters
        #endregion

        #region Data Structures
        [Serializable]
        public class PredictionFrame
        {
            public int frameNumber;
            public InputState input;
            public GameState predictedState;
            public float confidence;
            public long timestamp;
        }

        [Serializable]
        public class InputState
        {
            public Vector3 position;
            public Vector3 velocity;
            public Quaternion rotation;
            public long timestamp;
            public uint actionFlags;
        }

        [Serializable]
        public class GameState
        {
            public Vector3 position;
            public Vector3 velocity;
            public Quaternion rotation;
            public float health;
            public float shield;
            public int weaponState;
        }

        [Serializable]
        public class AuthoritativeState
        {
            public GameState gameState;
            public long timestamp;
            public float confidence;
        }

        [Serializable]
        public class ReconciliationResult
        {
            public GameState reconciledState;
            public bool rollbackRequired;
            public float correctionFactor;
        }
        #endregion

        #region Private Fields
        private readonly Queue<PredictionFrame> rollbackBuffer = new Queue<PredictionFrame>();
        private readonly NetworkMetrics networkMetrics = new NetworkMetrics();
        private GameState currentState;
        private int currentFrame;
        #endregion

        #region Network Metrics
        [Serializable]
        public class NetworkMetrics
        {
            public float averageLatency = 50f;
            public float packetLossRate = 0.01f;
            public float jitter = 10f;
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Performs client-side prediction with rollback support
        /// </summary>
        public GameState ClientPrediction(InputState localInput, long serverTime)
        {
            currentFrame = GetCurrentFrame();

            // Store current input for potential rollback
            var predictionFrame = new PredictionFrame
            {
                frameNumber = currentFrame,
                input = localInput,
                timestamp = GetCurrentTime()
            };

            // Apply input to current state
            var predictedState = ApplyInputToState(GetCurrentState(), localInput);

            // Calculate prediction confidence based on network conditions
            var confidence = CalculatePredictionConfidence(
                networkMetrics.averageLatency,
                networkMetrics.packetLossRate
            );

            predictionFrame.predictedState = predictedState;
            predictionFrame.confidence = confidence;

            // Store in rollback buffer
            rollbackBuffer.Enqueue(predictionFrame);

            // Clean old frames beyond buffer size
            while (rollbackBuffer.Count > ROLLBACK_BUFFER_SIZE)
            {
                rollbackBuffer.Dequeue();
            }

            return predictedState;
        }

        /// <summary>
        /// Reconciles client prediction with authoritative server state
        /// </summary>
        public ReconciliationResult ServerReconciliation(
            AuthoritativeState serverState,
            List<PredictionFrame> clientPredictions)
        {
            var result = new ReconciliationResult
            {
                rollbackRequired = false,
                reconciledState = serverState.gameState
            };

            // Find the prediction frame that matches server timestamp
            var matchingFrame = FindFrameByTimestamp(clientPredictions, serverState.timestamp);

            if (matchingFrame == null)
            {
                // No matching frame, use server state as-is
                result.rollbackRequired = true;
                return result;
            }

            // Compare predicted state with server state
            var positionDelta = Vector3.Distance(
                matchingFrame.predictedState.position,
                serverState.gameState.position
            );

            var velocityDelta = Vector3.Distance(
                matchingFrame.predictedState.velocity,
                serverState.gameState.velocity
            );

            var angularDelta = Quaternion.Angle(
                matchingFrame.predictedState.rotation,
                serverState.gameState.rotation
            ) * Mathf.Deg2Rad;

            // Check if discrepancies exceed tolerance
            if (positionDelta > POSITION_TOLERANCE ||
                velocityDelta > VELOCITY_TOLERANCE ||
                angularDelta > ANGULAR_TOLERANCE)
            {
                // Determine if correction is reasonable
                if (positionDelta > MAX_CORRECTION_DISTANCE)
                {
                    // Teleport to server position (major desync)
                    result.reconciledState.position = serverState.gameState.position;
                    result.reconciledState.velocity = serverState.gameState.velocity;
                    result.reconciledState.rotation = serverState.gameState.rotation;
                    result.rollbackRequired = true;
                }
                else
                {
                    // Smooth correction using interpolation
                    var correctionFactor = CalculateCorrectionFactor(positionDelta, velocityDelta);

                    result.reconciledState.position = Vector3.Lerp(
                        matchingFrame.predictedState.position,
                        serverState.gameState.position,
                        correctionFactor
                    );

                    result.reconciledState.velocity = Vector3.Lerp(
                        matchingFrame.predictedState.velocity,
                        serverState.gameState.velocity,
                        correctionFactor
                    );

                    result.reconciledState.rotation = Quaternion.Slerp(
                        matchingFrame.predictedState.rotation,
                        serverState.gameState.rotation,
                        correctionFactor
                    );

                    result.rollbackRequired = correctionFactor > 0.3f;
                    result.correctionFactor = correctionFactor;
                }
            }

            return result;
        }

        /// <summary>
        /// Performs smooth state interpolation between game states
        /// </summary>
        public GameState SmoothStateInterpolation(
            GameState previousState,
            GameState targetState,
            float interpolationFactor)
        {
            const float POSITION_SMOOTHING = 0.15f;
            const float ROTATION_SMOOTHING = 0.2f;
            const float VELOCITY_SMOOTHING = 0.1f;
            const float ACCELERATION_LIMIT = 50.0f; // m/s²

            var interpolatedState = new GameState();

            // Smooth position interpolation with acceleration limiting
            var positionDelta = targetState.position - previousState.position;
            var maxPositionChange = ACCELERATION_LIMIT * Time.fixedDeltaTime * Time.fixedDeltaTime;

            if (positionDelta.magnitude > maxPositionChange)
            {
                // Limit sudden position changes
                var normalizedDelta = positionDelta.normalized;
                positionDelta = normalizedDelta * maxPositionChange;
            }

            interpolatedState.position = previousState.position + (positionDelta * POSITION_SMOOTHING);

            // Smooth velocity interpolation
            var velocityDelta = targetState.velocity - previousState.velocity;
            interpolatedState.velocity = previousState.velocity + (velocityDelta * VELOCITY_SMOOTHING);

            // Smooth rotation using quaternion slerp
            interpolatedState.rotation = Quaternion.Slerp(
                previousState.rotation,
                targetState.rotation,
                ROTATION_SMOOTHING
            );

            // Copy discrete state values
            interpolatedState.health = targetState.health;
            interpolatedState.shield = targetState.shield;
            interpolatedState.weaponState = targetState.weaponState;

            return interpolatedState;
        }
        #endregion

        #region Private Helper Methods
        private float CalculatePredictionConfidence(float latency, float packetLoss)
        {
            // Base confidence starts high
            var baseConfidence = 1.0f;

            // Reduce confidence based on latency (exponential decay)
            var latencyPenalty = 1.0f - (latency / 1000.0f) * 2.0f;
            latencyPenalty = Mathf.Max(latencyPenalty, 0.1f);

            // Reduce confidence based on packet loss
            var packetLossPenalty = 1.0f - (packetLoss * 3.0f);
            packetLossPenalty = Mathf.Max(packetLossPenalty, 0.1f);

            var confidence = baseConfidence * latencyPenalty * packetLossPenalty;
            return Mathf.Clamp(confidence, 0.1f, 1.0f);
        }

        private float CalculateCorrectionFactor(float positionDelta, float velocityDelta)
        {
            // Higher deltas require stronger corrections
            var positionFactor = Mathf.Min(positionDelta / POSITION_TOLERANCE, 1.0f);
            var velocityFactor = Mathf.Min(velocityDelta / VELOCITY_TOLERANCE, 1.0f);

            // Use the maximum factor for strongest correction needed
            var factor = Mathf.Max(positionFactor, velocityFactor);

            // Apply smoothing curve (ease-in-out)
            factor = SmoothStep(factor);

            return factor;
        }

        private float SmoothStep(float x)
        {
            return x * x * (3.0f - 2.0f * x);
        }

        private GameState ApplyInputToState(GameState currentState, InputState input)
        {
            var newState = new GameState();

            // Apply movement based on input
            var deltaTime = Time.fixedDeltaTime;
            newState.position = currentState.position + (input.velocity * deltaTime);
            newState.velocity = input.velocity;
            newState.rotation = input.rotation;

            // Copy other state properties
            newState.health = currentState.health;
            newState.shield = currentState.shield;
            newState.weaponState = currentState.weaponState;

            return newState;
        }

        private PredictionFrame FindFrameByTimestamp(List<PredictionFrame> frames, long timestamp)
        {
            foreach (var frame in frames)
            {
                if (Mathf.Abs(frame.timestamp - timestamp) < 16) // Within one frame (16ms at 60fps)
                {
                    return frame;
                }
            }
            return null;
        }

        private int GetCurrentFrame()
        {
            return Time.frameCount;
        }

        private long GetCurrentTime()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private GameState GetCurrentState()
        {
            return currentState ?? new GameState();
        }
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            // Initialize current state
            currentState = new GameState
            {
                position = transform.position,
                velocity = Vector3.zero,
                rotation = transform.rotation,
                health = 100f,
                shield = 100f,
                weaponState = 0
            };
        }

        private void Update()
        {
            // Update network metrics (in a real implementation, this would come from actual network monitoring)
            UpdateNetworkMetrics();
        }

        private void UpdateNetworkMetrics()
        {
            // Placeholder for real network metrics collection
            // In production, this would integrate with Unity Netcode or custom networking
            networkMetrics.averageLatency = Mathf.Lerp(networkMetrics.averageLatency, UnityEngine.Random.Range(20f, 150f), 0.1f);
            networkMetrics.packetLossRate = Mathf.Lerp(networkMetrics.packetLossRate, UnityEngine.Random.Range(0f, 0.05f), 0.1f);
            networkMetrics.jitter = Mathf.Lerp(networkMetrics.jitter, UnityEngine.Random.Range(5f, 50f), 0.1f);
        }
        #endregion
    }
}