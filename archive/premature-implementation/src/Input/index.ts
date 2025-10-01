/**
 * Hybrid Input System - Main Export Module
 * Exports all input system components and types
 */

// Core Controllers
export { HybridInputController } from './controllers/HybridInputController';

// Input Processors
export { TouchInputProcessor, TouchGestureAnalyzer } from './processors/TouchInputProcessor';
export { ControllerInputProcessor } from './processors/ControllerInputProcessor';

// Gesture Recognition
export { MultiTouchGestureHandler } from './gestures/MultiTouchGestureHandler';

// Network Input Management
export { InputPredictionSystem } from './network/InputPredictionSystem';
export { LagCompensationController } from './network/LagCompensationController';

// Mobile Optimization
export { TouchSensitivityManager } from './mobile/TouchSensitivityManager';
export { BatteryOptimizedInput } from './mobile/BatteryOptimizedInput';

// Types
export * from './types/InputTypes';

// Portal and 3D Navigation Integration
export { PortalInputIntegration } from './integration/PortalInputIntegration';
export { Navigation3DController } from './integration/Navigation3DController';