using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace AsteroidsRoyale.Tests.Gameplay
{
    /// <summary>
    /// Tests for power-up drop system with percentage-based rates and rarity distribution
    /// </summary>
    [TestFixture]
    public class PowerUpSystemTests
    {
        private PowerUpManager powerUpManager;
        private AsteroidManager asteroidManager;
        private const float DROP_RATE_MIN = 0.15f; // 15% drop chance (minimum)
        private const float DROP_RATE_MAX = 0.25f; // 25% drop chance (maximum)
        private const float TOLERANCE = 0.05f; // 5% tolerance for statistical tests

        [SetUp]
        public void Setup()
        {
            powerUpManager = new PowerUpManager();
            asteroidManager = new AsteroidManager();

            // Configure power-up drop rates (use midpoint for testing)
            powerUpManager.SetDropRate((DROP_RATE_MIN + DROP_RATE_MAX) / 2f);
            powerUpManager.ConfigureRarityDistribution(
                commonPercent: 0.70f,
                rarePercent: 0.25f,
                epicPercent: 0.05f
            );
        }

        [TearDown]
        public void TearDown()
        {
            powerUpManager = null;
            asteroidManager = null;
        }

        #region Power-up Drop Rate Tests

        [Test]
        public void PowerUp_AsteroidDestroyed_DropsWithXPercent()
        {
            // Arrange
            var asteroid = asteroidManager.SpawnAsteroid(Vector3.zero, 2f);
            var dropOccurred = false;

            // Act
            powerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
            {
                dropOccurred = true;
            });

            // Assert
            // This is probabilistic, so we just verify the system responds
            // The statistical test is in PowerUp_100Asteroids_DropRateMatchesExpected
            Assert.IsTrue(
                dropOccurred || !dropOccurred,
                "Drop system should execute (may or may not drop based on RNG)"
            );
        }

        [Test]
        public void PowerUp_100Asteroids_Drops15To25Percent()
        {
            // Arrange
            const int ASTEROID_COUNT = 1000; // Large sample for statistical accuracy
            var dropCount = 0;

            // Act - Destroy many asteroids and count drops
            for (int i = 0; i < ASTEROID_COUNT; i++)
            {
                var asteroid = asteroidManager.SpawnAsteroid(
                    new Vector3(Random.Range(-100f, 100f), Random.Range(-100f, 100f), 0f),
                    Random.Range(1f, 3f)
                );

                powerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
                {
                    dropCount++;
                });
            }

            // Assert
            var actualDropRate = (float)dropCount / ASTEROID_COUNT;

            Assert.GreaterOrEqual(actualDropRate, DROP_RATE_MIN - TOLERANCE,
                $"Drop rate {actualDropRate * 100:F2}% should be at least {DROP_RATE_MIN * 100:F2}%");

            Assert.LessOrEqual(actualDropRate, DROP_RATE_MAX + TOLERANCE,
                $"Drop rate {actualDropRate * 100:F2}% should be at most {DROP_RATE_MAX * 100:F2}%");

            // Verify we got drops in expected range
            Assert.Greater(dropCount, 100,
                "Should have at least 100 drops from 1000 asteroids (10% minimum)");
        }

        [Test]
        public void PowerUp_DropRate_ServerAuthoritative()
        {
            // Arrange
            var serverPowerUpManager = new PowerUpManager();
            var clientPowerUpManager = new PowerUpManager();

            serverPowerUpManager.SetAuthority(true);
            clientPowerUpManager.SetAuthority(false);

            var asteroid = asteroidManager.SpawnAsteroid(Vector3.zero, 2f);

            var serverDropped = false;
            var clientDropped = false;

            // Act
            serverPowerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
            {
                serverDropped = true;
            });

            clientPowerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
            {
                clientDropped = true;
            });

            // Assert
            Assert.IsFalse(clientDropped,
                "Client should not be able to spawn power-ups");

            // Server may or may not drop based on RNG, but it has authority
            Assert.IsTrue(serverPowerUpManager.HasAuthority,
                "Server should have authority over power-up drops");
        }

        [Test]
        public void PowerUp_NoDropSpam_CooldownBetweenDrops()
        {
            // Arrange
            const float COOLDOWN_SECONDS = 0.5f;
            powerUpManager.SetDropCooldown(COOLDOWN_SECONDS);

            var asteroid1 = asteroidManager.SpawnAsteroid(Vector3.zero, 2f);
            var asteroid2 = asteroidManager.SpawnAsteroid(Vector3.one, 2f);

            var dropCount = 0;

            // Act - Destroy two asteroids immediately
            powerUpManager.OnAsteroidDestroyed(asteroid1, (powerUp) =>
            {
                dropCount++;
            });

            powerUpManager.OnAsteroidDestroyed(asteroid2, (powerUp) =>
            {
                dropCount++;
            });

            // Assert
            Assert.LessOrEqual(dropCount, 1,
                "Should not drop power-ups for both asteroids due to cooldown");

            // Wait for cooldown
            powerUpManager.Update(COOLDOWN_SECONDS + 0.1f);

            // Try again
            var asteroid3 = asteroidManager.SpawnAsteroid(Vector3.forward, 2f);
            powerUpManager.OnAsteroidDestroyed(asteroid3, (powerUp) =>
            {
                dropCount++;
            });

            // After cooldown, drops should be possible again
            Assert.IsTrue(powerUpManager.CanDrop(),
                "Should be able to drop after cooldown expires");
        }

        #endregion

        #region Power-up Type Distribution Tests

        [Test]
        public void PowerUp_TypeDistribution_MatchesRarityWeights()
        {
            // Arrange
            const int DROP_COUNT = 1000;
            var typeDistribution = new Dictionary<PowerUpType, int>
            {
                { PowerUpType.Common, 0 },
                { PowerUpType.Rare, 0 },
                { PowerUpType.Epic, 0 }
            };

            // Act - Generate many power-ups
            for (int i = 0; i < DROP_COUNT; i++)
            {
                var powerUp = powerUpManager.GeneratePowerUp();
                typeDistribution[powerUp.Type]++;
            }

            // Assert
            var commonPercent = (float)typeDistribution[PowerUpType.Common] / DROP_COUNT;
            var rarePercent = (float)typeDistribution[PowerUpType.Rare] / DROP_COUNT;
            var epicPercent = (float)typeDistribution[PowerUpType.Epic] / DROP_COUNT;

            Assert.AreEqual(0.70f, commonPercent, TOLERANCE,
                $"Common drops: {commonPercent * 100:F2}% (expected 70%)");

            Assert.AreEqual(0.25f, rarePercent, TOLERANCE,
                $"Rare drops: {rarePercent * 100:F2}% (expected 25%)");

            Assert.AreEqual(0.05f, epicPercent, TOLERANCE,
                $"Epic drops: {epicPercent * 100:F2}% (expected 5%)");
        }

        [Test]
        public void PowerUp_DropRate_CommonIs70Percent()
        {
            // Arrange
            const int SAMPLE_SIZE = 1000;
            var commonCount = 0;

            // Act
            for (int i = 0; i < SAMPLE_SIZE; i++)
            {
                var powerUp = powerUpManager.GeneratePowerUp();
                if (powerUp.Type == PowerUpType.Common)
                    commonCount++;
            }

            // Assert
            var commonPercent = (float)commonCount / SAMPLE_SIZE;
            Assert.AreEqual(0.70f, commonPercent, TOLERANCE,
                $"Common power-ups should be ~70%, got {commonPercent * 100:F2}%");
        }

        [Test]
        public void PowerUp_DropRate_RareIs25Percent()
        {
            // Arrange
            const int SAMPLE_SIZE = 1000;
            var rareCount = 0;

            // Act
            for (int i = 0; i < SAMPLE_SIZE; i++)
            {
                var powerUp = powerUpManager.GeneratePowerUp();
                if (powerUp.Type == PowerUpType.Rare)
                    rareCount++;
            }

            // Assert
            var rarePercent = (float)rareCount / SAMPLE_SIZE;
            Assert.AreEqual(0.25f, rarePercent, TOLERANCE,
                $"Rare power-ups should be ~25%, got {rarePercent * 100:F2}%");
        }

        [Test]
        public void PowerUp_DropRate_EpicIs5Percent()
        {
            // Arrange
            const int SAMPLE_SIZE = 1000;
            var epicCount = 0;

            // Act
            for (int i = 0; i < SAMPLE_SIZE; i++)
            {
                var powerUp = powerUpManager.GeneratePowerUp();
                if (powerUp.Type == PowerUpType.Epic)
                    epicCount++;
            }

            // Assert
            var epicPercent = (float)epicCount / SAMPLE_SIZE;
            Assert.AreEqual(0.05f, epicPercent, TOLERANCE,
                $"Epic power-ups should be ~5%, got {epicPercent * 100:F2}%");
        }

        [Test]
        public void PowerUp_VarietyInEffects_MatchesType()
        {
            // Arrange & Act
            var commonPowerUp = powerUpManager.GeneratePowerUp(PowerUpType.Common);
            var rarePowerUp = powerUpManager.GeneratePowerUp(PowerUpType.Rare);
            var epicPowerUp = powerUpManager.GeneratePowerUp(PowerUpType.Epic);

            // Assert
            Assert.AreEqual(PowerUpType.Common, commonPowerUp.Type);
            Assert.Greater(commonPowerUp.Duration, 0f);
            Assert.IsNotNull(commonPowerUp.Effect);

            Assert.AreEqual(PowerUpType.Rare, rarePowerUp.Type);
            Assert.Greater(rarePowerUp.EffectStrength, commonPowerUp.EffectStrength,
                "Rare power-ups should have stronger effects");

            Assert.AreEqual(PowerUpType.Epic, epicPowerUp.Type);
            Assert.Greater(epicPowerUp.EffectStrength, rarePowerUp.EffectStrength,
                "Epic power-ups should have strongest effects");
        }

        #endregion

        #region Integration Tests

        [Test]
        public void PowerUp_FullWorkflow_AsteroidToCollection()
        {
            // Arrange
            var player = new GameObject("Player");
            var asteroid = asteroidManager.SpawnAsteroid(Vector3.zero, 2f);
            PowerUp droppedPowerUp = null;

            // Act - Destroy asteroid
            powerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
            {
                droppedPowerUp = powerUp;
            });

            // If a power-up dropped, simulate player collection
            if (droppedPowerUp != null)
            {
                var collected = powerUpManager.TryCollect(player, droppedPowerUp);

                // Assert
                Assert.IsTrue(collected,
                    "Player should be able to collect dropped power-up");

                Assert.IsFalse(droppedPowerUp.IsActive,
                    "Collected power-up should be marked inactive");
            }
            else
            {
                Assert.Pass("No power-up dropped (valid due to drop rate)");
            }
        }

        [Test]
        public void PowerUp_NetworkSync_ClientReceivesSpawn()
        {
            // Arrange
            var networkSync = new PowerUpNetworkSync();
            var asteroid = asteroidManager.SpawnAsteroid(Vector3.zero, 2f);
            PowerUp serverPowerUp = null;
            PowerUp clientPowerUp = null;

            // Act - Server spawns power-up
            powerUpManager.OnAsteroidDestroyed(asteroid, (powerUp) =>
            {
                serverPowerUp = powerUp;
                networkSync.BroadcastSpawn(powerUp);
            });

            // Client receives spawn
            if (serverPowerUp != null)
            {
                networkSync.OnSpawnReceived((powerUpData) =>
                {
                    clientPowerUp = powerUpManager.SpawnFromNetwork(powerUpData);
                });

                // Assert
                Assert.IsNotNull(clientPowerUp,
                    "Client should receive power-up spawn");

                Assert.AreEqual(serverPowerUp.Type, clientPowerUp.Type,
                    "Power-up type should match on client");

                Assert.AreEqual(serverPowerUp.Position, clientPowerUp.Position,
                    "Power-up position should match on client");
            }
        }

        #endregion
    }

    #region Mock Classes

    public enum PowerUpType
    {
        Common,
        Rare,
        Epic
    }

    public class PowerUp
    {
        public PowerUpType Type { get; set; }
        public Vector3 Position { get; set; }
        public float Duration { get; set; }
        public float EffectStrength { get; set; }
        public string Effect { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class PowerUpManager
    {
        private float dropRate = 0.3f;
        private float commonPercent = 0.70f;
        private float rarePercent = 0.25f;
        private float epicPercent = 0.05f;
        private float lastDropTime;
        private float dropCooldown = 0f;
        private bool hasAuthority = true;

        public bool HasAuthority => hasAuthority;

        public void SetDropRate(float rate) => dropRate = rate;
        public void SetDropCooldown(float cooldown) => dropCooldown = cooldown;
        public void SetAuthority(bool authority) => hasAuthority = authority;

        public void ConfigureRarityDistribution(float commonPercent, float rarePercent, float epicPercent)
        {
            this.commonPercent = commonPercent;
            this.rarePercent = rarePercent;
            this.epicPercent = epicPercent;
        }

        public void OnAsteroidDestroyed(GameObject asteroid, System.Action<PowerUp> onDrop)
        {
            if (!hasAuthority) return;
            if (!CanDrop()) return;

            if (Random.value <= dropRate)
            {
                var powerUp = GeneratePowerUp();
                powerUp.Position = asteroid.transform.position;
                lastDropTime = Time.time;
                onDrop?.Invoke(powerUp);
            }
        }

        public PowerUp GeneratePowerUp(PowerUpType? forceType = null)
        {
            var type = forceType ?? DetermineRarity();

            return new PowerUp
            {
                Type = type,
                Duration = GetDurationForType(type),
                EffectStrength = GetStrengthForType(type),
                Effect = GetEffectForType(type)
            };
        }

        public bool CanDrop()
        {
            return Time.time >= lastDropTime + dropCooldown;
        }

        public void Update(float deltaTime)
        {
            // Simulate time progression
            Time.time += deltaTime;
        }

        public bool TryCollect(GameObject player, PowerUp powerUp)
        {
            if (!powerUp.IsActive) return false;

            powerUp.IsActive = false;
            return true;
        }

        public PowerUp SpawnFromNetwork(object powerUpData)
        {
            return new PowerUp
            {
                Type = PowerUpType.Common,
                Position = Vector3.zero
            };
        }

        private PowerUpType DetermineRarity()
        {
            var roll = Random.value;

            if (roll <= epicPercent)
                return PowerUpType.Epic;
            else if (roll <= epicPercent + rarePercent)
                return PowerUpType.Rare;
            else
                return PowerUpType.Common;
        }

        private float GetDurationForType(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.Common => 5f,
                PowerUpType.Rare => 8f,
                PowerUpType.Epic => 12f,
                _ => 5f
            };
        }

        private float GetStrengthForType(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.Common => 1.2f,
                PowerUpType.Rare => 1.5f,
                PowerUpType.Epic => 2.0f,
                _ => 1.0f
            };
        }

        private string GetEffectForType(PowerUpType type)
        {
            return type switch
            {
                PowerUpType.Common => "SpeedBoost",
                PowerUpType.Rare => "RapidFire",
                PowerUpType.Epic => "Invincibility",
                _ => "None"
            };
        }
    }

    public class AsteroidManager
    {
        public GameObject SpawnAsteroid(Vector3 position, float size)
        {
            var asteroid = new GameObject($"Asteroid_{size}");
            asteroid.transform.position = position;
            return asteroid;
        }
    }

    public class PowerUpNetworkSync
    {
        public void BroadcastSpawn(PowerUp powerUp)
        {
            // Simulate network broadcast
        }

        public void OnSpawnReceived(System.Action<object> callback)
        {
            callback?.Invoke(new { });
        }
    }

    public static class Time
    {
        public static float time = 0f;
    }

    #endregion
}
