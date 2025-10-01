/**
 * Barrier Collision Detector
 * High-performance collision detection system for barrier walls
 */

import { Vector3 } from '../../../core/math/Vector3.js';

/**
 * Collision Data Structure
 */
export class CollisionData {
    constructor() {
        this.hasCollision = false;
        this.impactPoint = Vector3.zero();
        this.impactNormal = Vector3.zero();
        this.impactVelocity = 0;
        this.penetrationDepth = 0;
        this.barrier = null;
        this.timestamp = Date.now();
    }
}

/**
 * Barrier Collision Detector
 * Efficient collision detection using sphere-plane intersection
 */
export class BarrierCollisionDetector {
    constructor() {
        this.collisionCount = 0;
        this.lastCollisionTime = 0;
        this.mobileOptimization = false;

        // Performance tracking
        this.checksPerSecond = 0;
        this.lastSecond = Math.floor(Date.now() / 1000);
        this.checksThisSecond = 0;

        // Collision cache for optimization
        this.collisionCache = new Map();
        this.cacheTimeout = 50; // 50ms cache timeout
    }

    /**
     * Check collision between player and barrier
     * @param {Object} player - Player object with position, velocity, radius
     * @param {Object} barrier - Barrier object
     * @returns {CollisionData} Collision information
     */
    checkBarrierCollision(player, barrier) {
        // Performance tracking
        this.trackPerformance();

        // Only check collision if barrier is active
        if (barrier.barrierState !== 'ACTIVE') {
            return this.createNoCollisionData(barrier);
        }

        // Check collision cache first (mobile optimization)
        if (this.mobileOptimization) {
            const cachedResult = this.checkCollisionCache(player, barrier);
            if (cachedResult) {
                return cachedResult;
            }
        }

        // Perform collision detection
        const collision = this.performCollisionDetection(player, barrier);

        // Cache result if using mobile optimization
        if (this.mobileOptimization && collision.hasCollision) {
            this.cacheCollisionResult(player, barrier, collision);
        }

        return collision;
    }

    /**
     * Perform the actual collision detection
     * @param {Object} player - Player object
     * @param {Object} barrier - Barrier object
     * @returns {CollisionData} Collision data
     */
    performCollisionDetection(player, barrier) {
        const collision = new CollisionData();
        collision.barrier = barrier;

        // Calculate distance from player center to barrier plane
        const playerToBarrier = player.position.subtract(barrier.position);
        const distanceToPlane = playerToBarrier.dot(barrier.normal);

        // Check if player sphere intersects with barrier plane
        const penetrationDepth = player.radius - Math.abs(distanceToPlane);

        if (penetrationDepth > 0) {
            // Collision detected
            collision.hasCollision = true;
            collision.penetrationDepth = penetrationDepth;

            // Calculate impact point (closest point on barrier to player center)
            const distanceToSurface = distanceToPlane - (distanceToPlane > 0 ? player.radius : -player.radius);
            collision.impactPoint = player.position.subtract(
                barrier.normal.multiply(distanceToSurface)
            );

            // Set impact normal (always points away from barrier)
            collision.impactNormal = distanceToPlane > 0 ? barrier.normal : barrier.normal.multiply(-1);

            // Calculate impact velocity (velocity component toward barrier)
            if (player.velocity) {
                const velocityTowardBarrier = player.velocity.dot(collision.impactNormal.multiply(-1));
                collision.impactVelocity = Math.max(0, velocityTowardBarrier);
            }

            // Additional collision validation
            if (this.validateCollisionWithinBounds(collision.impactPoint, barrier)) {
                this.collisionCount++;
                this.lastCollisionTime = Date.now();
                return collision;
            }
        }

        // No collision
        return this.createNoCollisionData(barrier);
    }

    /**
     * Validate that collision point is within barrier bounds
     * @param {Vector3} impactPoint - Collision impact point
     * @param {Object} barrier - Barrier object
     * @returns {boolean} True if collision is within barrier bounds
     */
    validateCollisionWithinBounds(impactPoint, barrier) {
        const halfSize = barrier.size.multiply(0.5);
        const localPoint = impactPoint.subtract(barrier.position);

        // Check if point is within barrier's bounding box
        return Math.abs(localPoint.x) <= halfSize.x &&
               Math.abs(localPoint.y) <= halfSize.y &&
               Math.abs(localPoint.z) <= halfSize.z;
    }

    /**
     * Create collision data for no collision
     * @param {Object} barrier - Barrier object
     * @returns {CollisionData} No collision data
     */
    createNoCollisionData(barrier) {
        const collision = new CollisionData();
        collision.barrier = barrier;
        return collision;
    }

    /**
     * Check collision cache for recent results
     * @param {Object} player - Player object
     * @param {Object} barrier - Barrier object
     * @returns {CollisionData|null} Cached collision data or null
     */
    checkCollisionCache(player, barrier) {
        const cacheKey = `${player.id || 'unknown'}_${barrier.position.toString()}`;
        const cached = this.collisionCache.get(cacheKey);

        if (cached && Date.now() - cached.timestamp < this.cacheTimeout) {
            return cached.collision;
        }

        return null;
    }

    /**
     * Cache collision result
     * @param {Object} player - Player object
     * @param {Object} barrier - Barrier object
     * @param {CollisionData} collision - Collision data to cache
     */
    cacheCollisionResult(player, barrier, collision) {
        const cacheKey = `${player.id || 'unknown'}_${barrier.position.toString()}`;

        this.collisionCache.set(cacheKey, {
            collision: collision,
            timestamp: Date.now()
        });

        // Limit cache size
        if (this.collisionCache.size > 100) {
            this.cleanupCollisionCache();
        }
    }

    /**
     * Clean up old cache entries
     */
    cleanupCollisionCache() {
        const currentTime = Date.now();
        const expiredKeys = [];

        for (let [key, entry] of this.collisionCache) {
            if (currentTime - entry.timestamp > this.cacheTimeout) {
                expiredKeys.push(key);
            }
        }

        for (let key of expiredKeys) {
            this.collisionCache.delete(key);
        }
    }

    /**
     * Check multiple barriers for collisions
     * @param {Object} player - Player object
     * @param {Object[]} barriers - Array of barriers
     * @returns {CollisionData[]} Array of collision data
     */
    checkMultipleBarrierCollisions(player, barriers) {
        const collisions = [];

        for (let barrier of barriers) {
            const collision = this.checkBarrierCollision(player, barrier);
            if (collision.hasCollision) {
                collisions.push(collision);
            }
        }

        return collisions;
    }

    /**
     * Optimized collision check using broad-phase culling
     * @param {Object} player - Player object
     * @param {Object[]} barriers - Array of barriers
     * @returns {CollisionData[]} Array of collision data
     */
    checkBarrierCollisionsOptimized(player, barriers) {
        const collisions = [];

        // Broad-phase: Quick AABB checks first
        const nearbyBarriers = this.broadPhaseBarrierCulling(player, barriers);

        // Narrow-phase: Detailed collision detection
        for (let barrier of nearbyBarriers) {
            const collision = this.checkBarrierCollision(player, barrier);
            if (collision.hasCollision) {
                collisions.push(collision);
            }
        }

        return collisions;
    }

    /**
     * Broad-phase culling to eliminate distant barriers
     * @param {Object} player - Player object
     * @param {Object[]} barriers - Array of barriers
     * @returns {Object[]} Array of nearby barriers
     */
    broadPhaseBarrierCulling(player, barriers) {
        const nearbyBarriers = [];
        const cullDistance = player.radius + 50; // Extra margin for safety

        for (let barrier of barriers) {
            // Quick distance check using barrier center
            const distance = player.position.subtract(barrier.position).magnitude();

            if (distance < cullDistance) {
                nearbyBarriers.push(barrier);
            }
        }

        return nearbyBarriers;
    }

    /**
     * Advanced collision detection with swept sphere
     * @param {Object} player - Player object
     * @param {Object} barrier - Barrier object
     * @param {number} deltaTime - Time since last update
     * @returns {CollisionData} Collision data
     */
    checkSweptSphereCollision(player, barrier, deltaTime) {
        if (!player.velocity || player.velocity.magnitude() === 0) {
            return this.checkBarrierCollision(player, barrier);
        }

        // Calculate player movement ray
        const startPosition = player.position;
        const endPosition = player.position.add(player.velocity.multiply(deltaTime));
        const movement = endPosition.subtract(startPosition);

        // Check collision along movement path
        const steps = Math.ceil(movement.magnitude() / (player.radius * 0.5));
        const stepSize = 1.0 / steps;

        for (let i = 0; i <= steps; i++) {
            const testPosition = startPosition.add(movement.multiply(i * stepSize));
            const testPlayer = { ...player, position: testPosition };

            const collision = this.checkBarrierCollision(testPlayer, barrier);
            if (collision.hasCollision) {
                // Adjust impact point for swept collision
                collision.impactPoint = testPosition;
                return collision;
            }
        }

        return this.createNoCollisionData(barrier);
    }

    /**
     * Track performance metrics
     */
    trackPerformance() {
        const currentSecond = Math.floor(Date.now() / 1000);

        if (currentSecond !== this.lastSecond) {
            this.checksPerSecond = this.checksThisSecond;
            this.checksThisSecond = 0;
            this.lastSecond = currentSecond;
        }

        this.checksThisSecond++;
    }

    /**
     * Get collision detection statistics
     * @returns {Object} Performance statistics
     */
    getStatistics() {
        return {
            totalCollisions: this.collisionCount,
            checksPerSecond: this.checksPerSecond,
            lastCollisionTime: this.lastCollisionTime,
            cacheSize: this.collisionCache.size,
            mobileOptimization: this.mobileOptimization
        };
    }

    /**
     * Set mobile optimization mode
     * @param {boolean} enabled - Enable mobile optimization
     */
    setMobileOptimization(enabled) {
        this.mobileOptimization = enabled;

        if (enabled) {
            this.cacheTimeout = 100; // Longer cache timeout for mobile
        } else {
            this.cacheTimeout = 50;
            this.collisionCache.clear(); // Clear cache when disabling
        }
    }

    /**
     * Reset statistics
     */
    resetStatistics() {
        this.collisionCount = 0;
        this.lastCollisionTime = 0;
        this.checksPerSecond = 0;
        this.checksThisSecond = 0;
        this.lastSecond = Math.floor(Date.now() / 1000);
    }

    /**
     * Cleanup and destroy the collision detector
     */
    destroy() {
        this.collisionCache.clear();
        this.resetStatistics();
        console.log('Barrier Collision Detector destroyed');
    }
}