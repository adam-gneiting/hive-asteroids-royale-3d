/**
 * Core Input System Types
 * Comprehensive type definitions for the hybrid input system
 */

// Base Input Types
export interface Vector2 {
  x: number;
  y: number;
}

export interface Vector3 {
  x: number;
  y: number;
  z: number;
}

export enum InputActionType {
  MOVE = 'move',
  ROTATE = 'rotate',
  FIRE = 'fire',
  SPECIAL = 'special',
  UI_INTERACT = 'ui_interact',
  GESTURE = 'gesture',
  PORTAL_TRANSITION = 'portal_transition',
  CAMERA_CONTROL = 'camera_control'
}

export enum DeviceType {
  TOUCH_SCREEN = 'touch_screen',
  GAMEPAD = 'gamepad',
  KEYBOARD = 'keyboard',
  MOUSE = 'mouse',
  MOTION_SENSOR = 'motion_sensor',
  ACCESSIBILITY = 'accessibility'
}

export enum GestureType {
  TAP = 'tap',
  DOUBLE_TAP = 'double_tap',
  LONG_PRESS = 'long_press',
  SWIPE = 'swipe',
  PINCH = 'pinch',
  ROTATE = 'rotate',
  PAN = 'pan',
  MULTI_FINGER_TAP = 'multi_finger_tap',
  CIRCULAR_GESTURE = 'circular_gesture',
  PORTAL_GESTURE = 'portal_gesture'
}

// Input Action Interface
export interface InputAction {
  id: string;
  type: InputActionType;
  priority: number;
  timestamp: number;
  deviceId?: string;
  data: InputActionData;
  predicted?: boolean;
  networkSync?: boolean;
}

export interface InputActionData {
  position?: Vector2;
  delta?: Vector2;
  velocity?: Vector2;
  force?: number;
  rotation?: number;
  scale?: number;
  gestureType?: GestureType;
  touches?: TouchPoint[];
  buttonStates?: Map<string, boolean>;
  analogValues?: Map<string, number>;
  metadata?: Record<string, any>;
}

// Touch Input Types
export interface TouchPoint {
  id: number;
  position: Vector2;
  pressure: number;
  radius: number;
  timestamp: number;
  phase: TouchPhase;
}

export enum TouchPhase {
  BEGAN = 'began',
  MOVED = 'moved',
  ENDED = 'ended',
  CANCELLED = 'cancelled',
  STATIONARY = 'stationary'
}

// Gesture Recognition Types
export interface GestureRecognitionResult {
  gesture: GestureType;
  confidence: number;
  data: GestureData;
  timestamp: number;
}

export interface GestureData {
  startPosition?: Vector2;
  endPosition?: Vector2;
  velocity?: Vector2;
  distance?: number;
  angle?: number;
  scale?: number;
  rotation?: number;
  duration?: number;
  touchCount?: number;
  path?: Vector2[];
}

// Device Abstraction
export interface InputDevice {
  deviceId: string;
  deviceType: DeviceType;
  capabilities: InputCapability[];
  isConnected: boolean;
  batteryLevel?: number;
  initialize(): Promise<void>;
  poll(): RawInputEvent[];
  calibrate?(): void;
  getConfiguration(): DeviceConfiguration;
  dispose(): void;
}

export interface InputCapability {
  type: string;
  supported: boolean;
  precision?: number;
  range?: [number, number];
}

export interface DeviceConfiguration {
  sensitivity: number;
  deadzone: number;
  acceleration: number;
  customMappings: Map<string, string>;
}

// Raw Input Events
export interface RawInputEvent {
  deviceId: string;
  timestamp: number;
  eventType: string;
  data: Record<string, any>;
  confidence?: number;
  sequenceNumber?: number;
}

// Network Input Types
export interface NetworkInputAction extends InputAction {
  playerId: string;
  serverTimestamp: number;
  latency: number;
  predictionId?: string;
}

export interface InputPrediction {
  id: string;
  action: InputAction;
  confidence: number;
  validUntil: number;
  correctionApplied?: boolean;
}

// Mobile Optimization Types
export interface TouchSensitivitySettings {
  deadzone: number;
  sensitivity: number;
  acceleration: number;
  gestureThreshold: number;
  multiTouchEnabled: boolean;
  hapticFeedback: boolean;
}

export interface BatteryOptimizationSettings {
  enabled: boolean;
  lowPowerThreshold: number;
  reducedFrameRate: number;
  disableHaptics: boolean;
  simplifyGestures: boolean;
}

// Input State Management
export interface InputState {
  activeActions: Set<string>;
  deviceStates: Map<string, DeviceState>;
  lastInputTime: number;
  inputVelocity: Vector2;
  gestureState: GestureState;
  networkState?: NetworkInputState;
}

export interface DeviceState {
  deviceId: string;
  connected: boolean;
  lastActivity: number;
  currentInputs: Map<string, any>;
  calibrationData?: CalibrationData;
}

export interface GestureState {
  activeGestures: Map<string, ActiveGesture>;
  gestureHistory: GestureRecognitionResult[];
  recognitionEnabled: boolean;
}

export interface ActiveGesture {
  id: string;
  type: GestureType;
  startTime: number;
  currentData: GestureData;
  touches: TouchPoint[];
}

export interface NetworkInputState {
  latency: number;
  predictionEnabled: boolean;
  activePredictions: Map<string, InputPrediction>;
  lastSyncTime: number;
}

export interface CalibrationData {
  centerPoint: Vector2;
  deadzone: number;
  range: Vector2;
  timestamp: number;
}

// Configuration Types
export interface InputSystemConfig {
  enablePrediction: boolean;
  enableNetworkSync: boolean;
  gestureRecognitionEnabled: boolean;
  hapticFeedbackEnabled: boolean;
  batteryOptimizationEnabled: boolean;
  debugMode: boolean;
  maxInputHistory: number;
  inputPollingRate: number;
  networkSyncRate: number;
}

// Validation and Error Types
export interface ValidationResult {
  isValid: boolean;
  sanitizedAction?: InputAction;
  violations: string[];
}

export interface InputError {
  code: string;
  message: string;
  deviceId?: string;
  timestamp: number;
  stack?: string;
}

// Portal and 3D Navigation Types
export interface PortalTransitionData {
  portalId: string;
  direction: Vector3;
  transitionType: 'enter' | 'exit';
  targetPosition?: Vector3;
}

export interface CameraControlData {
  rotation: Vector3;
  zoom: number;
  target?: Vector3;
  smooth: boolean;
}

// Performance Monitoring
export interface InputMetrics {
  inputLatency: number;
  memoryUsage: number;
  cpuUsage: number;
  gestureAccuracy: number;
  networkDelay: number;
  errorRate: number;
  frameDrops: number;
  batteryImpact: number;
}

// Event Handlers
export type InputEventHandler = (action: InputAction) => void;
export type GestureEventHandler = (gesture: GestureRecognitionResult) => void;
export type DeviceEventHandler = (device: InputDevice, event: 'connected' | 'disconnected') => void;
export type ErrorEventHandler = (error: InputError) => void;