using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Input.Algorithms
{
    /// <summary>
    /// Core touch input processing system with lag compensation and smoothing
    /// </summary>
    public class TouchProcessor : MonoBehaviour
    {
        [Header("Touch Processing Settings")]
        [SerializeField] private float deadZoneRadius = 10.0f;
        [SerializeField] private float sensitivity = 1.0f;
        [SerializeField] private int maxTouchHistory = 30;
        [SerializeField] private float predictionTime = 0.016f; // 1 frame at 60fps

        [Header("Kalman Filter Settings")]
        [SerializeField] private float processNoise = 0.1f;
        [SerializeField] private float measurementNoise = 0.3f;

        // Touch tracking data structures
        private Dictionary<int, TouchPoint> activeTouches = new Dictionary<int, TouchPoint>();
        private Dictionary<int, KalmanFilter> kalmanFilters = new Dictionary<int, KalmanFilter>();
        private Queue<TouchFrame> touchHistory = new Queue<TouchFrame>();
        private Dictionary<int, Vector2> previousPositions = new Dictionary<int, Vector2>();
        private Dictionary<int, Vector2> velocities = new Dictionary<int, Vector2>();

        // Performance tracking
        private float averageInputLatency = 16.67f; // Default 60fps
        private Queue<float> latencyHistory = new Queue<float>();

        public event System.Action<TouchEvent> OnTouchProcessed;

        private void Update()
        {
            ProcessTouchInput();
        }

        /// <summary>
        /// Main touch processing pipeline
        /// </summary>
        private void ProcessTouchInput()
        {
            var currentFrame = new TouchFrame
            {
                frameId = Time.frameCount,
                timestamp = Time.realtimeSinceStartup * 1000, // Convert to milliseconds
                touches = new List<TouchPoint>()
            };

            // Process all current touches
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var unityTouch = UnityEngine.Input.GetTouch(i);
                var touchPoint = ProcessSingleTouch(unityTouch);
                currentFrame.touches.Add(touchPoint);

                // Update active touches
                if (touchPoint.phase == TouchPhase.Ended || touchPoint.phase == TouchPhase.Canceled)
                {
                    RemoveTouch(touchPoint.id);
                }
                else
                {
                    activeTouches[touchPoint.id] = touchPoint;
                }
            }

            // Store frame history
            touchHistory.Enqueue(currentFrame);
            if (touchHistory.Count > maxTouchHistory)
            {
                touchHistory.Dequeue();
            }

            // Dispatch processed touch events
            foreach (var touch in currentFrame.touches)
            {
                DispatchTouchEvent(touch);
            }
        }

        /// <summary>
        /// Process individual touch with smoothing and prediction
        /// </summary>
        private TouchPoint ProcessSingleTouch(Touch unityTouch)
        {
            var touchPoint = new TouchPoint
            {
                id = unityTouch.fingerId,
                position = unityTouch.position,
                pressure = unityTouch.pressure,
                timestamp = Time.realtimeSinceStartup * 1000,
                phase = unityTouch.phase,
                radius = unityTouch.radius
            };

            // Apply dead zone filtering for new touches
            if (touchPoint.phase == TouchPhase.Began)
            {
                touchPoint = ApplyDeadZone(touchPoint);
            }

            // Smooth position using Kalman filter
            touchPoint.position = SmoothPosition(touchPoint);

            // Predict next position for lag compensation
            touchPoint.predictedPosition = PredictPosition(touchPoint);

            // Update velocity tracking
            UpdateVelocity(touchPoint);

            return touchPoint;
        }

        /// <summary>
        /// Apply dead zone filtering to reduce small movements
        /// </summary>
        private TouchPoint ApplyDeadZone(TouchPoint touch)
        {
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var distanceFromCenter = Vector2.Distance(touch.position, screenCenter);

            if (distanceFromCenter < deadZoneRadius)
            {
                touch.position = screenCenter;
            }

            return touch;
        }

        /// <summary>
        /// Smooth touch position using Kalman filtering
        /// </summary>
        private Vector2 SmoothPosition(TouchPoint touch)
        {
            if (!kalmanFilters.ContainsKey(touch.id))
            {
                kalmanFilters[touch.id] = new KalmanFilter(processNoise, measurementNoise);
                kalmanFilters[touch.id].Initialize(touch.position);
            }

            if (!previousPositions.ContainsKey(touch.id))
            {
                previousPositions[touch.id] = touch.position;
                return touch.position;
            }

            var deltaTime = Time.deltaTime;
            return kalmanFilters[touch.id].Update(touch.position, deltaTime);
        }

        /// <summary>
        /// Predict future touch position for lag compensation
        /// </summary>
        private Vector2 PredictPosition(TouchPoint touch)
        {
            if (touchHistory.Count < 3)
            {
                return touch.position;
            }

            var velocity = GetTouchVelocity(touch.id);
            var acceleration = GetTouchAcceleration(touch.id);

            var compensationTime = predictionTime + (averageInputLatency / 1000f);

            var predictedPos = touch.position +
                              velocity * compensationTime +
                              0.5f * acceleration * compensationTime * compensationTime;

            return ClampToScreen(predictedPos);
        }

        /// <summary>
        /// Update velocity tracking for touch
        /// </summary>
        private void UpdateVelocity(TouchPoint touch)
        {
            if (previousPositions.ContainsKey(touch.id))
            {
                var deltaPos = touch.position - previousPositions[touch.id];
                var deltaTime = Time.deltaTime;

                if (deltaTime > 0)
                {
                    velocities[touch.id] = deltaPos / deltaTime;
                }
            }

            previousPositions[touch.id] = touch.position;
        }

        /// <summary>
        /// Get current velocity for touch ID
        /// </summary>
        private Vector2 GetTouchVelocity(int touchId)
        {
            return velocities.ContainsKey(touchId) ? velocities[touchId] : Vector2.zero;
        }

        /// <summary>
        /// Calculate acceleration for touch ID
        /// </summary>
        private Vector2 GetTouchAcceleration(int touchId)
        {
            if (touchHistory.Count < 2) return Vector2.zero;

            var frames = touchHistory.ToArray();
            var currentFrame = frames[frames.Length - 1];
            var previousFrame = frames[frames.Length - 2];

            var currentTouch = currentFrame.touches.FirstOrDefault(t => t.id == touchId);
            var previousTouch = previousFrame.touches.FirstOrDefault(t => t.id == touchId);

            if (currentTouch == null || previousTouch == null) return Vector2.zero;

            var currentVel = GetTouchVelocity(touchId);
            var deltaTime = (currentFrame.timestamp - previousFrame.timestamp) / 1000f;

            if (deltaTime > 0)
            {
                var previousVel = (currentTouch.position - previousTouch.position) / deltaTime;
                return (currentVel - previousVel) / deltaTime;
            }

            return Vector2.zero;
        }

        /// <summary>
        /// Clamp position to screen bounds
        /// </summary>
        private Vector2 ClampToScreen(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, 0, Screen.width),
                Mathf.Clamp(position.y, 0, Screen.height)
            );
        }

        /// <summary>
        /// Remove touch from tracking
        /// </summary>
        private void RemoveTouch(int touchId)
        {
            activeTouches.Remove(touchId);
            kalmanFilters.Remove(touchId);
            previousPositions.Remove(touchId);
            velocities.Remove(touchId);
        }

        /// <summary>
        /// Dispatch processed touch event
        /// </summary>
        private void DispatchTouchEvent(TouchPoint touch)
        {
            var touchEvent = new TouchEvent
            {
                touchPoint = touch,
                velocity = GetTouchVelocity(touch.id),
                timestamp = touch.timestamp
            };

            OnTouchProcessed?.Invoke(touchEvent);
        }

        /// <summary>
        /// Calibrate sensitivity based on device info
        /// </summary>
        public void CalibrateSensitivity()
        {
            var screenDiagonal = Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height);
            var referenceDiagonal = 1920f; // Reference screen diagonal
            var sizeFactor = screenDiagonal / referenceDiagonal;

            var dpi = Screen.dpi > 0 ? Screen.dpi : 300f;
            var dpiFactor = dpi / 300f;

            sensitivity = Mathf.Clamp(sizeFactor * dpiFactor, 0.3f, 3.0f);
        }

        /// <summary>
        /// Optimize for battery usage
        /// </summary>
        public void OptimizeForBattery(float batteryLevel, bool isCharging)
        {
            if (!isCharging && batteryLevel < 0.2f)
            {
                // Reduce processing complexity
                maxTouchHistory = 15;
                predictionTime *= 0.7f;
            }
            else if (batteryLevel > 0.8f || isCharging)
            {
                // Enable full features
                maxTouchHistory = 30;
                predictionTime = 0.016f;
            }
        }
    }

    /// <summary>
    /// Kalman filter for position smoothing
    /// </summary>
    public class KalmanFilter
    {
        private Vector2 state;
        private float processNoise;
        private float measurementNoise;
        private float estimationError = 1.0f;

        public KalmanFilter(float processNoise, float measurementNoise)
        {
            this.processNoise = processNoise;
            this.measurementNoise = measurementNoise;
        }

        public void Initialize(Vector2 initialState)
        {
            state = initialState;
        }

        public Vector2 Update(Vector2 measurement, float deltaTime)
        {
            // Prediction step
            estimationError += processNoise * deltaTime;

            // Update step
            var kalmanGain = estimationError / (estimationError + measurementNoise);
            state = state + kalmanGain * (measurement - state);
            estimationError = (1 - kalmanGain) * estimationError;

            return state;
        }
    }

    // Data structures
    [System.Serializable]
    public class TouchPoint
    {
        public int id;
        public Vector2 position;
        public Vector2 predictedPosition;
        public float pressure;
        public float timestamp;
        public TouchPhase phase;
        public float radius;
    }

    [System.Serializable]
    public class TouchFrame
    {
        public int frameId;
        public float timestamp;
        public List<TouchPoint> touches;
    }

    [System.Serializable]
    public class TouchEvent
    {
        public TouchPoint touchPoint;
        public Vector2 velocity;
        public float timestamp;
    }
}