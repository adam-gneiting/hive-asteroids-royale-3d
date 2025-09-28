using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System;

namespace HiveAsteroids.Build
{
    /// <summary>
    /// Automated build system for mobile platforms with optimization and deployment
    /// Handles iOS and Android builds with platform-specific configurations
    /// </summary>
    public class MobileBuildAutomation
    {
        [MenuItem("Build/Mobile/Build All Platforms")]
        public static void BuildAllPlatforms()
        {
            BuildMobile(BuildTarget.iOS);
            BuildMobile(BuildTarget.Android);
        }
        
        [MenuItem("Build/Mobile/Build iOS")]
        public static void BuildiOS()
        {
            BuildMobile(BuildTarget.iOS);
        }
        
        [MenuItem("Build/Mobile/Build Android")]
        public static void BuildAndroid()
        {
            BuildMobile(BuildTarget.Android);
        }
        
        [MenuItem("Build/Mobile/Build Android AAB")]
        public static void BuildAndroidAAB()
        {
            EditorUserBuildSettings.buildAppBundle = true;
            BuildMobile(BuildTarget.Android);
        }
        
        public static void BuildMobile(BuildTarget target)
        {
            Debug.Log($"Starting {target} build process...");
            
            try
            {
                // Pre-build setup
                PreBuildSetup(target);
                
                // Configure build settings
                var buildOptions = ConfigureBuildOptions(target);
                
                // Execute build
                var report = BuildPipeline.BuildPlayer(buildOptions);
                
                // Post-build processing
                PostBuildProcessing(target, report);
                
                // Report results
                ReportBuildResults(target, report);
            }
            catch (Exception e)
            {
                Debug.LogError($"Build failed for {target}: {e.Message}");
                throw;
            }
        }
        
        private static void PreBuildSetup(BuildTarget target)
        {
            Debug.Log($"Configuring pre-build setup for {target}...");
            
            // Clean previous builds
            CleanBuildDirectory(target);
            
            // Apply mobile optimizations
            ApplyMobileOptimizations(target);
            
            // Validate project settings
            ValidateProjectSettings(target);
            
            // Update version and build numbers
            UpdateVersionAndBuildNumbers(target);
            
            // Process assets
            ProcessAssetsForMobile(target);
        }
        
        private static BuildPlayerOptions ConfigureBuildOptions(BuildTarget target)
        {
            var options = new BuildPlayerOptions
            {
                scenes = GetScenesInBuild(),
                target = target,
                targetGroup = GetBuildTargetGroup(target),
                options = BuildOptions.None
            };
            
            // Set platform-specific options
            switch (target)
            {
                case BuildTarget.iOS:
                    options.locationPathName = GetBuildPath(target, "HiveAsteroids");
                    options.options |= BuildOptions.SymlinkSources;
                    break;
                    
                case BuildTarget.Android:
                    string extension = EditorUserBuildSettings.buildAppBundle ? ".aab" : ".apk";
                    options.locationPathName = GetBuildPath(target, $"HiveAsteroids{extension}");
                    options.options |= BuildOptions.CompressWithLz4HC;
                    break;
            }
            
            // Development build settings
            if (EditorUserBuildSettings.development)
            {
                options.options |= BuildOptions.Development;
                options.options |= BuildOptions.ConnectWithProfiler;
            }
            
            // Release build optimizations
            if (!EditorUserBuildSettings.development)
            {
                options.options |= BuildOptions.CompressWithLz4HC;
            }
            
            return options;
        }
        
        private static void ApplyMobileOptimizations(BuildTarget target)
        {
            Debug.Log("Applying mobile optimizations...");
            
            // Graphics optimizations
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.graphicsJobs = true;
            
            // Rendering optimizations
            PlayerSettings.bakeCollisionMeshes = true;
            PlayerSettings.stripUnusedMeshComponents = true;
            
            // Platform-specific optimizations
            switch (target)
            {
                case BuildTarget.iOS:
                    ApplyiOSOptimizations();
                    break;
                case BuildTarget.Android:
                    ApplyAndroidOptimizations();
                    break;
            }
        }
        
        private static void ApplyiOSOptimizations()
        {
            PlayerSettings.iOS.scriptCallOptimization = ScriptCallOptimizationLevel.FastAndSafe;
            PlayerSettings.SetArchitecture(BuildTargetGroup.iOS, 2); // ARM64
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetOSVersionString = "12.0";
            
            // Metal optimizations
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        }
        
        private static void ApplyAndroidOptimizations()
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.scriptingBackend = ScriptingImplementation.IL2CPP;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel33;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            
            // Vulkan/OpenGLES optimizations
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { 
                GraphicsDeviceType.Vulkan, 
                GraphicsDeviceType.OpenGLES3 
            });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            
            // Gradle optimizations
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
        }
        
        private static void ValidateProjectSettings(BuildTarget target)
        {
            Debug.Log("Validating project settings...");
            
            // Check required settings
            if (string.IsNullOrEmpty(PlayerSettings.productName))
            {
                throw new BuildFailedException("Product name is not set!");
            }
            
            if (string.IsNullOrEmpty(PlayerSettings.companyName))
            {
                throw new BuildFailedException("Company name is not set!");
            }
            
            // Platform-specific validation
            switch (target)
            {
                case BuildTarget.iOS:
                    ValidateiOSSettings();
                    break;
                case BuildTarget.Android:
                    ValidateAndroidSettings();
                    break;
            }
        }
        
        private static void ValidateiOSSettings()
        {
            if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.iOS)))
            {
                throw new BuildFailedException("iOS bundle identifier is not set!");
            }
            
            if (string.IsNullOrEmpty(PlayerSettings.iOS.targetOSVersionString))
            {
                throw new BuildFailedException("iOS target OS version is not set!");
            }
        }
        
        private static void ValidateAndroidSettings()
        {
            if (string.IsNullOrEmpty(PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)))
            {
                throw new BuildFailedException("Android package name is not set!");
            }
            
            if (PlayerSettings.Android.targetSdkVersion == AndroidSdkVersions.AndroidApiLevelAuto)
            {
                throw new BuildFailedException("Android target SDK version must be set explicitly!");
            }
        }
        
        private static void UpdateVersionAndBuildNumbers(BuildTarget target)
        {
            Debug.Log("Updating version and build numbers...");
            
            // Auto-increment build number
            switch (target)
            {
                case BuildTarget.iOS:
                    int iOSBuildNumber = PlayerSettings.iOS.buildNumber;
                    if (int.TryParse(iOSBuildNumber.ToString(), out int iosNum))
                    {
                        PlayerSettings.iOS.buildNumber = (iosNum + 1).ToString();
                    }
                    break;
                    
                case BuildTarget.Android:
                    PlayerSettings.Android.bundleVersionCode++;
                    break;
            }
            
            Debug.Log($"Updated build number for {target}: {GetCurrentBuildNumber(target)}");
        }
        
        private static void ProcessAssetsForMobile(BuildTarget target)
        {
            Debug.Log("Processing assets for mobile optimization...");
            
            // Apply texture compression
            ProcessTextures(target);
            
            // Optimize audio
            ProcessAudio(target);
            
            // Process models
            ProcessModels(target);
        }
        
        private static void ProcessTextures(BuildTarget target)
        {
            var textureGUIDs = AssetDatabase.FindAssets("t:Texture2D");
            
            foreach (string guid in textureGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                
                if (importer != null && ShouldProcessTexture(path))
                {
                    ApplyMobileTextureSettings(importer, target);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }
        
        private static void ProcessAudio(BuildTarget target)
        {
            var audioGUIDs = AssetDatabase.FindAssets("t:AudioClip");
            
            foreach (string guid in audioGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                
                if (importer != null)
                {
                    ApplyMobileAudioSettings(importer, target);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }
        
        private static void ProcessModels(BuildTarget target)
        {
            var modelGUIDs = AssetDatabase.FindAssets("t:Model");
            
            foreach (string guid in modelGUIDs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                
                if (importer != null)
                {
                    ApplyMobileModelSettings(importer, target);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }
        
        private static bool ShouldProcessTexture(string path)
        {
            // Skip textures that are already optimized or in certain folders
            return !path.Contains("Editor") && !path.Contains("Gizmos");
        }
        
        private static void ApplyMobileTextureSettings(TextureImporter importer, BuildTarget target)
        {
            // Apply mobile texture compression settings
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = 50;
            
            // Platform-specific settings
            var platformSettings = importer.GetPlatformTextureSettings(target.ToString());
            platformSettings.overridden = true;
            platformSettings.maxTextureSize = 1024;
            
            switch (target)
            {
                case BuildTarget.iOS:
                    platformSettings.format = TextureImporterFormat.ASTC_4x4;
                    break;
                case BuildTarget.Android:
                    platformSettings.format = TextureImporterFormat.ETC2_RGB4;
                    break;
            }
            
            importer.SetPlatformTextureSettings(platformSettings);
        }
        
        private static void ApplyMobileAudioSettings(AudioImporter importer, BuildTarget target)
        {
            var settings = importer.GetOverrideSampleSettings(target.ToString());
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.5f;
            
            importer.SetOverrideSampleSettings(target.ToString(), settings);
        }
        
        private static void ApplyMobileModelSettings(ModelImporter importer, BuildTarget target)
        {
            importer.meshCompression = ModelImporterMeshCompression.High;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = true;
        }
        
        private static void PostBuildProcessing(BuildTarget target, BuildReport report)
        {
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"Post-build processing for {target}...");
                
                switch (target)
                {
                    case BuildTarget.iOS:
                        PostProcessiOS(report);
                        break;
                    case BuildTarget.Android:
                        PostProcessAndroid(report);
                        break;
                }
            }
        }
        
        private static void PostProcessiOS(BuildReport report)
        {
            // iOS-specific post-processing
            Debug.Log("iOS post-processing completed");
        }
        
        private static void PostProcessAndroid(BuildReport report)
        {
            // Android-specific post-processing
            Debug.Log("Android post-processing completed");
        }
        
        private static void ReportBuildResults(BuildTarget target, BuildReport report)
        {
            var summary = report.summary;
            
            Debug.Log($"Build Report for {target}:");
            Debug.Log($"Result: {summary.result}");
            Debug.Log($"Build Size: {FormatBytes(summary.totalSize)}");
            Debug.Log($"Build Time: {summary.totalTime.TotalMinutes:F1} minutes");
            Debug.Log($"Platform: {summary.platform}");
            Debug.Log($"Output Path: {summary.outputPath}");
            
            if (summary.result == BuildResult.Failed)
            {
                Debug.LogError($"Build failed with {summary.totalErrors} errors and {summary.totalWarnings} warnings");
                
                // Log detailed errors
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error)
                        {
                            Debug.LogError($"Build Error: {message.content}");
                        }
                    }
                }
            }
            else
            {
                Debug.Log($"Build completed successfully with {summary.totalWarnings} warnings");
            }
        }
        
        // Helper methods
        private static string[] GetScenesInBuild()
        {
            List<string> scenes = new List<string>();
            
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    scenes.Add(scene.path);
                }
            }
            
            return scenes.ToArray();
        }
        
        private static BuildTargetGroup GetBuildTargetGroup(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                    return BuildTargetGroup.iOS;
                case BuildTarget.Android:
                    return BuildTargetGroup.Android;
                default:
                    return BuildTargetGroup.Standalone;
            }
        }
        
        private static string GetBuildPath(BuildTarget target, string fileName)
        {
            string buildDir = Path.Combine(Application.dataPath, "..", "Builds", target.ToString());
            Directory.CreateDirectory(buildDir);
            return Path.Combine(buildDir, fileName);
        }
        
        private static void CleanBuildDirectory(BuildTarget target)
        {
            string buildDir = Path.Combine(Application.dataPath, "..", "Builds", target.ToString());
            
            if (Directory.Exists(buildDir))
            {
                Directory.Delete(buildDir, true);
            }
            
            Directory.CreateDirectory(buildDir);
        }
        
        private static string GetCurrentBuildNumber(BuildTarget target)
        {
            switch (target)
            {
                case BuildTarget.iOS:
                    return PlayerSettings.iOS.buildNumber.ToString();
                case BuildTarget.Android:
                    return PlayerSettings.Android.bundleVersionCode.ToString();
                default:
                    return "Unknown";
            }
        }
        
        private static string FormatBytes(ulong bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB" };
            int suffixIndex = 0;
            double size = bytes;
            
            while (size >= 1024 && suffixIndex < suffixes.Length - 1)
            {
                size /= 1024;
                suffixIndex++;
            }
            
            return $"{size:F2} {suffixes[suffixIndex]}";
        }
    }
}