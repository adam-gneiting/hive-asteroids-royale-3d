/**
 * InvisiblePortalController
 *
 * Manages invisible portals that create the seamless infinite space illusion.
 * Handles 3D portal mechanics (North↔South, East↔West, Top↔Bottom).
 *
 * Based on SeamlessSpaceArchitecture.md specifications.
 */

import { Vector3, Quaternion, Box3, Sphere } from '../Math/Vector3Math.js';
import { SpatialIndex } from '../Utils/SpatialIndex.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class InvisiblePortalController {
    constructor(config = {}) {
        this.config = {
            detectionRange: config.detectionRange || 50.0,
            transitionZoneSize: config.transitionZoneSize || 10.0,
            maxPortals: config.maxPortals || 6, // N, S, E, W, T, B
            preloadDistance: config.preloadDistance || 100.0,
            ...config
        };

        // Core systems
        this.portals = new Map();
        this.activeBoundaries = new Set();
        this.transitionStates = new Map();
        this.spatialIndex = new SpatialIndex();
        this.profiler = new PerformanceProfiler('PortalSystem');

        // Portal directions for 3D space
        this.PORTAL_DIRECTIONS = {
            NORTH: { vector: new Vector3(0, 0, 1), opposite: 'SOUTH' },
            SOUTH: { vector: new Vector3(0, 0, -1), opposite: 'NORTH' },
            EAST: { vector: new Vector3(1, 0, 0), opposite: 'WEST' },
            WEST: { vector: new Vector3(-1, 0, 0), opposite: 'EAST' },
            TOP: { vector: new Vector3(0, 1, 0), opposite: 'BOTTOM' },
            BOTTOM: { vector: new Vector3(0, -1, 0), opposite: 'TOP' }
        };

        this.initialized = false;
        this.lastUpdateTime = 0;
    }

    /**
     * Initialize the portal system
     */
    async initialize() {
        this.profiler.startTimer('initialization');

        try {
            // Initialize spatial indexing
            this.spatialIndex.initialize();

            // Create default portal boundaries for infinite space
            await this.createDefaultPortals();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('InvisiblePortalController initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize InvisiblePortalController:', error);
            throw error;
        }
    }

    /**
     * Create default portals for seamless infinite space
     */
    async createDefaultPortals() {
        const worldBounds = this.config.worldBounds || {
            size: new Vector3(1000, 500, 1000),
            center: new Vector3(0, 0, 0)
        };

        // Create portals for each direction
        for (const [direction, data] of Object.entries(this.PORTAL_DIRECTIONS)) {
            const portalConfig = this.createPortalConfig(direction, data, worldBounds);
            const portal = await this.createPortal(portalConfig);

            if (portal) {
                console.log(`Created ${direction} portal at position:`, portal.boundary.position);
            }
        }
    }

    /**
     * Create portal configuration for a specific direction
     */
    createPortalConfig(direction, directionData, worldBounds) {
        const halfSize = worldBounds.size.clone().multiplyScalar(0.5);
        const position = worldBounds.center.clone().add(
            directionData.vector.clone().multiply(halfSize)
        );

        return {
            id: `portal_${direction.toLowerCase()}`,
            direction: direction,
            sourceWorld: 'current',
            targetWorld: `${direction.toLowerCase()}_world`,
            boundary: {
                shape: 'plane',
                position: position,
                orientation: this.calculatePortalOrientation(directionData.vector),
                detectionZone: {
                    shape: 'box',
                    size: this.calculateDetectionZoneSize(direction, worldBounds),
                    offset: directionData.vector.clone().multiplyScalar(-this.config.detectionRange)
                },
                transitionZone: {
                    shape: 'box',
                    size: this.calculateTransitionZoneSize(direction, worldBounds),
                    offset: directionData.vector.clone().multiplyScalar(-this.config.transitionZoneSize / 2)
                }
            },
            transition: {
                type: 'seamless',
                duration: 0.5,
                fadeDistance: this.config.transitionZoneSize,
                continuityMapping: this.createContinuityMapping(direction)
            }
        };
    }

    /**
     * Create a new portal
     */
    async createPortal(config) {
        this.profiler.startTimer('createPortal');

        try {
            const portal = {
                id: config.id,
                direction: config.direction,
                sourceWorld: config.sourceWorld,
                targetWorld: config.targetWorld,
                boundary: this.createInvisibleBoundary(config.boundary),
                transition: config.transition,
                continuity: config.transition.continuityMapping,
                active: true,
                lastUsed: Date.now()
            };

            // Add to collections
            this.portals.set(portal.id, portal);
            this.activeBoundaries.add(portal.boundary);

            // Index for spatial queries
            this.spatialIndex.add(portal.id, portal.boundary.bounds);

            this.profiler.endTimer('createPortal');
            return portal;
        } catch (error) {
            this.profiler.endTimer('createPortal');
            console.error('Failed to create portal:', error);
            return null;
        }
    }

    /**
     * Create invisible boundary for portal detection
     */
    createInvisibleBoundary(boundaryConfig) {
        const boundary = {
            shape: boundaryConfig.shape,
            position: boundaryConfig.position.clone(),
            orientation: boundaryConfig.orientation.clone(),
            detectionZone: this.createDetectionZone(boundaryConfig.detectionZone),
            transitionZone: this.createTransitionZone(boundaryConfig.transitionZone)
        };

        // Calculate bounding box for spatial indexing
        boundary.bounds = this.calculateBoundaryBounds(boundary);

        return boundary;
    }

    /**
     * Create detection zone for portal approach detection
     */
    createDetectionZone(zoneConfig) {
        return {
            shape: zoneConfig.shape,
            size: zoneConfig.size.clone(),
            offset: zoneConfig.offset.clone(),
            bounds: this.calculateZoneBounds(zoneConfig)
        };
    }

    /**
     * Create transition zone for smooth portal crossing
     */
    createTransitionZone(zoneConfig) {
        return {
            shape: zoneConfig.shape,
            size: zoneConfig.size.clone(),
            offset: zoneConfig.offset.clone(),
            bounds: this.calculateZoneBounds(zoneConfig)
        };
    }

    /**
     * Update portal system each frame
     */
    update(deltaTime, playerPosition, playerVelocity) {
        if (!this.initialized) return;

        this.profiler.startTimer('update');
        this.lastUpdateTime += deltaTime;

        try {
            // Detect approaching boundaries
            const approachingBoundaries = this.detectApproachingBoundaries(
                playerPosition,
                playerVelocity
            );

            // Process boundary interactions
            for (const boundary of approachingBoundaries) {
                this.processBoundaryInteraction(boundary, playerPosition, playerVelocity);
            }

            // Update transition states
            this.updateTransitionStates(deltaTime);

            // Cleanup inactive portals
            if (this.lastUpdateTime > 1.0) { // Cleanup every second
                this.cleanupInactivePortals();
                this.lastUpdateTime = 0;
            }

            this.profiler.endTimer('update');
        } catch (error) {
            this.profiler.endTimer('update');
            console.error('Error in portal update:', error);
        }
    }

    /**
     * Detect boundaries the player is approaching
     */
    detectApproachingBoundaries(position, velocity) {
        this.profiler.startTimer('detectBoundaries');

        const approachingBoundaries = [];
        const searchRadius = this.config.detectionRange + velocity.length() * 2;

        // Query spatial index for nearby portals
        const nearbyPortalIds = this.spatialIndex.query(position, searchRadius);

        for (const portalId of nearbyPortalIds) {
            const portal = this.portals.get(portalId);
            if (!portal || !portal.active) continue;

            const proximity = this.calculateBoundaryProximity(
                position,
                velocity,
                portal.boundary
            );

            if (proximity.isApproaching && proximity.distance < this.config.detectionRange) {
                approachingBoundaries.push({
                    portal: portal,
                    boundary: portal.boundary,
                    proximity: proximity
                });
            }
        }

        this.profiler.endTimer('detectBoundaries');
        return approachingBoundaries.sort((a, b) => a.proximity.distance - b.proximity.distance);
    }

    /**
     * Calculate boundary proximity information
     */
    calculateBoundaryProximity(position, velocity, boundary) {
        const toBoundary = boundary.position.clone().sub(position);
        const distance = toBoundary.length();
        const velocityDotToBoundary = velocity.dot(toBoundary.normalize());

        return {
            distance: distance,
            isApproaching: velocityDotToBoundary > 0,
            timeToReach: velocityDotToBoundary > 0 ? distance / velocity.length() : Infinity,
            approachAngle: Math.acos(Math.max(-1, Math.min(1, velocityDotToBoundary)))
        };
    }

    /**
     * Process interaction with a boundary
     */
    processBoundaryInteraction(boundaryInfo, playerPosition, playerVelocity) {
        const { portal, boundary, proximity } = boundaryInfo;

        // Check if in transition zone
        if (this.isInTransitionZone(playerPosition, boundary)) {
            const transitionProgress = this.getTransitionProgress(playerPosition, boundary);

            if (!this.transitionStates.has(portal.id)) {
                this.initiatePortalTransition(portal, playerPosition, playerVelocity);
            } else {
                this.updatePortalTransition(portal.id, transitionProgress);
            }
        }
        // Check if crossing boundary
        else if (this.isCrossingBoundary(playerPosition, playerVelocity, boundary)) {
            this.triggerPortalTransition(portal);
        }
    }

    /**
     * Check if position is in transition zone
     */
    isInTransitionZone(position, boundary) {
        const transitionZone = boundary.transitionZone;
        const localPosition = position.clone().sub(boundary.position);

        // Transform to boundary local space if needed
        // For now, simple box check
        return Math.abs(localPosition.x) <= transitionZone.size.x / 2 &&
               Math.abs(localPosition.y) <= transitionZone.size.y / 2 &&
               Math.abs(localPosition.z) <= transitionZone.size.z / 2;
    }

    /**
     * Get transition progress (0-1) within transition zone
     */
    getTransitionProgress(position, boundary) {
        const transitionZone = boundary.transitionZone;
        const localPosition = position.clone().sub(boundary.position);

        // Calculate progress based on distance through transition zone
        const progress = Math.max(0, Math.min(1,
            (transitionZone.size.z / 2 - Math.abs(localPosition.z)) / transitionZone.size.z
        ));

        return progress;
    }

    /**
     * Check if crossing boundary plane
     */
    isCrossingBoundary(position, velocity, boundary) {
        // Simple plane crossing check
        const toBoundary = boundary.position.clone().sub(position);
        const velocityDotNormal = velocity.dot(toBoundary.normalize());

        return velocityDotNormal > 0 && toBoundary.length() < 1.0;
    }

    /**
     * Initiate portal transition
     */
    initiatePortalTransition(portal, playerPosition, playerVelocity) {
        this.profiler.startTimer('initiateTransition');

        const transitionState = {
            portalId: portal.id,
            startTime: Date.now(),
            duration: portal.transition.duration * 1000, // Convert to ms
            startPosition: playerPosition.clone(),
            startVelocity: playerVelocity.clone(),
            progress: 0,
            phase: 'entering'
        };

        this.transitionStates.set(portal.id, transitionState);

        // Notify other systems
        this.notifyTransitionStart(portal, transitionState);

        this.profiler.endTimer('initiateTransition');
        console.log(`Initiated transition through ${portal.direction} portal`);
    }

    /**
     * Update portal transition progress
     */
    updatePortalTransition(portalId, progress) {
        const transitionState = this.transitionStates.get(portalId);
        if (!transitionState) return;

        transitionState.progress = progress;

        // Update transition phase
        if (progress > 0.8 && transitionState.phase === 'entering') {
            transitionState.phase = 'crossing';
            this.notifyTransitionCrossing(portalId, transitionState);
        }
    }

    /**
     * Trigger complete portal transition
     */
    async triggerPortalTransition(portal) {
        this.profiler.startTimer('triggerTransition');

        try {
            // Complete the transition
            await this.completePortalTransition(portal);

            // Cleanup transition state
            this.transitionStates.delete(portal.id);

            this.profiler.endTimer('triggerTransition');
            console.log(`Completed transition through ${portal.direction} portal`);
        } catch (error) {
            this.profiler.endTimer('triggerTransition');
            console.error('Failed to trigger portal transition:', error);
        }
    }

    /**
     * Complete portal transition
     */
    async completePortalTransition(portal) {
        // This will be handled by the PortalTransitionManager
        // For now, just log the transition
        console.log(`Transitioning from ${portal.sourceWorld} to ${portal.targetWorld}`);

        // Update portal usage
        portal.lastUsed = Date.now();
    }

    /**
     * Utility methods for portal configuration
     */
    calculatePortalOrientation(direction) {
        // Calculate orientation quaternion for portal facing direction
        const forward = new Vector3(0, 0, 1);
        const cross = forward.clone().cross(direction);
        const dot = forward.dot(direction);

        if (Math.abs(dot + 1) < 0.000001) {
            // Vectors are opposite
            return new Quaternion(1, 0, 0, Math.PI);
        }

        return new Quaternion(cross.x, cross.y, cross.z, 1 + dot).normalize();
    }

    calculateDetectionZoneSize(direction, worldBounds) {
        // Create detection zone slightly larger than world bounds
        return worldBounds.size.clone().multiplyScalar(1.1);
    }

    calculateTransitionZoneSize(direction, worldBounds) {
        // Create smaller transition zone
        return new Vector3(
            worldBounds.size.x,
            worldBounds.size.y,
            this.config.transitionZoneSize
        );
    }

    createContinuityMapping(direction) {
        return {
            visual: {
                fade: true,
                blendDistance: this.config.transitionZoneSize
            },
            physics: {
                preserveMomentum: true,
                preserveRotation: true
            },
            audio: {
                fadeOut: 0.3,
                fadeIn: 0.3
            }
        };
    }

    calculateBoundaryBounds(boundary) {
        // Calculate bounding box for spatial indexing
        const size = boundary.detectionZone.size.clone().multiplyScalar(1.2);
        return new Box3().setFromCenterAndSize(boundary.position, size);
    }

    calculateZoneBounds(zoneConfig) {
        return new Box3().setFromCenterAndSize(
            new Vector3(0, 0, 0).add(zoneConfig.offset),
            zoneConfig.size
        );
    }

    /**
     * System management
     */
    updateTransitionStates(deltaTime) {
        for (const [portalId, transitionState] of this.transitionStates.entries()) {
            const elapsed = Date.now() - transitionState.startTime;
            transitionState.progress = Math.min(1, elapsed / transitionState.duration);

            if (transitionState.progress >= 1) {
                // Transition complete
                this.completePortalTransition(this.portals.get(portalId));
                this.transitionStates.delete(portalId);
            }
        }
    }

    cleanupInactivePortals() {
        const currentTime = Date.now();
        const maxInactiveTime = 30000; // 30 seconds

        for (const [portalId, portal] of this.portals.entries()) {
            if (currentTime - portal.lastUsed > maxInactiveTime) {
                // Portal hasn't been used recently, could be cleaned up
                // For infinite space, we keep all portals active
                // This is here for future extension
            }
        }
    }

    setupPerformanceMonitoring() {
        // Setup performance monitoring for portal system
        this.profiler.addMetric('portals_active', () => this.portals.size);
        this.profiler.addMetric('transitions_active', () => this.transitionStates.size);
        this.profiler.addMetric('boundaries_active', () => this.activeBoundaries.size);
    }

    /**
     * Event notification methods
     */
    notifyTransitionStart(portal, transitionState) {
        // Notify other systems about transition start
        if (this.onTransitionStart) {
            this.onTransitionStart(portal, transitionState);
        }
    }

    notifyTransitionCrossing(portalId, transitionState) {
        // Notify other systems about transition crossing
        if (this.onTransitionCrossing) {
            this.onTransitionCrossing(portalId, transitionState);
        }
    }

    /**
     * Public API
     */
    getPortal(portalId) {
        return this.portals.get(portalId);
    }

    getAllPortals() {
        return Array.from(this.portals.values());
    }

    getActiveTransitions() {
        return Array.from(this.transitionStates.values());
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.portals.clear();
        this.activeBoundaries.clear();
        this.transitionStates.clear();
        this.spatialIndex.destroy();
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default InvisiblePortalController;