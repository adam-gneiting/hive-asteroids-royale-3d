/**
 * Integration tests for the complete Seamless Space System
 * Tests end-to-end portal transitions, component coordination, and system performance.
 */

import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { InvisiblePortalController } from '../../../src/Core/SeamlessSpace/InvisiblePortalController.js';
import { PortalTransitionManager } from '../../../src/Core/SeamlessSpace/PortalTransitionManager.js';
import { AsteroidFieldSynchronizer } from '../../../src/Core/SeamlessSpace/AsteroidFieldSynchronizer.js';
import { EnvironmentContinuityManager } from '../../../src/Core/SeamlessSpace/EnvironmentContinuityManager.js';
import { PortalAwareCulling } from '../../../src/Core/SeamlessSpace/PortalAwareCulling.js';
import { SeamlessLODManager } from '../../../src/Core/SeamlessSpace/SeamlessLODManager.js';
import { PhysicsContinuitySystem } from '../../../src/Core/SeamlessSpace/PhysicsContinuitySystem.js';
import { Vector3, Quaternion } from '../../../src/Core/Math/Vector3Math.js';

// Mock all dependencies
vi.mock('../../../src/Core/Math/Vector3Math.js');
vi.mock('../../../src/Core/Utils/SpatialIndex.js');
vi.mock('../../../src/Core/Utils/NoiseGenerator.js');
vi.mock('../../../src/Performance/PerformanceProfiler.js');

describe('Seamless Space System Integration', () => {
    let seamlessSpaceSystem;
    let mockCamera;
    let mockWorldLoader;
    let mockPhysicsEngine;
    let mockRenderingSystems;

    beforeEach(async () => {
        // Setup mock camera
        mockCamera = {
            position: new Vector3(0, 0, 0),
            getPosition: vi.fn().mockReturnValue(new Vector3(0, 0, 0)),
            getRotation: vi.fn().mockReturnValue(new Quaternion()),
            setPosition: vi.fn(),
            setRotation: vi.fn(),
            projectionMatrix: {},
            matrixWorldInverse: {}
        };

        // Setup mock world loader
        mockWorldLoader = {
            loadWorld: vi.fn().mockResolvedValue({}),
            activateWorld: vi.fn().mockResolvedValue(undefined),
            deactivateWorld: vi.fn().mockResolvedValue(undefined)
        };

        // Setup mock physics engine
        mockPhysicsEngine = {
            setGravity: vi.fn(),
            updateObject: vi.fn(),
            onCollision: null,
            onUpdate: null
        };

        // Setup mock rendering systems
        mockRenderingSystems = {
            lighting: {
                applyLightingConfig: vi.fn()
            },
            skybox: {
                applySkyboxConfig: vi.fn()
            },
            fog: {
                applyFogConfig: vi.fn()
            },
            particles: {
                fadeOutEffects: vi.fn(),
                fadeInEffects: vi.fn()
            }
        };

        // Initialize system components
        seamlessSpaceSystem = {
            portalController: new InvisiblePortalController(),
            transitionManager: new PortalTransitionManager(),
            asteroidSynchronizer: new AsteroidFieldSynchronizer(),
            environmentManager: new EnvironmentContinuityManager(),
            cullingSystem: new PortalAwareCulling(),
            lodManager: new SeamlessLODManager(),
            physicsSystem: new PhysicsContinuitySystem()
        };
    });

    afterEach(() => {
        // Cleanup all systems
        Object.values(seamlessSpaceSystem).forEach(system => {
            if (system && system.destroy) {
                system.destroy();
            }
        });
    });

    describe('System Initialization', () => {
        it('should initialize all components successfully', async () => {
            const {
                portalController,
                transitionManager,
                asteroidSynchronizer,
                environmentManager,
                cullingSystem,
                lodManager,
                physicsSystem
            } = seamlessSpaceSystem;

            // Initialize components in dependency order
            await portalController.initialize();

            await transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: { fadeOut: vi.fn(), fadeIn: vi.fn(), setEnvironmentSound: vi.fn() },
                environmentManager: environmentManager
            });

            await asteroidSynchronizer.initialize();
            await environmentManager.initialize(mockRenderingSystems);
            await cullingSystem.initialize(mockCamera, { gpu: { performance: 0.8 }, memory: 4096, cores: 6 });
            await lodManager.initialize(mockCamera, { gpu: { performance: 0.8 }, memory: 4096, cores: 6 });
            await physicsSystem.initialize(mockPhysicsEngine);

            expect(portalController.initialized).toBe(true);
            expect(transitionManager.initialized).toBe(true);
            expect(asteroidSynchronizer.initialized).toBe(true);
            expect(environmentManager.initialized).toBe(true);
            expect(cullingSystem.initialized).toBe(true);
            expect(lodManager.initialized).toBe(true);
            expect(physicsSystem.initialized).toBe(true);
        });

        it('should create interconnected portal system', async () => {
            const { portalController, transitionManager } = seamlessSpaceSystem;

            await portalController.initialize();
            await transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: { fadeOut: vi.fn(), fadeIn: vi.fn(), setEnvironmentSound: vi.fn() },
                environmentManager: seamlessSpaceSystem.environmentManager
            });

            const portals = portalController.getAllPortals();
            expect(portals.length).toBe(6); // All 6 directions

            // Verify portal connectivity
            const directions = portals.map(p => p.direction);
            expect(directions).toContain('NORTH');
            expect(directions).toContain('SOUTH');
            expect(directions).toContain('EAST');
            expect(directions).toContain('WEST');
            expect(directions).toContain('TOP');
            expect(directions).toContain('BOTTOM');
        });
    });

    describe('Portal Transition Flow', () => {
        beforeEach(async () => {
            // Initialize required systems
            await seamlessSpaceSystem.portalController.initialize();
            await seamlessSpaceSystem.transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: {
                    fadeOut: vi.fn(),
                    fadeIn: vi.fn(),
                    setEnvironmentSound: vi.fn(),
                    getEnvironmentSound: vi.fn().mockResolvedValue('test_sound')
                },
                environmentManager: seamlessSpaceSystem.environmentManager
            });
            await seamlessSpaceSystem.environmentManager.initialize(mockRenderingSystems);
        });

        it('should handle complete portal transition', async () => {
            const { portalController, transitionManager } = seamlessSpaceSystem;

            // Get a portal
            const portals = portalController.getAllPortals();
            const northPortal = portals.find(p => p.direction === 'NORTH');
            expect(northPortal).toBeDefined();

            // Simulate player approaching portal
            const playerPosition = new Vector3(0, 0, 490);
            const playerVelocity = new Vector3(0, 0, 10);

            // Start transition
            const transitionId = await transitionManager.handlePortalTransition(
                northPortal,
                playerPosition,
                playerVelocity
            );

            expect(transitionId).toBeDefined();
            expect(transitionManager.isTransitioning).toBe(true);
        });

        it('should coordinate multiple systems during transition', async () => {
            const {
                portalController,
                transitionManager,
                environmentManager
            } = seamlessSpaceSystem;

            const portals = portalController.getAllPortals();
            const eastPortal = portals.find(p => p.direction === 'EAST');

            // Start environment transition
            await environmentManager.transitionToEnvironment('nebula_field');

            // Start portal transition
            await transitionManager.handlePortalTransition(
                eastPortal,
                new Vector3(490, 0, 0),
                new Vector3(10, 0, 0)
            );

            // Verify systems are coordinated
            expect(environmentManager.isEnvironmentTransitioning()).toBe(true);
        });
    });

    describe('Asteroid Field Synchronization', () => {
        beforeEach(async () => {
            await seamlessSpaceSystem.asteroidSynchronizer.initialize();
        });

        it('should create synchronized asteroid fields', async () => {
            const { asteroidSynchronizer } = seamlessSpaceSystem;

            const worldBounds = {
                min: new Vector3(-500, -250, -500),
                max: new Vector3(500, 250, 500),
                size: new Vector3(1000, 500, 1000)
            };

            const field = await asteroidSynchronizer.createAsteroidField(
                'test_world',
                worldBounds,
                ['north_world', 'south_world']
            );

            expect(field).toBeDefined();
            expect(field.worldId).toBe('test_world');
            expect(field.synchronized).toBe(true);
            expect(field.chunks.size).toBeGreaterThan(0);
        });

        it('should maintain continuity across portal boundaries', async () => {
            const { asteroidSynchronizer } = seamlessSpaceSystem;

            const worldBounds = {
                min: new Vector3(-500, -250, -500),
                max: new Vector3(500, 250, 500),
                size: new Vector3(1000, 500, 1000)
            };

            // Create two connected fields
            const field1 = await asteroidSynchronizer.createAsteroidField(
                'world1',
                worldBounds,
                [{ worldId: 'world2', direction: 'north' }]
            );

            const field2 = await asteroidSynchronizer.createAsteroidField(
                'world2',
                worldBounds,
                [{ worldId: 'world1', direction: 'south' }]
            );

            expect(field1.boundaries.has('north')).toBe(true);
            expect(field2.boundaries.has('south')).toBe(true);
        });
    });

    describe('Environment Continuity', () => {
        beforeEach(async () => {
            await seamlessSpaceSystem.environmentManager.initialize(mockRenderingSystems);
        });

        it('should transition between environments smoothly', async () => {
            const { environmentManager } = seamlessSpaceSystem;

            const transitionId = await environmentManager.transitionToEnvironment(
                'nebula_field',
                { duration: 1.0, blendType: 'crossfade' }
            );

            expect(transitionId).toBeDefined();
            expect(environmentManager.isEnvironmentTransitioning()).toBe(true);

            // Verify rendering systems are updated
            expect(mockRenderingSystems.lighting.applyLightingConfig).toHaveBeenCalled();
        });

        it('should maintain environment consistency across portals', async () => {
            const { environmentManager, portalController } = seamlessSpaceSystem;

            await portalController.initialize();

            // Get current environment
            const currentEnv = environmentManager.getCurrentEnvironment();

            // Transition environment
            await environmentManager.transitionToEnvironment('asteroid_belt');

            // Verify environment changed
            const newEnv = environmentManager.getCurrentEnvironment();
            expect(newEnv?.id).toBe('asteroid_belt');
        });
    });

    describe('Performance Optimization', () => {
        beforeEach(async () => {
            await seamlessSpaceSystem.cullingSystem.initialize(
                mockCamera,
                { gpu: { performance: 0.6 }, memory: 2048, cores: 4 }
            );
            await seamlessSpaceSystem.lodManager.initialize(
                mockCamera,
                { gpu: { performance: 0.6 }, memory: 2048, cores: 4 }
            );
        });

        it('should perform portal-aware culling', async () => {
            const { cullingSystem, portalController } = seamlessSpaceSystem;

            await portalController.initialize();

            // Update culling system with portals
            const portals = portalController.getAllPortals();
            cullingSystem.updatePortals(portals);

            // Create test objects
            const sceneObjects = [
                { id: 'obj1', position: new Vector3(0, 0, 0), boundingBox: null },
                { id: 'obj2', position: new Vector3(1000, 0, 0), boundingBox: null },
                { id: 'obj3', position: new Vector3(0, 0, 400), boundingBox: null }
            ];

            const cullingResults = cullingSystem.performCulling(sceneObjects, 0.016);

            expect(cullingResults).toHaveProperty('visible');
            expect(cullingResults).toHaveProperty('culled');
            expect(Array.isArray(cullingResults.visible)).toBe(true);
            expect(Array.isArray(cullingResults.culled)).toBe(true);
        });

        it('should manage LOD across portal boundaries', async () => {
            const { lodManager, portalController } = seamlessSpaceSystem;

            await portalController.initialize();

            // Register test object
            const testObject = {
                id: 'lod_test',
                position: new Vector3(0, 0, 200),
                mesh: { vertices: [], triangles: [] }
            };

            const lodData = lodManager.registerLODObject(testObject);
            expect(lodData).toBeDefined();
            expect(lodData.currentLOD).toBeDefined();

            // Update LOD system
            lodManager.update(0.016);

            expect(lodData.lastUpdate).toBeGreaterThan(0);
        });

        it('should adapt performance based on device capabilities', async () => {
            const { cullingSystem } = seamlessSpaceSystem;

            const lowEndDevice = { gpu: { performance: 0.3 }, memory: 1024, cores: 2 };
            await cullingSystem.initialize(mockCamera, lowEndDevice);

            const adaptiveSettings = cullingSystem.getAdaptiveSettings();
            expect(adaptiveSettings.performanceTier).toBe('low');
            expect(adaptiveSettings.aggressiveCulling).toBe(true);
        });
    });

    describe('Physics Continuity', () => {
        beforeEach(async () => {
            await seamlessSpaceSystem.physicsSystem.initialize(mockPhysicsEngine);
            await seamlessSpaceSystem.portalController.initialize();
        });

        it('should handle cross-portal physics interactions', async () => {
            const { physicsSystem, portalController } = seamlessSpaceSystem;

            // Register physics objects
            const object1 = {
                id: 'physics_obj1',
                position: new Vector3(0, 0, 490),
                velocity: new Vector3(0, 0, 10),
                mass: 1.0,
                radius: 1.0
            };

            const object2 = {
                id: 'physics_obj2',
                position: new Vector3(0, 0, -490),
                velocity: new Vector3(0, 0, -10),
                mass: 1.0,
                radius: 1.0
            };

            physicsSystem.registerPhysicsObject(object1);
            physicsSystem.registerPhysicsObject(object2);

            // Update portals
            const portals = portalController.getAllPortals();
            physicsSystem.updatePortals(portals);

            // Update physics system
            physicsSystem.update(0.016);

            const physicsObjects = physicsSystem.getAllPhysicsObjects();
            expect(physicsObjects.length).toBe(2);
        });

        it('should preserve momentum through portal transitions', async () => {
            const { physicsSystem, portalController } = seamlessSpaceSystem;

            const portals = portalController.getAllPortals();
            const northPortal = portals.find(p => p.direction === 'NORTH');

            const physicsObject = {
                id: 'momentum_test',
                position: new Vector3(0, 0, 500),
                velocity: new Vector3(0, 0, 20),
                angularVelocity: new Vector3(1, 0, 0),
                mass: 2.0
            };

            physicsSystem.registerPhysicsObject(physicsObject);

            // Handle portal transition
            await physicsSystem.handlePortalTransition(
                physicsObject.id,
                northPortal,
                { preserveMomentum: true }
            );

            const physicsData = physicsSystem.getPhysicsObject(physicsObject.id);
            expect(physicsData.lastPortalTransition).toBeDefined();
        });
    });

    describe('System Performance and Monitoring', () => {
        it('should provide comprehensive performance metrics', async () => {
            const {
                portalController,
                transitionManager,
                cullingSystem,
                lodManager,
                physicsSystem
            } = seamlessSpaceSystem;

            // Initialize systems
            await portalController.initialize();
            await transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: { fadeOut: vi.fn(), fadeIn: vi.fn(), setEnvironmentSound: vi.fn() },
                environmentManager: seamlessSpaceSystem.environmentManager
            });
            await cullingSystem.initialize(mockCamera, { gpu: { performance: 0.8 }, memory: 4096, cores: 6 });
            await lodManager.initialize(mockCamera, { gpu: { performance: 0.8 }, memory: 4096, cores: 6 });
            await physicsSystem.initialize(mockPhysicsEngine);

            // Get metrics from each system
            const portalMetrics = portalController.getPerformanceMetrics();
            const transitionMetrics = transitionManager.getPerformanceMetrics();
            const cullingMetrics = cullingSystem.getPerformanceMetrics();
            const lodMetrics = lodManager.getPerformanceMetrics();
            const physicsMetrics = physicsSystem.getPerformanceMetrics();

            expect(typeof portalMetrics).toBe('object');
            expect(typeof transitionMetrics).toBe('object');
            expect(typeof cullingMetrics).toBe('object');
            expect(typeof lodMetrics).toBe('object');
            expect(typeof physicsMetrics).toBe('object');
        });

        it('should handle high-load scenarios gracefully', async () => {
            const { cullingSystem } = seamlessSpaceSystem;

            await cullingSystem.initialize(mockCamera, { gpu: { performance: 0.5 }, memory: 2048, cores: 4 });

            // Create many objects to test performance
            const manyObjects = Array.from({ length: 1000 }, (_, i) => ({
                id: `obj_${i}`,
                position: new Vector3(
                    Math.random() * 2000 - 1000,
                    Math.random() * 1000 - 500,
                    Math.random() * 2000 - 1000
                ),
                boundingBox: null,
                drawCalls: 1,
                triangleCount: 100
            }));

            const startTime = performance.now();
            const results = cullingSystem.performCulling(manyObjects, 0.016);
            const endTime = performance.now();

            expect(endTime - startTime).toBeLessThan(10); // Should complete within 10ms
            expect(results.visible.length + results.culled.length).toBe(1000);
        });

        it('should maintain stable frame rates during transitions', async () => {
            const { portalController, transitionManager } = seamlessSpaceSystem;

            await portalController.initialize();
            await transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: {
                    fadeOut: vi.fn(),
                    fadeIn: vi.fn(),
                    setEnvironmentSound: vi.fn(),
                    getEnvironmentSound: vi.fn().mockResolvedValue('test_sound')
                },
                environmentManager: seamlessSpaceSystem.environmentManager
            });

            const portals = portalController.getAllPortals();
            const testPortal = portals[0];

            // Simulate rapid transitions
            const transitionTimes = [];
            for (let i = 0; i < 5; i++) {
                const startTime = performance.now();

                await transitionManager.handlePortalTransition(
                    testPortal,
                    new Vector3(0, 0, 490),
                    new Vector3(0, 0, 10)
                );

                const endTime = performance.now();
                transitionTimes.push(endTime - startTime);

                // Wait for transition to complete
                await new Promise(resolve => setTimeout(resolve, 100));
            }

            // Verify consistent performance
            const avgTime = transitionTimes.reduce((a, b) => a + b, 0) / transitionTimes.length;
            const maxTime = Math.max(...transitionTimes);

            expect(avgTime).toBeLessThan(5); // Average under 5ms
            expect(maxTime).toBeLessThan(20); // No transition over 20ms
        });
    });

    describe('Error Recovery and Edge Cases', () => {
        it('should handle component failures gracefully', async () => {
            const { portalController, transitionManager } = seamlessSpaceSystem;

            await portalController.initialize();

            // Mock transition manager failure
            const failingWorldLoader = {
                loadWorld: vi.fn().mockRejectedValue(new Error('World load failed')),
                activateWorld: vi.fn().mockRejectedValue(new Error('Activation failed')),
                deactivateWorld: vi.fn().mockResolvedValue(undefined)
            };

            await expect(
                transitionManager.initialize({
                    worldLoader: failingWorldLoader,
                    cameraController: mockCamera,
                    audioManager: { fadeOut: vi.fn(), fadeIn: vi.fn(), setEnvironmentSound: vi.fn() },
                    environmentManager: seamlessSpaceSystem.environmentManager
                })
            ).rejects.toThrow();
        });

        it('should handle rapid portal transitions', async () => {
            const { portalController, transitionManager } = seamlessSpaceSystem;

            await portalController.initialize();
            await transitionManager.initialize({
                worldLoader: mockWorldLoader,
                cameraController: mockCamera,
                audioManager: {
                    fadeOut: vi.fn(),
                    fadeIn: vi.fn(),
                    setEnvironmentSound: vi.fn(),
                    getEnvironmentSound: vi.fn().mockResolvedValue('test_sound')
                },
                environmentManager: seamlessSpaceSystem.environmentManager
            });

            const portals = portalController.getAllPortals();

            // Try to start multiple transitions rapidly
            const transitions = await Promise.allSettled([
                transitionManager.handlePortalTransition(portals[0], new Vector3(), new Vector3()),
                transitionManager.handlePortalTransition(portals[1], new Vector3(), new Vector3()),
                transitionManager.handlePortalTransition(portals[2], new Vector3(), new Vector3())
            ]);

            // At least one should succeed, others should be queued
            const successful = transitions.filter(t => t.status === 'fulfilled');
            expect(successful.length).toBeGreaterThan(0);
        });

        it('should handle memory pressure scenarios', async () => {
            const { lodManager } = seamlessSpaceSystem;

            // Initialize with very low memory
            await lodManager.initialize(mockCamera, {
                gpu: { performance: 0.3 },
                memory: 512,
                cores: 2
            });

            const adaptiveSettings = lodManager.getAdaptiveSettings();
            expect(adaptiveSettings.qualityLevel).toBe('low');
            expect(adaptiveSettings.performanceMultiplier).toBeLessThan(1.0);
        });
    });
});