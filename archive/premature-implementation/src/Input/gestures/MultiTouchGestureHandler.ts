/**
 * Multi-Touch Gesture Handler
 * Advanced gesture recognition for complex 3D navigation and portal interactions
 */

import {
  TouchPoint,
  TouchPhase,
  GestureType,
  GestureRecognitionResult,
  GestureData,
  Vector2,
  Vector3,
  PortalTransitionData,
  CameraControlData
} from '../types/InputTypes';

export class MultiTouchGestureHandler {
  private activeGestures: Map<string, ActiveMultiTouchGesture> = new Map();
  private gestureHistory: GestureRecognitionResult[] = [];
  private maxHistoryLength: number = 50;

  // Gesture thresholds and parameters
  private readonly PINCH_THRESHOLD = 20; // pixels
  private readonly ROTATION_THRESHOLD = 15; // degrees
  private readonly SWIPE_THRESHOLD = 50; // pixels
  private readonly TAP_TIME_THRESHOLD = 200; // ms
  private readonly LONG_PRESS_THRESHOLD = 800; // ms
  private readonly MULTI_TAP_WINDOW = 400; // ms
  private readonly PORTAL_GESTURE_SIZE = 100; // minimum circle radius for portal
  private readonly CAMERA_SENSITIVITY = 2.0;

  /**
   * Process touch points and recognize multi-touch gestures
   */
  processTouch(touches: TouchPoint[]): GestureRecognitionResult[] {
    const timestamp = Date.now();
    const results: GestureRecognitionResult[] = [];

    // Update active gestures with new touch data
    this.updateActiveGestures(touches, timestamp);

    // Recognize gestures based on touch count
    switch (touches.length) {
      case 0:
        // Handle gesture completion when all touches end
        results.push(...this.finalizeActiveGestures(timestamp));
        break;

      case 1:
        results.push(...this.recognizeSingleTouchGestures(touches[0], timestamp));
        break;

      case 2:
        results.push(...this.recognizeTwoFingerGestures(touches, timestamp));
        break;

      case 3:
        results.push(...this.recognizeThreeFingerGestures(touches, timestamp));
        break;

      case 4:
      case 5:
        results.push(...this.recognizeMultiFingerGestures(touches, timestamp));
        break;
    }

    // Store results in history
    results.forEach(result => this.addToHistory(result));

    // Clean up completed gestures
    this.cleanupCompletedGestures(timestamp);

    return results;
  }

  /**
   * Update active gestures with new touch data
   */
  private updateActiveGestures(touches: TouchPoint[], timestamp: number): void {
    const touchIds = new Set(touches.map(t => t.id));

    // Update existing gestures
    for (const [gestureId, gesture] of this.activeGestures) {
      const relevantTouches = touches.filter(t => gesture.touchIds.has(t.id));

      if (relevantTouches.length > 0) {
        gesture.currentTouches = relevantTouches;
        gesture.lastUpdateTime = timestamp;
        gesture.path.push(...relevantTouches.map(t => t.position));
      }
    }

    // Remove gestures for ended touches
    for (const [gestureId, gesture] of this.activeGestures) {
      const hasActiveTouches = Array.from(gesture.touchIds).some(id => touchIds.has(id));
      if (!hasActiveTouches) {
        gesture.isComplete = true;
      }
    }
  }

  /**
   * Recognize single-touch gestures
   */
  private recognizeSingleTouchGestures(touch: TouchPoint, timestamp: number): GestureRecognitionResult[] {
    const results: GestureRecognitionResult[] = [];

    switch (touch.phase) {
      case TouchPhase.BEGAN:
        this.startSingleTouchGesture(touch, timestamp);
        break;

      case TouchPhase.MOVED:
        results.push(...this.updateSingleTouchGesture(touch, timestamp));
        break;

      case TouchPhase.ENDED:
        results.push(...this.finalizeSingleTouchGesture(touch, timestamp));
        break;
    }

    return results;
  }

  /**
   * Recognize two-finger gestures (pinch, rotate, pan)
   */
  private recognizeTwoFingerGestures(touches: TouchPoint[], timestamp: number): GestureRecognitionResult[] {
    const results: GestureRecognitionResult[] = [];
    const gestureId = `two_finger_${Math.min(touches[0].id, touches[1].id)}_${Math.max(touches[0].id, touches[1].id)}`;

    if (!this.activeGestures.has(gestureId)) {
      this.startTwoFingerGesture(touches, gestureId, timestamp);
    }

    const gesture = this.activeGestures.get(gestureId);
    if (!gesture) return results;

    // Calculate gesture metrics
    const currentDistance = this.calculateDistance(touches[0].position, touches[1].position);
    const currentAngle = this.calculateAngle(touches[0].position, touches[1].position);
    const currentCenter = this.calculateCenter(touches);

    if (gesture.initialDistance && gesture.initialAngle !== undefined && gesture.initialCenter) {
      // Check for pinch/zoom
      const scaleChange = currentDistance / gesture.initialDistance;
      if (Math.abs(scaleChange - 1.0) > 0.1) {
        results.push(this.createPinchGesture(gesture, scaleChange, timestamp));
      }

      // Check for rotation
      let angleChange = currentAngle - gesture.initialAngle;
      // Normalize angle to [-π, π]
      while (angleChange > Math.PI) angleChange -= 2 * Math.PI;
      while (angleChange < -Math.PI) angleChange += 2 * Math.PI;

      if (Math.abs(angleChange) > (this.ROTATION_THRESHOLD * Math.PI / 180)) {
        results.push(this.createRotationGesture(gesture, angleChange, timestamp));
      }

      // Check for two-finger pan
      const centerDelta = {
        x: currentCenter.x - gesture.initialCenter.x,
        y: currentCenter.y - gesture.initialCenter.y
      };
      const panDistance = Math.sqrt(centerDelta.x * centerDelta.x + centerDelta.y * centerDelta.y);

      if (panDistance > this.SWIPE_THRESHOLD) {
        results.push(this.createTwoFingerPanGesture(gesture, centerDelta, timestamp));
      }
    }

    return results;
  }

  /**
   * Recognize three-finger gestures (3D camera control)
   */
  private recognizeThreeFingerGestures(touches: TouchPoint[], timestamp: number): GestureRecognitionResult[] {
    const results: GestureRecognitionResult[] = [];
    const gestureId = 'three_finger_camera';

    if (!this.activeGestures.has(gestureId)) {
      this.startThreeFingerGesture(touches, gestureId, timestamp);
    }

    const gesture = this.activeGestures.get(gestureId);
    if (!gesture || !gesture.initialCenter) return results;

    const currentCenter = this.calculateCenter(touches);
    const centerDelta = {
      x: currentCenter.x - gesture.initialCenter.x,
      y: currentCenter.y - gesture.initialCenter.y
    };

    // Three-finger gestures for 3D camera control
    const movement = Math.sqrt(centerDelta.x * centerDelta.x + centerDelta.y * centerDelta.y);

    if (movement > 20) {
      // Determine camera action based on movement pattern
      const avgY = touches.reduce((sum, t) => sum + t.position.y, 0) / touches.length;
      const initialAvgY = gesture.initialTouches.reduce((sum, t) => sum + t.position.y, 0) / gesture.initialTouches.length;
      const verticalMovement = avgY - initialAvgY;

      let cameraAction: CameraControlData;

      if (Math.abs(verticalMovement) > Math.abs(centerDelta.x)) {
        // Vertical movement - camera zoom
        cameraAction = {
          rotation: { x: 0, y: 0, z: 0 },
          zoom: verticalMovement > 0 ? 0.9 : 1.1,
          smooth: true
        };
      } else {
        // Horizontal movement - camera rotation
        cameraAction = {
          rotation: {
            x: 0,
            y: centerDelta.x * this.CAMERA_SENSITIVITY * Math.PI / 180,
            z: 0
          },
          zoom: 1.0,
          smooth: true
        };
      }

      results.push({
        gesture: GestureType.PAN,
        confidence: Math.min(movement / 100, 1.0),
        data: {
          ...cameraAction,
          centerDelta,
          touchCount: 3
        },
        timestamp
      });
    }

    return results;
  }

  /**
   * Recognize multi-finger gestures (4+ fingers for portal interactions)
   */
  private recognizeMultiFingerGestures(touches: TouchPoint[], timestamp: number): GestureRecognitionResult[] {
    const results: GestureRecognitionResult[] = [];
    const gestureId = `multi_finger_${touches.length}`;

    if (!this.activeGestures.has(gestureId)) {
      this.startMultiFingerGesture(touches, gestureId, timestamp);
    }

    const gesture = this.activeGestures.get(gestureId);
    if (!gesture) return results;

    // Four or five finger gestures for portal interactions
    if (touches.length >= 4) {
      const portalGesture = this.recognizePortalGesture(touches, gesture, timestamp);
      if (portalGesture) {
        results.push(portalGesture);
      }
    }

    return results;
  }

  /**
   * Recognize portal transition gestures
   */
  private recognizePortalGesture(touches: TouchPoint[], gesture: ActiveMultiTouchGesture, timestamp: number): GestureRecognitionResult | null {
    if (!gesture.initialCenter) return null;

    const center = this.calculateCenter(touches);
    const touchPositions = touches.map(t => t.position);

    // Check if touches form a circular pattern
    const isCircular = this.isCircularPattern(touchPositions, center);

    if (isCircular) {
      const radius = this.calculateAverageRadius(touchPositions, center);

      if (radius > this.PORTAL_GESTURE_SIZE) {
        // Calculate portal direction based on gesture movement
        const direction = this.calculatePortalDirection(gesture, center);

        const portalData: PortalTransitionData = {
          portalId: 'gesture_created',
          direction,
          transitionType: 'enter',
          targetPosition: { x: center.x, y: center.y, z: 0 }
        };

        return {
          gesture: GestureType.PORTAL_GESTURE,
          confidence: Math.min(radius / 200, 1.0),
          data: {
            ...portalData,
            center,
            radius,
            touchCount: touches.length,
            duration: timestamp - gesture.startTime
          },
          timestamp
        };
      }
    }

    return null;
  }

  /**
   * Start tracking a single-touch gesture
   */
  private startSingleTouchGesture(touch: TouchPoint, timestamp: number): void {
    const gestureId = `single_${touch.id}`;

    this.activeGestures.set(gestureId, {
      id: gestureId,
      type: 'single_touch',
      startTime: timestamp,
      lastUpdateTime: timestamp,
      touchIds: new Set([touch.id]),
      initialTouches: [touch],
      currentTouches: [touch],
      path: [touch.position],
      isComplete: false,
      data: new Map()
    });
  }

  /**
   * Start tracking a two-finger gesture
   */
  private startTwoFingerGesture(touches: TouchPoint[], gestureId: string, timestamp: number): void {
    const distance = this.calculateDistance(touches[0].position, touches[1].position);
    const angle = this.calculateAngle(touches[0].position, touches[1].position);
    const center = this.calculateCenter(touches);

    this.activeGestures.set(gestureId, {
      id: gestureId,
      type: 'two_finger',
      startTime: timestamp,
      lastUpdateTime: timestamp,
      touchIds: new Set(touches.map(t => t.id)),
      initialTouches: [...touches],
      currentTouches: [...touches],
      path: touches.map(t => t.position),
      isComplete: false,
      initialDistance: distance,
      initialAngle: angle,
      initialCenter: center,
      data: new Map()
    });
  }

  /**
   * Start tracking a three-finger gesture
   */
  private startThreeFingerGesture(touches: TouchPoint[], gestureId: string, timestamp: number): void {
    const center = this.calculateCenter(touches);

    this.activeGestures.set(gestureId, {
      id: gestureId,
      type: 'three_finger',
      startTime: timestamp,
      lastUpdateTime: timestamp,
      touchIds: new Set(touches.map(t => t.id)),
      initialTouches: [...touches],
      currentTouches: [...touches],
      path: touches.map(t => t.position),
      isComplete: false,
      initialCenter: center,
      data: new Map()
    });
  }

  /**
   * Start tracking a multi-finger gesture
   */
  private startMultiFingerGesture(touches: TouchPoint[], gestureId: string, timestamp: number): void {
    const center = this.calculateCenter(touches);

    this.activeGestures.set(gestureId, {
      id: gestureId,
      type: 'multi_finger',
      startTime: timestamp,
      lastUpdateTime: timestamp,
      touchIds: new Set(touches.map(t => t.id)),
      initialTouches: [...touches],
      currentTouches: [...touches],
      path: touches.map(t => t.position),
      isComplete: false,
      initialCenter: center,
      data: new Map()
    });
  }

  /**
   * Utility functions for gesture calculations
   */
  private calculateDistance(p1: Vector2, p2: Vector2): number {
    return Math.sqrt(Math.pow(p2.x - p1.x, 2) + Math.pow(p2.y - p1.y, 2));
  }

  private calculateAngle(p1: Vector2, p2: Vector2): number {
    return Math.atan2(p2.y - p1.y, p2.x - p1.x);
  }

  private calculateCenter(touches: TouchPoint[]): Vector2 {
    return {
      x: touches.reduce((sum, t) => sum + t.position.x, 0) / touches.length,
      y: touches.reduce((sum, t) => sum + t.position.y, 0) / touches.length
    };
  }

  private isCircularPattern(positions: Vector2[], center: Vector2): boolean {
    if (positions.length < 4) return false;

    // Calculate angles of each touch from center
    const angles = positions.map(pos =>
      Math.atan2(pos.y - center.y, pos.x - center.x)
    ).sort((a, b) => a - b);

    // Check if angles are roughly evenly distributed
    const expectedAngleStep = (2 * Math.PI) / positions.length;
    let isEvenlydistributed = true;

    for (let i = 0; i < angles.length; i++) {
      const nextIndex = (i + 1) % angles.length;
      let actualStep = angles[nextIndex] - angles[i];

      if (actualStep < 0) actualStep += 2 * Math.PI;

      const deviation = Math.abs(actualStep - expectedAngleStep);
      if (deviation > Math.PI / 4) { // Allow 45-degree tolerance
        isEvenlydistributed = false;
        break;
      }
    }

    return isEvenlydistributed;
  }

  private calculateAverageRadius(positions: Vector2[], center: Vector2): number {
    const distances = positions.map(pos => this.calculateDistance(pos, center));
    return distances.reduce((sum, d) => sum + d, 0) / distances.length;
  }

  private calculatePortalDirection(gesture: ActiveMultiTouchGesture, currentCenter: Vector2): Vector3 {
    if (!gesture.initialCenter) {
      return { x: 0, y: 0, z: 1 };
    }

    const movement = {
      x: currentCenter.x - gesture.initialCenter.x,
      y: currentCenter.y - gesture.initialCenter.y
    };

    const magnitude = Math.sqrt(movement.x * movement.x + movement.y * movement.y);

    if (magnitude > 0) {
      return {
        x: movement.x / magnitude,
        y: movement.y / magnitude,
        z: 1.0
      };
    }

    return { x: 0, y: 0, z: 1 };
  }

  /**
   * Create specific gesture results
   */
  private createPinchGesture(gesture: ActiveMultiTouchGesture, scale: number, timestamp: number): GestureRecognitionResult {
    return {
      gesture: GestureType.PINCH,
      confidence: Math.min(Math.abs(scale - 1.0) * 2, 1.0),
      data: {
        scale,
        distance: gesture.initialDistance ? gesture.initialDistance * scale : 0,
        duration: timestamp - gesture.startTime,
        touchCount: 2
      },
      timestamp
    };
  }

  private createRotationGesture(gesture: ActiveMultiTouchGesture, angleChange: number, timestamp: number): GestureRecognitionResult {
    return {
      gesture: GestureType.ROTATE,
      confidence: Math.min(Math.abs(angleChange) / Math.PI, 1.0),
      data: {
        rotation: angleChange,
        duration: timestamp - gesture.startTime,
        touchCount: 2
      },
      timestamp
    };
  }

  private createTwoFingerPanGesture(gesture: ActiveMultiTouchGesture, delta: Vector2, timestamp: number): GestureRecognitionResult {
    const distance = Math.sqrt(delta.x * delta.x + delta.y * delta.y);

    return {
      gesture: GestureType.PAN,
      confidence: Math.min(distance / 200, 1.0),
      data: {
        delta,
        distance,
        duration: timestamp - gesture.startTime,
        touchCount: 2
      },
      timestamp
    };
  }

  /**
   * Cleanup and utility methods
   */
  private finalizeActiveGestures(timestamp: number): GestureRecognitionResult[] {
    const results: GestureRecognitionResult[] = [];

    for (const gesture of this.activeGestures.values()) {
      if (gesture.isComplete) {
        // Create final gesture result based on gesture type
        const finalResult = this.createFinalGestureResult(gesture, timestamp);
        if (finalResult) {
          results.push(finalResult);
        }
      }
    }

    return results;
  }

  private createFinalGestureResult(gesture: ActiveMultiTouchGesture, timestamp: number): GestureRecognitionResult | null {
    const duration = timestamp - gesture.startTime;

    if (gesture.type === 'single_touch' && duration < this.TAP_TIME_THRESHOLD) {
      return {
        gesture: GestureType.TAP,
        confidence: 1.0,
        data: {
          position: gesture.initialTouches[0].position,
          duration,
          touchCount: 1
        },
        timestamp
      };
    }

    return null;
  }

  private updateSingleTouchGesture(touch: TouchPoint, timestamp: number): GestureRecognitionResult[] {
    // Implementation for updating single touch gestures during movement
    return [];
  }

  private finalizeSingleTouchGesture(touch: TouchPoint, timestamp: number): GestureRecognitionResult[] {
    // Implementation for finalizing single touch gestures
    return [];
  }

  private cleanupCompletedGestures(timestamp: number): void {
    const maxAge = 5000; // 5 seconds

    for (const [gestureId, gesture] of this.activeGestures) {
      if (gesture.isComplete || (timestamp - gesture.lastUpdateTime) > maxAge) {
        this.activeGestures.delete(gestureId);
      }
    }
  }

  private addToHistory(result: GestureRecognitionResult): void {
    this.gestureHistory.push(result);

    if (this.gestureHistory.length > this.maxHistoryLength) {
      this.gestureHistory.shift();
    }
  }

  /**
   * Public API methods
   */
  getActiveGestures(): ActiveMultiTouchGesture[] {
    return Array.from(this.activeGestures.values());
  }

  getGestureHistory(): GestureRecognitionResult[] {
    return [...this.gestureHistory];
  }

  clearHistory(): void {
    this.gestureHistory = [];
  }

  dispose(): void {
    this.activeGestures.clear();
    this.gestureHistory = [];
  }
}

interface ActiveMultiTouchGesture {
  id: string;
  type: string;
  startTime: number;
  lastUpdateTime: number;
  touchIds: Set<number>;
  initialTouches: TouchPoint[];
  currentTouches: TouchPoint[];
  path: Vector2[];
  isComplete: boolean;
  initialDistance?: number;
  initialAngle?: number;
  initialCenter?: Vector2;
  data: Map<string, any>;
}