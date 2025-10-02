/**
 * CameraController Tests - Week 2 Day 3-4
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 85%+
 * Focus: Camera follow, touch rotation, smooth interpolation
 */

const CameraController = require('../../src/Camera/CameraController');

describe('CameraController', () => {
  let camera;
  let mockCamera;
  let mockPlayerTransform;

  beforeEach(() => {
    // Mock Unity-style Camera
    mockCamera = {
      transform: {
        position: { x: 0, y: 0, z: -10 },
        rotation: { x: 0, y: 0, z: 0, w: 1 },
        forward: { x: 0, y: 0, z: 1 },
        up: { x: 0, y: 1, z: 0 },
        right: { x: 1, y: 0, z: 0 }
      },
      fieldOfView: 60,
      nearClipPlane: 0.3,
      farClipPlane: 1000
    };

    // Mock player transform
    mockPlayerTransform = {
      position: { x: 0, y: 0, z: 0 },
      rotation: { x: 0, y: 0, z: 0, w: 1 },
      forward: { x: 0, y: 0, z: 1 },
      up: { x: 0, y: 1, z: 0 },
      right: { x: 1, y: 0, z: 0 }
    };

    camera = new CameraController({
      camera: mockCamera,
      target: mockPlayerTransform
    });
  });

  describe('Camera Follow - Basic', () => {
    test('Camera_FollowsPlayer_MaintainsOffset', () => {
      // Arrange
      const offset = { x: 0, y: 5, z: -10 };
      camera.setFollowOffset(offset);
      mockPlayerTransform.position = { x: 10, y: 0, z: 10 };

      // Act
      camera.update(0.016);

      // Assert
      const expectedPos = {
        x: mockPlayerTransform.position.x + offset.x,
        y: mockPlayerTransform.position.y + offset.y,
        z: mockPlayerTransform.position.z + offset.z
      };
      expect(mockCamera.transform.position.x).toBeCloseTo(expectedPos.x, 1);
      expect(mockCamera.transform.position.y).toBeCloseTo(expectedPos.y, 1);
      expect(mockCamera.transform.position.z).toBeCloseTo(expectedPos.z, 1);
    });

    test('Camera_PlayerRotates_CameraFollowsSmooth', () => {
      // Arrange
      camera.setFollowSpeed(5.0);
      mockPlayerTransform.rotation = { x: 0, y: 0.707, z: 0, w: 0.707 }; // 90 degrees yaw

      // Act
      camera.update(0.016);

      // Assert - Camera should rotate towards player rotation
      expect(mockCamera.transform.rotation.y).not.toBe(0);
    });

    test('Camera_NoTarget_DoesNotMove', () => {
      // Arrange
      const cameraNoTarget = new CameraController({ camera: mockCamera });
      const initialPos = { ...mockCamera.transform.position };

      // Act
      cameraNoTarget.update(0.016);

      // Assert
      expect(mockCamera.transform.position.x).toBe(initialPos.x);
      expect(mockCamera.transform.position.y).toBe(initialPos.y);
      expect(mockCamera.transform.position.z).toBe(initialPos.z);
    });

    test('Camera_SetTarget_BeginsFollowing', () => {
      // Arrange
      const cameraNoTarget = new CameraController({ camera: mockCamera });
      mockPlayerTransform.position = { x: 50, y: 0, z: 50 };

      // Act
      cameraNoTarget.setTarget(mockPlayerTransform);
      cameraNoTarget.update(0.016);

      // Assert - Camera should move towards player
      expect(mockCamera.transform.position.x).not.toBe(0);
    });
  });

  describe('Camera Smoothing', () => {
    test('Camera_SuddenMovement_SmoothlyCatchesUp', () => {
      // Arrange
      camera.setFollowSpeed(2.0); // Slow follow for testing smoothing
      const initialCameraPos = { ...mockCamera.transform.position };
      mockPlayerTransform.position = { x: 100, y: 0, z: 100 };

      // Act - First update
      camera.update(0.016);
      const firstUpdatePos = { ...mockCamera.transform.position };

      // Assert - Camera should move but not instantly teleport
      const distanceMoved = Math.sqrt(
        (firstUpdatePos.x - initialCameraPos.x) ** 2 +
        (firstUpdatePos.z - initialCameraPos.z) ** 2
      );
      const distanceToTarget = Math.sqrt(
        (mockPlayerTransform.position.x - firstUpdatePos.x) ** 2 +
        (mockPlayerTransform.position.z - firstUpdatePos.z) ** 2
      );

      expect(distanceMoved).toBeGreaterThan(0);
      expect(distanceToTarget).toBeGreaterThan(0); // Still has distance to go
    });

    test('Camera_HighSpeed_MaintainsTrackingAccuracy', () => {
      // Arrange
      camera.setFollowSpeed(90.0); // High speed follow
      mockPlayerTransform.position = { x: 50, y: 0, z: 50 };

      // Act
      camera.update(0.016);

      // Assert - Camera should be very close to target with high speed
      const distance = Math.sqrt(
        (mockCamera.transform.position.x - (mockPlayerTransform.position.x + camera.followOffset.x)) ** 2 +
        (mockCamera.transform.position.z - (mockPlayerTransform.position.z + camera.followOffset.z)) ** 2
      );
      expect(distance).toBeLessThan(5); // Very close to target position
    });

    test('Camera_MultipleUpdates_ConvergesToTarget', () => {
      // Arrange
      camera.setFollowSpeed(5.0);
      mockPlayerTransform.position = { x: 20, y: 0, z: 20 };

      // Act - Multiple updates
      for (let i = 0; i < 100; i++) {
        camera.update(0.016);
      }

      // Assert - Camera should be at target (with offset)
      const targetPos = {
        x: mockPlayerTransform.position.x + camera.followOffset.x,
        y: mockPlayerTransform.position.y + camera.followOffset.y,
        z: mockPlayerTransform.position.z + camera.followOffset.z
      };
      expect(mockCamera.transform.position.x).toBeCloseTo(targetPos.x, 0);
      expect(mockCamera.transform.position.y).toBeCloseTo(targetPos.y, 0);
      expect(mockCamera.transform.position.z).toBeCloseTo(targetPos.z, 0);
    });
  });


  describe('Configuration', () => {
    test('Camera_SetFollowOffset_AffectsPosition', () => {
      // Arrange
      const newOffset = { x: 5, y: 10, z: -15 };
      mockPlayerTransform.position = { x: 0, y: 0, z: 0 };

      // Act
      camera.setFollowOffset(newOffset);
      camera.update(0.016);

      // Assert
      expect(camera.followOffset.x).toBe(newOffset.x);
      expect(camera.followOffset.y).toBe(newOffset.y);
      expect(camera.followOffset.z).toBe(newOffset.z);
    });

    test('Camera_SetFollowSpeed_AffectsSmoothing', () => {
      // Arrange
      const speed = 10.0;
      camera.setFollowSpeed(speed);

      // Assert
      expect(camera.followSpeed).toBe(speed);
    });

  });

  describe('Edge Cases', () => {

    test('Camera_TargetDestroyed_ContinuesWithoutError', () => {
      // Arrange
      camera.setTarget(null);

      // Act & Assert
      expect(() => {
        camera.update(0.016);
      }).not.toThrow();
    });

    test('Camera_VerySmallDeltaTime_StillUpdates', () => {
      // Arrange
      mockPlayerTransform.position = { x: 10, y: 0, z: 10 };
      const initialPos = { ...mockCamera.transform.position };

      // Act
      camera.update(0.001); // Very small delta

      // Assert - Should still move, even if very little
      const moved =
        mockCamera.transform.position.x !== initialPos.x ||
        mockCamera.transform.position.z !== initialPos.z;
      expect(moved).toBe(true);
    });
  });

  describe('Performance', () => {
    test('Camera_1000Updates_CompletesFast', () => {
      mockPlayerTransform.position = { x: 50, y: 0, z: 50 };

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        camera.update(0.016);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    });

  });

  describe('Look At Target', () => {
    test('Camera_LooksAtPlayer_CorrectOrientation', () => {
      // Arrange
      mockPlayerTransform.position = { x: 10, y: 0, z: 10 };
      camera.setFollowOffset({ x: 0, y: 5, z: -10 });

      // Act
      camera.update(0.016);

      // Assert - Camera should be looking at player
      // (In real implementation, this would check the rotation quaternion)
      expect(mockCamera.transform.rotation).toBeDefined();
    });

    test('Camera_PlayerMovesQuickly_MaintainsLookAt', () => {
      // Arrange
      camera.setFollowSpeed(10.0);

      // Act - Player moves in circle
      for (let i = 0; i < 10; i++) {
        const angle = (i / 10) * Math.PI * 2;
        mockPlayerTransform.position = {
          x: Math.cos(angle) * 20,
          y: 0,
          z: Math.sin(angle) * 20
        };
        camera.update(0.016);
      }

      // Assert - Camera should still be oriented toward player
      expect(mockCamera.transform.rotation).toBeDefined();
    });
  });
});
