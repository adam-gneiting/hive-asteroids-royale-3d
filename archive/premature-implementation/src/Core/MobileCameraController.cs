using UnityEngine;
using HiveAsteroids.Input;
using System;

namespace HiveAsteroids.Core
{
    /// <summary>
    /// Touch-based camera controller optimized for mobile devices
    /// Supports pan, zoom, rotate with mobile-specific constraints and smoothing
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MobileCameraController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float panSpeed = 2f;
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private float rotationSpeed = 100f;
        
        [Header("Constraints")]
        [SerializeField] private Vector2 panBounds = new Vector2(50f, 50f);
        [SerializeField] private Vector2 zoomBounds = new Vector2(3f, 20f);
        [SerializeField] private Vector2 tiltBounds = new Vector2(-30f, 60f);
        
        [Header("Smoothing")]
        [SerializeField] private float panSmoothing = 5f;
        [SerializeField] private float zoomSmoothing = 8f;
        [SerializeField] private float rotationSmoothing = 6f;
        
        [Header("Inertia")]
        [SerializeField] private bool enableInertia = true;
        [SerializeField] private float inertiaDecay = 0.95f;
        [SerializeField] private float minInertiaThreshold = 0.01f;
        
        [Header("Auto-Framing")]
        [SerializeField] private bool enableAutoFraming = true;
        [SerializeField] private Transform[] framingTargets;
        [SerializeField] private float framingBorder = 2f;
        
        // Components
        private Camera cameraComponent;
        private Transform cameraTransform;
        
        // Target values
        private Vector3 targetPosition;
        private float targetZoom;
        private Vector3 targetRotation;
        
        // Current values for smoothing
        private Vector3 currentVelocity;
        private Vector3 panVelocity;
        private float zoomVelocity;
        private Vector3 rotationVelocity;
        
        // Input state
        private bool isPanning;
        private bool isZooming;
        private bool isRotating;
        private Vector2 lastTouchPosition;
        private float lastPinchDistance;
        
        // Auto-framing state
        private bool isAutoFraming;
        private Coroutine autoFramingCoroutine;
        
        private void Awake()
        {
            InitializeComponents();
            SetupInitialValues();
        }
        
        private void InitializeComponents()
        {
            cameraComponent = GetComponent<Camera>();
            cameraTransform = transform;
            
            if (cameraComponent == null)
            {
                Debug.LogError("MobileCameraController requires a Camera component!");
                enabled = false;
                return;
            }
        }
        
        private void SetupInitialValues()
        {
            targetPosition = cameraTransform.position;
            targetZoom = cameraComponent.orthographicSize;
            targetRotation = cameraTransform.eulerAngles;
            
            // Clamp initial values to bounds
            targetZoom = Mathf.Clamp(targetZoom, zoomBounds.x, zoomBounds.y);
            targetRotation.x = Mathf.Clamp(targetRotation.x, tiltBounds.x, tiltBounds.y);
        }
        
        private void OnEnable()
        {
            SubscribeToInputEvents();
        }
        
        private void OnDisable()
        {
            UnsubscribeFromInputEvents();
        }
        
        private void SubscribeToInputEvents()
        {
            MobileInputManager.OnTap += HandleTap;
            MobileInputManager.OnSwipe += HandleSwipe;
            MobileInputManager.OnPinch += HandlePinch;
        }
        
        private void UnsubscribeFromInputEvents()
        {
            MobileInputManager.OnTap -= HandleTap;
            MobileInputManager.OnSwipe -= HandleSwipe;
            MobileInputManager.OnPinch -= HandlePinch;
        }
        
        private void Update()
        {
            HandleTouchInput();
            ApplySmoothing();
            ApplyInertia();
            UpdateCameraTransform();
        }
        
        private void HandleTouchInput()
        {
            int touchCount = UnityEngine.Input.touchCount;
            
            if (touchCount == 0)
            {
                EndAllInputModes();
                return;
            }
            
            if (touchCount == 1)
            {
                HandleSingleTouch();
            }
            else if (touchCount == 2)
            {
                HandleDualTouch();
            }
        }
        
        private void HandleSingleTouch()
        {
            Touch touch = UnityEngine.Input.GetTouch(0);
            Vector2 screenPosition = touch.position;
            
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    StartPanning(screenPosition);
                    break;
                    
                case TouchPhase.Moved:
                    UpdatePanning(screenPosition);
                    break;
                    
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    EndPanning();
                    break;
            }
        }
        
        private void HandleDualTouch()
        {
            Touch touch1 = UnityEngine.Input.GetTouch(0);
            Touch touch2 = UnityEngine.Input.GetTouch(1);
            
            Vector2 touch1Pos = touch1.position;
            Vector2 touch2Pos = touch2.position;
            
            if (touch1.phase == TouchPhase.Began || touch2.phase == TouchPhase.Began)
            {
                StartZooming(touch1Pos, touch2Pos);
            }
            else if (touch1.phase == TouchPhase.Moved || touch2.phase == TouchPhase.Moved)
            {
                UpdateZooming(touch1Pos, touch2Pos);
            }
            else if (touch1.phase == TouchPhase.Ended || touch2.phase == TouchPhase.Ended ||
                     touch1.phase == TouchPhase.Canceled || touch2.phase == TouchPhase.Canceled)
            {
                EndZooming();
            }
        }
        
        private void StartPanning(Vector2 screenPosition)
        {
            isPanning = true;
            lastTouchPosition = screenPosition;
            StopAutoFraming();
        }
        
        private void UpdatePanning(Vector2 screenPosition)
        {
            if (!isPanning) return;
            
            Vector2 deltaPosition = screenPosition - lastTouchPosition;
            Vector3 worldDelta = ScreenToWorldDelta(deltaPosition);
            
            // Apply pan with speed multiplier
            Vector3 newTargetPosition = targetPosition - worldDelta * panSpeed;
            
            // Apply bounds
            newTargetPosition = ApplyPanBounds(newTargetPosition);
            
            // Store velocity for inertia
            panVelocity = (newTargetPosition - targetPosition) / Time.deltaTime;
            targetPosition = newTargetPosition;
            
            lastTouchPosition = screenPosition;
        }
        
        private void EndPanning()
        {
            isPanning = false;
        }
        
        private void StartZooming(Vector2 touch1Pos, Vector2 touch2Pos)
        {
            isZooming = true;
            lastPinchDistance = Vector2.Distance(touch1Pos, touch2Pos);
            StopAutoFraming();
        }
        
        private void UpdateZooming(Vector2 touch1Pos, Vector2 touch2Pos)
        {
            if (!isZooming) return;
            
            float currentPinchDistance = Vector2.Distance(touch1Pos, touch2Pos);
            float deltaDistance = currentPinchDistance - lastPinchDistance;
            
            // Apply zoom
            float zoomDelta = -deltaDistance * zoomSpeed * 0.01f;
            float newTargetZoom = targetZoom + zoomDelta;
            
            // Apply bounds
            newTargetZoom = Mathf.Clamp(newTargetZoom, zoomBounds.x, zoomBounds.y);
            
            // Store velocity for smoothing
            zoomVelocity = (newTargetZoom - targetZoom) / Time.deltaTime;
            targetZoom = newTargetZoom;
            
            lastPinchDistance = currentPinchDistance;
        }
        
        private void EndZooming()
        {
            isZooming = false;
        }
        
        private void EndAllInputModes()
        {
            isPanning = false;
            isZooming = false;
            isRotating = false;
        }
        
        private Vector3 ScreenToWorldDelta(Vector2 screenDelta)
        {
            // Convert screen delta to world space
            Vector3 screenPoint1 = new Vector3(0, 0, cameraTransform.position.z);
            Vector3 screenPoint2 = new Vector3(screenDelta.x, screenDelta.y, cameraTransform.position.z);
            
            Vector3 worldPoint1 = cameraComponent.ScreenToWorldPoint(screenPoint1);
            Vector3 worldPoint2 = cameraComponent.ScreenToWorldPoint(screenPoint2);
            
            return worldPoint2 - worldPoint1;
        }
        
        private Vector3 ApplyPanBounds(Vector3 position)
        {
            return new Vector3(
                Mathf.Clamp(position.x, -panBounds.x, panBounds.x),
                Mathf.Clamp(position.y, -panBounds.y, panBounds.y),
                position.z
            );
        }
        
        private void ApplySmoothing()
        {
            // Smooth position
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, targetPosition, 
                panSmoothing * Time.deltaTime);
            
            // Smooth zoom
            if (cameraComponent.orthographic)
            {
                cameraComponent.orthographicSize = Mathf.Lerp(cameraComponent.orthographicSize, 
                    targetZoom, zoomSmoothing * Time.deltaTime);
            }
            else
            {
                cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, 
                    targetZoom, zoomSmoothing * Time.deltaTime);
            }
            
            // Smooth rotation
            cameraTransform.rotation = Quaternion.Lerp(cameraTransform.rotation, 
                Quaternion.Euler(targetRotation), rotationSmoothing * Time.deltaTime);
        }
        
        private void ApplyInertia()
        {
            if (!enableInertia) return;
            
            // Apply pan inertia
            if (!isPanning && panVelocity.magnitude > minInertiaThreshold)
            {
                targetPosition += panVelocity * Time.deltaTime;
                targetPosition = ApplyPanBounds(targetPosition);
                panVelocity *= inertiaDecay;
            }
        }
        
        private void UpdateCameraTransform()
        {
            // Ensure camera stays within bounds
            Vector3 clampedPosition = ApplyPanBounds(cameraTransform.position);
            if (Vector3.Distance(clampedPosition, cameraTransform.position) > 0.01f)
            {
                cameraTransform.position = clampedPosition;
                targetPosition = clampedPosition;
            }
        }
        
        // Input event handlers
        private void HandleTap(Vector2 screenPosition)
        {
            // Double-tap to auto-frame
            if (enableAutoFraming && framingTargets.Length > 0)
            {
                StartAutoFraming();
            }
        }
        
        private void HandleSwipe(Vector2 startPosition, Vector2 direction)
        {
            // Quick swipe for rapid movement
            Vector3 worldDirection = ScreenToWorldDelta(direction * 100f);
            targetPosition -= worldDirection * panSpeed * 2f;
            targetPosition = ApplyPanBounds(targetPosition);
        }
        
        private void HandlePinch(float pinchDelta)
        {
            // Additional pinch handling if needed
        }
        
        public void StartAutoFraming()
        {
            if (!enableAutoFraming || framingTargets.Length == 0) return;
            
            isAutoFraming = true;
            
            // Calculate bounds of all targets
            Bounds bounds = CalculateTargetBounds();
            
            // Calculate target position and zoom
            Vector3 targetPos = bounds.center;
            targetPos.z = cameraTransform.position.z;
            
            float targetZoomValue = CalculateFramingZoom(bounds);
            
            // Set targets
            targetPosition = targetPos;
            targetZoom = Mathf.Clamp(targetZoomValue, zoomBounds.x, zoomBounds.y);
        }
        
        private void StopAutoFraming()
        {
            isAutoFraming = false;
            if (autoFramingCoroutine != null)
            {
                StopCoroutine(autoFramingCoroutine);
                autoFramingCoroutine = null;
            }
        }
        
        private Bounds CalculateTargetBounds()
        {
            if (framingTargets.Length == 0)
                return new Bounds(Vector3.zero, Vector3.one);
            
            Bounds bounds = new Bounds(framingTargets[0].position, Vector3.zero);
            
            for (int i = 1; i < framingTargets.Length; i++)
            {
                bounds.Encapsulate(framingTargets[i].position);
            }
            
            return bounds;
        }
        
        private float CalculateFramingZoom(Bounds bounds)
        {
            float distance = bounds.size.magnitude + framingBorder;
            
            if (cameraComponent.orthographic)
            {
                return distance * 0.5f;
            }
            else
            {
                return Mathf.Atan(distance * 0.5f / Vector3.Distance(cameraTransform.position, bounds.center)) * Mathf.Rad2Deg * 2f;
            }
        }
        
        // Public API
        public void SetPanBounds(Vector2 bounds) => panBounds = bounds;
        public void SetZoomBounds(Vector2 bounds) => zoomBounds = bounds;
        public void SetFramingTargets(Transform[] targets) => framingTargets = targets;
        
        public void MoveTo(Vector3 position, float duration = 1f)
        {
            targetPosition = ApplyPanBounds(position);
        }
        
        public void ZoomTo(float zoom, float duration = 1f)
        {
            targetZoom = Mathf.Clamp(zoom, zoomBounds.x, zoomBounds.y);
        }
        
        public void ResetToDefault()
        {
            targetPosition = Vector3.zero;
            targetZoom = (zoomBounds.x + zoomBounds.y) * 0.5f;
            targetRotation = Vector3.zero;
        }
    }
}