# Core Mechanics Specification
## Hive Asteroids Royale 3D

### Document Information
- **Version**: 1.0.0
- **Date**: 2025-09-27
- **Author**: SPARC Mechanics Team
- **Status**: Initial Specification

## 1. Physics System Specification

### 1.1 Movement Physics

#### 1.1.1 Newtonian Motion Model
```csharp
public class SpaceshipPhysics : MonoBehaviour
{
    [Header("Physics Properties")]
    public float mass = 1000f;              // Ship mass in kg
    public float dragCoefficient = 0.1f;    // Space drag simulation
    public float maxVelocity = 50f;         // Maximum velocity in m/s
    public float maxAngularVelocity = 180f; // Maximum rotation speed in deg/s

    [Header("Thrust Properties")]
    public float primaryThrust = 5000f;     // Forward thrust force in N
    public float maneuveringThrust = 2000f; // Side thrust force in N
    public float reverseThrust = 3000f;     // Reverse thrust force in N

    private Rigidbody rb;
    private Vector3 velocity;
    private Vector3 angularVelocity;

    public void ApplyThrust(Vector3 thrustDirection, float thrustMagnitude)
    {
        Vector3 force = transform.TransformDirection(thrustDirection) * thrustMagnitude;

        // Apply force with mass consideration
        Vector3 acceleration = force / mass;
        velocity += acceleration * Time.fixedDeltaTime;

        // Apply velocity limiting
        if (velocity.magnitude > maxVelocity)
        {
            velocity = velocity.normalized * maxVelocity;
        }

        // Apply drag
        velocity *= (1f - dragCoefficient * Time.fixedDeltaTime);

        rb.velocity = velocity;
    }

    public void ApplyTorque(Vector3 torqueDirection, float torqueMagnitude)
    {
        Vector3 torque = transform.TransformDirection(torqueDirection) * torqueMagnitude;

        angularVelocity += torque * Time.fixedDeltaTime;

        // Limit angular velocity
        if (angularVelocity.magnitude > maxAngularVelocity)
        {
            angularVelocity = angularVelocity.normalized * maxAngularVelocity;
        }

        // Apply angular drag
        angularVelocity *= (1f - dragCoefficient * Time.fixedDeltaTime);

        rb.angularVelocity = angularVelocity * Mathf.Deg2Rad;
    }
}
```

#### 1.1.2 Collision Detection and Response
```csharp
public enum CollisionType
{
    Asteroid,
    Player,
    Projectile,
    PowerUp,
    Boundary
}

public class CollisionHandler : MonoBehaviour
{
    [Header("Collision Settings")]
    public LayerMask collisionLayers;
    public float minCollisionVelocity = 1f;
    public float damageMultiplier = 1f;

    private void OnCollisionEnter(Collision collision)
    {
        CollisionType type = GetCollisionType(collision.gameObject);
        Vector3 relativeVelocity = collision.relativeVelocity;
        float impactForce = relativeVelocity.magnitude;

        switch (type)
        {
            case CollisionType.Asteroid:
                HandleAsteroidCollision(collision, impactForce);
                break;
            case CollisionType.Player:
                HandlePlayerCollision(collision, impactForce);
                break;
            case CollisionType.Projectile:
                HandleProjectileCollision(collision);
                break;
            case CollisionType.PowerUp:
                HandlePowerUpCollection(collision);
                break;
            case CollisionType.Boundary:
                HandleBoundaryCollision(collision);
                break;
        }
    }

    private void HandleAsteroidCollision(Collision collision, float impactForce)
    {
        if (impactForce > minCollisionVelocity)
        {
            float damage = CalculateCollisionDamage(impactForce);
            ApplyDamage(damage);

            // Apply impact effects
            ApplyImpactForce(collision.impulse);
            TriggerCollisionEffects(collision.contacts[0].point);

            // Check if asteroid should break apart
            AsteroidController asteroid = collision.gameObject.GetComponent<AsteroidController>();
            if (asteroid != null)
            {
                asteroid.OnImpact(impactForce, collision.contacts[0].point);
            }
        }
    }

    private float CalculateCollisionDamage(float impactForce)
    {
        // Damage scales quadratically with impact force
        return Mathf.Pow(impactForce / 10f, 2f) * damageMultiplier;
    }
}
```

### 1.2 Asteroid System

#### 1.2.1 Procedural Asteroid Generation
```csharp
public class AsteroidGenerator : MonoBehaviour
{
    [System.Serializable]
    public class AsteroidTemplate
    {
        public string name;
        public Vector3 sizeRange;           // Min and max size
        public FloatRange massRange;        // Mass variation
        public int vertexCount;             // Mesh complexity
        public Material[] materials;        // Visual variations
        public float destructionThreshold;  // Force required to break
        public GameObject[] fragments;      // Smaller pieces when destroyed
    }

    [Header("Generation Settings")]
    public AsteroidTemplate[] asteroidTemplates;
    public int initialAsteroidCount = 100;
    public float spawnRadius = 1000f;
    public AnimationCurve sizeDistribution;
    public NoiseSettings shapeNoise;

    public GameObject GenerateAsteroid(Vector3 position, AsteroidTemplate template)
    {
        GameObject asteroid = new GameObject($"Asteroid_{template.name}");
        asteroid.transform.position = position;

        // Generate mesh
        Mesh mesh = GenerateAsteroidMesh(template);
        MeshFilter meshFilter = asteroid.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = asteroid.AddComponent<MeshRenderer>();

        meshFilter.mesh = mesh;
        meshRenderer.material = template.materials[Random.Range(0, template.materials.Length)];

        // Add physics components
        Rigidbody rb = asteroid.AddComponent<Rigidbody>();
        rb.mass = Random.Range(template.massRange.min, template.massRange.max);

        MeshCollider collider = asteroid.AddComponent<MeshCollider>();
        collider.convex = true;
        collider.mesh = mesh;

        // Add asteroid controller
        AsteroidController controller = asteroid.AddComponent<AsteroidController>();
        controller.Initialize(template);

        return asteroid;
    }

    private Mesh GenerateAsteroidMesh(AsteroidTemplate template)
    {
        Mesh mesh = new Mesh();

        // Generate icosphere base
        Vector3[] vertices = GenerateIcosphereVertices(template.vertexCount);

        // Apply noise for irregular shape
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertex = vertices[i];
            float noise = Mathf.PerlinNoise(
                vertex.x * shapeNoise.frequency,
                vertex.y * shapeNoise.frequency
            ) * shapeNoise.amplitude;

            vertices[i] = vertex.normalized * (template.sizeRange.y + noise);
        }

        mesh.vertices = vertices;
        mesh.triangles = GenerateIcosphereTriangles(template.vertexCount);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }
}
```

#### 1.2.2 Asteroid Destruction System
```csharp
public class AsteroidController : MonoBehaviour
{
    [Header("Destruction Settings")]
    public float destructionThreshold = 100f;
    public GameObject[] fragmentPrefabs;
    public int minFragments = 2;
    public int maxFragments = 6;
    public float fragmentSpeedMultiplier = 2f;

    private float currentHealth;
    private bool isDestroyed = false;

    private void Start()
    {
        currentHealth = destructionThreshold;
    }

    public void OnImpact(float impactForce, Vector3 impactPoint)
    {
        currentHealth -= impactForce;

        if (currentHealth <= 0 && !isDestroyed)
        {
            DestroyAsteroid(impactPoint);
        }
        else
        {
            // Apply visual damage effects
            ApplyDamageEffects(impactForce, impactPoint);
        }
    }

    private void DestroyAsteroid(Vector3 impactPoint)
    {
        isDestroyed = true;

        // Create fragments
        int fragmentCount = Random.Range(minFragments, maxFragments + 1);
        for (int i = 0; i < fragmentCount; i++)
        {
            CreateFragment(impactPoint);
        }

        // Trigger destruction effects
        TriggerDestructionEffects(impactPoint);

        // Destroy original asteroid
        Destroy(gameObject);
    }

    private void CreateFragment(Vector3 impactPoint)
    {
        if (fragmentPrefabs.Length == 0) return;

        GameObject fragmentPrefab = fragmentPrefabs[Random.Range(0, fragmentPrefabs.Length)];
        Vector3 fragmentPosition = transform.position + Random.insideUnitSphere * transform.localScale.x;
        Quaternion fragmentRotation = Random.rotation;

        GameObject fragment = Instantiate(fragmentPrefab, fragmentPosition, fragmentRotation);

        // Apply random velocity to fragment
        Rigidbody fragmentRb = fragment.GetComponent<Rigidbody>();
        if (fragmentRb != null)
        {
            Vector3 direction = (fragmentPosition - impactPoint).normalized;
            float speed = Random.Range(5f, 15f) * fragmentSpeedMultiplier;
            fragmentRb.velocity = direction * speed;
            fragmentRb.angularVelocity = Random.insideUnitSphere * 10f;
        }
    }
}
```

## 2. Combat System Specification

### 2.1 Weapon System Architecture

#### 2.1.1 Base Weapon System
```csharp
public abstract class WeaponBase : MonoBehaviour
{
    [Header("Weapon Properties")]
    public string weaponName;
    public WeaponType weaponType;
    public float damage;
    public float fireRate;              // Rounds per minute
    public float range;
    public int maxAmmo;
    public float reloadTime;
    public float energyCost;

    [Header("Projectile Settings")]
    public GameObject projectilePrefab;
    public Transform[] firePoints;
    public float projectileSpeed;
    public float projectileLifetime;

    protected int currentAmmo;
    protected float lastFireTime;
    protected bool isReloading;
    protected PlayerController owner;

    public virtual void Initialize(PlayerController playerController)
    {
        owner = playerController;
        currentAmmo = maxAmmo;
        isReloading = false;
    }

    public virtual bool CanFire()
    {
        return !isReloading &&
               currentAmmo > 0 &&
               Time.time - lastFireTime >= 60f / fireRate &&
               owner.HasEnergy(energyCost);
    }

    public virtual void Fire(Vector3 targetDirection)
    {
        if (!CanFire()) return;

        // Consume ammo and energy
        currentAmmo--;
        owner.ConsumeEnergy(energyCost);
        lastFireTime = Time.time;

        // Fire projectiles
        foreach (Transform firePoint in firePoints)
        {
            CreateProjectile(firePoint.position, targetDirection);
        }

        // Trigger effects
        TriggerFireEffects();

        // Check for reload
        if (currentAmmo <= 0)
        {
            StartReload();
        }
    }

    protected virtual GameObject CreateProjectile(Vector3 position, Vector3 direction)
    {
        GameObject projectile = Instantiate(projectilePrefab, position, Quaternion.LookRotation(direction));

        ProjectileController controller = projectile.GetComponent<ProjectileController>();
        if (controller != null)
        {
            controller.Initialize(this, owner, direction * projectileSpeed, damage);
        }

        return projectile;
    }

    public virtual void StartReload()
    {
        if (!isReloading)
        {
            isReloading = true;
            StartCoroutine(ReloadCoroutine());
        }
    }

    private IEnumerator ReloadCoroutine()
    {
        yield return new WaitForSeconds(reloadTime);
        currentAmmo = maxAmmo;
        isReloading = false;
        OnReloadComplete();
    }

    protected virtual void OnReloadComplete()
    {
        // Override in derived classes for specific reload behavior
    }

    protected virtual void TriggerFireEffects()
    {
        // Muzzle flash, sound, screen shake, etc.
    }
}
```

#### 2.1.2 Specific Weapon Implementations
```csharp
public class PulseCannon : WeaponBase
{
    [Header("Pulse Cannon Settings")]
    public float chargeTime = 0.5f;
    public float maxChargeMultiplier = 3f;
    public AnimationCurve chargeCurve;

    private float currentCharge = 0f;
    private bool isCharging = false;

    public override bool CanFire()
    {
        return base.CanFire() && !isCharging;
    }

    public void StartCharging()
    {
        if (CanFire())
        {
            isCharging = true;
            currentCharge = 0f;
        }
    }

    public void UpdateCharge()
    {
        if (isCharging)
        {
            currentCharge = Mathf.Min(currentCharge + Time.deltaTime, chargeTime);
        }
    }

    public void ReleaseFire(Vector3 targetDirection)
    {
        if (isCharging)
        {
            float chargeRatio = currentCharge / chargeTime;
            float damageMultiplier = chargeCurve.Evaluate(chargeRatio) * maxChargeMultiplier;

            FireChargedShot(targetDirection, damageMultiplier);

            isCharging = false;
            currentCharge = 0f;
        }
    }

    private void FireChargedShot(Vector3 direction, float damageMultiplier)
    {
        // Increase energy cost based on charge
        float adjustedEnergyCost = energyCost * damageMultiplier;
        if (!owner.HasEnergy(adjustedEnergyCost)) return;

        owner.ConsumeEnergy(adjustedEnergyCost);
        currentAmmo--;
        lastFireTime = Time.time;

        // Create charged projectile
        GameObject projectile = CreateProjectile(firePoints[0].position, direction);
        ProjectileController controller = projectile.GetComponent<ProjectileController>();
        if (controller != null)
        {
            controller.SetDamage(damage * damageMultiplier);
            controller.SetSpeed(projectileSpeed * (1f + chargeRatio * 0.5f));
            controller.SetScale(1f + chargeRatio);
        }

        TriggerChargedFireEffects(damageMultiplier);
    }

    private void TriggerChargedFireEffects(float chargeLevel)
    {
        // Enhanced effects based on charge level
    }
}

public class HomingMissile : WeaponBase
{
    [Header("Homing Settings")]
    public float lockOnRange = 200f;
    public float lockOnTime = 2f;
    public float trackingStrength = 5f;
    public LayerMask targetLayers;

    private Transform currentTarget;
    private float lockProgress = 0f;

    public Transform GetBestTarget()
    {
        Collider[] potentialTargets = Physics.OverlapSphere(
            transform.position,
            lockOnRange,
            targetLayers
        );

        Transform bestTarget = null;
        float bestScore = float.MaxValue;

        foreach (Collider target in potentialTargets)
        {
            if (target.transform == owner.transform) continue;

            float distance = Vector3.Distance(transform.position, target.transform.position);
            Vector3 direction = (target.transform.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, direction);

            // Score based on distance and angle
            float score = distance + angle * 2f;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = target.transform;
            }
        }

        return bestTarget;
    }

    public void UpdateTargeting()
    {
        if (currentTarget == null)
        {
            currentTarget = GetBestTarget();
            lockProgress = 0f;
        }
        else
        {
            float distance = Vector3.Distance(transform.position, currentTarget.position);
            if (distance > lockOnRange)
            {
                currentTarget = null;
                lockProgress = 0f;
            }
            else
            {
                lockProgress = Mathf.Min(lockProgress + Time.deltaTime, lockOnTime);
            }
        }
    }

    public bool IsTargetLocked()
    {
        return currentTarget != null && lockProgress >= lockOnTime;
    }

    protected override GameObject CreateProjectile(Vector3 position, Vector3 direction)
    {
        GameObject missile = base.CreateProjectile(position, direction);

        HomingProjectile homingController = missile.GetComponent<HomingProjectile>();
        if (homingController != null && IsTargetLocked())
        {
            homingController.SetTarget(currentTarget);
            homingController.SetTrackingStrength(trackingStrength);
        }

        return missile;
    }
}
```

### 2.2 Projectile System

#### 2.2.1 Base Projectile Controller
```csharp
public class ProjectileController : MonoBehaviour
{
    [Header("Projectile Properties")]
    public float damage = 25f;
    public float speed = 100f;
    public float lifetime = 5f;
    public float explosionRadius = 0f;
    public LayerMask hitLayers;

    [Header("Visual Effects")]
    public GameObject hitEffectPrefab;
    public GameObject explosionEffectPrefab;
    public TrailRenderer trailRenderer;

    protected WeaponBase sourceWeapon;
    protected PlayerController owner;
    protected Vector3 velocity;
    protected float spawnTime;

    public virtual void Initialize(WeaponBase weapon, PlayerController playerOwner, Vector3 initialVelocity, float projectileDamage)
    {
        sourceWeapon = weapon;
        owner = playerOwner;
        velocity = initialVelocity;
        damage = projectileDamage;
        spawnTime = Time.time;
    }

    protected virtual void Update()
    {
        // Move projectile
        transform.position += velocity * Time.deltaTime;

        // Check lifetime
        if (Time.time - spawnTime > lifetime)
        {
            DestroyProjectile();
        }

        // Check for collisions
        CheckCollisions();
    }

    protected virtual void CheckCollisions()
    {
        RaycastHit hit;
        Vector3 rayDirection = velocity.normalized;
        float rayDistance = velocity.magnitude * Time.deltaTime;

        if (Physics.Raycast(transform.position, rayDirection, out hit, rayDistance, hitLayers))
        {
            OnHit(hit);
        }
    }

    protected virtual void OnHit(RaycastHit hit)
    {
        // Apply damage
        IDamageable damageable = hit.collider.GetComponent<IDamageable>();
        if (damageable != null)
        {
            DamageInfo damageInfo = new DamageInfo
            {
                damage = damage,
                source = owner,
                hitPoint = hit.point,
                hitDirection = velocity.normalized,
                weaponType = sourceWeapon.weaponType
            };

            damageable.TakeDamage(damageInfo);
        }

        // Handle explosion
        if (explosionRadius > 0f)
        {
            CreateExplosion(hit.point);
        }

        // Trigger hit effects
        TriggerHitEffects(hit.point, hit.normal);

        // Destroy projectile
        DestroyProjectile();
    }

    protected virtual void CreateExplosion(Vector3 explosionCenter)
    {
        Collider[] affectedObjects = Physics.OverlapSphere(explosionCenter, explosionRadius, hitLayers);

        foreach (Collider obj in affectedObjects)
        {
            IDamageable damageable = obj.GetComponent<IDamageable>();
            if (damageable != null)
            {
                float distance = Vector3.Distance(explosionCenter, obj.transform.position);
                float damageRatio = 1f - (distance / explosionRadius);
                float explosionDamage = damage * damageRatio;

                DamageInfo damageInfo = new DamageInfo
                {
                    damage = explosionDamage,
                    source = owner,
                    hitPoint = obj.ClosestPoint(explosionCenter),
                    hitDirection = (obj.transform.position - explosionCenter).normalized,
                    weaponType = sourceWeapon.weaponType
                };

                damageable.TakeDamage(damageInfo);
            }

            // Apply explosion force
            Rigidbody rb = obj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddExplosionForce(damage * 10f, explosionCenter, explosionRadius);
            }
        }

        // Create explosion effect
        if (explosionEffectPrefab != null)
        {
            Instantiate(explosionEffectPrefab, explosionCenter, Quaternion.identity);
        }
    }

    public void SetDamage(float newDamage) { damage = newDamage; }
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
        velocity = velocity.normalized * speed;
    }
    public void SetScale(float scale) { transform.localScale = Vector3.one * scale; }

    protected virtual void TriggerHitEffects(Vector3 hitPoint, Vector3 hitNormal)
    {
        if (hitEffectPrefab != null)
        {
            GameObject effect = Instantiate(hitEffectPrefab, hitPoint, Quaternion.LookRotation(hitNormal));
            Destroy(effect, 2f);
        }
    }

    protected virtual void DestroyProjectile()
    {
        Destroy(gameObject);
    }
}
```

#### 2.2.2 Specialized Projectile Types
```csharp
public class HomingProjectile : ProjectileController
{
    [Header("Homing Settings")]
    public float trackingStrength = 5f;
    public float maxTurnRate = 90f; // degrees per second

    private Transform target;
    private bool hasTarget = false;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        hasTarget = (target != null);
    }

    public void SetTrackingStrength(float strength)
    {
        trackingStrength = strength;
    }

    protected override void Update()
    {
        if (hasTarget && target != null)
        {
            UpdateHoming();
        }

        base.Update();
    }

    private void UpdateHoming()
    {
        Vector3 directionToTarget = (target.position - transform.position).normalized;
        Vector3 currentDirection = velocity.normalized;

        // Calculate desired turn direction
        Vector3 desiredDirection = Vector3.Slerp(
            currentDirection,
            directionToTarget,
            trackingStrength * Time.deltaTime
        );

        // Apply turn rate limitation
        float maxTurnAngle = maxTurnRate * Time.deltaTime;
        float currentTurnAngle = Vector3.Angle(currentDirection, desiredDirection);

        if (currentTurnAngle > maxTurnAngle)
        {
            desiredDirection = Vector3.Slerp(currentDirection, desiredDirection, maxTurnAngle / currentTurnAngle);
        }

        // Update velocity
        velocity = desiredDirection * speed;

        // Update visual direction
        transform.forward = desiredDirection;
    }
}

public class PlasmaBolt : ProjectileController
{
    [Header("Plasma Settings")]
    public float energyDrain = 5f;
    public float shieldPenetration = 0.5f;

    protected override void OnHit(RaycastHit hit)
    {
        // Special handling for plasma damage
        IDamageable damageable = hit.collider.GetComponent<IDamageable>();
        if (damageable != null)
        {
            DamageInfo damageInfo = new DamageInfo
            {
                damage = damage,
                source = owner,
                hitPoint = hit.point,
                hitDirection = velocity.normalized,
                weaponType = sourceWeapon.weaponType,
                shieldPenetration = shieldPenetration
            };

            damageable.TakeDamage(damageInfo);
        }

        // Drain energy from target
        EnergySystem energySystem = hit.collider.GetComponent<EnergySystem>();
        if (energySystem != null)
        {
            energySystem.DrainEnergy(energyDrain);
        }

        base.OnHit(hit);
    }
}
```

## 3. Damage and Health System

### 3.1 Health Management
```csharp
public interface IDamageable
{
    void TakeDamage(DamageInfo damageInfo);
    void Heal(float amount);
    float GetCurrentHealth();
    float GetMaxHealth();
    bool IsAlive();
}

[System.Serializable]
public struct DamageInfo
{
    public float damage;
    public PlayerController source;
    public Vector3 hitPoint;
    public Vector3 hitDirection;
    public WeaponType weaponType;
    public float shieldPenetration;
    public bool ignoreArmor;
}

public class HealthSystem : MonoBehaviour, IDamageable
{
    [Header("Health Settings")]
    public float maxHealth = 100f;
    public float maxShields = 50f;
    public float armor = 0f;
    public float shieldRegenRate = 10f;
    public float shieldRegenDelay = 3f;

    private float currentHealth;
    private float currentShields;
    private float lastDamageTime;
    private bool isDead = false;

    public UnityEvent<DamageInfo> OnDamageTaken;
    public UnityEvent<float> OnHealed;
    public UnityEvent OnDeath;
    public UnityEvent OnShieldBreak;
    public UnityEvent OnShieldRestore;

    private void Start()
    {
        currentHealth = maxHealth;
        currentShields = maxShields;
    }

    private void Update()
    {
        UpdateShieldRegeneration();
    }

    public void TakeDamage(DamageInfo damageInfo)
    {
        if (isDead) return;

        float incomingDamage = damageInfo.damage;
        lastDamageTime = Time.time;

        // Apply armor reduction (unless ignored)
        if (!damageInfo.ignoreArmor)
        {
            float armorReduction = armor / (armor + 100f);
            incomingDamage *= (1f - armorReduction);
        }

        // Handle shield damage
        if (currentShields > 0)
        {
            float shieldDamage = incomingDamage * (1f - damageInfo.shieldPenetration);
            float penetratingDamage = incomingDamage * damageInfo.shieldPenetration;

            // Apply damage to shields
            float shieldDamageTaken = Mathf.Min(currentShields, shieldDamage);
            currentShields -= shieldDamageTaken;

            // Apply remaining damage to health
            if (currentShields <= 0)
            {
                float excessDamage = shieldDamage - shieldDamageTaken;
                currentHealth -= (excessDamage + penetratingDamage);
                OnShieldBreak?.Invoke();
            }
            else if (penetratingDamage > 0)
            {
                currentHealth -= penetratingDamage;
            }
        }
        else
        {
            // No shields, apply all damage to health
            currentHealth -= incomingDamage;
        }

        // Clamp health
        currentHealth = Mathf.Max(0f, currentHealth);

        // Trigger events
        OnDamageTaken?.Invoke(damageInfo);

        // Check for death
        if (currentHealth <= 0 && !isDead)
        {
            Die();
        }
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealed?.Invoke(amount);
    }

    public void RestoreShields(float amount)
    {
        if (isDead) return;

        bool wasShieldsBroken = currentShields <= 0;
        currentShields = Mathf.Min(maxShields, currentShields + amount);

        if (wasShieldsBroken && currentShields > 0)
        {
            OnShieldRestore?.Invoke();
        }
    }

    private void UpdateShieldRegeneration()
    {
        if (currentShields < maxShields && Time.time - lastDamageTime > shieldRegenDelay)
        {
            RestoreShields(shieldRegenRate * Time.deltaTime);
        }
    }

    private void Die()
    {
        isDead = true;
        OnDeath?.Invoke();
    }

    // IDamageable interface implementation
    public float GetCurrentHealth() => currentHealth;
    public float GetMaxHealth() => maxHealth;
    public bool IsAlive() => !isDead;

    // Additional getters
    public float GetCurrentShields() => currentShields;
    public float GetMaxShields() => maxShields;
    public float GetShieldPercentage() => currentShields / maxShields;
    public float GetHealthPercentage() => currentHealth / maxHealth;
}
```

## 4. Power-Up and Progression System

### 4.1 Power-Up Framework
```csharp
public enum PowerUpType
{
    Weapon,
    Health,
    Shield,
    Speed,
    Damage,
    Utility
}

[System.Serializable]
public abstract class PowerUpEffect
{
    public string effectName;
    public float duration;
    public bool isPermanent;

    public abstract void Apply(PlayerController player);
    public abstract void Remove(PlayerController player);
}

public class PowerUpController : MonoBehaviour
{
    [Header("Power-Up Settings")]
    public PowerUpType powerUpType;
    public PowerUpEffect[] effects;
    public GameObject collectEffect;
    public AudioClip collectSound;
    public float rotationSpeed = 90f;

    private void Update()
    {
        // Rotate power-up for visual appeal
        transform.Rotate(0, rotationSpeed * Time.deltaTime, 0);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            CollectPowerUp(player);
        }
    }

    private void CollectPowerUp(PlayerController player)
    {
        // Apply all effects
        foreach (PowerUpEffect effect in effects)
        {
            player.ApplyPowerUpEffect(effect);
        }

        // Trigger collection effects
        if (collectEffect != null)
        {
            Instantiate(collectEffect, transform.position, Quaternion.identity);
        }

        if (collectSound != null)
        {
            AudioSource.PlayClipAtPoint(collectSound, transform.position);
        }

        // Destroy power-up
        Destroy(gameObject);
    }
}

// Specific power-up effect implementations
[System.Serializable]
public class HealthRestoreEffect : PowerUpEffect
{
    public float healAmount = 50f;

    public override void Apply(PlayerController player)
    {
        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health != null)
        {
            health.Heal(healAmount);
        }
    }

    public override void Remove(PlayerController player)
    {
        // Health restoration is permanent
    }
}

[System.Serializable]
public class DamageBoostEffect : PowerUpEffect
{
    public float damageMultiplier = 1.5f;

    public override void Apply(PlayerController player)
    {
        player.ApplyDamageMultiplier(damageMultiplier);

        if (!isPermanent)
        {
            player.StartCoroutine(RemoveAfterDelay(player));
        }
    }

    public override void Remove(PlayerController player)
    {
        player.RemoveDamageMultiplier(damageMultiplier);
    }

    private IEnumerator RemoveAfterDelay(PlayerController player)
    {
        yield return new WaitForSeconds(duration);
        Remove(player);
    }
}

[System.Serializable]
public class SpeedBoostEffect : PowerUpEffect
{
    public float speedMultiplier = 1.3f;

    public override void Apply(PlayerController player)
    {
        SpaceshipPhysics physics = player.GetComponent<SpaceshipPhysics>();
        if (physics != null)
        {
            physics.maxVelocity *= speedMultiplier;
            physics.primaryThrust *= speedMultiplier;
        }

        if (!isPermanent)
        {
            player.StartCoroutine(RemoveAfterDelay(player));
        }
    }

    public override void Remove(PlayerController player)
    {
        SpaceshipPhysics physics = player.GetComponent<SpaceshipPhysics>();
        if (physics != null)
        {
            physics.maxVelocity /= speedMultiplier;
            physics.primaryThrust /= speedMultiplier;
        }
    }

    private IEnumerator RemoveAfterDelay(PlayerController player)
    {
        yield return new WaitForSeconds(duration);
        Remove(player);
    }
}
```

### 4.2 Dynamic Power-Up Spawning
```csharp
public class PowerUpSpawner : MonoBehaviour
{
    [System.Serializable]
    public class SpawnableItem
    {
        public GameObject prefab;
        public float weight;
        public int minGameTime;    // Minimum time before this can spawn
        public int maxSpawned;     // Maximum concurrent instances
        public float cooldown;     // Time between spawns of this type
    }

    [Header("Spawn Settings")]
    public SpawnableItem[] spawnableItems;
    public Transform[] spawnPoints;
    public float baseSpawnInterval = 30f;
    public AnimationCurve spawnRateCurve; // Based on match time
    public int maxConcurrentPowerUps = 10;

    private List<GameObject> activePowerUps = new List<GameObject>();
    private Dictionary<GameObject, float> lastSpawnTimes = new Dictionary<GameObject, float>();
    private float matchStartTime;

    private void Start()
    {
        matchStartTime = Time.time;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            float matchTime = Time.time - matchStartTime;
            float spawnRate = spawnRateCurve.Evaluate(matchTime / 600f); // Normalize to 10 minutes
            float interval = baseSpawnInterval / spawnRate;

            yield return new WaitForSeconds(interval);

            if (activePowerUps.Count < maxConcurrentPowerUps)
            {
                TrySpawnPowerUp();
            }
        }
    }

    private void TrySpawnPowerUp()
    {
        List<SpawnableItem> validItems = GetValidSpawnableItems();
        if (validItems.Count == 0) return;

        SpawnableItem selectedItem = SelectWeightedRandom(validItems);
        Transform spawnPoint = GetBestSpawnPoint();

        if (spawnPoint != null)
        {
            GameObject powerUp = Instantiate(selectedItem.prefab, spawnPoint.position, spawnPoint.rotation);
            activePowerUps.Add(powerUp);
            lastSpawnTimes[selectedItem.prefab] = Time.time;

            // Clean up destroyed power-ups
            activePowerUps.RemoveAll(item => item == null);
        }
    }

    private List<SpawnableItem> GetValidSpawnableItems()
    {
        float matchTime = Time.time - matchStartTime;
        List<SpawnableItem> validItems = new List<SpawnableItem>();

        foreach (SpawnableItem item in spawnableItems)
        {
            // Check time requirements
            if (matchTime < item.minGameTime) continue;

            // Check spawn limit
            int currentCount = activePowerUps.Count(p => p.name.Contains(item.prefab.name));
            if (currentCount >= item.maxSpawned) continue;

            // Check cooldown
            if (lastSpawnTimes.ContainsKey(item.prefab))
            {
                if (Time.time - lastSpawnTimes[item.prefab] < item.cooldown) continue;
            }

            validItems.Add(item);
        }

        return validItems;
    }

    private SpawnableItem SelectWeightedRandom(List<SpawnableItem> items)
    {
        float totalWeight = items.Sum(item => item.weight);
        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        foreach (SpawnableItem item in items)
        {
            currentWeight += item.weight;
            if (randomValue <= currentWeight)
            {
                return item;
            }
        }

        return items.Last(); // Fallback
    }

    private Transform GetBestSpawnPoint()
    {
        List<Transform> availablePoints = new List<Transform>();

        foreach (Transform point in spawnPoints)
        {
            // Check if spawn point is clear
            if (!Physics.CheckSphere(point.position, 10f))
            {
                // Check distance from players
                bool tooCloseToPlayer = false;
                foreach (PlayerController player in FindObjectsOfType<PlayerController>())
                {
                    if (Vector3.Distance(point.position, player.transform.position) < 50f)
                    {
                        tooCloseToPlayer = true;
                        break;
                    }
                }

                if (!tooCloseToPlayer)
                {
                    availablePoints.Add(point);
                }
            }
        }

        return availablePoints.Count > 0 ? availablePoints[Random.Range(0, availablePoints.Count)] : null;
    }
}
```

## 5. Battle Royale Zone System

### 5.1 Shrinking Play Area
```csharp
public class BattleRoyaleZone : MonoBehaviour
{
    [System.Serializable]
    public class ZonePhase
    {
        public float startTime;
        public float duration;
        public float finalRadius;
        public float damagePerSecond;
        public Vector3 centerOffset;
    }

    [Header("Zone Settings")]
    public ZonePhase[] zonePhases;
    public Transform zoneCenter;
    public float initialRadius = 1000f;
    public Material zoneMaterial;
    public GameObject zoneDamageEffect;

    [Header("Visual Settings")]
    public LineRenderer zoneIndicator;
    public int zoneSegments = 64;
    public Color safeZoneColor = Color.green;
    public Color dangerZoneColor = Color.red;

    private int currentPhase = -1;
    private float currentRadius;
    private Vector3 currentCenter;
    private float phaseStartTime;
    private bool isActive = false;

    private List<PlayerController> playersInDangerZone = new List<PlayerController>();

    public void StartBattleRoyale()
    {
        isActive = true;
        currentRadius = initialRadius;
        currentCenter = zoneCenter.position;
        currentPhase = -1;

        UpdateZoneVisuals();
        StartCoroutine(ZoneManagementRoutine());
    }

    private IEnumerator ZoneManagementRoutine()
    {
        while (isActive && currentPhase < zonePhases.Length - 1)
        {
            // Wait for next phase
            float nextPhaseTime = zonePhases[currentPhase + 1].startTime;
            yield return new WaitForSeconds(nextPhaseTime - Time.time);

            // Start next phase
            StartNextPhase();
        }
    }

    private void StartNextPhase()
    {
        currentPhase++;
        if (currentPhase >= zonePhases.Length) return;

        ZonePhase phase = zonePhases[currentPhase];
        phaseStartTime = Time.time;

        // Calculate new center
        Vector3 targetCenter = currentCenter + phase.centerOffset;

        StartCoroutine(ShrinkZone(phase, targetCenter));
    }

    private IEnumerator ShrinkZone(ZonePhase phase, Vector3 targetCenter)
    {
        float startRadius = currentRadius;
        Vector3 startCenter = currentCenter;
        float elapsedTime = 0f;

        while (elapsedTime < phase.duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / phase.duration;

            // Interpolate radius and center
            currentRadius = Mathf.Lerp(startRadius, phase.finalRadius, progress);
            currentCenter = Vector3.Lerp(startCenter, targetCenter, progress);

            UpdateZoneVisuals();
            CheckPlayersInZone();

            yield return null;
        }

        // Ensure final values
        currentRadius = phase.finalRadius;
        currentCenter = targetCenter;
        UpdateZoneVisuals();
    }

    private void CheckPlayersInZone()
    {
        PlayerController[] allPlayers = FindObjectsOfType<PlayerController>();
        playersInDangerZone.Clear();

        foreach (PlayerController player in allPlayers)
        {
            float distance = Vector3.Distance(player.transform.position, currentCenter);

            if (distance > currentRadius)
            {
                playersInDangerZone.Add(player);
            }
        }

        // Apply damage to players outside the zone
        if (currentPhase >= 0)
        {
            float damage = zonePhases[currentPhase].damagePerSecond * Time.deltaTime;

            foreach (PlayerController player in playersInDangerZone)
            {
                ApplyZoneDamage(player, damage);
            }
        }
    }

    private void ApplyZoneDamage(PlayerController player, float damage)
    {
        HealthSystem health = player.GetComponent<HealthSystem>();
        if (health != null)
        {
            DamageInfo damageInfo = new DamageInfo
            {
                damage = damage,
                source = null, // Zone damage has no source
                hitPoint = player.transform.position,
                hitDirection = Vector3.zero,
                weaponType = WeaponType.Environmental,
                ignoreArmor = true
            };

            health.TakeDamage(damageInfo);
        }

        // Trigger zone damage effects
        if (zoneDamageEffect != null)
        {
            GameObject effect = Instantiate(zoneDamageEffect, player.transform.position, Quaternion.identity);
            effect.transform.SetParent(player.transform);
            Destroy(effect, 0.5f);
        }
    }

    private void UpdateZoneVisuals()
    {
        if (zoneIndicator != null)
        {
            // Update zone indicator circle
            Vector3[] positions = new Vector3[zoneSegments + 1];

            for (int i = 0; i <= zoneSegments; i++)
            {
                float angle = (float)i / zoneSegments * 2f * Mathf.PI;
                Vector3 position = currentCenter + new Vector3(
                    Mathf.Cos(angle) * currentRadius,
                    0f,
                    Mathf.Sin(angle) * currentRadius
                );
                positions[i] = position;
            }

            zoneIndicator.positionCount = zoneSegments + 1;
            zoneIndicator.SetPositions(positions);

            // Update color based on phase
            Color zoneColor = currentPhase >= 0 ? dangerZoneColor : safeZoneColor;
            zoneIndicator.color = zoneColor;
        }
    }

    public bool IsPositionInSafeZone(Vector3 position)
    {
        float distance = Vector3.Distance(position, currentCenter);
        return distance <= currentRadius;
    }

    public float GetDistanceToSafeZone(Vector3 position)
    {
        float distance = Vector3.Distance(position, currentCenter);
        return Mathf.Max(0f, distance - currentRadius);
    }

    public Vector3 GetNearestSafePosition(Vector3 position)
    {
        Vector3 direction = (position - currentCenter).normalized;
        return currentCenter + direction * currentRadius;
    }

    public float GetCurrentDamagePerSecond()
    {
        return currentPhase >= 0 ? zonePhases[currentPhase].damagePerSecond : 0f;
    }

    public float GetTimeToNextPhase()
    {
        if (currentPhase + 1 >= zonePhases.Length) return -1f;
        return zonePhases[currentPhase + 1].startTime - Time.time;
    }
}
```

## 6. Testing and Validation Framework

### 6.1 Automated Testing for Game Mechanics
```csharp
[TestFixture]
public class CoreMechanicsTests
{
    private GameObject testShip;
    private SpaceshipPhysics shipPhysics;
    private WeaponBase testWeapon;
    private HealthSystem healthSystem;

    [SetUp]
    public void Setup()
    {
        // Create test objects
        testShip = new GameObject("TestShip");
        shipPhysics = testShip.AddComponent<SpaceshipPhysics>();
        testWeapon = testShip.AddComponent<PulseCannon>();
        healthSystem = testShip.AddComponent<HealthSystem>();

        // Add required components
        testShip.AddComponent<Rigidbody>();
    }

    [TearDown]
    public void TearDown()
    {
        if (testShip != null)
        {
            Object.DestroyImmediate(testShip);
        }
    }

    [Test]
    public void TestShipMovement()
    {
        // Test forward thrust
        Vector3 initialPosition = testShip.transform.position;
        shipPhysics.ApplyThrust(Vector3.forward, 1000f);

        // Simulate physics update
        yield return new WaitForFixedUpdate();

        Assert.That(testShip.transform.position.z, Is.GreaterThan(initialPosition.z));
    }

    [Test]
    public void TestWeaponDamage()
    {
        float initialHealth = healthSystem.GetCurrentHealth();

        DamageInfo damageInfo = new DamageInfo
        {
            damage = 25f,
            source = null,
            hitPoint = testShip.transform.position,
            hitDirection = Vector3.forward,
            weaponType = WeaponType.Energy
        };

        healthSystem.TakeDamage(damageInfo);

        Assert.That(healthSystem.GetCurrentHealth(), Is.EqualTo(initialHealth - 25f));
    }

    [Test]
    public void TestShieldRegeneration()
    {
        // Damage shields
        DamageInfo damageInfo = new DamageInfo
        {
            damage = 30f,
            source = null,
            hitPoint = testShip.transform.position,
            hitDirection = Vector3.forward,
            weaponType = WeaponType.Energy
        };

        healthSystem.TakeDamage(damageInfo);
        float damagedShields = healthSystem.GetCurrentShields();

        // Wait for regeneration delay plus some regeneration time
        yield return new WaitForSeconds(healthSystem.shieldRegenDelay + 1f);

        Assert.That(healthSystem.GetCurrentShields(), Is.GreaterThan(damagedShields));
    }

    [Test]
    public void TestZoneDamage()
    {
        BattleRoyaleZone zone = new GameObject().AddComponent<BattleRoyaleZone>();
        zone.initialRadius = 100f;

        // Position ship outside zone
        testShip.transform.position = new Vector3(150f, 0f, 0f);

        // Start zone
        zone.StartBattleRoyale();

        float initialHealth = healthSystem.GetCurrentHealth();

        // Wait for zone damage to apply
        yield return new WaitForSeconds(2f);

        Assert.That(healthSystem.GetCurrentHealth(), Is.LessThan(initialHealth));
    }
}

[TestFixture]
public class NetworkingTests
{
    [Test]
    public void TestPlayerInputSerialization()
    {
        PlayerInputMessage input = new PlayerInputMessage
        {
            movement = new Vector2(0.5f, -0.8f),
            rotation = new Vector2(45f, -30f),
            actions = new PlayerAction[]
            {
                new PlayerAction { type = ActionType.FIRE, timestamp = Time.time }
            },
            timestamp = Time.time
        };

        string json = JsonUtility.ToJson(input);
        PlayerInputMessage deserialized = JsonUtility.FromJson<PlayerInputMessage>(json);

        Assert.That(deserialized.movement.x, Is.EqualTo(input.movement.x).Within(0.001f));
        Assert.That(deserialized.movement.y, Is.EqualTo(input.movement.y).Within(0.001f));
        Assert.That(deserialized.actions.Length, Is.EqualTo(1));
    }

    [Test]
    public void TestLagCompensation()
    {
        LagCompensation lagComp = new LagCompensation();
        PlayerState state1 = new PlayerState
        {
            position = Vector3.zero,
            rotation = Quaternion.identity,
            timestamp = 1000
        };

        PlayerState state2 = new PlayerState
        {
            position = new Vector3(10f, 0f, 0f),
            rotation = Quaternion.identity,
            timestamp = 2000
        };

        PlayerState interpolated = lagComp.InterpolateStates(state1, state2, 1500);

        Assert.That(interpolated.position.x, Is.EqualTo(5f).Within(0.1f));
        Assert.That(interpolated.timestamp, Is.EqualTo(1500));
    }
}
```

### 6.2 Performance Benchmarking
```csharp
public class PerformanceBenchmark : MonoBehaviour
{
    [Header("Benchmark Settings")]
    public int playerCount = 16;
    public int asteroidCount = 100;
    public int projectileCount = 50;
    public float benchmarkDuration = 60f;

    private PerformanceMetrics metrics;

    public void StartBenchmark()
    {
        metrics = new PerformanceMetrics();
        StartCoroutine(RunBenchmark());
    }

    private IEnumerator RunBenchmark()
    {
        // Spawn test entities
        SpawnTestEntities();

        float startTime = Time.time;

        while (Time.time - startTime < benchmarkDuration)
        {
            metrics.RecordFrame();
            yield return null;
        }

        // Output results
        GenerateBenchmarkReport();
    }

    private void SpawnTestEntities()
    {
        // Spawn players
        for (int i = 0; i < playerCount; i++)
        {
            CreateTestPlayer(i);
        }

        // Spawn asteroids
        for (int i = 0; i < asteroidCount; i++)
        {
            CreateTestAsteroid(i);
        }

        // Spawn projectiles
        for (int i = 0; i < projectileCount; i++)
        {
            CreateTestProjectile(i);
        }
    }

    private void GenerateBenchmarkReport()
    {
        BenchmarkReport report = new BenchmarkReport
        {
            averageFPS = metrics.GetAverageFPS(),
            minFPS = metrics.GetMinFPS(),
            maxFPS = metrics.GetMaxFPS(),
            averageFrameTime = metrics.GetAverageFrameTime(),
            memoryUsage = GC.GetTotalMemory(false),
            entityCount = playerCount + asteroidCount + projectileCount
        };

        Debug.Log($"Benchmark Results:\n{JsonUtility.ToJson(report, true)}");
    }
}

public class PerformanceMetrics
{
    private List<float> frameTimes = new List<float>();
    private float lastFrameTime;

    public void RecordFrame()
    {
        float currentTime = Time.unscaledTime;
        if (lastFrameTime > 0)
        {
            frameTimes.Add(currentTime - lastFrameTime);
        }
        lastFrameTime = currentTime;
    }

    public float GetAverageFPS()
    {
        if (frameTimes.Count == 0) return 0f;
        return 1f / frameTimes.Average();
    }

    public float GetMinFPS()
    {
        if (frameTimes.Count == 0) return 0f;
        return 1f / frameTimes.Max();
    }

    public float GetMaxFPS()
    {
        if (frameTimes.Count == 0) return 0f;
        return 1f / frameTimes.Min();
    }

    public float GetAverageFrameTime()
    {
        return frameTimes.Count > 0 ? frameTimes.Average() : 0f;
    }
}
```

---

**Document Status**: Core Mechanics Specification v1.0
**Dependencies**: Game Design Document, Technical Architecture Specification
**Next Phase**: Performance Requirements and Implementation Planning