/**
 * Damage Application System
 * Handles velocity-based damage calculation and application for barrier collisions
 */

/**
 * Damage Type Enumeration
 */
export const DamageType = {
    ZONE_DAMAGE: 'ZONE_DAMAGE',
    BARRIER_DAMAGE: 'BARRIER_DAMAGE',
    COLLISION_DAMAGE: 'COLLISION_DAMAGE'
};

/**
 * Damage Event Structure
 */
export class DamageEvent {
    constructor() {
        this.playerId = null;
        this.damageAmount = 0;
        this.damageType = DamageType.BARRIER_DAMAGE;
        this.source = null;
        this.timestamp = Date.now();
        this.impactVelocity = 0;
        this.penetrationDepth = 0;
        this.velocityMultiplier = 1.0;
    }
}

/**
 * Damage Application System
 * Calculates and applies damage with velocity-based scaling
 */
export class DamageApplicationSystem {
    constructor() {
        this.damageEvents = [];
        this.maxDamageEvents = 1000;
        this.mobileOptimization = false;

        // Damage configuration
        this.config = {
            baseDamagePerSecond: 25.0,
            maxVelocityMultiplier: 3.0,
            velocityThreshold: 10.0,
            penetrationDamageScale: 2.0,
            minimumDamage: 1.0,
            damageReduction: {
                armor: 0.0,
                shield: 0.0
            }
        };

        // Performance tracking
        this.damageCalculationsPerSecond = 0;
        this.lastSecond = Math.floor(Date.now() / 1000);
        this.calculationsThisSecond = 0;
    }

    /**
     * Apply barrier damage to player
     * @param {Object} player - Player object
     * @param {Object} collision - Collision data
     * @param {number} deltaTime - Time since last update
     * @returns {number} Remaining player health
     */
    applyBarrierDamage(player, collision, deltaTime) {
        // Track performance
        this.trackPerformance();

        // Calculate damage
        const damageEvent = this.calculateBarrierDamage(player, collision, deltaTime);

        // Apply damage to player
        const finalDamage = this.applyDamageReduction(damageEvent.damageAmount, player);
        const remainingHealth = player.takeDamage(finalDamage, damageEvent.damageType);

        // Record damage event
        damageEvent.playerId = player.id || 'unknown';
        damageEvent.damageAmount = finalDamage;
        this.recordDamageEvent(damageEvent);

        return remainingHealth;
    }

    /**
     * Calculate barrier damage based on collision data
     * @param {Object} player - Player object
     * @param {Object} collision - Collision data
     * @param {number} deltaTime - Time since last update
     * @returns {DamageEvent} Damage event data
     */
    calculateBarrierDamage(player, collision, deltaTime) {
        const damageEvent = new DamageEvent();
        damageEvent.source = collision.barrier;
        damageEvent.impactVelocity = collision.impactVelocity;
        damageEvent.penetrationDepth = collision.penetrationDepth;

        // Base damage per second from barrier
        const baseDamage = collision.barrier.damagePerSecond * deltaTime;

        // Calculate velocity-based multiplier
        const velocityMultiplier = this.calculateVelocityMultiplier(collision.impactVelocity);
        damageEvent.velocityMultiplier = velocityMultiplier;

        // Calculate penetration-based multiplier
        const penetrationMultiplier = this.calculatePenetrationMultiplier(collision.penetrationDepth);

        // Total damage calculation
        const totalDamage = baseDamage * velocityMultiplier * penetrationMultiplier;

        // Ensure minimum damage
        damageEvent.damageAmount = Math.max(totalDamage, this.config.minimumDamage);

        return damageEvent;
    }

    /**
     * Calculate velocity-based damage multiplier
     * @param {number} impactVelocity - Impact velocity magnitude
     * @returns {number} Velocity multiplier (1.0 to maxVelocityMultiplier)
     */
    calculateVelocityMultiplier(impactVelocity) {
        if (impactVelocity <= 0) {
            return 1.0;
        }

        // Linear scaling from 1.0 to maxVelocityMultiplier
        const normalizedVelocity = impactVelocity / this.config.velocityThreshold;
        const multiplier = 1.0 + (normalizedVelocity * (this.config.maxVelocityMultiplier - 1.0));

        // Clamp to maximum
        return Math.min(multiplier, this.config.maxVelocityMultiplier);
    }

    /**
     * Calculate penetration-based damage multiplier
     * @param {number} penetrationDepth - How deep the player has penetrated the barrier
     * @returns {number} Penetration multiplier
     */
    calculatePenetrationMultiplier(penetrationDepth) {
        if (penetrationDepth <= 0) {
            return 1.0;
        }

        // Higher penetration = more damage
        return 1.0 + (penetrationDepth * this.config.penetrationDamageScale);
    }

    /**
     * Apply damage reduction based on player armor/shields
     * @param {number} damage - Base damage amount
     * @param {Object} player - Player object
     * @returns {number} Final damage after reduction
     */
    applyDamageReduction(damage, player) {
        let finalDamage = damage;

        // Apply armor reduction
        if (player.armor && player.armor > 0) {
            const armorReduction = Math.min(player.armor * 0.1, damage * 0.5);
            finalDamage -= armorReduction;

            // Reduce armor durability
            player.armor = Math.max(0, player.armor - armorReduction * 0.1);
        }

        // Apply shield reduction
        if (player.shield && player.shield > 0) {
            const shieldAbsorption = Math.min(player.shield, finalDamage * 0.8);
            finalDamage -= shieldAbsorption;
            player.shield -= shieldAbsorption;
        }

        return Math.max(finalDamage, this.config.minimumDamage);
    }

    /**
     * Calculate zone damage for players outside safe area
     * @param {Object} player - Player object
     * @param {number} distanceFromZone - Distance outside safe zone
     * @param {number} deltaTime - Time since last update
     * @returns {number} Zone damage amount
     */
    calculateZoneDamage(player, distanceFromZone, deltaTime) {
        if (distanceFromZone <= 0) {
            return 0;
        }

        // Base zone damage scales with distance
        const baseDamage = this.config.baseDamagePerSecond * deltaTime;
        const distanceMultiplier = 1.0 + (distanceFromZone / 100.0);

        const totalDamage = baseDamage * distanceMultiplier;

        // Record zone damage event
        const damageEvent = new DamageEvent();
        damageEvent.playerId = player.id || 'unknown';
        damageEvent.damageType = DamageType.ZONE_DAMAGE;
        damageEvent.damageAmount = totalDamage;
        damageEvent.source = 'zone_boundary';
        this.recordDamageEvent(damageEvent);

        return totalDamage;
    }

    /**
     * Apply zone damage to player
     * @param {Object} player - Player object
     * @param {number} distanceFromZone - Distance outside safe zone
     * @param {number} deltaTime - Time since last update
     * @returns {number} Remaining player health
     */
    applyZoneDamage(player, distanceFromZone, deltaTime) {
        const damage = this.calculateZoneDamage(player, distanceFromZone, deltaTime);

        if (damage > 0) {
            const finalDamage = this.applyDamageReduction(damage, player);
            return player.takeDamage(finalDamage, DamageType.ZONE_DAMAGE);
        }

        return player.health;
    }

    /**
     * Record damage event for analytics
     * @param {DamageEvent} damageEvent - Damage event to record
     */
    recordDamageEvent(damageEvent) {
        this.damageEvents.push(damageEvent);

        // Limit event history size
        if (this.damageEvents.length > this.maxDamageEvents) {
            this.damageEvents.shift(); // Remove oldest event
        }
    }

    /**
     * Get damage events for a specific player
     * @param {string} playerId - Player ID
     * @param {number} timeWindow - Time window in milliseconds (optional)
     * @returns {DamageEvent[]} Array of damage events
     */
    getPlayerDamageEvents(playerId, timeWindow = null) {
        let events = this.damageEvents.filter(event => event.playerId === playerId);

        if (timeWindow) {
            const cutoffTime = Date.now() - timeWindow;
            events = events.filter(event => event.timestamp >= cutoffTime);
        }

        return events;
    }

    /**
     * Get total damage dealt to a player
     * @param {string} playerId - Player ID
     * @param {number} timeWindow - Time window in milliseconds (optional)
     * @returns {number} Total damage amount
     */
    getTotalPlayerDamage(playerId, timeWindow = null) {
        const events = this.getPlayerDamageEvents(playerId, timeWindow);
        return events.reduce((total, event) => total + event.damageAmount, 0);
    }

    /**
     * Get damage statistics
     * @param {number} timeWindow - Time window in milliseconds (optional)
     * @returns {Object} Damage statistics
     */
    getDamageStatistics(timeWindow = 60000) { // Default 1 minute
        const cutoffTime = Date.now() - timeWindow;
        const recentEvents = this.damageEvents.filter(event => event.timestamp >= cutoffTime);

        const stats = {
            totalEvents: recentEvents.length,
            totalDamage: 0,
            averageDamage: 0,
            maxDamage: 0,
            damageByType: {},
            damageBySource: {},
            highImpactCollisions: 0
        };

        for (let event of recentEvents) {
            stats.totalDamage += event.damageAmount;
            stats.maxDamage = Math.max(stats.maxDamage, event.damageAmount);

            // Count by type
            stats.damageByType[event.damageType] = (stats.damageByType[event.damageType] || 0) + event.damageAmount;

            // Count by source
            const source = event.source?.constructor?.name || 'unknown';
            stats.damageBySource[source] = (stats.damageBySource[source] || 0) + event.damageAmount;

            // High impact collisions (velocity > threshold)
            if (event.impactVelocity > this.config.velocityThreshold) {
                stats.highImpactCollisions++;
            }
        }

        stats.averageDamage = stats.totalEvents > 0 ? stats.totalDamage / stats.totalEvents : 0;

        return stats;
    }

    /**
     * Track performance metrics
     */
    trackPerformance() {
        const currentSecond = Math.floor(Date.now() / 1000);

        if (currentSecond !== this.lastSecond) {
            this.damageCalculationsPerSecond = this.calculationsThisSecond;
            this.calculationsThisSecond = 0;
            this.lastSecond = currentSecond;
        }

        this.calculationsThisSecond++;
    }

    /**
     * Update damage configuration
     * @param {Object} newConfig - New configuration values
     */
    updateConfiguration(newConfig) {
        this.config = { ...this.config, ...newConfig };
    }

    /**
     * Set mobile optimization
     * @param {boolean} enabled - Enable mobile optimization
     */
    setMobileOptimization(enabled) {
        this.mobileOptimization = enabled;

        if (enabled) {
            // Reduce damage calculation precision for mobile
            this.config.velocityThreshold *= 0.8;
            this.maxDamageEvents = Math.floor(this.maxDamageEvents * 0.5);
        }
    }

    /**
     * Clear damage event history
     */
    clearDamageHistory() {
        this.damageEvents = [];
    }

    /**
     * Get system status
     * @returns {Object} System status information
     */
    getStatus() {
        return {
            eventsRecorded: this.damageEvents.length,
            calculationsPerSecond: this.damageCalculationsPerSecond,
            mobileOptimization: this.mobileOptimization,
            configuration: { ...this.config }
        };
    }

    /**
     * Cleanup and destroy the damage system
     */
    destroy() {
        this.clearDamageHistory();
        this.damageCalculationsPerSecond = 0;
        this.calculationsThisSecond = 0;
        console.log('Damage Application System destroyed');
    }
}