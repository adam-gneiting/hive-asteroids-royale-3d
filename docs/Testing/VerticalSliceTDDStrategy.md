# Vertical Slice TDD Strategy
## Asteroids Royale 3D - Test-Driven Development Plan

**Version:** 1.0.0
**Date:** 2025-10-01
**Status:** Implementation Ready
**Target Coverage:** 80%+ for critical systems

---

## Table of Contents

1. [Overview](#overview)
2. [Test Strategy Foundation](#test-strategy-foundation)
3. [Core Infrastructure Tests](#core-infrastructure-tests)
4. [Input System Tests](#input-system-tests)
5. [Physics System Tests](#physics-system-tests)
6. [Network System Tests](#network-system-tests)
7. [Integration Tests](#integration-tests)
8. [Performance Tests](#performance-tests)
9. [Mock Service Specifications](#mock-service-specifications)
10. [Test Fixture Patterns](#test-fixture-patterns)
11. [CI/CD Integration](#cicd-integration)
12. [Coverage Targets](#coverage-targets)

---

## Overview

### TDD Approach for Vertical Slice

The vertical slice focuses on **player movement with portal transition**, testing end-to-end functionality from input to network synchronization.

**Key Components:**
- ServiceLocator pattern for dependency injection
- EventBus for decoupled communication
- ObjectPool for efficient resource management
- Input processing (touch, network sync)
- Physics (movement, portal transitions)
- Network state replication

**Test Pyramid:**
```
         /\
        /E2E\        5% - Full player journey tests
       /------\
      /Integr.\     15% - System interaction tests
     /----------\
    /   Unit     \   80% - Component tests
   /--------------\
```

---

## Test Strategy Foundation

### Test Categories

#### 1. Unit Tests (Edit Mode)
- **Location:** `/tests/EditMode/`
- **Execution:** Fast (<5 seconds total)
- **Focus:** Pure logic, data structures, utilities
- **Framework:** NUnit, no Unity runtime

#### 2. Integration Tests (Play Mode)
- **Location:** `/tests/PlayMode/Integration/`
- **Execution:** Medium (30-60 seconds)
- **Focus:** System interactions, MonoBehaviour lifecycle
- **Framework:** Unity Test Runner

#### 3. Performance Tests (Play Mode)
- **Location:** `/tests/PlayMode/Performance/`
- **Execution:** Slow (2-5 minutes)
- **Focus:** Frame rate, memory, network bandwidth
- **Framework:** Unity Performance Testing Package

### Naming Conventions

```csharp
// Test Files
{ComponentName}Tests.cs           // Unit: ServiceLocatorTests.cs
{System}IntegrationTests.cs       // Integration: InputNetworkIntegrationTests.cs
{Feature}PerformanceTests.cs      // Performance: PortalTransitionPerformanceTests.cs

// Test Methods
[Test]
public void {Method}_{Scenario}_{ExpectedBehavior}()
// Example: Register_WithValidService_StoresInContainer()
```

---

## Core Infrastructure Tests

### 1. ServiceLocator Tests

**File:** `/tests/EditMode/Core/ServiceLocatorTests.cs`

```csharp
using NUnit.Framework;
using AsteroidsRoyale.Core;

namespace AsteroidsRoyale.Tests.Core
{
    [Category("Unit")]
    [Category("Core")]
    public class ServiceLocatorTests
    {
        private ServiceLocator _locator;

        [SetUp]
        public void SetUp()
        {
            _locator = new ServiceLocator();
        }

        [TearDown]
        public void TearDown()
        {
            _locator.Clear();
            _locator = null;
        }

        [Test]
        public void Register_WithValidService_StoresInContainer()
        {
            // Arrange
            var mockService = new MockInputService();

            // Act
            _locator.Register<IInputService>(mockService);

            // Assert
            Assert.IsTrue(_locator.IsRegistered<IInputService>());
        }

        [Test]
        public void Resolve_WithRegisteredService_ReturnsCorrectInstance()
        {
            // Arrange
            var mockService = new MockInputService();
            _locator.Register<IInputService>(mockService);

            // Act
            var resolved = _locator.Resolve<IInputService>();

            // Assert
            Assert.AreSame(mockService, resolved);
        }

        [Test]
        public void Resolve_WithUnregisteredService_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ServiceNotRegisteredException>(() =>
                _locator.Resolve<IInputService>());
        }

        [Test]
        public void Register_SameServiceTwice_OverwritesPrevious()
        {
            // Arrange
            var service1 = new MockInputService { Id = 1 };
            var service2 = new MockInputService { Id = 2 };

            // Act
            _locator.Register<IInputService>(service1);
            _locator.Register<IInputService>(service2);
            var resolved = _locator.Resolve<IInputService>();

            // Assert
            Assert.AreEqual(2, ((MockInputService)resolved).Id);
        }

        [Test]
        public void Clear_AfterRegistration_RemovesAllServices()
        {
            // Arrange
            _locator.Register<IInputService>(new MockInputService());
            _locator.Register<IPhysicsService>(new MockPhysicsService());

            // Act
            _locator.Clear();

            // Assert
            Assert.IsFalse(_locator.IsRegistered<IInputService>());
            Assert.IsFalse(_locator.IsRegistered<IPhysicsService>());
        }
    }
}
```

### 2. EventBus Tests

**File:** `/tests/EditMode/Core/EventBusTests.cs`

```csharp
[Category("Unit")]
[Category("Core")]
public class EventBusTests
{
    private EventBus _eventBus;
    private bool _eventReceived;
    private TestEvent _receivedEvent;

    [SetUp]
    public void SetUp()
    {
        _eventBus = new EventBus();
        _eventReceived = false;
        _receivedEvent = null;
    }

    [Test]
    public void Subscribe_WithValidHandler_RegistersListener()
    {
        // Act
        _eventBus.Subscribe<TestEvent>(OnTestEvent);

        // Assert
        Assert.AreEqual(1, _eventBus.GetSubscriberCount<TestEvent>());
    }

    [Test]
    public void Publish_WithSubscriber_InvokesHandler()
    {
        // Arrange
        _eventBus.Subscribe<TestEvent>(OnTestEvent);
        var testEvent = new TestEvent { Value = 42 };

        // Act
        _eventBus.Publish(testEvent);

        // Assert
        Assert.IsTrue(_eventReceived);
        Assert.AreEqual(42, _receivedEvent.Value);
    }

    [Test]
    public void Unsubscribe_AfterSubscribing_RemovesListener()
    {
        // Arrange
        _eventBus.Subscribe<TestEvent>(OnTestEvent);

        // Act
        _eventBus.Unsubscribe<TestEvent>(OnTestEvent);

        // Assert
        Assert.AreEqual(0, _eventBus.GetSubscriberCount<TestEvent>());
    }

    [Test]
    public void Publish_WithMultipleSubscribers_InvokesAllHandlers()
    {
        // Arrange
        int callCount = 0;
        _eventBus.Subscribe<TestEvent>(e => callCount++);
        _eventBus.Subscribe<TestEvent>(e => callCount++);
        _eventBus.Subscribe<TestEvent>(e => callCount++);

        // Act
        _eventBus.Publish(new TestEvent());

        // Assert
        Assert.AreEqual(3, callCount);
    }

    private void OnTestEvent(TestEvent e)
    {
        _eventReceived = true;
        _receivedEvent = e;
    }

    private class TestEvent
    {
        public int Value { get; set; }
    }
}
```

### 3. ObjectPool Tests

**File:** `/tests/EditMode/Core/ObjectPoolTests.cs`

```csharp
[Category("Unit")]
[Category("Core")]
public class ObjectPoolTests
{
    private ObjectPool<Projectile> _pool;
    private int _createCount;

    [SetUp]
    public void SetUp()
    {
        _createCount = 0;
        _pool = new ObjectPool<Projectile>(
            createFunc: () => {
                _createCount++;
                return new Projectile();
            },
            onGet: obj => obj.OnSpawn(),
            onRelease: obj => obj.OnDespawn(),
            maxSize: 10
        );
    }

    [Test]
    public void Get_OnFirstCall_CreatesNewInstance()
    {
        // Act
        var obj = _pool.Get();

        // Assert
        Assert.IsNotNull(obj);
        Assert.AreEqual(1, _createCount);
    }

    [Test]
    public void Release_AfterGet_ReturnsToPool()
    {
        // Arrange
        var obj = _pool.Get();

        // Act
        _pool.Release(obj);

        // Assert
        Assert.AreEqual(1, _pool.AvailableCount);
    }

    [Test]
    public void Get_AfterRelease_ReusesInstance()
    {
        // Arrange
        var obj1 = _pool.Get();
        _pool.Release(obj1);

        // Act
        var obj2 = _pool.Get();

        // Assert
        Assert.AreSame(obj1, obj2);
        Assert.AreEqual(1, _createCount); // No new instance created
    }

    [Test]
    public void Release_BeyondMaxSize_DiscardsObject()
    {
        // Arrange
        var objects = new List<Projectile>();
        for (int i = 0; i < 15; i++)
        {
            objects.Add(_pool.Get());
        }

        // Act
        foreach (var obj in objects)
        {
            _pool.Release(obj);
        }

        // Assert
        Assert.LessOrEqual(_pool.AvailableCount, 10);
    }

    [Test]
    public void Clear_AfterOperations_RemovesAllObjects()
    {
        // Arrange
        var obj = _pool.Get();
        _pool.Release(obj);

        // Act
        _pool.Clear();

        // Assert
        Assert.AreEqual(0, _pool.AvailableCount);
    }

    private class Projectile
    {
        public bool IsActive { get; set; }

        public void OnSpawn()
        {
            IsActive = true;
        }

        public void OnDespawn()
        {
            IsActive = false;
        }
    }
}
```

---

## Input System Tests

### 1. Touch Input Processing

**File:** `/tests/EditMode/Input/TouchProcessorTests.cs`

```csharp
[Category("Unit")]
[Category("Input")]
public class TouchProcessorTests
{
    private TouchProcessor _processor;
    private MockEventBus _eventBus;

    [SetUp]
    public void SetUp()
    {
        _eventBus = new MockEventBus();
        _processor = new TouchProcessor(_eventBus);
    }

    [Test]
    public void ProcessTouch_Tap_PublishesTapEvent()
    {
        // Arrange
        var touchData = new TouchData
        {
            Phase = TouchPhase.Began,
            Position = new Vector2(100, 100),
            Timestamp = 0f
        };

        // Act
        _processor.ProcessTouch(touchData);
        _processor.ProcessTouch(new TouchData
        {
            Phase = TouchPhase.Ended,
            Position = new Vector2(100, 100),
            Timestamp = 0.1f
        });

        // Assert
        Assert.AreEqual(1, _eventBus.GetPublishCount<TapEvent>());
    }

    [Test]
    public void ProcessTouch_Swipe_DetectsCorrectDirection()
    {
        // Arrange
        var startPos = new Vector2(100, 100);
        var endPos = new Vector2(200, 100); // Swipe right

        // Act
        _processor.ProcessTouch(new TouchData
        {
            Phase = TouchPhase.Began,
            Position = startPos,
            Timestamp = 0f
        });

        _processor.ProcessTouch(new TouchData
        {
            Phase = TouchPhase.Moved,
            Position = endPos,
            Timestamp = 0.2f
        });

        _processor.ProcessTouch(new TouchData
        {
            Phase = TouchPhase.Ended,
            Position = endPos,
            Timestamp = 0.3f
        });

        // Assert
        var swipeEvent = _eventBus.GetLastEvent<SwipeEvent>();
        Assert.IsNotNull(swipeEvent);
        Assert.AreEqual(SwipeDirection.Right, swipeEvent.Direction);
    }

    [Test]
    public void ProcessTouch_MultiTouch_TracksSeparateFingers()
    {
        // Arrange & Act
        _processor.ProcessTouch(new TouchData
        {
            FingerId = 0,
            Phase = TouchPhase.Began,
            Position = new Vector2(100, 100)
        });

        _processor.ProcessTouch(new TouchData
        {
            FingerId = 1,
            Phase = TouchPhase.Began,
            Position = new Vector2(200, 100)
        });

        // Assert
        Assert.AreEqual(2, _processor.ActiveTouchCount);
    }
}
```

### 2. Gesture Recognition

**File:** `/tests/EditMode/Input/GestureRecognizerTests.cs`

```csharp
[Category("Unit")]
[Category("Input")]
public class GestureRecognizerTests
{
    private GestureRecognizer _recognizer;
    private List<IGesture> _recognizedGestures;

    [SetUp]
    public void SetUp()
    {
        _recognizer = new GestureRecognizer();
        _recognizedGestures = new List<IGesture>();
        _recognizer.OnGestureRecognized += g => _recognizedGestures.Add(g);
    }

    [Test]
    public void Recognize_PinchGesture_DetectsPinchZoom()
    {
        // Arrange
        var touch1Start = new Vector2(100, 100);
        var touch2Start = new Vector2(200, 100);
        var touch1End = new Vector2(120, 100);
        var touch2End = new Vector2(180, 100);

        // Act
        _recognizer.BeginGesture(0, touch1Start, 0f);
        _recognizer.BeginGesture(1, touch2Start, 0f);
        _recognizer.UpdateGesture(0, touch1End, 0.1f);
        _recognizer.UpdateGesture(1, touch2End, 0.1f);
        _recognizer.EndGesture(0, touch1End, 0.2f);
        _recognizer.EndGesture(1, touch2End, 0.2f);

        // Assert
        Assert.AreEqual(1, _recognizedGestures.Count);
        Assert.IsInstanceOf<PinchGesture>(_recognizedGestures[0]);

        var pinch = (PinchGesture)_recognizedGestures[0];
        Assert.Less(pinch.Scale, 1.0f); // Pinch in
    }

    [Test]
    public void Recognize_LongPress_RequiresMinimumDuration()
    {
        // Arrange
        var position = new Vector2(100, 100);

        // Act - Short press (< 0.5s)
        _recognizer.BeginGesture(0, position, 0f);
        _recognizer.UpdateGesture(0, position, 0.2f);
        _recognizer.EndGesture(0, position, 0.2f);

        // Assert
        Assert.AreEqual(0, _recognizedGestures.OfType<LongPressGesture>().Count());

        // Act - Long press (> 0.5s)
        _recognizedGestures.Clear();
        _recognizer.BeginGesture(0, position, 0f);
        _recognizer.UpdateGesture(0, position, 0.6f);

        // Assert
        Assert.AreEqual(1, _recognizedGestures.OfType<LongPressGesture>().Count());
    }
}
```

### 3. Network Input Synchronization

**File:** `/tests/EditMode/Input/NetworkInputSyncTests.cs`

```csharp
[Category("Unit")]
[Category("Input")]
[Category("Network")]
public class NetworkInputSyncTests
{
    private NetworkInputSync _sync;
    private MockNetworkService _network;
    private List<InputCommand> _sentCommands;

    [SetUp]
    public void SetUp()
    {
        _network = new MockNetworkService();
        _sync = new NetworkInputSync(_network);
        _sentCommands = new List<InputCommand>();
        _network.OnMessageSent += msg => _sentCommands.Add(msg as InputCommand);
    }

    [Test]
    public void SendInput_LocalCommand_SendsToServer()
    {
        // Arrange
        var command = new InputCommand
        {
            Type = InputType.Movement,
            Direction = new Vector2(1, 0),
            Timestamp = 0.1f
        };

        // Act
        _sync.SendInput(command);

        // Assert
        Assert.AreEqual(1, _sentCommands.Count);
        Assert.AreEqual(InputType.Movement, _sentCommands[0].Type);
    }

    [Test]
    public void ProcessInput_RemoteCommand_AppliesWithInterpolation()
    {
        // Arrange
        var remoteCommand = new InputCommand
        {
            PlayerId = 2,
            Type = InputType.Movement,
            Direction = new Vector2(0, 1),
            Timestamp = 0.5f
        };

        // Act
        _sync.ReceiveInput(remoteCommand);
        var interpolated = _sync.GetInterpolatedInput(2, 0.55f);

        // Assert
        Assert.IsNotNull(interpolated);
        Assert.AreEqual(new Vector2(0, 1), interpolated.Direction);
    }

    [Test]
    public void SendInput_UnderPacketLoss_ResendsImportantCommands()
    {
        // Arrange
        _network.SimulatedPacketLoss = 0.5f;
        var importantCommand = new InputCommand
        {
            Type = InputType.Fire,
            IsImportant = true,
            Timestamp = 0.1f
        };

        // Act
        for (int i = 0; i < 10; i++)
        {
            _sync.SendInput(importantCommand);
        }

        // Assert - Important commands should be sent multiple times
        Assert.Greater(_network.SendAttempts, 10);
    }
}
```

---

## Physics System Tests

### 1. Movement and Rotation

**File:** `/tests/PlayMode/Physics/PlayerMovementTests.cs`

```csharp
[Category("Integration")]
[Category("Physics")]
public class PlayerMovementTests
{
    private GameObject _playerObj;
    private PlayerController _player;
    private Rigidbody _rigidbody;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _playerObj = new GameObject("TestPlayer");
        _player = _playerObj.AddComponent<PlayerController>();
        _rigidbody = _playerObj.AddComponent<Rigidbody>();
        _rigidbody.useGravity = false;

        yield return null; // Wait one frame for initialization
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_playerObj != null)
            Object.Destroy(_playerObj);
        yield return null;
    }

    [UnityTest]
    public IEnumerator ApplyThrust_WithInput_AcceleratesPlayer()
    {
        // Arrange
        var initialVelocity = _rigidbody.velocity;
        var thrustDirection = Vector3.forward;

        // Act
        _player.ApplyThrust(thrustDirection, 1.0f);
        yield return new WaitForFixedUpdate();

        // Assert
        Assert.Greater(_rigidbody.velocity.magnitude, initialVelocity.magnitude);
        Assert.AreEqual(thrustDirection.normalized,
            _rigidbody.velocity.normalized,
            Vector3.kEpsilon);
    }

    [UnityTest]
    public IEnumerator Rotate_WithTorque_ChangesOrientation()
    {
        // Arrange
        var initialRotation = _playerObj.transform.rotation;
        var rotationInput = 1.0f; // Clockwise

        // Act
        _player.ApplyRotation(rotationInput);
        yield return new WaitForSeconds(0.5f);

        // Assert
        Assert.AreNotEqual(initialRotation, _playerObj.transform.rotation);
    }

    [UnityTest]
    public IEnumerator Movement_WithMaxSpeed_ClampedVelocity()
    {
        // Arrange
        _player.MaxSpeed = 10f;

        // Act - Apply excessive thrust
        for (int i = 0; i < 10; i++)
        {
            _player.ApplyThrust(Vector3.forward, 10f);
            yield return new WaitForFixedUpdate();
        }

        // Assert
        Assert.LessOrEqual(_rigidbody.velocity.magnitude, _player.MaxSpeed * 1.01f);
    }
}
```

### 2. Portal Transition Mechanics

**File:** `/tests/PlayMode/Physics/PortalTransitionTests.cs`

```csharp
[Category("Integration")]
[Category("Physics")]
public class PortalTransitionTests
{
    private GameObject _playerObj;
    private PlayerController _player;
    private PortalController _portal;
    private Zone3DManager _zoneManager;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Create zone manager
        var zoneObj = new GameObject("ZoneManager");
        _zoneManager = zoneObj.AddComponent<Zone3DManager>();
        _zoneManager.ZoneSize = new Vector3(100, 100, 100);

        // Create player
        _playerObj = new GameObject("TestPlayer");
        _player = _playerObj.AddComponent<PlayerController>();
        _playerObj.AddComponent<Rigidbody>().useGravity = false;
        _playerObj.transform.position = new Vector3(99, 0, 0); // Near boundary

        // Create portal
        var portalObj = new GameObject("Portal");
        _portal = portalObj.AddComponent<PortalController>();
        _portal.transform.position = new Vector3(100, 0, 0); // At boundary

        yield return null;
    }

    [UnityTest]
    public IEnumerator PortalCross_MovingForward_TransitionsToNewZone()
    {
        // Arrange
        var initialZone = _zoneManager.GetZoneAtPosition(_player.transform.position);
        Assert.IsNotNull(initialZone);

        // Act - Move through portal
        _player.ApplyThrust(Vector3.right, 5f);
        yield return new WaitForSeconds(1f);

        // Assert
        var finalZone = _zoneManager.GetZoneAtPosition(_player.transform.position);
        Assert.AreNotEqual(initialZone, finalZone);
        Assert.IsTrue(_player.IsActive);
    }

    [UnityTest]
    public IEnumerator PortalCross_PreservesVelocity_AfterTransition()
    {
        // Arrange
        var velocity = new Vector3(5, 0, 0);
        _player.GetComponent<Rigidbody>().velocity = velocity;

        // Act
        _player.ApplyThrust(Vector3.right, 10f);
        yield return new WaitForSeconds(0.5f); // Cross portal

        // Assert
        var finalVelocity = _player.GetComponent<Rigidbody>().velocity;
        Assert.AreEqual(velocity.magnitude, finalVelocity.magnitude, 0.1f);
    }

    [UnityTest]
    public IEnumerator PortalCross_NetworkSync_ReplicatesPosition()
    {
        // Arrange
        var networkIdentity = _playerObj.AddComponent<NetworkIdentity>();
        networkIdentity.IsLocalPlayer = true;
        var mockNetwork = new MockNetworkService();

        // Act
        _player.ApplyThrust(Vector3.right, 10f);
        yield return new WaitForSeconds(1f);

        // Assert
        Assert.Greater(mockNetwork.GetSentMessages().Count, 0);
        var lastMessage = mockNetwork.GetSentMessages().Last();
        Assert.IsInstanceOf<PlayerStateMessage>(lastMessage);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Object.Destroy(_playerObj);
        Object.Destroy(_portal.gameObject);
        Object.Destroy(_zoneManager.gameObject);
        yield return null;
    }
}
```

### 3. Deterministic Physics

**File:** `/tests/PlayMode/Physics/DeterministicPhysicsTests.cs`

```csharp
[Category("Integration")]
[Category("Physics")]
public class DeterministicPhysicsTests
{
    [SetUp]
    public void SetUp()
    {
        Physics.autoSimulation = false;
        Time.fixedDeltaTime = 0.02f; // 50Hz
        Random.InitState(12345); // Fixed seed
    }

    [TearDown]
    public void TearDown()
    {
        Physics.autoSimulation = true;
    }

    [Test]
    public void PhysicsStep_SameInput_ProducesSameOutput()
    {
        // Arrange
        var results1 = RunPhysicsSimulation();

        // Reset
        TearDown();
        SetUp();

        // Act
        var results2 = RunPhysicsSimulation();

        // Assert
        for (int i = 0; i < results1.Count; i++)
        {
            Assert.AreEqual(results1[i].position, results2[i].position);
            Assert.AreEqual(results1[i].velocity, results2[i].velocity);
        }
    }

    private List<(Vector3 position, Vector3 velocity)> RunPhysicsSimulation()
    {
        var results = new List<(Vector3, Vector3)>();

        var obj = new GameObject("TestObj");
        var rb = obj.AddComponent<Rigidbody>();
        rb.velocity = new Vector3(5, 0, 0);

        for (int i = 0; i < 100; i++)
        {
            Physics.Simulate(Time.fixedDeltaTime);
            results.Add((obj.transform.position, rb.velocity));
        }

        Object.Destroy(obj);
        return results;
    }
}
```

---

## Network System Tests

### 1. Client-Server Connection

**File:** `/tests/EditMode/Network/ConnectionTests.cs`

```csharp
[Category("Unit")]
[Category("Network")]
public class ConnectionTests
{
    private MockNetworkService _network;
    private ConnectionManager _connectionManager;

    [SetUp]
    public void SetUp()
    {
        _network = new MockNetworkService();
        _connectionManager = new ConnectionManager(_network);
    }

    [Test]
    public void Connect_WithValidServer_EstablishesConnection()
    {
        // Act
        _connectionManager.Connect("127.0.0.1", 7777);

        // Assert
        Assert.IsTrue(_network.IsConnected);
        Assert.AreEqual(1, _network.ConnectCallCount);
    }

    [Test]
    public void Disconnect_WhenConnected_ClosesConnection()
    {
        // Arrange
        _connectionManager.Connect("127.0.0.1", 7777);

        // Act
        _connectionManager.Disconnect();

        // Assert
        Assert.IsFalse(_network.IsConnected);
        Assert.AreEqual(1, _network.DisconnectCallCount);
    }

    [Test]
    public void Connect_Timeout_ThrowsException()
    {
        // Arrange
        _network.SimulatedLatency = 10f; // 10 seconds
        _connectionManager.ConnectionTimeout = 1f;

        // Act & Assert
        Assert.Throws<TimeoutException>(() =>
            _connectionManager.Connect("127.0.0.1", 7777));
    }
}
```

### 2. State Synchronization

**File:** `/tests/EditMode/Network/StateSyncTests.cs`

```csharp
[Category("Unit")]
[Category("Network")]
public class StateSyncTests
{
    private StateReplicationManager _replication;
    private MockNetworkService _network;

    [SetUp]
    public void SetUp()
    {
        _network = new MockNetworkService();
        _replication = new StateReplicationManager(_network);
    }

    [Test]
    public void SendState_LocalPlayer_BroadcastsToAll()
    {
        // Arrange
        var playerState = new PlayerState
        {
            PlayerId = 1,
            Position = new Vector3(10, 0, 0),
            Rotation = Quaternion.identity,
            Velocity = Vector3.forward
        };

        // Act
        _replication.SendPlayerState(playerState);

        // Assert
        var messages = _network.GetSentMessages();
        Assert.AreEqual(1, messages.Count);
        Assert.IsInstanceOf<PlayerStateMessage>(messages[0]);
    }

    [Test]
    public void ReceiveState_RemotePlayer_UpdatesLocalCopy()
    {
        // Arrange
        var stateMessage = new PlayerStateMessage
        {
            PlayerId = 2,
            Position = new Vector3(20, 0, 0),
            Timestamp = 1.0f
        };

        // Act
        _network.EnqueueIncomingMessage(stateMessage);
        _replication.Update(0.016f);

        // Assert
        var remoteState = _replication.GetPlayerState(2);
        Assert.IsNotNull(remoteState);
        Assert.AreEqual(new Vector3(20, 0, 0), remoteState.Position);
    }

    [Test]
    public void Interpolation_BetweenStates_SmoothTransition()
    {
        // Arrange
        var state1 = new PlayerState
        {
            PlayerId = 2,
            Position = new Vector3(0, 0, 0),
            Timestamp = 0f
        };

        var state2 = new PlayerState
        {
            PlayerId = 2,
            Position = new Vector3(10, 0, 0),
            Timestamp = 1f
        };

        // Act
        _replication.AddState(state1);
        _replication.AddState(state2);
        var interpolated = _replication.GetInterpolatedState(2, 0.5f);

        // Assert
        Assert.AreEqual(new Vector3(5, 0, 0), interpolated.Position);
    }
}
```

### 3. Network Latency Simulation

**File:** `/tests/PlayMode/Network/LatencyTests.cs`

```csharp
[Category("Integration")]
[Category("Network")]
public class LatencyTests
{
    private MockNetworkTransport _transport;

    [SetUp]
    public void SetUp()
    {
        _transport = new MockNetworkTransport();
    }

    [UnityTest]
    public IEnumerator SendMessage_With100msLatency_DelayedDelivery()
    {
        // Arrange
        _transport.Conditions = new NetworkConditions
        {
            Latency = 0.1f,
            PacketLoss = 0f,
            Jitter = 0f
        };

        var messageReceived = false;
        _transport.OnMessageReceived += (data, id) => messageReceived = true;

        // Act
        var sendTime = Time.time;
        _transport.Send(new byte[] { 1, 2, 3 }, 0);

        yield return new WaitUntil(() => messageReceived);

        // Assert
        var deliveryTime = Time.time - sendTime;
        Assert.GreaterOrEqual(deliveryTime, 0.1f);
        Assert.LessOrEqual(deliveryTime, 0.15f); // Allow small margin
    }

    [UnityTest]
    public IEnumerator SendMessages_WithPacketLoss_SomeDropped()
    {
        // Arrange
        _transport.Conditions = new NetworkConditions
        {
            Latency = 0.01f,
            PacketLoss = 0.5f, // 50% loss
            Jitter = 0f
        };

        var receivedCount = 0;
        _transport.OnMessageReceived += (data, id) => receivedCount++;

        // Act
        for (int i = 0; i < 100; i++)
        {
            _transport.Send(new byte[] { (byte)i }, 0);
            _transport.Update();
        }

        yield return new WaitForSeconds(0.5f);

        // Assert
        Assert.Less(receivedCount, 70); // Should lose some packets
        Assert.Greater(receivedCount, 30);
    }
}
```

---

## Integration Tests

### End-to-End Player Movement

**File:** `/tests/PlayMode/Integration/PlayerMovementIntegrationTests.cs`

```csharp
[Category("Integration")]
[Category("E2E")]
public class PlayerMovementIntegrationTests
{
    private GameManager _gameManager;
    private ServiceLocator _services;
    private GameObject _playerObj;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Initialize game systems
        _services = new ServiceLocator();
        _services.Register<IEventBus>(new EventBus());
        _services.Register<INetworkService>(new MockNetworkService());
        _services.Register<IInputService>(new MockInputService());

        // Create game manager
        var gmObj = new GameObject("GameManager");
        _gameManager = gmObj.AddComponent<GameManager>();
        _gameManager.Initialize(_services);

        yield return null;
    }

    [UnityTest]
    public IEnumerator FullPlayerJourney_InputToNetwork_CompleteFlow()
    {
        // Arrange
        _playerObj = _gameManager.SpawnPlayer(Vector3.zero);
        var inputService = _services.Resolve<MockInputService>();
        var networkService = _services.Resolve<MockNetworkService>();

        // Act - Simulate touch input
        inputService.SimulateTouchInput(new Vector2(100, 100), TouchPhase.Began);
        yield return new WaitForSeconds(0.1f);

        inputService.SimulateTouchInput(new Vector2(150, 100), TouchPhase.Moved);
        yield return new WaitForSeconds(0.1f);

        inputService.SimulateTouchInput(new Vector2(150, 100), TouchPhase.Ended);
        yield return new WaitForSeconds(0.5f);

        // Assert - Verify complete flow
        Assert.Greater(_playerObj.transform.position.magnitude, 0); // Player moved
        Assert.Greater(networkService.SendMessageCallCount, 0); // Network sync occurred
    }

    [UnityTest]
    public IEnumerator PortalTransition_WithNetwork_SyncsAcrossClients()
    {
        // Arrange
        _playerObj = _gameManager.SpawnPlayer(new Vector3(99, 0, 0));
        var networkService = _services.Resolve<MockNetworkService>();
        var initialMessageCount = networkService.SendMessageCallCount;

        // Act - Move through portal
        var inputService = _services.Resolve<MockInputService>();
        inputService.SimulateMovementInput(Vector3.right);
        yield return new WaitForSeconds(2f); // Time to cross portal

        // Assert
        Assert.Greater(networkService.SendMessageCallCount, initialMessageCount);
        var lastMessage = networkService.GetSentMessages().Last();
        Assert.IsInstanceOf<PortalTransitionMessage>(lastMessage);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (_playerObj != null) Object.Destroy(_playerObj);
        if (_gameManager != null) Object.Destroy(_gameManager.gameObject);
        _services.Clear();
        yield return null;
    }
}
```

---

## Performance Tests

### Frame Rate and Memory

**File:** `/tests/PlayMode/Performance/VerticalSlicePerformanceTests.cs`

```csharp
[Category("Performance")]
public class VerticalSlicePerformanceTests
{
    private const float TARGET_FPS = 30f; // Mobile target
    private const float TARGET_FRAME_TIME = 1000f / TARGET_FPS; // ~33ms
    private const long MAX_MEMORY_MB = 512;

    [UnityTest]
    [Performance]
    public IEnumerator SinglePlayer_Movement_Maintains30FPS()
    {
        // Arrange
        var player = CreatePlayer();
        yield return new WaitForSeconds(1f); // Warm up

        // Act & Measure
        var frameCount = 0;
        var totalFPS = 0f;

        for (int i = 0; i < 300; i++) // 10 seconds at 30fps
        {
            totalFPS += 1f / Time.deltaTime;
            frameCount++;
            yield return null;
        }

        // Assert
        var averageFPS = totalFPS / frameCount;
        Assert.GreaterOrEqual(averageFPS, TARGET_FPS * 0.9f,
            $"Average FPS {averageFPS:F2} below target {TARGET_FPS}");

        Object.Destroy(player);
    }

    [UnityTest]
    [Performance]
    public IEnumerator MemoryUsage_SinglePlayer_UnderBudget()
    {
        // Arrange
        var initialMemory = GC.GetTotalMemory(false);
        var player = CreatePlayer();

        yield return new WaitForSeconds(2f);

        // Force GC
        GC.Collect();
        yield return null;

        // Assert
        var finalMemory = GC.GetTotalMemory(false);
        var memoryDeltaMB = (finalMemory - initialMemory) / (1024.0 * 1024.0);

        Assert.LessOrEqual(memoryDeltaMB, MAX_MEMORY_MB,
            $"Memory usage {memoryDeltaMB:F2}MB exceeds budget {MAX_MEMORY_MB}MB");

        Object.Destroy(player);
    }

    [UnityTest]
    [Performance]
    public IEnumerator NetworkBandwidth_StateSync_Under100kbps()
    {
        // Arrange
        var player = CreateNetworkPlayer();
        var mockNetwork = new MockNetworkService();
        var bandwidthMonitor = new BandwidthMonitor(mockNetwork);

        // Act
        yield return new WaitForSeconds(10f); // Monitor for 10 seconds

        // Assert
        var averageBandwidth = bandwidthMonitor.GetAverageBandwidthKbps();
        Assert.LessOrEqual(averageBandwidth, 100f,
            $"Bandwidth {averageBandwidth:F2}kbps exceeds 100kbps target");

        Object.Destroy(player);
    }

    private GameObject CreatePlayer()
    {
        var obj = new GameObject("TestPlayer");
        obj.AddComponent<PlayerController>();
        obj.AddComponent<Rigidbody>().useGravity = false;
        return obj;
    }

    private GameObject CreateNetworkPlayer()
    {
        var obj = CreatePlayer();
        obj.AddComponent<NetworkIdentity>();
        return obj;
    }
}
```

---

## Mock Service Specifications

### MockNetworkService

**File:** `/tests/Mocks/MockNetworkService.cs`

```csharp
public class MockNetworkService : INetworkService, ITestMock
{
    private readonly Queue<NetworkMessage> _incomingMessages = new();
    private readonly List<NetworkMessage> _sentMessages = new();
    private NetworkState _state = NetworkState.Disconnected;

    // Configuration
    public float SimulatedLatency { get; set; } = 0f;
    public float SimulatedPacketLoss { get; set; } = 0f;
    public MockBehavior Behavior { get; set; } = MockBehavior.Loose;

    // Metrics
    public int ConnectCallCount { get; private set; }
    public int DisconnectCallCount { get; private set; }
    public int SendMessageCallCount { get; private set; }
    public int SendAttempts { get; private set; }

    // State
    public bool IsConnected => _state == NetworkState.Connected;

    public void Connect(string address, int port)
    {
        ConnectCallCount++;
        _state = NetworkState.Connected;
    }

    public void Disconnect()
    {
        DisconnectCallCount++;
        _state = NetworkState.Disconnected;
        _sentMessages.Clear();
        _incomingMessages.Clear();
    }

    public void SendMessage(NetworkMessage message)
    {
        SendMessageCallCount++;
        SendAttempts++;

        if (!IsConnected && Behavior == MockBehavior.Strict)
            throw new InvalidOperationException("Cannot send while disconnected");

        // Simulate packet loss
        if (Random.value > SimulatedPacketLoss)
        {
            _sentMessages.Add(message);
        }
    }

    public NetworkMessage ReceiveMessage()
    {
        return _incomingMessages.Count > 0 ? _incomingMessages.Dequeue() : null;
    }

    // Test helpers
    public void EnqueueIncomingMessage(NetworkMessage message)
    {
        _incomingMessages.Enqueue(message);
    }

    public List<NetworkMessage> GetSentMessages() => new(_sentMessages);

    public void Reset()
    {
        _sentMessages.Clear();
        _incomingMessages.Clear();
        _state = NetworkState.Disconnected;
        ConnectCallCount = 0;
        DisconnectCallCount = 0;
        SendMessageCallCount = 0;
        SendAttempts = 0;
        SimulatedLatency = 0f;
        SimulatedPacketLoss = 0f;
    }

    public void Verify()
    {
        if (Behavior == MockBehavior.Strict && _incomingMessages.Count > 0)
            throw new InvalidOperationException(
                $"Test left {_incomingMessages.Count} unprocessed messages");
    }
}
```

### MockInputService

**File:** `/tests/Mocks/MockInputService.cs`

```csharp
public class MockInputService : IInputService, ITestMock
{
    private readonly Queue<InputEvent> _events = new();
    public MockBehavior Behavior { get; set; } = MockBehavior.Loose;

    public void SimulateTouchInput(Vector2 position, TouchPhase phase)
    {
        _events.Enqueue(new TouchInputEvent
        {
            Position = position,
            Phase = phase,
            Timestamp = Time.time
        });
    }

    public void SimulateMovementInput(Vector3 direction)
    {
        _events.Enqueue(new MovementInputEvent
        {
            Direction = direction,
            Timestamp = Time.time
        });
    }

    public InputEvent GetNextEvent()
    {
        return _events.Count > 0 ? _events.Dequeue() : null;
    }

    public void Reset()
    {
        _events.Clear();
    }

    public void Verify()
    {
        if (Behavior == MockBehavior.Strict && _events.Count > 0)
            throw new InvalidOperationException(
                $"Test left {_events.Count} unprocessed events");
    }
}
```

---

## Test Fixture Patterns

### BaseTestFixture

**File:** `/tests/Fixtures/BaseTestFixture.cs`

```csharp
public abstract class BaseTestFixture
{
    protected List<GameObject> CreatedObjects = new();
    protected List<ITestMock> Mocks = new();

    [SetUp]
    public virtual void SetUp()
    {
        CreatedObjects = new List<GameObject>();
        Mocks = new List<ITestMock>();
    }

    [TearDown]
    public virtual void TearDown()
    {
        foreach (var obj in CreatedObjects)
        {
            if (obj != null)
                Object.DestroyImmediate(obj);
        }
        CreatedObjects.Clear();

        foreach (var mock in Mocks)
        {
            mock.Verify();
            mock.Reset();
        }
        Mocks.Clear();
    }

    protected T CreateComponent<T>(string name = null) where T : Component
    {
        var obj = new GameObject(name ?? typeof(T).Name);
        CreatedObjects.Add(obj);
        return obj.AddComponent<T>();
    }

    protected GameObject CreateGameObject(string name = "TestObject")
    {
        var obj = new GameObject(name);
        CreatedObjects.Add(obj);
        return obj;
    }

    protected T RegisterMock<T>(T mock) where T : ITestMock
    {
        Mocks.Add(mock);
        return mock;
    }
}
```

---

## CI/CD Integration

### Test Execution Workflow

**File:** `/tools/scripts/test-vertical-slice.js`

```javascript
#!/usr/bin/env node

const { exec } = require('child_process');
const path = require('path');

const UNITY_PATH = '/Applications/Unity/Hub/Editor/2022.3.10f1/Unity.app/Contents/MacOS/Unity';
const PROJECT_PATH = path.resolve(__dirname, '../..');

async function runTests() {
  console.log('🧪 Running Vertical Slice Tests...\n');

  const categories = [
    'Unit.Core',
    'Unit.Input',
    'Integration.Physics',
    'Integration.Network',
    'Performance'
  ];

  for (const category of categories) {
    console.log(`\n📦 Testing: ${category}`);
    await runTestCategory(category);
  }

  console.log('\n✅ All tests completed!');
}

function runTestCategory(category) {
  return new Promise((resolve, reject) => {
    const command = `${UNITY_PATH} -batchmode -nographics ` +
      `-projectPath "${PROJECT_PATH}" ` +
      `-runTests ` +
      `-testPlatform PlayMode ` +
      `-testCategory ${category} ` +
      `-testResults ./TestResults-${category}.xml ` +
      `-logFile -`;

    const process = exec(command, { maxBuffer: 10 * 1024 * 1024 });

    process.stdout.on('data', data => console.log(data.toString()));
    process.stderr.on('data', data => console.error(data.toString()));

    process.on('close', code => {
      if (code === 0 || code === 2) {
        resolve();
      } else {
        reject(new Error(`Tests failed with code ${code}`));
      }
    });
  });
}

runTests().catch(err => {
  console.error('❌ Test execution failed:', err);
  process.exit(1);
});
```

---

## Coverage Targets

### System Coverage Goals

| System | Target Coverage | Critical Path |
|--------|----------------|---------------|
| ServiceLocator | 95% | 100% |
| EventBus | 90% | 100% |
| ObjectPool | 85% | 95% |
| Touch Input | 85% | 95% |
| Network Sync | 90% | 100% |
| Physics Integration | 80% | 95% |
| Portal Transitions | 85% | 100% |

### Monitoring

```bash
# Generate coverage report
unity -batchmode -nographics \
  -projectPath . \
  -runTests \
  -testPlatform EditMode \
  -enableCodeCoverage \
  -coverageResultsPath ./Coverage \
  -coverageOptions "generateHtmlReport;assemblyFilters:+AsteroidsRoyale.*"
```

---

## Summary

This TDD strategy provides:

1. **Comprehensive Test Coverage** - Unit, integration, and performance tests
2. **Mock Framework** - Isolated testing with configurable mocks
3. **Test Fixtures** - Reusable patterns for setup/teardown
4. **Performance Validation** - Frame rate, memory, and network benchmarks
5. **CI/CD Ready** - Automated test execution scripts
6. **Coverage Tracking** - Clear targets per system

**Next Steps:**
1. Implement mock services
2. Create test fixtures
3. Write unit tests (TDD red-green-refactor)
4. Add integration tests
5. Configure CI/CD pipeline
6. Monitor coverage metrics

---

**Status:** Ready for Implementation
**Review Required:** Yes
**Stakeholders:** Development Team, QA Team
