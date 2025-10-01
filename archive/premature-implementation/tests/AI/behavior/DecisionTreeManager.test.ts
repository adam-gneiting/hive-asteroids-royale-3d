import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { DecisionTreeManager } from '../../../src/ai/behavior/DecisionTreeManager';
import {
  BotState,
  BotRole,
  ThreatLevel,
  AlertLevel,
  CombatState,
  Goal,
  GoalType,
  NodeResult,
  AIContext,
  ZoneId
} from '../../../src/types/AITypes';

describe('DecisionTreeManager', () => {
  let decisionManager: DecisionTreeManager;
  let mockBotState: BotState;
  let mockAIContext: AIContext;

  beforeEach(() => {
    decisionManager = new DecisionTreeManager();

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

  describe('Tree Construction', () => {
    test('should build decision tree for assault bot', () => {
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      expect(tree).toBeDefined();
      expect(tree.id).toBe('assault_root');
      expect(tree.type).toBe('composite');
      expect(tree.children).toHaveLength(4); // Emergency, Combat, Patrol, Idle
    });

    test('should build different tree for support bot', () => {
      const assaultTree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');
      const supportTree = decisionManager.buildDecisionTree(BotRole.SUPPORT, 'normal');

      expect(supportTree.id).toBe('support_root');
      expect(supportTree.children).not.toEqual(assaultTree.children);
    });

    test('should adapt tree complexity based on difficulty', () => {
      const easyTree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'easy');
      const expertTree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'expert');

      // Expert tree should have more sophisticated behaviors
      const easyBehaviors = decisionManager.countBehaviorNodes(easyTree);
      const expertBehaviors = decisionManager.countBehaviorNodes(expertTree);

      expect(expertBehaviors).toBeGreaterThan(easyBehaviors);
    });
  });

  describe('Decision Making Process', () => {
    test('should execute emergency response when health is critical', () => {
      mockBotState.health = 15; // Critical health
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      const result = decisionManager.executeDecisionTree(tree, mockAIContext);

      expect(result.action).toBe('seek_cover');
      expect(result.priority).toBe('emergency');
      expect(result.parameters.healthThreshold).toBe(20);
    });

    test('should engage target when player is nearby and in combat range', () => {
      mockBotState.alertLevel = AlertLevel.COMBAT;
      mockBotState.lastKnownPlayerPosition = new Vector3(15, 0, 15); // Close to bot
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      const result = decisionManager.executeDecisionTree(tree, mockAIContext);

      expect(result.action).toBe('engage_target');
      expect(result.targetPosition).toEqual(mockBotState.lastKnownPlayerPosition);
    });

    test('should patrol when no immediate threats', () => {
      mockBotState.alertLevel = AlertLevel.RELAXED;
      mockBotState.lastKnownPlayerPosition = new Vector3(100, 0, 100); // Far away
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      const result = decisionManager.executeDecisionTree(tree, mockAIContext);

      expect(result.action).toBe('patrol');
      expect(result.patrolZone).toBe(mockBotState.currentZone);
    });

    test('should consider portal flanking when appropriate', () => {
      mockBotState.role = BotRole.ASSAULT;
      mockBotState.combatState = CombatState.ENGAGING;
      mockBotState.knownPortals = [{
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(30, 0, 30),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      }];

      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'expert');
      const result = decisionManager.executeDecisionTree(tree, mockAIContext);

      expect(['engage_target', 'flank_through_portal']).toContain(result.action);
    });
  });

  describe('Goal Management', () => {
    test('should create appropriate goals based on bot role and situation', () => {
      const goals = decisionManager.generateGoalsForRole(BotRole.SCOUT, mockAIContext);

      expect(goals).toHaveLength(3);
      expect(goals[0].type).toBe(GoalType.PATROL);
      expect(goals[1].type).toBe(GoalType.INVESTIGATE);
      expect(goals[2].type).toBe(GoalType.HUNT_PLAYER);
    });

    test('should prioritize goals correctly', () => {
      const goals = [
        { id: '1', type: GoalType.RETREAT, priority: 1, parameters: {} },
        { id: '2', type: GoalType.HUNT_PLAYER, priority: 3, parameters: {} },
        { id: '3', type: GoalType.PATROL, priority: 2, parameters: {} }
      ];

      const prioritized = decisionManager.prioritizeGoals(goals, mockAIContext);

      expect(prioritized[0].type).toBe(GoalType.RETREAT); // Highest priority (1)
      expect(prioritized[1].type).toBe(GoalType.PATROL);
      expect(prioritized[2].type).toBe(GoalType.HUNT_PLAYER);
    });

    test('should update goal priorities based on context', () => {
      const goal: Goal = {
        id: 'hunt-1',
        type: GoalType.HUNT_PLAYER,
        priority: 3,
        parameters: {},
        targetPosition: new Vector3(50, 0, 25)
      };

      // Player is close - hunting should become higher priority
      mockBotState.lastKnownPlayerPosition = new Vector3(15, 0, 15);
      const updatedGoal = decisionManager.updateGoalPriority(goal, mockAIContext);

      expect(updatedGoal.priority).toBeLessThan(goal.priority); // Lower number = higher priority
    });
  });

  describe('Portal-Specific Behaviors', () => {
    test('should evaluate portal usage for tactical advantage', () => {
      const portal = {
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(25, 0, 25),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      };

      const evaluation = decisionManager.evaluatePortalUsage(portal, mockAIContext);

      expect(evaluation.tacticalAdvantage).toBeGreaterThanOrEqual(0);
      expect(evaluation.tacticalAdvantage).toBeLessThanOrEqual(1);
      expect(evaluation.riskAssessment).toBeDefined();
      expect(evaluation.recommended).toBeDefined();
    });

    test('should plan portal flanking maneuvers', () => {
      mockBotState.knownPortals = [{
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(30, 0, 30),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      }];

      const flankingPlan = decisionManager.planPortalFlanking(mockAIContext);

      expect(flankingPlan.selectedPortal).toBe('portal-1');
      expect(flankingPlan.approach).toBeDefined();
      expect(flankingPlan.timing).toBeGreaterThan(0);
      expect(flankingPlan.fallbackPlan).toBeDefined();
    });

    test('should coordinate multi-bot portal usage', () => {
      mockBotState.allyPositions = [
        new Vector3(5, 0, 5),
        new Vector3(8, 0, 12)
      ];

      const coordination = decisionManager.coordinatePortalUsage(
        ['bot-1', 'bot-2', 'bot-3'],
        mockAIContext
      );

      expect(coordination.leadBot).toBe('bot-1');
      expect(coordination.sequence).toHaveLength(3);
      expect(coordination.timing.totalDuration).toBeGreaterThan(0);
    });
  });

  describe('Adaptive Behavior', () => {
    test('should learn from player behavior patterns', () => {
      const playerBehavior = {
        preferredPortals: ['portal-1', 'portal-2'],
        combatStyle: 'aggressive',
        retreatPatterns: ['portal-escape'],
        averageEngagementTime: 15000
      };

      decisionManager.learnFromPlayerBehavior(playerBehavior);
      const adaptedTree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      // Tree should now account for learned behavior
      const result = decisionManager.executeDecisionTree(adaptedTree, mockAIContext);
      expect(result.adaptations).toBeDefined();
    });

    test('should adjust difficulty based on player performance', () => {
      const performance = {
        killDeathRatio: 3.5,
        averageSurvivalTime: 450000, // 7.5 minutes
        shotAccuracy: 0.75
      };

      const adjustment = decisionManager.calculateDifficultyAdjustment(performance);

      expect(adjustment.newDifficulty).toBe('hard');
      expect(adjustment.modifiers.aggressionIncrease).toBeGreaterThan(0);
      expect(adjustment.modifiers.coordinationImprovement).toBeGreaterThan(0);
    });

    test('should modify behavior based on recent outcomes', () => {
      const outcomes = [
        { action: 'direct_assault', success: false, damage: 25 },
        { action: 'portal_flanking', success: true, damage: 0 },
        { action: 'portal_flanking', success: true, damage: 5 }
      ];

      decisionManager.updateBehaviorWeights(outcomes);
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      // Should prefer portal flanking based on success rate
      const result = decisionManager.executeDecisionTree(tree, mockAIContext);
      expect(result.behaviorWeights.portal_flanking).toBeGreaterThan(0.6);
    });
  });

  describe('Performance Optimization', () => {
    test('should execute decision tree efficiently', () => {
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'expert');

      const startTime = performance.now();
      for (let i = 0; i < 100; i++) {
        decisionManager.executeDecisionTree(tree, mockAIContext);
      }
      const avgTime = (performance.now() - startTime) / 100;

      expect(avgTime).toBeLessThan(5); // Should average less than 5ms per execution
    });

    test('should cache tree evaluations for repeated scenarios', () => {
      const tree = decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal');

      // First execution
      const start1 = performance.now();
      const result1 = decisionManager.executeDecisionTree(tree, mockAIContext);
      const time1 = performance.now() - start1;

      // Second execution with same context (should use cache)
      const start2 = performance.now();
      const result2 = decisionManager.executeDecisionTree(tree, mockAIContext);
      const time2 = performance.now() - start2;

      expect(result1.action).toBe(result2.action);
      expect(time2).toBeLessThan(time1 * 0.7); // Cache should provide speedup
    });

    test('should handle multiple bots efficiently', () => {
      const trees = [
        decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal'),
        decisionManager.buildDecisionTree(BotRole.SUPPORT, 'normal'),
        decisionManager.buildDecisionTree(BotRole.SCOUT, 'normal')
      ];

      const contexts = trees.map((_, i) => ({
        ...mockAIContext,
        botState: { ...mockBotState, id: `bot-${i}` }
      }));

      const startTime = performance.now();
      const results = decisionManager.executeBatch(trees, contexts);
      const batchTime = performance.now() - startTime;

      expect(results).toHaveLength(3);
      expect(batchTime).toBeLessThan(15); // Should handle 3 bots in under 15ms
    });
  });

  describe('Error Handling', () => {
    test('should handle invalid tree nodes gracefully', () => {
      const invalidTree = {
        id: 'invalid',
        type: 'invalid_type' as any,
        execute: () => { throw new Error('Test error'); },
        children: []
      };

      expect(() => {
        decisionManager.executeDecisionTree(invalidTree, mockAIContext);
      }).not.toThrow();
    });

    test('should provide fallback behavior when tree execution fails', () => {
      const corruptedContext = { ...mockAIContext, botState: null as any };

      const result = decisionManager.executeDecisionTree(
        decisionManager.buildDecisionTree(BotRole.ASSAULT, 'normal'),
        corruptedContext
      );

      expect(result.action).toBe('idle'); // Fallback behavior
      expect(result.fallback).toBe(true);
    });

    test('should validate context before tree execution', () => {
      const invalidContext = { ...mockAIContext, deltaTime: -1 };

      const isValid = decisionManager.validateContext(invalidContext);
      expect(isValid).toBe(false);
    });
  });
});