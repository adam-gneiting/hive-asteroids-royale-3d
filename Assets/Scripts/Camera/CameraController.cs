using UnityEngine;

namespace HiveAsteroids.Camera
{
    /// <summary>
    /// CameraController - Week 2 Day 3-4
    /// TDD Implementation - GREEN Phase
    ///
    /// Features:
    /// - Camera follow with configurable offset
    /// - Smooth interpolation (lerp-based)
    /// - Camera looks at player position (tracks player)
    ///
    /// Unity MonoBehaviour Implementation
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Follow Settings")]
        [SerializeField]
        [Tooltip("Target transform to follow (usually the player ship)")]
        private Transform target;

        [SerializeField]
        [Tooltip("Offset from target position")]
        private Vector3 followOffset = new Vector3(0, 5, -10);

        [SerializeField]
        [Tooltip("Follow speed - higher values = faster camera tracking")]
        private float followSpeed = 100.0f;

        #endregion

        #region Properties

        /// <summary>
        /// Get the current follow offset
        /// </summary>
        public Vector3 FollowOffset => followOffset;

        /// <summary>
        /// Get the current follow speed
        /// </summary>
        public float FollowSpeed => followSpeed;

        #endregion

        #region Public Methods

        /// <summary>
        /// Set the target to follow
        /// </summary>
        /// <param name="newTarget">Transform to follow</param>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        /// <summary>
        /// Set camera follow offset
        /// </summary>
        /// <param name="offset">Offset vector from target</param>
        public void SetFollowOffset(Vector3 offset)
        {
            followOffset = offset;
        }

        /// <summary>
        /// Set follow speed for smoothing
        /// </summary>
        /// <param name="speed">Lerp speed (higher = faster)</param>
        public void SetFollowSpeed(float speed)
        {
            if (speed > 0)
            {
                followSpeed = speed;
            }
        }

        /// <summary>
        /// Manual update for testing (called by tests instead of Unity's Update)
        /// </summary>
        /// <param name="deltaTime">Time since last frame</param>
        public void ManualUpdate(float deltaTime)
        {
            UpdateCameraPosition(deltaTime);
        }

        #endregion

        #region Unity Lifecycle

        private void LateUpdate()
        {
            // Use LateUpdate to ensure camera updates after player movement
            UpdateCameraPosition(Time.deltaTime);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Update camera position and rotation
        /// </summary>
        /// <param name="deltaTime">Time since last frame</param>
        private void UpdateCameraPosition(float deltaTime)
        {
            if (target == null)
            {
                return;
            }

            // Calculate target position with offset
            Vector3 targetPosition = target.position + followOffset;

            // Smooth camera follow using lerp
            // Clamp lerp factor to allow instant positioning at high speeds
            float lerpFactor = Mathf.Min(1.0f, followSpeed * deltaTime);

            // Lerp position
            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                lerpFactor
            );

            // Camera looks at the target player position
            // Calculate direction from camera to player
            Vector3 directionToTarget = target.position - transform.position;

            // Only update rotation if there's a valid direction
            if (directionToTarget.sqrMagnitude > 0.001f)
            {
                // Create rotation that looks at the player
                Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
                transform.rotation = targetRotation;
            }
        }

        #endregion

        #region Gizmos (Editor Visualization)

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (target != null)
            {
                // Draw line from camera to target
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, target.position);

                // Draw target position with offset
                Vector3 targetPos = target.position + followOffset;
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(targetPos, 0.5f);

                // Draw camera position
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position, 0.3f);
            }
        }
#endif

        #endregion
    }
}
