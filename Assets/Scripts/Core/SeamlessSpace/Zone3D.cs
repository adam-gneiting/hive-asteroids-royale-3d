using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Zone3D: Core coordinate system for seamless infinite 3D space.
    /// Manages chunk-based spatial partitioning and coordinate transformations.
    ///
    /// Week 3 Day 1-2: TDD Implementation
    /// Coverage Target: 90%+
    /// Performance: Coordinate conversions <1ms
    ///
    /// Key Features:
    /// - World to chunk coordinate conversion
    /// - Local position within chunks
    /// - Boundary detection and crossing
    /// - Adjacent chunk calculation
    /// - Distance measurements (Manhattan & Euclidean)
    /// </summary>
    public static class Zone3D
    {
        private const float MIN_CHUNK_SIZE = 0.001f;

        #region Coordinate Conversion

        /// <summary>
        /// Converts world position to chunk coordinate.
        /// Uses floor division to handle negative coordinates correctly.
        /// </summary>
        /// <param name="worldPosition">Position in world space</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <returns>Chunk coordinate containing the position</returns>
        public static ChunkCoordinate WorldToChunk(Vector3 worldPosition, float chunkSize)
        {
            ValidateChunkSize(chunkSize);

            // Floor division for correct negative coordinate handling
            int x = Mathf.FloorToInt(worldPosition.x / chunkSize);
            int y = Mathf.FloorToInt(worldPosition.y / chunkSize);
            int z = Mathf.FloorToInt(worldPosition.z / chunkSize);

            return new ChunkCoordinate(x, y, z);
        }

        /// <summary>
        /// Converts chunk coordinate to world position (chunk origin).
        /// </summary>
        /// <param name="chunk">Chunk coordinate</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <returns>World position of chunk origin (min corner)</returns>
        public static Vector3 ChunkToWorld(ChunkCoordinate chunk, float chunkSize)
        {
            ValidateChunkSize(chunkSize);

            return new Vector3(
                chunk.X * chunkSize,
                chunk.Y * chunkSize,
                chunk.Z * chunkSize
            );
        }

        /// <summary>
        /// Gets the chunk coordinate containing the given position.
        /// Alias for WorldToChunk for clarity.
        /// </summary>
        public static ChunkCoordinate GetChunkAtPosition(Vector3 position, float chunkSize)
        {
            return WorldToChunk(position, chunkSize);
        }

        /// <summary>
        /// Gets the local position within a chunk (0 to chunkSize).
        /// </summary>
        /// <param name="worldPosition">Position in world space</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <returns>Position relative to chunk origin</returns>
        public static Vector3 GetLocalPositionInChunk(Vector3 worldPosition, float chunkSize)
        {
            ValidateChunkSize(chunkSize);

            ChunkCoordinate chunk = WorldToChunk(worldPosition, chunkSize);
            Vector3 chunkOrigin = ChunkToWorld(chunk, chunkSize);

            return worldPosition - chunkOrigin;
        }

        #endregion

        #region Adjacent Chunks

        /// <summary>
        /// Gets all 26 adjacent chunks (3x3x3 minus center).
        /// </summary>
        /// <param name="center">Center chunk coordinate</param>
        /// <returns>List of adjacent chunk coordinates</returns>
        public static List<ChunkCoordinate> GetAdjacentChunks(ChunkCoordinate center)
        {
            List<ChunkCoordinate> adjacent = new List<ChunkCoordinate>(26);

            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    for (int z = -1; z <= 1; z++)
                    {
                        // Skip center
                        if (x == 0 && y == 0 && z == 0)
                            continue;

                        adjacent.Add(new ChunkCoordinate(
                            center.X + x,
                            center.Y + y,
                            center.Z + z
                        ));
                    }
                }
            }

            return adjacent;
        }

        /// <summary>
        /// Gets the neighboring chunk in a specific direction.
        /// </summary>
        /// <param name="chunk">Current chunk</param>
        /// <param name="direction">Direction offset</param>
        /// <returns>Neighbor chunk coordinate</returns>
        public static ChunkCoordinate GetNeighborInDirection(ChunkCoordinate chunk, Vector3Int direction)
        {
            return new ChunkCoordinate(
                chunk.X + direction.x,
                chunk.Y + direction.y,
                chunk.Z + direction.z
            );
        }

        #endregion

        #region Boundary Detection

        /// <summary>
        /// Checks if a position is near a chunk boundary.
        /// </summary>
        /// <param name="worldPosition">Position to check</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <param name="threshold">Distance threshold from boundary</param>
        /// <returns>True if within threshold of any boundary</returns>
        public static bool IsNearBoundary(Vector3 worldPosition, float chunkSize, float threshold)
        {
            ValidateChunkSize(chunkSize);

            Vector3 localPos = GetLocalPositionInChunk(worldPosition, chunkSize);

            // Check distance to each boundary
            bool nearXMin = localPos.x < threshold;
            bool nearXMax = localPos.x > (chunkSize - threshold);
            bool nearYMin = localPos.y < threshold;
            bool nearYMax = localPos.y > (chunkSize - threshold);
            bool nearZMin = localPos.z < threshold;
            bool nearZMax = localPos.z > (chunkSize - threshold);

            return nearXMin || nearXMax || nearYMin || nearYMax || nearZMin || nearZMax;
        }

        /// <summary>
        /// Checks if movement from start to end crosses a chunk boundary.
        /// </summary>
        /// <param name="startPos">Starting position</param>
        /// <param name="endPos">Ending position</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <returns>True if movement crosses any boundary</returns>
        public static bool CrossesBoundary(Vector3 startPos, Vector3 endPos, float chunkSize)
        {
            ValidateChunkSize(chunkSize);

            ChunkCoordinate startChunk = WorldToChunk(startPos, chunkSize);
            ChunkCoordinate endChunk = WorldToChunk(endPos, chunkSize);

            return startChunk != endChunk;
        }

        /// <summary>
        /// Gets all boundaries crossed by movement from start to end.
        /// </summary>
        /// <param name="startPos">Starting position</param>
        /// <param name="endPos">Ending position</param>
        /// <param name="chunkSize">Size of each chunk</param>
        /// <returns>List of crossed boundary directions</returns>
        public static List<BoundaryDirection> GetCrossedBoundaries(Vector3 startPos, Vector3 endPos, float chunkSize)
        {
            ValidateChunkSize(chunkSize);

            List<BoundaryDirection> crossed = new List<BoundaryDirection>();

            ChunkCoordinate startChunk = WorldToChunk(startPos, chunkSize);
            ChunkCoordinate endChunk = WorldToChunk(endPos, chunkSize);

            // Check each axis
            if (endChunk.X > startChunk.X)
                crossed.Add(BoundaryDirection.XPositive);
            else if (endChunk.X < startChunk.X)
                crossed.Add(BoundaryDirection.XNegative);

            if (endChunk.Y > startChunk.Y)
                crossed.Add(BoundaryDirection.YPositive);
            else if (endChunk.Y < startChunk.Y)
                crossed.Add(BoundaryDirection.YNegative);

            if (endChunk.Z > startChunk.Z)
                crossed.Add(BoundaryDirection.ZPositive);
            else if (endChunk.Z < startChunk.Z)
                crossed.Add(BoundaryDirection.ZNegative);

            return crossed;
        }

        #endregion

        #region Distance Measurements

        /// <summary>
        /// Calculates Manhattan distance between two chunks.
        /// </summary>
        public static int ManhattanDistance(ChunkCoordinate a, ChunkCoordinate b)
        {
            return a.ManhattanDistanceTo(b);
        }

        /// <summary>
        /// Calculates Euclidean distance between two chunks.
        /// </summary>
        public static float EuclideanDistance(ChunkCoordinate a, ChunkCoordinate b)
        {
            return a.EuclideanDistanceTo(b);
        }

        #endregion

        #region Validation

        private static void ValidateChunkSize(float chunkSize)
        {
            if (chunkSize <= 0)
            {
                throw new ArgumentException($"Chunk size must be positive. Got: {chunkSize}");
            }

            if (chunkSize < MIN_CHUNK_SIZE)
            {
                throw new ArgumentException($"Chunk size too small. Minimum: {MIN_CHUNK_SIZE}, Got: {chunkSize}");
            }
        }

        #endregion
    }
}
