using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Input.Network
{
    /// <summary>
    /// Input validation and sanitization system for network security
    /// </summary>
    public class InputValidator
    {
        private Dictionary<InputType, ValidationRule> validationRules;
        private Dictionary<int, float> playerTrustScores;
        private Dictionary<int, Queue<float>> inputFrequencyTracking;
        private Dictionary<int, Vector2> lastKnownPositions;
        private Dictionary<int, long> lastInputTimestamps;

        private const float SUSPICIOUS_ACTIVITY_THRESHOLD = 0.8f;
        private const int FREQUENCY_TRACKING_WINDOW = 1000; // milliseconds

        public InputValidator()
        {
            InitializeValidationRules();
            InitializeTrackingData();
        }

        /// <summary>
        /// Initialize validation rules for different input types
        /// </summary>
        private void InitializeValidationRules()
        {
            validationRules = new Dictionary<InputType, ValidationRule>
            {
                [InputType.Joystick] = new ValidationRule
                {
                    maxMagnitude = 1.0f,
                    maxChangeRate = 10.0f, // units per second
                    allowedButtons = 0x00, // No buttons for joystick
                    frequencyLimit = 120.0f // Max 120 inputs per second
                },

                [InputType.Button] = new ValidationRule
                {
                    maxMagnitude = 0.0f, // Not applicable
                    maxChangeRate = float.MaxValue, // Instant changes allowed
                    allowedButtons = 0xFF, // All 8 buttons allowed
                    frequencyLimit = 60.0f // Max 60 button presses per second
                },

                [InputType.Touch] = new ValidationRule
                {
                    maxMagnitude = float.MaxValue, // Screen coordinates
                    maxChangeRate = 2000.0f, // pixels per second
                    allowedButtons = 0x00,
                    frequencyLimit = 120.0f
                },

                [InputType.Gesture] = new ValidationRule
                {
                    maxMagnitude = float.MaxValue,
                    maxChangeRate = 1000.0f,
                    allowedButtons = 0x00,
                    frequencyLimit = 30.0f // Gestures are less frequent
                }
            };
        }

        /// <summary>
        /// Initialize tracking data structures
        /// </summary>
        private void InitializeTrackingData()
        {
            playerTrustScores = new Dictionary<int, float>();
            inputFrequencyTracking = new Dictionary<int, Queue<float>>();
            lastKnownPositions = new Dictionary<int, Vector2>();
            lastInputTimestamps = new Dictionary<int, long>();

            // Initialize default trust scores
            for (int i = 0; i < 8; i++)
            {
                playerTrustScores[i] = 1.0f;
                inputFrequencyTracking[i] = new Queue<float>();
            }
        }

        /// <summary>
        /// Validate a player input for security and integrity
        /// </summary>
        public ValidationResult ValidatePlayerInput(PlayerInput input)
        {
            var result = new ValidationResult
            {
                isValid = true,
                violations = new List<ValidationViolation>(),
                trustScore = GetPlayerTrustScore(input.playerId)
            };

            // Validate joystick input
            if (input.inputType == InputType.Joystick || HasJoystickData(input))
            {
                var joystickValidation = ValidateJoystickInput(input.data.joystickVector, input.playerId);
                if (!joystickValidation.isValid)
                {
                    result.violations.AddRange(joystickValidation.violations);
                }
            }

            // Validate button inputs
            if (input.inputType == InputType.Button || HasButtonData(input))
            {
                var buttonValidation = ValidateButtonInput(input.data.buttonStates, input.playerId);
                if (!buttonValidation.isValid)
                {
                    result.violations.AddRange(buttonValidation.violations);
                }
            }

            // Validate position data
            if (HasPositionData(input))
            {
                var positionValidation = ValidatePositionInput(input.data.position, input.playerId);
                if (!positionValidation.isValid)
                {
                    result.violations.AddRange(positionValidation.violations);
                }
            }

            // Validate input frequency
            var frequencyValidation = ValidateInputFrequency(input);
            if (!frequencyValidation.isValid)
            {
                result.violations.AddRange(frequencyValidation.violations);
            }

            // Validate timestamp consistency
            var timestampValidation = ValidateTimestamp(input);
            if (!timestampValidation.isValid)
            {
                result.violations.AddRange(timestampValidation.violations);
            }

            // Check for impossible input combinations
            var combinationValidation = ValidateInputCombination(input);
            if (!combinationValidation.isValid)
            {
                result.violations.AddRange(combinationValidation.violations);
            }

            result.isValid = result.violations.Count == 0;

            // Update tracking data
            UpdateTrackingData(input, result);

            return result;
        }

        /// <summary>
        /// Validate joystick input for magnitude and movement patterns
        /// </summary>
        private ValidationResult ValidateJoystickInput(Vector2 joystick, int playerId)
        {
            var rule = validationRules[InputType.Joystick];
            var violations = new List<ValidationViolation>();

            // Check magnitude
            if (joystick.magnitude > rule.maxMagnitude)
            {
                violations.Add(ValidationViolation.ExcessiveMagnitude);
            }

            // Check for impossible precision (too many decimal places)
            if (HasExcessivePrecision(joystick))
            {
                violations.Add(ValidationViolation.ImpossiblePrecision);
            }

            // Check for unnatural movement patterns
            if (IsUnnaturalMovement(joystick, playerId))
            {
                violations.Add(ValidationViolation.UnnaturalMovement);
            }

            // Check change rate if we have previous position
            if (lastKnownPositions.ContainsKey(playerId))
            {
                var deltaTime = GetTimeSinceLastInput(playerId) / 1000f; // Convert to seconds
                if (deltaTime > 0)
                {
                    var changeRate = Vector2.Distance(joystick, lastKnownPositions[playerId]) / deltaTime;
                    if (changeRate > rule.maxChangeRate)
                    {
                        violations.Add(ValidationViolation.ExcessiveChangeRate);
                    }
                }
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Validate button input for allowed combinations and patterns
        /// </summary>
        private ValidationResult ValidateButtonInput(uint buttonStates, int playerId)
        {
            var rule = validationRules[InputType.Button];
            var violations = new List<ValidationViolation>();

            // Check for disallowed button combinations
            if ((buttonStates & ~rule.allowedButtons) != 0)
            {
                violations.Add(ValidationViolation.DisallowedButtons);
            }

            // Check for impossible simultaneous button presses
            var pressedButtons = CountSetBits(buttonStates);
            if (pressedButtons > 4) // Assume max 4 fingers
            {
                violations.Add(ValidationViolation.TooManySimultaneousInputs);
            }

            // Check for rapid button mashing patterns
            if (IsButtonMashing(buttonStates, playerId))
            {
                violations.Add(ValidationViolation.ButtonMashing);
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Validate position input for screen bounds and movement
        /// </summary>
        private ValidationResult ValidatePositionInput(Vector2 position, int playerId)
        {
            var violations = new List<ValidationViolation>();

            // Check screen bounds
            if (position.x < 0 || position.x > Screen.width ||
                position.y < 0 || position.y > Screen.height)
            {
                violations.Add(ValidationViolation.OutOfBounds);
            }

            // Check for teleportation (impossible position jumps)
            if (lastKnownPositions.ContainsKey(playerId))
            {
                var distance = Vector2.Distance(position, lastKnownPositions[playerId]);
                var deltaTime = GetTimeSinceLastInput(playerId) / 1000f;

                if (deltaTime > 0)
                {
                    var speed = distance / deltaTime;
                    var maxReasonableSpeed = 2000f; // pixels per second

                    if (speed > maxReasonableSpeed)
                    {
                        violations.Add(ValidationViolation.Teleportation);
                    }
                }
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Validate input frequency to prevent spam
        /// </summary>
        private ValidationResult ValidateInputFrequency(PlayerInput input)
        {
            var rule = validationRules[input.inputType];
            var violations = new List<ValidationViolation>();

            var playerId = input.playerId;
            var currentTime = input.timestamp;

            if (!inputFrequencyTracking.ContainsKey(playerId))
            {
                inputFrequencyTracking[playerId] = new Queue<float>();
            }

            var frequencyQueue = inputFrequencyTracking[playerId];

            // Remove old timestamps outside the tracking window
            while (frequencyQueue.Count > 0 &&
                   (currentTime - frequencyQueue.Peek()) > FREQUENCY_TRACKING_WINDOW)
            {
                frequencyQueue.Dequeue();
            }

            // Add current timestamp
            frequencyQueue.Enqueue(currentTime);

            // Calculate inputs per second
            var inputsPerSecond = frequencyQueue.Count / (FREQUENCY_TRACKING_WINDOW / 1000f);

            if (inputsPerSecond > rule.frequencyLimit)
            {
                violations.Add(ValidationViolation.ExcessiveFrequency);
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Validate timestamp for consistency and prevent replay attacks
        /// </summary>
        private ValidationResult ValidateTimestamp(PlayerInput input)
        {
            var violations = new List<ValidationViolation>();
            var currentTime = GetCurrentNetworkTime();
            var maxTimeDifference = 5000; // 5 seconds

            // Check if timestamp is too far in the future or past
            var timeDifference = Mathf.Abs(input.timestamp - currentTime);
            if (timeDifference > maxTimeDifference)
            {
                violations.Add(ValidationViolation.InvalidTimestamp);
            }

            // Check for replay attacks (timestamp going backwards)
            if (lastInputTimestamps.ContainsKey(input.playerId))
            {
                var lastTimestamp = lastInputTimestamps[input.playerId];
                if (input.timestamp < lastTimestamp)
                {
                    violations.Add(ValidationViolation.ReplayAttack);
                }
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Validate input combinations for logical consistency
        /// </summary>
        private ValidationResult ValidateInputCombination(PlayerInput input)
        {
            var violations = new List<ValidationViolation>();

            // Check for impossible combinations (e.g., opposite directions)
            if (input.inputType == InputType.Joystick)
            {
                var joystick = input.data.joystickVector;

                // Check for simultaneous opposite directions with full magnitude
                if (Mathf.Abs(joystick.x) > 0.9f && Mathf.Abs(joystick.y) > 0.9f)
                {
                    // This could be valid for diagonal movement, so use a stricter check
                    if (joystick.magnitude > 1.1f) // Account for slight floating point errors
                    {
                        violations.Add(ValidationViolation.ImpossibleCombination);
                    }
                }
            }

            // Check for button + joystick combinations that seem impossible
            if (HasJoystickData(input) && HasButtonData(input))
            {
                var buttonCount = CountSetBits(input.data.buttonStates);
                var joystickMagnitude = input.data.joystickVector.magnitude;

                // If pressing many buttons, joystick input should be less precise
                if (buttonCount >= 3 && joystickMagnitude > 0.8f)
                {
                    violations.Add(ValidationViolation.SuspiciousCombination);
                }
            }

            return new ValidationResult
            {
                isValid = violations.Count == 0,
                violations = violations
            };
        }

        /// <summary>
        /// Sanitize input to remove potentially malicious or invalid data
        /// </summary>
        public PlayerInput SanitizeInput(PlayerInput input)
        {
            var sanitized = new PlayerInput
            {
                playerId = input.playerId,
                inputType = input.inputType,
                sequenceNumber = input.sequenceNumber,
                timestamp = input.timestamp,
                data = new InputData()
            };

            // Sanitize joystick input
            var joystick = input.data.joystickVector;
            joystick = Vector2.ClampMagnitude(joystick, 1.0f);
            joystick = QuantizeVector(joystick, 0.01f); // Reduce precision to prevent exploits
            sanitized.data.joystickVector = joystick;

            // Sanitize button states
            var buttons = input.data.buttonStates;
            var allowedButtons = validationRules[InputType.Button].allowedButtons;
            buttons &= allowedButtons; // Remove disallowed buttons
            sanitized.data.buttonStates = buttons;

            // Sanitize position
            var position = input.data.position;
            position.x = Mathf.Clamp(position.x, 0, Screen.width);
            position.y = Mathf.Clamp(position.y, 0, Screen.height);
            position = QuantizeVector(position, 1.0f); // Round to nearest pixel
            sanitized.data.position = position;

            return sanitized;
        }

        /// <summary>
        /// Update tracking data after validation
        /// </summary>
        private void UpdateTrackingData(PlayerInput input, ValidationResult result)
        {
            var playerId = input.playerId;

            // Update trust score
            if (result.isValid)
            {
                playerTrustScores[playerId] = Mathf.Min(1.0f, playerTrustScores[playerId] + 0.001f);
            }
            else
            {
                var severityFactor = result.violations.Count * 0.05f;
                playerTrustScores[playerId] = Mathf.Max(0.0f, playerTrustScores[playerId] - severityFactor);
            }

            // Update position tracking
            if (HasPositionData(input))
            {
                lastKnownPositions[playerId] = input.data.position;
            }
            else if (HasJoystickData(input))
            {
                lastKnownPositions[playerId] = input.data.joystickVector;
            }

            // Update timestamp tracking
            lastInputTimestamps[playerId] = input.timestamp;
        }

        // Helper methods
        private bool HasJoystickData(PlayerInput input)
        {
            return input.data.joystickVector.magnitude > 0.001f;
        }

        private bool HasButtonData(PlayerInput input)
        {
            return input.data.buttonStates != 0;
        }

        private bool HasPositionData(PlayerInput input)
        {
            return input.data.position.magnitude > 0.001f;
        }

        private bool HasExcessivePrecision(Vector2 vector)
        {
            // Check if the values have more than 3 decimal places
            var x = vector.x * 1000f;
            var y = vector.y * 1000f;
            return (x != Mathf.Floor(x)) || (y != Mathf.Floor(y));
        }

        private bool IsUnnaturalMovement(Vector2 joystick, int playerId)
        {
            // Check for perfect circles or other non-human patterns
            if (lastKnownPositions.ContainsKey(playerId))
            {
                var lastPos = lastKnownPositions[playerId];

                // Check for perfect geometric patterns
                var angle = Vector2.SignedAngle(lastPos, joystick);
                if (Mathf.Abs(angle) == 90f || Mathf.Abs(angle) == 180f || Mathf.Abs(angle) == 45f)
                {
                    return true; // Perfect angles are suspicious
                }

                // Check for constant magnitude changes (robotic movement)
                var magDiff = Mathf.Abs(joystick.magnitude - lastPos.magnitude);
                if (magDiff > 0 && magDiff < 0.001f)
                {
                    return true; // Too precise magnitude changes
                }
            }

            return false;
        }

        private bool IsButtonMashing(uint buttonStates, int playerId)
        {
            // Simple check for rapid button state changes
            // This would need more sophisticated tracking in a real implementation
            var buttonCount = CountSetBits(buttonStates);
            return buttonCount > 2 && GetPlayerTrustScore(playerId) < 0.7f;
        }

        private int CountSetBits(uint value)
        {
            int count = 0;
            while (value != 0)
            {
                count += (int)(value & 1);
                value >>= 1;
            }
            return count;
        }

        private long GetTimeSinceLastInput(int playerId)
        {
            if (lastInputTimestamps.ContainsKey(playerId))
            {
                return GetCurrentNetworkTime() - lastInputTimestamps[playerId];
            }
            return 0;
        }

        private long GetCurrentNetworkTime()
        {
            return (long)(Time.realtimeSinceStartup * 1000);
        }

        private Vector2 QuantizeVector(Vector2 vector, float precision)
        {
            return new Vector2(
                Mathf.Round(vector.x / precision) * precision,
                Mathf.Round(vector.y / precision) * precision
            );
        }

        public float GetPlayerTrustScore(int playerId)
        {
            return playerTrustScores.ContainsKey(playerId) ? playerTrustScores[playerId] : 1.0f;
        }

        public void ResetPlayerTrustScore(int playerId)
        {
            playerTrustScores[playerId] = 1.0f;
        }

        public Dictionary<int, float> GetAllTrustScores()
        {
            return new Dictionary<int, float>(playerTrustScores);
        }
    }

    // Data structures
    [System.Serializable]
    public class ValidationRule
    {
        public float maxMagnitude;
        public float maxChangeRate;
        public uint allowedButtons;
        public float frequencyLimit;
    }

    public enum ValidationViolation
    {
        ExcessiveMagnitude,
        ImpossiblePrecision,
        UnnaturalMovement,
        ExcessiveFrequency,
        ExcessiveChangeRate,
        DisallowedButtons,
        TooManySimultaneousInputs,
        ButtonMashing,
        OutOfBounds,
        Teleportation,
        InvalidTimestamp,
        ReplayAttack,
        ImpossibleCombination,
        SuspiciousCombination
    }
}