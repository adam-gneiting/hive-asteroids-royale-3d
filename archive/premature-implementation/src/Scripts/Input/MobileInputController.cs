using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

namespace HiveAsteroids.Input
{
    /// <summary>
    /// Handles mobile touch input using Unity's new Input System
    /// Supports single touch, multi-touch gestures, and touch UI interactions
    /// </summary>
    public class MobileInputController : MonoBehaviour
    {
        [Header("Touch Settings")]
        [SerializeField] private float tapThreshold = 0.2f;
        [SerializeField] private float dragThreshold = 10f;
        [SerializeField] private float pinchSensitivity = 1f;
        [SerializeField] private bool enableMultiTouch = true;

        public System.Action<Vector2> OnTap;
        public System.Action<Vector2, Vector2> OnDrag;
        public System.Action<float> OnPinch;
        public System.Action<float> OnRotate;
        public System.Action OnTouchStart;
        public System.Action OnTouchEnd;

        private PlayerInputActions inputActions;
        private Camera mainCamera;

        private Vector2 startTouchPosition;
        private float touchStartTime;
        private bool isDragging;

        // Multi-touch variables
        private Vector2 lastTouchDistance;
        private float lastTouchAngle;
        private bool isMultiTouching;

        private void Awake()
        {
            inputActions = new PlayerInputActions();
            mainCamera = Camera.main;

            if (mainCamera == null)
                mainCamera = FindObjectOfType<Camera>();
        }

        private void OnEnable()
        {
            // Enable Enhanced Touch
            EnhancedTouchSupport.Enable();

            // Subscribe to input events
            inputActions.Touch.PrimaryContact.started += OnTouchStarted;
            inputActions.Touch.PrimaryContact.canceled += OnTouchEnded;
            inputActions.Touch.PrimaryPosition.performed += OnTouchMoved;

            inputActions.Enable();
        }

        private void OnDisable()
        {
            inputActions.Touch.PrimaryContact.started -= OnTouchStarted;
            inputActions.Touch.PrimaryContact.canceled -= OnTouchEnded;
            inputActions.Touch.PrimaryPosition.performed -= OnTouchMoved;

            inputActions.Disable();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (enableMultiTouch)
                HandleMultiTouch();
        }

        private void OnTouchStarted(InputAction.CallbackContext context)
        {
            Vector2 touchPosition = inputActions.Touch.PrimaryPosition.ReadValue<Vector2>();
            startTouchPosition = touchPosition;
            touchStartTime = Time.time;
            isDragging = false;

            OnTouchStart?.Invoke();
        }

        private void OnTouchEnded(InputAction.CallbackContext context)
        {
            float touchDuration = Time.time - touchStartTime;
            Vector2 endPosition = inputActions.Touch.PrimaryPosition.ReadValue<Vector2>();
            float touchDistance = Vector2.Distance(startTouchPosition, endPosition);

            // Determine if it was a tap or drag
            if (touchDuration < tapThreshold && touchDistance < dragThreshold)
            {
                Vector3 worldPosition = ScreenToWorldPoint(endPosition);
                OnTap?.Invoke(worldPosition);
            }

            isDragging = false;
            OnTouchEnd?.Invoke();
        }

        private void OnTouchMoved(InputAction.CallbackContext context)
        {
            Vector2 currentPosition = context.ReadValue<Vector2>();
            float distance = Vector2.Distance(startTouchPosition, currentPosition);

            if (distance > dragThreshold && !isDragging)
            {
                isDragging = true;
            }

            if (isDragging)
            {
                Vector2 deltaPosition = currentPosition - startTouchPosition;
                Vector3 worldDelta = ScreenToWorldDelta(deltaPosition);
                OnDrag?.Invoke(worldDelta, currentPosition);

                startTouchPosition = currentPosition;
            }
        }

        private void HandleMultiTouch()
        {
            if (UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches.Count == 2)
            {
                var touch1 = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches[0];
                var touch2 = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches[1];

                Vector2 touch1Pos = touch1.screenPosition;
                Vector2 touch2Pos = touch2.screenPosition;

                Vector2 currentDistance = touch2Pos - touch1Pos;
                float currentAngle = Mathf.Atan2(currentDistance.y, currentDistance.x) * Mathf.Rad2Deg;

                if (!isMultiTouching)
                {
                    // Initialize multi-touch
                    lastTouchDistance = currentDistance;
                    lastTouchAngle = currentAngle;
                    isMultiTouching = true;
                }
                else
                {
                    // Calculate pinch
                    float distanceRatio = currentDistance.magnitude / lastTouchDistance.magnitude;
                    if (Mathf.Abs(distanceRatio - 1f) > 0.01f)
                    {
                        float pinchDelta = (distanceRatio - 1f) * pinchSensitivity;
                        OnPinch?.Invoke(pinchDelta);
                    }

                    // Calculate rotation
                    float angleDelta = Mathf.DeltaAngle(lastTouchAngle, currentAngle);
                    if (Mathf.Abs(angleDelta) > 1f)
                    {
                        OnRotate?.Invoke(angleDelta);
                    }

                    lastTouchDistance = currentDistance;
                    lastTouchAngle = currentAngle;
                }
            }
            else
            {
                isMultiTouching = false;
            }
        }

        private Vector3 ScreenToWorldPoint(Vector2 screenPosition)
        {
            if (mainCamera == null) return Vector3.zero;

            Vector3 worldPosition = mainCamera.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, mainCamera.nearClipPlane + 1f));

            return worldPosition;
        }

        private Vector3 ScreenToWorldDelta(Vector2 screenDelta)
        {
            if (mainCamera == null) return Vector3.zero;

            Vector3 worldDelta = mainCamera.ScreenToWorldPoint(
                new Vector3(screenDelta.x, screenDelta.y, mainCamera.nearClipPlane + 1f)) -
                mainCamera.ScreenToWorldPoint(Vector3.zero);

            return worldDelta;
        }

        public void SetTouchSensitivity(float sensitivity)
        {
            pinchSensitivity = Mathf.Clamp(sensitivity, 0.1f, 5f);
        }

        public bool IsTouching()
        {
            return inputActions.Touch.PrimaryContact.IsPressed();
        }

        public Vector2 GetTouchPosition()
        {
            return inputActions.Touch.PrimaryPosition.ReadValue<Vector2>();
        }
    }
}