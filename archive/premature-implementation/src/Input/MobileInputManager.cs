using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using System;
using System.Collections.Generic;

namespace HiveAsteroids.Input
{
    /// <summary>
    /// Comprehensive mobile input manager supporting multi-touch, gestures, and gyroscope
    /// Optimized for mobile performance with event-driven architecture
    /// </summary>
    public class MobileInputManager : MonoBehaviour
    {
        [Header("Touch Settings")]
        [SerializeField] private float tapThreshold = 0.2f;
        [SerializeField] private float swipeThreshold = 50f;
        [SerializeField] private float pinchThreshold = 10f;
        
        [Header("Performance Settings")]
        [SerializeField] private int maxTouchPoints = 5;
        [SerializeField] private bool enableGyroscope = true;
        [SerializeField] private bool enableAccelerometer = true;
        
        // Events
        public static event Action<Vector2> OnTap;
        public static event Action<Vector2, Vector2> OnSwipe;
        public static event Action<float> OnPinch;
        public static event Action<Vector3> OnGyroscopeChange;
        public static event Action<Vector3> OnAccelerometerChange;
        
        // Input tracking
        private Dictionary<int, TouchData> activeTouches = new Dictionary<int, TouchData>();
        private Vector3 lastGyroReading;
        private Vector3 lastAccelReading;
        
        // Input actions
        private PlayerInput playerInput;
        private InputAction touchAction;
        private InputAction gyroAction;
        private InputAction accelAction;
        
        private struct TouchData
        {
            public Vector2 startPosition;
            public Vector2 currentPosition;
            public float startTime;
            public bool hasMovedBeyondThreshold;
        }
        
        private void Awake()
        {
            InitializeInputSystem();
            ConfigureMobileOptimizations();
        }
        
        private void InitializeInputSystem()
        {
            // Enable enhanced touch support
            EnhancedTouchSupport.Enable();
            
            // Setup input actions
            playerInput = GetComponent<PlayerInput>();
            if (playerInput != null)
            {
                touchAction = playerInput.actions["Touch"];
                gyroAction = playerInput.actions["Gyroscope"];
                accelAction = playerInput.actions["Accelerometer"];
                
                touchAction.performed += OnTouchPerformed;
                touchAction.canceled += OnTouchCanceled;
            }
            
            // Configure device-specific settings
            if (enableGyroscope && SystemInfo.supportsGyroscope)
            {
                UnityEngine.Input.gyro.enabled = true;
                UnityEngine.Input.gyro.updateInterval = 1f / 60f;
            }
            
            if (enableAccelerometer && SystemInfo.supportsAccelerometer)
            {
                UnityEngine.Input.compensateSensors = true;
            }
        }
        
        private void ConfigureMobileOptimizations()
        {
            // Optimize input polling for mobile
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            
            // Set multi-touch limit
            UnityEngine.Input.multiTouchEnabled = true;
            
            // Configure touch simulation for editor
            #if UNITY_EDITOR
            TouchSimulation.Enable();
            #endif
        }
        
        private void Update()
        {
            ProcessEnhancedTouches();
            ProcessGyroscope();
            ProcessAccelerometer();
        }
        
        private void ProcessEnhancedTouches()
        {
            var touches = UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches;
            
            // Limit processing to max touch points for performance
            int touchCount = Mathf.Min(touches.Count, maxTouchPoints);
            
            for (int i = 0; i < touchCount; i++)
            {
                var touch = touches[i];
                ProcessTouch(touch);
            }
            
            // Clean up ended touches
            CleanupEndedTouches(touches);
        }
        
        private void ProcessTouch(UnityEngine.InputSystem.EnhancedTouch.Touch touch)
        {
            int touchId = touch.finger.index;
            Vector2 screenPos = touch.screenPosition;
            
            switch (touch.phase)
            {
                case UnityEngine.InputSystem.TouchPhase.Began:
                    HandleTouchBegan(touchId, screenPos);
                    break;
                    
                case UnityEngine.InputSystem.TouchPhase.Moved:
                    HandleTouchMoved(touchId, screenPos);
                    break;
                    
                case UnityEngine.InputSystem.TouchPhase.Ended:
                case UnityEngine.InputSystem.TouchPhase.Canceled:
                    HandleTouchEnded(touchId, screenPos);
                    break;
            }
        }
        
        private void HandleTouchBegan(int touchId, Vector2 position)
        {
            activeTouches[touchId] = new TouchData
            {
                startPosition = position,
                currentPosition = position,
                startTime = Time.time,
                hasMovedBeyondThreshold = false
            };
        }
        
        private void HandleTouchMoved(int touchId, Vector2 position)
        {
            if (!activeTouches.ContainsKey(touchId)) return;
            
            var touchData = activeTouches[touchId];
            touchData.currentPosition = position;
            
            float distance = Vector2.Distance(touchData.startPosition, position);
            if (distance > swipeThreshold)
            {
                touchData.hasMovedBeyondThreshold = true;
            }
            
            activeTouches[touchId] = touchData;
            
            // Handle multi-touch gestures
            HandleMultiTouchGestures();
        }
        
        private void HandleTouchEnded(int touchId, Vector2 position)
        {
            if (!activeTouches.ContainsKey(touchId)) return;
            
            var touchData = activeTouches[touchId];
            float duration = Time.time - touchData.startTime;
            float distance = Vector2.Distance(touchData.startPosition, position);
            
            if (duration < tapThreshold && !touchData.hasMovedBeyondThreshold)
            {
                // Tap gesture
                OnTap?.Invoke(position);
            }
            else if (distance > swipeThreshold)
            {
                // Swipe gesture
                Vector2 swipeDirection = (position - touchData.startPosition).normalized;
                OnSwipe?.Invoke(touchData.startPosition, swipeDirection);
            }
            
            activeTouches.Remove(touchId);
        }
        
        private void HandleMultiTouchGestures()
        {
            if (activeTouches.Count == 2)
            {
                var touchList = new List<TouchData>(activeTouches.Values);
                float currentDistance = Vector2.Distance(touchList[0].currentPosition, touchList[1].currentPosition);
                float startDistance = Vector2.Distance(touchList[0].startPosition, touchList[1].startPosition);
                
                float pinchDelta = currentDistance - startDistance;
                if (Mathf.Abs(pinchDelta) > pinchThreshold)
                {
                    OnPinch?.Invoke(pinchDelta);
                }
            }
        }
        
        private void ProcessGyroscope()
        {
            if (!enableGyroscope || !SystemInfo.supportsGyroscope) return;
            
            Vector3 currentGyro = UnityEngine.Input.gyro.rotationRateUnbiased;
            
            if (Vector3.Distance(currentGyro, lastGyroReading) > 0.01f)
            {
                OnGyroscopeChange?.Invoke(currentGyro);
                lastGyroReading = currentGyro;
            }
        }
        
        private void ProcessAccelerometer()
        {
            if (!enableAccelerometer || !SystemInfo.supportsAccelerometer) return;
            
            Vector3 currentAccel = UnityEngine.Input.acceleration;
            
            if (Vector3.Distance(currentAccel, lastAccelReading) > 0.01f)
            {
                OnAccelerometerChange?.Invoke(currentAccel);
                lastAccelReading = currentAccel;
            }
        }
        
        private void CleanupEndedTouches(ReadOnlyArray<UnityEngine.InputSystem.EnhancedTouch.Touch> activeTouchesArray)
        {
            var keysToRemove = new List<int>();
            
            foreach (var kvp in activeTouches)
            {
                bool stillActive = false;
                for (int i = 0; i < activeTouchesArray.Count; i++)
                {
                    if (activeTouchesArray[i].finger.index == kvp.Key)
                    {
                        stillActive = true;
                        break;
                    }
                }
                
                if (!stillActive)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }
            
            foreach (int key in keysToRemove)
            {
                activeTouches.Remove(key);
            }
        }
        
        private void OnTouchPerformed(InputAction.CallbackContext context)
        {
            // Handle input action callbacks if needed
        }
        
        private void OnTouchCanceled(InputAction.CallbackContext context)
        {
            // Handle input cancellation
            activeTouches.Clear();
        }
        
        private void OnEnable()
        {
            touchAction?.Enable();
            gyroAction?.Enable();
            accelAction?.Enable();
        }
        
        private void OnDisable()
        {
            touchAction?.Disable();
            gyroAction?.Disable();
            accelAction?.Disable();
        }
        
        private void OnDestroy()
        {
            EnhancedTouchSupport.Disable();
            
            if (playerInput != null)
            {
                touchAction.performed -= OnTouchPerformed;
                touchAction.canceled -= OnTouchCanceled;
            }
        }
    }
}