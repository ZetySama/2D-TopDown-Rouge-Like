using System;
using System.Collections.Generic;

namespace EmberWick.Roguelite.Core
{
    /// <summary>
    /// Minimal service locator. Bootstrapper registers implementations by interface; gameplay asks via Get/TryGet.
    /// Tests register fakes and call Reset in TearDown.
    /// </summary>
    public static class Services
    {
        private static readonly Dictionary<Type, object> Map = new Dictionary<Type, object>();

        public static void Register<T>(T implementation) where T : class
        {
            Map[typeof(T)] = implementation ?? throw new ArgumentNullException(nameof(implementation));
        }

        public static void Unregister<T>(T implementation) where T : class
        {
            if (Map.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, implementation))
                Map.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            if (Map.TryGetValue(typeof(T), out var service)) return (T)service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered. Is the Bootstrapper in the scene?");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Map.TryGetValue(typeof(T), out var s)) { service = (T)s; return true; }
            service = null;
            return false;
        }

        public static bool Has<T>() where T : class => Map.ContainsKey(typeof(T));

        public static void Reset() => Map.Clear();
    }
}
