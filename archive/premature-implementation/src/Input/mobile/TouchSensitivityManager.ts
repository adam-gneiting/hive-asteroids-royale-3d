/**
 * Touch Sensitivity Manager
 * Manages touch sensitivity settings and adaptive calibration for mobile devices
 */

import {
  TouchSensitivitySettings,
  Vector2,
  TouchPoint,
  DeviceConfiguration,
  InputMetrics
} from '../types/InputTypes';

export class TouchSensitivityManager {
  private settings: TouchSensitivitySettings;
  private adaptiveSettings: AdaptiveSettings;
  private calibrationData: CalibrationData;
  private touchMetrics: TouchMetrics;
  private userProfile: UserTouchProfile;
  private deviceProfile: DeviceProfile;

  // Adaptive tuning
  private adaptiveMode: boolean = true;
  private learningRate: number = 0.1;
  private adaptationHistory: AdaptationRecord[] = [];
  private maxHistoryLength: number = 100;

  // Touch analysis
  private recentTouches: TouchAnalysis[] = [];
  private touchPatterns: Map<string, TouchPattern> = new Map();

  constructor(initialSettings?: Partial<TouchSensitivitySettings>) {
    this.settings = this.createDefaultSettings(initialSettings);
    this.adaptiveSettings = this.createAdaptiveSettings();
    this.calibrationData = this.createInitialCalibration();
    this.touchMetrics = this.createInitialMetrics();
    this.userProfile = this.createUserProfile();
    this.deviceProfile = this.detectDeviceProfile();

    this.startAdaptiveMonitoring();
  }

  /**
   * Process touch input and apply sensitivity adjustments
   */
  processTouchInput(touch: TouchPoint): TouchPoint {
    const startTime = performance.now();

    // Analyze touch characteristics
    const analysis = this.analyzeTouchInput(touch);
    this.recentTouches.push(analysis);

    // Apply sensitivity adjustments
    const adjustedTouch = this.applySensitivityAdjustments(touch, analysis);

    // Update adaptive settings if enabled
    if (this.adaptiveMode) {
      this.updateAdaptiveSettings(analysis);
    }

    // Update metrics
    this.updateTouchMetrics(performance.now() - startTime, analysis);

    return adjustedTouch;
  }

  /**
   * Analyze touch input characteristics
   */
  private analyzeTouchInput(touch: TouchPoint): TouchAnalysis {
    const previousTouch = this.getPreviousTouch(touch.id);

    const analysis: TouchAnalysis = {
      touchId: touch.id,
      timestamp: touch.timestamp,
      pressure: touch.pressure,
      radius: touch.radius,
      velocity: this.calculateVelocity(touch, previousTouch),
      acceleration: this.calculateAcceleration(touch, previousTouch),
      jitter: this.calculateJitter(touch),
      confidence: this.calculateConfidence(touch),
      deviceSpecific: this.analyzeDeviceSpecific(touch)
    };

    return analysis;
  }

  /**
   * Apply sensitivity adjustments based on analysis
   */
  private applySensitivityAdjustments(touch: TouchPoint, analysis: TouchAnalysis): TouchPoint {
    let adjustedTouch = { ...touch };

    // Apply deadzone
    adjustedTouch = this.applyDeadzone(adjustedTouch);

    // Apply sensitivity scaling
    adjustedTouch = this.applySensitivityScaling(adjustedTouch, analysis);

    // Apply acceleration curve
    adjustedTouch = this.applyAccelerationCurve(adjustedTouch, analysis);

    // Apply jitter reduction
    adjustedTouch = this.applyJitterReduction(adjustedTouch, analysis);

    // Apply device-specific adjustments
    adjustedTouch = this.applyDeviceSpecificAdjustments(adjustedTouch);

    return adjustedTouch;
  }

  /**
   * Apply deadzone to filter out small movements
   */
  private applyDeadzone(touch: TouchPoint): TouchPoint {
    const centerX = this.calibrationData.centerPoint.x;
    const centerY = this.calibrationData.centerPoint.y;

    const deltaX = touch.position.x - centerX;
    const deltaY = touch.position.y - centerY;
    const distance = Math.sqrt(deltaX * deltaX + deltaY * deltaY);

    if (distance < this.settings.deadzone) {
      return {
        ...touch,
        position: { x: centerX, y: centerY }
      };
    }

    // Scale movement outside deadzone
    const scale = (distance - this.settings.deadzone) / distance;
    return {
      ...touch,
      position: {
        x: centerX + deltaX * scale,
        y: centerY + deltaY * scale
      }
    };
  }

  /**
   * Apply sensitivity scaling
   */
  private applySensitivityScaling(touch: TouchPoint, analysis: TouchAnalysis): TouchPoint {
    const baseSensitivity = this.settings.sensitivity;

    // Adjust sensitivity based on pressure and velocity
    let adjustedSensitivity = baseSensitivity;

    // Pressure-based sensitivity
    if (analysis.pressure > 0.8) {
      adjustedSensitivity *= 1.2; // High pressure = higher sensitivity
    } else if (analysis.pressure < 0.3) {
      adjustedSensitivity *= 0.8; // Low pressure = lower sensitivity
    }

    // Velocity-based sensitivity
    const velocityMagnitude = Math.sqrt(
      analysis.velocity.x * analysis.velocity.x +
      analysis.velocity.y * analysis.velocity.y
    );

    if (velocityMagnitude > 1000) { // Fast movement
      adjustedSensitivity *= 0.9; // Reduce sensitivity for fast movements
    }

    // Apply adaptive sensitivity if available
    if (this.adaptiveSettings.sensitivityMultiplier !== 1.0) {
      adjustedSensitivity *= this.adaptiveSettings.sensitivityMultiplier;
    }

    const centerX = this.calibrationData.centerPoint.x;
    const centerY = this.calibrationData.centerPoint.y;
    const deltaX = (touch.position.x - centerX) * adjustedSensitivity;
    const deltaY = (touch.position.y - centerY) * adjustedSensitivity;

    return {
      ...touch,
      position: {
        x: centerX + deltaX,
        y: centerY + deltaY
      }
    };
  }

  /**
   * Apply acceleration curve for non-linear response
   */
  private applyAccelerationCurve(touch: TouchPoint, analysis: TouchAnalysis): TouchPoint {
    if (this.settings.acceleration === 1.0) return touch;

    const velocityMagnitude = Math.sqrt(
      analysis.velocity.x * analysis.velocity.x +
      analysis.velocity.y * analysis.velocity.y
    );

    // Apply acceleration curve
    const accelerationFactor = Math.pow(velocityMagnitude / 1000, this.settings.acceleration - 1.0);
    const clampedFactor = Math.max(0.1, Math.min(3.0, accelerationFactor));

    const centerX = this.calibrationData.centerPoint.x;
    const centerY = this.calibrationData.centerPoint.y;
    const deltaX = (touch.position.x - centerX) * clampedFactor;
    const deltaY = (touch.position.y - centerY) * clampedFactor;

    return {
      ...touch,
      position: {
        x: centerX + deltaX,
        y: centerY + deltaY
      }
    };
  }

  /**
   * Apply jitter reduction smoothing
   */
  private applyJitterReduction(touch: TouchPoint, analysis: TouchAnalysis): TouchPoint {
    if (analysis.jitter < 0.3) return touch; // No jitter reduction needed

    const previousTouch = this.getPreviousTouch(touch.id);
    if (!previousTouch) return touch;

    // Apply exponential smoothing
    const smoothingFactor = Math.max(0.1, 1.0 - analysis.jitter);

    return {
      ...touch,
      position: {
        x: touch.position.x * smoothingFactor + previousTouch.position.x * (1 - smoothingFactor),
        y: touch.position.y * smoothingFactor + previousTouch.position.y * (1 - smoothingFactor)
      }
    };
  }

  /**
   * Apply device-specific adjustments
   */
  private applyDeviceSpecificAdjustments(touch: TouchPoint): TouchPoint {
    // Apply device-specific calibration
    const deviceAdjustment = this.deviceProfile.calibrationAdjustment;

    return {
      ...touch,
      position: {
        x: touch.position.x * deviceAdjustment.scaleX + deviceAdjustment.offsetX,
        y: touch.position.y * deviceAdjustment.scaleY + deviceAdjustment.offsetY
      },
      pressure: Math.min(1.0, touch.pressure * deviceAdjustment.pressureScale)
    };
  }

  /**
   * Calculate touch velocity
   */
  private calculateVelocity(touch: TouchPoint, previousTouch?: TouchPoint): Vector2 {
    if (!previousTouch) return { x: 0, y: 0 };

    const deltaTime = touch.timestamp - previousTouch.timestamp;
    if (deltaTime <= 0) return { x: 0, y: 0 };

    return {
      x: (touch.position.x - previousTouch.position.x) / deltaTime * 1000,
      y: (touch.position.y - previousTouch.position.y) / deltaTime * 1000
    };
  }

  /**
   * Calculate touch acceleration
   */
  private calculateAcceleration(touch: TouchPoint, previousTouch?: TouchPoint): Vector2 {
    if (!previousTouch) return { x: 0, y: 0 };

    const currentVelocity = this.calculateVelocity(touch, previousTouch);
    const previousVelocity = this.getPreviousVelocity(touch.id);

    if (!previousVelocity) return { x: 0, y: 0 };

    const deltaTime = touch.timestamp - previousTouch.timestamp;
    if (deltaTime <= 0) return { x: 0, y: 0 };

    return {
      x: (currentVelocity.x - previousVelocity.x) / deltaTime * 1000,
      y: (currentVelocity.y - previousVelocity.y) / deltaTime * 1000
    };
  }

  /**
   * Calculate jitter level
   */
  private calculateJitter(touch: TouchPoint): number {
    const recentTouchesForId = this.recentTouches
      .filter(t => t.touchId === touch.id)
      .slice(-5);

    if (recentTouchesForId.length < 3) return 0;

    // Calculate position variance
    const positions = recentTouchesForId.map(t => t.velocity);
    const avgVelocity = {
      x: positions.reduce((sum, p) => sum + p.x, 0) / positions.length,
      y: positions.reduce((sum, p) => sum + p.y, 0) / positions.length
    };

    const variance = positions.reduce((sum, p) => {
      const dx = p.x - avgVelocity.x;
      const dy = p.y - avgVelocity.y;
      return sum + (dx * dx + dy * dy);
    }, 0) / positions.length;

    // Normalize jitter to 0-1 range
    return Math.min(1.0, variance / 10000);
  }

  /**
   * Calculate confidence level
   */
  private calculateConfidence(touch: TouchPoint): number {
    let confidence = 1.0;

    // Reduce confidence for low pressure
    if (touch.pressure < 0.3) {
      confidence *= 0.8;
    }

    // Reduce confidence for very small radius (edge touches)
    if (touch.radius < 5) {
      confidence *= 0.7;
    }

    return Math.max(0.1, confidence);
  }

  /**
   * Analyze device-specific characteristics
   */
  private analyzeDeviceSpecific(touch: TouchPoint): DeviceSpecificAnalysis {
    return {
      edgeProximity: this.calculateEdgeProximity(touch.position),
      orientationAdjustment: this.getOrientationAdjustment(),
      densityCompensation: this.deviceProfile.pixelDensity / 160 // Android density reference
    };
  }

  /**
   * Update adaptive settings based on user behavior
   */
  private updateAdaptiveSettings(analysis: TouchAnalysis): void {
    // Track user patterns
    this.updateTouchPatterns(analysis);

    // Adapt sensitivity based on consistent over/under-shooting
    this.adaptSensitivityFromPatterns();

    // Adapt deadzone based on jitter patterns
    this.adaptDeadzoneFromJitter(analysis);

    // Record adaptation
    this.recordAdaptation(analysis);
  }

  /**
   * Update touch patterns for learning
   */
  private updateTouchPatterns(analysis: TouchAnalysis): void {
    const patternKey = this.createPatternKey(analysis);
    let pattern = this.touchPatterns.get(patternKey);

    if (!pattern) {
      pattern = {
        key: patternKey,
        occurrences: 0,
        avgVelocity: { x: 0, y: 0 },
        avgJitter: 0,
        successRate: 1.0
      };
      this.touchPatterns.set(patternKey, pattern);
    }

    // Update pattern with exponential moving average
    const alpha = 0.1;
    pattern.occurrences++;
    pattern.avgVelocity.x = (1 - alpha) * pattern.avgVelocity.x + alpha * analysis.velocity.x;
    pattern.avgVelocity.y = (1 - alpha) * pattern.avgVelocity.y + alpha * analysis.velocity.y;
    pattern.avgJitter = (1 - alpha) * pattern.avgJitter + alpha * analysis.jitter;
  }

  /**
   * Adapt sensitivity from learned patterns
   */
  private adaptSensitivityFromPatterns(): void {
    // Analyze patterns to detect systematic over/under-shooting
    const patterns = Array.from(this.touchPatterns.values());

    if (patterns.length < 10) return; // Need sufficient data

    const avgSuccessRate = patterns.reduce((sum, p) => sum + p.successRate, 0) / patterns.length;

    if (avgSuccessRate < 0.7) {
      // Poor success rate - might need sensitivity adjustment
      const avgVelocityMagnitude = patterns.reduce((sum, p) => {
        return sum + Math.sqrt(p.avgVelocity.x ** 2 + p.avgVelocity.y ** 2);
      }, 0) / patterns.length;

      if (avgVelocityMagnitude > 800) {
        // High velocity with poor success = reduce sensitivity
        this.adaptiveSettings.sensitivityMultiplier *= (1 - this.learningRate);
      } else {
        // Low velocity with poor success = increase sensitivity
        this.adaptiveSettings.sensitivityMultiplier *= (1 + this.learningRate);
      }

      // Clamp to reasonable range
      this.adaptiveSettings.sensitivityMultiplier = Math.max(0.5, Math.min(2.0, this.adaptiveSettings.sensitivityMultiplier));
    }
  }

  /**
   * Adapt deadzone from jitter patterns
   */
  private adaptDeadzoneFromJitter(analysis: TouchAnalysis): void {
    const recentJitter = this.recentTouches.slice(-20).map(t => t.jitter);

    if (recentJitter.length < 10) return;

    const avgJitter = recentJitter.reduce((a, b) => a + b, 0) / recentJitter.length;

    if (avgJitter > 0.6) {
      // High jitter - increase deadzone
      this.adaptiveSettings.deadzoneMultiplier *= (1 + this.learningRate * 0.5);
    } else if (avgJitter < 0.2) {
      // Low jitter - can reduce deadzone for better responsiveness
      this.adaptiveSettings.deadzoneMultiplier *= (1 - this.learningRate * 0.5);
    }

    // Clamp deadzone multiplier
    this.adaptiveSettings.deadzoneMultiplier = Math.max(0.5, Math.min(2.0, this.adaptiveSettings.deadzoneMultiplier));
  }

  /**
   * Utility methods
   */
  private getPreviousTouch(touchId: number): TouchPoint | undefined {
    const recentAnalysis = this.recentTouches
      .filter(t => t.touchId === touchId)
      .slice(-2);

    return recentAnalysis.length >= 2 ? {
      id: touchId,
      position: { x: 0, y: 0 }, // Would need to store actual position
      pressure: 1.0,
      radius: 10,
      timestamp: recentAnalysis[recentAnalysis.length - 2].timestamp,
      phase: 'moved' as any
    } : undefined;
  }

  private getPreviousVelocity(touchId: number): Vector2 | undefined {
    const recentAnalysis = this.recentTouches
      .filter(t => t.touchId === touchId)
      .slice(-2);

    return recentAnalysis.length >= 2 ? recentAnalysis[recentAnalysis.length - 2].velocity : undefined;
  }

  private createPatternKey(analysis: TouchAnalysis): string {
    const velocityBucket = Math.floor(Math.sqrt(analysis.velocity.x ** 2 + analysis.velocity.y ** 2) / 100);
    const pressureBucket = Math.floor(analysis.pressure * 10);
    const jitterBucket = Math.floor(analysis.jitter * 10);

    return `v${velocityBucket}_p${pressureBucket}_j${jitterBucket}`;
  }

  private calculateEdgeProximity(position: Vector2): number {
    const screenWidth = window.innerWidth || 1920;
    const screenHeight = window.innerHeight || 1080;

    const edgeDistance = Math.min(
      position.x,
      position.y,
      screenWidth - position.x,
      screenHeight - position.y
    );

    const maxEdgeDistance = Math.min(screenWidth, screenHeight) * 0.1; // 10% of smaller dimension
    return Math.max(0, 1 - (edgeDistance / maxEdgeDistance));
  }

  private getOrientationAdjustment(): number {
    // Placeholder for orientation-based adjustments
    return 1.0;
  }

  private detectDeviceProfile(): DeviceProfile {
    // Detect device characteristics
    const userAgent = navigator.userAgent;
    const pixelRatio = window.devicePixelRatio || 1;
    const screenWidth = window.screen.width * pixelRatio;
    const screenHeight = window.screen.height * pixelRatio;

    return {
      deviceType: this.classifyDevice(userAgent, screenWidth, screenHeight),
      pixelDensity: this.calculatePixelDensity(screenWidth, screenHeight),
      touchCapabilities: this.detectTouchCapabilities(),
      calibrationAdjustment: {
        scaleX: 1.0,
        scaleY: 1.0,
        offsetX: 0,
        offsetY: 0,
        pressureScale: 1.0
      }
    };
  }

  private classifyDevice(userAgent: string, width: number, height: number): string {
    if (/iPad/.test(userAgent)) return 'tablet';
    if (/iPhone/.test(userAgent)) return 'phone';
    if (/Android/.test(userAgent)) {
      const smaller = Math.min(width, height);
      return smaller > 1000 ? 'tablet' : 'phone';
    }
    return 'unknown';
  }

  private calculatePixelDensity(width: number, height: number): number {
    // Estimate pixel density based on screen size
    const diagonal = Math.sqrt(width ** 2 + height ** 2);
    const estimatedInches = diagonal / (window.devicePixelRatio || 1) / 160; // Rough estimate
    return diagonal / estimatedInches;
  }

  private detectTouchCapabilities(): TouchCapabilities {
    return {
      multiTouch: 'ontouchstart' in window,
      pressure: true, // Assume pressure support
      radius: true,
      force: 'force' in TouchEvent.prototype
    };
  }

  /**
   * Monitoring and maintenance
   */
  private startAdaptiveMonitoring(): void {
    // Clean up old data periodically
    setInterval(() => {
      this.cleanupOldData();
    }, 60000); // Every minute

    // Save adaptation data periodically
    setInterval(() => {
      this.saveAdaptationData();
    }, 300000); // Every 5 minutes
  }

  private cleanupOldData(): void {
    const cutoffTime = Date.now() - 300000; // 5 minutes

    this.recentTouches = this.recentTouches.filter(t => t.timestamp > cutoffTime);
    this.adaptationHistory = this.adaptationHistory.filter(a => a.timestamp > cutoffTime);
  }

  private saveAdaptationData(): void {
    // Save current adaptive settings to local storage
    const adaptationData = {
      settings: this.adaptiveSettings,
      userProfile: this.userProfile,
      timestamp: Date.now()
    };

    try {
      localStorage.setItem('touchSensitivityAdaptation', JSON.stringify(adaptationData));
    } catch (error) {
      console.warn('Failed to save touch sensitivity adaptation data:', error);
    }
  }

  private loadAdaptationData(): void {
    try {
      const saved = localStorage.getItem('touchSensitivityAdaptation');
      if (saved) {
        const data = JSON.parse(saved);
        this.adaptiveSettings = { ...this.adaptiveSettings, ...data.settings };
        this.userProfile = { ...this.userProfile, ...data.userProfile };
      }
    } catch (error) {
      console.warn('Failed to load touch sensitivity adaptation data:', error);
    }
  }

  private recordAdaptation(analysis: TouchAnalysis): void {
    this.adaptationHistory.push({
      timestamp: Date.now(),
      analysis,
      adaptiveSettings: { ...this.adaptiveSettings }
    });

    if (this.adaptationHistory.length > this.maxHistoryLength) {
      this.adaptationHistory.shift();
    }
  }

  private updateTouchMetrics(processingTime: number, analysis: TouchAnalysis): void {
    this.touchMetrics.totalTouches++;
    this.touchMetrics.averageProcessingTime =
      (this.touchMetrics.averageProcessingTime * 0.9) + (processingTime * 0.1);
    this.touchMetrics.averageJitter =
      (this.touchMetrics.averageJitter * 0.9) + (analysis.jitter * 0.1);
  }

  /**
   * Factory methods for default settings
   */
  private createDefaultSettings(overrides?: Partial<TouchSensitivitySettings>): TouchSensitivitySettings {
    return {
      deadzone: 5,
      sensitivity: 1.0,
      acceleration: 1.0,
      gestureThreshold: 20,
      multiTouchEnabled: true,
      hapticFeedback: true,
      ...overrides
    };
  }

  private createAdaptiveSettings(): AdaptiveSettings {
    return {
      sensitivityMultiplier: 1.0,
      deadzoneMultiplier: 1.0,
      accelerationMultiplier: 1.0,
      lastAdaptation: Date.now()
    };
  }

  private createInitialCalibration(): CalibrationData {
    return {
      centerPoint: { x: window.innerWidth / 2, y: window.innerHeight / 2 },
      deadzone: this.settings.deadzone,
      range: { x: window.innerWidth, y: window.innerHeight },
      timestamp: Date.now()
    };
  }

  private createInitialMetrics(): TouchMetrics {
    return {
      totalTouches: 0,
      averageProcessingTime: 0,
      averageJitter: 0,
      adaptationCount: 0
    };
  }

  private createUserProfile(): UserTouchProfile {
    return {
      handedness: 'unknown',
      avgTouchPressure: 0.5,
      avgTouchSize: 10,
      preferredSensitivity: 1.0,
      experienceLevel: 'intermediate'
    };
  }

  /**
   * Public API
   */
  getSettings(): TouchSensitivitySettings {
    // Apply adaptive multipliers to base settings
    return {
      ...this.settings,
      deadzone: this.settings.deadzone * this.adaptiveSettings.deadzoneMultiplier,
      sensitivity: this.settings.sensitivity * this.adaptiveSettings.sensitivityMultiplier,
      acceleration: this.settings.acceleration * this.adaptiveSettings.accelerationMultiplier
    };
  }

  updateSettings(newSettings: Partial<TouchSensitivitySettings>): void {
    this.settings = { ...this.settings, ...newSettings };
  }

  getMetrics(): TouchMetrics {
    return { ...this.touchMetrics };
  }

  setAdaptiveMode(enabled: boolean): void {
    this.adaptiveMode = enabled;
  }

  resetAdaptiveSettings(): void {
    this.adaptiveSettings = this.createAdaptiveSettings();
    this.touchPatterns.clear();
    this.adaptationHistory = [];
  }

  calibrate(centerPoint?: Vector2): void {
    this.calibrationData = {
      centerPoint: centerPoint || { x: window.innerWidth / 2, y: window.innerHeight / 2 },
      deadzone: this.settings.deadzone,
      range: { x: window.innerWidth, y: window.innerHeight },
      timestamp: Date.now()
    };
  }

  dispose(): void {
    this.saveAdaptationData();
    this.recentTouches = [];
    this.touchPatterns.clear();
    this.adaptationHistory = [];
  }
}

// Type definitions
interface TouchAnalysis {
  touchId: number;
  timestamp: number;
  pressure: number;
  radius: number;
  velocity: Vector2;
  acceleration: Vector2;
  jitter: number;
  confidence: number;
  deviceSpecific: DeviceSpecificAnalysis;
}

interface DeviceSpecificAnalysis {
  edgeProximity: number;
  orientationAdjustment: number;
  densityCompensation: number;
}

interface AdaptiveSettings {
  sensitivityMultiplier: number;
  deadzoneMultiplier: number;
  accelerationMultiplier: number;
  lastAdaptation: number;
}

interface CalibrationData {
  centerPoint: Vector2;
  deadzone: number;
  range: Vector2;
  timestamp: number;
}

interface TouchMetrics {
  totalTouches: number;
  averageProcessingTime: number;
  averageJitter: number;
  adaptationCount: number;
}

interface UserTouchProfile {
  handedness: 'left' | 'right' | 'ambidextrous' | 'unknown';
  avgTouchPressure: number;
  avgTouchSize: number;
  preferredSensitivity: number;
  experienceLevel: 'beginner' | 'intermediate' | 'advanced';
}

interface DeviceProfile {
  deviceType: string;
  pixelDensity: number;
  touchCapabilities: TouchCapabilities;
  calibrationAdjustment: {
    scaleX: number;
    scaleY: number;
    offsetX: number;
    offsetY: number;
    pressureScale: number;
  };
}

interface TouchCapabilities {
  multiTouch: boolean;
  pressure: boolean;
  radius: boolean;
  force: boolean;
}

interface TouchPattern {
  key: string;
  occurrences: number;
  avgVelocity: Vector2;
  avgJitter: number;
  successRate: number;
}

interface AdaptationRecord {
  timestamp: number;
  analysis: TouchAnalysis;
  adaptiveSettings: AdaptiveSettings;
}