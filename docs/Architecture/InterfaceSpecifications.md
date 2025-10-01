# Interface Specifications - Asteroids Royale 3D

**Version**: 1.0.0
**Last Updated**: 2025-09-30
**Author**: System Architecture Designer

## Table of Contents

1. [Core Entity Interfaces](#core-entity-interfaces)
2. [Physics Interfaces](#physics-interfaces)
3. [AI Interfaces](#ai-interfaces)
4. [Network Interfaces](#network-interfaces)
5. [Input Interfaces](#input-interfaces)
6. [Service Interfaces](#service-interfaces)
7. [Performance Interfaces](#performance-interfaces)
8. [Event Interfaces](#event-interfaces)
9. [Interface Dependency Graph](#interface-dependency-graph)
10. [Implementation Guidelines](#implementation-guidelines)

---

## Core Entity Interfaces

### IEntity

Base interface for all game entities in the world.

```csharp
/// <summary>
/// Represents a base entity in the game world with unique identification and lifecycle management.
/// </summary>
/// <remarks>
/// All game objects (asteroids, ships, projectiles, power-ups) should implement this interface.
/// Provides fundamental identity and state management capabilities.
/// </remarks>
public interface IEntity
{
    /// <summary>
    /// Gets the unique identifier for this entity.
    /// </summary>
    /// <value>A GUID that uniquely identifies this entity instance.</value>
    Guid EntityId { get; }

    /// <summary>
    /// Gets the entity type identifier used for categorization and filtering.
    /// </summary>
    /// <value>An enum value representing the entity type (Asteroid, Ship, Projectile, etc.).</value>
    EntityType Type { get; }

    /// <summary>
    /// Gets or sets whether this entity is currently active in the game world.
    /// </summary>
    /// <value>True if the entity should be updated and rendered; false otherwise.</value>
    bool IsActive { get; set; }

    /// <summary>
    /// Gets the current world position of this entity.
    /// </summary>
    /// <value>A Vector3 representing the entity's position in world space.</value>
    Vector3 Position { get; }

    /// <summary>
    /// Gets the current rotation of this entity.
    /// </summary>
    /// <value>A Quaternion representing the entity's rotation.</value>
    Quaternion Rotation { get; }

    /// <summary>
    /// Initializes the entity with the given configuration data.
    /// </summary>
    /// <param name="data">Configuration data for entity initialization.</param>
    void Initialize(EntityData data);

    /// <summary>
    /// Called every frame to update entity state.
    /// </summary>
    /// <param name="deltaTime">Time elapsed since last frame in seconds.</param>
    void Update(float deltaTime);

    /// <summary>
    /// Destroys the entity and releases its resources.
    /// </summary>
    /// <param name="immediate">If true, destroy immediately; otherwise use deferred destruction.</param>
    void Destroy(bool immediate = false);
}
```

**Usage Example**:
```csharp
public class Asteroid : MonoBehaviour, IEntity, IDamageable, IPoolable
{
    public Guid EntityId { get; private set; }
    public EntityType Type => EntityType.Asteroid;
    public bool IsActive { get; set; }
    public Vector3 Position => transform.position;
    public Quaternion Rotation => transform.rotation;

    public void Initialize(EntityData data)
    {
        EntityId = Guid.NewGuid();
        IsActive = true;
        // Additional initialization...
    }

    public void Update(float deltaTime)
    {
        if (!IsActive) return;
        // Update logic...
    }

    public void Destroy(bool immediate = false)
    {
        IsActive = false;
        if (immediate) Destroy(gameObject);
        else ObjectPool.Return(this);
    }
}
```

**Performance Considerations**:
- EntityId should be cached to avoid regeneration
- IsActive checks should be used to skip inactive entities in update loops
- Prefer deferred destruction for poolable objects

---

### IDamageable

Interface for entities that can receive damage.

```csharp
/// <summary>
/// Represents an entity that can receive damage and be destroyed.
/// </summary>
/// <remarks>
/// Implements health management, damage processing, and destruction callbacks.
/// Used by ships, asteroids, and other destructible objects.
/// </remarks>
public interface IDamageable
{
    /// <summary>
    /// Gets the current health points of the entity.
    /// </summary>
    /// <value>Current health value (0 = destroyed).</value>
    float CurrentHealth { get; }

    /// <summary>
    /// Gets the maximum health points of the entity.
    /// </summary>
    /// <value>Maximum health capacity.</value>
    float MaxHealth { get; }

    /// <summary>
    /// Gets whether the entity is currently alive.
    /// </summary>
    /// <value>True if CurrentHealth > 0; false otherwise.</value>
    bool IsAlive { get; }

    /// <summary>
    /// Gets the armor value that reduces incoming damage.
    /// </summary>
    /// <value>Armor coefficient (0-1 range, where 0.5 = 50% damage reduction).</value>
    float Armor { get; }

    /// <summary>
    /// Applies damage to this entity.
    /// </summary>
    /// <param name="amount">Raw damage amount before armor reduction.</param>
    /// <param name="source">The entity that caused the damage (null if environmental).</param>
    /// <param name="damageType">Type of damage being applied (Kinetic, Energy, etc.).</param>
    /// <returns>Actual damage dealt after armor and resistance calculations.</returns>
    float TakeDamage(float amount, IEntity source, DamageType damageType);

    /// <summary>
    /// Restores health to this entity.
    /// </summary>
    /// <param name="amount">Amount of health to restore.</param>
    /// <returns>Actual health restored (capped at MaxHealth).</returns>
    float Heal(float amount);

    /// <summary>
    /// Immediately sets health to zero and triggers destruction.
    /// </summary>
    /// <param name="source">The entity that caused instant death (null if suicide/command).</param>
    void Kill(IEntity source = null);

    /// <summary>
    /// Event fired when damage is received.
    /// </summary>
    event Action<DamageEventArgs> OnDamaged;

    /// <summary>
    /// Event fired when health reaches zero.
    /// </summary>
    event Action<DeathEventArgs> OnDeath;
}
```

**Usage Example**:
```csharp
public class PlayerShip : MonoBehaviour, IDamageable
{
    public float CurrentHealth { get; private set; }
    public float MaxHealth => 100f;
    public bool IsAlive => CurrentHealth > 0;
    public float Armor { get; private set; } = 0.2f;

    public event Action<DamageEventArgs> OnDamaged;
    public event Action<DeathEventArgs> OnDeath;

    public float TakeDamage(float amount, IEntity source, DamageType damageType)
    {
        if (!IsAlive) return 0f;

        float damageReduction = 1f - Armor;
        float actualDamage = amount * damageReduction;
        CurrentHealth = Mathf.Max(0, CurrentHealth - actualDamage);

        OnDamaged?.Invoke(new DamageEventArgs(actualDamage, source, damageType));

        if (!IsAlive)
        {
            OnDeath?.Invoke(new DeathEventArgs(source));
        }

        return actualDamage;
    }

    public float Heal(float amount)
    {
        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        return CurrentHealth - previousHealth;
    }

    public void Kill(IEntity source = null)
    {
        CurrentHealth = 0;
        OnDeath?.Invoke(new DeathEventArgs(source));
    }
}
```

**Performance Considerations**:
- Cache damage calculations to avoid repeated computation
- Use events sparingly to avoid garbage collection pressure
- Consider damage batching for multiple simultaneous hits

---

### IPoolable

Interface for objects managed by object pooling systems.

```csharp
/// <summary>
/// Represents an object that can be managed by an object pool.
/// </summary>
/// <remarks>
/// Implements initialization and cleanup for pooled object reuse.
/// Critical for performance optimization of frequently created/destroyed objects.
/// </remarks>
public interface IPoolable
{
    /// <summary>
    /// Gets whether this object is currently in use (active) or pooled (inactive).
    /// </summary>
    /// <value>True if object is active in the scene; false if in pool.</value>
    bool IsInUse { get; }

    /// <summary>
    /// Gets the pool type identifier for this object.
    /// </summary>
    /// <value>String identifier used to categorize pooled objects.</value>
    string PoolType { get; }

    /// <summary>
    /// Called when object is retrieved from the pool.
    /// </summary>
    /// <remarks>
    /// Reset object state, enable components, and prepare for active use.
    /// Should be lightweight and avoid allocations.
    /// </remarks>
    void OnPoolGet();

    /// <summary>
    /// Called when object is returned to the pool.
    /// </summary>
    /// <remarks>
    /// Clean up state, disable components, and prepare for storage.
    /// Should nullify references to prevent memory leaks.
    /// </remarks>
    void OnPoolReturn();

    /// <summary>
    /// Called when pool is destroying this instance permanently.
    /// </summary>
    /// <remarks>
    /// Perform final cleanup and resource disposal.
    /// Called during pool shutdown or capacity reduction.
    /// </remarks>
    void OnPoolDestroy();
}
```

**Usage Example**:
```csharp
public class Projectile : MonoBehaviour, IEntity, IPoolable
{
    public bool IsInUse { get; private set; }
    public string PoolType => "Projectile";

    private Rigidbody rb;
    private TrailRenderer trail;

    public void OnPoolGet()
    {
        IsInUse = true;
        gameObject.SetActive(true);
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        trail.Clear();
    }

    public void OnPoolReturn()
    {
        IsInUse = false;
        gameObject.SetActive(false);
        rb.velocity = Vector3.zero;
        transform.position = Vector3.zero;
        trail.Clear();
    }

    public void OnPoolDestroy()
    {
        if (gameObject != null)
        {
            Destroy(gameObject);
        }
    }
}
```

**Performance Considerations**:
- OnPoolGet and OnPoolReturn should complete in <1ms
- Avoid allocations in pool callbacks
- Pre-warm pools during loading screens
- Use pool size limits to prevent memory bloat

---

### INetworkSyncable

Interface for entities that require network synchronization.

```csharp
/// <summary>
/// Represents an entity that can be synchronized across the network.
/// </summary>
/// <remarks>
/// Provides serialization, synchronization, and ownership management for networked entities.
/// Essential for multiplayer functionality.
/// </remarks>
public interface INetworkSyncable
{
    /// <summary>
    /// Gets the network identifier for this entity.
    /// </summary>
    /// <value>Unique network ID assigned by the server.</value>
    uint NetworkId { get; }

    /// <summary>
    /// Gets the owner's network client ID.
    /// </summary>
    /// <value>Client ID of the player who owns/controls this entity.</value>
    uint OwnerId { get; }

    /// <summary>
    /// Gets whether this entity is owned by the local client.
    /// </summary>
    /// <value>True if local client has authority; false otherwise.</value>
    bool IsLocalOwner { get; }

    /// <summary>
    /// Gets whether this entity has authority (server or owner).
    /// </summary>
    /// <value>True if this client can modify authoritative state.</value>
    bool HasAuthority { get; }

    /// <summary>
    /// Gets the synchronization priority for bandwidth management.
    /// </summary>
    /// <value>Priority value (higher = more frequent updates).</value>
    SyncPriority Priority { get; }

    /// <summary>
    /// Serializes entity state for network transmission.
    /// </summary>
    /// <param name="writer">Binary writer for serialization.</param>
    /// <param name="initialState">True for full state; false for delta updates.</param>
    void Serialize(NetworkWriter writer, bool initialState);

    /// <summary>
    /// Deserializes entity state from network data.
    /// </summary>
    /// <param name="reader">Binary reader for deserialization.</param>
    /// <param name="initialState">True for full state; false for delta updates.</param>
    void Deserialize(NetworkReader reader, bool initialState);

    /// <summary>
    /// Transfers ownership to a new client.
    /// </summary>
    /// <param name="newOwnerId">Client ID of the new owner.</param>
    void TransferOwnership(uint newOwnerId);

    /// <summary>
    /// Event fired when ownership changes.
    /// </summary>
    event Action<uint> OnOwnershipChanged;
}
```

**Usage Example**:
```csharp
public class NetworkedShip : MonoBehaviour, IEntity, INetworkSyncable
{
    public uint NetworkId { get; private set; }
    public uint OwnerId { get; private set; }
    public bool IsLocalOwner => OwnerId == NetworkManager.LocalClientId;
    public bool HasAuthority => NetworkManager.IsServer || IsLocalOwner;
    public SyncPriority Priority => SyncPriority.High;

    public event Action<uint> OnOwnershipChanged;

    public void Serialize(NetworkWriter writer, bool initialState)
    {
        writer.WriteVector3(transform.position);
        writer.WriteQuaternion(transform.rotation);
        writer.WriteVector3(velocity);

        if (initialState)
        {
            writer.WriteFloat(currentHealth);
            writer.WriteUInt32(shipLoadout);
        }
    }

    public void Deserialize(NetworkReader reader, bool initialState)
    {
        Vector3 pos = reader.ReadVector3();
        Quaternion rot = reader.ReadQuaternion();
        velocity = reader.ReadVector3();

        if (initialState)
        {
            currentHealth = reader.ReadFloat();
            shipLoadout = reader.ReadUInt32();
        }

        // Apply with interpolation
        targetPosition = pos;
        targetRotation = rot;
    }

    public void TransferOwnership(uint newOwnerId)
    {
        OwnerId = newOwnerId;
        OnOwnershipChanged?.Invoke(newOwnerId);
    }
}
```

**Performance Considerations**:
- Minimize serialized data size (use compression)
- Implement delta compression for updates
- Use priority-based update rates
- Batch network messages when possible

---

## Physics Interfaces

### IPhysicsObject

Interface for entities with physics simulation.

```csharp
/// <summary>
/// Represents an object that participates in physics simulation.
/// </summary>
/// <remarks>
/// Provides access to velocity, forces, and physics properties.
/// Integrates with Unity's physics system and zone-based physics.
/// </remarks>
public interface IPhysicsObject
{
    /// <summary>
    /// Gets the linear velocity of this object.
    /// </summary>
    /// <value>Velocity vector in m/s.</value>
    Vector3 Velocity { get; }

    /// <summary>
    /// Gets the angular velocity of this object.
    /// </summary>
    /// <value>Angular velocity in radians/second.</value>
    Vector3 AngularVelocity { get; }

    /// <summary>
    /// Gets the mass of this object.
    /// </summary>
    /// <value>Mass in kilograms.</value>
    float Mass { get; }

    /// <summary>
    /// Gets the drag coefficient for velocity damping.
    /// </summary>
    /// <value>Linear drag coefficient (higher = more air resistance).</value>
    float Drag { get; }

    /// <summary>
    /// Gets the angular drag coefficient for rotation damping.
    /// </summary>
    /// <value>Angular drag coefficient.</value>
    float AngularDrag { get; }

    /// <summary>
    /// Gets or sets whether physics simulation is active.
    /// </summary>
    /// <value>True if physics should be simulated; false for kinematic mode.</value>
    bool UsePhysics { get; set; }

    /// <summary>
    /// Applies a force to the object.
    /// </summary>
    /// <param name="force">Force vector in Newtons.</param>
    /// <param name="mode">Force mode (Impulse, Force, etc.).</param>
    void AddForce(Vector3 force, ForceMode mode = ForceMode.Force);

    /// <summary>
    /// Applies torque to the object.
    /// </summary>
    /// <param name="torque">Torque vector.</param>
    /// <param name="mode">Force mode for torque application.</param>
    void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force);

    /// <summary>
    /// Sets the velocity directly (bypasses physics).
    /// </summary>
    /// <param name="velocity">New velocity vector.</param>
    void SetVelocity(Vector3 velocity);

    /// <summary>
    /// Sets the angular velocity directly.
    /// </summary>
    /// <param name="angularVelocity">New angular velocity.</param>
    void SetAngularVelocity(Vector3 angularVelocity);

    /// <summary>
    /// Resets all physics state to zero.
    /// </summary>
    void ResetPhysics();
}
```

**Usage Example**:
```csharp
public class SpaceShip : MonoBehaviour, IPhysicsObject
{
    private Rigidbody rb;

    public Vector3 Velocity => rb.velocity;
    public Vector3 AngularVelocity => rb.angularVelocity;
    public float Mass => rb.mass;
    public float Drag => rb.drag;
    public float AngularDrag => rb.angularDrag;
    public bool UsePhysics
    {
        get => !rb.isKinematic;
        set => rb.isKinematic = !value;
    }

    public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force)
    {
        rb.AddForce(force, mode);
    }

    public void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force)
    {
        rb.AddTorque(torque, mode);
    }

    public void SetVelocity(Vector3 velocity)
    {
        rb.velocity = velocity;
    }

    public void SetAngularVelocity(Vector3 angularVelocity)
    {
        rb.angularVelocity = angularVelocity;
    }

    public void ResetPhysics()
    {
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
}
```

---

### ICollidable

Interface for objects that can detect and respond to collisions.

```csharp
/// <summary>
/// Represents an object that can participate in collision detection.
/// </summary>
/// <remarks>
/// Provides collision callbacks and layer management.
/// Works with both Unity's physics and custom collision systems.
/// </remarks>
public interface ICollidable
{
    /// <summary>
    /// Gets the collision layer mask for this object.
    /// </summary>
    /// <value>Layer mask defining what this object can collide with.</value>
    LayerMask CollisionLayer { get; }

    /// <summary>
    /// Gets the collision bounds for broad-phase detection.
    /// </summary>
    /// <value>Axis-aligned bounding box in world space.</value>
    Bounds CollisionBounds { get; }

    /// <summary>
    /// Gets or sets whether collision detection is active.
    /// </summary>
    /// <value>True to detect collisions; false to ignore.</value>
    bool CollisionEnabled { get; set; }

    /// <summary>
    /// Gets the collision type for filtering and optimization.
    /// </summary>
    /// <value>Enum defining collision behavior (Static, Dynamic, Trigger).</value>
    CollisionType CollisionType { get; }

    /// <summary>
    /// Called when collision is detected.
    /// </summary>
    /// <param name="other">The object this collided with.</param>
    /// <param name="collision">Collision details (contact points, impulse, etc.).</param>
    void OnCollisionDetected(ICollidable other, CollisionInfo collision);

    /// <summary>
    /// Called when trigger volume is entered.
    /// </summary>
    /// <param name="other">The object that entered the trigger.</param>
    void OnTriggerEntered(ICollidable other);

    /// <summary>
    /// Called when trigger volume is exited.
    /// </summary>
    /// <param name="other">The object that exited the trigger.</param>
    void OnTriggerExited(ICollidable other);

    /// <summary>
    /// Event fired when collision occurs.
    /// </summary>
    event Action<CollisionEventArgs> OnCollision;
}
```

**Usage Example**:
```csharp
public class Asteroid : MonoBehaviour, ICollidable
{
    public LayerMask CollisionLayer => LayerMask.GetMask("Asteroid", "Ship", "Projectile");
    public Bounds CollisionBounds => collider.bounds;
    public bool CollisionEnabled { get; set; } = true;
    public CollisionType CollisionType => CollisionType.Dynamic;

    public event Action<CollisionEventArgs> OnCollision;

    private Collider collider;

    public void OnCollisionDetected(ICollidable other, CollisionInfo collision)
    {
        if (!CollisionEnabled) return;

        float impulse = collision.Impulse.magnitude;

        // Apply damage based on collision force
        if (this is IDamageable damageable)
        {
            damageable.TakeDamage(impulse * 0.5f, other as IEntity, DamageType.Kinetic);
        }

        OnCollision?.Invoke(new CollisionEventArgs(other, collision));
    }

    public void OnTriggerEntered(ICollidable other)
    {
        // Handle trigger events (zones, power-ups, etc.)
    }

    public void OnTriggerExited(ICollidable other)
    {
        // Handle trigger exit
    }
}
```

---

### IPortalTraversable

Interface for objects that can traverse seamless space portals.

```csharp
/// <summary>
/// Represents an object that can traverse portals between zones.
/// </summary>
/// <remarks>
/// Manages position/velocity transformation during portal transitions.
/// Critical for seamless space topology implementation.
/// </remarks>
public interface IPortalTraversable
{
    /// <summary>
    /// Gets the current zone this object is in.
    /// </summary>
    /// <value>Zone identifier (0-5 for cube faces).</value>
    int CurrentZone { get; }

    /// <summary>
    /// Gets whether this object is currently traversing a portal.
    /// </summary>
    /// <value>True during portal transition; false otherwise.</value>
    bool IsTraversingPortal { get; }

    /// <summary>
    /// Gets the traversal state for rendering split objects.
    /// </summary>
    /// <value>Percentage of object through portal (0-1).</value>
    float TraversalProgress { get; }

    /// <summary>
    /// Called when object begins portal traversal.
    /// </summary>
    /// <param name="sourceZone">Zone being exited.</param>
    /// <param name="targetZone">Zone being entered.</param>
    /// <param name="portal">Portal definition with transformation matrices.</param>
    void OnPortalEnter(int sourceZone, int targetZone, Portal portal);

    /// <summary>
    /// Called each frame during portal traversal.
    /// </summary>
    /// <param name="progress">Traversal progress (0-1).</param>
    void OnPortalTraverse(float progress);

    /// <summary>
    /// Called when object completes portal traversal.
    /// </summary>
    /// <param name="targetZone">Zone that was entered.</param>
    void OnPortalExit(int targetZone);

    /// <summary>
    /// Transforms position/velocity through portal matrices.
    /// </summary>
    /// <param name="portal">Portal with transformation data.</param>
    void ApplyPortalTransform(Portal portal);
}
```

**Usage Example**:
```csharp
public class PlayerShip : MonoBehaviour, IPortalTraversable, IPhysicsObject
{
    public int CurrentZone { get; private set; }
    public bool IsTraversingPortal { get; private set; }
    public float TraversalProgress { get; private set; }

    private Portal activePortal;
    private Vector3 originalVelocity;

    public void OnPortalEnter(int sourceZone, int targetZone, Portal portal)
    {
        IsTraversingPortal = true;
        TraversalProgress = 0f;
        activePortal = portal;
        originalVelocity = Velocity;

        // Create ghost object in target zone for seamless rendering
        CreateGhostInZone(targetZone);
    }

    public void OnPortalTraverse(float progress)
    {
        TraversalProgress = progress;

        // Update ghost object position
        UpdateGhostPosition(progress);
    }

    public void OnPortalExit(int targetZone)
    {
        CurrentZone = targetZone;
        IsTraversingPortal = false;
        TraversalProgress = 0f;

        // Apply final portal transformation
        ApplyPortalTransform(activePortal);

        // Destroy ghost object
        DestroyGhost();
        activePortal = null;
    }

    public void ApplyPortalTransform(Portal portal)
    {
        // Transform position
        transform.position = portal.TransformMatrix.MultiplyPoint(transform.position);

        // Transform rotation
        transform.rotation = portal.TransformMatrix.rotation * transform.rotation;

        // Transform velocity
        Vector3 newVelocity = portal.TransformMatrix.MultiplyVector(originalVelocity);
        SetVelocity(newVelocity);
    }
}
```

**Performance Considerations**:
- Cache portal transformations to avoid matrix recalculation
- Use frustum culling per-zone to hide non-visible portals
- Limit ghost object creation to visible portals only
- Pool ghost objects for reuse

---

## AI Interfaces

### IAIAgent

Base interface for AI-controlled entities.

```csharp
/// <summary>
/// Represents an AI-controlled agent with decision-making capabilities.
/// </summary>
/// <remarks>
/// Provides behavior tree integration, state management, and perception systems.
/// All AI entities (enemy ships, autonomous drones) implement this interface.
/// </remarks>
public interface IAIAgent
{
    /// <summary>
    /// Gets the agent's unique AI identifier.
    /// </summary>
    /// <value>Unique ID for AI tracking and coordination.</value>
    uint AgentId { get; }

    /// <summary>
    /// Gets the current AI state.
    /// </summary>
    /// <value>Enum representing current behavior state (Idle, Patrol, Combat, etc.).</value>
    AIState CurrentState { get; }

    /// <summary>
    /// Gets the agent's perception range.
    /// </summary>
    /// <value>Maximum distance for target detection in meters.</value>
    float PerceptionRange { get; }

    /// <summary>
    /// Gets the current target entity.
    /// </summary>
    /// <value>Target being pursued/attacked; null if no target.</value>
    ITargetable CurrentTarget { get; }

    /// <summary>
    /// Gets the agent's aggression level.
    /// </summary>
    /// <value>Aggression coefficient (0-1, higher = more aggressive).</value>
    float AggressionLevel { get; }

    /// <summary>
    /// Gets whether AI processing is active.
    /// </summary>
    /// <value>True if AI should make decisions; false when disabled.</value>
    bool IsAIActive { get; set; }

    /// <summary>
    /// Executes one AI decision cycle.
    /// </summary>
    /// <param name="deltaTime">Time since last decision in seconds.</param>
    void ProcessAI(float deltaTime);

    /// <summary>
    /// Sets a new target for the agent.
    /// </summary>
    /// <param name="target">Target to pursue; null to clear target.</param>
    void SetTarget(ITargetable target);

    /// <summary>
    /// Clears current target and returns to default behavior.
    /// </summary>
    void ClearTarget();

    /// <summary>
    /// Forces AI to enter a specific state.
    /// </summary>
    /// <param name="state">State to enter.</param>
    void ForceState(AIState state);

    /// <summary>
    /// Event fired when AI state changes.
    /// </summary>
    event Action<AIState, AIState> OnStateChanged;
}
```

**Usage Example**:
```csharp
public class EnemyShip : MonoBehaviour, IAIAgent, IEntity
{
    public uint AgentId { get; private set; }
    public AIState CurrentState { get; private set; }
    public float PerceptionRange => 100f;
    public ITargetable CurrentTarget { get; private set; }
    public float AggressionLevel { get; private set; } = 0.7f;
    public bool IsAIActive { get; set; } = true;

    public event Action<AIState, AIState> OnStateChanged;

    private BehaviorTree behaviorTree;
    private float decisionCooldown = 0f;

    public void ProcessAI(float deltaTime)
    {
        if (!IsAIActive) return;

        decisionCooldown -= deltaTime;

        if (decisionCooldown <= 0f)
        {
            // Execute behavior tree
            behaviorTree.Tick();
            decisionCooldown = 0.1f; // 10 decisions per second
        }
    }

    public void SetTarget(ITargetable target)
    {
        CurrentTarget = target;

        if (target != null)
        {
            ChangeState(AIState.Combat);
        }
    }

    public void ClearTarget()
    {
        CurrentTarget = null;
        ChangeState(AIState.Patrol);
    }

    public void ForceState(AIState state)
    {
        ChangeState(state);
    }

    private void ChangeState(AIState newState)
    {
        AIState previousState = CurrentState;
        CurrentState = newState;
        OnStateChanged?.Invoke(previousState, newState);
    }
}
```

---

### IBehaviorTree

Interface for behavior tree systems.

```csharp
/// <summary>
/// Represents a behavior tree for AI decision making.
/// </summary>
/// <remarks>
/// Implements hierarchical decision trees with nodes for complex AI behaviors.
/// Provides modularity and reusability for AI logic.
/// </remarks>
public interface IBehaviorTree
{
    /// <summary>
    /// Gets the root node of the behavior tree.
    /// </summary>
    /// <value>Root node that starts tree evaluation.</value>
    IBehaviorNode RootNode { get; }

    /// <summary>
    /// Gets the current execution status.
    /// </summary>
    /// <value>Status of the last Tick execution.</value>
    NodeStatus Status { get; }

    /// <summary>
    /// Gets or sets the blackboard for shared data.
    /// </summary>
    /// <value>Data storage accessible by all nodes.</value>
    Blackboard Blackboard { get; set; }

    /// <summary>
    /// Executes one iteration of the behavior tree.
    /// </summary>
    /// <returns>Status of tree execution (Success, Failure, Running).</returns>
    NodeStatus Tick();

    /// <summary>
    /// Resets the tree to initial state.
    /// </summary>
    void Reset();

    /// <summary>
    /// Aborts current execution branch.
    /// </summary>
    void Abort();

    /// <summary>
    /// Adds a node to the tree at the specified parent.
    /// </summary>
    /// <param name="node">Node to add.</param>
    /// <param name="parent">Parent node; null for root.</param>
    void AddNode(IBehaviorNode node, IBehaviorNode parent = null);
}
```

**Usage Example**:
```csharp
public class CombatBehaviorTree : IBehaviorTree
{
    public IBehaviorNode RootNode { get; private set; }
    public NodeStatus Status { get; private set; }
    public Blackboard Blackboard { get; set; }

    public CombatBehaviorTree()
    {
        Blackboard = new Blackboard();
        BuildTree();
    }

    private void BuildTree()
    {
        // Root selector: try combat, else patrol
        var root = new SelectorNode();

        // Combat sequence
        var combatSequence = new SequenceNode();
        combatSequence.AddChild(new HasTargetCondition());
        combatSequence.AddChild(new NavigateToTargetAction());
        combatSequence.AddChild(new AttackTargetAction());

        // Patrol sequence
        var patrolSequence = new SequenceNode();
        patrolSequence.AddChild(new FindWaypointAction());
        patrolSequence.AddChild(new MoveToWaypointAction());

        root.AddChild(combatSequence);
        root.AddChild(patrolSequence);

        RootNode = root;
    }

    public NodeStatus Tick()
    {
        Status = RootNode.Execute(Blackboard);
        return Status;
    }

    public void Reset()
    {
        RootNode.Reset();
        Status = NodeStatus.Ready;
    }

    public void Abort()
    {
        RootNode.Abort();
        Status = NodeStatus.Failure;
    }

    public void AddNode(IBehaviorNode node, IBehaviorNode parent = null)
    {
        if (parent == null)
        {
            RootNode = node;
        }
        else if (parent is CompositeNode composite)
        {
            composite.AddChild(node);
        }
    }
}
```

---

### INavigable

Interface for entities with pathfinding and navigation.

```csharp
/// <summary>
/// Represents an entity capable of navigation and pathfinding.
/// </summary>
/// <remarks>
/// Provides waypoint following, obstacle avoidance, and path management.
/// Integrates with Unity NavMesh or custom navigation systems.
/// </remarks>
public interface INavigable
{
    /// <summary>
    /// Gets the current navigation target position.
    /// </summary>
    /// <value>World position to navigate toward; null if no destination.</value>
    Vector3? Destination { get; }

    /// <summary>
    /// Gets the current path being followed.
    /// </summary>
    /// <value>Array of waypoints from current position to destination.</value>
    Vector3[] CurrentPath { get; }

    /// <summary>
    /// Gets the maximum movement speed.
    /// </summary>
    /// <value>Speed in m/s.</value>
    float MaxSpeed { get; }

    /// <summary>
    /// Gets the rotation speed for turning.
    /// </summary>
    /// <value>Angular speed in degrees/second.</value>
    float RotationSpeed { get; }

    /// <summary>
    /// Gets the stopping distance from destination.
    /// </summary>
    /// <value>Distance in meters to consider destination reached.</value>
    float StoppingDistance { get; }

    /// <summary>
    /// Gets whether navigation is currently active.
    /// </summary>
    /// <value>True if actively navigating; false if stationary.</value>
    bool IsNavigating { get; }

    /// <summary>
    /// Gets whether the destination has been reached.
    /// </summary>
    /// <value>True if within StoppingDistance of destination.</value>
    bool HasReachedDestination { get; }

    /// <summary>
    /// Sets a destination and calculates a path.
    /// </summary>
    /// <param name="destination">Target world position.</param>
    /// <returns>True if path found; false if unreachable.</returns>
    bool SetDestination(Vector3 destination);

    /// <summary>
    /// Stops navigation and clears the current path.
    /// </summary>
    void Stop();

    /// <summary>
    /// Updates navigation (called each frame).
    /// </summary>
    /// <param name="deltaTime">Time since last update in seconds.</param>
    void UpdateNavigation(float deltaTime);

    /// <summary>
    /// Event fired when destination is reached.
    /// </summary>
    event Action OnDestinationReached;
}
```

**Usage Example**:
```csharp
public class AIShip : MonoBehaviour, INavigable, IPhysicsObject
{
    public Vector3? Destination { get; private set; }
    public Vector3[] CurrentPath { get; private set; }
    public float MaxSpeed => 50f;
    public float RotationSpeed => 180f;
    public float StoppingDistance => 5f;
    public bool IsNavigating => Destination.HasValue;
    public bool HasReachedDestination { get; private set; }

    public event Action OnDestinationReached;

    private int currentWaypointIndex = 0;

    public bool SetDestination(Vector3 destination)
    {
        Destination = destination;
        HasReachedDestination = false;

        // Calculate path using A* or NavMesh
        CurrentPath = CalculatePath(transform.position, destination);
        currentWaypointIndex = 0;

        return CurrentPath != null && CurrentPath.Length > 0;
    }

    public void Stop()
    {
        Destination = null;
        CurrentPath = null;
        HasReachedDestination = false;
        SetVelocity(Vector3.zero);
    }

    public void UpdateNavigation(float deltaTime)
    {
        if (!IsNavigating || CurrentPath == null) return;

        if (currentWaypointIndex >= CurrentPath.Length)
        {
            HasReachedDestination = true;
            OnDestinationReached?.Invoke();
            Stop();
            return;
        }

        Vector3 targetWaypoint = CurrentPath[currentWaypointIndex];
        Vector3 direction = (targetWaypoint - transform.position).normalized;

        // Rotate toward waypoint
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            RotationSpeed * deltaTime
        );

        // Move toward waypoint
        AddForce(direction * MaxSpeed, ForceMode.VelocityChange);

        // Check if waypoint reached
        if (Vector3.Distance(transform.position, targetWaypoint) < StoppingDistance)
        {
            currentWaypointIndex++;
        }
    }

    private Vector3[] CalculatePath(Vector3 start, Vector3 end)
    {
        // A* pathfinding implementation
        // Returns array of waypoints
        return PathfindingSystem.FindPath(start, end);
    }
}
```

---

### ITargetable

Interface for entities that can be targeted by AI.

```csharp
/// <summary>
/// Represents an entity that can be targeted and tracked by AI systems.
/// </summary>
/// <remarks>
/// Provides target priority, visibility, and tracking information.
/// Used by combat AI and threat assessment systems.
/// </remarks>
public interface ITargetable
{
    /// <summary>
    /// Gets the target's world position.
    /// </summary>
    /// <value>Current position for aiming and navigation.</value>
    Vector3 TargetPosition { get; }

    /// <summary>
    /// Gets the target's velocity for prediction.
    /// </summary>
    /// <value>Velocity vector for leading shots.</value>
    Vector3 TargetVelocity { get; }

    /// <summary>
    /// Gets the target priority for threat assessment.
    /// </summary>
    /// <value>Priority value (higher = more important target).</value>
    float TargetPriority { get; }

    /// <summary>
    /// Gets whether the target is currently visible.
    /// </summary>
    /// <value>True if in line of sight; false if occluded.</value>
    bool IsVisible { get; }

    /// <summary>
    /// Gets the target's threat level.
    /// </summary>
    /// <value>Threat coefficient based on damage potential.</value>
    float ThreatLevel { get; }

    /// <summary>
    /// Gets whether the target is valid (alive, in range, etc.).
    /// </summary>
    /// <value>True if target is valid; false if lost/destroyed.</value>
    bool IsValidTarget { get; }

    /// <summary>
    /// Calculates predicted position for leading shots.
    /// </summary>
    /// <param name="timeAhead">Time to predict ahead in seconds.</param>
    /// <returns>Predicted position.</returns>
    Vector3 GetPredictedPosition(float timeAhead);

    /// <summary>
    /// Gets distance to the specified position.
    /// </summary>
    /// <param name="position">Reference position.</param>
    /// <returns>Distance in meters.</returns>
    float GetDistanceTo(Vector3 position);
}
```

**Usage Example**:
```csharp
public class PlayerShip : MonoBehaviour, ITargetable, IEntity
{
    public Vector3 TargetPosition => transform.position;
    public Vector3 TargetVelocity => rigidbody.velocity;
    public float TargetPriority => 1.0f; // Players are high priority
    public bool IsVisible { get; private set; }
    public float ThreatLevel => CalculateThreatLevel();
    public bool IsValidTarget => IsAlive && IsActive;

    public Vector3 GetPredictedPosition(float timeAhead)
    {
        return TargetPosition + (TargetVelocity * timeAhead);
    }

    public float GetDistanceTo(Vector3 position)
    {
        return Vector3.Distance(TargetPosition, position);
    }

    private float CalculateThreatLevel()
    {
        // Calculate based on weapons, health, distance
        float weaponThreat = currentWeaponDamage / 100f;
        float healthThreat = currentHealth / maxHealth;
        return weaponThreat * healthThreat;
    }

    private void Update()
    {
        // Update visibility based on raycast checks
        IsVisible = CheckLineOfSight();
    }

    private bool CheckLineOfSight()
    {
        // Raycast to check if target is visible to AI
        return true; // Simplified
    }
}
```

---

## Network Interfaces

### INetworkMessage

Interface for network message types.

```csharp
/// <summary>
/// Represents a message that can be transmitted over the network.
/// </summary>
/// <remarks>
/// Provides serialization and deserialization for network communication.
/// All network messages (RPCs, state updates, events) implement this interface.
/// </remarks>
public interface INetworkMessage
{
    /// <summary>
    /// Gets the unique message type identifier.
    /// </summary>
    /// <value>Message type ID for routing and deserialization.</value>
    ushort MessageType { get; }

    /// <summary>
    /// Gets the message priority for send queue ordering.
    /// </summary>
    /// <value>Priority level (higher = sent sooner).</value>
    MessagePriority Priority { get; }

    /// <summary>
    /// Gets the delivery method for this message.
    /// </summary>
    /// <value>Reliable, Unreliable, or Sequenced delivery.</value>
    DeliveryMethod DeliveryMethod { get; }

    /// <summary>
    /// Gets the estimated size of this message in bytes.
    /// </summary>
    /// <value>Byte size for bandwidth management.</value>
    int EstimatedSize { get; }

    /// <summary>
    /// Serializes the message to a binary writer.
    /// </summary>
    /// <param name="writer">Writer to serialize to.</param>
    void Serialize(NetworkWriter writer);

    /// <summary>
    /// Deserializes the message from a binary reader.
    /// </summary>
    /// <param name="reader">Reader to deserialize from.</param>
    void Deserialize(NetworkReader reader);

    /// <summary>
    /// Validates the message contents.
    /// </summary>
    /// <returns>True if message is valid; false otherwise.</returns>
    bool Validate();
}
```

**Usage Example**:
```csharp
public struct PlayerInputMessage : INetworkMessage
{
    public ushort MessageType => NetworkMessageTypes.PlayerInput;
    public MessagePriority Priority => MessagePriority.High;
    public DeliveryMethod DeliveryMethod => DeliveryMethod.Unreliable;
    public int EstimatedSize => 20; // 5 floats * 4 bytes

    public Vector2 movement;
    public Vector2 rotation;
    public bool firePressed;

    public void Serialize(NetworkWriter writer)
    {
        writer.WriteVector2(movement);
        writer.WriteVector2(rotation);
        writer.WriteBool(firePressed);
    }

    public void Deserialize(NetworkReader reader)
    {
        movement = reader.ReadVector2();
        rotation = reader.ReadVector2();
        firePressed = reader.ReadBool();
    }

    public bool Validate()
    {
        // Validate input ranges
        return movement.magnitude <= 1f && rotation.magnitude <= 1f;
    }
}
```

---

### ISerializable

Interface for objects that can be serialized for network or storage.

```csharp
/// <summary>
/// Represents an object that can be serialized to binary format.
/// </summary>
/// <remarks>
/// Provides standardized serialization for network transmission and save data.
/// More efficient than Unity's JSON serialization.
/// </remarks>
public interface ISerializable
{
    /// <summary>
    /// Gets the serialization version for backwards compatibility.
    /// </summary>
    /// <value>Version number (increment when format changes).</value>
    ushort SerializationVersion { get; }

    /// <summary>
    /// Gets the estimated serialized size in bytes.
    /// </summary>
    /// <value>Byte count for buffer allocation.</value>
    int SerializedSize { get; }

    /// <summary>
    /// Serializes object state to binary format.
    /// </summary>
    /// <param name="writer">Binary writer for serialization.</param>
    void SerializeToBinary(BinaryWriter writer);

    /// <summary>
    /// Deserializes object state from binary format.
    /// </summary>
    /// <param name="reader">Binary reader for deserialization.</param>
    /// <param name="version">Version of the serialized data.</param>
    void DeserializeFromBinary(BinaryReader reader, ushort version);
}
```

**Usage Example**:
```csharp
public class ShipLoadout : ISerializable
{
    public ushort SerializationVersion => 1;
    public int SerializedSize => 16; // 4 ints * 4 bytes

    public int weaponId;
    public int armorId;
    public int engineId;
    public int specialId;

    public void SerializeToBinary(BinaryWriter writer)
    {
        writer.Write(weaponId);
        writer.Write(armorId);
        writer.Write(engineId);
        writer.Write(specialId);
    }

    public void DeserializeFromBinary(BinaryReader reader, ushort version)
    {
        weaponId = reader.ReadInt32();
        armorId = reader.ReadInt32();
        engineId = reader.ReadInt32();
        specialId = reader.ReadInt32();
    }
}
```

---

### IPredictable

Interface for entities that support client-side prediction.

```csharp
/// <summary>
/// Represents an entity that can be predicted on the client for lag compensation.
/// </summary>
/// <remarks>
/// Implements client-side prediction and server reconciliation.
/// Critical for responsive gameplay over network latency.
/// </remarks>
public interface IPredictable
{
    /// <summary>
    /// Gets the last server-confirmed state.
    /// </summary>
    /// <value>Most recent authoritative state from server.</value>
    EntityState ServerState { get; }

    /// <summary>
    /// Gets the current predicted state.
    /// </summary>
    /// <value>Client-predicted state based on local inputs.</value>
    EntityState PredictedState { get; }

    /// <summary>
    /// Gets whether prediction is currently active.
    /// </summary>
    /// <value>True if predicting; false if using server state directly.</value>
    bool IsPredicting { get; }

    /// <summary>
    /// Gets the prediction error magnitude.
    /// </summary>
    /// <value>Distance between predicted and server state.</value>
    float PredictionError { get; }

    /// <summary>
    /// Applies a local input for prediction.
    /// </summary>
    /// <param name="input">Input to apply.</param>
    /// <param name="timestamp">Client timestamp for reconciliation.</param>
    void ApplyInput(IInputData input, uint timestamp);

    /// <summary>
    /// Reconciles predicted state with server state.
    /// </summary>
    /// <param name="serverState">Authoritative state from server.</param>
    /// <param name="timestamp">Server timestamp.</param>
    void ReconcileState(EntityState serverState, uint timestamp);

    /// <summary>
    /// Resets prediction to server state.
    /// </summary>
    void ResetPrediction();
}
```

**Usage Example**:
```csharp
public class PredictedShip : MonoBehaviour, IPredictable
{
    public EntityState ServerState { get; private set; }
    public EntityState PredictedState { get; private set; }
    public bool IsPredicting => IsLocalOwner && !IsServer;
    public float PredictionError { get; private set; }

    private Queue<InputPacket> inputHistory = new Queue<InputPacket>();
    private const int MAX_INPUT_HISTORY = 60; // 1 second at 60fps

    public void ApplyInput(IInputData input, uint timestamp)
    {
        // Store input for replay during reconciliation
        inputHistory.Enqueue(new InputPacket(input, timestamp));
        if (inputHistory.Count > MAX_INPUT_HISTORY)
            inputHistory.Dequeue();

        // Apply input to predicted state
        PredictedState.ApplyInput(input, Time.fixedDeltaTime);

        // Update visual transform
        transform.position = PredictedState.position;
        transform.rotation = PredictedState.rotation;
    }

    public void ReconcileState(EntityState serverState, uint timestamp)
    {
        ServerState = serverState;

        // Calculate prediction error
        PredictionError = Vector3.Distance(
            PredictedState.position,
            serverState.position
        );

        // If error is significant, reconcile
        if (PredictionError > 0.5f)
        {
            PredictedState = serverState;

            // Replay inputs after server timestamp
            foreach (var input in inputHistory)
            {
                if (input.timestamp > timestamp)
                {
                    PredictedState.ApplyInput(input.data, Time.fixedDeltaTime);
                }
            }
        }
    }

    public void ResetPrediction()
    {
        PredictedState = ServerState;
        inputHistory.Clear();
        PredictionError = 0f;
    }
}
```

---

## Input Interfaces

### IInputHandler

Interface for components that process player input.

```csharp
/// <summary>
/// Represents a component that handles player input.
/// </summary>
/// <remarks>
/// Provides input processing, buffering, and event handling.
/// Supports both desktop and mobile input systems.
/// </remarks>
public interface IInputHandler
{
    /// <summary>
    /// Gets the input device type being used.
    /// </summary>
    /// <value>Keyboard/Mouse, Touch, Gamepad, etc.</value>
    InputDeviceType DeviceType { get; }

    /// <summary>
    /// Gets whether input is currently enabled.
    /// </summary>
    /// <value>True if input should be processed; false to ignore.</value>
    bool InputEnabled { get; set; }

    /// <summary>
    /// Gets the current input state.
    /// </summary>
    /// <value>Snapshot of all input values.</value>
    IInputData CurrentInput { get; }

    /// <summary>
    /// Processes input for the current frame.
    /// </summary>
    /// <param name="deltaTime">Time since last frame in seconds.</param>
    void ProcessInput(float deltaTime);

    /// <summary>
    /// Clears all input state.
    /// </summary>
    void ClearInput();

    /// <summary>
    /// Registers a callback for input events.
    /// </summary>
    /// <param name="eventType">Type of input event to listen for.</param>
    /// <param name="callback">Callback to invoke when event occurs.</param>
    void RegisterInputCallback(InputEventType eventType, Action<InputEventArgs> callback);

    /// <summary>
    /// Unregisters an input callback.
    /// </summary>
    /// <param name="eventType">Event type to stop listening to.</param>
    /// <param name="callback">Callback to remove.</param>
    void UnregisterInputCallback(InputEventType eventType, Action<InputEventArgs> callback);
}
```

**Usage Example**:
```csharp
public class ShipInputHandler : MonoBehaviour, IInputHandler
{
    public InputDeviceType DeviceType { get; private set; }
    public bool InputEnabled { get; set; } = true;
    public IInputData CurrentInput { get; private set; }

    private Dictionary<InputEventType, Action<InputEventArgs>> callbacks = new();

    private void Start()
    {
        DetectInputDevice();
        CurrentInput = new ShipInputData();
    }

    public void ProcessInput(float deltaTime)
    {
        if (!InputEnabled) return;

        var input = CurrentInput as ShipInputData;

        // Process movement
        input.movement.x = Input.GetAxis("Horizontal");
        input.movement.y = Input.GetAxis("Vertical");

        // Process rotation
        if (DeviceType == InputDeviceType.Touch)
        {
            ProcessTouchRotation(input);
        }
        else
        {
            input.rotation.x = Input.GetAxis("Mouse X");
            input.rotation.y = Input.GetAxis("Mouse Y");
        }

        // Process fire button
        bool previousFire = input.firePressed;
        input.firePressed = Input.GetButton("Fire");

        if (input.firePressed && !previousFire)
        {
            InvokeCallback(InputEventType.FirePressed, new InputEventArgs());
        }
    }

    public void ClearInput()
    {
        CurrentInput = new ShipInputData();
    }

    public void RegisterInputCallback(InputEventType eventType, Action<InputEventArgs> callback)
    {
        if (callbacks.ContainsKey(eventType))
            callbacks[eventType] += callback;
        else
            callbacks[eventType] = callback;
    }

    public void UnregisterInputCallback(InputEventType eventType, Action<InputEventArgs> callback)
    {
        if (callbacks.ContainsKey(eventType))
            callbacks[eventType] -= callback;
    }

    private void InvokeCallback(InputEventType eventType, InputEventArgs args)
    {
        if (callbacks.TryGetValue(eventType, out var callback))
        {
            callback?.Invoke(args);
        }
    }

    private void DetectInputDevice()
    {
        DeviceType = Application.isMobilePlatform
            ? InputDeviceType.Touch
            : InputDeviceType.KeyboardMouse;
    }
}
```

---

### IGestureRecognizer

Interface for mobile gesture recognition.

```csharp
/// <summary>
/// Represents a system that recognizes multi-touch gestures.
/// </summary>
/// <remarks>
/// Detects swipes, pinches, taps, and holds for mobile controls.
/// Optimized for low-latency touch response.
/// </remarks>
public interface IGestureRecognizer
{
    /// <summary>
    /// Gets whether gesture recognition is active.
    /// </summary>
    /// <value>True if processing gestures; false otherwise.</value>
    bool IsEnabled { get; set; }

    /// <summary>
    /// Gets the minimum swipe distance to register.
    /// </summary>
    /// <value>Distance in pixels.</value>
    float SwipeThreshold { get; set; }

    /// <summary>
    /// Gets the minimum pinch distance change.
    /// </summary>
    /// <value>Distance in pixels.</value>
    float PinchThreshold { get; set; }

    /// <summary>
    /// Gets the hold duration required.
    /// </summary>
    /// <value>Duration in seconds.</value>
    float HoldDuration { get; set; }

    /// <summary>
    /// Processes touch input for gesture detection.
    /// </summary>
    /// <param name="touches">Array of active touches.</param>
    void ProcessTouches(Touch[] touches);

    /// <summary>
    /// Event fired when swipe gesture is detected.
    /// </summary>
    event Action<SwipeGestureArgs> OnSwipe;

    /// <summary>
    /// Event fired when pinch gesture is detected.
    /// </summary>
    event Action<PinchGestureArgs> OnPinch;

    /// <summary>
    /// Event fired when tap gesture is detected.
    /// </summary>
    event Action<TapGestureArgs> OnTap;

    /// <summary>
    /// Event fired when hold gesture is detected.
    /// </summary>
    event Action<HoldGestureArgs> OnHold;
}
```

**Usage Example**:
```csharp
public class MobileGestureRecognizer : MonoBehaviour, IGestureRecognizer
{
    public bool IsEnabled { get; set; } = true;
    public float SwipeThreshold { get; set; } = 50f;
    public float PinchThreshold { get; set; } = 10f;
    public float HoldDuration { get; set; } = 0.5f;

    public event Action<SwipeGestureArgs> OnSwipe;
    public event Action<PinchGestureArgs> OnPinch;
    public event Action<TapGestureArgs> OnTap;
    public event Action<HoldGestureArgs> OnHold;

    private Vector2 touchStartPos;
    private float touchStartTime;
    private float previousPinchDistance;

    public void ProcessTouches(Touch[] touches)
    {
        if (!IsEnabled || touches.Length == 0) return;

        if (touches.Length == 1)
        {
            ProcessSingleTouch(touches[0]);
        }
        else if (touches.Length == 2)
        {
            ProcessPinch(touches[0], touches[1]);
        }
    }

    private void ProcessSingleTouch(Touch touch)
    {
        switch (touch.phase)
        {
            case TouchPhase.Began:
                touchStartPos = touch.position;
                touchStartTime = Time.time;
                break;

            case TouchPhase.Ended:
                float touchDuration = Time.time - touchStartTime;
                Vector2 swipeDelta = touch.position - touchStartPos;

                if (swipeDelta.magnitude > SwipeThreshold)
                {
                    // Swipe detected
                    OnSwipe?.Invoke(new SwipeGestureArgs(
                        swipeDelta.normalized,
                        swipeDelta.magnitude
                    ));
                }
                else if (touchDuration < 0.2f)
                {
                    // Tap detected
                    OnTap?.Invoke(new TapGestureArgs(touch.position));
                }
                break;

            case TouchPhase.Stationary:
                if (Time.time - touchStartTime > HoldDuration)
                {
                    // Hold detected
                    OnHold?.Invoke(new HoldGestureArgs(
                        touch.position,
                        Time.time - touchStartTime
                    ));
                }
                break;
        }
    }

    private void ProcessPinch(Touch touch0, Touch touch1)
    {
        float currentDistance = Vector2.Distance(touch0.position, touch1.position);

        if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
        {
            previousPinchDistance = currentDistance;
        }
        else if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
        {
            float delta = currentDistance - previousPinchDistance;

            if (Mathf.Abs(delta) > PinchThreshold)
            {
                OnPinch?.Invoke(new PinchGestureArgs(delta, currentDistance));
                previousPinchDistance = currentDistance;
            }
        }
    }
}
```

---

### IControllable

Interface for entities that can be controlled by input.

```csharp
/// <summary>
/// Represents an entity that can be controlled by player input.
/// </summary>
/// <remarks>
/// Bridges input systems to entity behavior.
/// Separates input processing from entity logic.
/// </remarks>
public interface IControllable
{
    /// <summary>
    /// Gets whether this entity is currently being controlled.
    /// </summary>
    /// <value>True if under player control; false if AI or inactive.</value>
    bool IsControlled { get; }

    /// <summary>
    /// Gets the controller type (Player, AI, None).
    /// </summary>
    /// <value>Enum representing controller source.</value>
    ControllerType ControllerType { get; }

    /// <summary>
    /// Gets the current controller instance.
    /// </summary>
    /// <value>Controller object providing input; null if uncontrolled.</value>
    IController Controller { get; }

    /// <summary>
    /// Applies input to the entity.
    /// </summary>
    /// <param name="input">Input data to process.</param>
    void ApplyInput(IInputData input);

    /// <summary>
    /// Assigns a controller to this entity.
    /// </summary>
    /// <param name="controller">Controller to assign; null to remove control.</param>
    void SetController(IController controller);

    /// <summary>
    /// Removes the current controller.
    /// </summary>
    void ReleaseControl();

    /// <summary>
    /// Event fired when controller changes.
    /// </summary>
    event Action<IController> OnControllerChanged;
}
```

**Usage Example**:
```csharp
public class ControllableShip : MonoBehaviour, IControllable, IPhysicsObject
{
    public bool IsControlled => Controller != null;
    public ControllerType ControllerType { get; private set; }
    public IController Controller { get; private set; }

    public event Action<IController> OnControllerChanged;

    private const float acceleration = 100f;
    private const float rotationSpeed = 180f;

    public void ApplyInput(IInputData input)
    {
        if (!IsControlled) return;

        var shipInput = input as ShipInputData;
        if (shipInput == null) return;

        // Apply movement
        Vector3 moveForce = transform.forward * shipInput.movement.y * acceleration;
        moveForce += transform.right * shipInput.movement.x * acceleration;
        AddForce(moveForce);

        // Apply rotation
        Vector3 torque = Vector3.up * shipInput.rotation.x * rotationSpeed;
        torque += Vector3.right * -shipInput.rotation.y * rotationSpeed;
        AddTorque(torque);

        // Handle fire input
        if (shipInput.firePressed)
        {
            FireWeapon();
        }
    }

    public void SetController(IController controller)
    {
        Controller = controller;
        ControllerType = controller != null
            ? controller.Type
            : ControllerType.None;
        OnControllerChanged?.Invoke(controller);
    }

    public void ReleaseControl()
    {
        SetController(null);
    }

    private void FireWeapon()
    {
        // Weapon firing logic
    }
}
```

---

## Service Interfaces

### IService

Base interface for game services.

```csharp
/// <summary>
/// Represents a core game service.
/// </summary>
/// <remarks>
/// Base interface for singleton services (NetworkManager, AudioManager, etc.).
/// Provides lifecycle management and dependency injection support.
/// </remarks>
public interface IService
{
    /// <summary>
    /// Gets the service type identifier.
    /// </summary>
    /// <value>Unique service type ID.</value>
    ServiceType Type { get; }

    /// <summary>
    /// Gets whether the service is currently running.
    /// </summary>
    /// <value>True if initialized and not shutdown; false otherwise.</value>
    bool IsRunning { get; }

    /// <summary>
    /// Gets the service priority for initialization order.
    /// </summary>
    /// <value>Priority value (higher = initialized earlier).</value>
    int Priority { get; }

    /// <summary>
    /// Gets dependencies required before initialization.
    /// </summary>
    /// <value>Array of service types that must initialize first.</value>
    ServiceType[] Dependencies { get; }

    /// <summary>
    /// Initializes the service.
    /// </summary>
    /// <returns>Task that completes when initialization finishes.</returns>
    Task InitializeAsync();

    /// <summary>
    /// Shuts down the service and releases resources.
    /// </summary>
    /// <returns>Task that completes when shutdown finishes.</returns>
    Task ShutdownAsync();

    /// <summary>
    /// Event fired when service status changes.
    /// </summary>
    event Action<ServiceStatus> OnStatusChanged;
}
```

**Usage Example**:
```csharp
public class NetworkService : IService, IInitializable, IUpdatable
{
    public ServiceType Type => ServiceType.Network;
    public bool IsRunning { get; private set; }
    public int Priority => 100; // High priority
    public ServiceType[] Dependencies => new[] { ServiceType.Configuration };

    public event Action<ServiceStatus> OnStatusChanged;

    public async Task InitializeAsync()
    {
        OnStatusChanged?.Invoke(ServiceStatus.Initializing);

        try
        {
            // Initialize network systems
            await ConnectToServerAsync();

            IsRunning = true;
            OnStatusChanged?.Invoke(ServiceStatus.Running);
        }
        catch (Exception ex)
        {
            IsRunning = false;
            OnStatusChanged?.Invoke(ServiceStatus.Failed);
            throw;
        }
    }

    public async Task ShutdownAsync()
    {
        OnStatusChanged?.Invoke(ServiceStatus.ShuttingDown);

        // Disconnect gracefully
        await DisconnectAsync();

        IsRunning = false;
        OnStatusChanged?.Invoke(ServiceStatus.Stopped);
    }

    private async Task ConnectToServerAsync()
    {
        // Network connection logic
        await Task.Delay(1000);
    }

    private async Task DisconnectAsync()
    {
        // Disconnect logic
        await Task.Delay(500);
    }
}
```

---

### IInitializable

Interface for components requiring initialization.

```csharp
/// <summary>
/// Represents a component that requires explicit initialization.
/// </summary>
/// <remarks>
/// Separates construction from initialization for dependency management.
/// Supports async initialization patterns.
/// </remarks>
public interface IInitializable
{
    /// <summary>
    /// Gets whether initialization has completed successfully.
    /// </summary>
    /// <value>True if initialized; false otherwise.</value>
    bool IsInitialized { get; }

    /// <summary>
    /// Performs synchronous initialization.
    /// </summary>
    /// <remarks>
    /// Use this for lightweight initialization without async operations.
    /// For async work, use InitializeAsync instead.
    /// </remarks>
    void Initialize();

    /// <summary>
    /// Performs asynchronous initialization.
    /// </summary>
    /// <returns>Task that completes when initialization finishes.</returns>
    /// <remarks>
    /// Preferred for loading resources, network operations, etc.
    /// </remarks>
    Task InitializeAsync();
}
```

**Usage Example**:
```csharp
public class GameMode : MonoBehaviour, IInitializable
{
    public bool IsInitialized { get; private set; }

    public void Initialize()
    {
        // Quick synchronous setup
        SetupGameRules();
        IsInitialized = true;
    }

    public async Task InitializeAsync()
    {
        // Load map data
        await LoadMapAsync();

        // Spawn initial objects
        await SpawnEntitiesAsync();

        // Initialize systems
        InitializeScoring();
        InitializeTimers();

        IsInitialized = true;
    }

    private void SetupGameRules()
    {
        // Configure rules
    }

    private async Task LoadMapAsync()
    {
        // Async map loading
        await Task.Delay(1000);
    }

    private async Task SpawnEntitiesAsync()
    {
        // Async entity spawning
        await Task.Delay(500);
    }

    private void InitializeScoring()
    {
        // Score system setup
    }

    private void InitializeTimers()
    {
        // Timer setup
    }
}
```

---

### IUpdatable

Interface for components requiring per-frame updates.

```csharp
/// <summary>
/// Represents a component that requires per-frame updates.
/// </summary>
/// <remarks>
/// Provides standardized update interface for systems outside Unity's MonoBehaviour.
/// Allows centralized update management and optimization.
/// </remarks>
public interface IUpdatable
{
    /// <summary>
    /// Gets whether updates are currently enabled.
    /// </summary>
    /// <value>True if Update should be called; false to skip.</value>
    bool UpdateEnabled { get; set; }

    /// <summary>
    /// Gets the update frequency in Hz.
    /// </summary>
    /// <value>Updates per second (0 = every frame).</value>
    float UpdateFrequency { get; }

    /// <summary>
    /// Updates the component.
    /// </summary>
    /// <param name="deltaTime">Time since last update in seconds.</param>
    void Update(float deltaTime);

    /// <summary>
    /// Fixed-timestep update for physics.
    /// </summary>
    /// <param name="fixedDeltaTime">Fixed time step in seconds.</param>
    void FixedUpdate(float fixedDeltaTime);

    /// <summary>
    /// Late update after all regular updates.
    /// </summary>
    /// <param name="deltaTime">Time since last update in seconds.</param>
    void LateUpdate(float deltaTime);
}
```

**Usage Example**:
```csharp
public class AISystem : IService, IUpdatable
{
    public bool UpdateEnabled { get; set; } = true;
    public float UpdateFrequency => 10f; // 10 Hz

    private List<IAIAgent> agents = new List<IAIAgent>();
    private float updateTimer = 0f;

    public void Update(float deltaTime)
    {
        if (!UpdateEnabled) return;

        updateTimer += deltaTime;
        float updateInterval = 1f / UpdateFrequency;

        if (updateTimer >= updateInterval)
        {
            // Update all AI agents
            foreach (var agent in agents)
            {
                if (agent.IsAIActive)
                {
                    agent.ProcessAI(updateTimer);
                }
            }

            updateTimer = 0f;
        }
    }

    public void FixedUpdate(float fixedDeltaTime)
    {
        // Physics-based AI updates
    }

    public void LateUpdate(float deltaTime)
    {
        // Post-update AI processing
    }

    public void RegisterAgent(IAIAgent agent)
    {
        agents.Add(agent);
    }

    public void UnregisterAgent(IAIAgent agent)
    {
        agents.Remove(agent);
    }
}
```

---

### IDisposable

Extended disposable interface for resource cleanup.

```csharp
/// <summary>
/// Represents an object that requires explicit resource cleanup.
/// </summary>
/// <remarks>
/// Extends System.IDisposable with additional cleanup capabilities.
/// Ensures proper resource management and memory leak prevention.
/// </remarks>
public interface IDisposable : System.IDisposable
{
    /// <summary>
    /// Gets whether this object has been disposed.
    /// </summary>
    /// <value>True if Dispose has been called; false otherwise.</value>
    bool IsDisposed { get; }

    /// <summary>
    /// Cleans up managed resources.
    /// </summary>
    /// <remarks>
    /// Called by Dispose(). Release managed objects here.
    /// </remarks>
    void DisposeManagedResources();

    /// <summary>
    /// Cleans up unmanaged resources.
    /// </summary>
    /// <remarks>
    /// Called by Dispose() and finalizer. Release unmanaged resources here.
    /// </remarks>
    void DisposeUnmanagedResources();
}
```

**Usage Example**:
```csharp
public class ResourceManager : IDisposable
{
    public bool IsDisposed { get; private set; }

    private List<Texture2D> loadedTextures = new List<Texture2D>();
    private IntPtr nativeBuffer; // Unmanaged resource

    public void Dispose()
    {
        if (IsDisposed) return;

        DisposeManagedResources();
        DisposeUnmanagedResources();

        IsDisposed = true;
        GC.SuppressFinalize(this);
    }

    public void DisposeManagedResources()
    {
        // Release managed resources
        foreach (var texture in loadedTextures)
        {
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
            }
        }
        loadedTextures.Clear();
    }

    public void DisposeUnmanagedResources()
    {
        // Release unmanaged resources
        if (nativeBuffer != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(nativeBuffer);
            nativeBuffer = IntPtr.Zero;
        }
    }

    ~ResourceManager()
    {
        Dispose();
    }
}
```

---

## Performance Interfaces

### IPerformanceMetricsProvider

Interface for components that provide performance metrics.

```csharp
/// <summary>
/// Represents a component that provides performance metrics for monitoring.
/// </summary>
/// <remarks>
/// Exposes performance data for profiling and optimization.
/// Used by performance monitoring and adaptive quality systems.
/// </remarks>
public interface IPerformanceMetricsProvider
{
    /// <summary>
    /// Gets the current frame time in milliseconds.
    /// </summary>
    /// <value>Time taken to render last frame.</value>
    float FrameTime { get; }

    /// <summary>
    /// Gets the current frames per second.
    /// </summary>
    /// <value>FPS calculated over recent frames.</value>
    float FPS { get; }

    /// <summary>
    /// Gets the CPU time for this component in milliseconds.
    /// </summary>
    /// <value>CPU time consumed per frame.</value>
    float CPUTime { get; }

    /// <summary>
    /// Gets the GPU time for this component in milliseconds.
    /// </summary>
    /// <value>GPU time consumed per frame.</value>
    float GPUTime { get; }

    /// <summary>
    /// Gets the memory usage in megabytes.
    /// </summary>
    /// <value>Total memory allocated.</value>
    float MemoryUsage { get; }

    /// <summary>
    /// Gets detailed performance statistics.
    /// </summary>
    /// <returns>Dictionary of metric names to values.</returns>
    Dictionary<string, float> GetDetailedMetrics();

    /// <summary>
    /// Resets all performance counters.
    /// </summary>
    void ResetMetrics();

    /// <summary>
    /// Event fired when performance threshold is exceeded.
    /// </summary>
    event Action<PerformanceWarning> OnPerformanceWarning;
}
```

**Usage Example**:
```csharp
public class RenderingSystem : IPerformanceMetricsProvider
{
    public float FrameTime { get; private set; }
    public float FPS { get; private set; }
    public float CPUTime { get; private set; }
    public float GPUTime { get; private set; }
    public float MemoryUsage { get; private set; }

    public event Action<PerformanceWarning> OnPerformanceWarning;

    private Queue<float> frameTimeHistory = new Queue<float>(60);
    private const float targetFrameTime = 16.67f; // 60 FPS

    public void Update()
    {
        // Measure frame time
        FrameTime = Time.deltaTime * 1000f;

        // Update history
        frameTimeHistory.Enqueue(FrameTime);
        if (frameTimeHistory.Count > 60)
            frameTimeHistory.Dequeue();

        // Calculate FPS
        FPS = 1000f / frameTimeHistory.Average();

        // Check performance threshold
        if (FrameTime > targetFrameTime * 1.5f)
        {
            OnPerformanceWarning?.Invoke(new PerformanceWarning
            {
                Type = WarningType.FrameTime,
                Message = $"Frame time exceeded target: {FrameTime:F2}ms",
                Severity = Severity.Medium
            });
        }

        // Update other metrics
        UpdateCPUMetrics();
        UpdateGPUMetrics();
        UpdateMemoryMetrics();
    }

    public Dictionary<string, float> GetDetailedMetrics()
    {
        return new Dictionary<string, float>
        {
            { "FrameTime", FrameTime },
            { "FPS", FPS },
            { "CPUTime", CPUTime },
            { "GPUTime", GPUTime },
            { "MemoryUsage", MemoryUsage },
            { "DrawCalls", GetDrawCallCount() },
            { "Triangles", GetTriangleCount() }
        };
    }

    public void ResetMetrics()
    {
        frameTimeHistory.Clear();
        CPUTime = 0f;
        GPUTime = 0f;
    }

    private void UpdateCPUMetrics()
    {
        // Profile CPU time
        CPUTime = Profiler.GetRuntimeMemorySizeLong("Scripts") / 1024f / 1024f;
    }

    private void UpdateGPUMetrics()
    {
        // Profile GPU time (platform-specific)
        GPUTime = 0f; // Implement GPU profiling
    }

    private void UpdateMemoryMetrics()
    {
        MemoryUsage = Profiler.GetTotalAllocatedMemoryLong() / 1024f / 1024f;
    }

    private float GetDrawCallCount()
    {
        return UnityStats.drawCalls;
    }

    private float GetTriangleCount()
    {
        return UnityStats.triangles;
    }
}
```

---

### IOptimizable

Interface for components that can adjust quality for performance.

```csharp
/// <summary>
/// Represents a component that can adjust its quality level for performance.
/// </summary>
/// <remarks>
/// Enables adaptive quality systems to optimize performance dynamically.
/// Critical for maintaining target framerate on varied hardware.
/// </remarks>
public interface IOptimizable
{
    /// <summary>
    /// Gets the current quality level.
    /// </summary>
    /// <value>Quality setting (0 = minimum, 1 = maximum).</value>
    float QualityLevel { get; }

    /// <summary>
    /// Gets whether optimization is currently enabled.
    /// </summary>
    /// <value>True if quality can be adjusted; false to lock quality.</value>
    bool OptimizationEnabled { get; set; }

    /// <summary>
    /// Gets the performance impact of this component.
    /// </summary>
    /// <value>Relative cost (higher = more expensive).</value>
    float PerformanceImpact { get; }

    /// <summary>
    /// Sets the quality level for this component.
    /// </summary>
    /// <param name="level">Quality level (0-1).</param>
    void SetQualityLevel(float level);

    /// <summary>
    /// Optimizes this component for target framerate.
    /// </summary>
    /// <param name="targetFPS">Target frames per second.</param>
    void OptimizeForFramerate(float targetFPS);

    /// <summary>
    /// Resets quality to default/maximum.
    /// </summary>
    void ResetQuality();

    /// <summary>
    /// Event fired when quality level changes.
    /// </summary>
    event Action<float> OnQualityChanged;
}
```

**Usage Example**:
```csharp
public class ParticleEffectSystem : MonoBehaviour, IOptimizable
{
    public float QualityLevel { get; private set; } = 1f;
    public bool OptimizationEnabled { get; set; } = true;
    public float PerformanceImpact => activeParticles.Count / 1000f;

    public event Action<float> OnQualityChanged;

    private List<ParticleSystem> activeParticles = new List<ParticleSystem>();
    private int maxParticles = 1000;

    public void SetQualityLevel(float level)
    {
        if (!OptimizationEnabled) return;

        QualityLevel = Mathf.Clamp01(level);
        ApplyQualitySettings();
        OnQualityChanged?.Invoke(QualityLevel);
    }

    public void OptimizeForFramerate(float targetFPS)
    {
        if (!OptimizationEnabled) return;

        float currentFPS = 1f / Time.deltaTime;

        if (currentFPS < targetFPS * 0.9f)
        {
            // Reduce quality
            SetQualityLevel(QualityLevel * 0.9f);
        }
        else if (currentFPS > targetFPS * 1.1f && QualityLevel < 1f)
        {
            // Increase quality
            SetQualityLevel(Mathf.Min(1f, QualityLevel * 1.05f));
        }
    }

    public void ResetQuality()
    {
        SetQualityLevel(1f);
    }

    private void ApplyQualitySettings()
    {
        // Adjust max particles based on quality
        maxParticles = (int)(1000 * QualityLevel);

        // Adjust particle system settings
        foreach (var ps in activeParticles)
        {
            var main = ps.main;
            main.maxParticles = (int)(main.maxParticles * QualityLevel);
        }

        // Cull excess particles if needed
        if (activeParticles.Count > maxParticles)
        {
            int toRemove = activeParticles.Count - maxParticles;
            for (int i = 0; i < toRemove; i++)
            {
                activeParticles[0].Stop();
                activeParticles.RemoveAt(0);
            }
        }
    }
}
```

---

## Event Interfaces

### IEvent

Base interface for all game events.

```csharp
/// <summary>
/// Represents a game event that can be dispatched through the event system.
/// </summary>
/// <remarks>
/// Base interface for type-safe event messaging.
/// Enables decoupled communication between systems.
/// </remarks>
public interface IEvent
{
    /// <summary>
    /// Gets the unique event type identifier.
    /// </summary>
    /// <value>Event type for routing and filtering.</value>
    EventType Type { get; }

    /// <summary>
    /// Gets the timestamp when the event was created.
    /// </summary>
    /// <value>UTC timestamp in milliseconds.</value>
    long Timestamp { get; }

    /// <summary>
    /// Gets the source that created this event.
    /// </summary>
    /// <value>Source identifier; null if system event.</value>
    object Source { get; }

    /// <summary>
    /// Gets whether this event has been handled.
    /// </summary>
    /// <value>True if handled; false if pending.</value>
    bool IsHandled { get; set; }

    /// <summary>
    /// Gets whether this event should propagate to other handlers.
    /// </summary>
    /// <value>True to continue propagation; false to stop.</value>
    bool ShouldPropagate { get; set; }
}
```

**Usage Example**:
```csharp
public class EntityDestroyedEvent : IEvent
{
    public EventType Type => EventType.EntityDestroyed;
    public long Timestamp { get; private set; }
    public object Source { get; private set; }
    public bool IsHandled { get; set; }
    public bool ShouldPropagate { get; set; } = true;

    public IEntity DestroyedEntity { get; private set; }
    public IEntity Destroyer { get; private set; }
    public DestroyReason Reason { get; private set; }

    public EntityDestroyedEvent(IEntity destroyed, IEntity destroyer, DestroyReason reason)
    {
        DestroyedEntity = destroyed;
        Destroyer = destroyer;
        Reason = reason;
        Source = destroyed;
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }
}
```

---

### IEventHandler<T>

Generic interface for handling specific event types.

```csharp
/// <summary>
/// Represents a handler for a specific event type.
/// </summary>
/// <typeparam name="T">Event type to handle.</typeparam>
/// <remarks>
/// Provides type-safe event handling with priority support.
/// Handlers are invoked in priority order (higher first).
/// </remarks>
public interface IEventHandler<T> where T : IEvent
{
    /// <summary>
    /// Gets the handler priority for execution order.
    /// </summary>
    /// <value>Priority value (higher = earlier execution).</value>
    int Priority { get; }

    /// <summary>
    /// Handles the specified event.
    /// </summary>
    /// <param name="evt">Event to handle.</param>
    void HandleEvent(T evt);

    /// <summary>
    /// Determines if this handler should process the event.
    /// </summary>
    /// <param name="evt">Event to check.</param>
    /// <returns>True if handler should process; false to skip.</returns>
    bool ShouldHandle(T evt);
}
```

**Usage Example**:
```csharp
public class ScoreManager : MonoBehaviour, IEventHandler<EntityDestroyedEvent>
{
    public int Priority => 100;

    private void OnEnable()
    {
        EventBus.Subscribe<EntityDestroyedEvent>(this);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe<EntityDestroyedEvent>(this);
    }

    public void HandleEvent(EntityDestroyedEvent evt)
    {
        if (!ShouldHandle(evt)) return;

        // Award points based on what was destroyed
        int points = CalculatePoints(evt.DestroyedEntity, evt.Reason);

        if (evt.Destroyer is IEntity destroyer)
        {
            AwardPoints(destroyer, points);
        }
    }

    public bool ShouldHandle(EntityDestroyedEvent evt)
    {
        // Only handle player-caused destructions
        return evt.Destroyer != null && evt.Reason == DestroyReason.Damaged;
    }

    private int CalculatePoints(IEntity entity, DestroyReason reason)
    {
        int basePoints = entity.Type switch
        {
            EntityType.Asteroid => 10,
            EntityType.Ship => 100,
            EntityType.Boss => 1000,
            _ => 0
        };

        return basePoints;
    }

    private void AwardPoints(IEntity entity, int points)
    {
        // Add points to player score
        Debug.Log($"Awarded {points} points");
    }
}
```

---

### IEventBus

Interface for centralized event distribution.

```csharp
/// <summary>
/// Represents a centralized event distribution system.
/// </summary>
/// <remarks>
/// Provides publish-subscribe pattern for decoupled communication.
/// Supports event filtering, priorities, and async dispatch.
/// </remarks>
public interface IEventBus
{
    /// <summary>
    /// Gets the total number of registered handlers.
    /// </summary>
    /// <value>Count of all event handlers.</value>
    int HandlerCount { get; }

    /// <summary>
    /// Publishes an event immediately to all handlers.
    /// </summary>
    /// <typeparam name="T">Event type.</typeparam>
    /// <param name="evt">Event to publish.</param>
    void Publish<T>(T evt) where T : IEvent;

    /// <summary>
    /// Queues an event for next frame dispatch.
    /// </summary>
    /// <typeparam name="T">Event type.</typeparam>
    /// <param name="evt">Event to queue.</param>
    void QueueEvent<T>(T evt) where T : IEvent;

    /// <summary>
    /// Subscribes a handler to a specific event type.
    /// </summary>
    /// <typeparam name="T">Event type to listen for.</typeparam>
    /// <param name="handler">Handler to register.</param>
    void Subscribe<T>(IEventHandler<T> handler) where T : IEvent;

    /// <summary>
    /// Unsubscribes a handler from a specific event type.
    /// </summary>
    /// <typeparam name="T">Event type to stop listening to.</typeparam>
    /// <param name="handler">Handler to unregister.</param>
    void Unsubscribe<T>(IEventHandler<T> handler) where T : IEvent;

    /// <summary>
    /// Processes all queued events.
    /// </summary>
    void ProcessQueue();

    /// <summary>
    /// Clears all queued events.
    /// </summary>
    void ClearQueue();

    /// <summary>
    /// Removes all event handlers.
    /// </summary>
    void ClearAllHandlers();
}
```

**Usage Example**:
```csharp
public class EventBusService : IEventBus, IService
{
    public int HandlerCount { get; private set; }

    private Dictionary<Type, List<object>> handlers = new Dictionary<Type, List<object>>();
    private Queue<IEvent> eventQueue = new Queue<IEvent>();

    public void Publish<T>(T evt) where T : IEvent
    {
        Type eventType = typeof(T);

        if (!handlers.ContainsKey(eventType)) return;

        var handlerList = handlers[eventType]
            .Cast<IEventHandler<T>>()
            .OrderByDescending(h => h.Priority)
            .ToList();

        foreach (var handler in handlerList)
        {
            if (evt.IsHandled && !evt.ShouldPropagate) break;

            if (handler.ShouldHandle(evt))
            {
                handler.HandleEvent(evt);
            }
        }
    }

    public void QueueEvent<T>(T evt) where T : IEvent
    {
        eventQueue.Enqueue(evt);
    }

    public void Subscribe<T>(IEventHandler<T> handler) where T : IEvent
    {
        Type eventType = typeof(T);

        if (!handlers.ContainsKey(eventType))
        {
            handlers[eventType] = new List<object>();
        }

        handlers[eventType].Add(handler);
        HandlerCount++;
    }

    public void Unsubscribe<T>(IEventHandler<T> handler) where T : IEvent
    {
        Type eventType = typeof(T);

        if (handlers.ContainsKey(eventType))
        {
            handlers[eventType].Remove(handler);
            HandlerCount--;
        }
    }

    public void ProcessQueue()
    {
        while (eventQueue.Count > 0)
        {
            var evt = eventQueue.Dequeue();
            PublishDynamic(evt);
        }
    }

    public void ClearQueue()
    {
        eventQueue.Clear();
    }

    public void ClearAllHandlers()
    {
        handlers.Clear();
        HandlerCount = 0;
    }

    private void PublishDynamic(IEvent evt)
    {
        Type eventType = evt.GetType();
        MethodInfo publishMethod = typeof(EventBusService)
            .GetMethod(nameof(Publish))
            .MakeGenericMethod(eventType);
        publishMethod.Invoke(this, new object[] { evt });
    }
}
```

---

## Interface Dependency Graph

```
Core Hierarchy:
IEntity
├── IDamageable
├── IPoolable
└── INetworkSyncable

Physics Hierarchy:
IPhysicsObject
├── ICollidable
└── IPortalTraversable

AI Hierarchy:
IAIAgent
├── IBehaviorTree
├── INavigable
└── ITargetable

Network Hierarchy:
INetworkSyncable
├── INetworkMessage
├── ISerializable
└── IPredictable

Input Hierarchy:
IInputHandler
├── IGestureRecognizer
└── IControllable

Service Hierarchy:
IService
├── IInitializable
├── IUpdatable
└── IDisposable

Performance Hierarchy:
IPerformanceMetricsProvider
└── IOptimizable

Event Hierarchy:
IEvent
├── IEventHandler<T>
└── IEventBus
```

---

## Implementation Guidelines

### 1. Interface Segregation Principle

**DO**: Create small, focused interfaces
```csharp
public interface IMovable
{
    void Move(Vector3 direction);
}

public interface IRotatable
{
    void Rotate(Vector3 axis, float angle);
}

public class Ship : IMovable, IRotatable { }
```

**DON'T**: Create monolithic interfaces
```csharp
// ❌ Too many responsibilities
public interface IGameObject
{
    void Move();
    void Rotate();
    void Attack();
    void Defend();
    void Heal();
    // ... 20 more methods
}
```

### 2. Dependency Inversion

**DO**: Depend on abstractions
```csharp
public class CombatSystem
{
    private readonly IEventBus eventBus;
    private readonly IWeaponFactory weaponFactory;

    public CombatSystem(IEventBus eventBus, IWeaponFactory weaponFactory)
    {
        this.eventBus = eventBus;
        this.weaponFactory = weaponFactory;
    }
}
```

**DON'T**: Depend on concrete types
```csharp
// ❌ Tightly coupled
public class CombatSystem
{
    private EventBusService eventBus = new EventBusService();
    private WeaponFactory weaponFactory = new WeaponFactory();
}
```

### 3. Performance Optimization

**Cache interface references**:
```csharp
private IDamageable cachedDamageable;

void Start()
{
    cachedDamageable = GetComponent<IDamageable>();
}

void OnCollision(Collision collision)
{
    // ✅ Use cached reference
    cachedDamageable?.TakeDamage(10f, null, DamageType.Kinetic);
}
```

**Avoid repeated GetComponent calls**:
```csharp
// ❌ Expensive per-frame lookup
void Update()
{
    var damageable = GetComponent<IDamageable>();
    if (damageable != null) { }
}
```

### 4. Event-Driven Architecture

**Prefer events over polling**:
```csharp
public class HealthBar : MonoBehaviour
{
    private IDamageable target;

    void Start()
    {
        target = GetComponentInParent<IDamageable>();
        target.OnDamaged += UpdateHealthBar;
    }

    void UpdateHealthBar(DamageEventArgs args)
    {
        // Update UI immediately when damage occurs
        healthSlider.value = target.CurrentHealth / target.MaxHealth;
    }
}
```

### 5. Mobile-Specific Considerations

**Optimize for mobile devices**:
```csharp
public class MobileOptimizedEntity : IEntity, IOptimizable
{
    private const int MOBILE_UPDATE_FREQUENCY = 30; // 30 Hz on mobile

    public void Update(float deltaTime)
    {
        if (Application.isMobilePlatform)
        {
            // Reduce update frequency
            if (Time.frameCount % 2 != 0) return;
        }

        // Normal update logic
    }
}
```

### 6. Testing Considerations

**Interfaces enable easy mocking**:
```csharp
public class MockDamageable : IDamageable
{
    public float CurrentHealth { get; set; } = 100f;
    public float MaxHealth => 100f;
    public bool IsAlive => CurrentHealth > 0;
    public float Armor => 0f;

    public event Action<DamageEventArgs> OnDamaged;
    public event Action<DeathEventArgs> OnDeath;

    public float TakeDamage(float amount, IEntity source, DamageType damageType)
    {
        CurrentHealth -= amount;
        OnDamaged?.Invoke(new DamageEventArgs(amount, source, damageType));
        return amount;
    }

    public float Heal(float amount) => 0f;
    public void Kill(IEntity source = null) => CurrentHealth = 0;
}

[Test]
public void TestCombatSystem()
{
    var mockTarget = new MockDamageable();
    var combatSystem = new CombatSystem();

    combatSystem.ApplyDamage(mockTarget, 50f);

    Assert.AreEqual(50f, mockTarget.CurrentHealth);
}
```

---

## Summary

These interface specifications provide:

1. **Type Safety**: Strong typing prevents runtime errors
2. **Modularity**: Small, focused interfaces enable composition
3. **Testability**: Easy mocking for unit tests
4. **Performance**: Optimized for mobile and networked gameplay
5. **Maintainability**: Clear contracts between systems
6. **Scalability**: Easy to extend without breaking existing code

All interfaces align with SOLID principles and Unity best practices for high-performance mobile game development.

---

**Document Status**: Complete
**Review Status**: Pending
**Next Steps**: Implementation phase with Test-Driven Development
