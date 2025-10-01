/**
 * PhysicsContinuitySystem
 *
 * Manages physics continuity across portal boundaries for seamless object interactions.
 * Handles momentum preservation, collision continuity, and cross-portal physics.
 *
 * Based on SeamlessSpaceArchitecture.md physics integration specifications.
 */

import { Vector3, Quaternion } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class PhysicsContinuitySystem {
    constructor(config = {}) {
        this.config = {
            // Momentum preservation
            momentumPreservation: config.momentumPreservation !== false,
            angularMomentumPreservation: config.angularMomentumPreservation !== false,

            // Cross-portal physics
            crossPortalCollisions: config.crossPortalCollisions !== false,
            portalPhysicsDistance: config.portalPhysicsDistance || 25.0,
            velocityThreshold: config.velocityThreshold || 0.1,

            // Synchronization
            physicsSyncEnabled: config.physicsSyncEnabled !== false,
            syncUpdateRate: config.syncUpdateRate || 60, // Hz
            interpolationEnabled: config.interpolationEnabled !== false,

            // Performance
            maxCrossPortalObjects: config.maxCrossPortalObjects || 50,
            physicsTimeStep: config.physicsTimeStep || 1/60,

            ...config
        };

        // Core systems
        this.physicsEngine = null;
        this.portals = new Map();
        this.physicsObjects = new Map(); // objectId -> PhysicsObjectData
        this.crossPortalInteractions = new Map(); // interactionId -> CrossPortalInteraction
        this.profiler = new PerformanceProfiler('PhysicsContinuity');

        // State tracking
        this.activeTransitions = new Map(); // objectId -> TransitionState
        this.pendingUpdates = new Set();
        this.lastSyncTime = 0;

        // Cross-portal collision tracking
        this.portalCollisionPairs = new Map();
        this.collisionHistory = new Map();

        this.initialized = false;
    }

    /**
     * Initialize the physics continuity system
     */
    async initialize(physicsEngine) {
        this.profiler.startTimer('initialization');

        try {
            this.physicsEngine = physicsEngine;

            // Setup physics world synchronization
            this.setupPhysicsSync();

            // Initialize collision tracking
            this.initializeCollisionTracking();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('PhysicsContinuitySystem initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize PhysicsContinuitySystem:', error);
            throw error;
        }
    }

    /**
     * Setup physics world synchronization
     */
    setupPhysicsSync() {
        // Configure physics engine for portal support
        if (this.physicsEngine.setGravity) {
            this.physicsEngine.setGravity(new Vector3(0, 0, 0)); // Zero gravity for space
        }

        // Setup collision detection callbacks
        if (this.physicsEngine.onCollision) {
            this.physicsEngine.onCollision = this.handleCollision.bind(this);
        }

        // Setup physics update callback
        if (this.physicsEngine.onUpdate) {
            this.physicsEngine.onUpdate = this.handlePhysicsUpdate.bind(this);
        }
    }

    /**
     * Initialize collision tracking system
     */
    initializeCollisionTracking() {
        this.portalCollisionPairs.clear();
        this.collisionHistory.clear();

        // Setup spatial partitioning for efficient collision detection
        this.spatialGrid = new Map();
        this.gridCellSize = this.config.portalPhysicsDistance;
    }

    /**
     * Register physics object for continuity management
     */
    registerPhysicsObject(object) {
        const physicsData = {
            id: object.id,
            object: object,

            // Current state
            position: object.position.clone(),
            velocity: object.velocity ? object.velocity.clone() : new Vector3(),
            angularVelocity: object.angularVelocity ? object.angularVelocity.clone() : new Vector3(),
            mass: object.mass || 1.0,

            // Portal interaction state
            nearPortals: new Set(),
            crossPortalState: null,
            lastPortalTransition: null,

            // Physics properties
            restitution: object.restitution || 0.5,
            friction: object.friction || 0.3,
            isKinematic: object.isKinematic || false,

            // Continuity tracking
            lastUpdate: Date.now(),
            stateHistory: [],
            maxHistorySize: 10
        };

        this.physicsObjects.set(object.id, physicsData);
        return physicsData;
    }

    /**
     * Update portals for physics continuity
     */
    updatePortals(portals) {
        this.portals.clear();

        for (const portal of portals) {
            this.portals.set(portal.id, {
                ...portal,
                physicsZone: this.createPhysicsZone(portal),
                activeObjects: new Set(),
                lastUpdate: Date.now()
            });
        }

        // Update cross-portal collision pairs
        this.updatePortalCollisionPairs();
    }

    /**
     * Create physics interaction zone around portal
     */
    createPhysicsZone(portal) {
        const position = portal.boundary.position;
        const size = portal.boundary.detectionZone.size;
        const physicsDistance = this.config.portalPhysicsDistance;

        return {
            center: position.clone(),
            bounds: {
                min: position.clone().sub(new Vector3(
                    size.x / 2 + physicsDistance,
                    size.y / 2 + physicsDistance,
                    size.z / 2 + physicsDistance
                )),
                max: position.clone().add(new Vector3(
                    size.x / 2 + physicsDistance,
                    size.y / 2 + physicsDistance,
                    size.z / 2 + physicsDistance
                ))
            },
            direction: portal.direction
        };
    }

    /**
     * Update portal collision pairs for cross-portal physics
     */
    updatePortalCollisionPairs() {
        this.portalCollisionPairs.clear();

        // Create pairs for opposite portals
        const portalArray = Array.from(this.portals.values());
        for (let i = 0; i < portalArray.length; i++) {
            for (let j = i + 1; j < portalArray.length; j++) {
                const portal1 = portalArray[i];
                const portal2 = portalArray[j];

                if (this.areOppositePortals(portal1, portal2)) {
                    const pairId = `${portal1.id}_${portal2.id}`;
                    this.portalCollisionPairs.set(pairId, {
                        portal1: portal1,
                        portal2: portal2,
                        transform: this.calculatePortalTransform(portal1, portal2),
                        active: true
                    });
                }
            }
        }
    }

    /**
     * Check if portals are opposite (connected)
     */
    areOppositePortals(portal1, portal2) {
        const opposites = {
            'NORTH': 'SOUTH',
            'SOUTH': 'NORTH',
            'EAST': 'WEST',
            'WEST': 'EAST',
            'TOP': 'BOTTOM',
            'BOTTOM': 'TOP'
        };

        return opposites[portal1.direction] === portal2.direction;
    }

    /**
     * Calculate transform between connected portals
     */
    calculatePortalTransform(sourcePortal, targetPortal) {
        const worldSize = new Vector3(1000, 500, 1000); // Should come from config

        let offset = new Vector3();
        switch (sourcePortal.direction) {
            case 'NORTH':
                offset.set(0, 0, -worldSize.z);
                break;
            case 'SOUTH':
                offset.set(0, 0, worldSize.z);
                break;
            case 'EAST':
                offset.set(-worldSize.x, 0, 0);
                break;
            case 'WEST':
                offset.set(worldSize.x, 0, 0);
                break;
            case 'TOP':
                offset.set(0, -worldSize.y, 0);
                break;
            case 'BOTTOM':
                offset.set(0, worldSize.y, 0);
                break;
        }

        return {
            offset: offset,
            rotation: new Quaternion(), // No rotation for now
            scale: 1.0
        };
    }

    /**
     * Update physics continuity system
     */
    update(deltaTime) {
        if (!this.initialized) return;

        this.profiler.startTimer('update');

        // Update object states
        this.updateObjectStates(deltaTime);

        // Check portal proximity
        this.updatePortalProximity();

        // Handle cross-portal interactions
        this.updateCrossPortalInteractions(deltaTime);

        // Process pending transitions
        this.processPhysicsTransitions(deltaTime);

        // Sync physics if needed
        this.lastSyncTime += deltaTime;
        if (this.lastSyncTime >= 1.0 / this.config.syncUpdateRate) {
            this.syncPhysicsStates();
            this.lastSyncTime = 0;
        }

        this.profiler.endTimer('update');
    }

    /**
     * Update physics object states
     */
    updateObjectStates(deltaTime) {
        for (const [objectId, physicsData] of this.physicsObjects.entries()) {
            const object = physicsData.object;

            // Update tracked state
            this.updatePhysicsDataFromObject(physicsData, object);

            // Store state history
            this.storeStateHistory(physicsData);

            // Update spatial grid
            this.updateSpatialGrid(physicsData);
        }
    }

    /**
     * Update physics data from object
     */
    updatePhysicsDataFromObject(physicsData, object) {
        physicsData.position.copy(object.position);

        if (object.velocity) {
            physicsData.velocity.copy(object.velocity);
        }

        if (object.angularVelocity) {
            physicsData.angularVelocity.copy(object.angularVelocity);
        }

        physicsData.lastUpdate = Date.now();
    }

    /**
     * Store state history for interpolation
     */
    storeStateHistory(physicsData) {
        const state = {
            position: physicsData.position.clone(),
            velocity: physicsData.velocity.clone(),
            angularVelocity: physicsData.angularVelocity.clone(),
            timestamp: Date.now()
        };

        physicsData.stateHistory.push(state);

        // Limit history size
        if (physicsData.stateHistory.length > physicsData.maxHistorySize) {
            physicsData.stateHistory.shift();
        }
    }

    /**
     * Update spatial grid for efficient collision detection
     */
    updateSpatialGrid(physicsData) {
        const position = physicsData.position;
        const gridX = Math.floor(position.x / this.gridCellSize);
        const gridY = Math.floor(position.y / this.gridCellSize);
        const gridZ = Math.floor(position.z / this.gridCellSize);
        const gridKey = `${gridX}_${gridY}_${gridZ}`;

        // Remove from old grid cells
        for (const [key, objects] of this.spatialGrid.entries()) {
            objects.delete(physicsData.id);
            if (objects.size === 0) {
                this.spatialGrid.delete(key);
            }
        }

        // Add to new grid cell
        if (!this.spatialGrid.has(gridKey)) {
            this.spatialGrid.set(gridKey, new Set());
        }
        this.spatialGrid.get(gridKey).add(physicsData.id);
    }

    /**
     * Update portal proximity for physics objects
     */
    updatePortalProximity() {
        for (const [objectId, physicsData] of this.physicsObjects.entries()) {
            physicsData.nearPortals.clear();

            for (const [portalId, portal] of this.portals.entries()) {
                if (this.isObjectNearPortal(physicsData, portal)) {
                    physicsData.nearPortals.add(portalId);
                    portal.activeObjects.add(objectId);
                } else {
                    portal.activeObjects.delete(objectId);
                }
            }
        }
    }

    /**
     * Check if object is near portal
     */
    isObjectNearPortal(physicsData, portal) {
        const position = physicsData.position;
        const bounds = portal.physicsZone.bounds;

        return position.x >= bounds.min.x && position.x <= bounds.max.x &&
               position.y >= bounds.min.y && position.y <= bounds.max.y &&
               position.z >= bounds.min.z && position.z <= bounds.max.z;
    }

    /**
     * Update cross-portal interactions
     */
    updateCrossPortalInteractions(deltaTime) {
        if (!this.config.crossPortalCollisions) return;

        // Clear old interactions
        this.crossPortalInteractions.clear();

        // Check each portal collision pair
        for (const [pairId, pair] of this.portalCollisionPairs.entries()) {
            this.checkCrossPortalCollisions(pair, deltaTime);
        }
    }

    /**
     * Check collisions between objects through portals
     */
    checkCrossPortalCollisions(portalPair, deltaTime) {
        const { portal1, portal2, transform } = portalPair;

        // Get objects near each portal
        const objects1 = Array.from(portal1.activeObjects)
            .map(id => this.physicsObjects.get(id))
            .filter(obj => obj);

        const objects2 = Array.from(portal2.activeObjects)
            .map(id => this.physicsObjects.get(id))
            .filter(obj => obj);

        // Check collisions between transformed objects
        for (const obj1 of objects1) {
            for (const obj2 of objects2) {
                this.checkCrossPortalCollision(obj1, obj2, transform, deltaTime);
            }
        }
    }

    /**
     * Check cross-portal collision between two objects
     */
    checkCrossPortalCollision(obj1, obj2, transform, deltaTime) {
        // Transform obj1 position through portal
        const transformedPos1 = obj1.position.clone().add(transform.offset);
        const distance = transformedPos1.distanceTo(obj2.position);

        // Simple collision detection (sphere-sphere)
        const collisionRadius = (obj1.object.radius || 1) + (obj2.object.radius || 1);

        if (distance <= collisionRadius) {
            this.handleCrossPortalCollision(obj1, obj2, transform, deltaTime);
        }
    }

    /**
     * Handle cross-portal collision
     */
    handleCrossPortalCollision(obj1, obj2, transform, deltaTime) {
        const interactionId = `${obj1.id}_${obj2.id}`;

        const interaction = {
            id: interactionId,
            object1: obj1,
            object2: obj2,
            transform: transform,
            collisionPoint: this.calculateCollisionPoint(obj1, obj2, transform),
            impulse: this.calculateCollisionImpulse(obj1, obj2, transform),
            timestamp: Date.now()
        };

        this.crossPortalInteractions.set(interactionId, interaction);

        // Apply collision response
        this.applyCrossPortalCollisionResponse(interaction);

        console.log('Cross-portal collision detected:', interactionId);
    }

    /**
     * Calculate collision point for cross-portal collision
     */
    calculateCollisionPoint(obj1, obj2, transform) {
        const transformedPos1 = obj1.position.clone().add(transform.offset);
        return transformedPos1.clone().add(obj2.position).multiplyScalar(0.5);
    }

    /**
     * Calculate collision impulse
     */
    calculateCollisionImpulse(obj1, obj2, transform) {
        const transformedVel1 = obj1.velocity.clone();
        const relativeVelocity = transformedVel1.clone().sub(obj2.velocity);

        const combinedMass = obj1.mass + obj2.mass;
        const restitution = (obj1.restitution + obj2.restitution) / 2;

        const impulse = relativeVelocity.clone().multiplyScalar(
            -(1 + restitution) / combinedMass
        );

        return impulse;
    }

    /**
     * Apply cross-portal collision response
     */
    applyCrossPortalCollisionResponse(interaction) {
        const { object1, object2, impulse } = interaction;

        // Apply impulse to both objects
        if (!object1.isKinematic) {
            const impulse1 = impulse.clone().multiplyScalar(object2.mass);
            object1.velocity.add(impulse1.divideScalar(object1.mass));
        }

        if (!object2.isKinematic) {
            const impulse2 = impulse.clone().multiplyScalar(-object1.mass);
            object2.velocity.add(impulse2.divideScalar(object2.mass));
        }

        // Update object velocities in physics engine
        this.updateObjectVelocityInEngine(object1);
        this.updateObjectVelocityInEngine(object2);
    }

    /**
     * Update object velocity in physics engine
     */
    updateObjectVelocityInEngine(physicsData) {
        const object = physicsData.object;

        if (object.setVelocity) {
            object.setVelocity(physicsData.velocity);
        } else if (object.velocity) {
            object.velocity.copy(physicsData.velocity);
        }

        if (object.setAngularVelocity) {
            object.setAngularVelocity(physicsData.angularVelocity);
        } else if (object.angularVelocity) {
            object.angularVelocity.copy(physicsData.angularVelocity);
        }
    }

    /**
     * Handle portal transition for physics object
     */
    handlePortalTransition(objectId, portal, transitionData) {
        this.profiler.startTimer('handleTransition');

        const physicsData = this.physicsObjects.get(objectId);
        if (!physicsData) {
            console.warn('Physics object not found for transition:', objectId);
            return;
        }

        // Create transition state
        const transition = {
            objectId: objectId,
            portal: portal,
            startPosition: physicsData.position.clone(),
            startVelocity: physicsData.velocity.clone(),
            startAngularVelocity: physicsData.angularVelocity.clone(),
            targetPosition: this.calculateTargetPosition(physicsData, portal),
            preserveMomentum: this.config.momentumPreservation,
            preserveAngularMomentum: this.config.angularMomentumPreservation,
            startTime: Date.now()
        };

        this.activeTransitions.set(objectId, transition);

        // Execute transition
        this.executePhysicsTransition(transition);

        this.profiler.endTimer('handleTransition');
    }

    /**
     * Calculate target position after portal transition
     */
    calculateTargetPosition(physicsData, portal) {
        const transform = this.getPortalTransform(portal);
        return physicsData.position.clone().add(transform.offset);
    }

    /**
     * Get portal transform for physics
     */
    getPortalTransform(portal) {
        // Find connected portal
        for (const [pairId, pair] of this.portalCollisionPairs.entries()) {
            if (pair.portal1.id === portal.id) {
                return pair.transform;
            } else if (pair.portal2.id === portal.id) {
                return {
                    offset: pair.transform.offset.clone().negate(),
                    rotation: pair.transform.rotation.clone().invert(),
                    scale: 1.0 / pair.transform.scale
                };
            }
        }

        return { offset: new Vector3(), rotation: new Quaternion(), scale: 1.0 };
    }

    /**
     * Execute physics transition
     */
    executePhysicsTransition(transition) {
        const physicsData = this.physicsObjects.get(transition.objectId);
        if (!physicsData) return;

        // Update position
        physicsData.position.copy(transition.targetPosition);
        physicsData.object.position.copy(transition.targetPosition);

        // Preserve momentum if enabled
        if (transition.preserveMomentum) {
            // Velocity remains the same for seamless transition
            physicsData.object.velocity?.copy(physicsData.velocity);
        }

        // Preserve angular momentum if enabled
        if (transition.preserveAngularMomentum) {
            physicsData.object.angularVelocity?.copy(physicsData.angularVelocity);
        }

        // Update physics engine
        if (this.physicsEngine.updateObject) {
            this.physicsEngine.updateObject(physicsData.object);
        }

        // Mark transition complete
        physicsData.lastPortalTransition = {
            portal: transition.portal,
            timestamp: Date.now()
        };

        console.log(`Physics transition completed for object ${transition.objectId}`);
    }

    /**
     * Process pending physics transitions
     */
    processPhysicsTransitions(deltaTime) {
        for (const [objectId, transition] of this.activeTransitions.entries()) {
            // Transitions are immediate for now
            // Could add interpolation here for smoother transitions
            this.activeTransitions.delete(objectId);
        }
    }

    /**
     * Sync physics states across systems
     */
    syncPhysicsStates() {
        if (!this.config.physicsSyncEnabled) return;

        for (const [objectId, physicsData] of this.physicsObjects.entries()) {
            // Sync with physics engine
            this.syncObjectWithEngine(physicsData);
        }
    }

    /**
     * Sync object with physics engine
     */
    syncObjectWithEngine(physicsData) {
        const object = physicsData.object;

        // Update position if needed
        if (object.position && !object.position.equals(physicsData.position)) {
            if (object.setPosition) {
                object.setPosition(physicsData.position);
            } else {
                object.position.copy(physicsData.position);
            }
        }

        // Update velocity if needed
        if (object.velocity && !object.velocity.equals(physicsData.velocity)) {
            if (object.setVelocity) {
                object.setVelocity(physicsData.velocity);
            } else {
                object.velocity.copy(physicsData.velocity);
            }
        }
    }

    /**
     * Handle collision event from physics engine
     */
    handleCollision(collision) {
        // Store collision in history for analysis
        const collisionId = `${collision.objectA.id}_${collision.objectB.id}_${Date.now()}`;
        this.collisionHistory.set(collisionId, {
            ...collision,
            timestamp: Date.now()
        });

        // Cleanup old collision history
        this.cleanupCollisionHistory();
    }

    /**
     * Handle physics update event
     */
    handlePhysicsUpdate(deltaTime) {
        // Called by physics engine each frame
        // Can be used for additional synchronization
    }

    /**
     * Cleanup old collision history
     */
    cleanupCollisionHistory() {
        const maxAge = 5000; // 5 seconds
        const currentTime = Date.now();

        for (const [collisionId, collision] of this.collisionHistory.entries()) {
            if (currentTime - collision.timestamp > maxAge) {
                this.collisionHistory.delete(collisionId);
            }
        }
    }

    /**
     * Performance monitoring setup
     */
    setupPerformanceMonitoring() {
        this.profiler.addMetric('physics_objects', () => this.physicsObjects.size);
        this.profiler.addMetric('cross_portal_interactions', () => this.crossPortalInteractions.size);
        this.profiler.addMetric('active_transitions', () => this.activeTransitions.size);
        this.profiler.addMetric('collision_pairs', () => this.portalCollisionPairs.size);
    }

    /**
     * Public API
     */
    getPhysicsObject(objectId) {
        return this.physicsObjects.get(objectId);
    }

    getAllPhysicsObjects() {
        return Array.from(this.physicsObjects.values());
    }

    getCrossPortalInteractions() {
        return Array.from(this.crossPortalInteractions.values());
    }

    getActiveTransitions() {
        return Array.from(this.activeTransitions.values());
    }

    getCollisionHistory() {
        return Array.from(this.collisionHistory.values());
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.physicsObjects.clear();
        this.crossPortalInteractions.clear();
        this.activeTransitions.clear();
        this.portalCollisionPairs.clear();
        this.collisionHistory.clear();
        this.spatialGrid.clear();
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default PhysicsContinuitySystem;