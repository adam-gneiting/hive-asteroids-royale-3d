import { DeviceProfiler } from './adaptive/DeviceProfiler';
import { QualityLevelManager } from './adaptive/QualityLevelManager';
import { DynamicQualityAdjuster } from './adaptive/DynamicQualityAdjuster';
import { ThermalMonitor } from './thermal/ThermalMonitor';
import { ObjectPoolManager } from './memory/ObjectPoolManager';
import { PowerConsumptionMonitor } from './battery/PowerConsumptionMonitor';
import { FrameRateController } from './performance/FrameRateController';
import {
  DeviceTier,
  QualityLevel,
  PerformanceMetrics,
  ThermalState,
  AdaptationEvent,
  HardwareProfile
} from './adaptive/types';

interface PerformanceConfig {
  enableAdaptiveQuality: boolean;
  enableThermalManagement: boolean;
  enableBatteryOptimization: boolean;
  enableMemoryOptimization: boolean;
  targetFPS: number;
  qualityUpdateInterval: number;
}

interface PerformanceStatus {
  deviceTier: DeviceTier;
  currentQuality: QualityLevel;
  currentFPS: number;
  thermalState: ThermalState;
  batteryLevel: number;
  memoryUsage: number;
  isOptimized: boolean;
}

export class MobilePerformanceManager extends EventTarget {
  private deviceProfiler: DeviceProfiler;
  private qualityManager: QualityLevelManager;
  private qualityAdjuster: DynamicQualityAdjuster;
  private thermalMonitor: ThermalMonitor;
  private objectPoolManager: ObjectPoolManager;
  private powerMonitor: PowerConsumptionMonitor;
  private frameRateController: FrameRateController;

  private isInitialized = false;
  private isRunning = false;
  private updateInterval: number | null = null;
  private config: PerformanceConfig;
  private deviceProfile: HardwareProfile | null = null;

  constructor(config?: Partial<PerformanceConfig>) {
    super();

    this.config = {
      enableAdaptiveQuality: true,
      enableThermalManagement: true,
      enableBatteryOptimization: true,
      enableMemoryOptimization: true,
      targetFPS: 60,
      qualityUpdateInterval: 1000,
      ...config
    };

    this.initializeComponents();
  }

  async initialize(): Promise<void> {
    if (this.isInitialized) return;

    try {
      // Profile the device
      this.deviceProfile = await this.deviceProfiler.detectHardware();
      const deviceTier = await this.deviceProfiler.classifyDevice();

      // Initialize quality management
      await this.qualityManager.initializeForDevice(deviceTier);

      // Start monitoring systems
      if (this.config.enableThermalManagement) {
        await this.thermalMonitor.start();
      }

      if (this.config.enableBatteryOptimization) {
        await this.powerMonitor.start();
      }

      if (this.config.enableMemoryOptimization) {
        this.objectPoolManager.preWarmPools();
      }

      // Configure frame rate controller
      this.frameRateController.setTargetFPS(this.config.targetFPS);

      this.setupEventHandlers();
      this.isInitialized = true;

      // Store initialization data in hive memory
      await this.storeHiveMemoryData('initialization', {
        deviceProfile: this.deviceProfile,
        deviceTier,
        initialQuality: this.qualityManager.getCurrentLevel(),
        timestamp: Date.now()
      });

      this.dispatchEvent(new CustomEvent('initialized', {
        detail: { deviceTier, deviceProfile: this.deviceProfile }
      }));
    } catch (error) {
      console.error('Failed to initialize performance manager:', error);
      throw error;
    }
  }

  start(): void {
    if (!this.isInitialized || this.isRunning) return;

    this.isRunning = true;
    this.startPerformanceLoop();

    this.dispatchEvent(new CustomEvent('started'));
  }

  stop(): void {
    if (!this.isRunning) return;

    this.isRunning = false;

    if (this.updateInterval) {
      clearInterval(this.updateInterval);
      this.updateInterval = null;
    }

    this.thermalMonitor.stop();
    this.powerMonitor.stop();

    this.dispatchEvent(new CustomEvent('stopped'));
  }

  update(deltaTime: number): PerformanceMetrics {
    const metrics = this.gatherPerformanceMetrics(deltaTime);

    if (this.config.enableAdaptiveQuality) {
      this.qualityAdjuster.update(deltaTime, metrics);
    }

    if (this.config.enableThermalManagement) {
      this.frameRateController.optimizeForThermal(metrics.thermalState);
    }

    if (this.config.enableBatteryOptimization) {
      this.frameRateController.optimizeForBattery(metrics.batteryLevel);
    }

    if (this.config.enableMemoryOptimization) {
      this.objectPoolManager.monitorMemoryPressure();
    }

    // Record frame timing
    this.frameRateController.recordFrame(
      metrics.frameTime,
      metrics.cpuTime,
      metrics.gpuTime
    );

    return metrics;
  }

  getPerformanceStatus(): PerformanceStatus {
    const thermalData = this.thermalMonitor.getThermalData();
    const batteryData = this.powerMonitor.getCurrentBatteryData();
    const memoryStats = this.objectPoolManager.getMemoryStats();

    return {
      deviceTier: this.deviceProfile ? this.getDeviceTierFromProfile(this.deviceProfile) : DeviceTier.MID_RANGE,
      currentQuality: this.qualityManager.getCurrentLevel(),
      currentFPS: this.frameRateController.getCurrentFPS(),
      thermalState: thermalData.state,
      batteryLevel: batteryData.level,
      memoryUsage: memoryStats.heapUsed / memoryStats.heapTotal,
      isOptimized: this.isPerformanceOptimal()
    };
  }

  getDeviceProfile(): HardwareProfile | null {
    return this.deviceProfile;
  }

  getQualityManager(): QualityLevelManager {
    return this.qualityManager;
  }

  getThermalMonitor(): ThermalMonitor {
    return this.thermalMonitor;
  }

  getObjectPoolManager(): ObjectPoolManager {
    return this.objectPoolManager;
  }

  getPowerMonitor(): PowerConsumptionMonitor {
    return this.powerMonitor;
  }

  getFrameRateController(): FrameRateController {
    return this.frameRateController;
  }

  // Portal system integration
  async integrateWithPortalSystem(portalManager: any): Promise<void> {
    // Register performance callbacks with portal system
    portalManager.registerPerformanceProvider(this);

    // Provide portal-specific optimizations
    portalManager.on('portalActivation', (portalData: any) => {
      this.optimizeForPortal(portalData);
    });

    portalManager.on('portalDeactivation', () => {
      this.restoreNormalPerformance();
    });

    await this.storeHiveMemoryData('portal_integration', {
      integrated: true,
      timestamp: Date.now()
    });
  }

  private initializeComponents(): void {
    this.deviceProfiler = new DeviceProfiler();
    this.qualityManager = new QualityLevelManager();
    this.qualityAdjuster = new DynamicQualityAdjuster(this.qualityManager);
    this.thermalMonitor = new ThermalMonitor();
    this.objectPoolManager = new ObjectPoolManager();
    this.powerMonitor = new PowerConsumptionMonitor();
    this.frameRateController = new FrameRateController({
      targetFPS: this.config.targetFPS
    });
  }

  private setupEventHandlers(): void {
    // Thermal events
    this.thermalMonitor.addEventListener('stateChange', (event: any) => {
      this.handleThermalStateChange(event.detail);
    });

    this.thermalMonitor.addEventListener('critical', (event: any) => {
      this.handleCriticalThermalState(event.detail);
    });

    // Battery events
    this.powerMonitor.addEventListener('lowBattery', (event: any) => {
      this.handleLowBattery(event.detail);
    });

    this.powerMonitor.addEventListener('criticalBattery', (event: any) => {
      this.handleCriticalBattery(event.detail);
    });

    // Quality adaptation events
    this.qualityAdjuster.addEventListener('qualityAdaptation', (event: any) => {
      this.handleQualityAdaptation(event.detail);
    });
  }

  private startPerformanceLoop(): void {
    this.updateInterval = window.setInterval(() => {
      if (this.isRunning) {
        const deltaTime = 16.67; // Assume 60fps for update loop
        this.update(deltaTime);
      }
    }, this.config.qualityUpdateInterval);
  }

  private gatherPerformanceMetrics(deltaTime: number): PerformanceMetrics {
    const thermalData = this.thermalMonitor.getThermalData();
    const batteryData = this.powerMonitor.getCurrentBatteryData();
    const frameStats = this.frameRateController.getFrameRateStats();
    const memoryStats = this.objectPoolManager.getMemoryStats();

    return {
      frameTime: deltaTime,
      cpuTime: deltaTime * 0.6, // Estimate CPU time
      gpuTime: deltaTime * 0.4, // Estimate GPU time
      memoryUsage: memoryStats.heapUsed / Math.max(memoryStats.heapTotal, 1),
      thermalState: thermalData.state,
      batteryLevel: batteryData.level,
      fps: frameStats.current,
      frameDrops: frameStats.frameDrops,
      gcCollections: 0, // TODO: Implement GC tracking
      timestamp: Date.now()
    };
  }

  private handleThermalStateChange(event: any): void {
    const { newState, temperature } = event;

    if (newState >= ThermalState.WARM) {
      // Proactively reduce quality for thermal management
      const currentLevel = this.qualityManager.getCurrentLevel();
      const newLevel = Math.max(QualityLevel.LOW, currentLevel - 1);
      this.qualityManager.setQualityLevel(newLevel);
    }

    this.dispatchEvent(new CustomEvent('thermalStateChange', { detail: event }));
  }

  private handleCriticalThermalState(event: any): void {
    // Emergency thermal protection
    this.qualityManager.setQualityLevel(QualityLevel.POTATO);
    this.frameRateController.setTargetFPS(20);

    this.dispatchEvent(new CustomEvent('criticalThermal', { detail: event }));
  }

  private handleLowBattery(event: any): void {
    // Enable battery conservation mode
    this.powerMonitor.enableLowPowerMode();
    this.frameRateController.optimizeForBattery(event.level);

    this.dispatchEvent(new CustomEvent('lowBattery', { detail: event }));
  }

  private handleCriticalBattery(event: any): void {
    // Aggressive battery conservation
    this.qualityManager.setQualityLevel(QualityLevel.LOW);
    this.frameRateController.setTargetFPS(30);

    this.dispatchEvent(new CustomEvent('criticalBattery', { detail: event }));
  }

  private handleQualityAdaptation(event: AdaptationEvent): void {
    this.storeHiveMemoryData('adaptation_event', event);
    this.dispatchEvent(new CustomEvent('qualityAdaptation', { detail: event }));
  }

  private isPerformanceOptimal(): boolean {
    const frameStats = this.frameRateController.getFrameRateStats();
    const thermalData = this.thermalMonitor.getThermalData();

    return frameStats.current >= frameStats.target * 0.9 &&
           frameStats.frameDrops < 5 &&
           thermalData.state <= ThermalState.NORMAL;
  }

  private getDeviceTierFromProfile(profile: HardwareProfile): DeviceTier {
    // Simple classification based on device characteristics
    if (profile.memoryGB >= 8 && profile.cpuCores >= 8) {
      return DeviceTier.FLAGSHIP;
    }
    if (profile.memoryGB >= 6 && profile.cpuCores >= 6) {
      return DeviceTier.HIGH_END;
    }
    if (profile.memoryGB >= 4 && profile.cpuCores >= 4) {
      return DeviceTier.MID_RANGE;
    }
    return DeviceTier.LOW_END;
  }

  private optimizeForPortal(portalData: any): void {
    // Portal-specific optimizations
    if (portalData.type === 'wormhole') {
      // Wormholes require high particle density
      const settings = this.qualityManager.getCurrentSettings();
      settings.particleDensity = Math.min(1.0, settings.particleDensity * 1.2);
    }

    this.storeHiveMemoryData('portal_optimization', {
      portalType: portalData.type,
      optimizations: 'applied',
      timestamp: Date.now()
    });
  }

  private restoreNormalPerformance(): void {
    // Restore normal performance settings after portal deactivation
    const deviceTier = this.getDeviceTierFromProfile(this.deviceProfile!);
    this.qualityManager.initializeForDevice(deviceTier);
  }

  private async storeHiveMemoryData(key: string, data: any): Promise<void> {
    try {
      // Store data in hive memory for coordination with other agents
      const memoryKey = `performance/${key}`;
      const serializedData = JSON.stringify({
        ...data,
        source: 'MobilePerformanceManager',
        timestamp: Date.now()
      });

      // Use localStorage as fallback if no proper hive memory system
      if (typeof localStorage !== 'undefined') {
        localStorage.setItem(memoryKey, serializedData);
      }

      console.log(`Stored hive memory data: ${memoryKey}`);
    } catch (error) {
      console.warn('Failed to store hive memory data:', error);
    }
  }

  async getHiveMemoryData(key: string): Promise<any> {
    try {
      const memoryKey = `performance/${key}`;

      // Use localStorage as fallback
      if (typeof localStorage !== 'undefined') {
        const data = localStorage.getItem(memoryKey);
        return data ? JSON.parse(data) : null;
      }

      return null;
    } catch (error) {
      console.warn('Failed to retrieve hive memory data:', error);
      return null;
    }
  }
}