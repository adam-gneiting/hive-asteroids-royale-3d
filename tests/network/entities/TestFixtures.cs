using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsteroidsRoyale.Tests.Network.Entities
{
    /// <summary>
    /// Test fixture providing server + multiple client setup for network entity testing
    /// </summary>
    public class NetworkEntityTestFixture
    {
        public MockNetworkServer Server { get; private set; }
        public List<MockNetworkClient> Clients { get; private set; }

        private MockNetworkTransport _transport;
        private float _currentTime;

        public NetworkEntityTestFixture(int clientCount = 2)
        {
            _transport = new MockNetworkTransport();
            _currentTime = 0f;

            Server = new MockNetworkServer(_transport);
            Clients = new List<MockNetworkClient>();

            for (int i = 0; i < clientCount; i++)
            {
                var client = new MockNetworkClient(_transport, i);
                Clients.Add(client);
            }

            Server.Start();
            foreach (var client in Clients)
            {
                client.Connect(Server);
            }
        }

        public void ProcessMessages()
        {
            _transport.ProcessPendingMessages();
        }

        public NetworkTrafficStats GetNetworkTraffic()
        {
            return _transport.GetTrafficStats();
        }

        public void Cleanup()
        {
            foreach (var client in Clients)
            {
                client.Disconnect();
            }
            Server.Stop();
        }
    }

    /// <summary>
    /// Combat scenario fixture with pre-configured entities and helpers
    /// </summary>
    public class CombatScenarioFixture
    {
        private NetworkEntityTestFixture _baseFixture;

        public CombatScenarioFixture(NetworkEntityTestFixture baseFixture)
        {
            _baseFixture = baseFixture;
        }

        public EntityId SpawnAsteroidNearPlayer(MockNetworkClient player, AsteroidSpawnData data)
        {
            data.Position = player.Position + Vector3.forward * 30f;
            return _baseFixture.Server.SpawnAsteroid(data);
        }

        public void SetupAsteroidField(int count, float radius)
        {
            for (int i = 0; i < count; i++)
            {
                _baseFixture.Server.SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = UnityEngine.Random.insideUnitSphere * radius,
                    Velocity = UnityEngine.Random.insideUnitSphere * 10f,
                    Size = (AsteroidSize)UnityEngine.Random.Range(0, 3)
                });
            }
        }

        public void Cleanup()
        {
            // Cleanup handled by base fixture
        }
    }

    /// <summary>
    /// Latency simulation fixture for lag compensation testing
    /// </summary>
    public class LatencySimulationFixture
    {
        private NetworkEntityTestFixture _baseFixture;
        private Dictionary<int, float> _clientLatencies;

        public LatencySimulationFixture(NetworkEntityTestFixture baseFixture)
        {
            _baseFixture = baseFixture;
            _clientLatencies = new Dictionary<int, float>();
        }

        public void SetClientLatency(int clientIndex, float latencyMs)
        {
            _clientLatencies[clientIndex] = latencyMs;
            _baseFixture.Clients[clientIndex].SetLatencySimulation(latencyMs);
        }

        public void SetPacketLoss(int clientIndex, float lossPercentage)
        {
            _baseFixture.Clients[clientIndex].SetPacketLoss(lossPercentage);
        }

        public void SimulateNetworkSpike(int clientIndex, float durationSeconds, float spikeLatencyMs)
        {
            var originalLatency = _clientLatencies.GetValueOrDefault(clientIndex, 0f);
            SetClientLatency(clientIndex, spikeLatencyMs);

            // Would need coroutine or callback to restore after duration
            // For test purposes, manual restoration needed
        }
    }

    /// <summary>
    /// Bandwidth monitoring helper
    /// </summary>
    public class BandwidthMonitor
    {
        private List<float> _bytesPerFrame;
        private float _totalBytes;
        private int _frameCount;

        public event Action<NetworkMessage> OnMessageSent;

        public BandwidthMonitor()
        {
            _bytesPerFrame = new List<float>();
            Reset();
        }

        public void Reset()
        {
            _bytesPerFrame.Clear();
            _totalBytes = 0;
            _frameCount = 0;
        }

        public void RecordFrame(NetworkTrafficStats stats)
        {
            _bytesPerFrame.Add(stats.BytesSent);
            _totalBytes += stats.BytesSent;
            _frameCount++;
        }

        public float GetAverageBandwidth()
        {
            if (_frameCount == 0) return 0;
            return (_totalBytes / _frameCount) * 60f; // Bytes per second at 60fps
        }

        public float GetPeakBandwidth()
        {
            if (_bytesPerFrame.Count == 0) return 0;
            return _bytesPerFrame.Max() * 60f;
        }
    }

    #region Mock Services

    public class MockNetworkServer
    {
        public EntityId EntityId { get; private set; }

        public event Action OnProjectileValidated;
        public event Action<EntityId, PowerUpType, Vector3> OnPowerUpSpawned;
        public event Action<EntityId, EntityId> OnPowerUpCollected;
        public event Action<EntityId, EntityId> OnHitDetected;
        public event Action<EntityId, EntityId> OnAsteroidDestroyed;
        public event Action<EntityId> OnPowerUpExpired;
        public event Action<EntityId, int> OnPlayerScored;
        public event Action<EntityId, List<EntityId>> OnAsteroidFragmented;

        private MockNetworkTransport _transport;
        private Dictionary<EntityId, INetworkEntity> _entities;
        private bool _lagCompensationEnabled;

        public MockNetworkServer(MockNetworkTransport transport)
        {
            _transport = transport;
            _entities = new Dictionary<EntityId, INetworkEntity>();
            EntityId = new EntityId(0, true);
        }

        public void Start() { }
        public void Stop() { }

        public EntityId SpawnAsteroid(AsteroidSpawnData data)
        {
            var id = EntityId.Generate();
            var asteroid = new MockAsteroid(id, data);
            _entities[id] = asteroid;

            BroadcastSpawn(id, EntityType.Asteroid, data);
            return id;
        }

        public EntityId SpawnProjectile(ProjectileSpawnData data)
        {
            var id = EntityId.Generate();
            var projectile = new MockProjectile(id, data);
            _entities[id] = projectile;

            BroadcastSpawn(id, EntityType.Projectile, data);
            OnProjectileValidated?.Invoke();
            return id;
        }

        public EntityId SpawnPowerUp(PowerUpSpawnData data)
        {
            var id = EntityId.Generate();
            var powerUp = new MockPowerUp(id, data);
            _entities[id] = powerUp;

            BroadcastSpawn(id, EntityType.PowerUp, data);
            OnPowerUpSpawned?.Invoke(id, data.PowerUpType, data.Position);
            return id;
        }

        public void DestroyAsteroid(EntityId id)
        {
            if (_entities.TryGetValue(id, out var entity) && entity is MockAsteroid asteroid)
            {
                // Spawn fragments if needed
                if (asteroid.Size == AsteroidSize.Large || asteroid.Size == AsteroidSize.Medium)
                {
                    var fragments = SpawnFragments(asteroid);
                    OnAsteroidFragmented?.Invoke(id, fragments);
                }

                // Spawn power-up if configured
                if (asteroid.DropsPowerUp)
                {
                    SpawnPowerUp(new PowerUpSpawnData
                    {
                        Position = asteroid.Position,
                        PowerUpType = (PowerUpType)UnityEngine.Random.Range(1, 5)
                    });
                }

                _entities.Remove(id);
                BroadcastDespawn(id);
                OnAsteroidDestroyed?.Invoke(id, EntityId.Invalid);
            }
        }

        public void PlayerPickupPowerUp(EntityId playerId, EntityId powerUpId)
        {
            if (_entities.Remove(powerUpId))
            {
                BroadcastDespawn(powerUpId);
                OnPowerUpCollected?.Invoke(playerId, powerUpId);
            }
        }

        public void AdvanceTime(float deltaTime)
        {
            // Update entity positions, check collisions, etc.
            foreach (var entity in _entities.Values.ToList())
            {
                entity.Update(deltaTime);

                // Simple collision detection
                if (entity is MockProjectile projectile)
                {
                    foreach (var other in _entities.Values)
                    {
                        if (other is MockAsteroid asteroid)
                        {
                            if (Vector3.Distance(projectile.Position, asteroid.Position) < asteroid.Radius)
                            {
                                OnHitDetected?.Invoke(projectile.Id, asteroid.Id);
                                DestroyAsteroid(asteroid.Id);
                                _entities.Remove(projectile.Id);
                                BroadcastDespawn(projectile.Id);
                                break;
                            }
                        }
                    }
                }
            }
        }

        public void Update(float deltaTime) => AdvanceTime(deltaTime);

        public void EnableLagCompensation(bool enabled) => _lagCompensationEnabled = enabled;

        public bool EntityExists(EntityId id) => _entities.ContainsKey(id);

        public Vector3 GetEntityPosition(EntityId id) => _entities[id].Position;

        public T GetEntity<T>(EntityId id) where T : class, INetworkEntity => _entities[id] as T;

        public List<EntityId> GetPowerUpsInRadius(Vector3 position, float radius)
        {
            return _entities.Values
                .OfType<MockPowerUp>()
                .Where(p => Vector3.Distance(p.Position, position) <= radius)
                .Select(p => p.Id)
                .ToList();
        }

        public List<INetworkEntity> GetAllEntities() => _entities.Values.ToList();

        private List<EntityId> SpawnFragments(MockAsteroid parent)
        {
            var fragments = new List<EntityId>();
            var fragmentSize = parent.Size == AsteroidSize.Large ? AsteroidSize.Medium : AsteroidSize.Small;
            var count = parent.Size == AsteroidSize.Large ? 3 : 2;

            for (int i = 0; i < count; i++)
            {
                var fragmentId = SpawnAsteroid(new AsteroidSpawnData
                {
                    Position = parent.Position + UnityEngine.Random.insideUnitSphere * 5f,
                    Velocity = UnityEngine.Random.insideUnitSphere * 10f,
                    Size = fragmentSize
                });
                fragments.Add(fragmentId);
            }

            return fragments;
        }

        private void BroadcastSpawn(EntityId id, EntityType type, object data)
        {
            // Mock broadcast
        }

        private void BroadcastDespawn(EntityId id)
        {
            // Mock broadcast
        }
    }

    public class MockNetworkClient
    {
        public int ClientId { get; private set; }
        public EntityId PlayerId { get; private set; }
        public Vector3 Position { get; private set; }

        public event Action<EntityId, EntityId> OnClientPredictedHit;
        public event Action<EntityId, EntityId> OnHitConfirmed;

        private MockNetworkTransport _transport;
        private Dictionary<EntityId, INetworkEntity> _entities;
        private float _latencyMs;

        public MockNetworkClient(MockNetworkTransport transport, int clientId)
        {
            _transport = transport;
            ClientId = clientId;
            PlayerId = new EntityId(clientId + 1000, false);
            _entities = new Dictionary<EntityId, INetworkEntity>();
            Position = Vector3.zero;
        }

        public void Connect(MockNetworkServer server) { }
        public void Disconnect() { }
        public void Reconnect() { }

        public EntityId FireProjectile(ProjectileFireData data)
        {
            var id = EntityId.Generate();
            return id;
        }

        public void SetLatencySimulation(float latencyMs) => _latencyMs = latencyMs;
        public void SetPacketLoss(float percentage) { }
        public void SetUpdateRate(int updatesPerSecond) { }

        public void AdvanceTime(float deltaTime) { }
        public void Update(float deltaTime) => AdvanceTime(deltaTime);

        public bool EntityExists(EntityId id) => _entities.ContainsKey(id);
        public Vector3 GetEntityPosition(EntityId id) => _entities[id].Position;
        public T GetEntity<T>(EntityId id) where T : class, INetworkEntity => _entities[id] as T;

        public void MoveToPosition(Vector3 position) => Position = position;
        public void SendPickupRequest(EntityId powerUpId, float timestamp) { }
        public void PredictHit(EntityId projectileId, EntityId asteroidId)
        {
            OnClientPredictedHit?.Invoke(projectileId, asteroidId);
        }

        public NetworkMessage GetLastReconciliationMessage() => null;
        public NetworkMessage GetLastRejectionMessage() => null;
        public int GetEventCount(NetworkEventType type, EntityId entityId) => 0;
        public List<INetworkEntity> GetEntitiesByType(EntityType type) => new List<INetworkEntity>();
        public List<INetworkEntity> GetAllEntities() => _entities.Values.ToList();

        public bool HasPowerUp(PowerUpType type) => false;
    }

    public class MockNetworkTransport
    {
        public void BroadcastToClients(NetworkMessage message) { }
        public void ProcessPendingMessages() { }
        public NetworkTrafficStats GetTrafficStats() => new NetworkTrafficStats();
    }

    #endregion
}
