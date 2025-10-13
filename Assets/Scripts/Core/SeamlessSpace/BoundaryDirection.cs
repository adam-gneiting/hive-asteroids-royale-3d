using System;

namespace HiveAsteroids.Core.SeamlessSpace
{
    /// <summary>
    /// Represents the 6 boundary directions in 3D space.
    /// Used for portal system and boundary crossing detection.
    /// Week 3 Day 1-2: Supporting type for Zone3D
    /// </summary>
    [Flags]
    public enum BoundaryDirection
    {
        None = 0,
        XPositive = 1 << 0,  // Right
        XNegative = 1 << 1,  // Left
        YPositive = 1 << 2,  // Up
        YNegative = 1 << 3,  // Down
        ZPositive = 1 << 4,  // Forward
        ZNegative = 1 << 5,  // Back
    }
}
