using UnityEngine;
using System.Collections.Generic;

namespace HiveAsteroids.Testing.Mocks
{
    /// <summary>
    /// Mock device manager for testing mobile hardware interactions
    /// </summary>
    public class MockDeviceManager
    {
        private MockDeviceSpec currentDevice;
        private Dictionary<string, MockDeviceSpec> deviceProfiles;

        public MockDeviceManager()
        {
            InitializeDeviceProfiles();
            SetDevice("DefaultMobile");
        }

        private void InitializeDeviceProfiles()
        {
            deviceProfiles = new Dictionary<string, MockDeviceSpec>
            {
                ["DefaultMobile"] = new MockDeviceSpec
                {
                    Name = "Default Mobile",
                    Platform = RuntimePlatform.Android,
                    RAM = 4096,
                    CPUCores = 8,
                    GPUMemory = 512,
                    BatteryCapacity = 4000,
                    ScreenResolution = new Vector2Int(1080, 1920),
                    TouchSupport = true,
                    MaxTouchPoints = 10
                },
                ["iPhone12"] = new MockDeviceSpec
                {
                    Name = "iPhone 12",
                    Platform = RuntimePlatform.IPhonePlayer,
                    RAM = 4096,
                    CPUCores = 6,
                    GPUMemory = 4096,
                    BatteryCapacity = 2815,
                    ScreenResolution = new Vector2Int(1170, 2532),
                    TouchSupport = true,
                    MaxTouchPoints = 10
                },
                ["SamsungS21"] = new MockDeviceSpec
                {
                    Name = "Samsung Galaxy S21",
                    Platform = RuntimePlatform.Android,
                    RAM = 8192,
                    CPUCores = 8,
                    GPUMemory = 1024,
                    BatteryCapacity = 4000,
                    ScreenResolution = new Vector2Int(1080, 2400),
                    TouchSupport = true,
                    MaxTouchPoints = 10
                },
                ["LowEndDevice"] = new MockDeviceSpec
                {
                    Name = "Low-End Device",
                    Platform = RuntimePlatform.Android,
                    RAM = 2048,
                    CPUCores = 4,
                    GPUMemory = 256,
                    BatteryCapacity = 2500,
                    ScreenResolution = new Vector2Int(720, 1280),
                    TouchSupport = true,
                    MaxTouchPoints = 5
                }
            };
        }

        public void SetDevice(string deviceName)
        {
            if (deviceProfiles.TryGetValue(deviceName, out var device))
            {
                currentDevice = device;
                Debug.Log($"[MockDevice] Set to {device.Name}");
            }
            else
            {
                Debug.LogWarning($"[MockDevice] Device profile '{deviceName}' not found");
            }
        }

        public MockDeviceSpec GetCurrentDevice() => currentDevice;

        public float GetCPUUsage() => Random.Range(10f, 80f);
        public float GetMemoryUsage() => Random.Range(currentDevice.RAM * 0.3f, currentDevice.RAM * 0.8f);
        public float GetBatteryLevel() => Random.Range(20f, 100f);
        public float GetTemperature() => Random.Range(25f, 45f);

        public bool SimulateMemoryPressure() => GetMemoryUsage() > currentDevice.RAM * 0.8f;
        public bool SimulateThermalThrottling() => GetTemperature() > 40f;
        public bool SimulateLowBattery() => GetBatteryLevel() < 20f;

        public void Reset()
        {
            SetDevice("DefaultMobile");
        }
    }

    [System.Serializable]
    public class MockDeviceSpec
    {
        public string Name;
        public RuntimePlatform Platform;
        public int RAM; // MB
        public int CPUCores;
        public int GPUMemory; // MB
        public int BatteryCapacity; // mAh
        public Vector2Int ScreenResolution;
        public bool TouchSupport;
        public int MaxTouchPoints;
    }
}