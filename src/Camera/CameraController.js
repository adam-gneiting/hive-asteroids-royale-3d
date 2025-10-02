/**
 * CameraController - Week 2 Day 3-4
 * TDD Implementation - GREEN Phase
 *
 * Features:
 * - Camera follow with configurable offset
 * - Smooth interpolation (lerp-based)
 * - Follows player rotation (camera looks where ship faces)
 */

class CameraController {
  constructor(config = {}) {
    this.camera = config.camera || null;
    this.target = config.target || null;

    // Follow configuration
    this.followOffset = { x: 0, y: 5, z: -10 }; // Default offset behind and above
    this.followSpeed = 100.0; // Instant camera tracking (lerp factor = 1.0 at 60fps)
  }

  /**
   * Set the target to follow
   * @param {object} target - Transform to follow
   */
  setTarget(target) {
    this.target = target;
  }

  /**
   * Set camera follow offset
   * @param {object} offset - Offset vector {x, y, z}
   */
  setFollowOffset(offset) {
    this.followOffset = { ...offset };
  }

  /**
   * Set follow speed for smoothing
   * @param {number} speed - Lerp speed (higher = faster)
   */
  setFollowSpeed(speed) {
    if (speed > 0) {
      this.followSpeed = speed;
    }
  }


  /**
   * Update camera position and rotation
   * @param {number} deltaTime - Time since last frame in seconds
   */
  update(deltaTime) {
    if (!this.camera || !this.target) {
      return;
    }

    // Calculate target position with offset
    const targetPosition = {
      x: this.target.position.x + this.followOffset.x,
      y: this.target.position.y + this.followOffset.y,
      z: this.target.position.z + this.followOffset.z
    };

    // Smooth camera follow using lerp
    // Clamp lerp factor to allow instant positioning at high speeds
    const lerpFactor = Math.min(1.0, this.followSpeed * deltaTime);

    this.camera.transform.position.x = this._lerp(
      this.camera.transform.position.x,
      targetPosition.x,
      lerpFactor
    );
    this.camera.transform.position.y = this._lerp(
      this.camera.transform.position.y,
      targetPosition.y,
      lerpFactor
    );
    this.camera.transform.position.z = this._lerp(
      this.camera.transform.position.z,
      targetPosition.z,
      lerpFactor
    );

    // Camera rotation follows player rotation
    // Copy player's rotation to camera
    this.camera.transform.rotation.x = this.target.rotation.x;
    this.camera.transform.rotation.y = this.target.rotation.y;
    this.camera.transform.rotation.z = this.target.rotation.z;
    this.camera.transform.rotation.w = this.target.rotation.w;
  }

  /**
   * Linear interpolation helper
   * @private
   * @param {number} start - Start value
   * @param {number} end - End value
   * @param {number} t - Interpolation factor (0-1)
   * @returns {number} Interpolated value
   */
  _lerp(start, end, t) {
    return start + (end - start) * t;
  }

}

module.exports = CameraController;
