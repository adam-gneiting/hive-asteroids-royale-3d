# AI System Architecture - Complete Design

## Overview

The AI system architecture for Hive Asteroids Royal 3D implements a sophisticated multi-layered approach combining behavioral trees, portal-aware navigation, tactical decision making, and performance optimization for mobile platforms.

## System Architecture Layers

### 1. Core AI Layer
```
┌─────────────────────────────────────────────────────────────┐
│                    AI Control Layer                        │
├─────────────────────────────────────────────────────────────┤
│  AIController  │  DecisionEngine  │  PerformanceManager    │
│  - Bot State   │  - Behavioral    │  - Update Throttling   │
│  - Navigation  │    Trees         │  - LOD Management      │
│  - Combat      │  - Goal System   │  - Memory Optimization │
└─────────────────────────────────────────────────────────────┘
```

### 2. Navigation & Spatial Layer
```
┌─────────────────────────────────────────────────────────────┐
│                Portal-Aware Navigation                     │
├─────────────────────────────────────────────────────────────┤
│  NavigationMesh │  PortalManager  │  SpatialAwareness      │
│  - 3D Pathfind  │  - Portal Graph │  - Threat Analysis     │
│  - Obstacle     │  - Transition   │  - Territory Mapping   │
│    Avoidance    │    Planning     │  - Formation System   │
└─────────────────────────────────────────────────────────────┘
```

### 3. Tactical & Strategic Layer
```
┌─────────────────────────────────────────────────────────────┐
│                Tactical Intelligence                       │
├─────────────────────────────────────────────────────────────┤
│  TacticalAI     │  FlankingSystem │  GroupCoordination     │
│  - Strategy     │  - Position     │  - Squad Tactics       │
│    Selection    │    Analysis     │  - Communication       │
│  - Risk         │  - Movement     │  - Resource Sharing    │
│    Assessment   │    Prediction   │  - Role Assignment     │
└─────────────────────────────────────────────────────────────┘
```

## Core Components

### AIController
```typescript
interface AIController {
  // Core State Management
  botState: BotState;
  difficultyLevel: DifficultyLevel;
  performanceProfile: PerformanceProfile;

  // Navigation Components
  navigator: PortalAwareNavigator;
  spatialAwareness: SpatialAwarenessSystem;

  // Decision Making
  behavioralTree: BehavioralTreeController;
  tacticalAI: TacticalAISystem;

  // Performance Optimization
  updateManager: AIUpdateManager;
  memoryPool: AIMemoryPool;

  // Core Methods
  update(deltaTime: number): void;
  processDecisions(): void;
  updateNavigation(): void;
  handlePortalTransitions(): void;
  optimizePerformance(): void;
}
```

### BotState Management
```typescript
interface BotState {
  // Identity & Role
  id: string;
  role: BotRole; // ASSAULT, SUPPORT, SCOUT, DEFENDER
  difficulty: DifficultyLevel;

  // Physical State
  position: Vector3;
  velocity: Vector3;
  health: number;
  energy: number;

  // Mental State
  currentGoal: Goal;
  alertLevel: AlertLevel;
  morale: number;

  // Spatial Awareness
  currentZone: ZoneId;
  knownPortals: Portal[];
  threatMap: ThreatMap;
  allyPositions: Vector3[];

  // Tactical State
  formation: FormationRole;
  combatState: CombatState;
  lastKnownPlayerPosition: Vector3;

  // Performance State
  updatePriority: UpdatePriority;
  lodLevel: LODLevel;
  lastUpdateTime: number;
}
```

## Behavioral Tree Architecture Integration

### Main Behavior Tree Structure
```
ROOT (Selector)
├── Emergency Response (Sequence)
│   ├── Check Critical Health
│   ├── Find Nearest Cover
│   └── Execute Retreat Through Portal
├── Combat Behavior (Selector)
│   ├── Engage Target (Sequence)
│   ├── Flank Through Portal (Sequence)
│   └── Support Allies (Sequence)
├── Patrol Behavior (Sequence)
│   ├── Check Assigned Zone
│   ├── Navigate Through Portals
│   └── Report Status
└── Idle Behavior (Sequence)
    ├── Maintain Formation
    └── Scan for Threats
```

### Portal-Aware Decision Nodes
```typescript
class PortalNavigationNode extends BehavioralTreeNode {
  execute(context: AIContext): NodeResult {
    const portalManager = context.portalManager;
    const currentZone = context.botState.currentZone;
    const targetZone = context.currentGoal.targetZone;

    // Calculate portal path
    const portalPath = portalManager.findPath(currentZone, targetZone);

    if (portalPath.length > 0) {
      // Execute portal navigation sequence
      return this.executePortalNavigation(portalPath, context);
    }

    // Fallback to local navigation
    return NodeResult.FAILURE;
  }

  private executePortalNavigation(path: Portal[], context: AIContext): NodeResult {
    const navigator = context.navigator;
    const nextPortal = path[0];

    // Check portal safety
    if (!this.isPortalSafe(nextPortal, context)) {
      return NodeResult.FAILURE;
    }

    // Navigate to portal
    navigator.setTarget(nextPortal.position);
    return NodeResult.RUNNING;
  }
}
```

## Performance Optimization Architecture

### AI Update Manager
```typescript
class AIUpdateManager {
  private aiControllers: Map<string, AIController> = new Map();
  private updateGroups: AIUpdateGroup[] = [];
  private performanceMonitor: PerformanceMonitor;

  // Mobile-optimized update cycles
  private readonly TARGET_FPS = 60;
  private readonly AI_UPDATE_BUDGET_MS = 2; // 2ms per frame for AI
  private readonly MAX_UPDATES_PER_FRAME = 5;

  public update(deltaTime: number): void {
    const startTime = performance.now();
    let updatesThisFrame = 0;

    // Priority-based updating
    const prioritizedAIs = this.getPrioritizedAIs();

    for (const ai of prioritizedAIs) {
      if (updatesThisFrame >= this.MAX_UPDATES_PER_FRAME) break;
      if (performance.now() - startTime >= this.AI_UPDATE_BUDGET_MS) break;

      this.updateAI(ai, deltaTime);
      updatesThisFrame++;
    }

    // Update performance metrics
    this.performanceMonitor.recordFrame(updatesThisFrame, performance.now() - startTime);
  }

  private getPrioritizedAIs(): AIController[] {
    return Array.from(this.aiControllers.values())
      .sort((a, b) => {
        // Priority factors:
        // 1. Distance to player
        // 2. Combat state
        // 3. Update frequency requirements
        return this.calculatePriority(b) - this.calculatePriority(a);
      });
  }
}
```

### Level of Detail (LOD) System
```typescript
enum LODLevel {
  HIGH = 0,    // Full AI processing (close to player)
  MEDIUM = 1,  // Reduced update frequency
  LOW = 2,     // Basic navigation only
  CULLED = 3   // Minimal processing
}

class AILODSystem {
  public calculateLOD(bot: BotState, player: PlayerState): LODLevel {
    const distance = Vector3.distance(bot.position, player.position);
    const isInSameZone = bot.currentZone === player.currentZone;
    const isInCombat = bot.combatState === CombatState.ENGAGING;

    // High LOD conditions
    if (distance < 50 && isInSameZone) return LODLevel.HIGH;
    if (isInCombat && distance < 100) return LODLevel.HIGH;

    // Medium LOD conditions
    if (distance < 150 || isInSameZone) return LODLevel.MEDIUM;

    // Low LOD conditions
    if (distance < 300) return LODLevel.LOW;

    // Cull distant bots
    return LODLevel.CULLED;
  }

  public getUpdateFrequency(lod: LODLevel): number {
    switch (lod) {
      case LODLevel.HIGH: return 60; // 60 FPS
      case LODLevel.MEDIUM: return 20; // 20 FPS
      case LODLevel.LOW: return 5; // 5 FPS
      case LODLevel.CULLED: return 1; // 1 FPS
    }
  }
}
```

## Difficulty Scaling Architecture

### Adaptive Difficulty System
```typescript
class DifficultyScalingSystem {
  private playerPerformance: PlayerPerformanceTracker;
  private difficultyModifiers: DifficultyModifiers;

  public updateDifficulty(gameState: GameState): DifficultyLevel {
    const performance = this.playerPerformance.getRecentPerformance();

    // Performance metrics
    const killDeathRatio = performance.kills / Math.max(performance.deaths, 1);
    const survivalTime = performance.averageSurvivalTime;
    const accuracy = performance.shotAccuracy;

    // Calculate difficulty adjustment
    let difficultyScore = 0;

    if (killDeathRatio > 2.0) difficultyScore += 1;
    if (killDeathRatio > 3.0) difficultyScore += 1;
    if (survivalTime > 300) difficultyScore += 1; // 5 minutes
    if (accuracy > 0.7) difficultyScore += 1;

    // Apply difficulty modifications
    return this.adjustAIDifficulty(difficultyScore);
  }

  private adjustAIDifficulty(score: number): DifficultyLevel {
    switch (score) {
      case 0:
      case 1: return DifficultyLevel.EASY;
      case 2: return DifficultyLevel.NORMAL;
      case 3: return DifficultyLevel.HARD;
      case 4: return DifficultyLevel.EXPERT;
      default: return DifficultyLevel.NORMAL;
    }
  }
}

interface DifficultyModifiers {
  // Accuracy modifiers
  aimAccuracy: number;      // 0.3 (easy) to 0.95 (expert)
  reactionTime: number;     // 0.8s (easy) to 0.1s (expert)

  // Navigation modifiers
  pathfindingOptimality: number; // 0.7 (easy) to 1.0 (expert)
  portalUsageFrequency: number;  // 0.3 (easy) to 0.9 (expert)

  // Tactical modifiers
  flankingProbability: number;   // 0.1 (easy) to 0.8 (expert)
  coordinationLevel: number;     // 0.2 (easy) to 0.9 (expert)

  // Resource modifiers
  healthMultiplier: number;      // 1.5 (easy) to 0.8 (expert)
  damageMultiplier: number;      // 0.7 (easy) to 1.3 (expert)
}
```

## Memory and Performance Optimization

### AI Memory Pool
```typescript
class AIMemoryPool {
  private pathfindingCache: LRUCache<string, PathfindingResult>;
  private portalPathCache: LRUCache<string, Portal[]>;
  private threatAnalysisCache: LRUCache<string, ThreatAnalysis>;

  // Mobile optimization
  private readonly MAX_CACHE_SIZE = 1000;
  private readonly CACHE_TTL_MS = 30000; // 30 seconds

  public getOrComputePath(start: Vector3, end: Vector3, zoneId: string): PathfindingResult {
    const cacheKey = `${start.toString()}-${end.toString()}-${zoneId}`;

    let result = this.pathfindingCache.get(cacheKey);
    if (!result) {
      result = this.computePathfinding(start, end, zoneId);
      this.pathfindingCache.set(cacheKey, result);
    }

    return result;
  }

  public cleanup(): void {
    // Regular memory cleanup for mobile
    this.pathfindingCache.prune();
    this.portalPathCache.prune();
    this.threatAnalysisCache.prune();
  }
}
```

## Integration Points

### Portal System Integration
- **Navigation**: AI uses portal graph for pathfinding across zones
- **Tactical**: AI considers portal positions for flanking maneuvers
- **Performance**: Portal transitions trigger LOD updates

### Player Interaction
- **Tracking**: AI maintains player position awareness across portals
- **Prediction**: AI predicts player movement through portal network
- **Engagement**: AI coordinates attacks considering portal escape routes

### Mobile Optimization
- **Update Throttling**: Dynamic update frequencies based on LOD
- **Memory Management**: Aggressive caching and cleanup strategies
- **Battery Efficiency**: Reduced processing for background AIs

## Technical Specifications

### Performance Targets
- **AI Update Budget**: 2ms per frame (3.3% of 60 FPS budget)
- **Maximum Active AIs**: 20 concurrent bots
- **Memory Usage**: <50MB for complete AI system
- **LOD Transition Smoothness**: <100ms switching time

### Platform Adaptations
- **iOS**: Metal compute shaders for navigation mesh
- **Android**: Vulkan optimizations for spatial queries
- **WebGL**: Worker threads for AI processing
- **Desktop**: Full-featured AI with advanced behaviors

This architecture provides a comprehensive foundation for intelligent, portal-aware AI bots that adapt to player skill while maintaining optimal performance on mobile platforms.