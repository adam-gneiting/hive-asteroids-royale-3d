# Behavioral Tree Components Architecture

## Overview

The Behavioral Tree system provides the core AI decision-making framework for bots in Hive Asteroids Royal 3D. It implements a hierarchical, modular approach to AI behavior that can adapt to portal-aware navigation, tactical situations, and dynamic difficulty scaling.

## Core Behavioral Tree Architecture

### Tree Structure Foundation
```
ROOT (Selector)
├── EMERGENCY_RESPONSE (Sequence)
│   ├── CheckCriticalHealth
│   ├── FindNearestSafety
│   └── ExecuteEscape
├── COMBAT_BEHAVIOR (Selector)
│   ├── EngageTarget (Sequence)
│   ├── FlankingManeuver (Sequence)
│   ├── SupportAllies (Sequence)
│   └── TacticalRetreat (Sequence)
├── PATROL_BEHAVIOR (Sequence)
│   ├── CheckAssignedZone
│   ├── NavigatePatrolRoute
│   └── InvestigateAnomalies
├── FORMATION_BEHAVIOR (Selector)
│   ├── MaintainFormation
│   ├── AdjustPosition
│   └── RegroupWithAllies
└── IDLE_BEHAVIOR (Sequence)
    ├── ScanForThreats
    ├── OptimizePosition
    └── RestoreResources
```

## Base Node Types

### 1. Core Node Interface
```typescript
abstract class BehavioralTreeNode {
  protected children: BehavioralTreeNode[] = [];
  protected parent: BehavioralTreeNode | null = null;
  protected nodeId: string;
  protected executionCount: number = 0;
  protected lastExecutionTime: number = 0;

  // Core execution method
  abstract execute(context: AIContext): NodeResult;

  // Node lifecycle
  virtual onEnter(context: AIContext): void {}
  virtual onExit(context: AIContext): void {}
  virtual onUpdate(context: AIContext): void {}

  // Tree structure management
  addChild(child: BehavioralTreeNode): void {
    this.children.push(child);
    child.parent = this;
  }

  removeChild(child: BehavioralTreeNode): void {
    const index = this.children.indexOf(child);
    if (index !== -1) {
      this.children.splice(index, 1);
      child.parent = null;
    }
  }

  // Performance tracking
  protected trackExecution(): void {
    this.executionCount++;
    this.lastExecutionTime = Date.now();
  }
}

enum NodeResult {
  SUCCESS,
  FAILURE,
  RUNNING
}

interface AIContext {
  bot: BotState;
  gameState: GameState;
  spatialAwareness: SpatialAwarenessSystem;
  portalManager: PortalGraphManager;
  navigator: PortalAwareNavigator;
  tacticalAI: TacticalAISystem;
  deltaTime: number;
  frameNumber: number;
}
```

### 2. Composite Node Types

#### Selector Node (OR Logic)
```typescript
class SelectorNode extends BehavioralTreeNode {
  private currentChildIndex: number = 0;

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    // Try each child until one succeeds
    for (let i = this.currentChildIndex; i < this.children.length; i++) {
      const result = this.children[i].execute(context);

      switch (result) {
        case NodeResult.SUCCESS:
          this.currentChildIndex = 0; // Reset for next execution
          return NodeResult.SUCCESS;

        case NodeResult.RUNNING:
          this.currentChildIndex = i; // Remember current child
          return NodeResult.RUNNING;

        case NodeResult.FAILURE:
          continue; // Try next child
      }
    }

    this.currentChildIndex = 0; // Reset for next execution
    return NodeResult.FAILURE; // All children failed
  }
}
```

#### Sequence Node (AND Logic)
```typescript
class SequenceNode extends BehavioralTreeNode {
  private currentChildIndex: number = 0;

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    // Execute children in order
    for (let i = this.currentChildIndex; i < this.children.length; i++) {
      const result = this.children[i].execute(context);

      switch (result) {
        case NodeResult.FAILURE:
          this.currentChildIndex = 0; // Reset sequence
          return NodeResult.FAILURE;

        case NodeResult.RUNNING:
          this.currentChildIndex = i; // Remember current position
          return NodeResult.RUNNING;

        case NodeResult.SUCCESS:
          continue; // Move to next child
      }
    }

    this.currentChildIndex = 0; // Reset for next execution
    return NodeResult.SUCCESS; // All children succeeded
  }
}
```

#### Parallel Node
```typescript
class ParallelNode extends BehavioralTreeNode {
  private successThreshold: number;
  private failureThreshold: number;
  private childStates: Map<BehavioralTreeNode, NodeResult> = new Map();

  constructor(successThreshold: number = 1, failureThreshold: number = 1) {
    super();
    this.successThreshold = successThreshold;
    this.failureThreshold = failureThreshold;
  }

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    let successCount = 0;
    let failureCount = 0;
    let runningCount = 0;

    // Execute all children in parallel
    for (const child of this.children) {
      const result = child.execute(context);
      this.childStates.set(child, result);

      switch (result) {
        case NodeResult.SUCCESS:
          successCount++;
          break;
        case NodeResult.FAILURE:
          failureCount++;
          break;
        case NodeResult.RUNNING:
          runningCount++;
          break;
      }
    }

    // Check thresholds
    if (successCount >= this.successThreshold) {
      this.childStates.clear();
      return NodeResult.SUCCESS;
    }

    if (failureCount >= this.failureThreshold) {
      this.childStates.clear();
      return NodeResult.FAILURE;
    }

    return NodeResult.RUNNING;
  }
}
```

## Specialized Behavioral Nodes

### 3. Portal-Aware Navigation Nodes

#### Portal Navigation Node
```typescript
class PortalNavigationNode extends BehavioralTreeNode {
  private targetZone: ZoneId;
  private navigationState: NavigationState = NavigationState.PLANNING;
  private currentPath: NavigationPath | null = null;

  constructor(targetZone: ZoneId) {
    super();
    this.targetZone = targetZone;
  }

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    switch (this.navigationState) {
      case NavigationState.PLANNING:
        return this.planPortalNavigation(context);

      case NavigationState.MOVING_TO_PORTAL:
        return this.moveToPortal(context);

      case NavigationState.TRANSITIONING:
        return this.handlePortalTransition(context);

      case NavigationState.COMPLETED:
        return NodeResult.SUCCESS;

      default:
        return NodeResult.FAILURE;
    }
  }

  private planPortalNavigation(context: AIContext): NodeResult {
    const bot = context.bot;

    // Already in target zone?
    if (bot.currentZone === this.targetZone) {
      this.navigationState = NavigationState.COMPLETED;
      return NodeResult.SUCCESS;
    }

    // Find portal path
    const portalPath = context.portalManager.findPortalPath(
      bot.currentZone,
      this.targetZone
    );

    if (!portalPath.success || portalPath.transitions.length === 0) {
      return NodeResult.FAILURE;
    }

    // Create navigation path to first portal
    const firstPortal = portalPath.transitions[0].portal;
    const pathRequest: PathfindingRequest = {
      start: bot.position,
      startZone: bot.currentZone,
      target: firstPortal.position,
      targetZone: bot.currentZone,
      urgency: PathUrgency.NORMAL,
      avoidancePreferences: this.getAvoidancePreferences(context),
      maxPortalHops: 0
    };

    const navigationResult = context.navigator.findPath(pathRequest);

    if (!navigationResult.success) {
      return NodeResult.FAILURE;
    }

    this.currentPath = navigationResult.path;
    this.navigationState = NavigationState.MOVING_TO_PORTAL;
    return NodeResult.RUNNING;
  }

  private moveToPortal(context: AIContext): NodeResult {
    if (!this.currentPath) {
      return NodeResult.FAILURE;
    }

    const bot = context.bot;
    const reachedPortal = context.navigator.followPath(this.currentPath, context.deltaTime);

    if (reachedPortal) {
      this.navigationState = NavigationState.TRANSITIONING;
      return NodeResult.RUNNING;
    }

    // Check if path is still valid
    if (!context.navigator.isPathValid(this.currentPath)) {
      this.navigationState = NavigationState.PLANNING;
      return NodeResult.RUNNING;
    }

    return NodeResult.RUNNING;
  }

  private handlePortalTransition(context: AIContext): NodeResult {
    // Portal transition logic handled by portal system
    // Update bot zone and continue to next portal or complete

    const bot = context.bot;

    if (bot.currentZone === this.targetZone) {
      this.navigationState = NavigationState.COMPLETED;
      return NodeResult.SUCCESS;
    }

    // More portals to navigate
    this.navigationState = NavigationState.PLANNING;
    return NodeResult.RUNNING;
  }
}
```

#### Portal Flanking Node
```typescript
class PortalFlankingNode extends BehavioralTreeNode {
  private targetPosition: Vector3;
  private flankingPlan: FlankingPlan | null = null;
  private executionState: FlankingState = FlankingState.ANALYZING;

  constructor(targetPosition: Vector3) {
    super();
    this.targetPosition = targetPosition;
  }

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    switch (this.executionState) {
      case FlankingState.ANALYZING:
        return this.analyzeFlankingOpportunities(context);

      case FlankingState.EXECUTING:
        return this.executeFlankingManeuver(context);

      case FlankingState.COMPLETED:
        return NodeResult.SUCCESS;

      default:
        return NodeResult.FAILURE;
    }
  }

  private analyzeFlankingOpportunities(context: AIContext): NodeResult {
    const spatialContext = context.spatialAwareness.updateSpatialAwareness(context.bot);

    // Find flanking opportunities through portals
    const opportunities = context.spatialAwareness.analyzeFlankingOpportunities(
      this.targetPosition,
      context.bot.currentZone
    );

    if (opportunities.length === 0) {
      return NodeResult.FAILURE;
    }

    // Select best flanking opportunity
    const bestOpportunity = opportunities[0];

    this.flankingPlan = {
      approach: bestOpportunity,
      estimatedTime: bestOpportunity.estimatedTime,
      successProbability: bestOpportunity.successProbability
    };

    this.executionState = FlankingState.EXECUTING;
    return NodeResult.RUNNING;
  }

  private executeFlankingManeuver(context: AIContext): NodeResult {
    if (!this.flankingPlan) {
      return NodeResult.FAILURE;
    }

    // Navigate to flanking position through portal
    const portalNavNode = new PortalNavigationNode(this.flankingPlan.approach.approachZone);
    const navResult = portalNavNode.execute(context);

    if (navResult === NodeResult.SUCCESS) {
      this.executionState = FlankingState.COMPLETED;
      return NodeResult.SUCCESS;
    }

    if (navResult === NodeResult.FAILURE) {
      return NodeResult.FAILURE;
    }

    return NodeResult.RUNNING;
  }
}
```

### 4. Combat Behavior Nodes

#### Target Acquisition Node
```typescript
class TargetAcquisitionNode extends BehavioralTreeNode {
  private lastScanTime: number = 0;
  private scanInterval: number = 500; // 500ms between scans

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    const currentTime = Date.now();

    // Throttle scanning for performance
    if (currentTime - this.lastScanTime < this.scanInterval) {
      return context.bot.currentTarget ? NodeResult.SUCCESS : NodeResult.FAILURE;
    }

    this.lastScanTime = currentTime;

    // Scan for targets
    const targets = this.scanForTargets(context);

    if (targets.length === 0) {
      context.bot.currentTarget = null;
      return NodeResult.FAILURE;
    }

    // Select best target based on multiple criteria
    const bestTarget = this.selectOptimalTarget(targets, context);
    context.bot.currentTarget = bestTarget;

    return NodeResult.SUCCESS;
  }

  private scanForTargets(context: AIContext): Target[] {
    const bot = context.bot;
    const spatialContext = context.spatialAwareness.updateSpatialAwareness(bot);

    const targets: Target[] = [];

    // Check for player in current zone
    if (spatialContext.playerLastSeen &&
        spatialContext.playerLastSeen.zone === bot.currentZone) {
      targets.push({
        type: TargetType.PLAYER,
        position: spatialContext.playerLastSeen.position,
        zone: spatialContext.playerLastSeen.zone,
        lastSeenTime: spatialContext.playerLastSeen.timestamp,
        threat: ThreatLevel.HIGH
      });
    }

    // Check for player through portals (extended vision)
    const nearbyPortals = context.portalManager.getNearbyPortals(
      bot.position,
      bot.currentZone,
      100
    );

    for (const portal of nearbyPortals) {
      if (portal.isActive) {
        const portalTargets = this.scanThroughPortal(portal, context);
        targets.push(...portalTargets);
      }
    }

    return targets;
  }

  private selectOptimalTarget(targets: Target[], context: AIContext): Target {
    return targets.sort((a, b) => {
      // Priority factors:
      // 1. Threat level (higher threat = higher priority)
      // 2. Distance (closer = higher priority)
      // 3. Recent sighting (more recent = higher priority)

      const threatScore = (b.threat - a.threat) * 100;
      const distanceScore = (
        Vector3.distance(context.bot.position, a.position) -
        Vector3.distance(context.bot.position, b.position)
      );
      const timeScore = (b.lastSeenTime - a.lastSeenTime) / 1000;

      return threatScore + distanceScore + timeScore;
    })[0];
  }
}
```

#### Combat Engagement Node
```typescript
class CombatEngagementNode extends BehavioralTreeNode {
  private engagementRange: number = 75;
  private optimalRange: number = 50;

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    const bot = context.bot;
    const target = bot.currentTarget;

    if (!target) {
      return NodeResult.FAILURE;
    }

    const distance = Vector3.distance(bot.position, target.position);

    // Too far to engage
    if (distance > this.engagementRange) {
      return NodeResult.FAILURE;
    }

    // Check line of sight
    if (!this.hasLineOfSight(bot.position, target.position, context)) {
      return this.attemptRepositioning(context);
    }

    // Execute combat behavior
    return this.executeCombat(target, distance, context);
  }

  private executeCombat(target: Target, distance: number, context: AIContext): NodeResult {
    const bot = context.bot;

    // Adjust position for optimal range
    if (distance > this.optimalRange) {
      this.moveTowardsTarget(target, context);
    } else if (distance < this.optimalRange * 0.7) {
      this.moveAwayFromTarget(target, context);
    }

    // Aim and fire
    const aimResult = this.aimAtTarget(target, context);
    if (aimResult.canFire) {
      this.fireAtTarget(target, context);
    }

    return NodeResult.RUNNING;
  }

  private attemptRepositioning(context: AIContext): NodeResult {
    // Use tactical movement to find better firing position
    const tacticalNode = new TacticalMovementNode(
      TacticalObjective.GAIN_LINE_OF_SIGHT
    );

    return tacticalNode.execute(context);
  }
}
```

### 5. Conditional and Utility Nodes

#### Condition Node
```typescript
class ConditionNode extends BehavioralTreeNode {
  private condition: (context: AIContext) => boolean;

  constructor(condition: (context: AIContext) => boolean) {
    super();
    this.condition = condition;
  }

  execute(context: AIContext): NodeResult {
    this.trackExecution();
    return this.condition(context) ? NodeResult.SUCCESS : NodeResult.FAILURE;
  }
}

// Predefined condition factories
class BehavioralConditions {
  static hasTarget(): ConditionNode {
    return new ConditionNode(context => context.bot.currentTarget !== null);
  }

  static healthBelow(threshold: number): ConditionNode {
    return new ConditionNode(context =>
      context.bot.health / context.bot.maxHealth < threshold
    );
  }

  static inZone(zoneId: ZoneId): ConditionNode {
    return new ConditionNode(context => context.bot.currentZone === zoneId);
  }

  static enemyInRange(range: number): ConditionNode {
    return new ConditionNode(context => {
      const target = context.bot.currentTarget;
      if (!target) return false;

      const distance = Vector3.distance(context.bot.position, target.position);
      return distance <= range;
    });
  }

  static portalAvailable(targetZone: ZoneId): ConditionNode {
    return new ConditionNode(context => {
      const portalPath = context.portalManager.findPortalPath(
        context.bot.currentZone,
        targetZone
      );
      return portalPath.success;
    });
  }
}
```

#### Cooldown Node
```typescript
class CooldownNode extends BehavioralTreeNode {
  private cooldownTime: number;
  private lastExecutionTime: number = 0;

  constructor(child: BehavioralTreeNode, cooldownMs: number) {
    super();
    this.addChild(child);
    this.cooldownTime = cooldownMs;
  }

  execute(context: AIContext): NodeResult {
    this.trackExecution();

    const currentTime = Date.now();

    if (currentTime - this.lastExecutionTime < this.cooldownTime) {
      return NodeResult.FAILURE;
    }

    const result = this.children[0].execute(context);

    if (result !== NodeResult.RUNNING) {
      this.lastExecutionTime = currentTime;
    }

    return result;
  }
}
```

## Tree Builder and Factory System

### Behavioral Tree Builder
```typescript
class BehavioralTreeBuilder {
  private root: BehavioralTreeNode | null = null;
  private currentNode: BehavioralTreeNode | null = null;
  private nodeStack: BehavioralTreeNode[] = [];

  // Composite node builders
  selector(): BehavioralTreeBuilder {
    const selector = new SelectorNode();
    this.addNode(selector);
    return this;
  }

  sequence(): BehavioralTreeBuilder {
    const sequence = new SequenceNode();
    this.addNode(sequence);
    return this;
  }

  parallel(successThreshold: number = 1, failureThreshold: number = 1): BehavioralTreeBuilder {
    const parallel = new ParallelNode(successThreshold, failureThreshold);
    this.addNode(parallel);
    return this;
  }

  // Leaf node builders
  condition(condition: (context: AIContext) => boolean): BehavioralTreeBuilder {
    const conditionNode = new ConditionNode(condition);
    this.addLeaf(conditionNode);
    return this;
  }

  navigateToZone(zoneId: ZoneId): BehavioralTreeBuilder {
    const navNode = new PortalNavigationNode(zoneId);
    this.addLeaf(navNode);
    return this;
  }

  acquireTarget(): BehavioralTreeBuilder {
    const targetNode = new TargetAcquisitionNode();
    this.addLeaf(targetNode);
    return this;
  }

  engageCombat(): BehavioralTreeBuilder {
    const combatNode = new CombatEngagementNode();
    this.addLeaf(combatNode);
    return this;
  }

  flankTarget(targetPosition: Vector3): BehavioralTreeBuilder {
    const flankNode = new PortalFlankingNode(targetPosition);
    this.addLeaf(flankNode);
    return this;
  }

  // Tree structure management
  end(): BehavioralTreeBuilder {
    if (this.nodeStack.length > 0) {
      this.currentNode = this.nodeStack.pop() || null;
    }
    return this;
  }

  build(): BehavioralTreeNode {
    if (!this.root) {
      throw new Error("No root node defined");
    }
    return this.root;
  }

  private addNode(node: BehavioralTreeNode): void {
    if (!this.root) {
      this.root = node;
      this.currentNode = node;
    } else if (this.currentNode) {
      this.currentNode.addChild(node);
      this.nodeStack.push(this.currentNode);
      this.currentNode = node;
    }
  }

  private addLeaf(node: BehavioralTreeNode): void {
    if (this.currentNode) {
      this.currentNode.addChild(node);
    }
  }
}
```

### Behavioral Tree Factory
```typescript
class BehavioralTreeFactory {
  static createAssaultBotTree(): BehavioralTreeNode {
    return new BehavioralTreeBuilder()
      .selector()
        .sequence() // Emergency Response
          .condition(BehavioralConditions.healthBelow(0.2))
          .navigateToZone("SAFE_ZONE")
        .end()
        .selector() // Combat Behavior
          .sequence() // Direct Engagement
            .acquireTarget()
            .condition(BehavioralConditions.hasTarget())
            .engageCombat()
          .end()
          .sequence() // Flanking Maneuver
            .condition(BehavioralConditions.hasTarget())
            .flankTarget(Vector3.zero) // Will be updated dynamically
          .end()
        .end()
        .sequence() // Patrol Behavior
          .navigateToZone("PATROL_ZONE")
          .condition(context => this.patrolComplete(context))
        .end()
      .end()
      .build();
  }

  static createSupportBotTree(): BehavioralTreeNode {
    return new BehavioralTreeBuilder()
      .selector()
        .sequence() // Heal Allies
          .condition(context => this.hasWoundedAlly(context))
          .navigateToZone("ALLY_ZONE")
          // Add healing behavior
        .end()
        .sequence() // Provide Cover
          .condition(BehavioralConditions.hasTarget())
          .condition(context => this.allyInDanger(context))
          .engageCombat()
        .end()
        .sequence() // Maintain Formation
          // Add formation maintenance behavior
        .end()
      .end()
      .build();
  }

  static createScoutBotTree(): BehavioralTreeNode {
    return new BehavioralTreeBuilder()
      .selector()
        .sequence() // Reconnaissance
          .navigateToZone("SCOUT_ZONE")
          .condition(context => this.enemyDetected(context))
          // Add reporting behavior
        .end()
        .sequence() // Evasion
          .condition(BehavioralConditions.enemyInRange(100))
          .condition(BehavioralConditions.healthBelow(0.8))
          .navigateToZone("SAFE_ZONE")
        .end()
      .end()
      .build();
  }
}
```

This comprehensive Behavioral Tree Components Architecture provides a flexible, modular foundation for AI decision-making that integrates seamlessly with portal-aware navigation and tactical systems while maintaining optimal performance for mobile platforms.