/**
 * Six-Directional Portal Manager
 * Manages portal positioning, activation, and 3D mathematics for N↔S, E↔W, T↔B pairs
 */

import { Vector3 } from '../../../core/math/Vector3.js';

/**
 * Portal Type Enumeration
 */
export const PortalType = {
    X_AXIS: 'X_AXIS', // East ↔ West
    Y_AXIS: 'Y_AXIS', // Top ↔ Bottom
    Z_AXIS: 'Z_AXIS'  // North ↔ South
};

/**
 * Portal Pair Structure
 */
export class PortalPair {
    constructor(axisType) {
        this.entryPortal = new WarpPortal(axisType);
        this.exitPortal = new WarpPortal(axisType);
        this.axisType = axisType;
        this.isActive = false;
        this.isBlocked = false;
    }
}

/**
 * Warp Portal Structure
 */
export class WarpPortal {
    constructor(portalType) {
        this.position = Vector3.zero();
        this.portalType = portalType;
        this.normal = Vector3.zero();
        this.size = new Vector3(10, 10, 1); // Default portal size
        this.exitPortal = null; // Reference to paired portal
        this.activationRadius = 5.0;
        this.visualEffects = null;
    }
}

/**
 * Six-Directional Portal Manager
 * Handles portal system for enhanced 3D looping zone
 */
export class SixDirectionalPortalManager {
    constructor() {
        // Three portal pairs for six-directional system
        this.portalPairs = [
            new PortalPair(PortalType.X_AXIS), // East ↔ West
            new PortalPair(PortalType.Y_AXIS), // Top ↔ Bottom
            new PortalPair(PortalType.Z_AXIS)  // North ↔ South
        ];

        this.isInitialized = false;
        this.portalsEnabled = true;
        this.mobileOptimization = false;

        // Performance tracking
        this.lastUpdateTime = 0;
        this.transitionCount = 0;
        this.activeTransitions = new Map();

        // Events
        this.onPortalTransition = null;
        this.onPortalActivation = null;
        this.onPortalDeactivation = null;
    }

    /**
     * Initialize the portal system
     * @param {Vector3} center - Zone center position
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     */
    initialize(center, radius, height) {
        this.updatePortalPositions(radius, height, center);
        this.setupPortalReferences();
        this.calculatePortalNormals();
        this.isInitialized = true;

        console.log('Six-Directional Portal Manager initialized');
    }

    /**
     * Update portal positions based on zone geometry
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     * @param {Vector3} center - Zone center
     */
    updatePortalPositions(radius, height, center) {
        for (let i = 0; i < this.portalPairs.length; i++) {
            const pair = this.portalPairs[i];

            // Update entry portal position
            pair.entryPortal.position = this.calculate3DPortalPosition(
                pair.axisType, false, radius, height, center
            );

            // Update exit portal position
            pair.exitPortal.position = this.calculate3DPortalPosition(
                pair.axisType, true, radius, height, center
            );
        }

        this.calculatePortalNormals();
    }

    /**
     * Calculate 3D portal position
     * @param {string} type - Portal type (X_AXIS, Y_AXIS, Z_AXIS)
     * @param {boolean} isExit - True for exit portal, false for entry
     * @param {number} radius - Zone radius
     * @param {number} height - Zone height
     * @param {Vector3} center - Zone center
     * @returns {Vector3} Portal position
     */
    calculate3DPortalPosition(type, isExit, radius, height, center) {
        switch (type) {
            case PortalType.X_AXIS:
                return isExit ?
                    new Vector3(center.x - radius, center.y, center.z) : // West
                    new Vector3(center.x + radius, center.y, center.z);  // East

            case PortalType.Y_AXIS:
                return isExit ?
                    new Vector3(center.x, center.y - height, center.z) : // Bottom
                    new Vector3(center.x, center.y + height, center.z);  // Top

            case PortalType.Z_AXIS:
                return isExit ?
                    new Vector3(center.x, center.y, center.z - radius) : // South
                    new Vector3(center.x, center.y, center.z + radius);  // North

            default:
                return center.clone();
        }
    }

    /**
     * Setup portal cross-references
     */
    setupPortalReferences() {
        for (let pair of this.portalPairs) {
            pair.entryPortal.exitPortal = pair.exitPortal;
            pair.exitPortal.exitPortal = pair.entryPortal;
        }
    }

    /**
     * Calculate portal normal vectors
     */
    calculatePortalNormals() {
        for (let pair of this.portalPairs) {
            switch (pair.axisType) {
                case PortalType.X_AXIS:
                    pair.entryPortal.normal = new Vector3(-1, 0, 0); // East faces west
                    pair.exitPortal.normal = new Vector3(1, 0, 0);   // West faces east
                    break;

                case PortalType.Y_AXIS:
                    pair.entryPortal.normal = new Vector3(0, -1, 0); // Top faces down
                    pair.exitPortal.normal = new Vector3(0, 1, 0);   // Bottom faces up
                    break;

                case PortalType.Z_AXIS:
                    pair.entryPortal.normal = new Vector3(0, 0, -1); // North faces south
                    pair.exitPortal.normal = new Vector3(0, 0, 1);   // South faces north
                    break;
            }
        }
    }

    /**
     * Update portal system
     * @param {number} deltaTime - Time since last update
     * @param {string} zoneState - Current zone state
     */
    update(deltaTime, zoneState) {
        this.lastUpdateTime += deltaTime;

        // Update portal states based on zone state
        this.updatePortalStates(zoneState);

        // Process active transitions
        this.updateActiveTransitions(deltaTime);

        // Update visual effects
        this.updatePortalEffects(deltaTime);
    }

    /**
     * Update portal states based on zone state
     * @param {string} zoneState - Current zone state
     */
    updatePortalStates(zoneState) {
        const shouldActivate = (zoneState === 'STABLE' || zoneState === 'COUNTDOWN') && this.portalsEnabled;

        for (let pair of this.portalPairs) {
            const wasActive = pair.isActive;
            pair.isActive = shouldActivate && !pair.isBlocked;

            // Trigger activation/deactivation events
            if (pair.isActive && !wasActive && this.onPortalActivation) {
                this.onPortalActivation(pair);
            } else if (!pair.isActive && wasActive && this.onPortalDeactivation) {
                this.onPortalDeactivation(pair);
            }
        }
    }

    /**
     * Calculate 3D exit position for portal transition
     * @param {WarpPortal} entryPortal - Portal being entered
     * @param {Vector3} playerPosition - Player's current position
     * @returns {Vector3} Exit position
     */
    calculate3DExitPosition(entryPortal, playerPosition) {
        const relativePos = playerPosition.subtract(entryPortal.position);
        let transformedOffset;

        switch (entryPortal.portalType) {
            case PortalType.X_AXIS:  // East-West portals
                transformedOffset = new Vector3(-relativePos.x, relativePos.y, relativePos.z);
                break;

            case PortalType.Y_AXIS:  // Top-Bottom portals
                transformedOffset = new Vector3(relativePos.x, -relativePos.y, relativePos.z);
                break;

            case PortalType.Z_AXIS:  // North-South portals
                transformedOffset = new Vector3(relativePos.x, relativePos.y, -relativePos.z);
                break;

            default:
                transformedOffset = relativePos;
                break;
        }

        return entryPortal.exitPortal.position.add(transformedOffset);
    }

    /**
     * Check if player is near a portal
     * @param {Vector3} playerPosition - Player position
     * @param {number} activationRadius - Portal activation radius
     * @returns {WarpPortal|null} Portal if player is near one
     */
    getPortalNearPosition(playerPosition, activationRadius = null) {
        for (let pair of this.portalPairs) {
            if (!pair.isActive) continue;

            const portals = [pair.entryPortal, pair.exitPortal];

            for (let portal of portals) {
                const radius = activationRadius || portal.activationRadius;
                const distance = portal.position.subtract(playerPosition).magnitude();

                if (distance <= radius) {
                    return portal;
                }
            }
        }

        return null;
    }

    /**
     * Execute portal transition
     * @param {Object} player - Player object
     * @param {WarpPortal} portal - Portal being used
     * @returns {Vector3} Exit position
     */
    executePortalTransition(player, portal) {
        if (!portal.exitPortal || !this.isPortalActive(portal.portalType)) {
            return null;
        }

        const exitPosition = this.calculate3DExitPosition(portal, player.position);

        // Track transition
        this.transitionCount++;
        const transitionId = `transition_${this.transitionCount}_${Date.now()}`;

        this.activeTransitions.set(transitionId, {
            player: player,
            entryPortal: portal,
            exitPortal: portal.exitPortal,
            startTime: Date.now(),
            exitPosition: exitPosition
        });

        // Trigger event
        if (this.onPortalTransition) {
            this.onPortalTransition(player, portal, exitPosition);
        }

        return exitPosition;
    }

    /**
     * Update active transitions
     * @param {number} deltaTime - Time since last update
     */
    updateActiveTransitions(deltaTime) {
        const currentTime = Date.now();
        const expiredTransitions = [];

        for (let [id, transition] of this.activeTransitions) {
            const duration = currentTime - transition.startTime;

            // Remove transitions older than 1 second
            if (duration > 1000) {
                expiredTransitions.push(id);
            }
        }

        // Clean up expired transitions
        for (let id of expiredTransitions) {
            this.activeTransitions.delete(id);
        }
    }

    /**
     * Update portal visual effects
     * @param {number} deltaTime - Time since last update
     */
    updatePortalEffects(deltaTime) {
        if (this.mobileOptimization) {
            // Reduced effect updates for mobile
            if (this.lastUpdateTime % 0.1 > deltaTime) return;
        }

        for (let pair of this.portalPairs) {
            if (pair.isActive) {
                this.updatePortalEffect(pair.entryPortal, deltaTime);
                this.updatePortalEffect(pair.exitPortal, deltaTime);
            }
        }
    }

    /**
     * Update individual portal effect
     * @param {WarpPortal} portal - Portal to update
     * @param {number} deltaTime - Time since last update
     */
    updatePortalEffect(portal, deltaTime) {
        // This would integrate with the visual effects system
        // For now, we just track that the effect needs updating
        if (portal.visualEffects) {
            portal.visualEffects.update(deltaTime);
        }
    }

    /**
     * Get portal pair by type
     * @param {string} type - Portal type
     * @returns {PortalPair} Portal pair
     */
    getPortalPairByType(type) {
        return this.portalPairs.find(pair => pair.axisType === type);
    }

    /**
     * Check if specific portal type is active
     * @param {string} type - Portal type
     * @returns {boolean} True if portal is active
     */
    isPortalActive(type) {
        const pair = this.getPortalPairByType(type);
        return pair ? pair.isActive && !pair.isBlocked : false;
    }

    /**
     * Set portal blocked state
     * @param {string} type - Portal type
     * @param {boolean} blocked - Blocked state
     */
    setPortalBlocked(type, blocked) {
        const pair = this.getPortalPairByType(type);
        if (pair) {
            pair.isBlocked = blocked;
            if (blocked) {
                pair.isActive = false;
            }
        }
    }

    /**
     * Get count of active portals
     * @returns {number} Number of active portal pairs
     */
    getActivePortalCount() {
        return this.portalPairs.filter(pair => pair.isActive).length;
    }

    /**
     * Enable/disable all portals
     * @param {boolean} enabled - Portal enabled state
     */
    setPortalsEnabled(enabled) {
        this.portalsEnabled = enabled;

        if (!enabled) {
            for (let pair of this.portalPairs) {
                pair.isActive = false;
            }
        }
    }

    /**
     * Validate portal geometry
     * @returns {boolean} True if all portals are correctly positioned
     */
    validatePortalGeometry() {
        for (let pair of this.portalPairs) {
            const entry = pair.entryPortal.position;
            const exit = pair.exitPortal.position;

            // Check that portals are opposite each other on their axis
            switch (pair.axisType) {
                case PortalType.X_AXIS:
                    if (Math.abs(entry.x + exit.x) > 0.001 ||
                        entry.y !== exit.y ||
                        entry.z !== exit.z) {
                        return false;
                    }
                    break;

                case PortalType.Y_AXIS:
                    if (entry.x !== exit.x ||
                        Math.abs(entry.y + exit.y) > 0.001 ||
                        entry.z !== exit.z) {
                        return false;
                    }
                    break;

                case PortalType.Z_AXIS:
                    if (entry.x !== exit.x ||
                        entry.y !== exit.y ||
                        Math.abs(entry.z + exit.z) > 0.001) {
                        return false;
                    }
                    break;
            }
        }

        return true;
    }

    /**
     * Get all active portals
     * @returns {WarpPortal[]} Array of active portals
     */
    getActivePortals() {
        const activePortals = [];

        for (let pair of this.portalPairs) {
            if (pair.isActive) {
                activePortals.push(pair.entryPortal, pair.exitPortal);
            }
        }

        return activePortals;
    }

    /**
     * Get portal system status
     * @returns {Object} Status information
     */
    getStatus() {
        return {
            isInitialized: this.isInitialized,
            portalsEnabled: this.portalsEnabled,
            activePortals: this.getActivePortalCount(),
            totalTransitions: this.transitionCount,
            activeTransitions: this.activeTransitions.size,
            geometryValid: this.validatePortalGeometry(),
            portalPairs: this.portalPairs.map(pair => ({
                type: pair.axisType,
                active: pair.isActive,
                blocked: pair.isBlocked,
                entryPosition: pair.entryPortal.position.toString(),
                exitPosition: pair.exitPortal.position.toString()
            }))
        };
    }

    /**
     * Get memory usage estimation
     * @returns {Object} Memory usage data
     */
    getMemoryUsage() {
        return {
            portalPairs: this.portalPairs.length,
            activeTransitions: this.activeTransitions.size,
            estimatedBytes: (this.portalPairs.length * 512) + (this.activeTransitions.size * 256)
        };
    }

    /**
     * Set mobile optimization
     * @param {boolean} enabled - Enable mobile optimization
     */
    setMobileOptimization(enabled) {
        this.mobileOptimization = enabled;

        if (enabled) {
            // Reduce portal activation radius for mobile
            for (let pair of this.portalPairs) {
                pair.entryPortal.activationRadius *= 0.8;
                pair.exitPortal.activationRadius *= 0.8;
            }
        }
    }

    /**
     * Cleanup and destroy the portal manager
     */
    destroy() {
        // Clear active transitions
        this.activeTransitions.clear();

        // Clear portal pairs
        this.portalPairs = [];

        // Reset state
        this.isInitialized = false;
        this.portalsEnabled = false;

        console.log('Six-Directional Portal Manager destroyed');
    }
}