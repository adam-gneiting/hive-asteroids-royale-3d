# Mobile Controller Integration Guide
## Hive Asteroids Royale 3D - Comprehensive Controller Support

### Overview

This guide provides comprehensive instructions for integrating mobile controller support into "Hive Asteroids Royale 3D". The system supports Xbox, PlayStation, Nintendo Switch, and generic mobile controllers with full haptic feedback, button customization, and seamless touch/controller switching.

### Supported Controllers

#### Xbox Controllers
- **Xbox One Controller**: Full support with haptic feedback
- **Xbox Series X|S Controller**: Enhanced haptic patterns
- **Xbox 360 Controller**: Basic support (limited haptics)

#### PlayStation Controllers
- **DualShock 4**: Full support with advanced haptics
- **DualSense (PS5)**: Enhanced haptic feedback and adaptive triggers
- **DualShock 3**: Basic support

#### Nintendo Switch Controllers
- **Pro Controller**: Full support with HD Rumble
- **Joy-Con**: Basic support when connected via Bluetooth

#### Mobile-Specific Controllers
- **MFi Controllers (iOS)**: Full iOS Game Controller framework support
- **Android HID Controllers**: Generic Android gamepad support
- **Razer Kishi**: Optimized support with low latency
- **Backbone One**: Enhanced integration with haptic feedback

### Architecture Overview

The mobile controller system consists of several interconnected components:

```
MobileControllerManager
├── ControllerDetection
├── DualAnalogStickController
├── ControllerButtonMapper
├── ControllerHapticSystem
├── HybridInputManager
└── NetworkInputManager (enhanced)
```

### Installation and Setup

#### 1. Prerequisites

Ensure Unity Input System package is installed:
```
Window > Package Manager > Unity Registry > Input System > Install
```

#### 2. Component Setup

Add the following components to your InputManager GameObject:

```csharp
// Core components
gameObject.AddComponent<MobileControllerManager>();
gameObject.AddComponent<DualAnalogStickController>();
gameObject.AddComponent<ControllerButtonMapper>();
gameObject.AddComponent<ControllerHapticSystem>();
gameObject.AddComponent<HybridInputManager>();

// Enhanced networking (if using multiplayer)
gameObject.AddComponent<NetworkInputManager>();
```

#### 3. Configuration

Configure the components in the Inspector:

**MobileControllerManager:**
```
Detection Interval: 1.0f
Auto Detection: true
Auto Switching: true
Haptic Enabled: true
Battery Monitoring: true
```

**DualAnalogStickController:**
```
Left Stick Function: Movement
Right Stick Function: Camera
Simultaneous Input Enabled: true
Left Stick Dead Zone: 0.15f
Right Stick Dead Zone: 0.15f
```

**ControllerButtonMapper:**
```
Allow Custom Mapping: true
Show Mapping UI: true
Binding Timeout: 5.0f
```

### Platform-Specific Implementation

#### iOS Implementation

For iOS MFi controller support, configure the following:

1. **Info.plist Configuration:**
```xml
<key>GCSupportsControllerUserInteraction</key>
<true/>
<key>GCSupportsMFiControllers</key>
<true/>
```

2. **iOS-Specific Code:**
```csharp
#if UNITY_IOS
using UnityEngine.iOS;

public class iOSControllerSupport
{
    public static void EnableMFiSupport()
    {
        // Enable Game Controller framework
        if (Device.systemVersion.StartsWith("13") ||
            Device.systemVersion.StartsWith("14") ||
            Device.systemVersion.StartsWith("15"))
        {
            // iOS 13+ enhanced support
            EnableEnhancedMFiSupport();
        }
    }
}
#endif
```

#### Android Implementation

For Android HID controller support:

1. **AndroidManifest.xml:**
```xml
<uses-feature android:name="android.hardware.gamepad" android:required="false"/>
<uses-feature android:name="android.hardware.bluetooth" android:required="false"/>
```

2. **Permissions:**
```xml
<uses-permission android:name="android.permission.BLUETOOTH" />
<uses-permission android:name="android.permission.BLUETOOTH_ADMIN" />
<uses-permission android:name="android.permission.VIBRATE" />
```

### Controller Detection

#### Automatic Detection

The system automatically detects controllers on connection:

```csharp
public class ControllerDetectionExample : MonoBehaviour
{
    private MobileControllerManager controllerManager;

    void Start()
    {
        controllerManager = FindObjectOfType<MobileControllerManager>();
        controllerManager.OnControllerConnected += OnControllerConnected;
        controllerManager.OnControllerDisconnected += OnControllerDisconnected;
    }

    private void OnControllerConnected(DetectedController controller)
    {
        Debug.Log($"Controller connected: {controller.deviceName}");
        Debug.Log($"Type: {controller.controllerType}");
        Debug.Log($"Connection: {controller.connectionType}");
        Debug.Log($"Haptic Support: {controller.hapticSupported}");
        Debug.Log($"Battery Support: {controller.batterySupported}");
    }

    private void OnControllerDisconnected(string controllerId)
    {
        Debug.Log($"Controller disconnected: {controllerId}");
    }
}
```

#### Manual Detection

Force detection of controllers:

```csharp
controllerManager.DetectControllers();
var connectedControllers = controllerManager.GetConnectedControllers();

foreach (var controller in connectedControllers)
{
    Debug.Log($"Found: {controller.deviceName}");
}
```

### Input Processing

#### Dual Analog Stick Input

Process movement and camera input:

```csharp
public class PlayerController : MonoBehaviour
{
    private DualAnalogStickController dualStickController;

    void Start()
    {
        dualStickController = FindObjectOfType<DualAnalogStickController>();
        dualStickController.OnMovementInput += HandleMovement;
        dualStickController.OnCameraInput += HandleCamera;
        dualStickController.OnDualStickGesture += HandleGesture;
    }

    private void HandleMovement(Vector3 movementVector)
    {
        // Apply movement to player
        transform.Translate(movementVector * Time.deltaTime);
    }

    private void HandleCamera(Vector2 cameraVector)
    {
        // Apply camera rotation
        Camera.main.transform.Rotate(cameraVector.y, cameraVector.x, 0);
    }

    private void HandleGesture(GestureType gestureType)
    {
        switch (gestureType)
        {
            case GestureType.DualForward:
                // Boost/dash ability
                ActivateBoost();
                break;
            case GestureType.OppositeDirection:
                // Spin maneuver
                ActivateSpin();
                break;
        }
    }
}
```

#### Button Input Processing

Handle button presses and game actions:

```csharp
public class GameActionHandler : MonoBehaviour
{
    private ControllerButtonMapper buttonMapper;

    void Start()
    {
        buttonMapper = FindObjectOfType<ControllerButtonMapper>();
        buttonMapper.OnGameAction += HandleGameAction;
    }

    private void HandleGameAction(GameAction action, float value, long timestamp)
    {
        switch (action)
        {
            case GameAction.Fire:
                FireWeapon(value);
                break;
            case GameAction.Shield:
                ActivateShield();
                break;
            case GameAction.Boost:
                ActivateBoost(value);
                break;
            case GameAction.SpecialAttack:
                if (value > 0.5f) // Prevent accidental activation
                    ActivateSpecialAttack();
                break;
        }
    }
}
```

### Haptic Feedback Integration

#### Basic Haptic Usage

Trigger haptic feedback for game events:

```csharp
public class WeaponSystem : MonoBehaviour
{
    private ControllerHapticSystem hapticSystem;

    void Start()
    {
        hapticSystem = FindObjectOfType<ControllerHapticSystem>();
    }

    public void FireWeapon()
    {
        // Fire weapon logic

        // Trigger haptic feedback
        hapticSystem.TriggerHapticFeedback(GameEvent.WeaponFire, 0.8f);
    }

    public void TakeDamage(float damage)
    {
        // Damage logic

        // Scale haptic intensity based on damage
        float intensity = Mathf.Clamp01(damage / 100f);
        hapticSystem.TriggerHapticFeedback(GameEvent.Hit, intensity);
    }
}
```

#### Custom Haptic Patterns

Create custom haptic patterns:

```csharp
public void CreateCustomHapticPattern()
{
    var customPattern = new HapticPattern
    {
        name = "CustomExplosion",
        leftMotorIntensity = 1.0f,
        rightMotorIntensity = 0.8f,
        duration = 600,
        fadeInTime = 50,
        fadeOutTime = 400,
        repeatCount = 1,
        patternType = HapticPatternType.Impact,
        waveform = HapticWaveform.Chaos
    };

    hapticSystem.TriggerCustomHaptic(customPattern, 1.0f);
}
```

### Button Mapping and Customization

#### Default Mappings

The system provides optimized default mappings for each controller type:

| Action | Xbox | PlayStation | Switch | Generic |
|--------|------|-------------|---------|---------|
| Fire | A | X | B | A |
| Shield | B | Circle | A | B |
| Special | X | Square | Y | X |
| Menu | Y | Triangle | X | Y |
| Boost | RB | R1 | R | RB |
| Brake | LT | L2 | ZL | LT |

#### Custom Mapping

Allow users to customize button mappings:

```csharp
public class ButtonCustomization : MonoBehaviour
{
    private ControllerButtonMapper buttonMapper;

    public void StartCustomizeButton(GameAction action)
    {
        buttonMapper.StartButtonBinding(action);
    }

    public void SaveCustomMapping(string mappingName)
    {
        buttonMapper.SaveCustomMapping(mappingName);
    }

    public void LoadCustomMapping(string mappingName)
    {
        buttonMapper.LoadCustomMapping(mappingName);
    }
}
```

### Hybrid Input Management

#### Seamless Switching

Enable seamless switching between touch and controller:

```csharp
public class InputModeManager : MonoBehaviour
{
    private HybridInputManager hybridInputManager;

    void Start()
    {
        hybridInputManager = FindObjectOfType<HybridInputManager>();
        hybridInputManager.OnInputModeChanged += OnInputModeChanged;
        hybridInputManager.OnHybridStateUpdated += OnHybridStateUpdated;
    }

    private void OnInputModeChanged(InputMode previousMode, InputMode newMode)
    {
        Debug.Log($"Input mode changed: {previousMode} -> {newMode}");

        // Update UI based on input mode
        UpdateUIForInputMode(newMode);
    }

    private void UpdateUIForInputMode(InputMode inputMode)
    {
        switch (inputMode)
        {
            case InputMode.Touch:
                ShowTouchControls();
                HideControllerPrompts();
                break;
            case InputMode.Controller:
                HideTouchControls();
                ShowControllerPrompts();
                break;
            case InputMode.Hybrid:
                ShowTouchControls(0.7f); // Reduced opacity
                ShowControllerPrompts(0.7f);
                break;
        }
    }
}
```

#### UI Adaptation

Automatically adapt UI for different input modes:

```csharp
public class UIAdapter : MonoBehaviour
{
    [SerializeField] private CanvasGroup touchControlsGroup;
    [SerializeField] private CanvasGroup controllerPromptsGroup;
    [SerializeField] private Image cursorImage;

    private HybridInputManager hybridInputManager;

    void Start()
    {
        hybridInputManager = FindObjectOfType<HybridInputManager>();
        hybridInputManager.OnUIAdaptationChanged += ApplyUIAdaptation;
    }

    private void ApplyUIAdaptation(UIAdaptationState uiState)
    {
        // Animate touch controls opacity
        LeanTween.alphaCanvas(touchControlsGroup, uiState.touchControlsOpacity, 0.3f);

        // Animate controller prompts opacity
        LeanTween.alphaCanvas(controllerPromptsGroup, uiState.controllerPromptsOpacity, 0.3f);

        // Show/hide cursor
        cursorImage.gameObject.SetActive(uiState.cursorVisible);

        // Scale UI if needed
        LeanTween.scale(transform, Vector3.one * uiState.uiScale, 0.3f);
    }
}
```

### Network Integration

#### Controller Input Serialization

For multiplayer games, controller inputs are automatically serialized:

```csharp
public class MultiplayerInputHandler : MonoBehaviour
{
    private NetworkInputManager networkInputManager;

    void Start()
    {
        networkInputManager = FindObjectOfType<NetworkInputManager>();
        networkInputManager.OnInputValidated += OnNetworkInputReceived;
    }

    private void OnNetworkInputReceived(int playerId, PlayerInput input)
    {
        // Handle network input from other players
        if (input.data.isControllerInput)
        {
            ProcessControllerInput(playerId, input);
        }
        else
        {
            ProcessTouchInput(playerId, input);
        }
    }

    private void ProcessControllerInput(int playerId, PlayerInput input)
    {
        // Process controller-specific input
        var leftStick = input.data.leftStick;
        var rightStick = input.data.rightStick;
        var triggers = new Vector2(input.data.leftTrigger, input.data.rightTrigger);

        // Apply to remote player
        ApplyInputToPlayer(playerId, leftStick, rightStick, triggers);
    }
}
```

### Performance Optimization

#### Input Batching

Optimize performance with input batching:

```csharp
[SerializeField] private bool enableInputBatching = true;
[SerializeField] private int batchSize = 4;
[SerializeField] private float batchInterval = 0.016f; // 60 FPS

private Queue<ControllerInput> inputBatch = new Queue<ControllerInput>();

void Update()
{
    if (enableInputBatching)
    {
        ProcessInputBatch();
    }
}

private void ProcessInputBatch()
{
    int processedCount = 0;
    while (inputBatch.Count > 0 && processedCount < batchSize)
    {
        var input = inputBatch.Dequeue();
        ProcessSingleInput(input);
        processedCount++;
    }
}
```

#### Memory Management

Implement proper memory management:

```csharp
private ObjectPool<ControllerInput> inputPool;
private ObjectPool<HapticCommand> hapticPool;

void Awake()
{
    // Initialize object pools
    inputPool = new ObjectPool<ControllerInput>(
        createFunc: () => new ControllerInput(),
        actionOnGet: (input) => input.Reset(),
        actionOnRelease: (input) => input.Reset(),
        collectionCheck: false,
        defaultCapacity: 50,
        maxSize: 100
    );
}
```

### Troubleshooting

#### Common Issues

**1. Controller Not Detected**
```csharp
// Check Input System configuration
if (!InputSystem.devices.Any(d => d is Gamepad))
{
    Debug.LogError("No gamepads detected by Input System");
}

// Force detection
controllerManager.DetectControllers();
```

**2. Haptic Feedback Not Working**
```csharp
// Verify haptic capabilities
var controller = controllerManager.GetPrimaryController();
if (!controller.hapticSupported)
{
    Debug.LogWarning("Controller does not support haptic feedback");
}

// Check haptic system status
if (!hapticSystem.IsHapticEnabled())
{
    hapticSystem.SetHapticEnabled(true);
}
```

**3. Input Lag Issues**
```csharp
// Reduce input processing load
dualStickController.SetDeadZone(StickType.LeftStick, 0.2f);
dualStickController.SetDeadZone(StickType.RightStick, 0.2f);

// Optimize network settings
networkInputManager.SetSendRate(30f); // Reduce from 60 FPS
```

#### Platform-Specific Issues

**iOS:**
- Ensure MFi authentication certificates are properly configured
- Test with physical MFi controllers, not simulators
- Check Game Controller framework integration

**Android:**
- Verify HID permissions in AndroidManifest.xml
- Test with multiple Android versions (API 21+)
- Handle device-specific controller variations

### Best Practices

#### 1. User Experience
- Always provide visual feedback for controller connection/disconnection
- Show appropriate button prompts based on connected controller type
- Allow users to test their controller configuration
- Provide fallback to touch controls when controller disconnects

#### 2. Performance
- Use object pooling for frequent input objects
- Implement input batching for high-frequency updates
- Cache controller capabilities to avoid repeated queries
- Optimize haptic patterns for better performance

#### 3. Accessibility
- Support controller customization for users with disabilities
- Provide alternative input methods for all game functions
- Implement proper haptic feedback intensity controls
- Test with various controller types and configurations

#### 4. Testing
- Test on multiple device types and OS versions
- Verify controller support across different manufacturers
- Test network input synchronization in multiplayer scenarios
- Validate haptic feedback on supported devices

### Advanced Features

#### Adaptive Difficulty

Adjust game difficulty based on input method:

```csharp
public class AdaptiveDifficulty : MonoBehaviour
{
    [SerializeField] private float touchDifficultyMultiplier = 1.2f;
    [SerializeField] private float controllerDifficultyMultiplier = 1.0f;

    private HybridInputManager hybridInputManager;

    void Start()
    {
        hybridInputManager = FindObjectOfType<HybridInputManager>();
        hybridInputManager.OnInputModeChanged += AdjustDifficulty;
    }

    private void AdjustDifficulty(InputMode previousMode, InputMode newMode)
    {
        float multiplier = newMode == InputMode.Touch ?
            touchDifficultyMultiplier : controllerDifficultyMultiplier;

        GameManager.Instance.SetDifficultyMultiplier(multiplier);
    }
}
```

#### Controller Profiles

Save and load controller-specific profiles:

```csharp
[System.Serializable]
public class ControllerProfile
{
    public string profileName;
    public ControllerType controllerType;
    public Dictionary<GameAction, ControllerButton> buttonMappings;
    public Vector2 stickSensitivity;
    public bool hapticEnabled;
    public float hapticIntensity;
}

public class ProfileManager : MonoBehaviour
{
    private Dictionary<string, ControllerProfile> savedProfiles;

    public void SaveProfile(string profileName, DetectedController controller)
    {
        var profile = new ControllerProfile
        {
            profileName = profileName,
            controllerType = controller.controllerType,
            buttonMappings = GetCurrentButtonMappings(),
            stickSensitivity = GetCurrentStickSensitivity(),
            hapticEnabled = GetHapticEnabled(),
            hapticIntensity = GetHapticIntensity()
        };

        savedProfiles[profileName] = profile;
        SaveToPlayerPrefs(profile);
    }

    public void LoadProfile(string profileName)
    {
        if (savedProfiles.ContainsKey(profileName))
        {
            var profile = savedProfiles[profileName];
            ApplyProfile(profile);
        }
    }
}
```

### Conclusion

This comprehensive mobile controller integration provides a robust foundation for supporting various controller types in "Hive Asteroids Royale 3D". The system offers:

- **Universal Support**: Works with Xbox, PlayStation, Nintendo Switch, and mobile controllers
- **Seamless Switching**: Automatic detection and switching between touch and controller input
- **Rich Haptic Feedback**: Advanced haptic patterns for immersive gameplay
- **Customization**: Full button remapping and profile management
- **Network Ready**: Controller input serialization for multiplayer games
- **Performance Optimized**: Efficient input processing and memory management

The modular architecture allows for easy extension and customization while maintaining high performance and user experience standards.