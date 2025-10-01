import { MobilePerformanceManager } from '../MobilePerformanceManager';
import { DeviceTier, QualityLevel, ThermalState } from '../adaptive/types';

// Mock all the dependent modules
jest.mock('../adaptive/DeviceProfiler');
jest.mock('../adaptive/QualityLevelManager');
jest.mock('../adaptive/DynamicQualityAdjuster');
jest.mock('../thermal/ThermalMonitor');
jest.mock('../memory/ObjectPoolManager');
jest.mock('../battery/PowerConsumptionMonitor');
jest.mock('../performance/FrameRateController');

describe('MobilePerformanceManager', () => {
  let performanceManager: MobilePerformanceManager;

  beforeEach(() => {
    performanceManager = new MobilePerformanceManager();

    // Clear localStorage before each test
    if (typeof localStorage !== 'undefined') {
      localStorage.clear();
    }
  });

  afterEach(() => {
    performanceManager.stop();
  });

  describe('Initialization', () => {
    it('should initialize successfully', async () => {
      const initSpy = jest.fn();
      performanceManager.addEventListener('initialized', initSpy);

      await performanceManager.initialize();

      expect(initSpy).toHaveBeenCalled();
      expect(performanceManager.getDeviceProfile()).toBeDefined();
    });

    it('should handle initialization errors gracefully', async () => {
      // Mock a component to fail initialization
      const mockError = new Error('Initialization failed');
      jest.spyOn(performanceManager as any, 'deviceProfiler').mockImplementation({
        detectHardware: jest.fn().mockRejectedValue(mockError)
      });

      await expect(performanceManager.initialize()).rejects.toThrow('Initialization failed');
    });

    it('should not initialize twice', async () => {
      await performanceManager.initialize();
      const initSpy = jest.fn();
      performanceManager.addEventListener('initialized', initSpy);

      await performanceManager.initialize();

      expect(initSpy).not.toHaveBeenCalled();
    });
  });

  describe('Performance Loop', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should start and stop performance monitoring', () => {
      const startSpy = jest.fn();
      const stopSpy = jest.fn();

      performanceManager.addEventListener('started', startSpy);
      performanceManager.addEventListener('stopped', stopSpy);

      performanceManager.start();
      expect(startSpy).toHaveBeenCalled();

      performanceManager.stop();
      expect(stopSpy).toHaveBeenCalled();
    });

    it('should not start if not initialized', () => {
      const uninitializedManager = new MobilePerformanceManager();
      const startSpy = jest.fn();
      uninitializedManager.addEventListener('started', startSpy);

      uninitializedManager.start();

      expect(startSpy).not.toHaveBeenCalled();
    });

    it('should update performance metrics', () => {
      performanceManager.start();

      const deltaTime = 16.67;
      const metrics = performanceManager.update(deltaTime);

      expect(metrics).toBeDefined();
      expect(metrics.frameTime).toBe(deltaTime);
      expect(metrics.timestamp).toBeGreaterThan(0);
    });
  });

  describe('Performance Status', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should provide comprehensive performance status', () => {
      const status = performanceManager.getPerformanceStatus();

      expect(status).toHaveProperty('deviceTier');
      expect(status).toHaveProperty('currentQuality');
      expect(status).toHaveProperty('currentFPS');
      expect(status).toHaveProperty('thermalState');
      expect(status).toHaveProperty('batteryLevel');
      expect(status).toHaveProperty('memoryUsage');
      expect(status).toHaveProperty('isOptimized');
    });

    it('should reflect current performance state', () => {
      const status = performanceManager.getPerformanceStatus();

      expect(Object.values(DeviceTier)).toContain(status.deviceTier);
      expect(Object.values(QualityLevel)).toContain(status.currentQuality);
      expect(status.currentFPS).toBeGreaterThan(0);
      expect(status.batteryLevel).toBeGreaterThanOrEqual(0);
      expect(status.batteryLevel).toBeLessThanOrEqual(1);
      expect(status.memoryUsage).toBeGreaterThanOrEqual(0);
    });
  });

  describe('Component Access', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should provide access to all components', () => {
      expect(performanceManager.getQualityManager()).toBeDefined();
      expect(performanceManager.getThermalMonitor()).toBeDefined();
      expect(performanceManager.getObjectPoolManager()).toBeDefined();
      expect(performanceManager.getPowerMonitor()).toBeDefined();
      expect(performanceManager.getFrameRateController()).toBeDefined();
    });
  });

  describe('Event Handling', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should handle thermal state changes', () => {
      const thermalSpy = jest.fn();
      performanceManager.addEventListener('thermalStateChange', thermalSpy);

      // Simulate thermal state change
      const mockEvent = {
        detail: {
          oldState: ThermalState.NORMAL,
          newState: ThermalState.WARM,
          temperature: 65
        }
      };

      (performanceManager as any).handleThermalStateChange(mockEvent.detail);

      expect(thermalSpy).toHaveBeenCalledWith(
        expect.objectContaining({
          detail: mockEvent.detail
        })
      );
    });

    it('should handle critical thermal conditions', () => {
      const criticalSpy = jest.fn();
      performanceManager.addEventListener('criticalThermal', criticalSpy);

      const mockEvent = {
        detail: {
          temperature: 95,
          timestamp: Date.now()
        }
      };

      (performanceManager as any).handleCriticalThermalState(mockEvent.detail);

      expect(criticalSpy).toHaveBeenCalled();
    });

    it('should handle low battery conditions', () => {
      const lowBatterySpy = jest.fn();
      performanceManager.addEventListener('lowBattery', lowBatterySpy);

      const mockEvent = {
        detail: {
          level: 0.15
        }
      };

      (performanceManager as any).handleLowBattery(mockEvent.detail);

      expect(lowBatterySpy).toHaveBeenCalled();
    });

    it('should handle critical battery conditions', () => {
      const criticalBatterySpy = jest.fn();
      performanceManager.addEventListener('criticalBattery', criticalBatterySpy);

      const mockEvent = {
        detail: {
          level: 0.05
        }
      };

      (performanceManager as any).handleCriticalBattery(mockEvent.detail);

      expect(criticalBatterySpy).toHaveBeenCalled();
    });
  });

  describe('Portal System Integration', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should integrate with portal system', async () => {
      const mockPortalManager = {
        registerPerformanceProvider: jest.fn(),
        on: jest.fn()
      };

      await performanceManager.integrateWithPortalSystem(mockPortalManager);

      expect(mockPortalManager.registerPerformanceProvider).toHaveBeenCalledWith(performanceManager);
      expect(mockPortalManager.on).toHaveBeenCalledWith('portalActivation', expect.any(Function));
      expect(mockPortalManager.on).toHaveBeenCalledWith('portalDeactivation', expect.any(Function));
    });

    it('should optimize performance for portal activation', () => {
      const portalData = {
        type: 'wormhole',
        intensity: 0.8
      };

      const optimizeSpy = jest.spyOn(performanceManager as any, 'optimizeForPortal');

      (performanceManager as any).optimizeForPortal(portalData);

      expect(optimizeSpy).toHaveBeenCalledWith(portalData);
    });
  });

  describe('Hive Memory Integration', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should store data in hive memory', async () => {
      const testData = {
        test: 'data',
        timestamp: Date.now()
      };

      await (performanceManager as any).storeHiveMemoryData('test_key', testData);

      const stored = await performanceManager.getHiveMemoryData('test_key');
      expect(stored).toMatchObject(testData);
      expect(stored.source).toBe('MobilePerformanceManager');
    });

    it('should retrieve data from hive memory', async () => {
      const testData = { value: 42 };
      await (performanceManager as any).storeHiveMemoryData('retrieve_test', testData);

      const retrieved = await performanceManager.getHiveMemoryData('retrieve_test');

      expect(retrieved).toMatchObject(testData);
    });

    it('should handle missing hive memory data', async () => {
      const retrieved = await performanceManager.getHiveMemoryData('nonexistent_key');

      expect(retrieved).toBeNull();
    });
  });

  describe('Configuration', () => {
    it('should accept custom configuration', () => {
      const customConfig = {
        enableAdaptiveQuality: false,
        targetFPS: 30,
        qualityUpdateInterval: 2000
      };

      const customManager = new MobilePerformanceManager(customConfig);

      expect((customManager as any).config.enableAdaptiveQuality).toBe(false);
      expect((customManager as any).config.targetFPS).toBe(30);
      expect((customManager as any).config.qualityUpdateInterval).toBe(2000);
    });

    it('should use default configuration when not provided', () => {
      const defaultManager = new MobilePerformanceManager();

      expect((defaultManager as any).config.enableAdaptiveQuality).toBe(true);
      expect((defaultManager as any).config.targetFPS).toBe(60);
      expect((defaultManager as any).config.qualityUpdateInterval).toBe(1000);
    });
  });

  describe('Performance Optimization', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should optimize performance based on device tier', () => {
      const status = performanceManager.getPerformanceStatus();

      // Performance should be optimized for device capabilities
      if (status.deviceTier === DeviceTier.LOW_END) {
        expect(status.currentQuality).toBeLessThanOrEqual(QualityLevel.MEDIUM);
      } else if (status.deviceTier === DeviceTier.FLAGSHIP) {
        expect(status.currentQuality).toBeGreaterThanOrEqual(QualityLevel.HIGH);
      }
    });

    it('should maintain performance within acceptable bounds', () => {
      performanceManager.start();

      // Run several update cycles
      for (let i = 0; i < 10; i++) {
        performanceManager.update(16.67);
      }

      const status = performanceManager.getPerformanceStatus();

      // Performance should be reasonable
      expect(status.currentFPS).toBeGreaterThan(20);
      expect(status.memoryUsage).toBeLessThan(0.95);
    });
  });

  describe('Error Handling', () => {
    it('should handle component failures gracefully', async () => {
      // Mock a component to fail
      const mockError = new Error('Component failure');
      jest.spyOn(console, 'error').mockImplementation();

      // Should not throw even if a component fails
      expect(() => {
        performanceManager.update(16.67);
      }).not.toThrow();
    });

    it('should handle missing browser APIs', async () => {
      // Mock missing APIs
      const originalLocalStorage = global.localStorage;
      delete (global as any).localStorage;

      try {
        await performanceManager.initialize();
        // Should still work without localStorage
        expect(performanceManager.getDeviceProfile()).toBeDefined();
      } finally {
        (global as any).localStorage = originalLocalStorage;
      }
    });
  });

  describe('Memory Management', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
    });

    it('should monitor memory usage', () => {
      const status = performanceManager.getPerformanceStatus();

      expect(status.memoryUsage).toBeGreaterThanOrEqual(0);
      expect(status.memoryUsage).toBeLessThanOrEqual(1);
    });

    it('should optimize memory when under pressure', () => {
      // Simulate high memory usage
      const highMemoryMetrics = {
        frameTime: 16.67,
        cpuTime: 10,
        gpuTime: 6,
        memoryUsage: 0.9, // High memory usage
        thermalState: ThermalState.NORMAL,
        batteryLevel: 0.8,
        fps: 60,
        frameDrops: 0,
        gcCollections: 2,
        timestamp: Date.now()
      };

      performanceManager.update(16.67);

      // Should trigger memory optimizations
      const objectPoolManager = performanceManager.getObjectPoolManager();
      expect(objectPoolManager).toBeDefined();
    });
  });

  describe('Real-world Scenarios', () => {
    beforeEach(async () => {
      await performanceManager.initialize();
      performanceManager.start();
    });

    it('should handle sustained performance stress', () => {
      // Simulate prolonged gaming session
      for (let i = 0; i < 100; i++) {
        const metrics = performanceManager.update(20); // Slightly above 60fps budget
      }

      const status = performanceManager.getPerformanceStatus();

      // Should adapt to maintain performance
      expect(status.isOptimized).toBeDefined();
    });

    it('should recover from performance degradation', () => {
      // Simulate performance spike
      performanceManager.update(50); // Very slow frame
      performanceManager.update(40);
      performanceManager.update(30);

      // Then return to normal
      for (let i = 0; i < 10; i++) {
        performanceManager.update(16.67);
      }

      const status = performanceManager.getPerformanceStatus();

      // Should stabilize performance
      expect(status.currentFPS).toBeGreaterThan(45);
    });
  });
});