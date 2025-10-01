/**
 * Test Suite: Six-Directional Portal Manager
 * Purpose: Validate portal positioning, activation, and 3D mathematics
 */

const { describe, test, expect, beforeEach } = require('@jest/globals');

// Mock Vector3 for 3D calculations
const Vector3 = class {
    constructor(x = 0, y = 0, z = 0) {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    static get zero() { return new Vector3(0, 0, 0); }

    magnitude() {
        return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
    }

    add(other) {
        return new Vector3(this.x + other.x, this.y + other.y, this.z + other.z);
    }

    subtract(other) {
        return new Vector3(this.x - other.x, this.y - other.y, this.z - other.z);
    }

    equals(other, tolerance = 0.001) {
        return Math.abs(this.x - other.x) < tolerance &&
               Math.abs(this.y - other.y) < tolerance &&
               Math.abs(this.z - other.z) < tolerance;
    }
};

const PortalType = {
    X_AXIS: 'X_AXIS', // East-West
    Y_AXIS: 'Y_AXIS', // Top-Bottom
    Z_AXIS: 'Z_AXIS'  // North-South
};

const ZoneState = {
    STABLE: 'STABLE',
    COUNTDOWN: 'COUNTDOWN',
    SHRINKING: 'SHRINKING',
    TRANSITIONING: 'TRANSITIONING'
};

describe('SixDirectionalPortalManager', () => {
    let portalManager;
    let zoneCenter;
    let zoneRadius;
    let zoneHeight;

    beforeEach(() => {
        zoneCenter = new Vector3(0, 0, 0);
        zoneRadius = 100.0;
        zoneHeight = 50.0;

        portalManager = {
            portalPairs: [
                { // X-axis (East-West)
                    entryPortal: { position: new Vector3(), portalType: PortalType.X_AXIS, exitPortal: null },
                    exitPortal: { position: new Vector3(), portalType: PortalType.X_AXIS, exitPortal: null },
                    axisType: PortalType.X_AXIS,
                    isActive: false,
                    isBlocked: false
                },
                { // Y-axis (Top-Bottom)
                    entryPortal: { position: new Vector3(), portalType: PortalType.Y_AXIS, exitPortal: null },
                    exitPortal: { position: new Vector3(), portalType: PortalType.Y_AXIS, exitPortal: null },
                    axisType: PortalType.Y_AXIS,
                    isActive: false,
                    isBlocked: false
                },
                { // Z-axis (North-South)
                    entryPortal: { position: new Vector3(), portalType: PortalType.Z_AXIS, exitPortal: null },
                    exitPortal: { position: new Vector3(), portalType: PortalType.Z_AXIS, exitPortal: null },
                    axisType: PortalType.Z_AXIS,
                    isActive: false,
                    isBlocked: false
                }
            ],

            calculate3DPortalPosition: function(type, isExit, radius, height, center) {
                switch (type) {
                    case PortalType.X_AXIS:
                        return isExit ?
                            new Vector3(center.x - radius, center.y, center.z) : // West
                            new Vector3(center.x + radius, center.y, center.z);   // East

                    case PortalType.Y_AXIS:
                        return isExit ?
                            new Vector3(center.x, center.y - height, center.z) : // Bottom
                            new Vector3(center.x, center.y + height, center.z);  // Top

                    case PortalType.Z_AXIS:
                        return isExit ?
                            new Vector3(center.x, center.y, center.z - radius) : // South
                            new Vector3(center.x, center.y, center.z + radius);  // North
                }
            },

            updatePortalPositions: function(radius, height, center) {
                for (let i = 0; i < this.portalPairs.length; i++) {
                    const pair = this.portalPairs[i];

                    // Update entry portal position
                    pair.entryPortal.position = this.calculate3DPortalPosition(
                        pair.axisType, false, radius, height, center
                    );

                    // Update exit portal position
                    pair.exitPortal.position = this.calculate3DPortalPosition(
                        pair.axisType, true, radius, height, center
                    );

                    // Setup cross-references
                    pair.entryPortal.exitPortal = pair.exitPortal;
                    pair.exitPortal.exitPortal = pair.entryPortal;
                }
            },

            updatePortalStates: function(zoneState, isBarrierActive) {
                const shouldActivate = (zoneState === ZoneState.STABLE || zoneState === ZoneState.COUNTDOWN) && !isBarrierActive;

                for (let pair of this.portalPairs) {
                    pair.isActive = shouldActivate && !pair.isBlocked;
                }
            },

            calculate3DExitPosition: function(entryPortal, playerPosition) {
                const relativePos = playerPosition.subtract(entryPortal.position);
                let transformedOffset;

                switch (entryPortal.portalType) {
                    case PortalType.X_AXIS:  // East-West portals
                        transformedOffset = new Vector3(-relativePos.x, relativePos.y, relativePos.z);
                        break;
                    case PortalType.Y_AXIS:  // Top-Bottom portals
                        transformedOffset = new Vector3(relativePos.x, -relativePos.y, relativePos.z);
                        break;
                    case PortalType.Z_AXIS:  // North-South portals
                        transformedOffset = new Vector3(relativePos.x, relativePos.y, -relativePos.z);
                        break;
                }

                return entryPortal.exitPortal.position.add(transformedOffset);
            },

            getPortalPairByType: function(type) {
                return this.portalPairs.find(pair => pair.axisType === type);
            },

            isPortalActive: function(type) {
                const pair = this.getPortalPairByType(type);
                return pair ? pair.isActive && !pair.isBlocked : false;
            },

            setPortalBlocked: function(type, blocked) {
                const pair = this.getPortalPairByType(type);
                if (pair) {
                    pair.isBlocked = blocked;
                    if (blocked) {
                        pair.isActive = false;
                    }
                }
            },

            getActivePortalCount: function() {
                return this.portalPairs.filter(pair => pair.isActive).length;
            },

            validatePortalGeometry: function() {
                for (let pair of this.portalPairs) {
                    const entry = pair.entryPortal.position;
                    const exit = pair.exitPortal.position;

                    // Check that portals are opposite each other on their axis
                    switch (pair.axisType) {
                        case PortalType.X_AXIS:
                            if (Math.abs(entry.x + exit.x) > 0.001 ||
                                entry.y !== exit.y ||
                                entry.z !== exit.z) {
                                return false;
                            }
                            break;
                        case PortalType.Y_AXIS:
                            if (entry.x !== exit.x ||
                                Math.abs(entry.y + exit.y) > 0.001 ||
                                entry.z !== exit.z) {
                                return false;
                            }
                            break;
                        case PortalType.Z_AXIS:
                            if (entry.x !== exit.x ||
                                entry.y !== exit.y ||
                                Math.abs(entry.z + exit.z) > 0.001) {
                                return false;
                            }
                            break;
                    }
                }
                return true;
            }
        };
    });

    describe('Portal Position Calculation', () => {
        test('should calculate X-axis portal positions correctly', () => {
            const eastPos = portalManager.calculate3DPortalPosition(
                PortalType.X_AXIS, false, zoneRadius, zoneHeight, zoneCenter
            );
            const westPos = portalManager.calculate3DPortalPosition(
                PortalType.X_AXIS, true, zoneRadius, zoneHeight, zoneCenter
            );

            expect(eastPos.equals(new Vector3(100, 0, 0))).toBe(true);
            expect(westPos.equals(new Vector3(-100, 0, 0))).toBe(true);
        });

        test('should calculate Y-axis portal positions correctly', () => {
            const topPos = portalManager.calculate3DPortalPosition(
                PortalType.Y_AXIS, false, zoneRadius, zoneHeight, zoneCenter
            );
            const bottomPos = portalManager.calculate3DPortalPosition(
                PortalType.Y_AXIS, true, zoneRadius, zoneHeight, zoneCenter
            );

            expect(topPos.equals(new Vector3(0, 50, 0))).toBe(true);
            expect(bottomPos.equals(new Vector3(0, -50, 0))).toBe(true);
        });

        test('should calculate Z-axis portal positions correctly', () => {
            const northPos = portalManager.calculate3DPortalPosition(
                PortalType.Z_AXIS, false, zoneRadius, zoneHeight, zoneCenter
            );
            const southPos = portalManager.calculate3DPortalPosition(
                PortalType.Z_AXIS, true, zoneRadius, zoneHeight, zoneCenter
            );

            expect(northPos.equals(new Vector3(0, 0, 100))).toBe(true);
            expect(southPos.equals(new Vector3(0, 0, -100))).toBe(true);
        });

        test('should update all portal positions when zone changes', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);

            // Check X-axis portals
            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);
            expect(xPair.entryPortal.position.equals(new Vector3(100, 0, 0))).toBe(true);
            expect(xPair.exitPortal.position.equals(new Vector3(-100, 0, 0))).toBe(true);

            // Check Y-axis portals
            const yPair = portalManager.getPortalPairByType(PortalType.Y_AXIS);
            expect(yPair.entryPortal.position.equals(new Vector3(0, 50, 0))).toBe(true);
            expect(yPair.exitPortal.position.equals(new Vector3(0, -50, 0))).toBe(true);

            // Check Z-axis portals
            const zPair = portalManager.getPortalPairByType(PortalType.Z_AXIS);
            expect(zPair.entryPortal.position.equals(new Vector3(0, 0, 100))).toBe(true);
            expect(zPair.exitPortal.position.equals(new Vector3(0, 0, -100))).toBe(true);
        });
    });

    describe('Portal State Management', () => {
        beforeEach(() => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);
        });

        test('should activate portals in STABLE state', () => {
            portalManager.updatePortalStates(ZoneState.STABLE, false);
            expect(portalManager.getActivePortalCount()).toBe(3);
        });

        test('should activate portals in COUNTDOWN state', () => {
            portalManager.updatePortalStates(ZoneState.COUNTDOWN, false);
            expect(portalManager.getActivePortalCount()).toBe(3);
        });

        test('should deactivate portals in SHRINKING state', () => {
            portalManager.updatePortalStates(ZoneState.SHRINKING, false);
            expect(portalManager.getActivePortalCount()).toBe(0);
        });

        test('should deactivate portals when barriers are active', () => {
            portalManager.updatePortalStates(ZoneState.STABLE, true);
            expect(portalManager.getActivePortalCount()).toBe(0);
        });

        test('should handle portal blocking correctly', () => {
            portalManager.updatePortalStates(ZoneState.STABLE, false);
            expect(portalManager.isPortalActive(PortalType.X_AXIS)).toBe(true);

            portalManager.setPortalBlocked(PortalType.X_AXIS, true);
            expect(portalManager.isPortalActive(PortalType.X_AXIS)).toBe(false);

            portalManager.setPortalBlocked(PortalType.X_AXIS, false);
            portalManager.updatePortalStates(ZoneState.STABLE, false);
            expect(portalManager.isPortalActive(PortalType.X_AXIS)).toBe(true);
        });
    });

    describe('3D Exit Position Calculation', () => {
        beforeEach(() => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);
        });

        test('should calculate X-axis portal exit position correctly', () => {
            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);
            const playerPos = new Vector3(95, 10, 20); // Near east portal

            const exitPos = portalManager.calculate3DExitPosition(xPair.entryPortal, playerPos);

            // Player should exit at west portal with x-coordinate flipped
            const expectedPos = new Vector3(-95, 10, 20);
            expect(exitPos.equals(expectedPos)).toBe(true);
        });

        test('should calculate Y-axis portal exit position correctly', () => {
            const yPair = portalManager.getPortalPairByType(PortalType.Y_AXIS);
            const playerPos = new Vector3(10, 45, 20); // Near top portal

            const exitPos = portalManager.calculate3DExitPosition(yPair.entryPortal, playerPos);

            // Player should exit at bottom portal with y-coordinate flipped
            const expectedPos = new Vector3(10, -45, 20);
            expect(exitPos.equals(expectedPos)).toBe(true);
        });

        test('should calculate Z-axis portal exit position correctly', () => {
            const zPair = portalManager.getPortalPairByType(PortalType.Z_AXIS);
            const playerPos = new Vector3(10, 20, 95); // Near north portal

            const exitPos = portalManager.calculate3DExitPosition(zPair.entryPortal, playerPos);

            // Player should exit at south portal with z-coordinate flipped
            const expectedPos = new Vector3(10, 20, -95);
            expect(exitPos.equals(expectedPos)).toBe(true);
        });

        test('should preserve relative position during portal transition', () => {
            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);

            // Player 5 units behind the east portal entrance
            const playerPos = new Vector3(95, 15, 25);
            const exitPos = portalManager.calculate3DExitPosition(xPair.entryPortal, playerPos);

            // Should exit 5 units behind the west portal exit
            const expectedPos = new Vector3(-95, 15, 25);
            expect(exitPos.equals(expectedPos)).toBe(true);
        });
    });

    describe('Portal Geometry Validation', () => {
        test('should validate correct portal geometry', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);
            expect(portalManager.validatePortalGeometry()).toBe(true);
        });

        test('should detect invalid X-axis portal geometry', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);

            // Corrupt X-axis portal positions
            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);
            xPair.exitPortal.position.x = 50; // Should be -100

            expect(portalManager.validatePortalGeometry()).toBe(false);
        });

        test('should detect invalid Y-axis portal geometry', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);

            // Corrupt Y-axis portal positions
            const yPair = portalManager.getPortalPairByType(PortalType.Y_AXIS);
            yPair.exitPortal.position.y = 25; // Should be -50

            expect(portalManager.validatePortalGeometry()).toBe(false);
        });

        test('should detect invalid Z-axis portal geometry', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);

            // Corrupt Z-axis portal positions
            const zPair = portalManager.getPortalPairByType(PortalType.Z_AXIS);
            zPair.exitPortal.position.z = 50; // Should be -100

            expect(portalManager.validatePortalGeometry()).toBe(false);
        });
    });

    describe('Portal System Edge Cases', () => {
        test('should handle zero radius correctly', () => {
            portalManager.updatePortalPositions(0, zoneHeight, zoneCenter);

            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);
            expect(xPair.entryPortal.position.equals(zoneCenter)).toBe(true);
            expect(xPair.exitPortal.position.equals(zoneCenter)).toBe(true);
        });

        test('should handle zero height correctly', () => {
            portalManager.updatePortalPositions(zoneRadius, 0, zoneCenter);

            const yPair = portalManager.getPortalPairByType(PortalType.Y_AXIS);
            expect(yPair.entryPortal.position.equals(zoneCenter)).toBe(true);
            expect(yPair.exitPortal.position.equals(zoneCenter)).toBe(true);
        });

        test('should handle offset zone center', () => {
            const offsetCenter = new Vector3(50, 25, -30);
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, offsetCenter);

            const xPair = portalManager.getPortalPairByType(PortalType.X_AXIS);
            expect(xPair.entryPortal.position.equals(new Vector3(150, 25, -30))).toBe(true);
            expect(xPair.exitPortal.position.equals(new Vector3(-50, 25, -30))).toBe(true);
        });

        test('should maintain portal pair relationships', () => {
            portalManager.updatePortalPositions(zoneRadius, zoneHeight, zoneCenter);

            for (let pair of portalManager.portalPairs) {
                expect(pair.entryPortal.portalType).toBe(pair.axisType);
                expect(pair.exitPortal.portalType).toBe(pair.axisType);
            }
        });
    });
});