import { DeviceProfiler } from '../adaptive/DeviceProfiler';
import { DeviceTier, HardwareProfile, GPUCapabilities, MemoryProfile, FeatureMatrix } from '../adaptive/types';

describe('DeviceProfiler', () => {
  let profiler: DeviceProfiler;

  beforeEach(() => {
    profiler = new DeviceProfiler();
  });

  describe('Hardware Detection', () => {
    it('should detect basic hardware profile', async () => {
      const profile = await profiler.detectHardware();

      expect(profile).toBeDefined();
      expect(profile.deviceModel).toBeTruthy();
      expect(profile.cpuCores).toBeGreaterThan(0);
      expect(profile.memoryGB).toBeGreaterThan(0);
      expect(profile.screenResolution).toBeDefined();
      expect(profile.refreshRate).toBeGreaterThan(0);
    });

    it('should classify device into appropriate tier', async () => {
      const tier = await profiler.classifyDevice();

      expect(Object.values(DeviceTier)).toContain(tier);
    });

    it('should handle low-end device classification', async () => {
      // Mock low-end device
      jest.spyOn(profiler as any, 'getDeviceSpecs').mockResolvedValue({
        cpuScore: 200,
        gpuScore: 150,
        memoryGB: 2,
        screenDensity: 1
      });

      const tier = await profiler.classifyDevice();
      expect(tier).toBe(DeviceTier.LOW_END);
    });

    it('should handle flagship device classification', async () => {
      // Mock flagship device
      jest.spyOn(profiler as any, 'getDeviceSpecs').mockResolvedValue({
        cpuScore: 950,
        gpuScore: 920,
        memoryGB: 12,
        screenDensity: 3
      });

      const tier = await profiler.classifyDevice();
      expect(tier).toBe(DeviceTier.FLAGSHIP);
    });
  });

  describe('Performance Baseline', () => {
    it('should measure performance baseline', async () => {
      const baseline = await profiler.measurePerformance();

      expect(baseline.renderScore).toBeGreaterThan(0);
      expect(baseline.cpuScore).toBeGreaterThan(0);
      expect(baseline.memoryScore).toBeGreaterThan(0);
      expect(baseline.overallScore).toBeGreaterThan(0);
    });

    it('should run performance benchmark consistently', async () => {
      const baseline1 = await profiler.measurePerformance();
      const baseline2 = await profiler.measurePerformance();

      // Results should be consistent within 10%
      const variance = Math.abs(baseline1.overallScore - baseline2.overallScore) / baseline1.overallScore;
      expect(variance).toBeLessThan(0.1);
    });
  });

  describe('GPU Capabilities', () => {
    it('should assess GPU capabilities', async () => {
      const capabilities = await profiler.assessGPUCapabilities();

      expect(capabilities.maxTextureSize).toBeGreaterThan(0);
      expect(capabilities.maxRenderTargets).toBeGreaterThan(0);
      expect(capabilities.supportsInstancing).toBeDefined();
      expect(capabilities.supportsPBR).toBeDefined();
      expect(capabilities.maxAnisotropy).toBeGreaterThan(0);
    });

    it('should detect WebGL/WebGPU support', async () => {
      const capabilities = await profiler.assessGPUCapabilities();

      expect(capabilities.webGLVersion).toMatch(/^(1|2)$/);
      expect(capabilities.webGPUSupported).toBeDefined();
    });
  });

  describe('Memory Assessment', () => {
    it('should measure memory bandwidth', async () => {
      const memoryProfile = await profiler.measureMemoryBandwidth();

      expect(memoryProfile.totalRAM).toBeGreaterThan(0);
      expect(memoryProfile.availableRAM).toBeGreaterThan(0);
      expect(memoryProfile.bandwidth).toBeGreaterThan(0);
      expect(memoryProfile.latency).toBeGreaterThan(0);
    });

    it('should track memory usage over time', async () => {
      const initialMemory = await profiler.measureMemoryBandwidth();

      // Simulate memory allocation
      const largeArray = new Array(1000000).fill(0);

      const afterAllocation = await profiler.measureMemoryBandwidth();

      expect(afterAllocation.availableRAM).toBeLessThanOrEqual(initialMemory.availableRAM);

      // Cleanup
      largeArray.length = 0;
    });
  });

  describe('Feature Detection', () => {
    it('should detect supported features', async () => {
      const features = await profiler.detectFeatureSupport();

      expect(features.webGL).toBeDefined();
      expect(features.webGPU).toBeDefined();
      expect(features.webAssembly).toBeDefined();
      expect(features.offscreenCanvas).toBeDefined();
      expect(features.sharedArrayBuffer).toBeDefined();
    });

    it('should identify mobile-specific features', async () => {
      const features = await profiler.detectFeatureSupport();

      if (profiler.isMobile()) {
        expect(features.deviceOrientation).toBe(true);
        expect(features.touchEvents).toBe(true);
        expect(features.accelerometer).toBeDefined();
      }
    });
  });

  describe('Error Handling', () => {
    it('should handle GPU context loss gracefully', async () => {
      // Mock GPU context loss
      jest.spyOn(profiler as any, 'createGLContext').mockReturnValue(null);

      const capabilities = await profiler.assessGPUCapabilities();

      expect(capabilities.maxTextureSize).toBe(1024); // Fallback value
      expect(capabilities.webGLVersion).toBe('1'); // Fallback value
    });

    it('should provide fallback values when detection fails', async () => {
      // Mock detection failure
      jest.spyOn(navigator, 'hardwareConcurrency', 'get').mockReturnValue(undefined);

      const profile = await profiler.detectHardware();

      expect(profile.cpuCores).toBe(4); // Fallback value
    });
  });
});