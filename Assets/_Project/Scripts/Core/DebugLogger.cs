using UnityEngine;

namespace NextSpeed.Core
{
    /// <summary>
    /// Centralized logging helper that suppresses verbose logs in release builds.
    /// </summary>
    public static class DebugLogger
    {
        private const string Prefix = "[NEXT SPEED]";

        public static void Log(string category, string message, Object context = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"{Prefix}[{category}] {message}", context);
#endif
        }

        public static void LogVerbose(string category, string message, Object context = null)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"{Prefix}[{category}][Verbose] {message}", context);
#endif
        }

        public static void LogWarning(string category, string message, Object context = null)
        {
            Debug.LogWarning($"{Prefix}[{category}] {message}", context);
        }

        public static void LogError(string category, string message, Object context = null)
        {
            Debug.LogError($"{Prefix}[{category}] {message}", context);
        }
    }
}
