using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using Unity.PerformanceTesting;
using HiveAsteroids.Testing.Mocks;

namespace HiveAsteroids.Testing
{
    /// <summary>
    /// Base class for all Unity tests with common setup and utilities
    /// </summary>
    public abstract class TestBase
    {
        protected MockDeviceManager mockDevice;
        protected PerformanceTestHelper performanceHelper;
        protected TestSceneManager sceneManager;

        [SetUp]
        public virtual void SetUp()
        {
            // Initialize mock systems
            mockDevice = new MockDeviceManager();
            performanceHelper = new PerformanceTestHelper();
            sceneManager = new TestSceneManager();

            // Set test-friendly settings
            Application.targetFrameRate = TestConfiguration.MOBILE_TARGET_FPS;
            QualitySettings.vSyncCount = 0;
            Time.timeScale = 1f;

            // Memory cleanup
            System.GC.Collect();
            Resources.UnloadUnusedAssets();
        }

        [TearDown]
        public virtual void TearDown()
        {
            // Cleanup test objects
            CleanupTestObjects();

            // Reset mock systems
            mockDevice?.Reset();
            performanceHelper?.Reset();
            sceneManager?.CleanupScenes();

            // Final cleanup
            System.GC.Collect();
        }

        protected virtual void CleanupTestObjects()
        {
            // Find and destroy test objects
            var testObjects = GameObject.FindGameObjectsWithTag("TestObject");
            foreach (var obj in testObjects)
            {
                Object.DestroyImmediate(obj);
            }
        }

        protected IEnumerator WaitForFrames(int frameCount)
        {
            for (int i = 0; i < frameCount; i++)
            {
                yield return null;
            }
        }

        protected IEnumerator WaitForTime(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        protected GameObject CreateTestObject(string name = "TestObject")
        {
            var obj = new GameObject(name);
            obj.tag = "TestObject";
            return obj;
        }

        protected void AssertFrameRate(int minFPS, int sampleFrames = 60)
        {
            var frameRateHelper = new FrameRateTestHelper();
            var averageFPS = frameRateHelper.GetAverageFrameRate(sampleFrames);
            Assert.GreaterOrEqual(averageFPS, minFPS,
                $"Frame rate {averageFPS:F1} FPS is below minimum {minFPS} FPS");
        }

        protected void AssertMemoryUsage(int maxMB)
        {
            var memoryUsage = performanceHelper.GetMemoryUsageMB();
            Assert.LessOrEqual(memoryUsage, maxMB,
                $"Memory usage {memoryUsage} MB exceeds maximum {maxMB} MB");
        }

        protected void LogTestInfo(string message)
        {
            Debug.Log($"[TEST] {GetType().Name}: {message}");
        }
    }

    /// <summary>
    /// Base class for performance tests
    /// </summary>
    public abstract class PerformanceTestBase : TestBase
    {
        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            // Performance test specific setup
            Measure.Method(() => { /* Warmup */ }).WarmupCount(10).Run();
        }

        protected void MeasurePerformance(System.Action action, string metricName)
        {
            using (Measure.Scope(metricName))
            {
                action?.Invoke();
            }
        }

        protected void MeasureFrameTime(System.Action action)
        {
            Measure.Method(action)
                .MeasurementCount(30)
                .WarmupCount(5)
                .SampleGroup("FrameTime")
                .Run();
        }

        protected void MeasureMemoryUsage(System.Action action)
        {
            using (Measure.Scope("MemoryUsage"))
            {
                action?.Invoke();
            }
        }
    }
}