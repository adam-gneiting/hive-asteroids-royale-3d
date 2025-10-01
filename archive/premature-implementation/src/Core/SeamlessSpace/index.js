/**
 * Seamless Space System - Main Entry Point
 *
 * Exports all components of the seamless infinite space system.
 * This provides the complete portal-based infinite space experience
 * with mobile-first optimization and performance monitoring.
 */

// Core Components
export { InvisiblePortalController } from './InvisiblePortalController.js';
export { PortalTransitionManager } from './PortalTransitionManager.js';
export { AsteroidFieldSynchronizer } from './AsteroidFieldSynchronizer.js';
export { EnvironmentContinuityManager } from './EnvironmentContinuityManager.js';

// Mobile Optimization Components
export { PortalAwareCulling } from './PortalAwareCulling.js';
export { SeamlessLODManager } from './SeamlessLODManager.js';

// Physics Integration
export { PhysicsContinuitySystem } from './PhysicsContinuitySystem.js';

// System Orchestration
export { SeamlessSpaceOrchestrator } from './SeamlessSpaceOrchestrator.js';

/**
 * Quick Setup Function
 *
 * Provides a simple way to initialize the complete seamless space system
 * with sensible defaults for mobile and desktop environments.
 */
export async function createSeamlessSpaceSystem(config = {}) {
    const { SeamlessSpaceOrchestrator } = await import('./SeamlessSpaceOrchestrator.js');

    const orchestrator = new SeamlessSpaceOrchestrator({
        // Default mobile-first configuration
        worldSize: config.worldSize || new (await import('../Math/Vector3Math.js')).Vector3(1000, 500, 1000),
        enablePortals: config.enablePortals !== false,
        enablePhysicsContinuity: config.enablePhysicsContinuity !== false,
        enableEnvironmentContinuity: config.enableEnvironmentContinuity !== false,
        enableAsteroidSync: config.enableAsteroidSync !== false,

        // Performance settings
        targetFPS: config.targetFPS || 60,
        performanceMode: config.performanceMode || 'balanced',
        adaptiveQuality: config.adaptiveQuality !== false,
        mobileOptimizations: config.mobileOptimizations !== false,
        memoryBudget: config.memoryBudget || 512 * 1024 * 1024,

        ...config
    });

    return orchestrator;
}

/**
 * System Configuration Presets
 */
export const PERFORMANCE_PRESETS = {
    // High-end desktop/console settings
    ULTRA: {
        performanceMode: 'quality',
        targetFPS: 60,
        memoryBudget: 2048 * 1024 * 1024, // 2GB
        mobileOptimizations: false,
        adaptiveQuality: false,
        enableAll: true
    },

    // Mid-range device settings
    HIGH: {
        performanceMode: 'balanced',
        targetFPS: 60,
        memoryBudget: 1024 * 1024 * 1024, // 1GB
        mobileOptimizations: false,
        adaptiveQuality: true,
        enableAll: true
    },

    // Standard mobile settings
    MEDIUM: {
        performanceMode: 'balanced',
        targetFPS: 30,
        memoryBudget: 512 * 1024 * 1024, // 512MB
        mobileOptimizations: true,
        adaptiveQuality: true,
        enableAll: true
    },

    // Low-end mobile settings
    LOW: {
        performanceMode: 'performance',
        targetFPS: 30,
        memoryBudget: 256 * 1024 * 1024, // 256MB
        mobileOptimizations: true,
        adaptiveQuality: true,
        enablePhysicsContinuity: false,
        enableEnvironmentContinuity: false
    },

    // Development/testing settings
    DEBUG: {
        performanceMode: 'quality',
        targetFPS: 60,
        memoryBudget: 1024 * 1024 * 1024,
        mobileOptimizations: false,
        adaptiveQuality: false,
        enableAll: true,
        debugMode: true
    }
};

/**
 * Auto-detect optimal settings for current device
 */
export async function detectOptimalSettings() {
    // Simple device capability detection
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl') || canvas.getContext('experimental-webgl');

    const capabilities = {
        webgl: !!gl,
        memory: navigator.deviceMemory || (navigator.platform.includes('Mobile') ? 2 : 4),
        cores: navigator.hardwareConcurrency || 4,
        mobile: /Android|webOS|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent)
    };

    // Determine preset based on capabilities
    if (!capabilities.webgl || capabilities.memory < 2) {
        return PERFORMANCE_PRESETS.LOW;
    } else if (capabilities.mobile || capabilities.memory < 4) {
        return PERFORMANCE_PRESETS.MEDIUM;
    } else if (capabilities.memory >= 8 && capabilities.cores >= 6) {
        return PERFORMANCE_PRESETS.ULTRA;
    } else {
        return PERFORMANCE_PRESETS.HIGH;
    }
}

/**
 * Seamless Space System Factory
 *
 * Creates a complete seamless space system with auto-detected optimal settings
 */
export async function createOptimizedSeamlessSpace(dependencies, customConfig = {}) {
    const optimalSettings = await detectOptimalSettings();
    const config = { ...optimalSettings, ...customConfig };

    const orchestrator = await createSeamlessSpaceSystem(config);
    await orchestrator.initialize(dependencies);

    return orchestrator;
}

/**
 * Utility Functions
 */
export const SeamlessSpaceUtils = {
    /**
     * Calculate world position from portal transition
     */
    calculatePortalTargetPosition(sourcePosition, portalDirection, worldSize) {
        const offset = new (require('../Math/Vector3Math.js')).Vector3();

        switch (portalDirection) {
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

        return sourcePosition.clone().add(offset);
    },

    /**
     * Validate system dependencies
     */
    validateDependencies(dependencies) {
        const required = ['camera', 'physicsEngine', 'renderingSystems', 'worldLoader', 'audioManager'];
        const missing = required.filter(dep => !dependencies[dep]);

        if (missing.length > 0) {
            throw new Error(`Missing required dependencies: ${missing.join(', ')}`);
        }

        return true;
    },

    /**
     * Create mock dependencies for testing
     */
    createMockDependencies() {
        const Vector3 = require('../Math/Vector3Math.js').Vector3;
        const Quaternion = require('../Math/Vector3Math.js').Quaternion;

        return {
            camera: {
                position: new Vector3(0, 0, 0),
                getPosition: () => new Vector3(0, 0, 0),
                getRotation: () => new Quaternion(),
                setPosition: () => {},
                setRotation: () => {},
                projectionMatrix: {},
                matrixWorldInverse: {}
            },
            physicsEngine: {
                setGravity: () => {},
                updateObject: () => {},
                onCollision: null,
                onUpdate: null
            },
            renderingSystems: {
                lighting: { applyLightingConfig: () => {} },
                skybox: { applySkyboxConfig: () => {} },
                fog: { applyFogConfig: () => {} },
                particles: { fadeOutEffects: () => {}, fadeInEffects: () => {} }
            },
            worldLoader: {
                loadWorld: () => Promise.resolve({}),
                activateWorld: () => Promise.resolve(),
                deactivateWorld: () => Promise.resolve()
            },
            audioManager: {
                fadeOut: () => {},
                fadeIn: () => {},
                setEnvironmentSound: () => Promise.resolve(),
                getEnvironmentSound: () => Promise.resolve('test_sound')
            }
        };
    }
};

/**
 * Default export - Main orchestrator class
 */
export default SeamlessSpaceOrchestrator;