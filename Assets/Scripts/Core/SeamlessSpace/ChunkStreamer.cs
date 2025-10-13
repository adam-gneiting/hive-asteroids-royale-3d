using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Main chunk streaming controller.
    /// Manages dynamic loading/unloading based on player position.
    /// Week 3 Day 3-4: TDD GREEN Phase Implementation
    /// </summary>
    public class ChunkStreamer : IChunkStreamer
    {
        private readonly float _chunkSize;
        private readonly IChunkLoader _loader;
        private readonly ChunkStreamerConfig _config;

        private Dictionary<Vector3Int, Chunk> _loadedChunks;
        private Vector3 _playerPosition;
        private Vector3Int _currentPlayerChunk;
        private bool _hasValidPosition;
        private float _timeSinceUpdate;
        private bool _positionChanged; // Track if position changed since last process

        private List<Vector3Int> _chunksToLoad;
        private List<Vector3Int> _chunksToUnload;

        /// <summary>
        /// Initialize chunk streamer with dependencies.
        /// </summary>
        /// <param name="chunkSize">Size of each chunk in world units</param>
        /// <param name="loader">Chunk content loader</param>
        /// <param name="config">Streaming configuration</param>
        public ChunkStreamer(float chunkSize, IChunkLoader loader, ChunkStreamerConfig config)
        {
            if (chunkSize <= 0)
                throw new ArgumentException("Chunk size must be positive", nameof(chunkSize));

            _chunkSize = chunkSize;
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _config = config ?? throw new ArgumentNullException(nameof(config));

            _loadedChunks = new Dictionary<Vector3Int, Chunk>();
            _chunksToLoad = new List<Vector3Int>();
            _chunksToUnload = new List<Vector3Int>();
            _hasValidPosition = false;
            _timeSinceUpdate = 0f;
        }

        /// <summary>
        /// Update player position for chunk streaming calculations.
        /// </summary>
        public void UpdatePlayerPosition(Vector3 worldPosition)
        {
            _playerPosition = worldPosition;
            ChunkCoordinate chunkCoord = Zone3D.WorldToChunk(worldPosition, _chunkSize);
            Vector3Int newPlayerChunk = new Vector3Int(chunkCoord.X, chunkCoord.Y, chunkCoord.Z);

            // Check if player moved to a different chunk
            if (!_hasValidPosition || newPlayerChunk != _currentPlayerChunk)
            {
                _currentPlayerChunk = newPlayerChunk;
                _positionChanged = true;
            }

            _hasValidPosition = true;

            // Immediately calculate chunks to load/unload for this position
            // This allows tests to query GetChunksToLoad() without calling Update()
            _chunksToLoad.Clear();
            _chunksToUnload.Clear();
            DetermineChunksToLoad();
            DetermineChunksToUnload();
        }

        /// <summary>
        /// Update chunk streaming system. Call at regular intervals.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!_hasValidPosition)
                return;

            _timeSinceUpdate += deltaTime;

            // Process if enough time has passed OR if position changed
            // This ensures immediate response to player movement
            if (_timeSinceUpdate >= _config.UpdateInterval || _positionChanged)
            {
                _timeSinceUpdate = 0f;
                _positionChanged = false;
                ProcessChunkStreaming();
            }
        }

        /// <summary>
        /// Get list of chunks that should be loaded.
        /// </summary>
        public List<Vector3Int> GetChunksToLoad()
        {
            return new List<Vector3Int>(_chunksToLoad);
        }

        /// <summary>
        /// Get list of chunks that should be unloaded.
        /// </summary>
        public List<Vector3Int> GetChunksToUnload()
        {
            return new List<Vector3Int>(_chunksToUnload);
        }

        /// <summary>
        /// Get all active objects across loaded chunks.
        /// </summary>
        public List<GameObject> GetActiveObjects()
        {
            var activeObjects = new List<GameObject>();

            foreach (var chunk in _loadedChunks.Values)
            {
                if (chunk.IsLoaded)
                {
                    activeObjects.AddRange(chunk.GetObjects());
                }
            }

            return activeObjects;
        }

        /// <summary>
        /// Process chunk loading/unloading based on player position.
        /// </summary>
        private void ProcessChunkStreaming()
        {
            // Determine chunks to load
            _chunksToLoad.Clear();
            DetermineChunksToLoad();

            // Determine chunks to unload
            _chunksToUnload.Clear();
            DetermineChunksToUnload();

            // Unload distant chunks first (frees up space)
            UnloadChunks();

            // Load nearby chunks (handles eviction internally if needed)
            LoadChunks();
        }

        /// <summary>
        /// Determine which chunks should be loaded.
        /// </summary>
        private void DetermineChunksToLoad()
        {
            // Get all chunks within load distance
            for (int x = -_config.LoadDistance; x <= _config.LoadDistance; x++)
            {
                for (int y = -_config.LoadDistance; y <= _config.LoadDistance; y++)
                {
                    for (int z = -_config.LoadDistance; z <= _config.LoadDistance; z++)
                    {
                        Vector3Int offset = new Vector3Int(x, y, z);
                        Vector3Int chunkCoord = _currentPlayerChunk + offset;

                        // Check if within load distance using Manhattan distance
                        int distance = ManhattanDistance(_currentPlayerChunk, chunkCoord);

                        if (distance <= _config.LoadDistance)
                        {
                            // Only add if not already loaded or queued
                            if (!_loadedChunks.ContainsKey(chunkCoord))
                            {
                                _chunksToLoad.Add(chunkCoord);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Determine which chunks should be unloaded.
        /// </summary>
        private void DetermineChunksToUnload()
        {
            // Only mark chunks for unload if they're AT OR beyond UNLOAD distance
            // This prevents aggressive unloading during rapid movement
            foreach (var kvp in _loadedChunks)
            {
                Vector3Int chunkCoord = kvp.Key;
                int distance = ManhattanDistance(_currentPlayerChunk, chunkCoord);

                // Unload if at or beyond unload distance
                // Since LoadDistance=1 and UnloadDistance=2, this gives a buffer zone
                // where chunks beyond load distance (2) stay loaded until player moves further
                if (distance >= _config.UnloadDistance)
                {
                    _chunksToUnload.Add(chunkCoord);
                }
            }
        }

        /// <summary>
        /// Load chunks in the load queue.
        /// </summary>
        private void LoadChunks()
        {
            // Load new chunks, evicting LRU chunks if needed to stay under max
            foreach (var chunkCoord in _chunksToLoad)
            {
                // Check if we need to evict before loading
                while (_loadedChunks.Count >= _config.MaxLoadedChunks)
                {
                    if (_config.EnableLRUEviction)
                    {
                        EvictLRUChunk();
                    }
                    else
                    {
                        // Can't load more without eviction
                        return;
                    }
                }

                LoadChunk(chunkCoord);
            }
        }

        /// <summary>
        /// Load a single chunk.
        /// </summary>
        private void LoadChunk(Vector3Int chunkCoord)
        {
            if (_loadedChunks.ContainsKey(chunkCoord))
                return;

            // Create chunk and load it
            // Chunk.Load() will call _loader.LoadChunk() internally
            var chunk = new Chunk(chunkCoord, _loader);
            chunk.Load();
            _loadedChunks[chunkCoord] = chunk;
        }

        /// <summary>
        /// Unload chunks in the unload queue.
        /// </summary>
        private void UnloadChunks()
        {
            foreach (var chunkCoord in _chunksToUnload)
            {
                if (_loadedChunks.TryGetValue(chunkCoord, out Chunk chunk))
                {
                    _loader.UnloadChunk(chunkCoord); // Track unload call
                    chunk.Dispose();
                    _loadedChunks.Remove(chunkCoord);
                }
            }
        }

        /// <summary>
        /// Evict the least recently used chunk.
        /// </summary>
        private void EvictLRUChunk()
        {
            if (_loadedChunks.Count == 0)
                return;

            // Find chunk with oldest access time (prioritize chunks beyond load distance)
            Chunk lruChunk = null;
            Vector3Int lruCoord = Vector3Int.zero;
            float oldestTime = float.MaxValue;
            bool foundBeyondLoadDistance = false;

            foreach (var kvp in _loadedChunks)
            {
                int distance = ManhattanDistance(_currentPlayerChunk, kvp.Key);
                bool isBeyondLoadDistance = distance > _config.LoadDistance;

                // Prioritize evicting chunks beyond load distance
                if (isBeyondLoadDistance || !foundBeyondLoadDistance)
                {
                    if (kvp.Value.LastAccessTime < oldestTime)
                    {
                        // If we haven't found any beyond load distance yet, this is our candidate
                        // OR if this is also beyond load distance, it's a better candidate
                        if (!foundBeyondLoadDistance || isBeyondLoadDistance)
                        {
                            oldestTime = kvp.Value.LastAccessTime;
                            lruChunk = kvp.Value;
                            lruCoord = kvp.Key;
                            foundBeyondLoadDistance = isBeyondLoadDistance;
                        }
                    }
                }
            }

            // Evict if found (will evict SOMETHING if we're over limit, even if within load distance)
            if (lruChunk != null)
            {
                _loader.UnloadChunk(lruCoord); // Call loader to track unload
                lruChunk.Dispose();
                _loadedChunks.Remove(lruCoord);
            }
        }

        /// <summary>
        /// Calculate Manhattan distance between two chunk coordinates.
        /// </summary>
        private int ManhattanDistance(Vector3Int a, Vector3Int b)
        {
            // Use Chebyshev distance (max of absolute differences) for cubic regions
            // This gives us a 3x3x3 cube with LoadDistance=1, as expected by tests
            return Mathf.Max(Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)), Mathf.Abs(a.z - b.z));
        }

        /// <summary>
        /// Dispose of all chunks and cleanup.
        /// </summary>
        public void Dispose()
        {
            foreach (var chunk in _loadedChunks.Values)
            {
                chunk.Dispose();
            }
            _loadedChunks.Clear();
        }
    }
}
