using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;
using System.Collections.Generic;

namespace HiveAsteroids.Build
{
    /// <summary>
    /// Automated build system for mobile platforms
    /// Handles iOS and Android builds with optimization and signing
    /// </summary>
    public static class BuildAutomation
    {
        private static readonly string BuildPath = "Builds";
        private static readonly string ConfigPath = "config/Build/MobileBuildSettings.json";

        [MenuItem("HiveAsteroids/Build/iOS Development")]
        public static void BuildiOSDevelopment()
        {
            BuildForPlatform(BuildTarget.iOS, false);
        }

        [MenuItem("HiveAsteroids/Build/iOS Release")]
        public static void BuildiOSRelease()
        {
            BuildForPlatform(BuildTarget.iOS, true);
        }

        [MenuItem("HiveAsteroids/Build/Android Development")]
        public static void BuildAndroidDevelopment()
        {
            BuildForPlatform(BuildTarget.Android, false);
        }

        [MenuItem("HiveAsteroids/Build/Android Release")]
        public static void BuildAndroidRelease()
        {
            BuildForPlatform(BuildTarget.Android, true);
        }

        [MenuItem("HiveAsteroids/Build/All Platforms")]
        public static void BuildAllPlatforms()
        {
            BuildForPlatform(BuildTarget.iOS, true);
            BuildForPlatform(BuildTarget.Android, true);
        }

        public static void BuildForPlatform(BuildTarget target, bool isRelease)
        {
            Debug.Log($"Starting {target} build ({(isRelease ? "Release" : "Development")})...");

            try
            {
                // Load build configuration
                var config = LoadBuildConfig();

                // Setup build options
                var buildOptions = SetupBuildOptions(target, isRelease, config);

                // Configure platform-specific settings
                ConfigurePlatformSettings(target, isRelease, config);

                // Execute build
                var report = BuildPipeline.BuildPlayer(buildOptions);

                // Handle build result
                HandleBuildResult(report, target, isRelease);

                Debug.Log($"{target} build completed successfully!");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Build failed for {target}: {e.Message}");
                throw;
            }
        }

        private static BuildPlayerOptions SetupBuildOptions(BuildTarget target, bool isRelease, BuildConfig config)
        {
            var options = new BuildPlayerOptions();

            // Get scenes
            options.scenes = GetEnabledScenes();

            // Set target and group
            options.target = target;
            options.targetGroup = GetBuildTargetGroup(target);

            // Set build path
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string buildType = isRelease ? "Release" : "Development";
            string fileName = GetBuildFileName(target, config.projectName, timestamp);

            options.locationPathName = Path.Combine(BuildPath, target.ToString(), buildType, fileName);

            // Set build options
            options.options = GetBuildOptionFlags(isRelease);

            return options;
        }

        private static void ConfigurePlatformSettings(BuildTarget target, bool isRelease, BuildConfig config)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                    ConfigureiOSSettings(isRelease, config);
                    break;
                case BuildTarget.Android:
                    ConfigureAndroidSettings(isRelease, config);
                    break;
            }
        }

        private static void ConfigureiOSSettings(bool isRelease, BuildConfig config)
        {
            var iOSSettings = config.platforms.iOS;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, config.bundleIdentifier);
            PlayerSettings.bundleVersion = config.version;
            PlayerSettings.iOS.buildNumber = config.buildNumber.ToString();

            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.targetOSVersionString = iOSSettings.minimumVersion;

            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 2); // ARM64
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);

            if (isRelease)
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Release);
                PlayerSettings.stripEngineCode = iOSSettings.stripEngineCode;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS,
                    GetStrippingLevel(iOSSettings.managedCodeStripping));
            }
            else
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.iOS, Il2CppCompilerConfiguration.Debug);
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.iOS, ManagedStrippingLevel.Disabled);
            }
        }

        private static void ConfigureAndroidSettings(bool isRelease, BuildConfig config)
        {
            var androidSettings = config.platforms.Android;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, config.bundleIdentifier);
            PlayerSettings.bundleVersion = config.version;
            PlayerSettings.Android.bundleVersionCode = config.buildNumber;

            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)androidSettings.minimumAPILevel;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)androidSettings.targetAPILevel;

            // Set architecture
            PlayerSettings.Android.targetArchitectures = GetAndroidArchitectures(androidSettings.targetArchitectures);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);

            // Build app bundle for release
            EditorUserBuildSettings.buildAppBundle = isRelease && androidSettings.buildAppBundle;

            if (isRelease)
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Release);
                PlayerSettings.stripEngineCode = true;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.High);
            }
            else
            {
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Debug);
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
            }
        }

        private static BuildConfig LoadBuildConfig()
        {
            string configPath = Path.Combine(Application.dataPath, "..", ConfigPath);
            if (File.Exists(configPath))
            {
                string json = File.ReadAllText(configPath);
                return JsonUtility.FromJson<BuildConfig>(json);
            }

            Debug.LogWarning("Build config not found, using defaults");
            return new BuildConfig(); // Return default config
        }

        private static string[] GetEnabledScenes()
        {
            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                    scenes.Add(scene.path);
            }
            return scenes.ToArray();
        }

        private static BuildTargetGroup GetBuildTargetGroup(BuildTarget target)
        {
            return target switch
            {
                BuildTarget.iOS => BuildTargetGroup.iOS,
                BuildTarget.Android => BuildTargetGroup.Android,
                _ => BuildTargetGroup.Standalone
            };
        }

        private static string GetBuildFileName(BuildTarget target, string projectName, string timestamp)
        {
            return target switch
            {
                BuildTarget.iOS => projectName,
                BuildTarget.Android => $"{projectName}_{timestamp}.apk",
                _ => $"{projectName}_{timestamp}"
            };
        }

        private static BuildOptions GetBuildOptionFlags(bool isRelease)
        {
            if (isRelease)
            {
                return BuildOptions.None;
            }
            else
            {
                return BuildOptions.Development | BuildOptions.ConnectWithProfiler;
            }
        }

        private static ManagedStrippingLevel GetStrippingLevel(string level)
        {
            return level switch
            {
                "Disabled" => ManagedStrippingLevel.Disabled,
                "Minimal" => ManagedStrippingLevel.Minimal,
                "Low" => ManagedStrippingLevel.Low,
                "Medium" => ManagedStrippingLevel.Medium,
                "High" => ManagedStrippingLevel.High,
                _ => ManagedStrippingLevel.Medium
            };
        }

        private static AndroidArchitecture GetAndroidArchitectures(string[] architectures)
        {
            AndroidArchitecture result = AndroidArchitecture.None;

            foreach (string arch in architectures)
            {
                switch (arch)
                {
                    case "ARMv7":
                        result |= AndroidArchitecture.ARMv7;
                        break;
                    case "ARM64":
                        result |= AndroidArchitecture.ARM64;
                        break;
                    case "X86":
                        result |= AndroidArchitecture.X86;
                        break;
                    case "X86_64":
                        result |= AndroidArchitecture.X86_64;
                        break;
                }
            }

            return result;
        }

        private static void HandleBuildResult(BuildReport report, BuildTarget target, bool isRelease)
        {
            switch (report.summary.result)
            {
                case BuildResult.Succeeded:
                    Debug.Log($"Build succeeded for {target}!");
                    Debug.Log($"Build size: {EditorUtility.FormatBytes(report.summary.totalSize)}");
                    Debug.Log($"Build time: {report.summary.totalTime.TotalSeconds:F1} seconds");
                    break;

                case BuildResult.Failed:
                    Debug.LogError($"Build failed for {target}!");
                    foreach (var step in report.steps)
                    {
                        foreach (var message in step.messages)
                        {
                            if (message.type == LogType.Error)
                                Debug.LogError(message.content);
                        }
                    }
                    break;

                case BuildResult.Cancelled:
                    Debug.LogWarning($"Build cancelled for {target}");
                    break;
            }
        }
    }

    [System.Serializable]
    public class BuildConfig
    {
        public string projectName = "HiveAsteroidsRoyale3D";
        public string bundleIdentifier = "com.hive.asteroidsroyale3d";
        public string version = "1.0.0";
        public int buildNumber = 1;
        public PlatformSettings platforms = new PlatformSettings();
    }

    [System.Serializable]
    public class PlatformSettings
    {
        public iOSSettings iOS = new iOSSettings();
        public AndroidSettings Android = new AndroidSettings();
    }

    [System.Serializable]
    public class iOSSettings
    {
        public string minimumVersion = "12.0";
        public string[] architectures = { "ARM64" };
        public bool stripEngineCode = true;
        public string managedCodeStripping = "High";
    }

    [System.Serializable]
    public class AndroidSettings
    {
        public string[] targetArchitectures = { "ARM64", "ARMv7" };
        public int minimumAPILevel = 21;
        public int targetAPILevel = 33;
        public bool buildAppBundle = true;
    }
}