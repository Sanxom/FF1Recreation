using System;
using System.Collections.Generic;
using UnityEngine;

namespace FF1.Core
{
    /// <summary>
    /// Service Locator pattern for dependency injection
    /// Provides global access to core game systems while maintaining testability
    /// </summary>
    public class ServiceLocator : MonoBehaviour
    {
        private static ServiceLocator _instance;
        private readonly Dictionary<Type, object> _services = new();

        public static ServiceLocator Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new("[ServiceLocator]");
                    _instance = go.AddComponent<ServiceLocator>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Register a service with the locator
        /// </summary>
        public void Register<T>(T service) where T : class
        {
            Type type = typeof(T);

            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"Service of type {type.Name} is already registered. Replacing...");
                _services[type] = service;
            }
            else
            {
                _services.Add(type, service);
                Debug.Log($"Service registered: {type.Name}");
            }
        }

        /// <summary>
        /// Retrieve a registered service
        /// </summary>
        public T Get<T>() where T : class
        {
            Type type = typeof(T);

            if (_services.TryGetValue(type, out object service))
            {
                return service as T;
            }

            Debug.LogError($"Service of type {type.Name} not found!");
            return null;
        }

        /// <summary>
        /// Check if a service is registered
        /// </summary>
        public bool Has<T>() where T : class
        {
            return _services.ContainsKey(typeof(T));
        }

        /// <summary>
        /// Unregister a service
        /// </summary>
        public void Unregister<T>() where T : class
        {
            Type type = typeof(T);

            if (_services.ContainsKey(type))
            {
                _services.Remove(type);
                Debug.Log($"Service unregistered: {type.Name}");
            }
            else
            {
                Debug.LogWarning($"Attempted to unregister service {type.Name} that wasn't registered.");
            }
        }

        /// <summary>
        /// Clear all registered services
        /// </summary>
        public void Clear()
        {
            _services.Clear();
            Debug.Log("All services cleared from ServiceLocator");
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                Clear();
            }
        }
    }
}