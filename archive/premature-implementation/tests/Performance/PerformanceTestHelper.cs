using UnityEngine;
using Unity.PerformanceTesting;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroids.Testing
{
    /// <summary>
    /// Helper class for performance testing and monitoring
    /// </summary>
    public class PerformanceTestHelper
    {
        private List<float> frameTimeHistory;
        private List<float> memoryHistory;
        private float lastFrameTime;
        private int sampleCount;

        public PerformanceTestHelper()
        {
            frameTimeHistory = new List<float>();
            memoryHistory = new List<float>();
            lastFrameTime = Time.realtimeSinceStartup;
            sampleCount = 0;
        }

        public void StartSampling()
        {
            frameTimeHistory.Clear();
            memoryHistory.Clear();
            lastFrameTime = Time.realtimeSinceStartup;
            sampleCount = 0;
        }

        public void Sample()
        {
            // Frame time sampling
            var currentTime = Time.realtimeSinceStartup;
            var deltaTime = currentTime - lastFrameTime;
            frameTimeHistory.Add(deltaTime * 1000f); // Convert to milliseconds
            lastFrameTime = currentTime;

            // Memory sampling
            var memoryUsage = GetMemoryUsageMB();
            memoryHistory.Add(memoryUsage);

            sampleCount++;
        }

        public float GetMemoryUsageMB()
        {
            return UnityEngine.Profiling.Profiler.GetTotalAllocatedMemory(false) / (1024f * 1024f);
        }

        public float GetAverageFrameTime()
        {
            return frameTimeHistory.Count > 0 ? frameTimeHistory.Average() : 0f;
        }

        public float GetAverageFrameRate()
        {
            var avgFrameTime = GetAverageFrameTime();
            return avgFrameTime > 0 ? 1000f / avgFrameTime : 0f;
        }

        public float GetMaxFrameTime()
        {
            return frameTimeHistory.Count > 0 ? frameTimeHistory.Max() : 0f;
        }

        public float GetMinFrameTime()
        {
            return frameTimeHistory.Count > 0 ? frameTimeHistory.Min() : 0f;
        }

        public float GetAverageMemoryUsage()
        {
            return memoryHistory.Count > 0 ? memoryHistory.Average() : 0f;
        }

        public float GetPeakMemoryUsage()
        {
            return memoryHistory.Count > 0 ? memoryHistory.Max() : 0f;
        }

        public PerformanceReport GenerateReport()
        {
            return new PerformanceReport
            {
                SampleCount = sampleCount,
                AverageFrameTime = GetAverageFrameTime(),
                AverageFrameRate = GetAverageFrameRate(),
                MaxFrameTime = GetMaxFrameTime(),
                MinFrameTime = GetMinFrameTime(),
                AverageMemoryUsage = GetAverageMemoryUsage(),
                PeakMemoryUsage = GetPeakMemoryUsage(),
                FrameTimeVariance = CalculateVariance(frameTimeHistory),
                MemoryVariance = CalculateVariance(memoryHistory)
            };
        }

        private float CalculateVariance(List<float> values)
        {
            if (values.Count < 2) return 0f;

            var mean = values.Average();
            var variance = values.Select(v => Mathf.Pow(v - mean, 2)).Average();
            return variance;
        }

        public void Reset()
        {
            frameTimeHistory.Clear();
            memoryHistory.Clear();
            sampleCount = 0;
        }

        public bool IsPerformanceAcceptable(float maxFrameTime, float maxMemoryMB)
        {
            var avgFrameTime = GetAverageFrameTime();
            var peakMemory = GetPeakMemoryUsage();

            return avgFrameTime <= maxFrameTime && peakMemory <= maxMemoryMB;
        }
    }

    [System.Serializable]
    public class PerformanceReport
    {
        public int SampleCount;
        public float AverageFrameTime;
        public float AverageFrameRate;
        public float MaxFrameTime;
        public float MinFrameTime;
        public float AverageMemoryUsage;
        public float PeakMemoryUsage;
        public float FrameTimeVariance;
        public float MemoryVariance;

        public override string ToString()
        {
            return $@"Performance Report:
Sample Count: {SampleCount}
Average Frame Time: {AverageFrameTime:F2} ms
Average Frame Rate: {AverageFrameRate:F1} FPS
Max Frame Time: {MaxFrameTime:F2} ms
Min Frame Time: {MinFrameTime:F2} ms
Average Memory: {AverageMemoryUsage:F2} MB
Peak Memory: {PeakMemoryUsage:F2} MB
Frame Time Variance: {FrameTimeVariance:F2}
Memory Variance: {MemoryVariance:F2}";
        }
    }

    /// <summary>
    /// Helper for frame rate testing
    /// </summary>
    public class FrameRateTestHelper
    {
        public float GetAverageFrameRate(int sampleFrames = 60)
        {
            var frameRates = new List<float>();
            var startTime = Time.realtimeSinceStartup;

            for (int i = 0; i < sampleFrames; i++)
            {
                frameRates.Add(1f / Time.deltaTime);
            }

            return frameRates.Average();
        }

        public bool IsFrameRateStable(float targetFPS, float tolerance = 5f, int sampleFrames = 60)
        {
            var averageFPS = GetAverageFrameRate(sampleFrames);
            return Mathf.Abs(averageFPS - targetFPS) <= tolerance;
        }
    }
}