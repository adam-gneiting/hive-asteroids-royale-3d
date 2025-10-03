using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// TouchInputService - Mobile-First Touch Input System
    /// Week 1 Day 4 - TDD Implementation (C# Port from JavaScript)
    ///
    /// Provides touch input processing for mobile 6DOF controls
    /// Handles movement, rotation, and fire inputs with deadzone and sensitivity
    /// </summary>
    public class TouchInputService
    {
        private class Touch
        {
            public int Identifier { get; set; }
            public float StartX { get; set; }
            public float StartY { get; set; }
            public float CurrentX { get; set; }
            public float CurrentY { get; set; }
        }

        private readonly Dictionary<int, Touch> touches = new Dictionary<int, Touch>();
        private float deadzone = 10f;
        private float maxDistance = 100f;
        private float sensitivity = 1.0f;

        private Vector2 movementInput = Vector2.zero;
        private Vector2 rotationInput = Vector2.zero;
        private bool firePressed = false;

        /// <summary>
        /// Process touch start event
        /// </summary>
        /// <param name="touch">Touch event data (must have Identifier, ClientX, ClientY properties)</param>
        public void ProcessTouchStart(object touch)
        {
            if (touch == null) return;

            // Use reflection to get properties (handles test TouchData class)
            var type = touch.GetType();
            var identifierProp = type.GetProperty("Identifier");
            var clientXProp = type.GetProperty("ClientX");
            var clientYProp = type.GetProperty("ClientY");

            if (identifierProp == null || clientXProp == null || clientYProp == null)
                return;

            int identifier = (int)identifierProp.GetValue(touch);
            float clientX = System.Convert.ToSingle(clientXProp.GetValue(touch));
            float clientY = System.Convert.ToSingle(clientYProp.GetValue(touch));

            // Store touch with start position
            touches[identifier] = new Touch
            {
                Identifier = identifier,
                StartX = clientX,
                StartY = clientY,
                CurrentX = clientX,
                CurrentY = clientY
            };

            // First touch triggers fire
            if (touches.Count == 1)
            {
                firePressed = true;
            }

            UpdateInputs();
        }

        /// <summary>
        /// Process touch move event
        /// </summary>
        /// <param name="touch">Touch event data</param>
        public void ProcessTouchMove(object touch)
        {
            if (touch == null) return;

            var type = touch.GetType();
            var identifierProp = type.GetProperty("Identifier");
            var clientXProp = type.GetProperty("ClientX");
            var clientYProp = type.GetProperty("ClientY");

            if (identifierProp == null || clientXProp == null || clientYProp == null)
                return;

            int identifier = (int)identifierProp.GetValue(touch);
            float clientX = System.Convert.ToSingle(clientXProp.GetValue(touch));
            float clientY = System.Convert.ToSingle(clientYProp.GetValue(touch));

            if (!touches.TryGetValue(identifier, out Touch storedTouch))
                return;

            // Update current position
            storedTouch.CurrentX = clientX;
            storedTouch.CurrentY = clientY;

            UpdateInputs();
        }

        /// <summary>
        /// Process touch end event
        /// </summary>
        /// <param name="touch">Touch event data</param>
        public void ProcessTouchEnd(object touch)
        {
            if (touch == null) return;

            var type = touch.GetType();
            var identifierProp = type.GetProperty("Identifier");
            if (identifierProp == null) return;

            int identifier = (int)identifierProp.GetValue(touch);
            touches.Remove(identifier);
            UpdateInputs();
        }

        /// <summary>
        /// Process touch cancel event
        /// </summary>
        /// <param name="touch">Touch event data</param>
        public void ProcessTouchCancel(object touch)
        {
            if (touch == null) return;

            var type = touch.GetType();
            var identifierProp = type.GetProperty("Identifier");
            if (identifierProp == null) return;

            int identifier = (int)identifierProp.GetValue(touch);
            touches.Remove(identifier);
            UpdateInputs();
        }

        /// <summary>
        /// Get normalized movement input vector
        /// </summary>
        /// <returns>Movement vector (-1 to 1)</returns>
        public Vector2 GetMovementInput()
        {
            return movementInput;
        }

        /// <summary>
        /// Get normalized rotation input vector
        /// </summary>
        /// <returns>Rotation vector (-1 to 1)</returns>
        public Vector2 GetRotationInput()
        {
            return rotationInput;
        }

        /// <summary>
        /// Get fire button state
        /// </summary>
        /// <returns>True if fire button pressed</returns>
        public bool GetFireInput()
        {
            bool wasPressed = firePressed;
            firePressed = false; // Clear after reading (one-shot)
            return wasPressed;
        }

        /// <summary>
        /// Set input deadzone
        /// </summary>
        /// <param name="deadzone">Minimum distance to register input</param>
        public void SetDeadzone(float deadzone)
        {
            this.deadzone = deadzone;
        }

        /// <summary>
        /// Set maximum input distance
        /// </summary>
        /// <param name="maxDistance">Maximum distance for normalization</param>
        public void SetMaxDistance(float maxDistance)
        {
            this.maxDistance = maxDistance;
        }

        /// <summary>
        /// Set input sensitivity
        /// </summary>
        /// <param name="sensitivity">Sensitivity multiplier</param>
        public void SetSensitivity(float sensitivity)
        {
            this.sensitivity = sensitivity;
        }

        /// <summary>
        /// Reset all input state
        /// </summary>
        public void Reset()
        {
            touches.Clear();
            movementInput = Vector2.zero;
            rotationInput = Vector2.zero;
            firePressed = false;
        }

        /// <summary>
        /// Update input vectors based on active touches
        /// </summary>
        private void UpdateInputs()
        {
            // Clear inputs if no touches
            if (touches.Count == 0)
            {
                movementInput = Vector2.zero;
                rotationInput = Vector2.zero;
                return;
            }

            // Convert dictionary to list for indexed access
            var touchList = new List<Touch>(touches.Values);

            // First touch = movement
            if (touchList.Count > 0)
            {
                movementInput = CalculateInput(touchList[0]);
            }

            // Second touch = rotation
            if (touchList.Count > 1)
            {
                rotationInput = CalculateInput(touchList[1]);
            }
            else
            {
                rotationInput = Vector2.zero;
            }
        }

        /// <summary>
        /// Calculate normalized input from touch delta
        /// </summary>
        /// <param name="touch">Touch data</param>
        /// <returns>Normalized input vector</returns>
        private Vector2 CalculateInput(Touch touch)
        {
            float deltaX = touch.CurrentX - touch.StartX;
            float deltaY = touch.CurrentY - touch.StartY;

            // Calculate distance
            float distance = Mathf.Sqrt(deltaX * deltaX + deltaY * deltaY);

            // Apply deadzone
            if (distance < deadzone)
            {
                return Vector2.zero;
            }

            // Normalize by max distance and apply sensitivity
            float normalizedDistance = Mathf.Min(distance / maxDistance, 1.0f);
            float scale = normalizedDistance * sensitivity;

            // Clamp to [-1, 1]
            float x = Mathf.Clamp((deltaX / distance) * scale, -1f, 1f);
            float y = Mathf.Clamp((deltaY / distance) * scale, -1f, 1f);

            return new Vector2(x, y);
        }
    }
}
