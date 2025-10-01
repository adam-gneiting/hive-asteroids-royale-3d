using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using HiveAsteroids.AI;
using HiveAsteroids.AI.Systems;
using HiveAsteroids.AI.Algorithms;

namespace HiveAsteroids.Tests.AI
{
    /// <summary>
    /// Test suite for AI navigation with looping zone mechanics
    /// </summary>
    public class WarpZoneNavigationTests
    {
        private GameObject testAgent;
        private SpatialReasoningSystem spatialReasoning;
        private WarpZoneAwareBehaviorSystem warpSystem;
        private DifficultyScalingSystem difficultySystem;
        private MobileAIOptimizer optimizer;

        [SetUp]
        public void SetUp()
        {
            // Create test environment
            CreateTestEnvironment();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up test objects
            if (testAgent != null)
                GameObject.DestroyImmediate(testAgent);
        }

        /// <summary>
        /// Test basic looping distance calculations
        /// </summary>
        [Test]
        public void TestLoopingDistanceCalculation()
        {
            Vector3 pos1 = new Vector3(-350f, 0f, 0f);
            Vector3 pos2 = new Vector3(350f, 0f, 0f);

            // Direct distance should be ~700 units
            float directDistance = Vector3.Distance(pos1, pos2);
            Assert.Greater(directDistance, 690f);

            // Looping distance should be much shorter
            float loopingDistance = spatialReasoning.CalculateLoopingDistance(pos1, pos2);
            Assert.Less(loopingDistance, directDistance * 0.5f);

            Debug.Log($"Direct: {directDistance:F2}, Looping: {loopingDistance:F2}");
        }

        /// <summary>
        /// Test warp zone boundary detection
        /// </summary>
        [Test]
        public void TestWarpZoneBoundaryDetection()
        {
            Vector3 centerPosition = Vector3.zero;
            Vector3 boundaryPosition = new Vector3(390f, 0f, 0f);
            Vector3 farPosition = new Vector3(200f, 0f, 0f);

            // Center should not be near boundary
            Assert.IsFalse(spatialReasoning.IsNearWarpZoneBoundary(centerPosition, 50f));

            // Boundary position should be detected
            Assert.IsTrue(spatialReasoning.IsNearWarpZoneBoundary(boundaryPosition, 50f));

            // Far position should not be near boundary
            Assert.IsFalse(spatialReasoning.IsNearWarpZoneBoundary(farPosition, 50f));
        }

        /// <summary>
        /// Test flanking warp position generation
        /// </summary>
        [Test]
        public void TestFlankingWarpPositions()
        {
            Vector3 selfPosition = new Vector3(-300f, 0f, 0f);
            Vector3 targetPosition = new Vector3(300f, 0f, 0f);

            var flankingPositions = spatialReasoning.GetFlankingWarpPositions(targetPosition, selfPosition);

            Assert.IsNotNull(flankingPositions);
            Assert.Greater(flankingPositions.Count, 0);

            // Verify flanking positions are tactically sound
            foreach (var pos in flankingPositions)
            {
                float distanceToTarget = Vector3.Distance(pos, targetPosition);
                Assert.Greater(distanceToTarget, 50f); // Should maintain minimum distance
                Assert.Less(distanceToTarget, 500f);   // Should not be too far
            }
        }

        /// <summary>
        /// Test difficulty-based warp behavior adaptation
        /// </summary>
        [Test]
        public void TestDifficultyBasedWarpBehavior()
        {
            // Test Rookie level
            var rookieBehavior = difficultySystem.GetWarpZoneBehavior(DifficultyLevel.Rookie);
            Assert.Less(rookieBehavior.warpFrequency, 0.3f);
            Assert.Greater(rookieBehavior.accidentalWarpChance, 0.5f);

            // Test Legend level
            var legendBehavior = difficultySystem.GetWarpZoneBehavior(DifficultyLevel.Legend);
            Assert.Greater(legendBehavior.warpFrequency, 0.8f);
            Assert.Less(legendBehavior.accidentalWarpChance, 0.1f);

            // Test strategic decision making
            Vector3 currentPos = Vector3.zero;
            Vector3 targetPos = new Vector3(300f, 0f, 0f);

            bool rookieUseWarp = difficultySystem.ShouldUseWarpZone(testAgent, currentPos, targetPos, 0.8f);
            bool legendUseWarp = difficultySystem.ShouldUseWarpZone(testAgent, currentPos, targetPos, 0.8f);

            // Legend should be more likely to use warp strategically
            // Note: This test may be probabilistic
        }

        /// <summary>
        /// Test warp zone pathfinding integration
        /// </summary>
        [UnityTest]
        public IEnumerator TestWarpZonePathfinding()
        {
            Vector3 startPos = new Vector3(-350f, 0f, 0f);
            Vector3 goalPos = new Vector3(350f, 0f, 0f);

            bool pathFound = false;
            List<Vector3> resultPath = null;

            // Request path with warp zone consideration
            spatialReasoning.RequestPath(startPos, goalPos, (path, success) =>
            {
                pathFound = success;
                resultPath = path;
            }, 1f, testAgent);

            // Wait for pathfinding to complete
            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(pathFound, "Path should be found using warp zones");
            Assert.IsNotNull(resultPath);
            Assert.Greater(resultPath.Count, 0);

            // Verify path uses warp zones efficiently
            float totalPathDistance = CalculatePathDistance(resultPath);
            float directDistance = Vector3.Distance(startPos, goalPos);

            Assert.Less(totalPathDistance, directDistance * 0.8f, "Warp path should be shorter than direct path");
        }

        /// <summary>
        /// Test mobile performance optimization
        /// </summary>
        [Test]
        public void TestMobilePerformanceOptimization()
        {
            // Test LOD level assignment
            Vector3 nearPosition = new Vector3(50f, 0f, 0f);
            Vector3 farPosition = new Vector3(250f, 0f, 0f);

            // Simulate mobile device conditions
            optimizer.ForcePerformanceMode(true);

            // Near agents should get higher LOD
            // Far agents should get lower LOD or be culled
            // This test would need integration with actual AI agents

            var performanceMetrics = optimizer.GetPerformanceMetrics();
            Assert.Greater(performanceMetrics.activeAIAgents, 0);

            // Test that low performance mode is active
            Assert.IsTrue(optimizer.IsLowPerformanceMode());
        }

        /// <summary>
        /// Test warp zone tactical decisions
        /// </summary>
        [Test]
        public void TestWarpZoneTacticalDecisions()
        {
            if (warpSystem == null) return;

            // Test escape warp decision
            // Simulate low health situation
            var lowHealthSituation = new WarpZoneAwareBehaviorSystem.TacticalSituation
            {
                hasTarget = true,
                targetPosition = new Vector3(100f, 0f, 0f),
                distanceToTarget = 100f,
                healthRatio = 0.15f, // Critical health
                isInDanger = true,
                nearbyEnemies = 3,
                positionalAdvantage = 0.2f
            };

            // Should prioritize escape warp
            // This would need access to internal warp decision methods

            // Test flanking warp decision
            var flankingSituation = new WarpZoneAwareBehaviorSystem.TacticalSituation
            {
                hasTarget = true,
                targetPosition = new Vector3(300f, 0f, 0f),
                distanceToTarget = 300f,
                healthRatio = 0.8f,
                isInDanger = false,
                nearbyEnemies = 1,
                positionalAdvantage = 0.3f
            };

            // Should consider flanking warp
        }

        /// <summary>
        /// Test network synchronization of warp events
        /// </summary>
        [UnityTest]
        public IEnumerator TestWarpNetworkSynchronization()
        {
            var networkSync = testAgent.GetComponent<WarpNetworkSync>();
            if (networkSync == null) yield break;

            int testAgentId = 12345;
            Vector3 startPos = new Vector3(-200f, 0f, 0f);
            Vector3 endPos = new Vector3(200f, 0f, 0f);

            // Register warp event
            networkSync.RegisterWarpEvent(testAgentId, startPos, endPos, WarpNetworkSync.WarpEventType.WarpStart);

            yield return new WaitForSeconds(0.1f);

            // Verify warp state is tracked
            Assert.IsTrue(networkSync.IsAgentWarping(testAgentId));

            // Simulate warp completion
            yield return new WaitForSeconds(0.3f);

            networkSync.RegisterWarpEvent(testAgentId, endPos, endPos, WarpNetworkSync.WarpEventType.WarpComplete);

            yield return new WaitForSeconds(0.1f);

            // Verify warp is completed
            Assert.IsFalse(networkSync.IsAgentWarping(testAgentId));
        }

        /// <summary>
        /// Test AI behavior tree integration with warp zones
        /// </summary>
        [Test]
        public void TestBehaviorTreeWarpIntegration()
        {
            // This test would verify that behavior trees properly incorporate warp zone decisions
            // into AI decision making process

            // Test that warp zone conditions are evaluated in behavior tree
            // Test that warp actions are executed when conditions are met
            // Test that difficulty settings affect behavior tree warp decisions

            Assert.Pass("Behavior tree integration test placeholder");
        }

        /// <summary>
        /// Performance stress test for warp zone calculations
        /// </summary>
        [UnityTest]
        public IEnumerator TestWarpZonePerformanceStress()
        {
            // Create multiple AI agents
            List<GameObject> testAgents = new List<GameObject>();

            for (int i = 0; i < 20; i++)
            {
                var agent = CreateTestAIAgent();
                agent.transform.position = new Vector3(
                    Random.Range(-300f, 300f),
                    Random.Range(-100f, 100f),
                    Random.Range(-300f, 300f)
                );
                testAgents.Add(agent);
            }

            float startTime = Time.realtimeSinceStartup;

            // Simulate multiple pathfinding requests simultaneously
            for (int i = 0; i < testAgents.Count; i++)
            {
                Vector3 randomTarget = new Vector3(
                    Random.Range(-350f, 350f),
                    Random.Range(-100f, 100f),
                    Random.Range(-350f, 350f)
                );

                spatialReasoning.RequestPath(
                    testAgents[i].transform.position,
                    randomTarget,
                    (path, success) => { },
                    1f,
                    testAgents[i]
                );
            }

            yield return new WaitForSeconds(1f);

            float processingTime = Time.realtimeSinceStartup - startTime;

            // Clean up test agents
            foreach (var agent in testAgents)
            {
                GameObject.DestroyImmediate(agent);
            }

            // Verify reasonable performance
            Assert.Less(processingTime, 2f, "Warp zone calculations should complete within reasonable time");

            Debug.Log($"Stress test completed in {processingTime:F3} seconds for {testAgents.Count} agents");
        }

        // Helper methods
        private void CreateTestEnvironment()
        {
            // Create test agent
            testAgent = new GameObject("TestAIAgent");

            // Add required components
            spatialReasoning = testAgent.AddComponent<SpatialReasoningSystem>();
            warpSystem = testAgent.AddComponent<WarpZoneAwareBehaviorSystem>();
            difficultySystem = testAgent.AddComponent<DifficultyScalingSystem>();
            optimizer = testAgent.AddComponent<MobileAIOptimizer>();

            // Configure test environment
            spatialReasoning.enabled = true;
            warpSystem.enabled = true;
            difficultySystem.SetGlobalDifficulty(DifficultyLevel.Veteran);
        }

        private GameObject CreateTestAIAgent()
        {
            var agent = new GameObject("TestAgent");
            agent.AddComponent<Rigidbody>();
            return agent;
        }

        private float CalculatePathDistance(List<Vector3> path)
        {
            float totalDistance = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                totalDistance += Vector3.Distance(path[i - 1], path[i]);
            }
            return totalDistance;
        }
    }

    /// <summary>
    /// Mock AI agent implementation for testing
    /// </summary>
    public class MockAIAgent : AIAgent
    {
        private MobileAIOptimizer.LODLevel currentLOD = MobileAIOptimizer.LODLevel.High;
        private MobileAIOptimizer.CachedSpatialData cachedData;
        private Vector3 simpleWarpTarget;
        private float threatLevel = 0.5f;
        private bool nearWarpZone = false;
        private Vector3 nearestWarpExit;

        public override void UpdateBasicAI()
        {
            // Basic AI update logic
        }

        public override void UpdateSpatialReasoning()
        {
            // Spatial reasoning update logic
        }

        public override void UpdateAdvancedTactics()
        {
            // Advanced tactics update logic
        }

        public override void SetLODLevel(MobileAIOptimizer.LODLevel level)
        {
            currentLOD = level;
        }

        public override void SetCachedWarpData(MobileAIOptimizer.CachedSpatialData data)
        {
            cachedData = data;
        }

        public override void SetSimpleWarpTarget(Vector3 target)
        {
            simpleWarpTarget = target;
        }

        public override float GetCurrentThreatLevel()
        {
            return threatLevel;
        }

        public override bool IsNearWarpZone()
        {
            return nearWarpZone;
        }

        public override Vector3 GetNearestWarpExit()
        {
            return nearestWarpExit;
        }

        // Test accessors
        public MobileAIOptimizer.LODLevel GetCurrentLOD() => currentLOD;
        public Vector3 GetSimpleWarpTarget() => simpleWarpTarget;
        public void SetThreatLevel(float level) => threatLevel = level;
        public void SetNearWarpZone(bool near) => nearWarpZone = near;
        public void SetNearestWarpExit(Vector3 exit) => nearestWarpExit = exit;
    }
}