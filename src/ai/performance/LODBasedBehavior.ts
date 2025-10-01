import { Vector3 } from 'three';
import {
  BotState,
  LODLevel,
  AIContext,
  BehavioralTreeNode,
  NodeResult,
  AlertLevel,
  CombatState
} from '../../types/AITypes';

interface LODBehaviorConfig {
  enableSmoothing: boolean;
  transitionTime: number;
  performanceThreshold: number;
  adaptiveAdjustment: boolean;
}

interface BehaviorComplexity {
  pathfinding: 'simple' | 'medium' | 'complex';
  decisionMaking: 'basic' | 'intermediate' | 'advanced';
  spatialAwareness: 'limited' | 'normal' | 'enhanced';
  coordination: 'none' | 'basic' | 'full';
}

interface LODTransitionState {
  inTransition: boolean;
  fromLOD: LODLevel;
  toLOD: LODLevel;
  startTime: number;
  progress: number;
}

interface PerformanceProfile {
  averageUpdateTime: number;
  memoryUsage: number;
  complexityRating: number;
  adaptationFactor: number;
}

export class LODBasedBehavior {
  private lodConfigs: Map<LODLevel, BehaviorComplexity> = new Map();
  private transitionStates: Map<string, LODTransitionState> = new Map();
  private performanceProfiles: Map<string, PerformanceProfile> = new Map();
  private config: LODBehaviorConfig;

  constructor(config?: Partial<LODBehaviorConfig>) {
    this.config = {
      enableSmoothing: true,
      transitionTime: 200, // 200ms transition
      performanceThreshold: 2.0, // 2ms update threshold
      adaptiveAdjustment: true,
      ...config
    };

    this.initializeLODConfigs();
  }

  /**
   * Initialize LOD behavior configurations
   */
  private initializeLODConfigs(): void {
    // High LOD - Full complexity
    this.lodConfigs.set(LODLevel.HIGH, {
      pathfinding: 'complex',
      decisionMaking: 'advanced',
      spatialAwareness: 'enhanced',
      coordination: 'full'
    });

    // Medium LOD - Reduced complexity
    this.lodConfigs.set(LODLevel.MEDIUM, {
      pathfinding: 'medium',
      decisionMaking: 'intermediate',
      spatialAwareness: 'normal',
      coordination: 'basic'
    });

    // Low LOD - Simplified behavior
    this.lodConfigs.set(LODLevel.LOW, {
      pathfinding: 'simple',
      decisionMaking: 'basic',
      spatialAwareness: 'limited',
      coordination: 'none'
    });

    // Culled LOD - Minimal processing
    this.lodConfigs.set(LODLevel.CULLED, {
      pathfinding: 'simple',
      decisionMaking: 'basic',
      spatialAwareness: 'limited',
      coordination: 'none'
    });
  }

  /**
   * Apply LOD-based behavior modifications to decision tree
   */
  applyLODBehavior(
    behaviorTree: BehavioralTreeNode,
    context: AIContext
  ): BehavioralTreeNode {
    const { botState } = context;
    const lodLevel = botState.lodLevel || LODLevel.MEDIUM;

    // Check if in transition
    const transitionState = this.transitionStates.get(botState.id);
    if (transitionState?.inTransition) {
      return this.applyTransitionBehavior(behaviorTree, transitionState, context);
    }

    // Apply LOD-specific modifications
    return this.modifyBehaviorForLOD(behaviorTree, lodLevel, context);
  }

  /**
   * Modify behavior tree based on LOD level
   */
  private modifyBehaviorForLOD(
    tree: BehavioralTreeNode,
    lodLevel: LODLevel,
    context: AIContext
  ): BehavioralTreeNode {
    const config = this.lodConfigs.get(lodLevel)!;

    const modifiedTree: BehavioralTreeNode = {
      ...tree,
      execute: (context: AIContext) => this.executeLODOptimizedBehavior(tree, config, context),
      children: tree.children?.map(child => this.modifyBehaviorForLOD(child, lodLevel, context))
    };

    return modifiedTree;
  }

  /**
   * Execute LOD-optimized behavior
   */
  private executeLODOptimizedBehavior(
    originalTree: BehavioralTreeNode,
    config: BehaviorComplexity,
    context: AIContext
  ): NodeResult {
    const startTime = performance.now();

    try {
      // Simplify behavior based on config
      const result = this.executeSimplifiedBehavior(originalTree, config, context);

      // Track performance
      const executionTime = performance.now() - startTime;
      this.updatePerformanceProfile(context.botState.id, executionTime);

      return result;
    } catch (error) {
      console.warn('LOD behavior execution failed:', error);
      return NodeResult.FAILURE;
    }
  }

  /**
   * Execute simplified behavior based on complexity settings
   */
  private executeSimplifiedBehavior(
    tree: BehavioralTreeNode,
    config: BehaviorComplexity,
    context: AIContext
  ): NodeResult {
    const { botState } = context;

    // Simplify based on behavior type
    switch (tree.id) {
      case 'pathfinding':
        return this.executeSimplifiedPathfinding(config.pathfinding, context);

      case 'decision_making':
        return this.executeSimplifiedDecisionMaking(config.decisionMaking, context);

      case 'spatial_awareness':
        return this.executeSimplifiedSpatialAwareness(config.spatialAwareness, context);

      case 'coordination':
        return this.executeSimplifiedCoordination(config.coordination, context);

      default:
        // For other nodes, use original execution or simplified version
        if (config.decisionMaking === 'basic') {
          return this.executeBasicBehavior(tree, context);
        }
        return tree.execute(context);
    }
  }

  /**
   * Execute simplified pathfinding
   */
  private executeSimplifiedPathfinding(
    complexity: 'simple' | 'medium' | 'complex',
    context: AIContext
  ): NodeResult {
    const { botState } = context;

    switch (complexity) {
      case 'simple':
        // Direct line movement with basic obstacle avoidance
        return this.executeDirectMovement(botState, context);

      case 'medium':
        // Simple A* with reduced search depth
        return this.executeReducedPathfinding(botState, context);

      case 'complex':
        // Full pathfinding with portal consideration
        return this.executeComplexPathfinding(botState, context);

      default:
        return NodeResult.SUCCESS;
    }
  }

  /**
   * Execute simplified decision making
   */
  private executeSimplifiedDecisionMaking(
    complexity: 'basic' | 'intermediate' | 'advanced',
    context: AIContext
  ): NodeResult {
    const { botState } = context;

    switch (complexity) {
      case 'basic':
        // Simple state-based decisions
        return this.executeBasicDecisions(botState, context);

      case 'intermediate':
        // Reduced decision tree depth
        return this.executeIntermediateDecisions(botState, context);

      case 'advanced':
        // Full decision tree with all considerations
        return this.executeAdvancedDecisions(botState, context);

      default:
        return NodeResult.SUCCESS;
    }
  }

  /**
   * Execute simplified spatial awareness
   */
  private executeSimplifiedSpatialAwareness(
    complexity: 'limited' | 'normal' | 'enhanced',
    context: AIContext
  ): NodeResult {
    const { botState } = context;

    switch (complexity) {
      case 'limited':
        // Only immediate proximity awareness
        return this.executeLimitedAwareness(botState, context);

      case 'normal':
        // Standard awareness radius
        return this.executeNormalAwareness(botState, context);

      case 'enhanced':
        // Full spatial analysis
        return this.executeEnhancedAwareness(botState, context);

      default:
        return NodeResult.SUCCESS;
    }
  }

  /**
   * Execute simplified coordination
   */
  private executeSimplifiedCoordination(
    complexity: 'none' | 'basic' | 'full',
    context: AIContext
  ): NodeResult {
    const { botState } = context;

    switch (complexity) {
      case 'none':
        // No coordination, independent behavior
        return NodeResult.SUCCESS;

      case 'basic':
        // Simple ally position awareness
        return this.executeBasicCoordination(botState, context);

      case 'full':
        // Full squad coordination
        return this.executeFullCoordination(botState, context);

      default:
        return NodeResult.SUCCESS;
    }
  }

  /**
   * Start LOD transition
   */
  startLODTransition(botId: string, fromLOD: LODLevel, toLOD: LODLevel): void {
    if (!this.config.enableSmoothing) {
      // Immediate transition
      return;
    }

    this.transitionStates.set(botId, {
      inTransition: true,
      fromLOD,
      toLOD,
      startTime: Date.now(),
      progress: 0
    });

    // Schedule transition completion
    setTimeout(() => {
      this.completeLODTransition(botId);
    }, this.config.transitionTime);
  }

  /**
   * Complete LOD transition
   */
  private completeLODTransition(botId: string): void {
    this.transitionStates.delete(botId);
  }

  /**
   * Apply transition behavior (blend between LOD levels)
   */
  private applyTransitionBehavior(
    tree: BehavioralTreeNode,
    transitionState: LODTransitionState,
    context: AIContext
  ): BehavioralTreeNode {
    const progress = Math.min(1, (Date.now() - transitionState.startTime) / this.config.transitionTime);
    transitionState.progress = progress;

    // Blend between behaviors
    const fromConfig = this.lodConfigs.get(transitionState.fromLOD)!;
    const toConfig = this.lodConfigs.get(transitionState.toLOD)!;

    const blendedConfig = this.blendBehaviorConfigs(fromConfig, toConfig, progress);

    return this.modifyBehaviorForLOD(tree, transitionState.toLOD, context);
  }

  /**
   * Blend behavior configurations during transition
   */
  private blendBehaviorConfigs(
    from: BehaviorComplexity,
    to: BehaviorComplexity,
    progress: number
  ): BehaviorComplexity {
    // Simplified blending - in real implementation would interpolate complexity
    return progress > 0.5 ? to : from;
  }

  /**
   * Update performance profile for adaptive behavior
   */
  private updatePerformanceProfile(botId: string, executionTime: number): void {
    if (!this.config.adaptiveAdjustment) return;

    const profile = this.performanceProfiles.get(botId) || {
      averageUpdateTime: 0,
      memoryUsage: 0,
      complexityRating: 1.0,
      adaptationFactor: 1.0
    };

    // Update average execution time
    profile.averageUpdateTime = profile.averageUpdateTime * 0.9 + executionTime * 0.1;

    // Adjust complexity rating based on performance
    if (profile.averageUpdateTime > this.config.performanceThreshold) {
      profile.complexityRating = Math.max(0.5, profile.complexityRating - 0.1);
      profile.adaptationFactor = Math.max(0.5, profile.adaptationFactor - 0.05);
    } else if (profile.averageUpdateTime < this.config.performanceThreshold * 0.5) {
      profile.complexityRating = Math.min(1.0, profile.complexityRating + 0.05);
      profile.adaptationFactor = Math.min(1.0, profile.adaptationFactor + 0.02);
    }

    this.performanceProfiles.set(botId, profile);
  }

  /**
   * Get recommended LOD level based on performance
   */
  getRecommendedLOD(botId: string, currentLOD: LODLevel): LODLevel {
    const profile = this.performanceProfiles.get(botId);
    if (!profile) return currentLOD;

    // Recommend LOD reduction if performance is poor
    if (profile.averageUpdateTime > this.config.performanceThreshold * 1.5) {
      return Math.min(LODLevel.CULLED, currentLOD + 1);
    }

    // Recommend LOD increase if performance is good
    if (profile.averageUpdateTime < this.config.performanceThreshold * 0.3) {
      return Math.max(LODLevel.HIGH, currentLOD - 1);
    }

    return currentLOD;
  }

  /**
   * Get behavior complexity for LOD level
   */
  getBehaviorComplexity(lodLevel: LODLevel): BehaviorComplexity | undefined {
    return this.lodConfigs.get(lodLevel);
  }

  /**
   * Set behavior complexity for LOD level
   */
  setBehaviorComplexity(lodLevel: LODLevel, complexity: BehaviorComplexity): void {
    this.lodConfigs.set(lodLevel, complexity);
  }

  /**
   * Get performance profile for bot
   */
  getPerformanceProfile(botId: string): PerformanceProfile | undefined {
    return this.performanceProfiles.get(botId);
  }

  /**
   * Check if bot is in LOD transition
   */
  isInTransition(botId: string): boolean {
    const state = this.transitionStates.get(botId);
    return state?.inTransition || false;
  }

  // Private implementation methods for simplified behaviors

  private executeDirectMovement(botState: BotState, context: AIContext): NodeResult {
    // Simple direct movement toward target
    return NodeResult.SUCCESS;
  }

  private executeReducedPathfinding(botState: BotState, context: AIContext): NodeResult {
    // A* with reduced search depth
    return NodeResult.SUCCESS;
  }

  private executeComplexPathfinding(botState: BotState, context: AIContext): NodeResult {
    // Full pathfinding with portal awareness
    return NodeResult.SUCCESS;
  }

  private executeBasicDecisions(botState: BotState, context: AIContext): NodeResult {
    // Simple state machine: patrol, chase, attack
    if (botState.alertLevel === AlertLevel.COMBAT) {
      return NodeResult.SUCCESS; // Attack
    } else if (botState.alertLevel === AlertLevel.ALERT) {
      return NodeResult.SUCCESS; // Chase
    }
    return NodeResult.SUCCESS; // Patrol
  }

  private executeIntermediateDecisions(botState: BotState, context: AIContext): NodeResult {
    // Moderate decision tree with basic considerations
    return NodeResult.SUCCESS;
  }

  private executeAdvancedDecisions(botState: BotState, context: AIContext): NodeResult {
    // Full decision tree with all factors
    return NodeResult.SUCCESS;
  }

  private executeLimitedAwareness(botState: BotState, context: AIContext): NodeResult {
    // Only check immediate 10m radius
    return NodeResult.SUCCESS;
  }

  private executeNormalAwareness(botState: BotState, context: AIContext): NodeResult {
    // Standard 30m awareness radius
    return NodeResult.SUCCESS;
  }

  private executeEnhancedAwareness(botState: BotState, context: AIContext): NodeResult {
    // Full spatial analysis with prediction
    return NodeResult.SUCCESS;
  }

  private executeBasicCoordination(botState: BotState, context: AIContext): NodeResult {
    // Simple ally position awareness
    return NodeResult.SUCCESS;
  }

  private executeFullCoordination(botState: BotState, context: AIContext): NodeResult {
    // Complete squad coordination
    return NodeResult.SUCCESS;
  }

  private executeBasicBehavior(tree: BehavioralTreeNode, context: AIContext): NodeResult {
    // Simplified version of any behavior
    return NodeResult.SUCCESS;
  }
}