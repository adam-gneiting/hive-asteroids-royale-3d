/**
 * Touch Input Processor
 * Handles touch input events and converts them to standardized input actions
 */

import {
  InputAction,
  InputDevice,
  DeviceType,
  RawInputEvent,
  TouchPoint,
  TouchPhase,
  Vector2,
  InputActionType,
  GestureType,
  GestureRecognitionResult
} from '../types/InputTypes';

export class TouchInputProcessor implements InputDevice {
  deviceId: string = 'touch_primary';
  deviceType: DeviceType = DeviceType.TOUCH_SCREEN;
  capabilities = [
    { type: 'multitouch', supported: true, precision: 1.0 },
    { type: 'pressure', supported: true, precision: 1024 },
    { type: 'gesture_recognition', supported: true }
  ];
  isConnected: boolean = false;

  private activeTouches: Map<number, TouchPoint> = new Map();
  private touchHistory: TouchPoint[][] = [];
  private gestureRecognizer: TouchGestureAnalyzer;
  private lastEventTime: number = 0;
  private eventBuffer: RawInputEvent[] = [];
  private maxHistoryLength: number = 100;
  private touchThreshold: number = 0.1; // Minimum movement threshold
  private gestureTimeout: number = 500; // ms

  constructor() {
    this.gestureRecognizer = new TouchGestureAnalyzer();
  }

  async initialize(): Promise<void> {
    try {
      // Check if touch is supported
      if (!('ontouchstart' in window) && !('TouchEvent' in window)) {
        throw new Error('Touch input not supported on this device');
      }

      // Setup touch event listeners
      this.setupEventListeners();
      this.isConnected = true;
      console.log('Touch input processor initialized');
    } catch (error) {
      console.error('Failed to initialize touch input:', error);
      throw error;
    }
  }

  private setupEventListeners(): void {
    const canvas = document.querySelector('canvas') || document.body;

    canvas.addEventListener('touchstart', this.handleTouchStart.bind(this), { passive: false });
    canvas.addEventListener('touchmove', this.handleTouchMove.bind(this), { passive: false });
    canvas.addEventListener('touchend', this.handleTouchEnd.bind(this), { passive: false });
    canvas.addEventListener('touchcancel', this.handleTouchCancel.bind(this), { passive: false });

    // Prevent default touch behaviors
    canvas.addEventListener('touchstart', (e) => e.preventDefault());
    canvas.addEventListener('touchmove', (e) => e.preventDefault());
  }

  private handleTouchStart(event: TouchEvent): void {
    const timestamp = Date.now();
    const rawEvent: RawInputEvent = {
      deviceId: this.deviceId,
      timestamp,
      eventType: 'touchstart',
      data: {
        touches: Array.from(event.touches).map(touch => this.createTouchPoint(touch, TouchPhase.BEGAN, timestamp)),
        changedTouches: Array.from(event.changedTouches).map(touch => this.createTouchPoint(touch, TouchPhase.BEGAN, timestamp))
      }
    };

    this.processRawTouchEvent(rawEvent);
  }

  private handleTouchMove(event: TouchEvent): void {
    const timestamp = Date.now();
    const rawEvent: RawInputEvent = {
      deviceId: this.deviceId,
      timestamp,
      eventType: 'touchmove',
      data: {
        touches: Array.from(event.touches).map(touch => this.createTouchPoint(touch, TouchPhase.MOVED, timestamp)),
        changedTouches: Array.from(event.changedTouches).map(touch => this.createTouchPoint(touch, TouchPhase.MOVED, timestamp))
      }
    };

    this.processRawTouchEvent(rawEvent);
  }

  private handleTouchEnd(event: TouchEvent): void {
    const timestamp = Date.now();
    const rawEvent: RawInputEvent = {
      deviceId: this.deviceId,
      timestamp,
      eventType: 'touchend',
      data: {
        touches: Array.from(event.touches).map(touch => this.createTouchPoint(touch, TouchPhase.STATIONARY, timestamp)),
        changedTouches: Array.from(event.changedTouches).map(touch => this.createTouchPoint(touch, TouchPhase.ENDED, timestamp))
      }
    };

    this.processRawTouchEvent(rawEvent);
  }

  private handleTouchCancel(event: TouchEvent): void {
    const timestamp = Date.now();
    const rawEvent: RawInputEvent = {
      deviceId: this.deviceId,
      timestamp,
      eventType: 'touchcancel',
      data: {
        touches: Array.from(event.touches).map(touch => this.createTouchPoint(touch, TouchPhase.STATIONARY, timestamp)),
        changedTouches: Array.from(event.changedTouches).map(touch => this.createTouchPoint(touch, TouchPhase.CANCELLED, timestamp))
      }
    };

    this.processRawTouchEvent(rawEvent);
  }

  private createTouchPoint(touch: Touch, phase: TouchPhase, timestamp: number): TouchPoint {
    return {
      id: touch.identifier,
      position: { x: touch.clientX, y: touch.clientY },
      pressure: touch.force || 1.0,
      radius: touch.radiusX || 10,
      timestamp,
      phase
    };
  }

  private processRawTouchEvent(rawEvent: RawInputEvent): void {
    this.eventBuffer.push(rawEvent);
    this.lastEventTime = rawEvent.timestamp;

    // Update active touches
    this.updateActiveTouches(rawEvent.data.changedTouches);

    // Store touch history for gesture recognition
    this.storeTouchHistory();

    // Clean up old events
    this.cleanupEventBuffer();
  }

  private updateActiveTouches(changedTouches: TouchPoint[]): void {
    for (const touch of changedTouches) {
      if (touch.phase === TouchPhase.BEGAN || touch.phase === TouchPhase.MOVED) {
        this.activeTouches.set(touch.id, touch);
      } else if (touch.phase === TouchPhase.ENDED || touch.phase === TouchPhase.CANCELLED) {
        this.activeTouches.delete(touch.id);
      }
    }
  }

  private storeTouchHistory(): void {
    const currentTouches = Array.from(this.activeTouches.values());
    this.touchHistory.push([...currentTouches]);

    // Limit history size
    if (this.touchHistory.length > this.maxHistoryLength) {
      this.touchHistory.shift();
    }
  }

  private cleanupEventBuffer(): void {
    const cutoffTime = Date.now() - 1000; // Keep last 1 second
    this.eventBuffer = this.eventBuffer.filter(event => event.timestamp > cutoffTime);
  }

  poll(): RawInputEvent[] {
    const events = [...this.eventBuffer];
    this.eventBuffer = [];
    return events;
  }

  translateToInputActions(rawEvents: RawInputEvent[]): InputAction[] {
    const actions: InputAction[] = [];

    for (const event of rawEvents) {
      // Process basic touch actions
      const basicActions = this.processBasicTouchActions(event);
      actions.push(...basicActions);

      // Process gesture recognition
      const gestureActions = this.processGestureActions(event);
      actions.push(...gestureActions);
    }

    return actions;
  }

  private processBasicTouchActions(event: RawInputEvent): InputAction[] {
    const actions: InputAction[] = [];
    const touches = event.data.changedTouches as TouchPoint[];

    for (const touch of touches) {
      switch (touch.phase) {
        case TouchPhase.BEGAN:
          actions.push(this.createTapAction(touch, event.timestamp));
          break;

        case TouchPhase.MOVED:
          const moveAction = this.createMoveAction(touch, event.timestamp);
          if (moveAction) actions.push(moveAction);
          break;

        case TouchPhase.ENDED:
          actions.push(this.createReleaseAction(touch, event.timestamp));
          break;
      }
    }

    return actions;
  }

  private processGestureActions(event: RawInputEvent): InputAction[] {
    const actions: InputAction[] = [];

    // Use gesture recognizer to detect complex gestures
    const gestures = this.gestureRecognizer.recognizeGestures(this.touchHistory);

    for (const gesture of gestures) {
      const gestureAction = this.createGestureAction(gesture, event.timestamp);
      if (gestureAction) actions.push(gestureAction);
    }

    return actions;
  }

  private createTapAction(touch: TouchPoint, timestamp: number): InputAction {
    return {
      id: `tap_${touch.id}_${timestamp}`,
      type: InputActionType.UI_INTERACT,
      priority: 2,
      timestamp,
      deviceId: this.deviceId,
      data: {
        position: touch.position,
        force: touch.pressure,
        gestureType: GestureType.TAP,
        touches: [touch]
      }
    };
  }

  private createMoveAction(touch: TouchPoint, timestamp: number): InputAction | null {
    const previousTouch = this.getPreviousTouch(touch.id);
    if (!previousTouch) return null;

    const delta = {
      x: touch.position.x - previousTouch.position.x,
      y: touch.position.y - previousTouch.position.y
    };

    // Check if movement is significant enough
    const distance = Math.sqrt(delta.x * delta.x + delta.y * delta.y);
    if (distance < this.touchThreshold) return null;

    const deltaTime = timestamp - previousTouch.timestamp;
    const velocity = deltaTime > 0 ? {
      x: delta.x / deltaTime * 1000, // pixels per second
      y: delta.y / deltaTime * 1000
    } : { x: 0, y: 0 };

    return {
      id: `move_${touch.id}_${timestamp}`,
      type: InputActionType.MOVE,
      priority: 1,
      timestamp,
      deviceId: this.deviceId,
      data: {
        position: touch.position,
        delta,
        velocity,
        touches: [touch]
      }
    };
  }

  private createReleaseAction(touch: TouchPoint, timestamp: number): InputAction {
    return {
      id: `release_${touch.id}_${timestamp}`,
      type: InputActionType.UI_INTERACT,
      priority: 2,
      timestamp,
      deviceId: this.deviceId,
      data: {
        position: touch.position,
        gestureType: GestureType.TAP,
        touches: [touch],
        metadata: { phase: 'ended' }
      }
    };
  }

  private createGestureAction(gesture: GestureRecognitionResult, timestamp: number): InputAction | null {
    let actionType: InputActionType;

    switch (gesture.gesture) {
      case GestureType.SWIPE:
        actionType = InputActionType.MOVE;
        break;
      case GestureType.PINCH:
        actionType = InputActionType.CAMERA_CONTROL;
        break;
      case GestureType.ROTATE:
        actionType = InputActionType.ROTATE;
        break;
      case GestureType.PORTAL_GESTURE:
        actionType = InputActionType.PORTAL_TRANSITION;
        break;
      default:
        actionType = InputActionType.GESTURE;
    }

    return {
      id: `gesture_${gesture.gesture}_${timestamp}`,
      type: actionType,
      priority: 3,
      timestamp,
      deviceId: this.deviceId,
      data: {
        gestureType: gesture.gesture,
        ...gesture.data,
        metadata: { confidence: gesture.confidence }
      }
    };
  }

  private getPreviousTouch(touchId: number): TouchPoint | null {
    // Look for the touch in previous history frames
    for (let i = this.touchHistory.length - 2; i >= 0; i--) {
      const frame = this.touchHistory[i];
      const touch = frame.find(t => t.id === touchId);
      if (touch) return touch;
    }
    return null;
  }

  getConfiguration() {
    return {
      sensitivity: 1.0,
      deadzone: this.touchThreshold,
      acceleration: 1.0,
      customMappings: new Map()
    };
  }

  calibrate(): void {
    // Reset touch processor state
    this.activeTouches.clear();
    this.touchHistory = [];
    this.eventBuffer = [];
    console.log('Touch input processor calibrated');
  }

  dispose(): void {
    // Remove event listeners
    const canvas = document.querySelector('canvas') || document.body;
    canvas.removeEventListener('touchstart', this.handleTouchStart.bind(this));
    canvas.removeEventListener('touchmove', this.handleTouchMove.bind(this));
    canvas.removeEventListener('touchend', this.handleTouchEnd.bind(this));
    canvas.removeEventListener('touchcancel', this.handleTouchCancel.bind(this));

    // Clear state
    this.activeTouches.clear();
    this.touchHistory = [];
    this.eventBuffer = [];
    this.isConnected = false;
  }
}

/**
 * Touch Gesture Analyzer
 * Analyzes touch patterns to recognize complex gestures
 */
export class TouchGestureAnalyzer {
  private readonly minGestureTime = 100; // ms
  private readonly maxGestureTime = 2000; // ms
  private readonly minSwipeDistance = 50; // pixels
  private readonly minPinchDistance = 20; // pixels
  private readonly rotationThreshold = 15; // degrees

  recognizeGestures(touchHistory: TouchPoint[][]): GestureRecognitionResult[] {
    if (touchHistory.length < 2) return [];

    const gestures: GestureRecognitionResult[] = [];

    // Analyze recent touch history
    const recentFrames = touchHistory.slice(-10); // Last 10 frames

    // Check for various gesture types
    gestures.push(...this.detectSwipeGestures(recentFrames));
    gestures.push(...this.detectPinchGestures(recentFrames));
    gestures.push(...this.detectRotationGestures(recentFrames));
    gestures.push(...this.detectPortalGestures(recentFrames));

    return gestures.filter(gesture => gesture.confidence > 0.5);
  }

  private detectSwipeGestures(frames: TouchPoint[][]): GestureRecognitionResult[] {
    const gestures: GestureRecognitionResult[] = [];

    if (frames.length < 3) return gestures;

    // Look for single-finger swipes
    for (let touchId = 0; touchId < 10; touchId++) {
      const touchPath = this.extractTouchPath(frames, touchId);
      if (touchPath.length < 3) continue;

      const swipeGesture = this.analyzeSwipePath(touchPath);
      if (swipeGesture) {
        gestures.push(swipeGesture);
      }
    }

    return gestures;
  }

  private detectPinchGestures(frames: TouchPoint[][]): GestureRecognitionResult[] {
    const gestures: GestureRecognitionResult[] = [];

    // Need at least 2 touches for pinch
    const twoFingerFrames = frames.filter(frame => frame.length >= 2);
    if (twoFingerFrames.length < 3) return gestures;

    const distances = twoFingerFrames.map(frame => {
      const touch1 = frame[0];
      const touch2 = frame[1];
      return Math.sqrt(
        Math.pow(touch2.position.x - touch1.position.x, 2) +
        Math.pow(touch2.position.y - touch1.position.y, 2)
      );
    });

    const initialDistance = distances[0];
    const finalDistance = distances[distances.length - 1];
    const distanceChange = finalDistance - initialDistance;

    if (Math.abs(distanceChange) > this.minPinchDistance) {
      const scale = finalDistance / initialDistance;
      gestures.push({
        gesture: GestureType.PINCH,
        confidence: Math.min(Math.abs(distanceChange) / 100, 1.0),
        data: {
          scale,
          distance: Math.abs(distanceChange),
          duration: twoFingerFrames[twoFingerFrames.length - 1][0].timestamp - twoFingerFrames[0][0].timestamp
        },
        timestamp: Date.now()
      });
    }

    return gestures;
  }

  private detectRotationGestures(frames: TouchPoint[][]): GestureRecognitionResult[] {
    const gestures: GestureRecognitionResult[] = [];

    const twoFingerFrames = frames.filter(frame => frame.length >= 2);
    if (twoFingerFrames.length < 3) return gestures;

    const angles = twoFingerFrames.map(frame => {
      const touch1 = frame[0];
      const touch2 = frame[1];
      return Math.atan2(touch2.position.y - touch1.position.y, touch2.position.x - touch1.position.x);
    });

    let totalRotation = 0;
    for (let i = 1; i < angles.length; i++) {
      let angleDiff = angles[i] - angles[i - 1];

      // Normalize angle difference to [-π, π]
      while (angleDiff > Math.PI) angleDiff -= 2 * Math.PI;
      while (angleDiff < -Math.PI) angleDiff += 2 * Math.PI;

      totalRotation += angleDiff;
    }

    const totalRotationDegrees = Math.abs(totalRotation * 180 / Math.PI);

    if (totalRotationDegrees > this.rotationThreshold) {
      gestures.push({
        gesture: GestureType.ROTATE,
        confidence: Math.min(totalRotationDegrees / 90, 1.0),
        data: {
          rotation: totalRotation,
          duration: twoFingerFrames[twoFingerFrames.length - 1][0].timestamp - twoFingerFrames[0][0].timestamp
        },
        timestamp: Date.now()
      });
    }

    return gestures;
  }

  private detectPortalGestures(frames: TouchPoint[][]): GestureRecognitionResult[] {
    // Detect circular gesture pattern that could trigger portal transitions
    const gestures: GestureRecognitionResult[] = [];

    if (frames.length < 5) return gestures;

    // Look for circular motion patterns
    for (let touchId = 0; touchId < 10; touchId++) {
      const touchPath = this.extractTouchPath(frames, touchId);
      if (touchPath.length < 5) continue;

      const circularGesture = this.analyzeCircularPath(touchPath);
      if (circularGesture) {
        gestures.push({
          gesture: GestureType.PORTAL_GESTURE,
          confidence: circularGesture.confidence,
          data: circularGesture.data,
          timestamp: Date.now()
        });
      }
    }

    return gestures;
  }

  private extractTouchPath(frames: TouchPoint[][], touchId: number): TouchPoint[] {
    const path: TouchPoint[] = [];

    for (const frame of frames) {
      const touch = frame.find(t => t.id === touchId);
      if (touch) {
        path.push(touch);
      }
    }

    return path;
  }

  private analyzeSwipePath(path: TouchPoint[]): GestureRecognitionResult | null {
    if (path.length < 3) return null;

    const start = path[0];
    const end = path[path.length - 1];

    const deltaX = end.position.x - start.position.x;
    const deltaY = end.position.y - start.position.y;
    const distance = Math.sqrt(deltaX * deltaX + deltaY * deltaY);
    const duration = end.timestamp - start.timestamp;

    if (distance < this.minSwipeDistance || duration > this.maxGestureTime) {
      return null;
    }

    const velocity = { x: deltaX / duration * 1000, y: deltaY / duration * 1000 };
    const angle = Math.atan2(deltaY, deltaX);

    return {
      gesture: GestureType.SWIPE,
      confidence: Math.min(distance / 200, 1.0),
      data: {
        startPosition: start.position,
        endPosition: end.position,
        velocity,
        distance,
        angle,
        duration,
        path: path.map(touch => touch.position)
      },
      timestamp: Date.now()
    };
  }

  private analyzeCircularPath(path: TouchPoint[]): { confidence: number; data: any } | null {
    if (path.length < 8) return null;

    // Calculate center point
    const centerX = path.reduce((sum, p) => sum + p.position.x, 0) / path.length;
    const centerY = path.reduce((sum, p) => sum + p.position.y, 0) / path.length;

    // Calculate angles from center
    const angles = path.map(point =>
      Math.atan2(point.position.y - centerY, point.position.x - centerX)
    );

    // Check if the path covers most of a circle
    let totalAngleChange = 0;
    for (let i = 1; i < angles.length; i++) {
      let angleDiff = angles[i] - angles[i - 1];

      // Normalize angle difference
      while (angleDiff > Math.PI) angleDiff -= 2 * Math.PI;
      while (angleDiff < -Math.PI) angleDiff += 2 * Math.PI;

      totalAngleChange += Math.abs(angleDiff);
    }

    // Check if we've covered at least 270 degrees (3/4 of a circle)
    const minCircularMotion = (3 * Math.PI) / 2;

    if (totalAngleChange > minCircularMotion) {
      const confidence = Math.min(totalAngleChange / (2 * Math.PI), 1.0);

      return {
        confidence,
        data: {
          centerPoint: { x: centerX, y: centerY },
          totalRotation: totalAngleChange,
          path: path.map(p => p.position),
          duration: path[path.length - 1].timestamp - path[0].timestamp
        }
      };
    }

    return null;
  }
}