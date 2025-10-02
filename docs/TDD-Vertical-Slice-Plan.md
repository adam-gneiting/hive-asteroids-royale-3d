# TDD Vertical Slice Development Plan
**Hive Asteroids Royale 3D**

**Version:** 1.0
**Duration:** 6-8 Weeks
**Target:** Complete playable vertical slice with network synchronization
**Last Updated:** 2025-10-01

---

## Table of Contents

1. [Executive Summary](#executive-summary)
2. [Vertical Slice Definition](#vertical-slice-definition)
3. [TDD Principles & Workflow](#tdd-principles--workflow)
4. [Week-by-Week Breakdown](#week-by-week-breakdown)
5. [Test Architecture](#test-architecture)
6. [Daily Workflow Pattern](#daily-workflow-pattern)
7. [Success Metrics & Quality Gates](#success-metrics--quality-gates)
8. [Risk Mitigation](#risk-mitigation)
9. [Definition of Done](#definition-of-done)

---

## Executive Summary

### Objective
Build a **complete end-to-end vertical slice** of Hive Asteroids Royale 3D using **Test-Driven Development** to validate core architecture and gameplay before full production.

### Why Vertical Slice?
- Validates complete player experience end-to-end
- De-risks technical unknowns (3D looping, mobile perf, networking)
- Demonstrates viability of all core systems working together
- Provides playable demo for stakeholder feedback
- Establishes quality baseline and development velocity

### Scope Summary
The vertical slice will include:
- ✅ Player spawns in seamless infinite 3D space
- ✅ 6DOF movement with touch controls (mobile-optimized)
- ✅ Portal-based seamless looping (all 6 directions)
- ✅ Asteroid interaction (collision, destruction)
- ✅ **Networked asteroids** (replicated across all clients)
- ✅ Basic combat (player can shoot asteroids)
- ✅ **Networked projectiles/shots** (replicated across all clients)
- ✅ **Power-up system** (dropped from destroyed asteroids, replicated)
- ✅ Network synchronization (2+ players with entity replication)
- ✅ Mobile performance (stable 30-60 FPS on target devices)
- ✅ Core architecture (ServiceLocator, EventBus, Object Pooling)

### TDD Approach
- **Red-Green-Refactor** cycle for all features
- **Test-first** mindset: write failing test, make it pass, improve
- **80%+ code coverage** on critical systems
- **Integration tests** for system interactions
- **Performance tests** for mobile targets
- **Continuous feedback** via automated test suite

### Timeline Overview
- **Week 1-2:** Core infrastructure + player movement
- **Week 3-4:** 3D seamless space + portal system
- **Week 4-5:** Network synchronization + **entity replication foundation**
- **Week 5:** **Networked asteroid spawning and synchronization**
- **Week 6:** Combat + **networked projectiles** + **power-up drops**
- **Week 6-7:** **Power-up synchronization** + asteroid destruction
- **Week 7:** Mobile optimization + polish
- **Week 8:** Buffer/integration/demo preparation

---

## Vertical Slice Definition

### What's Included ✅

#### Core Infrastructure
- [x] Unity project setup with test framework
- [x] ServiceLocator pattern implementation
- [x] EventBus for component communication
- [x] Object pooling system
- [x] Performance metrics system
- [x] Input abstraction layer

#### Player Systems
- [x] Player controller with 6DOF movement
- [x] Touch input processing (mobile-first)
- [x] Camera controller (follow + independent rotation)
- [x] Player state management
- [x] Health/damage system (basic)

#### 3D Seamless Space
- [x] Zone3D coordinate system
- [x] Chunk streaming (load/unload)
- [x] 6-directional portal system
- [x] Seamless boundary crossing
- [x] Position wrapping logic
- [x] Spatial partitioning for performance

#### Asteroid System
- [x] Asteroid spawning (server-authoritative)
- [x] **Network asteroid replication** (synchronized across all clients)
- [x] Asteroid movement patterns
- [x] **Delta compression** for asteroid position updates
- [x] **Interpolation** for smooth asteroid movement
- [x] Collision detection
- [x] Destruction with fragments (server-authoritative)
- [x] **Power-up drops** on asteroid destruction
- [x] Object pooling for asteroids

#### Combat
- [x] Basic weapon system
- [x] Projectile spawning (local + replicated)
- [x] **Networked projectile replication** (all clients see shots)
- [x] **250 concurrent projectiles** (50 players × 5 each maximum)
- [x] **Realistic peak: 200-225 projectiles** (mid-game scenario)
- [x] **Relevance-based projectile filtering** (reduce per-client updates)
- [x] Hit detection (server-authoritative)
- [x] **Lag compensation** for hit detection
- [x] Damage application (server confirms)
- [x] **Networked damage events** (synchronized destruction)
- [x] Visual feedback (hit effects, destruction)

#### Networking
- [x] Network manager setup
- [x] Player state replication
- [x] **Entity ID management system**
- [x] **Network entity spawning** (asteroids, projectiles, power-ups)
- [x] **Delta compression** for moving entities
- [x] **Spawn message priority system**
- [x] Client prediction
- [x] Server reconciliation
- [x] **Server-authoritative hit detection**
- [x] 2+ player synchronization
- [x] Latency compensation (basic)
- [x] **Bandwidth optimization** (<100kbps target, <150kbps max per client)

#### Mobile Optimization
- [x] Touch controls
- [x] Performance profiling
- [x] Adaptive quality settings
- [x] Battery/thermal monitoring
- [x] Target: 30-60 FPS on mid-range devices

#### Power-Up System
- [x] **Power-up spawning** (from destroyed asteroids)
- [x] **Drop rate: 15-25% chance** per asteroid destroyed
- [x] **Power-up rarity system**: Common (70%), Rare (25%), Epic (5%)
- [x] **Server-authoritative random selection** for fairness
- [x] **Power-up types** (health, shield, weapon boost - basic)
- [x] **Network power-up replication** (all clients see power-ups)
- [x] **Power-up pickup synchronization**
- [x] **Power-up effects** (applied on server, replicated to clients)
- [x] **Despawn timer** for uncollected power-ups
- [x] Object pooling for power-ups

### What's Excluded ❌

**Not in Vertical Slice:**
- ❌ Full AI bot implementation (placeholder only)
- ❌ Advanced power-up types (only basic 3 types included)
- ❌ Complete UI/HUD (minimal only)
- ❌ Audio system (placeholder)
- ❌ Save/load system
- ❌ Matchmaking
- ❌ Battle royale shrinking zone
- ❌ Leaderboards
- ❌ Multiple weapon types
- ❌ Advanced graphics/VFX
- ❌ Tutorial system

**Rationale:** Focus on proving the hardest technical challenges and core gameplay loop, including networked entity replication.

---

## TDD Principles & Workflow

### Red-Green-Refactor Cycle

```
┌─────────────┐
│    RED      │  Write a failing test
│  (Failing)  │  Define expected behavior
└──────┬──────┘
       │
       ▼
┌─────────────┐
│   GREEN     │  Write minimal code to pass
│  (Passing)  │  Make the test green
└──────┬──────┘
       │
       ▼
┌─────────────┐
│  REFACTOR   │  Clean up code
│  (Improve)  │  No new behavior, just improve design
└─────────────┘
```

### TDD Workflow for Each Feature

1. **Write Test First**
   - Define expected behavior in test
   - Test should fail (RED)
   - Consider edge cases

2. **Implement Minimum Code**
   - Write just enough code to pass test
   - Don't over-engineer
   - Get to GREEN quickly

3. **Refactor**
   - Clean up implementation
   - Improve design
   - All tests still pass

4. **Add More Tests**
   - Cover edge cases
   - Test error conditions
   - Increase coverage

5. **Repeat**
   - Iterate until feature complete
   - Maintain test suite

### Test Categories

#### 1. Unit Tests (70% of tests)
- Test individual components in isolation
- Fast execution (<5 seconds total)
- Mock dependencies
- **Example:** `PlayerController.Move()` applies correct force

#### 2. Integration Tests (20% of tests)
- Test system interactions
- Multiple components working together
- **Example:** Player movement + physics + input

#### 3. Performance Tests (5% of tests)
- Frame rate targets
- Memory usage
- Network latency
- **Example:** 1000 asteroids maintain 60 FPS

#### 4. End-to-End Tests (5% of tests)
- Complete gameplay scenarios
- Full system integration
- **Example:** Player spawns, moves, crosses portal, shoots asteroid

### Test Naming Convention

```csharp
[Test]
public void MethodName_StateUnderTest_ExpectedBehavior()
{
    // Arrange - Set up test conditions
    // Act - Execute the code under test
    // Assert - Verify expected outcome
}
```

**Examples:**
```csharp
[Test]
public void PlayerController_OnMoveInput_AppliesForceToRigidbody()

[Test]
public void Zone3D_WhenPlayerCrossesBoundary_WrapsPositionCorrectly()

[Test]
public void NetworkSync_WithHighLatency_MaintainsPlayerPositionAccuracy()
```

### Code Coverage Targets

| System                  | Target Coverage | Critical Path |
|-------------------------|----------------|---------------|
| Core/SeamlessSpace      | 90%            | 100%          |
| Input System            | 85%            | 95%           |
| Network Layer           | 85%            | 100%          |
| Player Controller       | 90%            | 95%           |
| Physics Integration     | 80%            | 95%           |
| Object Pooling          | 85%            | 90%           |

---

## Week-by-Week Breakdown

### Week 1: Foundation & Core Infrastructure

**Goal:** Establish TDD workflow, core services, and basic player

#### Day 1-2: Project Setup & TDD Framework
**Tests to Write:**
```csharp
// ServiceLocator Tests
[Test] public void ServiceLocator_RegisterService_CanRetrieveService()
[Test] public void ServiceLocator_GetUnregisteredService_ReturnsNull()
[Test] public void ServiceLocator_RegisterTwice_ReplacesService()

// EventBus Tests
[Test] public void EventBus_SubscribeToEvent_ReceivesEventWhenFired()
[Test] public void EventBus_UnsubscribeFromEvent_NoLongerReceivesEvents()
[Test] public void EventBus_MultipleSubscribers_AllReceiveEvent()

// ObjectPool Tests
[Test] public void ObjectPool_SpawnObject_ReturnsActiveObject()
[Test] public void ObjectPool_DespawnObject_ReturnsToPool()
[Test] public void ObjectPool_SpawnWhenPoolEmpty_CreatesNewInstance()
```

**Implementation:**
- Create Unity project with NUnit test framework
- Implement ServiceLocator pattern
- Implement EventBus system
- Implement basic ObjectPool manager
- Setup CI pipeline (GitHub Actions)

**Deliverable:** All core infrastructure tests passing, CI green

#### Day 3-4: Input System (Mobile-First)
**Tests to Write:**
```csharp
// Touch Input Tests
[Test] public void TouchInput_SingleTouch_ReturnsMovementVector()
[Test] public void TouchInput_NoTouch_ReturnsZeroVector()
[Test] public void TouchInput_TouchWithinDeadzone_ReturnsZero()
[Test] public void TouchInput_MultiTouch_ProcessesBothInputs()

// Input Service Tests
[Test] public void InputService_GetMovementInput_NormalizesVector()
[Test] public void InputService_GetFireInput_DetectsButtonPress()
[Test] public void InputService_TouchSensitivity_AffectsInputMagnitude()
```

**Implementation:**
- Create IInputService interface
- Implement TouchInputService with deadzone
- Create test harness for simulating touches
- Add sensitivity configuration

**Deliverable:** Touch input system with 85%+ coverage

#### Day 5: Player Controller Basics
**Tests to Write:**
```csharp
// Player Movement Tests
[Test] public void PlayerController_WithMoveInput_AppliesForceToRigidbody()
[Test] public void PlayerController_WithoutInput_NoForceApplied()
[Test] public void PlayerController_MaxSpeedReached_ClampsVelocity()
[Test] public void PlayerController_Rotation_MatchesInputDirection()

// Player State Tests
[Test] public void PlayerController_TakeDamage_ReducesHealth()
[Test] public void PlayerController_HealthZero_EntersDyingState()
[Test] public void PlayerController_Spawn_ResetsHealthToMax()
```

**Implementation:**
- Create PlayerController MonoBehaviour
- Implement 6DOF movement with touch
- Add velocity clamping
- Basic health system

**Deliverable:** Playable character moving in 3D space

---

### Week 2: Advanced Movement & Camera

#### Day 1-2: 6DOF Movement Refinement
**Tests to Write:**
```csharp
// 6DOF Movement Tests
[Test] public void Movement_PitchInput_RotatesAroundXAxis()
[Test] public void Movement_YawInput_RotatesAroundYAxis()
[Test] public void Movement_RollInput_RotatesAroundZAxis()
[Test] public void Movement_CombinedInput_ProducesCorrectQuaternion()
[Test] public void Movement_BoostInput_IncreasesSpeedTemporarily()

// Physics Integration Tests
[Test] public void Movement_InZeroGravity_MaintainsVelocity()
[Test] public void Movement_WithDrag_DeceleratesOverTime()
```

**Implementation:**
- Refine touch controls for 6DOF
- Add boost mechanic
- Implement rotation controls
- Physics tuning for zero-gravity feel

**Deliverable:** Smooth, responsive 6DOF controls

#### Day 3-4: Camera Controller
**Tests to Write:**
```csharp
// Camera Tests
[Test] public void Camera_FollowsPlayer_MaintainsOffset()
[Test] public void Camera_PlayerRotates_CameraFollowsSmooth()
[Test] public void Camera_TouchRotation_IndependentFromPlayerRotation()
[Test] public void Camera_Boundaries_ClampsPitchYaw()

// Camera Smoothing Tests
[Test] public void Camera_SuddenMovement_SmoothlyCatchesUp()
[Test] public void Camera_HighSpeed_MaintainsTrackingAccuracy()
```

**Implementation:**
- Create CameraController
- Implement follow behavior with lag
- Add touch-based camera rotation
- Smooth interpolation

**Deliverable:** Smooth camera following player

#### Day 5: Integration Testing Week 2
**Integration Tests:**
```csharp
[UnityTest]
public IEnumerator PlayerMovement_FullCycle_MovesAndRotatesCorrectly()

[UnityTest]
public IEnumerator Camera_FollowingPlayer_MaintainsFrameRate()

[UnityTest]
public IEnumerator TouchControls_RapidInputChanges_RespondsWithoutLag()
```

**Performance Tests:**
```csharp
[Test]
public void PlayerUpdate_1000Iterations_CompletesUnder10ms()

[UnityTest]
public IEnumerator PlayerMovement_60FPS_MaintainedFor30Seconds()
```

**Deliverable:** Complete player + camera system, all tests passing

---

### Week 3: 3D Seamless Space - Core System

**Goal:** Implement Zone3D coordinate system and chunk streaming

#### Day 1-2: Zone3D Coordinate System
**Tests to Write:**
```csharp
// Coordinate System Tests
[Test] public void Zone3D_WorldToChunk_ConvertsCorrectly()
[Test] public void Zone3D_ChunkToWorld_RoundTripsCorrectly()
[Test] public void Zone3D_GetChunkAtPosition_ReturnsCorrectChunk()
[Test] public void Zone3D_AdjacentChunks_CalculatesCorrectly()

// Boundary Tests
[Test] public void Zone3D_PositionAtBoundary_DetectsBoundaryCorrectly()
[Test] public void Zone3D_CrossesBoundary_ReturnsTrue()
[Test] public void Zone3D_WithinChunk_ReturnsFalse()
```

**Implementation:**
- Create Zone3D coordinate system
- Implement chunk identification
- Boundary detection logic
- Coordinate transformations

**Deliverable:** Coordinate system with 90%+ coverage

#### Day 3-4: Chunk Streaming System
**Tests to Write:**
```csharp
// Chunk Loading Tests
[Test] public void ChunkStreamer_PlayerMoves_LoadsSurroundingChunks()
[Test] public void ChunkStreamer_PlayerFarAway_UnloadsDistantChunks()
[Test] public void ChunkStreamer_ChunkAlreadyLoaded_DoesNotReload()
[Test] public void ChunkStreamer_MaxChunksLoaded_UnloadsOldestFirst()

// Performance Tests
[Test] public void ChunkStreaming_100ChunkTransitions_MaintainsFrameRate()
[Test] public void ChunkManager_1000ActiveObjects_HandlesEfficiently()
```

**Implementation:**
- Create ChunkStreamer
- Implement load/unload logic
- Distance-based streaming
- Chunk lifecycle management

**Deliverable:** Dynamic chunk loading working

#### Day 5: Spatial Partitioning
**Tests to Write:**
```csharp
// Spatial Grid Tests
[Test] public void SpatialGrid_RegisterObject_AppearsInCorrectCell()
[Test] public void SpatialGrid_ObjectMoves_UpdatesCellAssignment()
[Test] public void SpatialGrid_QueryRadius_ReturnsOnlyNearbyObjects()
[Test] public void SpatialGrid_1000Objects_QueryPerformsUnder1ms()
```

**Implementation:**
- Create spatial grid for collision optimization
- Implement object registration/deregistration
- Radius queries for nearby objects
- Update system for moving objects

**Deliverable:** Optimized spatial queries

---

### Week 4: Portal System & Seamless Looping

**Goal:** Implement 6-directional portals and seamless position wrapping

#### Day 1-2: Portal Detection & Crossing
**Tests to Write:**
```csharp
// Portal Detection Tests
[Test] public void Portal_PlayerApproaches_DetectedWithinThreshold()
[Test] public void Portal_PlayerCrosses_TriggersPortalEvent()
[Test] public void Portal_PlayerExitsPortal_ClearsPortalState()

// Position Wrapping Tests
[Test] public void Portal_CrossXPositive_WrapsToXNegative()
[Test] public void Portal_CrossYNegative_WrapsToYPositive()
[Test] public void Portal_CrossZPositive_WrapsToZNegative()
[Test] public void Portal_AllSixDirections_CorrectWrapping()
```

**Implementation:**
- Create PortalSystem component
- Implement 6 boundary portals
- Position wrapping logic for all axes
- Trigger zones for portal detection

**Deliverable:** Portal detection working

#### Day 3-4: Seamless Transition
**Tests to Write:**
```csharp
// Seamless Crossing Tests
[Test] public void Portal_PlayerCrosses_VelocityMaintained()
[Test] public void Portal_PlayerCrosses_NoPositionJump()
[Test] public void Portal_PlayerCrosses_CameraFollowsSmooth()
[Test] public void Portal_ProjectileCrosses_ContinuesTrajectory()

// Visual Continuity Tests
[Test] public void Portal_VisibleObjectsCross_AppearOnOtherSide()
[Test] public void Portal_AsteroidsCross_RenderCorrectly()
```

**Implementation:**
- Smooth position transition
- Velocity preservation
- Camera handling during crossing
- Visual continuity (objects visible on both sides)

**Deliverable:** Seamless portal crossing

#### Day 5: Integration Testing - Seamless Space
**Integration Tests:**
```csharp
[UnityTest]
public IEnumerator SeamlessSpace_PlayerCrossesAllPortals_NoGlitches()

[UnityTest]
public IEnumerator SeamlessSpace_RapidPortalCrossing_MaintainsStability()

[UnityTest]
public IEnumerator SeamlessSpace_100Asteroids_CrossPortalsCorrectly()

[UnityTest]
public IEnumerator SeamlessSpace_60FPS_MaintainedDuringPortalCrossing()
```

**Deliverable:** Complete seamless infinite space system

---

### Week 5: Network Synchronization + Entity Replication

**Goal:** 2+ players synchronized over network + networked asteroid spawning

#### Day 1-2: Network Foundation + Entity ID System
**Tests to Write:**
```csharp
// Network Service Tests
[Test] public void NetworkService_Connect_EstablishesConnection()
[Test] public void NetworkService_Disconnect_CleansUpProperly()
[Test] public void NetworkService_SendMessage_ReceivedByServer()
[Test] public void NetworkService_SimulateLatency_DelaysMessages()

// State Serialization Tests
[Test] public void PlayerState_Serialize_DeserializesCorrectly()
[Test] public void PlayerState_CompressedData_SmallerThanUncompressed()
[Test] public void NetworkMessage_Validates_RejectsInvalidData()

// **Entity ID Management Tests**
[Test] public void EntityIDManager_GenerateID_ReturnsUniqueID()
[Test] public void EntityIDManager_RegisterEntity_CanRetrieveByID()
[Test] public void EntityIDManager_UnregisterEntity_RemovesFromRegistry()
[Test] public void EntityIDManager_1000Entities_NoIDCollisions()
```

**Implementation:**
- Implement INetworkService interface
- Basic connection management
- Message serialization
- Latency simulation for testing
- **Entity ID management system**
- **Network entity registry**

**Deliverable:** Network foundation + entity ID system working

#### Day 3-4: State Replication + Networked Asteroid Spawning
**Tests to Write:**
```csharp
// State Replication Tests
[Test] public void NetworkSync_PlayerMoves_UpdatesSentToServer()
[Test] public void NetworkSync_ServerReceivesState_BroadcastsToClients()
[Test] public void NetworkSync_ClientReceivesState_UpdatesRemotePlayer()
[Test] public void NetworkSync_100msLatency_InterpolatesSmooth()

// Client Prediction Tests
[Test] public void ClientPrediction_LocalInput_ImmediateMovement()
[Test] public void ClientPrediction_ServerReconciliation_CorrectsMisprediction()
[Test] public void ClientPrediction_HighPacketLoss_MaintainsResponsiveness()

// **Networked Asteroid Spawning Tests**
[Test] public void AsteroidSpawn_ServerSpawns_BroadcastsToAllClients()
[Test] public void AsteroidSpawn_ClientReceives_CreatesLocalCopy()
[Test] public void AsteroidSpawn_UniqueID_AssignedToEachAsteroid()
[Test] public void AsteroidSpawn_10Asteroids_AllClientsHaveSameCount()
[Test] public void AsteroidSpawn_MessagePriority_CriticalSpawnsSentFirst()
```

**Implementation:**
- Player state synchronization
- Client prediction
- Server reconciliation
- Basic interpolation
- **Server-authoritative asteroid spawning**
- **Asteroid spawn message broadcasting**
- **Client asteroid instantiation from network**

**Deliverable:** 2 players moving in sync + asteroids replicated

#### Day 5: Network Asteroid Movement + Delta Compression
**Tests to Write:**
```csharp
// **Asteroid Network Sync Tests**
[Test] public void AsteroidSync_ServerUpdates_ClientsReceivePositions()
[Test] public void AsteroidSync_DeltaCompression_ReducesBandwidth()
[Test] public void AsteroidSync_Interpolation_SmoothMovement()
[Test] public void AsteroidSync_100Asteroids_BandwidthUnder100kbps()

// **Edge Case Tests**
[Test] public void Network_Disconnect_HandleGracefully()
[Test] public void Network_HighPacketLoss_MaintainsGameState()
[Test] public void Network_Reconnect_ResumesCorrectly()
[Test] public void AsteroidSync_LateJoin_ReceivesFullStateSnapshot()

// Performance Tests
[Test] public void NetworkSync_10Players_50Asteroids_BandwidthUnder150kbps()
[Test] public void NetworkSync_PortalCrossing_ReplicatesCorrectly()
```

**Integration Tests:**
```csharp
[UnityTest]
public IEnumerator Network_TwoPlayersMove_PositionsSynced()

[UnityTest]
public IEnumerator Network_PlayerCrossesPortal_SyncedToRemoteClient()

[UnityTest]
public IEnumerator Network_AsteroidSpawned_AppearsOnAllClients()

[UnityTest]
public IEnumerator Network_AsteroidMoves_PositionsSyncedWithInterpolation()
```

**Implementation:**
- **Asteroid position delta compression**
- **Network interpolation for asteroids**
- **Bandwidth optimization**
- Network edge case handling
- **Late-join state snapshot**

**Deliverable:** Robust 2-player networking + asteroid replication

---

### Week 6: Combat, Networked Projectiles & Power-Up Drops

**Goal:** Networked combat with projectiles, asteroid destruction, power-up spawning

#### Day 1-2: Weapon System + Networked Projectiles
**Tests to Write:**
```csharp
// Weapon Tests
[Test] public void Weapon_FireInput_SpawnsProjectile()
[Test] public void Weapon_FireRate_LimitsShotsPerSecond()
[Test] public void Weapon_NoAmmo_DoesNotFire()
[Test] public void Weapon_Cooldown_PreventsRapidFire()

// Projectile Tests
[Test] public void Projectile_Spawned_HasCorrectVelocity()
[Test] public void Projectile_Lifetime_DespawnsAfterDuration()
[Test] public void Projectile_CrossesPortal_ContinuesTrajectory()

// **Networked Projectile Tests**
[Test] public void ProjectileNetwork_LocalFire_ReplicatesToAllClients()
[Test] public void ProjectileNetwork_RemotePlayer_SpawnsProjectileOnClient()
[Test] public void ProjectileNetwork_UniqueID_AssignedToEachProjectile()
[Test] public void ProjectileNetwork_FastMoving_InterpolatesSmooth()
[Test] public void ProjectileNetwork_250Projectiles_BandwidthAcceptable()
[Test] public void ProjectileNetwork_PlayerElimination_ReducesProjectileCount()
```

**Implementation:**
- Create WeaponSystem component
- Projectile spawning from pool
- Fire rate limiting
- Projectile lifecycle
- **Networked projectile spawning (client predicts, server confirms)**
- **Projectile replication to all clients**
- **Projectile entity ID assignment**

**Deliverable:** Working weapon system with network replication

#### Day 2-3: Server-Authoritative Hit Detection
**Tests to Write:**
```csharp
// **Server-Authoritative Collision Tests**
[Test] public void Collision_ClientDetects_SendsToServerForValidation()
[Test] public void Collision_ServerValidates_BroadcastsHitEvent()
[Test] public void Collision_ServerRejects_ClientRollsBack()
[Test] public void Collision_WithLatency_LagCompensationApplied()

// **Networked Damage Tests**
[Test] public void Damage_ServerApplies_BroadcastsToAllClients()
[Test] public void Damage_AsteroidDestroyed_AllClientsNotified()
[Test] public void Damage_PlayerHit_HealthSyncedAcrossClients()
[Test] public void Damage_NetworkedPlayer_SyncsHealthChange()

// Collision Tests
[Test] public void Projectile_HitsAsteroid_TriggersCollisionEvent()
[Test] public void Projectile_HitsPlayer_AppliesDamage()
[Test] public void Asteroid_HitsPlayer_AppliesDamage()
```

**Implementation:**
- Collision detection with physics layers
- **Server-authoritative hit detection**
- **Lag compensation for hit validation**
- Damage system (server confirms)
- Health tracking
- **Network damage event broadcasting**

**Deliverable:** Server-authoritative combat working

#### Day 4-5: Asteroid Destruction & Power-Up Spawning
**Tests to Write:**
```csharp
// Asteroid Spawning Tests
[Test] public void AsteroidSpawner_Spawns_AtCorrectInterval()
[Test] public void AsteroidSpawner_MaxAsteroids_StopsSpawning()
[Test] public void AsteroidSpawner_UsesObjectPool_NoGCAllocations()

// **Networked Destruction Tests**
[Test] public void Asteroid_Destroyed_ServerBroadcastsEvent()
[Test] public void Asteroid_Destroyed_AllClientsSpawnFragments()
[Test] public void Asteroid_Destroyed_ReturnsToPool()
[Test] public void Asteroid_Fragments_HaveCorrectVelocity()
[Test] public void Asteroid_DestroyedByRemotePlayer_LocalClientSeesDestruction()

// **Power-Up Spawning Tests**
[Test] public void PowerUp_AsteroidDestroyed_15To25PercentDropChance()
[Test] public void PowerUp_RarityDistribution_70Common25Rare5Epic()
[Test] public void PowerUp_ServerRandom_FairDistributionAcrossPlayers()
[Test] public void PowerUp_NetworkSpawn_AllClientsSee()
[Test] public void PowerUp_UniqueID_Assigned()
[Test] public void PowerUp_DespawnTimer_RemovesAfterDuration()
[Test] public void PowerUp_UsesObjectPool_NoGCAllocations()

// Performance Tests
[Test] public void Asteroids_1000Active_Maintains60FPS()
[Test] public void PowerUps_100Active_BandwidthAcceptable()
```

**Implementation:**
- Asteroid spawner
- **Server-authoritative destruction**
- **Networked destruction events**
- Destruction with fragments
- Object pooling for asteroids
- Fragment physics
- **Power-up spawning system**
- **Power-up network replication**
- **Power-up despawn timer**
- **Object pooling for power-ups**

**Deliverable:** Complete asteroid + power-up spawning system

---

### Week 7: Power-Up Pickup Sync, Mobile Optimization & Polish

**Goal:** Complete power-up system + achieve 30-60 FPS on target mobile devices

#### Day 1: Power-Up Pickup Synchronization
**Tests to Write:**
```csharp
// **Power-Up Pickup Tests**
[Test] public void PowerUp_PlayerCollides_TriggerPickupEvent()
[Test] public void PowerUp_PickupSentToServer_ServerValidates()
[Test] public void PowerUp_ServerConfirms_BroadcastsToAllClients()
[Test] public void PowerUp_PickupRejected_ClientRollsBack()
[Test] public void PowerUp_MultiplePlayersCollide_OnlyFirstPicksUp()

// **Power-Up Effect Tests**
[Test] public void PowerUp_Health_IncreasesPlayerHealth()
[Test] public void PowerUp_Shield_ActivatesShieldEffect()
[Test] public void PowerUp_WeaponBoost_IncreasesFireRate()
[Test] public void PowerUp_Effect_AppliedOnServer()
[Test] public void PowerUp_Effect_ReplicatedToAllClients()

// **Integration Tests**
[Test] public void PowerUp_FullCycle_SpawnPickupApplyEffect()
[Test] public void PowerUp_RemotePlayerPicksUp_LocalClientSeesEffect()
```

**Implementation:**
- **Power-up collision detection**
- **Client-side pickup prediction**
- **Server-authoritative pickup validation**
- **Power-up effect application (health, shield, weapon boost)**
- **Network effect replication**
- **Pickup event broadcasting**

**Deliverable:** Complete power-up pickup + effect system

#### Day 2-3: Performance Profiling
**Tests to Write:**
```csharp
// Performance Tests
[Test] public void FrameTime_EmptyScene_Under16ms()
[Test] public void FrameTime_100Asteroids_Under20ms()
[Test] public void FrameTime_PortalCrossing_NoSpikes()

// Memory Tests
[Test] public void Memory_1HourGameplay_NoMemoryLeaks()
[Test] public void Memory_ObjectPools_ReuseObjects()
[Test] public void GarbageCollection_MinimalPerFrame()
```

**Implementation:**
- Unity Profiler analysis
- Identify bottlenecks
- Optimize hot paths
- Reduce allocations

**Deliverable:** Performance baseline established

#### Day 4-5: Adaptive Quality System
**Tests to Write:**
```csharp
// Quality Tests
[Test] public void AdaptiveQuality_LowFPS_ReducesQuality()
[Test] public void AdaptiveQuality_HighFPS_IncreasesQuality()
[Test] public void AdaptiveQuality_ThermalThrottling_ReducesQuality()

// Battery Tests
[Test] public void Battery_LowLevel_EnablesPowerSavingMode()
[Test] public void Battery_Charging_AllowsHigherQuality()
```

**Implementation:**
- Performance monitoring system
- Adaptive quality settings
- Battery/thermal awareness
- Quality presets (low/med/high)

**Deliverable:** Adaptive quality working

#### Day 6 (spillover): Polish & Visual Feedback
**Tests to Write:**
```csharp
// Visual Feedback Tests
[Test] public void HitEffect_ProjectileHitsAsteroid_SpawnsEffect()
[Test] public void DeathEffect_PlayerDies_SpawnsEffect()
[Test] public void PortalEffect_PlayerCrosses_ShowsVisualCue()
```

**Implementation:**
- Basic VFX for hits/destruction
- UI feedback (health bar, crosshair)
- Portal visual indicators
- Sound effect placeholders

**Deliverable:** Polished visual feedback

---

### Week 8: Integration, Testing & Demo Prep

**Goal:** Complete vertical slice ready to demo

#### Day 1-2: Full Integration Testing
**End-to-End Tests:**
```csharp
[UnityTest]
public IEnumerator E2E_PlayerJoins_SpawnsAndMovesCorrectly()

[UnityTest]
public IEnumerator E2E_PlayerShootsAsteroid_AsteroidDestroyed()

[UnityTest]
public IEnumerator E2E_TwoPlayers_InteractCorrectly()

[UnityTest]
public IEnumerator E2E_PortalCrossing_SeamlessForAllPlayers()

[UnityTest]
public IEnumerator E2E_FullGameSession_30Minutes_Stable()
```

**Implementation:**
- Run full test suite
- Fix any integration issues
- Validate all features working together

**Deliverable:** All tests passing

#### Day 3-4: Performance Validation
**Performance Test Suite:**
```csharp
[UnityTest]
public IEnumerator Perf_60FPS_100Asteroids_2Players_MobileDevice()

[UnityTest]
public IEnumerator Perf_MemoryUsage_Under500MB_AfterOneHour()

[UnityTest]
public IEnumerator Perf_NetworkLatency_150ms_PlayableExperience()

[UnityTest]
public IEnumerator Perf_BatteryDrain_Under20PercentPerHour()
```

**Device Testing:**
- Test on actual mobile devices (iOS + Android)
- Record metrics
- Validate performance targets met

**Deliverable:** Performance benchmarks documented

#### Day 5: Demo Preparation
**Demo Scenario:**
1. Player spawns in infinite space
2. Move in 6DOF with touch controls
3. Cross portal seamlessly (show looping)
4. Shoot asteroids (fragmentation)
5. Second player joins network
6. Both players interact
7. Show performance metrics (FPS, latency)

**Documentation:**
- Demo script
- Known issues list
- Test coverage report
- Performance report

**Deliverable:** Demo-ready build

---

## Network Entity Replication Architecture

### Overview
The vertical slice includes comprehensive networked entity replication for asteroids, projectiles, and power-ups. This ensures all clients see the same game state with minimal bandwidth usage.

### Entity ID Management
- **Unique IDs**: Server generates unique IDs for all networked entities
- **ID Range**: Use 32-bit unsigned integers (4 billion+ unique IDs)
- **ID Recycling**: Reuse IDs after entity despawn with cooldown period
- **Registry**: Central entity registry maps IDs to game objects
- **Fast Lookup**: Hash-based lookups for O(1) entity retrieval

### Network Spawn System
```csharp
// Server spawns entity and broadcasts to clients
ServerSpawn(EntityType type, Vector3 position, Quaternion rotation) {
    uint entityID = GenerateUniqueID();
    Entity entity = CreateEntity(type, position, rotation);
    RegisterEntity(entityID, entity);
    BroadcastSpawnMessage(entityID, type, position, rotation);
}

// Client receives spawn message and creates local copy
OnReceiveSpawn(SpawnMessage msg) {
    Entity entity = CreateEntity(msg.type, msg.position, msg.rotation);
    RegisterEntity(msg.entityID, entity);
}
```

### Delta Compression
- **Position Delta**: Send only position changes >threshold (1cm)
- **Rotation Delta**: Quantize rotation to 16-bit per axis
- **Velocity Encoding**: Use 16-bit fixed-point for velocity
- **Message Batching**: Combine multiple entity updates per packet
- **Priority System**: Send critical updates (player hits) before entity positions

### Interpolation & Prediction
- **Client Interpolation**: Smooth movement between network updates
- **Extrapolation**: Predict position based on velocity during packet loss
- **Snap Threshold**: Teleport if error >5 units (likely portal crossing)
- **Asteroid Movement**: Linear interpolation for predictable paths
- **Projectile Movement**: Ballistic prediction for fast-moving shots

### Server Authority
- **Hit Detection**: Server validates all collisions
- **Damage Application**: Server applies damage and broadcasts
- **Pickup Validation**: Server confirms power-up pickups
- **Spawn Control**: Server controls all entity spawning
- **Destruction**: Server authoritative asteroid destruction

### Lag Compensation
- **Rewind**: Server rewinds asteroid positions to client's timestamp
- **Hit Validation**: Check hit at rewound positions
- **Tolerance**: Accept hits within ±latency window
- **Max Compensation**: Cap at 200ms to prevent abuse

### Bandwidth Optimization
**Target: <100kbps per client (budget: <150kbps)**

**50 Players Maximum, 250 Projectiles Maximum (5 per player)**

| Entity Type | Update Rate | Bytes/Update | Count | Total Bandwidth |
|-------------|-------------|--------------|-------|-----------------|
| Asteroids   | 10 Hz       | 12 bytes     | 50    | 6 kbps          |
| Projectiles | 20 Hz       | 8 bytes      | 50    | 8 kbps          |
| Power-ups   | 5 Hz        | 10 bytes     | 10    | 0.5 kbps        |
| Players     | 20 Hz       | 24 bytes     | 10    | 4.8 kbps        |
| **TOTAL (avg)** |         |              |       | **~19.3 kbps**  |
| **Peak (250 proj)** | 20 Hz | 8 bytes  | 250   | **~60 kbps**    |
| **Total with peak** |     |              |       | **~66 kbps**    |
| **Headroom**        |     |              |       | **84 kbps**     |

**Notes:**
- Realistic peak: 200-225 projectiles during mid-game (not all 50 players alive)
- As players eliminated: projectile count naturally decreases
- Headroom: 84 kbps for power-up effects, game events, voice chat

**Optimizations:**
- Delta compression (40% reduction)
- Message batching (30% reduction)
- Priority-based sending (critical first)
- Dead reckoning (reduce update frequency)
- Relevance filtering (only send nearby entities)

### Spawn Message Priority
1. **Critical** (send immediately): Player spawn/death, power-up pickup
2. **High**: Asteroid destruction, projectile hits
3. **Medium**: New asteroid spawn, power-up spawn
4. **Low**: Entity movement updates

### State Synchronization
- **Full Snapshot**: Sent to late-joining clients
- **Delta Updates**: Ongoing state changes
- **ACK System**: Reliable delivery for spawn/despawn
- **Sequence Numbers**: Detect and discard old packets

---

## Test Architecture

### Test Project Structure

```
Assets/Tests/
├── EditMode/
│   ├── Core/
│   │   ├── ServiceLocatorTests.cs
│   │   ├── EventBusTests.cs
│   │   └── ObjectPoolTests.cs
│   ├── Input/
│   │   ├── TouchInputTests.cs
│   │   └── InputServiceTests.cs
│   ├── Zone3D/
│   │   ├── CoordinateSystemTests.cs
│   │   ├── ChunkStreamingTests.cs
│   │   └── PortalSystemTests.cs
│   ├── Network/
│   │   ├── NetworkServiceTests.cs
│   │   ├── StateReplicationTests.cs
│   │   ├── ClientPredictionTests.cs
│   │   ├── **EntityIDManagerTests.cs**
│   │   ├── **NetworkEntitySpawnTests.cs**
│   │   ├── **DeltaCompressionTests.cs**
│   │   └── **LagCompensationTests.cs**
│   ├── Combat/
│   │   ├── WeaponSystemTests.cs
│   │   ├── ProjectileTests.cs
│   │   ├── **NetworkedProjectileTests.cs**
│   │   └── DamageSystemTests.cs
│   ├── Entities/
│   │   ├── **AsteroidNetworkTests.cs**
│   │   ├── **PowerUpSpawnTests.cs**
│   │   └── **PowerUpPickupTests.cs**
│
├── PlayMode/
│   ├── Integration/
│   │   ├── PlayerMovementIntegrationTests.cs
│   │   ├── PortalCrossingIntegrationTests.cs
│   │   ├── NetworkSyncIntegrationTests.cs
│   │   ├── CombatIntegrationTests.cs
│   │   ├── **EntityReplicationIntegrationTests.cs**
│   │   ├── **ProjectileNetworkIntegrationTests.cs**
│   │   └── **PowerUpSystemIntegrationTests.cs**
│   ├── Performance/
│   │   ├── FrameRateBenchmarks.cs
│   │   ├── MemoryBenchmarks.cs
│   │   ├── NetworkBenchmarks.cs
│   │   └── MobileBenchmarks.cs
│   └── E2E/
│       ├── FullGameplayTests.cs
│       └── MultiplayerSessionTests.cs
│
├── Mocks/
│   ├── MockInputService.cs
│   ├── MockNetworkService.cs
│   ├── MockPhysicsService.cs
│   └── MockPoolManager.cs
│
└── Fixtures/
    ├── PlayerTestFixture.cs
    ├── NetworkTestFixture.cs
    └── PerformanceTestFixture.cs
```

### Mock Services for Testing

```csharp
// Example: MockInputService for testing player controller
public class MockInputService : IInputService
{
    private Vector2 movementInput;
    private bool fireInput;

    public void SetMovementInput(Vector2 input) => movementInput = input;
    public void SetFireInput(bool pressed) => fireInput = pressed;

    public Vector2 GetMovementInput() => movementInput;
    public bool GetFireInput() => fireInput;

    // ... other interface methods
}
```

### Test Fixtures

```csharp
// Reusable test setup for player tests
public class PlayerTestFixture
{
    protected PlayerController player;
    protected MockInputService inputService;
    protected MockPhysicsService physicsService;

    [SetUp]
    public virtual void SetUp()
    {
        // Create mock services
        inputService = new MockInputService();
        physicsService = new MockPhysicsService();

        // Register with ServiceLocator
        ServiceLocator.Register<IInputService>(inputService);
        ServiceLocator.Register<IPhysicsService>(physicsService);

        // Create test player
        GameObject playerObj = new GameObject("TestPlayer");
        player = playerObj.AddComponent<PlayerController>();
    }

    [TearDown]
    public virtual void TearDown()
    {
        Object.DestroyImmediate(player.gameObject);
        ServiceLocator.Clear();
    }
}
```

---

## Daily Workflow Pattern

### Morning (9:00 - 12:00)
1. **Review Yesterday's Tests** (15 min)
   - Check CI status
   - Review test failures
   - Plan today's work

2. **Write Tests First** (2-3 hours)
   - Write 3-5 failing tests for today's feature
   - Define expected behavior
   - Consider edge cases

3. **Code Review** (30 min)
   - Review code with team
   - Discuss test coverage
   - Identify risks

### Afternoon (13:00 - 17:00)
1. **Implement Features** (3 hours)
   - Make tests pass
   - Refactor code
   - Add more tests for edge cases

2. **Integration Testing** (1 hour)
   - Run full test suite
   - Fix integration issues
   - Update documentation

### Evening Checklist
- [ ] All new tests passing
- [ ] Code coverage maintained (80%+)
- [ ] CI pipeline green
- [ ] Daily progress logged
- [ ] Commit and push code

---

## Success Metrics & Quality Gates

### Weekly Quality Gates

**Week 1 Gates:**
- [ ] 20+ unit tests passing
- [ ] ServiceLocator, EventBus, ObjectPool at 85%+ coverage
- [ ] Player movement working with touch input
- [ ] CI pipeline running tests automatically

**Week 2 Gates:**
- [ ] 40+ unit tests passing
- [ ] 6DOF movement smooth and responsive
- [ ] Camera following working
- [ ] Touch controls tested on mobile device
- [ ] 60 FPS maintained with player movement

**Week 3 Gates:**
- [ ] 60+ unit tests passing
- [ ] Zone3D coordinate system at 90%+ coverage
- [ ] Chunk streaming working
- [ ] Spatial partitioning optimized
- [ ] 1000 objects in scene at 60 FPS

**Week 4 Gates:**
- [ ] 80+ unit tests passing
- [ ] All 6 portals working
- [ ] Seamless position wrapping
- [ ] No visual glitches during portal crossing
- [ ] Camera smooth during transitions

**Week 5 Gates:**
- [ ] 120+ unit tests passing (includes entity replication tests)
- [ ] 2 players synchronized (from 50 player maximum)
- [ ] **Entity ID system working with 300+ concurrent entities**
- [ ] **Asteroids replicated across all clients (50 max)**
- [ ] **Delta compression reduces bandwidth by 40%+**
- [ ] Network latency <150ms playable
- [ ] Client prediction working
- [ ] State replication tested
- [ ] **Bandwidth <20kbps per client with 50 asteroids (no projectiles yet)**

**Week 6 Gates:**
- [ ] 150+ unit tests passing (includes projectile & power-up tests)
- [ ] Weapon system working
- [ ] **250 projectiles max tested (50 players × 5 each)**
- [ ] **Projectiles replicated across all clients**
- [ ] **Server-authoritative hit detection working**
- [ ] **Lag compensation tested up to 200ms**
- [ ] Asteroids spawn and fragment
- [ ] **Power-ups spawn at 15-25% drop rate**
- [ ] **Power-up rarity: 70% common, 25% rare, 5% epic**
- [ ] **Power-ups replicated to all clients**
- [ ] Combat feels responsive
- [ ] Network combat synchronized
- [ ] **Bandwidth <66kbps per client peak (asteroids + 250 projectiles + power-ups)**

**Week 7 Gates:**
- [ ] 170+ unit tests passing (includes power-up pickup tests)
- [ ] **Power-up pickup synchronized across clients**
- [ ] **Power-up effects (health, shield, weapon boost) working**
- [ ] 30-60 FPS on target mobile devices
- [ ] Adaptive quality working
- [ ] Memory stable (<500MB)
- [ ] Battery drain acceptable (<20%/hr)
- [ ] **Bandwidth <100kbps per client (full game with 200-225 projectiles realistic)**

**Week 8 Gates:**
- [ ] 180+ total tests passing (includes all entity replication tests)
- [ ] All integration tests passing (including entity replication)
- [ ] **End-to-end entity replication test passing (50 players, 250 projectiles)**
- [ ] **Player elimination reduces projectile count correctly**
- [ ] Performance benchmarks met
- [ ] **Network bandwidth targets met (<100kbps typical, <150kbps peak)**
- [ ] Demo scenario rehearsed
- [ ] Documentation complete

### Performance Targets

| Metric                    | Target        | Critical | Notes |
|---------------------------|---------------|----------|-------|
| Frame Rate (High-end)     | 60 FPS        | 55 FPS   | iPhone 12+ |
| Frame Rate (Mid-range)    | 30 FPS        | 25 FPS   | iPhone SE |
| Memory Usage              | <500 MB       | <600 MB  | After 1 hour |
| Network Latency           | <100ms        | <150ms   | Round-trip |
| **Network Bandwidth**     | **<100kbps**  | **<150kbps** | **66kbps peak typical** |
| **Max Players**           | **50**        | **50**   | **Per match** |
| **Max Projectiles**       | **250**       | **250**  | **50 × 5 per player** |
| Load Time                 | <3s           | <5s      | Initial spawn |
| Battery Drain/Hour        | <15%          | <20%     | Active gameplay |

### Code Quality Metrics

- **Test Coverage:** 80%+ overall, 90%+ on critical systems
- **Cyclomatic Complexity:** <10 per method
- **Code Review:** All code reviewed before merge
- **CI Pipeline:** All tests pass before merge
- **Documentation:** All public APIs documented

---

## Risk Mitigation

### Technical Risks

#### Risk 1: Portal System Performance
**Risk:** Seamless portals cause frame rate drops
**Likelihood:** Medium
**Impact:** High
**Mitigation:**
- Early prototype in Week 3
- Performance tests from day 1
- Fallback: Reduce portal visual complexity
- Contingency: Non-seamless portals with fade

#### Risk 2: Network Synchronization
**Risk:** High latency causes poor gameplay experience
**Likelihood:** Medium
**Impact:** High
**Mitigation:**
- Client prediction from start
- Test with simulated latency
- Fallback: Increase local smoothing
- Contingency: Single-player vertical slice

#### Risk 3: Mobile Performance
**Risk:** Target FPS not achieved on mobile devices
**Likelihood:** Medium
**Impact:** High
**Mitigation:**
- Mobile-first development
- Early device testing (Week 2)
- Adaptive quality system
- Contingency: Reduce visual complexity

#### Risk 4: Test Suite Maintenance
**Risk:** Test suite becomes too slow or brittle
**Likelihood:** Low
**Impact:** Medium
**Mitigation:**
- Keep unit tests fast (<5s total)
- Mock heavy dependencies
- Regular test refactoring
- Contingency: Separate slow tests to nightly builds

### Schedule Risks

#### Risk 1: Feature Complexity Underestimated
**Mitigation:**
- Weekly buffer time (Friday afternoons)
- Week 8 is full buffer week
- Cut scope before cutting quality
- Daily progress tracking

#### Risk 2: Critical Blocker
**Mitigation:**
- Daily standups to surface blockers
- Pair programming on critical features
- Technical spikes for unknowns
- Escalation path defined

### Quality Risks

#### Risk 1: Test Coverage Drops
**Mitigation:**
- CI checks for coverage thresholds
- Code review enforces tests
- Weekly coverage reports
- Test-first culture

#### Risk 2: Integration Issues Late
**Mitigation:**
- Daily integration testing
- Continuous integration pipeline
- Weekly full system tests
- Early cross-team communication

---

## Definition of Done

### Feature-Level DoD

A feature is "done" when:
- [ ] All acceptance criteria met
- [ ] Unit tests written and passing (80%+ coverage)
- [ ] Integration tests passing
- [ ] Code reviewed and approved
- [ ] CI pipeline green
- [ ] Performance targets met
- [ ] Documentation updated
- [ ] No known critical bugs
- [ ] Tested on target platform (mobile)

### Vertical Slice DoD

The vertical slice is "complete" when:

#### Functional Requirements
- [ ] Player spawns in infinite 3D space
- [ ] 6DOF movement with touch controls
- [ ] Camera follows player smoothly
- [ ] All 6 portals working seamlessly
- [ ] Player can shoot projectiles (5 max concurrent per player)
- [ ] **250 projectiles max tested (50 players × 5)**
- [ ] **Projectiles replicated across all clients**
- [ ] **All clients see same asteroids (50 max)**
- [ ] Asteroids spawn and fragment on hit
- [ ] **Asteroid destruction synchronized across clients**
- [ ] **Power-ups spawn at 15-25% drop rate from destroyed asteroids**
- [ ] **Power-up rarity: 70% common, 25% rare, 5% epic**
- [ ] **Power-ups visible to all clients**
- [ ] **Power-up pickup synchronized**
- [ ] 2+ players can join and interact (up to 50 max)
- [ ] Network state synchronized
- [ ] Client prediction working
- [ ] **Server-authoritative hit detection**

#### Technical Requirements
- [ ] 180+ automated tests passing (increased for entity replication)
- [ ] 80%+ code coverage overall
- [ ] 90%+ coverage on critical systems (including network entity replication)
- [ ] CI/CD pipeline fully automated
- [ ] No memory leaks after 1 hour gameplay
- [ ] Garbage collection <5ms per frame
- [ ] **Entity ID system tested with 300+ concurrent entities**
- [ ] **50 players maximum per match**
- [ ] **250 projectiles maximum (5 per player)**
- [ ] **Player elimination reduces projectile count correctly**
- [ ] **Delta compression reduces bandwidth by 40%+**
- [ ] **Lag compensation tested up to 200ms latency**

#### Performance Requirements
- [ ] 60 FPS on high-end mobile (iPhone 12+)
- [ ] 30 FPS on mid-range mobile (iPhone SE)
- [ ] <500MB memory usage
- [ ] <150ms network latency playable
- [ ] **<100kbps bandwidth per client typical (66kbps peak with 250 projectiles)**
- [ ] **84kbps headroom for power-ups, events, voice chat**
- [ ] **Realistic scenario: 200-225 projectiles during mid-game**
- [ ] <20% battery drain per hour
- [ ] Load time <5 seconds

#### Quality Requirements
- [ ] Zero critical bugs
- [ ] <5 known minor bugs
- [ ] All code reviewed
- [ ] Architecture documented
- [ ] Test strategy documented
- [ ] Performance benchmarked

#### Demo Requirements
- [ ] Demo scenario scripted
- [ ] Build tested on 3+ devices
- [ ] Performance metrics logged
- [ ] Known issues documented
- [ ] Team trained on demo

---

## Conclusion

This TDD Vertical Slice plan provides:

1. **Clear 6-8 week roadmap** with daily granularity
2. **Test-first approach** with specific test examples
3. **Quality gates** at every week
4. **Risk mitigation** for technical and schedule risks
5. **Performance targets** for mobile devices
6. **Complete DoD** for feature and vertical slice
7. **Comprehensive network entity replication** for asteroids, projectiles, and power-ups
8. **Bandwidth optimization strategy** targeting <150kbps per client

**Success Criteria:**
- Playable 2-50 player game with seamless infinite space
- **Networked entity replication** (asteroids, projectiles, power-ups)
- **Server-authoritative hit detection** with lag compensation
- **50 players maximum, 250 projectiles maximum (5 per player)**
- **Power-up drop rate: 15-25% with 70/25/5 rarity distribution**
- 180+ automated tests (including entity replication)
- 80%+ code coverage
- 30-60 FPS on mobile
- **<100kbps network bandwidth per client (66kbps peak typical)**
- **84kbps headroom for additional features**
- Network synchronization working
- Complete documentation

**Key Technical Achievements:**
- Entity ID management system (300+ concurrent entities)
- Delta compression for bandwidth optimization (40%+ reduction)
- Server-authoritative gameplay with client prediction
- Power-up system (15-25% drop rate, 70/25/5 rarity, spawn, pickup, effects)
- Lag compensation for fair hit detection (up to 200ms)
- Priority-based network message sending
- 50 players maximum, 250 projectiles maximum (5 per player)
- 66kbps peak bandwidth with 84kbps headroom

**Next Steps:**
1. Review and approve plan
2. Setup project structure (Week 1 Day 1)
3. Begin TDD workflow
4. Daily progress tracking
5. Weekly demo to stakeholders

The hive is ready to execute this plan and deliver a high-quality, well-tested vertical slice that proves the viability of Hive Asteroids Royale 3D, including comprehensive networked gameplay with entity replication.

---

**Plan Status:** Ready for Execution
**Approved By:** Strategic Planning Agent
**Updated:** 2025-10-01 (Added networked entity replication)
**Start Date:** TBD
**Target Completion:** 6-8 weeks from start
