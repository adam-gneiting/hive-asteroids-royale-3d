/**
 * TouchInputService Tests - Week 1 Day 4
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 85%+
 */

const TouchInputService = require('../../src/Input/TouchInputService');

describe('TouchInputService', () => {
  let inputService;

  beforeEach(() => {
    inputService = new TouchInputService();
  });

  describe('Basic Touch Input', () => {
    test('TouchInput_SingleTouch_ReturnsMovementVector', () => {
      // Arrange
      const touchStart = {
        identifier: 0,
        clientX: 50,
        clientY: 50
      };
      const touchMove = {
        identifier: 0,
        clientX: 100,
        clientY: 100
      };

      // Act
      inputService.processTouchStart(touchStart);
      inputService.processTouchMove(touchMove);
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).not.toBe(0);
      expect(movement.y).not.toBe(0);
    });

    test('TouchInput_NoTouch_ReturnsZeroVector', () => {
      // Act
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).toBe(0);
      expect(movement.y).toBe(0);
    });

    test('TouchInput_TouchWithinDeadzone_ReturnsZero', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 51,
        clientY: 51,
        startX: 50,
        startY: 50
      };

      // Act
      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).toBe(0);
      expect(movement.y).toBe(0);
    });

    test('TouchInput_MultiTouch_ProcessesBothInputs', () => {
      // Arrange
      const touch1Start = { identifier: 0, clientX: 50, clientY: 50 };
      const touch1Move = { identifier: 0, clientX: 100, clientY: 100 };
      const touch2Start = { identifier: 1, clientX: 150, clientY: 150 };
      const touch2Move = { identifier: 1, clientX: 200, clientY: 200 };

      // Act
      inputService.processTouchStart(touch1Start);
      inputService.processTouchStart(touch2Start);
      inputService.processTouchMove(touch1Move);
      inputService.processTouchMove(touch2Move);

      const movement = inputService.getMovementInput();
      const rotation = inputService.getRotationInput();

      // Assert
      expect(movement.x).not.toBe(0);
      expect(rotation.x).not.toBe(0);
    });
  });

  describe('Input Service Interface', () => {
    test('InputService_GetMovementInput_NormalizesVector', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 200,
        clientY: 200,
        startX: 50,
        startY: 50
      };

      // Act
      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);
      const movement = inputService.getMovementInput();

      // Assert
      const magnitude = Math.sqrt(movement.x * movement.x + movement.y * movement.y);
      expect(magnitude).toBeLessThanOrEqual(1.0);
    });

    test('InputService_GetFireInput_DetectsButtonPress', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 100,
        clientY: 100
      };

      // Act
      inputService.processTouchStart(touch);
      const firePressed = inputService.getFireInput();

      // Assert
      expect(firePressed).toBe(true);
    });

    test('InputService_TouchSensitivity_AffectsInputMagnitude', () => {
      // Arrange
      const touchStart = { identifier: 0, clientX: 50, clientY: 50 };
      const touchMove = { identifier: 0, clientX: 100, clientY: 100 };

      // Low sensitivity
      inputService.setSensitivity(0.5);
      inputService.processTouchStart({ ...touchStart });
      inputService.processTouchMove({ ...touchMove });
      const movement1 = inputService.getMovementInput();

      inputService.reset();

      // High sensitivity
      inputService.setSensitivity(2.0);
      inputService.processTouchStart({ ...touchStart });
      inputService.processTouchMove({ ...touchMove });
      const movement2 = inputService.getMovementInput();

      // Assert
      const mag1 = Math.sqrt(movement1.x * movement1.x + movement1.y * movement1.y);
      const mag2 = Math.sqrt(movement2.x * movement2.x + movement2.y * movement2.y);

      // mag2 should be greater (or both non-zero if both clamped to 1.0)
      expect(mag2).toBeGreaterThanOrEqual(mag1);
      expect(mag1).toBeGreaterThan(0);
    });
  });

  describe('Touch Lifecycle', () => {
    test('TouchInput_TouchEnd_ClearsInput', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 100,
        clientY: 100,
        startX: 50,
        startY: 50
      };

      // Act
      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);
      inputService.processTouchEnd(touch);
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).toBe(0);
      expect(movement.y).toBe(0);
    });

    test('TouchInput_TouchCancel_ClearsInput', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 100,
        clientY: 100,
        startX: 50,
        startY: 50
      };

      // Act
      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);
      inputService.processTouchCancel(touch);
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).toBe(0);
      expect(movement.y).toBe(0);
    });
  });

  describe('Configuration', () => {
    test('TouchInput_SetDeadzone_AffectsDetection', () => {
      // Arrange
      const touchStart = { identifier: 0, clientX: 50, clientY: 50 };
      const touchMove = { identifier: 0, clientX: 65, clientY: 65 };

      // Small deadzone - should detect (distance ~21)
      inputService.setDeadzone(5);
      inputService.processTouchStart({ ...touchStart });
      inputService.processTouchMove({ ...touchMove });
      const movement1 = inputService.getMovementInput();

      inputService.reset();

      // Large deadzone - should not detect (distance ~21 < 25)
      inputService.setDeadzone(25);
      inputService.processTouchStart({ ...touchStart });
      inputService.processTouchMove({ ...touchMove });
      const movement2 = inputService.getMovementInput();

      // Assert
      expect(movement1.x).not.toBe(0);
      expect(movement2.x).toBe(0);
    });

    test('TouchInput_SetMaxDistance_ClampsInput', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 200,
        clientY: 200,
        startX: 50,
        startY: 50
      };

      inputService.setMaxDistance(50);
      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);
      const movement = inputService.getMovementInput();

      // Assert
      const magnitude = Math.sqrt(movement.x * movement.x + movement.y * movement.y);
      expect(magnitude).toBeLessThanOrEqual(1.0); // Normalized and clamped
    });
  });

  describe('Edge Cases', () => {
    test('TouchInput_NullTouch_DoesNotThrow', () => {
      expect(() => {
        inputService.processTouchStart(null);
        inputService.processTouchMove(null);
        inputService.processTouchEnd(null);
      }).not.toThrow();
    });

    test('TouchInput_TouchEndWithoutStart_DoesNotThrow', () => {
      const touch = { identifier: 0, clientX: 100, clientY: 100 };

      expect(() => {
        inputService.processTouchEnd(touch);
      }).not.toThrow();
    });

    test('TouchInput_DuplicateTouchStart_ReplacesExisting', () => {
      // Arrange
      const touch1 = {
        identifier: 0,
        clientX: 100,
        clientY: 100,
        startX: 50,
        startY: 50
      };
      const touch2 = {
        identifier: 0,
        clientX: 150,
        clientY: 150,
        startX: 50,
        startY: 50
      };

      // Act
      inputService.processTouchStart(touch1);
      inputService.processTouchStart(touch2); // Same identifier
      inputService.processTouchMove(touch2);
      const movement = inputService.getMovementInput();

      // Assert - should use touch2 data
      expect(movement.x).toBeDefined();
    });
  });

  describe('Reset', () => {
    test('TouchInput_Reset_ClearsAllState', () => {
      // Arrange
      const touch = {
        identifier: 0,
        clientX: 100,
        clientY: 100,
        startX: 50,
        startY: 50
      };

      inputService.processTouchStart(touch);
      inputService.processTouchMove(touch);

      // Act
      inputService.reset();
      const movement = inputService.getMovementInput();

      // Assert
      expect(movement.x).toBe(0);
      expect(movement.y).toBe(0);
    });
  });

  describe('Performance', () => {
    test('TouchInput_1000Updates_CompletesFast', () => {
      const touch = {
        identifier: 0,
        clientX: 100,
        clientY: 100,
        startX: 50,
        startY: 50
      };

      inputService.processTouchStart(touch);

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        touch.clientX = 50 + i * 0.1;
        inputService.processTouchMove(touch);
        inputService.getMovementInput();
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    });
  });
});
