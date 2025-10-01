import { Vector3 } from 'three';
import {
  AIContext,
  Portal,
  ThreatLevel,
  ZoneId,
  BotState
} from '../../types/AITypes';

interface FlankingOpportunity {
  type: 'direct' | 'portal' | 'intercept' | 'escape';
  position: Vector3;
  effectiveness: number;
  riskLevel: ThreatLevel;
  estimatedTime: number;
  portal?: Portal;
  route: Vector3[];
  predictedInterceptPoint?: Vector3;
  adaptations?: {
    accountsForCover: boolean;
    considersPrediction: boolean;
    usesDistraction: boolean;
  };
}

interface PortalFlankingPlan {
  portalSequence: Portal[];
  estimatedExecutionTime: number;
  riskAssessment: {
    overallRisk: ThreatLevel;
    portalRisks: ThreatLevel[];
    routeHazards: string[];
  };
  fallbackOptions: Portal[];
}

interface SquadFlankingCoordination {
  sequencing: Array<{
    botId: string;
    role: 'primary' | 'support' | 'distraction';
    timing: number;
    position: Vector3;
  }>;
  primaryFlanker: string;
  supportRoles: string[];
  timing: {
    executionWindow: number;
    coordinationDelay: number;
    synchronizationPoint: number;
  };
}

interface PortalTransitionTiming {
  approachDelay: number;
  transitionWindow: number;
  coordinationBuffer: number;
  totalSequenceTime: number;
  optimalStartTime: number;
}

interface PincerMovement {
  leftFlank: {
    route: Vector3[];
    portal?: Portal;
    executionTime: number;
  };
  rightFlank: {
    route: Vector3[];
    portal?: Portal;
    executionTime: number;
  };
  convergencePoint: Vector3;
  synchronizationTime: number;
}

interface FeintManeuver {
  feintPosition: Vector3;
  actualFlankingPosition: Vector3;
  feintDuration: number;
  misdirectionEffectiveness: number;
  requiredActors: number;
}

interface SuppressionFlankingPlan {
  suppressionPositions: Vector3[];
  flankingRoutes: Vector3[][];
  coordinationTiming: {
    suppressionStart: number;
    flankingDelay: number;
    convergenceTime: number;
  };
  effectivenessPrediction: number;
}

interface PlayerBehaviorModel {
  usesCoverFrequently: boolean;
  preferredCoverPositions: Vector3[];
  reactionTimeToFlanking: number;
  portalUsageTendency: number;
  counterStrategies: string[];
}

interface RouteRiskAssessment {
  overallRisk: ThreatLevel;
  riskFactors: string[];
  recommendedAlternatives: Vector3[][];
  safetyScore: number;
}

interface EscapeRoute {
  route: Vector3[];
  viability: number;
  timeToSafety: number;
  portal?: Portal;
  coverPoints: Vector3[];
}

interface ExecutionState {
  phase: 'approach' | 'execute' | 'escape';
  startTime: number;
  currentPosition: Vector3;
  targetPosition: Vector3;
  detectionRisk: number;
  progressPercentage?: number;
}

interface ExecutionDecision {
  shouldContinue: boolean;
  recommendedAction: 'continue' | 'abort' | 'modify' | 'fallback';
  fallbackStrategy?: string;
  reasoning: string[];
}

interface FlankingOutcome {
  type: string;
  route: Vector3[];
  executionTime: number;
  effectiveness: number;
  playerCounterResponse?: string;
  failureReason?: string;
}

interface LearnedPreferences {
  preferredTypes: Record<string, number>;
  optimalTimings: Record<string, number>;
  riskTolerance: number;
  adaptationRate: number;
}

interface PlayerCounterStrategies {
  mostLikely: string;
  probability: number;
  suggestedCountermeasures: string[];
  alternativeApproaches: string[];
}

interface OptimalFlankingTiming {
  bestExecutionTime: number;
  confidence: number;
  factors: string[];
  playerAttentionPattern: number[];
}

export class TacticalFlankingController {
  private temporaryObstacles: Array<{ position: Vector3; radius: number; expiry: number }> = [];
  private ambushPositions: Map<string, { position: Vector3; threat: ThreatLevel }> = new Map();
  private flankingHistory: FlankingOutcome[] = [];
  private playerBehaviorModel: PlayerBehaviorModel | null = null;
  private calculationCache: Map<string, { result: any; timestamp: number }> = new Map();
  private learnedPreferences: LearnedPreferences;

  private readonly CACHE_TTL = 3000; // 3 seconds
  private readonly MAX_HISTORY_LENGTH = 100;
  private readonly FLANKING_EFFECTIVENESS_THRESHOLD = 0.6;

  constructor() {
    this.learnedPreferences = {
      preferredTypes: {
        'direct_flanking': 0.5,
        'portal_flanking': 0.6,
        'intercept_flanking': 0.4,
        'escape_flanking': 0.8
      },
      optimalTimings: {
        'approach': 4000,
        'execution': 6000,
        'escape': 3000
      },
      riskTolerance: 0.6,
      adaptationRate: 0.1
    };
  }

  /**
   * Analyze available flanking opportunities
   */
  analyzeFlankingOpportunities(context: AIContext): FlankingOpportunity[] {
    const cacheKey = this.generateScenarioKey(context);
    const cached = this.getCachedResult(cacheKey);
    if (cached) return cached;

    const opportunities: FlankingOpportunity[] = [];

    // Direct flanking opportunities
    const directOpportunities = this.analyzeDirectFlanking(context);
    opportunities.push(...directOpportunities);

    // Portal-based flanking
    const portalOpportunities = this.analyzePortalFlanking(context);
    opportunities.push(...portalOpportunities);

    // Intercept flanking (based on player movement)
    const interceptOpportunities = this.analyzeInterceptFlanking(context);
    opportunities.push(...interceptOpportunities);

    // Emergency escape flanking (when health is low)
    if (context.botState.health < 40) {
      const escapeOpportunities = this.analyzeEscapeFlanking(context);
      opportunities.push(...escapeOpportunities);
    }

    // Sort by effectiveness
    opportunities.sort((a, b) => b.effectiveness - a.effectiveness);

    // Cache and return
    this.cacheResult(cacheKey, opportunities);
    return opportunities;
  }

  /**
   * Analyze direct flanking opportunities
   */
  private analyzeDirectFlanking(context: AIContext): FlankingOpportunity[] {
    const { botState, playerState } = context;
    const opportunities: FlankingOpportunity[] = [];

    const playerPos = playerState.position;
    const botPos = botState.position;

    // Calculate flanking positions (left and right)
    const toPlayer = playerPos.clone().sub(botPos).normalize();
    const rightVector = new Vector3().crossVectors(toPlayer, new Vector3(0, 1, 0));

    const flankDistance = 25;
    const leftFlankPos = playerPos.clone().add(rightVector.clone().multiplyScalar(-flankDistance));
    const rightFlankPos = playerPos.clone().add(rightVector.clone().multiplyScalar(flankDistance));

    for (const [position, side] of [[leftFlankPos, 'left'], [rightFlankPos, 'right']]) {
      const route = this.calculateFlankingRoute(botPos, position);
      const effectiveness = this.calculateDirectFlankingEffectiveness(position, context);
      const riskLevel = this.assessDirectFlankingRisk(route, context);

      if (effectiveness > 0.3) { // Only include viable opportunities
        opportunities.push({
          type: 'direct',
          position,
          effectiveness,
          riskLevel,
          estimatedTime: this.calculateRouteTime(route),
          route,
          adaptations: this.calculateAdaptations(context)
        });
      }
    }

    return opportunities;
  }

  /**
   * Analyze portal-based flanking opportunities
   */
  private analyzePortalFlanking(context: AIContext): FlankingOpportunity[] {
    const { botState } = context;
    const opportunities: FlankingOpportunity[] = [];

    for (const portal of botState.knownPortals) {
      if (!portal.isActive) continue;

      const effectiveness = this.calculatePortalFlankingEffectiveness(portal, context);
      const riskLevel = Math.max(portal.threatLevel, ThreatLevel.LOW);
      const route = this.calculatePortalFlankingRoute(botState.position, portal, context);

      if (effectiveness > 0.4) {
        opportunities.push({
          type: 'portal',
          position: portal.position,
          effectiveness,
          riskLevel,
          estimatedTime: this.calculatePortalFlankingTime(portal, context),
          portal,
          route,
          adaptations: this.calculateAdaptations(context)
        });
      }
    }

    return opportunities;
  }

  /**
   * Analyze intercept flanking based on player movement
   */
  private analyzeInterceptFlanking(context: AIContext): FlankingOpportunity[] {
    const { playerState } = context;
    const opportunities: FlankingOpportunity[] = [];

    if (playerState.movementHistory.length < 3) return opportunities;

    const predictedPosition = this.predictPlayerPosition(playerState, 5.0); // 5 seconds ahead
    const interceptPoint = this.calculateInterceptPoint(context.botState.position, predictedPosition, context);

    if (interceptPoint) {
      const route = this.calculateFlankingRoute(context.botState.position, interceptPoint);
      const effectiveness = this.calculateInterceptEffectiveness(interceptPoint, predictedPosition, context);

      opportunities.push({
        type: 'intercept',
        position: interceptPoint,
        effectiveness,
        riskLevel: ThreatLevel.MEDIUM,
        estimatedTime: this.calculateRouteTime(route),
        route,
        predictedInterceptPoint: predictedPosition
      });
    }

    return opportunities;
  }

  /**
   * Analyze escape flanking when health is critical
   */
  private analyzeEscapeFlanking(context: AIContext): FlankingOpportunity[] {
    const { botState } = context;
    const opportunities: FlankingOpportunity[] = [];

    // Find safe positions that still allow some tactical advantage
    const escapePortals = botState.knownPortals.filter(p =>
      p.isActive && p.threatLevel <= ThreatLevel.MEDIUM
    );

    for (const portal of escapePortals) {
      const route = this.calculateEscapeFlankingRoute(botState.position, portal, context);
      const effectiveness = 0.7; // Escape flanking prioritizes safety

      opportunities.push({
        type: 'escape',
        position: portal.position,
        effectiveness,
        riskLevel: portal.threatLevel,
        estimatedTime: this.calculateRouteTime(route),
        portal,
        route
      });
    }

    return opportunities;
  }

  /**
   * Plan portal flanking sequence across zones
   */
  planPortalFlankingSequence(sourceZone: ZoneId, targetZone: ZoneId, context: AIContext): PortalFlankingPlan {
    const { botState } = context;

    // Find portal path to target zone
    const portalSequence = this.findPortalPath(sourceZone, targetZone, botState.knownPortals);

    // Assess risks for each portal
    const portalRisks = portalSequence.map(portal => portal.threatLevel);
    const overallRisk = Math.max(...portalRisks, ThreatLevel.LOW) as ThreatLevel;

    // Calculate execution time
    const estimatedExecutionTime = portalSequence.reduce((total, portal) => {
      return total + this.calculatePortalTransitionTime(portal);
    }, 0);

    // Find fallback options
    const fallbackOptions = botState.knownPortals.filter(p =>
      p.isActive && p.sourceZone === sourceZone && p.id !== portalSequence[0]?.id
    );

    return {
      portalSequence,
      estimatedExecutionTime,
      riskAssessment: {
        overallRisk,
        portalRisks,
        routeHazards: this.identifyRouteHazards(portalSequence, context)
      },
      fallbackOptions
    };
  }

  /**
   * Coordinate squad flanking maneuvers
   */
  coordinateSquadFlanking(squadMembers: string[], context: AIContext): SquadFlankingCoordination {
    const primaryFlanker = squadMembers[0];
    const supportRoles = squadMembers.slice(1);

    const sequencing = squadMembers.map((botId, index) => {
      const role = index === 0 ? 'primary' as const :
                   index === 1 ? 'support' as const : 'distraction' as const;

      return {
        botId,
        role,
        timing: index * 2000, // 2 second intervals
        position: this.calculateSquadPosition(botId, role, context)
      };
    });

    return {
      sequencing,
      primaryFlanker,
      supportRoles,
      timing: {
        executionWindow: 15000,
        coordinationDelay: 2000,
        synchronizationPoint: 8000
      }
    };
  }

  /**
   * Calculate optimal portal transition timing
   */
  calculateOptimalTransitionTiming(portal: Portal, context: AIContext): PortalTransitionTiming {
    const baseTransitionTime = 3000; // 3 seconds
    const coordinationBuffer = 1000; // 1 second buffer
    const approachTime = this.calculateApproachTime(context.botState.position, portal.position);

    return {
      approachDelay: approachTime,
      transitionWindow: baseTransitionTime,
      coordinationBuffer,
      totalSequenceTime: approachTime + baseTransitionTime + coordinationBuffer,
      optimalStartTime: Date.now() + 2000 // 2 second preparation
    };
  }

  /**
   * Plan pincer movement using multiple flanking routes
   */
  planPincerMovement(context: AIContext): PincerMovement {
    const { botState, playerState } = context;
    const playerPos = playerState.position;

    // Calculate convergence point slightly behind player
    const convergencePoint = playerPos.clone().add(
      playerState.velocity.clone().normalize().multiplyScalar(-10)
    );

    // Left and right flanking routes
    const leftRoute = this.calculatePincerRoute(botState.position, convergencePoint, 'left', context);
    const rightRoute = this.calculatePincerRoute(botState.position, convergencePoint, 'right', context);

    return {
      leftFlank: {
        route: leftRoute,
        executionTime: this.calculateRouteTime(leftRoute)
      },
      rightFlank: {
        route: rightRoute,
        executionTime: this.calculateRouteTime(rightRoute)
      },
      convergencePoint,
      synchronizationTime: Math.max(
        this.calculateRouteTime(leftRoute),
        this.calculateRouteTime(rightRoute)
      ) + 2000
    };
  }

  /**
   * Plan feint maneuver to mislead player
   */
  planFeintManeuver(context: AIContext): FeintManeuver {
    const { botState, playerState } = context;

    // Obvious flanking position (feint)
    const feintPosition = this.calculateObviousFlankingPosition(playerState.position);

    // Actual flanking position (hidden)
    const actualFlankingPosition = this.calculateOptimalFlankingPosition(context);

    return {
      feintPosition,
      actualFlankingPosition,
      feintDuration: 4000, // 4 seconds of feint
      misdirectionEffectiveness: 0.7,
      requiredActors: 2 // One for feint, one for actual flanking
    };
  }

  /**
   * Plan suppression and flanking combination
   */
  planSuppressionFlanking(context: AIContext): SuppressionFlankingPlan {
    const { playerState } = context;

    const suppressionPositions = [
      this.findOptimalSuppressionPosition(playerState.position, context)
    ];

    const flankingRoutes = [
      this.calculateFlankingRoute(context.botState.position, playerState.position),
      this.calculateAlternativeFlankingRoute(context.botState.position, playerState.position)
    ];

    return {
      suppressionPositions,
      flankingRoutes,
      coordinationTiming: {
        suppressionStart: 0,
        flankingDelay: 3000,
        convergenceTime: 8000
      },
      effectivenessPrediction: 0.8
    };
  }

  /**
   * Update player behavior model for adaptation
   */
  updatePlayerBehaviorModel(behavior: PlayerBehaviorModel): void {
    this.playerBehaviorModel = behavior;
  }

  /**
   * Add temporary obstacle that affects flanking calculations
   */
  addTemporaryObstacle(position: Vector3, radius: number, duration: number): void {
    this.temporaryObstacles.push({
      position,
      radius,
      expiry: Date.now() + duration
    });

    // Clean up expired obstacles
    this.cleanupExpiredObstacles();
  }

  /**
   * Mark potential ambush position
   */
  markPotentialAmbushPosition(position: Vector3, threat: ThreatLevel): void {
    const key = `${Math.round(position.x)}-${Math.round(position.z)}`;
    this.ambushPositions.set(key, { position, threat });
  }

  /**
   * Assess route risk including obstacles and ambush positions
   */
  assessRouteRisk(route: Vector3[], context: AIContext): RouteRiskAssessment {
    let overallRisk = ThreatLevel.LOW;
    const riskFactors: string[] = [];

    // Check for temporary obstacles
    for (const obstacle of this.temporaryObstacles) {
      if (this.routeIntersectsObstacle(route, obstacle)) {
        overallRisk = Math.max(overallRisk, ThreatLevel.MEDIUM);
        riskFactors.push('temporary_obstacle');
      }
    }

    // Check for ambush positions
    for (const [, ambush] of this.ambushPositions) {
      if (this.routeNearPosition(route, ambush.position, 15)) {
        overallRisk = Math.max(overallRisk, ambush.threat);
        riskFactors.push('ambush_position');
      }
    }

    // Check player line of sight
    if (this.routeExposedToPlayer(route, context.playerState.position)) {
      overallRisk = Math.max(overallRisk, ThreatLevel.MEDIUM);
      riskFactors.push('exposed_to_player');
    }

    return {
      overallRisk,
      riskFactors,
      recommendedAlternatives: this.generateAlternativeRoutes(route, context),
      safetyScore: 1.0 - (overallRisk / ThreatLevel.CRITICAL)
    };
  }

  /**
   * Calculate escape routes from flanking position
   */
  calculateEscapeRoutes(position: Vector3, context: AIContext): EscapeRoute[] {
    const routes: EscapeRoute[] = [];

    // Direct escape routes
    const escapeDirections = [0, Math.PI / 2, Math.PI, 3 * Math.PI / 2];
    for (const angle of escapeDirections) {
      const escapePos = position.clone().add(
        new Vector3(Math.cos(angle) * 30, 0, Math.sin(angle) * 30)
      );

      routes.push({
        route: [position, escapePos],
        viability: this.calculateEscapeViability(position, escapePos, context),
        timeToSafety: this.calculateTimeToSafety(position, escapePos),
        coverPoints: this.findCoverPoints([position, escapePos])
      });
    }

    // Portal escape routes
    for (const portal of context.botState.knownPortals) {
      if (portal.isActive && position.distanceTo(portal.position) < 50) {
        routes.push({
          route: [position, portal.position],
          viability: this.calculatePortalEscapeViability(portal, context),
          timeToSafety: this.calculateTimeToSafety(position, portal.position),
          portal,
          coverPoints: []
        });
      }
    }

    return routes.sort((a, b) => b.viability - a.viability);
  }

  /**
   * Evaluate whether to continue flanking execution
   */
  evaluateExecutionContinuation(state: ExecutionState, context: AIContext): ExecutionDecision {
    const reasoning: string[] = [];

    // Check detection risk
    if (state.detectionRisk > 0.8) {
      reasoning.push('High detection risk detected');
      return {
        shouldContinue: false,
        recommendedAction: 'abort',
        fallbackStrategy: 'retreat_to_cover',
        reasoning
      };
    }

    // Check execution time
    const elapsed = Date.now() - state.startTime;
    if (elapsed > 15000) { // 15 seconds max
      reasoning.push('Execution taking too long');
      return {
        shouldContinue: false,
        recommendedAction: 'fallback',
        fallbackStrategy: 'direct_engagement',
        reasoning
      };
    }

    // Check player behavior changes
    if (this.detectPlayerCounterAction(context)) {
      reasoning.push('Player counter-action detected');
      return {
        shouldContinue: false,
        recommendedAction: 'modify',
        fallbackStrategy: 'adaptive_flanking',
        reasoning
      };
    }

    return {
      shouldContinue: true,
      recommendedAction: 'continue',
      reasoning: ['All conditions favorable for continuation']
    };
  }

  /**
   * Record flanking outcome for learning
   */
  recordFlankingOutcome(outcome: FlankingOutcome, success: boolean): void {
    const record = { ...outcome, success, timestamp: Date.now() };
    this.flankingHistory.push(record);

    // Keep history manageable
    if (this.flankingHistory.length > this.MAX_HISTORY_LENGTH) {
      this.flankingHistory.splice(0, this.flankingHistory.length - this.MAX_HISTORY_LENGTH);
    }

    // Update learned preferences
    this.updateLearnedPreferences(outcome, success);
  }

  /**
   * Get learned preferences from historical data
   */
  getLearnedPreferences(): LearnedPreferences {
    return { ...this.learnedPreferences };
  }

  /**
   * Predict player counter-strategies
   */
  predictPlayerCounterStrategies(context: AIContext): PlayerCounterStrategies {
    const behaviorModel = this.playerBehaviorModel;

    if (!behaviorModel) {
      return {
        mostLikely: 'retreat_through_portal',
        probability: 0.5,
        suggestedCountermeasures: ['portal_blocking', 'prediction_intercept'],
        alternativeApproaches: ['direct_assault', 'suppression_first']
      };
    }

    // Analyze based on behavior model
    let mostLikely = 'retreat_through_portal';
    let probability = behaviorModel.portalUsageTendency;

    if (behaviorModel.usesCoverFrequently) {
      mostLikely = 'use_cover_and_counter';
      probability = 0.7;
    }

    return {
      mostLikely,
      probability,
      suggestedCountermeasures: this.generateCountermeasures(mostLikely),
      alternativeApproaches: ['feint_maneuver', 'coordinated_assault']
    };
  }

  /**
   * Get optimal flanking timing based on learning
   */
  getOptimalFlankingTiming(context: AIContext): OptimalFlankingTiming {
    const historicalData = this.analyzeTimingPatterns();

    return {
      bestExecutionTime: historicalData.averageSuccessTime || 8000,
      confidence: historicalData.confidence || 0.6,
      factors: ['player_attention_pattern', 'historical_success_rate', 'current_context'],
      playerAttentionPattern: this.calculatePlayerAttentionPattern(context)
    };
  }

  /**
   * Generate scenario key for caching
   */
  generateScenarioKey(context: AIContext): string {
    const { botState, playerState } = context;
    return [
      Math.round(botState.position.x / 10),
      Math.round(botState.position.z / 10),
      Math.round(playerState.position.x / 10),
      Math.round(playerState.position.z / 10),
      botState.health > 50 ? 'healthy' : 'injured',
      botState.knownPortals.length
    ].join('-');
  }

  /**
   * Batch analyze opportunities for multiple bots
   */
  batchAnalyzeOpportunities(contexts: AIContext[]): FlankingOpportunity[][] {
    return contexts.map(context => this.analyzeFlankingOpportunities(context));
  }

  // Private helper methods

  private calculateFlankingRoute(start: Vector3, end: Vector3): Vector3[] {
    // Simple route calculation - in real implementation would use pathfinding
    return [start, end];
  }

  private calculateDirectFlankingEffectiveness(position: Vector3, context: AIContext): number {
    const { botState, playerState } = context;

    let effectiveness = 0.6; // Base effectiveness

    // Distance factor
    const distance = position.distanceTo(playerState.position);
    const optimalDistance = 20;
    effectiveness *= Math.max(0.3, 1 - Math.abs(distance - optimalDistance) / optimalDistance);

    // Consider player awareness
    if (this.playerBehaviorModel?.reactionTimeToFlanking) {
      effectiveness *= Math.min(1, this.playerBehaviorModel.reactionTimeToFlanking / 3);
    }

    // Historical success rate
    const typeSuccessRate = this.getFlankingTypeSuccessRate('direct_flanking');
    effectiveness = effectiveness * 0.7 + typeSuccessRate * 0.3;

    return Math.max(0, Math.min(1, effectiveness));
  }

  private assessDirectFlankingRisk(route: Vector3[], context: AIContext): ThreatLevel {
    // Simple risk assessment
    return ThreatLevel.MEDIUM;
  }

  private calculateRouteTime(route: Vector3[]): number {
    let totalDistance = 0;
    for (let i = 1; i < route.length; i++) {
      totalDistance += route[i - 1].distanceTo(route[i]);
    }
    return (totalDistance / 8) * 1000; // 8 m/s speed, convert to milliseconds
  }

  private calculateAdaptations(context: AIContext): any {
    return {
      accountsForCover: !!this.playerBehaviorModel?.usesCoverFrequently,
      considersPrediction: context.playerState.movementHistory.length > 2,
      usesDistraction: false
    };
  }

  private calculatePortalFlankingEffectiveness(portal: Portal, context: AIContext): number {
    let effectiveness = 0.7; // Base portal flanking effectiveness

    // Portal safety
    switch (portal.threatLevel) {
      case ThreatLevel.LOW:
        effectiveness += 0.2;
        break;
      case ThreatLevel.HIGH:
        effectiveness -= 0.3;
        break;
      case ThreatLevel.CRITICAL:
        effectiveness -= 0.5;
        break;
    }

    // Historical success rate
    const typeSuccessRate = this.getFlankingTypeSuccessRate('portal_flanking');
    effectiveness = effectiveness * 0.7 + typeSuccessRate * 0.3;

    return Math.max(0, Math.min(1, effectiveness));
  }

  private calculatePortalFlankingRoute(start: Vector3, portal: Portal, context: AIContext): Vector3[] {
    return [start, portal.position];
  }

  private calculatePortalFlankingTime(portal: Portal, context: AIContext): number {
    const distance = context.botState.position.distanceTo(portal.position);
    return (distance / 6) * 1000 + 3000; // Slower approach + 3s transition
  }

  private predictPlayerPosition(playerState: any, timeAhead: number): Vector3 {
    if (playerState.movementHistory.length < 2) {
      return playerState.position.clone();
    }

    // Calculate velocity from recent history
    const recent = playerState.movementHistory.slice(-2);
    const velocity = recent[1].clone().sub(recent[0]);

    return playerState.position.clone().add(velocity.multiplyScalar(timeAhead));
  }

  private calculateInterceptPoint(botPos: Vector3, predictedPlayerPos: Vector3, context: AIContext): Vector3 | null {
    // Calculate intercept point considering movement speeds
    const midpoint = botPos.clone().add(predictedPlayerPos).divideScalar(2);
    return midpoint;
  }

  private calculateInterceptEffectiveness(interceptPoint: Vector3, predictedPlayerPos: Vector3, context: AIContext): number {
    const accuracy = 1 - interceptPoint.distanceTo(predictedPlayerPos) / 50;
    return Math.max(0.3, accuracy);
  }

  private calculateEscapeFlankingRoute(start: Vector3, portal: Portal, context: AIContext): Vector3[] {
    return [start, portal.position];
  }

  private findPortalPath(sourceZone: ZoneId, targetZone: ZoneId, portals: Portal[]): Portal[] {
    // Simple path finding - return direct portal if available
    const directPortal = portals.find(p =>
      p.sourceZone === sourceZone && p.targetZone === targetZone && p.isActive
    );

    return directPortal ? [directPortal] : [];
  }

  private calculatePortalTransitionTime(portal: Portal): number {
    return 3000 + (portal.threatLevel * 1000); // Base time + threat penalty
  }

  private identifyRouteHazards(portals: Portal[], context: AIContext): string[] {
    const hazards: string[] = [];

    for (const portal of portals) {
      if (portal.threatLevel >= ThreatLevel.HIGH) {
        hazards.push(`high_threat_portal_${portal.id}`);
      }
    }

    return hazards;
  }

  private calculateSquadPosition(botId: string, role: string, context: AIContext): Vector3 {
    // Calculate position based on role
    const basePos = context.botState.position.clone();

    switch (role) {
      case 'primary':
        return basePos;
      case 'support':
        return basePos.clone().add(new Vector3(-10, 0, 0));
      case 'distraction':
        return basePos.clone().add(new Vector3(0, 0, -10));
      default:
        return basePos;
    }
  }

  private calculateApproachTime(start: Vector3, end: Vector3): number {
    return start.distanceTo(end) / 8 * 1000; // 8 m/s speed
  }

  private calculatePincerRoute(start: Vector3, convergencePoint: Vector3, side: 'left' | 'right', context: AIContext): Vector3[] {
    const offset = side === 'left' ? new Vector3(-15, 0, 0) : new Vector3(15, 0, 0);
    const flankPoint = convergencePoint.clone().add(offset);
    return [start, flankPoint, convergencePoint];
  }

  private calculateObviousFlankingPosition(playerPos: Vector3): Vector3 {
    // Calculate an obvious position that player might expect
    return playerPos.clone().add(new Vector3(20, 0, 0));
  }

  private calculateOptimalFlankingPosition(context: AIContext): Vector3 {
    // Calculate less obvious but effective position
    return context.playerState.position.clone().add(new Vector3(-20, 0, 15));
  }

  private findOptimalSuppressionPosition(playerPos: Vector3, context: AIContext): Vector3 {
    // Position that can suppress while others flank
    return playerPos.clone().add(new Vector3(0, 0, 25));
  }

  private calculateAlternativeFlankingRoute(start: Vector3, end: Vector3): Vector3[] {
    // Alternative route with different approach angle
    const midpoint = start.clone().add(end).divideScalar(2);
    midpoint.add(new Vector3(10, 0, 10)); // Offset for different path
    return [start, midpoint, end];
  }

  private cleanupExpiredObstacles(): void {
    const now = Date.now();
    this.temporaryObstacles = this.temporaryObstacles.filter(obs => obs.expiry > now);
  }

  private routeIntersectsObstacle(route: Vector3[], obstacle: any): boolean {
    // Simple intersection check
    for (const point of route) {
      if (point.distanceTo(obstacle.position) < obstacle.radius) {
        return true;
      }
    }
    return false;
  }

  private routeNearPosition(route: Vector3[], position: Vector3, threshold: number): boolean {
    return route.some(point => point.distanceTo(position) < threshold);
  }

  private routeExposedToPlayer(route: Vector3[], playerPos: Vector3): boolean {
    // Check if route passes too close to player's line of sight
    return route.some(point => point.distanceTo(playerPos) < 15);
  }

  private generateAlternativeRoutes(originalRoute: Vector3[], context: AIContext): Vector3[][] {
    // Generate safer alternative routes
    return [
      this.calculateAlternativeFlankingRoute(originalRoute[0], originalRoute[originalRoute.length - 1])
    ];
  }

  private calculateEscapeViability(start: Vector3, end: Vector3, context: AIContext): number {
    const distance = start.distanceTo(end);
    const playerDistance = end.distanceTo(context.playerState.position);

    // Higher viability for positions farther from player
    return Math.min(1, playerDistance / 50);
  }

  private calculateTimeToSafety(start: Vector3, end: Vector3): number {
    return start.distanceTo(end) / 10 * 1000; // 10 m/s escape speed
  }

  private findCoverPoints(route: Vector3[]): Vector3[] {
    // Find intermediate cover points along route
    return route.filter((_, index) => index % 2 === 1); // Every other point
  }

  private calculatePortalEscapeViability(portal: Portal, context: AIContext): number {
    let viability = 0.8; // Base portal escape viability

    // Adjust for threat level
    viability -= portal.threatLevel * 0.2;

    return Math.max(0.2, viability);
  }

  private detectPlayerCounterAction(context: AIContext): boolean {
    // Detect if player is taking counter-actions
    const recentMovement = context.playerState.movementHistory.slice(-2);
    if (recentMovement.length < 2) return false;

    const velocity = recentMovement[1].clone().sub(recentMovement[0]);
    return velocity.length() > 5; // Player moving fast (counter-action)
  }

  private updateLearnedPreferences(outcome: FlankingOutcome, success: boolean): void {
    const type = outcome.type;
    const currentPreference = this.learnedPreferences.preferredTypes[type] || 0.5;

    // Adjust preference based on outcome
    const adjustment = success ? 0.1 : -0.1;
    const newPreference = Math.max(0.1, Math.min(0.9, currentPreference + adjustment));

    this.learnedPreferences.preferredTypes[type] = newPreference;
  }

  private getFlankingTypeSuccessRate(type: string): number {
    const outcomes = this.flankingHistory.filter(h => h.type === type);
    if (outcomes.length === 0) return 0.5;

    const successes = outcomes.filter(o => (o as any).success).length;
    return successes / outcomes.length;
  }

  private generateCountermeasures(strategy: string): string[] {
    const countermeasures: Record<string, string[]> = {
      'retreat_through_portal': ['portal_blocking', 'prediction_intercept'],
      'use_cover_and_counter': ['cover_denial', 'smoke_deployment'],
      'aggressive_counter': ['evasive_maneuvers', 'fallback_preparation']
    };

    return countermeasures[strategy] || ['adaptive_response'];
  }

  private analyzeTimingPatterns(): { averageSuccessTime: number; confidence: number } {
    const successfulOutcomes = this.flankingHistory.filter(h => (h as any).success);

    if (successfulOutcomes.length === 0) {
      return { averageSuccessTime: 8000, confidence: 0.3 };
    }

    const averageTime = successfulOutcomes.reduce((sum, outcome) =>
      sum + outcome.executionTime, 0
    ) / successfulOutcomes.length;

    return {
      averageSuccessTime: averageTime,
      confidence: Math.min(0.9, successfulOutcomes.length / 20)
    };
  }

  private calculatePlayerAttentionPattern(context: AIContext): number[] {
    // Simplified attention pattern based on player movement
    return [0.8, 0.6, 0.9, 0.7, 0.5]; // Mock attention levels over time
  }

  private getCachedResult(key: string): any {
    const cached = this.calculationCache.get(key);
    if (cached && Date.now() - cached.timestamp < this.CACHE_TTL) {
      return cached.result;
    }
    return null;
  }

  private cacheResult(key: string, result: any): void {
    this.calculationCache.set(key, { result, timestamp: Date.now() });

    // Cleanup old cache entries
    if (this.calculationCache.size > 100) {
      const oldestKey = this.calculationCache.keys().next().value;
      this.calculationCache.delete(oldestKey);
    }
  }
}