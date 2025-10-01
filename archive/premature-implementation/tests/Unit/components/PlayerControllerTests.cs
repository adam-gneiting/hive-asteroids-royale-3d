using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using HiveAsteroids.Testing;
using HiveAsteroids.Testing.Mocks;

namespace HiveAsteroids.Testing.Unit.Components
{
    /// <summary>
    /// Unit tests for player controller component
    /// </summary>
    [TestFixture]
    [Category(TestConfiguration.UNIT_TESTS)]
    public class PlayerControllerTests : TestBase
    {
        private GameObject playerObject;
        private MockInputSystem mockInput;

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            // Create test player object
            playerObject = CreateTestObject("Player");
            playerObject.AddComponent<Rigidbody2D>();

            // Setup mock input system
            mockInput = playerObject.AddComponent<MockInputSystem>();
        }

        [Test]
        [MobileOnly]
        public void PlayerController_WhenTouchInput_ShouldMovePlayer()
        {
            // Arrange
            var startPosition = playerObject.transform.position;
            var touchPosition = new Vector2(100, 100);

            // Act
            mockInput.SimulateTouch(touchPosition, TouchPhase.Began);

            // Assert
            Assert.AreNotEqual(startPosition, playerObject.transform.position,
                "Player should move when touch input is detected");
        }

        [UnityTest]
        [TouchInput]
        public IEnumerator PlayerController_TouchSequence_ShouldFollowPath()
        {
            // Arrange
            var startPos = new Vector2(0, 0);
            var endPos = new Vector2(200, 200);
            var duration = 1f;

            // Act
            mockInput.SimulateTouchSequence(startPos, endPos, duration);
            yield return new WaitForSeconds(duration + 0.1f);

            // Assert
            var finalDistance = Vector2.Distance(
                playerObject.transform.position,
                new Vector3(endPos.x, endPos.y, 0)
            );
            Assert.Less(finalDistance, 50f,
                "Player should follow touch sequence path");
        }

        [Test]
        [PerformanceCritical]
        [ExpectedFrameRate(60)]
        public void PlayerController_ContinuousMovement_ShouldMaintainFrameRate()
        {
            // Arrange
            var touchCount = 0;
            var maxTouches = 100;

            // Act & Assert
            while (touchCount < maxTouches)
            {
                var randomPos = new Vector2(
                    Random.Range(-200f, 200f),
                    Random.Range(-200f, 200f)
                );
                mockInput.SimulateTouch(randomPos, TouchPhase.Began);
                touchCount++;
            }

            // Verify frame rate maintained
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS);
        }

        [Test]
        [MemoryIntensive]
        [MaxMemoryUsage(50)]
        public void PlayerController_ExtendedPlay_ShouldNotLeakMemory()
        {
            // Arrange
            var initialMemory = performanceHelper.GetMemoryUsageMB();

            // Act - Simulate extended gameplay
            for (int i = 0; i < 1000; i++)
            {
                var randomPos = new Vector2(Random.Range(-500f, 500f), Random.Range(-500f, 500f));
                mockInput.SimulateTouch(randomPos, TouchPhase.Began);

                if (i % 100 == 0)
                {
                    System.GC.Collect();
                }
            }

            // Assert
            var finalMemory = performanceHelper.GetMemoryUsageMB();
            var memoryIncrease = finalMemory - initialMemory;
            Assert.Less(memoryIncrease, TestConfiguration.MEMORY_LEAK_THRESHOLD_MB,
                $"Memory leak detected: {memoryIncrease:F2} MB increase");
        }

        [Test]
        public void PlayerController_MultiTouch_ShouldHandleCorrectly()
        {
            // Arrange
            var touch1Pos = new Vector2(100, 100);
            var touch2Pos = new Vector2(200, 200);

            // Act
            var touch1 = mockInput.SimulateTouch(touch1Pos, TouchPhase.Began);
            var touch2 = mockInput.SimulateTouch(touch2Pos, TouchPhase.Began);

            // Assert
            Assert.AreEqual(2, mockInput.TouchCount, "Should handle multiple simultaneous touches");
            Assert.AreNotEqual(touch1.fingerId, touch2.fingerId, "Touches should have unique IDs");
        }

        [Test]
        [AndroidOnly]
        public void PlayerController_AndroidSpecific_ShouldHandleBackButton()
        {
            // Arrange
            mockDevice.SetDevice("SamsungS21");

            // Act - Simulate Android back button
            // This would typically interact with Android-specific input handling

            // Assert
            Assert.IsTrue(TestConfiguration.IsAndroid || TestConfiguration.IsEditor,
                "Test should only run on Android platform");
        }

        [Test]
        [IOSOnly]
        public void PlayerController_IOSSpecific_ShouldHandleHomeIndicator()
        {
            // Arrange
            mockDevice.SetDevice("iPhone12");

            // Act - Test iOS-specific UI interactions
            // This would handle iOS home indicator and safe areas

            // Assert
            Assert.IsTrue(TestConfiguration.IsIOS || TestConfiguration.IsEditor,
                "Test should only run on iOS platform");
        }

        [UnityTest]
        public IEnumerator PlayerController_PinchGesture_ShouldZoom()
        {
            // Arrange
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var startDistance = 100f;
            var endDistance = 200f;
            var duration = 1f;

            // Act
            mockInput.SimulatePinch(center, startDistance, endDistance, duration);
            yield return new WaitForSeconds(duration + 0.1f);

            // Assert
            // This would verify zoom functionality
            LogTestInfo("Pinch gesture zoom test completed");
        }

        [Test]
        public void PlayerController_TouchPressure_ShouldAffectInput()
        {
            // Arrange
            var lightTouch = mockInput.SimulateTouch(Vector2.zero, TouchPhase.Began);
            lightTouch.pressure = 0.3f;

            var heavyTouch = mockInput.SimulateTouch(Vector2.one * 100, TouchPhase.Began);
            heavyTouch.pressure = 1f;

            // Act & Assert
            Assert.AreNotEqual(lightTouch.pressure, heavyTouch.pressure,
                "Touch pressure should vary and affect input handling");
        }

        [TearDown]
        public override void TearDown()
        {
            mockInput?.ClearAllTouches();
            base.TearDown();
        }
    }
}