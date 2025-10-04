using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids
{
    /// <summary>
    /// EventBus - Event-Driven Communication System
    /// Week 1 Day 2 - TDD Implementation (C# Port from JavaScript)
    ///
    /// Provides publish-subscribe pattern for decoupled component communication
    /// Allows components to communicate without direct dependencies
    /// </summary>
    public class EventBus
    {
        private readonly Dictionary<string, List<Action<object>>> events = new Dictionary<string, List<Action<object>>>();
        private Action<object>[] callbackBuffer = new Action<object>[16]; // Reusable buffer for zero-allocation iteration

        /// <summary>
        /// Subscribe to an event
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        /// <param name="callback">Function to call when event fires</param>
        /// <returns>Unsubscribe function</returns>
        public Action Subscribe(string eventName, Action<object> callback)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                throw new ArgumentException("Event name cannot be empty", nameof(eventName));
            }

            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback), "Callback must not be null");
            }

            if (!events.ContainsKey(eventName))
            {
                events[eventName] = new List<Action<object>>();
            }

            var subscribers = events[eventName];
            subscribers.Add(callback);

            // Return unsubscribe function
            bool isUnsubscribed = false;
            return () =>
            {
                if (isUnsubscribed) return; // Safe to call multiple times
                isUnsubscribed = true;

                if (events.ContainsKey(eventName))
                {
                    events[eventName].Remove(callback);
                }
            };
        }

        /// <summary>
        /// Subscribe to an event, but only receive it once
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        /// <param name="callback">Function to call when event fires</param>
        /// <returns>Unsubscribe function</returns>
        public Action SubscribeOnce(string eventName, Action<object> callback)
        {
            Action unsubscribe = null;
            unsubscribe = Subscribe(eventName, (data) =>
            {
                unsubscribe();
                callback(data);
            });
            return unsubscribe;
        }

        /// <summary>
        /// Fire an event to all subscribers
        /// Zero-allocation implementation using array buffer
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        /// <param name="data">Data to pass to subscribers</param>
        public void Fire(string eventName, object data)
        {
            if (!events.ContainsKey(eventName))
            {
                return; // No subscribers, safe to ignore
            }

            var subscribers = events[eventName];
            int subscriberCount = subscribers.Count;

            if (subscriberCount == 0)
            {
                return;
            }

            // Expand buffer if needed (rare operation, amortized zero-allocation)
            if (subscriberCount > callbackBuffer.Length)
            {
                callbackBuffer = new Action<object>[subscriberCount * 2];
            }

            // Copy subscribers to buffer to handle concurrent modification
            // This is zero-allocation after initial buffer allocation
            subscribers.CopyTo(callbackBuffer, 0);

            // Call all subscribers, catching errors to prevent one callback from breaking others
            for (int i = 0; i < subscriberCount; i++)
            {
                try
                {
                    callbackBuffer[i](data);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"EventBus: Error in callback for event \"{eventName}\": {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Unsubscribe all callbacks for a specific event
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        public void UnsubscribeAll(string eventName)
        {
            events.Remove(eventName);
        }

        /// <summary>
        /// Clear all event subscriptions
        /// </summary>
        public void Clear()
        {
            events.Clear();
        }

        /// <summary>
        /// Get the number of subscribers for an event
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        /// <returns>Number of subscribers</returns>
        public int GetSubscriberCount(string eventName)
        {
            if (!events.ContainsKey(eventName))
            {
                return 0;
            }
            return events[eventName].Count;
        }

        /// <summary>
        /// Get all registered event names
        /// </summary>
        /// <returns>Array of event names</returns>
        public string[] GetEventNames()
        {
            var names = new string[events.Count];
            events.Keys.CopyTo(names, 0);
            return names;
        }

        /// <summary>
        /// Check if an event has any subscribers
        /// </summary>
        /// <param name="eventName">Event identifier</param>
        /// <returns>True if event has subscribers</returns>
        public bool HasSubscribers(string eventName)
        {
            return events.ContainsKey(eventName) && events[eventName].Count > 0;
        }
    }
}
