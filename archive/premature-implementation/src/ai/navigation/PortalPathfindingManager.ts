import { Vector3 } from 'three';
import {
  ZoneId,
  Portal,
  ThreatLevel,
  PathfindingResult,
  NavigationNode,
  CacheKey,
  CachedResult
} from '../../types/AITypes';

interface PathfindingOptions {
  movementType?: 'ground' | 'flying';
  preferSafety?: boolean;
  preferSpeed?: boolean;
  avoidCombat?: boolean;
  maxPortalHops?: number;
}

interface DynamicObstacle {
  position: Vector3;
  radius: number;
  temporary?: boolean;
  expiryTime?: number;
}

interface FlankingRoute {
  path: Vector3[];
  effectiveness: number;
  concealment: number;
  estimatedTime: number;
  portalRequired: boolean;
  portal?: Portal;
}

interface AmbushPosition {
  portal: Portal;
  hidingSpots: Vector3[];
  escapeRoutes: Vector3[];
  effectiveness: number;
  setupTime: number;
}

interface RetreatPaths {
  primaryPath: Vector3[];
  alternativePaths: Vector3[][];
  coverPoints: Vector3[];
  estimatedTime: number;
}

interface RetreatOptions {
  minExitOptions: number;
  preferCover: boolean;
  maxDistance?: number;
}

export class PortalPathfindingManager {
  private portalGraph: Map<ZoneId, Portal[]> = new Map();
  private navigationNodes: NavigationNode[] = [];
  private pathCache: Map<CacheKey, CachedResult<PathfindingResult>> = new Map();
  private dynamicObstacles: DynamicObstacle[] = [];
  private portalCooldowns: Map<string, number> = new Map();

  private readonly CACHE_TTL = 30000; // 30 seconds
  private readonly MAX_CACHE_SIZE = 500;
  private readonly PORTAL_TRANSITION_COST = 10;
  private readonly THREAT_COST_MULTIPLIER = 20;

  /**
   * Initialize portal graph from portal list
   */
  initializePortalGraph(portals: Portal[]): void {
    this.portalGraph.clear();

    for (const portal of portals) {
      if (!this.portalGraph.has(portal.sourceZone)) {
        this.portalGraph.set(portal.sourceZone, []);
      }
      this.portalGraph.get(portal.sourceZone)!.push(portal);
    }

    // Clear cache when graph changes
    this.pathCache.clear();
  }

  /**
   * Set navigation nodes for pathfinding
   */
  setNavigationNodes(nodes: NavigationNode[]): void {
    this.navigationNodes = nodes;
    this.pathCache.clear(); // Clear cache when nodes change
  }

  /**
   * Get current portal graph
   */
  getPortalGraph(): Map<ZoneId, Portal[]> {
    return new Map(this.portalGraph);
  }

  /**
   * Find shortest portal path between zones
   */
  findPortalPath(sourceZone: ZoneId, targetZone: ZoneId, options?: PathfindingOptions): Portal[] {
    if (sourceZone === targetZone) {
      return [];
    }

    const maxHops = options?.maxPortalHops || 5;
    const visited = new Set<ZoneId>();
    const queue: Array<{ zone: ZoneId; path: Portal[]; cost: number }> = [];

    // Initialize with portals from source zone
    const sourcePortals = this.getAvailablePortals(sourceZone);
    for (const portal of sourcePortals) {
      queue.push({
        zone: portal.targetZone,
        path: [portal],
        cost: this.calculatePortalCost(portal, options)
      });
    }

    visited.add(sourceZone);

    while (queue.length > 0) {
      // Sort by cost and take the cheapest option
      queue.sort((a, b) => a.cost - b.cost);
      const current = queue.shift()!;

      if (current.zone === targetZone) {
        return current.path;
      }

      if (visited.has(current.zone) || current.path.length >= maxHops) {
        continue;
      }

      visited.add(current.zone);

      // Explore further connections
      const connections = this.getAvailablePortals(current.zone);
      for (const portal of connections) {
        if (!visited.has(portal.targetZone)) {
          queue.push({
            zone: portal.targetZone,
            path: [...current.path, portal],
            cost: current.cost + this.calculatePortalCost(portal, options)
          });
        }
      }
    }

    return []; // No path found
  }

  /**
   * Get available portals from a zone (considering cooldowns and activity)
   */
  private getAvailablePortals(zoneId: ZoneId): Portal[] {
    const portals = this.portalGraph.get(zoneId) || [];
    const now = Date.now();

    return portals.filter(portal => {
      // Check if portal is active
      if (!portal.isActive) return false;

      // Check cooldown
      const cooldownEnd = this.portalCooldowns.get(portal.id) || 0;
      if (now < cooldownEnd) return false;

      return true;
    });
  }

  /**
   * Calculate cost for using a specific portal
   */
  private calculatePortalCost(portal: Portal, options?: PathfindingOptions): number {
    let cost = this.PORTAL_TRANSITION_COST;

    // Threat level cost
    cost += portal.threatLevel * this.THREAT_COST_MULTIPLIER;

    // Apply preferences
    if (options?.preferSafety) {
      cost += portal.threatLevel * this.THREAT_COST_MULTIPLIER * 2;
    }

    if (options?.preferSpeed) {
      cost -= this.PORTAL_TRANSITION_COST * 0.5; // Reduce base cost for speed
    }

    return Math.max(1, cost);
  }

  /**
   * Find optimal path considering both navigation mesh and portals
   */
  findOptimalPath(
    start: Vector3,
    end: Vector3,
    startZone: ZoneId,
    endZone: ZoneId,
    options?: PathfindingOptions
  ): PathfindingResult {
    const cacheKey = this.generateCacheKey(start, end, startZone, endZone, options);

    // Check cache first
    const cached = this.pathCache.get(cacheKey);
    if (cached && Date.now() - cached.timestamp < this.CACHE_TTL) {
      return cached.data;
    }

    let result: PathfindingResult;

    if (startZone === endZone) {
      // Same zone - use navigation mesh
      result = this.findNavigationMeshPath(start, end, startZone);
    } else {
      // Cross-zone - require portals
      result = this.findCrossZonePath(start, end, startZone, endZone, options);
    }

    // Cache the result
    this.cacheResult(cacheKey, result);

    return result;
  }

  /**
   * Generate cache key for pathfinding request
   */
  private generateCacheKey(
    start: Vector3,
    end: Vector3,
    startZone: ZoneId,
    endZone: ZoneId,
    options?: PathfindingOptions
  ): CacheKey {
    const startStr = `${Math.round(start.x)},${Math.round(start.y)},${Math.round(start.z)}`;
    const endStr = `${Math.round(end.x)},${Math.round(end.y)},${Math.round(end.z)}`;
    const optionsStr = JSON.stringify(options || {});
    return `${startStr}-${endStr}-${startZone}-${endZone}-${optionsStr}`;
  }

  /**
   * Cache pathfinding result
   */
  private cacheResult(key: CacheKey, result: PathfindingResult): void {
    if (this.pathCache.size >= this.MAX_CACHE_SIZE) {
      const oldestKey = this.pathCache.keys().next().value;
      this.pathCache.delete(oldestKey);
    }

    this.pathCache.set(key, {
      data: result,
      timestamp: Date.now(),
      ttl: this.CACHE_TTL
    });
  }

  /**
   * Find path within navigation mesh
   */
  findNavigationMeshPath(start: Vector3, end: Vector3, zoneId: ZoneId): PathfindingResult {
    // Get navigation nodes for this zone
    const zoneNodes = this.navigationNodes.filter(node => node.zoneId === zoneId);

    if (zoneNodes.length === 0) {
      // No navigation mesh - direct path
      return {
        path: [start, end],
        totalCost: start.distanceTo(end),
        usesPortals: false,
        portalSequence: [],
        estimatedTime: start.distanceTo(end) / 10, // Assume 10 m/s speed
        riskLevel: ThreatLevel.LOW
      };
    }

    // Find nearest nodes to start and end
    const startNode = this.findNearestNode(start, zoneNodes);
    const endNode = this.findNearestNode(end, zoneNodes);

    // Use A* pathfinding
    const path = this.aStarPathfinding(startNode, endNode, zoneNodes);

    // Convert node path to world positions
    const worldPath = [start, ...path.map(node => node.position), end];

    // Smooth the path
    const smoothedPath = this.smoothPath(worldPath);

    // Calculate total cost
    const totalCost = this.calculatePathCost(smoothedPath);

    return {
      path: smoothedPath,
      totalCost,
      usesPortals: false,
      portalSequence: [],
      estimatedTime: totalCost / 10,
      riskLevel: this.assessPathRisk(smoothedPath, zoneId)
    };
  }

  /**
   * Find nearest navigation node to a position
   */
  private findNearestNode(position: Vector3, nodes: NavigationNode[]): NavigationNode {
    let nearest = nodes[0];
    let minDistance = position.distanceTo(nearest.position);

    for (const node of nodes) {
      const distance = position.distanceTo(node.position);
      if (distance < minDistance) {
        minDistance = distance;
        nearest = node;
      }
    }

    return nearest;
  }

  /**
   * A* pathfinding implementation
   */
  private aStarPathfinding(start: NavigationNode, end: NavigationNode, nodes: NavigationNode[]): NavigationNode[] {
    const openSet = new Set<NavigationNode>([start]);
    const closedSet = new Set<NavigationNode>();
    const gScore = new Map<NavigationNode, number>();
    const fScore = new Map<NavigationNode, number>();
    const cameFrom = new Map<NavigationNode, NavigationNode>();

    gScore.set(start, 0);
    fScore.set(start, this.heuristic(start, end));

    while (openSet.size > 0) {
      // Find node with lowest fScore
      let current = Array.from(openSet).reduce((lowest, node) =>
        (fScore.get(node) || Infinity) < (fScore.get(lowest) || Infinity) ? node : lowest
      );

      if (current === end) {
        // Reconstruct path
        const path: NavigationNode[] = [];
        while (cameFrom.has(current)) {
          path.unshift(current);
          current = cameFrom.get(current)!;
        }
        return path;
      }

      openSet.delete(current);
      closedSet.add(current);

      // Check neighbors
      for (const connectionId of current.connections) {
        const neighbor = nodes[parseInt(connectionId)];
        if (!neighbor || closedSet.has(neighbor)) continue;

        const tentativeGScore = (gScore.get(current) || 0) + this.nodeCost(current, neighbor);

        if (!openSet.has(neighbor)) {
          openSet.add(neighbor);
        } else if (tentativeGScore >= (gScore.get(neighbor) || 0)) {
          continue;
        }

        cameFrom.set(neighbor, current);
        gScore.set(neighbor, tentativeGScore);
        fScore.set(neighbor, tentativeGScore + this.heuristic(neighbor, end));
      }
    }

    return []; // No path found
  }

  /**
   * Heuristic function for A* (Euclidean distance)
   */
  private heuristic(nodeA: NavigationNode, nodeB: NavigationNode): number {
    return nodeA.position.distanceTo(nodeB.position);
  }

  /**
   * Calculate cost between two nodes
   */
  private nodeCost(nodeA: NavigationNode, nodeB: NavigationNode): number {
    let cost = nodeA.position.distanceTo(nodeB.position);

    // Add node type costs
    if (nodeA.nodeType === 'portal' || nodeB.nodeType === 'portal') {
      cost += this.PORTAL_TRANSITION_COST;
    }

    // Check for dynamic obstacles
    for (const obstacle of this.dynamicObstacles) {
      const midpoint = nodeA.position.clone().add(nodeB.position).divideScalar(2);
      if (midpoint.distanceTo(obstacle.position) < obstacle.radius) {
        cost += 50; // High cost for obstacle avoidance
      }
    }

    return cost;
  }

  /**
   * Find cross-zone path using portals
   */
  private findCrossZonePath(
    start: Vector3,
    end: Vector3,
    startZone: ZoneId,
    endZone: ZoneId,
    options?: PathfindingOptions
  ): PathfindingResult {
    // Find portal sequence
    const portalSequence = this.findPortalPath(startZone, endZone, options);

    if (portalSequence.length === 0) {
      // No portal path available - return impossible result
      return {
        path: [],
        totalCost: Infinity,
        usesPortals: false,
        portalSequence: [],
        estimatedTime: Infinity,
        riskLevel: ThreatLevel.CRITICAL
      };
    }

    // Build complete path
    const completePath: Vector3[] = [start];
    let totalCost = 0;
    let currentPosition = start;
    let currentZone = startZone;

    // Path to first portal
    if (portalSequence.length > 0) {
      const firstPortal = portalSequence[0];
      const pathToPortal = this.findNavigationMeshPath(currentPosition, firstPortal.position, currentZone);
      completePath.push(...pathToPortal.path.slice(1)); // Skip duplicate start position
      totalCost += pathToPortal.totalCost;
      currentPosition = firstPortal.position;
      currentZone = firstPortal.targetZone;
    }

    // Path through intermediate portals
    for (let i = 1; i < portalSequence.length; i++) {
      const portal = portalSequence[i];
      const pathToPortal = this.findNavigationMeshPath(currentPosition, portal.position, currentZone);
      completePath.push(...pathToPortal.path.slice(1));
      totalCost += pathToPortal.totalCost;
      totalCost += this.calculatePortalCost(portal, options);
      currentPosition = portal.position;
      currentZone = portal.targetZone;
    }

    // Path from last portal to destination
    const finalPath = this.findNavigationMeshPath(currentPosition, end, currentZone);
    completePath.push(...finalPath.path.slice(1));
    totalCost += finalPath.totalCost;

    // Smooth the complete path
    const smoothedPath = this.smoothPath(completePath);

    return {
      path: smoothedPath,
      totalCost,
      usesPortals: true,
      portalSequence,
      estimatedTime: totalCost / 8, // Slower due to portal transitions
      riskLevel: this.assessPortalPathRisk(portalSequence)
    };
  }

  /**
   * Smooth path for natural movement
   */
  smoothPath(path: Vector3[]): Vector3[] {
    if (path.length <= 2) return path;

    const smoothed: Vector3[] = [path[0]];
    let i = 0;

    while (i < path.length - 1) {
      let nextIndex = i + 1;

      // Try to skip intermediate points if direct line is clear
      for (let j = i + 2; j < path.length; j++) {
        if (this.isLineOfSightClear(path[i], path[j])) {
          nextIndex = j;
        } else {
          break;
        }
      }

      smoothed.push(path[nextIndex]);
      i = nextIndex;
    }

    return smoothed;
  }

  /**
   * Check if line of sight is clear between two points
   */
  private isLineOfSightClear(start: Vector3, end: Vector3): boolean {
    // Check against dynamic obstacles
    for (const obstacle of this.dynamicObstacles) {
      const distance = this.distanceToLineSegment(obstacle.position, start, end);
      if (distance < obstacle.radius) {
        return false;
      }
    }

    return true;
  }

  /**
   * Calculate distance from point to line segment
   */
  private distanceToLineSegment(point: Vector3, lineStart: Vector3, lineEnd: Vector3): number {
    const line = lineEnd.clone().sub(lineStart);
    const lineLength = line.length();

    if (lineLength === 0) {
      return point.distanceTo(lineStart);
    }

    const t = Math.max(0, Math.min(1, point.clone().sub(lineStart).dot(line) / (lineLength * lineLength)));
    const projection = lineStart.clone().add(line.multiplyScalar(t));

    return point.distanceTo(projection);
  }

  /**
   * Calculate total cost of a path
   */
  private calculatePathCost(path: Vector3[]): number {
    let cost = 0;
    for (let i = 1; i < path.length; i++) {
      cost += path[i - 1].distanceTo(path[i]);
    }
    return cost;
  }

  /**
   * Assess risk level of a path
   */
  private assessPathRisk(path: Vector3[], zoneId: ZoneId): ThreatLevel {
    // Simple risk assessment based on path length and zone
    const pathLength = this.calculatePathCost(path);

    if (pathLength > 100) return ThreatLevel.MEDIUM;
    if (pathLength > 200) return ThreatLevel.HIGH;

    return ThreatLevel.LOW;
  }

  /**
   * Assess risk level of portal sequence
   */
  private assessPortalPathRisk(portals: Portal[]): ThreatLevel {
    if (portals.length === 0) return ThreatLevel.LOW;

    const maxThreat = Math.max(...portals.map(p => p.threatLevel));
    return maxThreat as ThreatLevel;
  }

  /**
   * Update dynamic obstacles
   */
  updateDynamicObstacles(obstacles: DynamicObstacle[]): void {
    const now = Date.now();

    // Remove expired obstacles
    this.dynamicObstacles = this.dynamicObstacles.filter(obstacle =>
      !obstacle.temporary || !obstacle.expiryTime || obstacle.expiryTime > now
    );

    // Add new obstacles
    this.dynamicObstacles.push(...obstacles);

    // Clear cache when obstacles change
    this.pathCache.clear();
  }

  /**
   * Update portal cooldown
   */
  updatePortalCooldown(portalId: string, cooldownMs: number): void {
    this.portalCooldowns.set(portalId, Date.now() + cooldownMs);
    this.pathCache.clear(); // Clear cache when portal availability changes
  }

  /**
   * Update portal threat level
   */
  updatePortalThreatLevel(portalId: string, threatLevel: ThreatLevel): void {
    for (const [, portals] of this.portalGraph) {
      const portal = portals.find(p => p.id === portalId);
      if (portal) {
        portal.threatLevel = threatLevel;
        this.pathCache.clear(); // Clear cache when threat levels change
        break;
      }
    }
  }

  /**
   * Add new portal to the graph
   */
  addPortal(portal: Portal): void {
    if (!this.portalGraph.has(portal.sourceZone)) {
      this.portalGraph.set(portal.sourceZone, []);
    }
    this.portalGraph.get(portal.sourceZone)!.push(portal);
    this.pathCache.clear();
  }

  /**
   * Generate flanking routes
   */
  generateFlankingRoutes(
    botPosition: Vector3,
    playerPosition: Vector3,
    zoneId: ZoneId
  ): FlankingRoute[] {
    const routes: FlankingRoute[] = [];

    // Generate left and right flanking positions
    const flankDistance = 40;
    const playerDirection = playerPosition.clone().sub(botPosition).normalize();
    const rightVector = new Vector3().crossVectors(playerDirection, new Vector3(0, 1, 0));

    const leftFlankPos = playerPosition.clone().add(rightVector.clone().multiplyScalar(-flankDistance));
    const rightFlankPos = playerPosition.clone().add(rightVector.clone().multiplyScalar(flankDistance));

    for (const [flankPos, side] of [[leftFlankPos, 'left'], [rightFlankPos, 'right']]) {
      const path = this.findNavigationMeshPath(botPosition, flankPos, zoneId);

      routes.push({
        path: path.path,
        effectiveness: this.calculateFlankingEffectiveness(flankPos, playerPosition, botPosition),
        concealment: this.calculateConcealment(path.path),
        estimatedTime: path.estimatedTime,
        portalRequired: false
      });
    }

    return routes.sort((a, b) => b.effectiveness - a.effectiveness);
  }

  /**
   * Calculate flanking effectiveness
   */
  private calculateFlankingEffectiveness(
    flankPosition: Vector3,
    playerPosition: Vector3,
    botPosition: Vector3
  ): number {
    const flankDistance = flankPosition.distanceTo(playerPosition);
    const originalDistance = botPosition.distanceTo(playerPosition);

    // Effectiveness based on angle and distance
    const angleAdvantage = this.calculateAngleAdvantage(flankPosition, playerPosition, botPosition);
    const distanceFactor = Math.max(0.3, 1 - Math.abs(flankDistance - 30) / 30);

    return (angleAdvantage + distanceFactor) / 2;
  }

  /**
   * Calculate angle advantage for flanking
   */
  private calculateAngleAdvantage(
    flankPos: Vector3,
    playerPos: Vector3,
    originalPos: Vector3
  ): number {
    const originalAngle = Math.atan2(
      originalPos.z - playerPos.z,
      originalPos.x - playerPos.x
    );
    const flankAngle = Math.atan2(
      flankPos.z - playerPos.z,
      flankPos.x - playerPos.x
    );

    const angleDiff = Math.abs(originalAngle - flankAngle);
    return Math.min(1, angleDiff / Math.PI);
  }

  /**
   * Calculate path concealment value
   */
  private calculateConcealment(path: Vector3[]): number {
    // Simple concealment calculation based on path variation
    let concealment = 0.5;

    // More varied paths offer better concealment
    const pathVariation = this.calculatePathVariation(path);
    concealment += pathVariation * 0.3;

    return Math.min(1, concealment);
  }

  /**
   * Calculate path variation for concealment assessment
   */
  private calculatePathVariation(path: Vector3[]): number {
    if (path.length < 3) return 0;

    let totalAngleChange = 0;
    for (let i = 2; i < path.length; i++) {
      const vec1 = path[i - 1].clone().sub(path[i - 2]).normalize();
      const vec2 = path[i].clone().sub(path[i - 1]).normalize();
      const angle = Math.acos(Math.max(-1, Math.min(1, vec1.dot(vec2))));
      totalAngleChange += angle;
    }

    return Math.min(1, totalAngleChange / Math.PI);
  }

  /**
   * Find ambush positions near portals
   */
  findAmbushPositions(zoneId: ZoneId, portals: Portal[]): AmbushPosition[] {
    const ambushPositions: AmbushPosition[] = [];

    for (const portal of portals) {
      if (portal.sourceZone !== zoneId) continue;

      const hidingSpots = this.generateHidingSpots(portal.position);
      const escapeRoutes = this.generateEscapeRoutes(portal.position, zoneId);

      ambushPositions.push({
        portal,
        hidingSpots,
        escapeRoutes,
        effectiveness: this.calculateAmbushEffectiveness(portal),
        setupTime: 3000 + (portal.threatLevel * 1000)
      });
    }

    return ambushPositions.sort((a, b) => b.effectiveness - a.effectiveness);
  }

  /**
   * Generate hiding spots around a portal
   */
  private generateHidingSpots(portalPosition: Vector3): Vector3[] {
    const spots: Vector3[] = [];
    const hideDistance = 8;

    // Generate spots in a circle around the portal
    for (let angle = 0; angle < Math.PI * 2; angle += Math.PI / 1.5) {
      const spot = new Vector3(
        portalPosition.x + Math.cos(angle) * hideDistance,
        portalPosition.y,
        portalPosition.z + Math.sin(angle) * hideDistance
      );
      spots.push(spot);
    }

    return spots;
  }

  /**
   * Generate escape routes from a position
   */
  private generateEscapeRoutes(position: Vector3, zoneId: ZoneId): Vector3[] {
    const routes: Vector3[] = [];
    const escapeDistance = 25;

    // Generate escape positions in opposite directions
    const angles = [0, Math.PI];
    for (const angle of angles) {
      const escapePos = new Vector3(
        position.x + Math.cos(angle) * escapeDistance,
        position.y,
        position.z + Math.sin(angle) * escapeDistance
      );
      routes.push(escapePos);
    }

    return routes;
  }

  /**
   * Calculate ambush effectiveness
   */
  private calculateAmbushEffectiveness(portal: Portal): number {
    let effectiveness = 0.6; // Base effectiveness

    // Lower threat portals are better for ambush
    switch (portal.threatLevel) {
      case ThreatLevel.LOW:
        effectiveness += 0.3;
        break;
      case ThreatLevel.MEDIUM:
        effectiveness += 0.1;
        break;
      case ThreatLevel.HIGH:
        effectiveness -= 0.2;
        break;
      case ThreatLevel.CRITICAL:
        effectiveness -= 0.4;
        break;
    }

    return Math.max(0, Math.min(1, effectiveness));
  }

  /**
   * Calculate retreat paths with multiple exit options
   */
  calculateRetreatPaths(
    currentPosition: Vector3,
    zoneId: ZoneId,
    options: RetreatOptions
  ): RetreatPaths {
    const maxDistance = options.maxDistance || 100;
    const retreatPositions = this.generateRetreatPositions(currentPosition, maxDistance);

    // Find paths to retreat positions
    const paths: Vector3[][] = [];
    for (const retreatPos of retreatPositions) {
      const path = this.findNavigationMeshPath(currentPosition, retreatPos, zoneId);
      if (path.path.length > 0) {
        paths.push(path.path);
      }
    }

    // Sort by safety and distance
    paths.sort((a, b) => {
      const costA = this.calculatePathCost(a);
      const costB = this.calculatePathCost(b);
      return costA - costB;
    });

    const primaryPath = paths[0] || [];
    const alternativePaths = paths.slice(1, options.minExitOptions);
    const coverPoints = options.preferCover ? this.findCoverPoints(primaryPath) : [];

    return {
      primaryPath,
      alternativePaths,
      coverPoints,
      estimatedTime: this.calculatePathCost(primaryPath) / 12 // Faster retreat speed
    };
  }

  /**
   * Generate potential retreat positions
   */
  private generateRetreatPositions(center: Vector3, maxDistance: number): Vector3[] {
    const positions: Vector3[] = [];
    const angleStep = Math.PI / 3; // 60 degree steps

    for (let angle = 0; angle < Math.PI * 2; angle += angleStep) {
      for (let distance = 20; distance <= maxDistance; distance += 20) {
        const pos = new Vector3(
          center.x + Math.cos(angle) * distance,
          center.y,
          center.z + Math.sin(angle) * distance
        );
        positions.push(pos);
      }
    }

    return positions;
  }

  /**
   * Find cover points along a path
   */
  private findCoverPoints(path: Vector3[]): Vector3[] {
    const coverPoints: Vector3[] = [];
    const coverInterval = 15; // Every 15 meters

    for (let i = 0; i < path.length - 1; i++) {
      const segment = path[i + 1].clone().sub(path[i]);
      const segmentLength = segment.length();

      if (segmentLength > coverInterval) {
        const coverPos = path[i].clone().add(segment.normalize().multiplyScalar(coverInterval));
        coverPoints.push(coverPos);
      }
    }

    return coverPoints;
  }
}