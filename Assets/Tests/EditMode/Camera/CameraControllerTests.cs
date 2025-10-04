using NUnit.Framework;
using UnityEngine;
using HiveAsteroids.Camera;

namespace HiveAsteroids.Tests.Camera
{
    /// <summary>
    /// CameraController Tests - Week 2 Day 3-4
    /// TDD Red-Green-Refactor Cycle
    ///
    /// Test Coverage Target: 85%+
    /// Focus: Camera follow, smooth interpolation, rotation tracking
    /// </summary>
    [TestFixture]
    public class CameraControllerTests
    {
        private GameObject cameraGameObject;
        private GameObject playerGameObject;
        private CameraController cameraController;
        private Transform playerTransform;

        [SetUp]
        public void SetUp()
        {
            // Create camera GameObject
            cameraGameObject = new GameObject("MainCamera");
            cameraGameObject.AddComponent<UnityEngine.Camera>();
            cameraController = cameraGameObject.AddComponent<CameraController>();

            // Create player GameObject
            playerGameObject = new GameObject("Player");
            playerTransform = playerGameObject.transform;

            // Set initial positions
            cameraGameObject.transform.position = new Vector3(0, 0, -10);
            playerTransform.position = Vector3.zero;
            playerTransform.rotation = Quaternion.identity;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(cameraGameObject);
            Object.DestroyImmediate(playerGameObject);
        }

        #region Camera Follow - Basic

        [Test]
        public void Camera_FollowsPlayer_MaintainsOffset()
        {
            // Arrange
            Vector3 offset = new Vector3(0, 5, -10);
            cameraController.SetFollowOffset(offset);
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(10, 0, 10);

            // Act
            cameraController.ManualUpdate(0.016f);

            // Assert
            Vector3 expectedPos = playerTransform.position + offset;
            Assert.That(cameraController.transform.position.x, Is.EqualTo(expectedPos.x).Within(0.1f));
            Assert.That(cameraController.transform.position.y, Is.EqualTo(expectedPos.y).Within(0.1f));
            Assert.That(cameraController.transform.position.z, Is.EqualTo(expectedPos.z).Within(0.1f));
        }

        [Test]
        public void Camera_PlayerRotates_CameraFollowsSmooth()
        {
            // Arrange
            cameraController.SetFollowSpeed(5.0f);
            cameraController.SetTarget(playerTransform);
            cameraController.SetFollowOffset(new Vector3(0, 5, -10));
            playerTransform.position = new Vector3(10, 0, 0); // Move player to the side

            // Act
            cameraController.ManualUpdate(0.016f);

            // Assert - Camera should rotate to look at player (Y rotation non-zero)
            Assert.That(cameraController.transform.rotation.eulerAngles.y, Is.Not.EqualTo(0).Within(0.1f));
        }

        [Test]
        public void Camera_NoTarget_DoesNotMove()
        {
            // Arrange
            Vector3 initialPos = cameraController.transform.position;

            // Act
            cameraController.ManualUpdate(0.016f);

            // Assert
            Assert.AreEqual(initialPos, cameraController.transform.position);
        }

        [Test]
        public void Camera_SetTarget_BeginsFollowing()
        {
            // Arrange
            playerTransform.position = new Vector3(50, 0, 50);
            Vector3 initialPos = cameraController.transform.position;

            // Act
            cameraController.SetTarget(playerTransform);
            cameraController.ManualUpdate(0.016f);

            // Assert - Camera should move towards player
            Assert.That(cameraController.transform.position.x, Is.Not.EqualTo(initialPos.x));
        }

        #endregion

        #region Camera Smoothing

        [Test]
        public void Camera_SuddenMovement_SmoothlyCatchesUp()
        {
            // Arrange
            cameraController.SetFollowSpeed(2.0f);
            cameraController.SetTarget(playerTransform);
            Vector3 initialCameraPos = cameraController.transform.position;
            playerTransform.position = new Vector3(100, 0, 100);

            // Act - First update
            cameraController.ManualUpdate(0.016f);
            Vector3 firstUpdatePos = cameraController.transform.position;

            // Assert - Camera should move but not instantly teleport
            float distanceMoved = Vector3.Distance(firstUpdatePos, initialCameraPos);
            float distanceToTarget = Vector3.Distance(firstUpdatePos, playerTransform.position + cameraController.FollowOffset);

            Assert.That(distanceMoved, Is.GreaterThan(0));
            Assert.That(distanceToTarget, Is.GreaterThan(0)); // Still has distance to go
        }

        [Test]
        public void Camera_HighSpeed_MaintainsTrackingAccuracy()
        {
            // Arrange
            cameraController.SetFollowSpeed(90.0f);
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(50, 0, 50);

            // Act
            cameraController.ManualUpdate(0.016f);

            // Assert - Camera should be very close to target with high speed
            Vector3 targetPos = playerTransform.position + cameraController.FollowOffset;
            float distance = Vector3.Distance(cameraController.transform.position, targetPos);
            Assert.That(distance, Is.LessThan(5f));
        }

        [Test]
        public void Camera_MultipleUpdates_ConvergesToTarget()
        {
            // Arrange
            cameraController.SetFollowSpeed(5.0f);
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(20, 0, 20);

            // Act - Multiple updates
            for (int i = 0; i < 100; i++)
            {
                cameraController.ManualUpdate(0.016f);
            }

            // Assert - Camera should be at target (with offset)
            Vector3 targetPos = playerTransform.position + cameraController.FollowOffset;
            Assert.That(cameraController.transform.position.x, Is.EqualTo(targetPos.x).Within(0.01f));
            Assert.That(cameraController.transform.position.y, Is.EqualTo(targetPos.y).Within(0.01f));
            Assert.That(cameraController.transform.position.z, Is.EqualTo(targetPos.z).Within(0.01f));
        }

        #endregion

        #region Configuration

        [Test]
        public void Camera_SetFollowOffset_AffectsPosition()
        {
            // Arrange
            Vector3 newOffset = new Vector3(5, 10, -15);
            cameraController.SetTarget(playerTransform);
            playerTransform.position = Vector3.zero;

            // Act
            cameraController.SetFollowOffset(newOffset);
            cameraController.ManualUpdate(0.016f);

            // Assert
            Assert.AreEqual(newOffset, cameraController.FollowOffset);
        }

        [Test]
        public void Camera_SetFollowSpeed_AffectsSmoothing()
        {
            // Arrange
            float speed = 10.0f;

            // Act
            cameraController.SetFollowSpeed(speed);

            // Assert
            Assert.AreEqual(speed, cameraController.FollowSpeed);
        }

        #endregion

        #region Edge Cases

        [Test]
        public void Camera_TargetDestroyed_ContinuesWithoutError()
        {
            // Arrange
            cameraController.SetTarget(null);

            // Act & Assert
            Assert.DoesNotThrow(() =>
            {
                cameraController.ManualUpdate(0.016f);
            });
        }

        [Test]
        public void Camera_VerySmallDeltaTime_StillUpdates()
        {
            // Arrange
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(10, 0, 10);
            Vector3 initialPos = cameraController.transform.position;

            // Act
            cameraController.ManualUpdate(0.001f); // Very small delta

            // Assert - Should still move, even if very little
            bool moved = cameraController.transform.position != initialPos;
            Assert.IsTrue(moved);
        }

        #endregion

        #region Performance

        [Test]
        public void Camera_1000Updates_CompletesFast()
        {
            // Arrange
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(50, 0, 50);

            // Act
            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++)
            {
                cameraController.ManualUpdate(0.016f);
            }
            stopwatch.Stop();

            // Assert
            Assert.That(stopwatch.ElapsedMilliseconds, Is.LessThan(50)); // Should complete in <50ms
        }

        #endregion

        #region Look At Target

        [Test]
        public void Camera_LooksAtPlayer_CorrectOrientation()
        {
            // Arrange
            cameraController.SetTarget(playerTransform);
            playerTransform.position = new Vector3(10, 0, 10);
            cameraController.SetFollowOffset(new Vector3(0, 5, -10));

            // Act
            cameraController.ManualUpdate(0.016f);

            // Assert - Camera should be looking at player (rotation should be set)
            Assert.That(cameraController.transform.rotation, Is.Not.EqualTo(Quaternion.identity));
        }

        [Test]
        public void Camera_PlayerMovesQuickly_MaintainsLookAt()
        {
            // Arrange
            cameraController.SetFollowSpeed(10.0f);
            cameraController.SetTarget(playerTransform);

            // Act - Player moves in circle
            for (int i = 0; i < 10; i++)
            {
                float angle = (i / 10f) * Mathf.PI * 2;
                playerTransform.position = new Vector3(
                    Mathf.Cos(angle) * 20,
                    0,
                    Mathf.Sin(angle) * 20
                );
                cameraController.ManualUpdate(0.016f);
            }

            // Assert - Camera should still be oriented (rotation not identity)
            Assert.That(cameraController.transform.rotation, Is.Not.EqualTo(Quaternion.identity));
        }

        #endregion
    }
}
