/**
 * Hybrid Input Controller
 * Main controller that seamlessly switches between touch and controller input
 */

import {
  InputAction,
  InputDevice,
  DeviceType,
  RawInputEvent,
  InputState,
  InputSystemConfig,
  InputEventHandler,
  DeviceEventHandler,
  ErrorEventHandler,
  InputError,
  InputMetrics
} from '../types/InputTypes';

export class HybridInputController {
  private devices: Map<string, InputDevice> = new Map();
  private activeDeviceType: DeviceType = DeviceType.TOUCH_SCREEN;
  private inputState: InputState;
  private config: InputSystemConfig;
  private eventHandlers: Map<string, InputEventHandler[]> = new Map();
  private deviceHandlers: DeviceEventHandler[] = [];
  private errorHandlers: ErrorEventHandler[] = [];
  private lastInputTime: number = 0;
  private autoSwitchEnabled: boolean = true;
  private switchCooldown: number = 500; // ms
  private lastSwitchTime: number = 0;
  private metrics: InputMetrics;

  constructor(config: InputSystemConfig) {
    this.config = config;
    this.inputState = this.createInitialState();
    this.metrics = this.createInitialMetrics();
    this.setupAutoSwitching();
  }

  /**
   * Register an input device
   */
  async registerDevice(device: InputDevice): Promise<void> {
    try {
      await device.initialize();
      this.devices.set(device.deviceId, device);

      // Auto-switch to controller if it's connected
      if (device.deviceType === DeviceType.GAMEPAD && device.isConnected) {
        this.switchToDeviceType(DeviceType.GAMEPAD);
      }

      this.notifyDeviceEvent(device, 'connected');
      console.log(`Input device registered: ${device.deviceId} (${device.deviceType})`);
    } catch (error) {
      this.handleError({
        code: 'DEVICE_REGISTRATION_FAILED',
        message: `Failed to register device ${device.deviceId}: ${error.message}`,
        deviceId: device.deviceId,
        timestamp: Date.now()
      });
    }
  }

  /**
   * Unregister an input device
   */
  unregisterDevice(deviceId: string): void {
    const device = this.devices.get(deviceId);
    if (device) {
      device.dispose();
      this.devices.delete(deviceId);

      // Switch back to touch if this was the active controller
      if (device.deviceType === this.activeDeviceType && device.deviceType !== DeviceType.TOUCH_SCREEN) {
        this.switchToDeviceType(DeviceType.TOUCH_SCREEN);
      }

      this.notifyDeviceEvent(device, 'disconnected');
      console.log(`Input device unregistered: ${deviceId}`);
    }
  }

  /**
   * Process raw input events from all devices
   */
  processInput(): InputAction[] {
    const startTime = performance.now();
    const actions: InputAction[] = [];

    try {
      // Poll all active devices
      for (const device of this.devices.values()) {
        if (!device.isConnected) continue;

        const events = device.poll();
        for (const event of events) {
          const processedActions = this.processRawEvent(event);
          actions.push(...processedActions);
        }
      }

      // Update metrics
      this.updateMetrics(performance.now() - startTime, actions.length);

      // Update input state
      this.updateInputState(actions);

      return actions;
    } catch (error) {
      this.handleError({
        code: 'INPUT_PROCESSING_FAILED',
        message: `Failed to process input: ${error.message}`,
        timestamp: Date.now()
      });
      return [];
    }
  }

  /**
   * Process a single raw input event
   */
  private processRawEvent(event: RawInputEvent): InputAction[] {
    // Check for auto-switching
    if (this.autoSwitchEnabled) {
      this.checkAutoSwitch(event);
    }

    // Only process events from active device type
    const device = this.devices.get(event.deviceId);
    if (!device || device.deviceType !== this.activeDeviceType) {
      return [];
    }

    // Convert raw event to input actions
    return this.translateEvent(event);
  }

  /**
   * Check if we should auto-switch device types
   */
  private checkAutoSwitch(event: RawInputEvent): void {
    const device = this.devices.get(event.deviceId);
    if (!device) return;

    const now = Date.now();
    if (now - this.lastSwitchTime < this.switchCooldown) return;

    // Switch to controller if we detect gamepad input
    if (device.deviceType === DeviceType.GAMEPAD && this.activeDeviceType !== DeviceType.GAMEPAD) {
      this.switchToDeviceType(DeviceType.GAMEPAD);
      return;
    }

    // Switch to touch if we detect touch input and no recent gamepad activity
    if (device.deviceType === DeviceType.TOUCH_SCREEN &&
        this.activeDeviceType !== DeviceType.TOUCH_SCREEN &&
        now - this.getLastGamepadActivity() > 2000) {
      this.switchToDeviceType(DeviceType.TOUCH_SCREEN);
    }
  }

  /**
   * Switch to a specific device type
   */
  private switchToDeviceType(deviceType: DeviceType): void {
    if (this.activeDeviceType === deviceType) return;

    const previousType = this.activeDeviceType;
    this.activeDeviceType = deviceType;
    this.lastSwitchTime = Date.now();

    console.log(`Input switched from ${previousType} to ${deviceType}`);

    // Notify listeners about the switch
    this.notifyInputEvent({
      id: `switch_${Date.now()}`,
      type: 'ui_interact' as any,
      priority: 1,
      timestamp: Date.now(),
      data: {
        metadata: {
          switchType: 'device_type_change',
          from: previousType,
          to: deviceType
        }
      }
    });
  }

  /**
   * Translate raw event to input actions
   */
  private translateEvent(event: RawInputEvent): InputAction[] {
    const device = this.devices.get(event.deviceId);
    if (!device) return [];

    // Device-specific translation logic will be handled by processors
    // This is a simplified version for the main controller
    return [{
      id: `action_${event.timestamp}_${Math.random()}`,
      type: this.determineActionType(event),
      priority: 1,
      timestamp: event.timestamp,
      deviceId: event.deviceId,
      data: event.data
    }];
  }

  /**
   * Determine action type from raw event
   */
  private determineActionType(event: RawInputEvent): any {
    // Basic heuristics - processors will do more sophisticated detection
    if (event.eventType.includes('move')) return 'move';
    if (event.eventType.includes('button') || event.eventType.includes('tap')) return 'fire';
    if (event.eventType.includes('gesture')) return 'gesture';
    return 'ui_interact';
  }

  /**
   * Update input state with new actions
   */
  private updateInputState(actions: InputAction[]): void {
    const now = Date.now();
    this.inputState.lastInputTime = now;

    for (const action of actions) {
      this.inputState.activeActions.add(action.id);

      // Update velocity if movement action
      if (action.data.velocity) {
        this.inputState.inputVelocity = action.data.velocity;
      }
    }

    // Clean up old actions
    this.cleanupOldActions(now);
  }

  /**
   * Clean up old actions from state
   */
  private cleanupOldActions(now: number): void {
    const maxAge = 1000; // 1 second
    for (const actionId of this.inputState.activeActions) {
      const actionTime = parseInt(actionId.split('_')[1]);
      if (now - actionTime > maxAge) {
        this.inputState.activeActions.delete(actionId);
      }
    }
  }

  /**
   * Get the last gamepad activity time
   */
  private getLastGamepadActivity(): number {
    let lastActivity = 0;
    for (const device of this.devices.values()) {
      if (device.deviceType === DeviceType.GAMEPAD) {
        const deviceState = this.inputState.deviceStates.get(device.deviceId);
        if (deviceState && deviceState.lastActivity > lastActivity) {
          lastActivity = deviceState.lastActivity;
        }
      }
    }
    return lastActivity;
  }

  /**
   * Update performance metrics
   */
  private updateMetrics(processingTime: number, actionCount: number): void {
    this.metrics.inputLatency = processingTime;
    this.metrics.cpuUsage = (processingTime / 16.67) * 100; // Percentage of 60fps frame

    // Update error rate
    const errorCount = this.errorHandlers.length;
    this.metrics.errorRate = errorCount / (actionCount || 1);
  }

  /**
   * Setup auto-switching behavior
   */
  private setupAutoSwitching(): void {
    // Monitor device connections
    setInterval(() => {
      this.checkDeviceConnections();
    }, 1000);
  }

  /**
   * Check device connection status
   */
  private checkDeviceConnections(): void {
    for (const device of this.devices.values()) {
      if (!device.isConnected) {
        this.unregisterDevice(device.deviceId);
      }
    }
  }

  /**
   * Event handler management
   */
  addEventListener(eventType: string, handler: InputEventHandler): void {
    if (!this.eventHandlers.has(eventType)) {
      this.eventHandlers.set(eventType, []);
    }
    this.eventHandlers.get(eventType)!.push(handler);
  }

  removeEventListener(eventType: string, handler: InputEventHandler): void {
    const handlers = this.eventHandlers.get(eventType);
    if (handlers) {
      const index = handlers.indexOf(handler);
      if (index >= 0) {
        handlers.splice(index, 1);
      }
    }
  }

  addDeviceEventListener(handler: DeviceEventHandler): void {
    this.deviceHandlers.push(handler);
  }

  addErrorEventListener(handler: ErrorEventHandler): void {
    this.errorHandlers.push(handler);
  }

  /**
   * Notify event handlers
   */
  private notifyInputEvent(action: InputAction): void {
    const handlers = this.eventHandlers.get(action.type);
    if (handlers) {
      handlers.forEach(handler => {
        try {
          handler(action);
        } catch (error) {
          console.error('Error in input event handler:', error);
        }
      });
    }
  }

  private notifyDeviceEvent(device: InputDevice, event: 'connected' | 'disconnected'): void {
    this.deviceHandlers.forEach(handler => {
      try {
        handler(device, event);
      } catch (error) {
        console.error('Error in device event handler:', error);
      }
    });
  }

  private handleError(error: InputError): void {
    this.errorHandlers.forEach(handler => {
      try {
        handler(error);
      } catch (handlerError) {
        console.error('Error in error handler:', handlerError);
      }
    });
  }

  /**
   * Utility methods
   */
  getActiveDeviceType(): DeviceType {
    return this.activeDeviceType;
  }

  getInputState(): Readonly<InputState> {
    return this.inputState;
  }

  getMetrics(): Readonly<InputMetrics> {
    return this.metrics;
  }

  setAutoSwitchEnabled(enabled: boolean): void {
    this.autoSwitchEnabled = enabled;
  }

  dispose(): void {
    // Clean up all devices
    for (const device of this.devices.values()) {
      device.dispose();
    }
    this.devices.clear();

    // Clear all event handlers
    this.eventHandlers.clear();
    this.deviceHandlers.length = 0;
    this.errorHandlers.length = 0;
  }

  private createInitialState(): InputState {
    return {
      activeActions: new Set(),
      deviceStates: new Map(),
      lastInputTime: 0,
      inputVelocity: { x: 0, y: 0 },
      gestureState: {
        activeGestures: new Map(),
        gestureHistory: [],
        recognitionEnabled: true
      }
    };
  }

  private createInitialMetrics(): InputMetrics {
    return {
      inputLatency: 0,
      memoryUsage: 0,
      cpuUsage: 0,
      gestureAccuracy: 0,
      networkDelay: 0,
      errorRate: 0,
      frameDrops: 0,
      batteryImpact: 0
    };
  }
}