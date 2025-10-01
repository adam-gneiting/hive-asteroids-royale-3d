/**
 * PortalTransitionManager
 *
 * Manages seamless transitions between world chunks through invisible portals.
 * Handles world loading, camera transitions, and visual continuity.
 *
 * Based on SeamlessSpaceArchitecture.md specifications.
 */

import { Vector3, Quaternion } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class PortalTransitionManager {
    constructor(config = {}) {
        this.config = {
            preloadDistance: config.preloadDistance || 100.0,
            transitionDuration: config.transitionDuration || 0.5,
            maxConcurrentTransitions: config.maxConcurrentTransitions || 2,
            memoryBudget: config.memoryBudget || 512 * 1024 * 1024, // 512MB
            ...config
        };

        // Core systems
        this.activeTransitions = new Map();
        this.worldCache = new Map();
        this.preloadedWorlds = new Set();
        this.profiler = new PerformanceProfiler('TransitionManager');

        // World management
        this.currentWorld = null;
        this.worldLoader = null;
        this.cameraController = null;
        this.audioManager = null;

        // Transition state
        this.isTransitioning = false;
        this.transitionQueue = [];

        this.initialized = false;
    }

    /**
     * Initialize the transition manager
     */
    async initialize(dependencies) {
        this.profiler.startTimer('initialization');

        try {
            // Set dependencies
            this.worldLoader = dependencies.worldLoader;
            this.cameraController = dependencies.cameraController;
            this.audioManager = dependencies.audioManager;
            this.environmentManager = dependencies.environmentManager;

            // Initialize world cache
            this.initializeWorldCache();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('PortalTransitionManager initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize PortalTransitionManager:', error);
            throw error;
        }
    }

    /**
     * Initialize world caching system
     */
    initializeWorldCache() {
        this.worldCache.clear();
        this.preloadedWorlds.clear();

        // Setup memory management
        this.setupMemoryManagement();
    }

    /**
     * Handle portal transition request
     */
    async handlePortalTransition(portal, playerPosition, playerVelocity) {
        this.profiler.startTimer('handleTransition');

        try {
            // Check if we can handle this transition
            if (!this.canHandleTransition(portal)) {
                console.warn('Cannot handle transition - queue or processing', portal.id);
                this.queueTransition(portal, playerPosition, playerVelocity);
                return;
            }

            // Start transition
            const transitionId = await this.startTransition(portal, playerPosition, playerVelocity);

            this.profiler.endTimer('handleTransition');
            return transitionId;
        } catch (error) {
            this.profiler.endTimer('handleTransition');
            console.error('Failed to handle portal transition:', error);
            throw error;
        }
    }

    /**
     * Check if we can handle a new transition
     */
    canHandleTransition(portal) {
        return this.activeTransitions.size < this.config.maxConcurrentTransitions &&
               !this.isTransitioning;
    }

    /**
     * Queue transition for later processing
     */
    queueTransition(portal, playerPosition, playerVelocity) {
        this.transitionQueue.push({
            portal,
            playerPosition: playerPosition.clone(),
            playerVelocity: playerVelocity.clone(),
            timestamp: Date.now()
        });
    }

    /**
     * Start a portal transition
     */
    async startTransition(portal, playerPosition, playerVelocity) {
        this.profiler.startTimer('startTransition');

        const transitionId = `transition_${Date.now()}_${Math.random().toString(36).substr(2, 9)}`;

        try {
            // Create transition state
            const transitionState = {
                id: transitionId,
                portal: portal,
                startTime: Date.now(),
                duration: this.config.transitionDuration * 1000,
                phase: 'preparing',
                progress: 0,

                // Player state
                startPosition: playerPosition.clone(),
                startVelocity: playerVelocity.clone(),
                targetPosition: this.calculateTargetPosition(portal, playerPosition),

                // World state
                sourceWorld: portal.sourceWorld,
                targetWorld: portal.targetWorld,

                // Transition components
                cameraTransition: null,
                audioTransition: null,
                environmentTransition: null
            };

            this.activeTransitions.set(transitionId, transitionState);
            this.isTransitioning = true;

            // Prepare transition
            await this.prepareTransition(transitionState);

            // Execute transition phases
            await this.executeTransition(transitionState);

            this.profiler.endTimer('startTransition');
            return transitionId;
        } catch (error) {
            this.profiler.endTimer('startTransition');
            this.activeTransitions.delete(transitionId);
            this.isTransitioning = false;
            console.error('Failed to start transition:', error);
            throw error;
        }
    }

    /**
     * Calculate target position after portal transition
     */
    calculateTargetPosition(portal, currentPosition) {
        const direction = portal.direction;
        const worldSize = this.config.worldSize || new Vector3(1000, 500, 1000);

        // Calculate position mapping across portal
        let targetPosition = currentPosition.clone();

        switch (direction) {
            case 'NORTH':
                targetPosition.z = -worldSize.z / 2 + (currentPosition.z + worldSize.z / 2);
                break;
            case 'SOUTH':
                targetPosition.z = worldSize.z / 2 - (worldSize.z / 2 - currentPosition.z);
                break;
            case 'EAST':
                targetPosition.x = -worldSize.x / 2 + (currentPosition.x + worldSize.x / 2);
                break;
            case 'WEST':
                targetPosition.x = worldSize.x / 2 - (worldSize.x / 2 - currentPosition.x);
                break;
            case 'TOP':
                targetPosition.y = -worldSize.y / 2 + (currentPosition.y + worldSize.y / 2);
                break;
            case 'BOTTOM':
                targetPosition.y = worldSize.y / 2 - (worldSize.y / 2 - currentPosition.y);
                break;
        }

        return targetPosition;
    }

    /**
     * Prepare transition resources
     */
    async prepareTransition(transitionState) {
        this.profiler.startTimer('prepareTransition');

        try {
            transitionState.phase = 'preparing';

            // Preload target world if not already loaded
            await this.preloadTargetWorld(transitionState.targetWorld);

            // Prepare camera transition
            transitionState.cameraTransition = await this.prepareCameraTransition(transitionState);

            // Prepare audio transition
            transitionState.audioTransition = await this.prepareAudioTransition(transitionState);

            // Prepare environment transition
            transitionState.environmentTransition = await this.prepareEnvironmentTransition(transitionState);

            transitionState.phase = 'ready';
            this.profiler.endTimer('prepareTransition');
        } catch (error) {
            this.profiler.endTimer('prepareTransition');
            console.error('Failed to prepare transition:', error);
            throw error;
        }
    }

    /**
     * Preload target world
     */
    async preloadTargetWorld(worldId) {
        if (this.preloadedWorlds.has(worldId) || this.worldCache.has(worldId)) {
            return; // Already loaded
        }

        this.profiler.startTimer('preloadWorld');

        try {
            const worldData = await this.worldLoader.loadWorld(worldId);
            this.worldCache.set(worldId, worldData);
            this.preloadedWorlds.add(worldId);

            this.profiler.endTimer('preloadWorld');
            console.log(`Preloaded world: ${worldId}`);
        } catch (error) {
            this.profiler.endTimer('preloadWorld');
            console.error(`Failed to preload world ${worldId}:`, error);
            throw error;
        }
    }

    /**
     * Prepare camera transition
     */
    async prepareCameraTransition(transitionState) {
        const cameraTransition = {
            startPosition: this.cameraController.getPosition(),
            startRotation: this.cameraController.getRotation(),
            targetPosition: this.calculateTargetCameraPosition(transitionState),
            targetRotation: this.calculateTargetCameraRotation(transitionState),
            interpolationType: 'smooth',
            duration: transitionState.duration
        };

        return cameraTransition;
    }

    /**
     * Prepare audio transition
     */
    async prepareAudioTransition(transitionState) {
        const audioTransition = {
            fadeOut: {
                duration: transitionState.duration * 0.3,
                targetVolume: 0
            },
            fadeIn: {
                duration: transitionState.duration * 0.3,
                delay: transitionState.duration * 0.7,
                targetVolume: 1
            },
            environmentSound: await this.audioManager.getEnvironmentSound(transitionState.targetWorld)
        };

        return audioTransition;
    }

    /**
     * Prepare environment transition
     */
    async prepareEnvironmentTransition(transitionState) {
        const environmentTransition = {
            sourceEnvironment: await this.environmentManager.getCurrentEnvironment(),
            targetEnvironment: await this.environmentManager.getEnvironment(transitionState.targetWorld),
            blendType: 'crossfade',
            duration: transitionState.duration
        };

        return environmentTransition;
    }

    /**
     * Execute the complete transition
     */
    async executeTransition(transitionState) {
        this.profiler.startTimer('executeTransition');

        try {
            transitionState.phase = 'executing';

            // Start all transition components
            const transitionPromises = [
                this.executeCameraTransition(transitionState),
                this.executeAudioTransition(transitionState),
                this.executeEnvironmentTransition(transitionState),
                this.executeWorldTransition(transitionState)
            ];

            // Wait for all transitions to complete
            await Promise.all(transitionPromises);

            // Complete transition
            await this.completeTransition(transitionState);

            this.profiler.endTimer('executeTransition');
        } catch (error) {
            this.profiler.endTimer('executeTransition');
            console.error('Failed to execute transition:', error);
            throw error;
        }
    }

    /**
     * Execute camera transition
     */
    async executeCameraTransition(transitionState) {
        const { cameraTransition } = transitionState;

        return new Promise((resolve) => {
            const startTime = Date.now();
            const duration = cameraTransition.duration;

            const updateCamera = () => {
                const elapsed = Date.now() - startTime;
                const progress = Math.min(1, elapsed / duration);

                // Smooth interpolation
                const smoothProgress = this.smoothstep(progress);

                // Interpolate position
                const currentPosition = cameraTransition.startPosition.clone().lerp(
                    cameraTransition.targetPosition,
                    smoothProgress
                );

                // Interpolate rotation
                const currentRotation = cameraTransition.startRotation.clone().slerp(
                    cameraTransition.targetRotation,
                    smoothProgress
                );

                // Update camera
                this.cameraController.setPosition(currentPosition);
                this.cameraController.setRotation(currentRotation);

                if (progress >= 1) {
                    resolve();
                } else {
                    requestAnimationFrame(updateCamera);
                }
            };

            updateCamera();
        });
    }

    /**
     * Execute audio transition
     */
    async executeAudioTransition(transitionState) {
        const { audioTransition } = transitionState;

        // Start fade out
        this.audioManager.fadeOut(audioTransition.fadeOut.duration);

        // Wait for fade out to complete
        await this.wait(audioTransition.fadeOut.duration);

        // Switch to new environment audio
        await this.audioManager.setEnvironmentSound(audioTransition.environmentSound);

        // Start fade in
        this.audioManager.fadeIn(audioTransition.fadeIn.duration);
    }

    /**
     * Execute environment transition
     */
    async executeEnvironmentTransition(transitionState) {
        const { environmentTransition } = transitionState;

        return this.environmentManager.transitionEnvironment(
            environmentTransition.sourceEnvironment,
            environmentTransition.targetEnvironment,
            environmentTransition.blendType,
            environmentTransition.duration
        );
    }

    /**
     * Execute world transition
     */
    async executeWorldTransition(transitionState) {
        // Activate target world
        await this.worldLoader.activateWorld(transitionState.targetWorld);

        // Deactivate source world (with delay for smooth transition)
        setTimeout(() => {
            this.worldLoader.deactivateWorld(transitionState.sourceWorld);
        }, transitionState.duration);

        // Update current world reference
        this.currentWorld = transitionState.targetWorld;
    }

    /**
     * Complete transition and cleanup
     */
    async completeTransition(transitionState) {
        transitionState.phase = 'completed';
        transitionState.progress = 1;

        // Cleanup transition state
        this.activeTransitions.delete(transitionState.id);
        this.isTransitioning = false;

        // Process queued transitions
        this.processTransitionQueue();

        // Cleanup old worlds to manage memory
        this.cleanupWorldCache();

        console.log(`Transition ${transitionState.id} completed successfully`);
    }

    /**
     * Process queued transitions
     */
    async processTransitionQueue() {
        if (this.transitionQueue.length > 0 && this.canHandleTransition()) {
            const queuedTransition = this.transitionQueue.shift();

            // Check if transition is still valid (not too old)
            const age = Date.now() - queuedTransition.timestamp;
            if (age < 5000) { // 5 second timeout
                await this.handlePortalTransition(
                    queuedTransition.portal,
                    queuedTransition.playerPosition,
                    queuedTransition.playerVelocity
                );
            }
        }
    }

    /**
     * Update transition states
     */
    update(deltaTime) {
        if (!this.initialized) return;

        for (const [transitionId, transitionState] of this.activeTransitions.entries()) {
            const elapsed = Date.now() - transitionState.startTime;
            transitionState.progress = Math.min(1, elapsed / transitionState.duration);

            // Update transition phase
            if (transitionState.progress > 0.9 && transitionState.phase === 'executing') {
                transitionState.phase = 'finishing';
            }
        }
    }

    /**
     * Utility methods
     */
    calculateTargetCameraPosition(transitionState) {
        // Calculate camera position after transition
        return transitionState.targetPosition.clone();
    }

    calculateTargetCameraRotation(transitionState) {
        // Maintain camera rotation across transition
        return this.cameraController.getRotation();
    }

    smoothstep(t) {
        return t * t * (3 - 2 * t);
    }

    wait(duration) {
        return new Promise(resolve => setTimeout(resolve, duration));
    }

    /**
     * Memory management
     */
    setupMemoryManagement() {
        // Monitor memory usage
        setInterval(() => {
            this.checkMemoryUsage();
        }, 5000);
    }

    checkMemoryUsage() {
        const memoryUsage = this.calculateMemoryUsage();

        if (memoryUsage > this.config.memoryBudget * 0.8) {
            console.warn('Memory usage high, cleaning up world cache');
            this.cleanupWorldCache();
        }
    }

    calculateMemoryUsage() {
        // Estimate memory usage of cached worlds
        let totalSize = 0;
        for (const [worldId, worldData] of this.worldCache.entries()) {
            totalSize += this.estimateWorldSize(worldData);
        }
        return totalSize;
    }

    estimateWorldSize(worldData) {
        // Rough estimate of world data size
        return JSON.stringify(worldData).length * 2; // Rough byte estimate
    }

    cleanupWorldCache() {
        const maxCacheSize = 5;

        if (this.worldCache.size > maxCacheSize) {
            // Remove oldest worlds (simple LRU)
            const worldIds = Array.from(this.worldCache.keys());
            const toRemove = worldIds.slice(0, worldIds.length - maxCacheSize);

            for (const worldId of toRemove) {
                this.worldCache.delete(worldId);
                this.preloadedWorlds.delete(worldId);
            }
        }
    }

    setupPerformanceMonitoring() {
        this.profiler.addMetric('active_transitions', () => this.activeTransitions.size);
        this.profiler.addMetric('queued_transitions', () => this.transitionQueue.length);
        this.profiler.addMetric('cached_worlds', () => this.worldCache.size);
        this.profiler.addMetric('memory_usage', () => this.calculateMemoryUsage());
    }

    /**
     * Public API
     */
    getActiveTransitions() {
        return Array.from(this.activeTransitions.values());
    }

    getTransitionById(transitionId) {
        return this.activeTransitions.get(transitionId);
    }

    getCurrentWorld() {
        return this.currentWorld;
    }

    getWorldCache() {
        return Array.from(this.worldCache.keys());
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.activeTransitions.clear();
        this.worldCache.clear();
        this.preloadedWorlds.clear();
        this.transitionQueue = [];
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default PortalTransitionManager;