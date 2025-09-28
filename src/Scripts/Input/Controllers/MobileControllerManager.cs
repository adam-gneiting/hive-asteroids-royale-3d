using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiveAsteroids.Input.Controllers
{
    /// <summary>
    /// Comprehensive mobile controller management system for "Hive Asteroids Royale 3D"
    /// Supports Xbox, PlayStation, Nintendo Switch, and generic mobile controllers
    /// </summary>
    public class MobileControllerManager : MonoBehaviour
    {
        [Header("Controller Detection")]
        [SerializeField] private float detectionInterval = 1.0f;
        [SerializeField] private bool autoDetection = true;
        [SerializeField] private bool autoSwitching = true;

        [Header("Haptic Feedback")]
        [SerializeField] private bool hapticEnabled = true;
        [SerializeField] private float hapticIntensity = 1.0f;

        [Header("Battery Monitoring")]
        [SerializeField] private bool batteryMonitoring = true;
        [SerializeField] private float batteryCheckInterval = 30.0f;

        // Events
        public event System.Action<DetectedController> OnControllerConnected;
        public event System.Action<string> OnControllerDisconnected;
        public event System.Action<InputMode, InputMode> OnInputModeChanged;
        public event System.Action<string, float> OnBatteryLevelChanged;
        public event System.Action<ControllerInput> OnControllerInput;

        // Controller management
        private Dictionary<string, DetectedController> connectedControllers;
        private Dictionary<string, ControllerInput> controllerInputs;
        private Dictionary<ControllerType, ControllerProfile> controllerProfiles;

        // Input processing
        private HybridInputManager hybridInputManager;
        private ControllerInputProcessor inputProcessor;
        private HapticFeedbackSystem hapticSystem;
        private ButtonMappingSystem buttonMappingSystem;

        // State tracking
        private InputMode currentInputMode = InputMode.Touch;
        private DetectedController primaryController;
        private float lastDetectionTime;
        private float lastBatteryCheckTime;

        private void Awake()
        {
            InitializeComponents();
            SetupControllerProfiles();
        }

        private void OnEnable()
        {
            EnableInputSystemCallbacks();
        }

        private void OnDisable()
        {
            DisableInputSystemCallbacks();
        }

        private void Update()
        {
            if (autoDetection && Time.time - lastDetectionTime > detectionInterval)
            {
                DetectControllers();
                lastDetectionTime = Time.time;
            }

            if (batteryMonitoring && Time.time - lastBatteryCheckTime > batteryCheckInterval)
            {
                CheckBatteryLevels();
                lastBatteryCheckTime = Time.time;
            }

            ProcessControllerInputs();
        }

        /// <summary>
        /// Initialize controller management components
        /// </summary>
        private void InitializeComponents()
        {
            connectedControllers = new Dictionary<string, DetectedController>();
            controllerInputs = new Dictionary<string, ControllerInput>();
            controllerProfiles = new Dictionary<ControllerType, ControllerProfile>();

            hybridInputManager = new HybridInputManager();
            inputProcessor = new ControllerInputProcessor();
            hapticSystem = new HapticFeedbackSystem();
            buttonMappingSystem = new ButtonMappingSystem();

            hybridInputManager.OnInputModeChanged += HandleInputModeChange;
        }

        /// <summary>
        /// Setup controller profiles for different controller types
        /// </summary>
        private void SetupControllerProfiles()
        {
            // Xbox Controller Profile
            controllerProfiles[ControllerType.XboxOne] = new ControllerProfile
            {
                name = "Xbox Controller",
                controllerType = ControllerType.XboxOne,
                buttonLayout = CreateXboxButtonLayout(),
                hapticCapabilities = new HapticCapabilities
                {
                    hasLeftMotor = true,
                    hasRightMotor = true,
                    supportsVariableIntensity = true,
                    maxFrequency = 100.0f,
                    latency = 10
                },
                batteryCapabilities = new BatteryCapabilities
                {
                    supportsBatteryLevel = true,
                    supportsChargingState = false
                }
            };

            // PlayStation Controller Profile
            controllerProfiles[ControllerType.PlayStation4] = new ControllerProfile
            {
                name = "PlayStation Controller",
                controllerType = ControllerType.PlayStation4,
                buttonLayout = CreatePlayStationButtonLayout(),
                hapticCapabilities = new HapticCapabilities
                {
                    hasLeftMotor = true,
                    hasRightMotor = true,
                    supportsVariableIntensity = true,
                    maxFrequency = 1000.0f,
                    latency = 8
                },
                batteryCapabilities = new BatteryCapabilities
                {
                    supportsBatteryLevel = true,
                    supportsChargingState = true
                }
            };

            // Nintendo Switch Pro Controller Profile
            controllerProfiles[ControllerType.Switch] = new ControllerProfile
            {
                name = "Nintendo Switch Pro Controller",
                controllerType = ControllerType.Switch,
                buttonLayout = CreateSwitchButtonLayout(),
                hapticCapabilities = new HapticCapabilities
                {
                    hasLeftMotor = true,
                    hasRightMotor = true,
                    supportsVariableIntensity = false,
                    maxFrequency = 320.0f,
                    latency = 12
                },
                batteryCapabilities = new BatteryCapabilities
                {
                    supportsBatteryLevel = true,
                    supportsChargingState = false
                }
            };

            // MFi Controller Profile
            controllerProfiles[ControllerType.MFi] = new ControllerProfile
            {
                name = "MFi Controller",
                controllerType = ControllerType.MFi,
                buttonLayout = CreateMFiButtonLayout(),
                hapticCapabilities = new HapticCapabilities
                {
                    hasLeftMotor = false,
                    hasRightMotor = false,
                    supportsVariableIntensity = false,
                    maxFrequency = 0.0f,
                    latency = 0
                },
                batteryCapabilities = new BatteryCapabilities
                {
                    supportsBatteryLevel = false,
                    supportsChargingState = false
                }
            };
        }

        /// <summary>
        /// Enable Input System callbacks for controller events
        /// </summary>
        private void EnableInputSystemCallbacks()
        {
            InputSystem.onDeviceChange += OnInputDeviceChange;
            InputSystem.onActionChange += OnInputActionChange;
        }

        /// <summary>
        /// Disable Input System callbacks
        /// </summary>
        private void DisableInputSystemCallbacks()
        {
            InputSystem.onDeviceChange -= OnInputDeviceChange;
            InputSystem.onActionChange -= OnInputActionChange;
        }

        /// <summary>
        /// Handle Input System device changes
        /// </summary>
        private void OnInputDeviceChange(InputDevice device, InputDeviceChange change)
        {
            switch (change)
            {
                case InputDeviceChange.Added:
                    HandleDeviceAdded(device);
                    break;
                case InputDeviceChange.Removed:
                    HandleDeviceRemoved(device);
                    break;
                case InputDeviceChange.Disconnected:
                    HandleDeviceDisconnected(device);
                    break;
                case InputDeviceChange.Reconnected:
                    HandleDeviceReconnected(device);
                    break;
            }
        }

        /// <summary>
        /// Handle Input System action changes
        /// </summary>
        private void OnInputActionChange(object obj, InputActionChange change)
        {
            // Handle input action state changes if needed
        }

        /// <summary>
        /// Detect available controllers
        /// </summary>
        public void DetectControllers()
        {
            var inputDevices = InputSystem.devices;

            foreach (var device in inputDevices)
            {
                if (IsGamepadDevice(device) && !connectedControllers.ContainsKey(device.deviceId.ToString()))
                {
                    var detectedController = CreateDetectedController(device);
                    if (ValidateController(detectedController))
                    {
                        AddController(detectedController);
                    }
                }
            }
        }

        /// <summary>
        /// Check if device is a gamepad
        /// </summary>
        private bool IsGamepadDevice(InputDevice device)
        {
            return device is Gamepad ||
                   device.description.interfaceName.Contains("Gamepad") ||
                   device.description.interfaceName.Contains("Controller");
        }

        /// <summary>
        /// Create detected controller from input device
        /// </summary>
        private DetectedController CreateDetectedController(InputDevice device)
        {
            var controllerType = DetermineControllerType(device);
            var connectionType = DetermineConnectionType(device);

            return new DetectedController
            {
                deviceId = device.deviceId.ToString(),
                deviceName = device.name,
                controllerType = controllerType,
                connectionType = connectionType,
                profile = controllerProfiles.ContainsKey(controllerType) ? controllerProfiles[controllerType] : null,
                isAuthenticated = true,
                batterySupported = controllerProfiles.ContainsKey(controllerType) ?
                    controllerProfiles[controllerType].batteryCapabilities.supportsBatteryLevel : false,
                hapticSupported = controllerProfiles.ContainsKey(controllerType) ?
                    controllerProfiles[controllerType].hapticCapabilities.hasLeftMotor ||
                    controllerProfiles[controllerType].hapticCapabilities.hasRightMotor : false
            };
        }

        /// <summary>
        /// Determine controller type from device
        /// </summary>
        private ControllerType DetermineControllerType(InputDevice device)
        {
            var deviceName = device.name.ToLower();
            var description = device.description.product?.ToLower() ?? "";

            if (deviceName.Contains("xbox") || description.Contains("xbox"))
            {
                return ControllerType.XboxOne;
            }
            else if (deviceName.Contains("playstation") || deviceName.Contains("dualshock") ||
                     deviceName.Contains("dualsense") || description.Contains("sony"))
            {
                return ControllerType.PlayStation4;
            }
            else if (deviceName.Contains("switch") || deviceName.Contains("nintendo") ||
                     description.Contains("nintendo"))
            {
                return ControllerType.Switch;
            }
            else if (Application.platform == RuntimePlatform.IPhonePlayer &&
                     device.description.interfaceName.Contains("GCController"))
            {
                return ControllerType.MFi;
            }
            else if (Application.platform == RuntimePlatform.Android &&
                     device.description.interfaceName.Contains("HID"))
            {
                return ControllerType.AndroidHID;
            }

            return ControllerType.Generic;
        }

        /// <summary>
        /// Determine connection type from device
        /// </summary>
        private ControllerConnectionType DetermineConnectionType(InputDevice device)
        {
            var interfaceName = device.description.interfaceName?.ToLower() ?? "";

            if (interfaceName.Contains("bluetooth") || interfaceName.Contains("wireless"))
            {
                return ControllerConnectionType.Bluetooth;
            }
            else if (interfaceName.Contains("usb") || interfaceName.Contains("wired"))
            {
                return ControllerConnectionType.USB;
            }

            return ControllerConnectionType.Unknown;
        }

        /// <summary>
        /// Validate controller capabilities
        /// </summary>
        private bool ValidateController(DetectedController controller)
        {
            if (controller.profile == null)
            {
                Debug.LogWarning($"Controller {controller.deviceName} has no profile, using generic");
                return true; // Allow generic controllers
            }

            // Check for minimum required inputs
            // This game requires dual analog sticks and at least 4 buttons
            return true; // Simplified validation for now
        }

        /// <summary>
        /// Add controller to connected list
        /// </summary>
        private void AddController(DetectedController controller)
        {
            connectedControllers[controller.deviceId] = controller;

            // Initialize haptic system for controller
            if (controller.hapticSupported && hapticEnabled)
            {
                hapticSystem.InitializeForController(controller);
            }

            // Set as primary controller if none exists
            if (primaryController == null)
            {
                SetPrimaryController(controller);
            }

            OnControllerConnected?.Invoke(controller);
            Debug.Log($"Controller connected: {controller.deviceName} ({controller.controllerType})");
        }

        /// <summary>
        /// Remove controller from connected list
        /// </summary>
        private void RemoveController(string deviceId)
        {
            if (connectedControllers.TryGetValue(deviceId, out var controller))
            {
                connectedControllers.Remove(deviceId);
                controllerInputs.Remove(deviceId);

                // Find new primary controller if this was primary
                if (primaryController?.deviceId == deviceId)
                {
                    primaryController = connectedControllers.Values.FirstOrDefault();
                    if (primaryController == null && autoSwitching)
                    {
                        SwitchToTouchInput();
                    }
                }

                OnControllerDisconnected?.Invoke(deviceId);
                Debug.Log($"Controller disconnected: {controller.deviceName}");
            }
        }

        /// <summary>
        /// Set primary controller for input
        /// </summary>
        public void SetPrimaryController(DetectedController controller)
        {
            primaryController = controller;

            if (autoSwitching && currentInputMode == InputMode.Touch)
            {
                SwitchToControllerInput();
            }
        }

        /// <summary>
        /// Process inputs from all connected controllers
        /// </summary>
        private void ProcessControllerInputs()
        {
            foreach (var controller in connectedControllers.Values)
            {
                var device = InputSystem.GetDevice(controller.deviceId);
                if (device is Gamepad gamepad)
                {
                    var rawInput = ReadRawControllerInput(gamepad);
                    var processedInput = inputProcessor.ProcessControllerInput(rawInput, controller);

                    controllerInputs[controller.deviceId] = processedInput;

                    // If this is the primary controller, emit input event
                    if (controller.deviceId == primaryController?.deviceId)
                    {
                        OnControllerInput?.Invoke(processedInput);
                    }
                }
            }
        }

        /// <summary>
        /// Read raw input from gamepad
        /// </summary>
        private RawControllerData ReadRawControllerInput(Gamepad gamepad)
        {
            return new RawControllerData
            {
                deviceId = gamepad.deviceId,
                leftStickX = gamepad.leftStick.x.ReadValue(),
                leftStickY = gamepad.leftStick.y.ReadValue(),
                rightStickX = gamepad.rightStick.x.ReadValue(),
                rightStickY = gamepad.rightStick.y.ReadValue(),
                leftTrigger = gamepad.leftTrigger.ReadValue(),
                rightTrigger = gamepad.rightTrigger.ReadValue(),
                buttonData = ReadButtonStates(gamepad),
                batteryLevel = ReadBatteryLevel(gamepad),
                isConnected = gamepad.added,
                signalStrength = 1.0f // Simplified
            };
        }

        /// <summary>
        /// Read button states from gamepad
        /// </summary>
        private uint ReadButtonStates(Gamepad gamepad)
        {
            uint buttonStates = 0;

            if (gamepad.aButton.isPressed) buttonStates |= (1 << 0);
            if (gamepad.bButton.isPressed) buttonStates |= (1 << 1);
            if (gamepad.xButton.isPressed) buttonStates |= (1 << 2);
            if (gamepad.yButton.isPressed) buttonStates |= (1 << 3);
            if (gamepad.leftShoulder.isPressed) buttonStates |= (1 << 4);
            if (gamepad.rightShoulder.isPressed) buttonStates |= (1 << 5);
            if (gamepad.startButton.isPressed) buttonStates |= (1 << 6);
            if (gamepad.selectButton.isPressed) buttonStates |= (1 << 7);
            if (gamepad.leftStickButton.isPressed) buttonStates |= (1 << 8);
            if (gamepad.rightStickButton.isPressed) buttonStates |= (1 << 9);
            if (gamepad.dpad.up.isPressed) buttonStates |= (1 << 10);
            if (gamepad.dpad.down.isPressed) buttonStates |= (1 << 11);
            if (gamepad.dpad.left.isPressed) buttonStates |= (1 << 12);
            if (gamepad.dpad.right.isPressed) buttonStates |= (1 << 13);

            return buttonStates;
        }

        /// <summary>
        /// Read battery level from gamepad (if supported)
        /// </summary>
        private float ReadBatteryLevel(Gamepad gamepad)
        {
            // This would need platform-specific implementation
            // For now, return a placeholder value
            return 1.0f;
        }

        /// <summary>
        /// Check battery levels for all controllers
        /// </summary>
        private void CheckBatteryLevels()
        {
            foreach (var controller in connectedControllers.Values)
            {
                if (controller.batterySupported)
                {
                    var device = InputSystem.GetDevice(controller.deviceId);
                    if (device is Gamepad gamepad)
                    {
                        var batteryLevel = ReadBatteryLevel(gamepad);
                        OnBatteryLevelChanged?.Invoke(controller.deviceId, batteryLevel);
                    }
                }
            }
        }

        /// <summary>
        /// Switch to controller input mode
        /// </summary>
        public void SwitchToControllerInput()
        {
            if (currentInputMode != InputMode.Controller)
            {
                var previousMode = currentInputMode;
                currentInputMode = InputMode.Controller;
                OnInputModeChanged?.Invoke(previousMode, currentInputMode);
            }
        }

        /// <summary>
        /// Switch to touch input mode
        /// </summary>
        public void SwitchToTouchInput()
        {
            if (currentInputMode != InputMode.Touch)
            {
                var previousMode = currentInputMode;
                currentInputMode = InputMode.Touch;
                OnInputModeChanged?.Invoke(previousMode, currentInputMode);
            }
        }

        /// <summary>
        /// Switch to hybrid input mode
        /// </summary>
        public void SwitchToHybridInput()
        {
            if (currentInputMode != InputMode.Hybrid)
            {
                var previousMode = currentInputMode;
                currentInputMode = InputMode.Hybrid;
                OnInputModeChanged?.Invoke(previousMode, currentInputMode);
            }
        }

        /// <summary>
        /// Handle input mode change
        /// </summary>
        private void HandleInputModeChange(InputMode previousMode, InputMode newMode)
        {
            Debug.Log($"Input mode changed from {previousMode} to {newMode}");
        }

        /// <summary>
        /// Trigger haptic feedback
        /// </summary>
        public void TriggerHapticFeedback(GameEvent gameEvent, float intensity = 1.0f)
        {
            if (hapticEnabled && primaryController?.hapticSupported == true)
            {
                hapticSystem.TriggerHapticFeedback(gameEvent, intensity);
            }
        }

        /// <summary>
        /// Handle device added
        /// </summary>
        private void HandleDeviceAdded(InputDevice device)
        {
            if (IsGamepadDevice(device))
            {
                var detectedController = CreateDetectedController(device);
                if (ValidateController(detectedController))
                {
                    AddController(detectedController);
                }
            }
        }

        /// <summary>
        /// Handle device removed
        /// </summary>
        private void HandleDeviceRemoved(InputDevice device)
        {
            RemoveController(device.deviceId.ToString());
        }

        /// <summary>
        /// Handle device disconnected
        /// </summary>
        private void HandleDeviceDisconnected(InputDevice device)
        {
            RemoveController(device.deviceId.ToString());
        }

        /// <summary>
        /// Handle device reconnected
        /// </summary>
        private void HandleDeviceReconnected(InputDevice device)
        {
            if (IsGamepadDevice(device))
            {
                var detectedController = CreateDetectedController(device);
                if (ValidateController(detectedController))
                {
                    AddController(detectedController);
                }
            }
        }

        // Helper methods for creating button layouts
        private ButtonLayoutConfig CreateXboxButtonLayout()
        {
            return new ButtonLayoutConfig(); // Implementation would go here
        }

        private ButtonLayoutConfig CreatePlayStationButtonLayout()
        {
            return new ButtonLayoutConfig(); // Implementation would go here
        }

        private ButtonLayoutConfig CreateSwitchButtonLayout()
        {
            return new ButtonLayoutConfig(); // Implementation would go here
        }

        private ButtonLayoutConfig CreateMFiButtonLayout()
        {
            return new ButtonLayoutConfig(); // Implementation would go here
        }

        // Public API
        public List<DetectedController> GetConnectedControllers()
        {
            return connectedControllers.Values.ToList();
        }

        public DetectedController GetPrimaryController()
        {
            return primaryController;
        }

        public InputMode GetCurrentInputMode()
        {
            return currentInputMode;
        }

        public bool IsControllerConnected()
        {
            return connectedControllers.Count > 0;
        }

        public void SetHapticEnabled(bool enabled)
        {
            hapticEnabled = enabled;
        }

        public void SetHapticIntensity(float intensity)
        {
            hapticIntensity = Mathf.Clamp01(intensity);
        }

        public void SetAutoSwitching(bool enabled)
        {
            autoSwitching = enabled;
        }
    }

    // Supporting enums and classes
    public enum ControllerType
    {
        Xbox360, XboxOne, PlayStation4, PlayStation5, Switch, Generic, MFi, AndroidHID
    }

    public enum ControllerConnectionType
    {
        Bluetooth, USB, Wireless, Unknown
    }

    public enum InputMode
    {
        Touch, Controller, Hybrid, Disabled
    }

    public enum GameEvent
    {
        WeaponFire, Hit, Shield, Boost, Explosion, Collision,
        LowHealth, PowerUp, Achievement, MenuSelect
    }

    [System.Serializable]
    public class DetectedController
    {
        public string deviceId;
        public string deviceName;
        public ControllerType controllerType;
        public ControllerConnectionType connectionType;
        public ControllerProfile profile;
        public bool isAuthenticated;
        public bool batterySupported;
        public bool hapticSupported;
    }

    [System.Serializable]
    public class ControllerProfile
    {
        public string name;
        public ControllerType controllerType;
        public ButtonLayoutConfig buttonLayout;
        public HapticCapabilities hapticCapabilities;
        public BatteryCapabilities batteryCapabilities;
    }

    [System.Serializable]
    public class ButtonLayoutConfig
    {
        // Button layout configuration would go here
    }

    [System.Serializable]
    public class HapticCapabilities
    {
        public bool hasLeftMotor;
        public bool hasRightMotor;
        public bool supportsVariableIntensity;
        public float maxFrequency;
        public int latency;
    }

    [System.Serializable]
    public class BatteryCapabilities
    {
        public bool supportsBatteryLevel;
        public bool supportsChargingState;
    }

    [System.Serializable]
    public class RawControllerData
    {
        public int deviceId;
        public float leftStickX;
        public float leftStickY;
        public float rightStickX;
        public float rightStickY;
        public float leftTrigger;
        public float rightTrigger;
        public uint buttonData;
        public float batteryLevel;
        public bool isConnected;
        public float signalStrength;
    }

    [System.Serializable]
    public class ControllerInput
    {
        public string controllerId;
        public ControllerType controllerType;
        public ControllerState currentState;
        public ControllerState previousState;
        public long inputTimestamp;
    }

    [System.Serializable]
    public class ControllerState
    {
        public Vector2 leftStick;
        public Vector2 rightStick;
        public float leftTrigger;
        public float rightTrigger;
        public uint buttonStates;
        public float batteryLevel;
        public bool isConnected;
    }

    // Supporting systems (would be separate classes in full implementation)
    public class HybridInputManager
    {
        public event System.Action<InputMode, InputMode> OnInputModeChanged;

        public void TriggerModeChange(InputMode from, InputMode to)
        {
            OnInputModeChanged?.Invoke(from, to);
        }
    }

    public class ControllerInputProcessor
    {
        public ControllerInput ProcessControllerInput(RawControllerData rawInput, DetectedController controller)
        {
            // Implementation would process raw input into structured format
            return new ControllerInput
            {
                controllerId = rawInput.deviceId.ToString(),
                controllerType = controller.controllerType,
                currentState = new ControllerState
                {
                    leftStick = new Vector2(rawInput.leftStickX, rawInput.leftStickY),
                    rightStick = new Vector2(rawInput.rightStickX, rawInput.rightStickY),
                    leftTrigger = rawInput.leftTrigger,
                    rightTrigger = rawInput.rightTrigger,
                    buttonStates = rawInput.buttonData,
                    batteryLevel = rawInput.batteryLevel,
                    isConnected = rawInput.isConnected
                },
                inputTimestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }
    }

    public class HapticFeedbackSystem
    {
        public void InitializeForController(DetectedController controller)
        {
            // Initialize haptic feedback for specific controller
        }

        public void TriggerHapticFeedback(GameEvent gameEvent, float intensity)
        {
            // Trigger haptic feedback based on game event
        }
    }

    public class ButtonMappingSystem
    {
        // Button mapping and customization logic would go here
    }
}