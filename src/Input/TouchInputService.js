/**
 * TouchInputService - Mobile-First Touch Input System
 * Week 1 Day 4 - TDD Implementation
 *
 * Provides touch input processing for mobile 6DOF controls
 * Handles movement, rotation, and fire inputs with deadzone and sensitivity
 */

class TouchInputService {
  constructor() {
    this.touches = new Map(); // Active touches by identifier
    this.deadzone = 10; // Minimum distance to register input
    this.maxDistance = 100; // Maximum distance for normalization
    this.sensitivity = 1.0; // Input sensitivity multiplier

    this.movementInput = { x: 0, y: 0 };
    this.rotationInput = { x: 0, y: 0 };
    this.firePressed = false;
  }

  /**
   * Process touch start event
   * @param {object} touch - Touch event data
   */
  processTouchStart(touch) {
    if (!touch) return;

    // Store touch with start position
    this.touches.set(touch.identifier, {
      identifier: touch.identifier,
      startX: touch.clientX,
      startY: touch.clientY,
      currentX: touch.clientX,
      currentY: touch.clientY
    });

    // First touch triggers fire
    if (this.touches.size === 1) {
      this.firePressed = true;
    }

    this._updateInputs();
  }

  /**
   * Process touch move event
   * @param {object} touch - Touch event data
   */
  processTouchMove(touch) {
    if (!touch) return;

    const storedTouch = this.touches.get(touch.identifier);
    if (!storedTouch) return;

    // Update current position
    storedTouch.currentX = touch.clientX;
    storedTouch.currentY = touch.clientY;

    this._updateInputs();
  }

  /**
   * Process touch end event
   * @param {object} touch - Touch event data
   */
  processTouchEnd(touch) {
    if (!touch) return;

    this.touches.delete(touch.identifier);
    this._updateInputs();
  }

  /**
   * Process touch cancel event
   * @param {object} touch - Touch event data
   */
  processTouchCancel(touch) {
    if (!touch) return;

    this.touches.delete(touch.identifier);
    this._updateInputs();
  }

  /**
   * Get normalized movement input vector
   * @returns {{x: number, y: number}} Movement vector (-1 to 1)
   */
  getMovementInput() {
    return { ...this.movementInput };
  }

  /**
   * Get normalized rotation input vector
   * @returns {{x: number, y: number}} Rotation vector (-1 to 1)
   */
  getRotationInput() {
    return { ...this.rotationInput };
  }

  /**
   * Get fire button state
   * @returns {boolean} True if fire button pressed
   */
  getFireInput() {
    const wasPressed = this.firePressed;
    this.firePressed = false; // Clear after reading (one-shot)
    return wasPressed;
  }

  /**
   * Set input deadzone
   * @param {number} deadzone - Minimum distance to register input
   */
  setDeadzone(deadzone) {
    this.deadzone = deadzone;
  }

  /**
   * Set maximum input distance
   * @param {number} maxDistance - Maximum distance for normalization
   */
  setMaxDistance(maxDistance) {
    this.maxDistance = maxDistance;
  }

  /**
   * Set input sensitivity
   * @param {number} sensitivity - Sensitivity multiplier
   */
  setSensitivity(sensitivity) {
    this.sensitivity = sensitivity;
  }

  /**
   * Reset all input state
   */
  reset() {
    this.touches.clear();
    this.movementInput = { x: 0, y: 0 };
    this.rotationInput = { x: 0, y: 0 };
    this.firePressed = false;
  }

  /**
   * Update input vectors based on active touches
   * @private
   */
  _updateInputs() {
    // Clear inputs if no touches
    if (this.touches.size === 0) {
      this.movementInput = { x: 0, y: 0 };
      this.rotationInput = { x: 0, y: 0 };
      return;
    }

    const touchArray = Array.from(this.touches.values());

    // First touch = movement
    if (touchArray.length > 0) {
      const touch = touchArray[0];
      this.movementInput = this._calculateInput(touch);
    }

    // Second touch = rotation
    if (touchArray.length > 1) {
      const touch = touchArray[1];
      this.rotationInput = this._calculateInput(touch);
    } else {
      this.rotationInput = { x: 0, y: 0 };
    }
  }

  /**
   * Calculate normalized input from touch delta
   * @private
   * @param {object} touch - Touch data
   * @returns {{x: number, y: number}} Normalized input vector
   */
  _calculateInput(touch) {
    const deltaX = touch.currentX - touch.startX;
    const deltaY = touch.currentY - touch.startY;

    // Calculate distance
    const distance = Math.sqrt(deltaX * deltaX + deltaY * deltaY);

    // Apply deadzone
    if (distance < this.deadzone) {
      return { x: 0, y: 0 };
    }

    // Normalize by max distance and apply sensitivity
    const normalizedDistance = Math.min(distance / this.maxDistance, 1.0);
    const scale = normalizedDistance * this.sensitivity;

    // Clamp to [-1, 1]
    const x = Math.max(-1, Math.min(1, (deltaX / distance) * scale));
    const y = Math.max(-1, Math.min(1, (deltaY / distance) * scale));

    return { x, y };
  }
}

module.exports = TouchInputService;
