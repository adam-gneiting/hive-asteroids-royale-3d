using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Adapter to make static Zone3D class work with IZone3D interface.
    /// </summary>
    public class Zone3DAdapter : IZone3D
    {
        private readonly Zone3DConfig _config;

        public Zone3DAdapter(Zone3DConfig config)
        {
            _config = config;
        }

        public Vector3Int WorldToChunk(Vector3 worldPosition)
        {
            var chunkCoord = Zone3D.WorldToChunk(worldPosition, _config.ChunkSize);
            return new Vector3Int(chunkCoord.X, chunkCoord.Y, chunkCoord.Z);
        }

        public Vector3 ChunkToWorld(Vector3Int chunkCoords)
        {
            var chunkCoord = new ChunkCoordinate(chunkCoords.x, chunkCoords.y, chunkCoords.z);
            return Zone3D.ChunkToWorld(chunkCoord, _config.ChunkSize);
        }

        public bool IsValidChunk(Vector3Int chunkCoords)
        {
            // Check if chunk is within world bounds
            int maxChunk = _config.ChunksPerAxis / 2;
            int minChunk = -maxChunk;

            return chunkCoords.x >= minChunk && chunkCoords.x <= maxChunk &&
                   chunkCoords.y >= minChunk && chunkCoords.y <= maxChunk &&
                   chunkCoords.z >= minChunk && chunkCoords.z <= maxChunk;
        }

        public Vector3 WrapPosition(Vector3 worldPosition)
        {
            if (!_config.EnableBoundaryWrapping)
                return worldPosition;

            float halfWorld = _config.WorldSize / 2f;

            return new Vector3(
                WrapCoordinate(worldPosition.x, halfWorld),
                WrapCoordinate(worldPosition.y, halfWorld),
                WrapCoordinate(worldPosition.z, halfWorld)
            );
        }

        public int ManhattanDistance(Vector3Int a, Vector3Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) + Mathf.Abs(a.z - b.z);
        }

        private float WrapCoordinate(float value, float halfWorld)
        {
            if (value > halfWorld)
                return value - _config.WorldSize;
            if (value < -halfWorld)
                return value + _config.WorldSize;
            return value;
        }
    }
}
