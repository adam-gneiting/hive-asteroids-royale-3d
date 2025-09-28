using UnityEngine;
using Unity.PerformanceTesting;

namespace HiveAsteroids.Testing
{
    /// <summary>
    /// Central configuration for test framework
    /// </summary>
    public static class TestConfiguration
    {
        // Performance testing thresholds
        public const float MAX_FRAME_TIME_MS = 16.67f; // 60 FPS
        public const int MAX_MEMORY_USAGE_MB = 100;
        public const float MAX_CPU_USAGE_PERCENT = 80f;

        // Mobile platform constraints
        public const int MOBILE_TARGET_FPS = 60;
        public const float MOBILE_BATTERY_DRAIN_THRESHOLD = 5f; // %/hour

        // Touch input testing
        public const float TOUCH_RESPONSE_THRESHOLD_MS = 100f;
        public const int MAX_SIMULTANEOUS_TOUCHES = 10;

        // Memory leak detection
        public const int MEMORY_LEAK_SAMPLES = 100;
        public const float MEMORY_LEAK_THRESHOLD_MB = 5f;

        // Coverage targets
        public const float TARGET_CODE_COVERAGE = 90f;
        public const float MIN_BRANCH_COVERAGE = 75f;

        // Test categories
        public const string UNIT_TESTS = "Unit";
        public const string PERFORMANCE_TESTS = "Performance";
        public const string INTEGRATION_TESTS = "Integration";
        public const string PLATFORM_TESTS = "Platform";
        public const string MEMORY_TESTS = "Memory";
        public const string INPUT_TESTS = "Input";

        // Platform detection
        public static bool IsAndroid => Application.platform == RuntimePlatform.Android;
        public static bool IsIOS => Application.platform == RuntimePlatform.IPhonePlayer;
        public static bool IsMobile => IsAndroid || IsIOS;
        public static bool IsEditor => Application.isEditor;

        // Test data paths
        public static string TestDataPath => Application.streamingAssetsPath + "/TestData";
        public static string ReportsPath => Application.persistentDataPath + "/TestReports";
    }
}