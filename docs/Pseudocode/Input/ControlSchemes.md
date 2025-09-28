# Adaptive Control Schemes
## Hive Asteroids Royale 3D - Mobile Control Adaptation

### Control Scheme Framework

```pseudocode
ENUM ControlScheme:
    Default, Controller, Accessibility, Custom, Landscape, Portrait, Tablet, Hybrid

ENUM ControlElement:
    VirtualJoystick, ActionButton, SecondaryButton, SpecialButton,
    TouchArea, GestureZone, HapticFeedback

STRUCTURE ControlLayout:
    scheme: ControlScheme
    elements: Map<ControlElement, ControlConfig>
    adaptiveRegions: List<AdaptiveRegion>
    accessibility: AccessibilityConfig

STRUCTURE ControlConfig:
    position: Vector2
    size: Vector2
    opacity: Float
    isVisible: Boolean
    isEnabled: Boolean
    priority: Integer

FUNCTION AdaptControlScheme(deviceInfo: DeviceInfo, userPrefs: UserPreferences):
    layout = CreateBaseLayout()

    // Device-based adaptation
    layout = AdaptForDevice(layout, deviceInfo)

    // User preference adaptation
    layout = AdaptForUser(layout, userPrefs)

    // Accessibility adaptation
    layout = AdaptForAccessibility(layout, userPrefs.accessibility)

    // Orientation adaptation
    layout = AdaptForOrientation(layout, GetCurrentOrientation())

    RETURN layout
```

### Device-Specific Adaptation

```pseudocode
FUNCTION AdaptForDevice(layout: ControlLayout, deviceInfo: DeviceInfo) -> ControlLayout:
    screenSize = deviceInfo.screenSize
    screenRatio = screenSize.width / screenSize.height
    isTablet = screenSize.diagonal >= 7.0

    // Phone vs Tablet adaptation
    IF isTablet:
        layout = AdaptForTablet(layout)
    ELSE:
        layout = AdaptForPhone(layout)

    // Screen ratio adaptation
    IF screenRatio > 2.0: // Ultra-wide screens
        layout = AdaptForUltraWide(layout)
    ELSE IF screenRatio < 1.5: // Square-ish screens
        layout = AdaptForSquare(layout)

    // Safe area adaptation
    safeArea = deviceInfo.safeArea
    layout = AdjustForSafeArea(layout, safeArea)

    RETURN layout

FUNCTION AdaptForTablet(layout: ControlLayout) -> ControlLayout:
    // Larger controls for tablet
    FOR each element IN layout.elements:
        element.size *= 1.3

    // Spread controls wider
    joystickConfig = layout.elements[VirtualJoystick]
    joystickConfig.position.x *= 0.8 // Move closer to edge

    actionConfig = layout.elements[ActionButton]
    actionConfig.position.x *= 1.2 // Move further from center

    RETURN layout

FUNCTION AdaptForPhone(layout: ControlLayout) -> ControlLayout:
    // Optimize for thumb reach
    thumbReachRadius = CalculateThumbReach(deviceInfo.screenSize)

    FOR each element IN layout.elements:
        IF NOT IsInThumbReach(element.position, thumbReachRadius):
            element.position = AdjustForThumbReach(element.position, thumbReachRadius)

    RETURN layout

FUNCTION CalculateThumbReach(screenSize: Vector2) -> Float:
    // Average thumb reach based on screen size
    baseReach = 3.5 // inches
    screenDiagonal = CalculateScreenDiagonal(screenSize)
    reachFactor = Clamp(screenDiagonal / 5.5, 0.8, 1.4)

    RETURN baseReach * reachFactor
```

### Controller Input Integration

```pseudocode
STRUCTURE ControllerConfig:
    controllerType: ControllerType
    buttonMapping: ControllerButtonMapping
    hapticEnabled: Boolean
    batteryMonitoring: Boolean
    autoSwitching: Boolean

FUNCTION AdaptForController(layout: ControlLayout, config: ControllerConfig) -> ControlLayout:
    // Hide touch controls when controller is active
    FOR each element IN layout.elements:
        IF element.type IN [VirtualJoystick, ActionButton, SecondaryButton]:
            element.isVisible = false
            element.isEnabled = false

    // Add controller-specific UI elements
    AddControllerPrompts(layout, config.controllerType)
    AddBatteryIndicator(layout, config.batteryMonitoring)
    AddHapticIndicator(layout, config.hapticEnabled)

    RETURN layout

FUNCTION AdaptForHybridInput(layout: ControlLayout, touchActive: Boolean, controllerActive: Boolean) -> ControlLayout:
    // Show both input methods with reduced opacity for inactive one
    IF touchActive AND controllerActive:
        // Both active - show both with full opacity
        SetTouchControlsOpacity(layout, 1.0)
        SetControllerPromptsOpacity(layout, 1.0)
    ELSE IF touchActive:
        // Touch active - show touch controls, fade controller prompts
        SetTouchControlsOpacity(layout, 1.0)
        SetControllerPromptsOpacity(layout, 0.3)
    ELSE IF controllerActive:
        // Controller active - show controller prompts, fade touch controls
        SetTouchControlsOpacity(layout, 0.3)
        SetControllerPromptsOpacity(layout, 1.0)
    ELSE:
        // Neither active - show both at medium opacity
        SetTouchControlsOpacity(layout, 0.6)
        SetControllerPromptsOpacity(layout, 0.6)

    RETURN layout

FUNCTION AddControllerPrompts(layout: ControlLayout, controllerType: ControllerType):
    // Add button prompts based on controller type
    promptConfig = ControlConfig{
        position: Vector2(screenWidth * 0.85, screenHeight * 0.15),
        size: Vector2(120, 60),
        opacity: 0.8,
        isVisible: true,
        isEnabled: false
    }

    layout.elements[ControllerPrompts] = promptConfig

    // Set controller-specific button icons
    SetControllerButtonIcons(controllerType)

FUNCTION EnableControllerAutoSwitch():
    // Monitor controller connection state
    RegisterControllerCallback(OnControllerConnected)
    RegisterControllerCallback(OnControllerDisconnected)
    RegisterInputCallback(OnInputModeChange)

FUNCTION OnControllerConnected(controller: DetectedController):
    IF autoSwitchingEnabled:
        TransitionToControllerMode(controller)
        ShowControllerConnectedNotification()

FUNCTION OnControllerDisconnected(controllerId: String):
    IF currentInputMode == InputMode.Controller:
        TransitionToTouchMode()
        ShowControllerDisconnectedNotification()
```

### Accessibility Support

```pseudocode
STRUCTURE AccessibilityConfig:
    largeControls: Boolean
    highContrast: Boolean
    vibrationFeedback: Boolean
    audioFeedback: Boolean
    voiceOver: Boolean
    reduceMotion: Boolean
    colorBlindSupport: ColorBlindType

ENUM ColorBlindType:
    None, Protanopia, Deuteranopia, Tritanopia

FUNCTION AdaptForAccessibility(layout: ControlLayout, config: AccessibilityConfig) -> ControlLayout:
    // Large controls for motor impairments
    IF config.largeControls:
        FOR each element IN layout.elements:
            element.size *= 1.5

    // High contrast for visual impairments
    IF config.highContrast:
        ApplyHighContrastTheme(layout)

    // Enhanced haptic feedback
    IF config.vibrationFeedback:
        EnableEnhancedHaptics(layout)

    // Audio feedback for vision impairments
    IF config.audioFeedback:
        EnableAudioCues(layout)

    // VoiceOver support
    IF config.voiceOver:
        AddAccessibilityLabels(layout)

    // Color blind support
    IF config.colorBlindSupport != None:
        AdaptColorsForColorBlind(layout, config.colorBlindSupport)

    RETURN layout

FUNCTION EnableEnhancedHaptics(layout: ControlLayout):
    // Add haptic feedback configurations
    FOR each element IN layout.elements:
        element.hapticConfig = HapticConfig{
            intensity: 0.8,
            duration: 100, // milliseconds
            pattern: HapticPattern.Sharp
        }

    // Different haptic patterns for different actions
    layout.elements[ActionButton].hapticConfig.pattern = HapticPattern.Heavy
    layout.elements[SecondaryButton].hapticConfig.pattern = HapticPattern.Light
    layout.elements[SpecialButton].hapticConfig.pattern = HapticPattern.Double

FUNCTION ApplyHighContrastTheme(layout: ControlLayout):
    // High contrast color scheme
    FOR each element IN layout.elements:
        element.colorScheme = HighContrastColors{
            background: Color.Black,
            foreground: Color.White,
            border: Color.Yellow,
            highlight: Color.Red
        }
```

### Orientation Adaptation

```pseudocode
ENUM Orientation:
    Portrait, PortraitUpsideDown, LandscapeLeft, LandscapeRight

FUNCTION AdaptForOrientation(layout: ControlLayout, orientation: Orientation) -> ControlLayout:
    MATCH orientation:
        CASE Portrait:
            RETURN AdaptForPortrait(layout)

        CASE LandscapeLeft OR LandscapeRight:
            RETURN AdaptForLandscape(layout)

        CASE PortraitUpsideDown:
            // Handle upside down orientation
            RETURN RotateLayout(AdaptForPortrait(layout), 180)

FUNCTION AdaptForPortrait(layout: ControlLayout) -> ControlLayout:
    screenHeight = GetScreenHeight()
    screenWidth = GetScreenWidth()

    // Position controls for vertical layout
    joystickY = screenHeight * 0.75
    actionButtonY = screenHeight * 0.7

    layout.elements[VirtualJoystick].position = Vector2(screenWidth * 0.2, joystickY)
    layout.elements[ActionButton].position = Vector2(screenWidth * 0.8, actionButtonY)

    // Stack secondary controls vertically
    secondaryY = screenHeight * 0.6
    layout.elements[SecondaryButton].position = Vector2(screenWidth * 0.8, secondaryY)

    RETURN layout

FUNCTION AdaptForLandscape(layout: ControlLayout) -> ControlLayout:
    screenHeight = GetScreenHeight()
    screenWidth = GetScreenWidth()

    // Position controls for horizontal layout
    joystickX = screenWidth * 0.15
    actionButtonX = screenWidth * 0.85

    layout.elements[VirtualJoystick].position = Vector2(joystickX, screenHeight * 0.7)
    layout.elements[ActionButton].position = Vector2(actionButtonX, screenHeight * 0.7)

    // Arrange secondary controls horizontally
    layout.elements[SecondaryButton].position = Vector2(actionButtonX - 80, screenHeight * 0.5)

    RETURN layout
```

### Custom Control Mapping

```pseudocode
STRUCTURE CustomControlMapping:
    userMappings: Map<ControlElement, UserAction>
    savedLayouts: List<SavedLayout>
    gestureBindings: Map<GestureType, UserAction>

ENUM UserAction:
    Fire, Shield, Boost, SpecialAttack, Pause, Menu, Dodge, Rotate

FUNCTION SaveCustomLayout(layout: ControlLayout, name: String):
    savedLayout = SavedLayout{
        name: name,
        layout: layout,
        timestamp: GetCurrentTime()
    }

    customMappings.savedLayouts.Add(savedLayout)
    SaveToUserPreferences(customMappings)

FUNCTION LoadCustomLayout(name: String) -> ControlLayout:
    FOR each saved IN customMappings.savedLayouts:
        IF saved.name == name:
            RETURN saved.layout

    RETURN GetDefaultLayout()

FUNCTION EnableControlCustomization():
    // Enter customization mode
    isCustomizing = true

    // Show all control elements with drag handles
    FOR each element IN currentLayout.elements:
        element.showDragHandle = true
        element.isDraggable = true

    // Enable position, size, and opacity adjustment
    ShowCustomizationUI()

FUNCTION ApplyControlCustomization(element: ControlElement, newConfig: ControlConfig):
    currentLayout.elements[element] = newConfig

    // Validate layout (no overlaps, within bounds)
    IF ValidateLayout(currentLayout):
        SaveTemporaryLayout(currentLayout)
    ELSE:
        RevertLastChange()

FUNCTION ValidateLayout(layout: ControlLayout) -> Boolean:
    // Check for control overlaps
    FOR each element1 IN layout.elements:
        FOR each element2 IN layout.elements:
            IF element1 != element2 AND ControlsOverlap(element1, element2):
                RETURN false

    // Check if controls are within screen bounds
    FOR each element IN layout.elements:
        IF NOT IsWithinScreenBounds(element):
            RETURN false

    RETURN true
```

### Adaptive Region System

```pseudocode
STRUCTURE AdaptiveRegion:
    area: Rectangle
    density: Float // Control density in this region
    priority: Integer
    contextualActions: List<UserAction>

FUNCTION CreateAdaptiveRegions(deviceInfo: DeviceInfo) -> List<AdaptiveRegion>:
    regions = List<AdaptiveRegion>()

    // Thumb reach regions
    leftThumbRegion = CreateThumbRegion(HandSide.Left, deviceInfo)
    rightThumbRegion = CreateThumbRegion(HandSide.Right, deviceInfo)

    // Central gesture region
    centralRegion = AdaptiveRegion{
        area: Rectangle(screenWidth * 0.3, screenHeight * 0.3,
                       screenWidth * 0.4, screenHeight * 0.4),
        density: 0.2, // Low density for gestures
        priority: 1,
        contextualActions: [SpecialAttack, Dodge]
    }

    regions.Add(leftThumbRegion)
    regions.Add(rightThumbRegion)
    regions.Add(centralRegion)

    RETURN regions

FUNCTION CreateThumbRegion(hand: HandSide, deviceInfo: DeviceInfo) -> AdaptiveRegion:
    thumbReach = CalculateThumbReach(deviceInfo.screenSize)

    IF hand == HandSide.Left:
        center = Vector2(thumbReach, screenHeight - thumbReach)
    ELSE:
        center = Vector2(screenWidth - thumbReach, screenHeight - thumbReach)

    RETURN AdaptiveRegion{
        area: Circle(center, thumbReach),
        density: 0.8, // High density for primary controls
        priority: 10,
        contextualActions: [Fire, Shield, Boost]
    }

FUNCTION OptimizeControlPlacement(layout: ControlLayout, regions: List<AdaptiveRegion>) -> ControlLayout:
    FOR each element IN layout.elements:
        bestRegion = FindBestRegion(element, regions)

        IF bestRegion != null:
            optimalPosition = CalculateOptimalPosition(element, bestRegion)
            element.position = optimalPosition

    RETURN layout
```