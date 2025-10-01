import {
  ThermalState,
  ThrottlingLevel,
  ThermalData,
  PerformanceLimits,
  QualityLevel,
  BatteryData
} from '../adaptive/types';

interface ThermalThresholds {
  warm: number;
  hot: number;
  critical: number;
}

interface TemperatureReading {
  temperature: number;
  timestamp: number;
}

interface BatteryImpact {
  powerConsumption: number;
  estimatedPlaytime: number;
  thermalContribution: number;
}

export class ThermalMonitor extends EventTarget {
  private isActive = false;
  private currentState = ThermalState.NORMAL;
  private currentThrottling = ThrottlingLevel.NONE;
  private temperatureHistory: TemperatureReading[] = [];
  private lastStateChange = 0;
  private stateStartTime = Date.now();
  private monitoringInterval: number | null = null;

  private thresholds: ThermalThresholds = {
    warm: 60,
    hot: 75,
    critical: 90
  };

  private readonly maxHistorySize = 60; // Keep 60 readings (1 minute at 1Hz)
  private readonly monitoringFrequency = 1000; // 1 second

  async start(): Promise<void> {
    if (this.isActive) return;

    try {
      await this.initializeSensors();
      this.isActive = true;
      this.startMonitoring();
    } catch (error) {
      console.warn('Failed to initialize thermal sensors, using estimation:', error);
      this.isActive = true;
      this.startFallbackMonitoring();
    }
  }

  stop(): void {
    this.isActive = false;

    if (this.monitoringInterval !== null) {
      clearInterval(this.monitoringInterval);
      this.monitoringInterval = null;
    }
  }

  isMonitoring(): boolean {
    return this.isActive;
  }

  getCurrentState(): ThermalState {
    return this.currentState;
  }

  getCurrentTemperature(): number {
    if (this.temperatureHistory.length === 0) {
      return this.estimateCurrentTemperature();
    }

    return this.temperatureHistory[this.temperatureHistory.length - 1].temperature;
  }

  getThermalData(): ThermalData {
    const now = Date.now();
    const temperature = this.getCurrentTemperature();

    return {
      temperature,
      state: this.currentState,
      throttlingLevel: this.currentThrottling,
      sustainableFrameRate: this.calculateSustainableFrameRate(),
      timeInState: now - this.stateStartTime,
      trend: this.predictThermalTrend()
    };
  }

  getThrottlingLevel(): ThrottlingLevel {
    return this.currentThrottling;
  }

  shouldThrottle(): boolean {
    return this.currentThrottling > ThrottlingLevel.NONE ||
           this.currentState >= ThermalState.WARM;
  }

  predictThermalTrend(): 'rising' | 'stable' | 'falling' {
    if (this.temperatureHistory.length < 3) {
      return 'stable';
    }

    const recent = this.temperatureHistory.slice(-5);
    const slope = this.calculateTemperatureSlope(recent);

    if (slope > 0.5) return 'rising';
    if (slope < -0.5) return 'falling';
    return 'stable';
  }

  getPerformanceLimits(batteryLevel?: number): PerformanceLimits {
    let limits = this.getBaseThermalLimits();

    // Adjust for battery level if provided
    if (batteryLevel !== undefined && batteryLevel < 0.2) {
      limits = this.applyBatteryConservationLimits(limits);
    }

    return limits;
  }

  estimateBatteryImpact(): BatteryImpact {
    const baseConsumption = 100; // Base power consumption in mW
    const thermalMultiplier = this.getThermalPowerMultiplier();

    const powerConsumption = baseConsumption * thermalMultiplier;
    const estimatedPlaytime = this.calculatePlaytime(powerConsumption);

    return {
      powerConsumption,
      estimatedPlaytime,
      thermalContribution: (thermalMultiplier - 1) * 100 // Percentage increase
    };
  }

  getTemperatureHistory(): TemperatureReading[] {
    return [...this.temperatureHistory];
  }

  setThermalThresholds(thresholds: Partial<ThermalThresholds>): void {
    const newThresholds = { ...this.thresholds, ...thresholds };

    // Validate thresholds
    if (newThresholds.warm >= newThresholds.hot ||
        newThresholds.hot >= newThresholds.critical) {
      throw new Error('Invalid thermal thresholds: warm < hot < critical');
    }

    this.thresholds = newThresholds;
  }

  // Test helper methods
  private simulateTemperatureChange(temperature: number): void {
    this.addTemperatureReading(temperature);
    this.updateThermalState();
  }

  private async initializeSensors(): Promise<void> {
    // Check for platform-specific thermal APIs
    if (this.isiOS()) {
      await this.initializeiOSThermalAPI();
    } else if (this.isAndroid()) {
      await this.initializeAndroidThermalAPI();
    } else {
      // Use web-based estimation
      await this.initializeWebThermalEstimation();
    }
  }

  private startMonitoring(): void {
    this.monitoringInterval = window.setInterval(() => {
      this.updateThermalReading();
    }, this.monitoringFrequency);

    // Initial reading
    this.updateThermalReading();
  }

  private startFallbackMonitoring(): void {
    this.monitoringInterval = window.setInterval(() => {
      const estimatedTemp = this.estimateCurrentTemperature();
      this.addTemperatureReading(estimatedTemp);
      this.updateThermalState();
    }, this.monitoringFrequency);
  }

  private async updateThermalReading(): Promise<void> {
    try {
      let temperature: number;

      if (this.isiOS()) {
        temperature = await this.readiOSTemperature();
      } else if (this.isAndroid()) {
        temperature = await this.readAndroidTemperature();
      } else {
        temperature = this.estimateCurrentTemperature();
      }

      this.addTemperatureReading(temperature);
      this.updateThermalState();
    } catch (error) {
      console.warn('Failed to read thermal sensor:', error);
      // Fallback to estimation
      const estimatedTemp = this.estimateCurrentTemperature();
      this.addTemperatureReading(estimatedTemp);
      this.updateThermalState();
    }
  }

  private addTemperatureReading(temperature: number): void {
    this.temperatureHistory.push({
      temperature,
      timestamp: Date.now()
    });

    // Limit history size
    if (this.temperatureHistory.length > this.maxHistorySize) {
      this.temperatureHistory = this.temperatureHistory.slice(-this.maxHistorySize);
    }
  }

  private updateThermalState(): void {
    const temperature = this.getCurrentTemperature();
    const newState = this.classifyThermalState(temperature);
    const newThrottling = this.calculateThrottlingLevel(newState, temperature);

    if (newState !== this.currentState) {
      const oldState = this.currentState;
      this.currentState = newState;
      this.stateStartTime = Date.now();

      // Emit state change event
      this.dispatchEvent(new CustomEvent('stateChange', {
        detail: { oldState, newState, temperature }
      }));

      // Emit critical event if entering critical state
      if (newState === ThermalState.CRITICAL) {
        this.dispatchEvent(new CustomEvent('critical', {
          detail: { temperature, timestamp: Date.now() }
        }));
      }
    }

    this.currentThrottling = newThrottling;
  }

  private classifyThermalState(temperature: number): ThermalState {
    // Apply hysteresis to prevent rapid state changes
    const hysteresis = this.getHysteresis();

    if (temperature >= this.thresholds.critical - hysteresis.critical) {
      return ThermalState.CRITICAL;
    }

    if (temperature >= this.thresholds.hot - hysteresis.hot) {
      return ThermalState.HOT;
    }

    if (temperature >= this.thresholds.warm - hysteresis.warm) {
      return ThermalState.WARM;
    }

    return ThermalState.NORMAL;
  }

  private getHysteresis(): { warm: number; hot: number; critical: number } {
    // Reduce hysteresis when cooling down
    const coolingDown = this.predictThermalTrend() === 'falling';

    return {
      warm: coolingDown ? 2 : 0,
      hot: coolingDown ? 3 : 0,
      critical: coolingDown ? 5 : 0
    };
  }

  private calculateThrottlingLevel(state: ThermalState, temperature: number): ThrottlingLevel {
    switch (state) {
      case ThermalState.CRITICAL:
        return temperature > this.thresholds.critical + 5 ? ThrottlingLevel.SEVERE : ThrottlingLevel.HEAVY;

      case ThermalState.HOT:
        return temperature > this.thresholds.hot + 5 ? ThrottlingLevel.HEAVY : ThrottlingLevel.MODERATE;

      case ThermalState.WARM:
        return ThrottlingLevel.LIGHT;

      default:
        return ThrottlingLevel.NONE;
    }
  }

  private calculateSustainableFrameRate(): number {
    const baseFPS = 60;

    switch (this.currentState) {
      case ThermalState.CRITICAL:
        return 20;
      case ThermalState.HOT:
        return 30;
      case ThermalState.WARM:
        return 45;
      default:
        return baseFPS;
    }
  }

  private getBaseThermalLimits(): PerformanceLimits {
    const baseLimits = {
      [ThermalState.NORMAL]: {
        maxFPS: 60,
        maxQualityLevel: QualityLevel.ULTRA,
        maxParticleCount: 1000,
        reducedEffects: false,
        maxDrawCalls: 1000,
        maxTextureResolution: 2048
      },
      [ThermalState.WARM]: {
        maxFPS: 45,
        maxQualityLevel: QualityLevel.HIGH,
        maxParticleCount: 750,
        reducedEffects: false,
        maxDrawCalls: 800,
        maxTextureResolution: 1024
      },
      [ThermalState.HOT]: {
        maxFPS: 30,
        maxQualityLevel: QualityLevel.MEDIUM,
        maxParticleCount: 500,
        reducedEffects: true,
        maxDrawCalls: 600,
        maxTextureResolution: 512
      },
      [ThermalState.CRITICAL]: {
        maxFPS: 20,
        maxQualityLevel: QualityLevel.LOW,
        maxParticleCount: 250,
        reducedEffects: true,
        maxDrawCalls: 400,
        maxTextureResolution: 256
      }
    };

    return baseLimits[this.currentState];
  }

  private applyBatteryConservationLimits(limits: PerformanceLimits): PerformanceLimits {
    return {
      ...limits,
      maxFPS: Math.min(limits.maxFPS, 30),
      maxQualityLevel: Math.min(limits.maxQualityLevel, QualityLevel.MEDIUM),
      maxParticleCount: Math.floor(limits.maxParticleCount * 0.7),
      reducedEffects: true
    };
  }

  private calculateTemperatureSlope(readings: TemperatureReading[]): number {
    if (readings.length < 2) return 0;

    const n = readings.length;
    let sumX = 0, sumY = 0, sumXY = 0, sumXX = 0;

    for (let i = 0; i < n; i++) {
      const x = i;
      const y = readings[i].temperature;

      sumX += x;
      sumY += y;
      sumXY += x * y;
      sumXX += x * x;
    }

    return (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
  }

  private getThermalPowerMultiplier(): number {
    switch (this.currentState) {
      case ThermalState.CRITICAL:
        return 1.8;
      case ThermalState.HOT:
        return 1.5;
      case ThermalState.WARM:
        return 1.2;
      default:
        return 1.0;
    }
  }

  private calculatePlaytime(powerConsumption: number): number {
    // Estimate based on typical mobile battery capacity
    const averageBatteryCapacity = 3000; // mAh
    const averageVoltage = 3.7; // V
    const totalEnergyWh = (averageBatteryCapacity * averageVoltage) / 1000;

    return (totalEnergyWh / (powerConsumption / 1000)) * 60; // Minutes
  }

  private estimateCurrentTemperature(): number {
    // Estimate temperature based on performance metrics and time
    const baseTemp = 25; // Room temperature
    const performanceHeat = this.estimatePerformanceHeat();
    const ambientHeat = this.estimateAmbientHeat();

    return baseTemp + performanceHeat + ambientHeat + (Math.random() - 0.5) * 2; // Add some noise
  }

  private estimatePerformanceHeat(): number {
    // Estimate heat generated by GPU/CPU usage
    const now = performance.now();
    const memInfo = (performance as any).memory;

    let heatEstimate = 10; // Base heat from operation

    // Estimate based on memory pressure
    if (memInfo) {
      const memoryPressure = memInfo.usedJSHeapSize / memInfo.totalJSHeapSize;
      heatEstimate += memoryPressure * 15;
    }

    // Estimate based on frame timing
    if (this.temperatureHistory.length > 0) {
      const timeSinceStart = now - this.temperatureHistory[0].timestamp;
      const operationTime = Math.min(timeSinceStart / 60000, 10); // Max 10 minutes
      heatEstimate += operationTime * 2; // Gradual heat buildup
    }

    return heatEstimate;
  }

  private estimateAmbientHeat(): number {
    // Simple ambient temperature estimation
    const hour = new Date().getHours();

    // Assume cooler at night
    if (hour < 6 || hour > 22) {
      return -2;
    }

    // Warmer during day
    if (hour >= 12 && hour <= 16) {
      return 3;
    }

    return 0;
  }

  private isiOS(): boolean {
    return /iPad|iPhone|iPod/.test(navigator.userAgent);
  }

  private isAndroid(): boolean {
    return /Android/.test(navigator.userAgent);
  }

  private async initializeiOSThermalAPI(): Promise<void> {
    // Check for iOS thermal state API
    if ('thermal' in navigator) {
      // Future iOS thermal API
      console.log('iOS thermal API detected');
    }
  }

  private async initializeAndroidThermalAPI(): Promise<void> {
    // Check for Android thermal throttling API
    if ('hardwareConcurrency' in navigator) {
      // Use hardware concurrency as a proxy for thermal state
      console.log('Android thermal estimation initialized');
    }
  }

  private async initializeWebThermalEstimation(): Promise<void> {
    // Web-based thermal estimation
    console.log('Web thermal estimation initialized');
  }

  private async readiOSTemperature(): Promise<number> {
    // iOS-specific temperature reading
    return this.estimateCurrentTemperature();
  }

  private async readAndroidTemperature(): Promise<number> {
    // Android-specific temperature reading
    return this.estimateCurrentTemperature();
  }

  private handleiOSThermalStateChange(state: string): void {
    // Map iOS thermal states to our enum
    const stateMap: Record<string, ThermalState> = {
      'nominal': ThermalState.NORMAL,
      'fair': ThermalState.WARM,
      'serious': ThermalState.HOT,
      'critical': ThermalState.CRITICAL
    };

    const mappedState = stateMap[state] || ThermalState.NORMAL;
    this.currentState = mappedState;
    this.stateStartTime = Date.now();
  }

  private handleAndroidThermalThrottling(isThrottling: boolean): void {
    if (isThrottling) {
      this.currentState = ThermalState.HOT;
      this.currentThrottling = ThrottlingLevel.MODERATE;
    } else {
      this.currentState = ThermalState.NORMAL;
      this.currentThrottling = ThrottlingLevel.NONE;
    }
  }

  private getThermalThresholds(): ThermalThresholds {
    return { ...this.thresholds };
  }

  private getFallbackThermalData(): ThermalData {
    return {
      temperature: 35,
      state: ThermalState.NORMAL,
      throttlingLevel: ThrottlingLevel.NONE,
      sustainableFrameRate: 60,
      timeInState: 0,
      trend: 'stable'
    };
  }
}