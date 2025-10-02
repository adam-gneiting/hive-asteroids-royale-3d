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
    /// Performance and scalability tests for networked entities
    /// Targets: Bandwidth, frame timing, memory allocation
    /// </summary>
    [TestFixture]
    public class NetworkEntityPerformanceTests
    {
        private NetworkEntityTestFixture _fixture;
        private ProfilerRecorder _gcAllocRecorder;
        private BandwidthMonitor _bandwidthMonitor;

        [SetUp]
        public void Setup()
        {
            _fixture = new NetworkEntityTestFixture(clientCount: 4);
            _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc");
            _bandwidthMonitor = new BandwidthMonitor();
        }

        [TearDown]
        public void Teardown()
        {
            _gcAllocRecorder.Dispose();
            _fixture.Cleanup();
        }

        #region Bandwidth Tests

        [Test]
        public void NetworkEntity_100Asteroids_BandwidthUnder100kbps()
        {
            // Arrange
            var asteroids = new List<EntityId>();
            for (int i = 0; i < 100; i++)
            {
                asteroids.Add(_fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Velocity = Random.insideUnitSphere * 10f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                }));
            }

            _fixture.ProcessMessages();
            _bandwidthMonitor.Reset();

            // Act - Run for 10 seconds of game time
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
                $"Average bandwidth ({avgBandwidth / 1000}kbps) should be under 100kbps");
            Assert.Less(peakBandwidth, 150_000,
                $"Peak bandwidth ({peakBandwidth / 1000}kbps) should be under 150kbps");
        }

        [Test]
        public void NetworkEntity_30Projectiles_NoFrameDrops()
        {
            // Arrange
            var frameTimings = new List<float>();
            var targetFrameTime = 1000f / 60f; // 60 FPS = 16.67ms per frame

            // Spawn 30 active projectiles
            for (int i = 0; i < 30; i++)
            {
                _fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 100f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f,
                    OwnerId = _fixture.Clients[Random.Range(0, 4)].PlayerId
                });
            }

            _fixture.ProcessMessages();

            // Act - Measure frame times
            for (int i = 0; i < 300; i++) // 5 seconds at 60fps
            {
                var startTime = Time.realtimeSinceStartup;

                _fixture.Server.Update(1f / 60f);
                foreach (var client in _fixture.Clients)
                {
                    client.Update(1f / 60f);
                }
                _fixture.ProcessMessages();

                var frameTime = (Time.realtimeSinceStartup - startTime) * 1000f;
                frameTimings.Add(frameTime);
            }

            // Assert
            var avgFrameTime = frameTimings.Average();
            var maxFrameTime = frameTimings.Max();
            var frameDrops = frameTimings.Count(t => t > targetFrameTime);

            Assert.Less(avgFrameTime, targetFrameTime,
                $"Average frame time ({avgFrameTime:F2}ms) should be under {targetFrameTime:F2}ms");
            Assert.Less(maxFrameTime, targetFrameTime * 2,
                $"Max frame time ({maxFrameTime:F2}ms) should not exceed {targetFrameTime * 2:F2}ms");
            Assert.Less(frameDrops, 15, // Allow max 5% frame drops
                $"Should have fewer than 15 frame drops (had {frameDrops})");
        }

        [Test]
        public void NetworkEntity_StateUpdates_UseDeltaCompression()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.forward * 10f
            });

            _fixture.ProcessMessages();

            var messageSizes = new List<int>();
            _bandwidthMonitor.OnMessageSent += (msg) =>
            {
                if (msg.Type == NetworkMessageType.EntityStateUpdate)
                    messageSizes.Add(msg.Size);
            };

            // Act - Send 50 updates
            for (int i = 0; i < 50; i++)
            {
                _fixture.Server.AdvanceTime(0.05f);
                _fixture.ProcessMessages();
            }

            // Assert
            Assert.GreaterOrEqual(messageSizes.Count, 40, "Should have many updates");

            var firstMessageSize = messageSizes[0];
            var avgDeltaSize = messageSizes.Skip(1).Average();
            var compressionRatio = avgDeltaSize / firstMessageSize;

            Assert.Less(compressionRatio, 0.6f,
                $"Delta compression should reduce message size by >40% (ratio: {compressionRatio:P})");
        }

        [Test]
        public void NetworkEntity_4Clients_BandwidthScalesLinearly()
        {
            // Arrange
            var clientCounts = new[] { 1, 2, 4 };
            var bandwidthResults = new Dictionary<int, float>();

            foreach (var clientCount in clientCounts)
            {
                var testFixture = new NetworkEntityTestFixture(clientCount);
                var monitor = new BandwidthMonitor();

                // Spawn consistent entity set
                for (int i = 0; i < 50; i++)
                {
                    testFixture.Server.SpawnAsteroid(new AsteroidSpawnData
                    {
                        Position = Random.insideUnitSphere * 200f,
                        Velocity = Random.insideUnitSphere * 5f
                    });
                }

                testFixture.ProcessMessages();
                monitor.Reset();

                // Measure bandwidth
                for (int i = 0; i < 60; i++)
                {
                    testFixture.Server.AdvanceTime(0.1f);
                    testFixture.ProcessMessages();
                    monitor.RecordFrame(testFixture.GetNetworkTraffic());
                }

                bandwidthResults[clientCount] = monitor.GetAverageBandwidth();
                testFixture.Cleanup();
            }

            // Assert - Bandwidth should scale roughly linearly
            var bandwidth1 = bandwidthResults[1];
            var bandwidth2 = bandwidthResults[2];
            var bandwidth4 = bandwidthResults[4];

            var ratio2to1 = bandwidth2 / bandwidth1;
            var ratio4to1 = bandwidth4 / bandwidth1;

            Assert.AreEqual(2.0f, ratio2to1, 0.5f,
                "Bandwidth should roughly double with 2x clients");
            Assert.AreEqual(4.0f, ratio4to1, 1.0f,
                "Bandwidth should roughly quadruple with 4x clients");
        }

        #endregion

        #region Memory Tests

        [Test]
        public void NetworkEntity_ObjectPool_ZeroGCAllocations()
        {
            // Arrange
            _fixture.Server.EnableObjectPooling(true);
            _gcAllocRecorder.Reset();

            var initialAllocations = _gcAllocRecorder.CurrentValue;

            // Act - Spawn and destroy 100 entities
            for (int i = 0; i < 100; i++)
            {
                var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 100f,
                    Size = AsteroidSize.Small
                });

                _fixture.Server.AdvanceTime(0.1f);
                _fixture.Server.DestroyAsteroid(asteroidId);
            }

            _fixture.ProcessMessages();

            // Assert
            var finalAllocations = _gcAllocRecorder.CurrentValue;
            var totalAllocations = finalAllocations - initialAllocations;

            Assert.AreEqual(0, totalAllocations,
                "Object pooling should result in zero GC allocations");
        }

        [Test]
        public void NetworkEntity_MessageSerialization_MinimalAllocations()
        {
            // Arrange
            var asteroid = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.forward
            });

            _fixture.ProcessMessages();
            System.GC.Collect();
            _gcAllocRecorder.Reset();

            var initialAllocations = _gcAllocRecorder.CurrentValue;

            // Act - Send 1000 state updates
            for (int i = 0; i < 1000; i++)
            {
                _fixture.Server.AdvanceTime(0.05f);
                _fixture.ProcessMessages();
            }

            // Assert
            var finalAllocations = _gcAllocRecorder.CurrentValue;
            var allocationsPerMessage = (finalAllocations - initialAllocations) / 1000f;

            Assert.Less(allocationsPerMessage, 200, // 200 bytes per message
                $"Message serialization should allocate <200 bytes per message (actual: {allocationsPerMessage:F0})");
        }

        [Test]
        public void NetworkEntity_1000Entities_MemoryUnder50MB()
        {
            // Arrange
            var initialMemory = System.GC.GetTotalMemory(true);

            // Act - Spawn 1000 entities
            var entities = new List<EntityId>();
            for (int i = 0; i < 500; i++)
            {
                entities.Add(_fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 1000f,
                    Velocity = Random.insideUnitSphere * 10f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                }));
            }

            for (int i = 0; i < 500; i++)
            {
                entities.Add(_fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 1000f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f
                }));
            }

            _fixture.ProcessMessages();
            System.GC.Collect();

            // Assert
            var finalMemory = System.GC.GetTotalMemory(false);
            var memoryIncrease = (finalMemory - initialMemory) / (1024f * 1024f); // MB

            Assert.Less(memoryIncrease, 50f,
                $"1000 entities should use <50MB (actual: {memoryIncrease:F2}MB)");
        }

        #endregion

        #region Integration Performance Tests

        [Test]
        public void FullCombat_10PlayersVs100Asteroids_Stable60FPS()
        {
            // Arrange - Complex combat scenario
            var largeFixture = new NetworkEntityTestFixture(clientCount: 10);
            var frameTimings = new List<float>();

            // Spawn 100 asteroids
            for (int i = 0; i < 100; i++)
            {
                largeFixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 500f,
                    Velocity = Random.insideUnitSphere * 15f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                });
            }

            largeFixture.ProcessMessages();

            // Act - Simulate intense combat
            for (int frame = 0; frame < 600; frame++) // 10 seconds
            {
                var startTime = Time.realtimeSinceStartup;

                // Random players fire
                if (frame % 3 == 0)
                {
                    var randomClient = largeFixture.Clients[Random.Range(0, 10)];
                    randomClient.FireProjectile(new ProjectileFireData
                    {
                        Position = randomClient.Position,
                        Direction = Random.onUnitSphere,
                        Velocity = 50f
                    });
                }

                largeFixture.Server.Update(1f / 60f);
                foreach (var client in largeFixture.Clients)
                {
                    client.Update(1f / 60f);
                }
                largeFixture.ProcessMessages();

                var frameTime = (Time.realtimeSinceStartup - startTime) * 1000f;
                frameTimings.Add(frameTime);
            }

            // Assert
            var avgFrameTime = frameTimings.Average();
            var p95FrameTime = frameTimings.OrderBy(t => t).ElementAt((int)(frameTimings.Count * 0.95));
            var frameDrops = frameTimings.Count(t => t > 16.67f);

            Assert.Less(avgFrameTime, 14f,
                $"Average frame time should be <14ms (actual: {avgFrameTime:F2}ms)");
            Assert.Less(p95FrameTime, 20f,
                $"95th percentile should be <20ms (actual: {p95FrameTime:F2}ms)");
            Assert.Less(frameDrops, 30,
                $"Should have <30 frame drops (actual: {frameDrops})");

            largeFixture.Cleanup();
        }

        #endregion
    }
}
