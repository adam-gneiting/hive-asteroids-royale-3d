import { ThermalMonitor } from '../thermal/ThermalMonitor';
import { ThermalState, ThrottlingLevel, ThermalData } from '../adaptive/types';

describe('ThermalMonitor', () => {
  let thermalMonitor: ThermalMonitor;

  beforeEach(() => {
    thermalMonitor = new ThermalMonitor();
  });

  afterEach(() => {
    thermalMonitor.stop();
  });

  describe('Initialization', () => {
    it('should initialize with normal thermal state', () => {
      expect(thermalMonitor.getCurrentState()).toBe(ThermalState.NORMAL);
      expect(thermalMonitor.getThrottlingLevel()).toBe(ThrottlingLevel.NONE);
    });

    it('should start monitoring when started', async () => {
      await thermalMonitor.start();
      expect(thermalMonitor.isMonitoring()).toBe(true);
    });

    it('should stop monitoring when stopped', async () => {
      await thermalMonitor.start();
      thermalMonitor.stop();
      expect(thermalMonitor.isMonitoring()).toBe(false);
    });
  });

  describe('Temperature Tracking', () => {
    it('should track temperature changes over time', async () => {
      await thermalMonitor.start();

      // Simulate temperature increase
      (thermalMonitor as any).simulateTemperatureChange(45);

      const data = thermalMonitor.getThermalData();
      expect(data.temperature).toBeGreaterThan(0);
      expect(data.timestamp).toBeLessThanOrEqual(Date.now());
    });

    it('should detect thermal state transitions', async () => {
      await thermalMonitor.start();

      // Simulate overheating
      (thermalMonitor as any).simulateTemperatureChange(85);

      const state = thermalMonitor.getCurrentState();
      expect([ThermalState.HOT, ThermalState.CRITICAL]).toContain(state);
    });

    it('should maintain temperature history', async () => {
      await thermalMonitor.start();

      // Generate temperature readings
      for (let i = 0; i < 5; i++) {
        (thermalMonitor as any).simulateTemperatureChange(30 + i * 10);
        await new Promise(resolve => setTimeout(resolve, 100));
      }

      const history = thermalMonitor.getTemperatureHistory();
      expect(history.length).toBeGreaterThan(0);
      expect(history[history.length - 1].temperature).toBeGreaterThan(history[0].temperature);
    });
  });

  describe('Thermal State Management', () => {
    it('should classify thermal states correctly', () => {
      const testCases = [
        { temp: 25, expected: ThermalState.NORMAL },
        { temp: 45, expected: ThermalState.NORMAL },
        { temp: 65, expected: ThermalState.WARM },
        { temp: 80, expected: ThermalState.HOT },
        { temp: 95, expected: ThermalState.CRITICAL }
      ];

      testCases.forEach(({ temp, expected }) => {
        const state = (thermalMonitor as any).classifyThermalState(temp);
        expect(state).toBe(expected);
      });
    });

    it('should handle thermal state transitions with hysteresis', async () => {
      await thermalMonitor.start();

      // Heat up
      (thermalMonitor as any).simulateTemperatureChange(75);
      expect(thermalMonitor.getCurrentState()).toBe(ThermalState.HOT);

      // Cool down slightly - should stay hot due to hysteresis
      (thermalMonitor as any).simulateTemperatureChange(70);
      expect(thermalMonitor.getCurrentState()).toBe(ThermalState.HOT);

      // Cool down more - should transition to warm
      (thermalMonitor as any).simulateTemperatureChange(60);
      expect(thermalMonitor.getCurrentState()).toBe(ThermalState.WARM);
    });

    it('should track time in each thermal state', async () => {
      await thermalMonitor.start();

      (thermalMonitor as any).simulateTemperatureChange(75);
      await new Promise(resolve => setTimeout(resolve, 200));

      const data = thermalMonitor.getThermalData();
      expect(data.timeInState).toBeGreaterThan(0);
    });
  });

  describe('Throttling Control', () => {
    it('should determine throttling levels based on thermal state', () => {
      const testCases = [
        { state: ThermalState.NORMAL, expectedMin: ThrottlingLevel.NONE },
        { state: ThermalState.WARM, expectedMin: ThrottlingLevel.LIGHT },
        { state: ThermalState.HOT, expectedMin: ThrottlingLevel.MODERATE },
        { state: ThermalState.CRITICAL, expectedMin: ThrottlingLevel.HEAVY }
      ];

      testCases.forEach(({ state, expectedMin }) => {
        const level = (thermalMonitor as any).calculateThrottlingLevel(state, 80);
        expect(level).toBeGreaterThanOrEqual(expectedMin);
      });
    });

    it('should recommend throttling when temperature is high', async () => {
      await thermalMonitor.start();

      (thermalMonitor as any).simulateTemperatureChange(85);
      expect(thermalMonitor.shouldThrottle()).toBe(true);

      (thermalMonitor as any).simulateTemperatureChange(35);
      expect(thermalMonitor.shouldThrottle()).toBe(false);
    });

    it('should provide performance limits based on thermal state', () => {
      const limits = thermalMonitor.getPerformanceLimits();

      expect(limits.maxFPS).toBeGreaterThan(0);
      expect(limits.maxQualityLevel).toBeGreaterThanOrEqual(0);
      expect(limits.maxParticleCount).toBeGreaterThan(0);
    });
  });

  describe('Thermal Trend Prediction', () => {
    it('should predict thermal trends correctly', async () => {
      await thermalMonitor.start();

      // Simulate increasing temperature
      const temperatures = [30, 35, 40, 45, 50];
      for (const temp of temperatures) {
        (thermalMonitor as any).simulateTemperatureChange(temp);
        await new Promise(resolve => setTimeout(resolve, 50));
      }

      const trend = thermalMonitor.predictThermalTrend();
      expect(trend).toBe('rising');
    });

    it('should detect stable thermal conditions', async () => {
      await thermalMonitor.start();

      // Simulate stable temperature
      for (let i = 0; i < 5; i++) {
        (thermalMonitor as any).simulateTemperatureChange(40 + Math.random() * 2);
        await new Promise(resolve => setTimeout(resolve, 50));
      }

      const trend = thermalMonitor.predictThermalTrend();
      expect(trend).toBe('stable');
    });

    it('should detect falling thermal trends', async () => {
      await thermalMonitor.start();

      // Simulate decreasing temperature
      const temperatures = [60, 55, 50, 45, 40];
      for (const temp of temperatures) {
        (thermalMonitor as any).simulateTemperatureChange(temp);
        await new Promise(resolve => setTimeout(resolve, 50));
      }

      const trend = thermalMonitor.predictThermalTrend();
      expect(trend).toBe('falling');
    });
  });

  describe('Battery Integration', () => {
    it('should consider battery level in thermal decisions', () => {
      const lowBatteryLimits = thermalMonitor.getPerformanceLimits(0.15);
      const highBatteryLimits = thermalMonitor.getPerformanceLimits(0.85);

      expect(lowBatteryLimits.maxFPS).toBeLessThanOrEqual(highBatteryLimits.maxFPS);
    });

    it('should estimate battery impact of thermal state', () => {
      const impact = thermalMonitor.estimateBatteryImpact();

      expect(impact.powerConsumption).toBeGreaterThan(0);
      expect(impact.estimatedPlaytime).toBeGreaterThan(0);
    });
  });

  describe('Event Handling', () => {
    it('should emit events on thermal state changes', async () => {
      await thermalMonitor.start();

      const eventHandler = jest.fn();
      thermalMonitor.on('stateChange', eventHandler);

      // Trigger state change
      (thermalMonitor as any).simulateTemperatureChange(75);

      await new Promise(resolve => setTimeout(resolve, 100));
      expect(eventHandler).toHaveBeenCalled();
    });

    it('should emit events on critical thermal conditions', async () => {
      await thermalMonitor.start();

      const criticalHandler = jest.fn();
      thermalMonitor.on('critical', criticalHandler);

      // Trigger critical state
      (thermalMonitor as any).simulateTemperatureChange(95);

      await new Promise(resolve => setTimeout(resolve, 100));
      expect(criticalHandler).toHaveBeenCalled();
    });
  });

  describe('Platform Integration', () => {
    it('should handle iOS thermal state changes', () => {
      // Mock iOS thermal state
      Object.defineProperty(navigator, 'platform', {
        value: 'iPhone',
        configurable: true
      });

      const mockThermalState = 'serious';
      (thermalMonitor as any).handleiOSThermalStateChange(mockThermalState);

      expect(thermalMonitor.getCurrentState()).not.toBe(ThermalState.NORMAL);
    });

    it('should handle Android thermal throttling', () => {
      // Mock Android environment
      Object.defineProperty(navigator, 'userAgent', {
        value: 'Android',
        configurable: true
      });

      const mockThrottling = true;
      (thermalMonitor as any).handleAndroidThermalThrottling(mockThrottling);

      expect(thermalMonitor.shouldThrottle()).toBe(true);
    });
  });

  describe('Error Handling', () => {
    it('should handle sensor unavailability gracefully', async () => {
      // Mock sensor failure
      jest.spyOn(thermalMonitor as any, 'initializeSensors').mockRejectedValue(new Error('Sensor unavailable'));

      await thermalMonitor.start();

      // Should fallback to estimation
      expect(thermalMonitor.isMonitoring()).toBe(true);
      expect(thermalMonitor.getCurrentState()).toBe(ThermalState.NORMAL);
    });

    it('should provide fallback thermal readings', () => {
      const fallbackData = (thermalMonitor as any).getFallbackThermalData();

      expect(fallbackData.temperature).toBeGreaterThan(0);
      expect(fallbackData.state).toBe(ThermalState.NORMAL);
      expect(fallbackData.trend).toBe('stable');
    });
  });

  describe('Performance Impact', () => {
    it('should have minimal performance overhead', async () => {
      const startTime = performance.now();

      await thermalMonitor.start();

      // Simulate monitoring for a short period
      for (let i = 0; i < 10; i++) {
        (thermalMonitor as any).simulateTemperatureChange(40);
        await new Promise(resolve => setTimeout(resolve, 10));
      }

      const endTime = performance.now();
      const overhead = endTime - startTime;

      // Monitoring should be lightweight
      expect(overhead).toBeLessThan(100); // Less than 100ms for 10 readings
    });
  });

  describe('Configuration', () => {
    it('should allow thermal threshold customization', () => {
      const customThresholds = {
        warm: 55,
        hot: 75,
        critical: 90
      };

      thermalMonitor.setThermalThresholds(customThresholds);

      const thresholds = (thermalMonitor as any).getThermalThresholds();
      expect(thresholds.warm).toBe(55);
      expect(thresholds.hot).toBe(75);
      expect(thresholds.critical).toBe(90);
    });

    it('should validate thermal threshold values', () => {
      const invalidThresholds = {
        warm: 80, // Higher than hot
        hot: 70,
        critical: 90
      };

      expect(() => {
        thermalMonitor.setThermalThresholds(invalidThresholds);
      }).toThrow();
    });
  });
});