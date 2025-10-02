using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Collections;
using System.Collections.Generic;
using Moq;

namespace AsteroidsRoyale.Tests.Network.Entities
{
    /// <summary>
    /// Comprehensive test suite for networked entity replication
    /// Coverage: Asteroids, Projectiles, Power-ups
    /// </summary>
    [TestFixture]
    public class NetworkEntitySpawningTests
    {
        private NetworkEntityTestFixture _fixture;
        private Mock<INetworkTransport> _mockTransport;
        private Mock<IObjectPoolManager> _mockObjectPool;

        [SetUp]
        public void Setup()
        {
            _fixture = new NetworkEntityTestFixture(clientCount: 2);
            _mockTransport = new Mock<INetworkTransport>();
            _mockObjectPool = new Mock<IObjectPoolManager>();
        }

        [TearDown]
        public void Teardown()
        {
            _fixture.Cleanup();
        }

        #region Entity Spawning Tests

        [Test]
        public void NetworkEntity_ServerSpawnsAsteroid_ClientsReceiveSpawnMessage()
        {
            // Arrange
            var serverId = _fixture.Server.EntityId;
            var asteroidData = new AsteroidSpawnData
            {
                Position = new Vector3(100, 0, 100),
                Velocity = Vector3.forward * 10f,
                Size = AsteroidSize.Large,
                Rotation = Quaternion.identity
            };

            NetworkMessage receivedMessage = null;
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg => receivedMessage = msg);

            // Act
            var entityId = _fixture.Server.SpawnAsteroid(asteroidData);

            // Assert
            Assert.IsNotNull(receivedMessage);
            Assert.AreEqual(NetworkMessageType.EntitySpawn, receivedMessage.Type);
            Assert.AreEqual(EntityType.Asteroid, receivedMessage.GetEntityType());

            var spawnData = receivedMessage.GetPayload<AsteroidSpawnData>();
            Assert.AreEqual(asteroidData.Position, spawnData.Position);
            Assert.AreEqual(asteroidData.Size, spawnData.Size);
            Assert.AreEqual(entityId, receivedMessage.EntityId);
        }

        [Test]
        public void NetworkEntity_ClientFiresProjectile_ServerValidatesAndBroadcasts()
        {
            // Arrange
            var client = _fixture.Clients[0];
            var projectileData = new ProjectileFireData
            {
                PlayerId = client.PlayerId,
                Position = client.Position,
                Direction = Vector3.forward,
                Velocity = 50f,
                Timestamp = NetworkTime.Now
            };

            bool serverValidated = false;
            NetworkMessage broadcastMessage = null;

            _fixture.Server.OnProjectileValidated += () => serverValidated = true;
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg => broadcastMessage = msg);

            // Act
            client.FireProjectile(projectileData);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsTrue(serverValidated, "Server should validate projectile");
            Assert.IsNotNull(broadcastMessage, "Server should broadcast to all clients");
            Assert.AreEqual(NetworkMessageType.EntitySpawn, broadcastMessage.Type);
            Assert.AreEqual(EntityType.Projectile, broadcastMessage.GetEntityType());

            var spawnedData = broadcastMessage.GetPayload<ProjectileSpawnData>();
            Assert.AreEqual(client.PlayerId, spawnedData.OwnerId);
            Assert.AreEqual(projectileData.Position, spawnedData.Position);
        }

        [Test]
        public void NetworkEntity_AsteroidDestroyed_PowerUpSpawnsOnAllClients()
        {
            // Arrange
            var asteroid = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Size = AsteroidSize.Large,
                DropsPowerUp = true
            });

            var spawnMessages = new List<NetworkMessage>();
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg => spawnMessages.Add(msg));

            // Act
            _fixture.Server.DestroyAsteroid(asteroid);
            _fixture.ProcessMessages();

            // Assert
            var powerUpSpawn = spawnMessages.Find(m =>
                m.Type == NetworkMessageType.EntitySpawn &&
                m.GetEntityType() == EntityType.PowerUp);

            Assert.IsNotNull(powerUpSpawn, "Power-up spawn message should be sent");

            var powerUpData = powerUpSpawn.GetPayload<PowerUpSpawnData>();
            Assert.AreEqual(asteroid.Position, powerUpData.Position, Vector3.one * 5f);
            Assert.IsTrue(powerUpData.PowerUpType != PowerUpType.None);
        }

        [Test]
        public void NetworkEntity_MultipleAsteroidFragments_AllReplicatedToClients()
        {
            // Arrange
            var largeAsteroid = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Size = AsteroidSize.Large
            });

            var spawnMessages = new List<NetworkMessage>();
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg => spawnMessages.Add(msg));

            // Act
            _fixture.Server.DestroyAsteroid(largeAsteroid);
            _fixture.ProcessMessages();

            // Assert
            var fragmentSpawns = spawnMessages.FindAll(m =>
                m.Type == NetworkMessageType.EntitySpawn &&
                m.GetEntityType() == EntityType.Asteroid);

            Assert.AreEqual(3, fragmentSpawns.Count, "Large asteroid should spawn 3 medium fragments");

            foreach (var spawn in fragmentSpawns)
            {
                var fragmentData = spawn.GetPayload<AsteroidSpawnData>();
                Assert.AreEqual(AsteroidSize.Medium, fragmentData.Size);
                Assert.IsTrue(Vector3.Distance(fragmentData.Position, largeAsteroid.Position) < 10f);
            }
        }

        #endregion

        #region Replication Tests

        [Test]
        public void Asteroid_MovesOnServer_PositionReplicatedToClients()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.forward * 10f
            });

            var stateUpdates = new List<EntityStateUpdate>();
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg =>
                {
                    if (msg.Type == NetworkMessageType.EntityStateUpdate)
                        stateUpdates.Add(msg.GetPayload<EntityStateUpdate>());
                });

            // Act
            _fixture.Server.AdvanceTime(1.0f); // Simulate 1 second
            _fixture.ProcessMessages();

            // Assert
            Assert.IsNotEmpty(stateUpdates, "State updates should be sent");

            var asteroidUpdate = stateUpdates.Find(u => u.EntityId == asteroidId);
            Assert.IsNotNull(asteroidUpdate);
            Assert.AreEqual(new Vector3(0, 0, 10), asteroidUpdate.Position, Vector3.one * 0.1f);
            Assert.IsTrue(asteroidUpdate.Timestamp > 0);
        }

        [Test]
        public void Projectile_TrajectoryOnClient_MatchesServerSimulation()
        {
            // Arrange
            var initialPos = Vector3.zero;
            var direction = Vector3.forward;
            var velocity = 50f;

            var projectileId = _fixture.Server.SpawnProjectile(new ProjectileSpawnData
            {
                Position = initialPos,
                Direction = direction,
                Velocity = velocity
            });

            _fixture.ProcessMessages();

            // Act - Simulate 0.5 seconds
            _fixture.Server.AdvanceTime(0.5f);
            _fixture.Clients[0].AdvanceTime(0.5f);
            _fixture.ProcessMessages();

            // Assert
            var serverPos = _fixture.Server.GetEntityPosition(projectileId);
            var clientPos = _fixture.Clients[0].GetEntityPosition(projectileId);

            var expectedPos = initialPos + direction * velocity * 0.5f;
            Assert.AreEqual(expectedPos, serverPos, Vector3.one * 0.1f);
            Assert.AreEqual(serverPos, clientPos, Vector3.one * 1.0f,
                "Client position should closely match server");
        }

        [Test]
        public void PowerUp_PickedUpByPlayer_RemovedFromAllClients()
        {
            // Arrange
            var powerUpId = _fixture.Server.SpawnPowerUp(new PowerUpSpawnData
            {
                Position = Vector3.zero,
                PowerUpType = PowerUpType.Shield
            });

            _fixture.ProcessMessages();

            var despawnMessages = new List<NetworkMessage>();
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg =>
                {
                    if (msg.Type == NetworkMessageType.EntityDespawn)
                        despawnMessages.Add(msg);
                });

            // Act
            var player = _fixture.Clients[0];
            _fixture.Server.PlayerPickupPowerUp(player.PlayerId, powerUpId);
            _fixture.ProcessMessages();

            // Assert
            Assert.IsNotEmpty(despawnMessages, "Despawn message should be broadcast");

            var despawn = despawnMessages[0];
            Assert.AreEqual(powerUpId, despawn.EntityId);

            Assert.IsFalse(_fixture.Server.EntityExists(powerUpId));
            Assert.IsFalse(_fixture.Clients[0].EntityExists(powerUpId));
            Assert.IsFalse(_fixture.Clients[1].EntityExists(powerUpId));
        }

        [Test]
        public void NetworkEntity_DeltaCompression_ReducesBandwidth()
        {
            // Arrange
            var asteroidId = _fixture.Server.SpawnAsteroid(new AsteroidSpawnData
            {
                Position = Vector3.zero,
                Velocity = Vector3.forward
            });

            var messageSizes = new List<int>();
            _mockTransport.Setup(t => t.BroadcastToClients(It.IsAny<NetworkMessage>()))
                .Callback<NetworkMessage>(msg =>
                {
                    if (msg.Type == NetworkMessageType.EntityStateUpdate)
                        messageSizes.Add(msg.SerializedSize);
                });

            // Act - Send multiple updates
            for (int i = 0; i < 10; i++)
            {
                _fixture.Server.AdvanceTime(0.1f);
                _fixture.ProcessMessages();
            }

            // Assert
            Assert.GreaterOrEqual(messageSizes.Count, 5, "Should have multiple updates");

            var firstUpdate = messageSizes[0];
            var laterUpdates = messageSizes.Skip(1).ToList();

            // Delta-compressed updates should be smaller than full state
            var avgDeltaSize = laterUpdates.Average();
            Assert.Less(avgDeltaSize, firstUpdate * 0.7f,
                "Delta updates should be at least 30% smaller");
        }

        #endregion
    }
}
