# Tactical AI Architecture

## Overview

The Tactical AI Architecture implements sophisticated strategic and tactical behaviors for AI bots, enabling coordinated team play, adaptive strategies, and intelligent decision-making in complex combat scenarios with portal-aware environments.

## Core Tactical Systems

### 1. Tactical Intelligence Layer
```
┌─────────────────────────────────────────────────────────────┐
│                  Tactical Intelligence                     │
├─────────────────────────────────────────────────────────────┤
│  Strategy Engine │ Threat Analysis │  Formation Manager    │
│  - Plan Selection│ - Risk Assessment│ - Position Control    │
│  - Adaptation    │ - Target Priority│ - Role Assignment     │
│  - Coordination  │ - Escape Routes  │ - Dynamic Adjustment  │
└─────────────────────────────────────────────────────────────┘
```

### 2. Strategic Decision Architecture
```typescript
interface TacticalAISystem {
  // Core Components
  strategyEngine: StrategyEngine;
  threatAnalyzer: ThreatAnalysisSystem;
  formationManager: FormationManager;
  coordinationHub: CoordinationHub;

  // Tactical Context
  tacticalContext: TacticalContext;
  currentStrategy: Strategy;
  tacticalGoals: TacticalGoal[];

  // Performance Optimization
  updateFrequency: number;
  decisionCache: DecisionCache;

  // Main Processing
  updateTacticalState(context: AIContext): void;
  selectStrategy(situation: TacticalSituation): Strategy;
  coordinateTeamActions(): void;
  adaptToPlayerBehavior(): void;
}

interface TacticalContext {
  // Environmental Analysis
  zoneControl: Map<ZoneId, ControlLevel>;
  portalStatus: Map<PortalId, PortalTacticalInfo>;
  chokepointControl: ChokePointInfo[];

  // Force Distribution
  allyPositions: BotPosition[];
  enemyPositions: EnemyPosition[];
  playerPosition: PlayerPosition;

  // Resource State
  teamHealth: number;
  ammunitionStatus: AmmoStatus;
  territoryControl: number; // 0-1 scale

  // Temporal Factors
  timeInCombat: number;
  lastPlayerEncounter: number;
  strategyDuration: number;
}
```

## Strategy Engine

### 1. Core Strategy System
```typescript
class StrategyEngine {
  private strategies: Map<StrategyType, Strategy>;
  private currentStrategy: Strategy | null = null;
  private strategyHistory: StrategyHistoryEntry[] = [];
  private adaptationEngine: AdaptationEngine;

  enum StrategyType {
    AGGRESSIVE_ASSAULT,
    DEFENSIVE_POSITIONING,
    PORTAL_CONTROL,
    FLANKING_MANEUVER,
    HIT_AND_RUN,
    ZONE_DENIAL,
    HUNT_AND_KILL,
    TERRITORIAL_CONTROL
  }

  public selectOptimalStrategy(context: TacticalContext): Strategy {
    // Evaluate current situation
    const situation = this.analyzeSituation(context);

    // Score all available strategies
    const strategyScores = new Map<StrategyType, number>();

    for (const [type, strategy] of this.strategies) {
      const score = this.evaluateStrategy(strategy, situation, context);
      strategyScores.set(type, score);
    }

    // Select highest scoring strategy
    const bestStrategy = this.selectBestStrategy(strategyScores);

    // Adapt strategy based on historical performance
    const adaptedStrategy = this.adaptationEngine.adaptStrategy(
      bestStrategy,
      situation,
      this.strategyHistory
    );

    this.currentStrategy = adaptedStrategy;
    return adaptedStrategy;
  }

  private analyzeSituation(context: TacticalContext): TacticalSituation {
    return {
      playerAggression: this.calculatePlayerAggression(context),
      territorialAdvantage: this.assessTerritorialAdvantage(context),
      resourceState: this.evaluateResourceState(context),
      timePresser: this.calculateTimePressure(context),
      portalAccessibility: this.assessPortalAccessibility(context),
      teamCoordination: this.evaluateTeamCoordination(context)
    };
  }

  private evaluateStrategy(
    strategy: Strategy,
    situation: TacticalSituation,
    context: TacticalContext
  ): number {
    let score = 0;

    // Base effectiveness score
    score += strategy.baseEffectiveness;

    // Situational modifiers
    score += this.calculateSituationalBonus(strategy, situation);

    // Historical performance weight
    score += this.getHistoricalPerformance(strategy.type);

    // Resource requirements penalty
    score -= this.calculateResourceCost(strategy, context);

    // Counter-strategy resistance
    score += this.calculateCounterResistance(strategy, situation);

    return Math.max(0, score);
  }
}

interface Strategy {
  type: StrategyType;
  name: string;
  description: string;

  // Effectiveness Metrics
  baseEffectiveness: number;
  situationalModifiers: SituationalModifier[];
  resourceRequirements: ResourceRequirement[];

  // Behavioral Parameters
  aggressionLevel: number; // 0-1
  coordinationLevel: number; // 0-1
  riskTolerance: number; // 0-1
  adaptabilityFactor: number; // 0-1

  // Tactical Objectives
  primaryObjectives: TacticalObjective[];
  secondaryObjectives: TacticalObjective[];

  // Execution Parameters
  formationPreference: FormationType;
  portalUsageStrategy: PortalUsageStrategy;
  engagementRange: EngagementRange;
  retreatThreshold: number;

  // Methods
  execute(context: TacticalContext): StrategyResult;
  evaluate(situation: TacticalSituation): number;
  adapt(feedback: PerformanceFeedback): Strategy;
}
```

### 2. Specific Strategy Implementations

#### Aggressive Assault Strategy
```typescript
class AggressiveAssaultStrategy implements Strategy {
  type = StrategyType.AGGRESSIVE_ASSAULT;
  aggressionLevel = 0.9;
  coordinationLevel = 0.7;
  riskTolerance = 0.8;

  execute(context: TacticalContext): StrategyResult {
    const objectives: TacticalObjective[] = [
      {
        type: ObjectiveType.ELIMINATE_TARGET,
        priority: Priority.HIGH,
        target: context.playerPosition,
        assignedBots: this.selectAssaultBots(context),
        timeLimit: 30000 // 30 seconds
      },
      {
        type: ObjectiveType.CONTROL_CHOKEPOINTS,
        priority: Priority.MEDIUM,
        positions: this.getStrategicChokepoints(context),
        assignedBots: this.selectSupportBots(context)
      }
    ];

    return {
      objectives: objectives,
      formation: FormationType.ASSAULT_FORMATION,
      coordinationPattern: CoordinationPattern.SYNCHRONIZED_ATTACK,
      fallbackPlan: this.createFallbackPlan(context)
    };
  }

  private selectAssaultBots(context: TacticalContext): BotId[] {
    return context.allyPositions
      .filter(bot => bot.role === BotRole.ASSAULT || bot.role === BotRole.SCOUT)
      .sort((a, b) => {
        const distanceA = Vector3.distance(a.position, context.playerPosition.position);
        const distanceB = Vector3.distance(b.position, context.playerPosition.position);
        return distanceA - distanceB;
      })
      .slice(0, 3) // Select 3 closest assault bots
      .map(bot => bot.id);
  }
}
```

#### Portal Control Strategy
```typescript
class PortalControlStrategy implements Strategy {
  type = StrategyType.PORTAL_CONTROL;
  aggressionLevel = 0.6;
  coordinationLevel = 0.9;
  riskTolerance = 0.4;

  execute(context: TacticalContext): StrategyResult {
    const criticalPortals = this.identifyCriticalPortals(context);

    const objectives: TacticalObjective[] = criticalPortals.map(portal => ({
      type: ObjectiveType.SECURE_PORTAL,
      priority: this.calculatePortalPriority(portal, context),
      target: portal.position,
      assignedBots: this.assignPortalDefenders(portal, context),
      specialInstructions: {
        allowPlayerThrough: false,
        establishCrossfire: true,
        maintainLOS: true
      }
    }));

    return {
      objectives: objectives,
      formation: FormationType.DEFENSIVE_PERIMETER,
      coordinationPattern: CoordinationPattern.ZONE_CONTROL,
      fallbackPlan: this.createPortalFallback(context)
    };
  }

  private identifyCriticalPortals(context: TacticalContext): PortalInfo[] {
    return Array.from(context.portalStatus.values())
      .filter(portal => portal.isActive && portal.tacticalValue > 0.6)
      .sort((a, b) => b.tacticalValue - a.tacticalValue)
      .slice(0, 2); // Control top 2 most valuable portals
  }
}
```

## Threat Analysis System

### 1. Multi-Layer Threat Assessment
```typescript
class ThreatAnalysisSystem {
  private threatTracker: Map<EntityId, ThreatInfo>;
  private riskAssessment: RiskAssessmentEngine;
  private predictionModel: ThreatPredictionModel;

  interface ThreatInfo {
    entity: EntityId;
    threatLevel: ThreatLevel;
    lastSeen: number;
    position: Vector3;
    zone: ZoneId;

    // Behavioral Analysis
    aggressionPattern: AggressionPattern;
    movementPrediction: MovementPrediction;
    weaponCapability: WeaponCapability;
    tacticalPreference: TacticalPreference;

    // Risk Factors
    proximity: number;
    lineOfSight: boolean;
    escapeRoutes: EscapeRoute[];
    alliedSupport: number;

    // Temporal Factors
    engagementHistory: EngagementRecord[];
    averageSurvivalTime: number;
    killStreak: number;
  }

  public analyzeThreatLandscape(context: TacticalContext): ThreatAnalysis {
    const threats = this.identifyThreats(context);
    const riskMap = this.generateRiskMap(threats, context);
    const recommendations = this.generateTacticalRecommendations(threats, riskMap);

    return {
      threats: threats,
      overallThreatLevel: this.calculateOverallThreat(threats),
      riskMap: riskMap,
      recommendations: recommendations,
      priorityTargets: this.identifyPriorityTargets(threats),
      escapeRoutes: this.identifyEscapeRoutes(context),
      safezones: this.identifySafeZones(context, riskMap)
    };
  }

  private identifyThreats(context: TacticalContext): ThreatInfo[] {
    const threats: ThreatInfo[] = [];

    // Player as primary threat
    if (context.playerPosition) {
      const playerThreat = this.analyzePlayerThreat(context.playerPosition, context);
      threats.push(playerThreat);
    }

    // Environmental threats
    const environmentalThreats = this.analyzeEnvironmentalThreats(context);
    threats.push(...environmentalThreats);

    // Tactical disadvantages as threats
    const positionalThreats = this.analyzePositionalThreats(context);
    threats.push(...positionalThreats);

    return threats;
  }

  private analyzePlayerThreat(player: PlayerPosition, context: TacticalContext): ThreatInfo {
    const engagement = this.getLatestEngagement(player.id);

    return {
      entity: player.id,
      threatLevel: this.calculatePlayerThreatLevel(player, engagement),
      lastSeen: player.lastSeen,
      position: player.position,
      zone: player.zone,

      aggressionPattern: this.analyzePlayerAggression(engagement),
      movementPrediction: this.predictPlayerMovement(player, context),
      weaponCapability: this.assessPlayerWeapons(engagement),
      tacticalPreference: this.analyzePlayerTactics(engagement),

      proximity: this.calculateAverageProximity(player, context.allyPositions),
      lineOfSight: this.hasDirectLOS(player, context.allyPositions),
      escapeRoutes: this.findPlayerEscapeRoutes(player, context),
      alliedSupport: 0, // Player has no AI allies

      engagementHistory: this.getEngagementHistory(player.id),
      averageSurvivalTime: this.calculateAverageSurvivalTime(player.id),
      killStreak: player.currentKillStreak || 0
    };
  }
}
```

### 2. Flanking and Positioning System
```typescript
class FlankingSystem {
  private spatialAnalyzer: SpatialAnalyzer;
  private movementPredictor: MovementPredictor;
  private coordinationManager: CoordinationManager;

  interface FlankingPlan {
    primaryFlanker: BotId;
    supportFlankers: BotId[];
    distractionUnit: BotId;

    // Positioning
    approachRoutes: FlankingRoute[];
    convergencePoint: Vector3;
    fallbackPositions: Vector3[];

    // Timing
    coordinatedTime: number;
    approachDuration: number;
    windowOfOpportunity: number;

    // Success Metrics
    successProbability: number;
    riskLevel: RiskLevel;
    resourceCost: number;
  }

  public planFlankingManeuver(
    target: Vector3,
    targetZone: ZoneId,
    context: TacticalContext
  ): FlankingPlan {
    // Analyze target position and surroundings
    const targetAnalysis = this.analyzeTargetPosition(target, targetZone, context);

    // Identify optimal flanking positions
    const flankingPositions = this.identifyFlankingPositions(targetAnalysis, context);

    // Create multi-axis flanking approach
    const approachRoutes = this.planApproachRoutes(flankingPositions, context);

    // Assign roles and timing
    const roleAssignments = this.assignFlankingRoles(approachRoutes, context);

    // Calculate coordination timing
    const timing = this.calculateOptimalTiming(approachRoutes, roleAssignments);

    return {
      primaryFlanker: roleAssignments.primary,
      supportFlankers: roleAssignments.support,
      distractionUnit: roleAssignments.distraction,

      approachRoutes: approachRoutes,
      convergencePoint: this.calculateConvergencePoint(approachRoutes),
      fallbackPositions: this.identifyFallbackPositions(context),

      coordinatedTime: timing.convergenceTime,
      approachDuration: timing.maxApproachTime,
      windowOfOpportunity: timing.engagementWindow,

      successProbability: this.calculateSuccessProbability(targetAnalysis, approachRoutes),
      riskLevel: this.assessFlankingRisk(approachRoutes, context),
      resourceCost: this.calculateResourceCost(approachRoutes)
    };
  }

  private identifyFlankingPositions(
    targetAnalysis: TargetAnalysis,
    context: TacticalContext
  ): FlankingPosition[] {
    const positions: FlankingPosition[] = [];

    // Direct flanking positions (same zone)
    const localPositions = this.findLocalFlankingPositions(targetAnalysis);
    positions.push(...localPositions);

    // Portal-based flanking positions
    const portalPositions = this.findPortalFlankingPositions(
      targetAnalysis.position,
      targetAnalysis.zone,
      context
    );
    positions.push(...portalPositions);

    // Vertical flanking (if applicable)
    const verticalPositions = this.findVerticalFlankingPositions(targetAnalysis);
    positions.push(...verticalPositions);

    // Score and filter positions
    return positions
      .map(pos => ({
        ...pos,
        score: this.scoreFlankingPosition(pos, targetAnalysis, context)
      }))
      .filter(pos => pos.score > 0.3)
      .sort((a, b) => b.score - a.score);
  }

  private planApproachRoutes(
    positions: FlankingPosition[],
    context: TacticalContext
  ): FlankingRoute[] {
    return positions.slice(0, 3).map(position => {
      // Find available bots for this position
      const candidateBots = this.findCandidateBots(position, context);
      const selectedBot = this.selectOptimalBot(candidateBots, position);

      // Plan approach path
      const approachPath = this.planApproachPath(
        selectedBot.position,
        position.position,
        context
      );

      return {
        assignedBot: selectedBot.id,
        targetPosition: position.position,
        approachPath: approachPath,
        estimatedTime: approachPath.estimatedTime,
        stealthLevel: this.calculateStealthLevel(approachPath, context),
        coverAvailable: position.coverPoints.length > 0
      };
    });
  }
}
```

## Formation Management System

### 1. Dynamic Formation Controller
```typescript
class FormationManager {
  private formations: Map<FormationType, Formation>;
  private currentFormation: Formation | null = null;
  private formationState: FormationState;

  enum FormationType {
    ASSAULT_FORMATION,    // Aggressive advance
    DEFENSIVE_PERIMETER,  // Protective circle
    FLANKING_SPREAD,     // Wide dispersal
    PORTAL_CONTROL,      // Portal-focused positioning
    PURSUIT_FORMATION,   // High-speed chase
    AMBUSH_SETUP        // Concealed positioning
  }

  interface Formation {
    type: FormationType;
    positions: FormationPosition[];
    spacing: number;
    flexibility: number;
    movementSpeed: number;
    cohesionStrength: number;

    adaptToTerrain(zone: ZoneId): Formation;
    maintainFormation(bots: BotState[]): FormationCommand[];
    repositionForThreat(threat: Vector3): FormationCommand[];
  }

  public updateFormation(context: TacticalContext): FormationUpdate {
    const optimalFormation = this.selectOptimalFormation(context);

    if (this.shouldChangeFormation(optimalFormation)) {
      return this.transitionToFormation(optimalFormation, context);
    }

    return this.maintainCurrentFormation(context);
  }

  private selectOptimalFormation(context: TacticalContext): Formation {
    let bestFormation: Formation | null = null;
    let bestScore = -1;

    for (const [type, formation] of this.formations) {
      const score = this.evaluateFormation(formation, context);

      if (score > bestScore) {
        bestScore = score;
        bestFormation = formation;
      }
    }

    return bestFormation || this.formations.get(FormationType.DEFENSIVE_PERIMETER)!;
  }

  private evaluateFormation(formation: Formation, context: TacticalContext): number {
    let score = 0;

    // Tactical situation compatibility
    score += this.assessTacticalCompatibility(formation, context);

    // Terrain suitability
    score += this.assessTerrainSuitability(formation, context);

    // Threat response effectiveness
    score += this.assessThreatResponse(formation, context);

    // Resource efficiency
    score += this.assessResourceEfficiency(formation, context);

    // Coordination feasibility
    score += this.assessCoordinationFeasibility(formation, context);

    return score;
  }
}

// Specific Formation Implementations
class AssaultFormation implements Formation {
  type = FormationType.ASSAULT_FORMATION;
  spacing = 15; // Close spacing for mutual support
  flexibility = 0.7;
  movementSpeed = 0.9;
  cohesionStrength = 0.8;

  positions: FormationPosition[] = [
    { role: BotRole.ASSAULT, offset: Vector3.ZERO, priority: Priority.HIGH },
    { role: BotRole.ASSAULT, offset: new Vector3(-10, 0, -10), priority: Priority.HIGH },
    { role: BotRole.SUPPORT, offset: new Vector3(0, 0, -15), priority: Priority.MEDIUM },
    { role: BotRole.SCOUT, offset: new Vector3(15, 0, 0), priority: Priority.MEDIUM }
  ];

  adaptToTerrain(zone: ZoneId): Formation {
    const zoneInfo = Game.getZoneInfo(zone);

    if (zoneInfo.hasObstacles) {
      // Increase spacing to navigate around obstacles
      return new AssaultFormation({
        ...this,
        spacing: this.spacing * 1.5
      });
    }

    if (zoneInfo.hasPortals) {
      // Adjust formation for portal approaches
      return this.createPortalAwareFormation(zoneInfo.portals);
    }

    return this;
  }

  maintainFormation(bots: BotState[]): FormationCommand[] {
    const commands: FormationCommand[] = [];
    const leader = this.findFormationLeader(bots);

    if (!leader) return commands;

    for (const bot of bots) {
      if (bot.id === leader.id) continue;

      const targetPosition = this.calculateFormationPosition(bot, leader);
      const currentDistance = Vector3.distance(bot.position, targetPosition);

      if (currentDistance > this.spacing * 1.5) {
        commands.push({
          botId: bot.id,
          type: CommandType.MOVE_TO_FORMATION,
          targetPosition: targetPosition,
          urgency: this.calculateUrgency(currentDistance, this.spacing)
        });
      }
    }

    return commands;
  }
}
```

## Coordination and Communication

### 1. Team Coordination Hub
```typescript
class CoordinationHub {
  private communicationChannels: Map<BotId, CommunicationChannel>;
  private sharedKnowledge: SharedKnowledgeBase;
  private coordinationProtocols: CoordinationProtocol[];

  interface TeamCommunication {
    sender: BotId;
    recipients: BotId[];
    messageType: MessageType;
    content: any;
    priority: Priority;
    timestamp: number;
    acknowledgments: BotId[];
  }

  enum MessageType {
    THREAT_SPOTTED,
    TARGET_ACQUIRED,
    POSITION_COMPROMISED,
    REQUEST_SUPPORT,
    FORMATION_COMMAND,
    TACTICAL_UPDATE,
    RESOURCE_STATUS,
    PORTAL_STATUS
  }

  public coordinateTeamAction(action: TeamAction, context: TacticalContext): CoordinationResult {
    // Determine participating bots
    const participants = this.selectParticipants(action, context);

    // Create coordination plan
    const plan = this.createCoordinationPlan(action, participants);

    // Distribute instructions
    const instructions = this.distributeInstructions(plan, participants);

    // Set up monitoring
    this.setupExecutionMonitoring(plan);

    return {
      plan: plan,
      participants: participants,
      instructions: instructions,
      estimatedCompletion: plan.estimatedDuration,
      successProbability: plan.successProbability
    };
  }

  private createCoordinationPlan(
    action: TeamAction,
    participants: BotState[]
  ): CoordinationPlan {
    switch (action.type) {
      case TeamActionType.SYNCHRONIZED_ATTACK:
        return this.planSynchronizedAttack(action, participants);

      case TeamActionType.COORDINATED_FLANKING:
        return this.planCoordinatedFlanking(action, participants);

      case TeamActionType.ZONE_CONTROL:
        return this.planZoneControl(action, participants);

      case TeamActionType.TACTICAL_RETREAT:
        return this.planTacticalRetreat(action, participants);

      default:
        return this.planDefaultCoordination(action, participants);
    }
  }

  private planSynchronizedAttack(
    action: TeamAction,
    participants: BotState[]
  ): CoordinationPlan {
    const target = action.target;
    const attackPositions = this.calculateAttackPositions(target, participants);

    // Calculate convergence timing
    const convergenceTime = this.calculateConvergenceTime(attackPositions, participants);

    // Create synchronized timeline
    const timeline: CoordinationEvent[] = [
      {
        time: 0,
        type: EventType.MOVEMENT_START,
        participants: participants.map(p => p.id),
        description: "Begin movement to attack positions"
      },
      {
        time: convergenceTime - 2000, // 2 seconds before attack
        type: EventType.PREPARE_ATTACK,
        participants: participants.map(p => p.id),
        description: "Prepare weapons and aim"
      },
      {
        time: convergenceTime,
        type: EventType.SYNCHRONIZED_FIRE,
        participants: participants.map(p => p.id),
        description: "Begin coordinated attack"
      }
    ];

    return {
      id: this.generatePlanId(),
      type: action.type,
      timeline: timeline,
      estimatedDuration: convergenceTime + 5000,
      successProbability: this.calculateAttackSuccessProbability(attackPositions, target),
      fallbackPlan: this.createAttackFallback(participants, target)
    };
  }
}
```

## Performance Optimization for Tactical AI

### 1. Decision Caching and Throttling
```typescript
class TacticalPerformanceManager {
  private decisionCache: LRUCache<string, TacticalDecision>;
  private updateThrottler: UpdateThrottler;
  private complexityAnalyzer: ComplexityAnalyzer;

  private readonly TACTICAL_UPDATE_BUDGET_MS = 1.5; // 1.5ms per frame
  private readonly MAX_TACTICAL_UPDATES_PER_FRAME = 3;

  public optimizedTacticalUpdate(context: TacticalContext): TacticalUpdate {
    const startTime = performance.now();

    // Check cache first
    const cacheKey = this.generateContextKey(context);
    const cachedDecision = this.decisionCache.get(cacheKey);

    if (cachedDecision && this.isCacheValid(cachedDecision, context)) {
      return this.adaptCachedDecision(cachedDecision, context);
    }

    // Perform tactical analysis with budget constraints
    const analysis = this.performBudgetedAnalysis(context, startTime);

    // Cache result for future use
    this.cacheDecision(cacheKey, analysis);

    return analysis;
  }

  private performBudgetedAnalysis(
    context: TacticalContext,
    startTime: number
  ): TacticalUpdate {
    const remainingBudget = this.TACTICAL_UPDATE_BUDGET_MS - (performance.now() - startTime);

    if (remainingBudget < 0.5) {
      // Insufficient budget - return fast approximation
      return this.generateFastApproximation(context);
    }

    // Prioritize analysis components by importance
    const components = this.prioritizeAnalysisComponents(context);
    let analysis = new TacticalUpdate();

    for (const component of components) {
      const componentBudget = remainingBudget / components.length;

      if (performance.now() - startTime >= this.TACTICAL_UPDATE_BUDGET_MS) {
        break; // Budget exhausted
      }

      analysis = this.updateAnalysisComponent(analysis, component, componentBudget);
    }

    return analysis;
  }
}
```

This Tactical AI Architecture provides sophisticated strategic decision-making capabilities that enable AI bots to work as coordinated teams, adapt to player behavior, and execute complex tactical maneuvers while maintaining optimal performance for mobile platforms.