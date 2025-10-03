using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// PlayerController - 6DOF Movement System
    /// Week 1 Day 5 + Week 2 Day 1-2 - TDD Implementation (C# Port from JavaScript)
    ///
    /// Provides player control with:
    /// - 6 degrees of freedom movement
    /// - Pitch/Yaw/Roll rotation controls
    /// - Boost mechanic with cooldown
    /// - Zero-gravity physics with optional drag
    /// - Velocity clamping
    /// - Basic health/damage system
    ///
    /// Note: This is a plain C# class for testing. Unity integration will use MonoBehaviour wrapper.
    /// </summary>
    public class PlayerController
    {
        // Use object to accept both real Unity types and test mocks
        private readonly object rigidbody;
        private readonly object transform;

        // Movement configuration
        public float MaxSpeed { get; private set; } = 50f; // m/s
        public float ThrustPower { get; private set; } = 100f; // Force magnitude
        public float RotationSpeed { get; private set; } = 180f; // degrees/second

        // Boost configuration
        public float BoostMultiplier { get; private set; } = 2.0f;
        public float BoostDuration { get; private set; } = 1.0f; // seconds
        public float BoostCooldown { get; private set; } = 2.0f; // seconds
        private bool boostActive = false;
        private float boostTimeRemaining = 0;
        private float boostCooldownRemaining = 0;

        // Physics configuration
        public float Drag { get; private set; } = 0f; // Linear drag coefficient (0 = no drag, zero-G)
        public float AngularDrag { get; private set; } = 0f; // Angular drag coefficient

        // Player state
        private float health = 100;
        private float maxHealth = 100;
        private string state = "alive"; // alive, dying, dead

        // Movement state
        private Vector3 currentInput = Vector3.zero;
        private Vector3 currentRotation = Vector3.zero;

        /// <summary>
        /// Create PlayerController with rigidbody and transform (accepts mocks or real Unity types)
        /// </summary>
        public PlayerController(object rigidbody, object transform)
        {
            this.rigidbody = rigidbody;
            this.transform = transform;
        }

        /// <summary>
        /// Process movement input and apply forces to rigidbody
        /// </summary>
        /// <param name="moveInput">Movement vector (x, y, z) normalized -1 to 1</param>
        public void ProcessMovementInput(Vector3 moveInput)
        {
            if (rigidbody == null)
            {
                return;
            }

            // Check if there's any input
            bool hasInput = moveInput.x != 0 || moveInput.y != 0 || moveInput.z != 0;
            if (!hasInput)
            {
                return;
            }

            // Store current input
            currentInput = moveInput;

            // Calculate thrust power (apply boost multiplier if active)
            float effectiveThrust = boostActive
                ? ThrustPower * BoostMultiplier
                : ThrustPower;

            // Calculate force vector
            Vector3 force = new Vector3(
                moveInput.x * effectiveThrust,
                moveInput.y * effectiveThrust,
                moveInput.z * effectiveThrust
            );

            // Apply force to rigidbody
            CallMethod(rigidbody, "AddForce", force);
        }

        /// <summary>
        /// Process rotation input and apply torque to rigidbody
        /// </summary>
        /// <param name="rotationInput">Rotation input (pitch, yaw, roll) normalized -1 to 1</param>
        public void ProcessRotationInput(Vector3 rotationInput)
        {
            if (rigidbody == null)
            {
                return;
            }

            // Check if there's any rotation input
            bool hasInput = rotationInput.x != 0 || rotationInput.y != 0 || rotationInput.z != 0;
            if (!hasInput)
            {
                return;
            }

            // Store current rotation input
            currentRotation = rotationInput;

            // Calculate torque vector (pitch = x, yaw = y, roll = z)
            Vector3 torque = new Vector3(
                rotationInput.x * RotationSpeed,
                rotationInput.y * RotationSpeed,
                rotationInput.z * RotationSpeed
            );

            // Apply torque to rigidbody
            CallMethod(rigidbody, "AddTorque", torque);
        }

        /// <summary>
        /// Update player controller (called every frame)
        /// </summary>
        /// <param name="deltaTime">Time since last frame in seconds</param>
        public void Update(float deltaTime)
        {
            if (rigidbody == null)
            {
                return;
            }

            // Update boost timer
            UpdateBoost(deltaTime);

            // Apply drag if configured
            ApplyDrag(deltaTime);

            // Clamp velocity to max speed
            ClampVelocity();

            // Update state-specific logic
            if (state == "dying")
            {
                UpdateDyingState(deltaTime);
            }
        }

        /// <summary>
        /// Clamp rigidbody velocity to max speed
        /// </summary>
        private void ClampVelocity()
        {
            Vector3 velocity = GetProperty<Vector3>(rigidbody, "Velocity");
            float speed = velocity.magnitude;

            if (speed > MaxSpeed)
            {
                float scale = MaxSpeed / speed;
                SetProperty(rigidbody, "Velocity", velocity * scale);
            }
        }

        /// <summary>
        /// Update dying state
        /// </summary>
        private void UpdateDyingState(float deltaTime)
        {
            // Placeholder for dying state logic
        }

        /// <summary>
        /// Apply damage to player
        /// </summary>
        /// <param name="damage">Amount of damage to apply</param>
        public void TakeDamage(float damage)
        {
            // Ignore negative damage (no healing via damage)
            if (damage <= 0)
            {
                return;
            }

            // Reduce health
            health -= damage;

            // Clamp to 0
            if (health < 0)
            {
                health = 0;
            }

            // Check if dead
            if (health == 0)
            {
                state = "dying";
            }
        }

        /// <summary>
        /// Heal player
        /// </summary>
        /// <param name="amount">Amount of health to restore</param>
        public void Heal(float amount)
        {
            if (amount <= 0)
            {
                return;
            }

            health += amount;

            // Clamp to max health
            if (health > maxHealth)
            {
                health = maxHealth;
            }
        }

        /// <summary>
        /// Spawn player at position
        /// </summary>
        /// <param name="position">Spawn position</param>
        public void Spawn(Vector3 position)
        {
            // Reset health
            health = maxHealth;
            state = "alive";

            // Reset physics
            if (rigidbody != null)
            {
                SetProperty(rigidbody, "Velocity", Vector3.zero);
                SetProperty(rigidbody, "AngularVelocity", Vector3.zero);
                SetProperty(rigidbody, "Position", position);
            }

            if (transform != null)
            {
                SetProperty(transform, "Position", position);
            }

            // Reset input
            currentInput = Vector3.zero;
            currentRotation = Vector3.zero;
        }

        /// <summary>
        /// Get current health
        /// </summary>
        public float GetHealth()
        {
            return health;
        }

        /// <summary>
        /// Get current state
        /// </summary>
        public string GetState()
        {
            return state;
        }

        /// <summary>
        /// Set max speed
        /// </summary>
        /// <param name="speed">Maximum speed in m/s</param>
        public void SetMaxSpeed(float speed)
        {
            if (speed > 0)
            {
                MaxSpeed = speed;
            }
        }

        /// <summary>
        /// Set thrust power
        /// </summary>
        /// <param name="power">Thrust force magnitude</param>
        public void SetThrustPower(float power)
        {
            if (power > 0)
            {
                ThrustPower = power;
            }
        }

        /// <summary>
        /// Set rotation speed
        /// </summary>
        /// <param name="speed">Rotation speed in degrees/second</param>
        public void SetRotationSpeed(float speed)
        {
            if (speed > 0)
            {
                RotationSpeed = speed;
            }
        }

        /// <summary>
        /// Process boost input (activate/deactivate boost)
        /// </summary>
        /// <param name="shouldBoost">True to activate boost, false to deactivate</param>
        public void ProcessBoost(bool shouldBoost)
        {
            if (shouldBoost && !boostActive)
            {
                ActivateBoost();
            }
        }

        /// <summary>
        /// Activate boost (if available)
        /// </summary>
        /// <returns>True if boost activated, false if on cooldown or dead</returns>
        public bool ActivateBoost()
        {
            // Can't boost if dead or already boosting
            if (state == "dying" || state == "dead" || boostActive)
            {
                return false;
            }

            // Check cooldown
            if (boostCooldownRemaining > 0)
            {
                return false;
            }

            // Activate boost
            boostActive = true;
            boostTimeRemaining = BoostDuration;

            return true;
        }

        /// <summary>
        /// Check if boost is currently active
        /// </summary>
        public bool IsBoosting()
        {
            return boostActive;
        }

        /// <summary>
        /// Set boost multiplier
        /// </summary>
        /// <param name="multiplier">Speed multiplier during boost</param>
        public void SetBoostMultiplier(float multiplier)
        {
            if (multiplier > 0)
            {
                BoostMultiplier = multiplier;
            }
        }

        /// <summary>
        /// Set drag coefficient
        /// </summary>
        /// <param name="drag">Linear drag (0 = no drag, zero-G)</param>
        public void SetDrag(float drag)
        {
            if (drag >= 0)
            {
                Drag = drag;
            }
        }

        /// <summary>
        /// Set angular drag coefficient
        /// </summary>
        /// <param name="angularDrag">Angular drag</param>
        public void SetAngularDrag(float angularDrag)
        {
            if (angularDrag >= 0)
            {
                AngularDrag = angularDrag;
            }
        }

        /// <summary>
        /// Update boost state
        /// </summary>
        private void UpdateBoost(float deltaTime)
        {
            // Update boost active time
            if (boostActive)
            {
                boostTimeRemaining -= deltaTime;

                if (boostTimeRemaining <= 0)
                {
                    // Boost duration expired
                    boostActive = false;
                    boostTimeRemaining = 0;
                    boostCooldownRemaining = BoostCooldown;
                }
            }

            // Update cooldown timer
            if (boostCooldownRemaining > 0)
            {
                boostCooldownRemaining -= deltaTime;

                if (boostCooldownRemaining < 0)
                {
                    boostCooldownRemaining = 0;
                }
            }
        }

        /// <summary>
        /// Apply drag to velocity and angular velocity
        /// </summary>
        private void ApplyDrag(float deltaTime)
        {
            // Apply linear drag
            if (Drag > 0)
            {
                float dragFactor = 1 - (Drag * deltaTime);
                Vector3 velocity = GetProperty<Vector3>(rigidbody, "Velocity");

                SetProperty(rigidbody, "Velocity", new Vector3(
                    velocity.x * dragFactor,
                    velocity.y * dragFactor,
                    velocity.z * dragFactor
                ));
            }

            // Apply angular drag
            if (AngularDrag > 0)
            {
                float angularDragFactor = 1 - (AngularDrag * deltaTime);
                Vector3 angularVelocity = GetProperty<Vector3>(rigidbody, "AngularVelocity");

                SetProperty(rigidbody, "AngularVelocity", new Vector3(
                    angularVelocity.x * angularDragFactor,
                    angularVelocity.y * angularDragFactor,
                    angularVelocity.z * angularDragFactor
                ));
            }
        }

        /// <summary>
        /// Get property value using reflection (supports both Unity types and test mocks)
        /// </summary>
        private T GetProperty<T>(object obj, string propertyName)
        {
            var property = obj.GetType().GetProperty(propertyName);
            if (property != null && property.CanRead)
            {
                return (T)property.GetValue(obj);
            }
            return default(T);
        }

        /// <summary>
        /// Set property value using reflection (supports both Unity types and test mocks)
        /// </summary>
        private void SetProperty(object obj, string propertyName, object value)
        {
            var property = obj.GetType().GetProperty(propertyName);
            if (property != null && property.CanWrite)
            {
                property.SetValue(obj, value);
            }
        }

        /// <summary>
        /// Call method using reflection (supports both Unity types and test mocks)
        /// </summary>
        private void CallMethod(object obj, string methodName, params object[] parameters)
        {
            var method = obj.GetType().GetMethod(methodName);
            if (method != null)
            {
                method.Invoke(obj, parameters);
            }
        }
    }
}
