using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;

namespace AsteroidsRoyale.Tests.Network.Entities
{
    /// <summary>
    /// Tests for corrected scale: 50 players, 250 max projectiles (50 × 5)
    /// Realistic scenarios and stress tests with proper numbers
    /// </summary>
    [TestFixture]
    public class NetworkEntityScaleTests
    {
        private NetworkEntityTestFixture _fixture;
        private BandwidthMonitor _bandwidthMonitor;
        private ProfilerRecorder _frameTimeRecorder;

        private const int MAX_PLAYERS = 50;
        private const int MAX_PROJECTILES = 250; // 50 players × 5 projectiles each
        private const int PROJECTILES_PER_PLAYER = 5;
        private const float TARGET_FRAME_TIME_MS = 16.67f; // 60 FPS

        [SetUp]
        public void Setup()
        {
            _fixture = new NetworkEntityTestFixture(clientCount: MAX_PLAYERS);
            _bandwidthMonitor = new BandwidthMonitor();
            _frameTimeRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Main Thread");
        }

        [TearDown]
        public void Teardown()
        {
            _frameTimeRecorder.Dispose();
            _fixture.Cleanup();
        }

        #region Corrected Maximum Scale Tests

        [Test]
        public void Projectiles_250Concurrent_MaintainsFrameRate()
        {
            // Arrange
            var frameTimings = new List<float>();

            // Spawn exactly 250 projectiles (maximum possible)
            for (int i = 0; i < MAX_PROJECTILES; i++)
            {
                _fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f,
                    OwnerId = _fixture.Clients[i % MAX_PLAYERS].PlayerId
                });
            }

            _fixture.ProcessMessages();

            // Act - Measure frame performance
            for (int i = 0; i < 300; i++) // 5 seconds at 60fps
            {
                var startTime = Time.realtimeSinceStartup;

                _fixture.Server.Update(1f / 60f);
                _fixture.ProcessMessages();

                var frameTime = (Time.realtimeSinceStartup - startTime) * 1000f;
                frameTimings.Add(frameTime);
            }

            // Assert
            var avgFrameTime = frameTimings.Average();
            var maxFrameTime = frameTimings.Max();
            var frameDrops = frameTimings.Count(t => t > TARGET_FRAME_TIME_MS);

            Assert.Less(avgFrameTime, TARGET_FRAME_TIME_MS,
                $"Average frame time ({avgFrameTime:F2}ms) should be under {TARGET_FRAME_TIME_MS:F2}ms with 250 projectiles");
            Assert.Less(maxFrameTime, TARGET_FRAME_TIME_MS * 2,
                $"Max frame time ({maxFrameTime:F2}ms) should not spike above {TARGET_FRAME_TIME_MS * 2:F2}ms");
            Assert.Less(frameDrops, 15, // Max 5% frame drops
                $"Should have fewer than 15 frame drops (had {frameDrops})");
        }

        [Test]
        public void Projectiles_50PlayersX5Each_BandwidthUnder100kbps()
        {
            // Arrange
            _bandwidthMonitor.Reset();

            // Each of 50 players fires 5 projectiles
            for (int playerId = 0; playerId < MAX_PLAYERS; playerId++)
            {
                var player = _fixture.Clients[playerId];
                for (int projNum = 0; projNum < PROJECTILES_PER_PLAYER; projNum++)
                {
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position + Random.insideUnitSphere * 5f,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                }
            }

            _fixture.ProcessMessages();

            // Act - Run for 10 seconds and measure bandwidth
            for (int i = 0; i < 100; i++)
            {
                _fixture.Server.AdvanceTime(0.1f);
                _fixture.ProcessMessages();
                _bandwidthMonitor.RecordFrame(_fixture.GetNetworkTraffic());
            }

            // Assert
            var avgBandwidth = _bandwidthMonitor.GetAverageBandwidth();
            var peakBandwidth = _bandwidthMonitor.GetPeakBandwidth();

            Assert.Less(avgBandwidth, 100_000,
                $"Average bandwidth ({avgBandwidth / 1000:F2}kbps) should be under 100kbps with 50 players");
            Assert.Less(peakBandwidth, 150_000,
                $"Peak bandwidth ({peakBandwidth / 1000:F2}kbps) should be under 150kbps");
        }

        [Test]
        public void Projectiles_RealisticPeak225_StablePerformance()
        {
            // Arrange - Realistic scenario: 90% of max (225 projectiles)
            const int REALISTIC_PEAK = 225;
            var frameTimings = new List<float>();

            for (int i = 0; i < REALISTIC_PEAK; i++)
            {
                _fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f,
                    OwnerId = _fixture.Clients[i % 45].PlayerId // 45 active players
                });
            }

            _fixture.ProcessMessages();

            // Act - 100 asteroids for realistic combat
            for (int i = 0; i < 100; i++)
            {
                _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Velocity = Random.insideUnitSphere * 10f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                });
            }

            _fixture.ProcessMessages();

            // Simulate 5 seconds of gameplay
            for (int i = 0; i < 300; i++)
            {
                var startTime = Time.realtimeSinceStartup;
                _fixture.Server.Update(1f / 60f);
                _fixture.ProcessMessages();
                frameTimings.Add((Time.realtimeSinceStartup - startTime) * 1000f);
            }

            // Assert
            var avgFrameTime = frameTimings.Average();
            var p95FrameTime = frameTimings.OrderBy(t => t).ElementAt((int)(frameTimings.Count * 0.95));

            Assert.Less(avgFrameTime, 14f,
                $"Average frame time should be <14ms (actual: {avgFrameTime:F2}ms)");
            Assert.Less(p95FrameTime, 20f,
                $"95th percentile should be <20ms (actual: {p95FrameTime:F2}ms)");
        }

        #endregion

        #region Realistic Scenario Tests

        [Test]
        public void MatchStart_50Players_250ProjectilesMaximum()
        {
            // Arrange - Match start with all 50 players
            Assert.AreEqual(MAX_PLAYERS, _fixture.Clients.Count);

            var projectilesFired = 0;

            // Act - All players fire maximum projectiles
            foreach (var player in _fixture.Clients)
            {
                for (int i = 0; i < PROJECTILES_PER_PLAYER; i++)
                {
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                    projectilesFired++;
                }
            }

            _fixture.ProcessMessages();

            // Assert
            Assert.AreEqual(MAX_PROJECTILES, projectilesFired,
                "Should have exactly 250 projectiles at maximum capacity");

            var activeProjectiles = _fixture.Server.GetEntitiesByType(EntityType.Projectile);
            Assert.AreEqual(MAX_PROJECTILES, activeProjectiles.Count,
                "Server should have 250 active projectiles");

            // Performance check
            var frameTime = MeasureSingleFrameTime();
            Assert.Less(frameTime, TARGET_FRAME_TIME_MS,
                $"Frame time should be under {TARGET_FRAME_TIME_MS}ms at max capacity");
        }

        [Test]
        public void MidGame_30PlayersRemaining_150ProjectilesActive()
        {
            // Arrange - Mid-game scenario with 30 survivors
            const int ACTIVE_PLAYERS = 30;
            const int EXPECTED_PROJECTILES = 150; // 30 × 5

            var activePlayers = _fixture.Clients.Take(ACTIVE_PLAYERS).ToList();

            // Act - Active players fire at realistic rate
            foreach (var player in activePlayers)
            {
                for (int i = 0; i < PROJECTILES_PER_PLAYER; i++)
                {
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                }
            }

            _fixture.ProcessMessages();

            // Assert
            var activeProjectiles = _fixture.Server.GetEntitiesByType(EntityType.Projectile);
            Assert.AreEqual(EXPECTED_PROJECTILES, activeProjectiles.Count,
                "Should have 150 projectiles with 30 active players");

            // Bandwidth should be proportionally lower
            _bandwidthMonitor.Reset();
            for (int i = 0; i < 60; i++)
            {
                _fixture.Server.AdvanceTime(0.1f);
                _fixture.ProcessMessages();
                _bandwidthMonitor.RecordFrame(_fixture.GetNetworkTraffic());
            }

            var avgBandwidth = _bandwidthMonitor.GetAverageBandwidth();
            Assert.Less(avgBandwidth, 70_000, // ~60% of max bandwidth
                $"Bandwidth should scale down with fewer players ({avgBandwidth / 1000:F2}kbps)");
        }

        [Test]
        public void LateGame_10PlayersRemaining_50ProjectilesActive()
        {
            // Arrange - Late game scenario with 10 survivors
            const int ACTIVE_PLAYERS = 10;
            const int EXPECTED_PROJECTILES = 50; // 10 × 5

            var activePlayers = _fixture.Clients.Take(ACTIVE_PLAYERS).ToList();

            // Act
            foreach (var player in activePlayers)
            {
                for (int i = 0; i < PROJECTILES_PER_PLAYER; i++)
                {
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                }
            }

            _fixture.ProcessMessages();

            // Assert
            var activeProjectiles = _fixture.Server.GetEntitiesByType(EntityType.Projectile);
            Assert.AreEqual(EXPECTED_PROJECTILES, activeProjectiles.Count,
                "Should have 50 projectiles with 10 active players");

            // Performance should be excellent
            var frameTime = MeasureSingleFrameTime();
            Assert.Less(frameTime, 10f,
                $"Frame time should be excellent in late game ({frameTime:F2}ms)");
        }

        [Test]
        public void PlayerEliminated_ProjectilesReduceNaturally()
        {
            // Arrange - 20 players, each with 5 projectiles
            const int INITIAL_PLAYERS = 20;
            var activePlayers = _fixture.Clients.Take(INITIAL_PLAYERS).ToList();

            foreach (var player in activePlayers)
            {
                for (int i = 0; i < PROJECTILES_PER_PLAYER; i++)
                {
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f,
                        Lifetime = 2f
                    });
                }
            }

            _fixture.ProcessMessages();
            Assert.AreEqual(100, _fixture.Server.GetEntitiesByType(EntityType.Projectile).Count);

            // Act - Eliminate 5 players (25 projectiles should despawn)
            for (int i = 0; i < 5; i++)
            {
                _fixture.Server.EliminatePlayer(activePlayers[i].PlayerId);
            }

            // Wait for projectiles to despawn naturally
            _fixture.Server.AdvanceTime(2.5f);
            _fixture.ProcessMessages();

            // Assert - Only 75 projectiles should remain (15 players × 5)
            var remainingProjectiles = _fixture.Server.GetEntitiesByType(EntityType.Projectile);
            Assert.LessOrEqual(remainingProjectiles.Count, 75,
                "Eliminated player projectiles should despawn naturally");
        }

        #endregion

        #region Stress Tests with Corrected Scale

        [Test]
        public void StressTest_50Players_AllFireSimultaneously_250Projectiles()
        {
            // Arrange
            var startTime = Time.realtimeSinceStartup;

            // Act - All 50 players fire all 5 projectiles in same frame
            var projectileIds = new List<EntityId>();
            foreach (var player in _fixture.Clients)
            {
                for (int i = 0; i < PROJECTILES_PER_PLAYER; i++)
                {
                    var projId = player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f,
                        Timestamp = NetworkTime.Now
                    });
                    projectileIds.Add(projId);
                }
            }

            _fixture.ProcessMessages();

            var spawnTime = (Time.realtimeSinceStartup - startTime) * 1000f;

            // Assert
            Assert.AreEqual(MAX_PROJECTILES, projectileIds.Count);
            Assert.Less(spawnTime, 100f,
                $"Should spawn 250 projectiles in <100ms (actual: {spawnTime:F2}ms)");

            var activeProjectiles = _fixture.Server.GetEntitiesByType(EntityType.Projectile);
            Assert.AreEqual(MAX_PROJECTILES, activeProjectiles.Count);
        }

        [Test]
        public void StressTest_250ProjectilesX100Asteroids_60FPSStable()
        {
            // Arrange - Maximum stress scenario
            for (int i = 0; i < MAX_PROJECTILES; i++)
            {
                _fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f
                });
            }

            for (int i = 0; i < 100; i++)
            {
                _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Velocity = Random.insideUnitSphere * 10f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                });
            }

            _fixture.ProcessMessages();

            // Act - Simulate 10 seconds
            var frameTimings = new List<float>();
            for (int i = 0; i < 600; i++)
            {
                var startTime = Time.realtimeSinceStartup;
                _fixture.Server.Update(1f / 60f);
                _fixture.ProcessMessages();
                frameTimings.Add((Time.realtimeSinceStartup - startTime) * 1000f);
            }

            // Assert
            var avgFrameTime = frameTimings.Average();
            var frameDrops = frameTimings.Count(t => t > TARGET_FRAME_TIME_MS);

            Assert.Less(avgFrameTime, TARGET_FRAME_TIME_MS,
                $"Average frame time should be <16.67ms (actual: {avgFrameTime:F2}ms)");
            Assert.Less(frameDrops, 30, // Max 5% drops
                $"Should have minimal frame drops (had {frameDrops} / 600 frames)");
        }

        [Test]
        public void StressTest_BandwidthPeak_Under100kbps()
        {
            // Arrange - Worst case: all players firing at max rate
            _bandwidthMonitor.Reset();

            // Act - Continuous firing for 10 seconds
            for (int tick = 0; tick < 100; tick++)
            {
                // Random players fire
                for (int i = 0; i < 10; i++) // 10 players per tick
                {
                    var player = _fixture.Clients[Random.Range(0, MAX_PLAYERS)];
                    player.FireProjectile(new ProjectileFireData
                    {
                        Position = player.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                }

                _fixture.Server.AdvanceTime(0.1f);
                _fixture.ProcessMessages();
                _bandwidthMonitor.RecordFrame(_fixture.GetNetworkTraffic());
            }

            // Assert
            var avgBandwidth = _bandwidthMonitor.GetAverageBandwidth();
            var peakBandwidth = _bandwidthMonitor.GetPeakBandwidth();

            Assert.Less(avgBandwidth, 100_000,
                $"Average bandwidth must stay under 100kbps (actual: {avgBandwidth / 1000:F2}kbps)");
            Assert.Less(peakBandwidth, 150_000,
                $"Peak bandwidth must stay under 150kbps (actual: {peakBandwidth / 1000:F2}kbps)");
        }

        #endregion

        #region Helper Methods

        private float MeasureSingleFrameTime()
        {
            var startTime = Time.realtimeSinceStartup;
            _fixture.Server.Update(1f / 60f);
            _fixture.ProcessMessages();
            return (Time.realtimeSinceStartup - startTime) * 1000f;
        }

        #endregion
    }
}
