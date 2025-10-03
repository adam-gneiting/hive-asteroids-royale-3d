using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// PlayerControllerBehaviour - MonoBehaviour Wrapper for PlayerController
    /// Week 2 Day 5 - Integration Testing Support
    ///
    /// Provides Unity MonoBehaviour wrapper around PlayerController
    /// for PlayMode integration testing and runtime usage.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerControllerBehaviour : MonoBehaviour
    {
        private PlayerController controller;
        private Rigidbody rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            controller = new PlayerController(rb, transform);
        }

        /// <summary>
        /// Process movement input - delegates to PlayerController
        /// </summary>
        public void ProcessMovementInput(Vector3 moveInput)
        {
            controller?.ProcessMovementInput(moveInput);
        }

        /// <summary>
        /// Process rotation input - delegates to PlayerController
        /// </summary>
        public void ProcessRotationInput(Vector3 rotationInput)
        {
            controller?.ProcessRotationInput(rotationInput);
        }

        /// <summary>
        /// Process boost input - delegates to PlayerController
        /// </summary>
        public void ProcessBoost(bool shouldBoost)
        {
            controller?.ProcessBoost(shouldBoost);
        }

        /// <summary>
        /// Activate boost - delegates to PlayerController
        /// </summary>
        public bool ActivateBoost()
        {
            return controller?.ActivateBoost() ?? false;
        }

        /// <summary>
        /// Check if boost is active - delegates to PlayerController
        /// </summary>
        public bool IsBoosting()
        {
            return controller?.IsBoosting() ?? false;
        }

        /// <summary>
        /// Unity Update lifecycle hook - delegates to PlayerController
        /// </summary>
        private void Update()
        {
            controller?.Update(Time.deltaTime);
        }

        /// <summary>
        /// Unity FixedUpdate lifecycle hook for physics - delegates to PlayerController
        /// </summary>
        private void FixedUpdate()
        {
            controller?.Update(Time.fixedDeltaTime);
        }

        /// <summary>
        /// Get player health
        /// </summary>
        public float GetHealth()
        {
            return controller?.GetHealth() ?? 0;
        }

        /// <summary>
        /// Get player state
        /// </summary>
        public string GetState()
        {
            return controller?.GetState() ?? "dead";
        }

        /// <summary>
        /// Set configuration - expose PlayerController settings
        /// </summary>
        public void SetMaxSpeed(float speed) => controller?.SetMaxSpeed(speed);
        public void SetThrustPower(float power) => controller?.SetThrustPower(power);
        public void SetRotationSpeed(float speed) => controller?.SetRotationSpeed(speed);
        public void SetBoostMultiplier(float multiplier) => controller?.SetBoostMultiplier(multiplier);
        public void SetDrag(float drag) => controller?.SetDrag(drag);
        public void SetAngularDrag(float angularDrag) => controller?.SetAngularDrag(angularDrag);

        /// <summary>
        /// Take damage - delegates to PlayerController
        /// </summary>
        public void TakeDamage(float damage) => controller?.TakeDamage(damage);

        /// <summary>
        /// Heal - delegates to PlayerController
        /// </summary>
        public void Heal(float amount) => controller?.Heal(amount);

        /// <summary>
        /// Spawn at position - delegates to PlayerController
        /// </summary>
        public void Spawn(Vector3 position) => controller?.Spawn(position);
    }
}
