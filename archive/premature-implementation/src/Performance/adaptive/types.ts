export enum DeviceTier {
  LOW_END = 'low',
  MID_RANGE = 'mid',
  HIGH_END = 'high',
  FLAGSHIP = 'flagship'
}

export enum QualityLevel {
  POTATO = 0,    // 480p, minimal effects
  LOW = 1,       // 720p, basic effects
  MEDIUM = 2,    // 1080p, standard effects
  HIGH = 3,      // 1440p, enhanced effects
  ULTRA = 4      // Native res, all effects
}

export enum ThermalState {
  NORMAL = 'normal',
  WARM = 'warm',
  HOT = 'hot',
  CRITICAL = 'critical'
}

export enum ThrottlingLevel {
  NONE = 0,
  LIGHT = 1,
  MODERATE = 2,
  HEAVY = 3,
  SEVERE = 4
}

export interface Resolution {
  width: number;
  height: number;
  pixelRatio: number;
}

export interface HardwareProfile {
  deviceModel: string;
  gpuModel: string;
  cpuCores: number;
  memoryGB: number;
  screenResolution: Resolution;
  refreshRate: number;
  platform: 'ios' | 'android' | 'desktop' | 'unknown';
  userAgent: string;
}

export interface PerformanceBaseline {
  renderScore: number;
  cpuScore: number;
  memoryScore: number;
  overallScore: number;
  benchmarkTime: number;
  timestamp: number;
}

export interface GPUCapabilities {
  webGLVersion: string;
  webGPUSupported: boolean;
  maxTextureSize: number;
  maxRenderTargets: number;
  maxVertexAttribs: number;
  maxVaryingVectors: number;
  maxAnisotropy: number;
  supportsInstancing: boolean;
  supportsPBR: boolean;
  supportsHDR: boolean;
  extensions: string[];
}

export interface MemoryProfile {
  totalRAM: number;
  availableRAM: number;
  bandwidth: number;
  latency: number;
  gcPressure: number;
  heapSize: number;
}

export interface FeatureMatrix {
  webGL: boolean;
  webGPU: boolean;
  webAssembly: boolean;
  offscreenCanvas: boolean;
  sharedArrayBuffer: boolean;
  deviceOrientation: boolean;
  touchEvents: boolean;
  accelerometer: boolean;
  gyroscope: boolean;
  gamepad: boolean;
  fullscreen: boolean;
  pointerLock: boolean;
}

export interface PerformanceMetrics {
  frameTime: number;
  cpuTime: number;
  gpuTime: number;
  memoryUsage: number;
  thermalState: ThermalState;
  batteryLevel: number;
  fps: number;
  frameDrops: number;
  gcCollections: number;
  timestamp: number;
}

export interface ResourceBudgets {
  drawCalls: number;
  triangles: number;
  textureMemory: number;
  audioChannels: number;
  particleCount: number;
  lightCount: number;
}

export interface PerformanceLimits {
  maxFPS: number;
  maxQualityLevel: QualityLevel;
  maxParticleCount: number;
  reducedEffects: boolean;
  maxDrawCalls: number;
  maxTextureResolution: number;
}

export interface QualitySettings {
  level: QualityLevel;
  renderScale: number;
  lodBias: number;
  shadowQuality: number;
  effectsScale: number;
  particleDensity: number;
  textureQuality: number;
  antiAliasing: boolean;
  postProcessing: boolean;
}

export interface ThermalData {
  temperature: number;
  state: ThermalState;
  throttlingLevel: ThrottlingLevel;
  sustainableFrameRate: number;
  timeInState: number;
  trend: 'rising' | 'stable' | 'falling';
}

export interface BatteryData {
  level: number;
  charging: boolean;
  powerConsumption: number;
  estimatedPlaytime: number;
  lowPowerMode: boolean;
}

export interface AdaptationEvent {
  timestamp: number;
  trigger: 'thermal' | 'performance' | 'battery' | 'manual';
  oldQuality: QualityLevel;
  newQuality: QualityLevel;
  metrics: PerformanceMetrics;
  reason: string;
}

export interface OptimizationStrategy {
  name: string;
  priority: number;
  conditions: (metrics: PerformanceMetrics) => boolean;
  apply: (settings: QualitySettings) => QualitySettings;
  revert: (settings: QualitySettings) => QualitySettings;
}

export interface PoolableObject {
  reset(): void;
  isActive(): boolean;
  setActive(active: boolean): void;
}

export interface MemoryStats {
  heapUsed: number;
  heapTotal: number;
  external: number;
  arrayBuffers: number;
  pooledObjects: number;
  gcPause: number;
}

export interface StreamingConfig {
  maxDistance: number;
  preloadRadius: number;
  unloadRadius: number;
  priority: 'low' | 'medium' | 'high';
  lodLevels: number[];
}

export interface PowerProfile {
  cpuGovernor: 'powersave' | 'balanced' | 'performance';
  gpuFrequency: number;
  thermalLimit: number;
  batteryThreshold: number;
  adaptiveStrategy: 'aggressive' | 'balanced' | 'conservative';
}