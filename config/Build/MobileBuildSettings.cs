using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

namespace HiveAsteroids.Build
{
    /// <summary>
    /// Mobile-specific build configuration and optimization settings
    /// Handles iOS and Android platform optimizations
    /// </summary>
    public class MobileBuildSettings : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        // Build configuration constants
        private const string IOS_BUNDLE_ID = "com.hive.asteroids.mobile";
        private const string ANDROID_PACKAGE_NAME = "com.hive.asteroids";
        private const int TARGET_SDK_VERSION = 33;
        private const int MIN_SDK_VERSION = 24;

        public void OnPreprocessBuild(BuildReport report)
        {
            ConfigureMobilePlatform(report.summary.platform);
            OptimizePlayerSettings();
            ConfigureGraphicsSettings();
        }

        private void ConfigureMobilePlatform(BuildTarget platform)
        {
            switch (platform)
            {
                case BuildTarget.iOS:
                    ConfigureiOS();
                    break;
                case BuildTarget.Android:
                    ConfigureAndroid();
                    break;
            }
        }

        private void ConfigureiOS()
        {
            PlayerSettings.iOS.applicationDisplayName = "Hive Asteroids";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, IOS_BUNDLE_ID);
            PlayerSettings.iOS.targetOSVersionString = "12.0";
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            
            // Performance optimizations
            PlayerSettings.iOS.scriptCallOptimization = ScriptCallOptimizationLevel.FastAndSafe;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.managedStrippingLevel = ManagedStrippingLevel.Medium;
            
            // Metal settings
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.iOS.allowHTTPDownload = false;
        }

        private void ConfigureAndroid()
        {
            PlayerSettings.Android.applicationDisplayName = "Hive Asteroids";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, ANDROID_PACKAGE_NAME);
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            
            // Performance optimizations
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.scriptingBackend = ScriptingImplementation.IL2CPP;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.managedStrippingLevel = ManagedStrippingLevel.Medium;
            
            // Vulkan/OpenGLES settings
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { 
                GraphicsDeviceType.Vulkan, 
                GraphicsDeviceType.OpenGLES3 
            });
            
            // Build settings
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        }

        private void OptimizePlayerSettings()
        {
            // General optimizations
            PlayerSettings.bakeCollisionMeshes = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.videoMemoryForVertexBuffers = 32;
            
            // Battery optimization
            PlayerSettings.runInBackground = false;
            PlayerSettings.displayResolutionDialog = ResolutionDialogSetting.Disabled;
            
            // Quality settings
            QualitySettings.vSyncCount = 0; // Disable VSync for mobile
            Application.targetFrameRate = 60;
        }

        private void ConfigureGraphicsSettings()
        {
            // Configure render pipeline
            var graphicsSettings = GraphicsSettings.renderPipelineAsset;
            if (graphicsSettings != null)
            {
                Debug.Log("URP configured for mobile optimization");
            }
            
            // Shader stripping
            GraphicsSettings.lightsUseLinearIntensity = true;
            GraphicsSettings.lightsUseColorTemperature = false;
        }

        [MenuItem("Build/Configure Mobile Settings")]
        public static void ConfigureMobileSettingsMenu()
        {
            var buildSettings = new MobileBuildSettings();
            buildSettings.OptimizePlayerSettings();
            buildSettings.ConfigureGraphicsSettings();
            Debug.Log("Mobile settings configured successfully!");
        }
    }
}