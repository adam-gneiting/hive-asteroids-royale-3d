/**
 * Portal Input Integration
 * Integrates input system with portal transitions and 3D navigation
 */

import {
  InputAction,
  GestureRecognitionResult,
  PortalTransitionData,
  CameraControlData,
  Vector3,
  GestureType,
  InputActionType
} from '../types/InputTypes';

import { MultiTouchGestureHandler } from '../gestures/MultiTouchGestureHandler';
import { HybridInputController } from '../controllers/HybridInputController';

export class PortalInputIntegration {
  private gestureHandler: MultiTouchGestureHandler;
  private inputController: HybridInputController;
  private portalManager: PortalManager;
  private navigationController: Navigation3DController;

  // Portal gesture configuration
  private portalGestureThreshold: number = 100; // Minimum radius for portal activation
  private portalActivationTime: number = 1500; // Time to hold gesture for activation
  private activePortalGestures: Map<string, PortalGestureState> = new Map();

  // Navigation integration
  private navigationCallbacks: NavigationCallbacks;
  private lastNavigationUpdate: number = 0;
  private navigationSmoothingFactor: number = 0.2;

  constructor(
    gestureHandler: MultiTouchGestureHandler,
    inputController: HybridInputController,
    navigationCallbacks: NavigationCallbacks
  ) {
    this.gestureHandler = gestureHandler;
    this.inputController = inputController;
    this.navigationCallbacks = navigationCallbacks;
    this.portalManager = new PortalManager();
    this.navigationController = new Navigation3DController();

    this.setupIntegration();
  }

  /**
   * Set up integration between input system and portal/navigation systems
   */
  private setupIntegration(): void {
    // Listen for gesture events from the gesture handler
    this.inputController.addEventListener('gesture', this.handleGestureInput.bind(this));

    // Listen for movement events for 3D navigation
    this.inputController.addEventListener('move', this.handleMovementInput.bind(this));
    this.inputController.addEventListener('camera_control', this.handleCameraInput.bind(this));

    // Set up portal detection
    this.setupPortalDetection();
  }

  /**
   * Handle gesture input for portal interactions
   */
  private handleGestureInput(action: InputAction): void {
    if (action.type !== InputActionType.GESTURE) return;

    const gestureType = action.data.gestureType;

    switch (gestureType) {
      case GestureType.PORTAL_GESTURE:
        this.handlePortalGesture(action);
        break;

      case GestureType.CIRCULAR_GESTURE:
        this.handleCircularGesture(action);
        break;

      case GestureType.MULTI_FINGER_TAP:
        this.handleMultiFingerTap(action);
        break;

      default:
        // Pass through other gestures to navigation system
        this.forwardToNavigation(action);
    }
  }

  /**
   * Handle movement input for 3D navigation
   */
  private handleMovementInput(action: InputAction): void {
    if (!action.data.position || !action.data.velocity) return;

    const now = Date.now();
    if (now - this.lastNavigationUpdate < 16) return; // Limit to ~60fps

    // Convert 2D input to 3D navigation
    const navigationInput = this.convert2DTo3DNavigation(action);

    // Apply smoothing to prevent jittery movement
    const smoothedInput = this.applyNavigationSmoothing(navigationInput);

    // Send to navigation system
    if (this.navigationCallbacks.onMovementUpdate) {
      this.navigationCallbacks.onMovementUpdate(smoothedInput);
    }

    this.lastNavigationUpdate = now;
  }

  /**
   * Handle camera control input
   */
  private handleCameraInput(action: InputAction): void {
    if (!action.data.delta) return;

    const cameraData: CameraControlData = {
      rotation: {
        x: action.data.delta.y * 0.002, // Convert pixel movement to radians
        y: action.data.delta.x * 0.002,
        z: 0
      },
      zoom: action.data.scale || 1.0,
      smooth: true
    };

    if (this.navigationCallbacks.onCameraUpdate) {
      this.navigationCallbacks.onCameraUpdate(cameraData);
    }
  }

  /**
   * Handle portal gesture activation
   */
  private handlePortalGesture(action: InputAction): void {
    const gestureId = `portal_${action.timestamp}`;
    const gestureData = action.data;

    // Check if gesture meets portal activation criteria
    if (this.isValidPortalGesture(gestureData)) {
      const portalState: PortalGestureState = {
        id: gestureId,
        startTime: action.timestamp,
        centerPoint: gestureData.center || { x: 0, y: 0 },
        radius: gestureData.radius || 0,
        touchCount: gestureData.touchCount || 4,
        isActive: true,
        activationProgress: 0
      };

      this.activePortalGestures.set(gestureId, portalState);
      this.startPortalActivation(portalState);
    }
  }

  /**
   * Handle circular gesture (potential portal trigger)
   */
  private handleCircularGesture(action: InputAction): void {
    const gestureData = action.data;

    // Check if circular gesture could be a portal
    if (gestureData.totalRotation && Math.abs(gestureData.totalRotation) > Math.PI) {
      // Full rotation detected - could be portal activation
      const portalCandidate: PortalTransitionData = {
        portalId: `circular_${action.timestamp}`,
        direction: this.calculatePortalDirection(gestureData),
        transitionType: 'enter',
        targetPosition: this.worldPositionFromScreen(gestureData.centerPoint)
      };

      this.attemptPortalActivation(portalCandidate);
    }
  }

  /**
   * Handle multi-finger tap (portal shortcut)
   */
  private handleMultiFingerTap(action: InputAction): void {
    const touchCount = action.data.touchCount || 0;

    if (touchCount >= 5) {
      // Five finger tap - instant portal activation
      const portalData: PortalTransitionData = {
        portalId: `instant_${action.timestamp}`,
        direction: { x: 0, y: 0, z: 1 },
        transitionType: 'enter',
        targetPosition: this.worldPositionFromScreen(action.data.position)
      };

      this.activatePortal(portalData);
    }
  }

  /**
   * Convert 2D touch input to 3D navigation
   */
  private convert2DTo3DNavigation(action: InputAction): Navigation3DInput {
    const position = action.data.position!;
    const velocity = action.data.velocity!;

    // Map screen coordinates to 3D world space
    const worldPosition = this.worldPositionFromScreen(position);
    const worldVelocity = this.worldVelocityFromScreen(velocity);

    return {
      position: worldPosition,
      velocity: worldVelocity,
      timestamp: action.timestamp,
      inputType: 'touch',
      deviceId: action.deviceId
    };
  }

  /**
   * Apply smoothing to navigation input
   */
  private applyNavigationSmoothing(input: Navigation3DInput): Navigation3DInput {
    // Simple exponential smoothing
    const factor = this.navigationSmoothingFactor;

    return {
      ...input,
      velocity: {
        x: input.velocity.x * factor,
        y: input.velocity.y * factor,
        z: input.velocity.z * factor
      }
    };
  }

  /**
   * Start portal activation sequence
   */
  private startPortalActivation(portalState: PortalGestureState): void {
    const activationTimer = setInterval(() => {
      const elapsed = Date.now() - portalState.startTime;
      portalState.activationProgress = Math.min(1.0, elapsed / this.portalActivationTime);

      // Provide visual feedback
      if (this.navigationCallbacks.onPortalActivationProgress) {
        this.navigationCallbacks.onPortalActivationProgress(portalState.activationProgress);
      }

      if (portalState.activationProgress >= 1.0) {
        clearInterval(activationTimer);
        this.completePortalActivation(portalState);
      }
    }, 50); // Update every 50ms

    // Store timer for cleanup
    portalState.activationTimer = activationTimer;

    // Set timeout for gesture timeout
    setTimeout(() => {
      if (portalState.isActive && portalState.activationProgress < 1.0) {
        this.cancelPortalActivation(portalState.id);
      }
    }, this.portalActivationTime + 500);
  }

  /**
   * Complete portal activation
   */
  private completePortalActivation(portalState: PortalGestureState): void {
    const portalData: PortalTransitionData = {
      portalId: portalState.id,
      direction: this.calculatePortalDirection({
        centerPoint: portalState.centerPoint,
        touchCount: portalState.touchCount
      }),
      transitionType: 'enter',
      targetPosition: this.worldPositionFromScreen(portalState.centerPoint)
    };

    this.activatePortal(portalData);
    this.activePortalGestures.delete(portalState.id);
  }

  /**
   * Cancel portal activation
   */
  private cancelPortalActivation(gestureId: string): void {
    const portalState = this.activePortalGestures.get(gestureId);
    if (portalState) {
      portalState.isActive = false;

      if (portalState.activationTimer) {
        clearInterval(portalState.activationTimer);
      }

      this.activePortalGestures.delete(gestureId);

      // Notify cancellation
      if (this.navigationCallbacks.onPortalActivationCancelled) {
        this.navigationCallbacks.onPortalActivationCancelled(gestureId);
      }
    }
  }

  /**
   * Attempt portal activation
   */
  private attemptPortalActivation(portalData: PortalTransitionData): void {
    // Check if portal can be activated at this location
    if (this.portalManager.canActivatePortal(portalData.targetPosition)) {
      this.activatePortal(portalData);
    } else {
      // Provide feedback that portal cannot be activated here
      if (this.navigationCallbacks.onPortalActivationFailed) {
        this.navigationCallbacks.onPortalActivationFailed('invalid_location');
      }
    }
  }

  /**
   * Activate portal
   */
  private activatePortal(portalData: PortalTransitionData): void {
    console.log('Portal activated:', portalData);

    // Trigger portal activation
    if (this.navigationCallbacks.onPortalActivated) {
      this.navigationCallbacks.onPortalActivated(portalData);
    }

    // Provide haptic feedback if available
    this.triggerHapticFeedback('portal_activation');

    // Start portal transition
    this.portalManager.activatePortal(portalData);
  }

  /**
   * Setup portal detection from world state
   */
  private setupPortalDetection(): void {
    // This would integrate with the game's portal system
    // to detect when portals are nearby and can be activated
  }

  /**
   * Utility methods
   */
  private isValidPortalGesture(gestureData: any): boolean {
    const radius = gestureData.radius || 0;
    const touchCount = gestureData.touchCount || 0;

    return radius >= this.portalGestureThreshold && touchCount >= 4;
  }

  private calculatePortalDirection(gestureData: any): Vector3 {
    // Calculate portal direction based on gesture characteristics
    const centerPoint = gestureData.centerPoint || { x: 0, y: 0 };

    // For now, use a simple forward direction
    return { x: 0, y: 0, z: 1 };
  }

  private worldPositionFromScreen(screenPos: { x: number; y: number } | undefined): Vector3 {
    if (!screenPos) return { x: 0, y: 0, z: 0 };

    // Convert screen coordinates to 3D world coordinates
    // This would use the camera's projection matrix in a real implementation
    const normalizedX = (screenPos.x / window.innerWidth) * 2 - 1;
    const normalizedY = -((screenPos.y / window.innerHeight) * 2 - 1);

    return {
      x: normalizedX * 10, // Scale to world units
      y: normalizedY * 10,
      z: 0
    };
  }

  private worldVelocityFromScreen(screenVel: { x: number; y: number }): Vector3 {
    // Convert screen velocity to world velocity
    const scale = 0.01; // Scaling factor

    return {
      x: screenVel.x * scale,
      y: -screenVel.y * scale, // Flip Y for 3D coordinates
      z: 0
    };
  }

  private forwardToNavigation(action: InputAction): void {
    // Forward other gestures to the navigation system
    if (this.navigationCallbacks.onGestureInput) {
      this.navigationCallbacks.onGestureInput(action);
    }
  }

  private triggerHapticFeedback(type: string): void {
    // Trigger haptic feedback if supported
    if (navigator.vibrate) {
      switch (type) {
        case 'portal_activation':
          navigator.vibrate([100, 50, 100, 50, 200]);
          break;
        default:
          navigator.vibrate(50);
      }
    }
  }

  /**
   * Public API
   */
  public setPortalGestureThreshold(threshold: number): void {
    this.portalGestureThreshold = threshold;
  }

  public setPortalActivationTime(time: number): void {
    this.portalActivationTime = time;
  }

  public getActivePortalGestures(): PortalGestureState[] {
    return Array.from(this.activePortalGestures.values());
  }

  public cancelAllPortalGestures(): void {
    for (const gestureId of this.activePortalGestures.keys()) {
      this.cancelPortalActivation(gestureId);
    }
  }

  public dispose(): void {
    this.cancelAllPortalGestures();
    this.portalManager.dispose();
  }
}

/**
 * Portal Manager
 * Manages portal states and transitions
 */
class PortalManager {
  private activePortals: Map<string, Portal> = new Map();

  canActivatePortal(position: Vector3): boolean {
    // Check if portal can be activated at this position
    // This would check game rules, proximity to existing portals, etc.
    return true; // Simplified for now
  }

  activatePortal(portalData: PortalTransitionData): void {
    const portal: Portal = {
      id: portalData.portalId,
      position: portalData.targetPosition!,
      direction: portalData.direction,
      isActive: true,
      createdAt: Date.now()
    };

    this.activePortals.set(portal.id, portal);

    // Start portal visual effects, sounds, etc.
    console.log('Portal opened:', portal);
  }

  dispose(): void {
    this.activePortals.clear();
  }
}

/**
 * Navigation 3D Controller
 * Handles 3D navigation logic
 */
class Navigation3DController {
  private currentPosition: Vector3 = { x: 0, y: 0, z: 0 };
  private currentVelocity: Vector3 = { x: 0, y: 0, z: 0 };

  updatePosition(input: Navigation3DInput): void {
    // Update 3D position based on input
    this.currentPosition = input.position;
    this.currentVelocity = input.velocity;
  }

  getCurrentPosition(): Vector3 {
    return { ...this.currentPosition };
  }

  getCurrentVelocity(): Vector3 {
    return { ...this.currentVelocity };
  }
}

// Type definitions
interface PortalGestureState {
  id: string;
  startTime: number;
  centerPoint: { x: number; y: number };
  radius: number;
  touchCount: number;
  isActive: boolean;
  activationProgress: number;
  activationTimer?: number;
}

interface Navigation3DInput {
  position: Vector3;
  velocity: Vector3;
  timestamp: number;
  inputType: 'touch' | 'controller';
  deviceId?: string;
}

interface Portal {
  id: string;
  position: Vector3;
  direction: Vector3;
  isActive: boolean;
  createdAt: number;
}

interface NavigationCallbacks {
  onMovementUpdate?: (input: Navigation3DInput) => void;
  onCameraUpdate?: (camera: CameraControlData) => void;
  onPortalActivated?: (portal: PortalTransitionData) => void;
  onPortalActivationProgress?: (progress: number) => void;
  onPortalActivationCancelled?: (gestureId: string) => void;
  onPortalActivationFailed?: (reason: string) => void;
  onGestureInput?: (action: InputAction) => void;
}