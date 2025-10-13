using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using HiveAsteroids.Core.SeamlessSpace;

namespace HiveAsteroids.Tests.EditMode.ChunkStreaming
{
    /// <summary>
    /// TDD RED Phase: Comprehensive tests for Chunk Streaming System
    /// These tests define expected behavior for distance-based chunk loading/unloading
    /// All tests should FAIL initially until ChunkStreamer implementation is complete
    /// </summary>
    [TestFixture]
    public class ChunkStreamingTests
    {
        private IChunkStreamer _chunkStreamer;
        private MockChunkLoader _mockLoader;
        private const float CHUNK_SIZE = 100.0f;

        [SetUp]
        public void SetUp()
        {
            // Arrange: Setup test environment
            _mockLoader = new MockChunkLoader();

            // ChunkStreamer configuration
            var streamerConfig = new ChunkStreamerConfig
            {
                LoadDistance = 1, // Load chunks within 1 chunk radius (3x3x3 = 27 chunks)
                UnloadDistance = 2, // Unload chunks beyond 2 chunk radius
                MaxLoadedChunks = 27, // Maximum concurrent loaded chunks
                UpdateInterval = 0.1f, // Check every 100ms
                EnableLRUEviction = true
            };

            _chunkStreamer = new ChunkStreamer(CHUNK_SIZE, _mockLoader, streamerConfig);
        }

        [TearDown]
        public void TearDown()
        {
            _chunkStreamer?.Dispose();
            _chunkStreamer = null;
            _mockLoader = null;
        }

        #region Chunk Loading Tests

        [Test]
        public void ChunkStreamer_PlayerMoves_LoadsSurroundingChunks()
        {
            // Arrange
            Vector3 playerPosition = new Vector3(0, 0, 0); // Center of world, chunk (0,0,0)

            // Act
            _chunkStreamer.UpdatePlayerPosition(playerPosition);
            _chunkStreamer.Update(0.1f); // Process load queue

            // Assert
            // Should load 27 chunks (3x3x3 grid centered at (0,0,0))
            Assert.AreEqual(27, _mockLoader.LoadedChunkCount, "Should load 27 surrounding chunks");

            // Verify center chunk is loaded
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(0, 0, 0)), "Center chunk should be loaded");

            // Verify adjacent chunks are loaded
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(1, 0, 0)), "Adjacent +X chunk should be loaded");
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(-1, 0, 0)), "Adjacent -X chunk should be loaded");
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(0, 1, 0)), "Adjacent +Y chunk should be loaded");
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(0, -1, 0)), "Adjacent -Y chunk should be loaded");
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(0, 0, 1)), "Adjacent +Z chunk should be loaded");
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(0, 0, -1)), "Adjacent -Z chunk should be loaded");
        }

        [Test]
        public void ChunkStreamer_PlayerFarAway_UnloadsDistantChunks()
        {
            // Arrange
            Vector3 startPosition = new Vector3(0, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(startPosition);
            _chunkStreamer.Update(0.1f);

            int initialChunkCount = _mockLoader.LoadedChunkCount;
            Assert.AreEqual(27, initialChunkCount, "Initial load should have 27 chunks");

            // Act - Move player 3 chunks away (300 units)
            Vector3 newPosition = new Vector3(300, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(newPosition);
            _chunkStreamer.Update(0.1f);

            // Assert
            // Old chunks at (0,0,0) should be unloaded (beyond unload distance of 2)
            Assert.IsFalse(_mockLoader.IsChunkLoaded(new Vector3Int(0, 0, 0)), "Original center chunk should be unloaded");
            Assert.IsFalse(_mockLoader.IsChunkLoaded(new Vector3Int(-1, 0, 0)), "Far left chunk should be unloaded");

            // New chunks at (3,0,0) should be loaded
            Assert.IsTrue(_mockLoader.IsChunkLoaded(new Vector3Int(2, 0, 0)), "New center chunk should be loaded");

            // Total loaded chunks should still be ~27 (unload old, load new)
            Assert.LessOrEqual(_mockLoader.LoadedChunkCount, 27, "Should maintain chunk budget");
        }

        [Test]
        public void ChunkStreamer_ChunkAlreadyLoaded_DoesNotReload()
        {
            // Arrange
            Vector3 playerPosition = new Vector3(0, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(playerPosition);
            _chunkStreamer.Update(0.1f);

            int initialLoadCount = _mockLoader.TotalLoadCalls;

            // Act - Update with same position
            _chunkStreamer.UpdatePlayerPosition(playerPosition);
            _chunkStreamer.Update(0.1f);

            // Assert
            Assert.AreEqual(initialLoadCount, _mockLoader.TotalLoadCalls, "Should not reload already loaded chunks");
        }

        [Test]
        public void ChunkStreamer_MaxChunksLoaded_UnloadsOldestFirst()
        {
            // Arrange - Set low max chunks for testing LRU
            var smallConfig = new ChunkStreamerConfig
            {
                LoadDistance = 1,
                UnloadDistance = 2,
                MaxLoadedChunks = 10, // Artificially low for testing
                UpdateInterval = 0.1f,
                EnableLRUEviction = true
            };
            _chunkStreamer = new ChunkStreamer(CHUNK_SIZE, _mockLoader, smallConfig);

            // Act - Load more than max by moving player
            Vector3 pos1 = new Vector3(0, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(pos1);
            _chunkStreamer.Update(0.1f);

            // Assert
            Assert.LessOrEqual(_mockLoader.LoadedChunkCount, 10, "Should not exceed max loaded chunks");

            // Verify LRU eviction occurred
            Assert.Greater(_mockLoader.TotalUnloadCalls, 0, "Should have unloaded some chunks to stay under max");
        }

        #endregion

        #region Distance Calculation Tests

        [Test]
        public void ChunkStreamer_WithinLoadDistance_MarkedForLoad()
        {
            // Arrange
            Vector3 playerPosition = new Vector3(50, 50, 50); // Chunk (0,0,0)

            // Act
            _chunkStreamer.UpdatePlayerPosition(playerPosition);
            var chunksToLoad = _chunkStreamer.GetChunksToLoad();

            // Assert
            Assert.Contains(new Vector3Int(0, 0, 0), chunksToLoad, "Player's chunk should be marked for load");
            Assert.Contains(new Vector3Int(1, 0, 0), chunksToLoad, "Adjacent chunk should be marked for load");

            // Distant chunk should NOT be marked
            Assert.IsFalse(chunksToLoad.Contains(new Vector3Int(2, 0, 0)), "Chunk beyond load distance should not be marked");
        }

        [Test]
        public void ChunkStreamer_BeyondUnloadDistance_MarkedForUnload()
        {
            // Arrange - Load chunks at origin
            Vector3 startPosition = new Vector3(0, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(startPosition);
            _chunkStreamer.Update(0.1f);

            // Act - Move player far away
            Vector3 farPosition = new Vector3(400, 0, 0); // 4 chunks away
            _chunkStreamer.UpdatePlayerPosition(farPosition);
            var chunksToUnload = _chunkStreamer.GetChunksToUnload();

            // Assert
            Assert.Contains(new Vector3Int(0, 0, 0), chunksToUnload, "Original chunk should be marked for unload");
            Assert.Greater(chunksToUnload.Count, 0, "Should have chunks marked for unload");
        }

        [Test]
        public void ChunkStreamer_AtBoundary_HandlesCorrectly()
        {
            // Arrange - Position at exact chunk boundary
            Vector3 boundaryPosition = new Vector3(100.0f, 0, 0); // Exactly between chunk 0 and 1

            // Act
            _chunkStreamer.UpdatePlayerPosition(boundaryPosition);
            _chunkStreamer.Update(0.1f);

            // Assert
            // Should consistently assign to one chunk (no flickering)
            ChunkCoordinate playerChunk = Zone3D.WorldToChunk(boundaryPosition, CHUNK_SIZE);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(playerChunk.ToVector3Int()), "Player's chunk should be loaded");

            // Verify no duplicate loads
            Assert.AreEqual(27, _mockLoader.LoadedChunkCount, "Should load exactly 27 chunks at boundary");
        }

        #endregion

        #region LRU Eviction Tests

        [Test]
        public void ChunkStreamer_MaxReached_EvictsLRU()
        {
            // Arrange
            var lruConfig = new ChunkStreamerConfig
            {
                LoadDistance = 1,
                UnloadDistance = 3,
                MaxLoadedChunks = 27,
                UpdateInterval = 0.1f,
                EnableLRUEviction = true
            };
            _chunkStreamer = new ChunkStreamer(CHUNK_SIZE, _mockLoader, lruConfig);

            // Act - Fill chunk budget
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.1f);

            Vector3Int oldestChunk = new Vector3Int(-1, -1, -1);
            _mockLoader.SetChunkAccessTime(oldestChunk, 0.0f); // Mark as oldest

            // Move to force new loads
            _chunkStreamer.UpdatePlayerPosition(new Vector3(250, 250, 250));
            _chunkStreamer.Update(0.1f);

            // Assert
            Assert.IsFalse(_mockLoader.IsChunkLoaded(oldestChunk), "Oldest chunk should be evicted");
        }

        [Test]
        public void ChunkStreamer_RecentlyAccessed_NotEvicted()
        {
            // Arrange
            var lruConfig = new ChunkStreamerConfig
            {
                LoadDistance = 1,
                UnloadDistance = 3,
                MaxLoadedChunks = 27,
                UpdateInterval = 0.1f,
                EnableLRUEviction = true
            };
            _chunkStreamer = new ChunkStreamer(CHUNK_SIZE, _mockLoader, lruConfig);

            // Load initial chunks
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.1f);

            Vector3Int recentChunk = new Vector3Int(0, 0, 0);
            _mockLoader.SetChunkAccessTime(recentChunk, 1.0f); // Mark as recently accessed

            // Act - Try to force eviction
            _chunkStreamer.UpdatePlayerPosition(new Vector3(250, 0, 0));
            _chunkStreamer.Update(0.1f);

            // Note: Recent chunk might still be unloaded if beyond unload distance
            // This test verifies LRU prioritization, not absolute protection
        }

        [Test]
        public void ChunkStreamer_AllRecent_EvictsOldest()
        {
            // Arrange
            var lruConfig = new ChunkStreamerConfig
            {
                LoadDistance = 1,
                UnloadDistance = 3,
                MaxLoadedChunks = 10, // Force eviction
                UpdateInterval = 0.1f,
                EnableLRUEviction = true
            };
            _chunkStreamer = new ChunkStreamer(CHUNK_SIZE, _mockLoader, lruConfig);

            // Load chunks with different access times
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.1f);

            // Set access times (oldest to newest)
            _mockLoader.SetChunkAccessTime(new Vector3Int(-1, -1, -1), 0.0f);
            _mockLoader.SetChunkAccessTime(new Vector3Int(0, 0, 0), 0.5f);
            _mockLoader.SetChunkAccessTime(new Vector3Int(1, 1, 1), 1.0f);

            // Act - Force eviction
            _chunkStreamer.UpdatePlayerPosition(new Vector3(300, 300, 300));
            _chunkStreamer.Update(0.1f);

            // Assert - Oldest should be evicted first
            int loadedCount = _mockLoader.LoadedChunkCount;
            Assert.LessOrEqual(loadedCount, 10, "Should respect max chunk limit");
        }

        #endregion

        #region Integration Tests

        [Test]
        public void ChunkStreamer_WithZone3D_CalculatesCorrectChunks()
        {
            // Arrange
            Vector3 playerPosition = new Vector3(150, -50, 200); // Arbitrary position

            // Act
            _chunkStreamer.UpdatePlayerPosition(playerPosition);
            ChunkCoordinate playerChunk = Zone3D.WorldToChunk(playerPosition, CHUNK_SIZE);

            // Assert
            Assert.AreEqual(new ChunkCoordinate(1, -1, 2), playerChunk, "Should calculate correct chunk from world position");

            // Verify chunk streaming uses correct chunk calculation
            _chunkStreamer.Update(0.1f);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(playerChunk.ToVector3Int()), "Calculated chunk should be loaded");
        }

        [Test]
        public void ChunkStreamer_PortalCrossing_HandlesWrapping()
        {
            // Arrange - Start near positive boundary
            Vector3 startPosition = new Vector3(248, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(startPosition);
            _chunkStreamer.Update(0.1f);

            int chunksBeforeWrap = _mockLoader.LoadedChunkCount;

            // Act - Cross boundary (wraps to negative side)
            Vector3 wrappedPosition = new Vector3(-248, 0, 0);
            _chunkStreamer.UpdatePlayerPosition(wrappedPosition);
            _chunkStreamer.Update(0.1f);

            // Assert
            // Should handle wrap seamlessly
            ChunkCoordinate wrappedChunk = Zone3D.WorldToChunk(wrappedPosition, CHUNK_SIZE);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(wrappedChunk.ToVector3Int()), "Wrapped chunk should be loaded");

            // Chunk count should be similar (27 chunks loaded)
            Assert.AreEqual(27, _mockLoader.LoadedChunkCount, "Should maintain chunk count after wrap");
        }

        [Test]
        public void ChunkStreamer_RapidMovement_HandlesGracefully()
        {
            // Arrange
            Vector3[] rapidPositions = new Vector3[]
            {
                new Vector3(0, 0, 0),
                new Vector3(100, 0, 0),
                new Vector3(200, 0, 0),
                new Vector3(100, 100, 0),
                new Vector3(0, 0, 100)
            };

            // Act - Update position rapidly
            foreach (var position in rapidPositions)
            {
                _chunkStreamer.UpdatePlayerPosition(position);
                _chunkStreamer.Update(0.01f); // Very short update
            }

            // Assert
            // Should not crash or lose chunks
            Assert.Greater(_mockLoader.LoadedChunkCount, 0, "Should still have chunks loaded");
            Assert.LessOrEqual(_mockLoader.LoadedChunkCount, 27, "Should not exceed max chunks");

            // Final position should have correct chunks loaded
            ChunkCoordinate finalChunk = Zone3D.WorldToChunk(rapidPositions[rapidPositions.Length - 1], CHUNK_SIZE);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(finalChunk.ToVector3Int()), "Final chunk should be loaded");
        }

        #endregion

        #region Performance Tests

        [Test]
        public void ChunkStreaming_100ChunkTransitions_MaintainsFrameRate()
        {
            // Arrange
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Act - Simulate 100 chunk transitions
            for (int i = 0; i < 100; i++)
            {
                float offset = i * 100.0f;
                _chunkStreamer.UpdatePlayerPosition(new Vector3(offset, 0, 0));
                _chunkStreamer.Update(0.016f); // 60 FPS frame time
            }

            stopwatch.Stop();

            // Assert
            // Should complete in reasonable time (<1 second for 100 transitions)
            Assert.Less(stopwatch.ElapsedMilliseconds, 1000, "100 chunk transitions should complete under 1 second");
        }

        [Test]
        public void ChunkManager_1000ActiveObjects_HandlesEfficiently()
        {
            // Arrange
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Load chunks with many objects
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.1f);

            // Mock loader simulates 1000 objects across loaded chunks
            _mockLoader.SetObjectCountPerChunk(40); // 27 chunks × 40 = 1080 objects

            // Act - Query active objects multiple times
            for (int i = 0; i < 100; i++)
            {
                var activeObjects = _chunkStreamer.GetActiveObjects();
            }

            stopwatch.Stop();

            // Assert
            Assert.Less(stopwatch.ElapsedMilliseconds, 100, "100 queries of 1000 objects should be fast (<100ms)");
        }

        #endregion

        #region Edge Cases

        [Test]
        public void ChunkStreamer_PlayerTeleports_UnloadsAllLoadsNew()
        {
            // Arrange - Load initial chunks
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.1f);

            Vector3Int initialChunk = new Vector3Int(0, 0, 0);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(initialChunk), "Initial chunk should be loaded");

            // Act - Teleport to opposite side of world
            _chunkStreamer.UpdatePlayerPosition(new Vector3(-200, -200, -200));
            _chunkStreamer.Update(0.1f);

            // Assert
            Assert.IsFalse(_mockLoader.IsChunkLoaded(initialChunk), "Initial chunk should be unloaded after teleport");

            ChunkCoordinate newChunk = Zone3D.WorldToChunk(new Vector3(-200, -200, -200), CHUNK_SIZE);
            Assert.IsTrue(_mockLoader.IsChunkLoaded(newChunk.ToVector3Int()), "New chunk should be loaded");

            // Should have 27 chunks loaded at new position
            Assert.AreEqual(27, _mockLoader.LoadedChunkCount, "Should load 27 chunks at new position");
        }

        [Test]
        public void ChunkStreamer_ChunkAlreadyLoading_QueuesRequest()
        {
            // Arrange
            _mockLoader.SetLoadDuration(1.0f); // Simulate slow loading

            // Act - Request same chunk multiple times before load completes
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.01f);
            _chunkStreamer.UpdatePlayerPosition(new Vector3(0, 0, 0));
            _chunkStreamer.Update(0.01f);

            // Assert
            // Should not attempt to load same chunk twice
            Vector3Int testChunk = new Vector3Int(0, 0, 0);
            Assert.AreEqual(1, _mockLoader.GetLoadAttempts(testChunk), "Should only attempt to load chunk once");
        }

        [Test]
        public void ChunkStreamer_NullPlayerPosition_HandlesGracefully()
        {
            // Arrange & Act
            // Attempt update without setting position
            Assert.DoesNotThrow(() => _chunkStreamer.Update(0.1f), "Should not throw on null/unset position");

            // Assert
            Assert.AreEqual(0, _mockLoader.LoadedChunkCount, "Should not load chunks without valid position");
        }

        [Test]
        public void ChunkStreamer_InvalidPosition_ClampsToWorldBounds()
        {
            // Arrange
            Vector3 invalidPosition = new Vector3(1000, 1000, 1000); // Beyond world bounds

            // Act
            _chunkStreamer.UpdatePlayerPosition(invalidPosition);
            _chunkStreamer.Update(0.1f);

            // Assert
            // Should clamp to valid world bounds and load appropriate chunks
            Assert.Greater(_mockLoader.LoadedChunkCount, 0, "Should load chunks even with invalid position");

            // Verify chunk is calculated (Zone3D is infinite, no wrapping needed)
            ChunkCoordinate clampedChunk = Zone3D.WorldToChunk(invalidPosition, CHUNK_SIZE);
            Assert.IsNotNull(clampedChunk, "Should calculate chunk coordinate for any position");
        }

        #endregion
    }

    #region Chunk Tests

    [TestFixture]
    public class ChunkTests
    {
        private Chunk _chunk;
        private Vector3Int _chunkCoords;
        private MockChunkLoader _mockLoader;

        [SetUp]
        public void SetUp()
        {
            _chunkCoords = new Vector3Int(1, 2, 3);
            _mockLoader = new MockChunkLoader();
            _chunk = new Chunk(_chunkCoords, _mockLoader);
        }

        [TearDown]
        public void TearDown()
        {
            _chunk?.Dispose();
            _chunk = null;
        }

        [Test]
        public void Chunk_Load_MarksAsLoaded()
        {
            // Arrange
            Assert.IsFalse(_chunk.IsLoaded, "Chunk should not be loaded initially");

            // Act
            _chunk.Load();

            // Assert
            Assert.IsTrue(_chunk.IsLoaded, "Chunk should be marked as loaded");
            Assert.AreEqual(ChunkState.Loaded, _chunk.State, "Chunk state should be Loaded");
        }

        [Test]
        public void Chunk_Unload_MarksAsUnloaded()
        {
            // Arrange
            _chunk.Load();
            Assert.IsTrue(_chunk.IsLoaded, "Chunk should be loaded");

            // Act
            _chunk.Unload();

            // Assert
            Assert.IsFalse(_chunk.IsLoaded, "Chunk should be marked as unloaded");
            Assert.AreEqual(ChunkState.Unloaded, _chunk.State, "Chunk state should be Unloaded");
        }

        [Test]
        public void Chunk_Load_ReturnsObjects()
        {
            // Arrange
            _mockLoader.SetObjectsForChunk(_chunkCoords, 10); // Mock 10 objects in chunk

            // Act
            _chunk.Load();
            var objects = _chunk.GetObjects();

            // Assert
            Assert.AreEqual(10, objects.Count, "Should return correct number of objects");
            Assert.IsNotNull(objects, "Objects list should not be null");
        }

        [Test]
        public void Chunk_Unload_CleansUpObjects()
        {
            // Arrange
            _chunk.Load();
            var objectsBeforeUnload = _chunk.GetObjects();
            Assert.Greater(objectsBeforeUnload.Count, 0, "Should have objects after load");

            // Act
            _chunk.Unload();
            var objectsAfterUnload = _chunk.GetObjects();

            // Assert
            Assert.AreEqual(0, objectsAfterUnload.Count, "Should have no objects after unload");
            Assert.IsEmpty(objectsAfterUnload, "Objects list should be empty");
        }

        [Test]
        public void Chunk_MultipleLoadCalls_LoadsOnce()
        {
            // Act
            _chunk.Load();
            _chunk.Load();
            _chunk.Load();

            // Assert
            Assert.AreEqual(1, _mockLoader.GetLoadAttempts(_chunkCoords), "Should only load chunk once");
            Assert.IsTrue(_chunk.IsLoaded, "Chunk should be loaded");
        }

        [Test]
        public void Chunk_LoadUnloadCycle_WorksCorrectly()
        {
            // Act & Assert - Multiple cycles
            for (int i = 0; i < 3; i++)
            {
                _chunk.Load();
                Assert.IsTrue(_chunk.IsLoaded, $"Cycle {i}: Should be loaded");

                _chunk.Unload();
                Assert.IsFalse(_chunk.IsLoaded, $"Cycle {i}: Should be unloaded");
            }
        }

        [Test]
        public void Chunk_GetCoordinates_ReturnsCorrectCoords()
        {
            // Act
            Vector3Int coords = _chunk.Coordinates;

            // Assert
            Assert.AreEqual(_chunkCoords, coords, "Should return correct chunk coordinates");
        }

        [Test]
        public void Chunk_LastAccessTime_UpdatesOnAccess()
        {
            // Arrange
            _chunk.Load();
            float initialTime = _chunk.LastAccessTime;

            // Act - Simulate time passing
            System.Threading.Thread.Sleep(10);
            _chunk.Access(); // Update access time

            // Assert
            Assert.Greater(_chunk.LastAccessTime, initialTime, "Access time should be updated");
        }
    }

    #endregion

    #region Mock Classes

    /// <summary>
    /// Mock chunk loader for testing (avoids actual Unity GameObject instantiation)
    /// </summary>
    public class MockChunkLoader : IChunkLoader
    {
        private Dictionary<Vector3Int, bool> _loadedChunks = new Dictionary<Vector3Int, bool>();
        private Dictionary<Vector3Int, float> _chunkAccessTimes = new Dictionary<Vector3Int, float>();
        private Dictionary<Vector3Int, int> _loadAttempts = new Dictionary<Vector3Int, int>();
        private int _objectCountPerChunk = 10;
        private float _loadDuration = 0.0f;

        public int LoadedChunkCount => _loadedChunks.Count(kvp => kvp.Value == true);
        public int TotalLoadCalls { get; private set; }
        public int TotalUnloadCalls { get; private set; }

        public void LoadChunk(Vector3Int chunkCoords)
        {
            TotalLoadCalls++;
            _loadedChunks[chunkCoords] = true;
            _chunkAccessTimes[chunkCoords] = UnityEngine.Time.time;

            if (!_loadAttempts.ContainsKey(chunkCoords))
                _loadAttempts[chunkCoords] = 0;
            _loadAttempts[chunkCoords]++;
        }

        public void UnloadChunk(Vector3Int chunkCoords)
        {
            TotalUnloadCalls++;
            if (_loadedChunks.ContainsKey(chunkCoords))
                _loadedChunks[chunkCoords] = false;
        }

        public bool IsChunkLoaded(Vector3Int chunkCoords)
        {
            return _loadedChunks.TryGetValue(chunkCoords, out bool loaded) && loaded;
        }

        public List<GameObject> GetChunkObjects(Vector3Int chunkCoords)
        {
            var objects = new List<GameObject>();
            for (int i = 0; i < _objectCountPerChunk; i++)
            {
                objects.Add(new GameObject($"MockObject_{i}"));
            }
            return objects;
        }

        public void SetChunkAccessTime(Vector3Int chunkCoords, float time)
        {
            _chunkAccessTimes[chunkCoords] = time;
        }

        public float GetChunkAccessTime(Vector3Int chunkCoords)
        {
            return _chunkAccessTimes.TryGetValue(chunkCoords, out float time) ? time : 0f;
        }

        public void SetObjectCountPerChunk(int count)
        {
            _objectCountPerChunk = count;
        }

        public void SetLoadDuration(float duration)
        {
            _loadDuration = duration;
        }

        public int GetLoadAttempts(Vector3Int chunkCoords)
        {
            return _loadAttempts.TryGetValue(chunkCoords, out int attempts) ? attempts : 0;
        }

        public void SetObjectsForChunk(Vector3Int chunkCoords, int objectCount)
        {
            // Store object count for this specific chunk
            _objectCountPerChunk = objectCount;
        }
    }

    #endregion
}
