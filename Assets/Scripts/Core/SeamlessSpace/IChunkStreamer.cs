using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Interface for chunk streaming controller.
    /// </summary>
    public interface IChunkStreamer : IDisposable
    {
        /// <summary>
        /// Update player position for chunk streaming.
        /// </summary>
        void UpdatePlayerPosition(Vector3 worldPosition);

        /// <summary>
        /// Update chunk streaming system (call per frame or at intervals).
        /// </summary>
        void Update(float deltaTime);

        /// <summary>
        /// Get list of chunks that should be loaded.
        /// </summary>
        List<Vector3Int> GetChunksToLoad();

        /// <summary>
        /// Get list of chunks that should be unloaded.
        /// </summary>
        List<Vector3Int> GetChunksToUnload();

        /// <summary>
        /// Get all currently active objects across loaded chunks.
        /// </summary>
        List<GameObject> GetActiveObjects();
    }
}
