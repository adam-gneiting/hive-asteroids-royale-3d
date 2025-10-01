/**
 * 3D Portal Physics System
 * Hive Asteroids Royale 3D - Advanced Portal Mechanics
 *
 * Handles 3D portal transitions with momentum preservation,
 * gravitational effects, and angular momentum conservation.
 *
 * @version 3.0.0
 * @author SPARC Implementation
 */

class Portal3DPhysicsSystem {
    constructor() {
        this.portals3D = new Array(6);
        this.activeCollisionBarriers = [];
        this.portalTransitions = new Map();
        this.gravitationalField = { x: 0, y: -9.81, z: 0 };

        // Physics constants
        this.PORTAL_BOUNDARY_COUNT = 6;
        this.VERTICAL_GRAVITY_FACTOR = 0.8;
        this.ANGULAR_MOMENTUM_DAMPENING = 0.95;
        this.PORTAL_TRANSITION_TIME = 0.15;
        this.COLLISION_PREDICTION_TIME = 0.3;
        this.PORTAL_EXIT_OFFSET = 2.0;

        this.initialize();
    }

    /**
     * Initialize the 3D portal system
     */
    initialize() {
        this.initialize3DPortals();
        this.initializeCollisionBarriers();
        this.setupEventListeners();
    }

    /**
     * Create six boundary portals for full 3D space
     */
    initialize3DPortals() {
        const zoneRadius = GameConfig.ZONE_RADIUS;
        const zoneHeight = GameConfig.ZONE_HEIGHT;

        // Create six boundary portals
        this.portals3D[0] = this.createPortal3D(
            { x: zoneRadius, y: 0, z: 0 },
            { x: -1, y: 0, z: 0 },
            PortalType.HORIZONTAL_X_POS
        );

        this.portals3D[1] = this.createPortal3D(
            { x: -zoneRadius, y: 0, z: 0 },
            { x: 1, y: 0, z: 0 },
            PortalType.HORIZONTAL_X_NEG
        );

        this.portals3D[2] = this.createPortal3D(
            { x: 0, y: 0, z: zoneRadius },
            { x: 0, y: 0, z: -1 },
            PortalType.HORIZONTAL_Z_POS
        );

        this.portals3D[3] = this.createPortal3D(
            { x: 0, y: 0, z: -zoneRadius },
            { x: 0, y: 0, z: 1 },
            PortalType.HORIZONTAL_Z_NEG
        );

        this.portals3D[4] = this.createPortal3D(
            { x: 0, y: zoneHeight / 2, z: 0 },
            { x: 0, y: -1, z: 0 },
            PortalType.VERTICAL_Y_POS
        );

        this.portals3D[5] = this.createPortal3D(
            { x: 0, y: -zoneHeight / 2, z: 0 },
            { x: 0, y: 1, z: 0 },
            PortalType.VERTICAL_Y_NEG
        );

        // Link opposite portals
        this.portals3D[0].oppositePortal = this.portals3D[1]; // East <-> West
        this.portals3D[1].oppositePortal = this.portals3D[0];
        this.portals3D[2].oppositePortal = this.portals3D[3]; // North <-> South
        this.portals3D[3].oppositePortal = this.portals3D[2];
        this.portals3D[4].oppositePortal = this.portals3D[5]; // Top <-> Bottom
        this.portals3D[5].oppositePortal = this.portals3D[4];

        // Calculate tangent and bitangent vectors for each portal
        this.portals3D.forEach(portal => {
            this.calculatePortalTangents(portal);
            portal.isActive = true;
        });
    }

    /**
     * Create a 3D portal with specified properties
     */
    createPortal3D(position, normal, portalType) {
        return {
            position: { ...position },
            normal: { ...normal },
            tangent: { x: 0, y: 0, z: 0 },
            bitangent: { x: 0, y: 0, z: 0 },
            oppositePortal: null,
            portalType: portalType,
            isActive: true,
            collisionBarrier: null
        };
    }

    /**
     * Calculate orthogonal tangent vectors for portal plane
     */
    calculatePortalTangents(portal) {
        if (Math.abs(portal.normal.y) > 0.8) {
            // Vertical portal (top/bottom)
            portal.tangent = { x: 1, y: 0, z: 0 };
            portal.bitangent = this.crossProduct(portal.normal, portal.tangent);
        } else {
            // Horizontal portal (sides)
            portal.tangent = { x: 0, y: 1, z: 0 };
            portal.bitangent = this.crossProduct(portal.normal, portal.tangent);
        }

        // Normalize vectors
        portal.tangent = this.normalize(portal.tangent);
        portal.bitangent = this.normalize(portal.bitangent);
    }

    /**
     * Initialize collision barriers for portals
     */
    initializeCollisionBarriers() {
        this.portals3D.forEach((portal, index) => {
            const barrier = this.createCollisionBarrier(portal);
            portal.collisionBarrier = barrier;
            this.activeCollisionBarriers.push(barrier);
        });
    }

    /**
     * Create collision barrier for portal
     */
    createCollisionBarrier(portal) {
        return {
            barrierID: `portal_barrier_${portal.portalType}`,
            position: { ...portal.position },
            orientation: this.quaternionFromNormal(portal.normal),
            collisionShape: this.createPortalCollisionShape(portal),
            barrierState: BarrierState.SOLID,
            health: 100.0,
            maxHealth: 100.0,
            damageThreshold: 5.0,
            isDestructible: false
        };
    }

    /**
     * Process portal physics update
     */
    update(deltaTime) {
        this.updatePortalStates();
        this.processPortalCollisions();
        this.updateBarrierCollisions();
        this.applyGravitationalEffects(deltaTime);
        this.cleanupCompletedTransitions();
    }

    /**
     * Process vertical portal transition with gravitational considerations
     */
    processVerticalPortalTransition(player, sourcePortal, targetPortal) {
        // Capture current momentum state
        const currentMomentum = this.captureMomentumState(player);

        // Apply gravitational compensation
        if (sourcePortal.portalType === PortalType.VERTICAL_Y_POS) {
            // Falling through top portal
            const gravitationalBonus = this.calculateGravitationalBonus(player.velocity.y);
            currentMomentum.linearVelocity.y *= this.VERTICAL_GRAVITY_FACTOR;
            currentMomentum.kineticEnergy += gravitationalBonus;
        } else if (sourcePortal.portalType === PortalType.VERTICAL_Y_NEG) {
            // Rising through bottom portal
            const gravitationalPenalty = this.calculateGravitationalPenalty(player.velocity.y);
            currentMomentum.linearVelocity.y *= this.VERTICAL_GRAVITY_FACTOR;
            currentMomentum.kineticEnergy -= gravitationalPenalty;
        }

        // Preserve angular momentum through vertical transitions
        const preservedAngularMomentum = this.multiplyVector(
            currentMomentum.angularMomentum,
            this.ANGULAR_MOMENTUM_DAMPENING
        );

        // Calculate destination position
        const destinationPosition = this.calculateVerticalPortalDestination(
            sourcePortal, targetPortal, player.position
        );

        // Apply smooth transition
        this.executePortalTransition(player, destinationPosition, currentMomentum);

        // Apply preserved angular momentum
        player.angularVelocity = this.divideVector(
            preservedAngularMomentum,
            player.momentOfInertia
        );
    }

    /**
     * Calculate gravitational bonus from falling
     */
    calculateGravitationalBonus(verticalVelocity) {
        const timeInFreefall = Math.abs(verticalVelocity) / Math.abs(this.gravitationalField.y);
        const gravitationalWork = 0.5 * this.gravitationalField.y * timeInFreefall;
        return gravitationalWork;
    }

    /**
     * Calculate gravitational penalty from rising
     */
    calculateGravitationalPenalty(verticalVelocity) {
        const timeAgainstGravity = Math.abs(verticalVelocity) / Math.abs(this.gravitationalField.y);
        const gravitationalWork = 0.5 * Math.abs(this.gravitationalField.y) * timeAgainstGravity;
        return gravitationalWork;
    }

    /**
     * Calculate vertical portal destination
     */
    calculateVerticalPortalDestination(source, target, playerPos) {
        // Calculate relative position from source portal
        const relativePos = this.subtractVectors(playerPos, source.position);

        // Project onto portal plane
        const tangentComponent = this.dotProduct(relativePos, source.tangent);
        const bitangentComponent = this.dotProduct(relativePos, source.bitangent);

        // Reconstruct position at target portal
        let destinationPos = { ...target.position };
        destinationPos = this.addVectors(destinationPos,
            this.multiplyVector(target.tangent, tangentComponent));
        destinationPos = this.addVectors(destinationPos,
            this.multiplyVector(target.bitangent, bitangentComponent));

        // Add offset from portal surface
        destinationPos = this.addVectors(destinationPos,
            this.multiplyVector(target.normal, this.PORTAL_EXIT_OFFSET));

        return destinationPos;
    }

    /**
     * Conserve angular momentum through portal transition
     */
    conserveAngularMomentum(player, sourcePortal, targetPortal) {
        // Capture current angular velocity in world space
        const worldAngularVelocity = { ...player.angularVelocity };

        // Transform to source portal local space
        const sourceLocalAngular = this.transformToPortalSpace(worldAngularVelocity, sourcePortal);

        // Apply conservation laws with dampening
        const conservedAngular = {
            localX: sourceLocalAngular.x * this.ANGULAR_MOMENTUM_DAMPENING,
            localY: sourceLocalAngular.y * this.ANGULAR_MOMENTUM_DAMPENING,
            localZ: sourceLocalAngular.z * this.ANGULAR_MOMENTUM_DAMPENING
        };

        // Transform back to world space at target portal
        const targetWorldAngular = this.transformFromPortalSpace(conservedAngular, targetPortal);

        // Apply to player
        player.angularVelocity = targetWorldAngular;

        // Update angular momentum for physics consistency
        player.angularMomentum = this.multiplyVector(
            player.angularVelocity,
            player.momentOfInertia
        );
    }

    /**
     * Transform vector to portal local space
     */
    transformToPortalSpace(worldVector, portal) {
        // Create transformation matrix from portal orientation
        const transformMatrix = this.createMatrixFromVectors(
            portal.tangent,
            portal.bitangent,
            portal.normal
        );

        // Transform world vector to portal space
        return this.transformVector(worldVector, transformMatrix);
    }

    /**
     * Transform vector from portal local space to world space
     */
    transformFromPortalSpace(localVector, portal) {
        // Create inverse transformation matrix
        const inverseMatrix = this.createMatrixFromVectors(
            portal.tangent,
            portal.bitangent,
            portal.normal
        );

        // Convert local angular momentum to Vector3
        const localVector3 = {
            x: localVector.localX,
            y: localVector.localY,
            z: localVector.localZ
        };

        // Transform to world space
        return this.transformVector(localVector3, this.invertMatrix(inverseMatrix));
    }

    /**
     * Execute portal transition for player
     */
    executePortalTransition(player, destinationPosition, momentumState) {
        // Add to transition tracking
        this.portalTransitions.set(player.id, {
            startTime: performance.now(),
            duration: this.PORTAL_TRANSITION_TIME * 1000,
            startPosition: { ...player.position },
            endPosition: { ...destinationPosition },
            startVelocity: { ...player.velocity },
            endVelocity: { ...momentumState.linearVelocity }
        });

        // Apply position translation
        player.position = { ...destinationPosition };
        player.velocity = { ...momentumState.linearVelocity };

        // Trigger portal effects
        EventSystem.dispatch('portalTransition', {
            playerId: player.id,
            fromPosition: player.position,
            toPosition: destinationPosition,
            velocity: player.velocity
        });
    }

    /**
     * Capture current momentum state of player
     */
    captureMomentumState(player) {
        return {
            linearVelocity: { ...player.velocity },
            angularVelocity: { ...player.angularVelocity },
            linearMomentum: this.multiplyVector(player.velocity, player.mass),
            angularMomentum: this.multiplyVector(player.angularVelocity, player.momentOfInertia),
            kineticEnergy: 0.5 * player.mass * this.magnitudeSquared(player.velocity),
            rotationalEnergy: 0.5 * player.momentOfInertia * this.magnitudeSquared(player.angularVelocity)
        };
    }

    /**
     * Check if player should trigger portal transition
     */
    checkPortalTrigger(player) {
        const WARP_THRESHOLD_DISTANCE = 5.0;

        for (const portal of this.portals3D) {
            if (!portal.isActive) continue;

            const distance = this.distance(player.position, portal.position);

            if (distance <= WARP_THRESHOLD_DISTANCE) {
                const oppositePortal = portal.oppositePortal;
                if (oppositePortal && oppositePortal.isActive) {
                    this.processPortalTransition(player, portal, oppositePortal);
                    return true;
                }
            }
        }

        return false;
    }

    /**
     * Process portal transition with momentum conservation
     */
    processPortalTransition(player, sourcePortal, targetPortal) {
        if (sourcePortal.portalType === PortalType.VERTICAL_Y_POS ||
            sourcePortal.portalType === PortalType.VERTICAL_Y_NEG) {
            this.processVerticalPortalTransition(player, sourcePortal, targetPortal);
        } else {
            this.processHorizontalPortalTransition(player, sourcePortal, targetPortal);
        }

        // Always conserve angular momentum
        this.conserveAngularMomentum(player, sourcePortal, targetPortal);
    }

    /**
     * Process horizontal portal transition
     */
    processHorizontalPortalTransition(player, sourcePortal, targetPortal) {
        const currentMomentum = this.captureMomentumState(player);

        // Transform velocity through portal
        const transformedVelocity = this.transform3DVelocity(
            currentMomentum.linearVelocity,
            sourcePortal,
            targetPortal
        );

        // Calculate destination position
        const destinationPosition = this.calculatePortalDestination(
            sourcePortal, targetPortal, player.position
        );

        // Update momentum state
        currentMomentum.linearVelocity = transformedVelocity;

        // Execute transition
        this.executePortalTransition(player, destinationPosition, currentMomentum);
    }

    /**
     * Transform 3D velocity through portal
     */
    transform3DVelocity(velocity, sourcePortal, targetPortal) {
        switch (sourcePortal.portalType) {
            case PortalType.HORIZONTAL_X_POS:
            case PortalType.HORIZONTAL_X_NEG:
                return { x: -velocity.x, y: velocity.y, z: velocity.z };

            case PortalType.VERTICAL_Y_POS:
            case PortalType.VERTICAL_Y_NEG:
                return { x: velocity.x, y: -velocity.y, z: velocity.z };

            case PortalType.HORIZONTAL_Z_POS:
            case PortalType.HORIZONTAL_Z_NEG:
                return { x: velocity.x, y: velocity.y, z: -velocity.z };

            default:
                return { ...velocity };
        }
    }

    /**
     * Calculate portal destination position
     */
    calculatePortalDestination(sourcePortal, targetPortal, playerPosition) {
        // Get relative position from source portal
        const relativePos = this.subtractVectors(playerPosition, sourcePortal.position);

        // Transform through portal plane
        const transformedRelativePos = this.transformThroughPortal(relativePos, sourcePortal, targetPortal);

        // Calculate final destination
        let destination = this.addVectors(targetPortal.position, transformedRelativePos);
        destination = this.addVectors(destination,
            this.multiplyVector(targetPortal.normal, this.PORTAL_EXIT_OFFSET));

        return destination;
    }

    /**
     * Transform position through portal
     */
    transformThroughPortal(relativePos, sourcePortal, targetPortal) {
        // Project onto source portal plane
        const tangentComponent = this.dotProduct(relativePos, sourcePortal.tangent);
        const bitangentComponent = this.dotProduct(relativePos, sourcePortal.bitangent);

        // Reconstruct at target portal
        let transformedPos = this.multiplyVector(targetPortal.tangent, tangentComponent);
        transformedPos = this.addVectors(transformedPos,
            this.multiplyVector(targetPortal.bitangent, bitangentComponent));

        return transformedPos;
    }

    /**
     * Update portal states based on game conditions
     */
    updatePortalStates() {
        const gameState = GameStateManager.getCurrentState();

        for (const portal of this.portals3D) {
            switch (gameState) {
                case GameState.SHRINKING:
                    portal.isActive = false;
                    break;
                case GameState.STATIC:
                    portal.isActive = true;
                    break;
                default:
                    portal.isActive = true;
            }
        }
    }

    /**
     * Process portal collision detection
     */
    processPortalCollisions() {
        const players = PlayerManager.getAllPlayers();

        for (const player of players) {
            this.checkPortalTrigger(player);
        }
    }

    /**
     * Update barrier collisions
     */
    updateBarrierCollisions() {
        // Implementation depends on barrier collision system
        // This would integrate with BarrierCollisionSystem
    }

    /**
     * Apply gravitational effects
     */
    applyGravitationalEffects(deltaTime) {
        const players = PlayerManager.getAllPlayers();

        for (const player of players) {
            // Apply gravitational acceleration
            player.velocity.y += this.gravitationalField.y * deltaTime;
        }
    }

    /**
     * Clean up completed transitions
     */
    cleanupCompletedTransitions() {
        const currentTime = performance.now();

        for (const [playerId, transition] of this.portalTransitions.entries()) {
            if (currentTime - transition.startTime > transition.duration) {
                this.portalTransitions.delete(playerId);
            }
        }
    }

    // Utility methods for vector mathematics

    addVectors(a, b) {
        return { x: a.x + b.x, y: a.y + b.y, z: a.z + b.z };
    }

    subtractVectors(a, b) {
        return { x: a.x - b.x, y: a.y - b.y, z: a.z - b.z };
    }

    multiplyVector(vector, scalar) {
        return { x: vector.x * scalar, y: vector.y * scalar, z: vector.z * scalar };
    }

    divideVector(vector, scalar) {
        return { x: vector.x / scalar, y: vector.y / scalar, z: vector.z / scalar };
    }

    dotProduct(a, b) {
        return a.x * b.x + a.y * b.y + a.z * b.z;
    }

    crossProduct(a, b) {
        return {
            x: a.y * b.z - a.z * b.y,
            y: a.z * b.x - a.x * b.z,
            z: a.x * b.y - a.y * b.x
        };
    }

    magnitude(vector) {
        return Math.sqrt(vector.x * vector.x + vector.y * vector.y + vector.z * vector.z);
    }

    magnitudeSquared(vector) {
        return vector.x * vector.x + vector.y * vector.y + vector.z * vector.z;
    }

    normalize(vector) {
        const mag = this.magnitude(vector);
        if (mag === 0) return { x: 0, y: 0, z: 0 };
        return this.divideVector(vector, mag);
    }

    distance(a, b) {
        return this.magnitude(this.subtractVectors(a, b));
    }

    // Placeholder methods for matrix operations
    createMatrixFromVectors(tangent, bitangent, normal) {
        return {
            m00: tangent.x, m01: tangent.y, m02: tangent.z,
            m10: bitangent.x, m11: bitangent.y, m12: bitangent.z,
            m20: normal.x, m21: normal.y, m22: normal.z
        };
    }

    transformVector(vector, matrix) {
        return {
            x: vector.x * matrix.m00 + vector.y * matrix.m01 + vector.z * matrix.m02,
            y: vector.x * matrix.m10 + vector.y * matrix.m11 + vector.z * matrix.m12,
            z: vector.x * matrix.m20 + vector.y * matrix.m21 + vector.z * matrix.m22
        };
    }

    invertMatrix(matrix) {
        // Simplified 3x3 matrix inverse for orthogonal matrices
        return {
            m00: matrix.m00, m01: matrix.m10, m02: matrix.m20,
            m10: matrix.m01, m11: matrix.m11, m12: matrix.m21,
            m20: matrix.m02, m21: matrix.m12, m22: matrix.m22
        };
    }

    quaternionFromNormal(normal) {
        // Simplified quaternion creation from normal vector
        return { x: 0, y: 0, z: 0, w: 1 };
    }

    createPortalCollisionShape(portal) {
        // Create collision shape for portal
        return {
            type: 'plane',
            position: portal.position,
            normal: portal.normal,
            size: { width: 100, height: 100 }
        };
    }

    setupEventListeners() {
        EventSystem.on('gameStateChanged', (state) => {
            this.updatePortalStates();
        });
    }
}

// Portal type enumeration
const PortalType = {
    HORIZONTAL_X_POS: 'horizontal_x_pos',
    HORIZONTAL_X_NEG: 'horizontal_x_neg',
    HORIZONTAL_Z_POS: 'horizontal_z_pos',
    HORIZONTAL_Z_NEG: 'horizontal_z_neg',
    VERTICAL_Y_POS: 'vertical_y_pos',
    VERTICAL_Y_NEG: 'vertical_y_neg'
};

// Barrier state enumeration
const BarrierState = {
    SOLID: 'solid',
    CRACKED: 'cracked',
    WEAKENED: 'weakened',
    ENERGY_BARRIER: 'energy_barrier',
    DESTROYED: 'destroyed'
};

export { Portal3DPhysicsSystem, PortalType, BarrierState };