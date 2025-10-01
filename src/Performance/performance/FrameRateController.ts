import { PerformanceMetrics, ThermalState } from '../adaptive/types';

interface FrameRateConfig {
  targetFPS: number;
  maxFPS: number;
  minFPS: number;
  adaptiveThreshold: number;
  vsyncEnabled: boolean;
  frameSkipEnabled: boolean;
}

interface FrameTimingData {
  frameTime: number;
  cpuTime: number;
  gpuTime: number;
  timestamp: number;
  frameNumber: number;
}

export class FrameRateController {
  private config: FrameRateConfig;
  private currentFPS = 60;
  private targetFrameTime = 16.67; // 60 FPS in milliseconds
  private frameHistory: FrameTimingData[] = [];
  private lastFrameTime = 0;
  private frameCount = 0;
  private adaptiveMode = true;
  private vsyncInterval: number | null = null;

  private readonly historySize = 60; // Keep 1 second of frame history
  private readonly fpsUpdateInterval = 1000; // Update FPS calculation every second

  constructor(config?: Partial<FrameRateConfig>) {
    this.config = {
      targetFPS: 60,
      maxFPS: 120,
      minFPS: 20,
      adaptiveThreshold: 0.1,
      vsyncEnabled: true,
      frameSkipEnabled: false,
      ...config
    };

    this.updateTargetFrameTime();
    this.initializeFrameRateControl();
  }

  setTargetFPS(fps: number): void {
    this.config.targetFPS = Math.max(this.config.minFPS, Math.min(this.config.maxFPS, fps));
    this.updateTargetFrameTime();
  }

  getCurrentFPS(): number {
    return this.currentFPS;
  }

  getTargetFPS(): number {
    return this.config.targetFPS;
  }

  getAverageFrameTime(): number {
    if (this.frameHistory.length === 0) return this.targetFrameTime;

    const sum = this.frameHistory.reduce((acc, frame) => acc + frame.frameTime, 0);
    return sum / this.frameHistory.length;
  }

  getFrameTimeVariance(): number {
    if (this.frameHistory.length < 2) return 0;

    const average = this.getAverageFrameTime();
    const sumSquaredDiffs = this.frameHistory.reduce((acc, frame) => {
      const diff = frame.frameTime - average;
      return acc + diff * diff;
    }, 0);

    return Math.sqrt(sumSquaredDiffs / this.frameHistory.length);
  }

  shouldSkipFrame(deltaTime: number, metrics: PerformanceMetrics): boolean {
    if (!this.config.frameSkipEnabled) return false;

    // Skip frame if we're significantly behind schedule
    const frameDebt = deltaTime - this.targetFrameTime;
    const skipThreshold = this.targetFrameTime * 1.5;

    // Also consider thermal throttling
    if (metrics.thermalState >= ThermalState.HOT && frameDebt > this.targetFrameTime) {
      return true;
    }

    return frameDebt > skipThreshold;
  }

  adaptFrameRate(metrics: PerformanceMetrics): void {
    if (!this.adaptiveMode) return;

    const currentPerformance = this.analyzePerformance();
    const newTargetFPS = this.calculateOptimalFPS(metrics, currentPerformance);

    if (Math.abs(newTargetFPS - this.config.targetFPS) > 1) {
      this.setTargetFPS(newTargetFPS);
    }
  }

  recordFrame(frameTime: number, cpuTime: number, gpuTime: number): void {
    const frameData: FrameTimingData = {
      frameTime,
      cpuTime,
      gpuTime,
      timestamp: performance.now(),
      frameNumber: this.frameCount++
    };

    this.addFrameData(frameData);
    this.updateFPSCalculation();
  }

  enableAdaptiveMode(): void {
    this.adaptiveMode = true;
  }

  disableAdaptiveMode(): void {
    this.adaptiveMode = false;
  }

  isAdaptiveModeEnabled(): boolean {
    return this.adaptiveMode;
  }

  enableVSync(): void {
    this.config.vsyncEnabled = true;
    this.setupVSyncControl();
  }

  disableVSync(): void {
    this.config.vsyncEnabled = false;
    this.removeVSyncControl();
  }

  isVSyncEnabled(): boolean {
    return this.config.vsyncEnabled;
  }

  getFrameRateStats(): {
    current: number;
    target: number;
    average: number;
    min: number;
    max: number;
    variance: number;
    frameDrops: number;
  } {
    const frameTimes = this.frameHistory.map(f => f.frameTime);

    return {
      current: this.currentFPS,
      target: this.config.targetFPS,
      average: this.getAverageFrameTime(),
      min: frameTimes.length > 0 ? Math.min(...frameTimes) : 0,
      max: frameTimes.length > 0 ? Math.max(...frameTimes) : 0,
      variance: this.getFrameTimeVariance(),
      frameDrops: this.countFrameDrops()
    };
  }

  optimizeForBattery(batteryLevel: number): void {
    if (batteryLevel < 0.2) {
      // Aggressive battery saving
      this.setTargetFPS(30);
      this.config.frameSkipEnabled = true;
    } else if (batteryLevel < 0.5) {
      // Moderate battery saving
      this.setTargetFPS(45);
      this.config.frameSkipEnabled = false;
    } else {
      // Normal operation
      this.setTargetFPS(60);
      this.config.frameSkipEnabled = false;
    }
  }

  optimizeForThermal(thermalState: ThermalState): void {
    switch (thermalState) {
      case ThermalState.CRITICAL:
        this.setTargetFPS(20);
        this.config.frameSkipEnabled = true;
        break;
      case ThermalState.HOT:
        this.setTargetFPS(30);
        this.config.frameSkipEnabled = true;
        break;
      case ThermalState.WARM:
        this.setTargetFPS(45);
        this.config.frameSkipEnabled = false;
        break;
      default:
        this.setTargetFPS(60);
        this.config.frameSkipEnabled = false;
    }
  }

  waitForNextFrame(): Promise<number> {
    return new Promise(resolve => {
      if (this.config.vsyncEnabled) {
        requestAnimationFrame(resolve);
      } else {
        const delay = Math.max(0, this.targetFrameTime - (performance.now() - this.lastFrameTime));
        setTimeout(() => resolve(performance.now()), delay);
      }
    });
  }

  private updateTargetFrameTime(): void {
    this.targetFrameTime = 1000 / this.config.targetFPS;
  }

  private initializeFrameRateControl(): void {
    if (this.config.vsyncEnabled) {
      this.setupVSyncControl();
    }
  }

  private setupVSyncControl(): void {
    // Use requestAnimationFrame for VSync when available
    if (typeof requestAnimationFrame !== 'undefined') {
      // VSync is handled by requestAnimationFrame
      console.log('VSync enabled via requestAnimationFrame');
    }
  }

  private removeVSyncControl(): void {
    if (this.vsyncInterval) {
      clearInterval(this.vsyncInterval);
      this.vsyncInterval = null;
    }
  }

  private addFrameData(frameData: FrameTimingData): void {
    this.frameHistory.push(frameData);

    if (this.frameHistory.length > this.historySize) {
      this.frameHistory = this.frameHistory.slice(-this.historySize);
    }

    this.lastFrameTime = frameData.timestamp;
  }

  private updateFPSCalculation(): void {
    if (this.frameHistory.length < 2) return;

    const now = performance.now();
    const secondAgo = now - this.fpsUpdateInterval;

    // Count frames in the last second
    const recentFrames = this.frameHistory.filter(frame => frame.timestamp > secondAgo);
    this.currentFPS = recentFrames.length;
  }

  private analyzePerformance(): {
    stability: number;
    efficiency: number;
    consistency: number;
  } {
    if (this.frameHistory.length < 10) {
      return { stability: 0.5, efficiency: 0.5, consistency: 0.5 };
    }

    const averageFrameTime = this.getAverageFrameTime();
    const variance = this.getFrameTimeVariance();
    const frameDrops = this.countFrameDrops();

    // Stability: how close we are to target frame time
    const stability = Math.max(0, 1 - Math.abs(averageFrameTime - this.targetFrameTime) / this.targetFrameTime);

    // Efficiency: how much headroom we have
    const efficiency = Math.max(0, 1 - averageFrameTime / (this.targetFrameTime * 1.5));

    // Consistency: how stable frame times are
    const consistency = Math.max(0, 1 - variance / this.targetFrameTime);

    return { stability, efficiency, consistency };
  }

  private calculateOptimalFPS(metrics: PerformanceMetrics, performance: any): number {
    let optimalFPS = this.config.targetFPS;

    // Reduce FPS if performance is poor
    if (performance.stability < 0.7 || metrics.frameTime > this.targetFrameTime * 1.2) {
      optimalFPS = Math.max(this.config.minFPS, this.config.targetFPS * 0.75);
    }

    // Increase FPS if performance is excellent
    if (performance.stability > 0.9 && performance.efficiency > 0.8 && metrics.frameTime < this.targetFrameTime * 0.8) {
      optimalFPS = Math.min(this.config.maxFPS, this.config.targetFPS * 1.25);
    }

    // Apply thermal constraints
    if (metrics.thermalState >= ThermalState.WARM) {
      optimalFPS = Math.min(optimalFPS, this.getThermalFPSLimit(metrics.thermalState));
    }

    return Math.round(optimalFPS);
  }

  private getThermalFPSLimit(thermalState: ThermalState): number {
    switch (thermalState) {
      case ThermalState.CRITICAL:
        return 20;
      case ThermalState.HOT:
        return 30;
      case ThermalState.WARM:
        return 45;
      default:
        return this.config.maxFPS;
    }
  }

  private countFrameDrops(): number {
    if (this.frameHistory.length < 2) return 0;

    let drops = 0;
    const threshold = this.targetFrameTime * 1.5;

    for (const frame of this.frameHistory) {
      if (frame.frameTime > threshold) {
        drops++;
      }
    }

    return drops;
  }

  // Advanced frame pacing methods
  predictNextFrameTime(): number {
    if (this.frameHistory.length < 3) return this.targetFrameTime;

    // Simple linear prediction based on recent trend
    const recent = this.frameHistory.slice(-3);
    const trend = (recent[2].frameTime - recent[0].frameTime) / 2;

    return Math.max(this.targetFrameTime * 0.5, recent[2].frameTime + trend);
  }

  adjustForPredictedLoad(predictedFrameTime: number): void {
    if (predictedFrameTime > this.targetFrameTime * 1.2) {
      // Reduce quality preemptively
      this.setTargetFPS(Math.max(this.config.minFPS, this.config.targetFPS * 0.9));
    }
  }

  getFramePacingAdvice(): string[] {
    const advice: string[] = [];
    const stats = this.getFrameRateStats();

    if (stats.variance > this.targetFrameTime * 0.3) {
      advice.push('High frame time variance - consider enabling VSync');
    }

    if (stats.frameDrops > 5) {
      advice.push('Frequent frame drops - reduce quality settings');
    }

    if (stats.average < this.targetFrameTime * 0.7) {
      advice.push('Frames rendering too fast - increase quality or limit FPS');
    }

    if (stats.average > this.targetFrameTime * 1.3) {
      advice.push('Frames rendering too slow - reduce quality settings');
    }

    return advice;
  }

  // Debug and monitoring methods
  getDetailedFrameData(): FrameTimingData[] {
    return [...this.frameHistory];
  }

  getFrameTimeDistribution(): { [key: string]: number } {
    const distribution: { [key: string]: number } = {};
    const bucketSize = 2; // 2ms buckets

    for (const frame of this.frameHistory) {
      const bucket = Math.floor(frame.frameTime / bucketSize) * bucketSize;
      const bucketKey = `${bucket}-${bucket + bucketSize}ms`;
      distribution[bucketKey] = (distribution[bucketKey] || 0) + 1;
    }

    return distribution;
  }

  logPerformanceMetrics(): void {
    const stats = this.getFrameRateStats();
    const advice = this.getFramePacingAdvice();

    console.group('Frame Rate Performance');
    console.log('Current FPS:', stats.current);
    console.log('Target FPS:', stats.target);
    console.log('Average Frame Time:', stats.average.toFixed(2), 'ms');
    console.log('Frame Time Variance:', stats.variance.toFixed(2), 'ms');
    console.log('Frame Drops:', stats.frameDrops);

    if (advice.length > 0) {
      console.log('Recommendations:', advice);
    }

    console.groupEnd();
  }
}