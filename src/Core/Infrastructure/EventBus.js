/**
 * EventBus - Event-Driven Communication System
 * Week 1 Day 2 - TDD Implementation
 *
 * Provides publish-subscribe pattern for decoupled component communication
 * Allows components to communicate without direct dependencies
 */

class EventBus {
  constructor() {
    this.events = new Map();
  }

  /**
   * Subscribe to an event
   * @param {string} eventName - Event identifier
   * @param {Function} callback - Function to call when event fires
   * @returns {Function} Unsubscribe function
   * @throws {Error} if eventName is empty or callback is not a function
   */
  subscribe(eventName, callback) {
    if (!eventName || eventName.trim() === '') {
      throw new Error('Event name cannot be empty');
    }

    if (typeof callback !== 'function') {
      throw new Error('Callback must be a function');
    }

    if (!this.events.has(eventName)) {
      this.events.set(eventName, []);
    }

    const subscribers = this.events.get(eventName);
    subscribers.push(callback);

    // Return unsubscribe function
    let isUnsubscribed = false;
    return () => {
      if (isUnsubscribed) return; // Safe to call multiple times
      isUnsubscribed = true;

      const index = subscribers.indexOf(callback);
      if (index !== -1) {
        subscribers.splice(index, 1);
      }
    };
  }

  /**
   * Subscribe to an event, but only receive it once
   * @param {string} eventName - Event identifier
   * @param {Function} callback - Function to call when event fires
   * @returns {Function} Unsubscribe function
   */
  once(eventName, callback) {
    const unsubscribe = this.subscribe(eventName, (data) => {
      unsubscribe();
      callback(data);
    });
    return unsubscribe;
  }

  /**
   * Fire an event to all subscribers
   * @param {string} eventName - Event identifier
   * @param {*} data - Data to pass to subscribers
   */
  fire(eventName, data) {
    if (!this.events.has(eventName)) {
      return; // No subscribers, safe to ignore
    }

    const subscribers = this.events.get(eventName);

    // Call all subscribers, catching errors to prevent one callback from breaking others
    subscribers.forEach(callback => {
      try {
        callback(data);
      } catch (error) {
        // Log error but continue with other callbacks
        if (typeof console !== 'undefined' && console.error) {
          console.error(`EventBus: Error in callback for event "${eventName}":`, error);
        }
      }
    });
  }

  /**
   * Unsubscribe all callbacks for a specific event
   * @param {string} eventName - Event identifier
   */
  unsubscribeAll(eventName) {
    this.events.delete(eventName);
  }

  /**
   * Clear all event subscriptions
   */
  clear() {
    this.events.clear();
  }

  /**
   * Get the number of subscribers for an event
   * @param {string} eventName - Event identifier
   * @returns {number} Number of subscribers
   */
  getSubscriberCount(eventName) {
    if (!this.events.has(eventName)) {
      return 0;
    }
    return this.events.get(eventName).length;
  }

  /**
   * Get all registered event names
   * @returns {string[]} Array of event names
   */
  getEventNames() {
    return Array.from(this.events.keys());
  }

  /**
   * Check if an event has any subscribers
   * @param {string} eventName - Event identifier
   * @returns {boolean} True if event has subscribers
   */
  hasSubscribers(eventName) {
    return this.events.has(eventName) && this.events.get(eventName).length > 0;
  }
}

module.exports = EventBus;
