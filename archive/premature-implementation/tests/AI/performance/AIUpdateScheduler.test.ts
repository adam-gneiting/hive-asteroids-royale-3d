import { describe, test, expect, beforeEach } from '@jest/globals';
import { Vector3 } from 'three';
import { AIUpdateScheduler } from '../../../src/ai/performance/AIUpdateScheduler';
import {
  BotState,
  BotRole,
  ThreatLevel,
  AlertLevel,
  LODLevel,
  UpdatePriority,
  AIContext,
  ZoneId
} from '../../../src/types/AITypes';

describe('AIUpdateScheduler', () => {
  let scheduler: AIUpdateScheduler;
  let mockBotStates: BotState[];
  let mockPlayerState: any;

  beforeEach(() => {
    scheduler = new AIUpdateScheduler();

    mockPlayerState = {
      id: 'player-1',
      position: new Vector3(50, 0, 25),
      velocity: new Vector3(1, 0, 0),
      currentZone: 'zone-a' as ZoneId,
      health: 100,
      isInCombat: false,
      movementHistory: []
    };

    mockBotStates = [
      {
        id: 'bot-1',
        role: BotRole.ASSAULT,
        position: new Vector3(45, 0, 25), // Close to player
        velocity: new Vector3(0, 0, 0),
        health: 80,
        energy: 100,
        alertLevel: AlertLevel.COMBAT,
        currentZone: 'zone-a' as ZoneId,
        knownPortals: [],
        threatMap: new Map(),
        allyPositions: [],
        lastKnownPlayerPosition: new Vector3(50, 0, 25),
        updatePriority: UpdatePriority.HIGH,
        lodLevel: LODLevel.HIGH,
        lastUpdateTime: Date.now() - 1000
      },
      {
        id: 'bot-2',
        role: BotRole.SUPPORT,
        position: new Vector3(100, 0, 100), // Far from player
        velocity: new Vector3(0, 0, 0),
        health: 90,
        energy: 100,
        alertLevel: AlertLevel.RELAXED,
        currentZone: 'zone-b' as ZoneId,
        knownPortals: [],
        threatMap: new Map(),
        allyPositions: [],
        lastKnownPlayerPosition: new Vector3(50, 0, 25),
        updatePriority: UpdatePriority.LOW,
        lodLevel: LODLevel.LOW,
        lastUpdateTime: Date.now() - 5000
      },
      {
        id: 'bot-3',
        role: BotRole.SCOUT,
        position: new Vector3(75, 0, 30), // Medium distance
        velocity: new Vector3(1, 0, 1),
        health: 70,
        energy: 80,
        alertLevel: AlertLevel.ALERT,
        currentZone: 'zone-a' as ZoneId,
        knownPortals: [],
        threatMap: new Map(),
        allyPositions: [],
        lastKnownPlayerPosition: new Vector3(50, 0, 25),
        updatePriority: UpdatePriority.MEDIUM,
        lodLevel: LODLevel.MEDIUM,
        lastUpdateTime: Date.now() - 2000
      }
    ];

    // Register bots with scheduler
    mockBotStates.forEach(bot => scheduler.registerBot(bot));
    scheduler.setPlayerState(mockPlayerState);
  });

  describe('Update Scheduling', () => {
    test('should prioritize bots correctly based on multiple factors', () => {
      const priorities = scheduler.calculateUpdatePriorities();

      expect(priorities['bot-1']).toBeGreaterThan(priorities['bot-2']); // Close vs far
      expect(priorities['bot-1']).toBeGreaterThan(priorities['bot-3']); // Combat vs alert
      expect(priorities['bot-3']).toBeGreaterThan(priorities['bot-2']); // Alert vs relaxed
    });

    test('should respect frame time budget', () => {
      const frameStartTime = performance.now();
      const budget = 2; // 2ms budget

      const results = scheduler.updateWithBudget(budget, 0.016);

      const frameTime = performance.now() - frameStartTime;
      expect(frameTime).toBeLessThan(budget * 1.5); // Allow some overhead
      expect(results.botsUpdated).toBeGreaterThan(0);
      expect(results.budgetUsed).toBeLessThan(budget);
    });

    test('should update high priority bots first', () => {
      const updateOrder: string[] = [];
      scheduler.setUpdateCallback((botId: string) => {
        updateOrder.push(botId);
      });

      scheduler.updateWithBudget(10, 0.016);

      expect(updateOrder[0]).toBe('bot-1'); // Highest priority
    });

    test('should adapt update frequency based on LOD level', () => {
      const bot1Updates = scheduler.getUpdateFrequency('bot-1'); // High LOD
      const bot2Updates = scheduler.getUpdateFrequency('bot-2'); // Low LOD

      expect(bot1Updates).toBeGreaterThan(bot2Updates);
      expect(bot1Updates).toBeGreaterThanOrEqual(20); // At least 20 FPS for high LOD
      expect(bot2Updates).toBeLessThanOrEqual(5); // Max 5 FPS for low LOD
    });

    test('should handle LOD transitions smoothly', () => {
      // Move bot-2 closer to player
      const bot2 = mockBotStates.find(b => b.id === 'bot-2')!;
      bot2.position = new Vector3(55, 0, 30); // Close to player

      scheduler.updateBot(bot2);
      const newLOD = scheduler.calculateLOD(bot2, mockPlayerState);
      const transitionPlan = scheduler.planLODTransition('bot-2', bot2.lodLevel!, newLOD);

      expect(newLOD).toBe(LODLevel.HIGH);
      expect(transitionPlan.shouldTransition).toBe(true);
      expect(transitionPlan.transitionTime).toBeGreaterThan(0);
    });
  });

  describe('Performance Management', () => {
    test('should monitor frame performance', () => {
      // Simulate several frames
      for (let i = 0; i < 10; i++) {
        scheduler.updateWithBudget(2, 0.016);
      }

      const metrics = scheduler.getPerformanceMetrics();

      expect(metrics.averageFrameTime).toBeGreaterThan(0);
      expect(metrics.averageBudgetUsage).toBeGreaterThan(0);
      expect(metrics.budgetOverruns).toBeGreaterThanOrEqual(0);
      expect(metrics.framesSampled).toBe(10);
    });

    test('should detect performance issues', () => {
      // Simulate expensive updates that exceed budget
      scheduler.setUpdateCallback(() => {
        const start = performance.now();
        while (performance.now() - start < 5) { /* Busy wait */ }
      });

      scheduler.updateWithBudget(2, 0.016);

      const issues = scheduler.detectPerformanceIssues();
      expect(issues.budgetExceeded).toBe(true);
      expect(issues.suggestedOptimizations).toContain('reduce_update_frequency');
    });

    test('should auto-adjust update frequency when performance drops', () => {
      const initialFrequency = scheduler.getUpdateFrequency('bot-1');

      // Simulate performance issues
      for (let i = 0; i < 5; i++) {
        scheduler.recordFrameOverrun(3); // 3ms over budget
      }

      scheduler.adaptToPerformance();

      const adjustedFrequency = scheduler.getUpdateFrequency('bot-1');
      expect(adjustedFrequency).toBeLessThan(initialFrequency);
    });

    test('should balance bot count based on device capability', () => {
      scheduler.setDeviceProfile({
        cpuCores: 2,
        memoryGB: 4,
        platform: 'mobile',
        targetFPS: 60
      });

      const maxBots = scheduler.calculateOptimalBotCount();
      expect(maxBots).toBeLessThanOrEqual(15); // Mobile should limit bots

      scheduler.setDeviceProfile({
        cpuCores: 8,
        memoryGB: 16,
        platform: 'desktop',
        targetFPS: 60
      });

      const desktopMaxBots = scheduler.calculateOptimalBotCount();
      expect(desktopMaxBots).toBeGreaterThan(maxBots);
    });
  });

  describe('Adaptive Scheduling', () => {
    test('should group bots efficiently for batch updates', () => {
      const groups = scheduler.createUpdateGroups();

      expect(groups.highPriority.length).toBeGreaterThan(0);
      expect(groups.mediumPriority.length).toBeGreaterThan(0);
      expect(groups.lowPriority.length).toBeGreaterThan(0);

      // High priority group should have combat bots
      expect(groups.highPriority).toContain('bot-1');
    });

    test('should handle dynamic priority changes', () => {
      const initialPriority = scheduler.getBotPriority('bot-2');

      // Simulate bot entering combat
      const bot2 = mockBotStates.find(b => b.id === 'bot-2')!;
      bot2.alertLevel = AlertLevel.COMBAT;
      bot2.position = new Vector3(52, 0, 27); // Move near player

      scheduler.updateBot(bot2);
      const newPriority = scheduler.getBotPriority('bot-2');

      expect(newPriority).toBeGreaterThan(initialPriority);
    });

    test('should implement update deferral for low priority bots', () => {
      const deferredBots = scheduler.getDeferredBots(1); // 1ms budget

      expect(deferredBots.length).toBeGreaterThan(0);
      expect(deferredBots).toContain('bot-2'); // Low priority bot should be deferred
    });

    test('should recover from performance spikes gracefully', () => {
      // Simulate performance spike
      scheduler.recordFrameOverrun(8); // 8ms over budget
      scheduler.recordFrameOverrun(6);
      scheduler.recordFrameOverrun(7);

      const recoveryPlan = scheduler.createRecoveryPlan();

      expect(recoveryPlan.reduceUpdateFrequency).toBe(true);
      expect(recoveryPlan.temporaryLODReduction).toBe(true);
      expect(recoveryPlan.deferNonCriticalUpdates).toBe(true);
      expect(recoveryPlan.estimatedRecoveryTime).toBeGreaterThan(0);
    });
  });

  describe('Time Slicing', () => {
    test('should slice expensive updates across multiple frames', () => {
      const bot1 = mockBotStates.find(b => b.id === 'bot-1')!;

      scheduler.queueExpensiveUpdate('bot-1', 'pathfinding', {
        complexity: 'high',
        estimatedTime: 8000 // 8ms
      });

      const slicePlan = scheduler.createTimeSlicePlan('bot-1');

      expect(slicePlan.totalSlices).toBeGreaterThan(1);
      expect(slicePlan.sliceDuration).toBeLessThan(2000); // Less than 2ms per slice
      expect(slicePlan.frameSpacing).toBeGreaterThan(0);
    });

    test('should execute time slices without exceeding budget', () => {
      scheduler.queueExpensiveUpdate('bot-1', 'pathfinding', { estimatedTime: 6000 });

      let totalTime = 0;
      const maxFrames = 5;

      for (let frame = 0; frame < maxFrames; frame++) {
        const frameStart = performance.now();
        scheduler.executeTimeSlices(2); // 2ms budget per frame
        totalTime += performance.now() - frameStart;

        if (!scheduler.hasRemainingSlices('bot-1')) break;
      }

      expect(scheduler.hasRemainingSlices('bot-1')).toBe(false);
      expect(totalTime).toBeGreaterThan(0);
    });

    test('should prioritize critical slices over regular updates', () => {
      scheduler.queueExpensiveUpdate('bot-1', 'emergency_pathfinding', {
        priority: 'critical',
        estimatedTime: 5000
      });

      scheduler.queueExpensiveUpdate('bot-2', 'patrol_update', {
        priority: 'low',
        estimatedTime: 3000
      });

      const executionOrder = scheduler.getSliceExecutionOrder();

      expect(executionOrder[0].botId).toBe('bot-1');
      expect(executionOrder[0].priority).toBe('critical');
    });
  });

  describe('Memory Management', () => {
    test('should track memory usage per bot', () => {
      scheduler.trackMemoryUsage('bot-1', 'pathfinding_cache', 1024 * 1024); // 1MB
      scheduler.trackMemoryUsage('bot-1', 'behavior_tree', 512 * 1024); // 512KB

      const usage = scheduler.getBotMemoryUsage('bot-1');

      expect(usage.totalBytes).toBe(1536 * 1024); // 1.5MB
      expect(usage.components.pathfinding_cache).toBe(1024 * 1024);
      expect(usage.components.behavior_tree).toBe(512 * 1024);
    });

    test('should enforce memory limits and cleanup', () => {
      const memoryLimit = 50 * 1024 * 1024; // 50MB
      scheduler.setMemoryLimit(memoryLimit);

      // Simulate high memory usage
      for (let i = 0; i < 10; i++) {
        scheduler.trackMemoryUsage(`bot-${i}`, 'large_cache', 8 * 1024 * 1024); // 8MB each
      }

      const totalUsage = scheduler.getTotalMemoryUsage();
      expect(totalUsage).toBeLessThanOrEqual(memoryLimit * 1.1); // Allow 10% overhead

      const cleanupActions = scheduler.getMemoryCleanupActions();
      expect(cleanupActions.length).toBeGreaterThan(0);
    });

    test('should implement garbage collection strategies', () => {
      // Age some cached data
      scheduler.trackMemoryUsage('bot-1', 'old_cache', 2 * 1024 * 1024);
      scheduler.ageMemoryData('bot-1', 'old_cache', 30000); // 30 seconds old

      scheduler.runGarbageCollection();

      const usage = scheduler.getBotMemoryUsage('bot-1');
      expect(usage.components.old_cache).toBeUndefined(); // Should be cleaned up
    });
  });

  describe('Platform Optimization', () => {
    test('should optimize for mobile devices', () => {
      scheduler.setDeviceProfile({
        cpuCores: 4,
        memoryGB: 3,
        platform: 'mobile',
        targetFPS: 60,
        thermalThrottling: true
      });

      const mobileOptimizations = scheduler.getMobileOptimizations();

      expect(mobileOptimizations.maxConcurrentBots).toBeLessThanOrEqual(12);
      expect(mobileOptimizations.updateBudgetMs).toBeLessThanOrEqual(2);
      expect(mobileOptimizations.aggressiveLOD).toBe(true);
      expect(mobileOptimizations.thermalManagement).toBe(true);
    });

    test('should handle thermal throttling', () => {
      scheduler.setThermalState('hot');

      const thermalOptimizations = scheduler.getThermalOptimizations();

      expect(thermalOptimizations.reducedUpdateFrequency).toBe(true);
      expect(thermalOptimizations.simplifiedBehaviors).toBe(true);
      expect(thermalOptimizations.maxActiveBots).toBeLessThan(15);
    });

    test('should adapt to frame rate changes', () => {
      const initialBudget = scheduler.getFrameBudget();

      // Simulate frame rate drop
      scheduler.setTargetFrameRate(30); // Half frame rate

      const newBudget = scheduler.getFrameBudget();
      expect(newBudget).toBeGreaterThan(initialBudget); // More time per frame
    });

    test('should optimize for WebGL limitations', () => {
      scheduler.setPlatform('webgl');

      const webglOptimizations = scheduler.getWebGLOptimizations();

      expect(webglOptimizations.reducedPrecision).toBe(true);
      expect(webglOptimizations.simplifiedPhysics).toBe(true);
      expect(webglOptimizations.batchedUpdates).toBe(true);
    });
  });

  describe('Error Handling and Resilience', () => {
    test('should handle bot update failures gracefully', () => {
      scheduler.setUpdateCallback((botId: string) => {
        if (botId === 'bot-2') {
          throw new Error('Update failed');
        }
      });

      const results = scheduler.updateWithBudget(10, 0.016);

      expect(results.updateErrors).toBe(1);
      expect(results.botsUpdated).toBe(2); // Other bots should still update
    });

    test('should implement fallback strategies for performance issues', () => {
      // Simulate consecutive performance issues
      for (let i = 0; i < 10; i++) {
        scheduler.recordFrameOverrun(5);
      }

      const fallbackStrategy = scheduler.getFallbackStrategy();

      expect(fallbackStrategy.emergencyLODReduction).toBe(true);
      expect(fallbackStrategy.disableNonCriticalSystems).toBe(true);
      expect(fallbackStrategy.simplifiedBehaviors).toBe(true);
    });

    test('should recover from scheduler errors', () => {
      // Corrupt scheduler state
      scheduler.corruptInternalState();

      const recoveryResult = scheduler.attemptRecovery();

      expect(recoveryResult.success).toBe(true);
      expect(recoveryResult.botsRecovered).toBe(mockBotStates.length);
      expect(recoveryResult.performanceRestored).toBe(true);
    });
  });

  describe('Analytics and Profiling', () => {
    test('should provide detailed update analytics', () => {
      // Run several update cycles
      for (let i = 0; i < 20; i++) {
        scheduler.updateWithBudget(2, 0.016);
      }

      const analytics = scheduler.getUpdateAnalytics();

      expect(analytics.totalUpdatesPerformed).toBeGreaterThan(0);
      expect(analytics.averageUpdateTime).toBeGreaterThan(0);
      expect(analytics.updateDistribution).toBeDefined();
      expect(analytics.performanceBottlenecks).toBeDefined();
    });

    test('should identify performance bottlenecks', () => {
      scheduler.setUpdateCallback((botId: string) => {
        // Simulate different update costs
        const cost = botId === 'bot-1' ? 3 : 1; // bot-1 is expensive
        const start = performance.now();
        while (performance.now() - start < cost) { /* Busy wait */ }
      });

      scheduler.updateWithBudget(10, 0.016);

      const bottlenecks = scheduler.identifyBottlenecks();

      expect(bottlenecks.expensiveBots).toContain('bot-1');
      expect(bottlenecks.recommendations).toContain('optimize_bot_1_updates');
    });

    test('should track LOD transition efficiency', () => {
      // Force LOD transitions
      const bot = mockBotStates[0];

      scheduler.transitionBotLOD(bot.id, LODLevel.LOW, LODLevel.HIGH);
      scheduler.transitionBotLOD(bot.id, LODLevel.HIGH, LODLevel.MEDIUM);

      const transitionMetrics = scheduler.getLODTransitionMetrics();

      expect(transitionMetrics.totalTransitions).toBe(2);
      expect(transitionMetrics.averageTransitionTime).toBeGreaterThan(0);
      expect(transitionMetrics.transitionSuccess).toBe(1.0);
    });
  });
});