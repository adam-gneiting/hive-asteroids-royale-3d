using System;
using UnityEngine;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Represents a chunk coordinate in 3D space.
    /// Chunks are discrete integer coordinates that divide infinite space into manageable sections.
    /// Week 3 Day 1-2: Core coordinate system component
    /// </summary>
    [Serializable]
    public struct ChunkCoordinate : IEquatable<ChunkCoordinate>
    {
        public int X;
        public int Y;
        public int Z;

        public ChunkCoordinate(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        #region Equality & Comparison

        public bool Equals(ChunkCoordinate other)
        {
            return X == other.X && Y == other.Y && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is ChunkCoordinate other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + X.GetHashCode();
                hash = hash * 31 + Y.GetHashCode();
                hash = hash * 31 + Z.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(ChunkCoordinate left, ChunkCoordinate right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ChunkCoordinate left, ChunkCoordinate right)
        {
            return !left.Equals(right);
        }

        #endregion

        #region Arithmetic Operators

        public static ChunkCoordinate operator +(ChunkCoordinate a, ChunkCoordinate b)
        {
            return new ChunkCoordinate(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }

        public static ChunkCoordinate operator -(ChunkCoordinate a, ChunkCoordinate b)
        {
            return new ChunkCoordinate(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }

        public static ChunkCoordinate operator +(ChunkCoordinate a, Vector3Int offset)
        {
            return new ChunkCoordinate(a.X + offset.x, a.Y + offset.y, a.Z + offset.z);
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Manhattan distance between two chunk coordinates.
        /// </summary>
        public int ManhattanDistanceTo(ChunkCoordinate other)
        {
            return Mathf.Abs(X - other.X) + Mathf.Abs(Y - other.Y) + Mathf.Abs(Z - other.Z);
        }

        /// <summary>
        /// Euclidean distance between two chunk coordinates.
        /// </summary>
        public float EuclideanDistanceTo(ChunkCoordinate other)
        {
            int dx = X - other.X;
            int dy = Y - other.Y;
            int dz = Z - other.Z;
            return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public Vector3Int ToVector3Int()
        {
            return new Vector3Int(X, Y, Z);
        }

        public override string ToString()
        {
            return $"ChunkCoordinate({X}, {Y}, {Z})";
        }

        #endregion
    }
}
