import { Vector3 } from 'three';
import { SpatialReasoningEngine } from './navigation/SpatialReasoningEngine';
import { PortalPathfindingManager } from './navigation/PortalPathfindingManager';
import { DecisionTreeManager } from './behavior/DecisionTreeManager';
import { StateTreeController } from './behavior/StateTreeController';
import { TacticalFlankingController } from './tactical/TacticalFlankingController';
import { AIUpdateScheduler } from './performance/AIUpdateScheduler';
import { LODBasedBehavior } from './performance/LODBasedBehavior';
import {
  BotState,
  BotRole,
  AIContext,
  Portal,
  ZoneId,
  ThreatLevel,
  AlertLevel,
  CombatState,
  DifficultyLevel,
  LODLevel,
  Goal,
  GoalType
} from '../types/AITypes';

interface AISystemConfig {
  maxBots: number;
  updateBudgetMs: number;
  enablePortalNavigation: boolean;
  enableTacticalFlanking: boolean;
  difficultyLevel: DifficultyLevel;
  performanceOptimization: boolean;
}

interface AISystemMetrics {
  activeBots: number;
  averageUpdateTime: number;
  memoryUsage: number;
  performanceScore: number;
  portalUsageRate: number;
  tacticalEffectiveness: number;
}

export class AIBotSystem {
  private spatialEngine: SpatialReasoningEngine;
  private pathfindingManager: PortalPathfindingManager;
  private decisionManager: DecisionTreeManager;
  private stateController: StateTreeController;
  private flankingController: TacticalFlankingController;
  private updateScheduler: AIUpdateScheduler;
  private lodBehavior: LODBasedBehavior;

  private activeBots: Map<string, BotState> = new Map();
  private playerState: any = null;
  private availablePortals: Portal[] = [];
  private systemConfig: AISystemConfig;

  // Performance tracking
  private frameStartTime = 0;
  private totalUpdateTime = 0;
  private frameCount = 0;

  constructor(config: Partial<AISystemConfig> = {}) {
    this.systemConfig = {
      maxBots: 15,
      updateBudgetMs: 2.0,
      enablePortalNavigation: true,
      enableTacticalFlanking: true,
      difficultyLevel: 'normal',
      performanceOptimization: true,
      ...config
    };

    this.initializeComponents();
  }

  /**
   * Initialize all AI system components
   */
  private initializeComponents(): void {
    this.spatialEngine = new SpatialReasoningEngine();
    this.pathfindingManager = new PortalPathfindingManager();
    this.decisionManager = new DecisionTreeManager();
    this.stateController = new StateTreeController();
    this.flankingController = new TacticalFlankingController();
    this.updateScheduler = new AIUpdateScheduler();
    this.lodBehavior = new LODBasedBehavior({
      enableSmoothing: this.systemConfig.performanceOptimization,
      transitionTime: 200,
      performanceThreshold: this.systemConfig.updateBudgetMs,
      adaptiveAdjustment: true
    });

    // Connect components
    this.connectComponents();
  }

  /**
   * Connect components for integrated functionality
   */
  private connectComponents(): void {
    // Set update callback for scheduler
    this.updateScheduler.setUpdateCallback((botId: string) => {
      this.updateBotAI(botId);
    });

    // Configure pathfinding with portals
    if (this.systemConfig.enablePortalNavigation) {
      this.pathfindingManager.initializePortalGraph(this.availablePortals);
    }
  }

  /**
   * Spawn a new AI bot
   */
  spawnBot(
    id: string,
    role: BotRole,
    position: Vector3,
    zoneId: ZoneId,
    config?: Partial<BotState>
  ): boolean {
    if (this.activeBots.size >= this.systemConfig.maxBots) {
      console.warn('Cannot spawn bot: maximum bot limit reached');
      return false;
    }

    const botState: BotState = {
      id,
      role,
      position: position.clone(),
      velocity: new Vector3(0, 0, 0),
      health: 100,
      energy: 100,
      alertLevel: AlertLevel.RELAXED,
      currentZone: zoneId,
      knownPortals: this.getPortalsForZone(zoneId),
      threatMap: new Map(),
      allyPositions: this.getAllyPositions(id),
      lastKnownPlayerPosition: this.playerState?.position || new Vector3(),
      combatState: CombatState.IDLE,
      lodLevel: LODLevel.MEDIUM,
      lastUpdateTime: Date.now(),
      ...config
    };

    // Register with all components
    this.activeBots.set(id, botState);
    this.updateScheduler.registerBot(botState);

    // Initialize bot state
    const initialState = this.stateController.initializeState(botState);
    this.stateController.updateState(initialState, this.createAIContext(botState));

    console.log(`AI Bot spawned: ${id} (${role}) at ${position.toArray()}`);
    return true;
  }

  /**
   * Despawn an AI bot
   */
  despawnBot(botId: string): boolean {
    if (!this.activeBots.has(botId)) {
      return false;
    }

    this.activeBots.delete(botId);
    console.log(`AI Bot despawned: ${botId}`);
    return true;
  }

  /**
   * Update player state for AI awareness
   */
  updatePlayerState(playerState: any): void {
    this.playerState = playerState;
    this.updateScheduler.setPlayerState(playerState);

    // Update last known player position for all bots
    for (const [, botState] of this.activeBots) {
      if (this.isPlayerVisible(botState, playerState)) {
        botState.lastKnownPlayerPosition = playerState.position.clone();
      }
    }
  }

  /**
   * Update portal information
   */
  updatePortals(portals: Portal[]): void {
    this.availablePortals = portals;
    this.spatialEngine.updatePortalGraph(portals);
    this.pathfindingManager.initializePortalGraph(portals);

    // Update known portals for bots based on their zones
    for (const [, botState] of this.activeBots) {
      botState.knownPortals = this.getPortalsForZone(botState.currentZone);
    }
  }

  /**
   * Main update loop for AI system
   */
  update(deltaTime: number): AISystemMetrics {
    this.frameStartTime = performance.now();

    try {
      // Update scheduler with time budget
      const updateResult = this.updateScheduler.updateWithBudget(
        this.systemConfig.updateBudgetMs,
        deltaTime
      );

      // Update performance metrics
      this.totalUpdateTime += updateResult.frameTime;
      this.frameCount++;

      // Adaptive performance adjustment
      if (this.systemConfig.performanceOptimization) {
        this.adaptPerformance(updateResult);
      }

      return this.calculateMetrics(updateResult);
    } catch (error) {
      console.error('AI System update failed:', error);
      return this.getEmptyMetrics();
    }
  }

  /**
   * Update individual bot AI
   */
  private updateBotAI(botId: string): void {
    const botState = this.activeBots.get(botId);
    if (!botState) return;

    try {
      // Create AI context
      const context = this.createAIContext(botState);

      // Update bot state first
      this.updateBotState(botState, context);

      // Get current state from state controller
      const currentState = this.stateController.initializeState(botState);
      const newState = this.stateController.updateState(currentState, context);

      // Build and execute decision tree
      const decisionTree = this.decisionManager.buildDecisionTree(
        botState.role,
        this.systemConfig.difficultyLevel
      );

      // Apply LOD-based behavior modifications
      const optimizedTree = this.lodBehavior.applyLODBehavior(decisionTree, context);

      // Execute decision tree
      const decision = this.decisionManager.executeDecisionTree(optimizedTree, context);

      // Handle decision result
      this.handleDecisionResult(botState, decision, context);

      // Update spatial reasoning
      this.updateSpatialReasoning(botState, context);

      // Handle tactical flanking if enabled
      if (this.systemConfig.enableTacticalFlanking) {
        this.updateTacticalBehavior(botState, context);
      }

    } catch (error) {
      console.warn(`Bot AI update failed for ${botId}:`, error);
    }
  }

  /**
   * Update bot state based on context
   */
  private updateBotState(botState: BotState, context: AIContext): void {
    // Update alert level based on player proximity
    if (this.playerState) {
      const playerDistance = botState.position.distanceTo(this.playerState.position);

      if (playerDistance < 20) {
        botState.alertLevel = AlertLevel.COMBAT;
        botState.combatState = CombatState.ENGAGING;
      } else if (playerDistance < 50) {
        botState.alertLevel = AlertLevel.ALERT;
        botState.combatState = CombatState.INVESTIGATING;
      } else {
        botState.alertLevel = AlertLevel.RELAXED;
        botState.combatState = CombatState.PATROLLING;
      }
    }

    // Update ally positions
    botState.allyPositions = this.getAllyPositions(botState.id);

    // Update threat map
    this.updateThreatMap(botState, context);
  }

  /**
   * Create AI context for bot decision making
   */
  private createAIContext(botState: BotState): AIContext {
    return {
      botState,
      playerState: this.playerState,
      portalManager: this.pathfindingManager,
      navigator: this.pathfindingManager,
      spatialEngine: this.spatialEngine,
      gameState: {
        difficulty: this.systemConfig.difficultyLevel,
        timeElapsed: Date.now() - this.frameStartTime
      },
      deltaTime: 0.016 // Approximate delta time
    };
  }

  /**
   * Handle decision tree result
   */
  private handleDecisionResult(botState: BotState, decision: any, context: AIContext): void {
    switch (decision.action) {
      case 'engage_target':
        this.handleEngageTarget(botState, decision, context);
        break;

      case 'patrol':
        this.handlePatrol(botState, decision, context);
        break;

      case 'flank_through_portal':
        this.handlePortalFlanking(botState, decision, context);
        break;

      case 'seek_cover':
        this.handleSeekCover(botState, decision, context);
        break;

      default:
        // Default idle behavior
        break;
    }
  }

  /**
   * Update spatial reasoning for bot
   */
  private updateSpatialReasoning(botState: BotState, context: AIContext): void {
    // Update threat map
    if (this.playerState) {
      const threats = [{
        position: this.playerState.position,
        strength: 0.8,
        type: 'player' as const,
        lastSeen: Date.now()
      }];

      botState.threatMap = this.spatialEngine.generateThreatMap(
        botState.currentZone,
        this.playerState.position,
        threats
      );
    }

    // Analyze formation if in squad
    if (botState.allyPositions.length > 0) {
      const formationCenter = this.calculateFormationCenter(botState);
      const members = botState.allyPositions.map(pos => ({ position: pos, role: botState.role }));

      const coherence = this.spatialEngine.analyzeFormationCoherence(
        formationCenter,
        members,
        botState.knownPortals
      );

      // Apply formation adjustments if needed
      if (coherence.cohesionScore < 0.6) {
        // Implement formation adjustment logic
      }
    }
  }

  /**
   * Update tactical behavior
   */
  private updateTacticalBehavior(botState: BotState, context: AIContext): void {
    if (botState.combatState === CombatState.ENGAGING) {
      // Analyze flanking opportunities
      const opportunities = this.flankingController.analyzeFlankingOpportunities(context);

      if (opportunities.length > 0 && opportunities[0].effectiveness > 0.6) {
        // Execute best flanking opportunity
        const bestOpportunity = opportunities[0];

        if (bestOpportunity.type === 'portal' && bestOpportunity.portal) {
          // Plan portal flanking sequence
          const plan = this.flankingController.planPortalFlankingSequence(
            botState.currentZone,
            bestOpportunity.portal.targetZone,
            context
          );

          // Execute flanking plan
          this.executeFlankingPlan(botState, plan, context);
        }
      }
    }
  }

  /**
   * Adapt performance based on update results
   */
  private adaptPerformance(updateResult: any): void {
    if (updateResult.budgetUsed > this.systemConfig.updateBudgetMs * 1.2) {
      // Performance issues detected
      this.updateScheduler.recordFrameOverrun(updateResult.budgetUsed - this.systemConfig.updateBudgetMs);
      this.updateScheduler.adaptToPerformance();

      // Reduce bot count if necessary
      if (this.activeBots.size > 10) {
        const lowPriorityBots = Array.from(this.activeBots.keys())
          .filter(id => this.updateScheduler.getBotPriority(id) < 0.3)
          .slice(0, 2);

        for (const botId of lowPriorityBots) {
          this.despawnBot(botId);
        }
      }
    }
  }

  /**
   * Calculate system metrics
   */
  private calculateMetrics(updateResult: any): AISystemMetrics {
    const averageUpdateTime = this.frameCount > 0 ? this.totalUpdateTime / this.frameCount : 0;
    const memoryUsage = this.updateScheduler.getTotalMemoryUsage();

    // Calculate portal usage rate
    let portalUsageCount = 0;
    for (const [, botState] of this.activeBots) {
      if (botState.combatState === CombatState.FLANKING) {
        portalUsageCount++;
      }
    }

    const portalUsageRate = this.activeBots.size > 0 ? portalUsageCount / this.activeBots.size : 0;

    // Performance score (0-1, higher is better)
    const performanceScore = Math.max(0, 1 - (averageUpdateTime / this.systemConfig.updateBudgetMs));

    return {
      activeBots: this.activeBots.size,
      averageUpdateTime,
      memoryUsage,
      performanceScore,
      portalUsageRate,
      tacticalEffectiveness: 0.7 // Placeholder
    };
  }

  /**
   * Get empty metrics for error cases
   */
  private getEmptyMetrics(): AISystemMetrics {
    return {
      activeBots: 0,
      averageUpdateTime: 0,
      memoryUsage: 0,
      performanceScore: 0,
      portalUsageRate: 0,
      tacticalEffectiveness: 0
    };
  }

  // Helper methods

  private getPortalsForZone(zoneId: ZoneId): Portal[] {
    return this.availablePortals.filter(portal => portal.sourceZone === zoneId);
  }

  private getAllyPositions(botId: string): Vector3[] {
    const positions: Vector3[] = [];
    for (const [id, botState] of this.activeBots) {
      if (id !== botId) {
        positions.push(botState.position.clone());
      }
    }
    return positions;
  }

  private isPlayerVisible(botState: BotState, playerState: any): boolean {
    const distance = botState.position.distanceTo(playerState.position);
    const sameZone = botState.currentZone === playerState.currentZone;
    return distance < 100 && sameZone; // Simple visibility check
  }

  private updateThreatMap(botState: BotState, context: AIContext): void {
    // Update threat map based on recent observations
    if (this.playerState) {
      const key = `${Math.round(this.playerState.position.x)},${Math.round(this.playerState.position.z)}`;
      botState.threatMap.set(key, 0.8);
    }
  }

  private calculateFormationCenter(botState: BotState): Vector3 {
    if (botState.allyPositions.length === 0) {
      return botState.position.clone();
    }

    const center = new Vector3();
    for (const pos of botState.allyPositions) {
      center.add(pos);
    }
    center.add(botState.position);
    center.divideScalar(botState.allyPositions.length + 1);

    return center;
  }

  private handleEngageTarget(botState: BotState, decision: any, context: AIContext): void {
    // Move toward target and attack
    botState.combatState = CombatState.ENGAGING;
  }

  private handlePatrol(botState: BotState, decision: any, context: AIContext): void {
    // Execute patrol behavior
    botState.combatState = CombatState.PATROLLING;
  }

  private handlePortalFlanking(botState: BotState, decision: any, context: AIContext): void {
    // Execute portal flanking maneuver
    botState.combatState = CombatState.FLANKING;
  }

  private handleSeekCover(botState: BotState, decision: any, context: AIContext): void {
    // Find and move to cover
    botState.combatState = CombatState.RETREATING;
  }

  private executeFlankingPlan(botState: BotState, plan: any, context: AIContext): void {
    // Execute the flanking plan
    botState.combatState = CombatState.FLANKING;
  }

  // Public API methods

  /**
   * Get system configuration
   */
  getConfig(): AISystemConfig {
    return { ...this.systemConfig };
  }

  /**
   * Update system configuration
   */
  updateConfig(config: Partial<AISystemConfig>): void {
    this.systemConfig = { ...this.systemConfig, ...config };
  }

  /**
   * Get bot state
   */
  getBotState(botId: string): BotState | undefined {
    return this.activeBots.get(botId);
  }

  /**
   * Get all active bots
   */
  getActiveBots(): Map<string, BotState> {
    return new Map(this.activeBots);
  }

  /**
   * Get system performance metrics
   */
  getSystemMetrics(): AISystemMetrics {
    return this.calculateMetrics({ budgetUsed: 0, frameTime: 0 });
  }

  /**
   * Force bot to specific state
   */
  setBotState(botId: string, state: Partial<BotState>): boolean {
    const botState = this.activeBots.get(botId);
    if (!botState) return false;

    Object.assign(botState, state);
    this.activeBots.set(botId, botState);
    return true;
  }

  /**
   * Get system status
   */
  getSystemStatus(): any {
    return {
      isRunning: true,
      activeBots: this.activeBots.size,
      maxBots: this.systemConfig.maxBots,
      performanceOptimization: this.systemConfig.performanceOptimization,
      portalNavigation: this.systemConfig.enablePortalNavigation,
      tacticalFlanking: this.systemConfig.enableTacticalFlanking
    };
  }

  /**
   * Shutdown AI system
   */
  shutdown(): void {
    this.activeBots.clear();
    console.log('AI Bot System shutdown complete');
  }
}