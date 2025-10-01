using UnityEngine;
using HiveAsteroids.Input;

namespace HiveAsteroids.Camera
{
    /// <summary>
    /// Mobile-optimized camera controller with touch input support
    /// Handles smooth camera movement, zoom, and rotation for mobile devices
    /// </summary>
    public class MobileCameraController : MonoBehaviour
    {
        [Header("Camera Settings")]
        [SerializeField] private Transform target;
        [SerializeField] private float followSpeed = 5f;
        [SerializeField] private float rotationSpeed = 90f;
        [SerializeField] private bool smoothFollow = true;

        [Header("Zoom Settings")]
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private float minZoom = 3f;
        [SerializeField] private float maxZoom = 15f;
        [SerializeField] private bool invertZoom = false;

        [Header("Pan Settings")]
        [SerializeField] private float panSpeed = 2f;
        [SerializeField] private Vector2 panLimits = new Vector2(20f, 20f);
        [SerializeField] private bool enablePan = true;

        [Header("Mobile Optimization")]
        [SerializeField] private float dampingFactor = 0.8f;
        [SerializeField] private float inertiaDecay = 0.95f;
        [SerializeField] private bool useFixedUpdate = true;

        private UnityEngine.Camera cameraComponent;
        private MobileInputController inputController;

        // Camera state
        private Vector3 targetPosition;
        private Vector3 velocity;
        private Vector3 panOffset;
        private float targetZoom;
        private bool isPanning;
        private Vector2 lastPanPosition;

        // Smooth movement variables
        private Vector3 smoothVelocity;
        private Vector3 panVelocity;

        private void Awake()
        {
            cameraComponent = GetComponent<UnityEngine.Camera>();
            inputController = FindObjectOfType<MobileInputController>();

            if (cameraComponent == null)
                cameraComponent = UnityEngine.Camera.main;

            targetZoom = cameraComponent.orthographicSize;
            targetPosition = transform.position;
        }

        private void OnEnable()
        {
            if (inputController != null)
            {
                inputController.OnTap += HandleTap;
                inputController.OnDrag += HandleDrag;
                inputController.OnPinch += HandlePinch;
                inputController.OnTouchStart += HandleTouchStart;
                inputController.OnTouchEnd += HandleTouchEnd;
            }
        }

        private void OnDisable()
        {
            if (inputController != null)
            {
                inputController.OnTap -= HandleTap;
                inputController.OnDrag -= HandleDrag;
                inputController.OnPinch -= HandlePinch;
                inputController.OnTouchStart -= HandleTouchStart;
                inputController.OnTouchEnd -= HandleTouchEnd;
            }
        }

        private void Update()
        {
            if (!useFixedUpdate)
                UpdateCamera();
        }

        private void FixedUpdate()
        {
            if (useFixedUpdate)
                UpdateCamera();
        }

        private void UpdateCamera()
        {
            UpdateCameraPosition();
            UpdateCameraZoom();
            ApplyInertia();
        }

        private void UpdateCameraPosition()
        {
            Vector3 desiredPosition = targetPosition + panOffset;

            if (target != null && !isPanning)
            {
                desiredPosition = target.position + panOffset;
            }

            // Clamp position within limits
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, -panLimits.x, panLimits.x);
            desiredPosition.z = Mathf.Clamp(desiredPosition.z, -panLimits.y, panLimits.y);

            if (smoothFollow)
            {
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    desiredPosition,
                    ref smoothVelocity,
                    1f / followSpeed);
            }
            else
            {
                transform.position = Vector3.Lerp(
                    transform.position,
                    desiredPosition,
                    followSpeed * Time.deltaTime);
            }
        }

        private void UpdateCameraZoom()
        {
            float clampedZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);

            if (Mathf.Abs(cameraComponent.orthographicSize - clampedZoom) > 0.01f)
            {
                cameraComponent.orthographicSize = Mathf.Lerp(
                    cameraComponent.orthographicSize,
                    clampedZoom,
                    zoomSpeed * Time.deltaTime);
            }
        }

        private void ApplyInertia()
        {
            // Apply inertia decay to smooth movement
            velocity *= inertiaDecay;
            panVelocity *= inertiaDecay;

            // Stop very small movements to prevent jitter
            if (velocity.magnitude < 0.001f)
                velocity = Vector3.zero;

            if (panVelocity.magnitude < 0.001f)
                panVelocity = Vector3.zero;
        }

        private void HandleTap(Vector2 screenPosition)
        {
            // Handle tap interactions (e.g., select objects, UI interactions)
            Debug.Log($"Camera received tap at: {screenPosition}");
        }

        private void HandleDrag(Vector2 worldDelta, Vector2 screenPosition)
        {
            if (!enablePan) return;

            Vector3 cameraDelta = new Vector3(-worldDelta.x, 0, -worldDelta.y) * panSpeed;
            cameraDelta *= dampingFactor;

            panOffset += cameraDelta;
            panVelocity = cameraDelta;

            // Clamp pan offset
            panOffset.x = Mathf.Clamp(panOffset.x, -panLimits.x, panLimits.x);
            panOffset.z = Mathf.Clamp(panOffset.z, -panLimits.y, panLimits.y);

            lastPanPosition = screenPosition;
        }

        private void HandlePinch(float pinchDelta)
        {
            float zoomDelta = pinchDelta * zoomSpeed;

            if (invertZoom)
                zoomDelta = -zoomDelta;

            targetZoom += zoomDelta;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }

        private void HandleTouchStart()
        {
            isPanning = true;
            velocity = Vector3.zero;
        }

        private void HandleTouchEnd()
        {
            isPanning = false;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                targetPosition = target.position;
            }
        }

        public void FocusOnTarget(bool immediate = false)
        {
            if (target == null) return;

            panOffset = Vector3.zero;
            targetPosition = target.position;

            if (immediate)
            {
                transform.position = targetPosition;
                velocity = Vector3.zero;
                smoothVelocity = Vector3.zero;
            }
        }

        public void SetZoom(float zoom, bool immediate = false)
        {
            targetZoom = Mathf.Clamp(zoom, minZoom, maxZoom);

            if (immediate)
            {
                cameraComponent.orthographicSize = targetZoom;
            }
        }

        public void SetPanLimits(Vector2 limits)
        {
            panLimits = limits;
        }

        public void EnablePan(bool enable)
        {
            enablePan = enable;
            if (!enable)
            {
                isPanning = false;
                panVelocity = Vector3.zero;
            }
        }

        public Vector3 GetCameraPosition()
        {
            return transform.position;
        }

        public float GetCurrentZoom()
        {
            return cameraComponent.orthographicSize;
        }

        public bool IsPanning()
        {
            return isPanning;
        }

        // Optimize for mobile by reducing update frequency when not needed
        public void SetUpdateMode(bool useFixed)
        {
            useFixedUpdate = useFixed;
        }

        private void OnDrawGizmosSelected()
        {
            // Visualize pan limits in scene view
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, new Vector3(panLimits.x * 2, 0, panLimits.y * 2));

            if (target != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(target.position, 1f);
                Gizmos.DrawLine(transform.position, target.position);
            }
        }
    }
}