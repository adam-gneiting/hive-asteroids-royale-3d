/**
 * Dynamic Barrier Manager
 * Manages barrier collision detection, damage application, and physics rebound
 */

import { Vector3 } from '../../../core/math/Vector3.js';
import { BarrierCollisionDetector } from './BarrierCollisionDetector.js';
import { DamageApplicationSystem } from './DamageApplicationSystem.js';

/**
 * Barrier State Enumeration
 */
export const BarrierState = {
    DISABLED: 'DISABLED',   // Barriers inactive, portals functional
    COUNTDOWN: 'COUNTDOWN', // Barriers visible but passable, warnings active
    ACTIVE: 'ACTIVE'        // Barriers solid, cause damage and rebound
};

/**
 * Barrier Wall Structure
 */
export class BarrierWall {
    constructor() {
        this.position = Vector3.zero();
        this.normal = Vector3.zero();
        this.size = Vector3.zero();
        this.barrierState = BarrierState.DISABLED;
        this.countdownStartTime = 0;
        this.damagePerSecond = 25.0;
        this.reboundForce = 50.0;
        this.collisionMesh = null;
        this.visualEffects = null;
    }
}

/**
 * Dynamic Barrier Manager
 * Handles six barriers around the zone with collision detection and damage
 */
export class DynamicBarrierManager {
    constructor() {
        this.barriers = [];
        this.collisionDetector = new BarrierCollisionDetector();
        this.damageSystem = new DamageApplicationSystem();

        this.isInitialized = false;
        this.mobileOptimization = false;

        // Performance tracking
        this.lastCollisionCheck = 0;
        this.collisionCheckFrequency = 60.0; // Hz
        this.activeCollisions = new Map();

        // Events
        this.onBarrierCollision = null;
        this.onBarrierDamage = null;
        this.onBarrierStateChange = null;
    }

    /**
     * Initialize the barrier system
     * @param {Vector3} center - Zone center position
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     */
    initialize(center, radius, height) {
        this.createBarrierWalls(center, radius, height);
        this.setupCollisionMeshes();
        this.isInitialized = true;

        console.log('Dynamic Barrier Manager initialized');
    }

    /**
     * Create six barrier walls around the zone
     * @param {Vector3} center - Zone center
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     */
    createBarrierWalls(center, radius, height) {
        this.barriers = [];

        // East wall
        const eastBarrier = new BarrierWall();
        eastBarrier.position = new Vector3(center.x + radius, center.y, center.z);
        eastBarrier.normal = new Vector3(-1, 0, 0);
        eastBarrier.size = new Vector3(5, height * 2, radius * 2);
        this.barriers.push(eastBarrier);

        // West wall
        const westBarrier = new BarrierWall();
        westBarrier.position = new Vector3(center.x - radius, center.y, center.z);
        westBarrier.normal = new Vector3(1, 0, 0);
        westBarrier.size = new Vector3(5, height * 2, radius * 2);
        this.barriers.push(westBarrier);

        // Top wall
        const topBarrier = new BarrierWall();
        topBarrier.position = new Vector3(center.x, center.y + height, center.z);
        topBarrier.normal = new Vector3(0, -1, 0);
        topBarrier.size = new Vector3(radius * 2, 5, radius * 2);
        this.barriers.push(topBarrier);

        // Bottom wall
        const bottomBarrier = new BarrierWall();
        bottomBarrier.position = new Vector3(center.x, center.y - height, center.z);
        bottomBarrier.normal = new Vector3(0, 1, 0);
        bottomBarrier.size = new Vector3(radius * 2, 5, radius * 2);
        this.barriers.push(bottomBarrier);

        // North wall
        const northBarrier = new BarrierWall();
        northBarrier.position = new Vector3(center.x, center.y, center.z + radius);
        northBarrier.normal = new Vector3(0, 0, -1);
        northBarrier.size = new Vector3(radius * 2, height * 2, 5);
        this.barriers.push(northBarrier);

        // South wall
        const southBarrier = new BarrierWall();
        southBarrier.position = new Vector3(center.x, center.y, center.z - radius);
        southBarrier.normal = new Vector3(0, 0, 1);
        southBarrier.size = new Vector3(radius * 2, height * 2, 5);
        this.barriers.push(southBarrier);
    }

    /**
     * Setup collision meshes for barriers
     */
    setupCollisionMeshes() {
        for (let barrier of this.barriers) {
            barrier.collisionMesh = this.createCollisionMesh(barrier);
        }
    }

    /**
     * Create collision mesh for a barrier
     * @param {BarrierWall} barrier - Barrier to create mesh for
     * @returns {Object} Collision mesh data
     */
    createCollisionMesh(barrier) {
        return {
            position: barrier.position.clone(),
            normal: barrier.normal.clone(),
            size: barrier.size.clone(),
            bounds: this.calculateBarrierBounds(barrier)
        };
    }

    /**
     * Calculate barrier bounding box
     * @param {BarrierWall} barrier - Barrier to calculate bounds for
     * @returns {Object} Bounding box data
     */
    calculateBarrierBounds(barrier) {
        const halfSize = barrier.size.multiply(0.5);

        return {
            min: barrier.position.subtract(halfSize),
            max: barrier.position.add(halfSize)
        };
    }

    /**
     * Update barrier positions
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     * @param {Vector3} center - Zone center
     */
    updateBarrierPositions(radius, height, center) {
        if (this.barriers.length !== 6) {
            this.createBarrierWalls(center, radius, height);
            this.setupCollisionMeshes();
            return;
        }

        // Update existing barriers
        this.barriers[0].position = new Vector3(center.x + radius, center.y, center.z); // East
        this.barriers[1].position = new Vector3(center.x - radius, center.y, center.z); // West
        this.barriers[2].position = new Vector3(center.x, center.y + height, center.z); // Top
        this.barriers[3].position = new Vector3(center.x, center.y - height, center.z); // Bottom
        this.barriers[4].position = new Vector3(center.x, center.y, center.z + radius); // North
        this.barriers[5].position = new Vector3(center.x, center.y, center.z - radius); // South

        // Update sizes
        for (let i = 0; i < 6; i++) {
            const barrier = this.barriers[i];
            if (i < 2) { // East/West walls
                barrier.size = new Vector3(5, height * 2, radius * 2);
            } else if (i < 4) { // Top/Bottom walls
                barrier.size = new Vector3(radius * 2, 5, radius * 2);
            } else { // North/South walls
                barrier.size = new Vector3(radius * 2, height * 2, 5);
            }
        }

        // Update collision meshes
        this.setupCollisionMeshes();
    }

    /**
     * Update barrier system
     * @param {number} deltaTime - Time since last update
     * @param {string} zoneState - Current zone state
     */
    update(deltaTime, zoneState) {
        // Update barrier states based on zone state
        this.updateBarrierStates(zoneState);

        // Update visual effects
        this.updateBarrierEffects(deltaTime);

        // Clean up old collision data
        this.cleanupOldCollisions();
    }

    /**
     * Update barrier states based on zone state
     * @param {string} zoneState - Current zone state
     */
    updateBarrierStates(zoneState) {
        const newState = this.getBarrierStateFromZoneState(zoneState);

        for (let barrier of this.barriers) {
            if (barrier.barrierState !== newState) {
                const oldState = barrier.barrierState;
                barrier.barrierState = newState;

                if (newState === BarrierState.COUNTDOWN) {
                    barrier.countdownStartTime = Date.now();
                }

                // Trigger state change event
                if (this.onBarrierStateChange) {
                    this.onBarrierStateChange(barrier, oldState, newState);
                }
            }
        }
    }

    /**
     * Get barrier state from zone state
     * @param {string} zoneState - Zone state
     * @returns {string} Barrier state
     */
    getBarrierStateFromZoneState(zoneState) {
        switch (zoneState) {
            case 'STABLE':
                return BarrierState.DISABLED;
            case 'COUNTDOWN':
                return BarrierState.COUNTDOWN;
            case 'SHRINKING':
                return BarrierState.ACTIVE;
            default:
                return BarrierState.DISABLED;
        }
    }

    /**
     * Process player collisions with barriers
     * @param {Object} player - Player object
     * @param {number} deltaTime - Time since last update
     * @returns {Object} Collision result data
     */
    processPlayerCollisions(player, deltaTime) {
        const collisions = [];
        let totalDamage = 0;

        // Check collisions with all barriers
        for (let barrier of this.barriers) {
            const collision = this.collisionDetector.checkBarrierCollision(player, barrier);

            if (collision.hasCollision) {
                collisions.push(collision);

                // Apply damage
                const damage = this.damageSystem.applyBarrierDamage(player, collision, deltaTime);
                totalDamage += damage;

                // Apply rebound physics
                this.applyBarrierRebound(player, collision);

                // Track collision
                this.trackCollision(player, collision);

                // Trigger collision event
                if (this.onBarrierCollision) {
                    this.onBarrierCollision(player, collision);
                }

                // Break if player is eliminated
                if (player.health <= 0) {
                    break;
                }
            }
        }

        return {
            collisionCount: collisions.length,
            totalDamage: totalDamage,
            collisions: collisions
        };
    }

    /**
     * Apply barrier rebound physics
     * @param {Object} player - Player object
     * @param {Object} collision - Collision data
     */
    applyBarrierRebound(player, collision) {
        // Calculate rebound force based on impact velocity and barrier properties
        const reboundMagnitude = collision.barrier.reboundForce *
                               Math.min(collision.impactVelocity / 5.0, 2.0);

        // Apply rebound force in the direction of the barrier normal
        const reboundForce = collision.impactNormal.multiply(reboundMagnitude);

        // Also apply position correction to prevent penetration
        const correctionForce = collision.impactNormal.multiply(
            collision.penetrationDepth * 10.0
        );

        const totalForce = reboundForce.add(correctionForce);

        // Apply force to player
        if (player.applyForce) {
            player.applyForce(totalForce);
        } else if (player.velocity) {
            player.velocity = player.velocity.add(totalForce.multiply(0.1));
        }
    }

    /**
     * Track collision for analytics
     * @param {Object} player - Player object
     * @param {Object} collision - Collision data
     */
    trackCollision(player, collision) {
        const collisionId = `${player.id || 'unknown'}_${Date.now()}`;

        this.activeCollisions.set(collisionId, {
            playerId: player.id || 'unknown',
            barrier: collision.barrier,
            timestamp: Date.now(),
            impactVelocity: collision.impactVelocity,
            penetrationDepth: collision.penetrationDepth
        });
    }

    /**
     * Clean up old collision data
     */
    cleanupOldCollisions() {
        const currentTime = Date.now();
        const expiredCollisions = [];

        for (let [id, collision] of this.activeCollisions) {
            if (currentTime - collision.timestamp > 5000) { // 5 seconds
                expiredCollisions.push(id);
            }
        }

        for (let id of expiredCollisions) {
            this.activeCollisions.delete(id);
        }
    }

    /**
     * Update barrier visual effects
     * @param {number} deltaTime - Time since last update
     */
    updateBarrierEffects(deltaTime) {
        if (this.mobileOptimization) {
            // Reduced effect updates for mobile
            if (Date.now() - this.lastUpdateTime < 33) return; // 30 FPS
        }

        for (let barrier of this.barriers) {
            if (barrier.visualEffects) {
                barrier.visualEffects.update(deltaTime, barrier.barrierState);
            }
        }

        this.lastUpdateTime = Date.now();
    }

    /**
     * Set barriers state
     * @param {string} state - Barrier state
     */
    setBarriersState(state) {
        for (let barrier of this.barriers) {
            const oldState = barrier.barrierState;
            barrier.barrierState = state;

            if (state === BarrierState.COUNTDOWN) {
                barrier.countdownStartTime = Date.now();
            }

            // Trigger state change event
            if (this.onBarrierStateChange) {
                this.onBarrierStateChange(barrier, oldState, state);
            }
        }
    }

    /**
     * Get count of active barriers
     * @returns {number} Number of active barriers
     */
    getActiveBarrierCount() {
        return this.barriers.filter(b => b.barrierState === BarrierState.ACTIVE).length;
    }

    /**
     * Get barriers by state
     * @param {string} state - Barrier state
     * @returns {BarrierWall[]} Barriers in the specified state
     */
    getBarriersByState(state) {
        return this.barriers.filter(b => b.barrierState === state);
    }

    /**
     * Check if player is inside barrier boundary (safe zone)
     * @param {Object} player - Player object
     * @param {Vector3} zoneCenter - Zone center
     * @param {number} zoneRadius - Zone radius
     * @param {number} zoneHeight - Zone height
     * @returns {boolean} True if player is inside safe zone
     */
    isPlayerInsideBarriers(player, zoneCenter, zoneRadius, zoneHeight) {
        const horizontalDistance = Math.sqrt(
            Math.pow(player.position.x - zoneCenter.x, 2) +
            Math.pow(player.position.z - zoneCenter.z, 2)
        );
        const verticalDistance = Math.abs(player.position.y - zoneCenter.y);

        return horizontalDistance < zoneRadius && verticalDistance < zoneHeight;
    }

    /**
     * Get barrier system status
     * @returns {Object} Status information
     */
    getStatus() {
        return {
            isInitialized: this.isInitialized,
            barrierCount: this.barriers.length,
            activeBarriers: this.getActiveBarrierCount(),
            disabledBarriers: this.getBarriersByState(BarrierState.DISABLED).length,
            countdownBarriers: this.getBarriersByState(BarrierState.COUNTDOWN).length,
            activeCollisions: this.activeCollisions.size,
            barriers: this.barriers.map((barrier, index) => ({
                index: index,
                state: barrier.barrierState,
                position: barrier.position.toString(),
                normal: barrier.normal.toString(),
                size: barrier.size.toString()
            }))
        };
    }

    /**
     * Get memory usage estimation
     * @returns {Object} Memory usage data
     */
    getMemoryUsage() {
        return {
            barriers: this.barriers.length,
            activeCollisions: this.activeCollisions.size,
            estimatedBytes: (this.barriers.length * 1024) + (this.activeCollisions.size * 256)
        };
    }

    /**
     * Set mobile optimization
     * @param {boolean} enabled - Enable mobile optimization
     */
    setMobileOptimization(enabled) {
        this.mobileOptimization = enabled;

        if (enabled) {
            // Reduce collision check frequency for mobile
            this.collisionCheckFrequency = 30.0; // 30 Hz instead of 60 Hz
        } else {
            this.collisionCheckFrequency = 60.0;
        }
    }

    /**
     * Cleanup and destroy the barrier manager
     */
    destroy() {
        // Clear active collisions
        this.activeCollisions.clear();

        // Clear barriers
        this.barriers = [];

        // Destroy subsystems
        if (this.collisionDetector) {
            this.collisionDetector.destroy();
        }

        if (this.damageSystem) {
            this.damageSystem.destroy();
        }

        // Reset state
        this.isInitialized = false;

        console.log('Dynamic Barrier Manager destroyed');
    }
}