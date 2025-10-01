using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using Unity.PerformanceTesting;
using HiveAsteroids.Testing;

namespace HiveAsteroids.Testing.Performance.CPU
{
    /// <summary>
    /// CPU performance tests for mobile optimization
    /// </summary>
    [TestFixture]
    [Category(TestConfiguration.PERFORMANCE_TESTS)]
    public class CPUPerformanceTests : PerformanceTestBase
    {
        [UnityTest]
        [Performance]
        [PerformanceCritical]
        public IEnumerator CPUPerformance_ObjectPooling_ShouldMaintainFrameRate()
        {
            // Arrange
            var poolSize = 100;
            var objectPool = new Stack<GameObject>();
            var activeObjects = new List<GameObject>();

            // Pre-populate pool
            for (int i = 0; i < poolSize; i++)
            {
                var obj = CreateTestObject($"PooledObject_{i}");
                obj.SetActive(false);
                objectPool.Push(obj);
            }

            using (Measure.Frames().Scope("ObjectPoolingFrameRate"))
            {
                // Act - Simulate rapid object spawning/despawning
                for (int frame = 0; frame < 300; frame++) // 5 seconds at 60 FPS
                {
                    // Spawn objects
                    if (objectPool.Count > 0 && Random.value > 0.3f)
                    {
                        var obj = objectPool.Pop();
                        obj.SetActive(true);
                        obj.transform.position = new Vector3(
                            Random.Range(-10f, 10f),
                            Random.Range(-10f, 10f),
                            0
                        );
                        activeObjects.Add(obj);
                    }

                    // Return objects to pool
                    for (int i = activeObjects.Count - 1; i >= 0; i--)
                    {
                        if (Random.value > 0.8f)
                        {
                            var obj = activeObjects[i];
                            obj.SetActive(false);
                            activeObjects.RemoveAt(i);
                            objectPool.Push(obj);
                        }
                    }

                    yield return null;
                }
            }

            // Assert frame rate maintained
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS - 5); // Allow 5 FPS tolerance
        }

        [Test]
        [Performance]
        public void CPUPerformance_VectorOperations_ShouldBeOptimal()
        {
            var iterations = 100000;
            var vectors = new Vector3[iterations];

            // Initialize test data
            for (int i = 0; i < iterations; i++)
            {
                vectors[i] = new Vector3(
                    Random.Range(-100f, 100f),
                    Random.Range(-100f, 100f),
                    Random.Range(-100f, 100f)
                );
            }

            using (Measure.Method(() =>
            {
                // Perform common vector operations
                for (int i = 0; i < iterations; i++)
                {
                    var normalized = vectors[i].normalized;
                    var magnitude = vectors[i].magnitude;
                    var cross = Vector3.Cross(vectors[i], Vector3.up);
                    var dot = Vector3.Dot(vectors[i], Vector3.forward);
                }
            }).SampleGroup("VectorOperations").MeasurementCount(10).Run())
            {
                // Measurement handled by Performance Testing framework
            }
        }

        [UnityTest]
        [Performance]
        public IEnumerator CPUPerformance_CollisionDetection_ShouldScale()
        {
            // Arrange
            var objectCount = 50;
            var testObjects = new List<GameObject>();

            for (int i = 0; i < objectCount; i++)
            {
                var obj = CreateTestObject($"CollisionObject_{i}");
                obj.AddComponent<SphereCollider>();
                obj.AddComponent<Rigidbody>();

                // Spread objects in space
                obj.transform.position = new Vector3(
                    Random.Range(-20f, 20f),
                    Random.Range(-20f, 20f),
                    Random.Range(-20f, 20f)
                );

                testObjects.Add(obj);
            }

            using (Measure.Frames().Scope("CollisionDetectionFrameRate"))
            {
                // Act - Move objects to trigger collision detection
                for (int frame = 0; frame < 180; frame++) // 3 seconds
                {
                    foreach (var obj in testObjects)
                    {
                        var rb = obj.GetComponent<Rigidbody>();
                        rb.AddForce(new Vector3(
                            Random.Range(-5f, 5f),
                            Random.Range(-5f, 5f),
                            Random.Range(-5f, 5f)
                        ));
                    }

                    yield return new WaitForFixedUpdate();
                }
            }

            // Cleanup
            foreach (var obj in testObjects)
            {
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        [Performance]
        [MobileOnly]
        public void CPUPerformance_StringOperations_ShouldBeEfficient()
        {
            var iterations = 10000;

            // Test inefficient string concatenation
            using (Measure.Method(() =>
            {
                string result = "";
                for (int i = 0; i < 100; i++)
                {
                    result += $"Item_{i}_";
                }
            }).SampleGroup("StringConcatenation").MeasurementCount(10).Run())
            {
                // Inefficient method measurement
            }

            // Test efficient StringBuilder approach
            using (Measure.Method(() =>
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 100; i++)
                {
                    sb.Append($"Item_{i}_");
                }
                var result = sb.ToString();
            }).SampleGroup("StringBuilder").MeasurementCount(10).Run())
            {
                // Efficient method measurement
            }
        }

        [UnityTest]
        [Performance]
        public IEnumerator CPUPerformance_ParticleSystem_ShouldMaintainFrameRate()
        {
            // Arrange
            var particleObject = CreateTestObject("ParticleSystem");
            var ps = particleObject.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.maxParticles = 1000;
            main.startLifetime = 2f;
            main.startSpeed = 10f;

            var emission = ps.emission;
            emission.rateOverTime = 500f;

            using (Measure.Frames().Scope("ParticleSystemFrameRate"))
            {
                // Act - Run particle system
                ps.Play();

                for (int frame = 0; frame < 240; frame++) // 4 seconds
                {
                    // Occasionally burst more particles
                    if (frame % 60 == 0)
                    {
                        ps.Emit(100);
                    }

                    yield return null;
                }

                ps.Stop();
            }

            // Assert
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS - 10); // Allow more tolerance for particles
        }

        [Test]
        [Performance]
        public void CPUPerformance_ArrayOperations_ShouldBeOptimal()
        {
            var arraySize = 100000;
            var intArray = new int[arraySize];
            var floatArray = new float[arraySize];

            // Initialize arrays
            for (int i = 0; i < arraySize; i++)
            {
                intArray[i] = Random.Range(0, 1000);
                floatArray[i] = Random.Range(0f, 1000f);
            }

            // Test array sorting
            using (Measure.Method(() =>
            {
                var testArray = new int[arraySize];
                System.Array.Copy(intArray, testArray, arraySize);
                System.Array.Sort(testArray);
            }).SampleGroup("ArraySort").MeasurementCount(5).Run())
            {
                // Sorting performance measurement
            }

            // Test LINQ operations
            using (Measure.Method(() =>
            {
                var result = floatArray.Where(x => x > 500f).Sum();
            }).SampleGroup("LinqOperations").MeasurementCount(10).Run())
            {
                // LINQ performance measurement
            }

            // Test manual loop operations
            using (Measure.Method(() =>
            {
                float sum = 0f;
                for (int i = 0; i < floatArray.Length; i++)
                {
                    if (floatArray[i] > 500f)
                    {
                        sum += floatArray[i];
                    }
                }
            }).SampleGroup("ManualLoop").MeasurementCount(10).Run())
            {
                // Manual loop performance measurement
            }
        }

        [UnityTest]
        [Performance]
        [PerformanceCritical]
        public IEnumerator CPUPerformance_GameplaySimulation_ShouldMaintainTarget()
        {
            // Arrange - Create a mini game simulation
            var playerObject = CreateTestObject("Player");
            var enemies = new List<GameObject>();
            var projectiles = new List<GameObject>();

            // Create enemies
            for (int i = 0; i < 20; i++)
            {
                var enemy = CreateTestObject($"Enemy_{i}");
                enemy.transform.position = new Vector3(
                    Random.Range(-15f, 15f),
                    Random.Range(-15f, 15f),
                    0
                );
                enemies.Add(enemy);
            }

            using (Measure.Frames().Scope("GameplaySimulationFrameRate"))
            {
                // Act - Simulate gameplay for 5 seconds
                for (int frame = 0; frame < 300; frame++)
                {
                    // Move player
                    playerObject.transform.position += new Vector3(
                        Mathf.Sin(Time.time) * 0.1f,
                        Mathf.Cos(Time.time) * 0.1f,
                        0
                    );

                    // Move enemies toward player
                    foreach (var enemy in enemies)
                    {
                        if (enemy != null)
                        {
                            var direction = (playerObject.transform.position - enemy.transform.position).normalized;
                            enemy.transform.position += direction * 2f * Time.deltaTime;
                            enemy.transform.Rotate(0, 0, 90f * Time.deltaTime);
                        }
                    }

                    // Spawn projectiles occasionally
                    if (frame % 10 == 0)
                    {
                        var projectile = CreateTestObject($"Projectile_{frame}");
                        projectile.transform.position = playerObject.transform.position;
                        projectiles.Add(projectile);
                    }

                    // Move projectiles
                    for (int i = projectiles.Count - 1; i >= 0; i--)
                    {
                        if (projectiles[i] != null)
                        {
                            projectiles[i].transform.position += Vector3.up * 10f * Time.deltaTime;

                            // Destroy projectiles that go too far
                            if (projectiles[i].transform.position.y > 20f)
                            {
                                Object.DestroyImmediate(projectiles[i]);
                                projectiles.RemoveAt(i);
                            }
                        }
                    }

                    // Basic collision detection
                    foreach (var projectile in projectiles)
                    {
                        if (projectile == null) continue;

                        foreach (var enemy in enemies)
                        {
                            if (enemy == null) continue;

                            var distance = Vector3.Distance(projectile.transform.position, enemy.transform.position);
                            if (distance < 1f)
                            {
                                // Hit detected - would normally destroy objects
                                LogTestInfo($"Hit detected at frame {frame}");
                            }
                        }
                    }

                    yield return null;
                }
            }

            // Assert
            AssertFrameRate(TestConfiguration.MOBILE_TARGET_FPS - 5);

            // Cleanup
            foreach (var enemy in enemies)
            {
                if (enemy != null) Object.DestroyImmediate(enemy);
            }
            foreach (var projectile in projectiles)
            {
                if (projectile != null) Object.DestroyImmediate(projectile);
            }
        }
    }
}