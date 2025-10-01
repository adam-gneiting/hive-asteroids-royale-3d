/**
 * SeamlessSpaceOrchestrator
 *
 * Main orchestrator for the seamless infinite space system.
 * Coordinates all components and manages the complete portal experience.
 *
 * Based on SeamlessSpaceArchitecture.md system integration specifications.
 */

import { Vector3, Quaternion } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

import { InvisiblePortalController } from './InvisiblePortalController.js';
import { PortalTransitionManager } from './PortalTransitionManager.js';
import { AsteroidFieldSynchronizer } from './AsteroidFieldSynchronizer.js';
import { EnvironmentContinuityManager } from './EnvironmentContinuityManager.js';
import { PortalAwareCulling } from './PortalAwareCulling.js';
import { SeamlessLODManager } from './SeamlessLODManager.js';
import { PhysicsContinuitySystem } from './PhysicsContinuitySystem.js';

export class SeamlessSpaceOrchestrator {
    constructor(config = {}) {
        this.config = {
            // System configuration
            worldSize: config.worldSize || new Vector3(1000, 500, 1000),
            enablePortals: config.enablePortals !== false,
            enablePhysicsContinuity: config.enablePhysicsContinuity !== false,
            enableEnvironmentContinuity: config.enableEnvironmentContinuity !== false,
            enableAsteroidSync: config.enableAsteroidSync !== false,

            // Performance configuration
            targetFPS: config.targetFPS || 60,
            performanceMode: config.performanceMode || 'balanced', // 'performance', 'balanced', 'quality'
            adaptiveQuality: config.adaptiveQuality !== false,

            // Mobile optimizations
            mobileOptimizations: config.mobileOptimizations !== false,
            memoryBudget: config.memoryBudget || 512 * 1024 * 1024, // 512MB

            ...config
        };

        // Core systems
        this.portalSystem = null;
        this.transitionManager = null;
        this.asteroidSynchronizer = null;
        this.environmentManager = null;
        this.cullingSystem = null;
        this.lodManager = null;
        this.physicsSystem = null;

        // External dependencies (injected)
        this.camera = null;
        this.physicsEngine = null;
        this.renderingSystems = null;
        this.worldLoader = null;
        this.audioManager = null;

        // System state
        this.currentWorld = null;
        this.activePortals = new Map();
        this.systemHealth = {
            performance: 1.0,
            memory: 0.0,
            errors: 0,
            warnings: 0
        };

        // Performance monitoring
        this.profiler = new PerformanceProfiler('SeamlessSpace');
        this.frameStats = {
            frameTime: 0,
            drawCalls: 0,
            triangles: 0,
            culledObjects: 0,
            visibleObjects: 0
        };

        // Update timing
        this.lastUpdateTime = 0;
        this.deltaTimeAccumulator = 0;
        this.updateFrequency = 1.0 / 60.0; // 60 FPS

        this.initialized = false;
    }

    /**
     * Initialize the seamless space orchestrator
     */
    async initialize(dependencies) {
        this.profiler.startTimer('initialization');

        try {
            // Store dependencies
            this.camera = dependencies.camera;
            this.physicsEngine = dependencies.physicsEngine;
            this.renderingSystems = dependencies.renderingSystems;
            this.worldLoader = dependencies.worldLoader;
            this.audioManager = dependencies.audioManager;

            // Validate dependencies
            this.validateDependencies();

            // Initialize components in dependency order
            await this.initializeComponents();

            // Setup system coordination
            this.setupSystemCoordination();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            // Initialize current world
            await this.initializeCurrentWorld();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('SeamlessSpaceOrchestrator initialized successfully');
            return true;
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize SeamlessSpaceOrchestrator:', error);
            this.systemHealth.errors++;
            throw error;
        }
    }

    /**
     * Validate required dependencies
     */
    validateDependencies() {
        const required = ['camera', 'physicsEngine', 'renderingSystems', 'worldLoader', 'audioManager'];
        const missing = required.filter(dep => !this[dep]);

        if (missing.length > 0) {
            throw new Error(`Missing required dependencies: ${missing.join(', ')}`);
        }
    }

    /**
     * Initialize all system components
     */
    async initializeComponents() {
        const deviceCapabilities = this.detectDeviceCapabilities();

        // Initialize portal system
        if (this.config.enablePortals) {
            this.portalSystem = new InvisiblePortalController({
                worldBounds: {
                    size: this.config.worldSize,
                    center: new Vector3(0, 0, 0)
                }
            });
            await this.portalSystem.initialize();
        }

        // Initialize transition manager
        this.transitionManager = new PortalTransitionManager({
            memoryBudget: this.config.memoryBudget
        });
        await this.transitionManager.initialize({
            worldLoader: this.worldLoader,
            cameraController: this.camera,
            audioManager: this.audioManager,
            environmentManager: null // Will be set after environment manager init
        });

        // Initialize environment continuity
        if (this.config.enableEnvironmentContinuity) {
            this.environmentManager = new EnvironmentContinuityManager();
            await this.environmentManager.initialize(this.renderingSystems);

            // Update transition manager reference
            this.transitionManager.environmentManager = this.environmentManager;
        }

        // Initialize asteroid synchronization
        if (this.config.enableAsteroidSync) {
            this.asteroidSynchronizer = new AsteroidFieldSynchronizer({
                fieldRadius: this.config.worldSize.length() / 2,
                seedSyncEnabled: true
            });
            await this.asteroidSynchronizer.initialize();
        }

        // Initialize culling system
        this.cullingSystem = new PortalAwareCulling({
            aggressiveCulling: this.config.mobileOptimizations,
            targetFPS: this.config.targetFPS
        });
        await this.cullingSystem.initialize(this.camera, deviceCapabilities);

        // Initialize LOD manager
        this.lodManager = new SeamlessLODManager({
            aggressiveLOD: this.config.mobileOptimizations,
            performanceBasedLOD: this.config.adaptiveQuality
        });
        await this.lodManager.initialize(this.camera, deviceCapabilities);

        // Initialize physics continuity
        if (this.config.enablePhysicsContinuity) {
            this.physicsSystem = new PhysicsContinuitySystem();
            await this.physicsSystem.initialize(this.physicsEngine);
        }
    }

    /**
     * Detect device capabilities for optimization
     */
    detectDeviceCapabilities() {
        // Basic device capability detection
        // In a real implementation, this would use actual device detection APIs
        return {
            gpu: {
                performance: this.estimateGPUPerformance(),
                memory: this.estimateGPUMemory()
            },
            memory: this.estimateSystemMemory(),
            cores: navigator.hardwareConcurrency || 4,
            mobile: this.isMobileDevice()
        };
    }

    estimateGPUPerformance() {
        // Simplified GPU performance estimation
        const canvas = document.createElement('canvas');
        const gl = canvas.getContext('webgl') || canvas.getContext('experimental-webgl');

        if (!gl) return 0.3;

        const renderer = gl.getParameter(gl.RENDERER) || '';

        // Basic heuristics
        if (renderer.includes('Mali') || renderer.includes('Adreno')) return 0.4;
        if (renderer.includes('GeForce') || renderer.includes('Radeon')) return 0.8;
        if (renderer.includes('Intel')) return 0.5;

        return 0.6; // Default
    }

    estimateGPUMemory() {
        // Estimate based on screen resolution and device type
        const pixelRatio = window.devicePixelRatio || 1;
        const screenPixels = window.screen.width * window.screen.height * pixelRatio;

        if (screenPixels > 2000000) return 4096; // High resolution
        if (screenPixels > 1000000) return 2048; // Medium resolution
        return 1024; // Low resolution
    }

    estimateSystemMemory() {
        // Use navigator.deviceMemory if available
        if (navigator.deviceMemory) {
            return navigator.deviceMemory * 1024; // Convert GB to MB
        }

        // Fallback estimation
        return this.isMobileDevice() ? 2048 : 4096;
    }

    isMobileDevice() {
        return /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent);
    }

    /**
     * Setup coordination between systems
     */
    setupSystemCoordination() {
        // Setup portal transition coordination
        if (this.portalSystem && this.transitionManager) {
            this.portalSystem.onTransitionStart = this.handlePortalTransitionStart.bind(this);
            this.portalSystem.onTransitionCrossing = this.handlePortalTransitionCrossing.bind(this);
        }

        // Setup performance coordination
        this.setupPerformanceCoordination();
    }

    /**
     * Setup performance coordination between systems
     */
    setupPerformanceCoordination() {
        // Monitor frame rate and adapt quality
        setInterval(() => {
            this.updateAdaptiveQuality();
        }, 1000); // Check every second

        // Monitor memory usage
        setInterval(() => {
            this.checkMemoryUsage();
        }, 5000); // Check every 5 seconds
    }

    /**
     * Initialize current world
     */
    async initializeCurrentWorld() {
        this.currentWorld = 'main_world';

        // Create asteroid field for current world
        if (this.asteroidSynchronizer) {
            const worldBounds = {
                min: this.config.worldSize.clone().multiplyScalar(-0.5),
                max: this.config.worldSize.clone().multiplyScalar(0.5),
                size: this.config.worldSize.clone()
            };

            await this.asteroidSynchronizer.createAsteroidField(
                this.currentWorld,
                worldBounds,
                this.getNeighboringWorlds()
            );
        }

        // Set initial environment
        if (this.environmentManager) {
            await this.environmentManager.transitionToEnvironment('deep_space');
        }
    }

    /**
     * Get neighboring worlds for current world
     */
    getNeighboringWorlds() {
        return [
            { worldId: 'north_world', direction: 'north' },
            { worldId: 'south_world', direction: 'south' },
            { worldId: 'east_world', direction: 'east' },
            { worldId: 'west_world', direction: 'west' },
            { worldId: 'top_world', direction: 'top' },
            { worldId: 'bottom_world', direction: 'bottom' }
        ];
    }

    /**
     * Main update loop
     */
    update(deltaTime) {
        if (!this.initialized) return;

        this.profiler.startTimer('update');

        try {
            // Accumulate delta time for fixed timestep updates
            this.deltaTimeAccumulator += deltaTime;

            // Update systems at fixed frequency
            while (this.deltaTimeAccumulator >= this.updateFrequency) {
                this.fixedUpdate(this.updateFrequency);
                this.deltaTimeAccumulator -= this.updateFrequency;
            }

            // Update frame-dependent systems
            this.frameUpdate(deltaTime);

            // Update performance stats
            this.updateFrameStats(deltaTime);

            this.profiler.endTimer('update');
        } catch (error) {
            this.profiler.endTimer('update');
            console.error('Error in orchestrator update:', error);
            this.systemHealth.errors++;
        }
    }

    /**
     * Fixed timestep update for consistent simulation
     */
    fixedUpdate(deltaTime) {
        const playerPosition = this.camera.position;
        const playerVelocity = this.calculatePlayerVelocity();

        // Update portal system
        if (this.portalSystem) {
            this.portalSystem.update(deltaTime, playerPosition, playerVelocity);
        }

        // Update physics continuity
        if (this.physicsSystem) {
            this.physicsSystem.update(deltaTime);
        }

        // Update asteroid synchronization
        if (this.asteroidSynchronizer) {
            this.asteroidSynchronizer.update(deltaTime);
        }

        // Update transition manager
        if (this.transitionManager) {
            this.transitionManager.update(deltaTime);
        }
    }

    /**
     * Frame-dependent update for rendering systems
     */
    frameUpdate(deltaTime) {
        // Update LOD manager
        if (this.lodManager) {
            this.lodManager.update(deltaTime);
        }

        // Update environment continuity
        if (this.environmentManager) {
            this.environmentManager.update(deltaTime);
        }

        // Update culling system
        if (this.cullingSystem) {
            this.updateCullingSystem(deltaTime);
        }
    }

    /**
     * Update culling system with current scene
     */
    updateCullingSystem(deltaTime) {
        // Get current scene objects
        const sceneObjects = this.getCurrentSceneObjects();

        // Update culling system with current portals
        if (this.portalSystem) {
            const portals = this.portalSystem.getAllPortals();
            this.cullingSystem.updatePortals(portals);
        }

        // Perform culling
        const cullingResults = this.cullingSystem.performCulling(sceneObjects, deltaTime);

        // Update frame stats
        this.frameStats.culledObjects = cullingResults.culled.length;
        this.frameStats.visibleObjects = cullingResults.visible.length;
        this.frameStats.drawCalls = this.cullingSystem.getFrameStats().drawCalls;
        this.frameStats.triangles = this.cullingSystem.getFrameStats().triangles;
    }

    /**
     * Get current scene objects for culling
     */
    getCurrentSceneObjects() {
        // Get asteroids from current world
        let sceneObjects = [];

        if (this.asteroidSynchronizer) {
            const asteroids = this.asteroidSynchronizer.getFieldAsteroids(this.currentWorld);
            sceneObjects = sceneObjects.concat(asteroids.map(asteroid => ({
                id: asteroid.id,
                position: asteroid.position,
                boundingBox: this.calculateAsteroidBoundingBox(asteroid),
                drawCalls: 1,
                triangleCount: 100
            })));
        }

        // Add other scene objects here (ships, effects, etc.)

        return sceneObjects;
    }

    /**
     * Calculate asteroid bounding box
     */
    calculateAsteroidBoundingBox(asteroid) {
        const size = asteroid.scale || new Vector3(1, 1, 1);
        return {
            min: asteroid.position.clone().sub(size.clone().multiplyScalar(0.5)),
            max: asteroid.position.clone().add(size.clone().multiplyScalar(0.5)),
            getCenter: () => asteroid.position.clone(),
            getSize: () => size.clone()
        };
    }

    /**
     * Calculate player velocity for portal detection
     */
    calculatePlayerVelocity() {
        // Simple velocity calculation based on position change
        const currentPosition = this.camera.position;
        const deltaTime = 0.016; // Assume 60 FPS

        if (this.lastPlayerPosition) {
            const velocity = currentPosition.clone().sub(this.lastPlayerPosition).divideScalar(deltaTime);
            this.lastPlayerPosition = currentPosition.clone();
            return velocity;
        } else {
            this.lastPlayerPosition = currentPosition.clone();
            return new Vector3(0, 0, 0);
        }
    }

    /**
     * Handle portal transition start
     */
    handlePortalTransitionStart(portal, transitionState) {
        console.log(`Portal transition started: ${portal.direction}`);

        // Coordinate all systems for transition
        this.coordinatePortalTransition(portal, transitionState);
    }

    /**
     * Handle portal transition crossing
     */
    handlePortalTransitionCrossing(portalId, transitionState) {
        console.log(`Portal transition crossing: ${portalId}`);

        // Update systems as player crosses portal
        this.updateSystemsForCrossing(portalId, transitionState);
    }

    /**
     * Coordinate all systems for portal transition
     */
    async coordinatePortalTransition(portal, transitionState) {
        try {
            // Start transition manager
            if (this.transitionManager) {
                await this.transitionManager.handlePortalTransition(
                    portal,
                    transitionState.startPosition,
                    transitionState.startVelocity
                );
            }

            // Update environment if needed
            if (this.environmentManager) {
                const targetEnvironment = this.getEnvironmentForWorld(portal.targetWorld);
                if (targetEnvironment) {
                    await this.environmentManager.transitionToEnvironment(targetEnvironment);
                }
            }

            // Handle physics objects crossing portal
            if (this.physicsSystem) {
                const nearbyObjects = this.getNearbyPhysicsObjects(portal);
                for (const obj of nearbyObjects) {
                    await this.physicsSystem.handlePortalTransition(obj.id, portal, {});
                }
            }

        } catch (error) {
            console.error('Error coordinating portal transition:', error);
            this.systemHealth.errors++;
        }
    }

    /**
     * Update systems when player crosses portal
     */
    updateSystemsForCrossing(portalId, transitionState) {
        // Update current world
        const portal = this.portalSystem.getPortal(portalId);
        if (portal) {
            this.currentWorld = portal.targetWorld;
        }

        // Update active portals
        this.updateActivePortals();
    }

    /**
     * Get environment for world
     */
    getEnvironmentForWorld(worldId) {
        const environmentMap = {
            'main_world': 'deep_space',
            'north_world': 'nebula_field',
            'south_world': 'asteroid_belt',
            'east_world': 'stellar_nursery',
            'west_world': 'void_space',
            'top_world': 'stellar_nursery',
            'bottom_world': 'void_space'
        };

        return environmentMap[worldId] || 'deep_space';
    }

    /**
     * Get nearby physics objects for portal
     */
    getNearbyPhysicsObjects(portal) {
        if (!this.physicsSystem) return [];

        const allObjects = this.physicsSystem.getAllPhysicsObjects();
        const portalPosition = portal.boundary.position;
        const maxDistance = 25.0;

        return allObjects.filter(obj => {
            const distance = obj.position.distanceTo(portalPosition);
            return distance <= maxDistance;
        });
    }

    /**
     * Update active portals based on current world
     */
    updateActivePortals() {
        if (!this.portalSystem) return;

        const allPortals = this.portalSystem.getAllPortals();
        this.activePortals.clear();

        for (const portal of allPortals) {
            if (portal.sourceWorld === this.currentWorld) {
                this.activePortals.set(portal.id, portal);
            }
        }
    }

    /**
     * Update frame statistics
     */
    updateFrameStats(deltaTime) {
        this.frameStats.frameTime = deltaTime * 1000; // Convert to milliseconds

        // Update system health
        const targetFrameTime = 1000 / this.config.targetFPS;
        this.systemHealth.performance = targetFrameTime / this.frameStats.frameTime;
    }

    /**
     * Update adaptive quality based on performance
     */
    updateAdaptiveQuality() {
        if (!this.config.adaptiveQuality) return;

        const avgFrameTime = this.frameStats.frameTime;
        const targetFrameTime = 1000 / this.config.targetFPS;
        const performanceRatio = targetFrameTime / avgFrameTime;

        // Adjust quality based on performance
        if (performanceRatio < 0.8) {
            // Performance is poor, reduce quality
            this.reduceQuality();
        } else if (performanceRatio > 1.2) {
            // Performance is good, increase quality
            this.increaseQuality();
        }
    }

    /**
     * Reduce quality for better performance
     */
    reduceQuality() {
        if (this.cullingSystem) {
            this.cullingSystem.setAggressiveCulling(true);
        }

        if (this.lodManager) {
            this.lodManager.setLODBias(1);
            this.lodManager.setAggressiveLOD(true);
        }

        this.systemHealth.warnings++;
        console.log('Reduced quality for better performance');
    }

    /**
     * Increase quality when performance allows
     */
    increaseQuality() {
        if (this.cullingSystem) {
            this.cullingSystem.setAggressiveCulling(false);
        }

        if (this.lodManager) {
            this.lodManager.setLODBias(-1);
            this.lodManager.setAggressiveLOD(false);
        }

        console.log('Increased quality due to good performance');
    }

    /**
     * Check memory usage across systems
     */
    checkMemoryUsage() {
        let totalMemory = 0;

        // Estimate memory usage
        if (this.transitionManager) {
            const cacheSize = this.transitionManager.getWorldCache().length;
            totalMemory += cacheSize * 50 * 1024 * 1024; // Estimate 50MB per world
        }

        if (this.asteroidSynchronizer) {
            const fieldCount = this.asteroidSynchronizer.asteroidFields?.size || 0;
            totalMemory += fieldCount * 10 * 1024 * 1024; // Estimate 10MB per field
        }

        this.systemHealth.memory = totalMemory / this.config.memoryBudget;

        // Clean up if memory usage is high
        if (this.systemHealth.memory > 0.8) {
            this.cleanupMemory();
        }
    }

    /**
     * Cleanup memory when usage is high
     */
    cleanupMemory() {
        console.log('Cleaning up memory due to high usage');

        // Cleanup world cache
        if (this.transitionManager) {
            this.transitionManager.cleanupWorldCache();
        }

        // Cleanup inactive asteroid fields
        if (this.asteroidSynchronizer) {
            // Could implement field cleanup here
        }
    }

    /**
     * Setup comprehensive performance monitoring
     */
    setupPerformanceMonitoring() {
        this.profiler.addMetric('frame_time', () => this.frameStats.frameTime);
        this.profiler.addMetric('draw_calls', () => this.frameStats.drawCalls);
        this.profiler.addMetric('triangles', () => this.frameStats.triangles);
        this.profiler.addMetric('visible_objects', () => this.frameStats.visibleObjects);
        this.profiler.addMetric('culled_objects', () => this.frameStats.culledObjects);
        this.profiler.addMetric('system_performance', () => this.systemHealth.performance);
        this.profiler.addMetric('memory_usage', () => this.systemHealth.memory);
        this.profiler.addMetric('active_portals', () => this.activePortals.size);
        this.profiler.addMetric('current_world', () => this.currentWorld);
    }

    /**
     * Public API
     */
    getCurrentWorld() {
        return this.currentWorld;
    }

    getActivePortals() {
        return Array.from(this.activePortals.values());
    }

    getSystemHealth() {
        return { ...this.systemHealth };
    }

    getFrameStats() {
        return { ...this.frameStats };
    }

    getPerformanceMetrics() {
        const metrics = {
            orchestrator: this.profiler.getMetrics(),
            portal: this.portalSystem?.getPerformanceMetrics() || {},
            transition: this.transitionManager?.getPerformanceMetrics() || {},
            culling: this.cullingSystem?.getPerformanceMetrics() || {},
            lod: this.lodManager?.getPerformanceMetrics() || {},
            physics: this.physicsSystem?.getPerformanceMetrics() || {},
            asteroids: this.asteroidSynchronizer?.getPerformanceMetrics() || {},
            environment: this.environmentManager?.getPerformanceMetrics() || {}
        };

        return metrics;
    }

    /**
     * Manual system control
     */
    async teleportToWorld(worldId) {
        console.log(`Teleporting to world: ${worldId}`);

        this.currentWorld = worldId;

        // Update environment
        if (this.environmentManager) {
            const environment = this.getEnvironmentForWorld(worldId);
            await this.environmentManager.transitionToEnvironment(environment);
        }

        // Create asteroid field if needed
        if (this.asteroidSynchronizer) {
            const existingField = this.asteroidSynchronizer.getAsteroidField(worldId);
            if (!existingField) {
                const worldBounds = {
                    min: this.config.worldSize.clone().multiplyScalar(-0.5),
                    max: this.config.worldSize.clone().multiplyScalar(0.5),
                    size: this.config.worldSize.clone()
                };

                await this.asteroidSynchronizer.createAsteroidField(
                    worldId,
                    worldBounds,
                    this.getNeighboringWorlds()
                );
            }
        }

        this.updateActivePortals();
    }

    setPerformanceMode(mode) {
        this.config.performanceMode = mode;

        switch (mode) {
            case 'performance':
                this.setPerformanceSettings(true);
                break;
            case 'quality':
                this.setPerformanceSettings(false);
                break;
            case 'balanced':
            default:
                this.setBalancedSettings();
                break;
        }
    }

    setPerformanceSettings(aggressive) {
        if (this.cullingSystem) {
            this.cullingSystem.setAggressiveCulling(aggressive);
        }

        if (this.lodManager) {
            this.lodManager.setAggressiveLOD(aggressive);
            this.lodManager.setLODBias(aggressive ? 2 : 0);
        }
    }

    setBalancedSettings() {
        const capabilities = this.detectDeviceCapabilities();
        const isLowEnd = capabilities.gpu.performance < 0.5 || capabilities.memory < 2048;

        this.setPerformanceSettings(isLowEnd);
    }

    destroy() {
        // Destroy all systems
        if (this.portalSystem) this.portalSystem.destroy();
        if (this.transitionManager) this.transitionManager.destroy();
        if (this.asteroidSynchronizer) this.asteroidSynchronizer.destroy();
        if (this.environmentManager) this.environmentManager.destroy();
        if (this.cullingSystem) this.cullingSystem.destroy();
        if (this.lodManager) this.lodManager.destroy();
        if (this.physicsSystem) this.physicsSystem.destroy();

        // Clear state
        this.activePortals.clear();
        this.profiler.destroy();

        this.initialized = false;
        console.log('SeamlessSpaceOrchestrator destroyed');
    }
}

export default SeamlessSpaceOrchestrator;