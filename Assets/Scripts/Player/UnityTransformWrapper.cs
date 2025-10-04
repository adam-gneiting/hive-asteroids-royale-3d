using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// Unity Transform wrapper for production use
    /// </summary>
    public class UnityTransformWrapper : ITransformWrapper
    {
        private readonly Transform transform;

        public UnityTransformWrapper(Transform transform)
        {
            this.transform = transform;
        }

        public Vector3 Position
        {
            get => transform.position;
            set => transform.position = value;
        }
    }
}
