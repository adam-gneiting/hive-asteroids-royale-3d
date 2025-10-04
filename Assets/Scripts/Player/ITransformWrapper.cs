using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// Interface for Transform wrapper to enable testability without reflection
    /// </summary>
    public interface ITransformWrapper
    {
        Vector3 Position { get; set; }
    }
}
