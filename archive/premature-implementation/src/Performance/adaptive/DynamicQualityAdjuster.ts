import {
  QualityLevel,
  QualitySettings,
  PerformanceMetrics,
  ThermalState,
  AdaptationEvent,
  OptimizationStrategy
} from './types';
import { QualityLevelManager } from './QualityLevelManager';

interface AdaptationConfig {
  targetFrameTime: number;
  adaptationCooldown: number;
  aggressiveThreshold: number;
  conservativeThreshold: number;
  thermalPriority: boolean;
  batteryAware: boolean;
}

export class DynamicQualityAdjuster {
  private qualityManager: QualityLevelManager;
  private adaptationHistory: AdaptationEvent[] = [];
  private optimizationStrategies: OptimizationStrategy[] = [];
  private lastAdaptation = 0;
  private performanceWindow: PerformanceMetrics[] = [];
  private config: AdaptationConfig;

  private readonly windowSize = 30; // 30 frames of history
  private readonly historySize = 100; // Keep 100 adaptation events

  constructor(qualityManager: QualityLevelManager, config?: Partial<AdaptationConfig>) {
    this.qualityManager = qualityManager;
    this.config = {
      targetFrameTime: 16.67, // 60 FPS
      adaptationCooldown: 2000, // 2 seconds
      aggressiveThreshold: 0.8, // 80% performance budget
      conservativeThreshold: 1.2, // 120% performance budget
      thermalPriority: true,
      batteryAware: true,
      ...config
    };

    this.initializeOptimizationStrategies();
  }

  update(deltaTime: number, metrics: PerformanceMetrics): void {
    // Add metrics to performance window
    this.addPerformanceMetrics(metrics);

    // Check if adaptation is needed
    if (this.shouldAdapt(metrics)) {
      const newQuality = this.calculateOptimalQuality(metrics);
      const oldQuality = this.qualityManager.getCurrentLevel();

      if (newQuality !== oldQuality) {
        this.adaptQuality(newQuality, metrics, this.determineAdaptationTrigger(metrics));
      }
    }

    // Apply micro-optimizations
    this.applyMicroOptimizations(metrics);
  }

  getAdaptationHistory(): AdaptationEvent[] {
    return [...this.adaptationHistory];
  }

  getPerformanceWindow(): PerformanceMetrics[] {
    return [...this.performanceWindow];
  }

  getCurrentStrategy(): string {
    const metrics = this.getAverageMetrics();
    if (!metrics) return 'none';

    if (metrics.thermalState >= ThermalState.HOT) return 'thermal_aggressive';
    if (metrics.frameTime > this.config.targetFrameTime * 1.3) return 'performance_aggressive';
    if (metrics.batteryLevel < 0.2) return 'battery_conservative';
    if (metrics.frameTime < this.config.targetFrameTime * 0.8) return 'quality_upgrade';

    return 'balanced';
  }

  predictPerformanceTrend(): 'improving' | 'degrading' | 'stable' {
    if (this.performanceWindow.length < 5) return 'stable';

    const recent = this.performanceWindow.slice(-5);
    const frameTimeSlope = this.calculateSlope(recent.map(m => m.frameTime));

    if (frameTimeSlope > 0.5) return 'degrading';
    if (frameTimeSlope < -0.5) return 'improving';
    return 'stable';
  }

  getOptimizationRecommendations(): string[] {
    const metrics = this.getAverageMetrics();
    if (!metrics) return [];

    const recommendations: string[] = [];

    // Performance-based recommendations
    if (metrics.frameTime > this.config.targetFrameTime * 1.1) {
      recommendations.push('Reduce render scale');
      recommendations.push('Lower particle density');
      recommendations.push('Disable post-processing');
    }

    // Memory-based recommendations
    if (metrics.memoryUsage > 0.8) {
      recommendations.push('Enable object pooling');
      recommendations.push('Reduce texture resolution');
      recommendations.push('Implement asset streaming');
    }

    // Thermal-based recommendations
    if (metrics.thermalState >= ThermalState.WARM) {
      recommendations.push('Reduce maximum frame rate');
      recommendations.push('Lower shadow quality');
      recommendations.push('Disable anti-aliasing');
    }

    // Battery-based recommendations
    if (metrics.batteryLevel < 0.3) {
      recommendations.push('Enable power saving mode');
      recommendations.push('Reduce background updates');
      recommendations.push('Lower screen brightness');
    }

    return recommendations;
  }

  addCustomStrategy(strategy: OptimizationStrategy): void {
    this.optimizationStrategies.push(strategy);
    this.optimizationStrategies.sort((a, b) => b.priority - a.priority);
  }

  removeStrategy(name: string): void {
    this.optimizationStrategies = this.optimizationStrategies.filter(s => s.name !== name);
  }

  getActiveStrategies(): OptimizationStrategy[] {
    const metrics = this.getAverageMetrics();
    if (!metrics) return [];

    return this.optimizationStrategies.filter(strategy => strategy.conditions(metrics));
  }

  setAdaptationConfig(config: Partial<AdaptationConfig>): void {
    this.config = { ...this.config, ...config };
  }

  getAdaptationConfig(): AdaptationConfig {
    return { ...this.config };
  }

  private shouldAdapt(metrics: PerformanceMetrics): boolean {
    const now = Date.now();

    // Check cooldown
    if (now - this.lastAdaptation < this.config.adaptationCooldown) {
      return false;
    }

    // Always adapt for critical thermal state
    if (metrics.thermalState === ThermalState.CRITICAL) {
      return true;
    }

    // Check if performance is consistently outside target range
    const avgMetrics = this.getAverageMetrics();
    if (!avgMetrics) return false;

    const performanceRatio = avgMetrics.frameTime / this.config.targetFrameTime;

    return performanceRatio > this.config.conservativeThreshold ||
           performanceRatio < this.config.aggressiveThreshold;
  }

  private calculateOptimalQuality(metrics: PerformanceMetrics): QualityLevel {
    const currentLevel = this.qualityManager.getCurrentLevel();

    // Thermal throttling takes absolute priority
    if (this.config.thermalPriority && metrics.thermalState >= ThermalState.HOT) {
      return this.handleThermalThrottling(metrics, currentLevel);
    }

    // Battery conservation
    if (this.config.batteryAware && metrics.batteryLevel < 0.2) {
      return Math.min(currentLevel, QualityLevel.MEDIUM);
    }

    // Performance-based adjustment
    return this.calculatePerformanceBasedQuality(metrics, currentLevel);
  }

  private handleThermalThrottling(metrics: PerformanceMetrics, currentLevel: QualityLevel): QualityLevel {
    switch (metrics.thermalState) {
      case ThermalState.CRITICAL:
        return QualityLevel.POTATO;
      case ThermalState.HOT:
        return Math.max(QualityLevel.POTATO, currentLevel - 2);
      case ThermalState.WARM:
        return Math.max(QualityLevel.LOW, currentLevel - 1);
      default:
        return currentLevel;
    }
  }

  private calculatePerformanceBasedQuality(metrics: PerformanceMetrics, currentLevel: QualityLevel): QualityLevel {
    const avgMetrics = this.getAverageMetrics() || metrics;
    const performanceRatio = avgMetrics.frameTime / this.config.targetFrameTime;

    // Significant performance issues
    if (performanceRatio > 1.5 || avgMetrics.frameDrops > 10) {
      return Math.max(QualityLevel.POTATO, currentLevel - 2);
    }

    // Moderate performance issues
    if (performanceRatio > 1.2 || avgMetrics.frameDrops > 5) {
      return Math.max(QualityLevel.POTATO, currentLevel - 1);
    }

    // Good performance - can increase quality
    if (performanceRatio < 0.8 && avgMetrics.frameDrops === 0 && metrics.memoryUsage < 0.7) {
      return Math.min(QualityLevel.ULTRA, currentLevel + 1);
    }

    return currentLevel;
  }

  private determineAdaptationTrigger(metrics: PerformanceMetrics): AdaptationEvent['trigger'] {
    if (metrics.thermalState >= ThermalState.WARM) return 'thermal';
    if (metrics.batteryLevel < 0.3) return 'battery';
    return 'performance';
  }

  private adaptQuality(newQuality: QualityLevel, metrics: PerformanceMetrics, trigger: AdaptationEvent['trigger']): void {
    const oldQuality = this.qualityManager.getCurrentLevel();
    const reason = this.generateAdaptationReason(oldQuality, newQuality, metrics, trigger);

    // Apply the quality change
    this.qualityManager.setQualityLevel(newQuality);

    // Record the adaptation event
    const adaptationEvent: AdaptationEvent = {
      timestamp: Date.now(),
      trigger,
      oldQuality,
      newQuality,
      metrics: { ...metrics },
      reason
    };

    this.addAdaptationEvent(adaptationEvent);
    this.lastAdaptation = Date.now();

    // Emit adaptation event
    this.emitAdaptationEvent(adaptationEvent);
  }

  private generateAdaptationReason(
    oldQuality: QualityLevel,
    newQuality: QualityLevel,
    metrics: PerformanceMetrics,
    trigger: AdaptationEvent['trigger']
  ): string {
    if (newQuality < oldQuality) {
      switch (trigger) {
        case 'thermal':
          return `Reduced quality due to thermal state: ${metrics.thermalState}`;
        case 'battery':
          return `Reduced quality to conserve battery: ${Math.round(metrics.batteryLevel * 100)}%`;
        case 'performance':
          return `Reduced quality due to poor performance: ${metrics.fps}fps`;
        default:
          return 'Quality reduced for optimization';
      }
    } else {
      return `Increased quality due to improved performance: ${metrics.fps}fps`;
    }
  }

  private applyMicroOptimizations(metrics: PerformanceMetrics): void {
    const activeStrategies = this.getActiveStrategies();
    const currentSettings = this.qualityManager.getCurrentSettings();

    let modifiedSettings = { ...currentSettings };
    let hasModifications = false;

    for (const strategy of activeStrategies) {
      const originalSettings = { ...modifiedSettings };
      modifiedSettings = strategy.apply(modifiedSettings);

      if (JSON.stringify(originalSettings) !== JSON.stringify(modifiedSettings)) {
        hasModifications = true;
      }
    }

    // Apply micro-adjustments without triggering full quality change
    if (hasModifications) {
      this.applySettingsAdjustments(currentSettings, modifiedSettings);
    }
  }

  private applySettingsAdjustments(current: QualitySettings, target: QualitySettings): void {
    // Apply gradual adjustments to avoid jarring changes
    const lerpFactor = 0.1; // 10% adjustment per frame

    if (Math.abs(current.renderScale - target.renderScale) > 0.01) {
      const newScale = this.lerp(current.renderScale, target.renderScale, lerpFactor);
      this.qualityManager.setRenderScale(newScale);
    }
  }

  private addPerformanceMetrics(metrics: PerformanceMetrics): void {
    this.performanceWindow.push({ ...metrics });

    if (this.performanceWindow.length > this.windowSize) {
      this.performanceWindow = this.performanceWindow.slice(-this.windowSize);
    }
  }

  private addAdaptationEvent(event: AdaptationEvent): void {
    this.adaptationHistory.push(event);

    if (this.adaptationHistory.length > this.historySize) {
      this.adaptationHistory = this.adaptationHistory.slice(-this.historySize);
    }
  }

  private getAverageMetrics(): PerformanceMetrics | null {
    if (this.performanceWindow.length === 0) return null;

    const sum = this.performanceWindow.reduce((acc, metrics) => ({
      frameTime: acc.frameTime + metrics.frameTime,
      cpuTime: acc.cpuTime + metrics.cpuTime,
      gpuTime: acc.gpuTime + metrics.gpuTime,
      memoryUsage: acc.memoryUsage + metrics.memoryUsage,
      thermalState: metrics.thermalState, // Use latest thermal state
      batteryLevel: acc.batteryLevel + metrics.batteryLevel,
      fps: acc.fps + metrics.fps,
      frameDrops: acc.frameDrops + metrics.frameDrops,
      gcCollections: acc.gcCollections + metrics.gcCollections,
      timestamp: metrics.timestamp // Use latest timestamp
    }), {
      frameTime: 0,
      cpuTime: 0,
      gpuTime: 0,
      memoryUsage: 0,
      thermalState: ThermalState.NORMAL,
      batteryLevel: 0,
      fps: 0,
      frameDrops: 0,
      gcCollections: 0,
      timestamp: Date.now()
    });

    const count = this.performanceWindow.length;

    return {
      frameTime: sum.frameTime / count,
      cpuTime: sum.cpuTime / count,
      gpuTime: sum.gpuTime / count,
      memoryUsage: sum.memoryUsage / count,
      thermalState: sum.thermalState,
      batteryLevel: sum.batteryLevel / count,
      fps: sum.fps / count,
      frameDrops: sum.frameDrops / count,
      gcCollections: sum.gcCollections / count,
      timestamp: sum.timestamp
    };
  }

  private calculateSlope(values: number[]): number {
    if (values.length < 2) return 0;

    const n = values.length;
    let sumX = 0, sumY = 0, sumXY = 0, sumXX = 0;

    for (let i = 0; i < n; i++) {
      const x = i;
      const y = values[i];

      sumX += x;
      sumY += y;
      sumXY += x * y;
      sumXX += x * x;
    }

    return (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
  }

  private lerp(a: number, b: number, t: number): number {
    return a + (b - a) * t;
  }

  private initializeOptimizationStrategies(): void {
    // High frame time strategy
    this.optimizationStrategies.push({
      name: 'high_frame_time',
      priority: 10,
      conditions: (metrics) => metrics.frameTime > this.config.targetFrameTime * 1.1,
      apply: (settings) => ({
        ...settings,
        renderScale: Math.max(0.5, settings.renderScale * 0.95),
        particleDensity: Math.max(0.3, settings.particleDensity * 0.9)
      }),
      revert: (settings) => ({
        ...settings,
        renderScale: Math.min(1.0, settings.renderScale * 1.05),
        particleDensity: Math.min(1.0, settings.particleDensity * 1.1)
      })
    });

    // Memory pressure strategy
    this.optimizationStrategies.push({
      name: 'memory_pressure',
      priority: 8,
      conditions: (metrics) => metrics.memoryUsage > 0.8,
      apply: (settings) => ({
        ...settings,
        textureQuality: Math.max(0.25, settings.textureQuality * 0.9),
        particleDensity: Math.max(0.2, settings.particleDensity * 0.8)
      }),
      revert: (settings) => ({
        ...settings,
        textureQuality: Math.min(1.0, settings.textureQuality * 1.1),
        particleDensity: Math.min(1.0, settings.particleDensity * 1.2)
      })
    });

    // Battery conservation strategy
    this.optimizationStrategies.push({
      name: 'battery_conservation',
      priority: 6,
      conditions: (metrics) => metrics.batteryLevel < 0.3,
      apply: (settings) => ({
        ...settings,
        renderScale: Math.max(0.6, settings.renderScale * 0.9),
        effectsScale: Math.max(0.5, settings.effectsScale * 0.8),
        postProcessing: false
      }),
      revert: (settings) => ({
        ...settings,
        renderScale: Math.min(1.0, settings.renderScale * 1.1),
        effectsScale: Math.min(1.0, settings.effectsScale * 1.2),
        postProcessing: settings.level >= QualityLevel.MEDIUM
      })
    });
  }

  private emitAdaptationEvent(event: AdaptationEvent): void {
    // Emit custom event for external listeners
    const customEvent = new CustomEvent('qualityAdaptation', {
      detail: event
    });

    if (typeof window !== 'undefined') {
      window.dispatchEvent(customEvent);
    }
  }
}