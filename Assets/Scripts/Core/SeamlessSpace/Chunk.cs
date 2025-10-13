using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Represents a single loaded chunk with lifecycle management.
    /// Week 3 Day 3-4: Chunk Streaming System
    /// </summary>
    public class Chunk : IDisposable
    {
        private readonly IChunkLoader _loader;
        private List<GameObject> _objects;

        /// <summary>
        /// Chunk coordinate in chunk space.
        /// </summary>
        public Vector3Int Coordinates { get; }

        /// <summary>
        /// Current lifecycle state of the chunk.
        /// </summary>
        public ChunkState State { get; private set; }

        /// <summary>
        /// Last time this chunk was accessed (for LRU).
        /// </summary>
        public float LastAccessTime { get; private set; }

        /// <summary>
        /// True if chunk is fully loaded.
        /// </summary>
        public bool IsLoaded => State == ChunkState.Loaded;

        /// <summary>
        /// True if chunk is currently loading.
        /// </summary>
        public bool IsLoading => State == ChunkState.Loading;

        /// <summary>
        /// Creates a new chunk at the specified coordinates.
        /// </summary>
        public Chunk(Vector3Int coordinates, IChunkLoader loader)
        {
            Coordinates = coordinates;
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _objects = new List<GameObject>();
            State = ChunkState.Unloaded;
            LastAccessTime = 0f;
        }

        /// <summary>
        /// Load chunk content.
        /// </summary>
        public void Load()
        {
            if (State == ChunkState.Loaded || State == ChunkState.Loading)
                return;

            State = ChunkState.Loading;
            _loader.LoadChunk(Coordinates);

            // Get loaded objects from loader
            _objects = _loader.GetChunkObjects(Coordinates);

            State = ChunkState.Loaded;
            Access(); // Mark as accessed on load
        }

        /// <summary>
        /// Unload chunk content and cleanup.
        /// </summary>
        public void Unload()
        {
            if (State == ChunkState.Unloaded)
                return;

            State = ChunkState.Unloading;
            _loader.UnloadChunk(Coordinates);
            _objects.Clear();
            State = ChunkState.Unloaded;
        }

        /// <summary>
        /// Get all objects in this chunk.
        /// </summary>
        public List<GameObject> GetObjects()
        {
            return _objects;
        }

        /// <summary>
        /// Mark chunk as recently accessed (for LRU tracking).
        /// </summary>
        public void Access()
        {
            // Update to current time
            // In tests, this will be updated via direct assignment or system time
            float currentTime = Time.realtimeSinceStartup;

            // Fallback to DateTime if Unity time is not available (edit mode tests)
            if (currentTime == 0)
            {
                currentTime = (float)System.DateTime.UtcNow.Ticks / System.TimeSpan.TicksPerSecond;
            }

            LastAccessTime = currentTime;
        }

        /// <summary>
        /// Dispose of chunk resources.
        /// </summary>
        public void Dispose()
        {
            if (State != ChunkState.Unloaded)
            {
                Unload();
            }
        }
    }
}
