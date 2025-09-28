# AI Navigation with Looping Zone Awareness
## Hive Asteroids Royale 3D - SPARC Methodology

### Document Information
- **Version**: 2.0.0
- **Date**: 2025-09-28
- **Author**: SPARC Pseudocode Agent
- **Status**: AI Navigation Specification for Looping Zones

## 1. AI Zone Navigation Architecture

### 1.1 Enhanced AI Controller with Warp Awareness

```
ALGORITHM: AIControllerWithLoopingZones
INPUT: none
OUTPUT: AI behavior adapted for looping zone mechanics

DATA STRUCTURES:
    AINavigationState: ENUM {
        STANDARD_MOVEMENT,
        WARP_CONSIDERATION,
        WARP_EXECUTION,
        ZONE_DAMAGE_EVASION,
        EMERGENCY_ESCAPE
    }

    TacticalContext: STRUCT {
        nearestEnemy: PlayerController,
        enemyDistance: Float,
        combatStatus: CombatStatus,
        healthPercentage: Float,
        weaponAmmo: Float,
        powerUpNearby: PowerUp
    }

    WarpPath: STRUCT {
        sourcePortal: WarpPortal,
        destinationPortal: WarpPortal,
        totalCost: Float,
        tacticalAdvantage: Float,
        usesWarp: Boolean,
        pathSegments: Array<Vector3>
    }

CONSTANTS:
    AI_WARP_COOLDOWN = 2.0               // Seconds between AI warp attempts
    AI_WARP_COST_PENALTY = 50.0          // Additional cost for warp consideration
    AI_FLANKING_BONUS = 0.7              // Reduce cost for flanking maneuvers
    AI_ESCAPE_BONUS = 0.6                // Reduce cost for escape warps
    TACTICAL_WARP_THRESHOLD = 0.8        // When to consider tactical warps
    EMERGENCY_HEALTH_THRESHOLD = 0.3     // Health level for emergency behaviors

GLOBAL VARIABLES:
    currentNavigationState: AINavigationState = STANDARD_MOVEMENT
    aiWarpCooldowns: Map<AIAgent, Float>
    tacticalEvaluations: Map<AIAgent, TacticalContext>
    activeWarpPlans: Map<AIAgent, WarpPath>

BEGIN AIControllerWithLoopingZones
    CALL InitializeAIZoneAwareness()

    WHILE gameActive DO
        FOR EACH aiAgent IN activeAIAgents DO
            CALL UpdateTacticalContext(aiAgent)
            CALL EvaluateNavigationOptions(aiAgent)
            CALL ExecuteNavigationDecision(aiAgent)
        END FOR

        WAIT FOR next AI update cycle
    END WHILE
END

SUBROUTINE: UpdateTacticalContext
INPUT: aiAgent (AIController)
OUTPUT: tactical context updated for decision making

BEGIN
    context = TacticalContext()

    // Assess threat level
    context.nearestEnemy = FindNearestEnemy(aiAgent.position)
    IF context.nearestEnemy != NULL THEN
        context.enemyDistance = Distance(aiAgent.position, context.nearestEnemy.position)
        context.combatStatus = DetermineCombatStatus(aiAgent, context.nearestEnemy)
    ELSE
        context.combatStatus = PEACEFUL
    END IF

    // Assess resources
    context.healthPercentage = aiAgent.GetHealthPercentage()
    context.weaponAmmo = aiAgent.GetAmmoPercentage()
    context.powerUpNearby = FindNearestPowerUp(aiAgent.position, 100.0)

    tacticalEvaluations[aiAgent] = context
END
```

### 1.2 Warp Path Calculation and Evaluation

```
ALGORITHM: EvaluateNavigationOptions
INPUT: aiAgent (AIController)
OUTPUT: optimal navigation strategy selected

BEGIN
    context = tacticalEvaluations[aiAgent]
    currentTime = GetCurrentTime()

    // Check if AI can use warp portals
    canWarp = TRUE
    IF aiWarpCooldowns.contains(aiAgent) THEN
        IF currentTime - aiWarpCooldowns[aiAgent] < AI_WARP_COOLDOWN THEN
            canWarp = FALSE
        END IF
    END IF

    // Check zone state
    IF zoneController.GetCurrentState() != STATIC THEN
        canWarp = FALSE
    END IF

    // Generate navigation options
    directPath = CalculateDirectPath(aiAgent)
    warpPaths = []

    IF canWarp THEN
        warpPaths = GenerateWarpPaths(aiAgent, context)
    END IF

    // Select optimal strategy
    optimalPath = SelectOptimalNavigationStrategy(aiAgent, directPath, warpPaths, context)
    activeWarpPlans[aiAgent] = optimalPath

    // Update AI state
    IF optimalPath.usesWarp THEN
        currentNavigationState = WARP_CONSIDERATION
    ELSE
        currentNavigationState = STANDARD_MOVEMENT
    END IF
END

ALGORITHM: GenerateWarpPaths
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: Array of evaluated warp path options

BEGIN
    warpPaths = []
    targetPosition = DetermineTargetPosition(aiAgent, context)

    FOR EACH portal IN zoneController.GetActivePortals() DO
        // Calculate warp-assisted path
        pathToPortal = CalculatePathDistance(aiAgent.position, portal.position)
        oppositePortal = portal.GetOppositePortal()
        pathFromOpposite = CalculatePathDistance(oppositePortal.position, targetPosition)

        // Base cost calculation
        totalPathCost = pathToPortal + pathFromOpposite + AI_WARP_COST_PENALTY

        // Calculate tactical advantage
        tacticalAdvantage = EvaluateTacticalAdvantage(aiAgent, context, oppositePortal)

        // Apply tactical modifiers
        adjustedCost = ApplyTacticalModifiers(totalPathCost, tacticalAdvantage, context)

        warpPath = WarpPath {
            sourcePortal: portal,
            destinationPortal: oppositePortal,
            totalCost: adjustedCost,
            tacticalAdvantage: tacticalAdvantage,
            usesWarp: TRUE,
            pathSegments: [aiAgent.position, portal.position, oppositePortal.position, targetPosition]
        }

        warpPaths.append(warpPath)
    END FOR

    RETURN warpPaths
END

ALGORITHM: EvaluateTacticalAdvantage
INPUT: aiAgent (AIController), context (TacticalContext), destinationPortal (WarpPortal)
OUTPUT: Float representing tactical advantage (0.0 to 1.0)

BEGIN
    advantage = 0.0

    // Flanking advantage
    IF context.nearestEnemy != NULL THEN
        // Calculate angle difference for flanking
        currentAngle = CalculateAngleToEnemy(aiAgent.position, context.nearestEnemy.position)
        warpAngle = CalculateAngleToEnemy(destinationPortal.position, context.nearestEnemy.position)
        angleDifference = Abs(currentAngle - warpAngle)

        IF angleDifference > 90.0 THEN  // Flanking maneuver
            advantage += 0.4
        END IF

        // Distance advantage
        currentDistance = Distance(aiAgent.position, context.nearestEnemy.position)
        warpDistance = Distance(destinationPortal.position, context.nearestEnemy.position)

        IF context.combatStatus = RETREATING AND warpDistance > currentDistance THEN
            advantage += 0.3  // Escape advantage
        ELSE IF context.combatStatus = AGGRESSIVE AND warpDistance < currentDistance THEN
            advantage += 0.2  // Closing distance advantage
        END IF
    END IF

    // Power-up acquisition advantage
    IF context.powerUpNearby != NULL THEN
        powerUpDistance = Distance(destinationPortal.position, context.powerUpNearby.position)
        IF powerUpDistance < 50.0 THEN
            advantage += 0.2
        END IF
    END IF

    // Zone positioning advantage
    zoneCenter = zoneController.GetCurrentCenter()
    currentZoneDistance = Distance(aiAgent.position, zoneCenter)
    warpZoneDistance = Distance(destinationPortal.position, zoneCenter)

    IF warpZoneDistance < currentZoneDistance THEN
        advantage += 0.1  // Better zone positioning
    END IF

    RETURN Clamp(advantage, 0.0, 1.0)
END

ALGORITHM: ApplyTacticalModifiers
INPUT: baseCost (Float), tacticalAdvantage (Float), context (TacticalContext)
OUTPUT: Float representing adjusted path cost

BEGIN
    adjustedCost = baseCost

    // Apply tactical advantage discount
    advantageDiscount = tacticalAdvantage * 0.5
    adjustedCost = adjustedCost * (1.0 - advantageDiscount)

    // Combat situation modifiers
    SWITCH context.combatStatus
        CASE AGGRESSIVE:
            IF tacticalAdvantage > 0.3 THEN
                adjustedCost *= AI_FLANKING_BONUS
            END IF

        CASE RETREATING:
            adjustedCost *= AI_ESCAPE_BONUS

        CASE DEFENSIVE:
            // Slight penalty for repositioning when defending
            adjustedCost *= 1.1

        CASE PEACEFUL:
            // No combat modifiers
            BREAK
    END SWITCH

    // Health-based modifiers
    IF context.healthPercentage < EMERGENCY_HEALTH_THRESHOLD THEN
        // Desperate measures - reduce warp cost for escape
        adjustedCost *= 0.5
    ELSE IF context.healthPercentage > 0.8 THEN
        // Confident - can afford tactical warps
        adjustedCost *= 0.9
    END IF

    // Ammo considerations
    IF context.weaponAmmo < 0.2 THEN
        // Low ammo - prefer escape or repositioning
        adjustedCost *= 0.8
    END IF

    RETURN adjustedCost
END
```

### 1.3 Navigation Execution and Warp Handling

```
ALGORITHM: ExecuteNavigationDecision
INPUT: aiAgent (AIController)
OUTPUT: AI movement and actions executed

BEGIN
    plannedPath = activeWarpPlans[aiAgent]
    context = tacticalEvaluations[aiAgent]

    // Check for emergency overrides
    IF RequiresEmergencyResponse(aiAgent, context) THEN
        CALL ExecuteEmergencyNavigation(aiAgent, context)
        RETURN
    END IF

    // Execute planned navigation
    IF plannedPath.usesWarp THEN
        CALL ExecuteWarpNavigation(aiAgent, plannedPath)
    ELSE
        CALL ExecuteStandardNavigation(aiAgent, plannedPath)
    END IF

    // Post-navigation updates
    CALL UpdateAIBehaviorState(aiAgent, context)
END

ALGORITHM: ExecuteWarpNavigation
INPUT: aiAgent (AIController), warpPath (WarpPath)
OUTPUT: AI executes warp-based navigation

BEGIN
    currentNavigationState = WARP_EXECUTION

    // Navigate to source portal
    IF NOT HasReachedPosition(aiAgent.position, warpPath.sourcePortal.position, 10.0) THEN
        CALL MoveToPosition(aiAgent, warpPath.sourcePortal.position)
        RETURN
    END IF

    // Execute warp transition
    IF CanExecuteWarp(aiAgent, warpPath.sourcePortal) THEN
        CALL TriggerAIWarp(aiAgent, warpPath.sourcePortal)
        aiWarpCooldowns[aiAgent] = GetCurrentTime()

        // Update target after warp
        newTarget = warpPath.pathSegments[warpPath.pathSegments.length - 1]
        CALL SetNavigationTarget(aiAgent, newTarget)

        currentNavigationState = STANDARD_MOVEMENT
    ELSE
        // Warp failed - fallback to direct path
        CALL ExecuteStandardNavigation(aiAgent, CalculateDirectPath(aiAgent))
    END IF
END

ALGORITHM: RequiresEmergencyResponse
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: Boolean indicating if emergency action needed

BEGIN
    // Health emergency
    IF context.healthPercentage < EMERGENCY_HEALTH_THRESHOLD THEN
        RETURN TRUE
    END IF

    // Zone damage emergency
    IF zoneController.GetCurrentState() = SHRINKING THEN
        distanceFromCenter = Distance(aiAgent.position, zoneController.GetCurrentCenter())
        currentRadius = zoneController.GetCurrentRadius()

        IF distanceFromCenter > currentRadius THEN
            RETURN TRUE  // Taking zone damage
        ELSE IF distanceFromCenter > (currentRadius * 0.9) THEN
            RETURN TRUE  // Very close to danger zone
        END IF
    END IF

    // Overwhelming enemy force
    IF context.nearestEnemy != NULL AND context.enemyDistance < 20.0 THEN
        IF context.weaponAmmo < 0.1 AND context.healthPercentage < 0.5 THEN
            RETURN TRUE
        END IF
    END IF

    RETURN FALSE
END

ALGORITHM: ExecuteEmergencyNavigation
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: emergency navigation executed

BEGIN
    currentNavigationState = EMERGENCY_ESCAPE

    // Priority 1: Escape zone damage
    IF zoneController.GetCurrentState() = SHRINKING THEN
        CALL ExecuteZoneDamageEvasion(aiAgent)
        RETURN
    END IF

    // Priority 2: Emergency health situation
    IF context.healthPercentage < EMERGENCY_HEALTH_THRESHOLD THEN
        // Look for health power-ups
        healthPowerUp = FindNearestHealthPowerUp(aiAgent.position, 200.0)
        IF healthPowerUp != NULL THEN
            CALL SetNavigationTarget(aiAgent, healthPowerUp.position)
        ELSE
            // Retreat to safe area
            safePosition = FindSafestPosition(aiAgent.position)
            CALL SetNavigationTarget(aiAgent, safePosition)
        END IF
        RETURN
    END IF

    // Priority 3: Combat emergency
    IF context.nearestEnemy != NULL AND context.enemyDistance < 20.0 THEN
        // Try emergency warp if available
        IF CanUseEmergencyWarp(aiAgent) THEN
            emergencyPortal = FindBestEscapePortal(aiAgent.position, context.nearestEnemy.position)
            IF emergencyPortal != NULL THEN
                CALL TriggerAIWarp(aiAgent, emergencyPortal)
                aiWarpCooldowns[aiAgent] = GetCurrentTime()
            END IF
        ELSE
            // Standard evasion
            evasionVector = CalculateEvasionVector(aiAgent.position, context.nearestEnemy.position)
            CALL SetNavigationTarget(aiAgent, aiAgent.position + evasionVector * 100.0)
        END IF
    END IF
END
```

### 1.4 Zone Damage Avoidance

```
ALGORITHM: ExecuteZoneDamageEvasion
INPUT: aiAgent (AIController)
OUTPUT: AI takes optimal action to avoid zone damage

BEGIN
    zoneCenter = zoneController.GetCurrentCenter()
    currentRadius = zoneController.GetCurrentRadius()
    distanceFromCenter = Distance(aiAgent.position, zoneCenter)

    // Calculate escape urgency
    urgencyLevel = CalculateEscapeUrgency(distanceFromCenter, currentRadius)

    SWITCH urgencyLevel
        CASE CRITICAL:
            // Taking damage - immediate action required
            CALL ExecuteCriticalZoneEscape(aiAgent, zoneCenter, currentRadius)

        CASE HIGH:
            // Very close to danger zone
            CALL ExecuteUrgentZoneRepositioning(aiAgent, zoneCenter, currentRadius)

        CASE MEDIUM:
            // Proactive movement toward safety
            CALL ExecuteProactiveZoneNavigation(aiAgent, zoneCenter, currentRadius)

        CASE LOW:
            // Continue normal operations with zone awareness
            CALL MaintainZoneAwareness(aiAgent, zoneCenter, currentRadius)
    END SWITCH
END

ALGORITHM: CalculateEscapeUrgency
INPUT: distanceFromCenter (Float), currentRadius (Float)
OUTPUT: UrgencyLevel for zone escape

BEGIN
    IF distanceFromCenter > currentRadius THEN
        RETURN CRITICAL  // Already taking damage
    ELSE IF distanceFromCenter > (currentRadius * 0.95) THEN
        RETURN HIGH      // Very close to boundary
    ELSE IF distanceFromCenter > (currentRadius * 0.85) THEN
        RETURN MEDIUM    // Getting close to boundary
    ELSE
        RETURN LOW       // Safe distance from boundary
    END IF
END

ALGORITHM: ExecuteCriticalZoneEscape
INPUT: aiAgent (AIController), zoneCenter (Vector3), currentRadius (Float)
OUTPUT: immediate escape actions executed

BEGIN
    // Calculate direct escape vector
    escapeDirection = Normalize(zoneCenter - aiAgent.position)
    urgentTarget = zoneCenter + (escapeDirection * (currentRadius * 0.7))

    // Check for emergency warp options
    IF CanUseEmergencyWarp(aiAgent) THEN
        bestEscapePortal = FindPortalClosestToTarget(urgentTarget)
        IF bestEscapePortal != NULL THEN
            oppositePortal = bestEscapePortal.GetOppositePortal()
            portalToTargetDistance = Distance(oppositePortal.position, urgentTarget)

            // Use warp if it gets us significantly closer to safety
            IF portalToTargetDistance < (currentRadius * 0.5) THEN
                CALL TriggerAIWarp(aiAgent, bestEscapePortal)
                aiWarpCooldowns[aiAgent] = GetCurrentTime()
                RETURN
            END IF
        END IF
    END IF

    // Standard urgent movement
    CALL SetNavigationTarget(aiAgent, urgentTarget)
    CALL SetMovementPriority(aiAgent, MAXIMUM_PRIORITY)

    // Use emergency thrust if available
    IF aiAgent.HasEmergencyThrust() THEN
        CALL ActivateEmergencyThrust(aiAgent)
    END IF

    // Disable combat behavior temporarily
    CALL DisableCombatBehavior(aiAgent, 5.0)  // 5 seconds focus on escape
END

ALGORITHM: FindBestEscapePortal
INPUT: currentPosition (Vector3), threatPosition (Vector3)
OUTPUT: WarpPortal best suited for escape, or NULL

BEGIN
    bestPortal = NULL
    bestScore = -1.0

    FOR EACH portal IN zoneController.GetActivePortals() DO
        oppositePortal = portal.GetOppositePortal()

        // Score based on distance from threat
        threatDistance = Distance(oppositePortal.position, threatPosition)
        distanceScore = Clamp(threatDistance / 200.0, 0.0, 1.0)

        // Score based on zone safety
        zoneCenter = zoneController.GetCurrentCenter()
        zoneDistance = Distance(oppositePortal.position, zoneCenter)
        currentRadius = zoneController.GetCurrentRadius()
        safetyScore = 1.0 - (zoneDistance / currentRadius)

        // Combined score
        totalScore = (distanceScore * 0.6) + (safetyScore * 0.4)

        IF totalScore > bestScore THEN
            bestScore = totalScore
            bestPortal = portal
        END IF
    END FOR

    RETURN bestPortal
END

ALGORITHM: CanUseEmergencyWarp
INPUT: aiAgent (AIController)
OUTPUT: Boolean indicating if emergency warp is available

BEGIN
    currentTime = GetCurrentTime()

    // Check cooldown (reduced for emergencies)
    IF aiWarpCooldowns.contains(aiAgent) THEN
        emergencyCooldown = AI_WARP_COOLDOWN * 0.5  // Half normal cooldown
        IF currentTime - aiWarpCooldowns[aiAgent] < emergencyCooldown THEN
            RETURN FALSE
        END IF
    END IF

    // Check zone state
    IF zoneController.GetCurrentState() != STATIC THEN
        RETURN FALSE
    END IF

    // Check if any portals are active
    activePortals = zoneController.GetActivePortals()
    RETURN activePortals.length > 0
END
```

### 1.5 Advanced AI Tactical Behaviors

```
ALGORITHM: AdvancedTacticalWarpUsage
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: sophisticated warp tactics executed

BEGIN
    // Ambush positioning
    IF ShouldSetupAmbush(aiAgent, context) THEN
        CALL ExecuteAmbushWarp(aiAgent, context)
        RETURN
    END IF

    // Coordinated team warps (for team-based AI)
    IF HasTeammates(aiAgent) AND ShouldCoordinateWarp(aiAgent) THEN
        CALL ExecuteCoordinatedTeamWarp(aiAgent)
        RETURN
    END IF

    // Power-up denial tactics
    IF ShouldDenyPowerUp(aiAgent, context) THEN
        CALL ExecutePowerUpDenialWarp(aiAgent, context)
        RETURN
    END IF

    // Pursuit evasion
    IF ShouldEvadePursuit(aiAgent, context) THEN
        CALL ExecutePursuitEvasionWarp(aiAgent, context)
        RETURN
    END IF
END

ALGORITHM: ExecuteAmbushWarp
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: AI positions for ambush via warp

BEGIN
    target = context.nearestEnemy
    IF target = NULL THEN RETURN END IF

    // Predict enemy movement
    predictedPosition = PredictEnemyPosition(target, 3.0)  // 3 seconds ahead

    // Find portal that positions AI for ambush
    bestAmbushPortal = NULL
    bestAmbushScore = 0.0

    FOR EACH portal IN zoneController.GetActivePortals() DO
        oppositePortal = portal.GetOppositePortal()
        ambushPosition = oppositePortal.position

        // Score based on ambush effectiveness
        ambushAngle = CalculateAmbushAngle(ambushPosition, predictedPosition, target.velocity)
        distanceScore = CalculateOptimalAmbushDistance(ambushPosition, predictedPosition)
        coverScore = EvaluateAmbushCover(ambushPosition)

        totalScore = (ambushAngle * 0.4) + (distanceScore * 0.4) + (coverScore * 0.2)

        IF totalScore > bestAmbushScore THEN
            bestAmbushScore = totalScore
            bestAmbushPortal = portal
        END IF
    END FOR

    IF bestAmbushPortal != NULL AND bestAmbushScore > TACTICAL_WARP_THRESHOLD THEN
        CALL TriggerAIWarp(aiAgent, bestAmbushPortal)
        aiWarpCooldowns[aiAgent] = GetCurrentTime()

        // Set ambush behavior
        CALL SetBehaviorMode(aiAgent, AMBUSH_MODE)
        CALL SetAmbushTarget(aiAgent, predictedPosition)
    END IF
END

ALGORITHM: ExecutePursuitEvasionWarp
INPUT: aiAgent (AIController), context (TacticalContext)
OUTPUT: AI uses warp to break pursuit

BEGIN
    pursuer = context.nearestEnemy
    IF pursuer = NULL THEN RETURN END IF

    // Analyze pursuit pattern
    pursuitVector = Normalize(pursuer.velocity)
    pursuitSpeed = Magnitude(pursuer.velocity)

    // Find portal that maximizes pursuit break
    bestEvasionPortal = NULL
    bestEvasionScore = 0.0

    FOR EACH portal IN zoneController.GetActivePortals() DO
        oppositePortal = portal.GetOppositePortal()
        evasionPosition = oppositePortal.position

        // Score based on evasion effectiveness
        pursuitBreakScore = CalculatePursuitBreakEffectiveness(
            aiAgent.position, evasionPosition, pursuer.position, pursuitVector
        )

        obstructionScore = EvaluateObstructionBetweenPoints(
            evasionPosition, pursuer.position
        )

        escapeRouteScore = EvaluateEscapeRoutes(evasionPosition)

        totalScore = (pursuitBreakScore * 0.5) + (obstructionScore * 0.3) + (escapeRouteScore * 0.2)

        IF totalScore > bestEvasionScore THEN
            bestEvasionScore = totalScore
            bestEvasionPortal = portal
        END IF
    END FOR

    IF bestEvasionPortal != NULL AND bestEvasionScore > TACTICAL_WARP_THRESHOLD THEN
        CALL TriggerAIWarp(aiAgent, bestEvasionPortal)
        aiWarpCooldowns[aiAgent] = GetCurrentTime()

        // Set evasion behavior
        CALL SetBehaviorMode(aiAgent, EVASION_MODE)
        CALL InitializeEvasiveManeuvers(aiAgent)
    END IF
END

ALGORITHM: CalculatePursuitBreakEffectiveness
INPUT: currentPos (Vector3), warpPos (Vector3), pursuerPos (Vector3), pursuitVector (Vector3)
OUTPUT: Float score for pursuit break effectiveness

BEGIN
    // Calculate angular displacement
    currentPursuitAngle = CalculateAngle(pursuerPos, currentPos)
    warpPursuitAngle = CalculateAngle(pursuerPos, warpPos)
    angularDisplacement = Abs(currentPursuitAngle - warpPursuitAngle)

    angularScore = Clamp(angularDisplacement / 180.0, 0.0, 1.0)

    // Calculate distance advantage
    currentDistance = Distance(pursuerPos, currentPos)
    warpDistance = Distance(pursuerPos, warpPos)
    distanceAdvantage = (warpDistance - currentDistance) / currentDistance

    distanceScore = Clamp(distanceAdvantage, -0.5, 1.0) + 0.5

    // Check if warp goes against pursuit direction
    warpDirection = Normalize(warpPos - currentPos)
    pursuitAlignment = DotProduct(warpDirection, pursuitVector)
    directionScore = (1.0 - pursuitAlignment) * 0.5

    RETURN (angularScore * 0.4) + (distanceScore * 0.4) + (directionScore * 0.2)
END
```

## 2. Complexity Analysis for AI Navigation

### 2.1 Computational Complexity

```
ANALYSIS: AI Navigation with Looping Zones

Per-Frame AI Updates:
    - Tactical Context Update: O(n) where n = nearby entities
    - Direct Path Calculation: O(1)
    - Warp Path Generation: O(4) = O(1) for 4 portals
    - Tactical Evaluation: O(1) per path
    - Total per AI: O(n + 1) = O(n)

All AI Agents per Frame:
    - Total: O(m * n) where m = AI agents, n = nearby entities
    - Typical: O(16 * 10) = O(160) operations for 16 AI agents

Emergency Response:
    - Zone Escape Calculation: O(1)
    - Emergency Warp Evaluation: O(4) = O(1)
    - Portal Selection: O(4) = O(1)
    - Total: O(1) per emergency

Advanced Tactical Behaviors:
    - Ambush Position Calculation: O(4) for portal evaluation
    - Pursuit Evasion Analysis: O(4) for portal evaluation
    - Prediction Algorithms: O(1) per prediction
    - Total: O(1) per advanced behavior

Memory Complexity:
    - AI State Storage: O(m) where m = AI agents
    - Tactical Context: O(m) for all agents
    - Warp Cooldowns: O(m) for tracking
    - Total: O(m) additional memory
```

### 2.2 Performance Optimizations

```
ALGORITHM: OptimizedAIProcessing
INPUT: none
OUTPUT: AI processing distributed efficiently

DATA STRUCTURES:
    AIUpdateScheduler: STRUCT {
        updateQueue: PriorityQueue<AIAgent>,
        lastUpdateTimes: Map<AIAgent, Float>,
        updateIntervals: Map<AIAgent, Float>
    }

CONSTANTS:
    BASE_AI_UPDATE_INTERVAL = 0.2        // 5 FPS base update rate
    EMERGENCY_UPDATE_INTERVAL = 0.05     // 20 FPS for emergencies
    DISTANT_AI_UPDATE_INTERVAL = 0.5     // 2 FPS for distant AI

BEGIN
    // Stagger AI updates to prevent frame spikes
    FOR EACH aiAgent IN GetScheduledAIUpdates() DO
        updateInterval = CalculateOptimalUpdateInterval(aiAgent)

        IF ShouldUpdateAI(aiAgent, updateInterval) THEN
            CALL ProcessSingleAIUpdate(aiAgent)
            CALL ScheduleNextUpdate(aiAgent, updateInterval)
        END IF
    END FOR
END

ALGORITHM: CalculateOptimalUpdateInterval
INPUT: aiAgent (AIController)
OUTPUT: Float representing optimal update frequency

BEGIN
    baseInterval = BASE_AI_UPDATE_INTERVAL

    // Emergency situations require faster updates
    IF RequiresEmergencyResponse(aiAgent) THEN
        RETURN EMERGENCY_UPDATE_INTERVAL
    END IF

    // Distance-based optimization
    nearestPlayer = FindNearestPlayer(aiAgent.position)
    IF nearestPlayer != NULL THEN
        distance = Distance(aiAgent.position, nearestPlayer.position)

        IF distance > 200.0 THEN
            RETURN DISTANT_AI_UPDATE_INTERVAL
        ELSE IF distance > 100.0 THEN
            RETURN baseInterval * 1.5
        END IF
    END IF

    RETURN baseInterval
END
```

## Summary

This AI navigation system provides sophisticated zone awareness for AI agents in the looping zone environment:

**Key Features:**
- **Tactical Warp Usage**: AI can strategically use warp portals for flanking, escape, and repositioning
- **Emergency Response**: Prioritized response to zone damage and combat threats
- **Advanced Behaviors**: Ambush positioning, pursuit evasion, and coordinated tactics
- **Performance Optimization**: Adaptive update frequencies and computational efficiency

**Behavioral Intelligence:**
- Context-aware decision making based on health, ammo, and tactical situation
- Emergency override systems for critical situations
- Sophisticated path evaluation considering both direct and warp-assisted routes
- Predictive behaviors for ambush and evasion tactics

The system maintains O(1) complexity for core warp decisions while providing rich tactical behaviors that leverage the unique looping zone mechanics.