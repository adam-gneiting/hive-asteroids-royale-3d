# Leaderboard System Architecture
## Asteroids Royale 3D - Backend Design

---

## Table of Contents
1. [System Overview](#system-overview)
2. [Overall Leaderboard Architecture](#overall-leaderboard-architecture)
3. [Ranking System Design](#ranking-system-design)
4. [Queue Systems](#queue-systems)
5. [Database Schema](#database-schema)
6. [Ranking Calculation](#ranking-calculation)
7. [Leaderboard Updates](#leaderboard-updates)
8. [Data Persistence](#data-persistence)
9. [API Design](#api-design)
10. [Performance Optimization](#performance-optimization)
11. [Security Considerations](#security-considerations)

---

## System Overview

The leaderboard system provides competitive ranking across multiple dimensions: global rankings, regional leaderboards, friend comparisons, and seasonal resets. It supports both ranked competitive play and casual matches with separate tracking.

### Key Features
- **ELO-based MMR System** for skill-based matchmaking
- **Ranked & Casual Queues** with separate tracking
- **Tiered Ranking System** (Bronze → Grandmaster)
- **Season-based Rankings** with periodic resets
- **Real-time Updates** with efficient caching
- **Historical Tracking** for player progression

---

## Overall Leaderboard Architecture

```mermaid
graph TB
    subgraph "Client Layer"
        CLIENT[Game Client]
        UI[Leaderboard UI]
    end

    subgraph "API Gateway Layer"
        GATEWAY[API Gateway / Load Balancer]
        RATE_LIMIT[Rate Limiter]
        AUTH[Authentication Middleware]
    end

    subgraph "Application Layer"
        RANK_SVC[Ranking Service]
        MATCH_SVC[Match Service]
        STATS_SVC[Statistics Service]
        LEADERBOARD_SVC[Leaderboard Service]
        SEASON_SVC[Season Management]
    end

    subgraph "Cache Layer"
        REDIS_LEADERBOARD[Redis - Sorted Sets]
        REDIS_CACHE[Redis - Player Cache]
        REDIS_SESSION[Redis - Session Data]
    end

    subgraph "Data Layer"
        POSTGRES[(PostgreSQL)]
        TIMESERIES[(TimescaleDB)]
        ANALYTICS[(Analytics DB)]
    end

    subgraph "Background Jobs"
        RECALC[Ranking Recalculation]
        SEASON_RESET[Season Reset Job]
        STATS_AGG[Statistics Aggregation]
        DECAY[Rank Decay System]
    end

    CLIENT --> GATEWAY
    UI --> GATEWAY
    GATEWAY --> RATE_LIMIT
    RATE_LIMIT --> AUTH

    AUTH --> RANK_SVC
    AUTH --> MATCH_SVC
    AUTH --> STATS_SVC
    AUTH --> LEADERBOARD_SVC

    RANK_SVC --> REDIS_LEADERBOARD
    RANK_SVC --> POSTGRES

    MATCH_SVC --> POSTGRES
    MATCH_SVC --> REDIS_CACHE

    STATS_SVC --> TIMESERIES
    STATS_SVC --> REDIS_CACHE

    LEADERBOARD_SVC --> REDIS_LEADERBOARD
    LEADERBOARD_SVC --> POSTGRES

    SEASON_SVC --> POSTGRES
    SEASON_SVC --> REDIS_LEADERBOARD

    RECALC -.-> RANK_SVC
    SEASON_RESET -.-> SEASON_SVC
    STATS_AGG -.-> STATS_SVC
    DECAY -.-> RANK_SVC
```

### Architecture Layers

#### 1. Client Layer
- Game client sends match results
- Leaderboard UI requests current standings
- Real-time rank updates via WebSocket

#### 2. API Gateway Layer
- Rate limiting (100 req/min per user)
- JWT-based authentication
- Request routing and load balancing

#### 3. Application Layer
- **Ranking Service**: MMR calculations, rank updates
- **Match Service**: Match history, queue management
- **Statistics Service**: Player stats aggregation
- **Leaderboard Service**: Leaderboard queries, pagination
- **Season Management**: Season resets, tier promotions

#### 4. Cache Layer (Redis)
- **Sorted Sets**: Real-time leaderboard rankings
- **Player Cache**: Frequently accessed player data (5-minute TTL)
- **Session Data**: Active match sessions

#### 5. Data Layer
- **PostgreSQL**: Player profiles, match history, rankings
- **TimescaleDB**: Time-series stats for analytics
- **Analytics DB**: Historical data for reporting

---

## Ranking System Design

### MMR (Matchmaking Rating) System

The system uses a modified ELO rating algorithm optimized for battle royale (multi-player elimination):

```mermaid
graph LR
    subgraph "Match Completion"
        MATCH[Match Ends]
        PLACEMENT[Final Placement]
        KILLS[Total Kills]
        SURVIVAL[Survival Time]
        DAMAGE[Damage Dealt]
    end

    subgraph "MMR Calculation"
        BASE_MMR[Base MMR Change]
        PLACEMENT_BONUS[Placement Multiplier]
        KILL_BONUS[Kill Points]
        PERFORMANCE[Performance Factor]
        FINAL_MMR[Final MMR Delta]
    end

    subgraph "Rank Update"
        CURRENT_RANK[Current Rank]
        NEW_RANK[Calculate New Rank]
        TIER_CHECK[Check Tier Boundaries]
        PROMOTION[Promotion/Demotion]
    end

    MATCH --> PLACEMENT
    MATCH --> KILLS
    MATCH --> SURVIVAL
    MATCH --> DAMAGE

    PLACEMENT --> PLACEMENT_BONUS
    KILLS --> KILL_BONUS
    SURVIVAL --> PERFORMANCE
    DAMAGE --> PERFORMANCE

    PLACEMENT_BONUS --> FINAL_MMR
    KILL_BONUS --> FINAL_MMR
    PERFORMANCE --> FINAL_MMR
    BASE_MMR --> FINAL_MMR

    FINAL_MMR --> CURRENT_RANK
    CURRENT_RANK --> NEW_RANK
    NEW_RANK --> TIER_CHECK
    TIER_CHECK --> PROMOTION
```

### Rank Tiers

```yaml
rank_tiers:
  Bronze:
    tier: 1
    divisions: [IV, III, II, I]
    mmr_range: [0, 1199]
    color: "#CD7F32"
    icon: "bronze_badge"

  Silver:
    tier: 2
    divisions: [IV, III, II, I]
    mmr_range: [1200, 1599]
    color: "#C0C0C0"
    icon: "silver_badge"

  Gold:
    tier: 3
    divisions: [IV, III, II, I]
    mmr_range: [1600, 1999]
    color: "#FFD700"
    icon: "gold_badge"

  Platinum:
    tier: 4
    divisions: [IV, III, II, I]
    mmr_range: [2000, 2399]
    color: "#E5E4E2"
    icon: "platinum_badge"

  Diamond:
    tier: 5
    divisions: [IV, III, II, I]
    mmr_range: [2400, 2799]
    color: "#B9F2FF"
    icon: "diamond_badge"

  Master:
    tier: 6
    divisions: []
    mmr_range: [2800, 3199]
    color: "#9966CC"
    icon: "master_badge"
    top_percentage: 1.0

  Grandmaster:
    tier: 7
    divisions: []
    mmr_range: [3200, 9999]
    color: "#FF0000"
    icon: "grandmaster_badge"
    top_percentage: 0.1
    max_players: 500
```

### MMR Calculation Formula

```typescript
interface MatchPerformance {
  placement: number;        // Final placement (1 = winner)
  totalPlayers: number;     // Total players in match
  kills: number;            // Eliminations
  assists: number;          // Assist eliminations
  damageDealt: number;      // Total damage
  survivalTime: number;     // Time alive (seconds)
  currentMMR: number;       // Player's current MMR
  averageMatchMMR: number;  // Average MMR of match
}

function calculateMMRChange(perf: MatchPerformance): number {
  // Base MMR change based on placement
  const placementScore = calculatePlacementScore(
    perf.placement,
    perf.totalPlayers
  );

  // Kill points (diminishing returns after 5 kills)
  const killPoints = Math.min(perf.kills * 20, 100) +
                     Math.min(Math.floor(perf.kills / 5) * 10, 50);

  // Assist points (50% of kill value)
  const assistPoints = perf.assists * 10;

  // Performance multiplier based on opponent strength
  const opponentFactor = 1 + (
    (perf.averageMatchMMR - perf.currentMMR) / 1000
  );

  // Survival time bonus (up to 10 points)
  const survivalBonus = Math.min(perf.survivalTime / 60, 10);

  // Final MMR change
  const baseDelta = placementScore + killPoints + assistPoints + survivalBonus;
  const finalDelta = Math.floor(baseDelta * opponentFactor);

  return Math.max(-50, Math.min(finalDelta, 100)); // Cap at ±50-100
}

function calculatePlacementScore(placement: number, total: number): number {
  // Winner gets 100 points base
  if (placement === 1) return 100;

  // Top 10% gets 50-100 points
  if (placement <= total * 0.1) {
    return 50 + (50 * (1 - (placement / (total * 0.1))));
  }

  // Top 25% gets 25-50 points
  if (placement <= total * 0.25) {
    return 25 + (25 * (1 - (placement / (total * 0.25))));
  }

  // Top 50% gets 0-25 points
  if (placement <= total * 0.5) {
    return 25 * (1 - (placement / (total * 0.5)));
  }

  // Bottom 50% loses points
  return -25 * ((placement - (total * 0.5)) / (total * 0.5));
}
```

---

## Queue Systems

### Ranked Queue System

```yaml
ranked_queue:
  name: "Competitive Ranked"

  affects_rank: true
  affects_mmr: true

  matchmaking:
    mmr_tolerance: 200        # Initial ±200 MMR
    expansion_rate: 50        # Expand by 50 every 10 seconds
    max_tolerance: 500        # Max ±500 MMR difference
    max_wait_time: 120        # 2 minutes max wait

  requirements:
    min_level: 10             # Must be level 10+
    placement_matches: 10     # 10 placement matches first

  rewards:
    rank_up_bonus: true
    season_rewards: true
    exclusive_cosmetics: true

  penalties:
    abandonment: -50          # -50 MMR for leaving
    afk: -30                  # -30 MMR for AFK
    disconnect: -20           # -20 MMR for disconnect

  protection:
    demotion_buffer: 3        # 3 losses at 0 LP before demotion
    placement_protection: 10  # No demotion in first 10 games
```

### Casual Queue System

```yaml
casual_queue:
  name: "Casual Play"

  affects_rank: false         # Does NOT affect competitive rank
  affects_mmr: false          # Does NOT affect competitive MMR

  matchmaking:
    uses_hidden_mmr: true     # Separate casual MMR for fair matches
    mmr_tolerance: 300        # Wider tolerance
    expansion_rate: 100       # Faster expansion
    max_tolerance: 800        # Larger range
    max_wait_time: 60         # Faster matches (1 minute)

  requirements:
    min_level: 1              # No level requirement
    placement_matches: 0      # No placements needed

  rewards:
    experience: true          # Earn XP
    currency: true            # Earn in-game currency
    daily_missions: true      # Progress daily missions

  features:
    no_penalties: true        # No penalties for leaving
    relaxed_rules: true       # More forgiving gameplay
    practice_mode: true       # Test new strategies
```

### Queue Selection Flow

```mermaid
stateDiagram-v2
    [*] --> MainMenu

    MainMenu --> QueueSelection

    QueueSelection --> RankedCheck: Select Ranked
    QueueSelection --> CasualQueue: Select Casual

    RankedCheck --> LevelCheck: Passed
    RankedCheck --> InsufficientLevel: Failed

    LevelCheck --> PlacementCheck: Level >= 10
    LevelCheck --> InsufficientLevel: Level < 10

    PlacementCheck --> RankedQueue: Placements Done
    PlacementCheck --> PlacementMatches: Needs Placements

    PlacementMatches --> Matchmaking
    RankedQueue --> Matchmaking
    CasualQueue --> Matchmaking

    InsufficientLevel --> MainMenu

    Matchmaking --> InGame: Match Found
    InGame --> PostMatch

    PostMatch --> RankUpdate: Ranked Match
    PostMatch --> CasualStats: Casual Match

    RankUpdate --> [*]
    CasualStats --> [*]
```

---

## Database Schema

### PostgreSQL Schema

```sql
-- ============================================================================
-- PLAYERS TABLE
-- ============================================================================
CREATE TABLE players (
    player_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    username VARCHAR(50) UNIQUE NOT NULL,
    email VARCHAR(255) UNIQUE NOT NULL,
    level INTEGER DEFAULT 1,
    total_experience BIGINT DEFAULT 0,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    last_login TIMESTAMP,
    account_status VARCHAR(20) DEFAULT 'active',
    region VARCHAR(10) DEFAULT 'NA',

    -- Indexes
    INDEX idx_username (username),
    INDEX idx_email (email),
    INDEX idx_region (region),
    INDEX idx_created_at (created_at)
);

-- ============================================================================
-- SEASONS TABLE
-- ============================================================================
CREATE TABLE seasons (
    season_id INTEGER PRIMARY KEY,
    season_name VARCHAR(100) NOT NULL,
    start_date TIMESTAMP NOT NULL,
    end_date TIMESTAMP NOT NULL,
    status VARCHAR(20) DEFAULT 'upcoming',

    -- Season rewards configuration
    rewards_config JSONB,

    -- Constraints
    CHECK (end_date > start_date),
    CHECK (status IN ('upcoming', 'active', 'ended'))
);

-- ============================================================================
-- PLAYER RANKINGS TABLE
-- ============================================================================
CREATE TABLE player_rankings (
    ranking_id BIGSERIAL PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    season_id INTEGER NOT NULL REFERENCES seasons(season_id),

    -- Ranked Queue Stats
    ranked_mmr INTEGER DEFAULT 1000,
    ranked_tier VARCHAR(20) DEFAULT 'Bronze',
    ranked_division VARCHAR(5) DEFAULT 'IV',
    ranked_league_points INTEGER DEFAULT 0,
    ranked_wins INTEGER DEFAULT 0,
    ranked_losses INTEGER DEFAULT 0,
    ranked_games_played INTEGER DEFAULT 0,

    -- Casual Queue Stats (hidden MMR only)
    casual_mmr INTEGER DEFAULT 1000,
    casual_games_played INTEGER DEFAULT 0,

    -- Peak performance
    peak_mmr INTEGER DEFAULT 1000,
    peak_tier VARCHAR(20) DEFAULT 'Bronze',
    peak_division VARCHAR(5) DEFAULT 'IV',

    -- Leaderboard positions
    global_rank INTEGER,
    regional_rank INTEGER,

    -- Metadata
    placement_matches_remaining INTEGER DEFAULT 10,
    last_match_date TIMESTAMP,
    rank_updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    -- Unique constraint per player per season
    UNIQUE(player_id, season_id),

    -- Indexes
    INDEX idx_player_season (player_id, season_id),
    INDEX idx_season_mmr (season_id, ranked_mmr DESC),
    INDEX idx_global_rank (season_id, global_rank),
    INDEX idx_regional_rank (season_id, region, regional_rank)
);

-- ============================================================================
-- MATCHES TABLE
-- ============================================================================
CREATE TABLE matches (
    match_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    season_id INTEGER NOT NULL REFERENCES seasons(season_id),
    queue_type VARCHAR(20) NOT NULL, -- 'ranked' or 'casual'

    -- Match metadata
    server_region VARCHAR(10) NOT NULL,
    total_players INTEGER NOT NULL,
    average_mmr INTEGER,

    -- Timestamps
    started_at TIMESTAMP NOT NULL,
    ended_at TIMESTAMP,
    duration_seconds INTEGER,

    -- Match settings
    game_mode VARCHAR(50) DEFAULT 'standard',
    map_id VARCHAR(50),

    -- Status
    status VARCHAR(20) DEFAULT 'in_progress',

    -- Constraints
    CHECK (queue_type IN ('ranked', 'casual')),
    CHECK (status IN ('in_progress', 'completed', 'aborted')),

    -- Indexes
    INDEX idx_season_queue (season_id, queue_type),
    INDEX idx_started_at (started_at DESC),
    INDEX idx_status (status)
);

-- ============================================================================
-- MATCH PARTICIPANTS TABLE
-- ============================================================================
CREATE TABLE match_participants (
    participant_id BIGSERIAL PRIMARY KEY,
    match_id UUID NOT NULL REFERENCES matches(match_id) ON DELETE CASCADE,
    player_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,

    -- Pre-match stats
    mmr_before INTEGER NOT NULL,
    rank_before VARCHAR(20),

    -- Performance
    final_placement INTEGER NOT NULL,
    kills INTEGER DEFAULT 0,
    assists INTEGER DEFAULT 0,
    damage_dealt INTEGER DEFAULT 0,
    damage_taken INTEGER DEFAULT 0,
    survival_time_seconds INTEGER DEFAULT 0,

    -- Rewards
    mmr_change INTEGER DEFAULT 0,
    lp_change INTEGER DEFAULT 0,      -- League Points (ranked only)
    experience_earned INTEGER DEFAULT 0,
    currency_earned INTEGER DEFAULT 0,

    -- Post-match stats
    mmr_after INTEGER,
    rank_after VARCHAR(20),

    -- Penalties
    abandoned BOOLEAN DEFAULT FALSE,
    afk BOOLEAN DEFAULT FALSE,

    -- Unique constraint
    UNIQUE(match_id, player_id),

    -- Indexes
    INDEX idx_match_player (match_id, player_id),
    INDEX idx_player_matches (player_id, match_id),
    INDEX idx_placement (match_id, final_placement)
);

-- ============================================================================
-- PLAYER STATISTICS TABLE (Aggregated)
-- ============================================================================
CREATE TABLE player_statistics (
    stat_id BIGSERIAL PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    season_id INTEGER NOT NULL REFERENCES seasons(season_id),
    queue_type VARCHAR(20) NOT NULL,

    -- Match statistics
    total_matches INTEGER DEFAULT 0,
    wins INTEGER DEFAULT 0,
    top_3_finishes INTEGER DEFAULT 0,
    top_10_finishes INTEGER DEFAULT 0,

    -- Combat statistics
    total_kills INTEGER DEFAULT 0,
    total_assists INTEGER DEFAULT 0,
    total_damage_dealt BIGINT DEFAULT 0,
    total_damage_taken BIGINT DEFAULT 0,

    -- Performance metrics
    average_placement DECIMAL(5,2),
    average_kills DECIMAL(5,2),
    kill_death_ratio DECIMAL(5,2),
    win_rate DECIMAL(5,2),

    -- Time statistics
    total_survival_time_seconds BIGINT DEFAULT 0,
    average_survival_time_seconds INTEGER,
    longest_survival_time_seconds INTEGER DEFAULT 0,

    -- Records
    best_placement INTEGER,
    most_kills_single_match INTEGER DEFAULT 0,
    highest_damage_single_match INTEGER DEFAULT 0,

    -- Metadata
    last_updated TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    -- Unique constraint
    UNIQUE(player_id, season_id, queue_type),

    -- Indexes
    INDEX idx_player_season_queue (player_id, season_id, queue_type)
);

-- ============================================================================
-- RANK HISTORY TABLE
-- ============================================================================
CREATE TABLE rank_history (
    history_id BIGSERIAL PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    season_id INTEGER NOT NULL REFERENCES seasons(season_id),

    -- Rank change details
    old_mmr INTEGER NOT NULL,
    new_mmr INTEGER NOT NULL,
    mmr_change INTEGER NOT NULL,

    old_tier VARCHAR(20),
    new_tier VARCHAR(20),
    old_division VARCHAR(5),
    new_division VARCHAR(5),

    -- Trigger
    match_id UUID REFERENCES matches(match_id),
    change_reason VARCHAR(50), -- 'match_win', 'match_loss', 'decay', 'season_reset'

    -- Timestamp
    changed_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    -- Indexes
    INDEX idx_player_season_history (player_id, season_id, changed_at DESC),
    INDEX idx_match_history (match_id)
);

-- ============================================================================
-- LEADERBOARD SNAPSHOTS TABLE
-- ============================================================================
CREATE TABLE leaderboard_snapshots (
    snapshot_id BIGSERIAL PRIMARY KEY,
    season_id INTEGER NOT NULL REFERENCES seasons(season_id),
    leaderboard_type VARCHAR(20) NOT NULL, -- 'global', 'regional'
    region VARCHAR(10),

    -- Snapshot data
    snapshot_data JSONB NOT NULL, -- Array of {player_id, rank, mmr, etc}

    -- Metadata
    snapshot_date TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    total_players INTEGER,

    -- Indexes
    INDEX idx_season_type_date (season_id, leaderboard_type, snapshot_date DESC)
);

-- ============================================================================
-- FRIEND RELATIONSHIPS TABLE
-- ============================================================================
CREATE TABLE friend_relationships (
    relationship_id BIGSERIAL PRIMARY KEY,
    player_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    friend_id UUID NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,

    status VARCHAR(20) DEFAULT 'pending', -- 'pending', 'accepted', 'blocked'
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    accepted_at TIMESTAMP,

    -- Constraints
    CHECK (player_id != friend_id),
    CHECK (status IN ('pending', 'accepted', 'blocked')),
    UNIQUE(player_id, friend_id),

    -- Indexes
    INDEX idx_player_friends (player_id, status),
    INDEX idx_friend_requests (friend_id, status)
);
```

### Redis Data Structures

```yaml
redis_structures:
  # Global Leaderboard (Sorted Set)
  leaderboard:global:{season_id}:
    type: sorted_set
    key: player_id
    score: mmr
    operations:
      - ZADD (update rank)
      - ZREVRANGE (get top N)
      - ZREVRANK (get player rank)
      - ZCOUNT (count in range)
    ttl: null  # Persistent

  # Regional Leaderboards
  leaderboard:regional:{season_id}:{region}:
    type: sorted_set
    key: player_id
    score: mmr
    operations:
      - ZADD
      - ZREVRANGE
      - ZREVRANK
    ttl: null

  # Player Cache
  player:cache:{player_id}:
    type: hash
    fields:
      mmr: integer
      tier: string
      division: string
      wins: integer
      losses: integer
      global_rank: integer
    ttl: 300  # 5 minutes

  # Active Matches
  match:active:{match_id}:
    type: hash
    fields:
      status: string
      players: json_array
      started_at: timestamp
    ttl: 3600  # 1 hour

  # Matchmaking Queue
  queue:ranked:{mmr_bucket}:
    type: list
    elements: player_ids
    ttl: 600  # 10 minutes

  queue:casual:{mmr_bucket}:
    type: list
    elements: player_ids
    ttl: 300  # 5 minutes
```

---

## Ranking Calculation

### Match Completion Flow

```mermaid
sequenceDiagram
    participant Client
    participant MatchService
    participant RankingService
    participant Database
    participant Redis
    participant LeaderboardService

    Client->>MatchService: Submit Match Results
    MatchService->>MatchService: Validate Match Data
    MatchService->>Database: Save Match Record

    loop For Each Participant
        MatchService->>RankingService: Calculate MMR Change
        RankingService->>RankingService: Apply Formula
        RankingService->>Database: Update Player Ranking
        RankingService->>Database: Insert Rank History
        RankingService->>Redis: Update Leaderboard
        RankingService->>Redis: Invalidate Player Cache
    end

    MatchService->>LeaderboardService: Trigger Rank Recalculation
    LeaderboardService->>Redis: Update Global Rankings
    LeaderboardService->>Redis: Update Regional Rankings

    LeaderboardService-->>Client: Rank Update Notification
```

### Rank Tier Calculation

```typescript
interface RankTier {
  tier: string;
  division: string;
  leaguePoints: number;
}

function calculateRankTier(mmr: number, seasonId: number): RankTier {
  // Grandmaster: Top 500 players globally
  if (isTopNPlayers(mmr, seasonId, 500)) {
    return { tier: 'Grandmaster', division: '', leaguePoints: mmr - 3200 };
  }

  // Master: Top 1% of players
  if (isTopPercentage(mmr, seasonId, 1.0)) {
    return { tier: 'Master', division: '', leaguePoints: mmr - 2800 };
  }

  // Diamond - Bronze based on MMR ranges
  const tierConfig = getTierConfig(mmr);
  const tierRange = tierConfig.mmr_range;
  const tierSize = tierRange[1] - tierRange[0];
  const divisionSize = tierSize / 4;

  const offsetInTier = mmr - tierRange[0];
  const divisionIndex = Math.floor(offsetInTier / divisionSize);
  const divisions = ['IV', 'III', 'II', 'I'];

  const divisionFloor = tierRange[0] + (divisionIndex * divisionSize);
  const leaguePoints = mmr - divisionFloor;

  return {
    tier: tierConfig.name,
    division: divisions[divisionIndex],
    leaguePoints: leaguePoints
  };
}

function isTopNPlayers(mmr: number, seasonId: number, n: number): boolean {
  // Query Redis sorted set to check if player is in top N
  const rank = redis.ZREVRANK(`leaderboard:global:${seasonId}`, playerId);
  return rank !== null && rank < n;
}

function isTopPercentage(mmr: number, seasonId: number, percentage: number): boolean {
  const totalPlayers = redis.ZCARD(`leaderboard:global:${seasonId}`);
  const threshold = Math.floor(totalPlayers * (percentage / 100));
  const rank = redis.ZREVRANK(`leaderboard:global:${seasonId}`, playerId);
  return rank !== null && rank < threshold;
}
```

### Promotion/Demotion Logic

```typescript
interface RankChange {
  promoted: boolean;
  demoted: boolean;
  newTier: string;
  newDivision: string;
  promoSeries?: boolean;
}

function checkPromotion(
  currentRank: RankTier,
  newMMR: number,
  consecutiveWins: number
): RankChange {
  const newRank = calculateRankTier(newMMR, currentSeasonId);

  // Check for tier promotion
  if (newRank.tier !== currentRank.tier) {
    // Entering Master/Grandmaster requires promotion series
    if (newRank.tier === 'Master' || newRank.tier === 'Grandmaster') {
      return handlePromotionSeries(currentRank, newRank, consecutiveWins);
    }

    return {
      promoted: true,
      demoted: false,
      newTier: newRank.tier,
      newDivision: newRank.division
    };
  }

  // Check for division promotion
  if (currentRank.division !== newRank.division) {
    const divisionOrder = ['IV', 'III', 'II', 'I'];
    const currentIndex = divisionOrder.indexOf(currentRank.division);
    const newIndex = divisionOrder.indexOf(newRank.division);

    return {
      promoted: newIndex > currentIndex,
      demoted: newIndex < currentIndex,
      newTier: newRank.tier,
      newDivision: newRank.division
    };
  }

  return {
    promoted: false,
    demoted: false,
    newTier: currentRank.tier,
    newDivision: currentRank.division
  };
}

function handlePromotionSeries(
  currentRank: RankTier,
  targetRank: RankTier,
  consecutiveWins: number
): RankChange {
  // Best of 5 series for Master+
  const requiredWins = 3;

  if (consecutiveWins >= requiredWins) {
    return {
      promoted: true,
      demoted: false,
      newTier: targetRank.tier,
      newDivision: '',
      promoSeries: false
    };
  }

  return {
    promoted: false,
    demoted: false,
    newTier: currentRank.tier,
    newDivision: currentRank.division,
    promoSeries: true
  };
}
```

### Rank Decay System

```typescript
interface DecayConfig {
  enabled: boolean;
  inactivityDays: number;
  decayRate: number;
  minimumTier: string;
}

const DECAY_CONFIG: DecayConfig = {
  enabled: true,
  inactivityDays: 28,        // 4 weeks
  decayRate: 50,             // -50 MMR per week after threshold
  minimumTier: 'Diamond'     // Only Diamond+ affected
};

async function applyRankDecay(playerId: string, seasonId: number): Promise<void> {
  const ranking = await getRanking(playerId, seasonId);

  // Only apply decay to Diamond+ players
  if (!shouldApplyDecay(ranking.ranked_tier)) {
    return;
  }

  const daysSinceLastMatch = getDaysSince(ranking.last_match_date);

  if (daysSinceLastMatch >= DECAY_CONFIG.inactivityDays) {
    const weeksInactive = Math.floor(
      (daysSinceLastMatch - DECAY_CONFIG.inactivityDays) / 7
    );
    const mmrLoss = weeksInactive * DECAY_CONFIG.decayRate;

    if (mmrLoss > 0) {
      await updateRanking(playerId, seasonId, {
        ranked_mmr: ranking.ranked_mmr - mmrLoss,
        change_reason: 'decay'
      });

      // Log decay event
      await insertRankHistory({
        player_id: playerId,
        season_id: seasonId,
        old_mmr: ranking.ranked_mmr,
        new_mmr: ranking.ranked_mmr - mmrLoss,
        mmr_change: -mmrLoss,
        change_reason: 'decay'
      });
    }
  }
}
```

---

## Leaderboard Updates

### Update Strategies

```mermaid
graph TB
    subgraph "Real-time Updates"
        MATCH_END[Match Ends]
        IMMEDIATE[Immediate Redis Update]
        NOTIFY[WebSocket Notification]
    end

    subgraph "Periodic Batch Updates"
        SCHEDULE[Cron Job - Every 5 min]
        RECALC[Recalculate Rankings]
        BATCH_UPDATE[Batch Update Redis]
    end

    subgraph "Daily Snapshots"
        DAILY[Daily at 00:00 UTC]
        SNAPSHOT[Create Snapshot]
        ARCHIVE[Archive to DB]
    end

    MATCH_END --> IMMEDIATE
    IMMEDIATE --> NOTIFY

    SCHEDULE --> RECALC
    RECALC --> BATCH_UPDATE

    DAILY --> SNAPSHOT
    SNAPSHOT --> ARCHIVE
```

### Real-time Update Implementation

```typescript
// Match completion triggers immediate leaderboard update
async function updateLeaderboardRealtime(
  matchId: string,
  participants: MatchParticipant[]
): Promise<void> {
  const season = await getCurrentSeason();
  const updates: RedisOperation[] = [];

  for (const participant of participants) {
    // Only update ranked queue to leaderboard
    if (participant.queue_type === 'ranked') {
      const newRanking = await calculateNewRanking(participant);

      // Update global leaderboard
      updates.push({
        command: 'ZADD',
        key: `leaderboard:global:${season.season_id}`,
        score: newRanking.mmr,
        member: participant.player_id
      });

      // Update regional leaderboard
      const region = await getPlayerRegion(participant.player_id);
      updates.push({
        command: 'ZADD',
        key: `leaderboard:regional:${season.season_id}:${region}`,
        score: newRanking.mmr,
        member: participant.player_id
      });

      // Invalidate player cache
      updates.push({
        command: 'DEL',
        key: `player:cache:${participant.player_id}`
      });
    }
  }

  // Execute all Redis operations in pipeline
  await redis.pipeline(updates).exec();

  // Notify affected players via WebSocket
  await notifyRankChanges(participants);
}
```

### Periodic Rank Recalculation

```typescript
// Runs every 5 minutes to ensure consistency
async function recalculateGlobalRankings(seasonId: number): Promise<void> {
  // Get all players from database ordered by MMR
  const rankings = await db.query(`
    SELECT player_id, ranked_mmr
    FROM player_rankings
    WHERE season_id = $1 AND ranked_games_played >= 10
    ORDER BY ranked_mmr DESC
  `, [seasonId]);

  const pipeline = redis.pipeline();

  // Rebuild Redis sorted set
  pipeline.del(`leaderboard:global:${seasonId}`);

  for (const ranking of rankings) {
    pipeline.zadd(
      `leaderboard:global:${seasonId}`,
      ranking.ranked_mmr,
      ranking.player_id
    );
  }

  await pipeline.exec();

  // Update global ranks in database
  await updateGlobalRanksInDB(seasonId);
}

async function updateGlobalRanksInDB(seasonId: number): Promise<void> {
  // Use window function to calculate ranks
  await db.query(`
    UPDATE player_rankings pr
    SET global_rank = ranked.rank
    FROM (
      SELECT
        player_id,
        ROW_NUMBER() OVER (ORDER BY ranked_mmr DESC) as rank
      FROM player_rankings
      WHERE season_id = $1 AND ranked_games_played >= 10
    ) ranked
    WHERE pr.player_id = ranked.player_id
      AND pr.season_id = $1
  `, [seasonId]);
}
```

### Daily Snapshot System

```typescript
// Creates daily leaderboard snapshots for historical tracking
async function createDailySnapshot(seasonId: number): Promise<void> {
  // Global snapshot
  const globalLeaderboard = await getLeaderboard('global', seasonId, 1, 10000);

  await db.query(`
    INSERT INTO leaderboard_snapshots
    (season_id, leaderboard_type, snapshot_data, total_players)
    VALUES ($1, 'global', $2, $3)
  `, [
    seasonId,
    JSON.stringify(globalLeaderboard.players),
    globalLeaderboard.total
  ]);

  // Regional snapshots
  const regions = ['NA', 'EU', 'APAC', 'SA', 'OCE'];

  for (const region of regions) {
    const regionalLeaderboard = await getLeaderboard(
      'regional',
      seasonId,
      1,
      1000,
      { region }
    );

    await db.query(`
      INSERT INTO leaderboard_snapshots
      (season_id, leaderboard_type, region, snapshot_data, total_players)
      VALUES ($1, 'regional', $2, $3, $4)
    `, [
      seasonId,
      region,
      JSON.stringify(regionalLeaderboard.players),
      regionalLeaderboard.total
    ]);
  }
}
```

---

## Data Persistence

### Cloud Backend Requirements

```yaml
infrastructure:
  database:
    primary:
      type: PostgreSQL
      version: "14+"
      provider: "AWS RDS / Google Cloud SQL"
      configuration:
        instance_class: "db.m5.xlarge"
        storage: "500GB SSD"
        backup_retention: 7
        multi_az: true

    read_replicas: 2
    connection_pooling:
      max_connections: 100
      pool_size: 20

  cache:
    type: Redis
    version: "7.0+"
    provider: "AWS ElastiCache / Google Memorystore"
    configuration:
      node_type: "cache.m5.large"
      cluster_mode: true
      replicas: 2

  timeseries:
    type: TimescaleDB
    purpose: "Player statistics over time"
    retention: "2 years"

  storage:
    type: "S3 / Cloud Storage"
    purpose: "Match replay files, snapshots"
    lifecycle:
      transition_to_glacier: 90
      delete_after: 365
```

### Backup Strategy

```yaml
backup_strategy:
  database:
    automated:
      frequency: "Daily"
      retention: "7 days"
      window: "02:00-04:00 UTC"

    manual_snapshots:
      before_season_start: true
      before_major_updates: true
      retention: "30 days"

  redis:
    persistence:
      rdb:
        enabled: true
        save_frequency: "15 minutes"

      aof:
        enabled: true
        fsync: "everysec"

  disaster_recovery:
    cross_region_replication: true
    rto: "4 hours"  # Recovery Time Objective
    rpo: "1 hour"   # Recovery Point Objective
```

### Data Retention Policy

```yaml
retention_policy:
  player_data:
    active_players: "Indefinite"
    inactive_players: "5 years"
    deleted_accounts: "30 days (GDPR compliance)"

  match_history:
    recent_matches: "Current season + 2 previous"
    archived_matches: "2 years (compressed)"
    match_replays: "90 days"

  leaderboard_snapshots:
    daily_snapshots: "Current season + 1 previous"
    weekly_aggregates: "2 years"
    season_final: "Indefinite"

  rank_history:
    detailed_history: "2 years"
    aggregated_history: "Indefinite"

  audit_logs:
    security_events: "7 years"
    rank_changes: "2 years"
    general_logs: "90 days"
```

---

## API Design

### REST API Endpoints

```yaml
openapi: 3.0.0
info:
  title: Leaderboard API
  version: 1.0.0
  description: Asteroids Royale 3D Leaderboard System

servers:
  - url: https://api.asteroidsroyale.com/v1
    description: Production
  - url: https://staging-api.asteroidsroyale.com/v1
    description: Staging

components:
  securitySchemes:
    bearerAuth:
      type: http
      scheme: bearer
      bearerFormat: JWT

paths:
  # ========================================
  # LEADERBOARD ENDPOINTS
  # ========================================

  /leaderboard/global:
    get:
      summary: Get global leaderboard
      tags: [Leaderboard]
      security:
        - bearerAuth: []
      parameters:
        - name: page
          in: query
          schema:
            type: integer
            default: 1
        - name: limit
          in: query
          schema:
            type: integer
            default: 100
            maximum: 500
        - name: season_id
          in: query
          schema:
            type: integer
          description: Season ID (defaults to current)
      responses:
        200:
          description: Leaderboard data
          content:
            application/json:
              schema:
                type: object
                properties:
                  season_id:
                    type: integer
                  total_players:
                    type: integer
                  page:
                    type: integer
                  limit:
                    type: integer
                  players:
                    type: array
                    items:
                      $ref: '#/components/schemas/LeaderboardEntry'

  /leaderboard/regional/{region}:
    get:
      summary: Get regional leaderboard
      tags: [Leaderboard]
      security:
        - bearerAuth: []
      parameters:
        - name: region
          in: path
          required: true
          schema:
            type: string
            enum: [NA, EU, APAC, SA, OCE]
        - name: page
          in: query
          schema:
            type: integer
            default: 1
        - name: limit
          in: query
          schema:
            type: integer
            default: 100
      responses:
        200:
          description: Regional leaderboard
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/LeaderboardResponse'

  /leaderboard/friends:
    get:
      summary: Get friends leaderboard
      tags: [Leaderboard]
      security:
        - bearerAuth: []
      responses:
        200:
          description: Friends rankings
          content:
            application/json:
              schema:
                type: object
                properties:
                  friends:
                    type: array
                    items:
                      $ref: '#/components/schemas/LeaderboardEntry'

  # ========================================
  # PLAYER RANKING ENDPOINTS
  # ========================================

  /player/{player_id}/rank:
    get:
      summary: Get player's current rank
      tags: [Rankings]
      security:
        - bearerAuth: []
      parameters:
        - name: player_id
          in: path
          required: true
          schema:
            type: string
            format: uuid
      responses:
        200:
          description: Player ranking data
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/PlayerRanking'

  /player/{player_id}/rank-history:
    get:
      summary: Get player's rank history
      tags: [Rankings]
      security:
        - bearerAuth: []
      parameters:
        - name: player_id
          in: path
          required: true
          schema:
            type: string
            format: uuid
        - name: season_id
          in: query
          schema:
            type: integer
        - name: limit
          in: query
          schema:
            type: integer
            default: 50
      responses:
        200:
          description: Rank history
          content:
            application/json:
              schema:
                type: object
                properties:
                  history:
                    type: array
                    items:
                      $ref: '#/components/schemas/RankHistoryEntry'

  # ========================================
  # MATCH ENDPOINTS
  # ========================================

  /matches:
    post:
      summary: Submit match results
      tags: [Matches]
      security:
        - bearerAuth: []
      requestBody:
        required: true
        content:
          application/json:
            schema:
              $ref: '#/components/schemas/MatchSubmission'
      responses:
        201:
          description: Match recorded
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/MatchResult'

  /matches/{match_id}:
    get:
      summary: Get match details
      tags: [Matches]
      security:
        - bearerAuth: []
      parameters:
        - name: match_id
          in: path
          required: true
          schema:
            type: string
            format: uuid
      responses:
        200:
          description: Match data
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/MatchDetail'

  # ========================================
  # QUEUE ENDPOINTS
  # ========================================

  /queue/join:
    post:
      summary: Join matchmaking queue
      tags: [Matchmaking]
      security:
        - bearerAuth: []
      requestBody:
        required: true
        content:
          application/json:
            schema:
              type: object
              properties:
                queue_type:
                  type: string
                  enum: [ranked, casual]
      responses:
        200:
          description: Joined queue
          content:
            application/json:
              schema:
                type: object
                properties:
                  queue_id:
                    type: string
                  estimated_wait_time:
                    type: integer

  /queue/leave:
    post:
      summary: Leave matchmaking queue
      tags: [Matchmaking]
      security:
        - bearerAuth: []
      responses:
        200:
          description: Left queue

  # ========================================
  # SEASON ENDPOINTS
  # ========================================

  /seasons/current:
    get:
      summary: Get current season info
      tags: [Seasons]
      responses:
        200:
          description: Current season
          content:
            application/json:
              schema:
                $ref: '#/components/schemas/Season'

  /seasons/{season_id}/rewards:
    get:
      summary: Get season rewards
      tags: [Seasons]
      parameters:
        - name: season_id
          in: path
          required: true
          schema:
            type: integer
      responses:
        200:
          description: Season rewards configuration
          content:
            application/json:
              schema:
                type: object
                properties:
                  tier_rewards:
                    type: array

components:
  schemas:
    LeaderboardEntry:
      type: object
      properties:
        rank:
          type: integer
        player_id:
          type: string
          format: uuid
        username:
          type: string
        mmr:
          type: integer
        tier:
          type: string
        division:
          type: string
        wins:
          type: integer
        losses:
          type: integer

    PlayerRanking:
      type: object
      properties:
        player_id:
          type: string
        season_id:
          type: integer
        ranked_mmr:
          type: integer
        ranked_tier:
          type: string
        ranked_division:
          type: string
        ranked_league_points:
          type: integer
        global_rank:
          type: integer
        regional_rank:
          type: integer
        peak_mmr:
          type: integer

    RankHistoryEntry:
      type: object
      properties:
        changed_at:
          type: string
          format: date-time
        old_mmr:
          type: integer
        new_mmr:
          type: integer
        mmr_change:
          type: integer
        old_tier:
          type: string
        new_tier:
          type: string
        change_reason:
          type: string
```

### WebSocket API for Real-time Updates

```typescript
// WebSocket protocol for rank updates
interface RankUpdateMessage {
  type: 'rank_update';
  data: {
    player_id: string;
    old_rank: number;
    new_rank: number;
    old_mmr: number;
    new_mmr: number;
    mmr_change: number;
    old_tier: string;
    new_tier: string;
    promoted: boolean;
    demoted: boolean;
  };
}

interface LeaderboardUpdateMessage {
  type: 'leaderboard_update';
  data: {
    affected_ranks: number[];  // Rank positions that changed
    timestamp: string;
  };
}

// Client subscribes to personal rank updates
ws.send({
  action: 'subscribe',
  channels: [
    'rank_updates:' + playerId,
    'leaderboard:global:top100'
  ]
});
```

---

## Performance Optimization

### Caching Strategy

```yaml
caching_layers:
  # CDN Cache (CloudFlare)
  cdn:
    resources:
      - leaderboard_snapshots
      - static_rank_icons
    ttl: 300  # 5 minutes

  # API Gateway Cache
  api_gateway:
    endpoints:
      /leaderboard/global:
        ttl: 60
        vary_by: [page, season_id]

      /leaderboard/regional/*:
        ttl: 60
        vary_by: [region, page]

      /seasons/current:
        ttl: 3600

  # Application Cache (Redis)
  application:
    player_rankings:
      ttl: 300
      invalidate_on: [match_complete, manual_update]

    leaderboard_pages:
      ttl: 60
      preload: true  # Preload top pages

    statistics:
      ttl: 600
```

### Database Optimization

```sql
-- Materialized view for fast leaderboard queries
CREATE MATERIALIZED VIEW leaderboard_current_season AS
SELECT
    pr.player_id,
    p.username,
    pr.ranked_mmr,
    pr.ranked_tier,
    pr.ranked_division,
    pr.ranked_wins,
    pr.ranked_losses,
    p.region,
    ROW_NUMBER() OVER (ORDER BY pr.ranked_mmr DESC) as global_rank,
    ROW_NUMBER() OVER (PARTITION BY p.region ORDER BY pr.ranked_mmr DESC) as regional_rank
FROM player_rankings pr
JOIN players p ON pr.player_id = p.player_id
WHERE pr.season_id = (SELECT season_id FROM seasons WHERE status = 'active')
  AND pr.ranked_games_played >= 10;

-- Refresh materialized view every 5 minutes
CREATE INDEX idx_leaderboard_mmr ON leaderboard_current_season(ranked_mmr DESC);
CREATE INDEX idx_leaderboard_region ON leaderboard_current_season(region, regional_rank);

-- Automatic refresh
CREATE OR REPLACE FUNCTION refresh_leaderboard_view()
RETURNS void AS $$
BEGIN
    REFRESH MATERIALIZED VIEW CONCURRENTLY leaderboard_current_season;
END;
$$ LANGUAGE plpgsql;

-- Partitioning for match_participants (by match date)
CREATE TABLE match_participants_2024_01 PARTITION OF match_participants
    FOR VALUES FROM ('2024-01-01') TO ('2024-02-01');
```

### Query Optimization

```typescript
// Efficient leaderboard pagination with Redis
async function getLeaderboardPage(
  type: 'global' | 'regional',
  seasonId: number,
  page: number,
  limit: number,
  region?: string
): Promise<LeaderboardResponse> {
  const offset = (page - 1) * limit;
  const key = type === 'global'
    ? `leaderboard:global:${seasonId}`
    : `leaderboard:regional:${seasonId}:${region}`;

  // Get player IDs from Redis sorted set
  const playerIds = await redis.zrevrange(key, offset, offset + limit - 1);

  // Batch fetch player data from cache or DB
  const players = await Promise.all(
    playerIds.map(id => getPlayerRankingCached(id, seasonId))
  );

  // Get total count
  const total = await redis.zcard(key);

  return {
    season_id: seasonId,
    total_players: total,
    page,
    limit,
    players: players.map((p, idx) => ({
      rank: offset + idx + 1,
      ...p
    }))
  };
}

// Cached player ranking retrieval
async function getPlayerRankingCached(
  playerId: string,
  seasonId: number
): Promise<PlayerRanking> {
  const cacheKey = `player:cache:${playerId}`;

  // Try cache first
  const cached = await redis.hgetall(cacheKey);
  if (cached && Object.keys(cached).length > 0) {
    return cached as PlayerRanking;
  }

  // Cache miss - fetch from DB
  const ranking = await db.queryOne(`
    SELECT
      pr.*,
      p.username,
      p.region
    FROM player_rankings pr
    JOIN players p ON pr.player_id = p.player_id
    WHERE pr.player_id = $1 AND pr.season_id = $2
  `, [playerId, seasonId]);

  // Store in cache
  await redis.hmset(cacheKey, ranking);
  await redis.expire(cacheKey, 300);

  return ranking;
}
```

---

## Security Considerations

### Anti-Cheat Measures

```yaml
anti_cheat:
  match_validation:
    - server_authoritative: true
    - replay_validation: true
    - statistical_analysis: true

  anomaly_detection:
    - impossible_stats:
        - kills_per_match > 30
        - damage_dealt > 50000
        - survival_time > match_duration

    - suspicious_patterns:
        - win_rate > 90%
        - consistent_top_placement
        - identical_performance_metrics

    - mmr_manipulation:
        - sudden_rank_spikes
        - coordinated_tanking
        - account_sharing_indicators

  automated_actions:
    - flag_for_review: true
    - temporary_ban: true
    - rank_rollback: true

  manual_review:
    - high_rank_promotions: true
    - reported_players: true
    - statistical_outliers: true
```

### Data Security

```yaml
security:
  encryption:
    at_rest:
      - database: "AES-256"
      - backups: "AES-256"

    in_transit:
      - api: "TLS 1.3"
      - websocket: "WSS"
      - internal: "mTLS"

  access_control:
    api:
      - authentication: "JWT"
      - authorization: "RBAC"
      - rate_limiting: "100 req/min"

    database:
      - service_accounts: true
      - least_privilege: true
      - audit_logging: true

  compliance:
    - GDPR:
        data_retention: "Configurable"
        right_to_forget: true
        data_portability: true

    - data_privacy:
        pii_protection: true
        anonymized_analytics: true
        consent_management: true
```

### Rate Limiting

```typescript
interface RateLimitConfig {
  endpoint: string;
  limit: number;
  window: number; // seconds
  strategy: 'fixed' | 'sliding';
}

const RATE_LIMITS: RateLimitConfig[] = [
  {
    endpoint: '/leaderboard/*',
    limit: 100,
    window: 60,
    strategy: 'sliding'
  },
  {
    endpoint: '/player/*/rank',
    limit: 200,
    window: 60,
    strategy: 'sliding'
  },
  {
    endpoint: '/matches',
    limit: 10,
    window: 60,
    strategy: 'fixed'
  }
];

// Redis-based rate limiting
async function checkRateLimit(
  userId: string,
  endpoint: string
): Promise<boolean> {
  const config = RATE_LIMITS.find(rl =>
    new RegExp(rl.endpoint.replace('*', '.*')).test(endpoint)
  );

  if (!config) return true;

  const key = `ratelimit:${userId}:${endpoint}`;
  const current = await redis.incr(key);

  if (current === 1) {
    await redis.expire(key, config.window);
  }

  return current <= config.limit;
}
```

---

## Conclusion

This leaderboard system architecture provides:

1. **Scalable Infrastructure**: Handles millions of players with Redis caching and PostgreSQL sharding
2. **Fair Ranking**: ELO-based MMR system optimized for battle royale gameplay
3. **Flexible Queues**: Separate ranked and casual modes with appropriate tracking
4. **Real-time Updates**: Instant rank changes via WebSocket notifications
5. **Historical Tracking**: Complete rank history and season progression
6. **Performance Optimized**: Multi-layer caching and efficient database queries
7. **Secure & Compliant**: Anti-cheat measures, encryption, and GDPR compliance

### Next Steps

1. Implement database schema and migrations
2. Build ranking calculation service
3. Develop leaderboard API endpoints
4. Create real-time update system
5. Deploy caching infrastructure
6. Implement anti-cheat measures
7. Set up monitoring and analytics

---

**File**: `/Users/symphony/workspaces/emerson/spec-kit-test/hive-asteriods-royal-3d/docs/Architecture/Backend/LeaderboardSystem.md`
