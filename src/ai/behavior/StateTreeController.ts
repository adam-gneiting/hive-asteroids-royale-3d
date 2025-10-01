import { Vector3 } from 'three';
import {
  BotState,
  AIContext,
  Portal,
  AlertLevel,
  CombatState,
  ThreatLevel,
  ZoneId
} from '../../types/AITypes';

interface StateData {
  currentState: string;
  stateHistory: string[];
  stateData: Map<string, any>;
}

interface StateConditionResult {
  shouldTransition: boolean;
  targetState?: string;
  priority?: string;
  urgency?: string;
  confidence: number;
}

interface StateActions {
  primaryAction: string;
  targetPosition?: Vector3;
  portalId?: string;
  urgency?: string;
  parameters: Record<string, any>;
}

interface PortalUsageHistory {
  totalUsages: number;
  successfulUsages: number;
  lastUsageTime: number;
  averageDuration: number;
  purposes: string[];
}

interface StateTransitionPatterns {
  commonSequences: string[][];
  successRates: Map<string, number>;
  averageDurations: Map<string, number>;
}

interface SquadSynchronization {
  ready: boolean;
  countdown: number;
  participants: string[];
  coordinationData: Map<string, any>;
}

interface StateSequenceRecommendation {
  sequence: string[];
  confidence: number;
  averageSuccessRate: number;
  estimatedDuration: number;
}

export class StateTreeController {
  private stateTransitionCooldowns: Map<string, number> = new Map();
  private portalUsageHistory: Map<string, Map<string, PortalUsageHistory>> = new Map();
  private statePatterns: Map<string, StateTransitionPatterns> = new Map();
  private stateOutcomes: Map<string, Array<{ success: boolean; duration: number; timestamp: number }>> = new Map();
  private evaluationCache: Map<string, { result: StateConditionResult; timestamp: number }> = new Map();
  private squadCoordination: Map<string, SquadSynchronization> = new Map();

  private readonly STATE_TRANSITION_COOLDOWN = 2000; // 2 seconds
  private readonly CACHE_TTL = 1000; // 1 second
  private readonly MAX_HISTORY_LENGTH = 50;

  private readonly BASE_STATE_DURATIONS = new Map([
    ['patrol', 30000],
    ['combat', 15000],
    ['portal_approach', 5000],
    ['portal_transition', 3000],
    ['portal_flanking', 10000],
    ['portal_escape', 8000],
    ['squad_formation', 20000],
    ['coordinated_portal_assault', 25000]
  ]);

  /**
   * Initialize bot state
   */
  initializeState(botState: BotState): StateData {
    return {
      currentState: 'patrol',
      stateHistory: ['patrol'],
      stateData: new Map([
        ['initTime', Date.now()],
        ['patrolCenter', botState.position.clone()],
        ['alertness', 0.3]
      ])
    };
  }

  /**
   * Update bot state based on context
   */
  updateState(currentState: StateData, context: AIContext): StateData {
    const { botState } = context;

    // Check for high-priority state transitions
    const emergencyTransition = this.checkEmergencyTransitions(currentState, context);
    if (emergencyTransition) {
      return this.performStateTransition(currentState, emergencyTransition, context);
    }

    // Check for regular state transitions
    const transition = this.evaluateStateTransitions(currentState, context);
    if (transition && this.canTransition(currentState.currentState, transition.targetState!)) {
      return this.performStateTransition(currentState, transition.targetState!, context);
    }

    // Update current state data
    this.updateStateData(currentState, context);

    return currentState;
  }

  /**
   * Check for emergency state transitions
   */
  private checkEmergencyTransitions(state: StateData, context: AIContext): string | null {
    const { botState } = context;

    // Critical health - immediate escape
    if (botState.health <= 20) {
      const availablePortals = botState.knownPortals.filter(p =>
        p.isActive && p.threatLevel <= ThreatLevel.MEDIUM
      );
      if (availablePortals.length > 0) {
        return 'portal_escape';
      }
      return 'emergency_retreat';
    }

    // Player very close and bot not in combat
    const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);
    if (playerDistance < 10 && state.currentState !== 'combat') {
      return 'combat';
    }

    return null;
  }

  /**
   * Evaluate all possible state transitions
   */
  private evaluateStateTransitions(state: StateData, context: AIContext): StateConditionResult | null {
    const transitions = this.getValidTransitions(state.currentState);
    let bestTransition: StateConditionResult | null = null;
    let highestPriority = 0;

    for (const transition of transitions) {
      const condition = this.evaluateStateCondition(transition, context);
      if (condition.shouldTransition) {
        const priority = this.calculateTransitionPriority(condition, context);
        if (priority > highestPriority) {
          highestPriority = priority;
          bestTransition = condition;
        }
      }
    }

    return bestTransition;
  }

  /**
   * Get valid transitions from current state
   */
  private getValidTransitions(currentState: string): string[] {
    const transitionMap = new Map([
      ['patrol', ['combat', 'portal_approach', 'squad_formation', 'investigate']],
      ['combat', ['portal_escape', 'portal_flanking', 'retreat', 'pursuit']],
      ['portal_approach', ['portal_transition', 'combat', 'patrol']],
      ['portal_transition', ['portal_flanking', 'combat', 'patrol']],
      ['portal_flanking', ['combat', 'portal_escape', 'ambush']],
      ['portal_escape', ['patrol', 'regroup']],
      ['squad_formation', ['coordinated_portal_assault', 'patrol', 'combat']],
      ['coordinated_portal_assault', ['combat', 'portal_flanking', 'regroup']]
    ]);

    return transitionMap.get(currentState) || ['patrol'];
  }

  /**
   * Check if transition is allowed (considering cooldowns)
   */
  private canTransition(fromState: string, toState: string): boolean {
    const key = `${fromState}-${toState}`;
    const lastTransition = this.stateTransitionCooldowns.get(key) || 0;
    return Date.now() - lastTransition > this.STATE_TRANSITION_COOLDOWN;
  }

  /**
   * Perform state transition
   */
  private performStateTransition(
    currentState: StateData,
    newState: string,
    context: AIContext
  ): StateData {
    const key = `${currentState.currentState}-${newState}`;
    this.stateTransitionCooldowns.set(key, Date.now());

    // Record transition pattern
    this.recordStateTransition(context.botState.id, currentState.currentState, newState);

    const newStateData = new Map(currentState.stateData);
    newStateData.set('stateEnterTime', Date.now());
    newStateData.set('previousState', currentState.currentState);

    // Initialize new state specific data
    this.initializeStateSpecificData(newState, newStateData, context);

    return {
      currentState: newState,
      stateHistory: [...currentState.stateHistory, newState].slice(-this.MAX_HISTORY_LENGTH),
      stateData: newStateData
    };
  }

  /**
   * Initialize state-specific data
   */
  private initializeStateSpecificData(state: string, stateData: Map<string, any>, context: AIContext): void {
    const { botState } = context;

    switch (state) {
      case 'portal_approach':
        const nearestPortal = this.findNearestSafePortal(botState);
        if (nearestPortal) {
          stateData.set('targetPortal', nearestPortal.id);
          stateData.set('approachPath', [botState.position, nearestPortal.position]);
        }
        break;

      case 'portal_transition':
        const targetPortal = stateData.get('targetPortal');
        if (targetPortal) {
          stateData.set('transitionStart', Date.now());
          stateData.set('sourceZone', botState.currentZone);
        }
        break;

      case 'portal_flanking':
        stateData.set('flankingTarget', botState.lastKnownPlayerPosition.clone());
        stateData.set('approachVector', this.calculateFlankingVector(botState));
        stateData.set('stealthMode', true);
        break;

      case 'portal_escape':
        const escapePortal = this.findBestEscapePortal(botState);
        if (escapePortal) {
          stateData.set('escapePortal', escapePortal.id);
          stateData.set('urgency', botState.health < 30 ? 'high' : 'medium');
        }
        break;

      case 'squad_formation':
        stateData.set('formationRole', this.determineFormationRole(botState));
        stateData.set('formationShape', 'wedge');
        stateData.set('formationCenter', this.calculateFormationCenter(context));
        break;

      case 'coordinated_portal_assault':
        stateData.set('assaultPhase', 'approach');
        stateData.set('coordinatedBots', this.getSquadMembers(botState.id));
        stateData.set('assignedPortal', this.selectAssaultPortal(context));
        break;
    }
  }

  /**
   * Update state data for current state
   */
  private updateStateData(state: StateData, context: AIContext): void {
    const { botState, deltaTime } = context;
    const stateData = state.stateData;

    // Update common data
    stateData.set('timeInState', (stateData.get('timeInState') || 0) + deltaTime * 1000);

    // State-specific updates
    switch (state.currentState) {
      case 'patrol':
        this.updatePatrolData(stateData, botState);
        break;

      case 'combat':
        this.updateCombatData(stateData, botState);
        break;

      case 'portal_approach':
        this.updatePortalApproachData(stateData, botState);
        break;

      case 'portal_transition':
        this.updatePortalTransitionData(stateData, botState);
        break;

      case 'portal_flanking':
        this.updatePortalFlankingData(stateData, botState);
        break;
    }
  }

  /**
   * Update patrol state data
   */
  private updatePatrolData(stateData: Map<string, any>, botState: BotState): void {
    const patrolCenter = stateData.get('patrolCenter') || botState.position;
    const distanceFromCenter = botState.position.distanceTo(patrolCenter);

    stateData.set('distanceFromPatrolCenter', distanceFromCenter);
    stateData.set('alertness', Math.min(1.0, stateData.get('alertness') + 0.001));
  }

  /**
   * Update combat state data
   */
  private updateCombatData(stateData: Map<string, any>, botState: BotState): void {
    const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);
    stateData.set('playerDistance', playerDistance);
    stateData.set('combatIntensity', playerDistance < 20 ? 'high' : 'medium');
  }

  /**
   * Update portal approach state data
   */
  private updatePortalApproachData(stateData: Map<string, any>, botState: BotState): void {
    const targetPortal = stateData.get('targetPortal');
    if (targetPortal) {
      const portal = botState.knownPortals.find(p => p.id === targetPortal);
      if (portal) {
        const distanceToPortal = botState.position.distanceTo(portal.position);
        stateData.set('distanceToPortal', distanceToPortal);
        stateData.set('approachProgress', Math.max(0, 1 - distanceToPortal / 30));
      }
    }
  }

  /**
   * Update portal transition state data
   */
  private updatePortalTransitionData(stateData: Map<string, any>, botState: BotState): void {
    const transitionStart = stateData.get('transitionStart') || Date.now();
    const elapsed = Date.now() - transitionStart;
    stateData.set('transitionProgress', Math.min(1.0, elapsed / 3000)); // 3 second transition
  }

  /**
   * Update portal flanking state data
   */
  private updatePortalFlankingData(stateData: Map<string, any>, botState: BotState): void {
    const flankingTarget = stateData.get('flankingTarget');
    if (flankingTarget) {
      const distanceToTarget = botState.position.distanceTo(flankingTarget);
      stateData.set('flankingDistance', distanceToTarget);
      stateData.set('flankingEffectiveness', this.calculateFlankingEffectiveness(botState, flankingTarget));
    }
  }

  /**
   * Calculate transition priority
   */
  private calculateTransitionPriority(condition: StateConditionResult, context: AIContext): number {
    let priority = condition.confidence;

    // Boost priority based on urgency
    if (condition.urgency === 'high') priority += 0.3;
    else if (condition.urgency === 'medium') priority += 0.1;

    // Boost priority based on bot health
    if (context.botState.health < 50) priority += 0.2;

    // Historical success rate
    const successRate = this.getStateSuccessRate(condition.targetState!);
    priority += successRate * 0.2;

    return priority;
  }

  /**
   * Evaluate specific state condition
   */
  evaluateStateCondition(condition: string, context: AIContext): StateConditionResult {
    // Check cache first
    const cacheKey = `${condition}-${this.generateContextHash(context)}`;
    const cached = this.evaluationCache.get(cacheKey);
    if (cached && Date.now() - cached.timestamp < this.CACHE_TTL) {
      return cached.result;
    }

    const result = this.evaluateConditionInternal(condition, context);

    // Cache the result
    this.evaluationCache.set(cacheKey, { result, timestamp: Date.now() });

    return result;
  }

  /**
   * Internal condition evaluation
   */
  private evaluateConditionInternal(condition: string, context: AIContext): StateConditionResult {
    const { botState } = context;

    switch (condition) {
      case 'needs_escape':
        return {
          shouldTransition: botState.health <= 25,
          targetState: 'portal_escape',
          priority: 'emergency',
          confidence: botState.health <= 15 ? 1.0 : 0.7
        };

      case 'portal_flanking_available':
        const flankingPortals = botState.knownPortals.filter(p =>
          p.isActive && p.threatLevel <= ThreatLevel.MEDIUM
        );
        return {
          shouldTransition: flankingPortals.length > 0 && botState.combatState === CombatState.ENGAGING,
          targetState: 'portal_approach',
          confidence: flankingPortals.length > 0 ? 0.8 : 0.0
        };

      case 'enemy_in_range':
        const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);
        return {
          shouldTransition: playerDistance <= 25,
          targetState: 'combat',
          urgency: playerDistance <= 15 ? 'high' : 'medium',
          confidence: playerDistance <= 25 ? 0.9 : 0.0
        };

      case 'coordination_opportunity':
        const nearbyAllies = botState.allyPositions.filter(pos =>
          botState.position.distanceTo(pos) <= 40
        );
        return {
          shouldTransition: nearbyAllies.length >= 2,
          targetState: 'coordinated_assault',
          confidence: nearbyAllies.length >= 2 ? 0.6 : 0.0
        };

      default:
        return { shouldTransition: false, confidence: 0.0 };
    }
  }

  /**
   * Generate context hash for caching
   */
  private generateContextHash(context: AIContext): string {
    const { botState } = context;
    return [
      Math.round(botState.position.x / 5),
      Math.round(botState.position.z / 5),
      Math.round(botState.health / 10),
      botState.alertLevel,
      botState.combatState,
      botState.knownPortals.length
    ].join('-');
  }

  /**
   * Get actions for current state
   */
  getStateActions(state: StateData, context: AIContext): StateActions {
    switch (state.currentState) {
      case 'portal_approach':
        return this.getPortalApproachActions(state, context);

      case 'portal_transition':
        return this.getPortalTransitionActions(state, context);

      case 'portal_flanking':
        return this.getPortalFlankingActions(state, context);

      case 'portal_escape':
        return this.getPortalEscapeActions(state, context);

      case 'squad_formation':
        return this.getSquadFormationActions(state, context);

      case 'coordinated_portal_assault':
        return this.getCoordinatedAssaultActions(state, context);

      default:
        return {
          primaryAction: 'patrol',
          parameters: { patrolRadius: 25 }
        };
    }
  }

  /**
   * Get portal approach actions
   */
  private getPortalApproachActions(state: StateData, context: AIContext): StateActions {
    const targetPortal = state.stateData.get('targetPortal');
    const portal = context.botState.knownPortals.find(p => p.id === targetPortal);

    return {
      primaryAction: 'navigate_to_portal',
      targetPosition: portal?.position,
      portalId: targetPortal,
      parameters: {
        approachSpeed: 'normal',
        stealthMode: portal?.threatLevel === ThreatLevel.HIGH
      }
    };
  }

  /**
   * Get portal transition actions
   */
  private getPortalTransitionActions(state: StateData, context: AIContext): StateActions {
    return {
      primaryAction: 'execute_portal_transition',
      parameters: {
        sourceZone: state.stateData.get('sourceZone'),
        targetZone: state.stateData.get('targetZone'),
        transitionSpeed: 'fast'
      }
    };
  }

  /**
   * Get portal flanking actions
   */
  private getPortalFlankingActions(state: StateData, context: AIContext): StateActions {
    return {
      primaryAction: 'execute_flanking_maneuver',
      targetPosition: state.stateData.get('flankingTarget'),
      parameters: {
        stealthMode: true,
        approachVector: state.stateData.get('approachVector'),
        engagementRange: 20
      }
    };
  }

  /**
   * Get portal escape actions
   */
  private getPortalEscapeActions(state: StateData, context: AIContext): StateActions {
    return {
      primaryAction: 'execute_emergency_escape',
      portalId: state.stateData.get('escapePortal'),
      urgency: state.stateData.get('urgency'),
      parameters: {
        prioritizeSpeed: true,
        ignoreThreats: state.stateData.get('urgency') === 'high'
      }
    };
  }

  /**
   * Get squad formation actions
   */
  private getSquadFormationActions(state: StateData, context: AIContext): StateActions {
    return {
      primaryAction: 'maintain_formation',
      targetPosition: state.stateData.get('formationCenter'),
      parameters: {
        role: state.stateData.get('formationRole'),
        shape: state.stateData.get('formationShape'),
        spacing: 8
      }
    };
  }

  /**
   * Get coordinated assault actions
   */
  private getCoordinatedAssaultActions(state: StateData, context: AIContext): StateActions {
    return {
      primaryAction: 'execute_coordinated_assault',
      portalId: state.stateData.get('assignedPortal'),
      parameters: {
        phase: state.stateData.get('assaultPhase'),
        coordination: true,
        squadMembers: state.stateData.get('coordinatedBots')
      }
    };
  }

  /**
   * Record portal usage
   */
  recordPortalUsage(botId: string, portal: Portal, purpose: string, success: boolean): void {
    if (!this.portalUsageHistory.has(botId)) {
      this.portalUsageHistory.set(botId, new Map());
    }

    const botHistory = this.portalUsageHistory.get(botId)!;
    const portalHistory = botHistory.get(portal.id) || {
      totalUsages: 0,
      successfulUsages: 0,
      lastUsageTime: 0,
      averageDuration: 0,
      purposes: []
    };

    portalHistory.totalUsages++;
    if (success) portalHistory.successfulUsages++;
    portalHistory.lastUsageTime = Date.now();
    portalHistory.purposes.push(purpose);

    botHistory.set(portal.id, portalHistory);
  }

  /**
   * Get portal usage history
   */
  getPortalUsageHistory(botId: string, portalId: string): PortalUsageHistory {
    const botHistory = this.portalUsageHistory.get(botId);
    return botHistory?.get(portalId) || {
      totalUsages: 0,
      successfulUsages: 0,
      lastUsageTime: 0,
      averageDuration: 0,
      purposes: []
    };
  }

  /**
   * Record state transition
   */
  private recordStateTransition(botId: string, fromState: string, toState: string): void {
    if (!this.statePatterns.has(botId)) {
      this.statePatterns.set(botId, {
        commonSequences: [],
        successRates: new Map(),
        averageDurations: new Map()
      });
    }

    const patterns = this.statePatterns.get(botId)!;

    // Record transition
    const transition = `${fromState}-${toState}`;
    const currentSuccessRate = patterns.successRates.get(transition) || 0;
    patterns.successRates.set(transition, currentSuccessRate);
  }

  /**
   * Get state transition patterns
   */
  getStateTransitionPatterns(botId: string): StateTransitionPatterns {
    return this.statePatterns.get(botId) || {
      commonSequences: [],
      successRates: new Map(),
      averageDurations: new Map()
    };
  }

  /**
   * Record state outcome
   */
  recordStateOutcome(state: string, success: boolean, duration: number): void {
    if (!this.stateOutcomes.has(state)) {
      this.stateOutcomes.set(state, []);
    }

    const outcomes = this.stateOutcomes.get(state)!;
    outcomes.push({ success, duration, timestamp: Date.now() });

    // Keep only recent outcomes
    if (outcomes.length > 50) {
      outcomes.splice(0, outcomes.length - 50);
    }
  }

  /**
   * Get adapted state duration based on success rate
   */
  getAdaptedStateDuration(state: string): number {
    const baseDuration = this.getBaseStateDuration(state);
    const successRate = this.getStateSuccessRate(state);

    // Reduce duration for failing states, increase for successful ones
    const multiplier = 0.5 + successRate;
    return baseDuration * multiplier;
  }

  /**
   * Get base state duration
   */
  getBaseStateDuration(state: string): number {
    return this.BASE_STATE_DURATIONS.get(state) || 10000;
  }

  /**
   * Get state success rate
   */
  private getStateSuccessRate(state: string): number {
    const outcomes = this.stateOutcomes.get(state) || [];
    if (outcomes.length === 0) return 0.5;

    const successes = outcomes.filter(o => o.success).length;
    return successes / outcomes.length;
  }

  /**
   * Get state priority
   */
  getStatePriority(state: string, context: AIContext): number {
    const successRate = this.getStateSuccessRate(state);
    const baseImportance = this.getStateBaseImportance(state, context);

    return baseImportance * 0.7 + successRate * 0.3;
  }

  /**
   * Get base importance of state
   */
  private getStateBaseImportance(state: string, context: AIContext): number {
    const { botState } = context;

    switch (state) {
      case 'portal_escape':
        return botState.health < 30 ? 0.9 : 0.3;
      case 'combat':
        const playerDistance = botState.position.distanceTo(botState.lastKnownPlayerPosition);
        return playerDistance < 30 ? 0.8 : 0.2;
      case 'portal_flanking':
        return botState.combatState === CombatState.ENGAGING ? 0.7 : 0.3;
      default:
        return 0.5;
    }
  }

  /**
   * Record sequence outcome
   */
  recordSequenceOutcome(sequence: string[], success: boolean, duration: number): void {
    // Implementation for learning optimal state sequences
  }

  /**
   * Get state sequence recommendations
   */
  getStateSequenceRecommendations(context: AIContext): StateSequenceRecommendation[] {
    // Return learned optimal sequences
    return [{
      sequence: ['patrol', 'portal_approach', 'portal_flanking', 'combat'],
      confidence: 0.8,
      averageSuccessRate: 0.7,
      estimatedDuration: 15000
    }];
  }

  /**
   * Synchronize squad state
   */
  synchronizeSquadState(squadBots: string[], targetState: string, context: AIContext): SquadSynchronization {
    const coordinationData = new Map();
    coordinationData.set('targetState', targetState);
    coordinationData.set('initiatedBy', context.botState.id);

    return {
      ready: true,
      countdown: 3000, // 3 second countdown
      participants: squadBots,
      coordinationData
    };
  }

  /**
   * Batch update states for multiple bots
   */
  batchUpdateStates(states: StateData[], contexts: AIContext[]): StateData[] {
    const results: StateData[] = [];

    for (let i = 0; i < states.length; i++) {
      const updatedState = this.updateState(states[i], contexts[i]);
      results.push(updatedState);
    }

    return results;
  }

  // Helper methods for state initialization

  private findNearestSafePortal(botState: BotState): Portal | null {
    return botState.knownPortals
      .filter(p => p.isActive && p.threatLevel <= ThreatLevel.MEDIUM)
      .sort((a, b) =>
        botState.position.distanceTo(a.position) - botState.position.distanceTo(b.position)
      )[0] || null;
  }

  private findBestEscapePortal(botState: BotState): Portal | null {
    return botState.knownPortals
      .filter(p => p.isActive)
      .sort((a, b) => a.threatLevel - b.threatLevel)[0] || null;
  }

  private calculateFlankingVector(botState: BotState): Vector3 {
    const toPlayer = botState.lastKnownPlayerPosition.clone().sub(botState.position).normalize();
    return new Vector3(-toPlayer.z, 0, toPlayer.x); // Perpendicular vector
  }

  private determineFormationRole(botState: BotState): string {
    // Simple role determination based on bot properties
    return 'flanker';
  }

  private calculateFormationCenter(context: AIContext): Vector3 {
    const { botState } = context;
    if (botState.allyPositions.length === 0) return botState.position.clone();

    const center = new Vector3();
    for (const pos of botState.allyPositions) {
      center.add(pos);
    }
    center.add(botState.position);
    center.divideScalar(botState.allyPositions.length + 1);

    return center;
  }

  private getSquadMembers(botId: string): string[] {
    // Return squad members for this bot
    return [botId, 'bot-2', 'bot-3']; // Simplified
  }

  private selectAssaultPortal(context: AIContext): string | null {
    const { botState } = context;
    const bestPortal = this.findNearestSafePortal(botState);
    return bestPortal?.id || null;
  }

  private calculateFlankingEffectiveness(botState: BotState, target: Vector3): number {
    const distance = botState.position.distanceTo(target);
    const optimalDistance = 25;
    return Math.max(0, 1 - Math.abs(distance - optimalDistance) / optimalDistance);
  }
}