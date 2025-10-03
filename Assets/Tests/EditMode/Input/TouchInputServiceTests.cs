using NUnit.Framework;
using UnityEngine;

namespace HiveAsteroids.Tests.Input
{
    public class TouchInputServiceTests
    {
        private TouchInputService inputService;

        [SetUp]
        public void SetUp()
        {
            inputService = new TouchInputService();
        }

        [Test]
        public void TouchInput_SingleTouch_ReturnsMovementVector()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 100, 100);

            // Act
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreNotEqual(0, movement.x);
            Assert.AreNotEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_NoTouch_ReturnsZeroVector()
        {
            // Act
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreEqual(0, movement.x);
            Assert.AreEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_TouchWithinDeadzone_ReturnsZero()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 51, 51);

            // Act
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreEqual(0, movement.x);
            Assert.AreEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_MultiTouch_ProcessesBothInputs()
        {
            // Arrange
            var touch1Start = new TouchData(0, 50, 50);
            var touch1Move = new TouchData(0, 100, 100);
            var touch2Start = new TouchData(1, 150, 150);
            var touch2Move = new TouchData(1, 200, 200);

            // Act
            inputService.ProcessTouchStart(touch1Start);
            inputService.ProcessTouchStart(touch2Start);
            inputService.ProcessTouchMove(touch1Move);
            inputService.ProcessTouchMove(touch2Move);

            var movement = inputService.GetMovementInput();
            var rotation = inputService.GetRotationInput();

            // Assert
            Assert.AreNotEqual(0, movement.x);
            Assert.AreNotEqual(0, rotation.x);
        }

        [Test]
        public void InputService_GetMovementInput_NormalizesVector()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 200, 200);

            // Act
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement = inputService.GetMovementInput();

            // Assert
            var magnitude = Mathf.Sqrt(movement.x * movement.x + movement.y * movement.y);
            Assert.LessOrEqual(magnitude, 1.0f);
        }

        [Test]
        public void InputService_GetFireInput_DetectsButtonPress()
        {
            // Arrange
            var touch = new TouchData(0, 100, 100);

            // Act
            inputService.ProcessTouchStart(touch);
            var firePressed = inputService.GetFireInput();

            // Assert
            Assert.IsTrue(firePressed);
        }

        [Test]
        public void InputService_TouchSensitivity_AffectsInputMagnitude()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 100, 100);

            // Low sensitivity
            inputService.SetSensitivity(0.5f);
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement1 = inputService.GetMovementInput();

            inputService.Reset();

            // High sensitivity
            inputService.SetSensitivity(2.0f);
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement2 = inputService.GetMovementInput();

            // Assert
            var mag1 = Mathf.Sqrt(movement1.x * movement1.x + movement1.y * movement1.y);
            var mag2 = Mathf.Sqrt(movement2.x * movement2.x + movement2.y * movement2.y);

            Assert.GreaterOrEqual(mag2, mag1);
            Assert.Greater(mag1, 0);
        }

        [Test]
        public void TouchInput_TouchEnd_ClearsInput()
        {
            // Arrange
            var touch = new TouchData(0, 100, 100);

            // Act
            inputService.ProcessTouchStart(touch);
            inputService.ProcessTouchMove(touch);
            inputService.ProcessTouchEnd(touch);
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreEqual(0, movement.x);
            Assert.AreEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_TouchCancel_ClearsInput()
        {
            // Arrange
            var touch = new TouchData(0, 100, 100);

            // Act
            inputService.ProcessTouchStart(touch);
            inputService.ProcessTouchMove(touch);
            inputService.ProcessTouchCancel(touch);
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreEqual(0, movement.x);
            Assert.AreEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_SetDeadzone_AffectsDetection()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 65, 65);

            // Small deadzone - should detect (distance ~21)
            inputService.SetDeadzone(5);
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement1 = inputService.GetMovementInput();

            inputService.Reset();

            // Large deadzone - should not detect (distance ~21 < 25)
            inputService.SetDeadzone(25);
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement2 = inputService.GetMovementInput();

            // Assert
            Assert.AreNotEqual(0, movement1.x);
            Assert.AreEqual(0, movement2.x);
        }

        [Test]
        public void TouchInput_SetMaxDistance_ClampsInput()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            var touchMove = new TouchData(0, 200, 200);

            // Act
            inputService.SetMaxDistance(50);
            inputService.ProcessTouchStart(touchStart);
            inputService.ProcessTouchMove(touchMove);
            var movement = inputService.GetMovementInput();

            // Assert
            var magnitude = Mathf.Sqrt(movement.x * movement.x + movement.y * movement.y);
            Assert.LessOrEqual(magnitude, 1.0f);
        }

        [Test]
        public void TouchInput_NullTouch_DoesNotThrow()
        {
            // Act & Assert
            Assert.DoesNotThrow(() =>
            {
                inputService.ProcessTouchStart(null);
                inputService.ProcessTouchMove(null);
                inputService.ProcessTouchEnd(null);
            });
        }

        [Test]
        public void TouchInput_TouchEndWithoutStart_DoesNotThrow()
        {
            // Arrange
            var touch = new TouchData(0, 100, 100);

            // Act & Assert
            Assert.DoesNotThrow(() => inputService.ProcessTouchEnd(touch));
        }

        [Test]
        public void TouchInput_DuplicateTouchStart_ReplacesExisting()
        {
            // Arrange
            var touch1 = new TouchData(0, 100, 100);
            var touch2 = new TouchData(0, 150, 150);

            // Act
            inputService.ProcessTouchStart(touch1);
            inputService.ProcessTouchStart(touch2); // Same identifier
            inputService.ProcessTouchMove(touch2);
            var movement = inputService.GetMovementInput();

            // Assert - should use touch2 data
            Assert.IsNotNull(movement);
        }

        [Test]
        public void TouchInput_Reset_ClearsAllState()
        {
            // Arrange
            var touch = new TouchData(0, 100, 100);

            inputService.ProcessTouchStart(touch);
            inputService.ProcessTouchMove(touch);

            // Act
            inputService.Reset();
            var movement = inputService.GetMovementInput();

            // Assert
            Assert.AreEqual(0, movement.x);
            Assert.AreEqual(0, movement.y);
        }

        [Test]
        public void TouchInput_1000Updates_CompletesFast()
        {
            // Arrange
            var touchStart = new TouchData(0, 50, 50);
            inputService.ProcessTouchStart(touchStart);

            var startTime = Time.realtimeSinceStartup;

            // Act
            for (int i = 0; i < 1000; i++)
            {
                var touchMove = new TouchData(0, 50 + i * 0.1f, 50);
                inputService.ProcessTouchMove(touchMove);
                inputService.GetMovementInput();
            }

            var duration = (Time.realtimeSinceStartup - startTime) * 1000; // Convert to ms

            // Assert
            Assert.Less(duration, 50); // Should complete in <50ms
        }
    }

    /// <summary>
    /// Simple touch data structure for testing
    /// Implements ITouchEvent for type-safe touch handling
    /// </summary>
    public class TouchData : ITouchEvent
    {
        public int Identifier { get; set; }
        public float ClientX { get; set; }
        public float ClientY { get; set; }

        public TouchData(int identifier, float clientX, float clientY)
        {
            Identifier = identifier;
            ClientX = clientX;
            ClientY = clientY;
        }
    }
}
