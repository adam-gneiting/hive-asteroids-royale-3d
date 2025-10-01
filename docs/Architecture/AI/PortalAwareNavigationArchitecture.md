# Portal-Aware Navigation Architecture

## Overview

The Portal-Aware Navigation system enables AI bots to understand and utilize the 3D portal network for intelligent movement, tactical positioning, and strategic planning across multiple zones in the game environment.

## Spatial Understanding Architecture

### Zone Graph System
```
┌─────────────────────────────────────────────────────────────┐
│                    Zone Graph Network                      │
├─────────────────────────────────────────────────────────────┤
│  Zone A  ◄──Portal 1──► Zone B  ◄──Portal 2──► Zone C     │
│    │                       │                       │       │
│    └─────Portal 3──────────┼─────Portal 4──────────┘       │
│                            │                               │
│                         Zone D                             │
└─────────────────────────────────────────────────────────────┘
```

### Core Navigation Components

#### 1. Portal Graph Manager
```typescript
class PortalGraphManager {
  private zoneGraph: Map<ZoneId, ZoneNode>;
  private portalNetwork: Map<PortalId, PortalConnection>;
  private pathfindingCache: Map<string, PortalPath>;

  interface ZoneNode {
    id: ZoneId;
    boundingBox: BoundingBox;
    navigationMesh: NavigationMesh;
    connectedPortals: PortalId[];
    strategicValue: number;
    threatLevel: ThreatLevel;
  }

  interface PortalConnection {
    id: PortalId;
    sourceZone: ZoneId;
    targetZone: ZoneId;
    position: Vector3;
    direction: Vector3;
    size: PortalSize;
    transitTime: number;
    isActive: boolean;
    congestion: number; // 0-1, for traffic management
  }

  // Multi-zone pathfinding
  public findPortalPath(start: ZoneId, target: ZoneId): PortalPath {
    return this.dijkstraSearch(start, target, this.calculatePortalCost);
  }

  private calculatePortalCost(portal: PortalConnection, context: NavigationContext): number {
    let cost = portal.transitTime;

    // Add congestion penalty
    cost += portal.congestion * 2.0;

    // Add threat penalty
    const threatCost = this.getThreatCost(portal, context);
    cost += threatCost;

    // Add strategic value bonus
    const strategicBonus = this.getStrategicValue(portal, context);
    cost -= strategicBonus;

    return Math.max(cost, 0.1); // Minimum cost
  }
}
```

#### 2. 3D Spatial Awareness System
```typescript
class SpatialAwarenessSystem {
  private spatialGrid: SpatialHashGrid;
  private visibilityGraph: VisibilityGraph;
  private coverAnalysis: CoverAnalysisSystem;

  interface SpatialContext {
    currentZone: ZoneId;
    localThreats: Threat[];
    coverPoints: CoverPoint[];
    chokepPoints: ChokePoint[];
    portalProximity: Map<PortalId, number>;
    allyPositions: Vector3[];
    playerLastSeen: PlayerSighting;
  }

  public updateSpatialAwareness(bot: BotState): SpatialContext {
    const context: SpatialContext = {
      currentZone: bot.currentZone,
      localThreats: this.scanForThreats(bot.position, bot.currentZone),
      coverPoints: this.identifyCoverPoints(bot.position),
      chokepPoints: this.identifyChokePoints(bot.currentZone),
      portalProximity: this.calculatePortalDistances(bot.position),
      allyPositions: this.getAllyPositions(bot.currentZone),
      playerLastSeen: this.getPlayerSighting(bot.currentZone)
    };

    return context;
  }

  // Advanced spatial analysis
  public analyzeFlankingOpportunities(
    target: Vector3,
    targetZone: ZoneId
  ): FlankingOpportunity[] {
    const opportunities: FlankingOpportunity[] = [];

    // Check portal-based flanking
    const adjacentZones = this.getAdjacentZones(targetZone);

    for (const zone of adjacentZones) {
      const portals = this.getPortalsBetween(zone, targetZone);

      for (const portal of portals) {
        const flankingPosition = this.calculateFlankingPosition(
          target,
          portal.position
        );

        if (this.isPositionViable(flankingPosition, zone)) {
          opportunities.push({
            approachZone: zone,
            portal: portal,
            position: flankingPosition,
            estimatedTime: this.calculateApproachTime(flankingPosition),
            successProbability: this.calculateSuccessProbability(
              flankingPosition,
              target
            )
          });
        }
      }
    }

    return opportunities.sort((a, b) =>
      b.successProbability - a.successProbability
    );
  }
}
```

#### 3. Portal-Aware Pathfinding
```typescript
class PortalAwarePathfinder {
  private localPathfinder: AStarPathfinder;
  private portalGraphManager: PortalGraphManager;
  private spatialAwareness: SpatialAwarenessSystem;

  interface PathfindingRequest {
    start: Vector3;
    startZone: ZoneId;
    target: Vector3;
    targetZone: ZoneId;
    urgency: PathUrgency;
    avoidancePreferences: AvoidancePreferences;
    maxPortalHops: number;
  }

  interface PathfindingResult {
    success: boolean;
    path: NavigationPath;
    portalSequence: PortalTransition[];
    estimatedTime: number;
    riskLevel: RiskLevel;
    alternativePaths: NavigationPath[];
  }

  public findPath(request: PathfindingRequest): PathfindingResult {
    // Same zone - use local pathfinding
    if (request.startZone === request.targetZone) {
      return this.findLocalPath(request.start, request.target, request.startZone);
    }

    // Multi-zone - find portal sequence
    const portalPath = this.portalGraphManager.findPortalPath(
      request.startZone,
      request.targetZone
    );

    if (!portalPath.success) {
      return { success: false, path: null, portalSequence: [], estimatedTime: 0, riskLevel: RiskLevel.UNKNOWN, alternativePaths: [] };
    }

    // Build composite path
    return this.buildCompositeNavigationPath(request, portalPath);
  }

  private buildCompositeNavigationPath(
    request: PathfindingRequest,
    portalPath: PortalPath
  ): PathfindingResult {
    const navigationSegments: PathSegment[] = [];
    let currentPosition = request.start;
    let currentZone = request.startZone;
    let totalTime = 0;
    let maxRisk = RiskLevel.LOW;

    // Navigate through each portal
    for (const portalTransition of portalPath.transitions) {
      // Path to portal
      const portalApproachPath = this.findLocalPath(
        currentPosition,
        portalTransition.portal.position,
        currentZone
      );

      if (!portalApproachPath.success) {
        return { success: false, path: null, portalSequence: [], estimatedTime: 0, riskLevel: RiskLevel.UNKNOWN, alternativePaths: [] };
      }

      navigationSegments.push({
        type: PathSegmentType.LOCAL_NAVIGATION,
        path: portalApproachPath.path,
        zone: currentZone,
        estimatedTime: portalApproachPath.estimatedTime,
        riskLevel: portalApproachPath.riskLevel
      });

      // Portal transition
      navigationSegments.push({
        type: PathSegmentType.PORTAL_TRANSITION,
        portal: portalTransition.portal,
        sourceZone: currentZone,
        targetZone: portalTransition.targetZone,
        estimatedTime: portalTransition.portal.transitTime,
        riskLevel: this.assessPortalRisk(portalTransition.portal)
      });

      totalTime += portalApproachPath.estimatedTime + portalTransition.portal.transitTime;
      maxRisk = Math.max(maxRisk, portalApproachPath.riskLevel);

      currentPosition = portalTransition.portal.position; // Approximate exit position
      currentZone = portalTransition.targetZone;
    }

    // Final path to target
    const finalPath = this.findLocalPath(
      currentPosition,
      request.target,
      request.targetZone
    );

    if (finalPath.success) {
      navigationSegments.push({
        type: PathSegmentType.LOCAL_NAVIGATION,
        path: finalPath.path,
        zone: request.targetZone,
        estimatedTime: finalPath.estimatedTime,
        riskLevel: finalPath.riskLevel
      });

      totalTime += finalPath.estimatedTime;
      maxRisk = Math.max(maxRisk, finalPath.riskLevel);
    }

    return {
      success: true,
      path: new CompositeNavigationPath(navigationSegments),
      portalSequence: portalPath.transitions,
      estimatedTime: totalTime,
      riskLevel: maxRisk,
      alternativePaths: this.findAlternativePaths(request, 3)
    };
  }
}
```

## Movement Prediction System

### Portal Transition Prediction
```typescript
class PortalTransitionPredictor {
  private playerMovementHistory: MovementHistory[];
  private portalUsagePatterns: Map<PortalId, UsagePattern>;

  interface MovementPrediction {
    mostLikelyPortal: PortalId;
    probability: number;
    estimatedArrivalTime: number;
    alternativePortals: PortalPrediction[];
  }

  public predictPlayerMovement(
    playerPosition: Vector3,
    playerVelocity: Vector3,
    playerZone: ZoneId
  ): MovementPrediction {
    const nearbyPortals = this.getNearbyPortals(playerPosition, playerZone);
    const predictions: PortalPrediction[] = [];

    for (const portal of nearbyPortals) {
      const prediction = this.calculatePortalProbability(
        playerPosition,
        playerVelocity,
        portal
      );

      predictions.push(prediction);
    }

    predictions.sort((a, b) => b.probability - a.probability);

    return {
      mostLikelyPortal: predictions[0]?.portal.id,
      probability: predictions[0]?.probability || 0,
      estimatedArrivalTime: predictions[0]?.estimatedArrivalTime || 0,
      alternativePortals: predictions.slice(1, 4)
    };
  }

  private calculatePortalProbability(
    position: Vector3,
    velocity: Vector3,
    portal: PortalConnection
  ): PortalPrediction {
    const distance = Vector3.distance(position, portal.position);
    const heading = Vector3.normalize(velocity);
    const portalDirection = Vector3.normalize(
      Vector3.subtract(portal.position, position)
    );

    // Movement alignment with portal direction
    const alignment = Vector3.dot(heading, portalDirection);

    // Historical usage weight
    const usagePattern = this.portalUsagePatterns.get(portal.id);
    const historicalWeight = usagePattern ? usagePattern.frequency : 0.5;

    // Distance penalty (closer portals more likely)
    const distancePenalty = Math.exp(-distance / 50); // 50 unit falloff

    // Calculate composite probability
    const probability = (
      alignment * 0.4 +           // 40% movement direction
      historicalWeight * 0.3 +     // 30% historical usage
      distancePenalty * 0.3        // 30% proximity
    );

    const estimatedArrivalTime = distance / Vector3.magnitude(velocity);

    return {
      portal: portal,
      probability: Math.max(0, Math.min(1, probability)),
      estimatedArrivalTime: estimatedArrivalTime
    };
  }
}
```

## Tactical Navigation Integration

### Cover-to-Cover Portal Movement
```typescript
class TacticalPortalNavigation {
  public planTacticalMovement(
    bot: BotState,
    objective: TacticalObjective
  ): TacticalMovementPlan {
    const spatialContext = this.spatialAwareness.updateSpatialAwareness(bot);

    // Identify tactical positions across zones
    const tacticalPositions = this.identifyTacticalPositions(
      objective,
      spatialContext
    );

    // Plan multi-zone movement with cover
    return this.createCoverToPortalMovementPlan(bot, tacticalPositions);
  }

  private identifyTacticalPositions(
    objective: TacticalObjective,
    context: SpatialContext
  ): TacticalPosition[] {
    const positions: TacticalPosition[] = [];

    // Current zone positions
    const localPositions = this.findTacticalPositionsInZone(
      context.currentZone,
      objective
    );
    positions.push(...localPositions);

    // Adjacent zone positions (through portals)
    const adjacentZones = this.getAdjacentZones(context.currentZone);

    for (const zone of adjacentZones) {
      const remotePositions = this.findTacticalPositionsInZone(zone, objective);

      // Add portal transit information
      for (const position of remotePositions) {
        const portal = this.findBestPortalToZone(context.currentZone, zone);
        position.portalTransit = {
          portal: portal,
          transitTime: portal.transitTime,
          exposureRisk: this.calculatePortalExposureRisk(portal)
        };
      }

      positions.push(...remotePositions);
    }

    return positions;
  }

  private createCoverToPortalMovementPlan(
    bot: BotState,
    positions: TacticalPosition[]
  ): TacticalMovementPlan {
    // Score positions based on tactical value and accessibility
    const scoredPositions = positions.map(pos => ({
      position: pos,
      score: this.scoreTacticalPosition(pos, bot)
    })).sort((a, b) => b.score - a.score);

    const plan: TacticalMovementPlan = {
      primaryRoute: this.createRoute(bot, scoredPositions[0].position),
      alternativeRoutes: scoredPositions.slice(1, 3).map(sp =>
        this.createRoute(bot, sp.position)
      ),
      contingencyPlans: this.createContingencyPlans(bot, scoredPositions)
    };

    return plan;
  }
}
```

## Performance Optimizations

### Spatial Query Optimization
```typescript
class SpatialQueryOptimizer {
  private spatialGrid: SpatialHashGrid;
  private queryCache: Map<string, CachedQuery>;
  private updateFrequencyManager: UpdateFrequencyManager;

  // Mobile-optimized spatial queries
  public optimizedNearbyQuery(
    position: Vector3,
    radius: number,
    types: EntityType[]
  ): QueryResult {
    const cacheKey = this.generateQueryKey(position, radius, types);

    // Check cache first
    const cached = this.queryCache.get(cacheKey);
    if (cached && !cached.isExpired()) {
      return cached.result;
    }

    // Perform spatial query with grid optimization
    const gridCells = this.spatialGrid.getCellsInRadius(position, radius);
    const results: Entity[] = [];

    for (const cell of gridCells) {
      const cellEntities = cell.getEntitiesOfTypes(types);
      results.push(...cellEntities);
    }

    // Cache result
    const result = new QueryResult(results);
    this.queryCache.set(cacheKey, new CachedQuery(result, Date.now() + 1000));

    return result;
  }

  // Dynamic update frequency based on importance
  public getNavigationUpdateFrequency(bot: BotState): number {
    const player = Game.getPlayer();
    const distance = Vector3.distance(bot.position, player.position);
    const isInCombat = bot.combatState === CombatState.ENGAGING;

    if (isInCombat && distance < 50) return 60; // 60 FPS
    if (distance < 100) return 30; // 30 FPS
    if (distance < 200) return 15; // 15 FPS
    return 5; // 5 FPS for distant bots
  }
}
```

### Portal Network Caching
```typescript
class PortalNetworkCache {
  private pathCache: LRUCache<string, PortalPath>;
  private validityTimestamps: Map<string, number>;

  private readonly CACHE_SIZE = 500;
  private readonly CACHE_TTL = 30000; // 30 seconds

  public getCachedPath(from: ZoneId, to: ZoneId): PortalPath | null {
    const key = `${from}-${to}`;
    const path = this.pathCache.get(key);

    if (path && this.isPathValid(key)) {
      return path;
    }

    return null;
  }

  public cachePath(from: ZoneId, to: ZoneId, path: PortalPath): void {
    const key = `${from}-${to}`;
    this.pathCache.set(key, path);
    this.validityTimestamps.set(key, Date.now());
  }

  private isPathValid(key: string): boolean {
    const timestamp = this.validityTimestamps.get(key);
    return timestamp && (Date.now() - timestamp) < this.CACHE_TTL;
  }

  public invalidatePortalPaths(portalId: PortalId): void {
    // Invalidate all paths using this portal
    for (const [key, path] of this.pathCache.entries()) {
      if (path.transitions.some(t => t.portal.id === portalId)) {
        this.pathCache.delete(key);
        this.validityTimestamps.delete(key);
      }
    }
  }
}
```

## Integration Specifications

### Portal System Integration Points
1. **Portal State Changes**: Navigation system subscribes to portal activation/deactivation
2. **Dynamic Obstacles**: Real-time updates to navigation mesh when portals change
3. **Player Tracking**: Cross-zone player position updates via portal network
4. **Congestion Management**: Portal usage tracking to avoid bottlenecks

### Performance Metrics
- **Path Computation**: <5ms for single-zone, <15ms for multi-zone
- **Cache Hit Rate**: >80% for repeated queries
- **Memory Usage**: <20MB for complete navigation system
- **Update Frequency**: Adaptive 5-60 FPS based on relevance

The Portal-Aware Navigation Architecture provides AI bots with sophisticated spatial understanding and intelligent movement capabilities across the game's portal network, enabling tactical and strategic behaviors while maintaining optimal performance on mobile platforms.