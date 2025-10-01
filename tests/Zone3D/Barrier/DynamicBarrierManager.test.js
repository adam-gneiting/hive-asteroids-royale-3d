/**
 * Test Suite: Dynamic Barrier Manager
 * Purpose: Validate barrier collision detection, damage application, and physics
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

    multiply(scalar) {
        return new Vector3(this.x * scalar, this.y * scalar, this.z * scalar);
    }

    dot(other) {
        return this.x * other.x + this.y * other.y + this.z * other.z;
    }

    normalized() {
        const mag = this.magnitude();
        if (mag === 0) return new Vector3(0, 0, 0);
        return new Vector3(this.x / mag, this.y / mag, this.z / mag);
    }

    equals(other, tolerance = 0.001) {
        return Math.abs(this.x - other.x) < tolerance &&
               Math.abs(this.y - other.y) < tolerance &&
               Math.abs(this.z - other.z) < tolerance;
    }
};

const BarrierState = {
    DISABLED: 'DISABLED',
    COUNTDOWN: 'COUNTDOWN',
    ACTIVE: 'ACTIVE'
};

const ZoneState = {
    STABLE: 'STABLE',
    COUNTDOWN: 'COUNTDOWN',
    SHRINKING: 'SHRINKING',
    TRANSITIONING: 'TRANSITIONING'
};

describe('DynamicBarrierManager', () => {
    let barrierManager;
    let mockPlayer;
    let zoneCenter;
    let zoneRadius;
    let zoneHeight;

    beforeEach(() => {
        zoneCenter = new Vector3(0, 0, 0);
        zoneRadius = 100.0;
        zoneHeight = 50.0;

        mockPlayer = {
            position: new Vector3(0, 0, 0),
            velocity: new Vector3(0, 0, 0),
            radius: 1.0,
            health: 100,
            takeDamage: function(amount, type) {
                this.health -= amount;
                return this.health;
            },
            applyForce: function(force) {
                this.velocity = this.velocity.add(force);
            }
        };

        barrierManager = {
            barriers: [],

            createBarrierWalls: function(center, radius, height) {
                this.barriers = [
                    // East wall
                    {
                        position: new Vector3(center.x + radius, center.y, center.z),
                        normal: new Vector3(-1, 0, 0),
                        size: new Vector3(5, height * 2, radius * 2),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    },
                    // West wall
                    {
                        position: new Vector3(center.x - radius, center.y, center.z),
                        normal: new Vector3(1, 0, 0),
                        size: new Vector3(5, height * 2, radius * 2),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    },
                    // Top wall
                    {
                        position: new Vector3(center.x, center.y + height, center.z),
                        normal: new Vector3(0, -1, 0),
                        size: new Vector3(radius * 2, 5, radius * 2),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    },
                    // Bottom wall
                    {
                        position: new Vector3(center.x, center.y - height, center.z),
                        normal: new Vector3(0, 1, 0),
                        size: new Vector3(radius * 2, 5, radius * 2),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    },
                    // North wall
                    {
                        position: new Vector3(center.x, center.y, center.z + radius),
                        normal: new Vector3(0, 0, -1),
                        size: new Vector3(radius * 2, height * 2, 5),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    },
                    // South wall
                    {
                        position: new Vector3(center.x, center.y, center.z - radius),
                        normal: new Vector3(0, 0, 1),
                        size: new Vector3(radius * 2, height * 2, 5),
                        barrierState: BarrierState.DISABLED,
                        countdownStartTime: 0,
                        damagePerSecond: 25.0,
                        reboundForce: 50.0
                    }
                ];
            },

            updateBarrierStates: function(zoneState) {
                const newState = this.getBarrierStateFromZoneState(zoneState);
                for (let barrier of this.barriers) {
                    if (barrier.barrierState !== newState) {
                        barrier.barrierState = newState;
                        if (newState === BarrierState.COUNTDOWN) {
                            barrier.countdownStartTime = Date.now();
                        }
                    }
                }
            },

            getBarrierStateFromZoneState: function(zoneState) {
                switch (zoneState) {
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

            checkBarrierCollision: function(player, barrier) {
                // Only check collision if barrier is active
                if (barrier.barrierState !== BarrierState.ACTIVE) {
                    return {
                        hasCollision: false,
                        impactPoint: Vector3.zero,
                        impactNormal: Vector3.zero,
                        impactVelocity: 0,
                        penetrationDepth: 0,
                        barrier: barrier
                    };
                }

                // Simple collision detection: check if player is outside zone boundary
                let hasCollision = false;
                let penetrationDepth = 0;

                // Check collision based on barrier type and player position
                if (barrier.position.x > zoneCenter.x) {
                    // East barrier
                    if (player.position.x > barrier.position.x - player.radius) {
                        hasCollision = true;
                        penetrationDepth = player.position.x - (barrier.position.x - player.radius);
                    }
                } else if (barrier.position.x < zoneCenter.x) {
                    // West barrier
                    if (player.position.x < barrier.position.x + player.radius) {
                        hasCollision = true;
                        penetrationDepth = (barrier.position.x + player.radius) - player.position.x;
                    }
                } else if (barrier.position.y > zoneCenter.y) {
                    // Top barrier
                    if (player.position.y > barrier.position.y - player.radius) {
                        hasCollision = true;
                        penetrationDepth = player.position.y - (barrier.position.y - player.radius);
                    }
                } else if (barrier.position.y < zoneCenter.y) {
                    // Bottom barrier
                    if (player.position.y < barrier.position.y + player.radius) {
                        hasCollision = true;
                        penetrationDepth = (barrier.position.y + player.radius) - player.position.y;
                    }
                } else if (barrier.position.z > zoneCenter.z) {
                    // North barrier
                    if (player.position.z > barrier.position.z - player.radius) {
                        hasCollision = true;
                        penetrationDepth = player.position.z - (barrier.position.z - player.radius);
                    }
                } else if (barrier.position.z < zoneCenter.z) {
                    // South barrier
                    if (player.position.z < barrier.position.z + player.radius) {
                        hasCollision = true;
                        penetrationDepth = (barrier.position.z + player.radius) - player.position.z;
                    }
                }

                if (hasCollision) {
                    // Calculate impact point (simplified)
                    const impactPoint = player.position.clone();

                    // Calculate impact velocity (velocity component toward barrier)
                    const velocityTowardBarrier = player.velocity ? player.velocity.dot(barrier.normal.multiply(-1)) : 0;
                    const impactVelocity = Math.max(0, velocityTowardBarrier);

                    return {
                        hasCollision: true,
                        impactPoint: impactPoint,
                        impactNormal: barrier.normal,
                        impactVelocity: impactVelocity,
                        penetrationDepth: penetrationDepth,
                        barrier: barrier
                    };
                }

                return {
                    hasCollision: false,
                    impactPoint: Vector3.zero,
                    impactNormal: Vector3.zero,
                    impactVelocity: 0,
                    penetrationDepth: 0,
                    barrier: barrier
                };
            },

            checkAllBarrierCollisions: function(player) {
                const collisions = [];
                for (let barrier of this.barriers) {
                    const collision = this.checkBarrierCollision(player, barrier);
                    if (collision.hasCollision) {
                        collisions.push(collision);
                    }
                }
                return collisions;
            },

            applyBarrierDamage: function(player, collision, deltaTime) {
                // Calculate velocity-based damage multiplier
                const velocityMultiplier = Math.min(collision.impactVelocity / 10.0, 3.0); // Cap at 3x
                const baseDamage = collision.barrier.damagePerSecond * deltaTime;
                const totalDamage = baseDamage * (1 + velocityMultiplier);

                return player.takeDamage(totalDamage, 'BARRIER_DAMAGE');
            },

            applyBarrierRebound: function(player, collision) {
                // Calculate rebound force based on impact velocity and barrier properties
                const reboundMagnitude = collision.barrier.reboundForce *
                                       Math.min(collision.impactVelocity / 5.0, 2.0);

                // Apply rebound force in the direction of the barrier normal
                const reboundForce = collision.impactNormal.multiply(reboundMagnitude);

                // Also apply position correction to prevent penetration
                const correctionForce = collision.impactNormal.multiply(
                    collision.penetrationDepth * 10.0
                );

                player.applyForce(reboundForce.add(correctionForce));
            },

            processBarrierCollisions: function(player, deltaTime) {
                const collisions = this.checkAllBarrierCollisions(player);
                let totalDamage = 0;

                for (let collision of collisions) {
                    // Apply damage
                    const remainingHealth = this.applyBarrierDamage(player, collision, deltaTime);
                    totalDamage += collision.barrier.damagePerSecond * deltaTime;

                    // Apply rebound physics
                    this.applyBarrierRebound(player, collision);

                    // Break if player is eliminated
                    if (remainingHealth <= 0) {
                        break;
                    }
                }

                return {
                    collisionCount: collisions.length,
                    totalDamage: totalDamage,
                    collisions: collisions
                };
            },

            getActiveBarrierCount: function() {
                return this.barriers.filter(b => b.barrierState === BarrierState.ACTIVE).length;
            },

            getBarriersByState: function(state) {
                return this.barriers.filter(b => b.barrierState === state);
            },

            isPlayerInsideBarriers: function(player, center = zoneCenter, radius = zoneRadius, height = zoneHeight) {
                // Check if player is inside the barrier boundary (within safe zone)
                const horizontalDistance = Math.sqrt(
                    Math.pow(player.position.x - center.x, 2) +
                    Math.pow(player.position.z - center.z, 2)
                );
                const verticalDistance = Math.abs(player.position.y - center.y);

                return horizontalDistance < radius && verticalDistance < height;
            }
        };

        // Initialize barriers
        barrierManager.createBarrierWalls(zoneCenter, zoneRadius, zoneHeight);
    });

    describe('Barrier Creation and Setup', () => {
        test('should create six barrier walls around the zone', () => {
            expect(barrierManager.barriers.length).toBe(6);
        });

        test('should position barriers correctly around zone boundaries', () => {
            const barriers = barrierManager.barriers;

            // Check East wall
            expect(barriers[0].position.equals(new Vector3(100, 0, 0))).toBe(true);
            expect(barriers[0].normal.equals(new Vector3(-1, 0, 0))).toBe(true);

            // Check West wall
            expect(barriers[1].position.equals(new Vector3(-100, 0, 0))).toBe(true);
            expect(barriers[1].normal.equals(new Vector3(1, 0, 0))).toBe(true);

            // Check Top wall
            expect(barriers[2].position.equals(new Vector3(0, 50, 0))).toBe(true);
            expect(barriers[2].normal.equals(new Vector3(0, -1, 0))).toBe(true);

            // Check Bottom wall
            expect(barriers[3].position.equals(new Vector3(0, -50, 0))).toBe(true);
            expect(barriers[3].normal.equals(new Vector3(0, 1, 0))).toBe(true);

            // Check North wall
            expect(barriers[4].position.equals(new Vector3(0, 0, 100))).toBe(true);
            expect(barriers[4].normal.equals(new Vector3(0, 0, -1))).toBe(true);

            // Check South wall
            expect(barriers[5].position.equals(new Vector3(0, 0, -100))).toBe(true);
            expect(barriers[5].normal.equals(new Vector3(0, 0, 1))).toBe(true);
        });

        test('should initialize all barriers in DISABLED state', () => {
            for (let barrier of barrierManager.barriers) {
                expect(barrier.barrierState).toBe(BarrierState.DISABLED);
            }
        });

        test('should set appropriate damage and rebound values', () => {
            for (let barrier of barrierManager.barriers) {
                expect(barrier.damagePerSecond).toBeGreaterThan(0);
                expect(barrier.reboundForce).toBeGreaterThan(0);
            }
        });
    });

    describe('Barrier State Management', () => {
        test('should set barriers to DISABLED for STABLE zone state', () => {
            barrierManager.updateBarrierStates(ZoneState.STABLE);
            expect(barrierManager.getActiveBarrierCount()).toBe(0);
            expect(barrierManager.getBarriersByState(BarrierState.DISABLED).length).toBe(6);
        });

        test('should set barriers to COUNTDOWN for COUNTDOWN zone state', () => {
            barrierManager.updateBarrierStates(ZoneState.COUNTDOWN);
            expect(barrierManager.getBarriersByState(BarrierState.COUNTDOWN).length).toBe(6);
        });

        test('should set barriers to ACTIVE for SHRINKING zone state', () => {
            barrierManager.updateBarrierStates(ZoneState.SHRINKING);
            expect(barrierManager.getActiveBarrierCount()).toBe(6);
        });

        test('should record countdown start time when entering COUNTDOWN state', () => {
            const beforeTime = Date.now();
            barrierManager.updateBarrierStates(ZoneState.COUNTDOWN);
            const afterTime = Date.now();

            for (let barrier of barrierManager.barriers) {
                expect(barrier.countdownStartTime).toBeGreaterThanOrEqual(beforeTime);
                expect(barrier.countdownStartTime).toBeLessThanOrEqual(afterTime);
            }
        });
    });

    describe('Collision Detection', () => {
        beforeEach(() => {
            barrierManager.updateBarrierStates(ZoneState.SHRINKING);
        });

        test('should detect no collision when player is inside safe zone', () => {
            mockPlayer.position = new Vector3(0, 0, 0);
            const collisions = barrierManager.checkAllBarrierCollisions(mockPlayer);
            expect(collisions.length).toBe(0);
        });

        test('should detect collision when player hits east barrier', () => {
            mockPlayer.position = new Vector3(101, 0, 0); // Outside east boundary
            const eastBarrier = barrierManager.barriers[0];
            const collision = barrierManager.checkBarrierCollision(mockPlayer, eastBarrier);

            expect(collision.hasCollision).toBe(true);
            expect(collision.penetrationDepth).toBeGreaterThan(0);
            expect(collision.impactNormal.equals(new Vector3(-1, 0, 0))).toBe(true);
        });

        test('should detect collision when player hits top barrier', () => {
            mockPlayer.position = new Vector3(0, 51, 0); // Above top boundary
            const topBarrier = barrierManager.barriers[2];
            const collision = barrierManager.checkBarrierCollision(mockPlayer, topBarrier);

            expect(collision.hasCollision).toBe(true);
            expect(collision.penetrationDepth).toBeGreaterThan(0);
            expect(collision.impactNormal.equals(new Vector3(0, -1, 0))).toBe(true);
        });

        test('should not detect collision when barriers are disabled', () => {
            barrierManager.updateBarrierStates(ZoneState.STABLE);
            mockPlayer.position = new Vector3(101, 0, 0);

            const collisions = barrierManager.checkAllBarrierCollisions(mockPlayer);
            expect(collisions.length).toBe(0);
        });

        test('should calculate impact velocity correctly', () => {
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(10, 0, 0); // Moving toward barrier

            const eastBarrier = barrierManager.barriers[0];
            const collision = barrierManager.checkBarrierCollision(mockPlayer, eastBarrier);

            expect(collision.hasCollision).toBe(true);
            expect(collision.impactVelocity).toBe(10); // Velocity component toward barrier
        });
    });

    describe('Damage Application', () => {
        beforeEach(() => {
            barrierManager.updateBarrierStates(ZoneState.SHRINKING);
            mockPlayer.health = 100;
        });

        test('should apply base damage over time', () => {
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(0, 0, 0); // No velocity

            const result = barrierManager.processBarrierCollisions(mockPlayer, 1.0); // 1 second

            expect(result.totalDamage).toBeGreaterThan(0);
            expect(mockPlayer.health).toBeLessThan(100);
        });

        test('should apply velocity-based damage multiplier', () => {
            // Test low velocity
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(5, 0, 0);
            mockPlayer.health = 100;

            const lowVelocityResult = barrierManager.processBarrierCollisions(mockPlayer, 1.0);

            // Reset and test high velocity
            mockPlayer.health = 100;
            mockPlayer.velocity = new Vector3(20, 0, 0);

            const highVelocityResult = barrierManager.processBarrierCollisions(mockPlayer, 1.0);

            expect(highVelocityResult.totalDamage).toBeGreaterThan(lowVelocityResult.totalDamage);
        });

        test('should limit velocity multiplier to maximum', () => {
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(100, 0, 0); // Very high velocity

            const result = barrierManager.processBarrierCollisions(mockPlayer, 1.0);

            // Damage should be capped (3x multiplier max)
            const maxExpectedDamage = 25 * 1.0 * (1 + 3.0); // base * time * (1 + max multiplier)
            expect(result.totalDamage).toBeLessThanOrEqual(maxExpectedDamage + 1); // Small tolerance
        });
    });

    describe('Rebound Physics', () => {
        beforeEach(() => {
            barrierManager.updateBarrierStates(ZoneState.SHRINKING);
            mockPlayer.velocity = new Vector3(0, 0, 0);
        });

        test('should apply rebound force when hitting barrier', () => {
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(10, 0, 0); // Moving toward barrier

            barrierManager.processBarrierCollisions(mockPlayer, 0.1);

            // Player should have velocity away from barrier (negative x)
            expect(mockPlayer.velocity.x).toBeLessThan(0);
        });

        test('should apply position correction for penetration', () => {
            mockPlayer.position = new Vector3(102, 0, 0); // Deep penetration
            mockPlayer.velocity = new Vector3(0, 0, 0);

            barrierManager.processBarrierCollisions(mockPlayer, 0.1);

            // Should apply strong correction force
            expect(mockPlayer.velocity.x).toBeLessThan(0);
            expect(Math.abs(mockPlayer.velocity.x)).toBeGreaterThan(10);
        });

        test('should scale rebound force with impact velocity', () => {
            // Test low impact velocity
            mockPlayer.position = new Vector3(101, 0, 0);
            mockPlayer.velocity = new Vector3(1, 0, 0);

            barrierManager.processBarrierCollisions(mockPlayer, 0.1);
            const lowImpactRebound = Math.abs(mockPlayer.velocity.x);

            // Reset and test high impact velocity
            mockPlayer.velocity = new Vector3(20, 0, 0);

            barrierManager.processBarrierCollisions(mockPlayer, 0.1);
            const highImpactRebound = Math.abs(mockPlayer.velocity.x);

            expect(highImpactRebound).toBeGreaterThan(lowImpactRebound);
        });
    });

    describe('Multi-Barrier Collisions', () => {
        beforeEach(() => {
            barrierManager.updateBarrierStates(ZoneState.SHRINKING);
        });

        test('should handle corner collisions (multiple barriers)', () => {
            // Position player at corner where multiple barriers meet
            mockPlayer.position = new Vector3(101, 51, 0);

            const collisions = barrierManager.checkAllBarrierCollisions(mockPlayer);

            // Should collide with both east and top barriers
            expect(collisions.length).toBe(2);
        });

        test('should apply damage from multiple barriers', () => {
            mockPlayer.position = new Vector3(101, 51, 0);
            mockPlayer.health = 100;

            const result = barrierManager.processBarrierCollisions(mockPlayer, 1.0);

            // Should receive damage from multiple barriers
            expect(result.collisionCount).toBe(2);
            expect(result.totalDamage).toBeGreaterThan(25); // More than single barrier damage
        });

        test('should apply rebound forces from multiple barriers', () => {
            mockPlayer.position = new Vector3(101, 51, 0);
            mockPlayer.velocity = new Vector3(10, 10, 0);

            barrierManager.processBarrierCollisions(mockPlayer, 0.1);

            // Should have negative velocity in both x and y directions
            expect(mockPlayer.velocity.x).toBeLessThan(0);
            expect(mockPlayer.velocity.y).toBeLessThan(0);
        });
    });

    describe('Player Position Validation', () => {
        test('should correctly identify player inside safe zone', () => {
            mockPlayer.position = new Vector3(50, 25, 30);
            expect(barrierManager.isPlayerInsideBarriers(mockPlayer)).toBe(true);
        });

        test('should correctly identify player outside horizontal boundary', () => {
            mockPlayer.position = new Vector3(150, 0, 0);
            expect(barrierManager.isPlayerInsideBarriers(mockPlayer)).toBe(false);
        });

        test('should correctly identify player outside vertical boundary', () => {
            mockPlayer.position = new Vector3(0, 75, 0);
            expect(barrierManager.isPlayerInsideBarriers(mockPlayer)).toBe(false);
        });

        test('should handle edge cases at boundary', () => {
            mockPlayer.position = new Vector3(99.9, 49.9, 99.9);
            expect(barrierManager.isPlayerInsideBarriers(mockPlayer)).toBe(true);

            mockPlayer.position = new Vector3(100.1, 50.1, 100.1);
            expect(barrierManager.isPlayerInsideBarriers(mockPlayer)).toBe(false);
        });
    });
});