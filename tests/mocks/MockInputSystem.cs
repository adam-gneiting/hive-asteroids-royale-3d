using UnityEngine;
using System.Collections.Generic;
using System.Collections;

namespace HiveAsteroids.Testing.Mocks
{
    /// <summary>
    /// Mock input system for testing touch interactions
    /// </summary>
    public class MockInputSystem : MonoBehaviour
    {
        private List<MockTouch> activeTouches;
        private int nextTouchId;

        public int TouchCount => activeTouches.Count;
        public IReadOnlyList<MockTouch> Touches => activeTouches;

        private void Awake()
        {
            activeTouches = new List<MockTouch>();
            nextTouchId = 0;
        }

        public MockTouch SimulateTouch(Vector2 position, TouchPhase phase = TouchPhase.Began)
        {
            var touch = new MockTouch
            {
                fingerId = nextTouchId++,
                position = position,
                phase = phase,
                deltaPosition = Vector2.zero,
                deltaTime = Time.deltaTime,
                tapCount = 1,
                pressure = 1f,
                radius = 20f
            };

            switch (phase)
            {
                case TouchPhase.Began:
                    activeTouches.Add(touch);
                    break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    var existingTouch = activeTouches.Find(t => t.fingerId == touch.fingerId);
                    if (existingTouch != null)
                    {
                        activeTouches.Remove(existingTouch);
                    }
                    break;
            }

            return touch;
        }

        public void SimulateTouchSequence(Vector2 startPos, Vector2 endPos, float duration, int steps = 10)
        {
            StartCoroutine(TouchSequenceCoroutine(startPos, endPos, duration, steps));
        }

        private IEnumerator TouchSequenceCoroutine(Vector2 startPos, Vector2 endPos, float duration, int steps)
        {
            var touch = SimulateTouch(startPos, TouchPhase.Began);
            var stepTime = duration / steps;

            for (int i = 1; i <= steps; i++)
            {
                yield return new WaitForSeconds(stepTime);
                var currentPos = Vector2.Lerp(startPos, endPos, (float)i / steps);
                touch.position = currentPos;
                touch.phase = TouchPhase.Moved;
                touch.deltaPosition = currentPos - touch.position;
            }

            touch.phase = TouchPhase.Ended;
            activeTouches.Remove(touch);
        }

        public void SimulatePinch(Vector2 center, float startDistance, float endDistance, float duration)
        {
            StartCoroutine(PinchCoroutine(center, startDistance, endDistance, duration));
        }

        private IEnumerator PinchCoroutine(Vector2 center, float startDistance, float endDistance, float duration)
        {
            var touch1 = SimulateTouch(center + Vector2.left * startDistance * 0.5f, TouchPhase.Began);
            var touch2 = SimulateTouch(center + Vector2.right * startDistance * 0.5f, TouchPhase.Began);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var progress = elapsed / duration;
                var currentDistance = Mathf.Lerp(startDistance, endDistance, progress);

                touch1.position = center + Vector2.left * currentDistance * 0.5f;
                touch2.position = center + Vector2.right * currentDistance * 0.5f;
                touch1.phase = TouchPhase.Moved;
                touch2.phase = TouchPhase.Moved;

                yield return null;
            }

            touch1.phase = TouchPhase.Ended;
            touch2.phase = TouchPhase.Ended;
            activeTouches.Remove(touch1);
            activeTouches.Remove(touch2);
        }

        public void ClearAllTouches()
        {
            activeTouches.Clear();
            nextTouchId = 0;
        }

        public MockTouch GetTouch(int index)
        {
            return index < activeTouches.Count ? activeTouches[index] : null;
        }
    }

    [System.Serializable]
    public class MockTouch
    {
        public int fingerId;
        public Vector2 position;
        public Vector2 deltaPosition;
        public float deltaTime;
        public int tapCount;
        public TouchPhase phase;
        public float pressure;
        public float radius;
        public float maximumPossiblePressure = 1f;
        public float altitudeAngle;
        public float azimuthAngle;
        public TouchType type = TouchType.Direct;
    }
}