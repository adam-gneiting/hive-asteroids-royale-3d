import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { SpatialReasoningEngine } from '../../../src/ai/navigation/SpatialReasoningEngine';
import { ZoneId, Portal, ThreatLevel, BotState, BotRole } from '../../../src/types/AITypes';

describe('SpatialReasoningEngine', () => {
  let spatialEngine: SpatialReasoningEngine;
  let mockBotState: BotState;
  let mockPortals: Portal[];

  beforeEach(() => {
    spatialEngine = new SpatialReasoningEngine();

    mockBotState = {
      id: 'bot-1',
      role: BotRole.ASSAULT,
      position: new Vector3(0, 0, 0),
      velocity: new Vector3(0, 0, 0),
      currentZone: 'zone-a' as ZoneId,
      health: 100,
      energy: 100,
      alertLevel: ThreatLevel.LOW,
      knownPortals: [],
      threatMap: new Map(),
      allyPositions: [],
      lastKnownPlayerPosition: new Vector3(50, 0, 25)
    };

    mockPortals = [
      {
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(25, 0, 25),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      },
      {
        id: 'portal-2',
        sourceZone: 'zone-b' as ZoneId,
        targetZone: 'zone-c' as ZoneId,
        position: new Vector3(75, 0, 75),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.MEDIUM
      }
    ];
  });

  describe('3D Space Analysis', () => {
    test('should calculate accurate 3D distances', () => {
      const point1 = new Vector3(0, 0, 0);
      const point2 = new Vector3(10, 10, 10);

      const distance = spatialEngine.calculateDistance(point1, point2);
      expect(distance).toBeCloseTo(17.32, 2); // √(10² + 10² + 10²)
    });

    test('should identify optimal cover positions', () => {
      const threats = [new Vector3(50, 0, 0)];
      const coverOptions = [
        new Vector3(-10, 0, 0),  // Behind cover
        new Vector3(25, 0, 0),   // Exposed
        new Vector3(0, 0, -15)   // Side cover
      ];

      const bestCover = spatialEngine.findOptimalCover(
        mockBotState.position,
        threats,
        coverOptions
      );

      expect(bestCover).toEqual(new Vector3(-10, 0, 0));
    });

    test('should analyze zone connectivity through portals', () => {
      spatialEngine.updatePortalGraph(mockPortals);

      const connectivity = spatialEngine.analyzeZoneConnectivity('zone-a' as ZoneId);

      expect(connectivity.directConnections).toContain('zone-b');
      expect(connectivity.reachableZones).toContain('zone-c');
      expect(connectivity.pathLengths.get('zone-c')).toBe(2);
    });
  });

  describe('Threat Assessment', () => {
    test('should evaluate portal safety based on recent activity', () => {
      const portal = mockPortals[0];
      const recentActivity = {
        playerTransitions: 3,
        combatEvents: 1,
        lastActivity: Date.now() - 5000 // 5 seconds ago
      };

      const safety = spatialEngine.evaluatePortalSafety(portal, recentActivity);

      expect(safety.threatLevel).toBe(ThreatLevel.MEDIUM);
      expect(safety.recommendedDelay).toBeGreaterThan(0);
    });

    test('should create territorial threat maps', () => {
      const playerPosition = new Vector3(50, 0, 25);
      const threats = [
        { position: new Vector3(45, 0, 25), strength: 0.8 },
        { position: new Vector3(55, 0, 25), strength: 0.6 }
      ];

      const threatMap = spatialEngine.generateThreatMap(
        'zone-a' as ZoneId,
        playerPosition,
        threats
      );

      expect(threatMap.size).toBeGreaterThan(0);
      expect(threatMap.get('50,0,25')).toBeGreaterThan(0.5);
    });

    test('should predict player movement patterns', () => {
      const movementHistory = [
        new Vector3(0, 0, 0),
        new Vector3(10, 0, 5),
        new Vector3(20, 0, 10),
        new Vector3(30, 0, 15)
      ];

      const prediction = spatialEngine.predictPlayerMovement(
        movementHistory,
        mockPortals,
        5.0 // 5 seconds ahead
      );

      expect(prediction.predictedPosition.x).toBeGreaterThan(30);
      expect(prediction.confidence).toBeGreaterThan(0.5);
      expect(prediction.likelyPortalTargets).toHaveLength(1);
    });
  });

  describe('Formation Analysis', () => {
    test('should calculate optimal flanking positions', () => {
      const playerPosition = new Vector3(50, 0, 25);
      const allyPositions = [
        new Vector3(40, 0, 20),
        new Vector3(45, 0, 30)
      ];

      const flankingPositions = spatialEngine.calculateFlankingPositions(
        playerPosition,
        allyPositions,
        mockPortals
      );

      expect(flankingPositions).toHaveLength(3); // Left, right, portal flanking
      expect(flankingPositions[0].effectiveness).toBeDefined();
      expect(flankingPositions[0].portalRequired).toBeDefined();
    });

    test('should maintain formation coherence across portals', () => {
      const formationCenter = new Vector3(30, 0, 30);
      const members = [
        { position: new Vector3(25, 0, 25), role: BotRole.ASSAULT },
        { position: new Vector3(35, 0, 25), role: BotRole.SUPPORT },
        { position: new Vector3(30, 0, 35), role: BotRole.SCOUT }
      ];

      const coherence = spatialEngine.analyzeFormationCoherence(
        formationCenter,
        members,
        mockPortals
      );

      expect(coherence.cohesionScore).toBeGreaterThanOrEqual(0);
      expect(coherence.cohesionScore).toBeLessThanOrEqual(1);
      expect(coherence.recommendedAdjustments).toBeDefined();
    });
  });

  describe('Performance Optimization', () => {
    test('should use spatial indexing for fast queries', () => {
      const points = Array.from({ length: 1000 }, (_, i) =>
        new Vector3(Math.random() * 100, 0, Math.random() * 100)
      );

      spatialEngine.buildSpatialIndex(points);

      const start = performance.now();
      const nearbyPoints = spatialEngine.queryNearbyPoints(
        new Vector3(50, 0, 50),
        10 // radius
      );
      const queryTime = performance.now() - start;

      expect(queryTime).toBeLessThan(5); // Should be fast
      expect(nearbyPoints.length).toBeGreaterThan(0);
    });

    test('should cache pathfinding results efficiently', () => {
      const start = new Vector3(0, 0, 0);
      const end = new Vector3(100, 0, 100);

      // First calculation
      const startTime1 = performance.now();
      const path1 = spatialEngine.findPath(start, end, 'zone-a' as ZoneId);
      const time1 = performance.now() - startTime1;

      // Second calculation (should use cache)
      const startTime2 = performance.now();
      const path2 = spatialEngine.findPath(start, end, 'zone-a' as ZoneId);
      const time2 = performance.now() - startTime2;

      expect(path1).toEqual(path2);
      expect(time2).toBeLessThan(time1 * 0.5); // Cache should be much faster
    });
  });

  describe('Portal-Specific Logic', () => {
    test('should calculate portal transition costs', () => {
      const portal = mockPortals[0];
      const botPosition = new Vector3(10, 0, 10);

      const cost = spatialEngine.calculatePortalTransitionCost(
        botPosition,
        portal,
        mockBotState
      );

      expect(cost.distance).toBeGreaterThan(0);
      expect(cost.safety).toBeGreaterThanOrEqual(0);
      expect(cost.tactical).toBeDefined();
      expect(cost.total).toBeGreaterThan(0);
    });

    test('should identify portal ambush opportunities', () => {
      const ambushOpportunities = spatialEngine.identifyAmbushOpportunities(
        mockPortals,
        mockBotState.lastKnownPlayerPosition
      );

      expect(ambushOpportunities).toHaveLength(2);
      expect(ambushOpportunities[0].portalId).toBeDefined();
      expect(ambushOpportunities[0].ambushPosition).toBeDefined();
      expect(ambushOpportunities[0].effectiveness).toBeGreaterThan(0);
    });
  });
});