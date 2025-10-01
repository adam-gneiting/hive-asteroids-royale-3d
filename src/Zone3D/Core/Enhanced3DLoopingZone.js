/**
 * Enhanced 3D Looping Zone System - Core Controller
 * Manages zone state transitions, portal coordination, and barrier integration
 */

import { Vector3 } from '../../../core/math/Vector3.js';
import { ZoneStateMachine } from './ZoneStateMachine.js';
import { SixDirectionalPortalManager } from '../Portal/SixDirectionalPortalManager.js';
import { DynamicBarrierManager } from '../Barrier/DynamicBarrierManager.js';
import { ZoneVisualizationManager } from '../Visual/ZoneVisualizationManager.js';

/**
 * Zone State Enumeration
 */
export const ZoneState = {
    STABLE: 'STABLE',           // Zone static, full portal functionality
    COUNTDOWN: 'COUNTDOWN',     // Warning phase, portals active with warnings
    SHRINKING: 'SHRINKING',     // Zone contracting, barriers active
    TRANSITIONING: 'TRANSITIONING' // Brief state transition period
};

/**
 * Zone Configuration Structure
 */
export class ZoneConfiguration {
    constructor() {
        this.currentState = ZoneState.STABLE;
        this.currentRadius = 100.0;
        this.currentHeight = 50.0;
        this.targetRadius = 50.0;
        this.targetHeight = 25.0;
        this.shrinkSpeed = 5.0;
        this.countdownDuration = 10.0;
        this.warpEnabled = true;
    }
}

/**
 * Damage Configuration Structure
 */
export class DamageConfiguration {
    constructor() {
        this.damagePerSecond = 10.0;
        this.barrierCollisionDamage = 25.0;
        this.damageMultiplier = 1.5;
        this.zoneType = 'ZONE_DAMAGE';
        this.barrierType = 'BARRIER_DAMAGE';
    }
}

/**
 * Performance Settings Structure
 */
export class PerformanceSettings {
    constructor() {
        this.updateFrequency = 60.0;
        this.maxSimultaneousEffects = 10;
        this.enableMobileOptimization = true;
        this.visualEffectLOD = 'MEDIUM';
    }
}

/**
 * Enhanced 3D Looping Zone Controller
 * Main class that orchestrates the entire zone system
 */
export class Enhanced3DLoopingZone {
    constructor() {
        this.config = new ZoneConfiguration();
        this.damageConfig = new DamageConfiguration();
        this.performanceSettings = new PerformanceSettings();

        this.center = Vector3.zero();
        this.lastUpdateTime = 0;

        // Initialize subsystems
        this.stateMachine = new ZoneStateMachine(this);
        this.portalManager = new SixDirectionalPortalManager();
        this.barrierManager = new DynamicBarrierManager();
        this.visualManager = new ZoneVisualizationManager();

        // Event handlers
        this.onStateChanged = null;
        this.onPortalTransition = null;
        this.onBarrierCollision = null;
        this.onZoneDamage = null;

        this.initialize();
    }

    /**
     * Initialize the zone system
     */
    initialize() {
        // Setup initial zone geometry
        this.updateZoneGeometry();

        // Initialize all subsystems
        this.portalManager.initialize(this.center, this.config.currentRadius, this.config.currentHeight);
        this.barrierManager.initialize(this.center, this.config.currentRadius, this.config.currentHeight);
        this.visualManager.initialize();

        // Setup state machine
        this.stateMachine.initialize(ZoneState.STABLE);

        console.log('Enhanced 3D Looping Zone initialized');
    }

    /**
     * Main update loop
     * @param {number} deltaTime - Time since last update
     */
    update(deltaTime) {
        this.lastUpdateTime += deltaTime;

        // Update state machine
        this.stateMachine.update(deltaTime);

        // Update zone geometry if shrinking
        if (this.config.currentState === ZoneState.SHRINKING) {
            this.updateShrinking(deltaTime);
        }

        // Update subsystems
        this.portalManager.update(deltaTime, this.config.currentState);
        this.barrierManager.update(deltaTime, this.config.currentState);
        this.visualManager.update(deltaTime, this.config);

        // Process zone damage for players outside safe area
        this.processZoneDamage(deltaTime);
    }

    /**
     * Update zone shrinking logic
     * @param {number} deltaTime - Time since last update
     */
    updateShrinking(deltaTime) {
        const shrinkAmount = this.config.shrinkSpeed * deltaTime;
        let shrinkingComplete = true;

        // Shrink radius
        if (this.config.currentRadius > this.config.targetRadius) {
            this.config.currentRadius = Math.max(
                this.config.currentRadius - shrinkAmount,
                this.config.targetRadius
            );
            shrinkingComplete = false;
        }

        // Shrink height
        if (this.config.currentHeight > this.config.targetHeight) {
            this.config.currentHeight = Math.max(
                this.config.currentHeight - shrinkAmount,
                this.config.targetHeight
            );
            shrinkingComplete = false;
        }

        // Update geometry if zone changed
        if (!shrinkingComplete) {
            this.updateZoneGeometry();
        }

        // Check if shrinking is complete
        if (shrinkingComplete) {
            this.stateMachine.requestStateTransition(ZoneState.TRANSITIONING);
        }
    }

    /**
     * Update zone geometry for all subsystems
     */
    updateZoneGeometry() {
        this.portalManager.updatePortalPositions(
            this.config.currentRadius,
            this.config.currentHeight,
            this.center
        );

        this.barrierManager.updateBarrierPositions(
            this.config.currentRadius,
            this.config.currentHeight,
            this.center
        );
    }

    /**
     * Process zone damage for players outside safe area
     * @param {number} deltaTime - Time since last update
     */
    processZoneDamage(deltaTime) {
        // This would be called by the game's player manager
        // For now, we provide the interface for external systems
    }

    /**
     * Calculate 3D distance from zone safe area
     * @param {Vector3} position - Player position
     * @returns {number} Distance outside safe zone (0 if inside)
     */
    calculate3DDistanceFromZone(position) {
        // Calculate horizontal distance from center
        const horizontalOffset = Math.sqrt(
            Math.pow(position.x - this.center.x, 2) +
            Math.pow(position.z - this.center.z, 2)
        );

        // Calculate vertical distance from center
        const verticalDistance = Math.abs(position.y - this.center.y);

        // Check if outside cylindrical safe zone
        const horizontalExcess = Math.max(0, horizontalOffset - this.config.currentRadius);
        const verticalExcess = Math.max(0, verticalDistance - this.config.currentHeight);

        // Return 3D distance outside safe zone
        if (horizontalExcess > 0 || verticalExcess > 0) {
            return Math.sqrt(horizontalExcess * horizontalExcess + verticalExcess * verticalExcess);
        }

        return 0;
    }

    /**
     * Check if a position is inside the safe zone
     * @param {Vector3} position - Position to check
     * @returns {boolean} True if inside safe zone
     */
    isPositionInSafeZone(position) {
        return this.calculate3DDistanceFromZone(position) === 0;
    }

    /**
     * Get zone damage at position
     * @param {Vector3} position - Player position
     * @returns {number} Damage per second at this position
     */
    getZoneDamageAtPosition(position) {
        const distance = this.calculate3DDistanceFromZone(position);

        if (distance === 0) {
            return 0;
        }

        // Distance-based damage scaling
        const baseDamage = this.damageConfig.damagePerSecond;
        const scaledDamage = baseDamage * (1 + distance * this.damageConfig.damageMultiplier / 100);

        return scaledDamage;
    }

    /**
     * Handle player portal transition
     * @param {Object} player - Player object
     * @param {Object} portal - Portal object
     * @returns {Vector3} Exit position
     */
    handlePortalTransition(player, portal) {
        if (!this.config.warpEnabled || !this.portalManager.isPortalActive(portal.type)) {
            return null;
        }

        const exitPosition = this.portalManager.calculateExitPosition(portal, player.position);

        if (this.onPortalTransition) {
            this.onPortalTransition(player, portal, exitPosition);
        }

        return exitPosition;
    }

    /**
     * Process barrier collisions for a player
     * @param {Object} player - Player object
     * @param {number} deltaTime - Time since last update
     * @returns {Object} Collision result data
     */
    processBarrierCollisions(player, deltaTime) {
        const result = this.barrierManager.processPlayerCollisions(player, deltaTime);

        if (result.collisionCount > 0 && this.onBarrierCollision) {
            this.onBarrierCollision(player, result);
        }

        return result;
    }

    /**
     * Start countdown phase
     * @param {number} duration - Countdown duration in seconds
     */
    startCountdown(duration = null) {
        if (duration !== null) {
            this.config.countdownDuration = duration;
        }

        this.stateMachine.requestStateTransition(ZoneState.COUNTDOWN);
    }

    /**
     * Start shrinking phase
     * @param {number} targetRadius - Target radius
     * @param {number} targetHeight - Target height
     * @param {number} shrinkSpeed - Shrinking speed
     */
    startShrinking(targetRadius = null, targetHeight = null, shrinkSpeed = null) {
        if (targetRadius !== null) {
            this.config.targetRadius = targetRadius;
        }
        if (targetHeight !== null) {
            this.config.targetHeight = targetHeight;
        }
        if (shrinkSpeed !== null) {
            this.config.shrinkSpeed = shrinkSpeed;
        }

        this.stateMachine.requestStateTransition(ZoneState.SHRINKING);
    }

    /**
     * Reset zone to stable state
     */
    resetToStable() {
        this.stateMachine.requestStateTransition(ZoneState.STABLE);
    }

    /**
     * Update zone center position
     * @param {Vector3} newCenter - New center position
     */
    setZoneCenter(newCenter) {
        this.center = newCenter.clone();
        this.updateZoneGeometry();
    }

    /**
     * Set zone dimensions
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     */
    setZoneDimensions(radius, height) {
        this.config.currentRadius = radius;
        this.config.currentHeight = height;
        this.updateZoneGeometry();
    }

    /**
     * Get current zone state information
     * @returns {Object} Zone state data
     */
    getZoneState() {
        return {
            state: this.config.currentState,
            radius: this.config.currentRadius,
            height: this.config.currentHeight,
            center: this.center.clone(),
            warpEnabled: this.config.warpEnabled,
            activePortals: this.portalManager.getActivePortalCount(),
            activeBarriers: this.barrierManager.getActiveBarrierCount(),
            timeInState: this.stateMachine.getTimeInCurrentState()
        };
    }

    /**
     * Get performance metrics
     * @returns {Object} Performance data
     */
    getPerformanceMetrics() {
        return {
            updateFrequency: this.performanceSettings.updateFrequency,
            activeEffects: this.visualManager.getActiveEffectCount(),
            lastUpdateTime: this.lastUpdateTime,
            memoryUsage: this.getMemoryUsage()
        };
    }

    /**
     * Get memory usage estimation
     * @returns {Object} Memory usage data
     */
    getMemoryUsage() {
        return {
            portalSystem: this.portalManager.getMemoryUsage(),
            barrierSystem: this.barrierManager.getMemoryUsage(),
            visualSystem: this.visualManager.getMemoryUsage(),
            total: 0 // Would be calculated in real implementation
        };
    }

    /**
     * Enable/disable mobile optimizations
     * @param {boolean} enabled - Enable mobile optimizations
     */
    setMobileOptimization(enabled) {
        this.performanceSettings.enableMobileOptimization = enabled;
        this.visualManager.setMobileOptimization(enabled);
        this.portalManager.setMobileOptimization(enabled);
        this.barrierManager.setMobileOptimization(enabled);
    }

    /**
     * Set visual effect quality level
     * @param {string} level - Quality level ('LOW', 'MEDIUM', 'HIGH')
     */
    setVisualEffectLOD(level) {
        this.performanceSettings.visualEffectLOD = level;
        this.visualManager.setLODLevel(level);
    }

    /**
     * Cleanup and destroy the zone system
     */
    destroy() {
        this.stateMachine.destroy();
        this.portalManager.destroy();
        this.barrierManager.destroy();
        this.visualManager.destroy();

        console.log('Enhanced 3D Looping Zone destroyed');
    }
}