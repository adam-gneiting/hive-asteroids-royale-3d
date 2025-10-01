/**
 * AsteroidFieldSynchronizer
 *
 * Manages visual consistency of asteroid fields across portal boundaries.
 * Ensures seamless continuation of asteroid patterns, density, and movement.
 *
 * Based on SeamlessSpaceArchitecture.md specifications.
 */

import { Vector3, Quaternion } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';
import { NoiseGenerator } from '../Utils/NoiseGenerator.js';

export class AsteroidFieldSynchronizer {
    constructor(config = {}) {
        this.config = {
            fieldRadius: config.fieldRadius || 500.0,
            asteroidDensity: config.asteroidDensity || 0.001, // asteroids per cubic unit
            continuityDistance: config.continuityDistance || 50.0,
            syncBoundarySize: config.syncBoundarySize || 100.0,
            maxAsteroidsPerChunk: config.maxAsteroidsPerChunk || 1000,
            seedSyncEnabled: config.seedSyncEnabled || true,
            ...config
        };

        // Core systems
        this.asteroidFields = new Map(); // worldId -> AsteroidField
        this.syncBoundaries = new Map(); // boundary -> SyncData
        this.continuityMappings = new Map(); // portal -> ContinuityMapping
        this.profiler = new PerformanceProfiler('AsteroidSync');

        // Generation systems
        this.noiseGenerator = new NoiseGenerator();
        this.masterSeed = config.masterSeed || Math.floor(Math.random() * 1000000);

        // Synchronization state
        this.activeSyncs = new Set();
        this.lastSyncTime = 0;

        this.initialized = false;
    }

    /**
     * Initialize the asteroid field synchronizer
     */
    async initialize() {
        this.profiler.startTimer('initialization');

        try {
            // Initialize noise generator with master seed
            this.noiseGenerator.initialize(this.masterSeed);

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('AsteroidFieldSynchronizer initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize AsteroidFieldSynchronizer:', error);
            throw error;
        }
    }

    /**
     * Create synchronized asteroid field for a world
     */
    async createAsteroidField(worldId, worldBounds, neighboringWorlds = []) {
        this.profiler.startTimer('createField');

        try {
            const field = {
                worldId: worldId,
                bounds: worldBounds,
                asteroids: new Map(), // asteroidId -> AsteroidData
                chunks: new Map(), // chunkId -> ChunkData
                boundaries: new Map(), // direction -> BoundaryData
                seed: this.generateWorldSeed(worldId),
                synchronized: false
            };

            // Generate base asteroid field
            await this.generateBaseField(field);

            // Create synchronization boundaries
            await this.createSynchronizationBoundaries(field, neighboringWorlds);

            // Synchronize with neighboring fields
            await this.synchronizeWithNeighbors(field, neighboringWorlds);

            this.asteroidFields.set(worldId, field);

            this.profiler.endTimer('createField');
            console.log(`Created asteroid field for world: ${worldId}`);

            return field;
        } catch (error) {
            this.profiler.endTimer('createField');
            console.error('Failed to create asteroid field:', error);
            throw error;
        }
    }

    /**
     * Generate base asteroid field using procedural generation
     */
    async generateBaseField(field) {
        this.profiler.startTimer('generateBase');

        const { bounds, seed } = field;
        const chunkSize = this.config.syncBoundarySize;

        // Create chunks for organized asteroid management
        const chunksX = Math.ceil(bounds.size.x / chunkSize);
        const chunksY = Math.ceil(bounds.size.y / chunkSize);
        const chunksZ = Math.ceil(bounds.size.z / chunkSize);

        for (let x = 0; x < chunksX; x++) {
            for (let y = 0; y < chunksY; y++) {
                for (let z = 0; z < chunksZ; z++) {
                    const chunkId = `${x}_${y}_${z}`;
                    const chunkBounds = this.calculateChunkBounds(x, y, z, chunkSize, bounds);

                    const chunk = {
                        id: chunkId,
                        bounds: chunkBounds,
                        asteroids: [],
                        density: this.calculateChunkDensity(chunkBounds, seed),
                        synchronized: false
                    };

                    // Generate asteroids for this chunk
                    await this.generateChunkAsteroids(chunk, seed);

                    field.chunks.set(chunkId, chunk);
                }
            }
        }

        field.synchronized = true;
        this.profiler.endTimer('generateBase');
    }

    /**
     * Calculate chunk bounds
     */
    calculateChunkBounds(x, y, z, chunkSize, worldBounds) {
        const startX = worldBounds.min.x + x * chunkSize;
        const startY = worldBounds.min.y + y * chunkSize;
        const startZ = worldBounds.min.z + z * chunkSize;

        return {
            min: new Vector3(startX, startY, startZ),
            max: new Vector3(
                Math.min(startX + chunkSize, worldBounds.max.x),
                Math.min(startY + chunkSize, worldBounds.max.y),
                Math.min(startZ + chunkSize, worldBounds.max.z)
            ),
            size: new Vector3(
                Math.min(chunkSize, worldBounds.max.x - startX),
                Math.min(chunkSize, worldBounds.max.y - startY),
                Math.min(chunkSize, worldBounds.max.z - startZ)
            )
        };
    }

    /**
     * Calculate density for a chunk using noise
     */
    calculateChunkDensity(chunkBounds, seed) {
        const center = chunkBounds.min.clone().add(chunkBounds.size.clone().multiplyScalar(0.5));

        // Use 3D noise for density variation
        const noiseScale = 0.001;
        const noise = this.noiseGenerator.noise3D(
            center.x * noiseScale,
            center.y * noiseScale,
            center.z * noiseScale,
            seed
        );

        // Convert noise (-1 to 1) to density multiplier (0.5 to 2.0)
        return this.config.asteroidDensity * (0.5 + (noise + 1) * 0.75);
    }

    /**
     * Generate asteroids for a chunk
     */
    async generateChunkAsteroids(chunk, seed) {
        const volume = chunk.bounds.size.x * chunk.bounds.size.y * chunk.bounds.size.z;
        const targetCount = Math.floor(volume * chunk.density);
        const actualCount = Math.min(targetCount, this.config.maxAsteroidsPerChunk);

        for (let i = 0; i < actualCount; i++) {
            const asteroid = await this.generateAsteroid(chunk, i, seed);
            chunk.asteroids.push(asteroid);
        }

        console.log(`Generated ${actualCount} asteroids for chunk ${chunk.id}`);
    }

    /**
     * Generate individual asteroid
     */
    async generateAsteroid(chunk, index, seed) {
        const chunkSeed = seed + index * 1000 + chunk.id.hashCode();

        // Random position within chunk
        const position = new Vector3(
            chunk.bounds.min.x + this.seededRandom(chunkSeed) * chunk.bounds.size.x,
            chunk.bounds.min.y + this.seededRandom(chunkSeed + 1) * chunk.bounds.size.y,
            chunk.bounds.min.z + this.seededRandom(chunkSeed + 2) * chunk.bounds.size.z
        );

        // Random rotation
        const rotation = new Quaternion(
            this.seededRandom(chunkSeed + 3),
            this.seededRandom(chunkSeed + 4),
            this.seededRandom(chunkSeed + 5),
            this.seededRandom(chunkSeed + 6)
        ).normalize();

        // Random scale
        const baseScale = 1.0 + this.seededRandom(chunkSeed + 7) * 2.0;
        const scale = new Vector3(baseScale, baseScale, baseScale);

        // Random angular velocity
        const angularVelocity = new Vector3(
            (this.seededRandom(chunkSeed + 8) - 0.5) * 0.1,
            (this.seededRandom(chunkSeed + 9) - 0.5) * 0.1,
            (this.seededRandom(chunkSeed + 10) - 0.5) * 0.1
        );

        // Asteroid type/material
        const typeIndex = Math.floor(this.seededRandom(chunkSeed + 11) * 5);
        const asteroidType = ['rocky', 'metallic', 'icy', 'crystalline', 'composite'][typeIndex];

        return {
            id: `${chunk.id}_asteroid_${index}`,
            position: position,
            rotation: rotation,
            scale: scale,
            angularVelocity: angularVelocity,
            type: asteroidType,
            seed: chunkSeed,
            synchronized: true
        };
    }

    /**
     * Create synchronization boundaries for seamless transitions
     */
    async createSynchronizationBoundaries(field, neighboringWorlds) {
        const boundaries = ['north', 'south', 'east', 'west', 'top', 'bottom'];

        for (const direction of boundaries) {
            const boundary = this.createBoundaryData(field, direction);
            field.boundaries.set(direction, boundary);

            // Create sync mapping if neighboring world exists
            const neighborWorld = this.findNeighborWorld(direction, neighboringWorlds);
            if (neighborWorld) {
                await this.createContinuityMapping(field.worldId, neighborWorld, direction);
            }
        }
    }

    /**
     * Create boundary data for synchronization
     */
    createBoundaryData(field, direction) {
        const boundary = {
            direction: direction,
            bounds: this.calculateBoundaryBounds(field.bounds, direction),
            asteroids: [],
            syncDistance: this.config.continuityDistance,
            synchronized: false
        };

        // Extract asteroids near boundary
        boundary.asteroids = this.extractBoundaryAsteroids(field, boundary);

        return boundary;
    }

    /**
     * Calculate boundary bounds for synchronization
     */
    calculateBoundaryBounds(worldBounds, direction) {
        const syncSize = this.config.syncBoundarySize;

        switch (direction) {
            case 'north':
                return {
                    min: new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.max.z - syncSize),
                    max: new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z),
                    size: new Vector3(worldBounds.size.x, worldBounds.size.y, syncSize)
                };
            case 'south':
                return {
                    min: new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z),
                    max: new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.min.z + syncSize),
                    size: new Vector3(worldBounds.size.x, worldBounds.size.y, syncSize)
                };
            case 'east':
                return {
                    min: new Vector3(worldBounds.max.x - syncSize, worldBounds.min.y, worldBounds.min.z),
                    max: new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z),
                    size: new Vector3(syncSize, worldBounds.size.y, worldBounds.size.z)
                };
            case 'west':
                return {
                    min: new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z),
                    max: new Vector3(worldBounds.min.x + syncSize, worldBounds.max.y, worldBounds.max.z),
                    size: new Vector3(syncSize, worldBounds.size.y, worldBounds.size.z)
                };
            case 'top':
                return {
                    min: new Vector3(worldBounds.min.x, worldBounds.max.y - syncSize, worldBounds.min.z),
                    max: new Vector3(worldBounds.max.x, worldBounds.max.y, worldBounds.max.z),
                    size: new Vector3(worldBounds.size.x, syncSize, worldBounds.size.z)
                };
            case 'bottom':
                return {
                    min: new Vector3(worldBounds.min.x, worldBounds.min.y, worldBounds.min.z),
                    max: new Vector3(worldBounds.max.x, worldBounds.min.y + syncSize, worldBounds.max.z),
                    size: new Vector3(worldBounds.size.x, syncSize, worldBounds.size.z)
                };
        }
    }

    /**
     * Extract asteroids near boundary for synchronization
     */
    extractBoundaryAsteroids(field, boundary) {
        const boundaryAsteroids = [];

        for (const [chunkId, chunk] of field.chunks.entries()) {
            for (const asteroid of chunk.asteroids) {
                if (this.isAsteroidInBoundary(asteroid.position, boundary.bounds)) {
                    boundaryAsteroids.push(asteroid);
                }
            }
        }

        return boundaryAsteroids;
    }

    /**
     * Check if asteroid is within boundary
     */
    isAsteroidInBoundary(position, bounds) {
        return position.x >= bounds.min.x && position.x <= bounds.max.x &&
               position.y >= bounds.min.y && position.y <= bounds.max.y &&
               position.z >= bounds.min.z && position.z <= bounds.max.z;
    }

    /**
     * Create continuity mapping between worlds
     */
    async createContinuityMapping(sourceWorldId, targetWorldId, direction) {
        const mappingId = `${sourceWorldId}_to_${targetWorldId}_${direction}`;

        const mapping = {
            id: mappingId,
            sourceWorld: sourceWorldId,
            targetWorld: targetWorldId,
            direction: direction,
            transform: this.calculateBoundaryTransform(direction),
            asteroidMapping: new Map(),
            synchronized: false
        };

        this.continuityMappings.set(mappingId, mapping);

        return mapping;
    }

    /**
     * Calculate transform for boundary mapping
     */
    calculateBoundaryTransform(direction) {
        const worldSize = new Vector3(1000, 500, 1000); // Should come from config

        switch (direction) {
            case 'north':
                return { offset: new Vector3(0, 0, -worldSize.z), rotation: new Quaternion() };
            case 'south':
                return { offset: new Vector3(0, 0, worldSize.z), rotation: new Quaternion() };
            case 'east':
                return { offset: new Vector3(-worldSize.x, 0, 0), rotation: new Quaternion() };
            case 'west':
                return { offset: new Vector3(worldSize.x, 0, 0), rotation: new Quaternion() };
            case 'top':
                return { offset: new Vector3(0, -worldSize.y, 0), rotation: new Quaternion() };
            case 'bottom':
                return { offset: new Vector3(0, worldSize.y, 0), rotation: new Quaternion() };
            default:
                return { offset: new Vector3(), rotation: new Quaternion() };
        }
    }

    /**
     * Synchronize field with neighboring worlds
     */
    async synchronizeWithNeighbors(field, neighboringWorlds) {
        this.profiler.startTimer('syncNeighbors');

        for (const neighborWorld of neighboringWorlds) {
            await this.synchronizeWithNeighbor(field, neighborWorld);
        }

        this.profiler.endTimer('syncNeighbors');
    }

    /**
     * Synchronize with a specific neighbor
     */
    async synchronizeWithNeighbor(field, neighborWorldId) {
        const neighborField = this.asteroidFields.get(neighborWorldId);
        if (!neighborField) return;

        // Find shared boundary
        const sharedBoundaries = this.findSharedBoundaries(field, neighborField);

        for (const boundaryPair of sharedBoundaries) {
            await this.synchronizeBoundaryPair(boundaryPair);
        }
    }

    /**
     * Find shared boundaries between fields
     */
    findSharedBoundaries(field1, field2) {
        const sharedBoundaries = [];

        for (const [direction1, boundary1] of field1.boundaries.entries()) {
            for (const [direction2, boundary2] of field2.boundaries.entries()) {
                if (this.areOppositeDirections(direction1, direction2)) {
                    sharedBoundaries.push({
                        field1: field1,
                        boundary1: boundary1,
                        field2: field2,
                        boundary2: boundary2
                    });
                }
            }
        }

        return sharedBoundaries;
    }

    /**
     * Check if directions are opposite
     */
    areOppositeDirections(dir1, dir2) {
        const opposites = {
            'north': 'south',
            'south': 'north',
            'east': 'west',
            'west': 'east',
            'top': 'bottom',
            'bottom': 'top'
        };

        return opposites[dir1] === dir2;
    }

    /**
     * Synchronize a pair of boundaries
     */
    async synchronizeBoundaryPair(boundaryPair) {
        const { field1, boundary1, field2, boundary2 } = boundaryPair;

        // Create mirror asteroids for seamless transition
        await this.createMirrorAsteroids(boundary1, boundary2);

        // Mark boundaries as synchronized
        boundary1.synchronized = true;
        boundary2.synchronized = true;

        console.log(`Synchronized boundaries: ${field1.worldId} -> ${field2.worldId}`);
    }

    /**
     * Create mirror asteroids for seamless transitions
     */
    async createMirrorAsteroids(boundary1, boundary2) {
        // Mirror asteroids from boundary1 to boundary2
        for (const asteroid of boundary1.asteroids) {
            const mirrorAsteroid = this.createMirrorAsteroid(asteroid, boundary1, boundary2);
            boundary2.asteroids.push(mirrorAsteroid);
        }

        // Mirror asteroids from boundary2 to boundary1
        for (const asteroid of boundary2.asteroids) {
            const mirrorAsteroid = this.createMirrorAsteroid(asteroid, boundary2, boundary1);
            boundary1.asteroids.push(mirrorAsteroid);
        }
    }

    /**
     * Create mirror asteroid for seamless transition
     */
    createMirrorAsteroid(originalAsteroid, sourceBoundary, targetBoundary) {
        const transform = this.calculateBoundaryTransform(targetBoundary.direction);

        return {
            id: `mirror_${originalAsteroid.id}`,
            position: originalAsteroid.position.clone().add(transform.offset),
            rotation: originalAsteroid.rotation.clone(),
            scale: originalAsteroid.scale.clone(),
            angularVelocity: originalAsteroid.angularVelocity.clone(),
            type: originalAsteroid.type,
            seed: originalAsteroid.seed,
            synchronized: true,
            isMirror: true,
            originalId: originalAsteroid.id
        };
    }

    /**
     * Update asteroid field animations
     */
    update(deltaTime) {
        if (!this.initialized) return;

        // Update all asteroid rotations
        for (const [worldId, field] of this.asteroidFields.entries()) {
            this.updateFieldAnimations(field, deltaTime);
        }
    }

    /**
     * Update field animations
     */
    updateFieldAnimations(field, deltaTime) {
        for (const [chunkId, chunk] of field.chunks.entries()) {
            for (const asteroid of chunk.asteroids) {
                // Update rotation based on angular velocity
                const rotationDelta = new Quaternion().setFromAxisAngle(
                    asteroid.angularVelocity.clone().normalize(),
                    asteroid.angularVelocity.length() * deltaTime
                );
                asteroid.rotation.multiply(rotationDelta);
            }
        }
    }

    /**
     * Utility methods
     */
    generateWorldSeed(worldId) {
        return this.masterSeed + worldId.hashCode();
    }

    seededRandom(seed) {
        // Simple seeded random number generator
        const x = Math.sin(seed) * 10000;
        return x - Math.floor(x);
    }

    findNeighborWorld(direction, neighboringWorlds) {
        // Find neighbor world in specific direction
        // This would typically be determined by world management system
        return neighboringWorlds.find(world => world.direction === direction)?.worldId || null;
    }

    setupPerformanceMonitoring() {
        this.profiler.addMetric('active_fields', () => this.asteroidFields.size);
        this.profiler.addMetric('total_asteroids', () => {
            let total = 0;
            for (const field of this.asteroidFields.values()) {
                for (const chunk of field.chunks.values()) {
                    total += chunk.asteroids.length;
                }
            }
            return total;
        });
        this.profiler.addMetric('sync_boundaries', () => this.continuityMappings.size);
    }

    /**
     * Public API
     */
    getAsteroidField(worldId) {
        return this.asteroidFields.get(worldId);
    }

    getFieldAsteroids(worldId) {
        const field = this.asteroidFields.get(worldId);
        if (!field) return [];

        const allAsteroids = [];
        for (const chunk of field.chunks.values()) {
            allAsteroids.push(...chunk.asteroids);
        }
        return allAsteroids;
    }

    getBoundaryAsteroids(worldId, direction) {
        const field = this.asteroidFields.get(worldId);
        if (!field) return [];

        const boundary = field.boundaries.get(direction);
        return boundary ? boundary.asteroids : [];
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.asteroidFields.clear();
        this.syncBoundaries.clear();
        this.continuityMappings.clear();
        this.activeSyncs.clear();
        this.profiler.destroy();
        this.initialized = false;
    }
}

// String hash code extension
String.prototype.hashCode = function() {
    let hash = 0;
    for (let i = 0; i < this.length; i++) {
        const char = this.charCodeAt(i);
        hash = ((hash << 5) - hash) + char;
        hash = hash & hash; // Convert to 32bit integer
    }
    return hash;
};

export default AsteroidFieldSynchronizer;