using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using Moq;

namespace AsteroidsRoyale.Tests.Network.Entities
{
    /// <summary>
    /// Tests for server-authoritative hit detection and reconciliation
    /// Critical path - 95% coverage target
    /// </summary>
    [TestFixture]
    public class NetworkHitDetectionTests
    {
        private NetworkEntityTestFixture _fixture;
        private Mock<IPhysicsService> _mockPhysics;

        [SetUp]
        public void Setup()
        {
            _fixture = new NetworkEntityTestFixture(clientCount: 2);
            _mockPhysics = new Mock<IPhysicsService>();
        }

        [TearDown]
        public void Teardown()
        {
            _fixture.Cleanup();
        }

        #region Server-Authoritative Hit Detection

        [Test]
        public void Projectile_HitsAsteroid_ServerAuthoritativeDestruction()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = new Vector3(0, 0, 50),
                Size = AsteroidSize.Medium,
                Radius = 5f
            });

            var projectileId = _fixture.Server.SpawnProjectile(new ProjectileSpawnData
            {
                Position = Vector3.zero,
                Direction = Vector3.forward,
                Velocity = 50f,
                OwnerId = _fixture.Clients[0].PlayerId
            });

            bool hitDetected = false;
            _fixture.Server.OnHitDetected += (proj, asteroid) =>
            {
                if (proj == projectileId && asteroid == asteroidId)
                    hitDetected = true;
            };

            _mockPhysics.Setup(p => p.CheckSphereCollision(
                It.IsAny<Vector3>(), It.IsAny<float>(),
                It.IsAny<Vector3>(), It.IsAny<float>()))
                .Returns(true);

            // Act
            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(hitDetected, "Server should detect hit");
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId), "Asteroid should be destroyed");
            Assert.IsFalse(_fixture.Server.EntityExists(projectileId), "Projectile should be destroyed");
        }

        [Test]
        public void Projectile_ClientPredictedHit_ServerReconciles()
        {
            // Arrange
            var client = _fixture.Clients[0];
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = new Vector3(0, 0, 50),
                Size = AsteroidSize.Small,
                Radius = 2f
            });

            _fixture.ProcessMessages();

            // Client fires and predicts hit
            var projectileId = client.FireProjectile(new ProjectileFireData
            {
                Position = Vector3.zero,
                Direction = Vector3.forward,
                Velocity = 100f
            });

            bool clientPredictedHit = false;
            client.OnClientPredictedHit += (proj, asteroid) =>
            {
                if (proj == projectileId && asteroid == asteroidId)
                    clientPredictedHit = true;
            };

            // Act
            client.AdvanceTime(0.5f); // Client predicts
            _fixture.Server.AdvanceTime(0.5f); // Server validates
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(clientPredictedHit, "Client should predict hit");

            // Verify server confirmed the hit
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));
            Assert.IsFalse(client.EntityExists(asteroidId),
                "Client should receive confirmation and remove asteroid");
        }

        [Test]
        public void Projectile_ClientPredictedHit_ServerRejects()
        {
            // Arrange
            var client = _fixture.Clients[0];
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = new Vector3(0, 0, 50),
                Size = AsteroidSize.Small
            });

            _fixture.ProcessMessages();

            // Simulate client-side lag causing incorrect prediction
            client.SetLatencySimulation(100); // 100ms lag

            var projectileId = client.FireProjectile(new ProjectileFireData
            {
                Position = Vector3.zero,
                Direction = Vector3.right, // Wrong direction
                Velocity = 50f
            });

            // Client incorrectly predicts hit due to lag
            client.PredictHit(projectileId, asteroidId);

            // Act
            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(_fixture.Server.EntityExists(asteroidId),
                "Server should reject incorrect hit prediction");
            Assert.IsTrue(client.EntityExists(asteroidId),
                "Client should be corrected by server");

            // Verify reconciliation message was sent
            var reconciliationReceived = client.GetLastReconciliationMessage();
            Assert.IsNotNull(reconciliationReceived);
            Assert.AreEqual(ReconciliationType.HitRejection, reconciliationReceived.Type);
        }

        [Test]
        public void Asteroid_DestroyedByMultiplePlayers_OnlyOneGetsCredit()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Size = AsteroidSize.Large,
                Health = 1
            });

            _fixture.ProcessMessages();

            var player1 = _fixture.Clients[0];
            var player2 = _fixture.Clients[1];

            // Both players fire at same time
            var proj1 = player1.FireProjectile(new ProjectileFireData
            {
                Position = new Vector3(-10, 0, 0),
                Direction = Vector3.right,
                Velocity = 100f,
                Timestamp = NetworkTime.Now
            });

            var proj2 = player2.FireProjectile(new ProjectileFireData
            {
                Position = new Vector3(10, 0, 0),
                Direction = Vector3.left,
                Velocity = 100f,
                Timestamp = NetworkTime.Now + 0.001f // 1ms later
            });

            int creditsAwarded = 0;
            EntityId winningPlayer = EntityId.Invalid;

            _fixture.Server.OnPlayerScored += (playerId, points) =>
            {
                creditsAwarded++;
                winningPlayer = playerId;
            };

            // Act
            _fixture.Server.AdvanceTime(0.1f);
            _fixture.ProcessMessages();

            // Assert
            Assert.AreEqual(1, creditsAwarded, "Only one player should get credit");
            Assert.AreEqual(player1.PlayerId, winningPlayer,
                "First projectile to hit (by timestamp) should get credit");
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));
        }

        [Test]
        public void Projectile_NearMiss_NoFalsePositive()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = new Vector3(0, 0, 50),
                Size = AsteroidSize.Small,
                Radius = 2f
            });

            var projectileId = _fixture.Server.SpawnProjectile(new ProjectileSpawnData
            {
                Position = new Vector3(0, 3, 0), // 3 units above
                Direction = Vector3.forward,
                Velocity = 50f
            });

            bool hitDetected = false;
            _fixture.Server.OnHitDetected += (proj, asteroid) => hitDetected = true;

            _mockPhysics.Setup(p => p.CheckSphereCollision(
                It.IsAny<Vector3>(), It.IsAny<float>(),
                It.IsAny<Vector3>(), It.IsAny<float>()))
                .Returns((Vector3 p1, float r1, Vector3 p2, float r2) =>
                    Vector3.Distance(p1, p2) <= (r1 + r2));

            // Act
            _fixture.Server.AdvanceTime(2.0f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsFalse(hitDetected, "Should not detect false hit");
            Assert.IsTrue(_fixture.Server.EntityExists(asteroidId),
                "Asteroid should still exist");
        }

        #endregion

        #region Lag Compensation

        [Test]
        public void Projectile_100msLatency_StillHitsMovingAsteroid()
        {
            // Arrange
            var latency = 0.1f; // 100ms
            _fixture.Clients[0].SetLatencySimulation(latency * 1000);

            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.right * 10f, // Moving
                Size = AsteroidSize.Medium,
                Radius = 5f
            });

            _fixture.ProcessMessages();

            // Client fires at where asteroid is NOW (on client)
            var clientAsteroidPos = _fixture.Clients[0].GetEntityPosition(asteroidId);
            var projectileId = _fixture.Clients[0].FireProjectile(new ProjectileFireData
            {
                Position = clientAsteroidPos - Vector3.forward * 20,
                Direction = Vector3.forward,
                Velocity = 100f,
                Timestamp = NetworkTime.Now
            });

            bool hitDetected = false;
            _fixture.Server.OnHitDetected += (proj, asteroid) =>
            {
                if (proj == projectileId && asteroid == asteroidId)
                    hitDetected = true;
            };

            // Act - Server uses lag compensation
            _fixture.Server.EnableLagCompensation(true);
            _fixture.Server.AdvanceTime(0.2f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(hitDetected,
                "Server should compensate for latency and detect hit");
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));
        }

        [Test]
        public void PowerUp_PickupRaceCondition_ServerResolvesCorrectly()
        {
            // Arrange
            var powerUpId = _fixture.Server.SpawnPowerUp(new PowerUpSpawnData
            {
                Position = Vector3.zero,
                PowerUpType = PowerUpType.RapidFire
            });

            _fixture.ProcessMessages();

            var player1 = _fixture.Clients[0];
            var player2 = _fixture.Clients[1];

            // Both players attempt pickup at nearly same time
            var timestamp1 = NetworkTime.Now;
            var timestamp2 = timestamp1 + 0.005f; // 5ms later

            player1.MoveToPosition(Vector3.zero);
            player2.MoveToPosition(Vector3.zero);

            EntityId winningPlayer = EntityId.Invalid;
            int pickupEvents = 0;

            _fixture.Server.OnPowerUpCollected += (playerId, powerUpId) =>
            {
                pickupEvents++;
                winningPlayer = playerId;
            };

            // Act
            player1.SendPickupRequest(powerUpId, timestamp1);
            player2.SendPickupRequest(powerUpId, timestamp2);
            _fixture.ProcessMessages();

            // Assert
            Assert.AreEqual(1, pickupEvents, "Only one player should collect power-up");
            Assert.AreEqual(player1.PlayerId, winningPlayer,
                "First player by timestamp should win");
            Assert.IsFalse(_fixture.Server.EntityExists(powerUpId));

            // Verify rejection was sent to player2
            var rejectionMsg = player2.GetLastRejectionMessage();
            Assert.IsNotNull(rejectionMsg);
            Assert.AreEqual(powerUpId, rejectionMsg.EntityId);
        }

        [Test]
        public void Asteroid_LateUpdate_ClientInterpolatesSmoothly()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.forward * 20f
            });

            _fixture.ProcessMessages();

            var client = _fixture.Clients[0];
            client.SetUpdateRate(10); // 10 updates per second (100ms intervals)

            var positions = new List<Vector3>();

            // Act - Record client positions over time
            for (int i = 0; i < 20; i++)
            {
                client.AdvanceTime(0.05f); // 50ms steps (between updates)
                positions.Add(client.GetEntityPosition(asteroidId));

                if (i % 2 == 1) // Every 100ms
                {
                    _fixture.Server.AdvanceTime(0.1f);
                    _fixture.ProcessMessages();
                }
            }

            // Assert - Check for smooth interpolation (no jumps)
            for (int i = 1; i < positions.Count; i++)
            {
                var delta = Vector3.Distance(positions[i], positions[i - 1]);
                var expectedDelta = 20f * 0.05f; // velocity * timestep

                Assert.AreEqual(expectedDelta, delta, 0.5f,
                    $"Position change at step {i} should be smooth");
            }
        }

        #endregion
    }
}
