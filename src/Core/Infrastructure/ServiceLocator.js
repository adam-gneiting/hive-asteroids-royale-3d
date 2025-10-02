/**
 * ServiceLocator - Dependency Injection Pattern
 * Week 1 Day 1 - TDD Implementation
 *
 * Simple service registry for managing dependencies
 * Provides centralized access to services throughout the application
 */

class ServiceLocator {
  constructor() {
    this.services = new Map();
  }

  /**
   * Register a service with a given name
   * @param {string} name - Service identifier
   * @param {object} service - Service instance
   * @throws {Error} if name is empty or service is null/undefined
   */
  register(name, service) {
    if (!name || name.trim() === '') {
      throw new Error('Service name cannot be empty');
    }

    if (service === null || service === undefined) {
      throw new Error('Service cannot be null or undefined');
    }

    this.services.set(name, service);
  }

  /**
   * Retrieve a registered service by name
   * @param {string} name - Service identifier
   * @returns {object|null} Service instance or null if not found
   */
  get(name) {
    if (!name || name.trim() === '') {
      return null;
    }

    return this.services.get(name) || null;
  }

  /**
   * Unregister a service by name
   * @param {string} name - Service identifier
   */
  unregister(name) {
    if (name) {
      this.services.delete(name);
    }
  }

  /**
   * Clear all registered services
   */
  clear() {
    this.services.clear();
  }

  /**
   * Check if a service is registered
   * @param {string} name - Service identifier
   * @returns {boolean} True if service exists
   */
  has(name) {
    return this.services.has(name);
  }

  /**
   * Get all registered service names
   * @returns {string[]} Array of service names
   */
  getServiceNames() {
    return Array.from(this.services.keys());
  }
}

module.exports = ServiceLocator;
