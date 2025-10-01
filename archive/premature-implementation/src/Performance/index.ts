// Mobile Performance Management System
// Main entry point for all performance optimization components

export { MobilePerformanceManager } from './MobilePerformanceManager';

// Adaptive Quality Components
export { DeviceProfiler } from './adaptive/DeviceProfiler';
export { QualityLevelManager } from './adaptive/QualityLevelManager';
export { DynamicQualityAdjuster } from './adaptive/DynamicQualityAdjuster';

// Thermal Management
export { ThermalMonitor } from './thermal/ThermalMonitor';

// Memory Optimization
export { ObjectPoolManager } from './memory/ObjectPoolManager';
export { AssetStreamingController } from './memory/AssetStreamingController';
export { GarbageCollectionOptimizer } from './memory/GarbageCollectionOptimizer';

// Battery Optimization
export { PowerConsumptionMonitor } from './battery/PowerConsumptionMonitor';

// Frame Rate Control
export { FrameRateController } from './performance/FrameRateController';

// Types
export * from './adaptive/types';

// Usage Example:
/*
import { MobilePerformanceManager } from './performance';

const performanceManager = new MobilePerformanceManager({
  enableAdaptiveQuality: true,
  enableThermalManagement: true,
  enableBatteryOptimization: true,
  enableMemoryOptimization: true,
  targetFPS: 60
});

// Initialize and start
await performanceManager.initialize();
performanceManager.start();

// In your game loop
function gameLoop(deltaTime: number) {
  const metrics = performanceManager.update(deltaTime);

  // Use performance data for optimizations
  if (metrics.thermalState >= ThermalState.WARM) {
    // Reduce quality automatically handled by performance manager
  }

  // Continue with game logic...
}

// Portal integration
await performanceManager.integrateWithPortalSystem(portalManager);
*/