import { QualityLevelManager } from '../adaptive/QualityLevelManager';
import { QualityLevel, QualitySettings, DeviceTier } from '../adaptive/types';

describe('QualityLevelManager', () => {
  let qualityManager: QualityLevelManager;

  beforeEach(() => {
    qualityManager = new QualityLevelManager();
  });

  describe('Initialization', () => {
    it('should initialize with default quality settings', () => {
      expect(qualityManager.getCurrentLevel()).toBe(QualityLevel.MEDIUM);
      expect(qualityManager.getCurrentSettings()).toBeDefined();
    });

    it('should initialize with device-appropriate quality', async () => {
      await qualityManager.initializeForDevice(DeviceTier.HIGH_END);
      expect(qualityManager.getCurrentLevel()).toBe(QualityLevel.HIGH);

      await qualityManager.initializeForDevice(DeviceTier.LOW_END);
      expect(qualityManager.getCurrentLevel()).toBe(QualityLevel.LOW);
    });

    it('should handle flagship device initialization', async () => {
      await qualityManager.initializeForDevice(DeviceTier.FLAGSHIP);
      expect(qualityManager.getCurrentLevel()).toBe(QualityLevel.ULTRA);

      const settings = qualityManager.getCurrentSettings();
      expect(settings.renderScale).toBe(1.0);
      expect(settings.antiAliasing).toBe(true);
      expect(settings.postProcessing).toBe(true);
    });
  });

  describe('Quality Level Management', () => {
    it('should set quality level correctly', () => {
      qualityManager.setQualityLevel(QualityLevel.HIGH);
      expect(qualityManager.getCurrentLevel()).toBe(QualityLevel.HIGH);

      const settings = qualityManager.getCurrentSettings();
      expect(settings.level).toBe(QualityLevel.HIGH);
      expect(settings.renderScale).toBeGreaterThan(0.8);
    });

    it('should generate appropriate settings for each quality level', () => {
      const levels = [QualityLevel.POTATO, QualityLevel.LOW, QualityLevel.MEDIUM, QualityLevel.HIGH, QualityLevel.ULTRA];

      levels.forEach(level => {
        qualityManager.setQualityLevel(level);
        const settings = qualityManager.getCurrentSettings();

        expect(settings.level).toBe(level);
        expect(settings.renderScale).toBeGreaterThan(0);
        expect(settings.renderScale).toBeLessThanOrEqual(1);
        expect(settings.lodBias).toBeGreaterThanOrEqual(0);
      });
    });

    it('should scale render resolution based on quality', () => {
      qualityManager.setQualityLevel(QualityLevel.POTATO);
      expect(qualityManager.getCurrentSettings().renderScale).toBeLessThan(0.7);

      qualityManager.setQualityLevel(QualityLevel.ULTRA);
      expect(qualityManager.getCurrentSettings().renderScale).toBe(1.0);
    });
  });

  describe('Level of Detail (LOD) Management', () => {
    it('should manage LOD distances correctly', () => {
      qualityManager.setQualityLevel(QualityLevel.LOW);
      const lowLOD = qualityManager.getLODDistances();

      qualityManager.setQualityLevel(QualityLevel.HIGH);
      const highLOD = qualityManager.getLODDistances();

      // Higher quality should have longer LOD distances
      expect(highLOD.far).toBeGreaterThan(lowLOD.far);
      expect(highLOD.medium).toBeGreaterThan(lowLOD.medium);
    });

    it('should provide appropriate LOD bias values', () => {
      qualityManager.setQualityLevel(QualityLevel.POTATO);
      expect(qualityManager.getCurrentSettings().lodBias).toBeGreaterThan(1);

      qualityManager.setQualityLevel(QualityLevel.ULTRA);
      expect(qualityManager.getCurrentSettings().lodBias).toBeLessThanOrEqual(1);
    });

    it('should update LOD for game objects', () => {
      const mockObjects = [
        { position: { x: 0, y: 0, z: 0 }, setLODLevel: jest.fn() },
        { position: { x: 100, y: 0, z: 0 }, setLODLevel: jest.fn() },
        { position: { x: 500, y: 0, z: 0 }, setLODLevel: jest.fn() }
      ];

      const cameraPosition = { x: 0, y: 0, z: 0 };

      qualityManager.updateLOD(mockObjects as any, cameraPosition);

      // Verify LOD levels were set based on distance
      expect(mockObjects[0].setLODLevel).toHaveBeenCalledWith(0); // Closest - highest detail
      expect(mockObjects[2].setLODLevel).toHaveBeenCalledWith(2); // Farthest - lowest detail
    });
  });

  describe('Effect Scaling', () => {
    it('should scale particle effects based on quality', () => {
      qualityManager.setQualityLevel(QualityLevel.POTATO);
      expect(qualityManager.getCurrentSettings().particleDensity).toBeLessThan(0.3);

      qualityManager.setQualityLevel(QualityLevel.ULTRA);
      expect(qualityManager.getCurrentSettings().particleDensity).toBe(1.0);
    });

    it('should adjust post-processing based on quality', () => {
      qualityManager.setQualityLevel(QualityLevel.LOW);
      expect(qualityManager.getCurrentSettings().postProcessing).toBe(false);

      qualityManager.setQualityLevel(QualityLevel.HIGH);
      expect(qualityManager.getCurrentSettings().postProcessing).toBe(true);
    });

    it('should handle shadow quality appropriately', () => {
      const levels = [QualityLevel.POTATO, QualityLevel.LOW, QualityLevel.MEDIUM, QualityLevel.HIGH, QualityLevel.ULTRA];
      let lastShadowQuality = -1;

      levels.forEach(level => {
        qualityManager.setQualityLevel(level);
        const shadowQuality = qualityManager.getCurrentSettings().shadowQuality;

        expect(shadowQuality).toBeGreaterThanOrEqual(0);
        expect(shadowQuality).toBeGreaterThanOrEqual(lastShadowQuality);
        lastShadowQuality = shadowQuality;
      });
    });
  });

  describe('Resolution Scaling', () => {
    it('should set render scale correctly', () => {
      qualityManager.setRenderScale(0.8);
      expect(qualityManager.getCurrentSettings().renderScale).toBe(0.8);
    });

    it('should clamp render scale to valid range', () => {
      qualityManager.setRenderScale(2.0);
      expect(qualityManager.getCurrentSettings().renderScale).toBeLessThanOrEqual(1.0);

      qualityManager.setRenderScale(-0.5);
      expect(qualityManager.getCurrentSettings().renderScale).toBeGreaterThan(0);
    });

    it('should calculate effective resolution correctly', () => {
      const baseResolution = { width: 1920, height: 1080 };

      qualityManager.setRenderScale(0.8);
      const effectiveRes = qualityManager.calculateEffectiveResolution(baseResolution);

      expect(effectiveRes.width).toBe(Math.floor(1920 * 0.8));
      expect(effectiveRes.height).toBe(Math.floor(1080 * 0.8));
    });
  });

  describe('Dynamic Adjustment', () => {
    it('should adjust quality up when performance allows', () => {
      qualityManager.setQualityLevel(QualityLevel.MEDIUM);

      const goodMetrics = {
        frameTime: 12, // 83 FPS
        cpuTime: 8,
        gpuTime: 10,
        memoryUsage: 0.5,
        thermalState: 'normal' as const,
        batteryLevel: 0.8,
        fps: 83,
        frameDrops: 0,
        gcCollections: 0,
        timestamp: Date.now()
      };

      const newLevel = qualityManager.recommendQualityAdjustment(goodMetrics);
      expect(newLevel).toBeGreaterThan(QualityLevel.MEDIUM);
    });

    it('should adjust quality down when performance is poor', () => {
      qualityManager.setQualityLevel(QualityLevel.HIGH);

      const poorMetrics = {
        frameTime: 25, // 40 FPS
        cpuTime: 20,
        gpuTime: 22,
        memoryUsage: 0.9,
        thermalState: 'hot' as const,
        batteryLevel: 0.2,
        fps: 40,
        frameDrops: 10,
        gcCollections: 5,
        timestamp: Date.now()
      };

      const newLevel = qualityManager.recommendQualityAdjustment(poorMetrics);
      expect(newLevel).toBeLessThan(QualityLevel.HIGH);
    });

    it('should not recommend changes too frequently', () => {
      const metrics = {
        frameTime: 20,
        cpuTime: 15,
        gpuTime: 18,
        memoryUsage: 0.7,
        thermalState: 'warm' as const,
        batteryLevel: 0.5,
        fps: 50,
        frameDrops: 2,
        gcCollections: 1,
        timestamp: Date.now()
      };

      const level1 = qualityManager.recommendQualityAdjustment(metrics);
      const level2 = qualityManager.recommendQualityAdjustment(metrics);

      // Second call should return current level (no change)
      expect(level2).toBe(qualityManager.getCurrentLevel());
    });
  });

  describe('Texture Quality', () => {
    it('should set appropriate texture quality for each level', () => {
      const levels = [QualityLevel.POTATO, QualityLevel.LOW, QualityLevel.MEDIUM, QualityLevel.HIGH, QualityLevel.ULTRA];

      levels.forEach(level => {
        qualityManager.setQualityLevel(level);
        const textureQuality = qualityManager.getCurrentSettings().textureQuality;

        expect(textureQuality).toBeGreaterThanOrEqual(0);
        expect(textureQuality).toBeLessThanOrEqual(1);
      });
    });

    it('should calculate texture resolution based on quality', () => {
      qualityManager.setQualityLevel(QualityLevel.POTATO);
      const lowTexRes = qualityManager.getTextureResolutionMultiplier();

      qualityManager.setQualityLevel(QualityLevel.ULTRA);
      const highTexRes = qualityManager.getTextureResolutionMultiplier();

      expect(highTexRes).toBeGreaterThan(lowTexRes);
    });
  });

  describe('Anti-aliasing', () => {
    it('should enable anti-aliasing only for higher quality levels', () => {
      qualityManager.setQualityLevel(QualityLevel.POTATO);
      expect(qualityManager.getCurrentSettings().antiAliasing).toBe(false);

      qualityManager.setQualityLevel(QualityLevel.LOW);
      expect(qualityManager.getCurrentSettings().antiAliasing).toBe(false);

      qualityManager.setQualityLevel(QualityLevel.HIGH);
      expect(qualityManager.getCurrentSettings().antiAliasing).toBe(true);
    });
  });

  describe('Settings Validation', () => {
    it('should validate quality settings', () => {
      const validSettings: QualitySettings = {
        level: QualityLevel.MEDIUM,
        renderScale: 0.8,
        lodBias: 1.2,
        shadowQuality: 2,
        effectsScale: 0.7,
        particleDensity: 0.6,
        textureQuality: 0.8,
        antiAliasing: false,
        postProcessing: true
      };

      expect(qualityManager.validateSettings(validSettings)).toBe(true);
    });

    it('should reject invalid settings', () => {
      const invalidSettings: QualitySettings = {
        level: QualityLevel.MEDIUM,
        renderScale: -0.5, // Invalid
        lodBias: 1.2,
        shadowQuality: 2,
        effectsScale: 0.7,
        particleDensity: 0.6,
        textureQuality: 0.8,
        antiAliasing: false,
        postProcessing: true
      };

      expect(qualityManager.validateSettings(invalidSettings)).toBe(false);
    });
  });

  describe('Performance Impact', () => {
    it('should estimate performance impact of quality changes', () => {
      const currentLevel = QualityLevel.MEDIUM;
      qualityManager.setQualityLevel(currentLevel);

      const impactUp = qualityManager.estimatePerformanceImpact(QualityLevel.HIGH);
      const impactDown = qualityManager.estimatePerformanceImpact(QualityLevel.LOW);

      expect(impactUp).toBeGreaterThan(0); // Higher quality = more performance cost
      expect(impactDown).toBeLessThan(0); // Lower quality = less performance cost
    });
  });
});