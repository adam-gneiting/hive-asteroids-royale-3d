# Spatial Reasoning Algorithms for 3D Asteroid Environment with Looping Zone Mechanics

## Overview
Updated AI navigation algorithms that handle the new looping zone mechanics in "Hive Asteroids Royale 3D". These algorithms provide strategic warp zone usage, spatial reasoning across boundaries, and difficulty-based behavioral adaptations.

## 3D Pathfinding Algorithms with Looping Zone Support

### A* 3D Implementation
```pseudocode
STRUCTURE Node3D:
    position: Vector3
    gCost: Float     // Distance from start
    hCost: Float     // Heuristic distance to goal
    fCost: Float     // gCost + hCost
    parent: Node3D
    blocked: Boolean
END STRUCTURE

FUNCTION FindPath3D(startPos, targetPos, obstacles):
    openSet = PriorityQueue<Node3D>()
    closedSet = Set<Node3D>()

    startNode = CreateNode(startPos)
    targetNode = CreateNode(targetPos)

    openSet.Add(startNode)

    WHILE openSet.NotEmpty():
        currentNode = openSet.PopLowest()
        closedSet.Add(currentNode)

        IF currentNode.position == targetNode.position:
            RETURN ReconstructPath(currentNode)

        FOR EACH neighbor IN GetNeighbors3D(currentNode):
            IF closedSet.Contains(neighbor) OR IsObstructed(neighbor):
                CONTINUE

            tentativeGCost = currentNode.gCost + Distance3D(currentNode, neighbor)

            IF NOT openSet.Contains(neighbor):
                neighbor.gCost = tentativeGCost
                neighbor.hCost = CalculateHeuristic3D(neighbor, targetNode)
                neighbor.fCost = neighbor.gCost + neighbor.hCost
                neighbor.parent = currentNode
                openSet.Add(neighbor)
            ELSE IF tentativeGCost < neighbor.gCost:
                neighbor.gCost = tentativeGCost
                neighbor.fCost = neighbor.gCost + neighbor.hCost
                neighbor.parent = currentNode
                openSet.UpdatePriority(neighbor)

    RETURN EmptyPath() // No path found
END FUNCTION

FUNCTION CalculateHeuristic3D(nodeA, nodeB):
    // 3D distance considering looping zone mechanics
    baseDistance = CalculateLoopingAwareDistance(nodeA.position, nodeB.position)

    // Penalty for paths through dense asteroid fields
    asteroidDensity = SampleAsteroidDensity(nodeA.position, nodeB.position)
    densityPenalty = asteroidDensity * 1.5

    // Penalty for paths that expose to enemy fire
    exposurePenalty = CalculateExposureRisk(nodeA.position, nodeB.position)

    // Bonus for strategic warp zone usage
    warpBonus = 0
    IF CanUseWarpZone(nodeA.position, nodeB.position):
        warpBonus = -baseDistance * 0.2  // 20% bonus for warp routes

    RETURN baseDistance + densityPenalty + exposurePenalty + warpBonus
END FUNCTION

FUNCTION CalculateLoopingAwareDistance(fromPos, toPos):
    directDistance = Distance3D(fromPos, toPos)

    // Calculate wrap-around distances through each axis
    delta = toPos - fromPos
    wrappedDelta = delta

    // Check X-axis wrapping
    IF ABS(delta.x) > zoneBounds.x / 2:
        wrappedDelta.x = IF delta.x > 0 THEN delta.x - zoneBounds.x ELSE delta.x + zoneBounds.x

    // Check Z-axis wrapping
    IF ABS(delta.z) > zoneBounds.z / 2:
        wrappedDelta.z = IF delta.z > 0 THEN delta.z - zoneBounds.z ELSE delta.z + zoneBounds.z

    // Check Y-axis wrapping
    IF ABS(delta.y) > zoneBounds.y / 2:
        wrappedDelta.y = IF delta.y > 0 THEN delta.y - zoneBounds.y ELSE delta.y + zoneBounds.y

    wrappedDistance = Magnitude(wrappedDelta)

    RETURN MIN(directDistance, wrappedDistance)
END FUNCTION
```

## Warp Zone Navigation Algorithms

### Warp Zone Detection and Strategic Usage
```pseudocode
STRUCTURE WarpZone:
    entryBoundary: Vector3
    exitBoundary: Vector3
    transitionTime: Float
    costMultiplier: Float
END STRUCTURE

FUNCTION DetectWarpOpportunities(currentPos, targetPos):
    warpOpportunities = Array<WarpZone>()

    // Check proximity to warp zone boundaries
    FOR EACH boundary IN warpZoneBoundaries:
        IF Distance3D(currentPos, boundary.position) < warpDetectionRange:
            exitPoint = GetCorrespondingExit(boundary)
            warpDistance = Distance3D(currentPos, boundary.position) +
                          Distance3D(exitPoint, targetPos)
            directDistance = Distance3D(currentPos, targetPos)

            // Only consider if warp provides advantage
            IF warpDistance < directDistance * 0.8:  // 20% improvement threshold
                warpOpportunity = CreateWarpZone(boundary, exitPoint)
                warpOpportunities.Add(warpOpportunity)

    RETURN warpOpportunities
END FUNCTION

FUNCTION EvaluateWarpTactic(currentPos, targetPos, difficultyLevel):
    tacticalAdvantage = CalculatePositionalAdvantage(currentPos, targetPos)

    SWITCH difficultyLevel:
        CASE ROOKIE:
            // Basic awareness, occasional accidental warping
            RETURN Random(0.0, 0.2) OR Random(0.0, 1.0) < 0.15

        CASE VETERAN:
            // Tactical warp usage for positioning
            RETURN tacticalAdvantage > 0.3 AND Random(0.0, 1.0) < 0.6

        CASE ACE:
            // Strategic warps for flanking and ambush
            longRange = Distance3D(currentPos, targetPos) > 200.0
            RETURN (tacticalAdvantage > 0.2 OR longRange) AND Random(0.0, 1.0) < 0.8

        CASE LEGEND:
            // Master-level warp timing and prediction
            complexManeuver = ShouldUseWarpForComplexManeuver(currentPos, targetPos)
            RETURN (tacticalAdvantage > 0.1 OR complexManeuver) AND Random(0.0, 1.0) < 0.95

    RETURN false
END FUNCTION
```

### Difficulty-Based Warp Behaviors
```pseudocode
STRUCTURE DifficultyWarpProfile:
    warpAwareness: Float        // 0.0 to 1.0
    warpTimingAccuracy: Float   // 0.0 to 1.0
    warpStrategicUsage: Float   // 0.0 to 1.0
    warpPredictionSkill: Float  // 0.0 to 1.0
    accidentalWarpChance: Float // 0.0 to 1.0
END STRUCTURE

FUNCTION GetWarpProfileForDifficulty(difficultyLevel):
    SWITCH difficultyLevel:
        CASE ROOKIE:
            RETURN DifficultyWarpProfile{
                warpAwareness: 0.2,
                warpTimingAccuracy: 0.1,
                warpStrategicUsage: 0.1,
                warpPredictionSkill: 0.1,
                accidentalWarpChance: 0.8
            }

        CASE VETERAN:
            RETURN DifficultyWarpProfile{
                warpAwareness: 0.6,
                warpTimingAccuracy: 0.5,
                warpStrategicUsage: 0.4,
                warpPredictionSkill: 0.4,
                accidentalWarpChance: 0.4
            }

        CASE ACE:
            RETURN DifficultyWarpProfile{
                warpAwareness: 0.9,
                warpTimingAccuracy: 0.8,
                warpStrategicUsage: 0.8,
                warpPredictionSkill: 0.8,
                accidentalWarpChance: 0.1
            }

        CASE LEGEND:
            RETURN DifficultyWarpProfile{
                warpAwareness: 0.98,
                warpTimingAccuracy: 0.95,
                warpStrategicUsage: 0.95,
                warpPredictionSkill: 0.95,
                accidentalWarpChance: 0.02
            }
END FUNCTION
```

### Tactical Warp Maneuvers
```pseudocode
FUNCTION ExecuteFlankingWarp(currentPos, targetPos):
    // Calculate flanking positions through warp zones
    targetDirection = Normalize(targetPos - currentPos)
    rightFlank = Cross(targetDirection, Vector3.Up)
    leftFlank = -rightFlank

    flankingPositions = Array<Vector3>()

    FOR EACH warpBoundary IN GetNearbyWarpBoundaries(currentPos):
        rightFlankPos = targetPos + rightFlank * flankingDistance
        leftFlankPos = targetPos + leftFlank * flankingDistance

        rightWarpExit = GetWarpExitPosition(warpBoundary, rightFlankPos)
        leftWarpExit = GetWarpExitPosition(warpBoundary, leftFlankPos)

        IF IsValidFlankingPosition(rightWarpExit, targetPos, currentPos):
            flankingPositions.Add(rightWarpExit)

        IF IsValidFlankingPosition(leftWarpExit, targetPos, currentPos):
            flankingPositions.Add(leftWarpExit)

    // Select best flanking position
    bestPosition = currentPos
    bestScore = -1.0

    FOR EACH position IN flankingPositions:
        score = EvaluateFlankingScore(position, targetPos, currentPos)
        IF score > bestScore:
            bestScore = score
            bestPosition = position

    RETURN bestPosition
END FUNCTION

FUNCTION ExecuteAmbushWarp(currentPos, targetPos):
    // Position for surprise attack through warp
    ambushRadius = 100.0
    ambushCandidates = Array<Vector3>()

    FOR i = 0 TO 8:  // 8 cardinal directions
        angle = i * 45.0
        direction = Vector3(COS(angle), 0, SIN(angle))
        ambushPos = targetPos + direction * ambushRadius

        warpPath = FindBestWarpPath(currentPos, ambushPos)
        IF warpPath.isValid AND warpPath.providesConcealment:
            ambushCandidates.Add(ambushPos)

    // Select ambush position with best tactical advantage
    bestAmbushPos = SelectBestAmbushPosition(ambushCandidates, targetPos)

    RETURN bestAmbushPos
END FUNCTION

FUNCTION PredictEnemyWarpMovement(enemyPos, enemyVelocity):
    // Predict where enemy might warp based on movement patterns
    predictedPositions = Array<Vector3>()

    // Extrapolate movement trajectory
    futurePos = enemyPos + enemyVelocity * predictionTime

    // Check if enemy is near warp boundaries
    IF IsNearWarpBoundary(enemyPos, warpDetectionRange):
        nearbyBoundaries = GetNearbyWarpBoundaries(enemyPos)

        FOR EACH boundary IN nearbyBoundaries:
            exitPos = GetCorrespondingExit(boundary)

            // Factor in enemy behavior patterns
            warpProbability = CalculateWarpProbability(enemyPos, futurePos, boundary)

            IF warpProbability > 0.5:
                predictedPositions.Add(exitPos)

    RETURN predictedPositions
END FUNCTION
```

### Hierarchical Pathfinding for Large-Scale Navigation
```pseudocode
STRUCTURE NavigationCluster:
    bounds: BoundingBox
    entrances: Array<Vector3>
    internalPaths: PathNetwork
    riskLevel: Float
END STRUCTURE

FUNCTION HierarchicalPathfind(start, goal):
    // Phase 1: High-level cluster path
    startCluster = FindCluster(start)
    goalCluster = FindCluster(goal)

    clusterPath = FindClusterPath(startCluster, goalCluster)

    // Phase 2: Detailed path within clusters
    detailedPath = Array<Vector3>()

    FOR i = 0 TO clusterPath.Length - 1:
        clusterStart = IF i == 0 THEN start ELSE clusterPath[i].entrance
        clusterGoal = IF i == clusterPath.Length-1 THEN goal ELSE clusterPath[i+1].entrance

        localPath = FindPath3D(clusterStart, clusterGoal, clusterPath[i].obstacles)
        detailedPath.Append(localPath)

    // Phase 3: Path smoothing and optimization
    optimizedPath = SmoothPath3D(detailedPath)

    RETURN optimizedPath
END FUNCTION

FUNCTION SmoothPath3D(rawPath):
    smoothedPath = Array<Vector3>()
    i = 0

    WHILE i < rawPath.Length:
        smoothedPath.Add(rawPath[i])

        // Look ahead for line-of-sight optimization
        j = i + 1
        WHILE j < rawPath.Length:
            IF HasClearLineOfSight3D(rawPath[i], rawPath[j]):
                j++
            ELSE:
                BREAK

        i = j - 1

    RETURN smoothedPath
END FUNCTION
```

## Threat Assessment and Avoidance

### Dynamic Threat Field Generation
```pseudocode
STRUCTURE ThreatField:
    grid: 3DArray<Float>
    resolution: Float
    bounds: BoundingBox
    lastUpdate: Timestamp
END STRUCTURE

FUNCTION UpdateThreatField(threatField):
    threatField.grid.Clear()

    // Enemy threats
    FOR EACH enemy IN visibleEnemies:
        weaponRange = enemy.GetWeaponRange()
        dangerRadius = weaponRange * 1.2

        FOR EACH cell IN threatField.GetCellsInRadius(enemy.position, dangerRadius):
            distance = Distance3D(cell.position, enemy.position)

            // Threat decreases with distance
            threatValue = enemy.GetDangerRating() * (1.0 - distance / dangerRadius)

            // Line of sight check
            IF HasLineOfSight(enemy.position, cell.position):
                threatValue *= 1.5

            threatField.SetThreat(cell, Max(threatField.GetThreat(cell), threatValue))

    // Environmental hazards
    FOR EACH asteroid IN nearbyAsteroids:
        IF asteroid.IsMoving():
            velocity = asteroid.GetVelocity()
            predictedPath = PredictAsteroidPath(asteroid, 5.0) // 5 seconds ahead

            FOR EACH point IN predictedPath:
                dangerRadius = asteroid.GetRadius() * 2.0
                FOR EACH cell IN threatField.GetCellsInRadius(point, dangerRadius):
                    distance = Distance3D(cell.position, point)
                    threatValue = 0.8 * (1.0 - distance / dangerRadius)
                    threatField.AddThreat(cell, threatValue)

    // Explosion prediction
    FOR EACH projectile IN incomingProjectiles:
        impactPoint = PredictImpact(projectile)
        explosionRadius = projectile.GetExplosionRadius()

        FOR EACH cell IN threatField.GetCellsInRadius(impactPoint, explosionRadius):
            distance = Distance3D(cell.position, impactPoint)
            threatValue = 1.0 * (1.0 - distance / explosionRadius)
            threatField.AddThreat(cell, threatValue)

    threatField.lastUpdate = CurrentTime()
END FUNCTION

FUNCTION FindSafePath(start, goal, threatField):
    // Modified A* that considers threat levels
    FUNCTION ThreatAwareHeuristic(node, target):
        baseHeuristic = Distance3D(node.position, target.position)
        threatPenalty = threatField.GetThreat(node.position) * 100.0
        RETURN baseHeuristic + threatPenalty

    FUNCTION ThreatAwareCost(nodeA, nodeB):
        baseCost = Distance3D(nodeA.position, nodeB.position)
        avgThreat = (threatField.GetThreat(nodeA.position) + threatField.GetThreat(nodeB.position)) * 0.5
        threatCost = avgThreat * 50.0
        RETURN baseCost + threatCost

    RETURN ModifiedAStar(start, goal, ThreatAwareHeuristic, ThreatAwareCost)
END FUNCTION
```

## Target Selection and Prioritization

### Multi-Criteria Target Evaluation
```pseudocode
STRUCTURE TargetCandidate:
    entity: GameObject
    priority: Float
    lastEvaluation: Timestamp
    trackingDuration: Float
END STRUCTURE

FUNCTION EvaluateTarget(target):
    score = 0.0

    // 1. Threat Assessment (40% weight)
    threatScore = CalculateIncomingThreat(target) * 0.4

    // 2. Opportunity Assessment (25% weight)
    distance = Distance3D(selfPosition, target.position)
    opportunityScore = CalculateHitProbability(target) * 0.25

    // 3. Strategic Value (20% weight)
    strategicScore = CalculateStrategicValue(target) * 0.20

    // 4. Resource Efficiency (15% weight)
    ammoEfficiency = CalculateAmmoEfficiency(target) * 0.15

    totalScore = threatScore + opportunityScore + strategicScore + ammoEfficiency

    // Apply difficulty modifiers
    totalScore *= difficultySettings.targetingAccuracy

    // Add some randomness for human-like behavior
    IF difficultyLevel < ACE:
        randomFactor = Random(0.9, 1.1)
        totalScore *= randomFactor

    RETURN totalScore
END FUNCTION

FUNCTION CalculateHitProbability(target):
    distance = Distance3D(selfPosition, target.position)
    targetVelocity = target.GetVelocity()
    relativeVelocity = Magnitude(targetVelocity - selfVelocity)

    // Base probability decreases with distance
    distanceFactor = 1.0 - (distance / maxWeaponRange)

    // Harder to hit fast-moving targets
    velocityFactor = 1.0 - (relativeVelocity / maxTrackingSpeed)

    // Consider target's evasion patterns
    evasionFactor = 1.0 - target.GetEvasiveManeuverRating()

    // Line of sight and obstruction
    obstructionFactor = CalculateObstructionFactor(selfPosition, target.position)

    hitProbability = distanceFactor * velocityFactor * evasionFactor * obstructionFactor

    RETURN Clamp(hitProbability, 0.0, 1.0)
END FUNCTION

FUNCTION CalculateStrategicValue(target):
    value = 0.0

    // Target type importance
    SWITCH target.type:
        CASE ENEMY_FIGHTER:
            value += 0.6
        CASE ENEMY_BOMBER:
            value += 0.8
        CASE ENEMY_SUPPORT:
            value += 0.4
        CASE POWER_UP_CARRIER:
            value += 0.9

    // Health consideration - wounded targets are easier
    healthRatio = target.health / target.maxHealth
    value += (1.0 - healthRatio) * 0.3

    // Positional advantage
    IF IsInAdvantageousPosition(target):
        value += 0.2

    // Team coordination bonus
    IF IsTargetedByAllies(target):
        value += 0.15

    RETURN value
END FUNCTION
```

## Tactical Positioning Strategies

### Cover-Based Positioning System
```pseudocode
STRUCTURE CoverPoint:
    position: Vector3
    normal: Vector3
    coverRating: Float
    lastUsed: Timestamp
    canShootFrom: Array<Vector3>
END STRUCTURE

FUNCTION FindOptimalCoverPosition(threats):
    coverCandidates = Array<CoverPoint>()

    // Scan for asteroid cover points
    FOR EACH asteroid IN nearbyAsteroids:
        coverPoints = GenerateCoverPoints(asteroid)
        FOR EACH point IN coverPoints:
            IF IsValidCoverPoint(point, threats):
                coverCandidates.Add(point)

    // Evaluate cover points
    bestCover = null
    bestScore = -1.0

    FOR EACH cover IN coverCandidates:
        score = EvaluateCoverPoint(cover, threats)
        IF score > bestScore:
            bestScore = score
            bestCover = cover

    RETURN bestCover
END FUNCTION

FUNCTION EvaluateCoverPoint(coverPoint, threats):
    score = 0.0

    // Protection value
    protectionScore = 0.0
    FOR EACH threat IN threats:
        IF IsProtectedFrom(coverPoint, threat):
            protectionScore += threat.dangerRating

    // Shooting opportunities
    shootingScore = 0.0
    FOR EACH shootPosition IN coverPoint.canShootFrom:
        visibleEnemies = GetVisibleEnemies(shootPosition)
        shootingScore += visibleEnemies.Count * 0.1

    // Mobility and escape routes
    mobilityScore = CountEscapeRoutes(coverPoint) * 0.1

    // Distance penalty (prefer nearby cover)
    distance = Distance3D(selfPosition, coverPoint.position)
    distancePenalty = distance / maxMovementRange

    score = protectionScore + shootingScore + mobilityScore - distancePenalty

    // Avoid recently used positions for unpredictability
    timeSinceUsed = CurrentTime() - coverPoint.lastUsed
    IF timeSinceUsed < 10.0:
        score *= 0.5

    RETURN score
END FUNCTION

FUNCTION CalculateFlankingPosition(target):
    targetPosition = target.position
    targetFacing = target.GetFacingDirection()

    // Calculate positions to the sides and behind target
    rightFlank = targetPosition + Cross(targetFacing, Vector3.Up) * flankingDistance
    leftFlank = targetPosition - Cross(targetFacing, Vector3.Up) * flankingDistance
    behindTarget = targetPosition - targetFacing * flankingDistance

    flankingCandidates = [rightFlank, leftFlank, behindTarget]

    bestPosition = null
    bestScore = -1.0

    FOR EACH position IN flankingCandidates:
        IF IsPositionAccessible(position):
            score = EvaluateFlankingPosition(position, target)
            IF score > bestScore:
                bestScore = score
                bestPosition = position

    RETURN bestPosition
END FUNCTION
```

## Resource Management

### Intelligent Ammo and Health Conservation
```pseudocode
STRUCTURE ResourceState:
    currentAmmo: Integer
    maxAmmo: Integer
    currentHealth: Float
    maxHealth: Float
    nearbyPowerups: Array<Powerup>
    estimatedCombatDuration: Float
END STRUCTURE

FUNCTION ShouldEngageTarget(target, resources):
    // Calculate expected ammo consumption
    expectedShots = CalculateExpectedShots(target)
    ammoAfterEngagement = resources.currentAmmo - expectedShots

    // Check if we have enough ammo for this fight and future threats
    ammoBuffer = CalculateRequiredAmmoBuffer()

    IF ammoAfterEngagement < ammoBuffer:
        // Look for nearby ammo powerups
        nearestAmmo = FindNearestPowerup(AMMO_TYPE)
        IF nearestAmmo != null AND Distance3D(selfPosition, nearestAmmo.position) < seekRadius:
            RETURN true // We can resupply nearby
        ELSE:
            RETURN false // Conserve ammo

    // Health consideration
    expectedDamage = CalculateExpectedDamageReceived(target)
    healthAfterFight = resources.currentHealth - expectedDamage

    IF healthAfterFight < criticalHealthThreshold:
        nearestHealth = FindNearestPowerup(HEALTH_TYPE)
        IF nearestHealth == null OR Distance3D(selfPosition, nearestHealth.position) > seekRadius:
            RETURN false // Too risky without health backup

    RETURN true
END FUNCTION

FUNCTION CalculateExpectedShots(target):
    baseAccuracy = GetWeaponAccuracy()
    targetDifficulty = CalculateTargetDifficulty(target)

    adjustedAccuracy = baseAccuracy * (1.0 - targetDifficulty)
    expectedHits = target.health / GetWeaponDamage()

    expectedShots = expectedHits / adjustedAccuracy

    // Add safety margin
    RETURN expectedShots * 1.3
END FUNCTION

FUNCTION PrioritizePowerups():
    powerupPriorities = Map<Powerup, Float>()

    FOR EACH powerup IN visiblePowerups:
        priority = 0.0

        SWITCH powerup.type:
            CASE HEALTH:
                healthRatio = currentHealth / maxHealth
                priority = (1.0 - healthRatio) * 1.0

            CASE AMMO:
                ammoRatio = currentAmmo / maxAmmo
                priority = (1.0 - ammoRatio) * 0.8

            CASE SHIELD:
                priority = IF hasShield THEN 0.2 ELSE 0.6

            CASE WEAPON_UPGRADE:
                priority = 0.4

        // Distance penalty
        distance = Distance3D(selfPosition, powerup.position)
        priority *= (1.0 - distance / maxSeekDistance)

        // Risk assessment
        pathRisk = CalculatePathRisk(selfPosition, powerup.position)
        priority *= (1.0 - pathRisk)

        powerupPriorities[powerup] = priority

    RETURN SortByPriority(powerupPriorities)
END FUNCTION
```

This spatial reasoning system provides comprehensive 3D navigation, threat assessment, tactical positioning, and resource management capabilities for intelligent AI behavior in the asteroid environment.