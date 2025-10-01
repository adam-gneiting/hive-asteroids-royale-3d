import { BatteryData, PowerProfile, PerformanceMetrics, QualityLevel } from '../adaptive/types';

interface PowerEstimate {
  cpu: number;
  gpu: number;
  display: number;
  network: number;
  total: number;
}

interface BatteryEvent {
  type: 'level' | 'charging' | 'lowPower' | 'critical';
  level: number;
  charging: boolean;
  timestamp: number;
}

export class PowerConsumptionMonitor extends EventTarget {
  private isMonitoring = false;
  private batteryAPI: any = null;
  private powerProfile: PowerProfile;
  private batteryHistory: BatteryEvent[] = [];
  private lastBatteryLevel = 1.0;
  private monitoringInterval: number | null = null;
  private powerEstimates: PowerEstimate[] = [];

  private readonly historySize = 60; // Keep 1 hour of data (1 per minute)
  private readonly estimationWindow = 10; // 10 readings for power estimation

  constructor() {
    super();
    this.powerProfile = this.createDefaultPowerProfile();
  }

  async start(): Promise<void> {
    if (this.isMonitoring) return;

    try {
      await this.initializeBatteryAPI();
      this.isMonitoring = true;
      this.startMonitoring();
    } catch (error) {
      console.warn('Battery API not available, using estimation:', error);
      this.isMonitoring = true;
      this.startFallbackMonitoring();
    }
  }

  stop(): void {
    this.isMonitoring = false;

    if (this.monitoringInterval) {
      clearInterval(this.monitoringInterval);
      this.monitoringInterval = null;
    }

    this.removeBatteryListeners();
  }

  getCurrentBatteryData(): BatteryData {
    return {
      level: this.getCurrentBatteryLevel(),
      charging: this.isCharging(),
      powerConsumption: this.getCurrentPowerConsumption(),
      estimatedPlaytime: this.estimatePlaytime(),
      lowPowerMode: this.isLowPowerModeEnabled()
    };
  }

  estimatePowerConsumption(metrics: PerformanceMetrics): PowerEstimate {
    const basePower = this.getBasePowerConsumption();

    // CPU power estimation
    const cpuPower = basePower.cpu * this.getCPULoadMultiplier(metrics);

    // GPU power estimation
    const gpuPower = basePower.gpu * this.getGPULoadMultiplier(metrics);

    // Display power estimation
    const displayPower = basePower.display * this.getDisplayMultiplier();

    // Network power (minimal for offline game)
    const networkPower = basePower.network;

    const total = cpuPower + gpuPower + displayPower + networkPower;

    const estimate: PowerEstimate = {
      cpu: cpuPower,
      gpu: gpuPower,
      display: displayPower,
      network: networkPower,
      total
    };

    this.addPowerEstimate(estimate);
    return estimate;
  }

  getOptimalPowerProfile(batteryLevel: number): PowerProfile {
    if (batteryLevel > 0.8) {
      return {
        cpuGovernor: 'performance',
        gpuFrequency: 1.0,
        thermalLimit: 85,
        batteryThreshold: 0.2,
        adaptiveStrategy: 'balanced'
      };
    }

    if (batteryLevel > 0.5) {
      return {
        cpuGovernor: 'balanced',
        gpuFrequency: 0.8,
        thermalLimit: 80,
        batteryThreshold: 0.3,
        adaptiveStrategy: 'balanced'
      };
    }

    if (batteryLevel > 0.2) {
      return {
        cpuGovernor: 'balanced',
        gpuFrequency: 0.6,
        thermalLimit: 75,
        batteryThreshold: 0.4,
        adaptiveStrategy: 'conservative'
      };
    }

    // Critical battery level
    return {
      cpuGovernor: 'powersave',
      gpuFrequency: 0.4,
      thermalLimit: 70,
      batteryThreshold: 0.5,
      adaptiveStrategy: 'aggressive'
    };
  }

  getRecommendedQualityForBattery(batteryLevel: number): QualityLevel {
    if (batteryLevel > 0.8) return QualityLevel.ULTRA;
    if (batteryLevel > 0.6) return QualityLevel.HIGH;
    if (batteryLevel > 0.4) return QualityLevel.MEDIUM;
    if (batteryLevel > 0.2) return QualityLevel.LOW;
    return QualityLevel.POTATO;
  }

  estimatePlaytime(qualityLevel?: QualityLevel): number {
    const currentLevel = qualityLevel || QualityLevel.MEDIUM;
    const powerConsumption = this.estimatePowerForQuality(currentLevel);
    const remainingCapacity = this.getRemainingBatteryCapacity();

    return (remainingCapacity / powerConsumption) * 60; // Minutes
  }

  getBatteryHistory(): BatteryEvent[] {
    return [...this.batteryHistory];
  }

  getPowerTrend(): 'increasing' | 'decreasing' | 'stable' {
    if (this.powerEstimates.length < 3) return 'stable';

    const recent = this.powerEstimates.slice(-3);
    const first = recent[0].total;
    const last = recent[recent.length - 1].total;

    const changePercent = ((last - first) / first) * 100;

    if (changePercent > 5) return 'increasing';
    if (changePercent < -5) return 'decreasing';
    return 'stable';
  }

  setBatteryThreshold(threshold: number): void {
    this.powerProfile.batteryThreshold = Math.max(0, Math.min(1, threshold));
  }

  enableLowPowerMode(): void {
    this.powerProfile.cpuGovernor = 'powersave';
    this.powerProfile.gpuFrequency = 0.4;
    this.powerProfile.adaptiveStrategy = 'aggressive';

    this.dispatchEvent(new CustomEvent('lowPowerModeEnabled'));
  }

  disableLowPowerMode(): void {
    this.powerProfile = this.getOptimalPowerProfile(this.getCurrentBatteryLevel());

    this.dispatchEvent(new CustomEvent('lowPowerModeDisabled'));
  }

  private async initializeBatteryAPI(): Promise<void> {
    if ('getBattery' in navigator) {
      this.batteryAPI = await (navigator as any).getBattery();
      this.setupBatteryListeners();
    } else if ('battery' in navigator) {
      this.batteryAPI = (navigator as any).battery;
      this.setupBatteryListeners();
    } else {
      throw new Error('Battery API not supported');
    }
  }

  private setupBatteryListeners(): void {
    if (!this.batteryAPI) return;

    this.batteryAPI.addEventListener('levelchange', this.handleBatteryLevelChange.bind(this));
    this.batteryAPI.addEventListener('chargingchange', this.handleChargingChange.bind(this));
  }

  private removeBatteryListeners(): void {
    if (!this.batteryAPI) return;

    this.batteryAPI.removeEventListener('levelchange', this.handleBatteryLevelChange.bind(this));
    this.batteryAPI.removeEventListener('chargingchange', this.handleChargingChange.bind(this));
  }

  private handleBatteryLevelChange(): void {
    const newLevel = this.getCurrentBatteryLevel();
    const event: BatteryEvent = {
      type: 'level',
      level: newLevel,
      charging: this.isCharging(),
      timestamp: Date.now()
    };

    this.addBatteryEvent(event);

    // Check for critical battery level
    if (newLevel < 0.1 && this.lastBatteryLevel >= 0.1) {
      this.dispatchEvent(new CustomEvent('criticalBattery', { detail: { level: newLevel } }));
    }

    // Check for low battery level
    if (newLevel < 0.2 && this.lastBatteryLevel >= 0.2) {
      this.dispatchEvent(new CustomEvent('lowBattery', { detail: { level: newLevel } }));
    }

    this.lastBatteryLevel = newLevel;
  }

  private handleChargingChange(): void {
    const event: BatteryEvent = {
      type: 'charging',
      level: this.getCurrentBatteryLevel(),
      charging: this.isCharging(),
      timestamp: Date.now()
    };

    this.addBatteryEvent(event);

    this.dispatchEvent(new CustomEvent('chargingChanged', {
      detail: { charging: this.isCharging() }
    }));
  }

  private startMonitoring(): void {
    this.monitoringInterval = window.setInterval(() => {
      this.updateBatteryData();
    }, 60000); // Update every minute

    // Initial update
    this.updateBatteryData();
  }

  private startFallbackMonitoring(): void {
    this.monitoringInterval = window.setInterval(() => {
      this.updateBatteryDataFallback();
    }, 60000);

    this.updateBatteryDataFallback();
  }

  private updateBatteryData(): void {
    const event: BatteryEvent = {
      type: 'level',
      level: this.getCurrentBatteryLevel(),
      charging: this.isCharging(),
      timestamp: Date.now()
    };

    this.addBatteryEvent(event);
  }

  private updateBatteryDataFallback(): void {
    // Estimate battery drain based on usage
    const drainRate = this.estimateBatteryDrainRate();
    this.lastBatteryLevel = Math.max(0, this.lastBatteryLevel - drainRate);

    const event: BatteryEvent = {
      type: 'level',
      level: this.lastBatteryLevel,
      charging: false,
      timestamp: Date.now()
    };

    this.addBatteryEvent(event);
  }

  private getCurrentBatteryLevel(): number {
    if (this.batteryAPI) {
      return this.batteryAPI.level;
    }

    // Fallback estimation
    return this.lastBatteryLevel;
  }

  private isCharging(): boolean {
    if (this.batteryAPI) {
      return this.batteryAPI.charging;
    }

    return false; // Assume not charging in fallback
  }

  private getCurrentPowerConsumption(): number {
    if (this.powerEstimates.length === 0) {
      return this.getBasePowerConsumption().total;
    }

    return this.powerEstimates[this.powerEstimates.length - 1].total;
  }

  private isLowPowerModeEnabled(): boolean {
    return this.powerProfile.cpuGovernor === 'powersave';
  }

  private getBasePowerConsumption(): PowerEstimate {
    // Estimated power consumption in mW for different components
    return {
      cpu: 500,    // 500mW base CPU power
      gpu: 1000,   // 1W base GPU power
      display: 800, // 800mW display power
      network: 50,  // 50mW network (minimal for offline game)
      total: 2350
    };
  }

  private getCPULoadMultiplier(metrics: PerformanceMetrics): number {
    // Estimate CPU load based on frame time and GC activity
    const frameTimeRatio = metrics.frameTime / 16.67; // Relative to 60fps
    const gcPenalty = metrics.gcCollections * 0.1;

    return Math.max(0.3, Math.min(2.0, frameTimeRatio + gcPenalty));
  }

  private getGPULoadMultiplier(metrics: PerformanceMetrics): number {
    // Estimate GPU load based on frame time
    const frameTimeRatio = metrics.frameTime / 16.67;

    // GPU load typically scales more aggressively with frame time
    return Math.max(0.2, Math.min(3.0, Math.pow(frameTimeRatio, 1.5)));
  }

  private getDisplayMultiplier(): number {
    // Display power is relatively constant but can vary with brightness
    const brightness = this.estimateScreenBrightness();
    return Math.max(0.3, Math.min(1.0, brightness));
  }

  private estimateScreenBrightness(): number {
    // Rough estimation based on time of day
    const hour = new Date().getHours();

    if (hour >= 6 && hour <= 18) {
      return 0.8; // Daytime - higher brightness
    } else {
      return 0.4; // Nighttime - lower brightness
    }
  }

  private estimatePowerForQuality(quality: QualityLevel): number {
    const basePower = this.getBasePowerConsumption();
    const qualityMultipliers = {
      [QualityLevel.POTATO]: 0.5,
      [QualityLevel.LOW]: 0.7,
      [QualityLevel.MEDIUM]: 1.0,
      [QualityLevel.HIGH]: 1.4,
      [QualityLevel.ULTRA]: 2.0
    };

    return basePower.total * qualityMultipliers[quality];
  }

  private getRemainingBatteryCapacity(): number {
    const typicalCapacity = 3000; // mAh
    const voltage = 3.7; // V
    const totalEnergyWh = (typicalCapacity * voltage) / 1000;

    return totalEnergyWh * this.getCurrentBatteryLevel();
  }

  private estimateBatteryDrainRate(): number {
    // Estimate 1-2% drain per minute under load
    const baseDrain = 0.01; // 1% per minute
    const loadMultiplier = this.getCurrentPowerConsumption() / this.getBasePowerConsumption().total;

    return baseDrain * loadMultiplier;
  }

  private addBatteryEvent(event: BatteryEvent): void {
    this.batteryHistory.push(event);

    if (this.batteryHistory.length > this.historySize) {
      this.batteryHistory = this.batteryHistory.slice(-this.historySize);
    }
  }

  private addPowerEstimate(estimate: PowerEstimate): void {
    this.powerEstimates.push(estimate);

    if (this.powerEstimates.length > this.estimationWindow) {
      this.powerEstimates = this.powerEstimates.slice(-this.estimationWindow);
    }
  }

  private createDefaultPowerProfile(): PowerProfile {
    return {
      cpuGovernor: 'balanced',
      gpuFrequency: 1.0,
      thermalLimit: 80,
      batteryThreshold: 0.2,
      adaptiveStrategy: 'balanced'
    };
  }
}