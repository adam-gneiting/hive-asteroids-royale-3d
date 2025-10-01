import { Vector3 } from 'three';
import {
  BotRole,
  BehavioralTreeNode,
  NodeResult,
  AIContext,
  Goal,
  GoalType,
  Portal,
  ThreatLevel,
  AlertLevel,
  CombatState,
  DifficultyLevel,
  ZoneId
} from '../../types/AITypes';

interface DecisionResult {
  action: string;
  targetPosition?: Vector3;
  parameters: Record<string, any>;
  priority: string;
  patrolZone?: ZoneId;
  adaptations?: Record<string, any>;
  behaviorWeights?: Record<string, number>;
  fallback?: boolean;
}

interface PortalEvaluation {
  tacticalAdvantage: number;
  riskAssessment: ThreatLevel;
  recommended: boolean;
  reasoning: string[];
}

interface FlankingPlan {
  selectedPortal: string;
  approach: Vector3[];
  timing: number;
  fallbackPlan: string;
  coordination?: boolean;
}

interface PortalCoordination {
  leadBot: string;
  sequence: Array<{ botId: string; delay: number; portal: string }>;
  timing: {
    totalDuration: number;
    windowStart: number;
    windowEnd: number;
  };
}

interface PlayerBehavior {
  preferredPortals: string[];
  combatStyle: 'aggressive' | 'defensive' | 'evasive';
  retreatPatterns: string[];
  averageEngagementTime: number;
}

interface PerformanceData {
  killDeathRatio: number;
  averageSurvivalTime: number;
  shotAccuracy: number;
}

interface DifficultyAdjustment {
  newDifficulty: DifficultyLevel;
  modifiers: {
    aggressionIncrease: number;
    coordinationImprovement: number;
    reactionTimeDecrease: number;
    accuracyBoost: number;
  };
}

interface BehaviorOutcome {
  action: string;
  success: boolean;
  damage: number;
  timeToComplete?: number;
  context?: string;
}

export class DecisionTreeManager {
  private behaviorWeights: Map<string, number> = new Map();
  private playerBehaviorModel: PlayerBehavior | null = null;
  private decisionCache: Map<string, DecisionResult> = new Map();
  private readonly CACHE_TTL = 5000; // 5 seconds

  constructor() {
    this.initializeDefaultWeights();
  }

  /**
   * Initialize default behavior weights
   */
  private initializeDefaultWeights(): void {
    this.behaviorWeights.set('direct_assault', 0.5);
    this.behaviorWeights.set('portal_flanking', 0.4);
    this.behaviorWeights.set('ambush', 0.3);
    this.behaviorWeights.set('retreat', 0.8);
    this.behaviorWeights.set('support_ally', 0.6);
    this.behaviorWeights.set('patrol', 0.7);
  }

  /**
   * Build decision tree based on bot role and difficulty
   */
  buildDecisionTree(role: BotRole, difficulty: DifficultyLevel): BehavioralTreeNode {
    const complexity = this.getDifficultyComplexity(difficulty);

    switch (role) {
      case BotRole.ASSAULT:
        return this.buildAssaultTree(complexity);
      case BotRole.SUPPORT:
        return this.buildSupportTree(complexity);
      case BotRole.SCOUT:
        return this.buildScoutTree(complexity);
      case BotRole.DEFENDER:
        return this.buildDefenderTree(complexity);
      default:
        return this.buildDefaultTree(complexity);
    }
  }

  /**
   * Get complexity level from difficulty
   */
  private getDifficultyComplexity(difficulty: DifficultyLevel): number {
    switch (difficulty) {
      case 'easy': return 1;
      case 'normal': return 2;
      case 'hard': return 3;
      case 'expert': return 4;
      default: return 2;
    }
  }

  /**
   * Build assault bot decision tree
   */
  private buildAssaultTree(complexity: number): BehavioralTreeNode {
    const emergencyBranch = this.createEmergencyBranch();
    const combatBranch = this.createCombatBranch(complexity);
    const patrolBranch = this.createPatrolBranch();
    const idleBranch = this.createIdleBranch();

    const children = [emergencyBranch, combatBranch, patrolBranch, idleBranch];

    // Add advanced behaviors for higher complexity
    if (complexity >= 3) {
      children.splice(2, 0, this.createFlankingBranch());
    }

    return {
      id: 'assault_root',
      type: 'composite',
      execute: (context: AIContext) => this.executeSelector(children, context),
      children
    };
  }

  /**
   * Build support bot decision tree
   */
  private buildSupportTree(complexity: number): BehavioralTreeNode {
    const emergencyBranch = this.createEmergencyBranch();
    const allySupport = this.createAllySupportBranch();
    const combatBranch = this.createSupportCombatBranch(complexity);
    const patrolBranch = this.createPatrolBranch();
    const idleBranch = this.createIdleBranch();

    return {
      id: 'support_root',
      type: 'composite',
      execute: (context: AIContext) => this.executeSelector([
        emergencyBranch, allySupport, combatBranch, patrolBranch, idleBranch
      ], context),
      children: [emergencyBranch, allySupport, combatBranch, patrolBranch, idleBranch]
    };
  }

  /**
   * Build scout bot decision tree
   */
  private buildScoutTree(complexity: number): BehavioralTreeNode {
    const emergencyBranch = this.createEmergencyBranch();
    const reconnaisanceBranch = this.createReconnaisanceBranch();
    const reportingBranch = this.createReportingBranch();
    const evasiveCombat = this.createEvasiveCombatBranch();
    const patrolBranch = this.createPatrolBranch();

    return {
      id: 'scout_root',
      type: 'composite',
      execute: (context: AIContext) => this.executeSelector([
        emergencyBranch, reconnaisanceBranch, reportingBranch, evasiveCombat, patrolBranch
      ], context),
      children: [emergencyBranch, reconnaisanceBranch, reportingBranch, evasiveCombat, patrolBranch]
    };
  }

  /**
   * Build defender bot decision tree
   */
  private buildDefenderTree(complexity: number): BehavioralTreeNode {
    const emergencyBranch = this.createEmergencyBranch();
    const defensePositioning = this.createDefensePositioningBranch();
    const areaDenial = this.createAreaDenialBranch();
    const combatBranch = this.createDefensiveCombatBranch();
    const patrolBranch = this.createPatrolBranch();

    return {
      id: 'defender_root',
      type: 'composite',
      execute: (context: AIContext) => this.executeSelector([
        emergencyBranch, defensePositioning, areaDenial, combatBranch, patrolBranch
      ], context),
      children: [emergencyBranch, defensePositioning, areaDenial, combatBranch, patrolBranch]
    };
  }

  /**
   * Build default decision tree
   */
  private buildDefaultTree(complexity: number): BehavioralTreeNode {
    return this.buildAssaultTree(complexity);
  }

  /**
   * Create emergency response branch
   */
  private createEmergencyBranch(): BehavioralTreeNode {
    return {
      id: 'emergency',
      type: 'condition',
      execute: (context: AIContext) => {
        const { botState } = context;

        if (botState.health <= 20) {
          return NodeResult.SUCCESS;
        }

        return NodeResult.FAILURE;
      },
      children: [
        {
          id: 'seek_cover',
          type: 'action',
          execute: (context: AIContext) => {
            // Implementation would set cover-seeking behavior
            return NodeResult.SUCCESS;
          }
        }
      ]
    };
  }

  /**
   * Create combat branch
   */
  private createCombatBranch(complexity: number): BehavioralTreeNode {
    const children = [
      {
        id: 'player_in_range',
        type: 'condition',
        execute: (context: AIContext) => {
          const distance = context.botState.position.distanceTo(
            context.botState.lastKnownPlayerPosition
          );
          return distance <= 30 ? NodeResult.SUCCESS : NodeResult.FAILURE;
        }
      },
      {
        id: 'engage_target',
        type: 'action',
        execute: (context: AIContext) => {
          // Implementation would handle target engagement
          return NodeResult.SUCCESS;
        }
      }
    ];

    // Add portal flanking for higher complexity
    if (complexity >= 3) {
      children.push({
        id: 'consider_portal_flanking',
        type: 'action',
        execute: (context: AIContext) => {
          const portalOpportunity = this.evaluatePortalFlankingOpportunity(context);
          return portalOpportunity ? NodeResult.SUCCESS : NodeResult.FAILURE;
        }
      });
    }

    return {
      id: 'combat',
      type: 'composite',
      execute: (context: AIContext) => this.executeSequence(children, context),
      children
    };
  }

  /**
   * Create patrol branch
   */
  private createPatrolBranch(): BehavioralTreeNode {
    return {
      id: 'patrol',
      type: 'action',
      execute: (context: AIContext) => {
        // Implementation would handle patrol behavior
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create idle branch
   */
  private createIdleBranch(): BehavioralTreeNode {
    return {
      id: 'idle',
      type: 'action',
      execute: (context: AIContext) => {
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create flanking branch for advanced assault behavior
   */
  private createFlankingBranch(): BehavioralTreeNode {
    return {
      id: 'flanking',
      type: 'composite',
      execute: (context: AIContext) => {
        if (this.shouldAttemptFlanking(context)) {
          return this.executeFlankingSequence(context);
        }
        return NodeResult.FAILURE;
      },
      children: []
    };
  }

  /**
   * Create ally support branch for support bots
   */
  private createAllySupportBranch(): BehavioralTreeNode {
    return {
      id: 'ally_support',
      type: 'action',
      execute: (context: AIContext) => {
        // Check if allies need support
        const alliesInDanger = this.findAlliesInDanger(context);
        return alliesInDanger.length > 0 ? NodeResult.SUCCESS : NodeResult.FAILURE;
      }
    };
  }

  /**
   * Create support-specific combat branch
   */
  private createSupportCombatBranch(complexity: number): BehavioralTreeNode {
    return {
      id: 'support_combat',
      type: 'action',
      execute: (context: AIContext) => {
        // Support combat focuses on providing covering fire and assistance
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create reconnaissance branch for scouts
   */
  private createReconnaisanceBranch(): BehavioralTreeNode {
    return {
      id: 'reconnaissance',
      type: 'action',
      execute: (context: AIContext) => {
        // Scout reconnaissance behavior
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create reporting branch for scouts
   */
  private createReportingBranch(): BehavioralTreeNode {
    return {
      id: 'reporting',
      type: 'action',
      execute: (context: AIContext) => {
        // Report findings to other bots
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create evasive combat branch for scouts
   */
  private createEvasiveCombatBranch(): BehavioralTreeNode {
    return {
      id: 'evasive_combat',
      type: 'action',
      execute: (context: AIContext) => {
        // Hit and run tactics
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create defense positioning branch for defenders
   */
  private createDefensePositioningBranch(): BehavioralTreeNode {
    return {
      id: 'defense_positioning',
      type: 'action',
      execute: (context: AIContext) => {
        // Position for optimal defense
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create area denial branch for defenders
   */
  private createAreaDenialBranch(): BehavioralTreeNode {
    return {
      id: 'area_denial',
      type: 'action',
      execute: (context: AIContext) => {
        // Control key areas and chokepoints
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Create defensive combat branch for defenders
   */
  private createDefensiveCombatBranch(): BehavioralTreeNode {
    return {
      id: 'defensive_combat',
      type: 'action',
      execute: (context: AIContext) => {
        // Defensive combat tactics
        return NodeResult.SUCCESS;
      }
    };
  }

  /**
   * Execute selector node (first successful child)
   */
  private executeSelector(children: BehavioralTreeNode[], context: AIContext): NodeResult {
    for (const child of children) {
      const result = child.execute(context);
      if (result === NodeResult.SUCCESS) {
        return NodeResult.SUCCESS;
      }
      if (result === NodeResult.RUNNING) {
        return NodeResult.RUNNING;
      }
    }
    return NodeResult.FAILURE;
  }

  /**
   * Execute sequence node (all children must succeed)
   */
  private executeSequence(children: BehavioralTreeNode[], context: AIContext): NodeResult {
    for (const child of children) {
      const result = child.execute(context);
      if (result === NodeResult.FAILURE) {
        return NodeResult.FAILURE;
      }
      if (result === NodeResult.RUNNING) {
        return NodeResult.RUNNING;
      }
    }
    return NodeResult.SUCCESS;
  }

  /**
   * Execute decision tree and return action
   */
  executeDecisionTree(tree: BehavioralTreeNode, context: AIContext): DecisionResult {
    try {
      // Validate context
      if (!this.validateContext(context)) {
        return this.getFallbackDecision();
      }

      // Check cache
      const cacheKey = this.generateContextKey(context);
      const cached = this.decisionCache.get(cacheKey);
      if (cached) {
        return cached;
      }

      // Execute tree
      const result = tree.execute(context);
      const decision = this.interpretResult(result, tree, context);

      // Cache result
      this.decisionCache.set(cacheKey, decision);

      return decision;
    } catch (error) {
      console.warn('Decision tree execution failed:', error);
      return this.getFallbackDecision();
    }
  }

  /**
   * Validate AI context
   */
  validateContext(context: AIContext): boolean {
    return !!(
      context &&
      context.botState &&
      context.playerState &&
      context.deltaTime > 0 &&
      context.deltaTime < 1
    );
  }

  /**
   * Generate cache key from context
   */
  private generateContextKey(context: AIContext): string {
    const { botState, playerState } = context;
    const key = [
      Math.round(botState.position.x / 5) * 5, // Quantize to 5m grid
      Math.round(botState.position.z / 5) * 5,
      botState.health > 50 ? 'healthy' : 'injured',
      botState.alertLevel,
      Math.round(playerState.position.x / 10) * 10, // Quantize player position
      Math.round(playerState.position.z / 10) * 10
    ].join('-');

    return key;
  }

  /**
   * Interpret tree execution result
   */
  private interpretResult(result: NodeResult, tree: BehavioralTreeNode, context: AIContext): DecisionResult {
    const { botState } = context;

    // Emergency response
    if (botState.health <= 20) {
      return {
        action: 'seek_cover',
        priority: 'emergency',
        parameters: { healthThreshold: 20 }
      };
    }

    // Combat engagement
    const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);
    if (playerDistance <= 30 && botState.alertLevel === AlertLevel.COMBAT) {
      return {
        action: 'engage_target',
        targetPosition: botState.lastKnownPlayerPosition,
        priority: 'high',
        parameters: { engagementRange: 30 }
      };
    }

    // Portal flanking consideration
    if (this.shouldConsiderPortalFlanking(context)) {
      return {
        action: 'flank_through_portal',
        priority: 'medium',
        parameters: { preferredPortals: botState.knownPortals.map(p => p.id) }
      };
    }

    // Default patrol
    return {
      action: 'patrol',
      patrolZone: botState.currentZone,
      priority: 'low',
      parameters: { patrolRadius: 25 }
    };
  }

  /**
   * Get fallback decision for error cases
   */
  private getFallbackDecision(): DecisionResult {
    return {
      action: 'idle',
      priority: 'low',
      parameters: {},
      fallback: true
    };
  }

  /**
   * Check if portal flanking should be considered
   */
  private shouldConsiderPortalFlanking(context: AIContext): boolean {
    const { botState } = context;

    return !!(
      botState.knownPortals.length > 0 &&
      botState.combatState === CombatState.ENGAGING &&
      this.behaviorWeights.get('portal_flanking')! > 0.5
    );
  }

  /**
   * Evaluate portal flanking opportunity
   */
  private evaluatePortalFlankingOpportunity(context: AIContext): boolean {
    const { botState } = context;

    for (const portal of botState.knownPortals) {
      if (portal.isActive && portal.threatLevel <= ThreatLevel.MEDIUM) {
        return true;
      }
    }

    return false;
  }

  /**
   * Check if flanking should be attempted
   */
  private shouldAttemptFlanking(context: AIContext): boolean {
    const { botState } = context;
    const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);

    return playerDistance > 15 && playerDistance < 60 && botState.alertLevel === AlertLevel.COMBAT;
  }

  /**
   * Execute flanking sequence
   */
  private executeFlankingSequence(context: AIContext): NodeResult {
    // Implementation would handle flanking logic
    return NodeResult.SUCCESS;
  }

  /**
   * Find allies in danger
   */
  private findAlliesInDanger(context: AIContext): string[] {
    // Implementation would identify allies needing support
    return [];
  }

  /**
   * Count behavior nodes in tree
   */
  countBehaviorNodes(tree: BehavioralTreeNode): number {
    let count = 1;
    if (tree.children) {
      for (const child of tree.children) {
        count += this.countBehaviorNodes(child);
      }
    }
    return count;
  }

  /**
   * Generate goals for specific bot role
   */
  generateGoalsForRole(role: BotRole, context: AIContext): Goal[] {
    const goals: Goal[] = [];

    switch (role) {
      case BotRole.SCOUT:
        goals.push(
          {
            id: 'patrol-1',
            type: GoalType.PATROL,
            priority: 3,
            parameters: { radius: 40 }
          },
          {
            id: 'investigate-1',
            type: GoalType.INVESTIGATE,
            priority: 2,
            parameters: { suspicious_activity: true }
          },
          {
            id: 'hunt-1',
            type: GoalType.HUNT_PLAYER,
            priority: 1,
            parameters: { engagement_range: 50 }
          }
        );
        break;

      case BotRole.ASSAULT:
        goals.push(
          {
            id: 'hunt-1',
            type: GoalType.HUNT_PLAYER,
            priority: 1,
            parameters: { aggressive: true }
          },
          {
            id: 'flank-1',
            type: GoalType.FLANK,
            priority: 2,
            parameters: { use_portals: true }
          }
        );
        break;

      // Add other roles as needed
    }

    return goals;
  }

  /**
   * Prioritize goals based on context
   */
  prioritizeGoals(goals: Goal[], context: AIContext): Goal[] {
    return goals.sort((a, b) => a.priority - b.priority);
  }

  /**
   * Update goal priority based on context
   */
  updateGoalPriority(goal: Goal, context: AIContext): Goal {
    const updatedGoal = { ...goal };

    if (goal.type === GoalType.HUNT_PLAYER) {
      const playerDistance = context.botState.position.distanceTo(
        context.botState.lastKnownPlayerPosition
      );

      if (playerDistance < 30) {
        updatedGoal.priority = Math.max(1, goal.priority - 1); // Increase priority
      }
    }

    return updatedGoal;
  }

  /**
   * Evaluate portal usage for tactical advantage
   */
  evaluatePortalUsage(portal: Portal, context: AIContext): PortalEvaluation {
    let tacticalAdvantage = 0.3; // Base advantage
    const reasoning: string[] = [];

    // Distance to player through portal
    const portalToPlayer = portal.position.distanceTo(context.botState.lastKnownPlayerPosition);
    if (portalToPlayer < 40) {
      tacticalAdvantage += 0.3;
      reasoning.push('Close to player position');
    }

    // Portal safety
    const riskAssessment = portal.threatLevel;
    if (portal.threatLevel === ThreatLevel.LOW) {
      tacticalAdvantage += 0.2;
      reasoning.push('Low threat level');
    }

    // Portal availability
    if (portal.isActive && portal.cooldownTime === 0) {
      tacticalAdvantage += 0.2;
      reasoning.push('Portal immediately available');
    }

    return {
      tacticalAdvantage: Math.min(1, tacticalAdvantage),
      riskAssessment,
      recommended: tacticalAdvantage > 0.5,
      reasoning
    };
  }

  /**
   * Plan portal flanking maneuver
   */
  planPortalFlanking(context: AIContext): FlankingPlan {
    const { botState } = context;
    const availablePortals = botState.knownPortals.filter(p => p.isActive);

    if (availablePortals.length === 0) {
      return {
        selectedPortal: '',
        approach: [],
        timing: 0,
        fallbackPlan: 'direct_assault'
      };
    }

    // Select best portal
    const bestPortal = availablePortals.reduce((best, current) => {
      const bestEval = this.evaluatePortalUsage(best, context);
      const currentEval = this.evaluatePortalUsage(current, context);
      return currentEval.tacticalAdvantage > bestEval.tacticalAdvantage ? current : best;
    });

    return {
      selectedPortal: bestPortal.id,
      approach: [botState.position, bestPortal.position],
      timing: 3000, // 3 second execution time
      fallbackPlan: 'direct_assault'
    };
  }

  /**
   * Coordinate portal usage among multiple bots
   */
  coordinatePortalUsage(botIds: string[], context: AIContext): PortalCoordination {
    return {
      leadBot: botIds[0],
      sequence: botIds.map((id, index) => ({
        botId: id,
        delay: index * 1000, // 1 second between each bot
        portal: context.botState.knownPortals[0]?.id || 'default'
      })),
      timing: {
        totalDuration: botIds.length * 1000,
        windowStart: Date.now() + 2000,
        windowEnd: Date.now() + 8000
      }
    };
  }

  /**
   * Learn from player behavior patterns
   */
  learnFromPlayerBehavior(behavior: PlayerBehavior): void {
    this.playerBehaviorModel = behavior;

    // Adjust behavior weights based on player patterns
    if (behavior.combatStyle === 'aggressive') {
      this.behaviorWeights.set('retreat', 0.9);
      this.behaviorWeights.set('ambush', 0.7);
    } else if (behavior.combatStyle === 'evasive') {
      this.behaviorWeights.set('portal_flanking', 0.8);
      this.behaviorWeights.set('direct_assault', 0.3);
    }
  }

  /**
   * Calculate difficulty adjustment based on player performance
   */
  calculateDifficultyAdjustment(performance: PerformanceData): DifficultyAdjustment {
    let newDifficulty: DifficultyLevel = 'normal';
    const modifiers = {
      aggressionIncrease: 0,
      coordinationImprovement: 0,
      reactionTimeDecrease: 0,
      accuracyBoost: 0
    };

    // Calculate performance score
    let score = 0;
    if (performance.killDeathRatio > 2.0) score += 1;
    if (performance.killDeathRatio > 3.0) score += 1;
    if (performance.averageSurvivalTime > 300000) score += 1; // 5 minutes
    if (performance.shotAccuracy > 0.7) score += 1;

    // Adjust difficulty
    switch (score) {
      case 0:
      case 1:
        newDifficulty = 'easy';
        break;
      case 2:
        newDifficulty = 'normal';
        break;
      case 3:
        newDifficulty = 'hard';
        modifiers.aggressionIncrease = 0.2;
        modifiers.coordinationImprovement = 0.3;
        break;
      case 4:
        newDifficulty = 'expert';
        modifiers.aggressionIncrease = 0.4;
        modifiers.coordinationImprovement = 0.5;
        modifiers.reactionTimeDecrease = 0.3;
        modifiers.accuracyBoost = 0.2;
        break;
    }

    return { newDifficulty, modifiers };
  }

  /**
   * Update behavior weights based on outcomes
   */
  updateBehaviorWeights(outcomes: BehaviorOutcome[]): void {
    const actionStats = new Map<string, { successes: number; total: number }>();

    // Analyze outcomes
    for (const outcome of outcomes) {
      const stats = actionStats.get(outcome.action) || { successes: 0, total: 0 };
      stats.total++;
      if (outcome.success) stats.successes++;
      actionStats.set(outcome.action, stats);
    }

    // Update weights based on success rates
    for (const [action, stats] of actionStats) {
      const successRate = stats.successes / stats.total;
      const currentWeight = this.behaviorWeights.get(action) || 0.5;

      // Adjust weight towards success rate
      const newWeight = currentWeight * 0.8 + successRate * 0.2;
      this.behaviorWeights.set(action, Math.max(0.1, Math.min(0.9, newWeight)));
    }
  }

  /**
   * Execute decision trees for multiple bots in batch
   */
  executeBatch(trees: BehavioralTreeNode[], contexts: AIContext[]): DecisionResult[] {
    const results: DecisionResult[] = [];

    for (let i = 0; i < trees.length; i++) {
      const result = this.executeDecisionTree(trees[i], contexts[i]);
      results.push(result);
    }

    return results;
  }
}