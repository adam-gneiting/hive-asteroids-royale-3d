/**
 * Test Suite: Enhanced 3D Looping Zone State Management
 * Purpose: Validate zone state transitions, configurations, and finite state machine
 */

const { describe, test, expect, beforeEach } = require('@jest/globals');

// Mock dependencies
const mockUnityEngine = {
    Vector3: class {
        constructor(x = 0, y = 0, z = 0) {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        static get zero() { return new mockUnityEngine.Vector3(0, 0, 0); }

        magnitude() {
            return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
        }
    },
    Time: {
        time: 0,
        deltaTime: 0.016
    }
};

// Zone State Enums
const ZoneState = {
    STABLE: 'STABLE',
    COUNTDOWN: 'COUNTDOWN',
    SHRINKING: 'SHRINKING',
    TRANSITIONING: 'TRANSITIONING'
};

const BarrierState = {
    DISABLED: 'DISABLED',
    COUNTDOWN: 'COUNTDOWN',
    ACTIVE: 'ACTIVE'
};

describe('Enhanced3DLoopingZone State Management', () => {
    let zoneController;
    let zoneConfig;
    let damageConfig;
    let performanceSettings;

    beforeEach(() => {
        // Initialize test configurations
        zoneConfig = {
            currentState: ZoneState.STABLE,
            currentRadius: 100.0,
            currentHeight: 50.0,
            targetRadius: 50.0,
            targetHeight: 25.0,
            shrinkSpeed: 5.0,
            countdownDuration: 10.0,
            warpEnabled: true
        };

        damageConfig = {
            damagePerSecond: 10.0,
            barrierCollisionDamage: 25.0,
            damageMultiplier: 1.5,
            zoneType: 'ZONE_DAMAGE',
            barrierType: 'BARRIER_DAMAGE'
        };

        performanceSettings = {
            updateFrequency: 60.0,
            maxSimultaneousEffects: 10,
            enableMobileOptimization: true,
            visualEffectLOD: 'MEDIUM'
        };

        // Mock zone controller
        zoneController = {
            config: zoneConfig,
            damageConfig: damageConfig,
            performanceSettings: performanceSettings,
            center: new mockUnityEngine.Vector3(0, 0, 0),
            lastUpdateTime: 0,

            // State machine
            currentState: ZoneState.STABLE,
            stateStartTime: 0,

            // Methods to be tested
            transitionToState: function(newState) {
                if (this.validateStateTransition(newState)) {
                    const oldState = this.currentState;
                    this.exitState(oldState);
                    this.currentState = newState;
                    this.stateStartTime = mockUnityEngine.Time.time;
                    this.enterState(newState);
                    return true;
                }
                return false;
            },

            validateStateTransition: function(newState) {
                const validTransitions = {
                    [ZoneState.STABLE]: [ZoneState.COUNTDOWN],
                    [ZoneState.COUNTDOWN]: [ZoneState.SHRINKING, ZoneState.STABLE],
                    [ZoneState.SHRINKING]: [ZoneState.TRANSITIONING],
                    [ZoneState.TRANSITIONING]: [ZoneState.STABLE]
                };

                return validTransitions[this.currentState]?.includes(newState) ?? false;
            },

            exitState: function(state) {
                // State exit logic
                switch (state) {
                    case ZoneState.STABLE:
                        this.config.warpEnabled = false;
                        break;
                    case ZoneState.COUNTDOWN:
                        // Clear countdown effects
                        break;
                    case ZoneState.SHRINKING:
                        // Stop shrinking
                        break;
                }
            },

            enterState: function(state) {
                // State entry logic
                switch (state) {
                    case ZoneState.STABLE:
                        this.config.warpEnabled = true;
                        break;
                    case ZoneState.COUNTDOWN:
                        this.config.warpEnabled = true;
                        break;
                    case ZoneState.SHRINKING:
                        this.config.warpEnabled = false;
                        break;
                }
            },

            updateZoneState: function(deltaTime) {
                const timeInState = mockUnityEngine.Time.time - this.stateStartTime;

                switch (this.currentState) {
                    case ZoneState.COUNTDOWN:
                        if (timeInState >= this.config.countdownDuration) {
                            this.transitionToState(ZoneState.SHRINKING);
                        }
                        break;

                    case ZoneState.SHRINKING:
                        this.updateShrinking(deltaTime);
                        break;
                }
            },

            updateShrinking: function(deltaTime) {
                const shrinkAmount = this.config.shrinkSpeed * deltaTime;

                if (this.config.currentRadius > this.config.targetRadius) {
                    this.config.currentRadius = Math.max(
                        this.config.currentRadius - shrinkAmount,
                        this.config.targetRadius
                    );
                }

                if (this.config.currentHeight > this.config.targetHeight) {
                    this.config.currentHeight = Math.max(
                        this.config.currentHeight - shrinkAmount,
                        this.config.targetHeight
                    );
                }

                // Check if shrinking is complete
                if (this.config.currentRadius <= this.config.targetRadius &&
                    this.config.currentHeight <= this.config.targetHeight) {
                    this.transitionToState(ZoneState.TRANSITIONING);
                }
            },

            getBarrierState: function() {
                switch (this.currentState) {
                    case ZoneState.STABLE:
                        return BarrierState.DISABLED;
                    case ZoneState.COUNTDOWN:
                        return BarrierState.COUNTDOWN;
                    case ZoneState.SHRINKING:
                        return BarrierState.ACTIVE;
                    default:
                        return BarrierState.DISABLED;
                }
            },

            calculate3DDistanceFromZone: function(position) {
                // Calculate horizontal distance from center
                const horizontalOffset = Math.sqrt(
                    Math.pow(position.x - this.center.x, 2) +
                    Math.pow(position.z - this.center.z, 2)
                );

                // Calculate vertical distance from center
                const verticalDistance = Math.abs(position.y - this.center.y);

                // Check if outside cylindrical safe zone
                const horizontalExcess = Math.max(0, horizontalOffset - this.config.currentRadius);
                const verticalExcess = Math.max(0, verticalDistance - this.config.currentHeight);

                // Return 3D distance outside safe zone
                if (horizontalExcess > 0 || verticalExcess > 0) {
                    return Math.sqrt(horizontalExcess * horizontalExcess + verticalExcess * verticalExcess);
                }

                return 0;
            }
        };
    });

    describe('Zone Configuration', () => {
        test('should initialize with correct default values', () => {
            expect(zoneController.config.currentState).toBe(ZoneState.STABLE);
            expect(zoneController.config.currentRadius).toBe(100.0);
            expect(zoneController.config.currentHeight).toBe(50.0);
            expect(zoneController.config.warpEnabled).toBe(true);
        });

        test('should have valid damage configuration', () => {
            expect(zoneController.damageConfig.damagePerSecond).toBeGreaterThan(0);
            expect(zoneController.damageConfig.barrierCollisionDamage).toBeGreaterThan(0);
            expect(zoneController.damageConfig.damageMultiplier).toBeGreaterThan(0);
        });

        test('should have performance settings configured', () => {
            expect(zoneController.performanceSettings.updateFrequency).toBeGreaterThan(0);
            expect(zoneController.performanceSettings.maxSimultaneousEffects).toBeGreaterThan(0);
            expect(typeof zoneController.performanceSettings.enableMobileOptimization).toBe('boolean');
        });
    });

    describe('State Machine Transitions', () => {
        test('should transition from STABLE to COUNTDOWN', () => {
            expect(zoneController.currentState).toBe(ZoneState.STABLE);
            const result = zoneController.transitionToState(ZoneState.COUNTDOWN);
            expect(result).toBe(true);
            expect(zoneController.currentState).toBe(ZoneState.COUNTDOWN);
        });

        test('should transition from COUNTDOWN to SHRINKING', () => {
            zoneController.currentState = ZoneState.COUNTDOWN;
            const result = zoneController.transitionToState(ZoneState.SHRINKING);
            expect(result).toBe(true);
            expect(zoneController.currentState).toBe(ZoneState.SHRINKING);
        });

        test('should transition from SHRINKING to TRANSITIONING', () => {
            zoneController.currentState = ZoneState.SHRINKING;
            const result = zoneController.transitionToState(ZoneState.TRANSITIONING);
            expect(result).toBe(true);
            expect(zoneController.currentState).toBe(ZoneState.TRANSITIONING);
        });

        test('should reject invalid state transitions', () => {
            expect(zoneController.currentState).toBe(ZoneState.STABLE);
            const result = zoneController.transitionToState(ZoneState.SHRINKING);
            expect(result).toBe(false);
            expect(zoneController.currentState).toBe(ZoneState.STABLE);
        });

        test('should validate state transition rules', () => {
            expect(zoneController.validateStateTransition(ZoneState.COUNTDOWN)).toBe(true);
            expect(zoneController.validateStateTransition(ZoneState.SHRINKING)).toBe(false);
            expect(zoneController.validateStateTransition(ZoneState.TRANSITIONING)).toBe(false);
        });
    });

    describe('State Behavior', () => {
        test('should enable warp in STABLE state', () => {
            zoneController.enterState(ZoneState.STABLE);
            expect(zoneController.config.warpEnabled).toBe(true);
        });

        test('should enable warp in COUNTDOWN state', () => {
            zoneController.enterState(ZoneState.COUNTDOWN);
            expect(zoneController.config.warpEnabled).toBe(true);
        });

        test('should disable warp in SHRINKING state', () => {
            zoneController.enterState(ZoneState.SHRINKING);
            expect(zoneController.config.warpEnabled).toBe(false);
        });

        test('should return correct barrier state for each zone state', () => {
            zoneController.currentState = ZoneState.STABLE;
            expect(zoneController.getBarrierState()).toBe(BarrierState.DISABLED);

            zoneController.currentState = ZoneState.COUNTDOWN;
            expect(zoneController.getBarrierState()).toBe(BarrierState.COUNTDOWN);

            zoneController.currentState = ZoneState.SHRINKING;
            expect(zoneController.getBarrierState()).toBe(BarrierState.ACTIVE);
        });
    });

    describe('Zone Shrinking Logic', () => {
        beforeEach(() => {
            zoneController.currentState = ZoneState.SHRINKING;
            zoneController.config.currentRadius = 100.0;
            zoneController.config.currentHeight = 50.0;
            zoneController.config.targetRadius = 50.0;
            zoneController.config.targetHeight = 25.0;
            zoneController.config.shrinkSpeed = 10.0;
        });

        test('should reduce zone dimensions during shrinking', () => {
            const initialRadius = zoneController.config.currentRadius;
            const initialHeight = zoneController.config.currentHeight;

            zoneController.updateShrinking(1.0); // 1 second

            expect(zoneController.config.currentRadius).toBeLessThan(initialRadius);
            expect(zoneController.config.currentHeight).toBeLessThan(initialHeight);
        });

        test('should not shrink below target dimensions', () => {
            zoneController.updateShrinking(10.0); // Long enough to reach targets

            expect(zoneController.config.currentRadius).toBe(zoneController.config.targetRadius);
            expect(zoneController.config.currentHeight).toBe(zoneController.config.targetHeight);
        });

        test('should transition to TRANSITIONING when shrinking is complete', () => {
            zoneController.config.currentRadius = zoneController.config.targetRadius;
            zoneController.config.currentHeight = zoneController.config.targetHeight;

            zoneController.updateShrinking(0.1);

            expect(zoneController.currentState).toBe(ZoneState.TRANSITIONING);
        });
    });

    describe('3D Distance Calculation', () => {
        test('should return 0 for position inside safe zone', () => {
            const position = new mockUnityEngine.Vector3(10, 5, 10);
            const distance = zoneController.calculate3DDistanceFromZone(position);
            expect(distance).toBe(0);
        });

        test('should calculate distance for position outside horizontal boundary', () => {
            const position = new mockUnityEngine.Vector3(150, 0, 0); // Outside radius
            const distance = zoneController.calculate3DDistanceFromZone(position);
            expect(distance).toBeGreaterThan(0);
            expect(distance).toBe(50); // 150 - 100 = 50
        });

        test('should calculate distance for position outside vertical boundary', () => {
            const position = new mockUnityEngine.Vector3(0, 75, 0); // Outside height
            const distance = zoneController.calculate3DDistanceFromZone(position);
            expect(distance).toBeGreaterThan(0);
            expect(distance).toBe(25); // 75 - 50 = 25
        });

        test('should calculate 3D distance for position outside both boundaries', () => {
            const position = new mockUnityEngine.Vector3(150, 75, 0);
            const distance = zoneController.calculate3DDistanceFromZone(position);
            expect(distance).toBeGreaterThan(0);
            // Should be sqrt(50^2 + 25^2) = sqrt(3125) ≈ 55.9
            expect(distance).toBeCloseTo(55.9, 1);
        });
    });

    describe('Countdown Timer Logic', () => {
        test('should transition from COUNTDOWN to SHRINKING after duration', () => {
            zoneController.currentState = ZoneState.COUNTDOWN;
            zoneController.stateStartTime = 0;
            zoneController.config.countdownDuration = 5.0;

            mockUnityEngine.Time.time = 6.0; // Exceeded countdown duration

            zoneController.updateZoneState(0.016);

            expect(zoneController.currentState).toBe(ZoneState.SHRINKING);
        });

        test('should remain in COUNTDOWN during countdown period', () => {
            zoneController.currentState = ZoneState.COUNTDOWN;
            zoneController.stateStartTime = 0;
            zoneController.config.countdownDuration = 10.0;

            mockUnityEngine.Time.time = 5.0; // Still within countdown

            zoneController.updateZoneState(0.016);

            expect(zoneController.currentState).toBe(ZoneState.COUNTDOWN);
        });
    });
});