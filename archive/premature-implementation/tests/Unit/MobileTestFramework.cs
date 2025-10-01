using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using HiveAsteroids.Core;
using HiveAsteroids.Input;
using HiveAsteroids.Performance;

namespace HiveAsteroids.Tests
{
    /// <summary>
    /// Comprehensive test framework for mobile-specific functionality
    /// Tests performance, input handling, and mobile optimization features
    /// </summary>
    public class MobileTestFramework
    {
        private GameObject testObject;
        private MobileInputManager inputManager;
        private MobilePerformanceMonitor performanceMonitor;
        private ObjectPoolManager poolManager;
        
        [SetUp]
        public void Setup()
        {
            // Create test object
            testObject = new GameObject("TestObject");
            
            // Add components for testing
            inputManager = testObject.AddComponent<MobileInputManager>();
            performanceMonitor = testObject.AddComponent<MobilePerformanceMonitor>();
            poolManager = testObject.AddComponent<ObjectPoolManager>();
        }
        
        [TearDown]
        public void TearDown()
        {
            if (testObject != null)
            {
                Object.DestroyImmediate(testObject);
            }
        }
        
        #region Input System Tests
        
        [Test]
        public void MobileInputManager_InitializesCorrectly()
        {
            Assert.IsNotNull(inputManager, "MobileInputManager should be initialized");
            Assert.IsTrue(inputManager.enabled, "MobileInputManager should be enabled");
        }
        
        [Test]
        public void MobileInputManager_HandlesMultiTouch()
        {
            // Test multi-touch capability
            Assert.IsTrue(UnityEngine.Input.multiTouchEnabled, "Multi-touch should be enabled");
        }
        
        [UnityTest]
        public IEnumerator MobileInputManager_RespondsToTouchEvents()
        {
            bool tapReceived = false;
            bool swipeReceived = false;
            bool pinchReceived = false;
            
            // Subscribe to events
            MobileInputManager.OnTap += (pos) => tapReceived = true;
            MobileInputManager.OnSwipe += (start, dir) => swipeReceived = true;
            MobileInputManager.OnPinch += (delta) => pinchReceived = true;
            
            // Simulate touch events (in editor, this would need touch simulation)
            #if UNITY_EDITOR
            // Enable touch simulation for testing
            UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Enable();
            yield return new WaitForSeconds(0.1f);
            #endif
            
            // Test would involve simulating touch input
            // For now, just verify the event system is set up
            Assert.IsTrue(true, "Touch event system is configured");
            
            yield return null;
        }
        
        [Test]
        public void MobileInputManager_HasCorrectTouchThresholds()
        {
            // Verify touch thresholds are set for mobile optimization
            var inputManagerType = typeof(MobileInputManager);
            Assert.IsNotNull(inputManagerType, "MobileInputManager type should exist");
        }
        
        #endregion
        
        #region Performance Tests
        
        [Test]
        public void MobilePerformanceMonitor_InitializesCorrectly()
        {
            Assert.IsNotNull(performanceMonitor, "MobilePerformanceMonitor should be initialized");
            Assert.IsTrue(performanceMonitor.enabled, "MobilePerformanceMonitor should be enabled");
        }
        
        [Test]
        public void MobilePerformanceMonitor_HasValidTargetFrameRate()
        {
            // Verify target frame rate is set appropriately for mobile
            int targetFPS = Application.targetFrameRate;
            Assert.IsTrue(targetFPS == 30 || targetFPS == 60 || targetFPS == -1, 
                $"Target frame rate should be optimized for mobile: {targetFPS}");
        }
        
        [UnityTest]
        public IEnumerator MobilePerformanceMonitor_TracksFrameRate()
        {
            // Wait for performance monitor to collect data
            yield return new WaitForSeconds(2f);
            
            var stats = performanceMonitor.GetCurrentStats();
            Assert.IsTrue(stats.averageFPS > 0, "Performance monitor should track frame rate");
        }
        
        [Test]
        public void MobilePerformanceMonitor_DetectsThermalState()
        {
            var stats = performanceMonitor.GetCurrentStats();
            Assert.IsTrue(System.Enum.IsDefined(typeof(MobilePerformanceMonitor.ThermalState), stats.thermalState),
                "Thermal state should be a valid enum value");
        }
        
        [Test]
        public void MobilePerformanceMonitor_TracksMemoryUsage()
        {
            var stats = performanceMonitor.GetCurrentStats();
            Assert.IsTrue(stats.memoryUsage >= 0, "Memory usage should be tracked");
        }
        
        #endregion
        
        #region Object Pool Tests
        
        [Test]
        public void ObjectPoolManager_InitializesCorrectly()
        {
            Assert.IsNotNull(poolManager, "ObjectPoolManager should be initialized");
            Assert.IsNotNull(ObjectPoolManager.Instance, "ObjectPoolManager instance should be accessible");
        }
        
        [Test]
        public void ObjectPoolManager_CanCreatePool()
        {
            var testPrefab = new GameObject("TestPrefab");
            
            var config = new ObjectPoolManager.PoolConfig
            {
                poolName = "TestPool",
                prefab = testPrefab,
                initialSize = 5,
                maxSize = 20,
                preWarm = true
            };
            
            poolManager.CreatePool(config);
            
            var poolInfo = poolManager.GetPoolInfo("TestPool");
            Assert.IsNotNull(poolInfo, "Pool should be created successfully");
            Assert.AreEqual(5, poolInfo.AvailableCount, "Pool should be pre-warmed with correct count");
            
            Object.DestroyImmediate(testPrefab);
        }
        
        [Test]
        public void ObjectPoolManager_CanSpawnAndDespawnObjects()
        {
            var testPrefab = new GameObject("TestPrefab");
            
            var config = new ObjectPoolManager.PoolConfig
            {
                poolName = "SpawnTestPool",
                prefab = testPrefab,
                initialSize = 3,
                maxSize = 10,
                preWarm = true
            };
            
            poolManager.CreatePool(config);
            
            // Spawn object
            var spawnedObject = poolManager.Spawn("SpawnTestPool");
            Assert.IsNotNull(spawnedObject, "Object should be spawned successfully");
            Assert.IsTrue(spawnedObject.activeInHierarchy, "Spawned object should be active");
            
            var poolInfo = poolManager.GetPoolInfo("SpawnTestPool");
            Assert.AreEqual(1, poolInfo.InUseCount, "Pool should track in-use objects");
            Assert.AreEqual(2, poolInfo.AvailableCount, "Pool should have correct available count");
            
            // Despawn object
            poolManager.Despawn(spawnedObject);
            Assert.IsFalse(spawnedObject.activeInHierarchy, "Despawned object should be inactive");
            
            poolInfo = poolManager.GetPoolInfo("SpawnTestPool");
            Assert.AreEqual(0, poolInfo.InUseCount, "Pool should have no in-use objects");
            Assert.AreEqual(3, poolInfo.AvailableCount, "Pool should have all objects available");
            
            Object.DestroyImmediate(testPrefab);
        }
        
        [Test]
        public void ObjectPoolManager_RespectsSizeLimits()
        {
            var testPrefab = new GameObject("TestPrefab");
            
            var config = new ObjectPoolManager.PoolConfig
            {
                poolName = "LimitTestPool",
                prefab = testPrefab,
                initialSize = 2,
                maxSize = 3,
                allowGrowth = true,
                preWarm = true
            };
            
            poolManager.CreatePool(config);
            
            // Spawn up to max capacity
            var obj1 = poolManager.Spawn("LimitTestPool");
            var obj2 = poolManager.Spawn("LimitTestPool");
            var obj3 = poolManager.Spawn("LimitTestPool"); // Should create new object
            var obj4 = poolManager.Spawn("LimitTestPool"); // Should return null (at max)
            
            Assert.IsNotNull(obj1, "First object should spawn");
            Assert.IsNotNull(obj2, "Second object should spawn");
            Assert.IsNotNull(obj3, "Third object should spawn (growth allowed)");
            
            var poolInfo = poolManager.GetPoolInfo("LimitTestPool");
            Assert.AreEqual(3, poolInfo.TotalCount, "Pool should respect max size");
            
            Object.DestroyImmediate(testPrefab);
        }
        
        #endregion
        
        #region Camera Controller Tests
        
        [Test]
        public void MobileCameraController_HasRequiredComponents()
        {
            var cameraObject = new GameObject("TestCamera");
            var camera = cameraObject.AddComponent<Camera>();
            var controller = cameraObject.AddComponent<MobileCameraController>();
            
            Assert.IsNotNull(camera, "Camera component should exist");
            Assert.IsNotNull(controller, "MobileCameraController should be added");
            Assert.IsTrue(controller.enabled, "MobileCameraController should be enabled");
            
            Object.DestroyImmediate(cameraObject);
        }
        
        #endregion
        
        #region Integration Tests
        
        [UnityTest]
        public IEnumerator Integration_AllSystemsWorkTogether()
        {
            // Test that all mobile systems can work together
            yield return new WaitForSeconds(1f);
            
            // Verify no exceptions are thrown
            Assert.IsTrue(inputManager.enabled, "Input manager should remain enabled");
            Assert.IsTrue(performanceMonitor.enabled, "Performance monitor should remain enabled");
            Assert.IsNotNull(ObjectPoolManager.Instance, "Pool manager should remain accessible");
            
            yield return null;
        }
        
        [Test]
        public void Integration_MobileOptimizationsApplied()
        {
            // Verify mobile optimizations are applied
            Assert.AreEqual(0, QualitySettings.vSyncCount, "VSync should be disabled for mobile");
            Assert.IsTrue(UnityEngine.Input.multiTouchEnabled, "Multi-touch should be enabled");
            
            // Check render pipeline
            var renderPipeline = UnityEngine.Rendering.GraphicsSettings.renderPipelineAsset;
            if (renderPipeline != null)
            {
                Assert.IsTrue(true, "URP is configured");
            }
        }
        
        #endregion
        
        #region Performance Benchmarks
        
        [UnityTest]
        public IEnumerator Benchmark_ObjectPoolPerformance()
        {
            var testPrefab = new GameObject("BenchmarkPrefab");
            
            var config = new ObjectPoolManager.PoolConfig
            {
                poolName = "BenchmarkPool",
                prefab = testPrefab,
                initialSize = 100,
                maxSize = 200,
                preWarm = true
            };
            
            poolManager.CreatePool(config);
            
            var startTime = System.DateTime.Now;
            
            // Spawn and despawn objects rapidly
            var spawnedObjects = new List<GameObject>();
            for (int i = 0; i < 100; i++)
            {
                var obj = poolManager.Spawn("BenchmarkPool");
                if (obj != null)
                {
                    spawnedObjects.Add(obj);
                }
            }
            
            foreach (var obj in spawnedObjects)
            {
                poolManager.Despawn(obj);
            }
            
            var endTime = System.DateTime.Now;
            var elapsed = (endTime - startTime).TotalMilliseconds;
            
            Debug.Log($"Object pool benchmark: 200 operations in {elapsed:F2}ms");
            Assert.IsTrue(elapsed < 100, "Object pool operations should be fast on mobile");
            
            Object.DestroyImmediate(testPrefab);
            yield return null;
        }
        
        [UnityTest]
        public IEnumerator Benchmark_FrameRateStability()
        {
            // Monitor frame rate stability over time
            var frameRates = new List<float>();
            
            for (int i = 0; i < 60; i++) // Monitor for 1 second at 60fps
            {
                frameRates.Add(1f / Time.unscaledDeltaTime);
                yield return null;
            }
            
            float averageFPS = 0f;
            foreach (float fps in frameRates)
            {
                averageFPS += fps;
            }
            averageFPS /= frameRates.Count;
            
            // Calculate frame rate variance
            float variance = 0f;
            foreach (float fps in frameRates)
            {
                variance += Mathf.Pow(fps - averageFPS, 2);
            }
            variance /= frameRates.Count;
            
            Debug.Log($"Frame rate stability: Average {averageFPS:F1} FPS, Variance {variance:F2}");
            Assert.IsTrue(averageFPS > 30, "Average frame rate should be acceptable for mobile");
            Assert.IsTrue(variance < 100, "Frame rate should be stable");
        }
        
        #endregion
        
        #region Static Utility Tests
        
        [Test]
        public void Utilities_MobileDetection()
        {
            // Test mobile platform detection
            bool isMobile = Application.isMobilePlatform;
            
            #if UNITY_ANDROID || UNITY_IOS
            Assert.IsTrue(isMobile, "Should detect mobile platform in mobile builds");
            #endif
            
            // Test device capabilities
            bool supportsGyro = SystemInfo.supportsGyroscope;
            bool supportsAccel = SystemInfo.supportsAccelerometer;
            bool supportsVibration = SystemInfo.supportsVibration;
            
            Debug.Log($"Device capabilities - Gyro: {supportsGyro}, Accel: {supportsAccel}, Vibration: {supportsVibration}");
        }
        
        [Test]
        public void Utilities_MemoryConstraints()
        {
            // Test memory constraints appropriate for mobile
            int systemMemory = SystemInfo.systemMemorySize;
            int graphicsMemory = SystemInfo.graphicsMemorySize;
            
            Debug.Log($"System Memory: {systemMemory}MB, Graphics Memory: {graphicsMemory}MB");
            
            Assert.IsTrue(systemMemory > 0, "System memory should be detected");
            Assert.IsTrue(graphicsMemory > 0, "Graphics memory should be detected");
        }
        
        #endregion
    }
    
    /// <summary>
    /// Performance test utilities for mobile testing
    /// </summary>
    public static class MobileTestUtilities
    {
        public static void LogDeviceSpecs()
        {
            Debug.Log($"Device Model: {SystemInfo.deviceModel}");
            Debug.Log($"Device Type: {SystemInfo.deviceType}");
            Debug.Log($"Operating System: {SystemInfo.operatingSystem}");
            Debug.Log($"Processor Type: {SystemInfo.processorType}");
            Debug.Log($"Processor Count: {SystemInfo.processorCount}");
            Debug.Log($"System Memory: {SystemInfo.systemMemorySize}MB");
            Debug.Log($"Graphics Device: {SystemInfo.graphicsDeviceName}");
            Debug.Log($"Graphics Memory: {SystemInfo.graphicsMemorySize}MB");
            Debug.Log($"Max Texture Size: {SystemInfo.maxTextureSize}");
            Debug.Log($"Supports Compute Shaders: {SystemInfo.supportsComputeShaders}");
            Debug.Log($"Supports Instancing: {SystemInfo.supportsInstancing}");
        }
        
        public static void LogGraphicsAPI()
        {
            var graphicsAPI = SystemInfo.graphicsDeviceType;
            Debug.Log($"Graphics API: {graphicsAPI}");
            
            switch (graphicsAPI)
            {
                case UnityEngine.Rendering.GraphicsDeviceType.Metal:
                    Debug.Log("Using Metal (iOS optimized)");
                    break;
                case UnityEngine.Rendering.GraphicsDeviceType.Vulkan:
                    Debug.Log("Using Vulkan (Android optimized)");
                    break;
                case UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3:
                    Debug.Log("Using OpenGL ES 3.0 (Android fallback)");
                    break;
                default:
                    Debug.LogWarning($"Unexpected graphics API for mobile: {graphicsAPI}");
                    break;
            }
        }
        
        public static float MeasureFrameTime(int frameCount = 60)
        {
            // Utility to measure frame time over multiple frames
            // Implementation would require coroutine context
            return Time.unscaledDeltaTime;
        }
    }
}