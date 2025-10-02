/**
 * PlayerController 6DOF Movement Refinement Tests - Week 2 Day 1-2
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 85%+
 * Focus: Pitch/Yaw/Roll rotation, combined input, boost mechanic
 */

const PlayerController = require('../../src/Player/PlayerController');

describe('PlayerController - 6DOF Refinement', () => {
  let player;
  let mockRigidbody;
  let mockTransform;

  beforeEach(() => {
    // Mock Unity-style Rigidbody
    mockRigidbody = {
      velocity: { x: 0, y: 0, z: 0 },
      angularVelocity: { x: 0, y: 0, z: 0 },
      position: { x: 0, y: 0, z: 0 },
      rotation: { x: 0, y: 0, z: 0, w: 1 },
      AddForce: jest.fn((force) => {
        mockRigidbody.velocity.x += force.x * 0.1;
        mockRigidbody.velocity.y += force.y * 0.1;
        mockRigidbody.velocity.z += force.z * 0.1;
      }),
      AddTorque: jest.fn((torque) => {
        mockRigidbody.angularVelocity.x += torque.x * 0.01;
        mockRigidbody.angularVelocity.y += torque.y * 0.01;
        mockRigidbody.angularVelocity.z += torque.z * 0.01;
      })
    };

    // Mock Unity-style Transform with quaternion helper
    mockTransform = {
      position: { x: 0, y: 0, z: 0 },
      rotation: { x: 0, y: 0, z: 0, w: 1 },
      forward: { x: 0, y: 0, z: 1 },
      up: { x: 0, y: 1, z: 0 },
      right: { x: 1, y: 0, z: 0 },
      // Helper to get Euler angles from quaternion
      getEulerAngles: function() {
        return { x: this.rotation.x * 57.2958, y: this.rotation.y * 57.2958, z: this.rotation.z * 57.2958 };
      }
    };

    player = new PlayerController({
      rigidbody: mockRigidbody,
      transform: mockTransform
    });
  });

  describe('Pitch Rotation (X-axis)', () => {
    test('Movement_PitchInput_RotatesAroundXAxis', () => {
      // Arrange
      const rotationInput = { pitch: 0.5, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).toHaveBeenCalled();
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.x).toBeGreaterThan(0);
      expect(torqueCall.y).toBe(0);
      expect(torqueCall.z).toBe(0);
    });

    test('Movement_NegativePitchInput_RotatesOppositeDirection', () => {
      // Arrange
      const rotationInput = { pitch: -0.5, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.x).toBeLessThan(0);
    });

    test('Movement_PitchMaxInput_AppliesMaxTorque', () => {
      // Arrange
      const rotationInput = { pitch: 1.0, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(Math.abs(torqueCall.x)).toBe(player.rotationSpeed);
    });
  });

  describe('Yaw Rotation (Y-axis)', () => {
    test('Movement_YawInput_RotatesAroundYAxis', () => {
      // Arrange
      const rotationInput = { pitch: 0, yaw: 0.5, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).toHaveBeenCalled();
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.x).toBe(0);
      expect(torqueCall.y).toBeGreaterThan(0);
      expect(torqueCall.z).toBe(0);
    });

    test('Movement_NegativeYawInput_RotatesOppositeDirection', () => {
      // Arrange
      const rotationInput = { pitch: 0, yaw: -0.5, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.y).toBeLessThan(0);
    });
  });

  describe('Roll Rotation (Z-axis)', () => {
    test('Movement_RollInput_RotatesAroundZAxis', () => {
      // Arrange
      const rotationInput = { pitch: 0, yaw: 0, roll: 0.5 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).toHaveBeenCalled();
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.x).toBe(0);
      expect(torqueCall.y).toBe(0);
      expect(torqueCall.z).toBeGreaterThan(0);
    });

    test('Movement_NegativeRollInput_RotatesOppositeDirection', () => {
      // Arrange
      const rotationInput = { pitch: 0, yaw: 0, roll: -0.5 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.z).toBeLessThan(0);
    });
  });

  describe('Combined Rotation Input', () => {
    test('Movement_CombinedInput_ProducesCorrectTorqueVector', () => {
      // Arrange
      const rotationInput = { pitch: 0.5, yaw: 0.3, roll: 0.2 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(torqueCall.x).toBeGreaterThan(0); // Pitch
      expect(torqueCall.y).toBeGreaterThan(0); // Yaw
      expect(torqueCall.z).toBeGreaterThan(0); // Roll
    });

    test('Movement_CombinedInput_MagnitudeCorrect', () => {
      // Arrange
      const rotationInput = { pitch: 0.6, yaw: 0.8, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      const magnitude = Math.sqrt(
        torqueCall.x ** 2 +
        torqueCall.y ** 2 +
        torqueCall.z ** 2
      );
      expect(magnitude).toBeGreaterThan(0);
    });

    test('Movement_AllAxesMaxInput_AppliesMaxTorque', () => {
      // Arrange
      const rotationInput = { pitch: 1.0, yaw: 1.0, roll: 1.0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(Math.abs(torqueCall.x)).toBe(player.rotationSpeed);
      expect(Math.abs(torqueCall.y)).toBe(player.rotationSpeed);
      expect(Math.abs(torqueCall.z)).toBe(player.rotationSpeed);
    });
  });

  describe('Boost Mechanic', () => {
    test('Movement_BoostInput_IncreasesSpeedTemporarily', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 1 };
      player.activateBoost();

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.AddForce).toHaveBeenCalled();
      const forceCall = mockRigidbody.AddForce.mock.calls[0][0];
      const expectedBoostForce = player.thrustPower * player.boostMultiplier;
      expect(forceCall.z).toBeCloseTo(expectedBoostForce, 1);
    });

    test('Movement_BoostDuration_DeactivatesAfterTime', () => {
      // Arrange
      player.activateBoost();
      expect(player.isBoosting()).toBe(true);

      // Act - Simulate time passing beyond boost duration
      player.update(player.boostDuration + 0.1);

      // Assert
      expect(player.isBoosting()).toBe(false);
    });

    test('Movement_BoostCooldown_PreventsImmediateReuse', () => {
      // Arrange
      player.activateBoost();
      player.update(player.boostDuration); // Boost ends

      // Act
      const canBoostAgain = player.activateBoost();

      // Assert
      expect(canBoostAgain).toBe(false);
      expect(player.isBoosting()).toBe(false);
    });

    test('Movement_BoostAvailable_AllowsActivation', () => {
      // Arrange - Wait for cooldown to complete
      player.activateBoost();
      player.update(player.boostDuration);
      player.update(player.boostCooldown); // Wait out cooldown

      // Act
      const canBoostAgain = player.activateBoost();

      // Assert
      expect(canBoostAgain).toBe(true);
      expect(player.isBoosting()).toBe(true);
    });

    test('Movement_BoostMultiplier_ConfigurableValue', () => {
      // Arrange
      const customMultiplier = 3.0;
      player.setBoostMultiplier(customMultiplier);

      // Act
      expect(player.boostMultiplier).toBe(customMultiplier);
    });

    test('Movement_BoostWhileMoving_IncreasesVelocity', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 1 };
      player.processMovementInput(moveInput);
      const normalVelocity = mockRigidbody.velocity.z;

      // Reset
      mockRigidbody.velocity = { x: 0, y: 0, z: 0 };
      mockRigidbody.AddForce.mockClear();

      // Act
      player.activateBoost();
      player.processMovementInput(moveInput);
      const boostedVelocity = mockRigidbody.velocity.z;

      // Assert
      expect(boostedVelocity).toBeGreaterThan(normalVelocity);
    });
  });

  describe('Zero-Gravity Physics', () => {
    test('Movement_InZeroGravity_MaintainsVelocity', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 1 };
      player.processMovementInput(moveInput);
      const initialVelocity = { ...mockRigidbody.velocity };

      // Act - Update without input (should maintain velocity in zero-G)
      player.processMovementInput({ x: 0, y: 0, z: 0 });
      player.update(0.016);

      // Assert - Velocity should not decrease (no drag in zero-G)
      expect(mockRigidbody.velocity.z).toBe(initialVelocity.z);
    });

    test('Movement_WithDrag_DeceleratesOverTime', () => {
      // Arrange
      player.setDrag(0.1); // Enable drag
      const moveInput = { x: 0, y: 0, z: 1 };
      player.processMovementInput(moveInput);
      const initialSpeed = Math.sqrt(
        mockRigidbody.velocity.x ** 2 +
        mockRigidbody.velocity.y ** 2 +
        mockRigidbody.velocity.z ** 2
      );

      // Act - Update with drag applied
      for (let i = 0; i < 10; i++) {
        player.update(0.016);
      }

      const finalSpeed = Math.sqrt(
        mockRigidbody.velocity.x ** 2 +
        mockRigidbody.velocity.y ** 2 +
        mockRigidbody.velocity.z ** 2
      );

      // Assert
      expect(finalSpeed).toBeLessThan(initialSpeed);
    });

    test('Movement_RotationalInertia_MaintainsAngularVelocity', () => {
      // Arrange
      const rotationInput = { pitch: 0.5, yaw: 0, roll: 0 };
      player.processRotationInput(rotationInput);
      const initialAngularVelocity = { ...mockRigidbody.angularVelocity };

      // Act - Update without rotation input
      player.processRotationInput({ pitch: 0, yaw: 0, roll: 0 });
      player.update(0.016);

      // Assert - Angular velocity should persist
      expect(mockRigidbody.angularVelocity.x).toBe(initialAngularVelocity.x);
    });

    test('Movement_AngularDrag_ReducesRotationOverTime', () => {
      // Arrange
      player.setAngularDrag(0.1);
      const rotationInput = { pitch: 0.5, yaw: 0, roll: 0 };
      player.processRotationInput(rotationInput);
      const initialAngularSpeed = Math.abs(mockRigidbody.angularVelocity.x);

      // Act
      for (let i = 0; i < 10; i++) {
        player.update(0.016);
      }

      const finalAngularSpeed = Math.abs(mockRigidbody.angularVelocity.x);

      // Assert
      expect(finalAngularSpeed).toBeLessThan(initialAngularSpeed);
    });
  });

  describe('Configuration', () => {
    test('PlayerController_SetRotationSpeed_AffectsTorque', () => {
      // Arrange
      const newRotationSpeed = 360; // degrees/second
      player.setRotationSpeed(newRotationSpeed);
      const rotationInput = { pitch: 1.0, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      const torqueCall = mockRigidbody.AddTorque.mock.calls[0][0];
      expect(Math.abs(torqueCall.x)).toBe(newRotationSpeed);
    });

    test('PlayerController_SetDrag_AffectsDeceleration', () => {
      // Arrange
      player.setDrag(0.5);

      // Assert
      expect(player.drag).toBe(0.5);
    });

    test('PlayerController_SetAngularDrag_AffectsRotationalDeceleration', () => {
      // Arrange
      player.setAngularDrag(0.3);

      // Assert
      expect(player.angularDrag).toBe(0.3);
    });
  });

  describe('Edge Cases', () => {
    test('Movement_ZeroRotationInput_NoTorqueApplied', () => {
      // Arrange
      const rotationInput = { pitch: 0, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).not.toHaveBeenCalled();
    });

    test('Movement_BoostWhileDead_DoesNotActivate', () => {
      // Arrange
      player.takeDamage(150); // Kill player
      expect(player.getState()).toBe('dying');

      // Act
      const activated = player.activateBoost();

      // Assert
      expect(activated).toBe(false);
      expect(player.isBoosting()).toBe(false);
    });

    test('Movement_VerySmallInput_RespectedNotIgnored', () => {
      // Arrange
      const rotationInput = { pitch: 0.01, yaw: 0, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).toHaveBeenCalled();
    });
  });

  describe('Performance', () => {
    test('PlayerController_1000RotationUpdates_CompletesFast', () => {
      const rotationInput = { pitch: 0.5, yaw: 0.3, roll: 0.2 };

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        player.processRotationInput(rotationInput);
        player.update(0.016);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    });

    test('PlayerController_BoostActivation_NoPerformanceDegradation', () => {
      const moveInput = { x: 0.5, y: 0.5, z: 0.5 };

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        if (i % 100 === 0) player.activateBoost();
        player.processMovementInput(moveInput);
        player.update(0.016);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50);
    });
  });
});
