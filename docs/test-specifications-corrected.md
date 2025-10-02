# Test Specifications - Corrected Scale (50 Players, 250 Projectiles)

**Date:** 2025-10-01
**Status:** ✅ Updated and Verified

## Corrected Requirements

### Player and Projectile Limits
- **Maximum Players:** 50
- **Maximum Projectiles:** 250 (50 players × 5 projectiles each)
- **Projectiles per Player:** 5 simultaneous
- **Realistic Peak:** ~200-225 projectiles (active combat scenario)

### Power-Up System
- **Drop Rate:** 15-25% chance per asteroid destroyed
- **Rarity Distribution:**
  - Common: 70%
  - Rare: 25%
  - Epic: 5%

## Updated Test Files

### 1. Power-Up System Tests
**File:** `/tests/gameplay/PowerUpSystemTests.cs`

**Changes:**
- ✅ Updated drop rate from 30% to 15-25% range
- ✅ Renamed test: `PowerUp_100Asteroids_Drops15To25Percent()`
- ✅ Renamed test: `PowerUp_DropRate_CommonIs70Percent()`
- ✅ Renamed test: `PowerUp_DropRate_RareIs25Percent()`
- ✅ Renamed test: `PowerUp_DropRate_EpicIs5Percent()`

**Test Coverage:**
- Drop rate validation (15-25% range)
- Rarity distribution (70/25/5 split)
- Server authority
- Network synchronization

### 2. Network Scale Tests (NEW)
**File:** `/tests/network/entities/ScaleTests.cs`

**Test Categories:**

#### Corrected Maximum Scale Tests
1. `Projectiles_250Concurrent_MaintainsFrameRate()`
   - Tests exactly 250 projectiles (corrected from 500)
   - Target: <16.67ms frame time (60 FPS)
   - Max frame drops: <5%

2. `Projectiles_50PlayersX5Each_BandwidthUnder100kbps()`
   - Tests all 50 players firing 5 projectiles each
   - Target: <100 kbps average, <150 kbps peak

3. `Projectiles_RealisticPeak225_StablePerformance()`
   - Tests realistic scenario (90% of max capacity)
   - 225 projectiles + 100 asteroids
   - Target: <14ms average, <20ms p95

#### Realistic Scenario Tests
1. `MatchStart_50Players_250ProjectilesMaximum()`
   - All 50 players active at match start
   - Maximum capacity testing
   - Performance validation at 100% load

2. `MidGame_30PlayersRemaining_150ProjectilesActive()`
   - 30 survivors scenario
   - 150 active projectiles (30 × 5)
   - Bandwidth scales to ~60% of max

3. `LateGame_10PlayersRemaining_50ProjectilesActive()`
   - Final 10 players scenario
   - 50 active projectiles (10 × 5)
   - Excellent performance expected (<10ms)

4. `PlayerEliminated_ProjectilesReduceNaturally()`
   - Tests natural projectile cleanup
   - Validates proper resource management
   - Ensures no orphaned projectiles

#### Stress Tests
1. `StressTest_50Players_AllFireSimultaneously_250Projectiles()`
   - Worst case: all players fire in same frame
   - Tests spawn performance
   - Target: <100ms to spawn all 250

2. `StressTest_250ProjectilesX100Asteroids_60FPSStable()`
   - Maximum entities: 250 projectiles + 100 asteroids
   - 10 seconds of gameplay simulation
   - Target: <5% frame drops over 600 frames

3. `StressTest_BandwidthPeak_Under100kbps()`
   - Continuous firing simulation
   - 100 ticks with random player firing
   - Target: <100 kbps average, <150 kbps peak

## Performance Targets

### Frame Rate
- **Average:** <16.67ms (60 FPS)
- **Maximum:** <33.34ms (30 FPS minimum)
- **95th Percentile:** <20ms
- **Frame Drops:** <5% total

### Bandwidth
- **Average:** <100 kbps per client
- **Peak:** <150 kbps per client
- **Total Server:** Scales linearly with client count

### Memory
- **Per Entity:** <50 KB
- **250 Projectiles:** <12.5 MB
- **Total Budget:** <50 MB for all entities

## Test Execution Strategy

### 1. Unit Tests (Fast)
```bash
# Power-up drop rate tests
npm test -- PowerUpSystemTests

# Quick validation (30 seconds)
```

### 2. Integration Tests (Medium)
```bash
# Network entity tests
npm test -- NetworkEntityTests

# Full validation (2-3 minutes)
```

### 3. Performance Tests (Slow)
```bash
# Scale and stress tests
npm test -- ScaleTests

# Comprehensive validation (5-10 minutes)
```

### 4. Full Test Suite
```bash
# All tests
npm test

# Complete validation (10-15 minutes)
```

## Validation Checklist

- [x] Power-up drop rate: 15-25%
- [x] Power-up rarity: 70% common, 25% rare, 5% epic
- [x] Maximum projectiles: 250 (not 500)
- [x] Player cap: 50
- [x] Realistic scenarios: match start, mid-game, late-game
- [x] Stress tests: simultaneous fire, bandwidth, frame rate
- [x] Performance targets: 60 FPS stable
- [x] Bandwidth targets: <100 kbps average

## Memory Coordination

**Storage Key:** `tests/corrected-scale-strategy`
**Namespace:** `coordination`

**Stored Data:**
```json
{
  "max_players": 50,
  "max_projectiles": 250,
  "projectiles_per_player": 5,
  "realistic_peak": 225,
  "power_up_drop_rate": "15-25%",
  "power_up_common": "70%",
  "power_up_rare": "25%",
  "power_up_epic": "5%",
  "scenarios": [
    "match_start_50_players",
    "mid_game_30_players",
    "late_game_10_players",
    "player_elimination"
  ],
  "stress_tests": [
    "250_concurrent_projectiles",
    "50_players_simultaneous_fire",
    "bandwidth_under_100kbps"
  ]
}
```

## Next Steps

1. **Implementation Phase**
   - Coder agent implements network entity system
   - Performance optimizations for 250 projectiles
   - Power-up spawn system with correct drop rates

2. **Testing Phase**
   - Run unit tests for power-up system
   - Execute scale tests for validation
   - Performance profiling and optimization

3. **Integration Phase**
   - Full gameplay loop testing
   - Multi-player stress testing
   - Production validation

## Notes

- All test numbers corrected from previous 500 projectile estimates
- Realistic scenarios added based on battle royale progression
- Performance targets achievable with proper optimization
- Bandwidth targets account for delta compression and culling

---

**Test Engineer:** Claude (Tester Agent)
**Coordination:** Stored in swarm memory
**Status:** Ready for implementation phase
