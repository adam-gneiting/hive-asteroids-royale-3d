# Hybrid Input Controller Architecture
## Seamless Touch/Controller Switching for Mobile Gaming

### Overview
The Hybrid Input Controller provides seamless switching between touch controls and external controllers, ensuring optimal user experience across all input modalities with automatic detection, smooth transitions, and context-aware input handling.

## Core Architecture

### Hybrid Controller Manager
```typescript
class HybridInputController {
  private touchController: TouchInputController;
  private gamepadController: GamepadInputController;
  private keyboardController: KeyboardInputController;
  private currentPrimaryDevice: InputDevice;
  private deviceSwitchingStrategy: DeviceSwitchingStrategy;
  private transitionManager: InputTransitionManager;

  // Device switching
  switchToPrimaryDevice(deviceType: DeviceType): Promise<void>;
  detectOptimalDevice(): DeviceType;

  // Input routing
  routeInput(rawInput: RawInputEvent): InputAction[];
  prioritizeInput(inputs: RawInputEvent[]): RawInputEvent[];
}
```

## Device Detection & Management

### Automatic Device Detection
```typescript
class DeviceDetectionManager {
  private detectedDevices: Map<string, DetectedDevice>;
  private detectionStrategies: Map<DeviceType, DetectionStrategy>;

  async scanForDevices(): Promise<DetectedDevice[]> {
    const promises = Array.from(this.detectionStrategies.values())
      .map(strategy => strategy.scan());

    const results = await Promise.all(promises);
    return results.flat();
  }

  onDeviceConnected(callback: (device: DetectedDevice) => void): void;
  onDeviceDisconnected(callback: (deviceId: string) => void): void;
}

interface DetectedDevice {
  id: string;
  type: DeviceType;
  capabilities: InputCapability[];
  confidence: number;
  metadata: DeviceMetadata;
}
```

### Device Capability Assessment
```typescript
class DeviceCapabilityAnalyzer {
  analyzeCapabilities(device: InputDevice): DeviceCapabilities {
    return {
      precision: this.measurePrecision(device),
      responsiveness: this.measureResponsiveness(device),
      batteryLevel: this.getBatteryLevel(device),
      ergonomics: this.assessErgonomics(device),
      suitability: this.calculateSuitability(device)
    };
  }

  private calculateSuitability(device: InputDevice): GameplaySuitability {
    // Analyze device characteristics against current game context
    const gameContext = this.gameStateManager.getCurrentContext();
    return this.suitabilityMatrix.calculate(device, gameContext);
  }
}
```

## Input Switching Strategies

### Seamless Transition Strategy
```typescript
enum SwitchingStrategy {
  IMMEDIATE = 'immediate',        // Instant switch on input
  GRADUAL = 'gradual',           // Fade between inputs
  CONTEXT_AWARE = 'context_aware', // Switch based on game state
  USER_INITIATED = 'user_initiated' // Manual switching only
}

class InputTransitionManager {
  private currentStrategy: SwitchingStrategy;
  private transitionDuration: number = 300; // ms
  private activeTransitions: Map<string, Transition>;

  beginTransition(from: DeviceType, to: DeviceType): Promise<void> {
    const transition = this.createTransition(from, to);
    this.activeTransitions.set(transition.id, transition);

    return this.executeTransition(transition);
  }

  private async executeTransition(transition: Transition): Promise<void> {
    // Smooth interpolation between input states
    await this.interpolateInputStates(transition);
    this.finalizeTransition(transition);
  }
}
```

### Context-Aware Switching
```typescript
class ContextAwareSwitcher {
  private gameContextAnalyzer: GameContextAnalyzer;
  private devicePreferences: Map<GameContext, DeviceType>;

  determineOptimalDevice(gameContext: GameContext): DeviceType {
    // Analyze current game state to suggest best input method
    const contextFactors = this.gameContextAnalyzer.analyze(gameContext);

    return this.selectDevice({
      precision: contextFactors.precisionRequired,
      speed: contextFactors.speedRequired,
      complexity: contextFactors.inputComplexity,
      accessibility: contextFactors.accessibilityNeeds
    });
  }

  private selectDevice(requirements: InputRequirements): DeviceType {
    const scores = new Map<DeviceType, number>();

    for (const [deviceType, device] of this.availableDevices) {
      scores.set(deviceType, this.scoreDevice(device, requirements));
    }

    return this.getHighestScoredDevice(scores);
  }
}
```

## Touch Controller Integration

### Advanced Touch Input Handler
```typescript
class TouchInputController extends InputDevice {
  private gestureProcessor: TouchGestureProcessor;
  private virtualControls: VirtualControlManager;
  private hapticFeedback: HapticFeedbackManager;

  deviceType = DeviceType.TOUCH_SCREEN;

  async initialize(): Promise<void> {
    await this.setupTouchListeners();
    await this.initializeVirtualControls();
    await this.calibrateTouchSensitivity();
  }

  poll(): RawInputEvent[] {
    const touchEvents = this.collectTouchEvents();
    const gestureEvents = this.gestureProcessor.processGestures(touchEvents);
    const virtualEvents = this.virtualControls.processVirtualInputs();

    return [...touchEvents, ...gestureEvents, ...virtualEvents];
  }
}
```

### Virtual Control Adaptation
```typescript
class VirtualControlManager {
  private controlLayout: VirtualControlLayout;
  private adaptivePositioning: AdaptivePositioning;

  adaptToInputMode(mode: InputMode): void {
    switch (mode) {
      case InputMode.GAMEPAD_PRIMARY:
        this.hideVirtualControls();
        break;
      case InputMode.TOUCH_PRIMARY:
        this.showOptimalVirtualControls();
        break;
      case InputMode.HYBRID:
        this.showMinimalVirtualControls();
        break;
    }
  }

  private showOptimalVirtualControls(): void {
    this.controlLayout = this.layoutOptimizer.generateOptimalLayout({
      screenSize: this.screenManager.getScreenSize(),
      handedness: this.userPreferences.getHandedness(),
      gameContext: this.gameStateManager.getCurrentContext()
    });
  }
}
```

## Gamepad Controller Integration

### Universal Gamepad Support
```typescript
class GamepadInputController extends InputDevice {
  private gamepadMapper: GamepadMapper;
  private buttonStateTracker: ButtonStateTracker;
  private analogStickProcessor: AnalogStickProcessor;

  deviceType = DeviceType.GAMEPAD;

  poll(): RawInputEvent[] {
    const gamepads = navigator.getGamepads();
    const events: RawInputEvent[] = [];

    for (const gamepad of gamepads) {
      if (gamepad) {
        events.push(...this.processGamepadState(gamepad));
      }
    }

    return events;
  }

  private processGamepadState(gamepad: Gamepad): RawInputEvent[] {
    const buttonEvents = this.buttonStateTracker.processButtons(gamepad.buttons);
    const axisEvents = this.analogStickProcessor.processAxes(gamepad.axes);

    return [...buttonEvents, ...axisEvents];
  }
}
```

### Gamepad Mapping System
```typescript
class GamepadMapper {
  private mappings: Map<string, GamepadMapping>;
  private standardMapping: StandardGamepadMapping;

  mapGamepad(gamepad: Gamepad): GamepadMapping {
    const gamepadId = this.generateGamepadId(gamepad);

    return this.mappings.get(gamepadId) ||
           this.generateMappingFromStandard(gamepad);
  }

  private generateMappingFromStandard(gamepad: Gamepad): GamepadMapping {
    // Create mapping based on standard gamepad layout
    return {
      buttons: this.mapStandardButtons(gamepad),
      axes: this.mapStandardAxes(gamepad),
      triggers: this.mapStandardTriggers(gamepad)
    };
  }
}
```

## Input Fusion & Coordination

### Multi-Device Input Fusion
```typescript
class InputFusionProcessor {
  private fusionStrategies: Map<string, FusionStrategy>;

  fuseInputs(inputs: Map<DeviceType, RawInputEvent[]>): InputAction[] {
    const primaryDevice = this.determinePrimaryDevice(inputs);
    const secondaryInputs = this.getSecondaryInputs(inputs, primaryDevice);

    const primaryActions = this.processDeviceInputs(inputs.get(primaryDevice));
    const enhancedActions = this.enhanceWithSecondaryInputs(
      primaryActions,
      secondaryInputs
    );

    return this.resolveConflicts(enhancedActions);
  }

  private enhanceWithSecondaryInputs(
    primary: InputAction[],
    secondary: Map<DeviceType, RawInputEvent[]>
  ): InputAction[] {
    // Enhance primary inputs with secondary device data
    return primary.map(action => ({
      ...action,
      enhancements: this.calculateEnhancements(action, secondary)
    }));
  }
}
```

### Conflict Resolution
```typescript
class InputConflictResolver {
  private resolutionRules: ConflictResolutionRule[];

  resolveConflicts(actions: InputAction[]): InputAction[] {
    const conflicts = this.detectConflicts(actions);

    for (const conflict of conflicts) {
      const resolution = this.resolveConflict(conflict);
      this.applyResolution(actions, resolution);
    }

    return actions;
  }

  private resolveConflict(conflict: InputConflict): ConflictResolution {
    const applicableRules = this.resolutionRules.filter(rule =>
      rule.matches(conflict)
    );

    const rule = this.selectBestRule(applicableRules, conflict);
    return rule.resolve(conflict);
  }
}
```

## State Synchronization

### Cross-Device State Management
```typescript
class CrossDeviceStateManager {
  private deviceStates: Map<DeviceType, DeviceInputState>;
  private stateSynchronizer: StateSynchronizer;

  synchronizeStates(): void {
    const masterState = this.calculateMasterState();

    for (const [deviceType, state] of this.deviceStates) {
      const syncedState = this.stateSynchronizer.synchronize(
        state,
        masterState,
        deviceType
      );

      this.updateDeviceState(deviceType, syncedState);
    }
  }

  private calculateMasterState(): MasterInputState {
    const primaryDevice = this.inputManager.getPrimaryDevice();
    const primaryState = this.deviceStates.get(primaryDevice.deviceType);

    return this.stateSynchronizer.createMasterState(primaryState);
  }
}
```

## Performance Optimization

### Input Processing Optimization
```typescript
class HybridInputOptimizer {
  private processingPipeline: InputProcessingPipeline;
  private devicePriorities: Map<DeviceType, number>;

  optimizeProcessing(inputs: Map<DeviceType, RawInputEvent[]>): void {
    // Prioritize processing based on device importance and input volume
    const sortedDevices = this.sortDevicesByPriority(inputs);

    for (const deviceType of sortedDevices) {
      const deviceInputs = inputs.get(deviceType);
      this.processingPipeline.processDeviceInputs(deviceType, deviceInputs);
    }
  }

  private sortDevicesByPriority(
    inputs: Map<DeviceType, RawInputEvent[]>
  ): DeviceType[] {
    return Array.from(inputs.keys()).sort((a, b) => {
      const priorityA = this.devicePriorities.get(a) ?? 0;
      const priorityB = this.devicePriorities.get(b) ?? 0;

      // Also consider input volume and recency
      const volumeFactorA = inputs.get(a)?.length ?? 0;
      const volumeFactorB = inputs.get(b)?.length ?? 0;

      return (priorityB + volumeFactorB) - (priorityA + volumeFactorA);
    });
  }
}
```

### Memory Management
```typescript
class HybridInputMemoryManager {
  private inputBuffers: Map<DeviceType, CircularBuffer<RawInputEvent>>;
  private stateHistory: CircularBuffer<HybridInputState>;

  manageMemory(): void {
    // Clean up old input events
    for (const [deviceType, buffer] of this.inputBuffers) {
      buffer.cleanup(this.getRetentionTime(deviceType));
    }

    // Compress state history
    this.stateHistory.compress();

    // Release unused device resources
    this.releaseUnusedDevices();
  }

  private getRetentionTime(deviceType: DeviceType): number {
    // Different retention times based on device characteristics
    switch (deviceType) {
      case DeviceType.TOUCH_SCREEN: return 100; // ms
      case DeviceType.GAMEPAD: return 200;
      case DeviceType.KEYBOARD: return 50;
      default: return 100;
    }
  }
}
```

## User Experience Features

### Adaptive UI
```typescript
class AdaptiveInputUI {
  private uiLayoutManager: UILayoutManager;
  private inputVisualizer: InputVisualizer;

  adaptToInputMode(inputMode: InputMode): void {
    switch (inputMode) {
      case InputMode.TOUCH_PRIMARY:
        this.showTouchOptimizedUI();
        break;
      case InputMode.GAMEPAD_PRIMARY:
        this.showGamepadOptimizedUI();
        break;
      case InputMode.HYBRID:
        this.showHybridOptimizedUI();
        break;
    }
  }

  private showTouchOptimizedUI(): void {
    this.uiLayoutManager.applyLayout({
      virtualControls: { visible: true, size: 'large' },
      menus: { touchFriendly: true, gestureEnabled: true },
      hud: { position: 'corners', size: 'medium' }
    });
  }

  private showGamepadOptimizedUI(): void {
    this.uiLayoutManager.applyLayout({
      virtualControls: { visible: false },
      menus: { d-padNavigation: true, buttonPrompts: true },
      hud: { position: 'centered', size: 'small' }
    });
  }
}
```

### Input Mode Switching Feedback
```typescript
class InputModeFeedbackManager {
  private feedbackRenderers: Map<FeedbackType, FeedbackRenderer>;

  showSwitchingFeedback(from: InputMode, to: InputMode): void {
    const feedback = this.createSwitchingFeedback(from, to);

    // Visual feedback
    this.feedbackRenderers.get(FeedbackType.VISUAL)?.render(feedback);

    // Haptic feedback (if available)
    this.feedbackRenderers.get(FeedbackType.HAPTIC)?.render(feedback);

    // Audio feedback
    this.feedbackRenderers.get(FeedbackType.AUDIO)?.render(feedback);
  }

  private createSwitchingFeedback(from: InputMode, to: InputMode): Feedback {
    return {
      type: 'input_mode_switch',
      duration: 200, // ms
      intensity: 0.3,
      pattern: this.getSwitchingPattern(from, to)
    };
  }
}
```

## Testing & Validation

### Multi-Device Testing Framework
```typescript
class HybridInputTestFramework {
  private deviceSimulators: Map<DeviceType, DeviceSimulator>;
  private testScenarios: TestScenario[];

  runHybridInputTests(): Promise<TestResults> {
    const results = new Map<string, TestResult>();

    for (const scenario of this.testScenarios) {
      const result = await this.runScenario(scenario);
      results.set(scenario.name, result);
    }

    return new TestResults(results);
  }

  private async runScenario(scenario: TestScenario): Promise<TestResult> {
    // Simulate multi-device input scenario
    const deviceInputs = await this.simulateDeviceInputs(scenario);
    const actions = this.hybridController.routeInput(deviceInputs);

    return this.validateResults(actions, scenario.expectedResults);
  }
}
```

## Integration Points

### Game Engine Integration
```typescript
interface HybridInputGameAdapter {
  onInputModeChanged(mode: InputMode): void;
  getRequiredInputCapabilities(): InputCapability[];
  handleHybridAction(action: HybridInputAction): void;
}
```

### Platform Integration
```typescript
interface PlatformHybridAdapter {
  detectAvailableDevices(): Promise<DetectedDevice[]>;
  enableDeviceHotswapping(): void;
  getDeviceCapabilities(deviceId: string): DeviceCapabilities;
}
```

## Configuration & Profiles

### Hybrid Input Profiles
```typescript
interface HybridInputProfile {
  id: string;
  name: string;
  primaryDevice: DeviceType;
  switchingStrategy: SwitchingStrategy;
  deviceBindings: Map<DeviceType, InputBinding[]>;
  fusionSettings: FusionSettings;
  uiPreferences: UIPreferences;
}
```

## Metrics & Analytics

### Performance Metrics
```typescript
interface HybridInputMetrics {
  switchingLatency: number;
  inputFusionAccuracy: number;
  deviceUtilization: Map<DeviceType, number>;
  conflictResolutionRate: number;
  userSatisfaction: number;
}
```

## Conclusion

The Hybrid Input Controller architecture provides a seamless, intelligent input experience that adapts to user preferences and game contexts. By supporting automatic device detection, smooth transitions, and intelligent input fusion, the system ensures optimal usability across all supported input modalities while maintaining high performance and accessibility standards.