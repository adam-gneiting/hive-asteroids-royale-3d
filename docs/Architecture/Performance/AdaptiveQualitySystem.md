# Adaptive Quality System Architecture

## Overview

The Adaptive Quality System provides dynamic, real-time adjustment of rendering quality based on device performance, thermal state, and battery conditions. This system ensures optimal visual fidelity while maintaining target frame rates across diverse mobile hardware.

## System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                Adaptive Quality System                      │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────────┐  ┌─────────────────┐  ┌──────────────┐ │
│  │ Quality Profile │  │ LOD Manager     │  │ Effect Scale │ │
│  │ Manager         │  │                 │  │ Controller   │ │
│  │                 │  │ • Mesh LOD      │  │              │ │
│  │ • Level Def.    │  │ • Texture LOD   │  │ • Particles  │ │
│  │ • Transitions   │  │ • Distance      │  │ • Shadows    │ │
│  │ • Smoothing     │  │   Culling       │  │ • Post FX    │ │
│  └─────────────────┘  └─────────────────┘  └──────────────┘ │
│           │                     │                   │       │
│           └─────────────────────┼───────────────────┘       │
│                                 │                           │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │           Resolution Scaling Manager                    │ │
│  │                                                         │ │
│  │ • Render Scale Adjustment                               │ │
│  │ • UI Scale Compensation                                 │ │
│  │ • Viewport Management                                   │ │
│  │ • Upscaling Techniques                                  │ │
│  └─────────────────────────────────────────────────────────┘ │
│                                 │                           │
│  ┌─────────────────────────────────────────────────────────┐ │
│  │             Quality Transition Engine                   │ │
│  │                                                         │ │
│  │ • Smooth Transitions                                    │ │
│  │ • Hysteresis Prevention                                 │ │
│  │ • User Notification                                     │ │
│  │ • Rollback Capability                                   │ │
│  └─────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────┘
```

## Quality Level Definitions

### 1. Quality Profiles
```typescript
interface QualityProfile {
  id: QualityLevel;
  name: string;
  targetFrameRate: number;
  renderScale: number;
  lodBias: number;
  effectIntensity: number;
  shadowQuality: ShadowQuality;
  particleDensity: number;
  postProcessing: PostProcessingProfile;
  antiAliasing: AntiAliasingMode;
}

const QUALITY_PROFILES: Map<QualityLevel, QualityProfile> = new Map([
  [QualityLevel.POTATO, {
    id: QualityLevel.POTATO,
    name: "Performance",
    targetFrameRate: 60,
    renderScale: 0.5,
    lodBias: 2.0,
    effectIntensity: 0.3,
    shadowQuality: ShadowQuality.NONE,
    particleDensity: 0.2,
    postProcessing: { bloom: false, ssao: false, chromatic: false },
    antiAliasing: AntiAliasingMode.NONE
  }],
  [QualityLevel.LOW, {
    id: QualityLevel.LOW,
    name: "Balanced",
    targetFrameRate: 60,
    renderScale: 0.75,
    lodBias: 1.5,
    effectIntensity: 0.5,
    shadowQuality: ShadowQuality.LOW,
    particleDensity: 0.4,
    postProcessing: { bloom: true, ssao: false, chromatic: false },
    antiAliasing: AntiAliasingMode.FXAA
  }],
  [QualityLevel.MEDIUM, {
    id: QualityLevel.MEDIUM,
    name: "Quality",
    targetFrameRate: 60,
    renderScale: 0.9,
    lodBias: 1.0,
    effectIntensity: 0.7,
    shadowQuality: ShadowQuality.MEDIUM,
    particleDensity: 0.6,
    postProcessing: { bloom: true, ssao: true, chromatic: false },
    antiAliasing: AntiAliasingMode.MSAA_2X
  }],
  [QualityLevel.HIGH, {
    id: QualityLevel.HIGH,
    name: "High Quality",
    targetFrameRate: 60,
    renderScale: 1.0,
    lodBias: 0.5,
    effectIntensity: 0.85,
    shadowQuality: ShadowQuality.HIGH,
    particleDensity: 0.8,
    postProcessing: { bloom: true, ssao: true, chromatic: true },
    antiAliasing: AntiAliasingMode.MSAA_4X
  }],
  [QualityLevel.ULTRA, {
    id: QualityLevel.ULTRA,
    name: "Ultra",
    targetFrameRate: 60,
    renderScale: 1.0,
    lodBias: 0.0,
    effectIntensity: 1.0,
    shadowQuality: ShadowQuality.ULTRA,
    particleDensity: 1.0,
    postProcessing: { bloom: true, ssao: true, chromatic: true },
    antiAliasing: AntiAliasingMode.TAA
  }]
]);
```

### 2. Shadow Quality Levels
```typescript
enum ShadowQuality {
  NONE = 'none',
  LOW = 'low',       // 512x512, single cascade
  MEDIUM = 'medium', // 1024x1024, 2 cascades
  HIGH = 'high',     // 2048x2048, 3 cascades
  ULTRA = 'ultra'    // 4096x4096, 4 cascades
}

interface ShadowSettings {
  resolution: number;
  cascadeCount: number;
  softShadows: boolean;
  biasScale: number;
  normalBias: number;
}

const SHADOW_SETTINGS: Map<ShadowQuality, ShadowSettings> = new Map([
  [ShadowQuality.NONE, {
    resolution: 0,
    cascadeCount: 0,
    softShadows: false,
    biasScale: 0,
    normalBias: 0
  }],
  [ShadowQuality.LOW, {
    resolution: 512,
    cascadeCount: 1,
    softShadows: false,
    biasScale: 1.0,
    normalBias: 0.4
  }],
  [ShadowQuality.MEDIUM, {
    resolution: 1024,
    cascadeCount: 2,
    softShadows: true,
    biasScale: 0.7,
    normalBias: 0.3
  }],
  [ShadowQuality.HIGH, {
    resolution: 2048,
    cascadeCount: 3,
    softShadows: true,
    biasScale: 0.5,
    normalBias: 0.2
  }],
  [ShadowQuality.ULTRA, {
    resolution: 4096,
    cascadeCount: 4,
    softShadows: true,
    biasScale: 0.3,
    normalBias: 0.1
  }]
]);
```

## Level of Detail (LOD) System

### 1. Mesh LOD Manager
```typescript
class MeshLODManager {
  private lodLevels = new Map<string, LODLevel[]>();
  private currentLODBias = 1.0;

  interface LODLevel {
    distance: number;
    mesh: Mesh;
    triangleCount: number;
    memorySize: number;
  }

  registerLODChain(objectId: string, levels: LODLevel[]): void {
    // Sort by distance (closest first)
    levels.sort((a, b) => a.distance - b.distance);
    this.lodLevels.set(objectId, levels);
  }

  selectLOD(objectId: string, distance: number, importance: number): Mesh {
    const levels = this.lodLevels.get(objectId);
    if (!levels || levels.length === 0) return null;

    // Apply bias based on quality level
    const adjustedDistance = distance * this.currentLODBias;

    // Apply importance modifier (important objects get higher LOD)
    const importanceDistance = adjustedDistance / Math.max(0.1, importance);

    // Find appropriate LOD level
    for (let i = 0; i < levels.length; i++) {
      if (importanceDistance <= levels[i].distance || i === levels.length - 1) {
        return levels[i].mesh;
      }
    }

    return levels[levels.length - 1].mesh;
  }

  updateLODBias(bias: number): void {
    this.currentLODBias = bias;
  }
}
```

### 2. Texture LOD System
```typescript
class TextureLODManager {
  private textureLevels = new Map<string, TextureLOD>();
  private globalMipBias = 0;

  interface TextureLOD {
    baseTexture: Texture;
    mipLevels: number;
    quality: TextureQuality;
  }

  getTextureForQuality(textureId: string, quality: QualityLevel): Texture {
    const textureLOD = this.textureLevels.get(textureId);
    if (!textureLOD) return null;

    const mipBias = this.calculateMipBias(quality);
    return this.createTextureWithBias(textureLOD.baseTexture, mipBias);
  }

  private calculateMipBias(quality: QualityLevel): number {
    switch (quality) {
      case QualityLevel.POTATO: return 3;
      case QualityLevel.LOW: return 2;
      case QualityLevel.MEDIUM: return 1;
      case QualityLevel.HIGH: return 0;
      case QualityLevel.ULTRA: return -1; // Force higher quality
      default: return 1;
    }
  }
}
```

## Effect Scaling System

### 1. Particle System Scaling
```typescript
class ParticleScaler {
  private baseParticleCounts = new Map<string, number>();
  private scaleFactor = 1.0;

  scaleParticleSystem(systemId: string, density: number): ParticleConfig {
    const baseCount = this.baseParticleCounts.get(systemId) || 100;
    const scaledCount = Math.floor(baseCount * density * this.scaleFactor);

    return {
      maxParticles: scaledCount,
      emissionRate: scaledCount * 0.1,
      lifetime: this.calculateLifetime(density),
      size: this.calculateSize(density),
      complexity: this.calculateComplexity(density)
    };
  }

  private calculateLifetime(density: number): number {
    // Reduce particle lifetime at lower densities
    return Math.max(0.5, density * 2.0);
  }

  private calculateSize(density: number): number {
    // Slightly larger particles at lower densities for visual compensation
    return 1.0 + (1.0 - density) * 0.3;
  }

  private calculateComplexity(density: number): ParticleComplexity {
    if (density < 0.3) return ParticleComplexity.SIMPLE;
    if (density < 0.6) return ParticleComplexity.STANDARD;
    if (density < 0.8) return ParticleComplexity.ENHANCED;
    return ParticleComplexity.COMPLEX;
  }
}
```

### 2. Post-Processing Scaler
```typescript
class PostProcessingScaler {
  private effects = new Map<string, PostProcessEffect>();

  interface PostProcessEffect {
    name: string;
    gpuCost: number;
    quality: EffectQuality;
    enabled: boolean;
  }

  scalePostProcessing(profile: QualityProfile): PostProcessingChain {
    const chain = new PostProcessingChain();

    // Bloom
    if (profile.postProcessing.bloom) {
      chain.add(this.createBloomEffect(profile.effectIntensity));
    }

    // Screen Space Ambient Occlusion
    if (profile.postProcessing.ssao) {
      chain.add(this.createSSAOEffect(profile.effectIntensity));
    }

    // Chromatic Aberration
    if (profile.postProcessing.chromatic) {
      chain.add(this.createChromaticAberrationEffect(profile.effectIntensity));
    }

    return chain;
  }

  private createBloomEffect(intensity: number): BloomEffect {
    return new BloomEffect({
      threshold: 0.9,
      intensity: intensity,
      radius: Math.max(0.1, intensity * 0.8),
      quality: this.mapIntensityToQuality(intensity)
    });
  }

  private createSSAOEffect(intensity: number): SSAOEffect {
    return new SSAOEffect({
      radius: 0.1 * intensity,
      bias: 0.025,
      samples: Math.floor(16 * intensity),
      quality: this.mapIntensityToQuality(intensity)
    });
  }
}
```

## Resolution Scaling Manager

### 1. Dynamic Resolution Scaling
```typescript
class ResolutionScaler {
  private baseResolution: Resolution;
  private currentScale = 1.0;
  private targetScale = 1.0;
  private scaleTransitionSpeed = 2.0; // scales per second

  constructor(baseResolution: Resolution) {
    this.baseResolution = baseResolution;
  }

  setTargetScale(scale: number): void {
    this.targetScale = Math.max(0.25, Math.min(1.0, scale));
  }

  update(deltaTime: number): boolean {
    if (Math.abs(this.currentScale - this.targetScale) < 0.01) {
      return false; // No change needed
    }

    const direction = Math.sign(this.targetScale - this.currentScale);
    const maxChange = this.scaleTransitionSpeed * deltaTime;
    const actualChange = Math.min(maxChange, Math.abs(this.targetScale - this.currentScale));

    this.currentScale += direction * actualChange;

    return true; // Scale changed
  }

  getCurrentResolution(): Resolution {
    return {
      width: Math.floor(this.baseResolution.width * this.currentScale),
      height: Math.floor(this.baseResolution.height * this.currentScale)
    };
  }

  getUICompensationScale(): number {
    // UI should maintain visual size despite render scale changes
    return 1.0 / this.currentScale;
  }
}
```

### 2. Upscaling Techniques
```typescript
enum UpscalingMethod {
  NEAREST = 'nearest',
  BILINEAR = 'bilinear',
  FSR = 'fsr',        // FidelityFX Super Resolution
  TAAU = 'taau'       // Temporal Anti-Aliasing Upsampling
}

class UpscalingManager {
  private method: UpscalingMethod = UpscalingMethod.BILINEAR;

  selectOptimalUpscaling(capabilities: GPUCapabilities): UpscalingMethod {
    if (capabilities.supportsFSR) {
      return UpscalingMethod.FSR;
    }

    if (capabilities.supportsComputeShaders) {
      return UpscalingMethod.TAAU;
    }

    return UpscalingMethod.BILINEAR;
  }

  applyUpscaling(sourceTexture: Texture, targetResolution: Resolution): Texture {
    switch (this.method) {
      case UpscalingMethod.FSR:
        return this.applyFSR(sourceTexture, targetResolution);
      case UpscalingMethod.TAAU:
        return this.applyTAAU(sourceTexture, targetResolution);
      case UpscalingMethod.BILINEAR:
        return this.applyBilinear(sourceTexture, targetResolution);
      default:
        return this.applyNearest(sourceTexture, targetResolution);
    }
  }
}
```

## Quality Transition Engine

### 1. Smooth Transitions
```typescript
class QualityTransitionEngine {
  private transitionDuration = 1.0; // seconds
  private currentTransition: QualityTransition | null = null;
  private hysteresisCooldown = 3.0; // seconds
  private lastTransitionTime = 0;

  interface QualityTransition {
    from: QualityLevel;
    to: QualityLevel;
    progress: number;
    startTime: number;
  }

  requestTransition(targetQuality: QualityLevel): boolean {
    const currentTime = performance.now() / 1000;

    // Prevent rapid quality oscillation
    if (currentTime - this.lastTransitionTime < this.hysteresisCooldown) {
      return false;
    }

    const currentQuality = this.getCurrentQuality();
    if (currentQuality === targetQuality) {
      return false;
    }

    this.currentTransition = {
      from: currentQuality,
      to: targetQuality,
      progress: 0,
      startTime: currentTime
    };

    this.lastTransitionTime = currentTime;
    return true;
  }

  update(deltaTime: number): QualityTransitionState {
    if (!this.currentTransition) {
      return { inTransition: false, currentQuality: this.getCurrentQuality() };
    }

    const elapsed = (performance.now() / 1000) - this.currentTransition.startTime;
    this.currentTransition.progress = Math.min(1.0, elapsed / this.transitionDuration);

    if (this.currentTransition.progress >= 1.0) {
      // Transition complete
      const finalQuality = this.currentTransition.to;
      this.currentTransition = null;
      this.applyQualitySettings(finalQuality);

      return {
        inTransition: false,
        currentQuality: finalQuality,
        transitionComplete: true
      };
    }

    // Apply interpolated settings during transition
    const interpolatedSettings = this.interpolateQualitySettings(
      this.currentTransition.from,
      this.currentTransition.to,
      this.currentTransition.progress
    );

    this.applyInterpolatedSettings(interpolatedSettings);

    return {
      inTransition: true,
      currentQuality: this.currentTransition.from,
      targetQuality: this.currentTransition.to,
      progress: this.currentTransition.progress
    };
  }

  private interpolateQualitySettings(
    from: QualityLevel,
    to: QualityLevel,
    t: number
  ): InterpolatedQualitySettings {
    const fromProfile = QUALITY_PROFILES.get(from)!;
    const toProfile = QUALITY_PROFILES.get(to)!;

    return {
      renderScale: this.lerp(fromProfile.renderScale, toProfile.renderScale, t),
      lodBias: this.lerp(fromProfile.lodBias, toProfile.lodBias, t),
      effectIntensity: this.lerp(fromProfile.effectIntensity, toProfile.effectIntensity, t),
      particleDensity: this.lerp(fromProfile.particleDensity, toProfile.particleDensity, t),
      // Discrete settings switch at midpoint
      shadowQuality: t < 0.5 ? fromProfile.shadowQuality : toProfile.shadowQuality,
      antiAliasing: t < 0.5 ? fromProfile.antiAliasing : toProfile.antiAliasing
    };
  }
}
```

### 2. User Notification System
```typescript
class QualityNotificationManager {
  private notificationQueue: QualityNotification[] = [];
  private showNotifications = true;

  interface QualityNotification {
    type: NotificationType;
    message: string;
    duration: number;
    priority: NotificationPriority;
  }

  notifyQualityChange(from: QualityLevel, to: QualityLevel, reason: string): void {
    if (!this.showNotifications) return;

    const direction = to > from ? 'increased' : 'decreased';
    const message = `Graphics quality ${direction} to ${QUALITY_PROFILES.get(to)?.name}`;

    this.addNotification({
      type: NotificationType.QUALITY_CHANGE,
      message,
      duration: 3.0,
      priority: NotificationPriority.LOW
    });
  }

  notifyThermalThrottling(): void {
    this.addNotification({
      type: NotificationType.THERMAL_WARNING,
      message: 'Performance reduced due to device temperature',
      duration: 5.0,
      priority: NotificationPriority.HIGH
    });
  }

  notifyBatteryOptimization(): void {
    this.addNotification({
      type: NotificationType.BATTERY_OPTIMIZATION,
      message: 'Graphics optimized for battery life',
      duration: 3.0,
      priority: NotificationPriority.MEDIUM
    });
  }
}
```

## Performance Measurement Integration

### 1. Quality Impact Metrics
```typescript
class QualityMetricsCollector {
  private qualityMetrics = new Map<QualityLevel, PerformanceMetrics[]>();
  private currentSample: PerformanceMetrics | null = null;

  startSampling(quality: QualityLevel): void {
    this.currentSample = {
      quality,
      frameTimeSum: 0,
      frameCount: 0,
      gpuTimeSum: 0,
      memoryPeak: 0,
      startTime: performance.now()
    };
  }

  recordFrame(frameTime: number, gpuTime: number, memoryUsage: number): void {
    if (!this.currentSample) return;

    this.currentSample.frameTimeSum += frameTime;
    this.currentSample.frameCount++;
    this.currentSample.gpuTimeSum += gpuTime;
    this.currentSample.memoryPeak = Math.max(this.currentSample.memoryPeak, memoryUsage);
  }

  finalizeSample(): QualityPerformanceReport {
    if (!this.currentSample || this.currentSample.frameCount === 0) {
      return null;
    }

    const sample = this.currentSample;
    const duration = performance.now() - sample.startTime;

    const report: QualityPerformanceReport = {
      quality: sample.quality,
      averageFrameTime: sample.frameTimeSum / sample.frameCount,
      averageGPUTime: sample.gpuTimeSum / sample.frameCount,
      averageFPS: (sample.frameCount / duration) * 1000,
      peakMemoryUsage: sample.memoryPeak,
      sampleDuration: duration,
      frameCount: sample.frameCount
    };

    // Store for analysis
    if (!this.qualityMetrics.has(sample.quality)) {
      this.qualityMetrics.set(sample.quality, []);
    }
    this.qualityMetrics.get(sample.quality)!.push(sample);

    this.currentSample = null;
    return report;
  }
}
```

## Integration Guidelines

### 1. Initialization
```typescript
class AdaptiveQualitySystem {
  async initialize(deviceProfile: HardwareProfile): Promise<void> {
    // Initialize managers
    this.lodManager = new MeshLODManager();
    this.textureLODManager = new TextureLODManager();
    this.particleScaler = new ParticleScaler();
    this.resolutionScaler = new ResolutionScaler(deviceProfile.screenResolution);
    this.transitionEngine = new QualityTransitionEngine();

    // Determine initial quality
    const initialQuality = this.determineInitialQuality(deviceProfile);
    await this.applyQualitySettings(initialQuality);

    // Start monitoring
    this.metricsCollector.startSampling(initialQuality);
  }
}
```

### 2. Runtime Updates
```typescript
function updateAdaptiveQuality(deltaTime: number): void {
  // Update resolution scaling
  const resolutionChanged = this.resolutionScaler.update(deltaTime);
  if (resolutionChanged) {
    this.renderer.setRenderTarget(this.resolutionScaler.getCurrentResolution());
  }

  // Update quality transitions
  const transitionState = this.transitionEngine.update(deltaTime);
  if (transitionState.transitionComplete) {
    this.notificationManager.notifyQualityChange(
      transitionState.currentQuality,
      transitionState.targetQuality,
      'Performance optimization'
    );
  }

  // Update LOD system
  this.lodManager.updateDistances(this.camera.position);

  // Collect performance metrics
  this.metricsCollector.recordFrame(
    this.renderer.lastFrameTime,
    this.renderer.lastGPUTime,
    this.memoryManager.getCurrentUsage()
  );
}
```

This adaptive quality system ensures smooth performance across all mobile devices while maintaining the best possible visual quality for each hardware configuration.