using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Input.Network
{
    /// <summary>
    /// Input prediction system for responsive networked controls
    /// </summary>
    public class InputPredictor
    {
        private RingBuffer<PredictionFrame> predictionHistory;
        private Dictionary<int, GameState> rollbackFrames;
        private Dictionary<int, List<PlayerInput>> playerInputHistory;
        private Dictionary<int, PredictionModel> playerModels;
        private int maxRollbackFrames;

        // Prediction parameters
        private const int MIN_HISTORY_FOR_PREDICTION = 3;
        private const float VELOCITY_SMOOTHING_FACTOR = 0.3f;
        private const float ACCELERATION_WEIGHT = 0.5f;
        private const int MAX_PLAYER_HISTORY = 10;

        public InputPredictor(RingBuffer<PredictionFrame> predictionHistory,
                            Dictionary<int, GameState> rollbackFrames,
                            int maxRollbackFrames)
        {
            this.predictionHistory = predictionHistory;
            this.rollbackFrames = rollbackFrames;
            this.maxRollbackFrames = maxRollbackFrames;

            playerInputHistory = new Dictionary<int, List<PlayerInput>>();
            playerModels = new Dictionary<int, PredictionModel>();
        }

        /// <summary>
        /// Predict player input for a target frame
        /// </summary>
        public PlayerInput PredictPlayerInput(int playerId, int targetFrame)
        {
            // Get recent inputs for the player
            var recentInputs = GetRecentInputs(playerId, MIN_HISTORY_FOR_PREDICTION);

            if (recentInputs.Count < MIN_HISTORY_FOR_PREDICTION)
            {
                return GetLastKnownInput(playerId);
            }

            // Get or create prediction model for player
            if (!playerModels.ContainsKey(playerId))
            {
                playerModels[playerId] = new PredictionModel();
            }

            var model = playerModels[playerId];

            // Choose prediction method based on available data and model accuracy
            PlayerInput prediction;

            if (model.accuracy > 0.8f && recentInputs.Count >= 5)
            {
                prediction = AdvancedPrediction(recentInputs, model);
            }
            else if (recentInputs.Count >= 3)
            {
                prediction = LinearPrediction(recentInputs);
            }
            else
            {
                prediction = SimplePrediction(recentInputs);
            }

            // Apply smoothing to reduce jitter
            prediction = SmoothPrediction(prediction, playerId);

            // Store prediction for later validation
            StorePrediction(targetFrame, prediction);

            return prediction;
        }

        /// <summary>
        /// Simple prediction using last known input
        /// </summary>
        private PlayerInput SimplePrediction(List<PlayerInput> inputs)
        {
            var latest = inputs.Last();

            return new PlayerInput
            {
                playerId = latest.playerId,
                inputType = latest.inputType,
                data = new InputData
                {
                    joystickVector = latest.data.joystickVector,
                    buttonStates = latest.data.buttonStates,
                    position = latest.data.position
                },
                sequenceNumber = latest.sequenceNumber + 1,
                timestamp = latest.timestamp + 16 // Assume 60 FPS (16ms per frame)
            };
        }

        /// <summary>
        /// Linear prediction based on velocity
        /// </summary>
        private PlayerInput LinearPrediction(List<PlayerInput> inputs)
        {
            var latest = inputs.Last();
            var previous = inputs[inputs.Count - 2];

            var deltaTime = (latest.timestamp - previous.timestamp) / 1000f; // Convert to seconds

            if (deltaTime <= 0)
            {
                return SimplePrediction(inputs);
            }

            // Calculate velocity
            var joystickVelocity = (latest.data.joystickVector - previous.data.joystickVector) / deltaTime;
            var positionVelocity = (latest.data.position - previous.data.position) / deltaTime;

            // Predict next frame (assuming 60 FPS)
            var predictionTime = 1f / 60f;

            var predictedJoystick = latest.data.joystickVector + (joystickVelocity * predictionTime);
            var predictedPosition = latest.data.position + (positionVelocity * predictionTime);

            // Clamp joystick to valid range
            predictedJoystick = Vector2.ClampMagnitude(predictedJoystick, 1.0f);

            // Button state prediction (maintain current state with some decay)
            var predictedButtons = PredictButtonState(inputs);

            return new PlayerInput
            {
                playerId = latest.playerId,
                inputType = latest.inputType,
                data = new InputData
                {
                    joystickVector = predictedJoystick,
                    buttonStates = predictedButtons,
                    position = ClampToScreen(predictedPosition)
                },
                sequenceNumber = latest.sequenceNumber + 1,
                timestamp = latest.timestamp + 16
            };
        }

        /// <summary>
        /// Advanced prediction using acceleration and player behavior model
        /// </summary>
        private PlayerInput AdvancedPrediction(List<PlayerInput> inputs, PredictionModel model)
        {
            var latest = inputs.Last();
            var previous = inputs[inputs.Count - 2];
            var older = inputs[inputs.Count - 3];

            var dt1 = (latest.timestamp - previous.timestamp) / 1000f;
            var dt2 = (previous.timestamp - older.timestamp) / 1000f;

            if (dt1 <= 0 || dt2 <= 0)
            {
                return LinearPrediction(inputs);
            }

            // Calculate velocity and acceleration
            var velocity1 = (latest.data.joystickVector - previous.data.joystickVector) / dt1;
            var velocity2 = (previous.data.joystickVector - older.data.joystickVector) / dt2;
            var acceleration = (velocity1 - velocity2) / ((dt1 + dt2) / 2f);

            // Apply behavior model adjustments
            velocity1 = ApplyBehaviorModel(velocity1, model);
            acceleration = ApplyBehaviorModel(acceleration, model) * ACCELERATION_WEIGHT;

            // Predict with acceleration
            var predictionTime = 1f / 60f;
            var predictedJoystick = latest.data.joystickVector +
                                  (velocity1 * predictionTime) +
                                  (0.5f * acceleration * predictionTime * predictionTime);

            // Apply smoothing based on player patterns
            predictedJoystick = ApplyPatternSmoothing(predictedJoystick, inputs, model);

            // Clamp to valid range
            predictedJoystick = Vector2.ClampMagnitude(predictedJoystick, 1.0f);

            // Advanced button prediction
            var predictedButtons = AdvancedButtonPrediction(inputs, model);

            // Position prediction with acceleration
            var posVel1 = (latest.data.position - previous.data.position) / dt1;
            var posVel2 = (previous.data.position - older.data.position) / dt2;
            var posAccel = (posVel1 - posVel2) / ((dt1 + dt2) / 2f);

            var predictedPosition = latest.data.position +
                                   (posVel1 * predictionTime) +
                                   (0.5f * posAccel * predictionTime * predictionTime);

            return new PlayerInput
            {
                playerId = latest.playerId,
                inputType = latest.inputType,
                data = new InputData
                {
                    joystickVector = predictedJoystick,
                    buttonStates = predictedButtons,
                    position = ClampToScreen(predictedPosition)
                },
                sequenceNumber = latest.sequenceNumber + 1,
                timestamp = latest.timestamp + 16
            };
        }

        /// <summary>
        /// Predict button state based on patterns
        /// </summary>
        private uint PredictButtonState(List<PlayerInput> inputs)
        {
            var latest = inputs.Last();
            var buttonStates = latest.data.buttonStates;

            // Simple prediction: maintain current state
            // In a more advanced system, this could analyze button press patterns
            return buttonStates;
        }

        /// <summary>
        /// Advanced button prediction using player behavior model
        /// </summary>
        private uint AdvancedButtonPrediction(List<PlayerInput> inputs, PredictionModel model)
        {
            var latest = inputs.Last();
            var currentButtons = latest.data.buttonStates;

            // Analyze button press patterns
            var buttonPressDurations = AnalyzeButtonPressDurations(inputs);
            var buttonPressFrequencies = AnalyzeButtonPressFrequencies(inputs);

            // Predict based on typical behavior patterns
            uint predictedButtons = currentButtons;

            // Check for buttons likely to be released
            for (int i = 0; i < 8; i++)
            {
                uint buttonMask = (uint)(1 << i);
                if ((currentButtons & buttonMask) != 0)
                {
                    // Button is currently pressed
                    var pressDuration = buttonPressDurations.ContainsKey(i) ? buttonPressDurations[i] : 0f;
                    var avgDuration = model.averageButtonPressDurations.ContainsKey(i) ?
                        model.averageButtonPressDurations[i] : 100f;

                    // If pressed longer than average, likely to be released
                    if (pressDuration > avgDuration * 1.2f)
                    {
                        predictedButtons &= ~buttonMask; // Release button
                    }
                }
            }

            return predictedButtons;
        }

        /// <summary>
        /// Apply behavior model to adjust predictions
        /// </summary>
        private Vector2 ApplyBehaviorModel(Vector2 input, PredictionModel model)
        {
            // Apply player-specific tendencies
            input *= model.inputSensitivityFactor;

            // Apply smoothing based on player's typical input patterns
            if (model.prefersSmoothInput)
            {
                input *= VELOCITY_SMOOTHING_FACTOR;
            }

            return input;
        }

        /// <summary>
        /// Apply pattern-based smoothing
        /// </summary>
        private Vector2 ApplyPatternSmoothing(Vector2 predicted, List<PlayerInput> inputs, PredictionModel model)
        {
            // Detect common movement patterns (circular, linear, etc.)
            var pattern = DetectMovementPattern(inputs);

            switch (pattern)
            {
                case MovementPattern.Circular:
                    return ApplyCircularSmoothing(predicted, inputs);

                case MovementPattern.Linear:
                    return ApplyLinearSmoothing(predicted, inputs);

                case MovementPattern.Oscillating:
                    return ApplyOscillationSmoothing(predicted, inputs);

                default:
                    return predicted;
            }
        }

        /// <summary>
        /// Detect movement patterns in input history
        /// </summary>
        private MovementPattern DetectMovementPattern(List<PlayerInput> inputs)
        {
            if (inputs.Count < 5) return MovementPattern.None;

            var positions = inputs.TakeLast(5).Select(i => i.data.joystickVector).ToList();

            // Check for circular motion
            if (IsCircularMotion(positions))
                return MovementPattern.Circular;

            // Check for linear motion
            if (IsLinearMotion(positions))
                return MovementPattern.Linear;

            // Check for oscillation
            if (IsOscillating(positions))
                return MovementPattern.Oscillating;

            return MovementPattern.None;
        }

        /// <summary>
        /// Smooth prediction for circular motion
        /// </summary>
        private Vector2 ApplyCircularSmoothing(Vector2 predicted, List<PlayerInput> inputs)
        {
            var recent = inputs.TakeLast(3).Select(i => i.data.joystickVector).ToList();

            if (recent.Count >= 3)
            {
                // Calculate circular motion parameters
                var center = CalculateCircleCenter(recent);
                var radius = Vector2.Distance(recent.Last(), center);
                var angularVelocity = CalculateAngularVelocity(recent, center);

                // Predict next position on circle
                var currentAngle = Mathf.Atan2(recent.Last().y - center.y, recent.Last().x - center.x);
                var nextAngle = currentAngle + angularVelocity * (1f / 60f);

                var smoothedPrediction = center + new Vector2(
                    Mathf.Cos(nextAngle) * radius,
                    Mathf.Sin(nextAngle) * radius
                );

                // Blend with original prediction
                return Vector2.Lerp(predicted, smoothedPrediction, 0.7f);
            }

            return predicted;
        }

        /// <summary>
        /// Smooth prediction for linear motion
        /// </summary>
        private Vector2 ApplyLinearSmoothing(Vector2 predicted, List<PlayerInput> inputs)
        {
            var recent = inputs.TakeLast(3).Select(i => i.data.joystickVector).ToList();

            if (recent.Count >= 3)
            {
                // Calculate linear trend
                var direction = (recent.Last() - recent.First()).normalized;
                var avgSpeed = CalculateAverageSpeed(recent);

                var smoothedPrediction = recent.Last() + direction * avgSpeed * (1f / 60f);

                return Vector2.Lerp(predicted, smoothedPrediction, 0.6f);
            }

            return predicted;
        }

        /// <summary>
        /// Smooth prediction for oscillating motion
        /// </summary>
        private Vector2 ApplyOscillationSmoothing(Vector2 predicted, List<PlayerInput> inputs)
        {
            // Detect oscillation frequency and phase
            var recent = inputs.TakeLast(5).Select(i => i.data.joystickVector).ToList();

            if (recent.Count >= 5)
            {
                var frequency = DetectOscillationFrequency(recent);
                var amplitude = DetectOscillationAmplitude(recent);
                var phase = DetectOscillationPhase(recent);

                // Predict next oscillation position
                var nextPhase = phase + frequency * (1f / 60f);
                var oscillationComponent = new Vector2(
                    Mathf.Sin(nextPhase) * amplitude.x,
                    Mathf.Cos(nextPhase) * amplitude.y
                );

                var baseline = CalculateOscillationBaseline(recent);
                var smoothedPrediction = baseline + oscillationComponent;

                return Vector2.Lerp(predicted, smoothedPrediction, 0.5f);
            }

            return predicted;
        }

        /// <summary>
        /// Store prediction for later validation
        /// </summary>
        private void StorePrediction(int frameId, PlayerInput prediction)
        {
            // This would store the prediction for validation when actual input arrives
            // Implementation depends on the specific prediction tracking system
        }

        /// <summary>
        /// Get stored prediction for validation
        /// </summary>
        public PlayerInput GetPrediction(int frameId)
        {
            // Retrieve stored prediction for the given frame
            // Implementation depends on prediction storage system
            return null; // Placeholder
        }

        /// <summary>
        /// Update prediction model based on accuracy feedback
        /// </summary>
        public void UpdatePredictionModel(int playerId, PlayerInput actual, PlayerInput predicted, float accuracy)
        {
            if (!playerModels.ContainsKey(playerId))
            {
                playerModels[playerId] = new PredictionModel();
            }

            var model = playerModels[playerId];

            // Update accuracy using exponential moving average
            model.accuracy = model.accuracy * 0.9f + accuracy * 0.1f;

            // Update input sensitivity factor based on prediction errors
            var joystickError = Vector2.Distance(actual.data.joystickVector, predicted.data.joystickVector);
            if (joystickError > 0.2f)
            {
                model.inputSensitivityFactor *= 0.95f; // Reduce sensitivity if large errors
            }
            else if (joystickError < 0.05f)
            {
                model.inputSensitivityFactor *= 1.02f; // Increase sensitivity if very accurate
            }

            model.inputSensitivityFactor = Mathf.Clamp(model.inputSensitivityFactor, 0.5f, 2.0f);

            // Update button press patterns
            UpdateButtonPressPatterns(model, actual);

            // Update smoothness preference based on input variation
            var inputVariation = CalculateInputVariation(playerId);
            model.prefersSmoothInput = inputVariation < 0.3f;
        }

        // Helper methods
        private List<PlayerInput> GetRecentInputs(int playerId, int count)
        {
            if (!playerInputHistory.ContainsKey(playerId))
            {
                playerInputHistory[playerId] = new List<PlayerInput>();
                return new List<PlayerInput>();
            }

            var history = playerInputHistory[playerId];
            return history.TakeLast(count).ToList();
        }

        private PlayerInput GetLastKnownInput(int playerId)
        {
            var recent = GetRecentInputs(playerId, 1);
            return recent.Count > 0 ? recent.Last() : CreateDefaultInput(playerId);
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

        private PlayerInput SmoothPrediction(PlayerInput prediction, int playerId)
        {
            // Apply additional smoothing to reduce prediction jitter
            var lastKnown = GetLastKnownInput(playerId);

            var smoothedJoystick = Vector2.Lerp(lastKnown.data.joystickVector,
                                               prediction.data.joystickVector, 0.8f);

            prediction.data.joystickVector = smoothedJoystick;
            return prediction;
        }

        private Vector2 ClampToScreen(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, 0, Screen.width),
                Mathf.Clamp(position.y, 0, Screen.height)
            );
        }

        private bool IsCircularMotion(List<Vector2> positions)
        {
            // Simplified circular motion detection
            if (positions.Count < 4) return false;

            var center = positions.Aggregate(Vector2.zero, (sum, pos) => sum + pos) / positions.Count;
            var radii = positions.Select(pos => Vector2.Distance(pos, center)).ToList();

            var radiusVariation = radii.Max() - radii.Min();
            return radiusVariation < 0.2f; // Consistent radius indicates circular motion
        }

        private bool IsLinearMotion(List<Vector2> positions)
        {
            if (positions.Count < 3) return false;

            var direction = (positions.Last() - positions.First()).normalized;
            var deviations = new List<float>();

            for (int i = 1; i < positions.Count - 1; i++)
            {
                var expectedPos = Vector2.Lerp(positions.First(), positions.Last(),
                                              (float)i / (positions.Count - 1));
                var deviation = Vector2.Distance(positions[i], expectedPos);
                deviations.Add(deviation);
            }

            return deviations.Average() < 0.1f; // Low deviation indicates linear motion
        }

        private bool IsOscillating(List<Vector2> positions)
        {
            // Simplified oscillation detection based on direction changes
            if (positions.Count < 4) return false;

            var directionChanges = 0;
            for (int i = 2; i < positions.Count; i++)
            {
                var dir1 = positions[i - 1] - positions[i - 2];
                var dir2 = positions[i] - positions[i - 1];

                if (Vector2.Dot(dir1, dir2) < 0)
                {
                    directionChanges++;
                }
            }

            return directionChanges >= 2; // Multiple direction changes indicate oscillation
        }

        // Additional helper methods for pattern analysis would go here...
        private Vector2 CalculateCircleCenter(List<Vector2> points) { return Vector2.zero; }
        private float CalculateAngularVelocity(List<Vector2> points, Vector2 center) { return 0f; }
        private float CalculateAverageSpeed(List<Vector2> points) { return 0f; }
        private float DetectOscillationFrequency(List<Vector2> points) { return 0f; }
        private Vector2 DetectOscillationAmplitude(List<Vector2> points) { return Vector2.zero; }
        private float DetectOscillationPhase(List<Vector2> points) { return 0f; }
        private Vector2 CalculateOscillationBaseline(List<Vector2> points) { return Vector2.zero; }
        private Dictionary<int, float> AnalyzeButtonPressDurations(List<PlayerInput> inputs) { return new Dictionary<int, float>(); }
        private Dictionary<int, float> AnalyzeButtonPressFrequencies(List<PlayerInput> inputs) { return new Dictionary<int, float>(); }
        private void UpdateButtonPressPatterns(PredictionModel model, PlayerInput input) { }
        private float CalculateInputVariation(int playerId) { return 0f; }
    }

    // Supporting classes
    public enum MovementPattern
    {
        None, Linear, Circular, Oscillating, Random
    }

    [System.Serializable]
    public class PredictionModel
    {
        public float accuracy = 1.0f;
        public float inputSensitivityFactor = 1.0f;
        public bool prefersSmoothInput = true;
        public Dictionary<int, float> averageButtonPressDurations = new Dictionary<int, float>();
        public Dictionary<int, float> buttonPressFrequencies = new Dictionary<int, float>();
        public MovementPattern preferredMovementPattern = MovementPattern.None;
    }
}