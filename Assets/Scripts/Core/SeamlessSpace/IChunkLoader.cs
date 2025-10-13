using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Interface for chunk content generation.
    /// Implementations define what objects appear in each chunk.
    /// </summary>
    public interface IChunkLoader
    {
        /// <summary>
        /// Load content for a chunk.
        /// </summary>
        /// <param name="chunkCoords">Chunk coordinate to load</param>
        void LoadChunk(Vector3Int chunkCoords);

        /// <summary>
        /// Unload/cleanup chunk content.
        /// </summary>
        /// <param name="chunkCoords">Chunk coordinate to unload</param>
        void UnloadChunk(Vector3Int chunkCoords);

        /// <summary>
        /// Check if a chunk is currently loaded.
        /// </summary>
        /// <param name="chunkCoords">Chunk coordinate to check</param>
        /// <returns>True if chunk is loaded</returns>
        bool IsChunkLoaded(Vector3Int chunkCoords);

        /// <summary>
        /// Get all objects in a loaded chunk.
        /// </summary>
        /// <param name="chunkCoords">Chunk coordinate</param>
        /// <returns>List of GameObjects in chunk</returns>
        List<GameObject> GetChunkObjects(Vector3Int chunkCoords);
    }
}
