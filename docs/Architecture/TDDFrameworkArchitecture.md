# TDD Framework Architecture
## Asteroids Royale 3D - Test-Driven Development Framework

**Version:** 1.0.0
**Last Updated:** 2025-09-30
**Status:** Architecture Design Phase

---

## Table of Contents

1. [Overview](#overview)
2. [Unity Test Framework Integration](#unity-test-framework-integration)
3. [Test Project Structure](#test-project-structure)
4. [Mock Service Framework](#mock-service-framework)
5. [Test Fixtures and Setup Patterns](#test-fixtures-and-setup-patterns)
6. [Performance Test Infrastructure](#performance-test-infrastructure)
7. [Integration Test Strategy](#integration-test-strategy)
8. [Network Test Framework](#network-test-framework)
9. [Physics Test Framework](#physics-test-framework)
10. [AI Test Framework](#ai-test-framework)
11. [Continuous Integration Strategy](#continuous-integration-strategy)
12. [Code Coverage Targets](#code-coverage-targets)
13. [Mobile Testing Strategy](#mobile-testing-strategy)
14. [Test Templates and Examples](#test-templates-and-examples)

---

## Overview

### Testing Philosophy

The TDD framework for Asteroids Royale 3D follows a comprehensive, multi-layered testing approach designed to ensure:

- **Reliability**: All systems work correctly under normal and edge conditions
- **Performance**: Game maintains 60 FPS on target devices with 100 concurrent players
- **Scalability**: Systems handle stress scenarios (100+ players, network issues)
- **Maintainability**: Tests serve as living documentation
- **Quality**: 80%+ code coverage across all critical systems

### Test Pyramid

```
           /\
          /  \         E2E Tests (5%)
         /    \        - Full game scenarios
        /------\       - Player journeys
       /        \
      /  Integ.  \     Integration Tests (15%)
     /   Tests    \    - System interactions
    /--------------\   - Network scenarios
   /                \
  /   Unit Tests     \ Unit Tests (80%)
 /     (Component)    \- Individual components
/______________________\- Pure functions
```

### Testing Principles

1. **Fast Feedback**: Unit tests run in <5 seconds, full suite in <5 minutes
2. **Isolation**: Tests don't depend on external services or each other
3. **Determinism**: Same input always produces same output
4. **Clarity**: Test names describe expected behavior
5. **Automation**: All tests run automatically in CI/CD pipeline

---

## Unity Test Framework Integration

### Framework Setup

Unity provides two test modes integrated into the project:

#### 1. Edit Mode Tests
- Run in Unity Editor without entering Play Mode
- Fast execution (milliseconds)
- Test pure logic, utilities, data structures
- No MonoBehaviour lifecycle
- Located: `Assets/Tests/EditMode/`

#### 2. Play Mode Tests
- Run in Unity's Play Mode
- Test MonoBehaviour components, physics, rendering
- Simulate game runtime environment
- Located: `Assets/Tests/PlayMode/`

### Test Runner Configuration

**File:** `Assets/Tests/EditMode.asmdef`
```json
{
  "name": "AsteroidsRoyale.Tests.EditMode",
  "references": [
    "UnityEngine.TestRunner",
    "UnityEditor.TestRunner",
    "AsteroidsRoyale.Core",
    "AsteroidsRoyale.Input",
    "AsteroidsRoyale.Performance",
    "AsteroidsRoyale.Zone3D",
    "AsteroidsRoyale.AI",
    "AsteroidsRoyale.Network"
  ],
  "includePlatforms": [
    "Editor"
  ],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": true,
  "precompiledReferences": [
    "nunit.framework.dll",
    "Moq.dll"
  ],
  "autoReferenced": false,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

**File:** `Assets/Tests/PlayMode.asmdef`
```json
{
  "name": "AsteroidsRoyale.Tests.PlayMode",
  "references": [
    "UnityEngine.TestRunner",
    "UnityEditor.TestRunner",
    "AsteroidsRoyale.Core",
    "AsteroidsRoyale.Input",
    "AsteroidsRoyale.Performance",
    "AsteroidsRoyale.Zone3D",
    "AsteroidsRoyale.AI",
    "AsteroidsRoyale.Network"
  ],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": true,
  "precompiledReferences": [
    "nunit.framework.dll",
    "Moq.dll",
    "UnityEngine.TestRunner.dll"
  ],
  "autoReferenced": false,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

### Required NuGet Packages

```xml
<!-- packages.config -->
<packages>
  <package id="NUnit" version="3.13.3" />
  <package id="NUnit3TestAdapter" version="4.3.1" />
  <package id="Moq" version="4.18.4" />
  <package id="FluentAssertions" version="6.8.0" />
  <package id="NSubstitute" version="5.0.0" />
  <package id="Bogus" version="34.0.2" />
</packages>
```

---

## Test Project Structure

### Directory Organization

```
Assets/
├── Tests/
│   ├── EditMode/
│   │   ├── Core/
│   │   │   ├── SeamlessSpace/
│   │   │   │   ├── Zone3DTests.cs
│   │   │   │   ├── ChunkStreamingTests.cs
│   │   │   │   └── CoordinateSystemTests.cs
│   │   │   └── Utils/
│   │   │       ├── MathUtilsTests.cs
│   │   │       └── CollectionUtilsTests.cs
│   │   ├── Input/
│   │   │   ├── GestureRecognizerTests.cs
│   │   │   ├── TouchProcessorTests.cs
│   │   │   └── NetworkInputTests.cs
│   │   ├── Performance/
│   │   │   ├── AdaptiveQualityTests.cs
│   │   │   ├── BatteryManagerTests.cs
│   │   │   └── ThermalManagerTests.cs
│   │   ├── AI/
│   │   │   ├── BehaviorTreeTests.cs
│   │   │   ├── NavigationTests.cs
│   │   │   └── TacticalSystemTests.cs
│   │   └── Network/
│   │       ├── ProtocolTests.cs
│   │       ├── StateReplicationTests.cs
│   │       └── CompressionTests.cs
│   │
│   ├── PlayMode/
│   │   ├── Integration/
│   │   │   ├── GameplayIntegrationTests.cs
│   │   │   ├── NetworkIntegrationTests.cs
│   │   │   └── PhysicsIntegrationTests.cs
│   │   ├── Performance/
│   │   │   ├── RenderingBenchmarks.cs
│   │   │   ├── PhysicsBenchmarks.cs
│   │   │   └── NetworkBenchmarks.cs
│   │   ├── Stress/
│   │   │   ├── HundredPlayerStressTest.cs
│   │   │   ├── MemoryStressTest.cs
│   │   │   └── NetworkStressTest.cs
│   │   └── Mobile/
│   │       ├── TouchInputTests.cs
│   │       ├── DevicePerformanceTests.cs
│   │       └── BatteryImpactTests.cs
│   │
│   ├── Fixtures/
│   │   ├── GameObjectFixtures.cs
│   │   ├── NetworkFixtures.cs
│   │   ├── PlayerFixtures.cs
│   │   └── AIFixtures.cs
│   │
│   ├── Mocks/
│   │   ├── MockNetworkService.cs
│   │   ├── MockInputService.cs
│   │   ├── MockPhysicsService.cs
│   │   └── MockAIService.cs
│   │
│   ├── Utilities/
│   │   ├── TestHelpers.cs
│   │   ├── AssertionExtensions.cs
│   │   ├── MockBuilder.cs
│   │   └── PerformanceProfiler.cs
│   │
│   └── Data/
│       ├── TestScenarios/
│       ├── MockData/
│       └── Configurations/
│
└── TestScenes/
    ├── EmptyTestScene.unity
    ├── PhysicsTestScene.unity
    ├── NetworkTestScene.unity
    └── PerformanceTestScene.unity
```

### Test Naming Conventions

#### File Naming
```
{ComponentName}Tests.cs         // Unit tests
{SystemName}IntegrationTests.cs // Integration tests
{Feature}Benchmarks.cs          // Performance tests
{Scenario}StressTest.cs         // Stress tests
```

#### Test Method Naming
```csharp
// Pattern: MethodName_StateUnderTest_ExpectedBehavior
[Test]
public void CalculateDistance_WithValidCoordinates_ReturnsCorrectDistance()

[Test]
public void ProcessInput_WhenTouchCancelled_ClearsActiveGesture()

[Test]
public void SpawnPlayer_InOccupiedZone_ThrowsInvalidOperationException()
```

---

## Mock Service Framework

### Mock Architecture

The mock framework provides test doubles for all major services, enabling isolated component testing without dependencies on Unity systems or external services.

### Base Mock Interface

```csharp
// Assets/Tests/Mocks/ITestMock.cs
public interface ITestMock
{
    void Reset();
    void Verify();
    MockBehavior Behavior { get; set; }
}

public enum MockBehavior
{
    Strict,     // Throws on unexpected calls
    Loose,      // Allows unexpected calls
    Recording   // Records all calls for verification
}
```

### Mock Service Implementation Example

```csharp
// Assets/Tests/Mocks/MockNetworkService.cs
using System;
using System.Collections.Generic;
using NSubstitute;
using UnityEngine;

namespace AsteroidsRoyale.Tests.Mocks
{
    public class MockNetworkService : INetworkService, ITestMock
    {
        private readonly List<NetworkMessage> _sentMessages;
        private readonly Queue<NetworkMessage> _incomingMessages;
        private NetworkState _currentState;

        public MockBehavior Behavior { get; set; }
        public bool IsConnected => _currentState == NetworkState.Connected;
        public int PlayerCount { get; set; }
        public float SimulatedLatency { get; set; }
        public float SimulatedPacketLoss { get; set; }

        // Call tracking
        public int ConnectCallCount { get; private set; }
        public int DisconnectCallCount { get; private set; }
        public int SendMessageCallCount { get; private set; }

        public MockNetworkService()
        {
            _sentMessages = new List<NetworkMessage>();
            _incomingMessages = new Queue<NetworkMessage>();
            _currentState = NetworkState.Disconnected;
            Behavior = MockBehavior.Loose;
            SimulatedLatency = 0f;
            SimulatedPacketLoss = 0f;
        }

        public void Connect(string serverAddress, int port)
        {
            ConnectCallCount++;

            if (Behavior == MockBehavior.Strict && string.IsNullOrEmpty(serverAddress))
            {
                throw new ArgumentException("Server address cannot be null or empty");
            }

            _currentState = NetworkState.Connected;
        }

        public void Disconnect()
        {
            DisconnectCallCount++;
            _currentState = NetworkState.Disconnected;
            _sentMessages.Clear();
            _incomingMessages.Clear();
        }

        public void SendMessage(NetworkMessage message)
        {
            SendMessageCallCount++;

            if (!IsConnected && Behavior == MockBehavior.Strict)
            {
                throw new InvalidOperationException("Cannot send message while disconnected");
            }

            // Simulate packet loss
            if (UnityEngine.Random.value > SimulatedPacketLoss)
            {
                _sentMessages.Add(message);
            }
        }

        public NetworkMessage ReceiveMessage()
        {
            if (_incomingMessages.Count == 0)
                return null;

            return _incomingMessages.Dequeue();
        }

        // Test helper methods
        public void EnqueueIncomingMessage(NetworkMessage message)
        {
            _incomingMessages.Enqueue(message);
        }

        public List<NetworkMessage> GetSentMessages()
        {
            return new List<NetworkMessage>(_sentMessages);
        }

        public void SimulateDisconnection()
        {
            _currentState = NetworkState.Disconnected;
        }

        public void Reset()
        {
            _sentMessages.Clear();
            _incomingMessages.Clear();
            _currentState = NetworkState.Disconnected;
            ConnectCallCount = 0;
            DisconnectCallCount = 0;
            SendMessageCallCount = 0;
            SimulatedLatency = 0f;
            SimulatedPacketLoss = 0f;
        }

        public void Verify()
        {
            // Custom verification logic
            if (Behavior == MockBehavior.Strict && _incomingMessages.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Test left {_incomingMessages.Count} unprocessed messages");
            }
        }
    }
}
```

### Mock Builder Pattern

```csharp
// Assets/Tests/Utilities/MockBuilder.cs
public class MockBuilder
{
    public static MockNetworkService CreateNetworkService(Action<MockNetworkService> configure = null)
    {
        var mock = new MockNetworkService();
        configure?.Invoke(mock);
        return mock;
    }

    public static MockInputService CreateInputService(Action<MockInputService> configure = null)
    {
        var mock = new MockInputService();
        configure?.Invoke(mock);
        return mock;
    }

    public static MockPhysicsService CreatePhysicsService(Action<MockPhysicsService> configure = null)
    {
        var mock = new MockPhysicsService();
        configure?.Invoke(mock);
        return mock;
    }
}

// Usage in tests
var networkMock = MockBuilder.CreateNetworkService(m => {
    m.Behavior = MockBehavior.Strict;
    m.SimulatedLatency = 0.05f;
    m.PlayerCount = 50;
});
```

### Available Mock Services

1. **MockNetworkService**: Network communication, latency simulation, packet loss
2. **MockInputService**: Touch input, gestures, keyboard/mouse
3. **MockPhysicsService**: Collision detection, raycasting, physics queries
4. **MockAIService**: Behavior tree execution, pathfinding, decision making
5. **MockAudioService**: Sound playback, volume control, spatial audio
6. **MockRenderService**: Camera management, effects, LOD
7. **MockPersistenceService**: Save/load operations, player data
8. **MockAnalyticsService**: Event tracking, metrics collection

---

## Test Fixtures and Setup Patterns

### Test Fixture Architecture

Fixtures provide reusable test data and GameObject configurations to reduce boilerplate and ensure consistency across tests.

### Base Test Fixture

```csharp
// Assets/Tests/Fixtures/BaseTestFixture.cs
using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

namespace AsteroidsRoyale.Tests.Fixtures
{
    public abstract class BaseTestFixture
    {
        protected List<GameObject> _createdObjects;
        protected List<ITestMock> _mocks;

        [SetUp]
        public virtual void SetUp()
        {
            _createdObjects = new List<GameObject>();
            _mocks = new List<ITestMock>();
        }

        [TearDown]
        public virtual void TearDown()
        {
            // Clean up all created GameObjects
            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            _createdObjects.Clear();

            // Verify and reset all mocks
            foreach (var mock in _mocks)
            {
                mock.Verify();
                mock.Reset();
            }
            _mocks.Clear();
        }

        protected T CreateGameObject<T>(string name = null) where T : Component
        {
            var go = new GameObject(name ?? typeof(T).Name);
            _createdObjects.Add(go);
            return go.AddComponent<T>();
        }

        protected GameObject CreateGameObject(string name = "TestObject")
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go;
        }

        protected T RegisterMock<T>(T mock) where T : ITestMock
        {
            _mocks.Add(mock);
            return mock;
        }
    }
}
```

### Specialized Fixtures

#### Player Fixture

```csharp
// Assets/Tests/Fixtures/PlayerFixtures.cs
public class PlayerFixtures : BaseTestFixture
{
    public PlayerController CreatePlayer(Vector3 position = default, int playerId = 1)
    {
        var playerGO = CreateGameObject("TestPlayer");
        playerGO.transform.position = position;

        var controller = playerGO.AddComponent<PlayerController>();
        controller.PlayerId = playerId;
        controller.MaxSpeed = 10f;
        controller.RotationSpeed = 180f;

        // Add required components
        var rb = playerGO.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.drag = 2f;

        var collider = playerGO.AddComponent<SphereCollider>();
        collider.radius = 0.5f;

        return controller;
    }

    public PlayerController CreatePlayerWithWeapon(WeaponType weaponType = WeaponType.Laser)
    {
        var player = CreatePlayer();
        var weapon = player.gameObject.AddComponent<WeaponController>();
        weapon.WeaponType = weaponType;
        weapon.FireRate = 0.1f;
        weapon.Damage = 10f;

        return player;
    }

    public PlayerController CreateNetworkPlayer(int playerId, bool isLocalPlayer = false)
    {
        var player = CreatePlayer(playerId: playerId);
        var networkIdentity = player.gameObject.AddComponent<NetworkIdentity>();
        networkIdentity.IsLocalPlayer = isLocalPlayer;

        return player;
    }
}
```

#### Network Fixture

```csharp
// Assets/Tests/Fixtures/NetworkFixtures.cs
public class NetworkFixtures : BaseTestFixture
{
    private MockNetworkService _networkService;

    public override void SetUp()
    {
        base.SetUp();
        _networkService = RegisterMock(new MockNetworkService());
    }

    public MockNetworkService CreateNetworkSession(int playerCount = 10, float latency = 0.03f)
    {
        _networkService.SimulatedLatency = latency;
        _networkService.PlayerCount = playerCount;
        _networkService.Connect("127.0.0.1", 7777);

        return _networkService;
    }

    public NetworkMessage CreatePlayerStateMessage(int playerId, Vector3 position, Quaternion rotation)
    {
        return new NetworkMessage
        {
            Type = MessageType.PlayerState,
            PlayerId = playerId,
            Timestamp = Time.time,
            Data = new PlayerStateData
            {
                Position = position,
                Rotation = rotation,
                Velocity = Vector3.zero
            }
        };
    }

    public void SimulateNetworkConditions(float packetLoss = 0f, float latency = 0f, float jitter = 0f)
    {
        _networkService.SimulatedPacketLoss = packetLoss;
        _networkService.SimulatedLatency = latency;
        // Jitter simulation would be implemented in the mock
    }
}
```

#### AI Fixture

```csharp
// Assets/Tests/Fixtures/AIFixtures.cs
public class AIFixtures : BaseTestFixture
{
    public AIController CreateAIAgent(AIArchetype archetype = AIArchetype.Balanced)
    {
        var aiGO = CreateGameObject("TestAI");
        var controller = aiGO.AddComponent<AIController>();
        controller.Archetype = archetype;

        // Add behavior tree
        var behaviorTree = aiGO.AddComponent<BehaviorTree>();
        behaviorTree.RootNode = CreateDefaultBehaviorTree();

        // Add navigation
        var navAgent = aiGO.AddComponent<UnityEngine.AI.NavMeshAgent>();
        navAgent.speed = 5f;
        navAgent.angularSpeed = 120f;

        return controller;
    }

    public BehaviorNode CreateDefaultBehaviorTree()
    {
        // Create a simple test behavior tree
        var selector = new SelectorNode();
        selector.AddChild(new PatrolNode());
        selector.AddChild(new EngageNode());
        selector.AddChild(new FleeNode());

        return selector;
    }

    public AIController CreateAIWithTarget(GameObject target)
    {
        var ai = CreateAIAgent();
        ai.SetTarget(target);
        return ai;
    }
}
```

### Setup Pattern Examples

#### Arrange-Act-Assert Pattern

```csharp
[Test]
public void PlayerController_FireWeapon_CreatesProjectile()
{
    // Arrange
    var fixtures = new PlayerFixtures();
    var player = fixtures.CreatePlayerWithWeapon(WeaponType.Laser);
    var initialProjectileCount = GameObject.FindObjectsOfType<Projectile>().Length;

    // Act
    player.FireWeapon();

    // Assert
    var finalProjectileCount = GameObject.FindObjectsOfType<Projectile>().Length;
    Assert.AreEqual(initialProjectileCount + 1, finalProjectileCount);
}
```

#### Test Case Source Pattern

```csharp
private static readonly object[] WeaponTestCases = {
    new object[] { WeaponType.Laser, 10f, 0.1f },
    new object[] { WeaponType.Missile, 50f, 1.0f },
    new object[] { WeaponType.Plasma, 25f, 0.5f }
};

[Test, TestCaseSource(nameof(WeaponTestCases))]
public void WeaponController_DifferentWeapons_CorrectStats(
    WeaponType type, float expectedDamage, float expectedFireRate)
{
    // Arrange
    var fixtures = new PlayerFixtures();
    var player = fixtures.CreatePlayerWithWeapon(type);

    // Assert
    Assert.AreEqual(expectedDamage, player.Weapon.Damage);
    Assert.AreEqual(expectedFireRate, player.Weapon.FireRate);
}
```

---

## Performance Test Infrastructure

### Performance Testing Goals

1. **Frame Rate**: Maintain 60 FPS on target devices
2. **Memory**: Stay under 2GB on mobile devices
3. **Network**: Handle 100 concurrent players with <100ms latency
4. **Physics**: Process 1000+ collision checks per frame
5. **Rendering**: Draw 10,000+ asteroids efficiently

### Performance Test Framework

```csharp
// Assets/Tests/Utilities/PerformanceProfiler.cs
using System;
using System.Diagnostics;
using UnityEngine;
using Unity.Profiling;

namespace AsteroidsRoyale.Tests.Utilities
{
    public class PerformanceProfiler : IDisposable
    {
        private readonly string _testName;
        private readonly Stopwatch _stopwatch;
        private readonly long _initialMemory;
        private readonly ProfilerRecorder _frameTimeRecorder;
        private readonly ProfilerRecorder _renderTimeRecorder;

        public TimeSpan ElapsedTime => _stopwatch.Elapsed;
        public long MemoryDelta => GC.GetTotalMemory(false) - _initialMemory;
        public double AverageFrameTime { get; private set; }
        public double AverageRenderTime { get; private set; }

        public PerformanceProfiler(string testName)
        {
            _testName = testName;
            _stopwatch = new Stopwatch();
            _initialMemory = GC.GetTotalMemory(false);

            _frameTimeRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            _renderTimeRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Render Thread");

            _stopwatch.Start();
        }

        public void Dispose()
        {
            _stopwatch.Stop();

            AverageFrameTime = _frameTimeRecorder.Valid ?
                _frameTimeRecorder.LastValue / 1000000.0 : 0; // Convert to ms
            AverageRenderTime = _renderTimeRecorder.Valid ?
                _renderTimeRecorder.LastValue / 1000000.0 : 0;

            _frameTimeRecorder.Dispose();
            _renderTimeRecorder.Dispose();

            LogResults();
        }

        private void LogResults()
        {
            UnityEngine.Debug.Log($"[Performance] {_testName}\n" +
                $"  Elapsed: {ElapsedTime.TotalMilliseconds:F2}ms\n" +
                $"  Memory Delta: {MemoryDelta / 1024.0:F2}KB\n" +
                $"  Avg Frame Time: {AverageFrameTime:F2}ms\n" +
                $"  Avg Render Time: {AverageRenderTime:F2}ms");
        }
    }
}
```

### Performance Benchmarks

```csharp
// Assets/Tests/PlayMode/Performance/PhysicsBenchmarks.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using AsteroidsRoyale.Tests.Utilities;

namespace AsteroidsRoyale.Tests.Performance
{
    [Category("Performance")]
    [Category("Physics")]
    public class PhysicsBenchmarks
    {
        private const int ASTEROID_COUNT = 1000;
        private const float TARGET_FPS = 60f;
        private const float MAX_FRAME_TIME = 1000f / TARGET_FPS; // 16.67ms

        [UnityTest]
        [Performance]
        public IEnumerator PhysicsSimulation_1000Asteroids_Maintains60FPS()
        {
            // Arrange
            var asteroids = new GameObject[ASTEROID_COUNT];
            for (int i = 0; i < ASTEROID_COUNT; i++)
            {
                asteroids[i] = CreateAsteroid();
            }

            // Warm up
            yield return new WaitForSeconds(1f);

            // Act & Assert
            using (var profiler = new PerformanceProfiler("1000 Asteroids Physics"))
            {
                float totalFrameTime = 0f;
                int frameCount = 0;

                for (int i = 0; i < 300; i++) // Test for 5 seconds at 60fps
                {
                    var frameStart = Time.realtimeSinceStartup;

                    yield return null; // Wait for next frame

                    var frameEnd = Time.realtimeSinceStartup;
                    var frameTime = (frameEnd - frameStart) * 1000f; // Convert to ms

                    totalFrameTime += frameTime;
                    frameCount++;
                }

                var averageFrameTime = totalFrameTime / frameCount;

                Assert.LessOrEqual(averageFrameTime, MAX_FRAME_TIME,
                    $"Average frame time {averageFrameTime:F2}ms exceeds target {MAX_FRAME_TIME:F2}ms");
            }

            // Cleanup
            foreach (var asteroid in asteroids)
            {
                Object.Destroy(asteroid);
            }
        }

        [Test]
        [Performance]
        public void CollisionDetection_1000Checks_CompletesUnder10ms()
        {
            // Arrange
            var colliders = new SphereCollider[1000];
            for (int i = 0; i < 1000; i++)
            {
                var go = new GameObject($"Collider_{i}");
                colliders[i] = go.AddComponent<SphereCollider>();
                go.transform.position = Random.insideUnitSphere * 100f;
            }

            // Act
            using (var profiler = new PerformanceProfiler("1000 Collision Checks"))
            {
                int collisionCount = 0;
                for (int i = 0; i < colliders.Length; i++)
                {
                    for (int j = i + 1; j < colliders.Length; j++)
                    {
                        if (colliders[i].bounds.Intersects(colliders[j].bounds))
                        {
                            collisionCount++;
                        }
                    }
                }

                // Assert
                Assert.LessOrEqual(profiler.ElapsedTime.TotalMilliseconds, 10.0,
                    "Collision detection took longer than 10ms");
            }

            // Cleanup
            foreach (var collider in colliders)
            {
                Object.DestroyImmediate(collider.gameObject);
            }
        }

        [UnityTest]
        [Performance]
        public IEnumerator MemoryUsage_100Players_StaysUnder500MB()
        {
            // Arrange
            var initialMemory = GC.GetTotalMemory(false);
            var players = new GameObject[100];

            // Act
            for (int i = 0; i < 100; i++)
            {
                players[i] = CreateFullyFeaturedPlayer(i);
                if (i % 10 == 0)
                    yield return null; // Spread creation over frames
            }

            // Wait for systems to initialize
            yield return new WaitForSeconds(2f);

            // Force garbage collection
            GC.Collect();
            yield return null;

            // Assert
            var finalMemory = GC.GetTotalMemory(false);
            var memoryDelta = (finalMemory - initialMemory) / (1024.0 * 1024.0); // Convert to MB

            Assert.LessOrEqual(memoryDelta, 500.0,
                $"Memory usage {memoryDelta:F2}MB exceeds 500MB limit");

            // Cleanup
            foreach (var player in players)
            {
                Object.Destroy(player);
            }
        }

        private GameObject CreateAsteroid()
        {
            var go = new GameObject("TestAsteroid");
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = Random.Range(1f, 10f);
            rb.velocity = Random.insideUnitSphere * 5f;

            var collider = go.AddComponent<SphereCollider>();
            collider.radius = Random.Range(0.5f, 2f);

            go.transform.position = Random.insideUnitSphere * 50f;

            return go;
        }

        private GameObject CreateFullyFeaturedPlayer(int id)
        {
            var go = new GameObject($"Player_{id}");
            go.AddComponent<PlayerController>();
            go.AddComponent<WeaponController>();
            go.AddComponent<NetworkIdentity>();
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>();

            return go;
        }
    }
}
```

### Performance Assertions

```csharp
// Assets/Tests/Utilities/PerformanceAssertions.cs
public static class PerformanceAssertions
{
    public static void AssertFrameRate(float actualFPS, float targetFPS, float tolerance = 5f)
    {
        Assert.GreaterOrEqual(actualFPS, targetFPS - tolerance,
            $"Frame rate {actualFPS:F2} is below target {targetFPS:F2}");
    }

    public static void AssertMemoryUsage(long actualBytes, long maxBytes)
    {
        Assert.LessOrEqual(actualBytes, maxBytes,
            $"Memory usage {actualBytes / 1024.0 / 1024.0:F2}MB exceeds limit {maxBytes / 1024.0 / 1024.0:F2}MB");
    }

    public static void AssertExecutionTime(TimeSpan actual, TimeSpan max)
    {
        Assert.LessOrEqual(actual, max,
            $"Execution time {actual.TotalMilliseconds:F2}ms exceeds limit {max.TotalMilliseconds:F2}ms");
    }
}
```

---

## Integration Test Strategy

### Integration Test Levels

1. **Component Integration**: Two systems working together
2. **System Integration**: Multiple systems coordinating
3. **Full Stack Integration**: Complete feature flow

### Integration Test Framework

```csharp
// Assets/Tests/PlayMode/Integration/GameplayIntegrationTests.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;

namespace AsteroidsRoyale.Tests.Integration
{
    [Category("Integration")]
    public class GameplayIntegrationTests
    {
        private GameManager _gameManager;
        private NetworkManager _networkManager;
        private PlayerController _player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Load test scene
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("EmptyTestScene");

            // Create game manager
            var gmGO = new GameObject("GameManager");
            _gameManager = gmGO.AddComponent<GameManager>();

            // Create network manager
            var nmGO = new GameObject("NetworkManager");
            _networkManager = nmGO.AddComponent<NetworkManager>();

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_player != null)
                Object.Destroy(_player.gameObject);
            if (_gameManager != null)
                Object.Destroy(_gameManager.gameObject);
            if (_networkManager != null)
                Object.Destroy(_networkManager.gameObject);

            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerSpawn_WithNetworkConnection_ReplicatesAcrossClients()
        {
            // Arrange
            _networkManager.Connect("127.0.0.1", 7777);
            yield return new WaitForSeconds(0.5f);

            // Act
            _player = _gameManager.SpawnPlayer(Vector3.zero);
            yield return new WaitForSeconds(0.5f);

            // Assert
            Assert.IsNotNull(_player);
            Assert.IsTrue(_player.GetComponent<NetworkIdentity>().IsSpawned);
            Assert.AreEqual(1, _networkManager.GetSpawnedObjectCount());
        }

        [UnityTest]
        public IEnumerator PlayerMovement_AcrossZoneBoundary_SeamlessTransition()
        {
            // Arrange
            var zone3D = new GameObject("Zone3D").AddComponent<Zone3DManager>();
            _player = _gameManager.SpawnPlayer(new Vector3(99, 0, 0));

            var initialZone = zone3D.GetZoneAtPosition(_player.transform.position);

            // Act - Move player across zone boundary
            var targetPosition = new Vector3(101, 0, 0);
            yield return MovePlayerTo(_player, targetPosition, 2f);

            // Assert
            var finalZone = zone3D.GetZoneAtPosition(_player.transform.position);
            Assert.AreNotEqual(initialZone, finalZone, "Player should have moved to new zone");
            Assert.IsTrue(_player.IsActive, "Player should remain active after zone transition");

            // Cleanup
            Object.Destroy(zone3D.gameObject);
        }

        [UnityTest]
        public IEnumerator CombatSystem_PlayerDestroyAsteroid_UpdatesScoreAndNetwork()
        {
            // Arrange
            _player = _gameManager.SpawnPlayer(Vector3.zero);
            var asteroid = _gameManager.SpawnAsteroid(new Vector3(10, 0, 0));
            var initialScore = _player.Score;

            // Act
            var weapon = _player.GetComponent<WeaponController>();
            weapon.Fire();

            // Wait for projectile to hit
            yield return new WaitForSeconds(1f);

            // Assert
            Assert.IsTrue(asteroid == null || !asteroid.activeInHierarchy,
                "Asteroid should be destroyed");
            Assert.Greater(_player.Score, initialScore,
                "Score should increase");
        }

        private IEnumerator MovePlayerTo(PlayerController player, Vector3 target, float duration)
        {
            var elapsed = 0f;
            var startPos = player.transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = elapsed / duration;
                player.transform.position = Vector3.Lerp(startPos, target, t);
                yield return null;
            }

            player.transform.position = target;
        }
    }
}
```

### Cross-System Integration Tests

```csharp
// Assets/Tests/PlayMode/Integration/NetworkIntegrationTests.cs
[UnityTest]
public IEnumerator NetworkStateReplication_100Players_CorrectStateSync()
{
    // Arrange
    var players = new PlayerController[100];
    var networkManager = CreateNetworkManager();

    // Spawn 100 network players
    for (int i = 0; i < 100; i++)
    {
        players[i] = SpawnNetworkPlayer(i);
        yield return null; // Spread over frames
    }

    // Act - Update all player states
    foreach (var player in players)
    {
        player.transform.position = Random.insideUnitSphere * 100f;
        player.NetworkUpdate(); // Force network update
    }

    yield return new WaitForSeconds(0.5f); // Wait for network sync

    // Assert
    foreach (var player in players)
    {
        var networkState = networkManager.GetPlayerState(player.PlayerId);
        Assert.IsNotNull(networkState);
        Assert.AreEqual(player.transform.position, networkState.Position,
            "Network state should match actual position");
    }

    // Cleanup
    foreach (var player in players)
        Object.Destroy(player.gameObject);
}
```

---

## Network Test Framework

### Network Testing Goals

1. **Latency Simulation**: Test with 0ms, 50ms, 100ms, 200ms latency
2. **Packet Loss**: Simulate 0%, 1%, 5%, 10% packet loss
3. **Jitter**: Test variable latency scenarios
4. **Bandwidth**: Limit bandwidth to mobile speeds (3G, 4G, 5G)
5. **Disconnection**: Handle network dropouts gracefully

### Network Test Infrastructure

```csharp
// Assets/Tests/Mocks/MockNetworkTransport.cs
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsteroidsRoyale.Tests.Mocks
{
    public class MockNetworkTransport : INetworkTransport
    {
        private readonly Queue<DelayedMessage> _messageQueue;
        private NetworkConditions _conditions;

        public NetworkConditions Conditions
        {
            get => _conditions;
            set => _conditions = value;
        }

        public MockNetworkTransport()
        {
            _messageQueue = new Queue<DelayedMessage>();
            _conditions = NetworkConditions.Perfect;
        }

        public void Send(byte[] data, int connectionId)
        {
            // Simulate packet loss
            if (UnityEngine.Random.value < _conditions.PacketLoss)
                return; // Packet lost

            // Calculate delivery time with latency and jitter
            var deliveryTime = Time.time + _conditions.Latency +
                (UnityEngine.Random.value * 2 - 1) * _conditions.Jitter;

            _messageQueue.Enqueue(new DelayedMessage
            {
                Data = data,
                ConnectionId = connectionId,
                DeliveryTime = deliveryTime
            });
        }

        public void Update()
        {
            // Process messages that should be delivered
            while (_messageQueue.Count > 0 &&
                   _messageQueue.Peek().DeliveryTime <= Time.time)
            {
                var message = _messageQueue.Dequeue();
                OnMessageReceived?.Invoke(message.Data, message.ConnectionId);
            }
        }

        public event Action<byte[], int> OnMessageReceived;

        private struct DelayedMessage
        {
            public byte[] Data;
            public int ConnectionId;
            public float DeliveryTime;
        }
    }

    public struct NetworkConditions
    {
        public float Latency;      // In seconds
        public float Jitter;       // In seconds
        public float PacketLoss;   // 0.0 to 1.0
        public float Bandwidth;    // Bytes per second

        public static NetworkConditions Perfect => new NetworkConditions
        {
            Latency = 0f,
            Jitter = 0f,
            PacketLoss = 0f,
            Bandwidth = float.MaxValue
        };

        public static NetworkConditions Mobile3G => new NetworkConditions
        {
            Latency = 0.1f,        // 100ms
            Jitter = 0.02f,        // 20ms
            PacketLoss = 0.05f,    // 5%
            Bandwidth = 384000     // 384 Kbps
        };

        public static NetworkConditions Mobile4G => new NetworkConditions
        {
            Latency = 0.05f,       // 50ms
            Jitter = 0.01f,        // 10ms
            PacketLoss = 0.01f,    // 1%
            Bandwidth = 10000000   // 10 Mbps
        };

        public static NetworkConditions WiFi => new NetworkConditions
        {
            Latency = 0.02f,       // 20ms
            Jitter = 0.005f,       // 5ms
            PacketLoss = 0.001f,   // 0.1%
            Bandwidth = 50000000   // 50 Mbps
        };
    }
}
```

### Network Test Examples

```csharp
// Assets/Tests/PlayMode/Integration/NetworkConditionTests.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;

namespace AsteroidsRoyale.Tests.Integration
{
    [Category("Network")]
    public class NetworkConditionTests
    {
        private MockNetworkTransport _transport;
        private PlayerController _player;

        [SetUp]
        public void SetUp()
        {
            _transport = new MockNetworkTransport();
        }

        [UnityTest]
        public IEnumerator PlayerMovement_With100msLatency_InterpolatesCorrectly()
        {
            // Arrange
            _transport.Conditions = new NetworkConditions
            {
                Latency = 0.1f,
                Jitter = 0.01f,
                PacketLoss = 0f,
                Bandwidth = float.MaxValue
            };

            _player = CreateNetworkPlayer(_transport);
            var targetPosition = new Vector3(10, 0, 0);

            // Act
            _player.SetTargetPosition(targetPosition);

            // Wait for network delay + interpolation
            yield return new WaitForSeconds(0.5f);

            // Assert
            var distance = Vector3.Distance(_player.transform.position, targetPosition);
            Assert.LessOrEqual(distance, 0.1f,
                "Player should reach target position despite latency");
        }

        [UnityTest]
        public IEnumerator StateSync_With5PercentPacketLoss_MaintainsConsistency()
        {
            // Arrange
            _transport.Conditions = NetworkConditions.Mobile3G;
            _player = CreateNetworkPlayer(_transport);

            var syncErrors = 0;
            var totalSyncs = 100;

            // Act
            for (int i = 0; i < totalSyncs; i++)
            {
                var expectedPosition = Random.insideUnitSphere * 10f;
                _player.SetTargetPosition(expectedPosition);

                yield return new WaitForSeconds(0.2f); // Wait for sync

                var actualPosition = _player.transform.position;
                var error = Vector3.Distance(expectedPosition, actualPosition);

                if (error > 1f) // Tolerance threshold
                    syncErrors++;
            }

            // Assert
            var errorRate = (float)syncErrors / totalSyncs;
            Assert.LessOrEqual(errorRate, 0.1f,
                "Error rate should be acceptable even with packet loss");
        }

        [UnityTest]
        public IEnumerator Combat_WithHighLatency_UsesClientPrediction()
        {
            // Arrange
            _transport.Conditions = new NetworkConditions
            {
                Latency = 0.2f, // 200ms - high latency
                Jitter = 0.05f,
                PacketLoss = 0.02f,
                Bandwidth = 1000000
            };

            _player = CreateNetworkPlayer(_transport);
            var weapon = _player.GetComponent<WeaponController>();

            // Act
            var fireTime = Time.time;
            weapon.Fire();

            // Assert - projectile should spawn immediately (client prediction)
            yield return null; // Wait one frame

            var projectiles = Object.FindObjectsOfType<Projectile>();
            Assert.AreEqual(1, projectiles.Length,
                "Projectile should spawn immediately via client prediction");

            var spawnDelay = Time.time - fireTime;
            Assert.LessOrEqual(spawnDelay, 0.05f,
                "Client prediction should provide instant feedback");
        }

        private PlayerController CreateNetworkPlayer(MockNetworkTransport transport)
        {
            var go = new GameObject("NetworkPlayer");
            var player = go.AddComponent<PlayerController>();
            var networkSync = go.AddComponent<NetworkStateSync>();
            networkSync.Transport = transport;

            return player;
        }
    }
}
```

---

## Physics Test Framework

### Physics Testing Requirements

1. **Deterministic**: Same inputs produce same outputs
2. **Reproducible**: Tests give consistent results
3. **Isolated**: Physics tests run in controlled environment
4. **Fast**: Physics tests complete quickly

### Deterministic Physics Setup

```csharp
// Assets/Tests/Utilities/DeterministicPhysics.cs
using UnityEngine;

namespace AsteroidsRoyale.Tests.Utilities
{
    public class DeterministicPhysics
    {
        private const float FIXED_TIMESTEP = 0.02f; // 50Hz
        private const int MAX_PHYSICS_ITERATIONS = 10;

        public static void SetupDeterministicEnvironment()
        {
            Physics.autoSimulation = false;
            Time.fixedDeltaTime = FIXED_TIMESTEP;
            Physics.defaultSolverIterations = MAX_PHYSICS_ITERATIONS;
            Physics.defaultSolverVelocityIterations = MAX_PHYSICS_ITERATIONS;

            // Set deterministic random seed
            Random.InitState(42);
        }

        public static void SimulatePhysics(float duration)
        {
            var steps = Mathf.CeilToInt(duration / FIXED_TIMESTEP);
            for (int i = 0; i < steps; i++)
            {
                Physics.Simulate(FIXED_TIMESTEP);
            }
        }

        public static void ResetPhysicsEnvironment()
        {
            Physics.autoSimulation = true;
        }
    }
}
```

### Physics Test Examples

```csharp
// Assets/Tests/PlayMode/PhysicsTests.cs
using NUnit.Framework;
using UnityEngine;
using AsteroidsRoyale.Tests.Utilities;

namespace AsteroidsRoyale.Tests.Physics
{
    [Category("Physics")]
    public class PhysicsTests
    {
        [SetUp]
        public void SetUp()
        {
            DeterministicPhysics.SetupDeterministicEnvironment();
        }

        [TearDown]
        public void TearDown()
        {
            DeterministicPhysics.ResetPhysicsEnvironment();
        }

        [Test]
        public void Collision_TwoAsteroids_ProducesCorrectImpulse()
        {
            // Arrange
            var asteroid1 = CreateAsteroid(new Vector3(-5, 0, 0), Vector3.right * 10);
            var asteroid2 = CreateAsteroid(new Vector3(5, 0, 0), Vector3.left * 10);

            var initialMomentum1 = asteroid1.velocity * asteroid1.mass;
            var initialMomentum2 = asteroid2.velocity * asteroid2.mass;
            var totalMomentum = initialMomentum1 + initialMomentum2;

            // Act
            DeterministicPhysics.SimulatePhysics(1f);

            // Assert
            var finalMomentum1 = asteroid1.velocity * asteroid1.mass;
            var finalMomentum2 = asteroid2.velocity * asteroid2.mass;
            var finalTotalMomentum = finalMomentum1 + finalMomentum2;

            // Conservation of momentum (within tolerance)
            Assert.AreEqual(totalMomentum.x, finalTotalMomentum.x, 0.01f);
            Assert.AreEqual(totalMomentum.y, finalTotalMomentum.y, 0.01f);
            Assert.AreEqual(totalMomentum.z, finalTotalMomentum.z, 0.01f);

            // Cleanup
            Object.Destroy(asteroid1.gameObject);
            Object.Destroy(asteroid2.gameObject);
        }

        [Test]
        public void Projectile_WithGravityDisabled_TravelsInStraightLine()
        {
            // Arrange
            var projectile = CreateProjectile(Vector3.zero, Vector3.forward * 10);
            projectile.useGravity = false;

            var initialPosition = projectile.position;
            var expectedDirection = Vector3.forward;

            // Act
            DeterministicPhysics.SimulatePhysics(2f);

            // Assert
            var finalPosition = projectile.position;
            var actualDirection = (finalPosition - initialPosition).normalized;

            Assert.AreEqual(expectedDirection.x, actualDirection.x, 0.01f);
            Assert.AreEqual(expectedDirection.y, actualDirection.y, 0.01f);
            Assert.AreEqual(expectedDirection.z, actualDirection.z, 0.01f);

            // Cleanup
            Object.Destroy(projectile.gameObject);
        }

        [Test]
        public void Raycasting_ThroughAsteroidField_FindsCorrectHits()
        {
            // Arrange
            var asteroids = new GameObject[10];
            for (int i = 0; i < 10; i++)
            {
                asteroids[i] = CreateAsteroidAtPosition(new Vector3(i * 2, 0, 0));
            }

            // Act
            var ray = new Ray(new Vector3(-5, 0, 0), Vector3.right);
            var hits = UnityEngine.Physics.RaycastAll(ray, 100f);

            // Assert
            Assert.AreEqual(10, hits.Length, "Should hit all 10 asteroids");

            // Verify hits are in order
            for (int i = 0; i < hits.Length - 1; i++)
            {
                Assert.LessOrEqual(hits[i].distance, hits[i + 1].distance,
                    "Hits should be sorted by distance");
            }

            // Cleanup
            foreach (var asteroid in asteroids)
                Object.Destroy(asteroid);
        }

        private Rigidbody CreateAsteroid(Vector3 position, Vector3 velocity)
        {
            var go = new GameObject("TestAsteroid");
            go.transform.position = position;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 10f;
            rb.velocity = velocity;
            rb.useGravity = false;

            var collider = go.AddComponent<SphereCollider>();
            collider.radius = 1f;

            return rb;
        }

        private Rigidbody CreateProjectile(Vector3 position, Vector3 velocity)
        {
            var go = new GameObject("TestProjectile");
            go.transform.position = position;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.1f;
            rb.velocity = velocity;

            var collider = go.AddComponent<SphereCollider>();
            collider.radius = 0.1f;

            return rb;
        }

        private GameObject CreateAsteroidAtPosition(Vector3 position)
        {
            var go = new GameObject("TestAsteroid");
            go.transform.position = position;

            var collider = go.AddComponent<SphereCollider>();
            collider.radius = 0.5f;

            return go;
        }
    }
}
```

---

## AI Test Framework

### AI Testing Strategy

1. **Behavior Validation**: Verify AI makes correct decisions
2. **State Transitions**: Test behavior tree state changes
3. **Pathfinding**: Validate navigation and obstacle avoidance
4. **Performance**: Ensure AI runs efficiently at scale

### AI Test Framework

```csharp
// Assets/Tests/Utilities/AITestHelpers.cs
using UnityEngine;
using System.Collections.Generic;

namespace AsteroidsRoyale.Tests.Utilities
{
    public class AITestHelpers
    {
        public static BehaviorTreeContext CreateTestContext(AIController ai)
        {
            return new BehaviorTreeContext
            {
                AI = ai,
                Blackboard = new Dictionary<string, object>(),
                DeltaTime = 0.016f
            };
        }

        public static void SimulateBehaviorTree(BehaviorNode root, int iterations)
        {
            var context = CreateTestContext(null);

            for (int i = 0; i < iterations; i++)
            {
                root.Tick(context);
            }
        }

        public static List<Vector3> GeneratePathPoints(Vector3 start, Vector3 end, int waypoints)
        {
            var points = new List<Vector3> { start };

            for (int i = 1; i < waypoints; i++)
            {
                var t = (float)i / waypoints;
                points.Add(Vector3.Lerp(start, end, t));
            }

            points.Add(end);
            return points;
        }
    }
}
```

### AI Behavior Tests

```csharp
// Assets/Tests/EditMode/AI/BehaviorTreeTests.cs
using NUnit.Framework;
using UnityEngine;
using AsteroidsRoyale.AI;
using AsteroidsRoyale.Tests.Utilities;

namespace AsteroidsRoyale.Tests.AI
{
    [Category("AI")]
    [Category("BehaviorTree")]
    public class BehaviorTreeTests
    {
        [Test]
        public void SelectorNode_FirstChildSucceeds_ReturnsSuccess()
        {
            // Arrange
            var selector = new SelectorNode();
            selector.AddChild(new AlwaysSucceedNode());
            selector.AddChild(new AlwaysFailNode());

            var context = AITestHelpers.CreateTestContext(null);

            // Act
            var result = selector.Tick(context);

            // Assert
            Assert.AreEqual(NodeStatus.Success, result);
        }

        [Test]
        public void SequenceNode_AllChildrenSucceed_ReturnsSuccess()
        {
            // Arrange
            var sequence = new SequenceNode();
            sequence.AddChild(new AlwaysSucceedNode());
            sequence.AddChild(new AlwaysSucceedNode());
            sequence.AddChild(new AlwaysSucceedNode());

            var context = AITestHelpers.CreateTestContext(null);

            // Act
            var result = sequence.Tick(context);

            // Assert
            Assert.AreEqual(NodeStatus.Success, result);
        }

        [Test]
        public void SequenceNode_OneChildFails_ReturnsFailure()
        {
            // Arrange
            var sequence = new SequenceNode();
            sequence.AddChild(new AlwaysSucceedNode());
            sequence.AddChild(new AlwaysFailNode());
            sequence.AddChild(new AlwaysSucceedNode());

            var context = AITestHelpers.CreateTestContext(null);

            // Act
            var result = sequence.Tick(context);

            // Assert
            Assert.AreEqual(NodeStatus.Failure, result);
        }

        [Test]
        public void EngageNode_EnemyInRange_MovesTowardEnemy()
        {
            // Arrange
            var ai = CreateAI(Vector3.zero);
            var enemy = CreateEnemy(new Vector3(10, 0, 0));

            var engageNode = new EngageNode();
            var context = AITestHelpers.CreateTestContext(ai);
            context.Blackboard["target"] = enemy;

            // Act
            var result = engageNode.Tick(context);

            // Assert
            Assert.AreEqual(NodeStatus.Running, result);
            Assert.IsNotNull(ai.CurrentPath);
            Assert.Greater(ai.CurrentPath.Count, 0);

            // Cleanup
            Object.Destroy(ai.gameObject);
            Object.Destroy(enemy);
        }

        private AIController CreateAI(Vector3 position)
        {
            var go = new GameObject("TestAI");
            go.transform.position = position;
            var ai = go.AddComponent<AIController>();
            return ai;
        }

        private GameObject CreateEnemy(Vector3 position)
        {
            var go = new GameObject("TestEnemy");
            go.transform.position = position;
            return go;
        }
    }
}
```

### AI Navigation Tests

```csharp
// Assets/Tests/EditMode/AI/NavigationTests.cs
using NUnit.Framework;
using UnityEngine;

namespace AsteroidsRoyale.Tests.AI
{
    [Category("AI")]
    [Category("Navigation")]
    public class NavigationTests
    {
        [Test]
        public void Pathfinding_StraightLine_FindsDirectPath()
        {
            // Arrange
            var start = Vector3.zero;
            var end = new Vector3(10, 0, 0);
            var pathfinder = new AStarPathfinder();

            // Act
            var path = pathfinder.FindPath(start, end);

            // Assert
            Assert.IsNotNull(path);
            Assert.GreaterOrEqual(path.Count, 2);
            Assert.AreEqual(start, path[0]);
            Assert.AreEqual(end, path[path.Count - 1]);
        }

        [Test]
        public void ObstacleAvoidance_WithObstacleInPath_FindsAlternatePath()
        {
            // Arrange
            var start = Vector3.zero;
            var end = new Vector3(10, 0, 0);
            var obstacle = new Vector3(5, 0, 0);

            var pathfinder = new AStarPathfinder();
            pathfinder.AddObstacle(obstacle, 2f);

            // Act
            var path = pathfinder.FindPath(start, end);

            // Assert
            Assert.IsNotNull(path);

            // Verify path avoids obstacle
            foreach (var point in path)
            {
                var distance = Vector3.Distance(point, obstacle);
                Assert.GreaterOrEqual(distance, 2f,
                    "Path should avoid obstacle");
            }
        }

        [Test]
        public void DynamicRepath_TargetMoves_UpdatesPath()
        {
            // Arrange
            var ai = CreateAI(Vector3.zero);
            var target = CreateTarget(new Vector3(10, 0, 0));

            ai.SetTarget(target);
            var initialPath = new List<Vector3>(ai.CurrentPath);

            // Act
            target.transform.position = new Vector3(10, 0, 10);
            ai.UpdatePath();

            // Assert
            Assert.AreNotEqual(initialPath[initialPath.Count - 1],
                              ai.CurrentPath[ai.CurrentPath.Count - 1],
                              "Path should update when target moves");

            // Cleanup
            Object.Destroy(ai.gameObject);
            Object.Destroy(target);
        }
    }
}
```

---

## Continuous Integration Strategy

### CI/CD Pipeline

```yaml
# .github/workflows/unity-tests.yml
name: Unity Tests

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main, develop ]

jobs:
  test:
    name: Run Unity Tests
    runs-on: ubuntu-latest

    steps:
      - name: Checkout Repository
        uses: actions/checkout@v3

      - name: Cache Unity Library
        uses: actions/cache@v3
        with:
          path: Library
          key: Library-${{ hashFiles('Assets/**', 'Packages/**', 'ProjectSettings/**') }}
          restore-keys: |
            Library-

      - name: Run Edit Mode Tests
        uses: game-ci/unity-test-runner@v2
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
        with:
          testMode: EditMode
          githubToken: ${{ secrets.GITHUB_TOKEN }}

      - name: Run Play Mode Tests
        uses: game-ci/unity-test-runner@v2
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
        with:
          testMode: PlayMode
          githubToken: ${{ secrets.GITHUB_TOKEN }}

      - name: Upload Test Results
        uses: actions/upload-artifact@v3
        if: always()
        with:
          name: Test results
          path: artifacts

      - name: Upload Code Coverage
        uses: codecov/codecov-action@v3
        with:
          files: ./artifacts/coverage.xml
          flags: unittests
          name: codecov-unity

  performance:
    name: Performance Tests
    runs-on: ubuntu-latest
    needs: test

    steps:
      - name: Checkout Repository
        uses: actions/checkout@v3

      - name: Run Performance Benchmarks
        uses: game-ci/unity-test-runner@v2
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
        with:
          testMode: PlayMode
          customParameters: -category Performance

      - name: Analyze Performance Results
        run: |
          node tools/scripts/analyze-performance.js

  mobile:
    name: Mobile Device Tests
    runs-on: macos-latest
    needs: test

    steps:
      - name: Checkout Repository
        uses: actions/checkout@v3

      - name: Build iOS
        uses: game-ci/unity-builder@v2
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
        with:
          targetPlatform: iOS

      - name: Run iOS Tests
        run: |
          xcodebuild test -scheme Unity-iPhone -destination 'platform=iOS Simulator,name=iPhone 14'
```

### Test Execution Script

```javascript
// tools/scripts/test-unit.js
const { exec } = require('child_process');
const path = require('path');

const UNITY_PATH = '/Applications/Unity/Hub/Editor/2022.3.10f1/Unity.app/Contents/MacOS/Unity';
const PROJECT_PATH = path.resolve(__dirname, '../..');

function runTests(testMode) {
  return new Promise((resolve, reject) => {
    const command = `${UNITY_PATH} -batchmode -nographics -projectPath "${PROJECT_PATH}" ` +
                   `-runTests -testPlatform ${testMode} -testResults ./TestResults-${testMode}.xml ` +
                   `-logFile -`;

    console.log(`Running ${testMode} tests...`);

    const process = exec(command);

    process.stdout.on('data', (data) => {
      console.log(data.toString());
    });

    process.stderr.on('data', (data) => {
      console.error(data.toString());
    });

    process.on('close', (code) => {
      if (code === 0 || code === 2) { // 2 = tests passed with warnings
        console.log(`${testMode} tests completed successfully`);
        resolve();
      } else {
        reject(new Error(`${testMode} tests failed with code ${code}`));
      }
    });
  });
}

async function main() {
  try {
    await runTests('EditMode');
    await runTests('PlayMode');
    console.log('All tests passed!');
    process.exit(0);
  } catch (error) {
    console.error('Test execution failed:', error);
    process.exit(1);
  }
}

main();
```

---

## Code Coverage Targets

### Coverage Goals by System

| System | Target Coverage | Critical Path Coverage |
|--------|----------------|------------------------|
| Core/SeamlessSpace | 90% | 100% |
| Input System | 85% | 95% |
| Network Layer | 85% | 100% |
| AI Systems | 80% | 90% |
| Performance Managers | 75% | 85% |
| Physics Integration | 80% | 95% |
| Rendering | 70% | 80% |
| Audio | 70% | 75% |
| UI | 75% | 85% |

### Coverage Measurement

```csharp
// Unity Code Coverage Package Configuration
// ProjectSettings/CodeCoverage.json
{
  "enabled": true,
  "generateAdditionalMetrics": true,
  "generateHistoryMetrics": true,
  "generateBadge": true,
  "assemblyFilters": [
    "+AsteroidsRoyale.Core",
    "+AsteroidsRoyale.Input",
    "+AsteroidsRoyale.Performance",
    "+AsteroidsRoyale.Network",
    "+AsteroidsRoyale.AI",
    "+AsteroidsRoyale.Zone3D",
    "-AsteroidsRoyale.Tests.*"
  ],
  "pathFilters": [
    "+Assets/src/**",
    "-Assets/Tests/**",
    "-Assets/ThirdParty/**"
  ],
  "reportFormats": [
    "Html",
    "Xml",
    "Json"
  ]
}
```

### Coverage Report Generation

```bash
# Generate code coverage report
unity -batchmode -nographics \
  -projectPath . \
  -runTests \
  -testPlatform EditMode \
  -enableCodeCoverage \
  -coverageResultsPath ./CodeCoverage \
  -coverageOptions "generateHtmlReport;generateBadgeReport;assemblyFilters:+AsteroidsRoyale.*"
```

---

## Mobile Testing Strategy

### Mobile Test Categories

1. **Device Compatibility**: Test on various devices (iOS, Android)
2. **Performance**: Frame rate, battery usage, thermal management
3. **Input**: Touch gestures, multi-touch, screen orientations
4. **Network**: Mobile network conditions (3G, 4G, 5G, WiFi)
5. **Resource Management**: Memory limits, storage constraints

### Mobile Device Farm Integration

```yaml
# .github/workflows/mobile-tests.yml
mobile-tests:
  name: Mobile Device Tests
  runs-on: macos-latest

  strategy:
    matrix:
      device:
        - iPhone 14 Pro
        - iPhone SE (3rd generation)
        - iPad Pro (12.9-inch)
        - Samsung Galaxy S22
        - Google Pixel 7

  steps:
    - name: Run on ${{ matrix.device }}
      uses: mobile-dev-inc/action-maestro-cloud@v1
      with:
        api-key: ${{ secrets.MAESTRO_CLOUD_API_KEY }}
        app-file: build/AsteroidsRoyale.ipa
        device: ${{ matrix.device }}
        workspace: .maestro
```

### Mobile-Specific Tests

```csharp
// Assets/Tests/PlayMode/Mobile/TouchInputTests.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;

namespace AsteroidsRoyale.Tests.Mobile
{
    [Category("Mobile")]
    [Category("Input")]
    public class TouchInputTests
    {
        [UnityTest]
        public IEnumerator MultiTouch_TwoFingerPinch_ZoomsCamera()
        {
            // Arrange
            var inputManager = new GameObject("InputManager").AddComponent<MobileInputManager>();
            var camera = Camera.main;
            var initialFOV = camera.fieldOfView;

            // Simulate pinch gesture
            var touch1Start = new Vector2(Screen.width * 0.3f, Screen.height * 0.5f);
            var touch2Start = new Vector2(Screen.width * 0.7f, Screen.height * 0.5f);
            var touch1End = new Vector2(Screen.width * 0.4f, Screen.height * 0.5f);
            var touch2End = new Vector2(Screen.width * 0.6f, Screen.height * 0.5f);

            // Act
            inputManager.SimulatePinch(touch1Start, touch2Start, touch1End, touch2End, 0.5f);
            yield return new WaitForSeconds(0.6f);

            // Assert
            Assert.AreNotEqual(initialFOV, camera.fieldOfView,
                "Camera FOV should change after pinch");

            // Cleanup
            Object.Destroy(inputManager.gameObject);
        }

        [UnityTest]
        public IEnumerator Touch_LongPress_ShowsContextMenu()
        {
            // Arrange
            var inputManager = new GameObject("InputManager").AddComponent<MobileInputManager>();
            var contextMenu = GameObject.Find("ContextMenu");

            Assert.IsFalse(contextMenu.activeSelf, "Context menu should be hidden initially");

            // Act
            var touchPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            inputManager.SimulateLongPress(touchPosition, 1.0f);
            yield return new WaitForSeconds(1.1f);

            // Assert
            Assert.IsTrue(contextMenu.activeSelf, "Context menu should appear after long press");

            // Cleanup
            Object.Destroy(inputManager.gameObject);
        }
    }
}
```

### Performance Monitoring on Mobile

```csharp
// Assets/Tests/PlayMode/Mobile/DevicePerformanceTests.cs
[UnityTest]
public IEnumerator Performance_100Players_MaintainsTargetFPS()
{
    // Arrange
    var targetFPS = GetDeviceTargetFPS(); // 60 for high-end, 30 for low-end
    var players = new GameObject[100];

    // Create 100 players
    for (int i = 0; i < 100; i++)
    {
        players[i] = CreatePlayer();
        if (i % 10 == 0) yield return null;
    }

    // Warm up
    yield return new WaitForSeconds(2f);

    // Act
    var frameCount = 0;
    var totalFPS = 0f;
    var duration = 10f;
    var elapsed = 0f;

    while (elapsed < duration)
    {
        var currentFPS = 1f / Time.deltaTime;
        totalFPS += currentFPS;
        frameCount++;
        elapsed += Time.deltaTime;
        yield return null;
    }

    // Assert
    var averageFPS = totalFPS / frameCount;
    Assert.GreaterOrEqual(averageFPS, targetFPS * 0.9f,
        $"Average FPS {averageFPS:F2} below target {targetFPS}");

    // Cleanup
    foreach (var player in players)
        Object.Destroy(player);
}

private int GetDeviceTargetFPS()
{
    // Determine target based on device capability
    #if UNITY_IOS
        if (UnityEngine.iOS.Device.generation >= UnityEngine.iOS.DeviceGeneration.iPhone12)
            return 60;
        return 30;
    #elif UNITY_ANDROID
        if (SystemInfo.systemMemorySize >= 6000)
            return 60;
        return 30;
    #else
        return 60;
    #endif
}
```

---

## Test Templates and Examples

### Unit Test Template

```csharp
// Assets/Tests/EditMode/Templates/UnitTestTemplate.cs
using NUnit.Framework;
using UnityEngine;

namespace AsteroidsRoyale.Tests.Templates
{
    /// <summary>
    /// Template for creating unit tests
    /// Replace ComponentName with actual component being tested
    /// </summary>
    [Category("Unit")]
    public class ComponentNameTests
    {
        private ComponentName _component;

        [SetUp]
        public void SetUp()
        {
            // Initialize test subject and dependencies
            _component = new ComponentName();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up resources
            _component = null;
        }

        [Test]
        public void MethodName_WithValidInput_ReturnsExpectedResult()
        {
            // Arrange
            var input = "test input";
            var expectedOutput = "expected result";

            // Act
            var actualOutput = _component.MethodName(input);

            // Assert
            Assert.AreEqual(expectedOutput, actualOutput);
        }

        [Test]
        public void MethodName_WithNullInput_ThrowsArgumentNullException()
        {
            // Arrange
            string input = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _component.MethodName(input));
        }

        [Test]
        public void PropertyName_WhenSet_RaisesPropertyChangedEvent()
        {
            // Arrange
            var eventRaised = false;
            _component.PropertyChanged += (s, e) => eventRaised = true;

            // Act
            _component.PropertyName = "new value";

            // Assert
            Assert.IsTrue(eventRaised);
        }
    }
}
```

### Integration Test Template

```csharp
// Assets/Tests/PlayMode/Templates/IntegrationTestTemplate.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;

namespace AsteroidsRoyale.Tests.Templates
{
    /// <summary>
    /// Template for creating integration tests
    /// Tests interaction between multiple systems
    /// </summary>
    [Category("Integration")]
    public class SystemIntegrationTests
    {
        private GameObject _testObject;
        private SystemA _systemA;
        private SystemB _systemB;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Create test objects
            _testObject = new GameObject("TestObject");
            _systemA = _testObject.AddComponent<SystemA>();
            _systemB = _testObject.AddComponent<SystemB>();

            // Wait for initialization
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // Clean up
            if (_testObject != null)
                Object.Destroy(_testObject);

            yield return null;
        }

        [UnityTest]
        public IEnumerator SystemA_SendsDataTo_SystemB_DataReceivedCorrectly()
        {
            // Arrange
            var testData = new TestData { Value = 42 };
            var dataReceived = false;

            _systemB.OnDataReceived += (data) => {
                dataReceived = true;
                Assert.AreEqual(testData.Value, data.Value);
            };

            // Act
            _systemA.SendData(testData);

            // Wait for async processing
            yield return new WaitForSeconds(0.5f);

            // Assert
            Assert.IsTrue(dataReceived, "System B should receive data from System A");
        }
    }
}
```

### Performance Test Template

```csharp
// Assets/Tests/PlayMode/Templates/PerformanceTestTemplate.cs
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using AsteroidsRoyale.Tests.Utilities;

namespace AsteroidsRoyale.Tests.Templates
{
    [Category("Performance")]
    public class PerformanceBenchmarkTemplate
    {
        private const float MAX_EXECUTION_TIME = 10f; // milliseconds
        private const int ITERATIONS = 1000;

        [Test]
        [Performance]
        public void Operation_ExecutesWithinTimeLimit()
        {
            // Arrange
            var component = new ComponentUnderTest();

            // Act & Assert
            using (var profiler = new PerformanceProfiler("Operation Benchmark"))
            {
                for (int i = 0; i < ITERATIONS; i++)
                {
                    component.PerformOperation();
                }

                var averageTime = profiler.ElapsedTime.TotalMilliseconds / ITERATIONS;
                Assert.LessOrEqual(averageTime, MAX_EXECUTION_TIME,
                    $"Average execution time {averageTime:F4}ms exceeds limit {MAX_EXECUTION_TIME}ms");
            }
        }

        [UnityTest]
        [Performance]
        public IEnumerator FrameRate_UnderLoad_MaintainsTarget()
        {
            // Arrange
            const float targetFPS = 60f;
            const float minAcceptableFPS = 55f;

            CreateTestLoad();

            // Warm up
            yield return new WaitForSeconds(1f);

            // Measure
            var frameCount = 0;
            var totalFPS = 0f;

            for (int i = 0; i < 300; i++)
            {
                totalFPS += 1f / Time.deltaTime;
                frameCount++;
                yield return null;
            }

            var averageFPS = totalFPS / frameCount;
            Assert.GreaterOrEqual(averageFPS, minAcceptableFPS,
                $"Average FPS {averageFPS:F2} below minimum {minAcceptableFPS}");
        }

        private void CreateTestLoad()
        {
            // Create performance-heavy scenario
        }
    }
}
```

---

## Summary

This TDD Framework Architecture provides:

1. **Comprehensive Testing**: Unit, integration, performance, network, physics, AI, and mobile tests
2. **Unity Integration**: Full support for Edit Mode and Play Mode tests
3. **Mock Framework**: Isolated testing with configurable mock services
4. **Performance Monitoring**: Built-in profiling and benchmarking
5. **CI/CD Ready**: Automated testing in continuous integration pipeline
6. **Mobile Support**: Device-specific testing strategies
7. **Code Coverage**: Defined targets and measurement tools
8. **Templates**: Reusable patterns for quick test creation

### Next Steps

1. Implement mock services for all major systems
2. Create test fixtures for common scenarios
3. Set up CI/CD pipeline
4. Integrate code coverage reporting
5. Configure mobile device testing
6. Write initial test suite following templates
7. Train team on TDD practices

---

**Document Status**: Architecture Complete - Ready for Implementation
**Review Required**: Yes
**Stakeholders**: Development Team, QA Team, DevOps Team
