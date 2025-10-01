using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroids.Input.Controllers
{
    /// <summary>
    /// Hybrid input manager for seamless switching between touch and controller inputs
    /// Supports simultaneous input methods with intelligent prioritization
    /// </summary>
    public class HybridInputManager : MonoBehaviour
    {
        [Header("Hybrid Input Configuration")]
        [SerializeField] private bool seamlessSwitching = true;
        [SerializeField] private float inputModeTimeout = 2.0f;
        [SerializeField] private bool showTransitionEffects = true;
        [SerializeField] private float transitionDuration = 0.3f;

        [Header("Input Priority")]
        [SerializeField] private int touchPriority = 1;
        [SerializeField] private int controllerPriority = 2;
        [SerializeField] private bool allowSimultaneousInput = true;

        [Header("UI Adaptation")]
        [SerializeField] private bool adaptUIForInputMode = true;
        [SerializeField] private float uiOpacityTransition = 0.5f;
        [SerializeField] private bool showInputPrompts = true;

        [Header("Performance")]
        [SerializeField] private float inputDetectionThreshold = 0.1f;
        [SerializeField] private int inputHistorySize = 10;

        // Events
        public event Action<InputMode, InputMode> OnInputModeChanged;
        public event Action<HybridInputState> OnHybridStateUpdated;
        public event Action<InputTransition> OnInputTransition;
        public event Action<UIAdaptationState> OnUIAdaptationChanged;

        // Current state
        private InputMode currentInputMode = InputMode.Touch;
        private InputMode lastActiveInputMode = InputMode.Touch;
        private Dictionary<InputMode, float> lastInputTime;
        private Dictionary<InputMode, int> inputPriority;

        // Input tracking
        private List<InputFrame> inputHistory;
        private TouchInputTracker touchTracker;
        private ControllerInputTracker controllerTracker;

        // Transition management
        private InputTransition currentTransition;
        private Coroutine transitionCoroutine;

        // UI adaptation
        private UIAdaptationState currentUIState;
        private Dictionary<InputMode, UIAdaptationState> uiStateCache;

        // Component references
        private MobileInputController touchInputController;
        private MobileControllerManager controllerManager;
        private ControllerButtonMapper buttonMapper;

        private void Awake()
        {
            InitializeHybridSystem();
        }

        private void Start()
        {
            FindAndConnectInputSystems();
            InitializeUIStates();
        }

        private void Update()
        {
            ProcessHybridInput();
            UpdateInputHistory();
        }

        /// <summary>
        /// Initialize the hybrid input system
        /// </summary>
        private void InitializeHybridSystem()
        {
            lastInputTime = new Dictionary<InputMode, float>
            {
                { InputMode.Touch, 0.0f },
                { InputMode.Controller, 0.0f },
                { InputMode.Hybrid, 0.0f }
            };

            inputPriority = new Dictionary<InputMode, int>
            {
                { InputMode.Touch, touchPriority },
                { InputMode.Controller, controllerPriority },
                { InputMode.Hybrid, Math.Max(touchPriority, controllerPriority) }
            };

            inputHistory = new List<InputFrame>();
            touchTracker = new TouchInputTracker();
            controllerTracker = new ControllerInputTracker();

            currentTransition = new InputTransition
            {
                isTransitioning = false,
                fromMode = InputMode.Touch,
                toMode = InputMode.Touch,
                transitionProgress = 1.0f
            };

            uiStateCache = new Dictionary<InputMode, UIAdaptationState>();
        }

        /// <summary>
        /// Find and connect to input systems
        /// </summary>
        private void FindAndConnectInputSystems()
        {
            touchInputController = FindObjectOfType<MobileInputController>();
            if (touchInputController != null)
            {
                touchInputController.OnTouchStart += () => RegisterInputActivity(InputMode.Touch);
                touchInputController.OnTap += (pos) => RegisterInputActivity(InputMode.Touch);
                touchInputController.OnDrag += (delta, pos) => RegisterInputActivity(InputMode.Touch);
            }

            controllerManager = FindObjectOfType<MobileControllerManager>();
            if (controllerManager != null)
            {
                controllerManager.OnControllerInput += (input) => RegisterInputActivity(InputMode.Controller);
                controllerManager.OnControllerConnected += OnControllerConnected;
                controllerManager.OnControllerDisconnected += OnControllerDisconnected;
                controllerManager.OnInputModeChanged += OnExternalInputModeChange;
            }

            buttonMapper = FindObjectOfType<ControllerButtonMapper>();
            if (buttonMapper != null)
            {
                buttonMapper.OnGameAction += (action, value, timestamp) => RegisterInputActivity(InputMode.Controller);
            }
        }

        /// <summary>
        /// Initialize UI adaptation states
        /// </summary>
        private void InitializeUIStates()
        {
            // Touch mode UI state
            uiStateCache[InputMode.Touch] = new UIAdaptationState
            {
                showTouchControls = true,
                showControllerPrompts = false,
                cursorVisible = false,
                touchControlsOpacity = 1.0f,
                controllerPromptsOpacity = 0.0f,
                uiScale = 1.0f,
                inputPromptStyle = InputPromptStyle.Touch
            };

            // Controller mode UI state
            uiStateCache[InputMode.Controller] = new UIAdaptationState
            {
                showTouchControls = false,
                showControllerPrompts = true,
                cursorVisible = true,
                touchControlsOpacity = 0.0f,
                controllerPromptsOpacity = 1.0f,
                uiScale = 1.1f,
                inputPromptStyle = InputPromptStyle.Controller
            };

            // Hybrid mode UI state
            uiStateCache[InputMode.Hybrid] = new UIAdaptationState
            {
                showTouchControls = true,
                showControllerPrompts = true,
                cursorVisible = true,
                touchControlsOpacity = 0.7f,
                controllerPromptsOpacity = 0.7f,
                uiScale = 1.0f,
                inputPromptStyle = InputPromptStyle.Hybrid
            };

            currentUIState = uiStateCache[currentInputMode];
        }

        /// <summary>
        /// Process hybrid input from all sources
        /// </summary>
        private void ProcessHybridInput()
        {
            float currentTime = Time.time;

            // Update input trackers
            touchTracker.Update(touchInputController);
            controllerTracker.Update(controllerManager);

            // Determine active input methods
            bool touchActive = touchTracker.IsActive(inputDetectionThreshold);
            bool controllerActive = controllerTracker.IsActive(inputDetectionThreshold);

            // Update last input times
            if (touchActive) lastInputTime[InputMode.Touch] = currentTime;
            if (controllerActive) lastInputTime[InputMode.Controller] = currentTime;

            // Determine primary input mode
            InputMode newInputMode = DeterminePrimaryInputMode(touchActive, controllerActive, currentTime);

            // Handle input mode transition
            if (newInputMode != currentInputMode)
            {
                TriggerInputModeTransition(currentInputMode, newInputMode);
            }

            // Create hybrid input state
            var hybridState = new HybridInputState
            {
                touchActive = touchActive,
                controllerActive = controllerActive,
                primaryInputMode = currentInputMode,
                inputTransition = currentTransition,
                uiAdaptation = currentUIState,
                inputConfidence = CalculateInputConfidence(touchActive, controllerActive),
                lastTouchTime = lastInputTime[InputMode.Touch],
                lastControllerTime = lastInputTime[InputMode.Controller]
            };

            OnHybridStateUpdated?.Invoke(hybridState);

            // Update transition progress
            UpdateTransitionProgress();
        }

        /// <summary>
        /// Determine the primary input mode based on active inputs
        /// </summary>
        private InputMode DeterminePrimaryInputMode(bool touchActive, bool controllerActive, float currentTime)
        {
            // Both inputs active
            if (touchActive && controllerActive)
            {
                if (allowSimultaneousInput)
                {
                    if (seamlessSwitching)
                    {
                        // Use most recently active input
                        float touchLastTime = lastInputTime[InputMode.Touch];
                        float controllerLastTime = lastInputTime[InputMode.Controller];

                        if (Math.Abs(touchLastTime - controllerLastTime) < 0.1f)
                        {
                            return InputMode.Hybrid;
                        }
                        else if (touchLastTime > controllerLastTime)
                        {
                            return InputMode.Touch;
                        }
                        else
                        {
                            return InputMode.Controller;
                        }
                    }
                    else
                    {
                        // Use priority-based selection
                        int touchPrio = inputPriority[InputMode.Touch];
                        int controllerPrio = inputPriority[InputMode.Controller];

                        return controllerPrio > touchPrio ? InputMode.Controller : InputMode.Touch;
                    }
                }
                else
                {
                    // Force single input mode based on priority
                    return inputPriority[InputMode.Controller] > inputPriority[InputMode.Touch]
                        ? InputMode.Controller : InputMode.Touch;
                }
            }
            // Only one input active
            else if (touchActive)
            {
                return InputMode.Touch;
            }
            else if (controllerActive)
            {
                return InputMode.Controller;
            }
            // No input active - check timeout
            else
            {
                float timeSinceTouch = currentTime - lastInputTime[InputMode.Touch];
                float timeSinceController = currentTime - lastInputTime[InputMode.Controller];

                if (timeSinceTouch < inputModeTimeout)
                {
                    return InputMode.Touch;
                }
                else if (timeSinceController < inputModeTimeout)
                {
                    return InputMode.Controller;
                }
                else
                {
                    return currentInputMode; // Keep current mode
                }
            }
        }

        /// <summary>
        /// Trigger input mode transition
        /// </summary>
        private void TriggerInputModeTransition(InputMode fromMode, InputMode toMode)
        {
            if (fromMode == toMode) return;

            // Stop existing transition
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
            }

            // Create new transition
            currentTransition = new InputTransition
            {
                isTransitioning = true,
                fromMode = fromMode,
                toMode = toMode,
                transitionProgress = 0.0f,
                transitionDuration = transitionDuration,
                startTime = Time.time
            };

            // Start transition coroutine
            if (showTransitionEffects)
            {
                transitionCoroutine = StartCoroutine(ProcessInputTransition());
            }
            else
            {
                CompleteTransition();
            }

            OnInputTransition?.Invoke(currentTransition);
        }

        /// <summary>
        /// Process input transition with smooth animation
        /// </summary>
        private System.Collections.IEnumerator ProcessInputTransition()
        {
            float startTime = Time.time;

            while (currentTransition.isTransitioning)
            {
                float elapsed = Time.time - startTime;
                currentTransition.transitionProgress = Mathf.Clamp01(elapsed / transitionDuration);

                // Interpolate UI state
                var fromUIState = uiStateCache[currentTransition.fromMode];
                var toUIState = uiStateCache[currentTransition.toMode];
                currentUIState = InterpolateUIStates(fromUIState, toUIState, currentTransition.transitionProgress);

                OnUIAdaptationChanged?.Invoke(currentUIState);

                if (currentTransition.transitionProgress >= 1.0f)
                {
                    CompleteTransition();
                    break;
                }

                yield return null;
            }
        }

        /// <summary>
        /// Complete the input mode transition
        /// </summary>
        private void CompleteTransition()
        {
            InputMode previousMode = currentInputMode;
            currentInputMode = currentTransition.toMode;
            lastActiveInputMode = previousMode;

            currentTransition.isTransitioning = false;
            currentTransition.transitionProgress = 1.0f;

            // Set final UI state
            currentUIState = uiStateCache[currentInputMode];
            OnUIAdaptationChanged?.Invoke(currentUIState);

            OnInputModeChanged?.Invoke(previousMode, currentInputMode);

            Debug.Log($"Input mode changed from {previousMode} to {currentInputMode}");
        }

        /// <summary>
        /// Update transition progress
        /// </summary>
        private void UpdateTransitionProgress()
        {
            if (currentTransition.isTransitioning)
            {
                float elapsed = Time.time - currentTransition.startTime;
                currentTransition.transitionProgress = Mathf.Clamp01(elapsed / currentTransition.transitionDuration);
            }
        }

        /// <summary>
        /// Interpolate between UI states
        /// </summary>
        private UIAdaptationState InterpolateUIStates(UIAdaptationState fromState, UIAdaptationState toState, float progress)
        {
            return new UIAdaptationState
            {
                showTouchControls = progress < 0.5f ? fromState.showTouchControls : toState.showTouchControls,
                showControllerPrompts = progress < 0.5f ? fromState.showControllerPrompts : toState.showControllerPrompts,
                cursorVisible = progress < 0.5f ? fromState.cursorVisible : toState.cursorVisible,
                touchControlsOpacity = Mathf.Lerp(fromState.touchControlsOpacity, toState.touchControlsOpacity, progress),
                controllerPromptsOpacity = Mathf.Lerp(fromState.controllerPromptsOpacity, toState.controllerPromptsOpacity, progress),
                uiScale = Mathf.Lerp(fromState.uiScale, toState.uiScale, progress),
                inputPromptStyle = progress < 0.5f ? fromState.inputPromptStyle : toState.inputPromptStyle
            };
        }

        /// <summary>
        /// Calculate input confidence based on activity
        /// </summary>
        private float CalculateInputConfidence(bool touchActive, bool controllerActive)
        {
            if (touchActive && controllerActive)
            {
                return 0.7f; // Lower confidence with conflicting inputs
            }
            else if (touchActive || controllerActive)
            {
                return 1.0f; // High confidence with single input
            }
            else
            {
                return 0.3f; // Low confidence with no input
            }
        }

        /// <summary>
        /// Register input activity for specific mode
        /// </summary>
        private void RegisterInputActivity(InputMode inputMode)
        {
            lastInputTime[inputMode] = Time.time;

            // Add to input history
            var inputFrame = new InputFrame
            {
                timestamp = Time.time,
                inputMode = inputMode,
                touchMagnitude = touchTracker.GetCurrentMagnitude(),
                controllerMagnitude = controllerTracker.GetCurrentMagnitude()
            };

            inputHistory.Add(inputFrame);

            // Limit history size
            if (inputHistory.Count > inputHistorySize)
            {
                inputHistory.RemoveAt(0);
            }
        }

        /// <summary>
        /// Update input history for analysis
        /// </summary>
        private void UpdateInputHistory()
        {
            // Remove old entries
            float cutoffTime = Time.time - inputModeTimeout;
            inputHistory.RemoveAll(frame => frame.timestamp < cutoffTime);
        }

        /// <summary>
        /// Handle controller connection
        /// </summary>
        private void OnControllerConnected(DetectedController controller)
        {
            if (seamlessSwitching && currentInputMode == InputMode.Touch)
            {
                // Don't automatically switch - wait for input
                Debug.Log($"Controller connected: {controller.deviceName}. Ready for input.");
            }
        }

        /// <summary>
        /// Handle controller disconnection
        /// </summary>
        private void OnControllerDisconnected(string controllerId)
        {
            if (currentInputMode == InputMode.Controller || currentInputMode == InputMode.Hybrid)
            {
                TriggerInputModeTransition(currentInputMode, InputMode.Touch);
                ShowControllerDisconnectedNotification();
            }
        }

        /// <summary>
        /// Handle external input mode changes
        /// </summary>
        private void OnExternalInputModeChange(InputMode previousMode, InputMode newMode)
        {
            if (newMode != currentInputMode)
            {
                TriggerInputModeTransition(currentInputMode, newMode);
            }
        }

        /// <summary>
        /// Show controller disconnected notification
        /// </summary>
        private void ShowControllerDisconnectedNotification()
        {
            // Implementation would show UI notification
            Debug.Log("Controller disconnected - switched to touch input");
        }

        // Public API methods
        public InputMode GetCurrentInputMode()
        {
            return currentInputMode;
        }

        public InputMode GetLastActiveInputMode()
        {
            return lastActiveInputMode;
        }

        public HybridInputState GetCurrentHybridState()
        {
            return new HybridInputState
            {
                touchActive = touchTracker.IsActive(inputDetectionThreshold),
                controllerActive = controllerTracker.IsActive(inputDetectionThreshold),
                primaryInputMode = currentInputMode,
                inputTransition = currentTransition,
                uiAdaptation = currentUIState,
                inputConfidence = CalculateInputConfidence(
                    touchTracker.IsActive(inputDetectionThreshold),
                    controllerTracker.IsActive(inputDetectionThreshold)
                ),
                lastTouchTime = lastInputTime[InputMode.Touch],
                lastControllerTime = lastInputTime[InputMode.Controller]
            };
        }

        public bool IsInTransition()
        {
            return currentTransition.isTransitioning;
        }

        public void ForceInputMode(InputMode inputMode)
        {
            TriggerInputModeTransition(currentInputMode, inputMode);
        }

        public void SetSeamlessSwitching(bool enabled)
        {
            seamlessSwitching = enabled;
        }

        public void SetInputPriority(InputMode inputMode, int priority)
        {
            inputPriority[inputMode] = priority;
        }

        public void SetAllowSimultaneousInput(bool allow)
        {
            allowSimultaneousInput = allow;
        }

        public UIAdaptationState GetUIStateForMode(InputMode inputMode)
        {
            return uiStateCache.ContainsKey(inputMode) ? uiStateCache[inputMode] : currentUIState;
        }

        public List<InputFrame> GetInputHistory()
        {
            return new List<InputFrame>(inputHistory);
        }

        public float GetTimeSinceLastInput(InputMode inputMode)
        {
            return Time.time - lastInputTime[inputMode];
        }
    }

    // Supporting classes
    public class TouchInputTracker
    {
        private float lastTouchMagnitude;
        private float lastActivityTime;

        public void Update(MobileInputController touchController)
        {
            if (touchController != null && touchController.IsTouching())
            {
                var touchPos = touchController.GetTouchPosition();
                lastTouchMagnitude = touchPos.magnitude;
                lastActivityTime = Time.time;
            }
            else
            {
                lastTouchMagnitude = 0.0f;
            }
        }

        public bool IsActive(float threshold)
        {
            return lastTouchMagnitude > threshold || (Time.time - lastActivityTime) < 0.1f;
        }

        public float GetCurrentMagnitude()
        {
            return lastTouchMagnitude;
        }
    }

    public class ControllerInputTracker
    {
        private float lastControllerMagnitude;
        private float lastActivityTime;

        public void Update(MobileControllerManager controllerManager)
        {
            if (controllerManager != null && controllerManager.IsControllerConnected())
            {
                // This would get actual controller input magnitude
                lastControllerMagnitude = 1.0f; // Simplified
                lastActivityTime = Time.time;
            }
            else
            {
                lastControllerMagnitude = 0.0f;
            }
        }

        public bool IsActive(float threshold)
        {
            return lastControllerMagnitude > threshold || (Time.time - lastActivityTime) < 0.1f;
        }

        public float GetCurrentMagnitude()
        {
            return lastControllerMagnitude;
        }
    }

    // Supporting data structures
    [System.Serializable]
    public class HybridInputState
    {
        public bool touchActive;
        public bool controllerActive;
        public InputMode primaryInputMode;
        public InputTransition inputTransition;
        public UIAdaptationState uiAdaptation;
        public float inputConfidence;
        public float lastTouchTime;
        public float lastControllerTime;
    }

    [System.Serializable]
    public class InputTransition
    {
        public bool isTransitioning;
        public InputMode fromMode;
        public InputMode toMode;
        public float transitionProgress;
        public float transitionDuration;
        public float startTime;
    }

    [System.Serializable]
    public class UIAdaptationState
    {
        public bool showTouchControls;
        public bool showControllerPrompts;
        public bool cursorVisible;
        public float touchControlsOpacity;
        public float controllerPromptsOpacity;
        public float uiScale;
        public InputPromptStyle inputPromptStyle;
    }

    [System.Serializable]
    public class InputFrame
    {
        public float timestamp;
        public InputMode inputMode;
        public float touchMagnitude;
        public float controllerMagnitude;
    }

    public enum InputPromptStyle
    {
        Touch, Controller, Hybrid
    }
}