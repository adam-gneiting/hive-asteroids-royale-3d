/**
 * EnvironmentContinuityManager
 *
 * Manages seamless environmental transitions across portal boundaries.
 * Handles lighting, fog, skybox, and environmental effects continuity.
 *
 * Based on SeamlessSpaceArchitecture.md specifications.
 */

import { Vector3, Color } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class EnvironmentContinuityManager {
    constructor(config = {}) {
        this.config = {
            transitionDuration: config.transitionDuration || 2.0,
            blendDistance: config.blendDistance || 50.0,
            environmentPreloadDistance: config.environmentPreloadDistance || 100.0,
            maxActiveEnvironments: config.maxActiveEnvironments || 3,
            interpolationSteps: config.interpolationSteps || 60,
            ...config
        };

        // Core systems
        this.environments = new Map(); // worldId -> EnvironmentData
        this.activeTransitions = new Map(); // transitionId -> TransitionState
        this.environmentCache = new Map(); // envId -> CachedEnvironment
        this.profiler = new PerformanceProfiler('EnvironmentContinuity');

        // Current state
        this.currentEnvironment = null;
        this.targetEnvironment = null;
        this.isTransitioning = false;

        // Rendering systems (will be injected)
        this.lightingSystem = null;
        this.skyboxSystem = null;
        this.fogSystem = null;
        this.particleSystem = null;

        this.initialized = false;
    }

    /**
     * Initialize the environment continuity manager
     */
    async initialize(renderingSystems) {
        this.profiler.startTimer('initialization');

        try {
            // Set rendering system dependencies
            this.lightingSystem = renderingSystems.lighting;
            this.skyboxSystem = renderingSystems.skybox;
            this.fogSystem = renderingSystems.fog;
            this.particleSystem = renderingSystems.particles;

            // Initialize default environments
            await this.createDefaultEnvironments();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('EnvironmentContinuityManager initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize EnvironmentContinuityManager:', error);
            throw error;
        }
    }

    /**
     * Create default environment variations for seamless space
     */
    async createDefaultEnvironments() {
        const baseEnvironments = [
            'deep_space',
            'nebula_field',
            'asteroid_belt',
            'stellar_nursery',
            'void_space'
        ];

        for (const envType of baseEnvironments) {
            const environment = await this.createEnvironment(envType);
            this.environments.set(envType, environment);
        }
    }

    /**
     * Create environment data structure
     */
    async createEnvironment(envType) {
        const environment = {
            id: envType,
            type: envType,

            // Lighting configuration
            lighting: this.createLightingConfig(envType),

            // Skybox configuration
            skybox: this.createSkyboxConfig(envType),

            // Fog configuration
            fog: this.createFogConfig(envType),

            // Particle effects
            particles: this.createParticleConfig(envType),

            // Audio environment
            audio: this.createAudioConfig(envType),

            // Color grading
            colorGrading: this.createColorGradingConfig(envType),

            // Environment metadata
            metadata: {
                created: Date.now(),
                priority: this.getEnvironmentPriority(envType),
                cached: false
            }
        };

        return environment;
    }

    /**
     * Create lighting configuration for environment type
     */
    createLightingConfig(envType) {
        const configs = {
            deep_space: {
                ambientColor: new Color(0.05, 0.05, 0.1),
                ambientIntensity: 0.2,
                directionalLight: {
                    color: new Color(0.9, 0.9, 1.0),
                    intensity: 0.8,
                    direction: new Vector3(-0.5, -1, -0.5).normalize()
                },
                pointLights: [
                    {
                        position: new Vector3(100, 200, 100),
                        color: new Color(1.0, 0.9, 0.8),
                        intensity: 0.3,
                        range: 500
                    }
                ]
            },
            nebula_field: {
                ambientColor: new Color(0.2, 0.1, 0.3),
                ambientIntensity: 0.4,
                directionalLight: {
                    color: new Color(0.8, 0.6, 1.0),
                    intensity: 0.6,
                    direction: new Vector3(-0.3, -1, -0.7).normalize()
                },
                pointLights: [
                    {
                        position: new Vector3(-200, 100, 200),
                        color: new Color(1.0, 0.4, 0.8),
                        intensity: 0.5,
                        range: 800
                    }
                ]
            },
            asteroid_belt: {
                ambientColor: new Color(0.1, 0.08, 0.06),
                ambientIntensity: 0.3,
                directionalLight: {
                    color: new Color(1.0, 0.95, 0.9),
                    intensity: 1.0,
                    direction: new Vector3(-0.2, -1, -0.3).normalize()
                },
                pointLights: []
            },
            stellar_nursery: {
                ambientColor: new Color(0.3, 0.2, 0.1),
                ambientIntensity: 0.5,
                directionalLight: {
                    color: new Color(1.0, 0.8, 0.6),
                    intensity: 0.9,
                    direction: new Vector3(-0.4, -1, -0.2).normalize()
                },
                pointLights: [
                    {
                        position: new Vector3(300, 300, -100),
                        color: new Color(1.0, 0.7, 0.4),
                        intensity: 0.7,
                        range: 1000
                    }
                ]
            },
            void_space: {
                ambientColor: new Color(0.01, 0.01, 0.02),
                ambientIntensity: 0.1,
                directionalLight: {
                    color: new Color(0.3, 0.3, 0.4),
                    intensity: 0.2,
                    direction: new Vector3(-1, -0.5, -1).normalize()
                },
                pointLights: []
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Create skybox configuration
     */
    createSkyboxConfig(envType) {
        const configs = {
            deep_space: {
                type: 'cubemap',
                textures: {
                    positive_x: 'textures/skybox/space/right.jpg',
                    negative_x: 'textures/skybox/space/left.jpg',
                    positive_y: 'textures/skybox/space/top.jpg',
                    negative_y: 'textures/skybox/space/bottom.jpg',
                    positive_z: 'textures/skybox/space/front.jpg',
                    negative_z: 'textures/skybox/space/back.jpg'
                },
                tint: new Color(1.0, 1.0, 1.0),
                exposure: 1.0,
                rotation: 0
            },
            nebula_field: {
                type: 'cubemap',
                textures: {
                    positive_x: 'textures/skybox/nebula/right.jpg',
                    negative_x: 'textures/skybox/nebula/left.jpg',
                    positive_y: 'textures/skybox/nebula/top.jpg',
                    negative_y: 'textures/skybox/nebula/bottom.jpg',
                    positive_z: 'textures/skybox/nebula/front.jpg',
                    negative_z: 'textures/skybox/nebula/back.jpg'
                },
                tint: new Color(0.9, 0.7, 1.2),
                exposure: 1.2,
                rotation: 15
            },
            asteroid_belt: {
                type: 'cubemap',
                textures: {
                    positive_x: 'textures/skybox/asteroid/right.jpg',
                    negative_x: 'textures/skybox/asteroid/left.jpg',
                    positive_y: 'textures/skybox/asteroid/top.jpg',
                    negative_y: 'textures/skybox/asteroid/bottom.jpg',
                    positive_z: 'textures/skybox/asteroid/front.jpg',
                    negative_z: 'textures/skybox/asteroid/back.jpg'
                },
                tint: new Color(1.1, 0.9, 0.8),
                exposure: 0.9,
                rotation: -10
            },
            stellar_nursery: {
                type: 'cubemap',
                textures: {
                    positive_x: 'textures/skybox/stellar/right.jpg',
                    negative_x: 'textures/skybox/stellar/left.jpg',
                    positive_y: 'textures/skybox/stellar/top.jpg',
                    negative_y: 'textures/skybox/stellar/bottom.jpg',
                    positive_z: 'textures/skybox/stellar/front.jpg',
                    negative_z: 'textures/skybox/stellar/back.jpg'
                },
                tint: new Color(1.3, 1.0, 0.7),
                exposure: 1.4,
                rotation: 25
            },
            void_space: {
                type: 'procedural',
                baseColor: new Color(0.02, 0.01, 0.03),
                starDensity: 0.1,
                starBrightness: 0.3,
                tint: new Color(0.5, 0.5, 0.6),
                exposure: 0.5,
                rotation: 0
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Create fog configuration
     */
    createFogConfig(envType) {
        const configs = {
            deep_space: {
                enabled: false,
                color: new Color(0.1, 0.1, 0.2),
                density: 0.0001,
                start: 100,
                end: 1000
            },
            nebula_field: {
                enabled: true,
                color: new Color(0.3, 0.2, 0.5),
                density: 0.002,
                start: 50,
                end: 800
            },
            asteroid_belt: {
                enabled: true,
                color: new Color(0.2, 0.15, 0.1),
                density: 0.0005,
                start: 100,
                end: 600
            },
            stellar_nursery: {
                enabled: true,
                color: new Color(0.4, 0.3, 0.2),
                density: 0.001,
                start: 80,
                end: 900
            },
            void_space: {
                enabled: false,
                color: new Color(0.05, 0.05, 0.1),
                density: 0.00005,
                start: 200,
                end: 2000
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Create particle effects configuration
     */
    createParticleConfig(envType) {
        const configs = {
            deep_space: {
                stardust: {
                    enabled: true,
                    count: 1000,
                    size: 0.1,
                    color: new Color(1.0, 1.0, 1.0),
                    velocity: new Vector3(0, 0, 0),
                    lifetime: Infinity
                }
            },
            nebula_field: {
                nebulaDust: {
                    enabled: true,
                    count: 5000,
                    size: 2.0,
                    color: new Color(0.8, 0.4, 1.0),
                    velocity: new Vector3(0.1, 0, 0.05),
                    lifetime: 30
                },
                energyStreams: {
                    enabled: true,
                    count: 200,
                    size: 0.5,
                    color: new Color(1.0, 0.6, 0.8),
                    velocity: new Vector3(0.3, 0.1, 0.2),
                    lifetime: 10
                }
            },
            asteroid_belt: {
                debris: {
                    enabled: true,
                    count: 2000,
                    size: 0.5,
                    color: new Color(0.6, 0.5, 0.4),
                    velocity: new Vector3(0.05, 0, 0.02),
                    lifetime: 60
                }
            },
            stellar_nursery: {
                starFormation: {
                    enabled: true,
                    count: 3000,
                    size: 1.5,
                    color: new Color(1.0, 0.8, 0.4),
                    velocity: new Vector3(0.2, 0.1, 0.1),
                    lifetime: 20
                }
            },
            void_space: {
                cosmicRays: {
                    enabled: true,
                    count: 100,
                    size: 0.05,
                    color: new Color(0.3, 0.3, 0.4),
                    velocity: new Vector3(1.0, 0, 0),
                    lifetime: 5
                }
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Create audio configuration
     */
    createAudioConfig(envType) {
        const configs = {
            deep_space: {
                ambient: 'audio/environments/deep_space_ambient.ogg',
                volume: 0.3,
                reverb: {
                    enabled: true,
                    roomSize: 1.0,
                    decay: 8.0,
                    wetLevel: 0.4
                }
            },
            nebula_field: {
                ambient: 'audio/environments/nebula_ambient.ogg',
                volume: 0.4,
                reverb: {
                    enabled: true,
                    roomSize: 0.7,
                    decay: 6.0,
                    wetLevel: 0.6
                }
            },
            asteroid_belt: {
                ambient: 'audio/environments/asteroid_ambient.ogg',
                volume: 0.5,
                reverb: {
                    enabled: true,
                    roomSize: 0.5,
                    decay: 3.0,
                    wetLevel: 0.3
                }
            },
            stellar_nursery: {
                ambient: 'audio/environments/stellar_ambient.ogg',
                volume: 0.6,
                reverb: {
                    enabled: true,
                    roomSize: 0.8,
                    decay: 5.0,
                    wetLevel: 0.5
                }
            },
            void_space: {
                ambient: 'audio/environments/void_ambient.ogg',
                volume: 0.2,
                reverb: {
                    enabled: true,
                    roomSize: 1.0,
                    decay: 12.0,
                    wetLevel: 0.8
                }
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Create color grading configuration
     */
    createColorGradingConfig(envType) {
        const configs = {
            deep_space: {
                exposure: 0.0,
                contrast: 1.1,
                saturation: 0.9,
                gamma: 1.0,
                colorFilter: new Color(1.0, 1.0, 1.0)
            },
            nebula_field: {
                exposure: 0.2,
                contrast: 1.3,
                saturation: 1.4,
                gamma: 0.9,
                colorFilter: new Color(1.0, 0.9, 1.1)
            },
            asteroid_belt: {
                exposure: -0.1,
                contrast: 1.2,
                saturation: 0.8,
                gamma: 1.1,
                colorFilter: new Color(1.1, 1.0, 0.9)
            },
            stellar_nursery: {
                exposure: 0.3,
                contrast: 1.4,
                saturation: 1.2,
                gamma: 0.8,
                colorFilter: new Color(1.2, 1.0, 0.8)
            },
            void_space: {
                exposure: -0.5,
                contrast: 0.8,
                saturation: 0.6,
                gamma: 1.2,
                colorFilter: new Color(0.9, 0.9, 1.0)
            }
        };

        return configs[envType] || configs.deep_space;
    }

    /**
     * Get environment priority for loading order
     */
    getEnvironmentPriority(envType) {
        const priorities = {
            deep_space: 1,
            asteroid_belt: 2,
            nebula_field: 3,
            stellar_nursery: 4,
            void_space: 5
        };

        return priorities[envType] || 3;
    }

    /**
     * Transition to new environment
     */
    async transitionToEnvironment(targetEnvId, transitionConfig = {}) {
        this.profiler.startTimer('transitionEnvironment');

        try {
            if (this.isTransitioning) {
                console.warn('Already transitioning, queueing new transition');
                return;
            }

            const targetEnvironment = this.environments.get(targetEnvId);
            if (!targetEnvironment) {
                throw new Error(`Environment not found: ${targetEnvId}`);
            }

            const transitionId = `transition_${Date.now()}_${Math.random().toString(36).substr(2, 9)}`;

            const transition = {
                id: transitionId,
                sourceEnvironment: this.currentEnvironment,
                targetEnvironment: targetEnvironment,
                duration: transitionConfig.duration || this.config.transitionDuration,
                startTime: Date.now(),
                progress: 0,
                blendType: transitionConfig.blendType || 'crossfade',
                phase: 'starting'
            };

            this.activeTransitions.set(transitionId, transition);
            this.isTransitioning = true;

            // Execute transition
            await this.executeEnvironmentTransition(transition);

            this.profiler.endTimer('transitionEnvironment');
            return transitionId;
        } catch (error) {
            this.profiler.endTimer('transitionEnvironment');
            console.error('Failed to transition environment:', error);
            throw error;
        }
    }

    /**
     * Execute environment transition
     */
    async executeEnvironmentTransition(transition) {
        const { sourceEnvironment, targetEnvironment, duration, blendType } = transition;

        transition.phase = 'executing';

        return new Promise((resolve) => {
            const startTime = Date.now();
            const durationMs = duration * 1000;

            const updateTransition = () => {
                const elapsed = Date.now() - startTime;
                const progress = Math.min(1, elapsed / durationMs);
                const smoothProgress = this.easeInOutCubic(progress);

                transition.progress = progress;

                // Update all environment systems
                this.updateLightingTransition(sourceEnvironment, targetEnvironment, smoothProgress);
                this.updateSkyboxTransition(sourceEnvironment, targetEnvironment, smoothProgress);
                this.updateFogTransition(sourceEnvironment, targetEnvironment, smoothProgress);
                this.updateParticleTransition(sourceEnvironment, targetEnvironment, smoothProgress);
                this.updateColorGradingTransition(sourceEnvironment, targetEnvironment, smoothProgress);

                if (progress >= 1) {
                    // Transition complete
                    this.completeEnvironmentTransition(transition);
                    resolve();
                } else {
                    requestAnimationFrame(updateTransition);
                }
            };

            updateTransition();
        });
    }

    /**
     * Update lighting during transition
     */
    updateLightingTransition(sourceEnv, targetEnv, progress) {
        if (!this.lightingSystem) return;

        const sourceLighting = sourceEnv ? sourceEnv.lighting : null;
        const targetLighting = targetEnv.lighting;

        if (!sourceLighting) {
            // No source, just apply target
            this.lightingSystem.applyLightingConfig(targetLighting);
            return;
        }

        // Interpolate lighting properties
        const interpolatedLighting = {
            ambientColor: this.interpolateColor(sourceLighting.ambientColor, targetLighting.ambientColor, progress),
            ambientIntensity: this.lerp(sourceLighting.ambientIntensity, targetLighting.ambientIntensity, progress),
            directionalLight: {
                color: this.interpolateColor(sourceLighting.directionalLight.color, targetLighting.directionalLight.color, progress),
                intensity: this.lerp(sourceLighting.directionalLight.intensity, targetLighting.directionalLight.intensity, progress),
                direction: sourceLighting.directionalLight.direction.clone().lerp(targetLighting.directionalLight.direction, progress)
            },
            pointLights: this.interpolatePointLights(sourceLighting.pointLights, targetLighting.pointLights, progress)
        };

        this.lightingSystem.applyLightingConfig(interpolatedLighting);
    }

    /**
     * Update skybox during transition
     */
    updateSkyboxTransition(sourceEnv, targetEnv, progress) {
        if (!this.skyboxSystem) return;

        const sourceSkybox = sourceEnv ? sourceEnv.skybox : null;
        const targetSkybox = targetEnv.skybox;

        if (!sourceSkybox || progress > 0.5) {
            // Switch to target skybox at halfway point
            this.skyboxSystem.applySkyboxConfig(targetSkybox);
        } else {
            // Keep source skybox with fade
            const fadedSkybox = { ...sourceSkybox };
            fadedSkybox.tint = sourceSkybox.tint.clone().multiplyScalar(1 - progress * 2);
            this.skyboxSystem.applySkyboxConfig(fadedSkybox);
        }
    }

    /**
     * Update fog during transition
     */
    updateFogTransition(sourceEnv, targetEnv, progress) {
        if (!this.fogSystem) return;

        const sourceFog = sourceEnv ? sourceEnv.fog : null;
        const targetFog = targetEnv.fog;

        if (!sourceFog) {
            this.fogSystem.applyFogConfig(targetFog);
            return;
        }

        const interpolatedFog = {
            enabled: targetFog.enabled,
            color: this.interpolateColor(sourceFog.color, targetFog.color, progress),
            density: this.lerp(sourceFog.density, targetFog.density, progress),
            start: this.lerp(sourceFog.start, targetFog.start, progress),
            end: this.lerp(sourceFog.end, targetFog.end, progress)
        };

        this.fogSystem.applyFogConfig(interpolatedFog);
    }

    /**
     * Update particles during transition
     */
    updateParticleTransition(sourceEnv, targetEnv, progress) {
        if (!this.particleSystem) return;

        const sourceParticles = sourceEnv ? sourceEnv.particles : null;
        const targetParticles = targetEnv.particles;

        // Fade out source particles
        if (sourceParticles && progress < 0.7) {
            const fadeProgress = Math.min(1, progress / 0.7);
            this.particleSystem.fadeOutEffects(sourceParticles, fadeProgress);
        }

        // Fade in target particles
        if (progress > 0.3) {
            const fadeProgress = Math.min(1, (progress - 0.3) / 0.7);
            this.particleSystem.fadeInEffects(targetParticles, fadeProgress);
        }
    }

    /**
     * Update color grading during transition
     */
    updateColorGradingTransition(sourceEnv, targetEnv, progress) {
        const sourceGrading = sourceEnv ? sourceEnv.colorGrading : null;
        const targetGrading = targetEnv.colorGrading;

        if (!sourceGrading) {
            this.applyColorGrading(targetGrading);
            return;
        }

        const interpolatedGrading = {
            exposure: this.lerp(sourceGrading.exposure, targetGrading.exposure, progress),
            contrast: this.lerp(sourceGrading.contrast, targetGrading.contrast, progress),
            saturation: this.lerp(sourceGrading.saturation, targetGrading.saturation, progress),
            gamma: this.lerp(sourceGrading.gamma, targetGrading.gamma, progress),
            colorFilter: this.interpolateColor(sourceGrading.colorFilter, targetGrading.colorFilter, progress)
        };

        this.applyColorGrading(interpolatedGrading);
    }

    /**
     * Complete environment transition
     */
    completeEnvironmentTransition(transition) {
        transition.phase = 'completed';

        // Set new current environment
        this.currentEnvironment = transition.targetEnvironment;

        // Clean up transition
        this.activeTransitions.delete(transition.id);
        this.isTransitioning = false;

        console.log(`Environment transition completed: ${transition.targetEnvironment.id}`);
    }

    /**
     * Utility interpolation methods
     */
    lerp(a, b, t) {
        return a + (b - a) * t;
    }

    interpolateColor(colorA, colorB, t) {
        return new Color(
            this.lerp(colorA.r, colorB.r, t),
            this.lerp(colorA.g, colorB.g, t),
            this.lerp(colorA.b, colorB.b, t)
        );
    }

    interpolatePointLights(lightsA, lightsB, t) {
        const result = [];
        const maxLights = Math.max(lightsA.length, lightsB.length);

        for (let i = 0; i < maxLights; i++) {
            const lightA = lightsA[i] || lightsB[i];
            const lightB = lightsB[i] || lightsA[i];

            result.push({
                position: lightA.position.clone().lerp(lightB.position, t),
                color: this.interpolateColor(lightA.color, lightB.color, t),
                intensity: this.lerp(lightA.intensity, lightB.intensity, t),
                range: this.lerp(lightA.range, lightB.range, t)
            });
        }

        return result;
    }

    easeInOutCubic(t) {
        return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
    }

    /**
     * Apply color grading (placeholder - would integrate with rendering pipeline)
     */
    applyColorGrading(grading) {
        // This would typically integrate with the main rendering pipeline
        console.log('Applying color grading:', grading);
    }

    /**
     * Update system
     */
    update(deltaTime) {
        if (!this.initialized) return;

        // Update active transitions
        for (const [transitionId, transition] of this.activeTransitions.entries()) {
            if (transition.phase === 'completed') {
                this.activeTransitions.delete(transitionId);
            }
        }
    }

    /**
     * Performance monitoring setup
     */
    setupPerformanceMonitoring() {
        this.profiler.addMetric('environments_loaded', () => this.environments.size);
        this.profiler.addMetric('active_transitions', () => this.activeTransitions.size);
        this.profiler.addMetric('cached_environments', () => this.environmentCache.size);
    }

    /**
     * Public API
     */
    getCurrentEnvironment() {
        return this.currentEnvironment;
    }

    getEnvironment(envId) {
        return this.environments.get(envId);
    }

    getAllEnvironments() {
        return Array.from(this.environments.values());
    }

    getActiveTransitions() {
        return Array.from(this.activeTransitions.values());
    }

    isEnvironmentTransitioning() {
        return this.isTransitioning;
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.environments.clear();
        this.activeTransitions.clear();
        this.environmentCache.clear();
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default EnvironmentContinuityManager;