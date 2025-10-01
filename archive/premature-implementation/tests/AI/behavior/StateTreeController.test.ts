import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { StateTreeController } from '../../../src/ai/behavior/StateTreeController';
import {
  BotState,
  BotRole,
  ThreatLevel,
  AlertLevel,
  CombatState,
  AIContext,
  ZoneId,
  Portal
} from '../../../src/types/AITypes';

describe('StateTreeController', () => {
  let stateController: StateTreeController;
  let mockBotState: BotState;
  let mockAIContext: AIContext;

  beforeEach(() => {
    stateController = new StateTreeController();

    mockBotState = {
      id: 'bot-1',
      role: BotRole.ASSAULT,
      position: new Vector3(10, 0, 10),
      velocity: new Vector3(0, 0, 0),
      health: 80,
      energy: 100,
      alertLevel: AlertLevel.ALERT,
      currentZone: 'zone-a' as ZoneId,
      knownPortals: [],
      threatMap: new Map(),
      allyPositions: [],
      lastKnownPlayerPosition: new Vector3(50, 0, 25),
      combatState: CombatState.PATROLLING
    };

    mockAIContext = {
      botState: mockBotState,
      playerState: {
        id: 'player-1',
        position: new Vector3(50, 0, 25),
        velocity: new Vector3(1, 0, 0),
        currentZone: 'zone-a' as ZoneId,
        health: 100,
        isInCombat: false,
        movementHistory: []
      },
      portalManager: {
        getAvailablePortals: () => [],
        findPath: () => []
      },
      navigator: {
        setTarget: () => {},
        isPathClear: () => true
      },
      spatialEngine: {
        calculateDistance: (a: Vector3, b: Vector3) => a.distanceTo(b),
        findOptimalCover: () => new Vector3()
      },
      gameState: {
        difficulty: 'normal',
        timeElapsed: 120000
      },
      deltaTime: 0.016
    };
  });

  describe('State Management', () => {
    test('should initialize with patrol state', () => {
      const state = stateController.initializeState(mockBotState);

      expect(state.currentState).toBe('patrol');
      expect(state.stateHistory).toHaveLength(1);
      expect(state.stateData).toBeDefined();
    });

    test('should transition to combat state when player detected', () => {
      mockBotState.lastKnownPlayerPosition = new Vector3(15, 0, 15); // Close to bot
      mockBotState.alertLevel = AlertLevel.COMBAT;

      const currentState = { currentState: 'patrol', stateHistory: ['patrol'], stateData: new Map() };
      const newState = stateController.updateState(currentState, mockAIContext);

      expect(newState.currentState).toBe('combat');
      expect(newState.stateHistory).toContain('combat');
    });

    test('should transition to portal_approach when flanking opportunity detected', () => {
      mockBotState.knownPortals = [{
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(20, 0, 20),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      }];

      const currentState = { currentState: 'combat', stateHistory: ['patrol', 'combat'], stateData: new Map() };
      const newState = stateController.updateState(currentState, mockAIContext);

      expect(['combat', 'portal_approach', 'flanking']).toContain(newState.currentState);
    });

    test('should maintain state history for decision making', () => {
      let state = stateController.initializeState(mockBotState);

      // Simulate multiple state transitions
      state = stateController.updateState(state, mockAIContext);
      mockBotState.alertLevel = AlertLevel.COMBAT;
      state = stateController.updateState(state, mockAIContext);

      expect(state.stateHistory.length).toBeGreaterThanOrEqual(2);
      expect(state.stateHistory[0]).toBe('patrol');
    });

    test('should prevent rapid state oscillation', () => {
      let state = { currentState: 'combat', stateHistory: ['patrol', 'combat'], stateData: new Map() };

      // Try to transition back to patrol immediately
      mockBotState.alertLevel = AlertLevel.RELAXED;
      state = stateController.updateState(state, mockAIContext);

      // Should have hysteresis to prevent oscillation
      expect(state.currentState).toBe('combat'); // Should stay in combat for a bit
    });
  });

  describe('Portal-Specific States', () => {
    beforeEach(() => {
      mockBotState.knownPortals = [{
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(25, 0, 25),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      }];
    });

    test('should handle portal_approach state', () => {
      const state = {
        currentState: 'portal_approach',
        stateHistory: ['patrol', 'combat', 'portal_approach'],
        stateData: new Map([['targetPortal', 'portal-1']])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('navigate_to_portal');
      expect(actions.targetPosition).toBeDefined();
      expect(actions.portalId).toBe('portal-1');
    });

    test('should handle portal_transition state', () => {
      const state = {
        currentState: 'portal_transition',
        stateHistory: ['portal_approach', 'portal_transition'],
        stateData: new Map([
          ['sourceZone', 'zone-a'],
          ['targetZone', 'zone-b'],
          ['transitionStart', Date.now()]
        ])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('execute_portal_transition');
      expect(actions.parameters.sourceZone).toBe('zone-a');
      expect(actions.parameters.targetZone).toBe('zone-b');
    });

    test('should handle portal_flanking state', () => {
      const state = {
        currentState: 'portal_flanking',
        stateHistory: ['portal_transition', 'portal_flanking'],
        stateData: new Map([
          ['flankingTarget', mockBotState.lastKnownPlayerPosition],
          ['approachVector', new Vector3(1, 0, 0)]
        ])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('execute_flanking_maneuver');
      expect(actions.targetPosition).toEqual(mockBotState.lastKnownPlayerPosition);
      expect(actions.parameters.stealthMode).toBe(true);
    });

    test('should handle portal_escape state', () => {
      mockBotState.health = 25; // Low health
      const state = {
        currentState: 'portal_escape',
        stateHistory: ['combat', 'portal_escape'],
        stateData: new Map([
          ['escapePortal', 'portal-1'],
          ['urgency', 'high']
        ])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('execute_emergency_escape');
      expect(actions.urgency).toBe('high');
      expect(actions.portalId).toBe('portal-1');
    });
  });

  describe('State Conditions and Triggers', () => {
    test('should evaluate health-based state transitions', () => {
      mockBotState.health = 15; // Critical health

      const condition = stateController.evaluateStateCondition('needs_escape', mockAIContext);
      expect(condition.shouldTransition).toBe(true);
      expect(condition.targetState).toBe('portal_escape');
      expect(condition.priority).toBe('emergency');
    });

    test('should evaluate portal availability for flanking', () => {
      mockBotState.knownPortals = [{
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(30, 0, 30),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      }];

      const condition = stateController.evaluateStateCondition('portal_flanking_available', mockAIContext);
      expect(condition.shouldTransition).toBe(true);
      expect(condition.targetState).toBe('portal_approach');
    });

    test('should evaluate enemy proximity for combat state', () => {
      mockBotState.lastKnownPlayerPosition = new Vector3(12, 0, 12); // Very close

      const condition = stateController.evaluateStateCondition('enemy_in_range', mockAIContext);
      expect(condition.shouldTransition).toBe(true);
      expect(condition.targetState).toBe('combat');
      expect(condition.urgency).toBe('high');
    });

    test('should evaluate multi-bot coordination opportunities', () => {
      mockBotState.allyPositions = [
        new Vector3(8, 0, 8),
        new Vector3(12, 0, 8)
      ];

      const condition = stateController.evaluateStateCondition('coordination_opportunity', mockAIContext);
      expect(condition.shouldTransition).toBe(true);
      expect(condition.targetState).toBe('coordinated_assault');
    });
  });

  describe('State Persistence and Memory', () => {
    test('should persist state data across transitions', () => {
      const initialState = stateController.initializeState(mockBotState);
      initialState.stateData.set('patrolRoute', [new Vector3(0, 0, 0), new Vector3(20, 0, 20)]);

      // Transition to combat
      mockBotState.alertLevel = AlertLevel.COMBAT;
      const combatState = stateController.updateState(initialState, mockAIContext);

      // Return to patrol
      mockBotState.alertLevel = AlertLevel.RELAXED;
      const returnState = stateController.updateState(combatState, mockAIContext);

      // Should remember patrol route
      expect(returnState.stateData.get('patrolRoute')).toBeDefined();
    });

    test('should maintain portal usage history', () => {
      const portal = mockBotState.knownPortals[0];
      stateController.recordPortalUsage('bot-1', portal, 'flanking', true);

      const history = stateController.getPortalUsageHistory('bot-1', portal.id);
      expect(history.totalUsages).toBe(1);
      expect(history.successfulUsages).toBe(1);
      expect(history.lastUsageTime).toBeGreaterThan(0);
    });

    test('should track state transition patterns', () => {
      let state = stateController.initializeState(mockBotState);

      // Simulate common pattern: patrol -> combat -> flanking
      mockBotState.alertLevel = AlertLevel.COMBAT;
      state = stateController.updateState(state, mockAIContext);

      mockBotState.combatState = CombatState.FLANKING;
      state = stateController.updateState(state, mockAIContext);

      const patterns = stateController.getStateTransitionPatterns('bot-1');
      expect(patterns.commonSequences).toContain(['patrol', 'combat', 'flanking']);
    });
  });

  describe('Coordination States', () => {
    test('should handle squad formation state', () => {
      mockBotState.allyPositions = [
        new Vector3(5, 0, 5),
        new Vector3(15, 0, 5),
        new Vector3(10, 0, 15)
      ];

      const state = {
        currentState: 'squad_formation',
        stateHistory: ['patrol', 'squad_formation'],
        stateData: new Map([
          ['formationRole', 'leader'],
          ['formationShape', 'wedge']
        ])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('maintain_formation');
      expect(actions.parameters.role).toBe('leader');
      expect(actions.parameters.shape).toBe('wedge');
    });

    test('should handle coordinated_portal_assault state', () => {
      const state = {
        currentState: 'coordinated_portal_assault',
        stateHistory: ['squad_formation', 'coordinated_portal_assault'],
        stateData: new Map([
          ['assignedPortal', 'portal-1'],
          ['assaultPhase', 'approach'],
          ['coordinatedBots', ['bot-1', 'bot-2', 'bot-3']]
        ])
      };

      const actions = stateController.getStateActions(state, mockAIContext);

      expect(actions.primaryAction).toBe('execute_coordinated_assault');
      expect(actions.parameters.phase).toBe('approach');
      expect(actions.parameters.coordination).toBe(true);
    });

    test('should synchronize state transitions across squad', () => {
      const squadBots = ['bot-1', 'bot-2', 'bot-3'];
      const targetState = 'coordinated_portal_assault';

      const synchronization = stateController.synchronizeSquadState(squadBots, targetState, mockAIContext);

      expect(synchronization.ready).toBe(true);
      expect(synchronization.countdown).toBeGreaterThan(0);
      expect(synchronization.participants).toEqual(squadBots);
    });
  });

  describe('Adaptive State Behavior', () => {
    test('should adapt state durations based on success rate', () => {
      // Record several failed flanking attempts
      stateController.recordStateOutcome('portal_flanking', false, 5000);
      stateController.recordStateOutcome('portal_flanking', false, 4500);
      stateController.recordStateOutcome('portal_flanking', false, 6000);

      const adaptedDuration = stateController.getAdaptedStateDuration('portal_flanking');
      const baseDuration = stateController.getBaseStateDuration('portal_flanking');

      expect(adaptedDuration).toBeLessThan(baseDuration); // Should reduce duration for failing states
    });

    test('should modify state priorities based on recent outcomes', () => {
      // Record successful portal escapes
      stateController.recordStateOutcome('portal_escape', true, 2000);
      stateController.recordStateOutcome('portal_escape', true, 1800);

      const priority = stateController.getStatePriority('portal_escape', mockAIContext);
      expect(priority).toBeGreaterThan(0.5); // Should increase priority for successful states
    });

    test('should learn optimal state sequences', () => {
      // Simulate successful sequence
      const sequence = ['patrol', 'portal_approach', 'portal_flanking', 'combat'];
      stateController.recordSequenceOutcome(sequence, true, 15000);

      const recommendations = stateController.getStateSequenceRecommendations(mockAIContext);
      expect(recommendations[0].sequence).toEqual(sequence);
      expect(recommendations[0].confidence).toBeGreaterThan(0.6);
    });
  });

  describe('Performance Optimization', () => {
    test('should execute state updates efficiently', () => {
      const state = stateController.initializeState(mockBotState);

      const startTime = performance.now();
      for (let i = 0; i < 100; i++) {
        stateController.updateState(state, mockAIContext);
      }
      const avgTime = (performance.now() - startTime) / 100;

      expect(avgTime).toBeLessThan(2); // Should average less than 2ms per update
    });

    test('should cache state evaluations for performance', () => {
      const condition = 'portal_flanking_available';

      const start1 = performance.now();
      const result1 = stateController.evaluateStateCondition(condition, mockAIContext);
      const time1 = performance.now() - start1;

      const start2 = performance.now();
      const result2 = stateController.evaluateStateCondition(condition, mockAIContext);
      const time2 = performance.now() - start2;

      expect(result1.shouldTransition).toBe(result2.shouldTransition);
      expect(time2).toBeLessThan(time1 * 0.5); // Cache should provide significant speedup
    });

    test('should handle batch state updates for multiple bots', () => {
      const botStates = [
        { ...mockBotState, id: 'bot-1' },
        { ...mockBotState, id: 'bot-2' },
        { ...mockBotState, id: 'bot-3' }
      ];

      const contexts = botStates.map(state => ({ ...mockAIContext, botState: state }));
      const initialStates = botStates.map(state => stateController.initializeState(state));

      const startTime = performance.now();
      const updatedStates = stateController.batchUpdateStates(initialStates, contexts);
      const batchTime = performance.now() - startTime;

      expect(updatedStates).toHaveLength(3);
      expect(batchTime).toBeLessThan(10); // Should handle 3 bots in under 10ms
    });
  });
});