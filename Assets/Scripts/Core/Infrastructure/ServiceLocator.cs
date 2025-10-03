using System;
using System.Collections.Generic;

namespace HiveAsteroids
{
    /// <summary>
    /// ServiceLocator - Dependency Injection Pattern
    /// Week 1 Day 1 - TDD Implementation (C# Port from JavaScript)
    ///
    /// Simple service registry for managing dependencies
    /// Provides centralized access to services throughout the application
    /// </summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

        /// <summary>
        /// Register a service of type T
        /// </summary>
        /// <typeparam name="T">Service type (usually an interface)</typeparam>
        /// <param name="service">Service instance</param>
        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service), "Service cannot be null");
            }

            var type = typeof(T);
            services[type] = service;
        }

        /// <summary>
        /// Retrieve a registered service by type
        /// </summary>
        /// <typeparam name="T">Service type to retrieve</typeparam>
        /// <returns>Service instance or null if not found</returns>
        public static T Get<T>() where T : class
        {
            var type = typeof(T);
            if (services.TryGetValue(type, out var service))
            {
                return service as T;
            }

            return null;
        }

        /// <summary>
        /// Unregister a service by type
        /// </summary>
        /// <typeparam name="T">Service type to unregister</typeparam>
        public static void Unregister<T>() where T : class
        {
            var type = typeof(T);
            services.Remove(type);
        }

        /// <summary>
        /// Clear all registered services
        /// </summary>
        public static void Clear()
        {
            services.Clear();
        }

        /// <summary>
        /// Check if a service is registered
        /// </summary>
        /// <typeparam name="T">Service type to check</typeparam>
        /// <returns>True if service exists</returns>
        public static bool Has<T>() where T : class
        {
            return services.ContainsKey(typeof(T));
        }

        /// <summary>
        /// Get count of registered services
        /// </summary>
        public static int Count => services.Count;
    }
}
