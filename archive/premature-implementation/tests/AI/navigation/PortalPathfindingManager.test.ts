import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { PortalPathfindingManager } from '../../../src/ai/navigation/PortalPathfindingManager';
import { ZoneId, Portal, ThreatLevel, PathfindingResult, NavigationNode } from '../../../src/types/AITypes';

describe('PortalPathfindingManager', () => {
  let pathfindingManager: PortalPathfindingManager;
  let mockPortals: Portal[];
  let mockNavigationNodes: NavigationNode[];

  beforeEach(() => {
    pathfindingManager = new PortalPathfindingManager();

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
      },
      {
        id: 'portal-3',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-c' as ZoneId,
        position: new Vector3(50, 0, 10),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.HIGH
      }
    ];

    mockNavigationNodes = [
      {
        position: new Vector3(0, 0, 0),
        connections: ['1'],
        cost: 1,
        zoneId: 'zone-a' as ZoneId,
        nodeType: 'ground'
      },
      {
        position: new Vector3(25, 0, 25),
        connections: ['0', '2'],
        cost: 2,
        zoneId: 'zone-a' as ZoneId,
        nodeType: 'portal'
      },
      {
        position: new Vector3(75, 0, 75),
        connections: ['1', '3'],
        cost: 3,
        zoneId: 'zone-b' as ZoneId,
        nodeType: 'portal'
      },
      {
        position: new Vector3(100, 0, 100),
        connections: ['2'],
        cost: 1,
        zoneId: 'zone-c' as ZoneId,
        nodeType: 'ground'
      }
    ];

    pathfindingManager.initializePortalGraph(mockPortals);
    pathfindingManager.setNavigationNodes(mockNavigationNodes);
  });

  describe('Portal Graph Management', () => {
    test('should initialize portal graph correctly', () => {
      const graph = pathfindingManager.getPortalGraph();

      expect(graph.has('zone-a')).toBe(true);
      expect(graph.has('zone-b')).toBe(true);
      expect(graph.get('zone-a')!.length).toBe(2); // portal-1 and portal-3
      expect(graph.get('zone-b')!.length).toBe(1); // portal-2
    });

    test('should find shortest portal path between zones', () => {
      const path = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      expect(path).toHaveLength(1);
      expect(path[0].id).toBe('portal-3'); // Direct path should be preferred
    });

    test('should find multi-hop portal path when direct path not available', () => {
      // Remove direct portal to force multi-hop
      const limitedPortals = mockPortals.filter(p => p.id !== 'portal-3');
      pathfindingManager.initializePortalGraph(limitedPortals);

      const path = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      expect(path).toHaveLength(2);
      expect(path[0].id).toBe('portal-1');
      expect(path[1].id).toBe('portal-2');
    });

    test('should consider portal costs in pathfinding', () => {
      const result = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(100, 0, 100),
        'zone-a' as ZoneId,
        'zone-c' as ZoneId
      );

      expect(result.portalSequence).toHaveLength(1);
      expect(result.usesPortals).toBe(true);
      expect(result.totalCost).toBeGreaterThan(0);
    });
  });

  describe('Advanced Pathfinding', () => {
    test('should calculate navigation mesh paths', () => {
      const start = new Vector3(5, 0, 5);
      const end = new Vector3(95, 0, 95);

      const result = pathfindingManager.findNavigationMeshPath(start, end, 'zone-a' as ZoneId);

      expect(result.path.length).toBeGreaterThan(2);
      expect(result.path[0]).toEqual(start);
      expect(result.path[result.path.length - 1]).toEqual(end);
    });

    test('should handle dynamic obstacles in pathfinding', () => {
      const obstacles = [
        { position: new Vector3(25, 0, 25), radius: 5 },
        { position: new Vector3(50, 0, 50), radius: 3 }
      ];

      pathfindingManager.updateDynamicObstacles(obstacles);

      const result = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(100, 0, 100),
        'zone-a' as ZoneId,
        'zone-c' as ZoneId
      );

      // Path should avoid obstacles
      expect(result.path.some(pos =>
        obstacles.some(obs => pos.distanceTo(obs.position) < obs.radius)
      )).toBe(false);
    });

    test('should optimize paths for different movement types', () => {
      const groundPath = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(30, 0, 30),
        'zone-a' as ZoneId,
        'zone-a' as ZoneId,
        { movementType: 'ground', preferSafety: true }
      );

      const flyingPath = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(30, 0, 30),
        'zone-a' as ZoneId,
        'zone-a' as ZoneId,
        { movementType: 'flying', preferSpeed: true }
      );

      expect(groundPath.path.length).toBeGreaterThanOrEqual(flyingPath.path.length);
    });
  });

  describe('Portal Selection Strategy', () => {
    test('should prefer safer portals when safety is prioritized', () => {
      const safePortal = mockPortals.find(p => p.threatLevel === ThreatLevel.LOW)!;
      const dangerousPortal = mockPortals.find(p => p.threatLevel === ThreatLevel.HIGH)!;

      const safePath = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(100, 0, 100),
        'zone-a' as ZoneId,
        'zone-c' as ZoneId,
        { preferSafety: true }
      );

      // Should use multi-hop through safe portal rather than direct dangerous portal
      expect(safePath.portalSequence).toHaveLength(2);
      expect(safePath.portalSequence[0]).toEqual(safePortal);
    });

    test('should prefer faster portals when speed is prioritized', () => {
      const fastPath = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(100, 0, 100),
        'zone-a' as ZoneId,
        'zone-c' as ZoneId,
        { preferSpeed: true }
      );

      // Should use direct portal despite higher threat
      expect(fastPath.portalSequence).toHaveLength(1);
      expect(fastPath.portalSequence[0].id).toBe('portal-3');
    });

    test('should handle inactive portals correctly', () => {
      // Deactivate direct portal
      mockPortals[2].isActive = false;
      pathfindingManager.initializePortalGraph(mockPortals);

      const path = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      expect(path).toHaveLength(2); // Should use alternative route
      expect(path.every(p => p.isActive)).toBe(true);
    });
  });

  describe('Performance Optimization', () => {
    test('should cache pathfinding results for repeated queries', () => {
      const start = new Vector3(0, 0, 0);
      const end = new Vector3(100, 0, 100);

      // First calculation
      const startTime1 = performance.now();
      const result1 = pathfindingManager.findOptimalPath(start, end, 'zone-a' as ZoneId, 'zone-c' as ZoneId);
      const time1 = performance.now() - startTime1;

      // Second calculation (should use cache)
      const startTime2 = performance.now();
      const result2 = pathfindingManager.findOptimalPath(start, end, 'zone-a' as ZoneId, 'zone-c' as ZoneId);
      const time2 = performance.now() - startTime2;

      expect(result1.path).toEqual(result2.path);
      expect(time2).toBeLessThan(time1 * 0.5); // Cache should be significantly faster
    });

    test('should use hierarchical pathfinding for long distances', () => {
      const longDistanceResult = pathfindingManager.findOptimalPath(
        new Vector3(0, 0, 0),
        new Vector3(1000, 0, 1000),
        'zone-a' as ZoneId,
        'zone-c' as ZoneId
      );

      expect(longDistanceResult.usesPortals).toBe(true);
      expect(longDistanceResult.estimatedTime).toBeGreaterThan(0);
    });

    test('should provide path smoothing for natural movement', () => {
      const rawPath = [
        new Vector3(0, 0, 0),
        new Vector3(10, 0, 0),
        new Vector3(10, 0, 10),
        new Vector3(20, 0, 10),
        new Vector3(20, 0, 20)
      ];

      const smoothedPath = pathfindingManager.smoothPath(rawPath);

      expect(smoothedPath.length).toBeLessThanOrEqual(rawPath.length);
      expect(smoothedPath[0]).toEqual(rawPath[0]);
      expect(smoothedPath[smoothedPath.length - 1]).toEqual(rawPath[rawPath.length - 1]);
    });
  });

  describe('Dynamic Updates', () => {
    test('should update portal availability in real-time', () => {
      const originalPath = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      // Simulate portal going on cooldown
      pathfindingManager.updatePortalCooldown('portal-3', 5000);

      const newPath = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      expect(newPath).not.toEqual(originalPath);
      expect(newPath).toHaveLength(2); // Should use alternative route
    });

    test('should invalidate cache when portals change', () => {
      const start = new Vector3(0, 0, 0);
      const end = new Vector3(100, 0, 100);

      // Get initial cached result
      pathfindingManager.findOptimalPath(start, end, 'zone-a' as ZoneId, 'zone-c' as ZoneId);

      // Update portal state
      pathfindingManager.updatePortalThreatLevel('portal-3', ThreatLevel.CRITICAL);

      // Should recalculate due to cache invalidation
      const newResult = pathfindingManager.findOptimalPath(start, end, 'zone-a' as ZoneId, 'zone-c' as ZoneId);

      expect(newResult.portalSequence).toHaveLength(2); // Should avoid critical threat portal
    });

    test('should handle zone connectivity changes', () => {
      // Add new portal
      const newPortal: Portal = {
        id: 'portal-4',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-c' as ZoneId,
        position: new Vector3(15, 0, 85),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      };

      pathfindingManager.addPortal(newPortal);

      const path = pathfindingManager.findPortalPath('zone-a' as ZoneId, 'zone-c' as ZoneId);

      // Should prefer new safer portal
      expect(path).toHaveLength(1);
      expect(path[0].id).toBe('portal-4');
    });
  });

  describe('Tactical Pathfinding', () => {
    test('should generate flanking routes', () => {
      const playerPosition = new Vector3(50, 0, 50);
      const botPosition = new Vector3(10, 0, 10);

      const flankingRoutes = pathfindingManager.generateFlankingRoutes(
        botPosition,
        playerPosition,
        'zone-a' as ZoneId
      );

      expect(flankingRoutes).toHaveLength(2); // Left and right flanking routes
      expect(flankingRoutes[0].effectiveness).toBeGreaterThan(0);
      expect(flankingRoutes[0].concealment).toBeGreaterThan(0);
    });

    test('should find ambush positions near portals', () => {
      const ambushPositions = pathfindingManager.findAmbushPositions(
        'zone-a' as ZoneId,
        mockPortals
      );

      expect(ambushPositions.length).toBeGreaterThan(0);
      expect(ambushPositions[0].portal).toBeDefined();
      expect(ambushPositions[0].hidingSpots).toHaveLength(3);
      expect(ambushPositions[0].escapeRoutes).toHaveLength(2);
    });

    test('should calculate retreat paths with multiple exit options', () => {
      const retreatPaths = pathfindingManager.calculateRetreatPaths(
        new Vector3(40, 0, 40),
        'zone-a' as ZoneId,
        { minExitOptions: 2, preferCover: true }
      );

      expect(retreatPaths.primaryPath).toBeDefined();
      expect(retreatPaths.alternativePaths).toHaveLength(2);
      expect(retreatPaths.coverPoints.length).toBeGreaterThan(0);
    });
  });
});