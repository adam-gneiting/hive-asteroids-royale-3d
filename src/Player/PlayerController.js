/**
 * PlayerController - 6DOF Movement System
 * Week 1 Day 5 - TDD Implementation
 *
 * Provides player control with:
 * - 6 degrees of freedom movement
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

    // Calculate force vector based on transform orientation
    const force = {
      x: moveInput.x * this.thrustPower,
      y: moveInput.y * this.thrustPower,
      z: moveInput.z * this.thrustPower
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
}

module.exports = PlayerController;
