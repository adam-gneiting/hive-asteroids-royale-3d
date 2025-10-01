using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Platform.Mobile
{
    /// <summary>
    /// Manages mobile-specific input handling including touch, gestures, and haptic feedback
    /// </summary>
    public class MobileInputManager : MonoBehaviour
    {
        [Header("Touch Settings")]
        [SerializeField] private float touchSensitivity = 1.0f;
        [SerializeField] private float dragThreshold = 10.0f;
        [SerializeField] private float tapTimeThreshold = 0.3f;
        [SerializeField] private float doubleTapTimeWindow = 0.5f;
        
        [Header("Gesture Settings")]
        [SerializeField] private float pinchSensitivity = 1.0f;
        [SerializeField] private float swipeSensitivity = 1.0f;
        [SerializeField] private float rotationSensitivity = 1.0f;
        
        [Header("Haptic Settings")]
        [SerializeField] private bool enableHapticFeedback = true;
        [SerializeField] private HapticPatterns hapticPatterns;
        
        // Touch tracking
        private Dictionary<int, TouchData> activeTouches = new Dictionary<int, TouchData>();
        private Vector2 lastTouchPosition;
        private float lastTapTime;
        private int tapCount;
        
        // Gesture detection
        private Vector2 pinchCenter;
        private float lastPinchDistance;
        private bool isPinching;
        private Vector2 swipeStartPosition;
        private bool isSwipeDetected;
        
        // Events
        public static event Action<Vector2> OnTap;
        public static event Action<Vector2> OnDoubleTap;
        public static event Action<Vector2> OnLongPress;
        public static event Action<Vector2, Vector2> OnDrag;
        public static event Action<Vector2, float> OnPinch;
        public static event Action<Vector2, SwipeDirection> OnSwipe;
        public static event Action<float> OnRotate;
        
        // Platform-specific managers
#if UNITY_IOS
        private iOSInputManager iosInputManager;
#elif UNITY_ANDROID
        private AndroidInputManager androidInputManager;
#endif
        
        private struct TouchData
        {
            public Vector2 startPosition;
            public Vector2 currentPosition;
            public float startTime;
            public bool hasMoved;
        }
        
        public enum SwipeDirection
        {
            Up, Down, Left, Right
        }
        
        [Serializable]
        public class HapticPatterns
        {
            public HapticIntensity lightTap = HapticIntensity.Light;
            public HapticIntensity mediumTap = HapticIntensity.Medium;
            public HapticIntensity heavyTap = HapticIntensity.Heavy;
            public float vibrationDuration = 0.1f;
        }
        
        public enum HapticIntensity
        {
            Light, Medium, Heavy
        }
        
        void Start()
        {
            InitializePlatformSpecific();
            
            // Initialize input system
            if (Touchscreen.current != null)
            {
                InputSystem.onDeviceChange += OnDeviceChange;
            }
        }
        
        void OnDestroy()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
        }
        
        void Update()
        {
            ProcessTouchInput();
            ProcessGestures();
        }
        
        private void InitializePlatformSpecific()
        {
#if UNITY_IOS
            iosInputManager = gameObject.AddComponent<iOSInputManager>();
            iosInputManager.Initialize(this);
#elif UNITY_ANDROID
            androidInputManager = gameObject.AddComponent<AndroidInputManager>();
            androidInputManager.Initialize(this);
#endif
        }
        
        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Touchscreen)
            {
                if (change == InputDeviceChange.Added)
                {
                    Debug.Log($"Touchscreen added: {device.name}");
                }
                else if (change == InputDeviceChange.Removed)
                {
                    Debug.Log($"Touchscreen removed: {device.name}");
                }
            }
        }
        
        private void ProcessTouchInput()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return;
            
            // Process each touch
            for (int i = 0; i < touchscreen.touches.Count; i++)
            {
                var touch = touchscreen.touches[i];
                if (touch.isInProgress)
                {
                    ProcessTouch(touch);
                }
            }
            
            // Clean up ended touches
            CleanupEndedTouches();
        }
        
        private void ProcessTouch(TouchControl touch)
        {
            int touchId = touch.touchId.ReadValue();
            Vector2 position = touch.position.ReadValue();
            TouchPhase phase = touch.phase.ReadValue();
            
            switch (phase)
            {
                case TouchPhase.Began:
                    HandleTouchBegan(touchId, position);
                    break;
                    
                case TouchPhase.Moved:
                    HandleTouchMoved(touchId, position);
                    break;
                    
                case TouchPhase.Ended:
                    HandleTouchEnded(touchId, position);
                    break;
                    
                case TouchPhase.Canceled:
                    HandleTouchCanceled(touchId);
                    break;
            }
        }
        
        private void HandleTouchBegan(int touchId, Vector2 position)
        {
            var touchData = new TouchData
            {
                startPosition = position,
                currentPosition = position,
                startTime = Time.time,
                hasMoved = false
            };
            
            activeTouches[touchId] = touchData;
            lastTouchPosition = position;
            
            // Trigger haptic feedback for touch start
            if (enableHapticFeedback)
            {
                TriggerHapticFeedback(HapticIntensity.Light);
            }
        }
        
        private void HandleTouchMoved(int touchId, Vector2 position)
        {
            if (!activeTouches.ContainsKey(touchId)) return;
            
            var touchData = activeTouches[touchId];
            touchData.currentPosition = position;
            
            // Check if touch has moved beyond threshold
            if (!touchData.hasMoved)
            {
                float distance = Vector2.Distance(touchData.startPosition, position);
                if (distance > dragThreshold)
                {
                    touchData.hasMoved = true;
                }
            }
            
            activeTouches[touchId] = touchData;
            
            // Handle drag
            if (touchData.hasMoved)
            {
                Vector2 delta = position - lastTouchPosition;
                OnDrag?.Invoke(position, delta);
                lastTouchPosition = position;
            }
        }
        
        private void HandleTouchEnded(int touchId, Vector2 position)
        {
            if (!activeTouches.ContainsKey(touchId)) return;
            
            var touchData = activeTouches[touchId];
            float touchDuration = Time.time - touchData.startTime;
            
            // Determine touch type
            if (!touchData.hasMoved)
            {
                if (touchDuration < tapTimeThreshold)
                {
                    HandleTap(position);
                }
                else
                {
                    HandleLongPress(position);
                }
            }
            
            activeTouches.Remove(touchId);
        }
        
        private void HandleTouchCanceled(int touchId)
        {
            activeTouches.Remove(touchId);
        }
        
        private void HandleTap(Vector2 position)
        {
            float currentTime = Time.time;
            
            if (currentTime - lastTapTime < doubleTapTimeWindow)
            {
                tapCount++;
                if (tapCount >= 2)
                {
                    OnDoubleTap?.Invoke(position);
                    TriggerHapticFeedback(HapticIntensity.Medium);
                    tapCount = 0;
                    return;
                }
            }
            else
            {
                tapCount = 1;
            }
            
            lastTapTime = currentTime;
            OnTap?.Invoke(position);
            TriggerHapticFeedback(HapticIntensity.Light);
        }
        
        private void HandleLongPress(Vector2 position)
        {
            OnLongPress?.Invoke(position);
            TriggerHapticFeedback(HapticIntensity.Heavy);
        }
        
        private void ProcessGestures()
        {
            if (activeTouches.Count == 2)
            {
                ProcessPinchGesture();
                ProcessRotationGesture();
            }
            else if (activeTouches.Count == 1)
            {
                ProcessSwipeGesture();
            }
            else
            {
                isPinching = false;
                isSwipeDetected = false;
            }
        }
        
        private void ProcessPinchGesture()
        {
            var touches = new List<TouchData>(activeTouches.Values);
            if (touches.Count != 2) return;
            
            Vector2 touch1 = touches[0].currentPosition;
            Vector2 touch2 = touches[1].currentPosition;
            
            float currentDistance = Vector2.Distance(touch1, touch2);
            Vector2 currentCenter = (touch1 + touch2) * 0.5f;
            
            if (!isPinching)
            {
                isPinching = true;
                lastPinchDistance = currentDistance;
                pinchCenter = currentCenter;
            }
            else
            {
                float pinchDelta = (currentDistance - lastPinchDistance) * pinchSensitivity;
                OnPinch?.Invoke(currentCenter, pinchDelta);
                lastPinchDistance = currentDistance;
            }
        }
        
        private void ProcessRotationGesture()
        {
            var touches = new List<TouchData>(activeTouches.Values);
            if (touches.Count != 2) return;
            
            Vector2 touch1 = touches[0].currentPosition;
            Vector2 touch2 = touches[1].currentPosition;
            Vector2 touch1Start = touches[0].startPosition;
            Vector2 touch2Start = touches[1].startPosition;
            
            float currentAngle = Mathf.Atan2(touch2.y - touch1.y, touch2.x - touch1.x) * Mathf.Rad2Deg;
            float startAngle = Mathf.Atan2(touch2Start.y - touch1Start.y, touch2Start.x - touch1Start.x) * Mathf.Rad2Deg;
            
            float rotation = (currentAngle - startAngle) * rotationSensitivity;
            OnRotate?.Invoke(rotation);
        }
        
        private void ProcessSwipeGesture()
        {
            var touches = new List<TouchData>(activeTouches.Values);
            if (touches.Count != 1) return;
            
            var touch = touches[0];
            
            if (!isSwipeDetected)
            {
                swipeStartPosition = touch.startPosition;
                isSwipeDetected = true;
            }
            
            Vector2 swipeDelta = touch.currentPosition - swipeStartPosition;
            float swipeDistance = swipeDelta.magnitude;
            
            if (swipeDistance > dragThreshold * swipeSensitivity)
            {
                SwipeDirection direction = GetSwipeDirection(swipeDelta);
                OnSwipe?.Invoke(touch.currentPosition, direction);
                isSwipeDetected = false;
            }
        }
        
        private SwipeDirection GetSwipeDirection(Vector2 swipeDelta)
        {
            if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
            {
                return swipeDelta.x > 0 ? SwipeDirection.Right : SwipeDirection.Left;
            }
            else
            {
                return swipeDelta.y > 0 ? SwipeDirection.Up : SwipeDirection.Down;
            }
        }
        
        private void CleanupEndedTouches()
        {
            var keysToRemove = new List<int>();
            
            foreach (var kvp in activeTouches)
            {
                // Check if touch is still active
                bool touchActive = false;
                var touchscreen = Touchscreen.current;
                
                if (touchscreen != null)
                {
                    for (int i = 0; i < touchscreen.touches.Count; i++)
                    {
                        var touch = touchscreen.touches[i];
                        if (touch.touchId.ReadValue() == kvp.Key && touch.isInProgress)
                        {
                            touchActive = true;
                            break;
                        }
                    }
                }
                
                if (!touchActive)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }
            
            foreach (int key in keysToRemove)
            {
                activeTouches.Remove(key);
            }
        }
        
        public void TriggerHapticFeedback(HapticIntensity intensity)
        {
            if (!enableHapticFeedback) return;
            
#if UNITY_IOS && !UNITY_EDITOR
            iosInputManager?.TriggerHapticFeedback(intensity);
#elif UNITY_ANDROID && !UNITY_EDITOR
            androidInputManager?.TriggerHapticFeedback(intensity);
#endif
        }
        
        public void SetTouchSensitivity(float sensitivity)
        {
            touchSensitivity = Mathf.Clamp01(sensitivity);
        }
        
        public void SetHapticFeedback(bool enabled)
        {
            enableHapticFeedback = enabled;
        }
        
        public bool IsMultiTouch()
        {
            return activeTouches.Count > 1;
        }
        
        public int GetTouchCount()
        {
            return activeTouches.Count;
        }
        
        public Vector2[] GetTouchPositions()
        {
            var positions = new Vector2[activeTouches.Count];
            int index = 0;
            
            foreach (var touch in activeTouches.Values)
            {
                positions[index] = touch.currentPosition;
                index++;
            }
            
            return positions;
        }
    }
}