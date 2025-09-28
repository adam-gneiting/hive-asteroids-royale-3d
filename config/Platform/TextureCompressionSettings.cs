using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace HiveAsteroids.Platform
{
    /// <summary>
    /// Mobile-optimized texture compression and asset pipeline configuration
    /// Supports ASTC, ETC2, and platform-specific optimizations
    /// </summary>
    public class TextureCompressionSettings : ScriptableObject
    {
        [Header("Compression Settings")]
        [SerializeField] private bool enableASTCCompression = true;
        [SerializeField] private bool enableETC2Fallback = true;
        [SerializeField] private bool generateMipmaps = true;
        
        [Header("Quality Levels")]
        [SerializeField] private TextureQualityProfile[] qualityProfiles;
        
        [Header("Platform Overrides")]
        [SerializeField] private PlatformTextureSettings[] platformSettings;
        
        [System.Serializable]
        public class TextureQualityProfile
        {
            public string profileName;
            public int maxTextureSize = 2048;
            public TextureImporterCompression compressionQuality = TextureImporterCompression.Compressed;
            public int compressionQualityValue = 50;
            public bool crunchCompression = true;
            public int crunchCompressionQuality = 50;
        }
        
        [System.Serializable]
        public class PlatformTextureSettings
        {
            public BuildTarget platform;
            public TextureImporterFormat textureFormat;
            public int maxTextureSize = 2048;
            public int compressionQuality = 50;
            public bool allowsAlphaSplitting = false;
        }
        
        private static readonly Dictionary<BuildTarget, TextureImporterFormat[]> PlatformFormats = 
            new Dictionary<BuildTarget, TextureImporterFormat[]>
            {
                { BuildTarget.iOS, new[] { 
                    TextureImporterFormat.ASTC_4x4, 
                    TextureImporterFormat.ASTC_6x6,
                    TextureImporterFormat.PVRTC_RGB4,
                    TextureImporterFormat.PVRTC_RGBA4 
                }},
                { BuildTarget.Android, new[] { 
                    TextureImporterFormat.ASTC_4x4,
                    TextureImporterFormat.ASTC_6x6,
                    TextureImporterFormat.ETC2_RGB4,
                    TextureImporterFormat.ETC2_RGBA8 
                }}
            };
        
        public static TextureImporterFormat GetOptimalFormat(BuildTarget platform, bool hasAlpha, TextureType textureType)
        {
            if (!PlatformFormats.ContainsKey(platform))
                return TextureImporterFormat.Automatic;
            
            var formats = PlatformFormats[platform];
            
            switch (platform)
            {
                case BuildTarget.iOS:
                    if (hasAlpha)
                        return SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) ? 
                               TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.PVRTC_RGBA4;
                    else
                        return SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) ? 
                               TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.PVRTC_RGB4;
                               
                case BuildTarget.Android:
                    if (hasAlpha)
                        return SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) ? 
                               TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ETC2_RGBA8;
                    else
                        return SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_4x4) ? 
                               TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ETC2_RGB4;
                               
                default:
                    return TextureImporterFormat.Automatic;
            }
        }
        
        public static int GetOptimalTextureSize(int originalSize, BuildTarget platform)
        {
            // Get device capability
            int deviceRAM = SystemInfo.systemMemorySize;
            
            // Base size limits by platform
            int maxSize = platform == BuildTarget.iOS ? 2048 : 1024;
            
            // Adjust based on device capability
            if (deviceRAM >= 8192) // 8GB+ RAM
                maxSize = 2048;
            else if (deviceRAM >= 4096) // 4GB+ RAM
                maxSize = 1024;
            else if (deviceRAM >= 3072) // 3GB+ RAM
                maxSize = 512;
            else // Low RAM devices
                maxSize = 256;
            
            // Ensure power of 2 and within limits
            int targetSize = Mathf.Min(originalSize, maxSize);
            return Mathf.ClosestPowerOfTwo(targetSize);
        }
        
        [MenuItem("Assets/Mobile/Apply Texture Compression")]
        public static void ApplyMobileTextureCompression()
        {
            var selectedTextures = Selection.GetFiltered<Texture2D>(SelectionMode.Assets);
            
            foreach (var texture in selectedTextures)
            {
                string assetPath = AssetDatabase.GetAssetPath(texture);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                
                if (importer != null)
                {
                    ApplyMobileSettings(importer, texture);
                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                }
            }
            
            Debug.Log($"Applied mobile texture compression to {selectedTextures.Length} textures");
        }
        
        private static void ApplyMobileSettings(TextureImporter importer, Texture2D texture)
        {
            // General settings
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = true;
            importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
            
            // Check if texture has alpha
            bool hasAlpha = importer.DoesSourceTextureHaveAlpha();
            
            // Configure iOS settings
            var iOSSettings = importer.GetPlatformTextureSettings("iPhone");
            iOSSettings.overridden = true;
            iOSSettings.maxTextureSize = GetOptimalTextureSize(texture.width, BuildTarget.iOS);
            iOSSettings.format = GetOptimalFormat(BuildTarget.iOS, hasAlpha, TextureType.Default);
            iOSSettings.compressionQuality = 50;
            importer.SetPlatformTextureSettings(iOSSettings);
            
            // Configure Android settings
            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.maxTextureSize = GetOptimalTextureSize(texture.width, BuildTarget.Android);
            androidSettings.format = GetOptimalFormat(BuildTarget.Android, hasAlpha, TextureType.Default);
            androidSettings.compressionQuality = 50;
            importer.SetPlatformTextureSettings(androidSettings);
        }
        
        public enum TextureType
        {
            Default,
            Normal,
            UI,
            Sprite,
            Lightmap
        }
    }
    
    /// <summary>
    /// Asset postprocessor for automatic mobile texture optimization
    /// </summary>
    public class MobileTexturePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath.Contains("Mobile") || assetPath.Contains("Textures"))
            {
                var textureImporter = assetImporter as TextureImporter;
                if (textureImporter != null)
                {
                    ConfigureForMobile(textureImporter);
                }
            }
        }
        
        private void ConfigureForMobile(TextureImporter importer)
        {
            // Enable streaming
            importer.streamingMipmaps = true;
            importer.streamingMipmapsPriority = 0;
            
            // Optimize compression
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.crunchedCompression = true;
            importer.compressionQuality = 50;
            
            // Platform-specific settings will be applied by the main settings class
        }
    }
}