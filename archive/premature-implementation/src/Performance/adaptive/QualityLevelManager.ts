import {
  QualityLevel,
  QualitySettings,
  DeviceTier,
  PerformanceMetrics,
  ThermalState
} from './types';

interface LODDistances {
  near: number;
  medium: number;
  far: number;
}

interface GameObject {
  position: { x: number; y: number; z: number };
  setLODLevel: (level: number) => void;
}

export class QualityLevelManager {
  private currentSettings: QualitySettings;
  private lastAdjustmentTime = 0;
  private adjustmentCooldown = 2000; // 2 seconds

  constructor() {
    this.currentSettings = this.createDefaultSettings();
  }

  getCurrentLevel(): QualityLevel {
    return this.currentSettings.level;
  }

  getCurrentSettings(): QualitySettings {
    return { ...this.currentSettings };
  }

  async initializeForDevice(deviceTier: DeviceTier): Promise<void> {
    const qualityLevel = this.getRecommendedQualityForDevice(deviceTier);
    this.setQualityLevel(qualityLevel);
  }

  setQualityLevel(level: QualityLevel): void {
    this.currentSettings = this.generateSettingsForLevel(level);
  }

  setRenderScale(scale: number): void {
    // Clamp render scale to valid range
    this.currentSettings.renderScale = Math.max(0.25, Math.min(1.0, scale));
  }

  calculateEffectiveResolution(baseResolution: { width: number; height: number }): { width: number; height: number } {
    return {
      width: Math.floor(baseResolution.width * this.currentSettings.renderScale),
      height: Math.floor(baseResolution.height * this.currentSettings.renderScale)
    };
  }

  getLODDistances(): LODDistances {
    const qualityMultiplier = this.getQualityMultiplier();

    return {
      near: 50 * qualityMultiplier,
      medium: 150 * qualityMultiplier,
      far: 300 * qualityMultiplier
    };
  }

  updateLOD(objects: GameObject[], cameraPosition: { x: number; y: number; z: number }): void {
    const distances = this.getLODDistances();

    objects.forEach(obj => {
      const distance = this.calculateDistance(obj.position, cameraPosition);
      let lodLevel = 0;

      if (distance > distances.far) {
        lodLevel = 3; // Lowest detail
      } else if (distance > distances.medium) {
        lodLevel = 2;
      } else if (distance > distances.near) {
        lodLevel = 1;
      } else {
        lodLevel = 0; // Highest detail
      }

      obj.setLODLevel(lodLevel);
    });
  }

  recommendQualityAdjustment(metrics: PerformanceMetrics): QualityLevel {
    const now = Date.now();

    // Check cooldown
    if (now - this.lastAdjustmentTime < this.adjustmentCooldown) {
      return this.currentSettings.level;
    }

    const currentLevel = this.currentSettings.level;
    let recommendedLevel = currentLevel;

    // Thermal throttling takes priority
    if (metrics.thermalState === ThermalState.HOT || metrics.thermalState === ThermalState.CRITICAL) {
      recommendedLevel = Math.max(QualityLevel.POTATO, currentLevel - 2);
    }
    // Poor performance
    else if (this.shouldReduceQuality(metrics)) {
      recommendedLevel = Math.max(QualityLevel.POTATO, currentLevel - 1);
    }
    // Good performance - can increase quality
    else if (this.canIncreaseQuality(metrics)) {
      recommendedLevel = Math.min(QualityLevel.ULTRA, currentLevel + 1);
    }

    if (recommendedLevel !== currentLevel) {
      this.lastAdjustmentTime = now;
    }

    return recommendedLevel;
  }

  getTextureResolutionMultiplier(): number {
    const multipliers = {
      [QualityLevel.POTATO]: 0.25,
      [QualityLevel.LOW]: 0.5,
      [QualityLevel.MEDIUM]: 0.75,
      [QualityLevel.HIGH]: 1.0,
      [QualityLevel.ULTRA]: 1.0
    };

    return multipliers[this.currentSettings.level];
  }

  validateSettings(settings: QualitySettings): boolean {
    return (
      settings.renderScale > 0 && settings.renderScale <= 1.0 &&
      settings.lodBias >= 0 &&
      settings.shadowQuality >= 0 && settings.shadowQuality <= 4 &&
      settings.effectsScale >= 0 && settings.effectsScale <= 1.0 &&
      settings.particleDensity >= 0 && settings.particleDensity <= 1.0 &&
      settings.textureQuality >= 0 && settings.textureQuality <= 1.0
    );
  }

  estimatePerformanceImpact(targetLevel: QualityLevel): number {
    const currentLevel = this.currentSettings.level;
    const levelDiff = targetLevel - currentLevel;

    // Rough estimation: each quality level represents ~20% performance impact
    return levelDiff * 0.2;
  }

  private createDefaultSettings(): QualitySettings {
    return this.generateSettingsForLevel(QualityLevel.MEDIUM);
  }

  private getRecommendedQualityForDevice(deviceTier: DeviceTier): QualityLevel {
    const recommendations = {
      [DeviceTier.LOW_END]: QualityLevel.LOW,
      [DeviceTier.MID_RANGE]: QualityLevel.MEDIUM,
      [DeviceTier.HIGH_END]: QualityLevel.HIGH,
      [DeviceTier.FLAGSHIP]: QualityLevel.ULTRA
    };

    return recommendations[deviceTier];
  }

  private generateSettingsForLevel(level: QualityLevel): QualitySettings {
    const settings: Record<QualityLevel, Omit<QualitySettings, 'level'>> = {
      [QualityLevel.POTATO]: {
        renderScale: 0.5,
        lodBias: 2.0,
        shadowQuality: 0,
        effectsScale: 0.2,
        particleDensity: 0.1,
        textureQuality: 0.25,
        antiAliasing: false,
        postProcessing: false
      },
      [QualityLevel.LOW]: {
        renderScale: 0.65,
        lodBias: 1.5,
        shadowQuality: 1,
        effectsScale: 0.4,
        particleDensity: 0.3,
        textureQuality: 0.5,
        antiAliasing: false,
        postProcessing: false
      },
      [QualityLevel.MEDIUM]: {
        renderScale: 0.8,
        lodBias: 1.2,
        shadowQuality: 2,
        effectsScale: 0.7,
        particleDensity: 0.6,
        textureQuality: 0.75,
        antiAliasing: false,
        postProcessing: true
      },
      [QualityLevel.HIGH]: {
        renderScale: 0.9,
        lodBias: 1.0,
        shadowQuality: 3,
        effectsScale: 0.9,
        particleDensity: 0.8,
        textureQuality: 0.9,
        antiAliasing: true,
        postProcessing: true
      },
      [QualityLevel.ULTRA]: {
        renderScale: 1.0,
        lodBias: 0.8,
        shadowQuality: 4,
        effectsScale: 1.0,
        particleDensity: 1.0,
        textureQuality: 1.0,
        antiAliasing: true,
        postProcessing: true
      }
    };

    return {
      level,
      ...settings[level]
    };
  }

  private getQualityMultiplier(): number {
    const multipliers = {
      [QualityLevel.POTATO]: 0.5,
      [QualityLevel.LOW]: 0.7,
      [QualityLevel.MEDIUM]: 1.0,
      [QualityLevel.HIGH]: 1.3,
      [QualityLevel.ULTRA]: 1.5
    };

    return multipliers[this.currentSettings.level];
  }

  private calculateDistance(pos1: { x: number; y: number; z: number }, pos2: { x: number; y: number; z: number }): number {
    const dx = pos1.x - pos2.x;
    const dy = pos1.y - pos2.y;
    const dz = pos1.z - pos2.z;

    return Math.sqrt(dx * dx + dy * dy + dz * dz);
  }

  private shouldReduceQuality(metrics: PerformanceMetrics): boolean {
    const targetFrameTime = 16.67; // 60 FPS

    return (
      metrics.frameTime > targetFrameTime * 1.2 || // Consistently over 20% target
      metrics.fps < 50 ||
      metrics.frameDrops > 5 ||
      metrics.memoryUsage > 0.85 ||
      metrics.thermalState === ThermalState.WARM
    );
  }

  private canIncreaseQuality(metrics: PerformanceMetrics): boolean {
    const targetFrameTime = 16.67; // 60 FPS

    return (
      metrics.frameTime < targetFrameTime * 0.8 && // Consistently under 80% target
      metrics.fps > 70 &&
      metrics.frameDrops === 0 &&
      metrics.memoryUsage < 0.7 &&
      metrics.thermalState === ThermalState.NORMAL &&
      this.currentSettings.level < QualityLevel.ULTRA
    );
  }
}