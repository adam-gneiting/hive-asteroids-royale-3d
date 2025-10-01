import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { TacticalFlankingController } from '../../../src/ai/tactical/TacticalFlankingController';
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

describe('TacticalFlankingController', () => {
  let flankingController: TacticalFlankingController;
  let mockBotState: BotState;
  let mockAIContext: AIContext;
  let mockPortals: Portal[];

  beforeEach(() => {
    flankingController = new TacticalFlankingController();

    mockPortals = [
      {
        id: 'portal-1',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-b' as ZoneId,
        position: new Vector3(30, 0, 30),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.LOW
      },
      {
        id: 'portal-2',
        sourceZone: 'zone-a' as ZoneId,
        targetZone: 'zone-c' as ZoneId,
        position: new Vector3(60, 0, 10),
        isActive: true,
        cooldownTime: 0,
        threatLevel: ThreatLevel.MEDIUM
      }
    ];

    mockBotState = {
      id: 'bot-1',
      role: BotRole.ASSAULT,
      position: new Vector3(10, 0, 10),
      velocity: new Vector3(0, 0, 0),
      health: 80,
      energy: 100,
      alertLevel: AlertLevel.COMBAT,
      currentZone: 'zone-a' as ZoneId,
      knownPortals: mockPortals,
      threatMap: new Map(),
      allyPositions: [new Vector3(5, 0, 15), new Vector3(15, 0, 5)],
      lastKnownPlayerPosition: new Vector3(50, 0, 25),
      combatState: CombatState.ENGAGING
    };

    mockAIContext = {
      botState: mockBotState,
      playerState: {
        id: 'player-1',
        position: new Vector3(50, 0, 25),
        velocity: new Vector3(-1, 0, 0),
        currentZone: 'zone-a' as ZoneId,
        health: 85,
        isInCombat: true,
        movementHistory: [
          new Vector3(55, 0, 25),
          new Vector3(52, 0, 25),
          new Vector3(50, 0, 25)
        ]
      },
      portalManager: {
        getAvailablePortals: () => mockPortals,
        findPath: () => mockPortals
      },
      navigator: {
        setTarget: () => {},
        isPathClear: () => true
      },
      spatialEngine: {
        calculateDistance: (a: Vector3, b: Vector3) => a.distanceTo(b),
        findOptimalCover: () => new Vector3(40, 0, 35)
      },
      gameState: {
        difficulty: 'hard',
        timeElapsed: 180000
      },
      deltaTime: 0.016
    };
  });

  describe('Flanking Strategy Analysis', () => {
    test('should analyze flanking opportunities correctly', () => {
      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);

      expect(opportunities).toHaveLength(2); // Direct flanking + portal flanking
      expect(opportunities[0].type).toBeDefined();
      expect(opportunities[0].effectiveness).toBeGreaterThan(0);
      expect(opportunities[0].riskLevel).toBeDefined();
      expect(opportunities[0].estimatedTime).toBeGreaterThan(0);
    });

    test('should prioritize portal flanking when direct routes are blocked', () => {
      // Add obstacles to direct flanking routes
      flankingController.addTemporaryObstacle(new Vector3(40, 0, 35), 8, 10000);

      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const portalFlanking = opportunities.find(op => op.type === 'portal');

      expect(portalFlanking).toBeDefined();
      expect(portalFlanking!.effectiveness).toBeGreaterThan(0.5);
    });

    test('should consider ally positions in flanking calculations', () => {
      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);

      // Should avoid flanking positions too close to allies
      for (const opportunity of opportunities) {
        const tooCloseToAlly = mockBotState.allyPositions.some(ally =>
          opportunity.position.distanceTo(ally) < 5
        );
        expect(tooCloseToAlly).toBe(false);
      }
    });

    test('should adapt strategy based on player movement patterns', () => {
      // Player moving consistently in one direction
      mockAIContext.playerState.movementHistory = [
        new Vector3(60, 0, 25),
        new Vector3(55, 0, 25),
        new Vector3(50, 0, 25)
      ];

      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const interceptFlanking = opportunities.find(op => op.type === 'intercept');

      expect(interceptFlanking).toBeDefined();
      expect(interceptFlanking!.predictedInterceptPoint).toBeDefined();
    });
  });

  describe('Portal Tactical Usage', () => {
    test('should plan optimal portal sequence for multi-zone flanking', () => {
      const plan = flankingController.planPortalFlankingSequence(
        mockBotState.currentZone,
        'zone-c' as ZoneId,
        mockAIContext
      );

      expect(plan.portalSequence).toHaveLength(1); // Direct portal to zone-c
      expect(plan.portalSequence[0].id).toBe('portal-2');
      expect(plan.estimatedExecutionTime).toBeGreaterThan(0);
      expect(plan.riskAssessment).toBeDefined();
    });

    test('should coordinate portal usage with squad members', () => {
      const squadMembers = ['bot-1', 'bot-2', 'bot-3'];
      const coordination = flankingController.coordinateSquadFlanking(squadMembers, mockAIContext);

      expect(coordination.sequencing).toHaveLength(3);
      expect(coordination.primaryFlanker).toBe('bot-1');
      expect(coordination.supportRoles).toHaveLength(2);
      expect(coordination.timing.executionWindow).toBeGreaterThan(0);
    });

    test('should adapt portal selection based on threat levels', () => {
      // Make portal-1 high threat
      mockPortals[0].threatLevel = ThreatLevel.HIGH;

      const plan = flankingController.planPortalFlankingSequence(
        mockBotState.currentZone,
        'zone-b' as ZoneId,
        mockAIContext
      );

      // Should either find alternative route or adjust risk assessment
      expect(plan.riskAssessment.overallRisk).toBeGreaterThan(ThreatLevel.MEDIUM);
    });

    test('should calculate portal transition timing for coordinated attacks', () => {
      const timing = flankingController.calculateOptimalTransitionTiming(
        mockPortals[0],
        mockAIContext
      );

      expect(timing.approachDelay).toBeGreaterThan(0);
      expect(timing.transitionWindow).toBeGreaterThan(0);
      expect(timing.coordinationBuffer).toBeGreaterThan(0);
      expect(timing.totalSequenceTime).toBeGreaterThan(timing.transitionWindow);
    });
  });

  describe('Advanced Tactical Maneuvers', () => {
    test('should plan pincer movements using multiple portals', () => {
      const pincer = flankingController.planPincerMovement(mockAIContext);

      expect(pincer.leftFlank).toBeDefined();
      expect(pincer.rightFlank).toBeDefined();
      expect(pincer.convergencePoint).toBeDefined();
      expect(pincer.synchronizationTime).toBeGreaterThan(0);
    });

    test('should execute feint maneuvers to mislead player', () => {
      const feint = flankingController.planFeintManeuver(mockAIContext);

      expect(feint.feintPosition).toBeDefined();
      expect(feint.actualFlankingPosition).toBeDefined();
      expect(feint.feintDuration).toBeGreaterThan(0);
      expect(feint.misdirectionEffectiveness).toBeGreaterThan(0);
    });

    test('should plan suppression and flanking combinations', () => {
      const suppressionPlan = flankingController.planSuppressionFlanking(mockAIContext);

      expect(suppressionPlan.suppressionPositions).toHaveLength(1);
      expect(suppressionPlan.flankingRoutes).toHaveLength(2);
      expect(suppressionPlan.coordinationTiming).toBeDefined();
      expect(suppressionPlan.effectivenessPrediction).toBeGreaterThan(0);
    });

    test('should adapt to player defensive patterns', () => {
      // Simulate player using cover frequently
      const playerBehavior = {
        usesCoverFrequently: true,
        preferredCoverPositions: [new Vector3(45, 0, 30)],
        reactionTimeToFlanking: 2.5,
        portalUsageTendency: 0.7
      };

      flankingController.updatePlayerBehaviorModel(playerBehavior);

      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const adaptedStrategy = opportunities[0];

      expect(adaptedStrategy.adaptations).toBeDefined();
      expect(adaptedStrategy.adaptations.accountsForCover).toBe(true);
    });
  });

  describe('Risk Assessment and Safety', () => {
    test('should assess flanking route safety accurately', () => {
      const route = [
        new Vector3(10, 0, 10),
        new Vector3(25, 0, 35),
        new Vector3(45, 0, 40)
      ];

      const safety = flankingController.assessRouteRisk(route, mockAIContext);

      expect(safety.overallRisk).toBeDefined();
      expect(safety.riskFactors).toHaveLength(0); // Should be safe by default
      expect(safety.recommendedAlternatives).toBeDefined();
    });

    test('should identify ambush risks in flanking routes', () => {
      // Add a known ambush position
      flankingController.markPotentialAmbushPosition(new Vector3(35, 0, 30), ThreatLevel.HIGH);

      const route = [new Vector3(10, 0, 10), new Vector3(35, 0, 30), new Vector3(50, 0, 25)];
      const safety = flankingController.assessRouteRisk(route, mockAIContext);

      expect(safety.overallRisk).toBeGreaterThanOrEqual(ThreatLevel.MEDIUM);
      expect(safety.riskFactors).toContain('ambush_position');
    });

    test('should calculate escape route viability', () => {
      const flankingPosition = new Vector3(40, 0, 35);
      const escapeRoutes = flankingController.calculateEscapeRoutes(flankingPosition, mockAIContext);

      expect(escapeRoutes).toHaveLength(3); // Multiple escape options
      expect(escapeRoutes[0].viability).toBeGreaterThan(0.5);
      expect(escapeRoutes[0].timeToSafety).toBeGreaterThan(0);
    });

    test('should monitor flanking execution and abort if necessary', () => {
      const executionState = {
        phase: 'approach',
        startTime: Date.now() - 3000,
        currentPosition: new Vector3(20, 0, 20),
        targetPosition: new Vector3(40, 0, 35),
        detectionRisk: 0.7
      };

      const decision = flankingController.evaluateExecutionContinuation(executionState, mockAIContext);

      expect(decision.shouldContinue).toBe(false); // High detection risk
      expect(decision.recommendedAction).toBe('abort');
      expect(decision.fallbackStrategy).toBeDefined();
    });
  });

  describe('Learning and Adaptation', () => {
    test('should learn from successful flanking maneuvers', () => {
      const successfulManeuver = {
        type: 'portal_flanking',
        route: [new Vector3(10, 0, 10), new Vector3(30, 0, 30), new Vector3(45, 0, 40)],
        executionTime: 8000,
        effectiveness: 0.9,
        playerCounterResponse: 'retreat_through_portal'
      };

      flankingController.recordFlankingOutcome(successfulManeuver, true);

      const preferences = flankingController.getLearnedPreferences();
      expect(preferences.preferredTypes.portal_flanking).toBeGreaterThan(0.6);
    });

    test('should adjust tactics based on failure patterns', () => {
      // Record multiple failed direct flanking attempts
      for (let i = 0; i < 5; i++) {
        const failedManeuver = {
          type: 'direct_flanking',
          route: [new Vector3(10, 0, 10), new Vector3(40, 0, 15)],
          executionTime: 5000,
          effectiveness: 0.2,
          failureReason: 'detected_early'
        };
        flankingController.recordFlankingOutcome(failedManeuver, false);
      }

      const opportunities = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const directFlanking = opportunities.find(op => op.type === 'direct');

      expect(directFlanking!.effectiveness).toBeLessThan(0.5); // Should reduce confidence
    });

    test('should predict player counter-strategies', () => {
      const playerCounterStrategies = flankingController.predictPlayerCounterStrategies(mockAIContext);

      expect(playerCounterStrategies.mostLikely).toBeDefined();
      expect(playerCounterStrategies.probability).toBeGreaterThan(0);
      expect(playerCounterStrategies.suggestedCountermeasures).toHaveLength(2);
    });

    test('should optimize flanking timing based on historical data', () => {
      const optimalTiming = flankingController.getOptimalFlankingTiming(mockAIContext);

      expect(optimalTiming.bestExecutionTime).toBeGreaterThan(0);
      expect(optimalTiming.confidence).toBeGreaterThan(0.3);
      expect(optimalTiming.factors).toContain('player_attention_pattern');
    });
  });

  describe('Performance Optimization', () => {
    test('should execute flanking analysis efficiently', () => {
      const startTime = performance.now();

      for (let i = 0; i < 50; i++) {
        flankingController.analyzeFlankingOpportunities(mockAIContext);
      }

      const avgTime = (performance.now() - startTime) / 50;
      expect(avgTime).toBeLessThan(10); // Should average less than 10ms
    });

    test('should cache complex calculations for repeated scenarios', () => {
      const scenario = flankingController.generateScenarioKey(mockAIContext);

      // First calculation
      const start1 = performance.now();
      const result1 = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const time1 = performance.now() - start1;

      // Second calculation (should use cache)
      const start2 = performance.now();
      const result2 = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const time2 = performance.now() - start2;

      expect(result1[0].effectiveness).toBe(result2[0].effectiveness);
      expect(time2).toBeLessThan(time1 * 0.3); // Cache should provide significant speedup
    });

    test('should handle batch analysis for multiple bots', () => {
      const botContexts = [
        { ...mockAIContext, botState: { ...mockBotState, id: 'bot-1' } },
        { ...mockAIContext, botState: { ...mockBotState, id: 'bot-2' } },
        { ...mockAIContext, botState: { ...mockBotState, id: 'bot-3' } }
      ];

      const startTime = performance.now();
      const results = flankingController.batchAnalyzeOpportunities(botContexts);
      const batchTime = performance.now() - startTime;

      expect(results).toHaveLength(3);
      expect(batchTime).toBeLessThan(25); // Should handle 3 bots efficiently
    });

    test('should prioritize calculations based on urgency', () => {
      const urgentContext = { ...mockAIContext };
      urgentContext.botState.health = 20; // Critical health

      const urgentStart = performance.now();
      const urgentResult = flankingController.analyzeFlankingOpportunities(urgentContext);
      const urgentTime = performance.now() - urgentStart;

      const normalStart = performance.now();
      const normalResult = flankingController.analyzeFlankingOpportunities(mockAIContext);
      const normalTime = performance.now() - normalStart;

      // Urgent calculations should be faster (simplified) or given priority
      expect(urgentResult[0].type).toBe('escape'); // Should prioritize escape flanking
    });
  });
});