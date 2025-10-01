/**
 * Navigation 3D Controller
 * Advanced 3D navigation system for asteroid game with smooth movement and camera controls
 */

import {
  Vector3,
  Vector2,
  InputAction,
  CameraControlData,
  InputActionType,
  TouchPoint,
  GestureRecognitionResult,
  GestureType
} from '../types/InputTypes';

export class Navigation3DController {
  private position: Vector3 = { x: 0, y: 0, z: 0 };
  private velocity: Vector3 = { x: 0, y: 0, z: 0 };
  private acceleration: Vector3 = { x: 0, y: 0, z: 0 };
  private rotation: Vector3 = { x: 0, y: 0, z: 0 };
  private angularVelocity: Vector3 = { x: 0, y: 0, z: 0 };

  // Camera state
  private cameraPosition: Vector3 = { x: 0, y: 0, z: 10 };
  private cameraRotation: Vector3 = { x: 0, y: 0, z: 0 };
  private cameraTarget: Vector3 = { x: 0, y: 0, z: 0 };
  private fieldOfView: number = 75; // degrees
  private zoomLevel: number = 1.0;

  // Navigation settings
  private settings: Navigation3DSettings;
  private constraints: NavigationConstraints;

  // Movement state
  private movementState: MovementState;
  private smoothingBuffers: SmoothingBuffers;

  // Input processing
  private lastInputTime: number = 0;
  private inputHistory: NavigationInput[] = [];
  private gestureIntegration: GestureNavigationIntegration;

  // Performance optimization
  private updateThrottle: number = 16; // ~60fps
  private lastUpdateTime: number = 0;

  constructor(settings?: Partial<Navigation3DSettings>) {
    this.settings = this.createDefaultSettings(settings);
    this.constraints = this.createDefaultConstraints();
    this.movementState = this.createInitialMovementState();
    this.smoothingBuffers = this.createSmoothingBuffers();
    this.gestureIntegration = new GestureNavigationIntegration();

    this.startUpdateLoop();
  }

  /**
   * Process input action for 3D navigation
   */
  processNavigationInput(action: InputAction): void {
    const now = Date.now();
    if (now - this.lastInputTime < this.updateThrottle) return;

    const navigationInput = this.convertToNavigationInput(action);
    this.inputHistory.push(navigationInput);

    // Apply input to navigation state
    this.applyNavigationInput(navigationInput);

    // Update movement state
    this.updateMovementState(now);

    this.lastInputTime = now;
  }

  /**
   * Process gesture for 3D navigation
   */
  processGestureNavigation(gesture: GestureRecognitionResult): void {
    const navigationCommand = this.gestureIntegration.interpretGesture(gesture);

    if (navigationCommand) {
      this.executeNavigationCommand(navigationCommand);
    }
  }

  /**
   * Convert input action to navigation input
   */
  private convertToNavigationInput(action: InputAction): NavigationInput {
    const input: NavigationInput = {
      type: this.getNavigationInputType(action.type),
      timestamp: action.timestamp,
      data: {},
      deviceId: action.deviceId
    };

    switch (action.type) {
      case InputActionType.MOVE:
        input.data.movement = this.convertMovementData(action);
        break;

      case InputActionType.CAMERA_CONTROL:
        input.data.camera = this.convertCameraData(action);
        break;

      case InputActionType.ROTATE:
        input.data.rotation = this.convertRotationData(action);
        break;

      case InputActionType.PORTAL_TRANSITION:
        input.data.portal = this.convertPortalData(action);
        break;

      default:
        input.data.raw = action.data;
    }

    return input;
  }

  /**
   * Apply navigation input to current state
   */
  private applyNavigationInput(input: NavigationInput): void {
    switch (input.type) {
      case 'movement':
        this.applyMovementInput(input.data.movement);
        break;

      case 'camera':
        this.applyCameraInput(input.data.camera);
        break;

      case 'rotation':
        this.applyRotationInput(input.data.rotation);
        break;

      case 'portal':
        this.applyPortalInput(input.data.portal);
        break;

      case 'zoom':
        this.applyZoomInput(input.data.zoom);
        break;
    }
  }

  /**
   * Apply movement input
   */
  private applyMovementInput(movement: MovementData | undefined): void {
    if (!movement) return;

    // Convert 2D input to 3D movement
    const worldMovement = this.convertScreenToWorld(movement.delta);

    // Apply movement with smoothing
    const smoothedMovement = this.smoothMovement(worldMovement);

    // Update velocity
    this.velocity.x += smoothedMovement.x * this.settings.movementSensitivity;
    this.velocity.y += smoothedMovement.y * this.settings.movementSensitivity;

    // Handle Z-axis movement (depth)
    if (movement.depth !== undefined) {
      this.velocity.z += movement.depth * this.settings.depthSensitivity;
    }

    // Apply velocity limits
    this.velocity = this.applyVelocityLimits(this.velocity);

    // Update movement state
    this.movementState.isMoving = true;
    this.movementState.lastMovementTime = Date.now();
  }

  /**
   * Apply camera input
   */
  private applyCameraInput(camera: CameraData | undefined): void {
    if (!camera) return;

    // Update camera rotation
    if (camera.rotation) {
      this.angularVelocity.x += camera.rotation.x * this.settings.cameraSensitivity;
      this.angularVelocity.y += camera.rotation.y * this.settings.cameraSensitivity;
      this.angularVelocity.z += camera.rotation.z * this.settings.cameraSensitivity;
    }

    // Handle zoom
    if (camera.zoom !== undefined) {
      this.applyZoom(camera.zoom);
    }

    // Update camera target
    if (camera.target) {
      this.updateCameraTarget(camera.target);
    }

    // Apply angular velocity limits
    this.angularVelocity = this.applyAngularVelocityLimits(this.angularVelocity);
  }

  /**
   * Apply rotation input
   */
  private applyRotationInput(rotation: RotationData | undefined): void {
    if (!rotation) return;

    // Apply object rotation
    this.angularVelocity.x += rotation.deltaX * this.settings.rotationSensitivity;
    this.angularVelocity.y += rotation.deltaY * this.settings.rotationSensitivity;
    this.angularVelocity.z += rotation.deltaZ * this.settings.rotationSensitivity;
  }

  /**
   * Apply portal input
   */
  private applyPortalInput(portal: PortalData | undefined): void {
    if (!portal) return;

    // Handle portal transition
    console.log('Initiating portal transition:', portal);

    // Smooth transition to portal target
    if (portal.targetPosition) {
      this.initiateSmoothTransition(portal.targetPosition);
    }
  }

  /**
   * Apply zoom input
   */
  private applyZoomInput(zoom: ZoomData | undefined): void {
    if (!zoom) return;

    this.applyZoom(zoom.factor);
  }

  /**
   * Update movement state
   */
  private updateMovementState(timestamp: number): void {
    const deltaTime = timestamp - this.lastUpdateTime;
    if (deltaTime <= 0) return;

    const deltaSeconds = deltaTime / 1000;

    // Apply damping
    this.velocity = this.applyDamping(this.velocity, deltaSeconds);
    this.angularVelocity = this.applyAngularDamping(this.angularVelocity, deltaSeconds);

    // Update position
    this.position.x += this.velocity.x * deltaSeconds;
    this.position.y += this.velocity.y * deltaSeconds;
    this.position.z += this.velocity.z * deltaSeconds;

    // Update rotation
    this.rotation.x += this.angularVelocity.x * deltaSeconds;
    this.rotation.y += this.angularVelocity.y * deltaSeconds;
    this.rotation.z += this.angularVelocity.z * deltaSeconds;

    // Apply constraints
    this.position = this.applyPositionConstraints(this.position);
    this.rotation = this.normalizeRotation(this.rotation);

    // Update camera
    this.updateCamera(deltaSeconds);

    // Check if still moving
    const velocityMagnitude = Math.sqrt(
      this.velocity.x ** 2 + this.velocity.y ** 2 + this.velocity.z ** 2
    );

    if (velocityMagnitude < 0.01) {
      this.movementState.isMoving = false;
    }

    this.lastUpdateTime = timestamp;
  }

  /**
   * Update camera position and orientation
   */
  private updateCamera(deltaTime: number): void {
    // Update camera rotation
    this.cameraRotation.x += this.angularVelocity.x * deltaTime;
    this.cameraRotation.y += this.angularVelocity.y * deltaTime;
    this.cameraRotation.z += this.angularVelocity.z * deltaTime;

    // Calculate camera position relative to target
    const distance = 10 / this.zoomLevel;

    this.cameraPosition = {
      x: this.cameraTarget.x + Math.sin(this.cameraRotation.y) * distance,
      y: this.cameraTarget.y + Math.sin(this.cameraRotation.x) * distance,
      z: this.cameraTarget.z + Math.cos(this.cameraRotation.y) * Math.cos(this.cameraRotation.x) * distance
    };

    // Smooth camera following
    if (this.settings.cameraFollowsMovement) {
      const followFactor = this.settings.cameraFollowSpeed * deltaTime;
      this.cameraTarget.x += (this.position.x - this.cameraTarget.x) * followFactor;
      this.cameraTarget.y += (this.position.y - this.cameraTarget.y) * followFactor;
      this.cameraTarget.z += (this.position.z - this.cameraTarget.z) * followFactor;
    }
  }

  /**
   * Execute navigation command
   */
  private executeNavigationCommand(command: NavigationCommand): void {
    switch (command.type) {
      case 'teleport':
        this.teleportTo(command.target!);
        break;

      case 'smooth_move':
        this.initiateSmoothTransition(command.target!);
        break;

      case 'reset_camera':
        this.resetCamera();
        break;

      case 'focus_target':
        if (command.target) {
          this.focusOnTarget(command.target);
        }
        break;

      case 'toggle_free_camera':
        this.toggleFreeCamera();
        break;
    }
  }

  /**
   * Utility methods for movement and camera control
   */
  private convertScreenToWorld(screenDelta: Vector2): Vector3 {
    // Convert screen coordinates to world coordinates
    // This would use the camera's view matrix in a real implementation

    const worldX = screenDelta.x * 0.01; // Scale factor
    const worldY = -screenDelta.y * 0.01; // Flip Y axis
    const worldZ = 0;

    return { x: worldX, y: worldY, z: worldZ };
  }

  private smoothMovement(movement: Vector3): Vector3 {
    // Apply smoothing to movement
    const buffer = this.smoothingBuffers.movement;
    buffer.push(movement);

    if (buffer.length > this.settings.smoothingFrames) {
      buffer.shift();
    }

    // Calculate smoothed movement
    const smoothed = buffer.reduce(
      (acc, move) => ({
        x: acc.x + move.x,
        y: acc.y + move.y,
        z: acc.z + move.z
      }),
      { x: 0, y: 0, z: 0 }
    );

    const count = buffer.length;
    return {
      x: smoothed.x / count,
      y: smoothed.y / count,
      z: smoothed.z / count
    };
  }

  private applyVelocityLimits(velocity: Vector3): Vector3 {
    const maxSpeed = this.settings.maxSpeed;

    return {
      x: Math.max(-maxSpeed, Math.min(maxSpeed, velocity.x)),
      y: Math.max(-maxSpeed, Math.min(maxSpeed, velocity.y)),
      z: Math.max(-maxSpeed, Math.min(maxSpeed, velocity.z))
    };
  }

  private applyAngularVelocityLimits(angularVelocity: Vector3): Vector3 {
    const maxAngularSpeed = this.settings.maxAngularSpeed;

    return {
      x: Math.max(-maxAngularSpeed, Math.min(maxAngularSpeed, angularVelocity.x)),
      y: Math.max(-maxAngularSpeed, Math.min(maxAngularSpeed, angularVelocity.y)),
      z: Math.max(-maxAngularSpeed, Math.min(maxAngularSpeed, angularVelocity.z))
    };
  }

  private applyDamping(velocity: Vector3, deltaTime: number): Vector3 {
    const damping = Math.pow(this.settings.damping, deltaTime);

    return {
      x: velocity.x * damping,
      y: velocity.y * damping,
      z: velocity.z * damping
    };
  }

  private applyAngularDamping(angularVelocity: Vector3, deltaTime: number): Vector3 {
    const damping = Math.pow(this.settings.angularDamping, deltaTime);

    return {
      x: angularVelocity.x * damping,
      y: angularVelocity.y * damping,
      z: angularVelocity.z * damping
    };
  }

  private applyPositionConstraints(position: Vector3): Vector3 {
    const constraints = this.constraints;

    return {
      x: Math.max(constraints.minX, Math.min(constraints.maxX, position.x)),
      y: Math.max(constraints.minY, Math.min(constraints.maxY, position.y)),
      z: Math.max(constraints.minZ, Math.min(constraints.maxZ, position.z))
    };
  }

  private normalizeRotation(rotation: Vector3): Vector3 {
    const normalize = (angle: number) => {
      while (angle > Math.PI) angle -= 2 * Math.PI;
      while (angle < -Math.PI) angle += 2 * Math.PI;
      return angle;
    };

    return {
      x: normalize(rotation.x),
      y: normalize(rotation.y),
      z: normalize(rotation.z)
    };
  }

  private applyZoom(zoomFactor: number): void {
    this.zoomLevel *= zoomFactor;
    this.zoomLevel = Math.max(
      this.settings.minZoom,
      Math.min(this.settings.maxZoom, this.zoomLevel)
    );
  }

  private updateCameraTarget(target: Vector3): void {
    this.cameraTarget = { ...target };
  }

  private teleportTo(target: Vector3): void {
    this.position = { ...target };
    this.velocity = { x: 0, y: 0, z: 0 };
  }

  private initiateSmoothTransition(target: Vector3): void {
    // Start smooth transition to target position
    const transitionDuration = 2000; // 2 seconds
    const startPosition = { ...this.position };
    const startTime = Date.now();

    const animate = () => {
      const elapsed = Date.now() - startTime;
      const progress = Math.min(1, elapsed / transitionDuration);

      // Smooth easing function
      const easedProgress = 0.5 * (1 - Math.cos(progress * Math.PI));

      this.position = {
        x: startPosition.x + (target.x - startPosition.x) * easedProgress,
        y: startPosition.y + (target.y - startPosition.y) * easedProgress,
        z: startPosition.z + (target.z - startPosition.z) * easedProgress
      };

      if (progress < 1) {
        requestAnimationFrame(animate);
      }
    };

    animate();
  }

  private resetCamera(): void {
    this.cameraRotation = { x: 0, y: 0, z: 0 };
    this.cameraTarget = { ...this.position };
    this.zoomLevel = 1.0;
  }

  private focusOnTarget(target: Vector3): void {
    this.cameraTarget = { ...target };
  }

  private toggleFreeCamera(): void {
    this.settings.cameraFollowsMovement = !this.settings.cameraFollowsMovement;
  }

  /**
   * Data conversion methods
   */
  private convertMovementData(action: InputAction): MovementData {
    return {
      delta: action.data.delta || { x: 0, y: 0 },
      velocity: action.data.velocity,
      depth: action.data.metadata?.depth
    };
  }

  private convertCameraData(action: InputAction): CameraData {
    return {
      rotation: action.data.rotation,
      zoom: action.data.zoom,
      target: action.data.target
    };
  }

  private convertRotationData(action: InputAction): RotationData {
    const rotation = action.data.rotation || 0;
    return {
      deltaX: action.data.delta?.x || 0,
      deltaY: action.data.delta?.y || 0,
      deltaZ: rotation
    };
  }

  private convertPortalData(action: InputAction): PortalData {
    return {
      targetPosition: action.data.targetPosition,
      direction: action.data.direction
    };
  }

  /**
   * Factory methods
   */
  private createDefaultSettings(overrides?: Partial<Navigation3DSettings>): Navigation3DSettings {
    return {
      movementSensitivity: 1.0,
      cameraSensitivity: 1.0,
      rotationSensitivity: 1.0,
      depthSensitivity: 0.5,
      maxSpeed: 10.0,
      maxAngularSpeed: Math.PI,
      damping: 0.95,
      angularDamping: 0.9,
      cameraFollowsMovement: true,
      cameraFollowSpeed: 2.0,
      smoothingFrames: 5,
      minZoom: 0.1,
      maxZoom: 10.0,
      ...overrides
    };
  }

  private createDefaultConstraints(): NavigationConstraints {
    return {
      minX: -1000,
      maxX: 1000,
      minY: -1000,
      maxY: 1000,
      minZ: -1000,
      maxZ: 1000
    };
  }

  private createInitialMovementState(): MovementState {
    return {
      isMoving: false,
      lastMovementTime: 0,
      currentSpeed: 0,
      direction: { x: 0, y: 0, z: 0 }
    };
  }

  private createSmoothingBuffers(): SmoothingBuffers {
    return {
      movement: [],
      rotation: [],
      zoom: []
    };
  }

  private getNavigationInputType(actionType: InputActionType): NavigationInputType {
    switch (actionType) {
      case InputActionType.MOVE:
        return 'movement';
      case InputActionType.CAMERA_CONTROL:
        return 'camera';
      case InputActionType.ROTATE:
        return 'rotation';
      case InputActionType.PORTAL_TRANSITION:
        return 'portal';
      default:
        return 'movement';
    }
  }

  /**
   * Start update loop
   */
  private startUpdateLoop(): void {
    const update = () => {
      const now = Date.now();
      if (now - this.lastUpdateTime >= this.updateThrottle) {
        this.updateMovementState(now);
      }
      requestAnimationFrame(update);
    };

    update();
  }

  /**
   * Public API
   */
  public getPosition(): Vector3 {
    return { ...this.position };
  }

  public getVelocity(): Vector3 {
    return { ...this.velocity };
  }

  public getRotation(): Vector3 {
    return { ...this.rotation };
  }

  public getCameraState(): CameraState {
    return {
      position: { ...this.cameraPosition },
      rotation: { ...this.cameraRotation },
      target: { ...this.cameraTarget },
      fieldOfView: this.fieldOfView,
      zoomLevel: this.zoomLevel
    };
  }

  public getMovementState(): MovementState {
    return { ...this.movementState };
  }

  public updateSettings(newSettings: Partial<Navigation3DSettings>): void {
    this.settings = { ...this.settings, ...newSettings };
  }

  public updateConstraints(newConstraints: Partial<NavigationConstraints>): void {
    this.constraints = { ...this.constraints, ...newConstraints };
  }

  public dispose(): void {
    // Cleanup resources
    this.inputHistory = [];
    this.smoothingBuffers.movement = [];
    this.smoothingBuffers.rotation = [];
    this.smoothingBuffers.zoom = [];
  }
}

/**
 * Gesture Navigation Integration
 * Interprets gestures for 3D navigation commands
 */
class GestureNavigationIntegration {
  interpretGesture(gesture: GestureRecognitionResult): NavigationCommand | null {
    switch (gesture.gesture) {
      case GestureType.DOUBLE_TAP:
        return {
          type: 'reset_camera'
        };

      case GestureType.LONG_PRESS:
        return {
          type: 'toggle_free_camera'
        };

      case GestureType.PINCH:
        // Pinch gestures handle zoom through camera input
        return null;

      case GestureType.PORTAL_GESTURE:
        if (gesture.data.centerPoint) {
          return {
            type: 'teleport',
            target: {
              x: gesture.data.centerPoint.x * 0.01,
              y: gesture.data.centerPoint.y * 0.01,
              z: 0
            }
          };
        }
        return null;

      default:
        return null;
    }
  }
}

// Type definitions
interface Navigation3DSettings {
  movementSensitivity: number;
  cameraSensitivity: number;
  rotationSensitivity: number;
  depthSensitivity: number;
  maxSpeed: number;
  maxAngularSpeed: number;
  damping: number;
  angularDamping: number;
  cameraFollowsMovement: boolean;
  cameraFollowSpeed: number;
  smoothingFrames: number;
  minZoom: number;
  maxZoom: number;
}

interface NavigationConstraints {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
  minZ: number;
  maxZ: number;
}

interface MovementState {
  isMoving: boolean;
  lastMovementTime: number;
  currentSpeed: number;
  direction: Vector3;
}

interface SmoothingBuffers {
  movement: Vector3[];
  rotation: Vector3[];
  zoom: number[];
}

type NavigationInputType = 'movement' | 'camera' | 'rotation' | 'portal' | 'zoom';

interface NavigationInput {
  type: NavigationInputType;
  timestamp: number;
  data: {
    movement?: MovementData;
    camera?: CameraData;
    rotation?: RotationData;
    portal?: PortalData;
    zoom?: ZoomData;
    raw?: any;
  };
  deviceId?: string;
}

interface MovementData {
  delta: Vector2;
  velocity?: Vector2;
  depth?: number;
}

interface CameraData {
  rotation?: Vector3;
  zoom?: number;
  target?: Vector3;
}

interface RotationData {
  deltaX: number;
  deltaY: number;
  deltaZ: number;
}

interface PortalData {
  targetPosition?: Vector3;
  direction?: Vector3;
}

interface ZoomData {
  factor: number;
}

interface NavigationCommand {
  type: 'teleport' | 'smooth_move' | 'reset_camera' | 'focus_target' | 'toggle_free_camera';
  target?: Vector3;
}

interface CameraState {
  position: Vector3;
  rotation: Vector3;
  target: Vector3;
  fieldOfView: number;
  zoomLevel: number;
}