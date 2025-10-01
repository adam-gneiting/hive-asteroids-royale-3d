# Thermal Management Architecture

## Overview

The Thermal Management Architecture provides comprehensive thermal monitoring, throttling prevention, and battery optimization for sustained mobile gaming performance. This system prevents device overheating while maintaining optimal gameplay experience through predictive thermal management and adaptive performance scaling.

## System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                Thermal Management System                    │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────────┐  ┌─────────────────┐  ┌──────────────┐ │
│  │ Thermal Monitor │  │ Prediction      │  │ Battery      │ │
│  │                 │  │ Engine          │  │ Monitor      │ │
│  │ • Temperature   │  │                 │  │              │ │
│  │   Sensors       │  │ • Trend Anal.   │  │ • Level      │ │
│  │ • Thermal State │  │ • Load Pred.    │  │ • Drain Rate │ │
│  │ • History Track │  │ • Thermal Mod.  │  │ • Charging   │ │
│  └─────────────────┘  └─────────────────┘  └──────────────┘ │
│           │                     │                   │       │
│           └─────────────────────┼───────────────────┘       │
│                                 │                           │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │             Throttling Controller                       │ │
│  │                                                         │ │
│  │ • Thermal Thresholds                                    │ │
│  │ • Progressive Throttling                                │ │
│  │ • Emergency Shutdown                                    │ │
│  │ • Recovery Management                                   │ │
│  └─────────────────────────────────────────────────────────┘ │
│                                 │                           │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │           Performance Limiter                           │ │
│  │                                                         │ │
│  │ • Frame Rate Limiting                                   │ │
│  │ • Quality Reduction                                     │ │
│  │ • Feature Disabling                                     │ │
│  │ • Background Task Suspension                            │ │
│  └─────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

## Thermal Monitoring System

### 1. Temperature Sensor Interface
```typescript
interface ThermalSensor {
  // Sensor Access
  getCPUTemperature(): number;
  getGPUTemperature(): number;
  getBatteryTemperature(): number;
  getAmbientTemperature(): number;

  // Sensor Capabilities
  getSensorAccuracy(): SensorAccuracy;
  getSensorUpdateFrequency(): number;
  isTemperatureSensorAvailable(): boolean;
}

enum SensorAccuracy {
  UNRELIABLE = 0,
  LOW = 1,
  MEDIUM = 2,
  HIGH = 3
}

interface TemperatureReading {
  temperature: number;
  sensor: ThermalSensorType;
  timestamp: number;
  accuracy: SensorAccuracy;
  confidence: number;
}

enum ThermalSensorType {
  CPU = 'cpu',
  GPU = 'gpu',
  BATTERY = 'battery',
  AMBIENT = 'ambient',
  SKIN = 'skin'
}
```

### 2. Thermal State Manager
```typescript
class ThermalStateManager {
  private currentState: ThermalState = ThermalState.NORMAL;
  private temperatureHistory: TemperatureReading[] = [];
  private stateTransitionCallbacks = new Map<ThermalState, Function[]>();

  enum ThermalState {
    COLD = 'cold',       // < 35°C - Can boost performance
    NORMAL = 'normal',   // 35-42°C - Normal operation
    WARM = 'warm',       // 42-48°C - Start light throttling
    HOT = 'hot',         // 48-55°C - Moderate throttling
    CRITICAL = 'critical' // > 55°C - Aggressive throttling
  }

  updateThermalState(reading: TemperatureReading): ThermalStateChange {
    this.temperatureHistory.push(reading);
    this.trimHistory();

    const newState = this.calculateThermalState(reading);

    if (newState !== this.currentState) {
      const previousState = this.currentState;
      this.currentState = newState;

      this.notifyStateChange(previousState, newState);

      return {
        changed: true,
        previousState,
        newState,
        temperature: reading.temperature,
        timestamp: reading.timestamp
      };
    }

    return { changed: false, currentState: this.currentState };
  }

  private calculateThermalState(reading: TemperatureReading): ThermalState {
    const temp = reading.temperature;
    const trend = this.calculateTemperatureTrend();

    // Apply hysteresis to prevent rapid state changes
    const hysteresis = this.getHysteresisValue();

    if (temp < 35 - hysteresis) return ThermalState.COLD;
    if (temp < 42 - hysteresis) return ThermalState.NORMAL;
    if (temp < 48 - hysteresis) return ThermalState.WARM;
    if (temp < 55 - hysteresis) return ThermalState.HOT;
    return ThermalState.CRITICAL;
  }

  private calculateTemperatureTrend(): TemperatureTrend {
    if (this.temperatureHistory.length < 3) {
      return TemperatureTrend.STABLE;
    }

    const recent = this.temperatureHistory.slice(-5);
    const slope = this.calculateLinearSlope(recent);

    if (slope > 0.5) return TemperatureTrend.RISING_FAST;
    if (slope > 0.1) return TemperatureTrend.RISING;
    if (slope < -0.5) return TemperatureTrend.FALLING_FAST;
    if (slope < -0.1) return TemperatureTrend.FALLING;
    return TemperatureTrend.STABLE;
  }
}
```

### 3. Thermal Prediction Engine
```typescript
class ThermalPredictionEngine {
  private thermalModel: ThermalModel;
  private predictionWindow = 30; // seconds
  private updateInterval = 1.0; // seconds

  interface ThermalModel {
    cpuThermalMass: number;
    gpuThermalMass: number;
    coolingCoefficient: number;
    ambientInfluence: number;
    workloadInfluence: number;
  }

  predictTemperature(
    currentTemp: number,
    workload: WorkloadProfile,
    timeAhead: number
  ): ThermalPrediction {
    const model = this.thermalModel;

    // Simple thermal model: dT/dt = (heat_generation - cooling) / thermal_mass
    const heatGeneration = this.calculateHeatGeneration(workload);
    const coolingRate = this.calculateCoolingRate(currentTemp);

    let predictedTemp = currentTemp;
    const timeStep = 0.1; // 100ms steps
    const steps = Math.floor(timeAhead / timeStep);

    for (let i = 0; i < steps; i++) {
      const tempChange = (heatGeneration - coolingRate) * timeStep / model.cpuThermalMass;
      predictedTemp += tempChange;

      // Update cooling rate based on new temperature
      coolingRate = this.calculateCoolingRate(predictedTemp);
    }

    const confidence = this.calculatePredictionConfidence(timeAhead);

    return {
      predictedTemperature: predictedTemp,
      timeAhead,
      confidence,
      thermalState: this.getThermalState(predictedTemp),
      recommendedAction: this.getRecommendedAction(predictedTemp)
    };
  }

  private calculateHeatGeneration(workload: WorkloadProfile): number {
    // Heat generation based on CPU/GPU utilization
    const cpuHeat = workload.cpuUtilization * this.thermalModel.cpuThermalMass * 0.1;
    const gpuHeat = workload.gpuUtilization * this.thermalModel.gpuThermalMass * 0.15;

    return cpuHeat + gpuHeat;
  }

  private calculateCoolingRate(temperature: number): number {
    const ambientTemp = 25; // Assumed room temperature
    const tempDiff = temperature - ambientTemp;

    // Newton's law of cooling: rate proportional to temperature difference
    return this.thermalModel.coolingCoefficient * tempDiff;
  }

  calibrateThermalModel(measurements: ThermalMeasurement[]): void {
    // Use collected data to improve thermal model accuracy
    const optimizer = new ThermalModelOptimizer();
    this.thermalModel = optimizer.optimize(this.thermalModel, measurements);
  }
}
```

## Battery Management System

### 1. Battery Monitor
```typescript
class BatteryMonitor {
  private batteryAPI: BatteryAPI;
  private powerProfile: PowerProfile;
  private drainHistory: PowerMeasurement[] = [];

  interface BatteryAPI {
    getBatteryLevel(): number;
    isCharging(): boolean;
    getChargingTime(): number;
    getDischargingTime(): number;
    addEventListener(event: string, callback: Function): void;
  }

  interface PowerMeasurement {
    timestamp: number;
    batteryLevel: number;
    isCharging: boolean;
    screenBrightness: number;
    cpuUsage: number;
    gpuUsage: number;
  }

  getCurrentBatteryState(): BatteryState {
    return {
      level: this.batteryAPI.getBatteryLevel(),
      isCharging: this.batteryAPI.isCharging(),
      drainRate: this.calculateDrainRate(),
      estimatedTimeRemaining: this.estimateTimeRemaining(),
      powerConsumption: this.getCurrentPowerConsumption(),
      thermalImpact: this.assessThermalImpact()
    };
  }

  private calculateDrainRate(): number {
    if (this.drainHistory.length < 2) return 0;

    const recent = this.drainHistory.slice(-10); // Last 10 measurements
    let totalDrain = 0;
    let totalTime = 0;

    for (let i = 1; i < recent.length; i++) {
      const timeDiff = recent[i].timestamp - recent[i-1].timestamp;
      const levelDiff = recent[i-1].batteryLevel - recent[i].batteryLevel;

      if (timeDiff > 0 && levelDiff > 0) {
        totalDrain += levelDiff;
        totalTime += timeDiff;
      }
    }

    return totalTime > 0 ? (totalDrain / totalTime) * 3600 : 0; // %/hour
  }

  optimizeForBatteryLife(): BatteryOptimizations {
    const currentState = this.getCurrentBatteryState();
    const optimizations: BatteryOptimizations = {
      reduceFPS: false,
      lowerQuality: false,
      disableEffects: false,
      dimScreen: false,
      pauseBackground: false
    };

    if (currentState.level < 20) {
      // Aggressive battery saving
      optimizations.reduceFPS = true;
      optimizations.lowerQuality = true;
      optimizations.disableEffects = true;
    } else if (currentState.level < 50) {
      // Moderate battery saving
      optimizations.reduceFPS = true;
      optimizations.lowerQuality = true;
    }

    if (currentState.drainRate > 10) { // More than 10%/hour
      optimizations.reduceFPS = true;
    }

    return optimizations;
  }
}
```

### 2. Power Profile Manager
```typescript
class PowerProfileManager {
  private profiles = new Map<PowerMode, PowerProfile>();
  private currentMode: PowerMode = PowerMode.BALANCED;

  enum PowerMode {
    MAXIMUM_PERFORMANCE = 'max_performance',
    BALANCED = 'balanced',
    POWER_SAVER = 'power_saver',
    ULTRA_SAVER = 'ultra_saver'
  }

  interface PowerProfile {
    mode: PowerMode;
    maxFPS: number;
    maxQualityLevel: QualityLevel;
    cpuGovernor: CPUGovernor;
    gpuFrequency: GPUFrequency;
    screenBrightness: number;
    backgroundProcessing: boolean;
    networkOptimization: boolean;
  }

  constructor() {
    this.initializeProfiles();
  }

  private initializeProfiles(): void {
    this.profiles.set(PowerMode.MAXIMUM_PERFORMANCE, {
      mode: PowerMode.MAXIMUM_PERFORMANCE,
      maxFPS: 60,
      maxQualityLevel: QualityLevel.ULTRA,
      cpuGovernor: CPUGovernor.PERFORMANCE,
      gpuFrequency: GPUFrequency.MAXIMUM,
      screenBrightness: 1.0,
      backgroundProcessing: true,
      networkOptimization: false
    });

    this.profiles.set(PowerMode.BALANCED, {
      mode: PowerMode.BALANCED,
      maxFPS: 60,
      maxQualityLevel: QualityLevel.HIGH,
      cpuGovernor: CPUGovernor.ONDEMAND,
      gpuFrequency: GPUFrequency.ADAPTIVE,
      screenBrightness: 0.8,
      backgroundProcessing: true,
      networkOptimization: true
    });

    this.profiles.set(PowerMode.POWER_SAVER, {
      mode: PowerMode.POWER_SAVER,
      maxFPS: 30,
      maxQualityLevel: QualityLevel.MEDIUM,
      cpuGovernor: CPUGovernor.POWERSAVE,
      gpuFrequency: GPUFrequency.REDUCED,
      screenBrightness: 0.6,
      backgroundProcessing: false,
      networkOptimization: true
    });

    this.profiles.set(PowerMode.ULTRA_SAVER, {
      mode: PowerMode.ULTRA_SAVER,
      maxFPS: 15,
      maxQualityLevel: QualityLevel.LOW,
      cpuGovernor: CPUGovernor.POWERSAVE,
      gpuFrequency: GPUFrequency.MINIMUM,
      screenBrightness: 0.4,
      backgroundProcessing: false,
      networkOptimization: true
    });
  }

  setProfile(mode: PowerMode): void {
    const profile = this.profiles.get(mode);
    if (!profile) return;

    this.currentMode = mode;
    this.applyProfile(profile);
  }

  getOptimalProfile(batteryState: BatteryState, thermalState: ThermalState): PowerMode {
    // Critical thermal state overrides everything
    if (thermalState === ThermalState.CRITICAL) {
      return PowerMode.ULTRA_SAVER;
    }

    // Low battery optimization
    if (batteryState.level < 10) {
      return PowerMode.ULTRA_SAVER;
    }

    if (batteryState.level < 20) {
      return PowerMode.POWER_SAVER;
    }

    // Thermal considerations
    if (thermalState === ThermalState.HOT) {
      return this.currentMode === PowerMode.MAXIMUM_PERFORMANCE ?
        PowerMode.BALANCED : this.currentMode;
    }

    // Default based on charging state
    return batteryState.isCharging ? PowerMode.BALANCED : PowerMode.POWER_SAVER;
  }
}
```

## Throttling Controller

### 1. Progressive Throttling System
```typescript
class ThrottlingController {
  private throttlingLevels = new Map<ThermalState, ThrottlingProfile>();
  private currentThrottling: ThrottlingProfile | null = null;

  interface ThrottlingProfile {
    thermalState: ThermalState;
    maxFPS: number;
    maxQualityLevel: QualityLevel;
    cpuUsageLimit: number;
    gpuUsageLimit: number;
    featureDisabling: FeatureDisabling;
    urgency: ThrottlingUrgency;
  }

  interface FeatureDisabling {
    particles: boolean;
    shadows: boolean;
    postProcessing: boolean;
    ambientAudio: boolean;
    backgroundTasks: boolean;
  }

  enum ThrottlingUrgency {
    NONE = 0,
    LOW = 1,
    MEDIUM = 2,
    HIGH = 3,
    CRITICAL = 4
  }

  constructor() {
    this.initializeThrottlingProfiles();
  }

  private initializeThrottlingProfiles(): void {
    this.throttlingLevels.set(ThermalState.NORMAL, {
      thermalState: ThermalState.NORMAL,
      maxFPS: 60,
      maxQualityLevel: QualityLevel.ULTRA,
      cpuUsageLimit: 100,
      gpuUsageLimit: 100,
      featureDisabling: {
        particles: false,
        shadows: false,
        postProcessing: false,
        ambientAudio: false,
        backgroundTasks: false
      },
      urgency: ThrottlingUrgency.NONE
    });

    this.throttlingLevels.set(ThermalState.WARM, {
      thermalState: ThermalState.WARM,
      maxFPS: 60,
      maxQualityLevel: QualityLevel.HIGH,
      cpuUsageLimit: 90,
      gpuUsageLimit: 90,
      featureDisabling: {
        particles: false,
        shadows: false,
        postProcessing: false,
        ambientAudio: false,
        backgroundTasks: true
      },
      urgency: ThrottlingUrgency.LOW
    });

    this.throttlingLevels.set(ThermalState.HOT, {
      thermalState: ThermalState.HOT,
      maxFPS: 45,
      maxQualityLevel: QualityLevel.MEDIUM,
      cpuUsageLimit: 75,
      gpuUsageLimit: 80,
      featureDisabling: {
        particles: true,
        shadows: true,
        postProcessing: false,
        ambientAudio: true,
        backgroundTasks: true
      },
      urgency: ThrottlingUrgency.MEDIUM
    });

    this.throttlingLevels.set(ThermalState.CRITICAL, {
      thermalState: ThermalState.CRITICAL,
      maxFPS: 30,
      maxQualityLevel: QualityLevel.LOW,
      cpuUsageLimit: 60,
      gpuUsageLimit: 65,
      featureDisabling: {
        particles: true,
        shadows: true,
        postProcessing: true,
        ambientAudio: true,
        backgroundTasks: true
      },
      urgency: ThrottlingUrgency.CRITICAL
    });
  }

  applyThrottling(thermalState: ThermalState): ThrottlingResult {
    const profile = this.throttlingLevels.get(thermalState);
    if (!profile) return { applied: false };

    const previousThrottling = this.currentThrottling;
    this.currentThrottling = profile;

    // Apply throttling settings
    this.setFrameRateLimit(profile.maxFPS);
    this.setQualityLimit(profile.maxQualityLevel);
    this.setResourceLimits(profile.cpuUsageLimit, profile.gpuUsageLimit);
    this.applyFeatureDisabling(profile.featureDisabling);

    return {
      applied: true,
      profile,
      previousProfile: previousThrottling,
      impactLevel: this.calculateImpactLevel(profile)
    };
  }

  private calculateImpactLevel(profile: ThrottlingProfile): ImpactLevel {
    let impactScore = 0;

    // FPS impact
    if (profile.maxFPS < 60) impactScore += (60 - profile.maxFPS) / 60 * 30;

    // Quality impact
    impactScore += (QualityLevel.ULTRA - profile.maxQualityLevel) * 15;

    // Feature disabling impact
    Object.values(profile.featureDisabling).forEach(disabled => {
      if (disabled) impactScore += 10;
    });

    if (impactScore < 20) return ImpactLevel.LOW;
    if (impactScore < 50) return ImpactLevel.MEDIUM;
    if (impactScore < 80) return ImpactLevel.HIGH;
    return ImpactLevel.SEVERE;
  }
}
```

### 2. Emergency Thermal Protection
```typescript
class EmergencyThermalProtection {
  private emergencyThreshold = 60; // Celsius
  private criticalActions: EmergencyAction[] = [];
  private cooldownPeriod = 30; // seconds
  private lastEmergencyTime = 0;

  interface EmergencyAction {
    name: string;
    execute: () => void;
    priority: number;
    reversible: boolean;
  }

  checkEmergencyConditions(temperature: number): EmergencyResponse {
    if (temperature < this.emergencyThreshold) {
      return { emergencyTriggered: false };
    }

    const now = performance.now() / 1000;
    if (now - this.lastEmergencyTime < this.cooldownPeriod) {
      return { emergencyTriggered: false, reason: 'cooldown_active' };
    }

    this.lastEmergencyTime = now;
    this.executeEmergencyProtocol(temperature);

    return {
      emergencyTriggered: true,
      temperature,
      actionsExecuted: this.criticalActions.length,
      estimatedCooldownTime: this.estimateCooldownTime(temperature)
    };
  }

  private executeEmergencyProtocol(temperature: number): void {
    // Sort actions by priority (highest first)
    const sortedActions = [...this.criticalActions].sort((a, b) => b.priority - a.priority);

    for (const action of sortedActions) {
      try {
        action.execute();
        console.warn(`Emergency thermal action executed: ${action.name}`);
      } catch (error) {
        console.error(`Failed to execute emergency action ${action.name}:`, error);
      }
    }

    // Force garbage collection if available
    if (typeof gc === 'function') {
      gc();
    }

    // Request system to reduce background activity
    this.requestSystemThermalManagement();
  }

  private initializeEmergencyActions(): void {
    this.criticalActions = [
      {
        name: 'Force Minimum Quality',
        execute: () => this.forceMinimumQuality(),
        priority: 100,
        reversible: true
      },
      {
        name: 'Reduce Frame Rate to 15 FPS',
        execute: () => this.setEmergencyFrameRate(15),
        priority: 90,
        reversible: true
      },
      {
        name: 'Disable All Effects',
        execute: () => this.disableAllEffects(),
        priority: 80,
        reversible: true
      },
      {
        name: 'Pause Non-Critical Systems',
        execute: () => this.pauseNonCriticalSystems(),
        priority: 70,
        reversible: true
      },
      {
        name: 'Force Memory Cleanup',
        execute: () => this.forceMemoryCleanup(),
        priority: 60,
        reversible: false
      }
    ];
  }

  private estimateCooldownTime(temperature: number): number {
    // Estimate based on temperature difference and typical cooling rates
    const tempDiff = temperature - 45; // Target safe temperature
    const coolingRate = 0.5; // degrees per second (device dependent)

    return Math.max(this.cooldownPeriod, tempDiff / coolingRate);
  }
}
```

## Performance Limiter

### 1. Frame Rate Limiter
```typescript
class FrameRateLimiter {
  private targetFPS = 60;
  private lastFrameTime = 0;
  private frameTimeTarget = 16.67; // 60 FPS in milliseconds
  private adaptiveMode = true;

  limitFrameRate(currentFPS: number, targetFPS: number): FrameLimitResult {
    this.targetFPS = targetFPS;
    this.frameTimeTarget = 1000 / targetFPS;

    const now = performance.now();
    const elapsed = now - this.lastFrameTime;

    if (elapsed < this.frameTimeTarget) {
      const sleepTime = this.frameTimeTarget - elapsed;

      if (this.adaptiveMode) {
        // Use adaptive sleep to prevent frame time variance
        this.adaptiveSleep(sleepTime);
      } else {
        // Simple sleep
        this.sleep(sleepTime);
      }

      return {
        limited: true,
        sleepTime,
        actualFPS: 1000 / (performance.now() - this.lastFrameTime)
      };
    }

    this.lastFrameTime = now;
    return {
      limited: false,
      actualFPS: 1000 / elapsed
    };
  }

  private adaptiveSleep(targetSleepTime: number): void {
    // Implement high-precision frame timing
    const startTime = performance.now();
    const endTime = startTime + targetSleepTime;

    // Busy wait for the last millisecond for precision
    if (targetSleepTime > 1) {
      setTimeout(() => {
        while (performance.now() < endTime) {
          // Busy wait for precision
        }
      }, targetSleepTime - 1);
    } else {
      while (performance.now() < endTime) {
        // Busy wait
      }
    }
  }
}
```

### 2. Resource Usage Limiter
```typescript
class ResourceUsageLimiter {
  private cpuUsageLimit = 100;
  private gpuUsageLimit = 100;
  private memoryUsageLimit = 512; // MB
  private taskQueue: Task[] = [];

  interface ResourceLimits {
    cpuUsage: number;
    gpuUsage: number;
    memoryUsage: number;
    networkBandwidth: number;
  }

  setResourceLimits(limits: ResourceLimits): void {
    this.cpuUsageLimit = limits.cpuUsage;
    this.gpuUsageLimit = limits.gpuUsage;
    this.memoryUsageLimit = limits.memoryUsage;

    this.adjustTaskExecution();
  }

  private adjustTaskExecution(): void {
    // Prioritize tasks based on resource constraints
    this.taskQueue.sort((a, b) => {
      const priorityA = this.calculateTaskPriority(a);
      const priorityB = this.calculateTaskPriority(b);
      return priorityB - priorityA;
    });

    // Defer or cancel low-priority tasks if over resource limits
    this.manageLowPriorityTasks();
  }

  private calculateTaskPriority(task: Task): number {
    let priority = task.basePriority;

    // Adjust based on resource usage
    if (task.estimatedCPUUsage > this.cpuUsageLimit * 0.5) {
      priority -= 20;
    }

    if (task.estimatedGPUUsage > this.gpuUsageLimit * 0.5) {
      priority -= 30;
    }

    if (task.estimatedMemoryUsage > this.memoryUsageLimit * 0.3) {
      priority -= 25;
    }

    return priority;
  }
}
```

## Integration with Performance System

### 1. Thermal-Performance Coordinator
```typescript
class ThermalPerformanceCoordinator {
  private thermalMonitor: ThermalStateManager;
  private batteryMonitor: BatteryMonitor;
  private throttlingController: ThrottlingController;
  private qualitySystem: AdaptiveQualitySystem;

  update(deltaTime: number): void {
    // Get current thermal and battery state
    const thermalState = this.thermalMonitor.getCurrentState();
    const batteryState = this.batteryMonitor.getCurrentBatteryState();

    // Predict thermal trend
    const prediction = this.thermalMonitor.predictThermalState(10); // 10 seconds ahead

    // Determine optimal power profile
    const optimalProfile = this.powerProfileManager.getOptimalProfile(
      batteryState,
      thermalState
    );

    // Apply throttling if needed
    if (thermalState >= ThermalState.WARM || prediction.willOverheat) {
      const throttlingResult = this.throttlingController.applyThrottling(thermalState);

      if (throttlingResult.applied) {
        this.qualitySystem.setMaxQualityLevel(throttlingResult.profile.maxQualityLevel);
        this.notifyThermalThrottling(throttlingResult.impactLevel);
      }
    }

    // Emergency protection
    if (thermalState === ThermalState.CRITICAL) {
      this.emergencyProtection.checkEmergencyConditions(
        this.thermalMonitor.getCurrentTemperature()
      );
    }
  }

  private notifyThermalThrottling(impact: ImpactLevel): void {
    const message = this.generateThermalMessage(impact);
    this.userNotificationSystem.showThermalWarning(message);
  }
}
```

### 2. Platform-Specific Implementation
```typescript
interface PlatformThermalAPI {
  // iOS specific
  subscribeToThermalStateChanges?(callback: (state: any) => void): void;
  getThermalState?(): any;

  // Android specific
  getPowerManagerThermalStatus?(): number;
  registerThermalStatusListener?(callback: (status: number) => void): void;

  // Common
  getBatteryManager(): BatteryManager;
  requestPerformanceMode?(mode: string): boolean;
}

class PlatformThermalAdapter {
  private platformAPI: PlatformThermalAPI;

  constructor(platform: 'ios' | 'android') {
    this.platformAPI = this.initializePlatformAPI(platform);
  }

  private initializePlatformAPI(platform: 'ios' | 'android'): PlatformThermalAPI {
    if (platform === 'ios') {
      return new iOSThermalAPI();
    } else {
      return new AndroidThermalAPI();
    }
  }

  startThermalMonitoring(callback: (state: ThermalState) => void): void {
    if (this.platformAPI.subscribeToThermalStateChanges) {
      // iOS implementation
      this.platformAPI.subscribeToThermalStateChanges((state) => {
        callback(this.mapIOSThermalState(state));
      });
    } else if (this.platformAPI.registerThermalStatusListener) {
      // Android implementation
      this.platformAPI.registerThermalStatusListener((status) => {
        callback(this.mapAndroidThermalStatus(status));
      });
    }
  }
}
```

This thermal management architecture provides comprehensive protection against device overheating while maintaining optimal performance through predictive throttling and adaptive resource management.