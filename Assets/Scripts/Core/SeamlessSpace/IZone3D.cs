using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Interface for Zone3D coordinate system operations.
    /// </summary>
    public interface IZone3D
    {
        /// <summary>
        /// Convert world position to chunk coordinate.
        /// </summary>
        Vector3Int WorldToChunk(Vector3 worldPosition);

        /// <summary>
        /// Convert chunk coordinate to world position (chunk origin).
        /// </summary>
        Vector3 ChunkToWorld(Vector3Int chunkCoords);

        /// <summary>
        /// Check if a chunk coordinate is valid within world bounds.
        /// </summary>
        bool IsValidChunk(Vector3Int chunkCoords);

        /// <summary>
        /// Wrap a world position to valid world bounds.
        /// </summary>
        Vector3 WrapPosition(Vector3 worldPosition);

        /// <summary>
        /// Calculate Manhattan distance between two chunk coordinates.
        /// </summary>
        int ManhattanDistance(Vector3Int a, Vector3Int b);
    }
}
