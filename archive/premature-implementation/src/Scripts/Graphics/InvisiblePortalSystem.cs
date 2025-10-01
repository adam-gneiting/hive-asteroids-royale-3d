/**
 * Invisible Portal System
 * Hive Asteroids Royale 3D - Portal Boundary Management
 *
 * Manages invisible portal boundaries that create seamless infinite space
 * illusion while enabling tactical flanking mechanics.
 *
 * @version 1.0.0
 * @author SPARC Implementation Team
 */

using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroidsRoyale3D.Graphics
{
    /// <summary>
    /// Portal axis enumeration for 3D space boundaries
    /// </summary>
    public enum PortalAxis
    {
        XPositive,  // East boundary
        XNegative,  // West boundary
        YPositive,  // Top boundary
        YNegative,  // Bottom boundary
        ZPositive,  // North boundary
        ZNegative   // South boundary
    }

    /// <summary>
    /// Portal transition data for smooth movement
    /// </summary>
    [System.Serializable]
    public class PortalTransition
    {
        public string playerId;
        public float startTime;
        public float duration;
        public Vector3 startPosition;
        public Vector3 endPosition;
        public Vector3 startVelocity;
        public Vector3 endVelocity;
        public bool isActive;
    }

    /// <summary>
    /// Portal boundary configuration
    /// </summary>
    [System.Serializable]
    public class PortalBoundary
    {
        public PortalAxis axis;
        public Vector3 position;
        public Vector3 normal;
        public Vector3 tangent;
        public Vector3 bitangent;
        public Transform oppositePortal;
        public PortalVisibilityState visibilityState;
        public bool isActive;
        public float triggerDistance;

        [Header("Visual Components")]
        public MeshRenderer barrierMesh;
        public ParticleSystem particleEffects;
        public Material energyFieldMaterial;
        public Light glowEffect;

        public PortalBoundary(PortalAxis portalAxis, Vector3 pos, Vector3 norm)
        {
            axis = portalAxis;
            position = pos;
            normal = norm;
            visibilityState = PortalVisibilityState.Invisible;
            isActive = true;
            triggerDistance = 5.0f;
            CalculateTangents();
        }

        /// <summary>
        /// Calculate orthogonal tangent vectors for portal plane
        /// </summary>
        private void CalculateTangents()
        {
            if (Mathf.Abs(normal.y) > 0.8f)
            {
                // Vertical portal (top/bottom)
                tangent = Vector3.right;
                bitangent = Vector3.Cross(normal, tangent).normalized;
            }
            else
            {
                // Horizontal portal (sides)
                tangent = Vector3.up;
                bitangent = Vector3.Cross(normal, tangent).normalized;
            }

            tangent = tangent.normalized;
        }
    }

    /// <summary>
    /// Invisible portal system for seamless infinite space
    /// </summary>
    public class InvisiblePortalSystem : MonoBehaviour
    {
        [Header("Portal Configuration")]
        [SerializeField] private float worldSizeX = 1000f;
        [SerializeField] private float worldSizeY = 500f;
        [SerializeField] private float worldSizeZ = 1000f;
        [SerializeField] private float portalTransitionTime = 0.15f;
        [SerializeField] private float portalExitOffset = 2.0f;

        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugVisualization = false;
        [SerializeField] private bool logPortalTransitions = false;

        // Core Data
        private PortalBoundary[] portalBoundaries = new PortalBoundary[6];
        private Dictionary<string, PortalTransition> activeTransitions;
        private List<GameObject> trackedObjects;

        // Events
        public System.Action<string, Vector3, Vector3> OnPortalTransition;
        public System.Action<PortalAxis, PortalVisibilityState> OnPortalVisibilityChanged;

        // Properties
        public Vector3 WorldSize => new Vector3(worldSizeX, worldSizeY, worldSizeZ);
        public PortalBoundary[] Boundaries => portalBoundaries;

        void Awake()
        {
            activeTransitions = new Dictionary<string, PortalTransition>();
            trackedObjects = new List<GameObject>();
        }

        /// <summary>
        /// Initialize the invisible portal system
        /// </summary>
        public void Initialize(Transform[] boundaryTransforms = null)
        {
            CreatePortalBoundaries(boundaryTransforms);
            SetupPortalLinks();
            ConfigureInvisibleState();
            StartTransitionTracking();

            if (enableDebugVisualization)
            {
                CreateDebugVisualization();
            }
        }

        /// <summary>
        /// Create six portal boundaries for 3D space
        /// </summary>
        private void CreatePortalBoundaries(Transform[] boundaryTransforms)
        {
            var halfX = worldSizeX * 0.5f;
            var halfY = worldSizeY * 0.5f;
            var halfZ = worldSizeZ * 0.5f;

            // X-axis portals (East/West)
            portalBoundaries[0] = new PortalBoundary(
                PortalAxis.XPositive,
                new Vector3(halfX, 0, 0),
                Vector3.left
            );

            portalBoundaries[1] = new PortalBoundary(
                PortalAxis.XNegative,
                new Vector3(-halfX, 0, 0),
                Vector3.right
            );

            // Y-axis portals (Top/Bottom)
            portalBoundaries[2] = new PortalBoundary(
                PortalAxis.YPositive,
                new Vector3(0, halfY, 0),
                Vector3.down
            );

            portalBoundaries[3] = new PortalBoundary(
                PortalAxis.YNegative,
                new Vector3(0, -halfY, 0),
                Vector3.up
            );

            // Z-axis portals (North/South)
            portalBoundaries[4] = new PortalBoundary(
                PortalAxis.ZPositive,
                new Vector3(0, 0, halfZ),
                Vector3.back
            );

            portalBoundaries[5] = new PortalBoundary(
                PortalAxis.ZNegative,
                new Vector3(0, 0, -halfZ),
                Vector3.forward
            );

            // Link with provided transforms if available
            if (boundaryTransforms != null && boundaryTransforms.Length >= 6)
            {
                for (int i = 0; i < 6 && i < boundaryTransforms.Length; i++)
                {
                    if (boundaryTransforms[i] != null)
                    {
                        AttachVisualComponents(portalBoundaries[i], boundaryTransforms[i]);
                    }
                }
            }
        }

        /// <summary>
        /// Attach visual components to portal boundary
        /// </summary>
        private void AttachVisualComponents(PortalBoundary boundary, Transform boundaryTransform)
        {
            // Position the transform at the boundary
            boundaryTransform.position = boundary.position;
            boundaryTransform.rotation = Quaternion.LookRotation(boundary.normal);

            // Get or create visual components
            boundary.barrierMesh = boundaryTransform.GetComponent<MeshRenderer>();
            boundary.particleEffects = boundaryTransform.GetComponent<ParticleSystem>();
            boundary.glowEffect = boundaryTransform.GetComponent<Light>();

            // Get energy field material
            if (boundary.barrierMesh != null)
            {
                boundary.energyFieldMaterial = boundary.barrierMesh.material;
            }
        }

        /// <summary>
        /// Setup links between opposite portals
        /// </summary>
        private void SetupPortalLinks()
        {
            // Link opposite portals
            portalBoundaries[0].oppositePortal = GetBoundaryTransform(1); // X+ <-> X-
            portalBoundaries[1].oppositePortal = GetBoundaryTransform(0);
            portalBoundaries[2].oppositePortal = GetBoundaryTransform(3); // Y+ <-> Y-
            portalBoundaries[3].oppositePortal = GetBoundaryTransform(2);
            portalBoundaries[4].oppositePortal = GetBoundaryTransform(5); // Z+ <-> Z-
            portalBoundaries[5].oppositePortal = GetBoundaryTransform(4);
        }

        /// <summary>
        /// Get transform for boundary at index
        /// </summary>
        private Transform GetBoundaryTransform(int index)
        {
            // This would be set up during initialization
            // For now, return null and handle gracefully
            return null;
        }

        /// <summary>
        /// Configure invisible state for all portals
        /// </summary>
        private void ConfigureInvisibleState()
        {
            foreach (var boundary in portalBoundaries)
            {
                SetPortalVisibility(boundary, PortalVisibilityState.Invisible);
            }
        }

        /// <summary>
        /// Set portal visibility state
        /// </summary>
        public void SetPortalVisibility(PortalBoundary boundary, PortalVisibilityState state)
        {
            boundary.visibilityState = state;

            switch (state)
            {
                case PortalVisibilityState.Invisible:
                    SetInvisibleState(boundary);
                    break;

                case PortalVisibilityState.CountdownVisible:
                    SetCountdownVisibleState(boundary);
                    break;

                case PortalVisibilityState.TransitionFade:
                    SetTransitionFadeState(boundary);
                    break;

                case PortalVisibilityState.DebugVisible:
                    SetDebugVisibleState(boundary);
                    break;
            }

            OnPortalVisibilityChanged?.Invoke(boundary.axis, state);
        }

        /// <summary>
        /// Set portal to invisible state
        /// </summary>
        private void SetInvisibleState(PortalBoundary boundary)
        {
            if (boundary.barrierMesh != null)
            {
                boundary.barrierMesh.enabled = false;
            }

            if (boundary.particleEffects != null)
            {
                boundary.particleEffects.gameObject.SetActive(false);
            }

            if (boundary.energyFieldMaterial != null)
            {
                SetMaterialAlpha(boundary.energyFieldMaterial, 0.0f);
            }

            if (boundary.glowEffect != null)
            {
                boundary.glowEffect.intensity = 0.0f;
            }
        }

        /// <summary>
        /// Set portal to countdown visible state
        /// </summary>
        private void SetCountdownVisibleState(PortalBoundary boundary)
        {
            if (boundary.barrierMesh != null)
            {
                boundary.barrierMesh.enabled = true;
            }

            if (boundary.particleEffects != null)
            {
                boundary.particleEffects.gameObject.SetActive(true);
            }

            if (boundary.energyFieldMaterial != null)
            {
                SetMaterialAlpha(boundary.energyFieldMaterial, 0.6f);
                SetMaterialColor(boundary.energyFieldMaterial, Color.green);
            }

            if (boundary.glowEffect != null)
            {
                boundary.glowEffect.intensity = 0.5f;
                boundary.glowEffect.color = Color.green;
            }
        }

        /// <summary>
        /// Set portal to transition fade state
        /// </summary>
        private void SetTransitionFadeState(PortalBoundary boundary)
        {
            if (boundary.energyFieldMaterial != null)
            {
                SetMaterialAlpha(boundary.energyFieldMaterial, 0.3f);
            }

            if (boundary.glowEffect != null)
            {
                boundary.glowEffect.intensity = 0.2f;
            }
        }

        /// <summary>
        /// Set portal to debug visible state
        /// </summary>
        private void SetDebugVisibleState(PortalBoundary boundary)
        {
            if (boundary.barrierMesh != null)
            {
                boundary.barrierMesh.enabled = true;
            }

            if (boundary.energyFieldMaterial != null)
            {
                SetMaterialAlpha(boundary.energyFieldMaterial, 0.8f);
                SetMaterialColor(boundary.energyFieldMaterial, Color.cyan);
            }

            if (boundary.glowEffect != null)
            {
                boundary.glowEffect.intensity = 1.0f;
                boundary.glowEffect.color = Color.cyan;
            }
        }

        /// <summary>
        /// Set material alpha value
        /// </summary>
        private void SetMaterialAlpha(Material material, float alpha)
        {
            if (material == null) return;

            Color color = material.color;
            color.a = alpha;
            material.color = color;

            // Set appropriate render mode for transparency
            if (alpha < 1.0f)
            {
                material.SetFloat("_Mode", 3); // Transparent mode
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = 3000;
            }
        }

        /// <summary>
        /// Set material color
        /// </summary>
        private void SetMaterialColor(Material material, Color color)
        {
            if (material != null)
            {
                Color currentColor = material.color;
                currentColor.r = color.r;
                currentColor.g = color.g;
                currentColor.b = color.b;
                material.color = currentColor;
            }
        }

        /// <summary>
        /// Start tracking objects for portal transitions
        /// </summary>
        private void StartTransitionTracking()
        {
            InvokeRepeating(nameof(UpdatePortalTransitions), 0f, Time.fixedDeltaTime);
        }

        /// <summary>
        /// Update portal transitions each fixed update
        /// </summary>
        private void UpdatePortalTransitions()
        {
            // Find all objects that should be tracked for portal transitions
            UpdateTrackedObjects();

            // Check each tracked object for portal boundary crossings
            foreach (var obj in trackedObjects)
            {
                if (obj != null)
                {
                    CheckPortalTransition(obj);
                }
            }

            // Update active transitions
            UpdateActiveTransitions();
        }

        /// <summary>
        /// Update list of objects to track for portal transitions
        /// </summary>
        private void UpdateTrackedObjects()
        {
            // Remove null or destroyed objects
            trackedObjects.RemoveAll(obj => obj == null);

            // Add players if not already tracked
            var players = FindObjectsOfType<MonoBehaviour>()
                .Where(mb => mb.gameObject.tag == "Player")
                .Select(mb => mb.gameObject);

            foreach (var player in players)
            {
                if (!trackedObjects.Contains(player))
                {
                    trackedObjects.Add(player);
                }
            }

            // Add other objects that should portal (projectiles, etc.)
            var projectiles = FindObjectsOfType<MonoBehaviour>()
                .Where(mb => mb.gameObject.tag == "Projectile")
                .Select(mb => mb.gameObject);

            foreach (var projectile in projectiles)
            {
                if (!trackedObjects.Contains(projectile))
                {
                    trackedObjects.Add(projectile);
                }
            }
        }

        /// <summary>
        /// Check if object should trigger portal transition
        /// </summary>
        public bool CheckPortalTransition(GameObject obj)
        {
            if (obj == null) return false;

            var position = obj.transform.position;
            string objectId = obj.GetInstanceID().ToString();

            // Skip if already transitioning
            if (activeTransitions.ContainsKey(objectId))
            {
                return false;
            }

            // Check each portal boundary
            foreach (var boundary in portalBoundaries)
            {
                if (!boundary.isActive) continue;

                if (ShouldTriggerPortalTransition(position, boundary))
                {
                    var targetPosition = CalculatePortalDestination(position, boundary);
                    StartPortalTransition(obj, position, targetPosition, boundary);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Check if position should trigger portal transition
        /// </summary>
        public bool CheckPortalTransition(Vector3 position, out Transform targetBoundary)
        {
            targetBoundary = null;

            foreach (var boundary in portalBoundaries)
            {
                if (!boundary.isActive) continue;

                if (ShouldTriggerPortalTransition(position, boundary))
                {
                    targetBoundary = boundary.oppositePortal;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determine if position should trigger portal transition
        /// </summary>
        private bool ShouldTriggerPortalTransition(Vector3 position, PortalBoundary boundary)
        {
            // Calculate distance from portal plane
            var toPortal = position - boundary.position;
            var distanceFromPlane = Vector3.Dot(toPortal, boundary.normal);

            // Check if object has crossed the portal boundary
            return Mathf.Abs(distanceFromPlane) < boundary.triggerDistance &&
                   distanceFromPlane > 0; // Must be on the "outside" of the portal
        }

        /// <summary>
        /// Calculate destination position through portal
        /// </summary>
        private Vector3 CalculatePortalDestination(Vector3 currentPosition, PortalBoundary sourcePortal)
        {
            var oppositePortal = GetOppositeBoundary(sourcePortal);
            if (oppositePortal == null) return currentPosition;

            // Calculate relative position from source portal
            var relativePos = currentPosition - sourcePortal.position;

            // Project onto portal plane
            var tangentComponent = Vector3.Dot(relativePos, sourcePortal.tangent);
            var bitangentComponent = Vector3.Dot(relativePos, sourcePortal.bitangent);

            // Reconstruct position at target portal
            var destinationPos = oppositePortal.position;
            destinationPos += oppositePortal.tangent * tangentComponent;
            destinationPos += oppositePortal.bitangent * bitangentComponent;

            // Add offset from portal surface
            destinationPos += oppositePortal.normal * portalExitOffset;

            return destinationPos;
        }

        /// <summary>
        /// Get opposite boundary for given portal
        /// </summary>
        private PortalBoundary GetOppositeBoundary(PortalBoundary boundary)
        {
            switch (boundary.axis)
            {
                case PortalAxis.XPositive: return portalBoundaries[1];
                case PortalAxis.XNegative: return portalBoundaries[0];
                case PortalAxis.YPositive: return portalBoundaries[3];
                case PortalAxis.YNegative: return portalBoundaries[2];
                case PortalAxis.ZPositive: return portalBoundaries[5];
                case PortalAxis.ZNegative: return portalBoundaries[4];
                default: return null;
            }
        }

        /// <summary>
        /// Start portal transition for object
        /// </summary>
        private void StartPortalTransition(GameObject obj, Vector3 startPos, Vector3 endPos, PortalBoundary boundary)
        {
            string objectId = obj.GetInstanceID().ToString();

            var transition = new PortalTransition
            {
                playerId = objectId,
                startTime = Time.time,
                duration = portalTransitionTime,
                startPosition = startPos,
                endPosition = endPos,
                startVelocity = GetObjectVelocity(obj),
                endVelocity = TransformVelocityThroughPortal(GetObjectVelocity(obj), boundary),
                isActive = true
            };

            activeTransitions[objectId] = transition;

            // Immediately move object to destination
            obj.transform.position = endPos;

            // Apply transformed velocity
            ApplyVelocityToObject(obj, transition.endVelocity);

            // Trigger events
            OnPortalTransition?.Invoke(objectId, startPos, endPos);

            if (logPortalTransitions)
            {
                Debug.Log($"Portal transition: {obj.name} from {startPos} to {endPos} via {boundary.axis}");
            }
        }

        /// <summary>
        /// Get velocity of object
        /// </summary>
        private Vector3 GetObjectVelocity(GameObject obj)
        {
            var rigidbody = obj.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                return rigidbody.velocity;
            }

            // Fallback: calculate velocity from movement
            // This would need to be tracked over time
            return Vector3.zero;
        }

        /// <summary>
        /// Transform velocity through portal
        /// </summary>
        private Vector3 TransformVelocityThroughPortal(Vector3 velocity, PortalBoundary boundary)
        {
            switch (boundary.axis)
            {
                case PortalAxis.XPositive:
                case PortalAxis.XNegative:
                    return new Vector3(-velocity.x, velocity.y, velocity.z);

                case PortalAxis.YPositive:
                case PortalAxis.YNegative:
                    return new Vector3(velocity.x, -velocity.y, velocity.z);

                case PortalAxis.ZPositive:
                case PortalAxis.ZNegative:
                    return new Vector3(velocity.x, velocity.y, -velocity.z);

                default:
                    return velocity;
            }
        }

        /// <summary>
        /// Apply velocity to object
        /// </summary>
        private void ApplyVelocityToObject(GameObject obj, Vector3 velocity)
        {
            var rigidbody = obj.GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                rigidbody.velocity = velocity;
            }
        }

        /// <summary>
        /// Update active portal transitions
        /// </summary>
        private void UpdateActiveTransitions()
        {
            var completedTransitions = new List<string>();

            foreach (var kvp in activeTransitions)
            {
                var transition = kvp.Value;
                var elapsed = Time.time - transition.startTime;

                if (elapsed >= transition.duration)
                {
                    completedTransitions.Add(kvp.Key);
                }
            }

            // Remove completed transitions
            foreach (var transitionId in completedTransitions)
            {
                activeTransitions.Remove(transitionId);
            }
        }

        /// <summary>
        /// Create debug visualization for portals
        /// </summary>
        private void CreateDebugVisualization()
        {
            foreach (var boundary in portalBoundaries)
            {
                CreateDebugPortalVisual(boundary);
            }
        }

        /// <summary>
        /// Create debug visual for portal boundary
        /// </summary>
        private void CreateDebugPortalVisual(PortalBoundary boundary)
        {
            var debugObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
            debugObject.name = $"Debug_Portal_{boundary.axis}";
            debugObject.transform.position = boundary.position;
            debugObject.transform.rotation = Quaternion.LookRotation(boundary.normal);

            var renderer = debugObject.GetComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Standard"));
            material.color = new Color(0, 1, 1, 0.3f); // Cyan with transparency
            material.SetFloat("_Mode", 3); // Transparent mode
            renderer.material = material;

            // Scale to represent portal size
            var scale = Mathf.Min(worldSizeY, worldSizeZ) * 0.1f;
            debugObject.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Public API: Enable/disable debug visualization
        /// </summary>
        public void SetDebugVisualization(bool enable)
        {
            enableDebugVisualization = enable;

            if (enable)
            {
                CreateDebugVisualization();
                foreach (var boundary in portalBoundaries)
                {
                    SetPortalVisibility(boundary, PortalVisibilityState.DebugVisible);
                }
            }
            else
            {
                // Clean up debug objects
                var debugObjects = GameObject.FindGameObjectsWithTag("Debug_Portal");
                foreach (var obj in debugObjects)
                {
                    DestroyImmediate(obj);
                }

                foreach (var boundary in portalBoundaries)
                {
                    SetPortalVisibility(boundary, PortalVisibilityState.Invisible);
                }
            }
        }

        /// <summary>
        /// Public API: Get portal boundary by axis
        /// </summary>
        public PortalBoundary GetBoundary(PortalAxis axis)
        {
            return portalBoundaries[(int)axis];
        }

        /// <summary>
        /// Public API: Add object to portal tracking
        /// </summary>
        public void AddTrackedObject(GameObject obj)
        {
            if (obj != null && !trackedObjects.Contains(obj))
            {
                trackedObjects.Add(obj);
            }
        }

        /// <summary>
        /// Public API: Remove object from portal tracking
        /// </summary>
        public void RemoveTrackedObject(GameObject obj)
        {
            if (obj != null)
            {
                trackedObjects.Remove(obj);

                // Remove any active transitions
                string objectId = obj.GetInstanceID().ToString();
                activeTransitions.Remove(objectId);
            }
        }

        void OnDrawGizmos()
        {
            if (!enableDebugVisualization) return;

            Gizmos.color = Color.cyan;
            foreach (var boundary in portalBoundaries)
            {
                if (boundary != null)
                {
                    Gizmos.DrawWireCube(boundary.position, Vector3.one * 10f);
                    Gizmos.DrawRay(boundary.position, boundary.normal * 20f);
                }
            }
        }
    }
}