using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Input.Network
{
    /// <summary>
    /// Input interpolation system for smooth networked input replay
    /// </summary>
    public class InputInterpolator
    {
        private RingBuffer<InterpolationFrame> interpolationBuffer;
        private float interpolationDelay;
        private Dictionary<int, InputSpline> playerSplines;
        private Dictionary<int, float> playerSmoothingFactors;

        private const int BUFFER_SIZE = 60; // 1 second at 60 FPS
        private const float DEFAULT_SMOOTHING = 0.8f;
        private const float MIN_INTERPOLATION_DELAY = 20f; // milliseconds
        private const float MAX_INTERPOLATION_DELAY = 150f; // milliseconds

        public InputInterpolator(float initialDelay)
        {
            interpolationDelay = Mathf.Clamp(initialDelay, MIN_INTERPOLATION_DELAY, MAX_INTERPOLATION_DELAY);
            interpolationBuffer = new RingBuffer<InterpolationFrame>(BUFFER_SIZE);
            playerSplines = new Dictionary<int, InputSpline>();
            playerSmoothingFactors = new Dictionary<int, float>();
        }

        /// <summary>
        /// Add input frame to interpolation buffer
        /// </summary>
        public void AddInputFrame(long timestamp, Dictionary<int, PlayerInput> inputs)
        {
            var frame = new InterpolationFrame
            {
                timestamp = timestamp,
                inputs = new Dictionary<int, PlayerInput>(inputs)
            };

            interpolationBuffer.Push(frame);

            // Update splines for each player
            foreach (var playerInput in inputs)
            {
                UpdatePlayerSpline(playerInput.Key, playerInput.Value, timestamp);
            }

            // Clean up old frames
            CleanOldFrames(timestamp - MAX_INTERPOLATION_DELAY * 2);
        }

        /// <summary>
        /// Get interpolated input for a specific player at target time
        /// </summary>
        public PlayerInput InterpolatePlayerInput(int playerId, long targetTime)
        {
            // Find frames before and after target time
            var beforeFrame = FindFrameBefore(targetTime);
            var afterFrame = FindFrameAfter(targetTime);

            if (beforeFrame == null)
            {
                return GetLatestInput(playerId);
            }

            if (afterFrame == null)
            {
                return GetInputFromFrame(beforeFrame, playerId);
            }

            // Get inputs from both frames
            var beforeInput = GetInputFromFrame(beforeFrame, playerId);
            var afterInput = GetInputFromFrame(afterFrame, playerId);

            if (beforeInput == null)
            {
                return afterInput ?? CreateDefaultInput(playerId);
            }

            if (afterInput == null)
            {
                return beforeInput;
            }

            // Calculate interpolation factor
            var timeDelta = afterFrame.timestamp - beforeFrame.timestamp;
            if (timeDelta <= 0)
            {
                return beforeInput;
            }

            var t = (float)(targetTime - beforeFrame.timestamp) / timeDelta;
            t = Mathf.Clamp01(t);

            // Apply different interpolation methods based on input type
            return InterpolateBetweenInputs(beforeInput, afterInput, t, playerId);
        }

        /// <summary>
        /// Interpolate between two input states
        /// </summary>
        private PlayerInput InterpolateBetweenInputs(PlayerInput input1, PlayerInput input2, float t, int playerId)
        {
            var interpolatedInput = new PlayerInput
            {
                playerId = playerId,
                inputType = input1.inputType,
                sequenceNumber = input1.sequenceNumber,
                timestamp = (long)Mathf.Lerp(input1.timestamp, input2.timestamp, t),
                data = new InputData()
            };

            // Get smoothing factor for this player
            var smoothingFactor = GetPlayerSmoothingFactor(playerId);

            // Interpolate joystick with smooth curves
            interpolatedInput.data.joystickVector = InterpolateJoystick(
                input1.data.joystickVector,
                input2.data.joystickVector,
                t, smoothingFactor);

            // Interpolate position with spline if available
            interpolatedInput.data.position = InterpolatePosition(
                input1.data.position,
                input2.data.position,
                t, playerId);

            // Handle button states with hysteresis
            interpolatedInput.data.buttonStates = InterpolateButtons(
                input1.data.buttonStates,
                input2.data.buttonStates,
                t);

            return interpolatedInput;
        }

        /// <summary>
        /// Interpolate joystick input with smooth curves
        /// </summary>
        private Vector2 InterpolateJoystick(Vector2 start, Vector2 end, float t, float smoothingFactor)
        {
            // Use different interpolation curves based on movement type
            var distance = Vector2.Distance(start, end);

            if (distance < 0.1f)
            {
                // Small movements: use linear interpolation
                return Vector2.Lerp(start, end, t);
            }
            else if (distance > 1.5f)
            {
                // Large movements: use ease-in-out for smoother motion
                var easedT = EaseInOutCubic(t);
                return Vector2.Lerp(start, end, easedT);
            }
            else
            {
                // Medium movements: use custom smoothing
                var smoothT = ApplyCustomSmoothing(t, smoothingFactor);
                return Vector2.Lerp(start, end, smoothT);
            }
        }

        /// <summary>
        /// Interpolate position using spline if available
        /// </summary>
        private Vector2 InterpolatePosition(Vector2 start, Vector2 end, float t, int playerId)
        {
            if (playerSplines.ContainsKey(playerId))
            {
                var spline = playerSplines[playerId];
                return spline.Evaluate(t);
            }

            // Fallback to smooth lerp
            var smoothT = SmoothStep(t);
            return Vector2.Lerp(start, end, smoothT);
        }

        /// <summary>
        /// Interpolate button states with hysteresis to prevent flickering
        /// </summary>
        private uint InterpolateButtons(uint buttons1, uint buttons2, float t)
        {
            // Use threshold-based interpolation to prevent button flickering
            const float PRESS_THRESHOLD = 0.3f;
            const float RELEASE_THRESHOLD = 0.7f;

            uint result = 0;

            for (int i = 0; i < 32; i++)
            {
                uint buttonMask = (uint)(1 << i);

                bool wasPressed = (buttons1 & buttonMask) != 0;
                bool willBePressed = (buttons2 & buttonMask) != 0;

                bool isPressed;

                if (wasPressed == willBePressed)
                {
                    // No change in button state
                    isPressed = wasPressed;
                }
                else if (wasPressed && !willBePressed)
                {
                    // Button release: use release threshold
                    isPressed = t < RELEASE_THRESHOLD;
                }
                else
                {
                    // Button press: use press threshold
                    isPressed = t >= PRESS_THRESHOLD;
                }

                if (isPressed)
                {
                    result |= buttonMask;
                }
            }

            return result;
        }

        /// <summary>
        /// Update spline data for smooth position interpolation
        /// </summary>
        private void UpdatePlayerSpline(int playerId, PlayerInput input, long timestamp)
        {
            if (!playerSplines.ContainsKey(playerId))
            {
                playerSplines[playerId] = new InputSpline();
            }

            var spline = playerSplines[playerId];
            spline.AddPoint(input.data.position, timestamp);

            // Update smoothing factor based on input characteristics
            UpdatePlayerSmoothingFactor(playerId, input);
        }

        /// <summary>
        /// Update smoothing factor based on player input patterns
        /// </summary>
        private void UpdatePlayerSmoothingFactor(int playerId, PlayerInput input)
        {
            if (!playerSmoothingFactors.ContainsKey(playerId))
            {
                playerSmoothingFactors[playerId] = DEFAULT_SMOOTHING;
            }

            var currentFactor = playerSmoothingFactors[playerId];

            // Analyze input characteristics
            var inputMagnitude = input.data.joystickVector.magnitude;
            var hasButtonInput = input.data.buttonStates != 0;

            // Adjust smoothing based on input intensity
            if (inputMagnitude > 0.8f || hasButtonInput)
            {
                // High intensity input: reduce smoothing for responsiveness
                currentFactor = Mathf.Lerp(currentFactor, 0.6f, 0.1f);
            }
            else if (inputMagnitude < 0.2f)
            {
                // Low intensity input: increase smoothing to reduce jitter
                currentFactor = Mathf.Lerp(currentFactor, 0.9f, 0.05f);
            }

            playerSmoothingFactors[playerId] = currentFactor;
        }

        /// <summary>
        /// Adaptive interpolation delay based on network conditions
        /// </summary>
        public void AdaptInterpolationDelay(float averageLatency, float jitter)
        {
            float newDelay;

            if (jitter > 20f)
            {
                // High jitter: increase delay for stability
                newDelay = averageLatency + (jitter * 2f);
            }
            else
            {
                // Low jitter: use minimal delay for responsiveness
                newDelay = averageLatency + 30f;
            }

            // Smooth transition to new delay
            interpolationDelay = Mathf.Lerp(interpolationDelay, newDelay, 0.1f);
            interpolationDelay = Mathf.Clamp(interpolationDelay, MIN_INTERPOLATION_DELAY, MAX_INTERPOLATION_DELAY);
        }

        /// <summary>
        /// Get optimal interpolation time based on current delay
        /// </summary>
        public long GetInterpolationTime(long currentTime)
        {
            return currentTime - (long)interpolationDelay;
        }

        /// <summary>
        /// Extrapolate input when no future data is available
        /// </summary>
        public PlayerInput ExtrapolateInput(int playerId, long targetTime)
        {
            var recentFrames = GetRecentFrames(2);
            if (recentFrames.Count < 2)
            {
                return GetLatestInput(playerId);
            }

            var frame1 = recentFrames[recentFrames.Count - 2];
            var frame2 = recentFrames[recentFrames.Count - 1];

            var input1 = GetInputFromFrame(frame1, playerId);
            var input2 = GetInputFromFrame(frame2, playerId);

            if (input1 == null || input2 == null)
            {
                return GetLatestInput(playerId);
            }

            // Calculate extrapolation factor
            var timeDelta = frame2.timestamp - frame1.timestamp;
            if (timeDelta <= 0)
            {
                return input2;
            }

            var extrapolationTime = targetTime - frame2.timestamp;
            var t = (float)extrapolationTime / timeDelta;

            // Limit extrapolation to prevent wild predictions
            t = Mathf.Clamp(t, 0f, 0.5f);

            // Extrapolate with dampening
            var velocityJoystick = input2.data.joystickVector - input1.data.joystickVector;
            var velocityPosition = input2.data.position - input1.data.position;

            var extrapolatedInput = new PlayerInput
            {
                playerId = playerId,
                inputType = input2.inputType,
                sequenceNumber = input2.sequenceNumber + 1,
                timestamp = targetTime,
                data = new InputData
                {
                    joystickVector = Vector2.ClampMagnitude(
                        input2.data.joystickVector + velocityJoystick * t * 0.5f, 1.0f),
                    position = input2.data.position + velocityPosition * t * 0.5f,
                    buttonStates = input2.data.buttonStates // Maintain button state
                }
            };

            return extrapolatedInput;
        }

        // Helper methods
        private InterpolationFrame FindFrameBefore(long targetTime)
        {
            InterpolationFrame result = null;

            foreach (var frame in interpolationBuffer)
            {
                if (frame.timestamp <= targetTime)
                {
                    if (result == null || frame.timestamp > result.timestamp)
                    {
                        result = frame;
                    }
                }
            }

            return result;
        }

        private InterpolationFrame FindFrameAfter(long targetTime)
        {
            InterpolationFrame result = null;

            foreach (var frame in interpolationBuffer)
            {
                if (frame.timestamp >= targetTime)
                {
                    if (result == null || frame.timestamp < result.timestamp)
                    {
                        result = frame;
                    }
                }
            }

            return result;
        }

        private PlayerInput GetInputFromFrame(InterpolationFrame frame, int playerId)
        {
            return frame.inputs.ContainsKey(playerId) ? frame.inputs[playerId] : null;
        }

        private PlayerInput GetLatestInput(int playerId)
        {
            for (int i = interpolationBuffer.Count - 1; i >= 0; i--)
            {
                var frame = interpolationBuffer[i];
                if (frame.inputs.ContainsKey(playerId))
                {
                    return frame.inputs[playerId];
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
                timestamp = (long)(Time.realtimeSinceStartup * 1000)
            };
        }

        private List<InterpolationFrame> GetRecentFrames(int count)
        {
            var frames = new List<InterpolationFrame>();

            for (int i = Math.Max(0, interpolationBuffer.Count - count); i < interpolationBuffer.Count; i++)
            {
                frames.Add(interpolationBuffer[i]);
            }

            return frames;
        }

        private void CleanOldFrames(long cutoffTime)
        {
            // Remove frames older than cutoff time
            // Implementation would depend on the specific buffer structure
        }

        private float GetPlayerSmoothingFactor(int playerId)
        {
            return playerSmoothingFactors.ContainsKey(playerId) ?
                playerSmoothingFactors[playerId] : DEFAULT_SMOOTHING;
        }

        // Interpolation curve functions
        private float SmoothStep(float t)
        {
            return t * t * (3f - 2f * t);
        }

        private float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        private float ApplyCustomSmoothing(float t, float smoothingFactor)
        {
            // Custom smoothing function that blends between linear and smooth step
            var linearT = t;
            var smoothT = SmoothStep(t);

            return Mathf.Lerp(linearT, smoothT, smoothingFactor);
        }

        // Public API
        public void SetInterpolationDelay(float delay)
        {
            interpolationDelay = Mathf.Clamp(delay, MIN_INTERPOLATION_DELAY, MAX_INTERPOLATION_DELAY);
        }

        public float GetInterpolationDelay()
        {
            return interpolationDelay;
        }

        public void SetPlayerSmoothing(int playerId, float smoothing)
        {
            playerSmoothingFactors[playerId] = Mathf.Clamp01(smoothing);
        }

        public InterpolationStats GetStats()
        {
            return new InterpolationStats
            {
                bufferSize = interpolationBuffer.Count,
                interpolationDelay = interpolationDelay,
                averageSmoothingFactor = playerSmoothingFactors.Values.Count > 0 ?
                    playerSmoothingFactors.Values.Average() : DEFAULT_SMOOTHING
            };
        }
    }

    // Supporting classes
    [System.Serializable]
    public class InterpolationFrame
    {
        public long timestamp;
        public Dictionary<int, PlayerInput> inputs;
    }

    /// <summary>
    /// Spline system for smooth position interpolation
    /// </summary>
    public class InputSpline
    {
        private List<SplinePoint> points;
        private const int MAX_POINTS = 10;

        public InputSpline()
        {
            points = new List<SplinePoint>();
        }

        public void AddPoint(Vector2 position, long timestamp)
        {
            points.Add(new SplinePoint { position = position, timestamp = timestamp });

            // Keep only recent points
            if (points.Count > MAX_POINTS)
            {
                points.RemoveAt(0);
            }
        }

        public Vector2 Evaluate(float t)
        {
            if (points.Count < 2)
            {
                return points.Count > 0 ? points[0].position : Vector2.zero;
            }

            if (points.Count == 2)
            {
                return Vector2.Lerp(points[0].position, points[1].position, t);
            }

            // Use Catmull-Rom spline for smooth interpolation
            return EvaluateCatmullRom(t);
        }

        private Vector2 EvaluateCatmullRom(float t)
        {
            // Simplified Catmull-Rom spline evaluation
            var count = points.Count;
            var index = Mathf.FloorToInt(t * (count - 1));
            var localT = (t * (count - 1)) - index;

            index = Mathf.Clamp(index, 1, count - 2);

            var p0 = points[index - 1].position;
            var p1 = points[index].position;
            var p2 = points[index + 1].position;
            var p3 = index + 2 < count ? points[index + 2].position : p2;

            return CatmullRomInterpolate(p0, p1, p2, p3, localT);
        }

        private Vector2 CatmullRomInterpolate(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            var t2 = t * t;
            var t3 = t2 * t;

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }
    }

    [System.Serializable]
    public class SplinePoint
    {
        public Vector2 position;
        public long timestamp;
    }

    [System.Serializable]
    public class InterpolationStats
    {
        public int bufferSize;
        public float interpolationDelay;
        public float averageSmoothingFactor;
    }
}