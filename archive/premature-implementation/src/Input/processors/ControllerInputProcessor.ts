/**
 * Controller Input Processor
 * Handles gamepad/controller input with auto-switching and button mapping
 */

import {
  InputAction,
  InputDevice,
  DeviceType,
  RawInputEvent,
  Vector2,
  InputActionType,
  DeviceConfiguration,
  InputCapability
} from '../types/InputTypes';

export class ControllerInputProcessor implements InputDevice {
  deviceId: string;
  deviceType: DeviceType = DeviceType.GAMEPAD;
  capabilities: InputCapability[] = [
    { type: 'analog_sticks', supported: true, precision: 65536 },
    { type: 'triggers', supported: true, precision: 256 },
    { type: 'buttons', supported: true },
    { type: 'vibration', supported: true }
  ];
  isConnected: boolean = false;

  private gamepad: Gamepad | null = null;
  private previousState: GamepadState | null = null;
  private buttonMappings: Map<number, string> = new Map();
  private axisMappings: Map<number, string> = new Map();
  private deadzone: number = 0.1;
  private sensitivity: number = 1.0;
  private vibrationEnabled: boolean = true;
  private lastPollTime: number = 0;
  private eventBuffer: RawInputEvent[] = [];

  constructor(gamepadIndex: number) {
    this.deviceId = `gamepad_${gamepadIndex}`;
    this.setupDefaultMappings();
    this.startPolling();
  }

  async initialize(): Promise<void> {
    try {
      // Check if Gamepad API is supported
      if (!('getGamepads' in navigator)) {
        throw new Error('Gamepad API not supported');
      }

      // Setup gamepad event listeners
      this.setupEventListeners();

      // Try to find the gamepad
      await this.findGamepad();

      console.log(`Controller input processor initialized: ${this.deviceId}`);
    } catch (error) {
      console.error('Failed to initialize controller input:', error);
      throw error;
    }
  }

  private setupEventListeners(): void {
    window.addEventListener('gamepadconnected', this.handleGamepadConnected.bind(this));
    window.addEventListener('gamepaddisconnected', this.handleGamepadDisconnected.bind(this));
  }

  private handleGamepadConnected(event: GamepadEvent): void {
    const gamepad = event.gamepad;
    if (gamepad.index.toString() === this.deviceId.split('_')[1]) {
      this.gamepad = gamepad;
      this.isConnected = true;
      console.log(`Gamepad connected: ${gamepad.id}`);
    }
  }

  private handleGamepadDisconnected(event: GamepadEvent): void {
    const gamepad = event.gamepad;
    if (gamepad.index.toString() === this.deviceId.split('_')[1]) {
      this.gamepad = null;
      this.isConnected = false;
      console.log(`Gamepad disconnected: ${gamepad.id}`);
    }
  }

  private async findGamepad(): Promise<void> {
    const gamepads = navigator.getGamepads();
    const gamepadIndex = parseInt(this.deviceId.split('_')[1]);

    if (gamepads[gamepadIndex]) {
      this.gamepad = gamepads[gamepadIndex];
      this.isConnected = true;
    }
  }

  private setupDefaultMappings(): void {
    // Standard gamepad button mappings
    this.buttonMappings.set(0, 'fire');        // A/X button
    this.buttonMappings.set(1, 'special');     // B/Circle button
    this.buttonMappings.set(2, 'jump');        // X/Square button
    this.buttonMappings.set(3, 'menu');        // Y/Triangle button
    this.buttonMappings.set(4, 'left_shoulder'); // LB/L1
    this.buttonMappings.set(5, 'right_shoulder'); // RB/R1
    this.buttonMappings.set(6, 'left_trigger');   // LT/L2
    this.buttonMappings.set(7, 'right_trigger');  // RT/R2
    this.buttonMappings.set(8, 'select');         // Back/Select
    this.buttonMappings.set(9, 'start');          // Start/Options
    this.buttonMappings.set(10, 'left_stick');    // Left stick click
    this.buttonMappings.set(11, 'right_stick');   // Right stick click
    this.buttonMappings.set(12, 'dpad_up');       // D-pad up
    this.buttonMappings.set(13, 'dpad_down');     // D-pad down
    this.buttonMappings.set(14, 'dpad_left');     // D-pad left
    this.buttonMappings.set(15, 'dpad_right');    // D-pad right

    // Axis mappings (stick and trigger axes)
    this.axisMappings.set(0, 'left_stick_x');     // Left stick X
    this.axisMappings.set(1, 'left_stick_y');     // Left stick Y
    this.axisMappings.set(2, 'right_stick_x');    // Right stick X
    this.axisMappings.set(3, 'right_stick_y');    // Right stick Y
  }

  private startPolling(): void {
    const pollRate = 16; // ~60fps
    setInterval(() => {
      if (this.isConnected) {
        this.pollGamepad();
      }
    }, pollRate);
  }

  private pollGamepad(): void {
    if (!this.gamepad) return;

    const timestamp = Date.now();
    const currentState = this.captureGamepadState();

    // Generate events for state changes
    const events = this.generateEventsFromState(currentState, timestamp);
    this.eventBuffer.push(...events);

    this.previousState = currentState;
    this.lastPollTime = timestamp;
  }

  private captureGamepadState(): GamepadState {
    if (!this.gamepad) {
      return { buttons: [], axes: [], timestamp: Date.now() };
    }

    // Refresh gamepad state
    const gamepads = navigator.getGamepads();
    const gamepadIndex = parseInt(this.deviceId.split('_')[1]);
    this.gamepad = gamepads[gamepadIndex];

    if (!this.gamepad) {
      return { buttons: [], axes: [], timestamp: Date.now() };
    }

    return {
      buttons: Array.from(this.gamepad.buttons).map(button => ({
        pressed: button.pressed,
        value: button.value
      })),
      axes: Array.from(this.gamepad.axes),
      timestamp: Date.now()
    };
  }

  private generateEventsFromState(currentState: GamepadState, timestamp: number): RawInputEvent[] {
    const events: RawInputEvent[] = [];

    // Check button changes
    events.push(...this.generateButtonEvents(currentState, timestamp));

    // Check axis changes
    events.push(...this.generateAxisEvents(currentState, timestamp));

    return events;
  }

  private generateButtonEvents(currentState: GamepadState, timestamp: number): RawInputEvent[] {
    const events: RawInputEvent[] = [];

    if (!this.previousState) return events;

    for (let i = 0; i < currentState.buttons.length; i++) {
      const currentButton = currentState.buttons[i];
      const previousButton = this.previousState.buttons[i];

      if (!previousButton) continue;

      // Button press
      if (currentButton.pressed && !previousButton.pressed) {
        events.push({
          deviceId: this.deviceId,
          timestamp,
          eventType: 'buttondown',
          data: {
            buttonIndex: i,
            buttonName: this.buttonMappings.get(i) || `button_${i}`,
            value: currentButton.value
          }
        });
      }

      // Button release
      if (!currentButton.pressed && previousButton.pressed) {
        events.push({
          deviceId: this.deviceId,
          timestamp,
          eventType: 'buttonup',
          data: {
            buttonIndex: i,
            buttonName: this.buttonMappings.get(i) || `button_${i}`,
            value: currentButton.value
          }
        });
      }

      // Analog button value change (for triggers)
      if (Math.abs(currentButton.value - previousButton.value) > 0.01) {
        events.push({
          deviceId: this.deviceId,
          timestamp,
          eventType: 'buttonanalog',
          data: {
            buttonIndex: i,
            buttonName: this.buttonMappings.get(i) || `button_${i}`,
            value: currentButton.value,
            delta: currentButton.value - previousButton.value
          }
        });
      }
    }

    return events;
  }

  private generateAxisEvents(currentState: GamepadState, timestamp: number): RawInputEvent[] {
    const events: RawInputEvent[] = [];

    if (!this.previousState) return events;

    for (let i = 0; i < currentState.axes.length; i++) {
      const currentAxis = currentState.axes[i];
      const previousAxis = this.previousState.axes[i];

      if (previousAxis === undefined) continue;

      // Apply deadzone
      const processedCurrent = this.applyDeadzone(currentAxis);
      const processedPrevious = this.applyDeadzone(previousAxis);

      // Check for significant axis change
      if (Math.abs(processedCurrent - processedPrevious) > 0.01) {
        events.push({
          deviceId: this.deviceId,
          timestamp,
          eventType: 'axismotion',
          data: {
            axisIndex: i,
            axisName: this.axisMappings.get(i) || `axis_${i}`,
            value: processedCurrent,
            delta: processedCurrent - processedPrevious,
            rawValue: currentAxis
          }
        });
      }
    }

    return events;
  }

  private applyDeadzone(value: number): number {
    if (Math.abs(value) < this.deadzone) {
      return 0;
    }

    // Scale the value to account for deadzone
    const sign = Math.sign(value);
    const scaledValue = (Math.abs(value) - this.deadzone) / (1 - this.deadzone);
    return sign * scaledValue * this.sensitivity;
  }

  poll(): RawInputEvent[] {
    const events = [...this.eventBuffer];
    this.eventBuffer = [];
    return events;
  }

  translateToInputActions(rawEvents: RawInputEvent[]): InputAction[] {
    const actions: InputAction[] = [];

    for (const event of rawEvents) {
      const action = this.translateRawEvent(event);
      if (action) {
        actions.push(action);
      }
    }

    return actions;
  }

  private translateRawEvent(event: RawInputEvent): InputAction | null {
    switch (event.eventType) {
      case 'buttondown':
      case 'buttonup':
        return this.translateButtonEvent(event);

      case 'buttonanalog':
        return this.translateAnalogButtonEvent(event);

      case 'axismotion':
        return this.translateAxisEvent(event);

      default:
        return null;
    }
  }

  private translateButtonEvent(event: RawInputEvent): InputAction | null {
    const buttonName = event.data.buttonName;
    const isPressed = event.eventType === 'buttondown';

    let actionType: InputActionType;
    let priority = 2;

    switch (buttonName) {
      case 'fire':
        actionType = InputActionType.FIRE;
        priority = 3;
        break;
      case 'special':
        actionType = InputActionType.SPECIAL;
        priority = 3;
        break;
      case 'menu':
      case 'start':
      case 'select':
        actionType = InputActionType.UI_INTERACT;
        break;
      default:
        actionType = InputActionType.UI_INTERACT;
    }

    return {
      id: `${buttonName}_${event.timestamp}`,
      type: actionType,
      priority,
      timestamp: event.timestamp,
      deviceId: this.deviceId,
      data: {
        buttonStates: new Map([[buttonName, isPressed]]),
        force: event.data.value,
        metadata: {
          buttonIndex: event.data.buttonIndex,
          pressed: isPressed
        }
      }
    };
  }

  private translateAnalogButtonEvent(event: RawInputEvent): InputAction | null {
    const buttonName = event.data.buttonName;

    // Analog buttons are typically triggers
    if (buttonName.includes('trigger')) {
      return {
        id: `${buttonName}_${event.timestamp}`,
        type: InputActionType.FIRE,
        priority: 2,
        timestamp: event.timestamp,
        deviceId: this.deviceId,
        data: {
          force: event.data.value,
          analogValues: new Map([[buttonName, event.data.value]]),
          metadata: {
            buttonIndex: event.data.buttonIndex,
            delta: event.data.delta
          }
        }
      };
    }

    return null;
  }

  private translateAxisEvent(event: RawInputEvent): InputAction | null {
    const axisName = event.data.axisName;
    const value = event.data.value;

    if (axisName.includes('stick')) {
      // Group stick axes into movement actions
      if (axisName.includes('left_stick')) {
        return this.createMovementAction(event, 'left_stick');
      } else if (axisName.includes('right_stick')) {
        return this.createCameraAction(event, 'right_stick');
      }
    }

    return null;
  }

  private createMovementAction(event: RawInputEvent, stickName: string): InputAction {
    const axisName = event.data.axisName;
    const value = event.data.value;

    // Determine if this is X or Y axis
    const isXAxis = axisName.includes('_x');
    const position: Vector2 = isXAxis ? { x: value, y: 0 } : { x: 0, y: value };
    const velocity: Vector2 = {
      x: isXAxis ? event.data.delta * 1000 : 0,
      y: isXAxis ? 0 : event.data.delta * 1000
    };

    return {
      id: `move_${stickName}_${event.timestamp}`,
      type: InputActionType.MOVE,
      priority: 1,
      timestamp: event.timestamp,
      deviceId: this.deviceId,
      data: {
        position,
        velocity,
        analogValues: new Map([[axisName, value]]),
        metadata: {
          stick: stickName,
          axis: axisName,
          rawValue: event.data.rawValue
        }
      }
    };
  }

  private createCameraAction(event: RawInputEvent, stickName: string): InputAction {
    const axisName = event.data.axisName;
    const value = event.data.value;

    const isXAxis = axisName.includes('_x');
    const delta: Vector2 = isXAxis ? { x: value, y: 0 } : { x: 0, y: value };

    return {
      id: `camera_${stickName}_${event.timestamp}`,
      type: InputActionType.CAMERA_CONTROL,
      priority: 1,
      timestamp: event.timestamp,
      deviceId: this.deviceId,
      data: {
        delta,
        analogValues: new Map([[axisName, value]]),
        metadata: {
          stick: stickName,
          axis: axisName,
          sensitivity: this.sensitivity
        }
      }
    };
  }

  getConfiguration(): DeviceConfiguration {
    return {
      sensitivity: this.sensitivity,
      deadzone: this.deadzone,
      acceleration: 1.0,
      customMappings: new Map([...this.buttonMappings, ...this.axisMappings])
    };
  }

  calibrate(): void {
    // Reset deadzone and sensitivity
    this.deadzone = 0.1;
    this.sensitivity = 1.0;
    this.previousState = null;
    console.log(`Controller calibrated: ${this.deviceId}`);
  }

  setDeadzone(deadzone: number): void {
    this.deadzone = Math.max(0, Math.min(1, deadzone));
  }

  setSensitivity(sensitivity: number): void {
    this.sensitivity = Math.max(0.1, Math.min(5.0, sensitivity));
  }

  setVibrationEnabled(enabled: boolean): void {
    this.vibrationEnabled = enabled;
  }

  vibrate(duration: number, strongMagnitude: number = 1.0, weakMagnitude: number = 1.0): void {
    if (!this.vibrationEnabled || !this.gamepad || !this.gamepad.vibrationActuator) {
      return;
    }

    this.gamepad.vibrationActuator.playEffect('dual-rumble', {
      duration,
      strongMagnitude,
      weakMagnitude
    }).catch(error => {
      console.warn('Vibration failed:', error);
    });
  }

  dispose(): void {
    // Remove event listeners
    window.removeEventListener('gamepadconnected', this.handleGamepadConnected.bind(this));
    window.removeEventListener('gamepaddisconnected', this.handleGamepadDisconnected.bind(this));

    // Clear state
    this.gamepad = null;
    this.previousState = null;
    this.eventBuffer = [];
    this.isConnected = false;
  }
}

interface GamepadState {
  buttons: { pressed: boolean; value: number }[];
  axes: number[];
  timestamp: number;
}