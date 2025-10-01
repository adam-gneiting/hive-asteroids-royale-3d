import { Vector3 } from 'three';
import {
  ZoneId,
  Portal,
  PortalSafety,
  ThreatLevel,
  BotState,
  BotRole,
  FlankingPosition,
  FormationCoherence,
  FormationAdjustment,
  PortalCoordination,
  ZoneConnectivity,
  ThreatInfo,
  AmbushOpportunity,
  MovementPrediction,
  PathfindingResult,
  PortalTransitionCost,
  SpatialBounds,
  SpatialQuery,
  CacheKey,
  CachedResult,
  PortalUsageHistory
} from '../../types/AITypes';

interface SpatialIndex {
  bounds: SpatialBounds;
  items: Array<{ position: Vector3; data: any }>;
  subdivisions?: SpatialIndex[];
}

interface FormationMember {
  position: Vector3;
  role: BotRole;
}

export class SpatialReasoningEngine {
  private spatialIndex: SpatialIndex | null = null;
  private portalGraph: Map<ZoneId, Portal[]> = new Map();
  private pathfindingCache: Map<CacheKey, CachedResult<PathfindingResult>> = new Map();
  private threatCache: Map<CacheKey, CachedResult<number>> = new Map();
  private readonly CACHE_TTL = 30000; // 30 seconds
  private readonly MAX_CACHE_SIZE = 1000;

  /**
   * Calculate 3D distance between two points
   */
  calculateDistance(point1: Vector3, point2: Vector3): number {
    return point1.distanceTo(point2);
  }

  /**
   * Find optimal cover position considering threats
   */
  findOptimalCover(
    currentPosition: Vector3,
    threats: Vector3[],
    coverOptions: Vector3[]
  ): Vector3 {
    let bestCover = coverOptions[0];
    let bestScore = -Infinity;

    for (const cover of coverOptions) {
      let score = 0;

      // Distance penalty (closer is better, but not too close)
      const distance = this.calculateDistance(currentPosition, cover);
      score -= distance * 0.1;

      // Cover effectiveness against each threat
      for (const threat of threats) {
        const threatDistance = this.calculateDistance(cover, threat);
        const coverAngle = this.calculateCoverAngle(cover, currentPosition, threat);

        // Better cover provides more protection
        score += (threatDistance / 10) + (coverAngle / Math.PI) * 20;
      }

      if (score > bestScore) {
        bestScore = score;
        bestCover = cover;
      }
    }

    return bestCover;
  }

  /**
   * Calculate angle of cover effectiveness
   */
  private calculateCoverAngle(cover: Vector3, unit: Vector3, threat: Vector3): number {
    const coverToUnit = unit.clone().sub(cover).normalize();
    const coverToThreat = threat.clone().sub(cover).normalize();
    return Math.acos(Math.max(-1, Math.min(1, coverToUnit.dot(coverToThreat))));
  }

  /**
   * Update portal graph for navigation
   */
  updatePortalGraph(portals: Portal[]): void {
    this.portalGraph.clear();

    for (const portal of portals) {
      if (!this.portalGraph.has(portal.sourceZone)) {
        this.portalGraph.set(portal.sourceZone, []);
      }
      this.portalGraph.get(portal.sourceZone)!.push(portal);
    }
  }

  /**
   * Analyze zone connectivity through portal network
   */
  analyzeZoneConnectivity(startZone: ZoneId): ZoneConnectivity {
    const directConnections: ZoneId[] = [];
    const reachableZones = new Set<ZoneId>();
    const pathLengths = new Map<ZoneId, number>();
    const bottleneckPortals: string[] = [];

    // Direct connections
    const portalsFromZone = this.portalGraph.get(startZone) || [];
    for (const portal of portalsFromZone) {
      directConnections.push(portal.targetZone);
      reachableZones.add(portal.targetZone);
      pathLengths.set(portal.targetZone, 1);
    }

    // Multi-hop connections using BFS
    const queue: Array<{ zone: ZoneId; distance: number }> = [];
    const visited = new Set<ZoneId>([startZone]);

    for (const zone of directConnections) {
      queue.push({ zone, distance: 1 });
    }

    while (queue.length > 0) {
      const { zone, distance } = queue.shift()!;

      if (visited.has(zone)) continue;
      visited.add(zone);

      const connections = this.portalGraph.get(zone) || [];
      for (const portal of connections) {
        if (!visited.has(portal.targetZone) && distance < 5) { // Limit depth
          reachableZones.add(portal.targetZone);
          if (!pathLengths.has(portal.targetZone)) {
            pathLengths.set(portal.targetZone, distance + 1);
          }
          queue.push({ zone: portal.targetZone, distance: distance + 1 });
        }
      }
    }

    // Identify bottleneck portals (single route to zone)
    for (const [zone, length] of pathLengths.entries()) {
      const routesToZone = this.countRoutesToZone(startZone, zone);
      if (routesToZone === 1) {
        const portal = this.findPortalToZone(startZone, zone);
        if (portal) bottleneckPortals.push(portal.id);
      }
    }

    return {
      directConnections,
      reachableZones: Array.from(reachableZones),
      pathLengths,
      bottleneckPortals
    };
  }

  /**
   * Count alternative routes to a zone
   */
  private countRoutesToZone(start: ZoneId, target: ZoneId): number {
    // Simplified route counting - in real implementation would use graph algorithms
    const directPortals = this.portalGraph.get(start) || [];
    const directRoute = directPortals.some(p => p.targetZone === target) ? 1 : 0;

    // For simplicity, return 1 if direct route exists, 0 otherwise
    return directRoute;
  }

  /**
   * Find portal that leads to target zone
   */
  private findPortalToZone(start: ZoneId, target: ZoneId): Portal | null {
    const portals = this.portalGraph.get(start) || [];
    return portals.find(p => p.targetZone === target) || null;
  }

  /**
   * Evaluate portal safety based on activity
   */
  evaluatePortalSafety(portal: Portal, recentActivity: PortalUsageHistory): PortalSafety {
    let threatLevel = ThreatLevel.LOW;
    let recommendedDelay = 0;
    const riskFactors: string[] = [];
    const alternativePortals: string[] = [];

    // High player activity increases threat
    if (recentActivity.playerTransitions > 2) {
      threatLevel = Math.max(threatLevel, ThreatLevel.MEDIUM);
      riskFactors.push('High player activity');
      recommendedDelay += 3000; // 3 second delay
    }

    // Recent combat events
    if (recentActivity.combatEvents > 0) {
      threatLevel = Math.max(threatLevel, ThreatLevel.HIGH);
      riskFactors.push('Recent combat activity');
      recommendedDelay += 5000; // 5 second delay
    }

    // Very recent activity
    const timeSinceActivity = Date.now() - recentActivity.lastActivity;
    if (timeSinceActivity < 10000) { // 10 seconds
      threatLevel = Math.max(threatLevel, ThreatLevel.MEDIUM);
      riskFactors.push('Very recent activity');
      recommendedDelay += 2000;
    }

    // Portal's inherent threat level
    threatLevel = Math.max(threatLevel, portal.threatLevel);

    return {
      threatLevel,
      recommendedDelay,
      alternativePortals,
      riskFactors
    };
  }

  /**
   * Generate threat map for a zone
   */
  generateThreatMap(
    zoneId: ZoneId,
    playerPosition: Vector3,
    threats: ThreatInfo[]
  ): Map<string, number> {
    const threatMap = new Map<string, number>();
    const gridSize = 5; // 5x5 meter grid cells
    const zoneSize = 100; // Assume 100x100 meter zones

    for (let x = 0; x < zoneSize; x += gridSize) {
      for (let z = 0; z < zoneSize; z += gridSize) {
        const cellPosition = new Vector3(x, 0, z);
        let threatValue = 0;

        // Player threat
        const playerDistance = this.calculateDistance(cellPosition, playerPosition);
        threatValue += Math.max(0, 1 - (playerDistance / 50)) * 0.8;

        // Other threats
        for (const threat of threats) {
          const threatDistance = this.calculateDistance(cellPosition, threat.position);
          threatValue += Math.max(0, 1 - (threatDistance / 30)) * threat.strength;
        }

        const key = `${x},${cellPosition.y},${z}`;
        threatMap.set(key, Math.min(1, threatValue));
      }
    }

    return threatMap;
  }

  /**
   * Predict player movement patterns
   */
  predictPlayerMovement(
    movementHistory: Vector3[],
    availablePortals: Portal[],
    timeHorizon: number
  ): MovementPrediction {
    if (movementHistory.length < 2) {
      return {
        predictedPosition: movementHistory[movementHistory.length - 1] || new Vector3(),
        confidence: 0,
        likelyPortalTargets: [],
        timeToReach: 0
      };
    }

    // Calculate movement vector from recent history
    const recent = movementHistory.slice(-3);
    const velocity = this.calculateAverageVelocity(recent);
    const currentPosition = movementHistory[movementHistory.length - 1];

    // Predict position based on velocity
    const predictedPosition = currentPosition.clone().add(velocity.clone().multiplyScalar(timeHorizon));

    // Analyze confidence based on movement consistency
    const confidence = this.calculateMovementConsistency(recent);

    // Find likely portal targets
    const likelyPortalTargets = availablePortals.filter(portal => {
      const distanceToPortal = this.calculateDistance(predictedPosition, portal.position);
      return distanceToPortal < 25; // Within 25 meters
    });

    return {
      predictedPosition,
      confidence,
      likelyPortalTargets,
      timeToReach: timeHorizon
    };
  }

  /**
   * Calculate average velocity from position history
   */
  private calculateAverageVelocity(positions: Vector3[]): Vector3 {
    if (positions.length < 2) return new Vector3();

    const velocities: Vector3[] = [];
    for (let i = 1; i < positions.length; i++) {
      const velocity = positions[i].clone().sub(positions[i - 1]);
      velocities.push(velocity);
    }

    const avgVelocity = new Vector3();
    for (const vel of velocities) {
      avgVelocity.add(vel);
    }
    avgVelocity.divideScalar(velocities.length);

    return avgVelocity;
  }

  /**
   * Calculate movement consistency for confidence
   */
  private calculateMovementConsistency(positions: Vector3[]): number {
    if (positions.length < 3) return 0.5;

    const velocities = [];
    for (let i = 1; i < positions.length; i++) {
      velocities.push(positions[i].clone().sub(positions[i - 1]));
    }

    // Calculate variance in velocities
    const avgVelocity = this.calculateAverageVelocity(positions);
    let variance = 0;
    for (const vel of velocities) {
      const diff = vel.clone().sub(avgVelocity);
      variance += diff.lengthSq();
    }
    variance /= velocities.length;

    // Convert variance to confidence (0-1)
    return Math.max(0, Math.min(1, 1 - variance / 100));
  }

  /**
   * Calculate optimal flanking positions
   */
  calculateFlankingPositions(
    playerPosition: Vector3,
    allyPositions: Vector3[],
    availablePortals: Portal[]
  ): FlankingPosition[] {
    const flankingPositions: FlankingPosition[] = [];

    // Direct flanking positions (left/right)
    const flankDistance = 30;
    const angles = [-Math.PI / 2, Math.PI / 2]; // Left and right

    for (const angle of angles) {
      const flankPos = new Vector3(
        playerPosition.x + Math.cos(angle) * flankDistance,
        playerPosition.y,
        playerPosition.z + Math.sin(angle) * flankDistance
      );

      flankingPositions.push({
        position: flankPos,
        effectiveness: this.calculateFlankingEffectiveness(flankPos, playerPosition, allyPositions),
        portalRequired: false,
        riskLevel: ThreatLevel.MEDIUM,
        estimatedTime: flankDistance / 10 // Assume 10 m/s movement
      });
    }

    // Portal-based flanking
    for (const portal of availablePortals) {
      const effectiveness = this.calculatePortalFlankingEffectiveness(
        portal,
        playerPosition,
        allyPositions
      );

      if (effectiveness > 0.3) { // Only consider viable flanking positions
        flankingPositions.push({
          position: portal.position,
          effectiveness,
          portalRequired: true,
          portal,
          riskLevel: portal.threatLevel,
          estimatedTime: this.calculateDistance(portal.position, playerPosition) / 8
        });
      }
    }

    return flankingPositions.sort((a, b) => b.effectiveness - a.effectiveness);
  }

  /**
   * Calculate flanking effectiveness
   */
  private calculateFlankingEffectiveness(
    flankPosition: Vector3,
    playerPosition: Vector3,
    allyPositions: Vector3[]
  ): number {
    let effectiveness = 0.5; // Base effectiveness

    // Angle advantage
    const angleToPlayer = Math.atan2(
      playerPosition.z - flankPosition.z,
      playerPosition.x - flankPosition.x
    );

    // Check if this creates a good crossfire with allies
    for (const allyPos of allyPositions) {
      const allyAngle = Math.atan2(
        playerPosition.z - allyPos.z,
        playerPosition.x - allyPos.x
      );

      const angleDiff = Math.abs(angleToPlayer - allyAngle);
      if (angleDiff > Math.PI / 4 && angleDiff < 3 * Math.PI / 4) {
        effectiveness += 0.3; // Good crossfire angle
      }
    }

    // Distance factor (not too close, not too far)
    const distance = this.calculateDistance(flankPosition, playerPosition);
    const optimalDistance = 25;
    const distanceFactor = 1 - Math.abs(distance - optimalDistance) / optimalDistance;
    effectiveness *= Math.max(0.3, distanceFactor);

    return Math.min(1, effectiveness);
  }

  /**
   * Calculate portal-based flanking effectiveness
   */
  private calculatePortalFlankingEffectiveness(
    portal: Portal,
    playerPosition: Vector3,
    allyPositions: Vector3[]
  ): number {
    // Base effectiveness depends on portal position relative to player
    const distance = this.calculateDistance(portal.position, playerPosition);
    let effectiveness = Math.max(0, 1 - distance / 100); // Closer is better

    // Portal advantage: surprise factor
    effectiveness += 0.4;

    // Safety consideration
    switch (portal.threatLevel) {
      case ThreatLevel.LOW:
        effectiveness += 0.2;
        break;
      case ThreatLevel.HIGH:
        effectiveness -= 0.3;
        break;
      case ThreatLevel.CRITICAL:
        effectiveness -= 0.6;
        break;
    }

    return Math.max(0, Math.min(1, effectiveness));
  }

  /**
   * Analyze formation coherence
   */
  analyzeFormationCoherence(
    formationCenter: Vector3,
    members: FormationMember[],
    availablePortals: Portal[]
  ): FormationCoherence {
    // Calculate average distance from center
    let totalDistance = 0;
    for (const member of members) {
      totalDistance += this.calculateDistance(member.position, formationCenter);
    }
    const averageDistance = totalDistance / members.length;

    // Cohesion score (0-1, higher is better)
    const idealDistance = 15; // Ideal formation spread
    const cohesionScore = Math.max(0, 1 - Math.abs(averageDistance - idealDistance) / idealDistance);

    // Generate recommendations
    const recommendedAdjustments: FormationAdjustment[] = [];
    for (let i = 0; i < members.length; i++) {
      const member = members[i];
      const distanceFromCenter = this.calculateDistance(member.position, formationCenter);

      if (distanceFromCenter > idealDistance * 1.5) {
        const direction = formationCenter.clone().sub(member.position).normalize();
        const recommendedPos = formationCenter.clone().add(
          direction.multiplyScalar(-idealDistance)
        );

        recommendedAdjustments.push({
          botId: `bot-${i}`, // In real implementation, would use actual bot ID
          currentPosition: member.position,
          recommendedPosition: recommendedPos,
          reason: 'Too far from formation center',
          priority: 2
        });
      }
    }

    // Portal coordination opportunities
    const portalCoordination: PortalCoordination[] = [];
    const nearbyPortals = availablePortals.filter(portal =>
      this.calculateDistance(portal.position, formationCenter) < 50
    );

    for (const portal of nearbyPortals) {
      portalCoordination.push({
        portalId: portal.id,
        coordinatedBots: members.map((_, i) => `bot-${i}`),
        timing: 2000, // 2 second coordination window
        purpose: 'advance'
      });
    }

    return {
      cohesionScore,
      averageDistance,
      recommendedAdjustments,
      portalCoordination
    };
  }

  /**
   * Build spatial index for fast spatial queries
   */
  buildSpatialIndex(points: Vector3[]): void {
    // Simple grid-based spatial index
    const bounds = this.calculateBounds(points);
    this.spatialIndex = {
      bounds,
      items: points.map(pos => ({ position: pos, data: null }))
    };
  }

  /**
   * Calculate bounding box for points
   */
  private calculateBounds(points: Vector3[]): SpatialBounds {
    if (points.length === 0) {
      return { min: new Vector3(), max: new Vector3() };
    }

    const min = points[0].clone();
    const max = points[0].clone();

    for (const point of points) {
      min.min(point);
      max.max(point);
    }

    return { min, max };
  }

  /**
   * Query nearby points using spatial index
   */
  queryNearbyPoints(center: Vector3, radius: number): Vector3[] {
    if (!this.spatialIndex) return [];

    return this.spatialIndex.items
      .filter(item => this.calculateDistance(item.position, center) <= radius)
      .map(item => item.position);
  }

  /**
   * Find path with caching
   */
  findPath(start: Vector3, end: Vector3, zoneId: ZoneId): PathfindingResult {
    const cacheKey = `${start.x},${start.y},${start.z}-${end.x},${end.y},${end.z}-${zoneId}`;

    // Check cache first
    const cached = this.pathfindingCache.get(cacheKey);
    if (cached && Date.now() - cached.timestamp < this.CACHE_TTL) {
      return cached.data;
    }

    // Compute new path
    const result = this.computePathfinding(start, end, zoneId);

    // Cache result
    this.cacheResult(this.pathfindingCache, cacheKey, result);

    return result;
  }

  /**
   * Compute pathfinding result
   */
  private computePathfinding(start: Vector3, end: Vector3, zoneId: ZoneId): PathfindingResult {
    // Simplified pathfinding - in real implementation would use A* or similar
    const path = [start, end];
    const totalCost = this.calculateDistance(start, end);

    return {
      path,
      totalCost,
      usesPortals: false,
      portalSequence: [],
      estimatedTime: totalCost / 10, // Assume 10 m/s movement speed
      riskLevel: ThreatLevel.LOW
    };
  }

  /**
   * Cache result with TTL
   */
  private cacheResult<T>(cache: Map<CacheKey, CachedResult<T>>, key: CacheKey, data: T): void {
    // Prevent cache from growing too large
    if (cache.size >= this.MAX_CACHE_SIZE) {
      const oldestKey = cache.keys().next().value;
      cache.delete(oldestKey);
    }

    cache.set(key, {
      data,
      timestamp: Date.now(),
      ttl: this.CACHE_TTL
    });
  }

  /**
   * Calculate portal transition cost
   */
  calculatePortalTransitionCost(
    botPosition: Vector3,
    portal: Portal,
    botState: BotState
  ): PortalTransitionCost {
    const distance = this.calculateDistance(botPosition, portal.position);

    // Safety cost based on portal threat level
    let safety = 1;
    switch (portal.threatLevel) {
      case ThreatLevel.LOW:
        safety = 0.2;
        break;
      case ThreatLevel.MEDIUM:
        safety = 0.5;
        break;
      case ThreatLevel.HIGH:
        safety = 0.8;
        break;
      case ThreatLevel.CRITICAL:
        safety = 1.0;
        break;
    }

    // Tactical cost based on current situation
    const tactical = botState.combatState === 'engaging' ? 0.7 : 0.3;

    const total = distance * 0.1 + safety * 50 + tactical * 30;

    return {
      distance,
      safety,
      tactical,
      total,
      factors: ['distance', 'threat_level', 'combat_state']
    };
  }

  /**
   * Identify ambush opportunities near portals
   */
  identifyAmbushOpportunities(
    portals: Portal[],
    predictedPlayerPosition: Vector3
  ): AmbushOpportunity[] {
    const opportunities: AmbushOpportunity[] = [];

    for (const portal of portals) {
      const distanceToPlayer = this.calculateDistance(portal.position, predictedPlayerPosition);

      if (distanceToPlayer < 100) { // Only consider nearby portals
        const effectiveness = this.calculateAmbushEffectiveness(portal, predictedPlayerPosition);

        opportunities.push({
          portalId: portal.id,
          ambushPosition: this.calculateOptimalAmbushPosition(portal),
          effectiveness,
          requiredBots: Math.ceil(effectiveness * 3), // More effective = more bots needed
          setupTime: 5000 + (portal.threatLevel * 1000), // Higher threat = longer setup
          escapeRoutes: this.findEscapeRoutes(portal)
        });
      }
    }

    return opportunities.sort((a, b) => b.effectiveness - a.effectiveness);
  }

  /**
   * Calculate ambush effectiveness for a portal
   */
  private calculateAmbushEffectiveness(portal: Portal, playerPosition: Vector3): number {
    let effectiveness = 0.5;

    // Distance factor
    const distance = this.calculateDistance(portal.position, playerPosition);
    effectiveness += Math.max(0, 1 - distance / 50) * 0.3;

    // Portal safety (safer portals = better ambush potential)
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
    }

    return Math.max(0, Math.min(1, effectiveness));
  }

  /**
   * Calculate optimal ambush position near portal
   */
  private calculateOptimalAmbushPosition(portal: Portal): Vector3 {
    // Position slightly offset from portal for surprise
    const offset = new Vector3(5, 0, 5);
    return portal.position.clone().add(offset);
  }

  /**
   * Find escape routes from ambush position
   */
  private findEscapeRoutes(portal: Portal): Vector3[] {
    // Simple escape route calculation
    const routes: Vector3[] = [];
    const basePos = portal.position;

    // Generate escape positions in different directions
    const escapeDistance = 20;
    const angles = [0, Math.PI / 2, Math.PI, 3 * Math.PI / 2];

    for (const angle of angles) {
      const escapePos = new Vector3(
        basePos.x + Math.cos(angle) * escapeDistance,
        basePos.y,
        basePos.z + Math.sin(angle) * escapeDistance
      );
      routes.push(escapePos);
    }

    return routes;
  }
}