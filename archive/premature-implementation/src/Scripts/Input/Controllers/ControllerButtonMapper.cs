using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroids.Input.Controllers
{
    /// <summary>
    /// Controller button mapping and customization system
    /// Supports multiple controller types with customizable mappings
    /// </summary>
    public class ControllerButtonMapper : MonoBehaviour
    {
        [Header("Mapping Configuration")]
        [SerializeField] private bool allowCustomMapping = true;
        [SerializeField] private bool showMappingUI = true;
        [SerializeField] private float bindingTimeout = 5.0f;

        [Header("Default Mappings")]
        [SerializeField] private ControllerButtonMapping xboxMapping;
        [SerializeField] private ControllerButtonMapping playstationMapping;
        [SerializeField] private ControllerButtonMapping switchMapping;
        [SerializeField] private ControllerButtonMapping genericMapping;

        // Events
        public event Action<GameAction, float, long> OnGameAction;
        public event Action<string> OnMappingChanged;
        public event Action<GameAction> OnBindingStarted;
        public event Action<GameAction, ControllerButton> OnBindingCompleted;
        public event Action OnBindingCancelled;

        // Current state
        private ControllerButtonMapping currentMapping;
        private Dictionary<ControllerType, ControllerButtonMapping> defaultMappings;
        private List<CustomButtonMapping> customMappings;
        private bool isInBindingMode = false;
        private GameAction currentBindingAction;
        private float bindingStartTime;

        // Input tracking
        private Dictionary<ControllerButton, bool> previousButtonStates;
        private Dictionary<ControllerButton, float> buttonHoldTimes;

        private void Awake()
        {
            InitializeDefaultMappings();
            InitializeCustomMappings();
            previousButtonStates = new Dictionary<ControllerButton, bool>();
            buttonHoldTimes = new Dictionary<ControllerButton, float>();
        }

        private void Start()
        {
            // Subscribe to controller manager
            var controllerManager = FindObjectOfType<MobileControllerManager>();
            if (controllerManager != null)
            {
                controllerManager.OnControllerInput += ProcessControllerInput;
                controllerManager.OnControllerConnected += OnControllerConnected;
            }
        }

        private void Update()
        {
            if (isInBindingMode && Time.time - bindingStartTime > bindingTimeout)
            {
                CancelBinding();
            }
        }

        /// <summary>
        /// Initialize default button mappings for different controller types
        /// </summary>
        private void InitializeDefaultMappings()
        {
            defaultMappings = new Dictionary<ControllerType, ControllerButtonMapping>();

            // Xbox Controller Mapping
            defaultMappings[ControllerType.XboxOne] = new ControllerButtonMapping
            {
                controllerType = ControllerType.XboxOne,
                primaryAction = ControllerButton.A,
                secondaryAction = ControllerButton.B,
                specialAction = ControllerButton.X,
                menuAction = ControllerButton.Y,
                pauseAction = ControllerButton.Start,
                leftBumperAction = GameAction.Shield,
                rightBumperAction = GameAction.Boost,
                leftTriggerAction = GameAction.Brake,
                rightTriggerAction = GameAction.Fire,
                dpadMappings = new Dictionary<DPadDirection, GameAction>
                {
                    { DPadDirection.Up, GameAction.WeaponSwitch },
                    { DPadDirection.Down, GameAction.SpecialAttack },
                    { DPadDirection.Left, GameAction.Dodge },
                    { DPadDirection.Right, GameAction.TargetLock }
                },
                stickClickMappings = new Dictionary<StickType, GameAction>
                {
                    { StickType.LeftStick, GameAction.CameraReset },
                    { StickType.RightStick, GameAction.ZoomIn }
                }
            };

            // PlayStation Controller Mapping
            defaultMappings[ControllerType.PlayStation4] = new ControllerButtonMapping
            {
                controllerType = ControllerType.PlayStation4,
                primaryAction = ControllerButton.X,
                secondaryAction = ControllerButton.A, // Circle
                specialAction = ControllerButton.Y, // Square
                menuAction = ControllerButton.B, // Triangle
                pauseAction = ControllerButton.Start, // Options
                leftBumperAction = GameAction.Shield,
                rightBumperAction = GameAction.Boost,
                leftTriggerAction = GameAction.Brake,
                rightTriggerAction = GameAction.Fire,
                dpadMappings = new Dictionary<DPadDirection, GameAction>
                {
                    { DPadDirection.Up, GameAction.WeaponSwitch },
                    { DPadDirection.Down, GameAction.SpecialAttack },
                    { DPadDirection.Left, GameAction.Dodge },
                    { DPadDirection.Right, GameAction.TargetLock }
                },
                stickClickMappings = new Dictionary<StickType, GameAction>
                {
                    { StickType.LeftStick, GameAction.CameraReset },
                    { StickType.RightStick, GameAction.ZoomIn }
                }
            };

            // Nintendo Switch Controller Mapping
            defaultMappings[ControllerType.Switch] = new ControllerButtonMapping
            {
                controllerType = ControllerType.Switch,
                primaryAction = ControllerButton.B, // A button on Switch
                secondaryAction = ControllerButton.A, // B button on Switch
                specialAction = ControllerButton.Y,
                menuAction = ControllerButton.X,
                pauseAction = ControllerButton.Start, // Plus
                leftBumperAction = GameAction.Shield,
                rightBumperAction = GameAction.Boost,
                leftTriggerAction = GameAction.Brake,
                rightTriggerAction = GameAction.Fire,
                dpadMappings = new Dictionary<DPadDirection, GameAction>
                {
                    { DPadDirection.Up, GameAction.WeaponSwitch },
                    { DPadDirection.Down, GameAction.SpecialAttack },
                    { DPadDirection.Left, GameAction.Dodge },
                    { DPadDirection.Right, GameAction.TargetLock }
                },
                stickClickMappings = new Dictionary<StickType, GameAction>
                {
                    { StickType.LeftStick, GameAction.CameraReset },
                    { StickType.RightStick, GameAction.ZoomIn }
                }
            };

            // Generic Controller Mapping
            defaultMappings[ControllerType.Generic] = new ControllerButtonMapping
            {
                controllerType = ControllerType.Generic,
                primaryAction = ControllerButton.A,
                secondaryAction = ControllerButton.B,
                specialAction = ControllerButton.X,
                menuAction = ControllerButton.Y,
                pauseAction = ControllerButton.Start,
                leftBumperAction = GameAction.Shield,
                rightBumperAction = GameAction.Boost,
                leftTriggerAction = GameAction.Brake,
                rightTriggerAction = GameAction.Fire,
                dpadMappings = new Dictionary<DPadDirection, GameAction>
                {
                    { DPadDirection.Up, GameAction.WeaponSwitch },
                    { DPadDirection.Down, GameAction.SpecialAttack },
                    { DPadDirection.Left, GameAction.Dodge },
                    { DPadDirection.Right, GameAction.TargetLock }
                },
                stickClickMappings = new Dictionary<StickType, GameAction>
                {
                    { StickType.LeftStick, GameAction.CameraReset },
                    { StickType.RightStick, GameAction.ZoomIn }
                }
            };
        }

        /// <summary>
        /// Initialize custom mappings from saved data
        /// </summary>
        private void InitializeCustomMappings()
        {
            customMappings = new List<CustomButtonMapping>();
            LoadCustomMappingsFromFile();
        }

        /// <summary>
        /// Handle controller connection and set appropriate mapping
        /// </summary>
        private void OnControllerConnected(DetectedController controller)
        {
            SetMappingForController(controller.controllerType);
        }

        /// <summary>
        /// Set button mapping for specific controller type
        /// </summary>
        public void SetMappingForController(ControllerType controllerType)
        {
            // First check for custom mapping
            var customMapping = customMappings.FirstOrDefault(m => m.controllerType == controllerType && m.isDefault);
            if (customMapping != null)
            {
                currentMapping = customMapping.mapping;
            }
            else if (defaultMappings.ContainsKey(controllerType))
            {
                currentMapping = defaultMappings[controllerType];
            }
            else
            {
                currentMapping = defaultMappings[ControllerType.Generic];
            }

            OnMappingChanged?.Invoke($"Mapping set for {controllerType}");
        }

        /// <summary>
        /// Process controller input and trigger game actions
        /// </summary>
        public void ProcessControllerInput(ControllerInput controllerInput)
        {
            if (currentMapping == null || isInBindingMode)
            {
                if (isInBindingMode)
                {
                    ProcessBindingInput(controllerInput);
                }
                return;
            }

            var buttonStates = ParseButtonStates(controllerInput.currentState.buttonStates);
            var actionInputs = ProcessButtonInput(controllerInput, buttonStates);

            // Process trigger inputs
            ProcessTriggerInput(controllerInput);

            // Emit game action events
            foreach (var actionInput in actionInputs)
            {
                OnGameAction?.Invoke(actionInput.action, actionInput.value, actionInput.timestamp);
            }

            // Update previous button states
            UpdatePreviousButtonStates(buttonStates);
        }

        /// <summary>
        /// Parse button states from raw button data
        /// </summary>
        private Dictionary<ControllerButton, bool> ParseButtonStates(uint buttonData)
        {
            var buttonStates = new Dictionary<ControllerButton, bool>();

            buttonStates[ControllerButton.A] = (buttonData & (1 << 0)) != 0;
            buttonStates[ControllerButton.B] = (buttonData & (1 << 1)) != 0;
            buttonStates[ControllerButton.X] = (buttonData & (1 << 2)) != 0;
            buttonStates[ControllerButton.Y] = (buttonData & (1 << 3)) != 0;
            buttonStates[ControllerButton.LeftBumper] = (buttonData & (1 << 4)) != 0;
            buttonStates[ControllerButton.RightBumper] = (buttonData & (1 << 5)) != 0;
            buttonStates[ControllerButton.Start] = (buttonData & (1 << 6)) != 0;
            buttonStates[ControllerButton.Select] = (buttonData & (1 << 7)) != 0;
            buttonStates[ControllerButton.LeftStick] = (buttonData & (1 << 8)) != 0;
            buttonStates[ControllerButton.RightStick] = (buttonData & (1 << 9)) != 0;
            buttonStates[ControllerButton.DPadUp] = (buttonData & (1 << 10)) != 0;
            buttonStates[ControllerButton.DPadDown] = (buttonData & (1 << 11)) != 0;
            buttonStates[ControllerButton.DPadLeft] = (buttonData & (1 << 12)) != 0;
            buttonStates[ControllerButton.DPadRight] = (buttonData & (1 << 13)) != 0;

            return buttonStates;
        }

        /// <summary>
        /// Process button input and generate game actions
        /// </summary>
        private List<GameActionInput> ProcessButtonInput(ControllerInput controllerInput, Dictionary<ControllerButton, bool> buttonStates)
        {
            var actionInputs = new List<GameActionInput>();
            var timestamp = controllerInput.inputTimestamp;

            // Process primary buttons
            if (IsButtonPressed(buttonStates, currentMapping.primaryAction))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = GameAction.Fire,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            if (IsButtonPressed(buttonStates, currentMapping.secondaryAction))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = GameAction.Shield,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            if (IsButtonPressed(buttonStates, currentMapping.specialAction))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = GameAction.SpecialAttack,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            if (IsButtonPressed(buttonStates, currentMapping.menuAction))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = GameAction.Menu,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            if (IsButtonPressed(buttonStates, currentMapping.pauseAction))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = GameAction.Pause,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            // Process bumper buttons
            if (IsButtonPressed(buttonStates, ControllerButton.LeftBumper))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.leftBumperAction,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            if (IsButtonPressed(buttonStates, ControllerButton.RightBumper))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.rightBumperAction,
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.Button
                });
            }

            // Process D-pad
            ProcessDPadInput(buttonStates, actionInputs, timestamp);

            // Process stick clicks
            ProcessStickClickInput(buttonStates, actionInputs, timestamp);

            return actionInputs;
        }

        /// <summary>
        /// Process D-pad input
        /// </summary>
        private void ProcessDPadInput(Dictionary<ControllerButton, bool> buttonStates, List<GameActionInput> actionInputs, long timestamp)
        {
            if (IsButtonPressed(buttonStates, ControllerButton.DPadUp) && currentMapping.dpadMappings.ContainsKey(DPadDirection.Up))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.dpadMappings[DPadDirection.Up],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.DPad
                });
            }

            if (IsButtonPressed(buttonStates, ControllerButton.DPadDown) && currentMapping.dpadMappings.ContainsKey(DPadDirection.Down))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.dpadMappings[DPadDirection.Down],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.DPad
                });
            }

            if (IsButtonPressed(buttonStates, ControllerButton.DPadLeft) && currentMapping.dpadMappings.ContainsKey(DPadDirection.Left))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.dpadMappings[DPadDirection.Left],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.DPad
                });
            }

            if (IsButtonPressed(buttonStates, ControllerButton.DPadRight) && currentMapping.dpadMappings.ContainsKey(DPadDirection.Right))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.dpadMappings[DPadDirection.Right],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.DPad
                });
            }
        }

        /// <summary>
        /// Process stick click input
        /// </summary>
        private void ProcessStickClickInput(Dictionary<ControllerButton, bool> buttonStates, List<GameActionInput> actionInputs, long timestamp)
        {
            if (IsButtonPressed(buttonStates, ControllerButton.LeftStick) && currentMapping.stickClickMappings.ContainsKey(StickType.LeftStick))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.stickClickMappings[StickType.LeftStick],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.StickClick
                });
            }

            if (IsButtonPressed(buttonStates, ControllerButton.RightStick) && currentMapping.stickClickMappings.ContainsKey(StickType.RightStick))
            {
                actionInputs.Add(new GameActionInput
                {
                    action = currentMapping.stickClickMappings[StickType.RightStick],
                    value = 1.0f,
                    timestamp = timestamp,
                    inputType = ActionInputType.StickClick
                });
            }
        }

        /// <summary>
        /// Process trigger input
        /// </summary>
        private void ProcessTriggerInput(ControllerInput controllerInput)
        {
            var timestamp = controllerInput.inputTimestamp;

            // Left trigger
            if (controllerInput.currentState.leftTrigger > 0.0f)
            {
                OnGameAction?.Invoke(
                    currentMapping.leftTriggerAction,
                    controllerInput.currentState.leftTrigger,
                    timestamp
                );
            }

            // Right trigger
            if (controllerInput.currentState.rightTrigger > 0.0f)
            {
                OnGameAction?.Invoke(
                    currentMapping.rightTriggerAction,
                    controllerInput.currentState.rightTrigger,
                    timestamp
                );
            }
        }

        /// <summary>
        /// Check if button was just pressed (not held)
        /// </summary>
        private bool IsButtonPressed(Dictionary<ControllerButton, bool> currentStates, ControllerButton button)
        {
            bool currentPressed = currentStates.ContainsKey(button) && currentStates[button];
            bool previousPressed = previousButtonStates.ContainsKey(button) && previousButtonStates[button];

            return currentPressed && !previousPressed;
        }

        /// <summary>
        /// Update previous button states for next frame
        /// </summary>
        private void UpdatePreviousButtonStates(Dictionary<ControllerButton, bool> currentStates)
        {
            previousButtonStates = new Dictionary<ControllerButton, bool>(currentStates);
        }

        /// <summary>
        /// Start button binding process for custom mapping
        /// </summary>
        public void StartButtonBinding(GameAction action)
        {
            if (!allowCustomMapping)
            {
                Debug.LogWarning("Custom mapping is disabled");
                return;
            }

            isInBindingMode = true;
            currentBindingAction = action;
            bindingStartTime = Time.time;

            OnBindingStarted?.Invoke(action);
        }

        /// <summary>
        /// Process input during binding mode
        /// </summary>
        private void ProcessBindingInput(ControllerInput controllerInput)
        {
            var buttonStates = ParseButtonStates(controllerInput.currentState.buttonStates);

            // Find the pressed button
            foreach (var buttonState in buttonStates)
            {
                if (IsButtonPressed(buttonStates, buttonState.Key))
                {
                    CompleteBinding(buttonState.Key);
                    return;
                }
            }

            // Check for cancel binding (escape/back button)
            if (IsButtonPressed(buttonStates, ControllerButton.Select))
            {
                CancelBinding();
            }
        }

        /// <summary>
        /// Complete button binding
        /// </summary>
        private void CompleteBinding(ControllerButton button)
        {
            if (currentMapping != null)
            {
                // Update the mapping
                UpdateMappingForAction(currentBindingAction, button);

                OnBindingCompleted?.Invoke(currentBindingAction, button);
            }

            ExitBindingMode();
        }

        /// <summary>
        /// Cancel button binding
        /// </summary>
        private void CancelBinding()
        {
            OnBindingCancelled?.Invoke();
            ExitBindingMode();
        }

        /// <summary>
        /// Exit binding mode
        /// </summary>
        private void ExitBindingMode()
        {
            isInBindingMode = false;
            currentBindingAction = GameAction.Fire; // Reset to default
        }

        /// <summary>
        /// Update mapping for specific action
        /// </summary>
        private void UpdateMappingForAction(GameAction action, ControllerButton button)
        {
            switch (action)
            {
                case GameAction.Fire:
                    currentMapping.primaryAction = button;
                    break;
                case GameAction.Shield:
                    currentMapping.secondaryAction = button;
                    break;
                case GameAction.SpecialAttack:
                    currentMapping.specialAction = button;
                    break;
                case GameAction.Menu:
                    currentMapping.menuAction = button;
                    break;
                case GameAction.Pause:
                    currentMapping.pauseAction = button;
                    break;
                case GameAction.Boost:
                    currentMapping.rightBumperAction = action;
                    break;
                // Add more mappings as needed
            }
        }

        /// <summary>
        /// Save custom mapping
        /// </summary>
        public void SaveCustomMapping(string name)
        {
            if (currentMapping == null)
                return;

            var customMapping = new CustomButtonMapping
            {
                name = name,
                controllerType = currentMapping.controllerType,
                mapping = DeepCopyMapping(currentMapping),
                userId = GetCurrentUserId(),
                creationDate = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                isDefault = false
            };

            customMappings.Add(customMapping);
            SaveCustomMappingsToFile();

            OnMappingChanged?.Invoke($"Custom mapping '{name}' saved");
        }

        /// <summary>
        /// Load custom mapping by name
        /// </summary>
        public bool LoadCustomMapping(string name)
        {
            var mapping = customMappings.FirstOrDefault(m => m.name == name);
            if (mapping != null)
            {
                currentMapping = DeepCopyMapping(mapping.mapping);
                OnMappingChanged?.Invoke($"Custom mapping '{name}' loaded");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Get list of custom mapping names
        /// </summary>
        public List<string> GetCustomMappingNames()
        {
            return customMappings.Select(m => m.name).ToList();
        }

        /// <summary>
        /// Reset to default mapping for current controller type
        /// </summary>
        public void ResetToDefaultMapping()
        {
            if (currentMapping != null && defaultMappings.ContainsKey(currentMapping.controllerType))
            {
                currentMapping = DeepCopyMapping(defaultMappings[currentMapping.controllerType]);
                OnMappingChanged?.Invoke("Reset to default mapping");
            }
        }

        // Helper methods
        private ControllerButtonMapping DeepCopyMapping(ControllerButtonMapping original)
        {
            // Implementation would create a deep copy of the mapping
            // Simplified for brevity
            return new ControllerButtonMapping
            {
                controllerType = original.controllerType,
                primaryAction = original.primaryAction,
                secondaryAction = original.secondaryAction,
                specialAction = original.specialAction,
                menuAction = original.menuAction,
                pauseAction = original.pauseAction,
                leftBumperAction = original.leftBumperAction,
                rightBumperAction = original.rightBumperAction,
                leftTriggerAction = original.leftTriggerAction,
                rightTriggerAction = original.rightTriggerAction,
                dpadMappings = new Dictionary<DPadDirection, GameAction>(original.dpadMappings),
                stickClickMappings = new Dictionary<StickType, GameAction>(original.stickClickMappings)
            };
        }

        private void LoadCustomMappingsFromFile()
        {
            // Implementation would load from PlayerPrefs or file system
        }

        private void SaveCustomMappingsToFile()
        {
            // Implementation would save to PlayerPrefs or file system
        }

        private string GetCurrentUserId()
        {
            // Implementation would get current user ID
            return "default_user";
        }

        // Public API
        public ControllerButtonMapping GetCurrentMapping()
        {
            return currentMapping;
        }

        public bool IsInBindingMode()
        {
            return isInBindingMode;
        }

        public GameAction GetCurrentBindingAction()
        {
            return currentBindingAction;
        }
    }

    // Supporting classes and enums
    public enum ControllerButton
    {
        A, B, X, Y, Start, Select, LeftBumper, RightBumper,
        LeftStick, RightStick, DPadUp, DPadDown, DPadLeft, DPadRight,
        Home, Share, Touchpad
    }

    public enum GameAction
    {
        Fire, Shield, Boost, SpecialAttack, Dodge, Menu, Pause,
        Thrust, Brake, TargetLock, WeaponSwitch, AbilityActivate,
        CameraReset, ZoomIn, ZoomOut, Map, Scoreboard
    }

    public enum DPadDirection
    {
        Up, Down, Left, Right
    }

    public enum ActionInputType
    {
        Button, Trigger, DPad, StickClick
    }

    [System.Serializable]
    public class ControllerButtonMapping
    {
        public ControllerType controllerType;
        public ControllerButton primaryAction;
        public ControllerButton secondaryAction;
        public ControllerButton specialAction;
        public ControllerButton menuAction;
        public ControllerButton pauseAction;
        public GameAction leftBumperAction;
        public GameAction rightBumperAction;
        public GameAction leftTriggerAction;
        public GameAction rightTriggerAction;
        public Dictionary<DPadDirection, GameAction> dpadMappings;
        public Dictionary<StickType, GameAction> stickClickMappings;
    }

    [System.Serializable]
    public class CustomButtonMapping
    {
        public string name;
        public ControllerType controllerType;
        public ControllerButtonMapping mapping;
        public string userId;
        public long creationDate;
        public bool isDefault;
    }

    [System.Serializable]
    public class GameActionInput
    {
        public GameAction action;
        public float value;
        public long timestamp;
        public ActionInputType inputType;
    }
}