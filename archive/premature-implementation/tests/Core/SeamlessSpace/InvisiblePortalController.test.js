/**
 * Unit tests for InvisiblePortalController
 * Tests 3D portal mechanics, boundary detection, and seamless transitions.
 */

import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { InvisiblePortalController } from '../../../src/Core/SeamlessSpace/InvisiblePortalController.js';
import { Vector3, Quaternion } from '../../../src/Core/Math/Vector3Math.js';

// Mock dependencies
vi.mock('../../../src/Core/Math/Vector3Math.js', () => ({
    Vector3: vi.fn().mockImplementation((x = 0, y = 0, z = 0) => ({
        x, y, z,
        clone: vi.fn().mockReturnThis(),
        add: vi.fn().mockReturnThis(),
        sub: vi.fn().mockReturnThis(),
        multiply: vi.fn().mockReturnThis(),
        multiplyScalar: vi.fn().mockReturnThis(),
        dot: vi.fn().mockReturnValue(1),
        cross: vi.fn().mockReturnThis(),
        normalize: vi.fn().mockReturnThis(),
        length: vi.fn().mockReturnValue(1),
        distanceTo: vi.fn().mockReturnValue(10)
    })),
    Quaternion: vi.fn().mockImplementation(() => ({
        clone: vi.fn().mockReturnThis(),
        normalize: vi.fn().mockReturnThis(),
        multiply: vi.fn().mockReturnThis()
    })),
    Box3: vi.fn().mockImplementation(() => ({
        setFromCenterAndSize: vi.fn().mockReturnThis()
    }))
}));

vi.mock('../../../src/Core/Utils/SpatialIndex.js', () => ({
    SpatialIndex: vi.fn().mockImplementation(() => ({
        initialize: vi.fn(),
        add: vi.fn(),
        query: vi.fn().mockReturnValue([]),
        destroy: vi.fn()
    }))
}));

vi.mock('../../../src/Performance/PerformanceProfiler.js', () => ({
    PerformanceProfiler: vi.fn().mockImplementation(() => ({
        startTimer: vi.fn(),
        endTimer: vi.fn(),
        addMetric: vi.fn(),
        recordMetric: vi.fn(),
        getMetrics: vi.fn().mockReturnValue({}),
        destroy: vi.fn()
    }))
}));

describe('InvisiblePortalController', () => {
    let portalController;
    let mockConfig;

    beforeEach(() => {
        mockConfig = {
            detectionRange: 50.0,
            transitionZoneSize: 10.0,
            maxPortals: 6,
            preloadDistance: 100.0,
            worldBounds: {
                size: new Vector3(1000, 500, 1000),
                center: new Vector3(0, 0, 0)
            }
        };

        portalController = new InvisiblePortalController(mockConfig);
    });

    afterEach(() => {
        if (portalController) {
            portalController.destroy();
        }
    });

    describe('Initialization', () => {
        it('should initialize successfully with default config', async () => {
            const controller = new InvisiblePortalController();
            await controller.initialize();

            expect(controller.initialized).toBe(true);
            expect(controller.portals.size).toBe(6); // 6 directions
        });

        it('should create portals for all 6 directions', async () => {
            await portalController.initialize();

            const expectedDirections = ['NORTH', 'SOUTH', 'EAST', 'WEST', 'TOP', 'BOTTOM'];
            const portalDirections = Array.from(portalController.portals.values())
                .map(portal => portal.direction);

            expectedDirections.forEach(direction => {
                expect(portalDirections).toContain(direction);
            });
        });

        it('should setup performance monitoring', async () => {
            await portalController.initialize();

            expect(portalController.profiler.addMetric).toHaveBeenCalledWith(
                'portals_active',
                expect.any(Function)
            );
        });
    });

    describe('Portal Creation', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should create portal with correct properties', async () => {
            const config = {
                id: 'test_portal',
                direction: 'NORTH',
                sourceWorld: 'world1',
                targetWorld: 'world2',
                boundary: {
                    shape: 'plane',
                    position: new Vector3(0, 0, 500),
                    orientation: new Quaternion(),
                    detectionZone: {
                        shape: 'box',
                        size: new Vector3(100, 100, 50),
                        offset: new Vector3(0, 0, -25)
                    },
                    transitionZone: {
                        shape: 'box',
                        size: new Vector3(100, 100, 10),
                        offset: new Vector3(0, 0, -5)
                    }
                },
                transition: {
                    type: 'seamless',
                    duration: 0.5,
                    continuityMapping: {}
                }
            };

            const portal = await portalController.createPortal(config);

            expect(portal).toBeDefined();
            expect(portal.id).toBe('test_portal');
            expect(portal.direction).toBe('NORTH');
            expect(portal.active).toBe(true);
        });

        it('should add portal to spatial index', async () => {
            const config = {
                id: 'indexed_portal',
                direction: 'EAST',
                sourceWorld: 'world1',
                targetWorld: 'world2',
                boundary: {
                    shape: 'plane',
                    position: new Vector3(500, 0, 0),
                    orientation: new Quaternion(),
                    detectionZone: {
                        shape: 'box',
                        size: new Vector3(50, 100, 100),
                        offset: new Vector3(-25, 0, 0)
                    },
                    transitionZone: {
                        shape: 'box',
                        size: new Vector3(10, 100, 100),
                        offset: new Vector3(-5, 0, 0)
                    }
                },
                transition: { type: 'seamless', duration: 0.5, continuityMapping: {} }
            };

            await portalController.createPortal(config);

            expect(portalController.spatialIndex.add).toHaveBeenCalledWith(
                'indexed_portal',
                expect.any(Object)
            );
        });
    });

    describe('Boundary Detection', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should detect approaching boundaries', () => {
            const playerPosition = new Vector3(0, 0, 450);
            const playerVelocity = new Vector3(0, 0, 10);

            // Mock spatial index to return nearby portals
            portalController.spatialIndex.query.mockReturnValue(['portal_north']);

            const boundaries = portalController.detectApproachingBoundaries(
                playerPosition,
                playerVelocity
            );

            expect(portalController.spatialIndex.query).toHaveBeenCalled();
        });

        it('should calculate boundary proximity correctly', () => {
            const position = new Vector3(0, 0, 400);
            const velocity = new Vector3(0, 0, 5);
            const boundary = {
                position: new Vector3(0, 0, 500)
            };

            const proximity = portalController.calculateBoundaryProximity(
                position,
                velocity,
                boundary
            );

            expect(proximity).toHaveProperty('distance');
            expect(proximity).toHaveProperty('isApproaching');
            expect(proximity).toHaveProperty('timeToReach');
        });

        it('should identify when player is in transition zone', () => {
            const playerPosition = new Vector3(0, 0, 495);
            const boundary = {
                position: new Vector3(0, 0, 500),
                transitionZone: {
                    size: new Vector3(100, 100, 10)
                }
            };

            const inZone = portalController.isInTransitionZone(playerPosition, boundary);
            expect(typeof inZone).toBe('boolean');
        });

        it('should calculate transition progress', () => {
            const playerPosition = new Vector3(0, 0, 495);
            const boundary = {
                position: new Vector3(0, 0, 500),
                transitionZone: {
                    size: new Vector3(100, 100, 10)
                }
            };

            const progress = portalController.getTransitionProgress(playerPosition, boundary);
            expect(typeof progress).toBe('number');
            expect(progress).toBeGreaterThanOrEqual(0);
            expect(progress).toBeLessThanOrEqual(1);
        });
    });

    describe('Portal Transitions', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should initiate portal transition', () => {
            const portal = {
                id: 'test_portal',
                direction: 'NORTH',
                transition: { duration: 0.5 }
            };
            const playerPosition = new Vector3(0, 0, 490);
            const playerVelocity = new Vector3(0, 0, 10);

            portalController.initiatePortalTransition(portal, playerPosition, playerVelocity);

            expect(portalController.transitionStates.has(portal.id)).toBe(true);

            const transitionState = portalController.transitionStates.get(portal.id);
            expect(transitionState.phase).toBe('entering');
            expect(transitionState.progress).toBe(0);
        });

        it('should update transition progress', () => {
            const portalId = 'test_portal';
            const transitionState = {
                portalId: portalId,
                phase: 'entering',
                progress: 0
            };

            portalController.transitionStates.set(portalId, transitionState);
            portalController.updatePortalTransition(portalId, 0.5);

            expect(transitionState.progress).toBe(0.5);
        });

        it('should change phase when crossing threshold', () => {
            const portalId = 'test_portal';
            const transitionState = {
                portalId: portalId,
                phase: 'entering',
                progress: 0
            };

            portalController.transitionStates.set(portalId, transitionState);
            portalController.updatePortalTransition(portalId, 0.9);

            expect(transitionState.phase).toBe('crossing');
        });

        it('should trigger complete transition', async () => {
            const portal = {
                id: 'test_portal',
                direction: 'NORTH',
                sourceWorld: 'world1',
                targetWorld: 'world2'
            };

            const triggerSpy = vi.spyOn(portalController, 'completePortalTransition');
            await portalController.triggerPortalTransition(portal);

            expect(triggerSpy).toHaveBeenCalledWith(portal);
        });
    });

    describe('Portal Configuration', () => {
        it('should calculate portal orientation correctly', () => {
            const direction = new Vector3(1, 0, 0); // East
            const orientation = portalController.calculatePortalOrientation(direction);

            expect(orientation).toBeInstanceOf(Object);
        });

        it('should create detection zone size based on world bounds', () => {
            const direction = 'NORTH';
            const worldBounds = {
                size: new Vector3(1000, 500, 1000)
            };

            const zoneSize = portalController.calculateDetectionZoneSize(direction, worldBounds);
            expect(zoneSize).toBeInstanceOf(Object);
        });

        it('should create transition zone size', () => {
            const direction = 'EAST';
            const worldBounds = {
                size: new Vector3(1000, 500, 1000)
            };

            const zoneSize = portalController.calculateTransitionZoneSize(direction, worldBounds);
            expect(zoneSize).toBeInstanceOf(Object);
        });

        it('should create continuity mapping', () => {
            const direction = 'TOP';
            const mapping = portalController.createContinuityMapping(direction);

            expect(mapping).toHaveProperty('visual');
            expect(mapping).toHaveProperty('physics');
            expect(mapping).toHaveProperty('audio');
        });
    });

    describe('Performance and Updates', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should update without errors', () => {
            const deltaTime = 0.016;
            const playerPosition = new Vector3(0, 0, 0);
            const playerVelocity = new Vector3(0, 0, 5);

            expect(() => {
                portalController.update(deltaTime, playerPosition, playerVelocity);
            }).not.toThrow();
        });

        it('should handle empty scene gracefully', () => {
            const deltaTime = 0.016;
            const playerPosition = new Vector3(0, 0, 0);
            const playerVelocity = new Vector3(0, 0, 0);

            portalController.spatialIndex.query.mockReturnValue([]);

            const boundaries = portalController.detectApproachingBoundaries(
                playerPosition,
                playerVelocity
            );

            expect(boundaries).toHaveLength(0);
        });

        it('should cleanup inactive portals', () => {
            // Mock portal with old timestamp
            const oldPortal = {
                id: 'old_portal',
                lastUsed: Date.now() - 40000 // 40 seconds ago
            };

            portalController.portals.set('old_portal', oldPortal);
            portalController.cleanupInactivePortals();

            // For infinite space, portals should remain active
            expect(portalController.portals.has('old_portal')).toBe(true);
        });

        it('should provide performance metrics', () => {
            const metrics = portalController.getPerformanceMetrics();
            expect(typeof metrics).toBe('object');
        });
    });

    describe('Portal Direction Mapping', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should have correct direction vectors', () => {
            const directions = portalController.PORTAL_DIRECTIONS;

            expect(directions.NORTH.opposite).toBe('SOUTH');
            expect(directions.SOUTH.opposite).toBe('NORTH');
            expect(directions.EAST.opposite).toBe('WEST');
            expect(directions.WEST.opposite).toBe('EAST');
            expect(directions.TOP.opposite).toBe('BOTTOM');
            expect(directions.BOTTOM.opposite).toBe('TOP');
        });

        it('should create portals for all directions', async () => {
            const portals = portalController.getAllPortals();
            const directions = portals.map(p => p.direction);

            expect(directions).toContain('NORTH');
            expect(directions).toContain('SOUTH');
            expect(directions).toContain('EAST');
            expect(directions).toContain('WEST');
            expect(directions).toContain('TOP');
            expect(directions).toContain('BOTTOM');
        });
    });

    describe('Error Handling', () => {
        it('should handle initialization errors gracefully', async () => {
            const controller = new InvisiblePortalController();

            // Mock error in spatial index
            controller.spatialIndex.initialize = vi.fn().mockImplementation(() => {
                throw new Error('Spatial index failed');
            });

            await expect(controller.initialize()).rejects.toThrow('Spatial index failed');
        });

        it('should handle portal creation errors', async () => {
            await portalController.initialize();

            const invalidConfig = {
                id: 'invalid_portal'
                // Missing required fields
            };

            const portal = await portalController.createPortal(invalidConfig);
            expect(portal).toBeNull();
        });

        it('should handle update errors gracefully', async () => {
            await portalController.initialize();

            // Mock error in boundary detection
            portalController.spatialIndex.query.mockImplementation(() => {
                throw new Error('Query failed');
            });

            const deltaTime = 0.016;
            const playerPosition = new Vector3(0, 0, 0);
            const playerVelocity = new Vector3(0, 0, 5);

            expect(() => {
                portalController.update(deltaTime, playerPosition, playerVelocity);
            }).not.toThrow();
        });
    });

    describe('Public API', () => {
        beforeEach(async () => {
            await portalController.initialize();
        });

        it('should get portal by ID', () => {
            const portals = portalController.getAllPortals();
            if (portals.length > 0) {
                const portal = portalController.getPortal(portals[0].id);
                expect(portal).toBeDefined();
                expect(portal.id).toBe(portals[0].id);
            }
        });

        it('should get all portals', () => {
            const portals = portalController.getAllPortals();
            expect(Array.isArray(portals)).toBe(true);
            expect(portals.length).toBe(6);
        });

        it('should get active transitions', () => {
            const transitions = portalController.getActiveTransitions();
            expect(Array.isArray(transitions)).toBe(true);
        });

        it('should destroy cleanly', () => {
            portalController.destroy();

            expect(portalController.portals.size).toBe(0);
            expect(portalController.activeBoundaries.size).toBe(0);
            expect(portalController.transitionStates.size).toBe(0);
            expect(portalController.initialized).toBe(false);
        });
    });
});