using UnityEngine;
using System;
using System.Collections.Generic;

namespace HiveAsteroids.Input.Controllers
{
    /// <summary>
    /// Dual analog stick controller for movement and camera control
    /// Supports simultaneous input, gesture detection, and customizable mappings
    /// </summary>
    public class DualAnalogStickController : MonoBehaviour
    {
        [Header("Stick Configuration")]
        [SerializeField] private StickFunction leftStickFunction = StickFunction.Movement;
        [SerializeField] private StickFunction rightStickFunction = StickFunction.Camera;
        [SerializeField] private bool stickSwapEnabled = false;
        [SerializeField] private bool simultaneousInputEnabled = true;

        [Header("Dead Zones")]
        [SerializeField] private float leftStickDeadZone = 0.15f;
        [SerializeField] private float rightStickDeadZone = 0.15f;
        [SerializeField] private float crossStickDeadZone = 0.1f;

        [Header("Sensitivity")]
        [SerializeField] private float leftStickSensitivity = 1.0f;
        [SerializeField] private float rightStickSensitivity = 1.0f;
        [SerializeField] private float movementAcceleration = 2.0f;
        [SerializeField] private float cameraAcceleration = 1.5f;

        [Header("Camera Settings")]
        [SerializeField] private Vector2 cameraSensitivity = new Vector2(2.0f, 1.5f);
        [SerializeField] private bool invertYAxis = false;
        [SerializeField] private AnimationCurve cameraResponseCurve = AnimationCurve.Linear(0, 0, 1, 1);

        [Header("Movement Settings")]
        [SerializeField] private float maxMovementSpeed = 10.0f;
        [SerializeField] private AnimationCurve movementResponseCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [SerializeField] private bool enableMovementSmoothing = true;
        [SerializeField] private float movementSmoothTime = 0.1f;

        [Header("Gesture Detection")]
        [SerializeField] private bool enableGestureDetection = true;
        [SerializeField] private float gestureThreshold = 0.7f;
        [SerializeField] private float gestureDuration = 0.5f;

        // Events
        public event Action<Vector3> OnMovementInput;
        public event Action<Vector2> OnCameraInput;
        public event Action<GestureType> OnDualStickGesture;
        public event Action<StickInput> OnLeftStickInput;
        public event Action<StickInput> OnRightStickInput;
        public event Action<CombinedInput> OnCombinedInput;

        // Input tracking
        private StickInput leftStickInput;
        private StickInput rightStickInput;
        private StickInput previousLeftStick;
        private StickInput previousRightStick;

        // Movement processing
        private Vector3 currentMovementVelocity;
        private Vector3 movementVelocitySmooth;

        // Camera processing
        private Vector2 currentCameraVelocity;
        private Vector2 cameraVelocitySmooth;

        // Gesture detection
        private List<GestureFrame> gestureHistory;
        private float lastGestureTime;

        // Configuration
        private DualAnalogConfiguration configuration;

        private void Awake()
        {
            InitializeConfiguration();
            InitializeGestureDetection();
        }

        private void Start()
        {
            // Subscribe to controller manager events
            var controllerManager = FindObjectOfType<MobileControllerManager>();
            if (controllerManager != null)
            {
                controllerManager.OnControllerInput += ProcessControllerInput;
            }
        }

        /// <summary>
        /// Initialize dual analog configuration
        /// </summary>
        private void InitializeConfiguration()
        {
            configuration = new DualAnalogConfiguration
            {
                leftStickFunction = leftStickFunction,
                rightStickFunction = rightStickFunction,
                stickSwapEnabled = stickSwapEnabled,
                simultaneousInputEnabled = simultaneousInputEnabled,
                crossStickDeadZone = crossStickDeadZone
            };
        }

        /// <summary>
        /// Initialize gesture detection system
        /// </summary>
        private void InitializeGestureDetection()
        {
            gestureHistory = new List<GestureFrame>();
        }

        /// <summary>
        /// Process controller input for dual analog sticks
        /// </summary>
        public void ProcessControllerInput(ControllerInput controllerInput)
        {
            // Store previous stick states
            previousLeftStick = leftStickInput;
            previousRightStick = rightStickInput;

            // Process individual stick inputs
            leftStickInput = ProcessStickInput(
                controllerInput.currentState.leftStick,
                StickType.LeftStick,
                leftStickDeadZone,
                leftStickSensitivity
            );

            rightStickInput = ProcessStickInput(
                controllerInput.currentState.rightStick,
                StickType.RightStick,
                rightStickDeadZone,
                rightStickSensitivity
            );

            // Handle stick swapping if enabled
            if (configuration.stickSwapEnabled)
            {
                var temp = leftStickInput;
                leftStickInput = rightStickInput;
                rightStickInput = temp;
            }

            // Process dual analog result
            var dualAnalogResult = ProcessDualAnalogInput();

            // Emit individual stick events
            OnLeftStickInput?.Invoke(leftStickInput);
            OnRightStickInput?.Invoke(rightStickInput);

            // Process movement and camera inputs
            ProcessMovementInput(dualAnalogResult.movementVector);
            ProcessCameraInput(dualAnalogResult.cameraVector);

            // Handle combined input
            if (configuration.simultaneousInputEnabled)
            {
                OnCombinedInput?.Invoke(dualAnalogResult.combinedInput);
            }

            // Detect gestures
            if (enableGestureDetection)
            {
                DetectAndProcessGestures();
            }
        }

        /// <summary>
        /// Process individual stick input
        /// </summary>
        private StickInput ProcessStickInput(Vector2 rawInput, StickType stickType, float deadZone, float sensitivity)
        {
            // Calculate magnitude and angle
            float magnitude = rawInput.magnitude;
            float angle = Mathf.Atan2(rawInput.y, rawInput.x) * Mathf.Rad2Deg;

            // Apply deadzone
            Vector2 processedInput = rawInput;
            if (magnitude < deadZone)
            {
                processedInput = Vector2.zero;
                magnitude = 0.0f;
            }
            else
            {
                // Normalize beyond deadzone
                float normalizedMagnitude = (magnitude - deadZone) / (1.0f - deadZone);
                Vector2 direction = rawInput.normalized;
                processedInput = direction * normalizedMagnitude * sensitivity;
            }

            // Calculate velocity for gesture detection
            Vector2 deltaFromPrevious = Vector2.zero;
            Vector2 inputVelocity = Vector2.zero;

            var previousStick = stickType == StickType.LeftStick ? previousLeftStick : previousRightStick;
            if (previousStick != null)
            {
                deltaFromPrevious = processedInput - previousStick.processedInput;
                inputVelocity = deltaFromPrevious / Time.deltaTime;
            }

            return new StickInput
            {
                stickType = stickType,
                rawInput = rawInput,
                processedInput = processedInput,
                magnitude = magnitude,
                angle = angle,
                deltaFromPrevious = deltaFromPrevious,
                inputVelocity = inputVelocity
            };
        }

        /// <summary>
        /// Process dual analog input combining both sticks
        /// </summary>
        private DualAnalogResult ProcessDualAnalogInput()
        {
            // Process movement stick (typically left stick)
            Vector3 movementInput = ProcessMovementStick(
                configuration.leftStickFunction == StickFunction.Movement ? leftStickInput : rightStickInput
            );

            // Process camera stick (typically right stick)
            Vector2 cameraInput = ProcessCameraStick(
                configuration.rightStickFunction == StickFunction.Camera ? rightStickInput : leftStickInput
            );

            // Handle simultaneous input
            CombinedInput combinedInput = null;
            if (configuration.simultaneousInputEnabled)
            {
                combinedInput = ProcessSimultaneousInput(leftStickInput, rightStickInput);
            }

            return new DualAnalogResult
            {
                leftStick = leftStickInput,
                rightStick = rightStickInput,
                movementVector = movementInput,
                cameraVector = cameraInput,
                combinedInput = combinedInput
            };
        }

        /// <summary>
        /// Process movement stick input
        /// </summary>
        private Vector3 ProcessMovementStick(StickInput stickInput)
        {
            if (stickInput == null || stickInput.magnitude == 0)
                return Vector3.zero;

            // Convert 2D stick input to 3D movement
            Vector3 movementVector = new Vector3(
                stickInput.processedInput.x,
                0.0f,
                stickInput.processedInput.y
            );

            // Apply movement response curve
            float curveValue = movementResponseCurve.Evaluate(stickInput.magnitude);
            movementVector = movementVector.normalized * curveValue;

            // Apply acceleration for high-magnitude inputs
            if (stickInput.magnitude > 0.8f)
            {
                float accelerationFactor = 1.0f + (stickInput.magnitude - 0.8f) * movementAcceleration;
                movementVector *= accelerationFactor;
            }

            // Apply maximum speed limit
            movementVector = Vector3.ClampMagnitude(movementVector, maxMovementSpeed);

            return movementVector;
        }

        /// <summary>
        /// Process camera stick input
        /// </summary>
        private Vector2 ProcessCameraStick(StickInput stickInput)
        {
            if (stickInput == null || stickInput.magnitude == 0)
                return Vector2.zero;

            // Apply camera sensitivity
            Vector2 cameraInput = new Vector2(
                stickInput.processedInput.x * cameraSensitivity.x,
                stickInput.processedInput.y * cameraSensitivity.y
            );

            // Apply camera response curve
            float curveValue = cameraResponseCurve.Evaluate(stickInput.magnitude);
            cameraInput = cameraInput.normalized * curveValue * stickInput.magnitude;

            // Apply acceleration for fast camera movement
            if (stickInput.magnitude > 0.8f)
            {
                float accelerationFactor = 1.0f + (stickInput.magnitude - 0.8f) * cameraAcceleration;
                cameraInput *= accelerationFactor;
            }

            // Invert Y axis if enabled
            if (invertYAxis)
            {
                cameraInput.y *= -1.0f;
            }

            return cameraInput;
        }

        /// <summary>
        /// Process simultaneous input from both sticks
        /// </summary>
        private CombinedInput ProcessSimultaneousInput(StickInput leftStick, StickInput rightStick)
        {
            if (leftStick == null || rightStick == null)
                return null;

            float combinedMagnitude = (leftStick.magnitude + rightStick.magnitude) / 2.0f;

            // Calculate contribution ratios
            float totalMagnitude = leftStick.magnitude + rightStick.magnitude;
            float leftContribution = totalMagnitude > 0 ? leftStick.magnitude / totalMagnitude : 0.5f;
            float rightContribution = totalMagnitude > 0 ? rightStick.magnitude / totalMagnitude : 0.5f;

            // Detect combined gestures
            GestureType gestureType = DetectDualStickGesture(leftStick, rightStick);

            return new CombinedInput
            {
                combinedMagnitude = combinedMagnitude,
                gestureType = gestureType,
                leftContribution = leftContribution,
                rightContribution = rightContribution
            };
        }

        /// <summary>
        /// Detect dual stick gestures
        /// </summary>
        private GestureType DetectDualStickGesture(StickInput leftStick, StickInput rightStick)
        {
            // Both sticks pushed forward - boost/dash
            if (leftStick.processedInput.y > gestureThreshold && rightStick.processedInput.y > gestureThreshold)
            {
                return GestureType.DualForward;
            }

            // Sticks pushed in opposite directions - spin/rotation
            float angleDifference = Mathf.Abs(leftStick.angle - rightStick.angle);
            if (angleDifference > 160 && angleDifference < 200)
            {
                return GestureType.OppositeDirection;
            }

            // Both sticks pulled back - brake/reverse
            if (leftStick.processedInput.y < -gestureThreshold && rightStick.processedInput.y < -gestureThreshold)
            {
                return GestureType.DualBackward;
            }

            // Synchronized circular motion - special ability
            if (DetectCircularMotion(leftStick) && DetectCircularMotion(rightStick))
            {
                return GestureType.DualCircular;
            }

            return GestureType.None;
        }

        /// <summary>
        /// Detect circular motion in stick input
        /// </summary>
        private bool DetectCircularMotion(StickInput stickInput)
        {
            if (stickInput.inputVelocity.magnitude < 2.0f)
                return false;

            // Check if the stick is moving in a circular pattern
            // This is a simplified implementation
            float velocityAngle = Mathf.Atan2(stickInput.inputVelocity.y, stickInput.inputVelocity.x) * Mathf.Rad2Deg;
            float positionAngle = stickInput.angle;
            float angleDiff = Mathf.Abs(Mathf.DeltaAngle(velocityAngle, positionAngle + 90));

            return angleDiff < 30; // Perpendicular motion indicates circular movement
        }

        /// <summary>
        /// Process movement input with smoothing
        /// </summary>
        private void ProcessMovementInput(Vector3 movementVector)
        {
            if (enableMovementSmoothing)
            {
                currentMovementVelocity = Vector3.SmoothDamp(
                    currentMovementVelocity,
                    movementVector,
                    ref movementVelocitySmooth,
                    movementSmoothTime
                );
            }
            else
            {
                currentMovementVelocity = movementVector;
            }

            OnMovementInput?.Invoke(currentMovementVelocity);
        }

        /// <summary>
        /// Process camera input with smoothing
        /// </summary>
        private void ProcessCameraInput(Vector2 cameraVector)
        {
            OnCameraInput?.Invoke(cameraVector);
        }

        /// <summary>
        /// Detect and process gestures
        /// </summary>
        private void DetectAndProcessGestures()
        {
            // Add current frame to gesture history
            var gestureFrame = new GestureFrame
            {
                timestamp = Time.time,
                leftStick = leftStickInput,
                rightStick = rightStickInput
            };

            gestureHistory.Add(gestureFrame);

            // Remove old frames
            gestureHistory.RemoveAll(frame => Time.time - frame.timestamp > gestureDuration);

            // Analyze gesture history for complex gestures
            var detectedGesture = AnalyzeGestureHistory();
            if (detectedGesture != GestureType.None && Time.time - lastGestureTime > gestureDuration)
            {
                OnDualStickGesture?.Invoke(detectedGesture);
                lastGestureTime = Time.time;
            }
        }

        /// <summary>
        /// Analyze gesture history for complex patterns
        /// </summary>
        private GestureType AnalyzeGestureHistory()
        {
            if (gestureHistory.Count < 3)
                return GestureType.None;

            // Check for rapid direction changes (zigzag pattern)
            int directionChanges = 0;
            for (int i = 1; i < gestureHistory.Count - 1; i++)
            {
                var prev = gestureHistory[i - 1];
                var curr = gestureHistory[i];
                var next = gestureHistory[i + 1];

                if (HasDirectionChange(prev.leftStick, curr.leftStick, next.leftStick) ||
                    HasDirectionChange(prev.rightStick, curr.rightStick, next.rightStick))
                {
                    directionChanges++;
                }
            }

            if (directionChanges >= 2)
            {
                return GestureType.Zigzag;
            }

            // Check for synchronized movement patterns
            if (CheckSynchronizedMovement())
            {
                return GestureType.Synchronized;
            }

            return GestureType.None;
        }

        /// <summary>
        /// Check if there's a direction change in stick movement
        /// </summary>
        private bool HasDirectionChange(StickInput prev, StickInput curr, StickInput next)
        {
            if (prev == null || curr == null || next == null)
                return false;

            var angle1 = Mathf.Atan2(curr.processedInput.y - prev.processedInput.y,
                                   curr.processedInput.x - prev.processedInput.x);
            var angle2 = Mathf.Atan2(next.processedInput.y - curr.processedInput.y,
                                   next.processedInput.x - curr.processedInput.x);

            var angleDiff = Mathf.Abs(Mathf.DeltaAngle(angle1 * Mathf.Rad2Deg, angle2 * Mathf.Rad2Deg));
            return angleDiff > 90; // Significant direction change
        }

        /// <summary>
        /// Check for synchronized movement between sticks
        /// </summary>
        private bool CheckSynchronizedMovement()
        {
            int synchronizedFrames = 0;

            for (int i = 0; i < gestureHistory.Count; i++)
            {
                var frame = gestureHistory[i];
                if (frame.leftStick != null && frame.rightStick != null)
                {
                    var angleDiff = Mathf.Abs(Mathf.DeltaAngle(frame.leftStick.angle, frame.rightStick.angle));
                    if (angleDiff < 30) // Sticks moving in similar direction
                    {
                        synchronizedFrames++;
                    }
                }
            }

            return synchronizedFrames >= gestureHistory.Count * 0.8f; // 80% of frames synchronized
        }

        // Public API methods
        public void SetStickFunction(StickType stickType, StickFunction function)
        {
            if (stickType == StickType.LeftStick)
                configuration.leftStickFunction = function;
            else
                configuration.rightStickFunction = function;
        }

        public void SetStickSwapEnabled(bool enabled)
        {
            configuration.stickSwapEnabled = enabled;
        }

        public void SetSimultaneousInputEnabled(bool enabled)
        {
            configuration.simultaneousInputEnabled = enabled;
        }

        public void SetDeadZone(StickType stickType, float deadZone)
        {
            if (stickType == StickType.LeftStick)
                leftStickDeadZone = Mathf.Clamp01(deadZone);
            else
                rightStickDeadZone = Mathf.Clamp01(deadZone);
        }

        public void SetSensitivity(StickType stickType, float sensitivity)
        {
            if (stickType == StickType.LeftStick)
                leftStickSensitivity = Mathf.Max(0.1f, sensitivity);
            else
                rightStickSensitivity = Mathf.Max(0.1f, sensitivity);
        }

        public void SetCameraSensitivity(Vector2 sensitivity)
        {
            cameraSensitivity = new Vector2(
                Mathf.Max(0.1f, sensitivity.x),
                Mathf.Max(0.1f, sensitivity.y)
            );
        }

        public void SetInvertYAxis(bool invert)
        {
            invertYAxis = invert;
        }

        public Vector3 GetCurrentMovementVector()
        {
            return currentMovementVelocity;
        }

        public Vector2 GetCurrentCameraVector()
        {
            return currentCameraVelocity;
        }

        public StickInput GetLeftStickInput()
        {
            return leftStickInput;
        }

        public StickInput GetRightStickInput()
        {
            return rightStickInput;
        }
    }

    // Supporting classes and enums
    public enum StickFunction
    {
        Movement, Camera, Weapon, Menu, Custom
    }

    public enum StickType
    {
        LeftStick, RightStick
    }

    public enum GestureType
    {
        None, DualForward, DualBackward, OppositeDirection, DualCircular,
        Zigzag, Synchronized, Custom
    }

    [System.Serializable]
    public class StickInput
    {
        public StickType stickType;
        public Vector2 rawInput;
        public Vector2 processedInput;
        public float magnitude;
        public float angle;
        public Vector2 deltaFromPrevious;
        public Vector2 inputVelocity;
    }

    [System.Serializable]
    public class DualAnalogResult
    {
        public StickInput leftStick;
        public StickInput rightStick;
        public Vector3 movementVector;
        public Vector2 cameraVector;
        public CombinedInput combinedInput;
    }

    [System.Serializable]
    public class CombinedInput
    {
        public float combinedMagnitude;
        public GestureType gestureType;
        public float leftContribution;
        public float rightContribution;
    }

    [System.Serializable]
    public class DualAnalogConfiguration
    {
        public StickFunction leftStickFunction;
        public StickFunction rightStickFunction;
        public bool stickSwapEnabled;
        public bool simultaneousInputEnabled;
        public float crossStickDeadZone;
    }

    [System.Serializable]
    public class GestureFrame
    {
        public float timestamp;
        public StickInput leftStick;
        public StickInput rightStick;
    }
}