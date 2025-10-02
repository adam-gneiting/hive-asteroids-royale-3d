/**
 * PlayerController - 6DOF Movement System
 * Week 1 Day 5 + Week 2 Day 1-2 - TDD Implementation
 *
 * Provides player control with:
 * - 6 degrees of freedom movement
 * - Pitch/Yaw/Roll rotation controls
 * - Boost mechanic with cooldown
 * - Zero-gravity physics with optional drag
 * - Velocity clamping
 * - Basic health/damage system
 * - Touch input integration
 */

class PlayerController {
  constructor(config = {}) {
    this.rigidbody = config.rigidbody || null;
    this.transform = config.transform || null;

    // Movement configuration
    this.maxSpeed = 50; // m/s
    this.thrustPower = 100; // Force magnitude
    this.rotationSpeed = 180; // degrees/second

    // Boost configuration
    this.boostMultiplier = 2.0; // Speed multiplier during boost
    this.boostDuration = 1.0; // seconds
    this.boostCooldown = 2.0; // seconds
    this.boostActive = false;
    this.boostTimeRemaining = 0;
    this.boostCooldownRemaining = 0;

    // Physics configuration
    this.drag = 0; // Linear drag coefficient (0 = no drag, zero-G)
    this.angularDrag = 0; // Angular drag coefficient

    // Player state
    this.health = 100;
    this.maxHealth = 100;
    this.state = 'alive'; // alive, dying, dead

    // Movement state
    this.currentInput = { x: 0, y: 0, z: 0 };
    this.currentRotation = { pitch: 0, yaw: 0, roll: 0 };
  }

  /**
   * Process movement input and apply forces to rigidbody
   * @param {object} moveInput - Movement vector {x, y, z} normalized -1 to 1
   */
  processMovementInput(moveInput) {
    if (!moveInput || !this.rigidbody) {
      return;
    }

    // Check if there's any input
    const hasInput = moveInput.x !== 0 || moveInput.y !== 0 || moveInput.z !== 0;
    if (!hasInput) {
      return;
    }

    // Store current input
    this.currentInput = { ...moveInput };

    // Calculate thrust power (apply boost multiplier if active)
    const effectiveThrust = this.boostActive
      ? this.thrustPower * this.boostMultiplier
      : this.thrustPower;

    // Calculate force vector based on transform orientation
    const force = {
      x: moveInput.x * effectiveThrust,
      y: moveInput.y * effectiveThrust,
      z: moveInput.z * effectiveThrust
    };

    // Apply force to rigidbody
    this.rigidbody.AddForce(force);
  }

  /**
   * Process rotation input and apply torque to rigidbody
   * @param {object} rotationInput - Rotation input {pitch, yaw, roll} normalized -1 to 1
   */
  processRotationInput(rotationInput) {
    if (!rotationInput || !this.rigidbody) {
      return;
    }

    // Check if there's any rotation input
    const hasInput = rotationInput.pitch !== 0 || rotationInput.yaw !== 0 || rotationInput.roll !== 0;
    if (!hasInput) {
      return;
    }

    // Store current rotation input
    this.currentRotation = { ...rotationInput };

    // Calculate torque vector
    const torque = {
      x: rotationInput.pitch * this.rotationSpeed,
      y: rotationInput.yaw * this.rotationSpeed,
      z: rotationInput.roll * this.rotationSpeed
    };

    // Apply torque to rigidbody
    this.rigidbody.AddTorque(torque);
  }

  /**
   * Update player controller (called every frame)
   * @param {number} deltaTime - Time since last frame in seconds
   */
  update(deltaTime) {
    if (!this.rigidbody) {
      return;
    }

    // Update boost timer
    this._updateBoost(deltaTime);

    // Apply drag if configured
    this._applyDrag(deltaTime);

    // Clamp velocity to max speed
    this._clampVelocity();

    // Update state-specific logic
    if (this.state === 'dying') {
      this._updateDyingState(deltaTime);
    }
  }

  /**
   * Clamp rigidbody velocity to max speed
   * @private
   */
  _clampVelocity() {
    const velocity = this.rigidbody.velocity;
    const speed = Math.sqrt(
      velocity.x ** 2 +
      velocity.y ** 2 +
      velocity.z ** 2
    );

    if (speed > this.maxSpeed) {
      const scale = this.maxSpeed / speed;
      this.rigidbody.velocity = {
        x: velocity.x * scale,
        y: velocity.y * scale,
        z: velocity.z * scale
      };
    }
  }

  /**
   * Update dying state (fade out, disable controls, etc.)
   * @private
   * @param {number} deltaTime - Time since last frame
   */
  _updateDyingState(deltaTime) {
    // Placeholder for dying state logic
    // In a real implementation, this would handle death animation, respawn timer, etc.
  }

  /**
   * Apply damage to player
   * @param {number} damage - Amount of damage to apply
   */
  takeDamage(damage) {
    // Ignore negative damage (no healing via damage)
    if (damage <= 0) {
      return;
    }

    // Reduce health
    this.health -= damage;

    // Clamp to 0
    if (this.health < 0) {
      this.health = 0;
    }

    // Check if dead
    if (this.health === 0) {
      this.state = 'dying';
    }
  }

  /**
   * Heal player
   * @param {number} amount - Amount of health to restore
   */
  heal(amount) {
    if (amount <= 0) {
      return;
    }

    this.health += amount;

    // Clamp to max health
    if (this.health > this.maxHealth) {
      this.health = this.maxHealth;
    }
  }

  /**
   * Spawn player at position
   * @param {object} position - Spawn position {x, y, z}
   */
  spawn(position) {
    // Reset health
    this.health = this.maxHealth;
    this.state = 'alive';

    // Reset physics
    if (this.rigidbody) {
      this.rigidbody.velocity = { x: 0, y: 0, z: 0 };
      this.rigidbody.angularVelocity = { x: 0, y: 0, z: 0 };
      this.rigidbody.position = { ...position };
    }

    if (this.transform) {
      this.transform.position = { ...position };
    }

    // Reset input
    this.currentInput = { x: 0, y: 0, z: 0 };
    this.currentRotation = { pitch: 0, yaw: 0, roll: 0 };
  }

  /**
   * Get current health
   * @returns {number} Current health value
   */
  getHealth() {
    return this.health;
  }

  /**
   * Get current state
   * @returns {string} Current state (alive, dying, dead)
   */
  getState() {
    return this.state;
  }

  /**
   * Set max speed
   * @param {number} speed - Maximum speed in m/s
   */
  setMaxSpeed(speed) {
    if (speed > 0) {
      this.maxSpeed = speed;
    }
  }

  /**
   * Set thrust power
   * @param {number} power - Thrust force magnitude
   */
  setThrustPower(power) {
    if (power > 0) {
      this.thrustPower = power;
    }
  }

  /**
   * Set rotation speed
   * @param {number} speed - Rotation speed in degrees/second
   */
  setRotationSpeed(speed) {
    if (speed > 0) {
      this.rotationSpeed = speed;
    }
  }

  /**
   * Activate boost (if available)
   * @returns {boolean} True if boost activated, false if on cooldown or dead
   */
  activateBoost() {
    // Can't boost if dead or already boosting
    if (this.state === 'dying' || this.state === 'dead' || this.boostActive) {
      return false;
    }

    // Check cooldown
    if (this.boostCooldownRemaining > 0) {
      return false;
    }

    // Activate boost
    this.boostActive = true;
    this.boostTimeRemaining = this.boostDuration;

    return true;
  }

  /**
   * Check if boost is currently active
   * @returns {boolean} True if boosting
   */
  isBoosting() {
    return this.boostActive;
  }

  /**
   * Set boost multiplier
   * @param {number} multiplier - Speed multiplier during boost
   */
  setBoostMultiplier(multiplier) {
    if (multiplier > 0) {
      this.boostMultiplier = multiplier;
    }
  }

  /**
   * Set drag coefficient
   * @param {number} drag - Linear drag (0 = no drag, zero-G)
   */
  setDrag(drag) {
    if (drag >= 0) {
      this.drag = drag;
    }
  }

  /**
   * Set angular drag coefficient
   * @param {number} angularDrag - Angular drag
   */
  setAngularDrag(angularDrag) {
    if (angularDrag >= 0) {
      this.angularDrag = angularDrag;
    }
  }

  /**
   * Update boost state
   * @private
   * @param {number} deltaTime - Time since last frame
   */
  _updateBoost(deltaTime) {
    // Update boost active time
    if (this.boostActive) {
      this.boostTimeRemaining -= deltaTime;

      if (this.boostTimeRemaining <= 0) {
        // Boost duration expired
        this.boostActive = false;
        this.boostTimeRemaining = 0;
        this.boostCooldownRemaining = this.boostCooldown;
      }
    }

    // Update cooldown timer
    if (this.boostCooldownRemaining > 0) {
      this.boostCooldownRemaining -= deltaTime;

      if (this.boostCooldownRemaining < 0) {
        this.boostCooldownRemaining = 0;
      }
    }
  }

  /**
   * Apply drag to velocity and angular velocity
   * @private
   * @param {number} deltaTime - Time since last frame
   */
  _applyDrag(deltaTime) {
    // Apply linear drag
    if (this.drag > 0) {
      const dragFactor = 1 - (this.drag * deltaTime);
      const velocity = this.rigidbody.velocity;

      this.rigidbody.velocity = {
        x: velocity.x * dragFactor,
        y: velocity.y * dragFactor,
        z: velocity.z * dragFactor
      };
    }

    // Apply angular drag
    if (this.angularDrag > 0) {
      const angularDragFactor = 1 - (this.angularDrag * deltaTime);
      const angularVelocity = this.rigidbody.angularVelocity;

      this.rigidbody.angularVelocity = {
        x: angularVelocity.x * angularDragFactor,
        y: angularVelocity.y * angularDragFactor,
        z: angularVelocity.z * angularDragFactor
      };
    }
  }
}

module.exports = PlayerController;
