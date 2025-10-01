using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using HiveAsteroids.Testing;
using HiveAsteroids.Testing.Mocks;

namespace HiveAsteroids.Testing.Integration
{
    /// <summary>
    /// Integration tests for game systems working together
    /// </summary>
    [TestFixture]
    [Category(TestConfiguration.INTEGRATION_TESTS)]
    public class GameSystemIntegrationTests : TestBase
    {
        private GameObject gameManager;
        private GameObject player;
        private GameObject enemySpawner;

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            // Setup core game objects for integration testing
            gameManager = CreateTestObject("GameManager");
            player = CreateTestObject("Player");
            enemySpawner = CreateTestObject("EnemySpawner");

            // Add basic components
            player.AddComponent<Rigidbody2D>();
            player.AddComponent<Collider2D>();
        }

        [UnityTest]
        [Integration]
        public IEnumerator Integration_PlayerInputToMovement_ShouldWork()
        {
            // Arrange
            var mockInput = player.AddComponent<MockInputSystem>();
            var initialPosition = player.transform.position;
            var targetPosition = new Vector2(5f, 5f);

            // Act - Simulate touch input sequence
            mockInput.SimulateTouchSequence(Vector2.zero, targetPosition, 1f);
            yield return new WaitForSeconds(1.5f);

            // Assert
            var finalPosition = player.transform.position;
            var distance = Vector2.Distance(initialPosition, finalPosition);

            Assert.Greater(distance, 1f, "Player should move in response to touch input");
            LogTestInfo($"Player moved {distance:F2} units from input");
        }

        [UnityTest]
        [Integration]
        [PerformanceCritical]
        public IEnumerator Integration_EnemySpawningAndMovement_ShouldMaintainPerformance()
        {
            // Arrange
            var spawnedEnemies = new List<GameObject>();
            var maxEnemies = 20;

            using (Measure.Frames().Scope("EnemySystemIntegration"))
            {
                // Act - Spawn enemies over time and make them move toward player
                for (int wave = 0; wave < 5; wave++)
                {
                    // Spawn wave of enemies
                    for (int i = 0; i < 4 && spawnedEnemies.Count < maxEnemies; i++)
                    {
                        var enemy = CreateTestObject($"Enemy_{wave}_{i}");
                        enemy.transform.position = new Vector3(
                            Random.Range(-10f, 10f),
                            Random.Range(8f, 12f),
                            0
                        );
                        enemy.AddComponent<Rigidbody2D>();
                        spawnedEnemies.Add(enemy);
                    }

                    // Move all enemies toward player for this wave
                    for (int frame = 0; frame < 60; frame++) // 1 second per wave
                    {
                        foreach (var enemy in spawnedEnemies)
                        {
                            if (enemy != null)
                            {
                                var direction = (player.transform.position - enemy.transform.position).normalized;
                                enemy.transform.position += direction * 2f * Time.deltaTime;
                            }
                        }
                        yield return null;
                    }
                }

                // Continue movement for final verification
                for (int frame = 0; frame < 60; frame++)
                {
                    foreach (var enemy in spawnedEnemies)
                    {
                        if (enemy != null)
                        {
                            var direction = (player.transform.position - enemy.transform.position).normalized;
                            enemy.transform.position += direction * 1f * Time.deltaTime;
                        }
                    }
                    yield return null;
                }
            }

            // Assert
            Assert.AreEqual(maxEnemies, spawnedEnemies.Count, "Should spawn correct number of enemies");
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS - 10); // Allow performance tolerance

            // Cleanup
            foreach (var enemy in spawnedEnemies)
            {
                if (enemy != null) Object.DestroyImmediate(enemy);
            }
        }

        [UnityTest]
        [Integration]
        public IEnumerator Integration_CollisionDetectionAndResponse_ShouldWork()
        {
            // Arrange
            var projectile = CreateTestObject("Projectile");
            var enemy = CreateTestObject("Enemy");

            projectile.AddComponent<SphereCollider>();
            projectile.AddComponent<Rigidbody>();

            enemy.AddComponent<BoxCollider>();
            enemy.AddComponent<Rigidbody>();

            // Position objects for collision
            projectile.transform.position = new Vector3(0, -5, 0);
            enemy.transform.position = new Vector3(0, 5, 0);

            var collisionDetected = false;

            // Add collision detection script
            var collisionDetector = projectile.AddComponent<TestCollisionDetector>();
            collisionDetector.OnCollisionDetected += () => collisionDetected = true;

            // Act - Move projectile toward enemy
            var rb = projectile.GetComponent<Rigidbody>();
            rb.velocity = Vector3.up * 10f;

            // Wait for collision
            float timeout = 2f;
            float elapsed = 0f;
            while (!collisionDetected && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Assert
            Assert.IsTrue(collisionDetected, "Collision should be detected between projectile and enemy");
            Assert.Less(elapsed, timeout, "Collision should occur within reasonable time");

            LogTestInfo($"Collision detected after {elapsed:F2} seconds");
        }

        [UnityTest]
        [Integration]
        [MemoryIntensive]
        public IEnumerator Integration_AudioAndVisualEffects_ShouldNotLeakMemory()
        {
            // Arrange
            var initialMemory = performanceHelper.GetMemoryUsageMB();
            var effectsSpawned = 0;
            var maxEffects = 50;

            // Act - Spawn audio/visual effects
            for (int i = 0; i < maxEffects; i++)
            {
                // Create visual effect
                var effectObject = CreateTestObject($"Effect_{i}");
                var particleSystem = effectObject.AddComponent<ParticleSystem>();

                var main = particleSystem.main;
                main.duration = 0.5f;
                main.maxParticles = 50;

                particleSystem.Play();

                // Create audio effect
                var audioSource = effectObject.AddComponent<AudioSource>();
                var audioClip = AudioClip.Create($"TestClip_{i}", 1000, 1, 22050, false);
                audioSource.clip = audioClip;
                audioSource.Play();

                effectsSpawned++;

                // Wait every 10 effects
                if (i % 10 == 0)
                {
                    yield return new WaitForSeconds(0.1f);
                }
            }

            // Wait for effects to complete
            yield return new WaitForSeconds(1f);

            // Force cleanup
            var effectObjects = GameObject.FindGameObjectsWithTag("TestObject");
            foreach (var obj in effectObjects)
            {
                if (obj.name.StartsWith("Effect_"))
                {
                    Object.DestroyImmediate(obj);
                }
            }

            yield return new WaitForSeconds(0.5f);
            Resources.UnloadUnusedAssets();
            System.GC.Collect();
            yield return new WaitForSeconds(0.5f);

            // Assert
            var finalMemory = performanceHelper.GetMemoryUsageMB();
            var memoryIncrease = finalMemory - initialMemory;

            Assert.AreEqual(maxEffects, effectsSpawned, "Should spawn all planned effects");
            Assert.Less(memoryIncrease, TestConfiguration.MEMORY_LEAK_THRESHOLD_MB * 2,
                $"Memory increase {memoryIncrease:F2} MB should be minimal after cleanup");

            LogTestInfo($"Audio/Visual effects test completed. Memory change: {memoryIncrease:F2} MB");
        }

        [UnityTest]
        [Integration]
        [TouchInput]
        public IEnumerator Integration_TouchInputToGameplay_ShouldBeResponsive()
        {
            // Arrange
            var mockInput = gameManager.AddComponent<MockInputSystem>();
            var responseTimes = new List<float>();
            var testTouches = 10;

            // Act - Test touch responsiveness
            for (int i = 0; i < testTouches; i++)
            {
                var touchStartTime = Time.realtimeSinceStartup;
                var touchPosition = new Vector2(
                    Random.Range(100f, Screen.width - 100f),
                    Random.Range(100f, Screen.height - 100f)
                );

                // Simulate touch
                mockInput.SimulateTouch(touchPosition, TouchPhase.Began);

                // Simulate game response processing
                yield return null; // Wait one frame for processing

                var responseTime = (Time.realtimeSinceStartup - touchStartTime) * 1000f; // Convert to ms
                responseTimes.Add(responseTime);

                // Clear touch
                mockInput.ClearAllTouches();

                yield return new WaitForSeconds(0.1f);
            }

            // Assert
            var averageResponseTime = responseTimes.Average();
            var maxResponseTime = responseTimes.Max();

            Assert.Less(averageResponseTime, TestConfiguration.TOUCH_RESPONSE_THRESHOLD_MS,
                $"Average touch response time {averageResponseTime:F2}ms should be under {TestConfiguration.TOUCH_RESPONSE_THRESHOLD_MS}ms");

            Assert.Less(maxResponseTime, TestConfiguration.TOUCH_RESPONSE_THRESHOLD_MS * 2,
                $"Maximum touch response time {maxResponseTime:F2}ms should be reasonable");

            LogTestInfo($"Touch responsiveness test completed. Average: {averageResponseTime:F2}ms, Max: {maxResponseTime:F2}ms");
        }

        [UnityTest]
        [Integration]
        [MobileOnly]
        public IEnumerator Integration_CompleteGameFlow_ShouldWork()
        {
            // Arrange - Complete game flow simulation
            var mockInput = gameManager.AddComponent<MockInputSystem>();
            var gameObjects = new List<GameObject>();

            LogTestInfo("Starting complete game flow integration test");

            // Act - Simulate complete game session

            // 1. Game Start
            yield return new WaitForSeconds(0.1f);
            LogTestInfo("Game started");

            // 2. Player spawning and initial setup
            player.transform.position = Vector3.zero;
            gameObjects.Add(player);

            // 3. Enemy spawning
            for (int i = 0; i < 5; i++)
            {
                var enemy = CreateTestObject($"GameFlowEnemy_{i}");
                enemy.transform.position = new Vector3(
                    Random.Range(-5f, 5f),
                    Random.Range(3f, 7f),
                    0
                );
                gameObjects.Add(enemy);
            }

            // 4. Gameplay simulation (60 frames = 1 second)
            for (int frame = 0; frame < 60; frame++)
            {
                // Player input
                if (frame % 10 == 0)
                {
                    var touchPos = new Vector2(Random.Range(0, Screen.width), Random.Range(0, Screen.height));
                    mockInput.SimulateTouch(touchPos, TouchPhase.Began);
                }

                // Enemy movement
                foreach (var enemy in gameObjects)
                {
                    if (enemy != null && enemy.name.StartsWith("GameFlowEnemy"))
                    {
                        enemy.transform.position += Vector3.down * 2f * Time.deltaTime;
                    }
                }

                yield return null;
            }

            // 5. Game end simulation
            yield return new WaitForSeconds(0.2f);
            LogTestInfo("Game flow completed");

            // Assert
            Assert.IsNotNull(player, "Player should exist throughout game flow");
            Assert.AreEqual(6, gameObjects.Count, "Should maintain all game objects during flow"); // Player + 5 enemies

            // Verify frame rate maintained during gameplay
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS - 15); // Allow generous tolerance for complex test

            // Cleanup
            foreach (var obj in gameObjects)
            {
                if (obj != null && obj != player) // Don't destroy player (handled by base class)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            LogTestInfo("Complete game flow integration test passed");
        }
    }

    /// <summary>
    /// Helper component for collision detection testing
    /// </summary>
    public class TestCollisionDetector : MonoBehaviour
    {
        public System.Action OnCollisionDetected;

        private void OnCollisionEnter(Collision collision)
        {
            OnCollisionDetected?.Invoke();
        }

        private void OnTriggerEnter(Collider other)
        {
            OnCollisionDetected?.Invoke();
        }
    }
}