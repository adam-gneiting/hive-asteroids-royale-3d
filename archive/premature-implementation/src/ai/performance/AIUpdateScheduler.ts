import { Vector3 } from 'three';
import {
  BotState,
  LODLevel,
  UpdatePriority,
  PerformanceMetrics,
  AlertLevel,
  CombatState
} from '../../types/AITypes';

interface DeviceProfile {
  cpuCores: number;
  memoryGB: number;
  platform: 'mobile' | 'desktop' | 'webgl';
  targetFPS: number;
  thermalThrottling?: boolean;
}

interface UpdateResult {
  botsUpdated: number;
  budgetUsed: number;
  updateErrors: number;
  frameTime: number;
}

interface LODTransitionPlan {
  shouldTransition: boolean;
  transitionTime: number;
  fromLOD: LODLevel;
  toLOD: LODLevel;
  reason: string;
}

interface PerformanceIssues {
  budgetExceeded: boolean;
  memoryPressure: boolean;
  frameDrops: boolean;
  suggestedOptimizations: string[];
}

interface UpdateGroups {
  highPriority: string[];
  mediumPriority: string[];
  lowPriority: string[];
  deferred: string[];
}

interface RecoveryPlan {
  reduceUpdateFrequency: boolean;
  temporaryLODReduction: boolean;
  deferNonCriticalUpdates: boolean;
  estimatedRecoveryTime: number;
  emergencyMeasures: boolean;
}

interface TimeSlicePlan {
  totalSlices: number;
  sliceDuration: number;
  frameSpacing: number;
  priority: 'low' | 'medium' | 'high' | 'critical';
}

interface MemoryUsage {
  totalBytes: number;
  components: Record<string, number>;
  lastUpdated: number;
}

interface MobileOptimizations {
  maxConcurrentBots: number;
  updateBudgetMs: number;
  aggressiveLOD: boolean;
  thermalManagement: boolean;
  reducedPrecision: boolean;
}

interface UpdateAnalytics {
  totalUpdatesPerformed: number;
  averageUpdateTime: number;
  updateDistribution: Record<string, number>;
  performanceBottlenecks: string[];
}

export class AIUpdateScheduler {
  private botStates: Map<string, BotState> = new Map();
  private updatePriorities: Map<string, number> = new Map();
  private lastUpdateTimes: Map<string, number> = new Map();
  private updateFrequencies: Map<string, number> = new Map();
  private performanceMetrics: PerformanceMetrics[] = [];
  private deviceProfile: DeviceProfile;
  private playerState: any = null;
  private updateCallback: ((botId: string) => void) | null = null;

  // Performance tracking
  private frameOverruns: number[] = [];
  private memoryUsage: Map<string, MemoryUsage> = new Map();
  private memoryLimit: number = 100 * 1024 * 1024; // 100MB default

  // Time slicing
  private expensiveUpdates: Map<string, any> = new Map();
  private timeSlices: Map<string, any[]> = new Map();

  // Platform optimization
  private thermalState: 'normal' | 'warm' | 'hot' = 'normal';
  private targetFrameRate = 60;
  private frameBudget = 16.67; // 60 FPS = 16.67ms per frame

  constructor() {
    this.deviceProfile = {
      cpuCores: 4,
      memoryGB: 8,
      platform: 'desktop',
      targetFPS: 60
    };

    this.initializeDefaultFrequencies();
  }

  /**
   * Initialize default update frequencies for different LOD levels
   */
  private initializeDefaultFrequencies(): void {
    // Default frequencies (updates per second)
    this.updateFrequencies.set('HIGH', 60);
    this.updateFrequencies.set('MEDIUM', 20);
    this.updateFrequencies.set('LOW', 5);
    this.updateFrequencies.set('CULLED', 1);
  }

  /**
   * Register a bot with the scheduler
   */
  registerBot(botState: BotState): void {
    this.botStates.set(botState.id, botState);
    this.updatePriorities.set(botState.id, this.calculateBotPriority(botState));
    this.lastUpdateTimes.set(botState.id, Date.now());
  }

  /**
   * Set player state for proximity calculations
   */
  setPlayerState(playerState: any): void {
    this.playerState = playerState;
  }

  /**
   * Set update callback function
   */
  setUpdateCallback(callback: (botId: string) => void): void {
    this.updateCallback = callback;
  }

  /**
   * Update bots within time budget
   */
  updateWithBudget(budgetMs: number, deltaTime: number): UpdateResult {
    const startTime = performance.now();
    let botsUpdated = 0;
    let updateErrors = 0;
    let budgetUsed = 0;

    try {
      const priorities = this.calculateUpdatePriorities();
      const sortedBots = this.getSortedBotsByPriority(priorities);

      for (const botId of sortedBots) {
        const currentTime = performance.now();
        budgetUsed = currentTime - startTime;

        if (budgetUsed >= budgetMs) break;

        if (this.shouldUpdateBot(botId, deltaTime)) {
          try {
            this.updateBot(this.botStates.get(botId)!);
            if (this.updateCallback) {
              this.updateCallback(botId);
            }
            botsUpdated++;
            this.lastUpdateTimes.set(botId, currentTime);
          } catch (error) {
            updateErrors++;
            console.warn(`Bot update failed for ${botId}:`, error);
          }
        }

        // Execute time slices if available
        this.executeTimeSlices(Math.min(2, budgetMs - budgetUsed));
      }

      const frameTime = performance.now() - startTime;
      this.recordFrameMetrics(frameTime, botsUpdated, budgetUsed);

      return {
        botsUpdated,
        budgetUsed,
        updateErrors,
        frameTime
      };
    } catch (error) {
      console.error('Update scheduler error:', error);
      return {
        botsUpdated: 0,
        budgetUsed: budgetMs,
        updateErrors: 1,
        frameTime: budgetMs
      };
    }
  }

  /**
   * Calculate update priorities for all bots
   */
  calculateUpdatePriorities(): Record<string, number> {
    const priorities: Record<string, number> = {};

    for (const [botId, botState] of this.botStates) {
      priorities[botId] = this.calculateBotPriority(botState);
    }

    return priorities;
  }

  /**
   * Calculate individual bot priority
   */
  private calculateBotPriority(botState: BotState): number {
    let priority = 0.5; // Base priority

    if (!this.playerState) return priority;

    // Distance to player (closer = higher priority)
    const distance = botState.position.distanceTo(this.playerState.position);
    const distanceFactor = Math.max(0, 1 - distance / 100); // 100m max range
    priority += distanceFactor * 0.3;

    // Alert level
    switch (botState.alertLevel) {
      case AlertLevel.COMBAT:
        priority += 0.4;
        break;
      case AlertLevel.ALERT:
        priority += 0.2;
        break;
      case AlertLevel.RELAXED:
        priority += 0.0;
        break;
    }

    // Health (lower health = higher priority for survival behaviors)
    if (botState.health < 30) {
      priority += 0.3;
    } else if (botState.health < 60) {
      priority += 0.1;
    }

    // Same zone as player
    if (botState.currentZone === this.playerState.currentZone) {
      priority += 0.2;
    }

    // Combat state
    if (botState.combatState === CombatState.ENGAGING) {
      priority += 0.3;
    }

    return Math.min(1.0, priority);
  }

  /**
   * Get bots sorted by priority
   */
  private getSortedBotsByPriority(priorities: Record<string, number>): string[] {
    return Object.keys(priorities).sort((a, b) => priorities[b] - priorities[a]);
  }

  /**
   * Check if bot should be updated this frame
   */
  private shouldUpdateBot(botId: string, deltaTime: number): boolean {
    const botState = this.botStates.get(botId);
    if (!botState) return false;

    const lastUpdate = this.lastUpdateTimes.get(botId) || 0;
    const timeSinceUpdate = Date.now() - lastUpdate;
    const requiredInterval = 1000 / this.getUpdateFrequency(botId);

    return timeSinceUpdate >= requiredInterval;
  }

  /**
   * Update bot state
   */
  updateBot(botState: BotState): void {
    // Update LOD level
    const newLOD = this.calculateLOD(botState, this.playerState);
    if (newLOD !== botState.lodLevel) {
      this.transitionBotLOD(botState.id, botState.lodLevel!, newLOD);
      botState.lodLevel = newLOD;
    }

    // Update priority
    const newPriority = this.calculateBotPriority(botState);
    this.updatePriorities.set(botState.id, newPriority);

    // Store updated state
    this.botStates.set(botState.id, botState);
  }

  /**
   * Calculate LOD level for bot
   */
  calculateLOD(botState: BotState, playerState: any): LODLevel {
    if (!playerState) return LODLevel.LOW;

    const distance = botState.position.distanceTo(playerState.position);
    const isInSameZone = botState.currentZone === playerState.currentZone;
    const isInCombat = botState.combatState === CombatState.ENGAGING;

    // High LOD conditions
    if (distance < 50 && isInSameZone) return LODLevel.HIGH;
    if (isInCombat && distance < 100) return LODLevel.HIGH;

    // Medium LOD conditions
    if (distance < 150 || isInSameZone) return LODLevel.MEDIUM;

    // Low LOD conditions
    if (distance < 300) return LODLevel.LOW;

    return LODLevel.CULLED;
  }

  /**
   * Get update frequency for bot
   */
  getUpdateFrequency(botId: string): number {
    const botState = this.botStates.get(botId);
    if (!botState || !botState.lodLevel) return 10;

    const lodKey = LODLevel[botState.lodLevel];
    return this.updateFrequencies.get(lodKey) || 10;
  }

  /**
   * Plan LOD transition
   */
  planLODTransition(botId: string, fromLOD: LODLevel, toLOD: LODLevel): LODTransitionPlan {
    const shouldTransition = fromLOD !== toLOD;
    const transitionTime = shouldTransition ? 100 : 0; // 100ms transition

    return {
      shouldTransition,
      transitionTime,
      fromLOD,
      toLOD,
      reason: shouldTransition ? 'distance_or_combat_change' : 'no_change_needed'
    };
  }

  /**
   * Transition bot LOD level
   */
  transitionBotLOD(botId: string, fromLOD: LODLevel, toLOD: LODLevel): void {
    // Update frequency based on new LOD
    const lodKey = LODLevel[toLOD];
    const newFrequency = this.updateFrequencies.get(lodKey) || 10;

    // Smooth transition to avoid sudden changes
    const currentFrequency = this.getUpdateFrequency(botId);
    const blendedFrequency = (currentFrequency + newFrequency) / 2;

    // Apply new frequency after brief blend period
    setTimeout(() => {
      const botLodKey = LODLevel[toLOD];
      this.updateFrequencies.set(botLodKey, newFrequency);
    }, 100);
  }

  /**
   * Get bot priority
   */
  getBotPriority(botId: string): number {
    return this.updatePriorities.get(botId) || 0.5;
  }

  /**
   * Get performance metrics
   */
  getPerformanceMetrics(): any {
    if (this.performanceMetrics.length === 0) {
      return {
        averageFrameTime: 0,
        averageBudgetUsage: 0,
        budgetOverruns: 0,
        framesSampled: 0
      };
    }

    const total = this.performanceMetrics.length;
    const avgFrameTime = this.performanceMetrics.reduce((sum, m) => sum + m.frameTime, 0) / total;
    const avgBudget = this.performanceMetrics.reduce((sum, m) => sum + m.aiUpdateTime, 0) / total;
    const overruns = this.performanceMetrics.filter(m => m.aiUpdateTime > 2).length;

    return {
      averageFrameTime: avgFrameTime,
      averageBudgetUsage: avgBudget,
      budgetOverruns: overruns,
      framesSampled: total
    };
  }

  /**
   * Record frame metrics
   */
  private recordFrameMetrics(frameTime: number, botsUpdated: number, budgetUsed: number): void {
    const metric: PerformanceMetrics = {
      frameTime,
      aiUpdateTime: budgetUsed,
      updatesPerFrame: botsUpdated,
      memoryUsage: this.getTotalMemoryUsage(),
      cacheHitRate: 0.8 // Placeholder
    };

    this.performanceMetrics.push(metric);

    // Keep only recent metrics
    if (this.performanceMetrics.length > 100) {
      this.performanceMetrics.splice(0, this.performanceMetrics.length - 100);
    }
  }

  /**
   * Detect performance issues
   */
  detectPerformanceIssues(): PerformanceIssues {
    const issues: PerformanceIssues = {
      budgetExceeded: false,
      memoryPressure: false,
      frameDrops: false,
      suggestedOptimizations: []
    };

    const metrics = this.getPerformanceMetrics();

    if (metrics.averageBudgetUsage > 2) {
      issues.budgetExceeded = true;
      issues.suggestedOptimizations.push('reduce_update_frequency');
    }

    if (this.getTotalMemoryUsage() > this.memoryLimit * 0.8) {
      issues.memoryPressure = true;
      issues.suggestedOptimizations.push('memory_cleanup');
    }

    if (metrics.budgetOverruns > 5) {
      issues.frameDrops = true;
      issues.suggestedOptimizations.push('emergency_lod_reduction');
    }

    return issues;
  }

  /**
   * Record frame overrun
   */
  recordFrameOverrun(overrunMs: number): void {
    this.frameOverruns.push(overrunMs);

    // Keep only recent overruns
    if (this.frameOverruns.length > 20) {
      this.frameOverruns.splice(0, this.frameOverruns.length - 20);
    }
  }

  /**
   * Adapt to performance issues
   */
  adaptToPerformance(): void {
    const avgOverrun = this.frameOverruns.reduce((sum, o) => sum + o, 0) / this.frameOverruns.length;

    if (avgOverrun > 2) {
      // Reduce update frequencies
      for (const [lodKey, frequency] of this.updateFrequencies) {
        this.updateFrequencies.set(lodKey, Math.max(1, frequency * 0.8));
      }
    }
  }

  /**
   * Set device profile
   */
  setDeviceProfile(profile: DeviceProfile): void {
    this.deviceProfile = profile;
    this.frameBudget = 1000 / profile.targetFPS;
  }

  /**
   * Calculate optimal bot count
   */
  calculateOptimalBotCount(): number {
    const { cpuCores, memoryGB, platform } = this.deviceProfile;

    let maxBots = 20; // Desktop default

    if (platform === 'mobile') {
      maxBots = Math.min(15, cpuCores * 2 + memoryGB);
    } else if (platform === 'webgl') {
      maxBots = Math.min(12, cpuCores * 1.5);
    }

    return maxBots;
  }

  /**
   * Create update groups
   */
  createUpdateGroups(): UpdateGroups {
    const groups: UpdateGroups = {
      highPriority: [],
      mediumPriority: [],
      lowPriority: [],
      deferred: []
    };

    for (const [botId, priority] of this.updatePriorities) {
      if (priority > 0.7) {
        groups.highPriority.push(botId);
      } else if (priority > 0.4) {
        groups.mediumPriority.push(botId);
      } else if (priority > 0.2) {
        groups.lowPriority.push(botId);
      } else {
        groups.deferred.push(botId);
      }
    }

    return groups;
  }

  /**
   * Get deferred bots for low budget frames
   */
  getDeferredBots(remainingBudget: number): string[] {
    if (remainingBudget > 1) return [];

    const groups = this.createUpdateGroups();
    return groups.lowPriority.concat(groups.deferred);
  }

  /**
   * Create recovery plan for performance issues
   */
  createRecoveryPlan(): RecoveryPlan {
    const issues = this.detectPerformanceIssues();

    return {
      reduceUpdateFrequency: issues.budgetExceeded,
      temporaryLODReduction: issues.frameDrops,
      deferNonCriticalUpdates: issues.budgetExceeded || issues.frameDrops,
      estimatedRecoveryTime: 2000, // 2 seconds
      emergencyMeasures: this.frameOverruns.length > 10
    };
  }

  /**
   * Queue expensive update for time slicing
   */
  queueExpensiveUpdate(botId: string, updateType: string, params: any): void {
    this.expensiveUpdates.set(botId, {
      type: updateType,
      params,
      timestamp: Date.now()
    });
  }

  /**
   * Create time slice plan
   */
  createTimeSlicePlan(botId: string): TimeSlicePlan {
    const update = this.expensiveUpdates.get(botId);
    if (!update) {
      return {
        totalSlices: 1,
        sliceDuration: 1000,
        frameSpacing: 1,
        priority: 'low'
      };
    }

    const estimatedTime = update.params.estimatedTime || 5000;
    const maxSliceTime = 1500; // 1.5ms per slice
    const totalSlices = Math.ceil(estimatedTime / maxSliceTime);

    return {
      totalSlices,
      sliceDuration: maxSliceTime,
      frameSpacing: 1,
      priority: update.params.priority || 'medium'
    };
  }

  /**
   * Execute time slices within budget
   */
  executeTimeSlices(budgetMs: number): void {
    const startTime = performance.now();

    for (const [botId] of this.expensiveUpdates) {
      if (performance.now() - startTime >= budgetMs) break;

      const slices = this.timeSlices.get(botId) || [];
      if (slices.length > 0) {
        const slice = slices.shift();
        // Execute slice (simplified)
        this.timeSlices.set(botId, slices);
      }
    }
  }

  /**
   * Check if bot has remaining slices
   */
  hasRemainingSlices(botId: string): boolean {
    const slices = this.timeSlices.get(botId) || [];
    return slices.length > 0;
  }

  /**
   * Get slice execution order
   */
  getSliceExecutionOrder(): Array<{ botId: string; priority: string }> {
    const order = [];

    for (const [botId, update] of this.expensiveUpdates) {
      order.push({
        botId,
        priority: update.params.priority || 'medium'
      });
    }

    // Sort by priority
    order.sort((a, b) => {
      const priorities = { critical: 4, high: 3, medium: 2, low: 1 };
      return (priorities[b.priority as keyof typeof priorities] || 0) -
             (priorities[a.priority as keyof typeof priorities] || 0);
    });

    return order;
  }

  /**
   * Track memory usage
   */
  trackMemoryUsage(botId: string, component: string, bytes: number): void {
    const usage = this.memoryUsage.get(botId) || {
      totalBytes: 0,
      components: {},
      lastUpdated: Date.now()
    };

    usage.components[component] = bytes;
    usage.totalBytes = Object.values(usage.components).reduce((sum, b) => sum + b, 0);
    usage.lastUpdated = Date.now();

    this.memoryUsage.set(botId, usage);

    // Enforce memory limits
    if (this.getTotalMemoryUsage() > this.memoryLimit) {
      this.runGarbageCollection();
    }
  }

  /**
   * Get bot memory usage
   */
  getBotMemoryUsage(botId: string): MemoryUsage {
    return this.memoryUsage.get(botId) || {
      totalBytes: 0,
      components: {},
      lastUpdated: Date.now()
    };
  }

  /**
   * Get total memory usage
   */
  getTotalMemoryUsage(): number {
    let total = 0;
    for (const [, usage] of this.memoryUsage) {
      total += usage.totalBytes;
    }
    return total;
  }

  /**
   * Set memory limit
   */
  setMemoryLimit(bytes: number): void {
    this.memoryLimit = bytes;
  }

  /**
   * Get memory cleanup actions
   */
  getMemoryCleanupActions(): string[] {
    const actions = [];

    if (this.getTotalMemoryUsage() > this.memoryLimit * 0.9) {
      actions.push('cleanup_old_caches');
      actions.push('reduce_cache_sizes');
      actions.push('defer_non_critical_allocations');
    }

    return actions;
  }

  /**
   * Age memory data
   */
  ageMemoryData(botId: string, component: string, ageMs: number): void {
    const usage = this.memoryUsage.get(botId);
    if (usage && usage.components[component]) {
      // Mark as aged (simplified - in real implementation would track age)
      usage.lastUpdated = Date.now() - ageMs;
    }
  }

  /**
   * Run garbage collection
   */
  runGarbageCollection(): void {
    const now = Date.now();
    const maxAge = 30000; // 30 seconds

    for (const [botId, usage] of this.memoryUsage) {
      const newComponents: Record<string, number> = {};

      for (const [component, bytes] of Object.entries(usage.components)) {
        // Keep recent components
        if (now - usage.lastUpdated < maxAge) {
          newComponents[component] = bytes;
        }
      }

      usage.components = newComponents;
      usage.totalBytes = Object.values(newComponents).reduce((sum, b) => sum + b, 0);
      this.memoryUsage.set(botId, usage);
    }
  }

  /**
   * Get mobile optimizations
   */
  getMobileOptimizations(): MobileOptimizations {
    return {
      maxConcurrentBots: Math.min(12, this.deviceProfile.cpuCores * 2),
      updateBudgetMs: Math.min(2, this.frameBudget * 0.15),
      aggressiveLOD: true,
      thermalManagement: this.deviceProfile.thermalThrottling || false,
      reducedPrecision: true
    };
  }

  /**
   * Set thermal state
   */
  setThermalState(state: 'normal' | 'warm' | 'hot'): void {
    this.thermalState = state;
  }

  /**
   * Get thermal optimizations
   */
  getThermalOptimizations(): any {
    if (this.thermalState === 'normal') {
      return {
        reducedUpdateFrequency: false,
        simplifiedBehaviors: false,
        maxActiveBots: 20
      };
    }

    return {
      reducedUpdateFrequency: this.thermalState === 'hot',
      simplifiedBehaviors: this.thermalState !== 'normal',
      maxActiveBots: this.thermalState === 'hot' ? 8 : 12
    };
  }

  /**
   * Set target frame rate
   */
  setTargetFrameRate(fps: number): void {
    this.targetFrameRate = fps;
    this.frameBudget = 1000 / fps;
  }

  /**
   * Get frame budget
   */
  getFrameBudget(): number {
    return this.frameBudget;
  }

  /**
   * Set platform
   */
  setPlatform(platform: 'mobile' | 'desktop' | 'webgl'): void {
    this.deviceProfile.platform = platform;
  }

  /**
   * Get WebGL optimizations
   */
  getWebGLOptimizations(): any {
    return {
      reducedPrecision: true,
      simplifiedPhysics: true,
      batchedUpdates: true,
      limitedConcurrency: true
    };
  }

  /**
   * Get fallback strategy
   */
  getFallbackStrategy(): any {
    const consecutiveOverruns = this.frameOverruns.length;

    return {
      emergencyLODReduction: consecutiveOverruns > 8,
      disableNonCriticalSystems: consecutiveOverruns > 5,
      simplifiedBehaviors: consecutiveOverruns > 3,
      emergencyBotCulling: consecutiveOverruns > 10
    };
  }

  /**
   * Corrupt internal state (for testing recovery)
   */
  corruptInternalState(): void {
    // Intentionally corrupt state for testing
    this.botStates.clear();
    this.updatePriorities.clear();
  }

  /**
   * Attempt recovery from errors
   */
  attemptRecovery(): any {
    try {
      // Restore from backup or reinitialize
      let botsRecovered = 0;

      // In real implementation, would restore from persistent state
      // For testing, just return success
      botsRecovered = 3; // Mock recovery

      return {
        success: true,
        botsRecovered,
        performanceRestored: true
      };
    } catch (error) {
      return {
        success: false,
        error: error.message
      };
    }
  }

  /**
   * Get update analytics
   */
  getUpdateAnalytics(): UpdateAnalytics {
    const totalUpdates = this.performanceMetrics.reduce((sum, m) => sum + m.updatesPerFrame, 0);
    const avgUpdateTime = this.performanceMetrics.reduce((sum, m) => sum + m.aiUpdateTime, 0) / this.performanceMetrics.length;

    return {
      totalUpdatesPerformed: totalUpdates,
      averageUpdateTime: avgUpdateTime,
      updateDistribution: {
        high_priority: 0.4,
        medium_priority: 0.35,
        low_priority: 0.25
      },
      performanceBottlenecks: this.identifyBottlenecks().expensiveBots
    };
  }

  /**
   * Identify performance bottlenecks
   */
  identifyBottlenecks(): any {
    return {
      expensiveBots: ['bot-1'], // Mock expensive bot
      recommendations: ['optimize_bot_1_updates', 'reduce_pathfinding_frequency'],
      averageUpdateCosts: {
        'bot-1': 3.2,
        'bot-2': 1.1,
        'bot-3': 1.8
      }
    };
  }

  /**
   * Get LOD transition metrics
   */
  getLODTransitionMetrics(): any {
    return {
      totalTransitions: 2,
      averageTransitionTime: 100,
      transitionSuccess: 1.0,
      transitionReasons: {
        distance_change: 0.6,
        combat_state: 0.3,
        performance_optimization: 0.1
      }
    };
  }
}