using System;
using NUnit.Framework;
using Unity.PerformanceTesting;

namespace HiveAsteroids.Testing
{
    /// <summary>
    /// Custom test attributes for Unity mobile testing
    /// </summary>

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class MobileOnlyAttribute : CategoryAttribute
    {
        public MobileOnlyAttribute() : base("MobileOnly") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class AndroidOnlyAttribute : CategoryAttribute
    {
        public AndroidOnlyAttribute() : base("AndroidOnly") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class IOSOnlyAttribute : CategoryAttribute
    {
        public IOSOnlyAttribute() : base("IOSOnly") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class PerformanceCriticalAttribute : CategoryAttribute
    {
        public PerformanceCriticalAttribute() : base("PerformanceCritical") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class MemoryIntensiveAttribute : CategoryAttribute
    {
        public MemoryIntensiveAttribute() : base("MemoryIntensive") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class TouchInputAttribute : CategoryAttribute
    {
        public TouchInputAttribute() : base("TouchInput") { }
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class NetworkRequiredAttribute : CategoryAttribute
    {
        public NetworkRequiredAttribute() : base("NetworkRequired") { }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ExpectedFrameRateAttribute : Attribute
    {
        public int MinFPS { get; }
        public ExpectedFrameRateAttribute(int minFPS) => MinFPS = minFPS;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class MaxMemoryUsageAttribute : Attribute
    {
        public int MaxMB { get; }
        public MaxMemoryUsageAttribute(int maxMB) => MaxMB = maxMB;
    }
}