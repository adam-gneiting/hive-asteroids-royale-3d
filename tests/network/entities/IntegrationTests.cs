using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using System.Collections.Generic;

namespace AsteroidsRoyale.Tests.Network.Entities
{
    /// <summary>
    /// End-to-end integration tests for networked entity workflows
    /// Tests complete scenarios from spawn through destruction
    /// </summary>
    [TestFixture]
    public class NetworkEntityIntegrationTests
    {
        private CombatScenarioFixture _combatFixture;
        private NetworkEntityTestFixture _fixture;

        [SetUp]
        public void Setup()
        {
            _fixture = new NetworkEntityTestFixture(clientCount: 4);
            _combatFixture = new CombatScenarioFixture(_fixture);
        }

        [TearDown]
        public void Teardown()
        {
            _combatFixture.Cleanup();
            _fixture.Cleanup();
        }

        #region Complete Workflows

        [Test]
        public void FullCombat_PlayerShootsAsteroid_PowerUpDropsAndPickup()
        {
            // Arrange
            var player = _fixture.Clients[0];
            var asteroidId = _combatFixture.SpawnAsteroidNearPlayer(player, new AsteroidSpawnData
            {
                Size = AsteroidSize.Large,
                DropsPowerUp = true,
                PowerUpDropChance = 1.0f // Guaranteed drop
            });

            _fixture.ProcessMessages();

            bool powerUpSpawned = false;
            bool powerUpCollected = false;
            PowerUpType collectedType = PowerUpType.None;

            _fixture.Server.OnPowerUpSpawned += (powerUpId, type, pos) =>
            {
                powerUpSpawned = true;
            };

            _fixture.Server.OnPowerUpCollected += (playerId, powerUpId) =>
            {
                if (playerId == player.PlayerId)
                {
                    powerUpCollected = true;
                    var powerUp = _fixture.Server.GetEntity<PowerUp>(powerUpId);
                    collectedType = powerUp.Type;
                }
            };

            // Act - Player shoots asteroid
            var projectileId = player.FireProjectile(new ProjectileFireData
            {
                Position = player.Position,
                Direction = (asteroidId.Position - player.Position).normalized,
                Velocity = 50f
            });

            _fixture.ProcessMessages();
            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            // Wait for power-up to spawn
            Assert.IsTrue(powerUpSpawned, "Power-up should spawn after asteroid destruction");

            // Player moves to power-up
            var powerUpId = _fixture.Server.GetPowerUpsInRadius(asteroidId.Position, 20f)[0];
            player.MoveToPosition(_fixture.Server.GetEntityPosition(powerUpId));
            _fixture.Server.AdvanceTime(0.5f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(powerUpCollected, "Player should collect power-up");
            Assert.AreNotEqual(PowerUpType.None, collectedType);
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));
            Assert.IsFalse(_fixture.Server.EntityExists(powerUpId));

            // Verify player has power-up effect
            Assert.IsTrue(player.HasPowerUp(collectedType));
        }

        [Test]
        public void MultiPlayer_TwoPlayersShootSameAsteroid_SynchronizedDestruction()
        {
            // Arrange
            var player1 = _fixture.Clients[0];
            var player2 = _fixture.Clients[1];

            var asteroidPos = Vector3.zero;
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = asteroidPos,
                Size = AsteroidSize.Medium,
                Health = 2 // Requires 2 hits
            });

            _fixture.ProcessMessages();

            // Position players on opposite sides
            player1.MoveToPosition(asteroidPos + Vector3.left * 30);
            player2.MoveToPosition(asteroidPos + Vector3.right * 30);

            var destroyEvents = new List<(EntityId playerId, float timestamp)>();
            _fixture.Server.OnAsteroidDestroyed += (asteroidId, byPlayerId) =>
            {
                destroyEvents.Add((byPlayerId, Time.time));
            };

            // Act - Both players fire simultaneously
            var proj1 = player1.FireProjectile(new ProjectileFireData
            {
                Position = player1.Position,
                Direction = Vector3.right,
                Velocity = 50f,
                Timestamp = NetworkTime.Now
            });

            var proj2 = player2.FireProjectile(new ProjectileFireData
            {
                Position = player2.Position,
                Direction = Vector3.left,
                Velocity = 50f,
                Timestamp = NetworkTime.Now + 0.01f
            });

            _fixture.ProcessMessages();
            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            // Assert
            Assert.AreEqual(1, destroyEvents.Count, "Asteroid should be destroyed exactly once");
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));

            // Verify both clients synchronized
            Assert.IsFalse(player1.EntityExists(asteroidId), "Client 1 should see destruction");
            Assert.IsFalse(player2.EntityExists(asteroidId), "Client 2 should see destruction");

            // Verify no duplicate destroy messages
            var client1DestroyCount = player1.GetEventCount(NetworkEventType.EntityDestroyed, asteroidId);
            var client2DestroyCount = player2.GetEventCount(NetworkEventType.EntityDestroyed, asteroidId);

            Assert.AreEqual(1, client1DestroyCount);
            Assert.AreEqual(1, client2DestroyCount);
        }

        [Test]
        public void NetworkReconnect_ClientRejoins_ReceivesAllActiveEntities()
        {
            // Arrange
            var client = _fixture.Clients[0];

            // Spawn various entities
            var asteroidIds = new List<EntityId>();
            for (int i = 0; i < 10; i++)
            {
                asteroidIds.Add(_fixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = Random.insideUnitSphere * 100f,
                    Size = (AsteroidSize)Random.Range(0, 3)
                }));
            }

            var projectileIds = new List<EntityId>();
            for (int i = 0; i < 5; i++)
            {
                projectileIds.Add(_fixture.Server.SpawnProjectile(new ProjectileSpawnData
                {
                    Position = Random.insideUnitSphere * 100f,
                    Direction = Random.onUnitSphere,
                    Velocity = 50f,
                    OwnerId = _fixture.Clients[1].PlayerId
                }));
            }

            var powerUpId = _fixture.Server.SpawnPowerUp(new PowerUpSpawnData
            {
                Position = Vector3.zero,
                PowerUpType = PowerUpType.Shield
            });

            _fixture.ProcessMessages();

            // Verify client has all entities
            foreach (var id in asteroidIds)
                Assert.IsTrue(client.EntityExists(id));
            foreach (var id in projectileIds)
                Assert.IsTrue(client.EntityExists(id));
            Assert.IsTrue(client.EntityExists(powerUpId));

            // Act - Client disconnects and reconnects
            client.Disconnect();
            _fixture.Server.AdvanceTime(1.0f); // Some entities may despawn

            client.Reconnect();
            _fixture.ProcessMessages();

            // Assert - Client receives full world state
            var receivedEntities = client.GetAllEntities();
            var serverEntities = _fixture.Server.GetAllEntities();

            Assert.AreEqual(serverEntities.Count, receivedEntities.Count,
                "Client should have same entity count as server");

            foreach (var serverEntity in serverEntities)
            {
                Assert.IsTrue(client.EntityExists(serverEntity.Id),
                    $"Client should have entity {serverEntity.Id}");

                var clientEntity = client.GetEntity(serverEntity.Id);
                Assert.AreEqual(serverEntity.Type, clientEntity.Type);
                Assert.AreEqual(serverEntity.Position, clientEntity.Position, Vector3.one * 1f);
            }
        }

        [Test]
        public void AsteroidChain_LargeFragmentsToSmall_AllClientsSync()
        {
            // Arrange
            var player = _fixture.Clients[0];
            var largeAsteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Size = AsteroidSize.Large
            });

            _fixture.ProcessMessages();

            var fragmentationEvents = new List<FragmentationEvent>();
            _fixture.Server.OnAsteroidFragmented += (parentId, fragments) =>
            {
                fragmentationEvents.Add(new FragmentationEvent
                {
                    ParentId = parentId,
                    FragmentIds = new List<EntityId>(fragments),
                    Timestamp = Time.time
                });
            };

            // Act - Destroy large asteroid (creates 3 medium)
            player.FireProjectile(new ProjectileFireData
            {
                Position = Vector3.left * 20,
                Direction = Vector3.right,
                Velocity = 50f
            });

            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            Assert.AreEqual(1, fragmentationEvents.Count, "Large should fragment once");
            var mediumFragments = fragmentationEvents[0].FragmentIds;
            Assert.AreEqual(3, mediumFragments.Count);

            // Destroy first medium (creates 2 small)
            player.FireProjectile(new ProjectileFireData
            {
                Position = _fixture.Server.GetEntityPosition(mediumFragments[0]) + Vector3.left * 10,
                Direction = Vector3.right,
                Velocity = 50f
            });

            _fixture.Server.AdvanceTime(1.0f);
            _fixture.ProcessMessages();

            Assert.AreEqual(2, fragmentationEvents.Count, "Medium should fragment");
            var smallFragments = fragmentationEvents[1].FragmentIds;
            Assert.AreEqual(2, smallFragments.Count);

            // Assert - All clients have synchronized state
            var expectedAsteroids = 4; // 2 medium + 2 small remaining

            foreach (var client in _fixture.Clients)
            {
                var clientAsteroids = client.GetEntitiesByType(EntityType.Asteroid);
                Assert.AreEqual(expectedAsteroids, clientAsteroids.Count,
                    $"Client {client.ClientId} should have {expectedAsteroids} asteroids");

                // Verify small fragments exist
                foreach (var smallId in smallFragments)
                {
                    Assert.IsTrue(client.EntityExists(smallId));
                    var asteroid = client.GetEntity<Asteroid>(smallId);
                    Assert.AreEqual(AsteroidSize.Small, asteroid.Size);
                }
            }
        }

        [Test]
        public void PowerUpExpiration_TimedPowerUp_SynchronizedRemoval()
        {
            // Arrange
            var player = _fixture.Clients[0];
            var powerUpId = _fixture.Server.SpawnPowerUp(new PowerUpSpawnData
            {
                Position = player.Position,
                PowerUpType = PowerUpType.RapidFire,
                Duration = 5.0f,
                ExpiresIfNotCollected = true,
                ExpirationTime = 10.0f
            });

            _fixture.ProcessMessages();

            bool powerUpExpired = false;
            _fixture.Server.OnPowerUpExpired += (id) =>
            {
                if (id == powerUpId)
                    powerUpExpired = true;
            };

            // Act - Let power-up expire without collection
            _fixture.Server.AdvanceTime(11.0f);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(powerUpExpired, "Power-up should expire");
            Assert.IsFalse(_fixture.Server.EntityExists(powerUpId));

            foreach (var client in _fixture.Clients)
            {
                Assert.IsFalse(client.EntityExists(powerUpId),
                    $"Client {client.ClientId} should see power-up removal");
            }
        }

        [Test]
        public void HighLatency_300msPing_GameplayStillResponsive()
        {
            // Arrange
            var latency = 300f; // 300ms (high but playable)
            var client = _fixture.Clients[0];
            client.SetLatencySimulation(latency);

            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = new Vector3(0, 0, 50),
                Size = AsteroidSize.Medium,
                Velocity = Vector3.right * 5f
            });

            _fixture.ProcessMessages();

            // Act - Client fires at moving asteroid
            var clientAsteroidPos = client.GetEntityPosition(asteroidId);
            var fireTime = Time.time;

            var projectileId = client.FireProjectile(new ProjectileFireData
            {
                Position = clientAsteroidPos + Vector3.left * 20,
                Direction = Vector3.right,
                Velocity = 100f,
                Timestamp = NetworkTime.Now
            });

            bool hitConfirmed = false;
            client.OnHitConfirmed += (proj, asteroid) =>
            {
                if (proj == projectileId && asteroid == asteroidId)
                    hitConfirmed = true;
            };

            // Simulate with lag compensation
            _fixture.Server.EnableLagCompensation(true);
            _fixture.Server.AdvanceTime(0.5f);
            _fixture.ProcessMessages();

            var confirmationTime = Time.time;

            // Assert
            Assert.IsTrue(hitConfirmed, "Hit should be confirmed despite latency");
            Assert.IsFalse(_fixture.Server.EntityExists(asteroidId));

            var responseTime = (confirmationTime - fireTime) * 1000f;
            Assert.Less(responseTime, 500f, // 300ms latency + processing
                $"Response time ({responseTime}ms) should be acceptable");
        }

        #endregion
    }
}
