using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// Unity Rigidbody wrapper for production use (direct property access - no reflection)
    /// Provides high-performance bridge between PlayerController and Unity's Rigidbody
    /// </summary>
    public class UnityRigidbodyWrapper : IRigidbodyWrapper
    {
        private readonly Rigidbody rigidbody;

        public UnityRigidbodyWrapper(Rigidbody rigidbody)
        {
            this.rigidbody = rigidbody;
        }

        public Vector3 Velocity
        {
            get => rigidbody.linearVelocity;
            set => rigidbody.linearVelocity = value;
        }

        public Vector3 AngularVelocity
        {
            get => rigidbody.angularVelocity;
            set => rigidbody.angularVelocity = value;
        }

        public Vector3 Position
        {
            get => rigidbody.position;
            set => rigidbody.position = value;
        }

        public void AddForce(Vector3 force)
        {
            rigidbody.AddForce(force);
        }

        public void AddTorque(Vector3 torque)
        {
            rigidbody.AddTorque(torque);
        }
    }
}
