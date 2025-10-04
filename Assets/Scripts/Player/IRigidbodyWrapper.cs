using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// Interface for Rigidbody wrapper to enable testability without reflection
    /// Replaces reflection-based property access with direct interface calls
    /// </summary>
    public interface IRigidbodyWrapper
    {
        Vector3 Velocity { get; set; }
        Vector3 AngularVelocity { get; set; }
        Vector3 Position { get; set; }
        void AddForce(Vector3 force);
        void AddTorque(Vector3 torque);
    }
}
