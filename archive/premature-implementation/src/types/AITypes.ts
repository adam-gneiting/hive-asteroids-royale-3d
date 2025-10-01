import { Vector3 } from 'three';

// Core Types
export type ZoneId = string;
export type BotId = string;
export type PlayerId = string;

// Enums
export enum BotRole {
  ASSAULT = 'assault',
  SUPPORT = 'support',
  SCOUT = 'scout',
  DEFENDER = 'defender'
}

export enum ThreatLevel {
  NONE = 0,
  LOW = 1,
  MEDIUM = 2,
  HIGH = 3,
  CRITICAL = 4
}

export enum AlertLevel {
  RELAXED = 'relaxed',
  ALERT = 'alert',
  COMBAT = 'combat',
  PANIC = 'panic'
}

export enum CombatState {
  IDLE = 'idle',
  PATROLLING = 'patrolling',
  INVESTIGATING = 'investigating',
  ENGAGING = 'engaging',
  RETREATING = 'retreating',
  FLANKING = 'flanking'
}

export enum DifficultyLevel {
  EASY = 'easy',
  NORMAL = 'normal',
  HARD = 'hard',
  EXPERT = 'expert'
}

export enum LODLevel {
  HIGH = 0,
  MEDIUM = 1,
  LOW = 2,
  CULLED = 3
}

export enum UpdatePriority {
  CRITICAL = 0,
  HIGH = 1,
  MEDIUM = 2,
  LOW = 3,
  BACKGROUND = 4
}

export enum FormationRole {
  LEADER = 'leader',
  FLANKER_LEFT = 'flanker_left',
  FLANKER_RIGHT = 'flanker_right',
  SUPPORT = 'support',
  REAR_GUARD = 'rear_guard'
}

// Portal System
export interface Portal {
  id: string;
  sourceZone: ZoneId;
  targetZone: ZoneId;
  position: Vector3;
  isActive: boolean;
  cooldownTime: number;
  threatLevel: ThreatLevel;
  usageHistory?: PortalUsageHistory;
}

export interface PortalUsageHistory {
  playerTransitions: number;
  botTransitions: number;
  combatEvents: number;
  lastActivity: number;
  averageTransitTime: number;
}

export interface PortalSafety {
  threatLevel: ThreatLevel;
  recommendedDelay: number;
  alternativePortals: string[];
  riskFactors: string[];
}

// Bot State
export interface BotState {
  // Identity & Role
  id: BotId;
  role: BotRole;
  difficulty?: DifficultyLevel;

  // Physical State
  position: Vector3;
  velocity: Vector3;
  health: number;
  energy: number;

  // Mental State
  currentGoal?: Goal;
  alertLevel: AlertLevel;
  morale?: number;

  // Spatial Awareness
  currentZone: ZoneId;
  knownPortals: Portal[];
  threatMap: Map<string, number>;
  allyPositions: Vector3[];

  // Tactical State
  formation?: FormationRole;
  combatState?: CombatState;
  lastKnownPlayerPosition: Vector3;

  // Performance State
  updatePriority?: UpdatePriority;
  lodLevel?: LODLevel;
  lastUpdateTime?: number;
}

export interface PlayerState {
  id: PlayerId;
  position: Vector3;
  velocity: Vector3;
  currentZone: ZoneId;
  health: number;
  isInCombat: boolean;
  lastPortalUsed?: string;
  movementHistory: Vector3[];
}

// Navigation
export interface NavigationNode {
  position: Vector3;
  connections: string[];
  cost: number;
  zoneId: ZoneId;
  nodeType: 'ground' | 'portal' | 'cover' | 'vantage';
}

export interface PathfindingResult {
  path: Vector3[];
  totalCost: number;
  usesPortals: boolean;
  portalSequence: Portal[];
  estimatedTime: number;
  riskLevel: ThreatLevel;
}

export interface MovementPrediction {
  predictedPosition: Vector3;
  confidence: number;
  likelyPortalTargets: Portal[];
  timeToReach: number;
}

// Goals and Objectives
export interface Goal {
  id: string;
  type: GoalType;
  priority: number;
  targetPosition?: Vector3;
  targetZone?: ZoneId;
  targetEntity?: string;
  parameters: Record<string, any>;
  deadline?: number;
}

export enum GoalType {
  PATROL = 'patrol',
  HUNT_PLAYER = 'hunt_player',
  DEFEND_ZONE = 'defend_zone',
  SUPPORT_ALLY = 'support_ally',
  INVESTIGATE = 'investigate',
  RETREAT = 'retreat',
  AMBUSH = 'ambush',
  FLANK = 'flank'
}

// Tactical
export interface FlankingPosition {
  position: Vector3;
  effectiveness: number;
  portalRequired: boolean;
  portal?: Portal;
  riskLevel: ThreatLevel;
  estimatedTime: number;
}

export interface FormationCoherence {
  cohesionScore: number; // 0-1
  averageDistance: number;
  recommendedAdjustments: FormationAdjustment[];
  portalCoordination: PortalCoordination[];
}

export interface FormationAdjustment {
  botId: BotId;
  currentPosition: Vector3;
  recommendedPosition: Vector3;
  reason: string;
  priority: number;
}

export interface PortalCoordination {
  portalId: string;
  coordinatedBots: BotId[];
  timing: number;
  purpose: 'flanking' | 'retreat' | 'advance' | 'regroup';
}

export interface ZoneConnectivity {
  directConnections: ZoneId[];
  reachableZones: ZoneId[];
  pathLengths: Map<ZoneId, number>;
  bottleneckPortals: string[];
}

export interface ThreatInfo {
  position: Vector3;
  strength: number;
  type: 'player' | 'environmental' | 'trap';
  lastSeen: number;
  movementVector?: Vector3;
}

export interface AmbushOpportunity {
  portalId: string;
  ambushPosition: Vector3;
  effectiveness: number;
  requiredBots: number;
  setupTime: number;
  escapeRoutes: Vector3[];
}

// Behavioral Tree
export enum NodeResult {
  SUCCESS = 'success',
  FAILURE = 'failure',
  RUNNING = 'running'
}

export interface BehavioralTreeNode {
  id: string;
  type: 'action' | 'condition' | 'composite';
  execute(context: AIContext): NodeResult;
  children?: BehavioralTreeNode[];
}

export interface AIContext {
  botState: BotState;
  playerState: PlayerState;
  portalManager: any; // Will be defined in implementation
  navigator: any; // Will be defined in implementation
  spatialEngine: any; // Will be defined in implementation
  gameState: any; // Will be defined in implementation
  deltaTime: number;
}

// Performance
export interface PerformanceProfile {
  targetFPS: number;
  aiUpdateBudgetMs: number;
  maxUpdatesPerFrame: number;
  memoryBudgetMB: number;
  lodTransitionThreshold: number;
}

export interface AIUpdateGroup {
  bots: BotId[];
  updateFrequency: number;
  lastUpdate: number;
  priorityWeight: number;
}

export interface PerformanceMetrics {
  frameTime: number;
  aiUpdateTime: number;
  updatesPerFrame: number;
  memoryUsage: number;
  cacheHitRate: number;
}

// Transition Costs
export interface PortalTransitionCost {
  distance: number;
  safety: number;
  tactical: number;
  total: number;
  factors: string[];
}

// Difficulty Modifiers
export interface DifficultyModifiers {
  aimAccuracy: number;
  reactionTime: number;
  pathfindingOptimality: number;
  portalUsageFrequency: number;
  flankingProbability: number;
  coordinationLevel: number;
  healthMultiplier: number;
  damageMultiplier: number;
}

// Cache Keys
export type CacheKey = string;

export interface CachedResult<T> {
  data: T;
  timestamp: number;
  ttl: number;
}

// Spatial Indexing
export interface SpatialBounds {
  min: Vector3;
  max: Vector3;
}

export interface SpatialQuery {
  center: Vector3;
  radius: number;
  filter?: (item: any) => boolean;
}

// Memory Pool
export interface AIMemoryStats {
  pathfindingCacheSize: number;
  portalCacheSize: number;
  threatCacheSize: number;
  totalMemoryUsage: number;
  cacheHitRates: Record<string, number>;
}