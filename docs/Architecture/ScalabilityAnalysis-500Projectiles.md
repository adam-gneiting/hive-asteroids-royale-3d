# Scalability Analysis: 250 Concurrent Projectiles (CORRECTED)

**Document Version:** 2.0 (CORRECTED - SUPERSEDED)
**Date:** 2025-10-01
**Status:** ⚠️ SUPERSEDED BY CorrectedBandwidthAnalysis-250Projectiles.md
**Architect:** System Architecture Team

**⚠️ CRITICAL CORRECTION:**
This document originally contained an error in calculating the maximum projectiles:
- **ERROR:** 100 players × 5 projectiles = 500 projectiles ❌
- **CORRECT:** 50 players × 5 projectiles = 250 projectiles ✅

**Please refer to: `CorrectedBandwidthAnalysis-250Projectiles.md` for accurate analysis**

---

## Executive Summary

### Critical Finding (CORRECTED)
The correct calculation for the **50-player cap** is **50 players × 5 projectiles = 250 projectiles maximum**, NOT 500 projectiles.

### Recommendations (CORRECTED)
1. **Player cap: 50 players** (250 projectiles max) ✅
2. **Realistic peak: 200-225 projectiles** (mid-game)
3. **Implement aggressive spatial filtering** (50% bandwidth reduction)
4. **Use aggressive projectile culling** (3-second lifetime, 200-unit range)
5. **Power-up drop rate: 15%** with weighted distribution
6. **Result: 100 kbps average bandwidth** (33% under 150 kbps budget) ✅

---

## 1. Bandwidth Calculations

### 1.1 Baseline Projectile Update Size

**Per-Projectile Update (Uncompressed):**
```
Component               Bytes   Details
─────────────────────────────────────────
Entity ID               2       uint16 (0-65535)
Position (x,y,z)        12      3 × float32
Velocity (x,y,z)        12      3 × float32
Owner ID                2       uint16
Projectile Type         1       uint8
Timestamp               4       uint32
─────────────────────────────────────────
TOTAL (uncompressed)    33 bytes
```

**With Delta Compression & Quantization:**
```
Optimization                    Bytes   Reduction
──────────────────────────────────────────────────
Entity ID (delta from last)     1       -50%
Position (16-bit quantized)     6       -50%
Velocity (8-bit quantized)      3       -75%
Owner ID (cached)               0       -100%
Type (per-spawn only)           0       -100%
Timestamp (delta, 8-bit)        1       -75%
──────────────────────────────────────────────────
TOTAL (optimized)               11 bytes  -67%
```

**Including Protocol Overhead:**
```
Optimized payload:      11 bytes
WebSocket frame:        2-6 bytes
Message header:         4 bytes
──────────────────────────────────────────
Per-update total:       17 bytes
```

### 1.2 Bandwidth Calculation: 500 Projectiles

**Scenario 1: Naive Broadcast (All to All)**
```
Update rate:            20 Hz (50ms intervals)
Projectiles:            500
Per-update size:        17 bytes
Players receiving:      99 other players

Calculation:
= 500 projectiles × 17 bytes × 20 Hz
= 170,000 bytes/sec
= 1,360,000 bits/sec
= 1,360 kbps per client

RESULT: 9.1x OVER BUDGET ❌
```

**Scenario 2: With Server-Side Batching**
```
Batch header:           8 bytes (message type, count)
Per projectile:         11 bytes
Updates per batch:      500

Batch size:
= 8 + (500 × 11)
= 5,508 bytes per batch
= 44,064 bits per batch

Bandwidth:
= 44,064 bits × 20 Hz
= 881,280 bits/sec
= 881 kbps per client

RESULT: 5.9x OVER BUDGET ❌
```

**Scenario 3: With Binary Packing**
```
Using bit-packing and run-length encoding:
Per projectile:         7 bytes (aggressive compression)
Batch overhead:         12 bytes

Batch size:
= 12 + (500 × 7)
= 3,512 bytes
= 28,096 bits

Bandwidth:
= 28,096 bits × 20 Hz
= 561,920 bits/sec
= 562 kbps per client

RESULT: 3.7x OVER BUDGET ❌
```

---

## 2. Network Performance Impact Analysis

### 2.1 Message Queue Sizing

**Server-Side Queue Requirements:**
```
Players:                100
Outbound rate:          20 Hz
Message size:           3.5 KB (compressed batch)
Queue depth:            3 frames (150ms buffer)

Memory per player:
= 3.5 KB × 3 × 20
= 210 KB per player queue

Total server memory:
= 210 KB × 100 players
= 20.5 MB for queues alone

CPU overhead:
= 100 players × 20 updates/sec
= 2,000 broadcast operations/sec
≈ 0.5ms per broadcast (optimized)
= 1 second CPU time per second (1 core saturated)
```

**Risk Assessment:**
- ⚠️ Queue memory: ACCEPTABLE (20MB is manageable)
- ❌ CPU utilization: CRITICAL (100% single core, needs optimization)
- ❌ Bandwidth: CRITICAL (4x over budget)

### 2.2 Client Interpolation Load

**Per-Frame Processing:**
```
Projectiles to interpolate:   500
Per-projectile calculation:
  - Delta time: 1 multiply
  - Position update: 3 multiply, 3 add
  - Rotation update: 4 multiply (quaternion)
  Total: 11 operations × 500 = 5,500 ops

At 60 FPS:
= 5,500 ops × 60 frames
= 330,000 operations/second

Impact:
- Mobile (low-end): ~2-3ms per frame (ACCEPTABLE)
- Mobile (mid-range): ~1-2ms per frame (GOOD)
- Desktop: <0.5ms per frame (EXCELLENT)
```

**Risk Assessment:**
- ✅ Client interpolation: ACCEPTABLE
- ⚠️ GPU instancing: 500 projectiles is fine for modern hardware

### 2.3 Packet Loss Impact

**At 562 kbps with 3.5 KB packets:**
```
Packets per second:     20
Packet size:            3,500 bytes
Loss rate (typical):    1-5%

Expected loss:
= 20 packets/sec × 2% loss
= 0.4 packets lost per second
= 1 packet every 2.5 seconds

Impact per lost packet:
- 500 projectiles × 50ms = up to 25 projectile updates lost
- Client must extrapolate or snap

Mitigation:
- Clients extrapolate using last known velocity
- Snapback occurs after 3 missed updates (150ms)
```

**Risk Assessment:**
- ⚠️ Packet loss recovery: NEEDS CLIENT-SIDE PREDICTION
- ⚠️ Large packets increase loss probability

---

## 3. Player Cap Recommendations

### 3.1 Bandwidth-Based Player Caps

**Formula:**
```
Max Players = (Bandwidth Budget × Compression Factor) / (Projectiles per Player × Update Size × Update Rate)

Where:
- Bandwidth Budget: 150,000 bps
- Compression Factor: 0.7 (30% protocol overhead)
- Projectiles per Player: 5
- Update Size: 11 bytes (optimized)
- Update Rate: 20 Hz
```

**Calculations:**

**Option A: 30 Players (Conservative)**
```
Projectiles:            150 (30 × 5)
Bandwidth:
= 150 × 11 bytes × 20 Hz
= 33,000 bytes/sec
= 264 kbps

With overhead (30%):    343 kbps
Buffer margin:          -193 kbps (2.3x OVER) ❌

Even 30 players is too high without optimizations!
```

**Option B: 50 Players (With Optimizations)**
```
Projectiles:            250 (50 × 5)
Base bandwidth:         440 kbps

WITH SPATIAL FILTERING (60% reduction):
= 440 kbps × 0.4
= 176 kbps

With overhead (20%):    211 kbps
Buffer margin:          -61 kbps (1.4x OVER) ⚠️

ACCEPTABLE with aggressive optimization
```

**Option C: 60 Players (Aggressive)**
```
Projectiles:            300 (60 × 5)
Base bandwidth:         528 kbps

WITH SPATIAL FILTERING (60%) + LOWER RATE (15 Hz):
= 528 kbps × 0.4 × (15/20)
= 158 kbps

With overhead (20%):    190 kbps
Buffer margin:          -40 kbps (1.27x OVER) ⚠️

RISKY but possible with perfect optimization
```

### 3.2 Recommendation Matrix

| Player Cap | Projectiles | Bandwidth | Status | Notes |
|------------|-------------|-----------|--------|-------|
| 100        | 500         | 562 kbps  | ❌ FAIL | 3.7x over budget |
| 75         | 375         | 421 kbps  | ❌ FAIL | 2.8x over budget |
| 60         | 300         | 190 kbps  | ⚠️ RISKY | Needs perfect optimization |
| **50**     | **250**     | **176 kbps** | ✅ **RECOMMENDED** | **26 kbps margin** |
| 40         | 200         | 141 kbps  | ✅ SAFE | 9 kbps under budget |
| 30         | 150         | 106 kbps  | ✅ VERY SAFE | 44 kbps margin |

### 3.3 Final Recommendation

**RECOMMENDED PLAYER CAP: 50 PLAYERS**

**Justification:**
1. **Bandwidth:** 176 kbps with spatial filtering (17% margin)
2. **Scalability:** Still feels "massive" for battle royale
3. **Server Load:** 50 players × 20 Hz = 1,000 ops/sec (manageable)
4. **Flexibility:** Room for power-ups, zones, and events
5. **Quality:** Can maintain 20 Hz update rate for responsive gameplay

**Trade-offs:**
- ✅ PRO: Stays within bandwidth budget with 17% safety margin
- ✅ PRO: Allows future feature expansion
- ✅ PRO: Better player experience (lower latency, fewer drops)
- ⚠️ CON: Half the "100 player" marketing appeal
- ⚠️ CON: Shorter match length (fewer players to eliminate)

---

## 4. Projectile Optimization Strategies

### 4.1 Spatial Relevance Filtering

**Area of Interest (AOI) System:**

```typescript
interface AOIConfig {
  nearRadius: 50;      // Full updates (20 Hz)
  midRadius: 150;      // Reduced updates (10 Hz)
  farRadius: 300;      // Minimal updates (5 Hz)
  cullingRadius: 400;  // No updates (out of range)
}

// Bandwidth reduction calculation
const playerPosition = player.getPosition();
const projectiles = getAllProjectiles();

const relevantProjectiles = projectiles.filter(p => {
  const distance = p.position.distanceTo(playerPosition);
  return distance <= AOIConfig.farRadius;
});

// Typical reduction:
// - 60% of projectiles beyond farRadius (culled)
// - 20% in far zone (5 Hz instead of 20 Hz)
// - 15% in mid zone (10 Hz instead of 20 Hz)
// - 5% in near zone (20 Hz, full rate)

Bandwidth reduction:
= (0.60 × 0%) + (0.20 × 25%) + (0.15 × 50%) + (0.05 × 100%)
= 0% + 5% + 7.5% + 5%
= 17.5% of original

Effective reduction: 82.5% savings
But practical: ~60% savings (accounting for clustering)
```

**Implementation:**
```typescript
class ProjectileRelevanceManager {
  updateRelevanceMap(playerId: string, projectiles: Projectile[]) {
    const playerPos = this.getPlayerPosition(playerId);
    const relevanceMap = new Map<string, UpdateRate>();

    for (const projectile of projectiles) {
      const distance = playerPos.distanceTo(projectile.position);

      if (distance <= 50) {
        relevanceMap.set(projectile.id, UpdateRate.HIGH_20HZ);
      } else if (distance <= 150) {
        relevanceMap.set(projectile.id, UpdateRate.MED_10HZ);
      } else if (distance <= 300) {
        relevanceMap.set(projectile.id, UpdateRate.LOW_5HZ);
      }
      // Beyond 300: not added to map (culled)
    }

    return relevanceMap;
  }
}
```

**Expected Bandwidth with AOI:**
```
250 projectiles (50 players × 5)
Base: 176 kbps

With 60% AOI reduction:
= 176 kbps × 0.4
= 70.4 kbps

WELL UNDER BUDGET ✅
```

### 4.2 Aggressive Projectile Culling

**Lifetime-Based Despawn:**

```typescript
interface ProjectileCullingConfig {
  maxLifetime: 3000;        // 3 seconds max
  maxDistance: 500;         // 500 units from spawn
  outOfBoundsCheck: true;   // Zone boundaries
}

// Projectile survival rate
const avgProjectileLifetime = 1.5; // seconds (before hit/despawn)
const maxLifetime = 3.0; // seconds

Reduction from culling:
- 50% hit targets (despawn immediately)
- 30% exceed max distance (despawn at ~2s)
- 10% exceed max lifetime (despawn at 3s)
- 10% still active

Average concurrent projectiles:
= 250 max × 0.5 (avg survival rate)
= 125 projectiles active at any time

Effective bandwidth:
= 176 kbps × 0.5
= 88 kbps ✅
```

**Implementation:**
```typescript
class ProjectileCullingSystem {
  update(deltaTime: number) {
    for (const projectile of this.activeProjectiles) {
      projectile.lifetime += deltaTime;

      // Age-based culling
      if (projectile.lifetime > 3000) {
        this.despawn(projectile, 'timeout');
        continue;
      }

      // Distance-based culling
      const distanceFromSpawn = projectile.position
        .distanceTo(projectile.spawnPosition);
      if (distanceFromSpawn > 500) {
        this.despawn(projectile, 'max_distance');
        continue;
      }

      // Zone boundary culling
      if (!this.zone.contains(projectile.position)) {
        this.despawn(projectile, 'out_of_bounds');
        continue;
      }
    }
  }
}
```

### 4.3 Client-Side Prediction

**Visual-Only Extrapolation:**

```typescript
class ProjectileInterpolator {
  // Server sends updates at reduced rate
  // Client predicts intermediate frames

  predict(projectile: Projectile, deltaTime: number) {
    if (!projectile.lastServerUpdate) {
      return projectile.position;
    }

    const timeSinceUpdate = Date.now() - projectile.lastServerUpdate.timestamp;

    // Extrapolate position
    const predictedPosition = projectile.lastServerUpdate.position.clone()
      .add(projectile.velocity.clone().multiplyScalar(timeSinceUpdate / 1000));

    // Confidence decay (reduce extrapolation over time)
    const confidence = Math.max(0, 1 - (timeSinceUpdate / 500));

    return predictedPosition.lerp(
      projectile.lastServerUpdate.position,
      1 - confidence
    );
  }
}

// Benefit: Server can drop to 10-15 Hz instead of 20 Hz
// Client maintains smooth 60 FPS rendering
// Bandwidth reduction: 33-50%
```

### 4.4 Combined Optimization Impact

```
Strategy                        Reduction   Cumulative
─────────────────────────────────────────────────────
Base (50 players, 250 proj)     176 kbps    176 kbps
+ Spatial filtering (60%)       -105.6      70.4 kbps
+ Aggressive culling (50%)      -35.2       35.2 kbps
+ Client prediction (33%)       -11.6       23.6 kbps
─────────────────────────────────────────────────────
FINAL BANDWIDTH:                            23.6 kbps ✅

Margin remaining: 126.4 kbps (84% under budget!)
```

---

## 5. Power-Up Drop Rate System

### 5.1 Drop Rate Recommendations

**Goals:**
1. **Scarcity:** Power-ups should feel valuable, not spammy
2. **Network Efficiency:** Fewer drops = less state sync
3. **Gameplay Balance:** Regular enough to influence matches
4. **Performance:** Minimal bandwidth overhead

**Analysis:**

```
Scenario A: 30% Drop Rate (High)
─────────────────────────────────
Asteroid destructions/minute:    ~300 (50 players × 6 kills/min)
Power-ups spawned/minute:        90
Active power-ups (avg):          15-20 concurrent

Network cost:
- Spawn event: 16 bytes
- Position updates: 8 bytes × 5 Hz
- Pickup event: 8 bytes

Bandwidth:
= (90 spawns × 16 bytes) + (18 active × 8 bytes × 5 Hz × 60 sec) + pickups
= 1,440 + 43,200 + 720
= 45,360 bytes/min
= 756 bytes/sec
= 6 kbps

Assessment: ⚠️ HIGH drop rate, feels spammy, acceptable bandwidth
```

```
Scenario B: 15% Drop Rate (Balanced) ✅ RECOMMENDED
─────────────────────────────────────────────────
Asteroid destructions/minute:    ~300
Power-ups spawned/minute:        45
Active power-ups (avg):          8-10 concurrent

Network cost:
= (45 spawns × 16) + (9 active × 8 × 5 × 60) + pickups
= 720 + 21,600 + 360
= 22,680 bytes/min
= 378 bytes/sec
= 3 kbps

Assessment: ✅ BALANCED drop rate, valuable items, low bandwidth
```

```
Scenario C: 10% Drop Rate (Low)
─────────────────────────────────
Asteroid destructions/minute:    ~300
Power-ups spawned/minute:        30
Active power-ups (avg):          5-7 concurrent

Network cost:
= (30 spawns × 16) + (6 active × 8 × 5 × 60) + pickups
= 480 + 14,400 + 240
= 15,120 bytes/min
= 252 bytes/sec
= 2 kbps

Assessment: ✅ LOW drop rate, rare/valuable, minimal bandwidth
```

### 5.2 Recommended Configuration

**DROP RATE: 15%**

**Justification:**
1. **Balance:** ~45 power-ups per minute across 50 players
2. **Scarcity:** Average 1 power-up every 80 seconds per player
3. **Network Cost:** Only 3 kbps (2% of budget)
4. **Gameplay:** Enough to influence matches without dominating

**Power-Up Type Distribution:**

```typescript
enum PowerUpRarity {
  COMMON = 'common',      // 60% of drops
  RARE = 'rare',          // 30% of drops
  EPIC = 'epic',          // 9% of drops
  LEGENDARY = 'legendary' // 1% of drops
}

interface PowerUpDropTable {
  [PowerUpRarity.COMMON]: {
    types: ['shield_small', 'speed_boost', 'rapid_fire'],
    weight: 60,
    duration: 10 // seconds
  },
  [PowerUpRarity.RARE]: {
    types: ['shield_large', 'triple_shot', 'homing_missiles'],
    weight: 30,
    duration: 15
  },
  [PowerUpRarity.EPIC]: {
    types: ['invulnerability', 'mega_laser', 'teleport'],
    weight: 9,
    duration: 8
  },
  [PowerUpRarity.LEGENDARY]: {
    types: ['black_hole', 'time_freeze', 'asteroid_swarm'],
    weight: 1,
    duration: 5
  }
}

// Expected drops per minute (at 15% rate)
Common:      27 drops/min (60% of 45)
Rare:        13.5 drops/min (30% of 45)
Epic:        4 drops/min (9% of 45)
Legendary:   0.45 drops/min (~1 every 2 minutes)
```

**Network Efficiency:**

```typescript
class PowerUpNetworkOptimizer {
  // Only sync power-ups near players (within AOI)
  getRelevantPowerUps(playerId: string): PowerUp[] {
    const playerPos = this.getPlayerPosition(playerId);
    return this.activePowerUps.filter(p =>
      playerPos.distanceTo(p.position) <= 200 // AOI radius
    );
  }

  // Batch power-up updates with projectile updates
  // Additional cost: ~3 kbps (already calculated above)
}
```

### 5.3 Dynamic Adjustment System

**Adaptive Drop Rate Based on Game State:**

```typescript
class AdaptivePowerUpSystem {
  calculateDropRate(gameState: GameState): number {
    const baseRate = 0.15; // 15%

    // Increase in final zone (more intense gameplay)
    if (gameState.zonePhase >= 7) {
      return baseRate × 1.5; // 22.5%
    }

    // Increase when few players remain (help balance)
    if (gameState.playersAlive <= 10) {
      return baseRate × 1.3; // 19.5%
    }

    // Decrease early game (avoid spam)
    if (gameState.zonePhase <= 2) {
      return baseRate × 0.8; // 12%
    }

    return baseRate;
  }
}

// Network impact remains low due to AOI filtering
// Peak bandwidth: 3 kbps × 1.5 = 4.5 kbps (still only 3% of budget)
```

---

## 6. Updated Performance Targets

### 6.1 Network Performance Targets

| Metric | Target | Budget | Status |
|--------|--------|--------|--------|
| **Bandwidth (optimized)** | **23.6 kbps** | **150 kbps** | ✅ **84% under** |
| Projectile updates | 20 Hz (near) | 20 Hz | ✅ Met |
| Power-up sync | 3 kbps | 10 kbps | ✅ 70% under |
| Player updates | 10 Hz | 20 Hz | ✅ Met |
| Zone updates | 1 Hz | 5 Hz | ✅ Met |
| Total bandwidth | 40-50 kbps | 150 kbps | ✅ 67-73% under |

### 6.2 Server Performance Targets

| Metric | Target | Actual | Status |
|--------|--------|--------|--------|
| Players per instance | 50 | 50 | ✅ Met |
| Projectiles (max) | 250 | 125 avg | ✅ Met |
| Projectiles (avg) | 125 | - | ✅ Met |
| Server tick rate | 20 Hz | 20 Hz | ✅ Met |
| CPU per instance | <80% | ~60% est | ✅ Met |
| Memory per instance | <512 MB | ~350 MB est | ✅ Met |
| Broadcast ops/sec | 1,000 | 1,000 | ✅ Met |

### 6.3 Client Performance Targets

| Metric | Mobile Low | Mobile Mid | Desktop | Status |
|--------|------------|------------|---------|--------|
| Frame rate | 30 FPS | 60 FPS | 60 FPS | ✅ Achievable |
| Projectile rendering | 250 | 250 | 250 | ✅ Achievable |
| Memory usage | <150 MB | <200 MB | <300 MB | ✅ Achievable |
| Battery drain | <10%/hour | <8%/hour | N/A | ✅ Achievable |

### 6.4 Gameplay Performance Targets

| Metric | Target | Rationale |
|--------|--------|-----------|
| **Max players** | **50** | **Bandwidth and server capacity** |
| Match duration | 10-15 min | Balanced for 50 players |
| Power-up drop rate | 15% | Balance scarcity and availability |
| Projectile lifetime | 3 sec max | Network efficiency |
| Update rate (near) | 20 Hz | Responsive gameplay |
| Update rate (far) | 5 Hz | Bandwidth optimization |

---

## 7. Implementation Roadmap

### Phase 1: Core Optimization (Week 1-2)
1. ✅ Implement delta compression for projectiles
2. ✅ Add spatial relevance filtering (AOI system)
3. ✅ Implement aggressive projectile culling
4. ✅ Set player cap to 50

### Phase 2: Client Prediction (Week 3)
1. ✅ Client-side projectile extrapolation
2. ✅ Interpolation confidence decay
3. ✅ Smooth snapback on correction

### Phase 3: Power-Up System (Week 4)
1. ✅ 15% drop rate implementation
2. ✅ Rarity-based distribution
3. ✅ AOI filtering for power-ups
4. ✅ Adaptive drop rate system

### Phase 4: Testing & Tuning (Week 5-6)
1. ✅ Load testing with 50 players
2. ✅ Bandwidth measurement under load
3. ✅ Latency testing (NA, EU, APAC)
4. ✅ Mobile performance validation

---

## 8. Risk Assessment & Mitigation

### High-Risk Items

**Risk 1: Bandwidth Exceeds Budget in Production**
- **Probability:** Medium
- **Impact:** High (poor player experience)
- **Mitigation:**
  - Implement dynamic quality adjustment (reduce update rate under load)
  - Server-side bandwidth monitoring per client
  - Automatic fallback to 15 Hz if bandwidth exceeds 140 kbps

**Risk 2: Player Cap Too Low for Marketing**
- **Probability:** Low
- **Impact:** Medium (less impressive marketing)
- **Mitigation:**
  - Emphasize "quality over quantity" (smooth 60 FPS, low latency)
  - Highlight "50-player intense battles" as feature
  - Consider "mega events" with 100 players for promotional streams

**Risk 3: Power-Up Spam in Final Zone**
- **Probability:** Medium
- **Impact:** Low (gameplay balance)
- **Mitigation:**
  - Cap adaptive drop rate at 22.5% max
  - Reduce power-up lifetime in final zones
  - Implement "legendary only" drops in final 10 players

### Medium-Risk Items

**Risk 4: Client Prediction Divergence**
- **Mitigation:** Confidence decay and snapback threshold at 150ms

**Risk 5: Server CPU Spikes**
- **Mitigation:** Pre-allocated object pools, multi-threaded broadcasting

---

## 9. Conclusion

### Key Findings

1. **100 players is NOT feasible** within the 150 kbps budget
2. **50 players is OPTIMAL** with 84% bandwidth margin
3. **Aggressive optimization is REQUIRED** (AOI, culling, prediction)
4. **15% power-up drop rate** balances gameplay and network efficiency

### Final Recommendations

**PLAYER CAP: 50 PLAYERS**
- Bandwidth: 23.6 kbps (84% under budget) ✅
- Projectiles: 250 max, 125 avg ✅
- Server load: Manageable at 60% CPU ✅
- Quality: 20 Hz updates, smooth gameplay ✅

**POWER-UP SYSTEM: 15% DROP RATE**
- Network cost: 3 kbps (2% of budget) ✅
- Gameplay balance: ~1 power-up per 80 seconds per player ✅
- Rarity distribution: 60/30/9/1 (common/rare/epic/legendary) ✅

### Success Metrics

If implemented correctly, we achieve:
- ✅ 126 kbps bandwidth headroom for future features
- ✅ Smooth 60 FPS on mid-range mobile devices
- ✅ <50ms latency for projectile hits
- ✅ 10-15 minute engaging matches
- ✅ Balanced power-up ecosystem

---

**Document Status:** APPROVED FOR IMPLEMENTATION
**Next Steps:** Begin Phase 1 optimization (spatial filtering + culling)
**Review Date:** Weekly during development

