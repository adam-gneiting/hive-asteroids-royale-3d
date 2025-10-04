using NUnit.Framework;
using UnityEngine;

namespace HiveAsteroids.Tests.Player
{
    /// <summary>
    /// PlayerController Tests - Week 1 Day 5 + Week 2 Day 1-2
    /// RED Phase: C# port from JavaScript tests
    ///
    /// Test Coverage:
    /// - Movement System (6DOF)
    /// - Rotation (Pitch/Yaw/Roll)
    /// - Boost Mechanic
    /// - Zero-Gravity Physics
    /// - Player State Management
    /// - Configuration
    /// - Edge Cases
    /// </summary>
    public class PlayerControllerTests
    {
        private PlayerController player;
        private MockRigidbody mockRigidbody;
        private MockTransform mockTransform;

        [SetUp]
        public void SetUp()
        {
            // Create mock Unity components
            mockRigidbody = new MockRigidbody();
            mockTransform = new MockTransform();

            // Create player controller with mocks
            player = new PlayerController(mockRigidbody, mockTransform);
        }

        #region Movement System Tests

        [Test]
        public void PlayerController_WithMoveInput_AppliesForceToRigidbody()
        {
            // Arrange
            var moveInput = new Vector3(0, 0, 1); // Forward movement

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddForceCalled);
            Assert.Greater(mockRigidbody.Velocity.z, 0);
        }

        [Test]
        public void PlayerController_WithoutInput_NoForceApplied()
        {
            // Arrange
            var moveInput = Vector3.zero;

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.IsFalse(mockRigidbody.AddForceCalled);
        }

        [Test]
        public void PlayerController_MaxSpeedReached_ClampsVelocity()
        {
            // Arrange
            mockRigidbody.Velocity = new Vector3(0, 0, 60); // Over max speed (50 m/s)

            // Act
            player.Update(0.016f); // 60 FPS delta

            // Assert
            float speed = mockRigidbody.Velocity.magnitude;
            Assert.LessOrEqual(speed, 50f);
        }

        [Test]
        public void PlayerController_Rotation_MatchesInputDirection()
        {
            // Arrange
            var rotationInput = new Vector3(0.5f, 0.3f, 0); // pitch, yaw, roll

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddTorqueCalled);
        }

        #endregion

        #region 6DOF Movement Tests

        [Test]
        public void Movement_ForwardInput_AcceleratesForward()
        {
            // Arrange
            var moveInput = new Vector3(0, 0, 1);

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.Greater(mockRigidbody.Velocity.z, 0);
        }

        [Test]
        public void Movement_StrafeInput_AcceleratesSideways()
        {
            // Arrange
            var moveInput = new Vector3(1, 0, 0);

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.Greater(mockRigidbody.Velocity.x, 0);
        }

        [Test]
        public void Movement_VerticalInput_AcceleratesUpDown()
        {
            // Arrange
            var moveInput = new Vector3(0, 1, 0);

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.Greater(mockRigidbody.Velocity.y, 0);
        }

        [Test]
        public void Movement_CombinedInput_ProducesCorrectVector()
        {
            // Arrange
            var moveInput = new Vector3(0.7f, 0.5f, 0.7f); // Diagonal movement

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddForceCalled);
            Assert.Greater(mockRigidbody.Velocity.x, 0);
            Assert.Greater(mockRigidbody.Velocity.y, 0);
            Assert.Greater(mockRigidbody.Velocity.z, 0);
        }

        #endregion

        #region Pitch Rotation Tests

        [Test]
        public void Movement_PitchInput_RotatesAroundXAxis()
        {
            // Arrange
            var rotationInput = new Vector3(0.5f, 0, 0); // pitch, yaw, roll

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddTorqueCalled);
            Assert.Greater(mockRigidbody.LastTorque.x, 0);
            Assert.AreEqual(0, mockRigidbody.LastTorque.y);
            Assert.AreEqual(0, mockRigidbody.LastTorque.z);
        }

        [Test]
        public void Movement_NegativePitchInput_RotatesOppositeDirection()
        {
            // Arrange
            var rotationInput = new Vector3(-0.5f, 0, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.Less(mockRigidbody.LastTorque.x, 0);
        }

        [Test]
        public void Movement_PitchMaxInput_AppliesMaxTorque()
        {
            // Arrange
            var rotationInput = new Vector3(1.0f, 0, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.AreEqual(player.RotationSpeed, Mathf.Abs(mockRigidbody.LastTorque.x));
        }

        #endregion

        #region Yaw Rotation Tests

        [Test]
        public void Movement_YawInput_RotatesAroundYAxis()
        {
            // Arrange
            var rotationInput = new Vector3(0, 0.5f, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddTorqueCalled);
            Assert.AreEqual(0, mockRigidbody.LastTorque.x);
            Assert.Greater(mockRigidbody.LastTorque.y, 0);
            Assert.AreEqual(0, mockRigidbody.LastTorque.z);
        }

        [Test]
        public void Movement_NegativeYawInput_RotatesOppositeDirection()
        {
            // Arrange
            var rotationInput = new Vector3(0, -0.5f, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.Less(mockRigidbody.LastTorque.y, 0);
        }

        #endregion

        #region Roll Rotation Tests

        [Test]
        public void Movement_RollInput_RotatesAroundZAxis()
        {
            // Arrange
            var rotationInput = new Vector3(0, 0, 0.5f);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddTorqueCalled);
            Assert.AreEqual(0, mockRigidbody.LastTorque.x);
            Assert.AreEqual(0, mockRigidbody.LastTorque.y);
            Assert.Greater(mockRigidbody.LastTorque.z, 0);
        }

        [Test]
        public void Movement_NegativeRollInput_RotatesOppositeDirection()
        {
            // Arrange
            var rotationInput = new Vector3(0, 0, -0.5f);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.Less(mockRigidbody.LastTorque.z, 0);
        }

        #endregion

        #region Combined Rotation Tests

        [Test]
        public void Movement_CombinedInput_ProducesCorrectTorqueVector()
        {
            // Arrange
            var rotationInput = new Vector3(0.5f, 0.3f, 0.2f);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.Greater(mockRigidbody.LastTorque.x, 0); // Pitch
            Assert.Greater(mockRigidbody.LastTorque.y, 0); // Yaw
            Assert.Greater(mockRigidbody.LastTorque.z, 0); // Roll
        }

        [Test]
        public void Movement_CombinedInput_MagnitudeCorrect()
        {
            // Arrange
            var rotationInput = new Vector3(0.6f, 0.8f, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            float magnitude = mockRigidbody.LastTorque.magnitude;
            Assert.Greater(magnitude, 0);
        }

        [Test]
        public void Movement_AllAxesMaxInput_AppliesMaxTorque()
        {
            // Arrange
            var rotationInput = new Vector3(1.0f, 1.0f, 1.0f);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.AreEqual(player.RotationSpeed, Mathf.Abs(mockRigidbody.LastTorque.x));
            Assert.AreEqual(player.RotationSpeed, Mathf.Abs(mockRigidbody.LastTorque.y));
            Assert.AreEqual(player.RotationSpeed, Mathf.Abs(mockRigidbody.LastTorque.z));
        }

        #endregion

        #region Boost Mechanic Tests

        [Test]
        public void Movement_BoostInput_IncreasesSpeedTemporarily()
        {
            // Arrange
            var moveInput = new Vector3(0, 0, 1);
            player.ActivateBoost();

            // Act
            player.ProcessMovementInput(moveInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddForceCalled);
            float expectedBoostForce = player.ThrustPower * player.BoostMultiplier;
            Assert.AreEqual(expectedBoostForce, mockRigidbody.LastForce.z, 0.1f);
        }

        [Test]
        public void Movement_BoostDuration_DeactivatesAfterTime()
        {
            // Arrange
            player.ActivateBoost();
            Assert.IsTrue(player.IsBoosting());

            // Act - Simulate time passing beyond boost duration
            player.Update(player.BoostDuration + 0.1f);

            // Assert
            Assert.IsFalse(player.IsBoosting());
        }

        [Test]
        public void Movement_BoostCooldown_PreventsImmediateReuse()
        {
            // Arrange
            player.ActivateBoost();
            player.Update(player.BoostDuration); // Boost ends

            // Act
            bool canBoostAgain = player.ActivateBoost();

            // Assert
            Assert.IsFalse(canBoostAgain);
            Assert.IsFalse(player.IsBoosting());
        }

        [Test]
        public void Movement_BoostAvailable_AllowsActivation()
        {
            // Arrange - Wait for cooldown to complete
            player.ActivateBoost();
            player.Update(player.BoostDuration);
            player.Update(player.BoostCooldown); // Wait out cooldown

            // Act
            bool canBoostAgain = player.ActivateBoost();

            // Assert
            Assert.IsTrue(canBoostAgain);
            Assert.IsTrue(player.IsBoosting());
        }

        [Test]
        public void Movement_BoostMultiplier_ConfigurableValue()
        {
            // Arrange
            float customMultiplier = 3.0f;
            player.SetBoostMultiplier(customMultiplier);

            // Assert
            Assert.AreEqual(customMultiplier, player.BoostMultiplier);
        }

        [Test]
        public void Movement_BoostWhileMoving_IncreasesVelocity()
        {
            // Arrange
            var moveInput = new Vector3(0, 0, 1);
            player.ProcessMovementInput(moveInput);
            float normalVelocity = mockRigidbody.Velocity.z;

            // Reset
            mockRigidbody.Velocity = Vector3.zero;
            mockRigidbody.AddForceCalled = false;

            // Act
            player.ActivateBoost();
            player.ProcessMovementInput(moveInput);
            float boostedVelocity = mockRigidbody.Velocity.z;

            // Assert
            Assert.Greater(boostedVelocity, normalVelocity);
        }

        #endregion

        #region Zero-Gravity Physics Tests

        [Test]
        public void Movement_InZeroGravity_MaintainsVelocity()
        {
            // Arrange
            var moveInput = new Vector3(0, 0, 1);
            player.ProcessMovementInput(moveInput);
            Vector3 initialVelocity = mockRigidbody.Velocity;

            // Act - Update without input (should maintain velocity in zero-G)
            player.ProcessMovementInput(Vector3.zero);
            player.Update(0.016f);

            // Assert - Velocity should not decrease (no drag in zero-G)
            Assert.AreEqual(initialVelocity.z, mockRigidbody.Velocity.z);
        }

        [Test]
        public void Movement_WithDrag_DeceleratesOverTime()
        {
            // Arrange
            player.SetDrag(0.1f); // Enable drag
            var moveInput = new Vector3(0, 0, 1);
            player.ProcessMovementInput(moveInput);
            float initialSpeed = mockRigidbody.Velocity.magnitude;

            // Act - Update with drag applied
            for (int i = 0; i < 10; i++)
            {
                player.Update(0.016f);
            }

            float finalSpeed = mockRigidbody.Velocity.magnitude;

            // Assert
            Assert.Less(finalSpeed, initialSpeed);
        }

        [Test]
        public void Movement_RotationalInertia_MaintainsAngularVelocity()
        {
            // Arrange
            var rotationInput = new Vector3(0.5f, 0, 0);
            player.ProcessRotationInput(rotationInput);
            Vector3 initialAngularVelocity = mockRigidbody.AngularVelocity;

            // Act - Update without rotation input
            player.ProcessRotationInput(Vector3.zero);
            player.Update(0.016f);

            // Assert - Angular velocity should persist
            Assert.AreEqual(initialAngularVelocity.x, mockRigidbody.AngularVelocity.x);
        }

        [Test]
        public void Movement_AngularDrag_ReducesRotationOverTime()
        {
            // Arrange
            player.SetAngularDrag(0.1f);
            var rotationInput = new Vector3(0.5f, 0, 0);
            player.ProcessRotationInput(rotationInput);
            float initialAngularSpeed = Mathf.Abs(mockRigidbody.AngularVelocity.x);

            // Act
            for (int i = 0; i < 10; i++)
            {
                player.Update(0.016f);
            }

            float finalAngularSpeed = Mathf.Abs(mockRigidbody.AngularVelocity.x);

            // Assert
            Assert.Less(finalAngularSpeed, initialAngularSpeed);
        }

        #endregion

        #region Player State Management Tests

        [Test]
        public void PlayerController_TakeDamage_ReducesHealth()
        {
            // Arrange
            float initialHealth = player.GetHealth();
            float damage = 25;

            // Act
            player.TakeDamage(damage);

            // Assert
            Assert.AreEqual(initialHealth - damage, player.GetHealth());
        }

        [Test]
        public void PlayerController_HealthZero_EntersDyingState()
        {
            // Arrange
            float lethalDamage = 150;

            // Act
            player.TakeDamage(lethalDamage);

            // Assert
            Assert.AreEqual("dying", player.GetState());
        }

        [Test]
        public void PlayerController_Spawn_ResetsHealthToMax()
        {
            // Arrange
            player.TakeDamage(50);
            float damagedHealth = player.GetHealth();

            // Act
            player.Spawn(Vector3.zero);

            // Assert
            Assert.AreEqual(100, player.GetHealth());
            Assert.Greater(player.GetHealth(), damagedHealth);
        }

        [Test]
        public void PlayerController_InitialState_IsAlive()
        {
            // Assert
            Assert.AreEqual("alive", player.GetState());
        }

        #endregion

        #region Configuration Tests

        [Test]
        public void PlayerController_SetMaxSpeed_AffectsVelocityClamping()
        {
            // Arrange
            player.SetMaxSpeed(75);
            mockRigidbody.Velocity = new Vector3(0, 0, 70);

            // Act
            player.Update(0.016f);

            // Assert
            float speed = mockRigidbody.Velocity.magnitude;
            Assert.LessOrEqual(speed, 75);
        }

        [Test]
        public void PlayerController_SetThrustPower_AffectsAcceleration()
        {
            // Arrange
            float lowThrust = 50;
            float highThrust = 200;

            player.SetThrustPower(lowThrust);
            var moveInput = new Vector3(0, 0, 1);
            player.ProcessMovementInput(moveInput);
            float lowSpeed = mockRigidbody.Velocity.z;

            // Reset
            mockRigidbody.Velocity = Vector3.zero;
            mockRigidbody.AddForceCalled = false;

            player.SetThrustPower(highThrust);
            player.ProcessMovementInput(moveInput);
            float highSpeed = mockRigidbody.Velocity.z;

            // Assert
            Assert.Greater(highSpeed, lowSpeed);
        }

        [Test]
        public void PlayerController_SetRotationSpeed_AffectsTorque()
        {
            // Arrange
            float newRotationSpeed = 360; // degrees/second
            player.SetRotationSpeed(newRotationSpeed);
            var rotationInput = new Vector3(1.0f, 0, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.AreEqual(newRotationSpeed, Mathf.Abs(mockRigidbody.LastTorque.x));
        }

        [Test]
        public void PlayerController_SetDrag_AffectsDeceleration()
        {
            // Arrange
            player.SetDrag(0.5f);

            // Assert
            Assert.AreEqual(0.5f, player.Drag);
        }

        [Test]
        public void PlayerController_SetAngularDrag_AffectsRotationalDeceleration()
        {
            // Arrange
            player.SetAngularDrag(0.3f);

            // Assert
            Assert.AreEqual(0.3f, player.AngularDrag);
        }

        [Test]
        public void PlayerController_SetMaxSpeed_RejectsZero()
        {
            player.SetMaxSpeed(0);
            Assert.AreEqual(50, player.MaxSpeed); // Should remain default
        }

        [Test]
        public void PlayerController_SetMaxSpeed_RejectsNegative()
        {
            player.SetMaxSpeed(-10);
            Assert.AreEqual(50, player.MaxSpeed); // Should remain default
        }

        [Test]
        public void PlayerController_SetThrustPower_RejectsZero()
        {
            player.SetThrustPower(0);
            Assert.AreEqual(100, player.ThrustPower); // Should remain default
        }

        [Test]
        public void PlayerController_SetRotationSpeed_RejectsNegative()
        {
            player.SetRotationSpeed(-50);
            Assert.AreEqual(180, player.RotationSpeed); // Should remain default
        }

        #endregion

        #region Edge Cases Tests

        [Test]
        public void PlayerController_NullInput_DoesNotThrow()
        {
            Assert.DoesNotThrow(() =>
            {
                player.ProcessMovementInput(Vector3.zero);
                player.ProcessRotationInput(Vector3.zero);
            });
        }

        [Test]
        public void PlayerController_NegativeDamage_DoesNotHeal()
        {
            float initialHealth = player.GetHealth();

            player.TakeDamage(-25);

            Assert.AreEqual(initialHealth, player.GetHealth());
        }

        [Test]
        public void PlayerController_HealthAboveMax_ClampsToMax()
        {
            player.TakeDamage(50);
            player.Heal(200); // Try to heal beyond max

            Assert.AreEqual(100, player.GetHealth());
        }

        [Test]
        public void PlayerController_NoRigidbody_UpdateDoesNotThrow()
        {
            var playerNoRb = new PlayerController(null, mockTransform);

            Assert.DoesNotThrow(() =>
            {
                playerNoRb.Update(0.016f);
            });
        }

        [Test]
        public void PlayerController_NoRigidbody_ProcessInputDoesNotThrow()
        {
            var playerNoRb = new PlayerController(null, mockTransform);

            Assert.DoesNotThrow(() =>
            {
                playerNoRb.ProcessMovementInput(new Vector3(1, 0, 0));
                playerNoRb.ProcessRotationInput(new Vector3(0.5f, 0, 0));
            });
        }

        [Test]
        public void Movement_ZeroRotationInput_NoTorqueApplied()
        {
            // Arrange
            var rotationInput = Vector3.zero;

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsFalse(mockRigidbody.AddTorqueCalled);
        }

        [Test]
        public void Movement_BoostWhileDead_DoesNotActivate()
        {
            // Arrange
            player.TakeDamage(150); // Kill player
            Assert.AreEqual("dying", player.GetState());

            // Act
            bool activated = player.ActivateBoost();

            // Assert
            Assert.IsFalse(activated);
            Assert.IsFalse(player.IsBoosting());
        }

        [Test]
        public void Movement_VerySmallInput_RespectedNotIgnored()
        {
            // Arrange
            var rotationInput = new Vector3(0.01f, 0, 0);

            // Act
            player.ProcessRotationInput(rotationInput);

            // Assert
            Assert.IsTrue(mockRigidbody.AddTorqueCalled);
        }

        #endregion

        #region Performance Tests

        [Test]
        public void PlayerController_1000Updates_CompletesFast()
        {
            var moveInput = new Vector3(0.5f, 0.5f, 0.5f);

            float startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < 1000; i++)
            {
                player.ProcessMovementInput(moveInput);
                player.Update(0.016f);
            }

            float duration = (Time.realtimeSinceStartup - startTime) * 1000; // Convert to ms
            Assert.Less(duration, 50); // Should complete in <50ms
        }

        [Test]
        public void PlayerController_1000RotationUpdates_CompletesFast()
        {
            var rotationInput = new Vector3(0.5f, 0.3f, 0.2f);

            float startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < 1000; i++)
            {
                player.ProcessRotationInput(rotationInput);
                player.Update(0.016f);
            }

            float duration = (Time.realtimeSinceStartup - startTime) * 1000;
            Assert.Less(duration, 50); // Should complete in <50ms
        }

        [Test]
        public void PlayerController_BoostActivation_NoPerformanceDegradation()
        {
            var moveInput = new Vector3(0.5f, 0.5f, 0.5f);

            float startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < 1000; i++)
            {
                if (i % 100 == 0) player.ActivateBoost();
                player.ProcessMovementInput(moveInput);
                player.Update(0.016f);
            }

            float duration = (Time.realtimeSinceStartup - startTime) * 1000;
            Assert.Less(duration, 50);
        }

        #endregion
    }

    #region Mock Classes

    /// <summary>
    /// Mock Rigidbody for testing - implements IRigidbodyWrapper for zero-reflection performance
    /// </summary>
    public class MockRigidbody : HiveAsteroids.IRigidbodyWrapper
    {
        public Vector3 Velocity { get; set; }
        public Vector3 AngularVelocity { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public bool AddForceCalled { get; set; }
        public bool AddTorqueCalled { get; set; }
        public Vector3 LastForce { get; private set; }
        public Vector3 LastTorque { get; private set; }

        public MockRigidbody()
        {
            Velocity = Vector3.zero;
            AngularVelocity = Vector3.zero;
            Position = Vector3.zero;
            Rotation = Quaternion.identity;
        }

        public void AddForce(Vector3 force)
        {
            AddForceCalled = true;
            LastForce = force;
            // Simulate force application
            Velocity += force * 0.1f;
        }

        public void AddTorque(Vector3 torque)
        {
            AddTorqueCalled = true;
            LastTorque = torque;
            // Simulate torque application
            AngularVelocity += torque * 0.01f;
        }
    }

    /// <summary>
    /// Mock Transform for testing - implements ITransformWrapper
    /// </summary>
    public class MockTransform : HiveAsteroids.ITransformWrapper
    {
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public Vector3 Forward => Rotation * Vector3.forward;
        public Vector3 Up => Rotation * Vector3.up;
        public Vector3 Right => Rotation * Vector3.right;

        public MockTransform()
        {
            Position = Vector3.zero;
            Rotation = Quaternion.identity;
        }
    }

    #endregion
}
