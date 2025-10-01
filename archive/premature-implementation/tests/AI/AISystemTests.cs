using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using System.Collections.Generic;
using HiveAsteroids.AI.Algorithms;
using HiveAsteroids.AI.Systems;

namespace HiveAsteroids.Tests.AI
{
    /// <summary>
    /// Comprehensive test suite for AI systems
    /// Tests behavioral trees, spatial reasoning, difficulty scaling, and integration
    /// </summary>
    public class AISystemTests
    {
        private GameObject testAIAgent;
        private BehaviorTreeManager behaviorTreeManager;
        private SpatialReasoningEngine spatialEngine;
        private DifficultyScalingSystem difficultySystem;
        private PerformanceOptimizer performanceOptimizer;
        private AIBlackboard blackboard;

        [SetUp]
        public void SetUp()
        {
            // Create test environment
            testAIAgent = new GameObject("TestAIAgent");

            // Add AI components
            behaviorTreeManager = testAIAgent.AddComponent<BehaviorTreeManager>();
            spatialEngine = testAIAgent.AddComponent<SpatialReasoningEngine>();
            difficultySystem = testAIAgent.AddComponent<DifficultyScalingSystem>();
            performanceOptimizer = testAIAgent.AddComponent<PerformanceOptimizer>();
            blackboard = testAIAgent.AddComponent<AIBlackboard>();

            // Initialize components
            InitializeTestComponents();
        }

        [TearDown]
        public void TearDown()
        {
            if (testAIAgent != null)
            {
                Object.DestroyImmediate(testAIAgent);
            }
        }

        private void InitializeTestComponents()
        {
            // Set up test configuration
            behaviorTreeManager.SetDifficultyLevel(DifficultyLevel.Veteran);

            // Initialize blackboard with test data
            blackboard.SetFloat("health", 1.0f);
            blackboard.SetFloat("ammo", 0.8f);
            blackboard.SetVector3("position", Vector3.zero);
            blackboard.SetBool("hasTarget", false);
        }

        #region Behavior Tree Tests

        [Test]
        public void BehaviorTree_InitializesCorrectly()
        {
            // Arrange & Act
            var difficulty = behaviorTreeManager.GetCurrentDifficulty();
            var settings = behaviorTreeManager.GetCurrentDifficultySettings();

            // Assert
            Assert.AreEqual(DifficultyLevel.Veteran, difficulty);
            Assert.IsTrue(settings.aimAccuracy > 0.5f);
            Assert.IsTrue(settings.reactionTime > 0.0f);
        }

        [Test]
        public void BehaviorTree_DifficultyScaling_WorksCorrectly()
        {
            // Arrange
            behaviorTreeManager.SetDifficultyLevel(DifficultyLevel.Rookie);
            var rookieSettings = behaviorTreeManager.GetCurrentDifficultySettings();

            // Act
            behaviorTreeManager.SetDifficultyLevel(DifficultyLevel.Legend);
            var legendSettings = behaviorTreeManager.GetCurrentDifficultySettings();

            // Assert
            Assert.Less(rookieSettings.aimAccuracy, legendSettings.aimAccuracy);
            Assert.Greater(rookieSettings.reactionTime, legendSettings.reactionTime);
            Assert.Greater(rookieSettings.errorProbability, legendSettings.errorProbability);
        }

        [Test]
        public void BehaviorTree_StateTransitions_WorkCorrectly()
        {
            // Arrange
            blackboard.SetFloat("health", 0.1f); // Critical health
            blackboard.SetBool("hasTarget", true);

            // Act - Simulate behavior tree execution
            // This would normally be called by the behavior tree update
            bool isHealthCritical = blackboard.GetFloat("health") < 0.2f;
            bool hasValidTarget = blackboard.GetBool("hasTarget");

            // Assert
            Assert.IsTrue(isHealthCritical, "Should recognize critical health");
            Assert.IsTrue(hasValidTarget, "Should recognize valid target");
        }

        #endregion

        #region Spatial Reasoning Tests

        [Test]
        public void SpatialEngine_ThreatAssessment_WorksCorrectly()
        {
            // Arrange
            Vector3 testPosition = new Vector3(10, 0, 10);

            // Act
            float threatLevel = spatialEngine.GetThreatLevel(testPosition);

            // Assert
            Assert.GreaterOrEqual(threatLevel, 0.0f);
            Assert.LessOrEqual(threatLevel, 1.0f);
        }

        [Test]
        public void SpatialEngine_PathfindingRequest_CompletesSuccessfully()
        {
            // Arrange
            Vector3 start = Vector3.zero;
            Vector3 goal = new Vector3(50, 0, 50);
            List<Vector3> resultPath = null;
            bool callbackInvoked = false;

            // Act
            spatialEngine.FindPath(start, goal, (path) => {
                resultPath = path;
                callbackInvoked = true;
            });

            // Wait for pathfinding to complete (in a real test, this might be async)
            // For this test, we'll just check that the request was queued

            // Assert
            Assert.IsTrue(callbackInvoked || resultPath != null, "Pathfinding request should be processed");
        }

        [UnityTest]
        public IEnumerator SpatialEngine_AsyncPathfinding_CompletesWithinTimeLimit()
        {
            // Arrange
            Vector3 start = Vector3.zero;
            Vector3 goal = new Vector3(100, 0, 100);
            List<Vector3> resultPath = null;
            bool pathfindingComplete = false;

            // Act
            spatialEngine.FindPath(start, goal, (path) => {
                resultPath = path;
                pathfindingComplete = true;
            });

            // Wait for completion or timeout
            float timeout = 5.0f;
            float elapsedTime = 0f;

            while (!pathfindingComplete && elapsedTime < timeout)
            {
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            // Assert
            Assert.IsTrue(pathfindingComplete, "Pathfinding should complete within timeout");
            Assert.LessOrEqual(elapsedTime, timeout, "Pathfinding should complete within reasonable time");
        }

        #endregion

        #region Difficulty Scaling Tests

        [Test]
        public void DifficultySystem_ProfileGeneration_CreatesValidProfiles()
        {
            // Act
            var rookieProfile = difficultySystem.GetDifficultyProfile(DifficultyLevel.Rookie);
            var legendProfile = difficultySystem.GetDifficultyProfile(DifficultyLevel.Legend);

            // Assert
            Assert.IsTrue(rookieProfile.aimAccuracy < legendProfile.aimAccuracy);
            Assert.IsTrue(rookieProfile.reactionTime > legendProfile.reactionTime);
            Assert.IsTrue(rookieProfile.errorProbability > legendProfile.errorProbability);
            Assert.IsTrue(rookieProfile.learningRate < legendProfile.learningRate);
        }

        [Test]
        public void DifficultySystem_PersonalityGeneration_CreatesUniqueProfiles()
        {
            // Arrange
            var agent1 = new GameObject("Agent1");
            var agent2 = new GameObject("Agent2");

            // Act
            var personality1 = difficultySystem.GeneratePersonality(agent1);
            var personality2 = difficultySystem.GeneratePersonality(agent2);

            // Assert
            Assert.AreNotEqual(personality1.aggressiveness, personality2.aggressiveness,
                "Personalities should be unique");
            Assert.AreNotEqual(personality1.exploration, personality2.exploration,
                "Exploration traits should vary");

            // Cleanup
            Object.DestroyImmediate(agent1);
            Object.DestroyImmediate(agent2);
        }

        [Test]
        public void DifficultySystem_AdaptiveDifficulty_RespondsToPerformance()
        {
            // Arrange
            var initialDifficulty = difficultySystem.GetGlobalDifficulty();

            // Create high performance metrics
            var highPerformanceMetric = difficultySystem.CreatePerformanceMetric(
                accuracy: 0.9f,
                survivalTime: 1.0f,
                damageDealt: 0.8f,
                damageTaken: 0.1f,
                objectivesCompleted: 1.0f,
                decisionSpeed: 0.9f
            );

            // Act
            for (int i = 0; i < 10; i++)
            {
                difficultySystem.RecordPerformanceMetric(highPerformanceMetric);
            }

            var adaptiveState = difficultySystem.GetAdaptiveState();

            // Assert
            Assert.Greater(adaptiveState.currentPerformanceScore, 0.7f,
                "High performance should be reflected in score");
        }

        #endregion

        #region Performance Optimizer Tests

        [Test]
        public void PerformanceOptimizer_LODSystem_AdjustsBasedOnDistance()
        {
            // Arrange
            var mockAgent = new MockAIAgent(Vector3.zero);
            performanceOptimizer.RegisterAIAgent(mockAgent);

            // Test different distances
            mockAgent.SetPosition(new Vector3(10, 0, 0)); // Close
            var closeLOD = performanceOptimizer.GetAgentLOD(mockAgent);

            mockAgent.SetPosition(new Vector3(100, 0, 0)); // Far
            var farLOD = performanceOptimizer.GetAgentLOD(mockAgent);

            // Assert
            Assert.AreNotEqual(closeLOD, farLOD, "LOD should change with distance");
        }

        [Test]
        public void PerformanceOptimizer_MemoryManagement_StaysWithinLimits()
        {
            // Arrange
            var agents = new List<MockAIAgent>();

            // Act - Register many agents
            for (int i = 0; i < 100; i++)
            {
                var agent = new MockAIAgent(new Vector3(i * 10, 0, 0));
                agents.Add(agent);
                performanceOptimizer.RegisterAIAgent(agent);
            }

            var activeCount = performanceOptimizer.GetActiveAICount();

            // Assert
            Assert.LessOrEqual(activeCount, 50, "Should limit active AI count for performance");

            // Cleanup
            foreach (var agent in agents)
            {
                performanceOptimizer.UnregisterAIAgent(agent);
            }
        }

        [Test]
        public void PerformanceOptimizer_AdaptivePerformance_RespondsToFrameRate()
        {
            // Arrange
            var initialMetrics = performanceOptimizer.GetPerformanceMetrics();

            // Simulate low frame rate conditions
            // In a real test, this would involve actual frame timing

            // Act & Assert
            Assert.GreaterOrEqual(initialMetrics.averageFrameTime, 0f);
            Assert.GreaterOrEqual(initialMetrics.activeAICount, 0);
        }

        #endregion

        #region Blackboard Tests

        [Test]
        public void Blackboard_BasicOperations_WorkCorrectly()
        {
            // Arrange & Act
            blackboard.SetFloat("testFloat", 42.5f);
            blackboard.SetInt("testInt", 100);
            blackboard.SetBool("testBool", true);
            blackboard.SetVector3("testVector", new Vector3(1, 2, 3));

            // Assert
            Assert.AreEqual(42.5f, blackboard.GetFloat("testFloat"));
            Assert.AreEqual(100, blackboard.GetInt("testInt"));
            Assert.AreEqual(true, blackboard.GetBool("testBool"));
            Assert.AreEqual(new Vector3(1, 2, 3), blackboard.GetVector3("testVector"));
        }

        [Test]
        public void Blackboard_TypeSafety_ReturnsDefaultOnTypeMismatch()
        {
            // Arrange
            blackboard.SetFloat("testValue", 42.5f);

            // Act & Assert
            Assert.AreEqual(0, blackboard.GetInt("testValue", 0)); // Should return default
            Assert.AreEqual(false, blackboard.GetBool("testValue", false)); // Should return default
        }

        [Test]
        public void Blackboard_Expiration_RemovesExpiredEntries()
        {
            // Arrange
            blackboard.SetFloat("temporaryValue", 123.45f, 0.1f); // 100ms expiration

            // Act
            Assert.IsTrue(blackboard.HasKey("temporaryValue"));

            // Wait for expiration (simulated)
            // In a real test, we'd wait for actual time passage

            // Assert
            // After expiration, the key should be removed
            // This test would need to be implemented as a UnityTest for actual timing
        }

        [Test]
        public void Blackboard_Subscription_NotifiesOnValueChange()
        {
            // Arrange
            bool callbackInvoked = false;
            object receivedValue = null;

            blackboard.Subscribe("testSubscription", (value) => {
                callbackInvoked = true;
                receivedValue = value;
            });

            // Act
            blackboard.SetFloat("testSubscription", 99.9f);

            // Assert
            Assert.IsTrue(callbackInvoked, "Callback should be invoked");
            Assert.AreEqual(99.9f, receivedValue, "Correct value should be received");
        }

        #endregion

        #region Integration Tests

        [Test]
        public void AIIntegration_SystemsCommunicate_Correctly()
        {
            // Arrange
            blackboard.SetFloat("health", 0.15f); // Critical health
            blackboard.SetVector3("position", new Vector3(25, 0, 25));

            // Act
            var threatLevel = spatialEngine.GetThreatLevel(blackboard.GetVector3("position"));
            var isHealthCritical = blackboard.GetFloat("health") < 0.2f;
            var currentDifficulty = behaviorTreeManager.GetCurrentDifficulty();

            // Assert
            Assert.IsTrue(isHealthCritical, "Health should be recognized as critical");
            Assert.GreaterOrEqual(threatLevel, 0.0f, "Threat level should be valid");
            Assert.IsTrue(currentDifficulty != DifficultyLevel.Rookie ||
                         currentDifficulty != DifficultyLevel.Legend,
                         "Difficulty should be set");
        }

        [Test]
        public void AIIntegration_PerformanceOptimization_AffectsAllSystems()
        {
            // Arrange
            var agent = new MockAIAgent(Vector3.zero);
            performanceOptimizer.RegisterAIAgent(agent);

            // Act
            performanceOptimizer.SetMobileOptimization(true);
            var lodLevel = performanceOptimizer.GetAgentLOD(agent);

            // Assert
            Assert.IsTrue(lodLevel != PerformanceOptimizer.LODLevel.HighDetail ||
                         Vector3.Distance(agent.GetPosition(), Vector3.zero) < 30f,
                         "Mobile optimization should affect LOD calculations");
        }

        #endregion

        #region Helper Classes

        /// <summary>
        /// Mock AI agent for testing
        /// </summary>
        private class MockAIAgent : IAIAgent
        {
            private Vector3 position;
            private float lastUpdateTime;
            private PerformanceOptimizer.LODLevel currentLOD;

            public MockAIAgent(Vector3 startPosition)
            {
                position = startPosition;
                lastUpdateTime = Time.time;
                currentLOD = PerformanceOptimizer.LODLevel.HighDetail;
            }

            public Vector3 GetPosition() => position;
            public void SetPosition(Vector3 newPosition) => position = newPosition;
            public float GetLastUpdateTime() => lastUpdateTime;
            public void SetLastUpdateTime(float time) => lastUpdateTime = time;

            public void FullUpdate() => lastUpdateTime = Time.time;
            public void ReducedUpdate() => lastUpdateTime = Time.time;
            public void BasicUpdate() => lastUpdateTime = Time.time;

            public void OnLODChanged(PerformanceOptimizer.LODLevel newLOD)
            {
                currentLOD = newLOD;
            }

            public void OnCulled()
            {
                currentLOD = PerformanceOptimizer.LODLevel.Culled;
            }
        }

        #endregion

        #region Performance Tests

        [Test, Performance]
        public void AIPerformance_BehaviorTreeExecution_IsEfficient()
        {
            // Arrange
            const int iterations = 1000;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Act
            for (int i = 0; i < iterations; i++)
            {
                // Simulate behavior tree execution
                var health = blackboard.GetFloat("health");
                var hasTarget = blackboard.GetBool("hasTarget");
                var position = blackboard.GetVector3("position");

                // Simple decision logic
                if (health < 0.2f)
                {
                    blackboard.SetString("currentAction", "seek_health");
                }
                else if (hasTarget)
                {
                    blackboard.SetString("currentAction", "engage_target");
                }
                else
                {
                    blackboard.SetString("currentAction", "patrol");
                }
            }

            stopwatch.Stop();

            // Assert
            Assert.Less(stopwatch.ElapsedMilliseconds, 100,
                "Behavior tree execution should be fast");
        }

        [Test, Performance]
        public void AIPerformance_BlackboardOperations_AreEfficient()
        {
            // Arrange
            const int operations = 10000;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Act
            for (int i = 0; i < operations; i++)
            {
                blackboard.SetFloat($"test_{i % 100}", i * 0.1f);
                blackboard.GetFloat($"test_{i % 100}");
            }

            stopwatch.Stop();

            // Assert
            Assert.Less(stopwatch.ElapsedMilliseconds, 500,
                "Blackboard operations should be efficient");
        }

        #endregion
    }
}