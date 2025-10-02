/**
 * PlayerController Tests - Week 1 Day 5
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 85%+
 */

const PlayerController = require('../../src/Player/PlayerController');

describe('PlayerController', () => {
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
      AddTorque: jest.fn()
    };

    // Mock Unity-style Transform
    mockTransform = {
      position: { x: 0, y: 0, z: 0 },
      rotation: { x: 0, y: 0, z: 0, w: 1 },
      forward: { x: 0, y: 0, z: 1 },
      up: { x: 0, y: 1, z: 0 },
      right: { x: 1, y: 0, z: 0 }
    };

    player = new PlayerController({
      rigidbody: mockRigidbody,
      transform: mockTransform
    });
  });

  describe('Movement System', () => {
    test('PlayerController_WithMoveInput_AppliesForceToRigidbody', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 1 }; // Forward movement

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.AddForce).toHaveBeenCalled();
      expect(mockRigidbody.velocity.z).toBeGreaterThan(0);
    });

    test('PlayerController_WithoutInput_NoForceApplied', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 0 };

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.AddForce).not.toHaveBeenCalled();
    });

    test('PlayerController_MaxSpeedReached_ClampsVelocity', () => {
      // Arrange
      mockRigidbody.velocity = { x: 0, y: 0, z: 60 }; // Over max speed (50 m/s)

      // Act
      player.update(0.016); // 60 FPS delta

      // Assert
      const speed = Math.sqrt(
        mockRigidbody.velocity.x ** 2 +
        mockRigidbody.velocity.y ** 2 +
        mockRigidbody.velocity.z ** 2
      );
      expect(speed).toBeLessThanOrEqual(50);
    });

    test('PlayerController_Rotation_MatchesInputDirection', () => {
      // Arrange
      const rotationInput = { pitch: 0.5, yaw: 0.3, roll: 0 };

      // Act
      player.processRotationInput(rotationInput);

      // Assert
      expect(mockRigidbody.AddTorque).toHaveBeenCalled();
    });
  });

  describe('6DOF Movement', () => {
    test('Movement_ForwardInput_AcceleratesForward', () => {
      // Arrange
      const moveInput = { x: 0, y: 0, z: 1 };

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.velocity.z).toBeGreaterThan(0);
    });

    test('Movement_StrafeInput_AcceleratesSideways', () => {
      // Arrange
      const moveInput = { x: 1, y: 0, z: 0 };

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.velocity.x).toBeGreaterThan(0);
    });

    test('Movement_VerticalInput_AcceleratesUpDown', () => {
      // Arrange
      const moveInput = { x: 0, y: 1, z: 0 };

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.velocity.y).toBeGreaterThan(0);
    });

    test('Movement_CombinedInput_ProducesCorrectVector', () => {
      // Arrange
      const moveInput = { x: 0.7, y: 0.5, z: 0.7 }; // Diagonal movement

      // Act
      player.processMovementInput(moveInput);

      // Assert
      expect(mockRigidbody.AddForce).toHaveBeenCalled();
      expect(mockRigidbody.velocity.x).toBeGreaterThan(0);
      expect(mockRigidbody.velocity.y).toBeGreaterThan(0);
      expect(mockRigidbody.velocity.z).toBeGreaterThan(0);
    });
  });

  describe('Player State Management', () => {
    test('PlayerController_TakeDamage_ReducesHealth', () => {
      // Arrange
      const initialHealth = player.getHealth();
      const damage = 25;

      // Act
      player.takeDamage(damage);

      // Assert
      expect(player.getHealth()).toBe(initialHealth - damage);
    });

    test('PlayerController_HealthZero_EntersDyingState', () => {
      // Arrange
      const lethalDamage = 150;

      // Act
      player.takeDamage(lethalDamage);

      // Assert
      expect(player.getState()).toBe('dying');
    });

    test('PlayerController_Spawn_ResetsHealthToMax', () => {
      // Arrange
      player.takeDamage(50);
      const damagedHealth = player.getHealth();

      // Act
      player.spawn({ x: 0, y: 0, z: 0 });

      // Assert
      expect(player.getHealth()).toBe(100);
      expect(player.getHealth()).toBeGreaterThan(damagedHealth);
    });

    test('PlayerController_InitialState_IsAlive', () => {
      // Assert
      expect(player.getState()).toBe('alive');
    });
  });

  describe('Configuration', () => {
    test('PlayerController_SetMaxSpeed_AffectsVelocityClamping', () => {
      // Arrange
      player.setMaxSpeed(75);
      mockRigidbody.velocity = { x: 0, y: 0, z: 70 };

      // Act
      player.update(0.016);

      // Assert
      const speed = Math.sqrt(
        mockRigidbody.velocity.x ** 2 +
        mockRigidbody.velocity.y ** 2 +
        mockRigidbody.velocity.z ** 2
      );
      expect(speed).toBeLessThanOrEqual(75);
    });

    test('PlayerController_SetThrustPower_AffectsAcceleration', () => {
      // Arrange
      const lowThrust = 50;
      const highThrust = 200;

      player.setThrustPower(lowThrust);
      const moveInput = { x: 0, y: 0, z: 1 };
      player.processMovementInput(moveInput);
      const lowSpeed = mockRigidbody.velocity.z;

      // Reset
      mockRigidbody.velocity = { x: 0, y: 0, z: 0 };
      mockRigidbody.AddForce.mockClear();

      player.setThrustPower(highThrust);
      player.processMovementInput(moveInput);
      const highSpeed = mockRigidbody.velocity.z;

      // Assert
      expect(highSpeed).toBeGreaterThan(lowSpeed);
    });
  });

  describe('Edge Cases', () => {
    test('PlayerController_NullInput_DoesNotThrow', () => {
      expect(() => {
        player.processMovementInput(null);
        player.processRotationInput(null);
      }).not.toThrow();
    });

    test('PlayerController_NegativeDamage_DoesNotHeal', () => {
      const initialHealth = player.getHealth();

      player.takeDamage(-25);

      expect(player.getHealth()).toBe(initialHealth);
    });

    test('PlayerController_HealthAboveMax_ClampsToMax', () => {
      player.takeDamage(50);
      player.heal(200); // Try to heal beyond max

      expect(player.getHealth()).toBe(100);
    });
  });

  describe('Performance', () => {
    test('PlayerController_1000Updates_CompletesFast', () => {
      const moveInput = { x: 0.5, y: 0.5, z: 0.5 };

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        player.processMovementInput(moveInput);
        player.update(0.016);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    });
  });

  describe('Configuration Edge Cases', () => {
    test('PlayerController_SetMaxSpeed_RejectsZero', () => {
      player.setMaxSpeed(0);
      expect(player.maxSpeed).toBe(50); // Should remain default
    });

    test('PlayerController_SetMaxSpeed_RejectsNegative', () => {
      player.setMaxSpeed(-10);
      expect(player.maxSpeed).toBe(50); // Should remain default
    });

    test('PlayerController_SetThrustPower_RejectsZero', () => {
      player.setThrustPower(0);
      expect(player.thrustPower).toBe(100); // Should remain default
    });

    test('PlayerController_SetRotationSpeed_RejectsNegative', () => {
      player.setRotationSpeed(-50);
      expect(player.rotationSpeed).toBe(180); // Should remain default
    });
  });

  describe('State Without Rigidbody', () => {
    test('PlayerController_NoRigidbody_UpdateDoesNotThrow', () => {
      const playerNoRb = new PlayerController({});

      expect(() => {
        playerNoRb.update(0.016);
      }).not.toThrow();
    });

    test('PlayerController_NoRigidbody_ProcessInputDoesNotThrow', () => {
      const playerNoRb = new PlayerController({});

      expect(() => {
        playerNoRb.processMovementInput({ x: 1, y: 0, z: 0 });
        playerNoRb.processRotationInput({ pitch: 0.5, yaw: 0, roll: 0 });
      }).not.toThrow();
    });
  });
});
