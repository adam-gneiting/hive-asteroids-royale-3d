using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Input.Gestures
{
    /// <summary>
    /// Advanced gesture recognition system for mobile input
    /// </summary>
    public class GestureRecognizer : MonoBehaviour
    {
        [Header("Gesture Settings")]
        [SerializeField] private float tapMaxDistance = 20f;
        [SerializeField] private float tapMaxDuration = 0.3f;
        [SerializeField] private float doubleTapWindow = 0.3f;
        [SerializeField] private float longPressDelay = 0.5f;
        [SerializeField] private float swipeMinDistance = 100f;
        [SerializeField] private float swipeMaxDuration = 0.5f;
        [SerializeField] private float pinchMinDistance = 50f;
        [SerializeField] private float rotationThreshold = 5f;

        // Gesture recognizers
        private TapRecognizer tapRecognizer;
        private LongPressRecognizer longPressRecognizer;
        private PinchRecognizer pinchRecognizer;
        private RotationRecognizer rotationRecognizer;
        private SwipeRecognizer swipeRecognizer;
        private VirtualJoystick virtualJoystick;

        // Events
        public event System.Action<Vector2> OnTap;
        public event System.Action<Vector2> OnDoubleTap;
        public event System.Action<Vector2> OnLongPress;
        public event System.Action<Vector2, float> OnPinch;
        public event System.Action<Vector2, float> OnRotation;
        public event System.Action<Vector2, SwipeDirection> OnSwipe;
        public event System.Action<Vector2> OnJoystickInput;

        private void Awake()
        {
            InitializeRecognizers();
        }

        private void InitializeRecognizers()
        {
            tapRecognizer = new TapRecognizer(tapMaxDistance, tapMaxDuration, doubleTapWindow);
            longPressRecognizer = new LongPressRecognizer(longPressDelay, tapMaxDistance);
            pinchRecognizer = new PinchRecognizer(pinchMinDistance);
            rotationRecognizer = new RotationRecognizer(rotationThreshold);
            swipeRecognizer = new SwipeRecognizer(swipeMinDistance, swipeMaxDuration);
            virtualJoystick = new VirtualJoystick();

            // Subscribe to events
            tapRecognizer.OnTap += (pos) => OnTap?.Invoke(pos);
            tapRecognizer.OnDoubleTap += (pos) => OnDoubleTap?.Invoke(pos);
            longPressRecognizer.OnLongPress += (pos) => OnLongPress?.Invoke(pos);
            pinchRecognizer.OnPinch += (pos, scale) => OnPinch?.Invoke(pos, scale);
            rotationRecognizer.OnRotation += (pos, angle) => OnRotation?.Invoke(pos, angle);
            swipeRecognizer.OnSwipe += (pos, dir) => OnSwipe?.Invoke(pos, dir);
            virtualJoystick.OnJoystickInput += (input) => OnJoystickInput?.Invoke(input);
        }

        public void ProcessTouch(TouchPoint touch)
        {
            // Process through all recognizers
            tapRecognizer.ProcessTouch(touch);
            longPressRecognizer.ProcessTouch(touch);
            pinchRecognizer.ProcessTouch(touch);
            rotationRecognizer.ProcessTouch(touch);
            swipeRecognizer.ProcessTouch(touch);
            virtualJoystick.ProcessTouch(touch);
        }

        public void ProcessMultiTouch(List<TouchPoint> touches)
        {
            pinchRecognizer.ProcessMultiTouch(touches);
            rotationRecognizer.ProcessMultiTouch(touches);
        }
    }

    /// <summary>
    /// Tap and double tap gesture recognizer
    /// </summary>
    public class TapRecognizer
    {
        private float maxDistance;
        private float maxDuration;
        private float doubleTapWindow;

        private Vector2 tapPosition;
        private float tapTime;
        private int tapCount = 0;
        private bool awaitingDoubleTap = false;

        public event System.Action<Vector2> OnTap;
        public event System.Action<Vector2> OnDoubleTap;

        public TapRecognizer(float maxDistance, float maxDuration, float doubleTapWindow)
        {
            this.maxDistance = maxDistance;
            this.maxDuration = maxDuration;
            this.doubleTapWindow = doubleTapWindow;
        }

        public void ProcessTouch(TouchPoint touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    tapPosition = touch.position;
                    tapTime = Time.time;
                    break;

                case TouchPhase.Ended:
                    var distance = Vector2.Distance(touch.position, tapPosition);
                    var duration = Time.time - tapTime;

                    if (distance <= maxDistance && duration <= maxDuration)
                    {
                        tapCount++;

                        if (awaitingDoubleTap && tapCount == 2)
                        {
                            OnDoubleTap?.Invoke(tapPosition);
                            Reset();
                        }
                        else if (tapCount == 1)
                        {
                            awaitingDoubleTap = true;
                            // Start coroutine for double tap timeout
                            MonoBehaviour.FindObjectOfType<GestureRecognizer>()
                                .StartCoroutine(DoubleTapTimeout());
                        }
                    }
                    else
                    {
                        Reset();
                    }
                    break;

                case TouchPhase.Moved:
                    var moveDistance = Vector2.Distance(touch.position, tapPosition);
                    if (moveDistance > maxDistance)
                    {
                        Reset();
                    }
                    break;
            }
        }

        private System.Collections.IEnumerator DoubleTapTimeout()
        {
            yield return new WaitForSeconds(doubleTapWindow);

            if (awaitingDoubleTap && tapCount == 1)
            {
                OnTap?.Invoke(tapPosition);
            }

            Reset();
        }

        private void Reset()
        {
            tapCount = 0;
            awaitingDoubleTap = false;
        }
    }

    /// <summary>
    /// Long press gesture recognizer
    /// </summary>
    public class LongPressRecognizer
    {
        private float pressDelay;
        private float allowableMovement;

        private Vector2 pressPosition;
        private float pressStartTime;
        private bool isPressed = false;
        private bool longPressTriggered = false;

        public event System.Action<Vector2> OnLongPress;

        public LongPressRecognizer(float pressDelay, float allowableMovement)
        {
            this.pressDelay = pressDelay;
            this.allowableMovement = allowableMovement;
        }

        public void ProcessTouch(TouchPoint touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    pressPosition = touch.position;
                    pressStartTime = Time.time;
                    isPressed = true;
                    longPressTriggered = false;
                    break;

                case TouchPhase.Moved:
                    if (isPressed)
                    {
                        var distance = Vector2.Distance(touch.position, pressPosition);
                        if (distance > allowableMovement)
                        {
                            Reset();
                        }
                        else if (!longPressTriggered && (Time.time - pressStartTime) >= pressDelay)
                        {
                            OnLongPress?.Invoke(pressPosition);
                            longPressTriggered = true;
                        }
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (isPressed && !longPressTriggered && (Time.time - pressStartTime) >= pressDelay)
                    {
                        OnLongPress?.Invoke(pressPosition);
                    }
                    Reset();
                    break;
            }
        }

        private void Reset()
        {
            isPressed = false;
            longPressTriggered = false;
        }
    }

    /// <summary>
    /// Pinch gesture recognizer
    /// </summary>
    public class PinchRecognizer
    {
        private float minimumDistance;
        private float initialDistance;
        private float currentScale = 1.0f;
        private bool isPinching = false;

        public event System.Action<Vector2, float> OnPinch;

        public PinchRecognizer(float minimumDistance)
        {
            this.minimumDistance = minimumDistance;
        }

        public void ProcessTouch(TouchPoint touch)
        {
            // Single touch processing for state management
        }

        public void ProcessMultiTouch(List<TouchPoint> touches)
        {
            if (touches.Count == 2)
            {
                var touch1 = touches[0];
                var touch2 = touches[1];
                var distance = Vector2.Distance(touch1.position, touch2.position);
                var centerPoint = (touch1.position + touch2.position) * 0.5f;

                if (!isPinching)
                {
                    if (distance >= minimumDistance)
                    {
                        initialDistance = distance;
                        isPinching = true;
                        currentScale = 1.0f;
                    }
                }
                else
                {
                    if (touch1.phase == TouchPhase.Ended || touch2.phase == TouchPhase.Ended)
                    {
                        isPinching = false;
                    }
                    else
                    {
                        var newScale = distance / initialDistance;
                        if (Mathf.Abs(newScale - currentScale) > 0.01f)
                        {
                            currentScale = newScale;
                            OnPinch?.Invoke(centerPoint, currentScale);
                        }
                    }
                }
            }
            else
            {
                isPinching = false;
            }
        }
    }

    /// <summary>
    /// Rotation gesture recognizer
    /// </summary>
    public class RotationRecognizer
    {
        private float threshold;
        private float initialAngle;
        private float currentRotation = 0.0f;
        private bool isRotating = false;

        public event System.Action<Vector2, float> OnRotation;

        public RotationRecognizer(float threshold)
        {
            this.threshold = threshold;
        }

        public void ProcessTouch(TouchPoint touch)
        {
            // Single touch processing for state management
        }

        public void ProcessMultiTouch(List<TouchPoint> touches)
        {
            if (touches.Count == 2)
            {
                var touch1 = touches[0];
                var touch2 = touches[1];
                var currentAngle = CalculateAngle(touch1.position, touch2.position);
                var centerPoint = (touch1.position + touch2.position) * 0.5f;

                if (!isRotating)
                {
                    initialAngle = currentAngle;
                    isRotating = true;
                    currentRotation = 0.0f;
                }
                else
                {
                    if (touch1.phase == TouchPhase.Ended || touch2.phase == TouchPhase.Ended)
                    {
                        isRotating = false;
                    }
                    else
                    {
                        var angleDiff = NormalizeAngle(currentAngle - initialAngle);
                        if (Mathf.Abs(angleDiff) > threshold)
                        {
                            currentRotation = angleDiff;
                            OnRotation?.Invoke(centerPoint, currentRotation);
                        }
                    }
                }
            }
            else
            {
                isRotating = false;
            }
        }

        private float CalculateAngle(Vector2 point1, Vector2 point2)
        {
            var deltaY = point2.y - point1.y;
            var deltaX = point2.x - point1.x;
            return Mathf.Atan2(deltaY, deltaX) * Mathf.Rad2Deg;
        }

        private float NormalizeAngle(float angle)
        {
            while (angle > 180.0f) angle -= 360.0f;
            while (angle < -180.0f) angle += 360.0f;
            return angle;
        }
    }

    /// <summary>
    /// Swipe gesture recognizer
    /// </summary>
    public class SwipeRecognizer
    {
        private float minimumDistance;
        private float maximumDuration;

        private Vector2 startPosition;
        private float startTime;
        private bool isTracking = false;

        public event System.Action<Vector2, SwipeDirection> OnSwipe;

        public SwipeRecognizer(float minimumDistance, float maximumDuration)
        {
            this.minimumDistance = minimumDistance;
            this.maximumDuration = maximumDuration;
        }

        public void ProcessTouch(TouchPoint touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    startPosition = touch.position;
                    startTime = Time.time;
                    isTracking = true;
                    break;

                case TouchPhase.Moved:
                    if (isTracking)
                    {
                        var distance = Vector2.Distance(touch.position, startPosition);
                        if (distance >= minimumDistance)
                        {
                            var direction = CalculateSwipeDirection(startPosition, touch.position);
                            OnSwipe?.Invoke(startPosition, direction);
                            isTracking = false;
                        }
                    }
                    break;

                case TouchPhase.Ended:
                    if (isTracking)
                    {
                        var distance = Vector2.Distance(touch.position, startPosition);
                        var duration = Time.time - startTime;

                        if (distance >= minimumDistance && duration <= maximumDuration)
                        {
                            var direction = CalculateSwipeDirection(startPosition, touch.position);
                            OnSwipe?.Invoke(startPosition, direction);
                        }
                    }
                    isTracking = false;
                    break;

                case TouchPhase.Canceled:
                    isTracking = false;
                    break;
            }
        }

        private SwipeDirection CalculateSwipeDirection(Vector2 start, Vector2 end)
        {
            var delta = end - start;
            var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

            if (angle < 0) angle += 360.0f;

            if (angle >= 337.5f || angle < 22.5f) return SwipeDirection.Right;
            else if (angle >= 22.5f && angle < 67.5f) return SwipeDirection.UpRight;
            else if (angle >= 67.5f && angle < 112.5f) return SwipeDirection.Up;
            else if (angle >= 112.5f && angle < 157.5f) return SwipeDirection.UpLeft;
            else if (angle >= 157.5f && angle < 202.5f) return SwipeDirection.Left;
            else if (angle >= 202.5f && angle < 247.5f) return SwipeDirection.DownLeft;
            else if (angle >= 247.5f && angle < 292.5f) return SwipeDirection.Down;
            else return SwipeDirection.DownRight;
        }
    }

    /// <summary>
    /// Virtual joystick implementation
    /// </summary>
    public class VirtualJoystick
    {
        private Vector2 centerPosition;
        private Vector2 knobPosition;
        private float radius = 100f;
        private float deadZone = 0.1f;
        private bool isActive = false;
        private int touchId = -1;

        public event System.Action<Vector2> OnJoystickInput;

        public void ProcessTouch(TouchPoint touch)
        {
            if (!isActive)
            {
                if (touch.phase == TouchPhase.Began && IsInJoystickArea(touch.position))
                {
                    ActivateJoystick(touch);
                }
            }
            else
            {
                if (touch.id == touchId)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        DeactivateJoystick();
                    }
                    else
                    {
                        UpdateJoystickPosition(touch);
                    }
                }
            }
        }

        private bool IsInJoystickArea(Vector2 position)
        {
            // Define joystick activation area (left side of screen)
            return position.x < Screen.width * 0.5f && position.y < Screen.height * 0.8f;
        }

        private void ActivateJoystick(TouchPoint touch)
        {
            isActive = true;
            touchId = touch.id;
            centerPosition = touch.position;
            knobPosition = touch.position;
        }

        private void DeactivateJoystick()
        {
            isActive = false;
            touchId = -1;
            OnJoystickInput?.Invoke(Vector2.zero);
        }

        private void UpdateJoystickPosition(TouchPoint touch)
        {
            var offset = touch.position - centerPosition;
            var distance = offset.magnitude;

            if (distance <= radius)
            {
                knobPosition = touch.position;
            }
            else
            {
                var direction = offset.normalized;
                knobPosition = centerPosition + direction * radius;
            }

            var normalizedInput = (knobPosition - centerPosition) / radius;

            if (normalizedInput.magnitude < deadZone)
            {
                normalizedInput = Vector2.zero;
            }

            OnJoystickInput?.Invoke(normalizedInput);
        }
    }

    // Enums
    public enum SwipeDirection
    {
        Up, Down, Left, Right, UpLeft, UpRight, DownLeft, DownRight
    }
}