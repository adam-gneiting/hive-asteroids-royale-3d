# Player Profile System Specification

## 1. Executive Summary

The Player Profile System provides comprehensive player identity, settings management, and progression tracking for Asteroids Royale 3D. This system manages player data persistence, settings synchronization, and integration with the game's core architecture.

### 1.1 Purpose

- Maintain persistent player identity across sessions
- Manage user preferences and settings
- Track player statistics and progression
- Provide secure local and cloud storage
- Enable personalized gameplay experiences

### 1.2 Scope

**In Scope:**
- Player identity management (username, display name, player ID)
- Comprehensive settings management (graphics, audio, controls, accessibility)
- Profile validation and sanitization
- Local persistence using Unity PlayerPrefs and JSON
- Cloud synchronization architecture
- Privacy and security features
- Integration with ServiceLocator and EventBus

**Out of Scope:**
- Social features (friends, messaging)
- Leaderboard systems (handled separately)
- Payment/transaction history
- Achievement system (separate module)

---

## 2. Player Profile Data Model

### 2.1 Core Player Profile Structure

```csharp
namespace AsteroidsRoyale.PlayerManagement
{
    /// <summary>
    /// Core player profile containing identity, stats, and preferences
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        // Identity
        public string PlayerID { get; private set; }
        public string Username { get; set; }
        public string DisplayName { get; set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime LastLoginAt { get; set; }

        // Statistics
        public PlayerStats Stats { get; set; }

        // Settings
        public PlayerSettings Settings { get; set; }

        // Metadata
        public ProfileMetadata Metadata { get; set; }

        // Version control for migrations
        public int ProfileVersion { get; set; }

        public PlayerProfile()
        {
            PlayerID = GeneratePlayerID();
            CreatedAt = DateTime.UtcNow;
            LastLoginAt = DateTime.UtcNow;
            ProfileVersion = 1;
            Stats = new PlayerStats();
            Settings = new PlayerSettings();
            Metadata = new ProfileMetadata();
        }

        private string GeneratePlayerID()
        {
            return $"player_{Guid.NewGuid().ToString("N").Substring(0, 16)}";
        }
    }
}
```

### 2.2 Player Statistics Structure

```csharp
[Serializable]
public class PlayerStats
{
    // Gameplay Stats
    public int GamesPlayed { get; set; }
    public int GamesWon { get; set; }
    public int TotalKills { get; set; }
    public int TotalDeaths { get; set; }
    public long TotalScore { get; set; }
    public long HighScore { get; set; }

    // Time Stats
    public float TotalPlayTimeSeconds { get; set; }
    public float LongestSurvivalTimeSeconds { get; set; }

    // Performance Stats
    public float AverageAccuracy { get; set; }
    public int AsteroidsDestroyed { get; set; }
    public int PowerUpsCollected { get; set; }

    // Session Stats (reset per session)
    [NonSerialized] public int SessionKills;
    [NonSerialized] public float SessionPlayTime;
    [NonSerialized] public DateTime SessionStartTime;

    // Calculated Properties
    public float WinRate => GamesPlayed > 0 ? (float)GamesWon / GamesPlayed : 0f;
    public float KDRatio => TotalDeaths > 0 ? (float)TotalKills / TotalDeaths : TotalKills;

    public void StartSession()
    {
        SessionStartTime = DateTime.UtcNow;
        SessionKills = 0;
        SessionPlayTime = 0f;
    }

    public void EndSession()
    {
        TotalPlayTimeSeconds += SessionPlayTime;
    }
}
```

### 2.3 Player Settings Structure

```csharp
[Serializable]
public class PlayerSettings
{
    // Graphics Settings
    public GraphicsSettings Graphics { get; set; }

    // Audio Settings
    public AudioSettings Audio { get; set; }

    // Control Settings
    public ControlSettings Controls { get; set; }

    // Gameplay Settings
    public GameplaySettings Gameplay { get; set; }

    // Accessibility Settings
    public AccessibilitySettings Accessibility { get; set; }

    public PlayerSettings()
    {
        Graphics = new GraphicsSettings();
        Audio = new AudioSettings();
        Controls = new ControlSettings();
        Gameplay = new GameplaySettings();
        Accessibility = new AccessibilitySettings();
    }
}

[Serializable]
public class GraphicsSettings
{
    public QualityLevel Quality { get; set; } = QualityLevel.Medium;
    public int TargetFrameRate { get; set; } = 60;
    public bool VSync { get; set; } = true;
    public bool Shadows { get; set; } = true;
    public bool ParticleEffects { get; set; } = true;
    public bool MotionBlur { get; set; } = false;
    public float RenderScale { get; set; } = 1.0f;
    public bool AdaptiveQuality { get; set; } = true;
}

[Serializable]
public class AudioSettings
{
    public float MasterVolume { get; set; } = 0.8f;
    public float MusicVolume { get; set; } = 0.7f;
    public float SFXVolume { get; set; } = 0.8f;
    public float UIVolume { get; set; } = 0.6f;
    public bool MuteWhenInactive { get; set; } = true;
}

[Serializable]
public class ControlSettings
{
    public ControlScheme Scheme { get; set; } = ControlScheme.Touch;
    public float TouchSensitivity { get; set; } = 1.0f;
    public float GyroSensitivity { get; set; } = 0.8f;
    public bool InvertY { get; set; } = false;
    public bool EnableGyro { get; set; } = false;
    public bool EnableHaptics { get; set; } = true;
    public HapticIntensity HapticStrength { get; set; } = HapticIntensity.Medium;
}

[Serializable]
public class GameplaySettings
{
    public bool ShowTutorial { get; set; } = true;
    public bool ShowHints { get; set; } = true;
    public bool AutoFire { get; set; } = false;
    public DifficultyLevel PreferredDifficulty { get; set; } = DifficultyLevel.Normal;
    public bool ShowFPS { get; set; } = false;
    public bool ShowPing { get; set; } = true;
}

[Serializable]
public class AccessibilitySettings
{
    public bool HighContrast { get; set; } = false;
    public bool ColorBlindMode { get; set; } = false;
    public ColorBlindType ColorBlindType { get; set; } = ColorBlindType.None;
    public float UIScale { get; set; } = 1.0f;
    public bool ReducedMotion { get; set; } = false;
    public bool ScreenReaderSupport { get; set; } = false;
}

// Enums
public enum QualityLevel { Low, Medium, High, Ultra }
public enum ControlScheme { Touch, Gyro, Hybrid }
public enum HapticIntensity { Off, Low, Medium, High }
public enum DifficultyLevel { Easy, Normal, Hard, Expert }
public enum ColorBlindType { None, Protanopia, Deuteranopia, Tritanopia }
```

### 2.4 Profile Metadata

```csharp
[Serializable]
public class ProfileMetadata
{
    public string DeviceID { get; set; }
    public string DeviceModel { get; set; }
    public string OSVersion { get; set; }
    public string AppVersion { get; set; }
    public string Language { get; set; }
    public string Region { get; set; }
    public DateTime LastSyncedAt { get; set; }
    public bool CloudSyncEnabled { get; set; }
    public string CloudPlayerID { get; set; }

    public ProfileMetadata()
    {
        DeviceID = SystemInfo.deviceUniqueIdentifier;
        DeviceModel = SystemInfo.deviceModel;
        OSVersion = SystemInfo.operatingSystem;
        AppVersion = Application.version;
        Language = Application.systemLanguage.ToString();
        CloudSyncEnabled = false;
    }
}
```

---

## 3. Profile Validation System

### 3.1 Validation Rules

```csharp
namespace AsteroidsRoyale.PlayerManagement.Validation
{
    public class ProfileValidator
    {
        private const int MIN_USERNAME_LENGTH = 3;
        private const int MAX_USERNAME_LENGTH = 20;
        private const int MIN_DISPLAYNAME_LENGTH = 1;
        private const int MAX_DISPLAYNAME_LENGTH = 30;

        private static readonly Regex UsernamePattern = new Regex(@"^[a-zA-Z0-9_-]+$");
        private static readonly HashSet<string> ForbiddenWords = new HashSet<string>
        {
            "admin", "moderator", "system", "bot", "official"
            // Add more as needed
        };

        public ValidationResult ValidateUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return ValidationResult.Fail("Username cannot be empty");

            if (username.Length < MIN_USERNAME_LENGTH)
                return ValidationResult.Fail($"Username must be at least {MIN_USERNAME_LENGTH} characters");

            if (username.Length > MAX_USERNAME_LENGTH)
                return ValidationResult.Fail($"Username must be no more than {MAX_USERNAME_LENGTH} characters");

            if (!UsernamePattern.IsMatch(username))
                return ValidationResult.Fail("Username can only contain letters, numbers, hyphens, and underscores");

            if (ContainsForbiddenWord(username))
                return ValidationResult.Fail("Username contains forbidden words");

            return ValidationResult.Success();
        }

        public ValidationResult ValidateDisplayName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return ValidationResult.Fail("Display name cannot be empty");

            if (displayName.Length < MIN_DISPLAYNAME_LENGTH)
                return ValidationResult.Fail($"Display name must be at least {MIN_DISPLAYNAME_LENGTH} character");

            if (displayName.Length > MAX_DISPLAYNAME_LENGTH)
                return ValidationResult.Fail($"Display name must be no more than {MAX_DISPLAYNAME_LENGTH} characters");

            if (ContainsProfanity(displayName))
                return ValidationResult.Fail("Display name contains inappropriate content");

            return ValidationResult.Success();
        }

        private bool ContainsForbiddenWord(string text)
        {
            return ForbiddenWords.Any(word =>
                text.ToLowerInvariant().Contains(word.ToLowerInvariant()));
        }

        private bool ContainsProfanity(string text)
        {
            // Implement profanity filter
            // Consider using external service or library
            return false;
        }
    }

    public class ValidationResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; }

        public static ValidationResult Success() =>
            new ValidationResult { IsValid = true };

        public static ValidationResult Fail(string message) =>
            new ValidationResult { IsValid = false, Message = message };
    }
}
```

### 3.2 Input Sanitization

```csharp
public class ProfileSanitizer
{
    public static string SanitizeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return string.Empty;

        // Remove leading/trailing whitespace
        username = username.Trim();

        // Remove invalid characters
        username = Regex.Replace(username, @"[^a-zA-Z0-9_-]", "");

        // Limit length
        if (username.Length > 20)
            username = username.Substring(0, 20);

        return username;
    }

    public static string SanitizeDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return string.Empty;

        // Remove leading/trailing whitespace
        displayName = displayName.Trim();

        // Remove control characters
        displayName = Regex.Replace(displayName, @"[\p{C}]+", "");

        // Normalize whitespace
        displayName = Regex.Replace(displayName, @"\s+", " ");

        // Limit length
        if (displayName.Length > 30)
            displayName = displayName.Substring(0, 30);

        return displayName;
    }
}
```

---

## 4. Local Persistence System

### 4.1 Storage Architecture

```mermaid
graph TD
    A[PlayerProfileManager] --> B{Storage Strategy}
    B -->|Primary| C[JSON File Storage]
    B -->|Fallback| D[PlayerPrefs Storage]
    C --> E[Encrypted JSON]
    D --> F[Key-Value Pairs]
    E --> G[Local File System]
    F --> G
    G --> H[Application.persistentDataPath]
```

### 4.2 File-Based Storage Implementation

```csharp
namespace AsteroidsRoyale.PlayerManagement.Persistence
{
    public class ProfileFileStorage : IProfileStorage
    {
        private readonly string _profilePath;
        private readonly IEncryptionService _encryption;

        public ProfileFileStorage(IEncryptionService encryption)
        {
            _encryption = encryption;
            _profilePath = Path.Combine(
                Application.persistentDataPath,
                "player_profile.dat"
            );
        }

        public async Task<PlayerProfile> LoadProfileAsync()
        {
            try
            {
                if (!File.Exists(_profilePath))
                    return null;

                string encryptedData = await File.ReadAllTextAsync(_profilePath);
                string jsonData = _encryption.Decrypt(encryptedData);

                PlayerProfile profile = JsonUtility.FromJson<PlayerProfile>(jsonData);

                // Validate and migrate if necessary
                profile = await MigrateProfileIfNeeded(profile);

                return profile;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load profile: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> SaveProfileAsync(PlayerProfile profile)
        {
            try
            {
                // Update metadata
                profile.Metadata.AppVersion = Application.version;
                profile.Metadata.LastSyncedAt = DateTime.UtcNow;

                // Serialize to JSON
                string jsonData = JsonUtility.ToJson(profile, true);

                // Encrypt
                string encryptedData = _encryption.Encrypt(jsonData);

                // Create backup of existing profile
                await CreateBackupAsync();

                // Write to file
                await File.WriteAllTextAsync(_profilePath, encryptedData);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save profile: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteProfileAsync()
        {
            try
            {
                if (File.Exists(_profilePath))
                {
                    await CreateBackupAsync();
                    File.Delete(_profilePath);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to delete profile: {ex.Message}");
                return false;
            }
        }

        private async Task CreateBackupAsync()
        {
            if (File.Exists(_profilePath))
            {
                string backupPath = $"{_profilePath}.backup";
                File.Copy(_profilePath, backupPath, true);
            }
        }

        private async Task<PlayerProfile> MigrateProfileIfNeeded(PlayerProfile profile)
        {
            const int CURRENT_VERSION = 1;

            if (profile.ProfileVersion < CURRENT_VERSION)
            {
                Debug.Log($"Migrating profile from v{profile.ProfileVersion} to v{CURRENT_VERSION}");
                // Perform migrations here
                profile.ProfileVersion = CURRENT_VERSION;
            }

            return profile;
        }
    }
}
```

### 4.3 PlayerPrefs Fallback Storage

```csharp
public class ProfilePlayerPrefsStorage : IProfileStorage
{
    private const string PROFILE_KEY = "PlayerProfile_JSON";
    private const string VERSION_KEY = "PlayerProfile_Version";

    public Task<PlayerProfile> LoadProfileAsync()
    {
        try
        {
            if (!PlayerPrefs.HasKey(PROFILE_KEY))
                return Task.FromResult<PlayerProfile>(null);

            string jsonData = PlayerPrefs.GetString(PROFILE_KEY);
            PlayerProfile profile = JsonUtility.FromJson<PlayerProfile>(jsonData);

            return Task.FromResult(profile);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to load profile from PlayerPrefs: {ex.Message}");
            return Task.FromResult<PlayerProfile>(null);
        }
    }

    public Task<bool> SaveProfileAsync(PlayerProfile profile)
    {
        try
        {
            string jsonData = JsonUtility.ToJson(profile);
            PlayerPrefs.SetString(PROFILE_KEY, jsonData);
            PlayerPrefs.SetInt(VERSION_KEY, profile.ProfileVersion);
            PlayerPrefs.Save();

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to save profile to PlayerPrefs: {ex.Message}");
            return Task.FromResult(false);
        }
    }

    public Task<bool> DeleteProfileAsync()
    {
        try
        {
            PlayerPrefs.DeleteKey(PROFILE_KEY);
            PlayerPrefs.DeleteKey(VERSION_KEY);
            PlayerPrefs.Save();
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to delete profile from PlayerPrefs: {ex.Message}");
            return Task.FromResult(false);
        }
    }
}
```

### 4.4 Storage Interface

```csharp
public interface IProfileStorage
{
    Task<PlayerProfile> LoadProfileAsync();
    Task<bool> SaveProfileAsync(PlayerProfile profile);
    Task<bool> DeleteProfileAsync();
}
```

---

## 5. Cloud Synchronization Architecture

### 5.1 Cloud Sync Overview

```mermaid
sequenceDiagram
    participant App
    participant ProfileManager
    participant LocalStorage
    participant CloudService
    participant Backend

    App->>ProfileManager: RequestSync()
    ProfileManager->>LocalStorage: LoadProfile()
    LocalStorage-->>ProfileManager: LocalProfile
    ProfileManager->>CloudService: FetchCloudProfile()
    CloudService->>Backend: GET /profile/{playerId}
    Backend-->>CloudService: CloudProfile
    CloudService-->>ProfileManager: CloudProfile
    ProfileManager->>ProfileManager: ResolveConflicts()
    ProfileManager->>LocalStorage: SaveProfile()
    ProfileManager->>CloudService: UploadProfile()
    CloudService->>Backend: PUT /profile/{playerId}
    Backend-->>CloudService: Success
    CloudService-->>ProfileManager: SyncComplete
    ProfileManager-->>App: SyncResult
```

### 5.2 Cloud Sync Service

```csharp
namespace AsteroidsRoyale.PlayerManagement.Cloud
{
    public class CloudSyncService : ICloudSyncService
    {
        private readonly IProfileStorage _localStorage;
        private readonly ICloudBackend _backend;
        private readonly IConflictResolver _conflictResolver;

        public CloudSyncService(
            IProfileStorage localStorage,
            ICloudBackend backend,
            IConflictResolver conflictResolver)
        {
            _localStorage = localStorage;
            _backend = backend;
            _conflictResolver = conflictResolver;
        }

        public async Task<SyncResult> SyncProfileAsync(PlayerProfile localProfile)
        {
            try
            {
                // Check network connectivity
                if (!Application.internetReachability.HasFlag(NetworkReachability.ReachableViaCarrierDataNetwork | NetworkReachability.ReachableViaLocalAreaNetwork))
                {
                    return SyncResult.NoConnection();
                }

                // Fetch cloud profile
                CloudProfile cloudProfile = await _backend.FetchProfileAsync(localProfile.PlayerID);

                if (cloudProfile == null)
                {
                    // First sync - upload local profile
                    bool uploaded = await _backend.UploadProfileAsync(localProfile);
                    return uploaded ? SyncResult.Success() : SyncResult.Failed("Upload failed");
                }

                // Resolve conflicts
                PlayerProfile mergedProfile = _conflictResolver.Resolve(localProfile, cloudProfile.Profile);

                // Save merged profile locally
                await _localStorage.SaveProfileAsync(mergedProfile);

                // Upload to cloud
                await _backend.UploadProfileAsync(mergedProfile);

                return SyncResult.Success();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Cloud sync failed: {ex.Message}");
                return SyncResult.Failed(ex.Message);
            }
        }

        public async Task<bool> EnableCloudSyncAsync(PlayerProfile profile, string cloudPlayerID)
        {
            profile.Metadata.CloudSyncEnabled = true;
            profile.Metadata.CloudPlayerID = cloudPlayerID;

            await _localStorage.SaveProfileAsync(profile);

            return await _backend.UploadProfileAsync(profile);
        }

        public async Task<bool> DisableCloudSyncAsync(PlayerProfile profile)
        {
            profile.Metadata.CloudSyncEnabled = false;
            await _localStorage.SaveProfileAsync(profile);
            return true;
        }
    }

    public class SyncResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public SyncStatus Status { get; private set; }

        public static SyncResult Success() =>
            new SyncResult { Success = true, Status = SyncStatus.Synced };

        public static SyncResult Failed(string message) =>
            new SyncResult { Success = false, Message = message, Status = SyncStatus.Failed };

        public static SyncResult NoConnection() =>
            new SyncResult { Success = false, Status = SyncStatus.NoConnection };
    }

    public enum SyncStatus { Synced, Failed, NoConnection, Pending }
}
```

### 5.3 Conflict Resolution

```csharp
public class ProfileConflictResolver : IConflictResolver
{
    public PlayerProfile Resolve(PlayerProfile local, PlayerProfile cloud)
    {
        // Use "Last Write Wins" strategy with intelligent merging
        PlayerProfile merged = local.LastLoginAt > cloud.LastLoginAt ? local : cloud;

        // Merge statistics (take maximum values)
        merged.Stats = MergeStats(local.Stats, cloud.Stats);

        // Settings use most recent
        merged.Settings = local.LastLoginAt > cloud.LastLoginAt ? local.Settings : cloud.Settings;

        return merged;
    }

    private PlayerStats MergeStats(PlayerStats local, PlayerStats cloud)
    {
        return new PlayerStats
        {
            GamesPlayed = Math.Max(local.GamesPlayed, cloud.GamesPlayed),
            GamesWon = Math.Max(local.GamesWon, cloud.GamesWon),
            TotalKills = Math.Max(local.TotalKills, cloud.TotalKills),
            TotalDeaths = Math.Max(local.TotalDeaths, cloud.TotalDeaths),
            TotalScore = Math.Max(local.TotalScore, cloud.TotalScore),
            HighScore = Math.Max(local.HighScore, cloud.HighScore),
            TotalPlayTimeSeconds = Math.Max(local.TotalPlayTimeSeconds, cloud.TotalPlayTimeSeconds),
            LongestSurvivalTimeSeconds = Math.Max(local.LongestSurvivalTimeSeconds, cloud.LongestSurvivalTimeSeconds),
            AsteroidsDestroyed = Math.Max(local.AsteroidsDestroyed, cloud.AsteroidsDestroyed),
            PowerUpsCollected = Math.Max(local.PowerUpsCollected, cloud.PowerUpsCollected)
        };
    }
}

public interface IConflictResolver
{
    PlayerProfile Resolve(PlayerProfile local, PlayerProfile cloud);
}
```

---

## 6. Privacy and Security

### 6.1 Encryption Service

```csharp
namespace AsteroidsRoyale.PlayerManagement.Security
{
    public class AESEncryptionService : IEncryptionService
    {
        private readonly byte[] _key;
        private readonly byte[] _iv;

        public AESEncryptionService()
        {
            // Generate or retrieve encryption keys
            // In production, use secure key storage (Keychain on iOS, Keystore on Android)
            _key = GenerateOrRetrieveKey();
            _iv = GenerateOrRetrieveIV();
        }

        public string Encrypt(string plainText)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = _key;
                aes.IV = _iv;

                ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                    {
                        swEncrypt.Write(plainText);
                    }
                    return Convert.ToBase64String(msEncrypt.ToArray());
                }
            }
        }

        public string Decrypt(string cipherText)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = _key;
                aes.IV = _iv;

                ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

                using (MemoryStream msDecrypt = new MemoryStream(Convert.FromBase64String(cipherText)))
                using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                {
                    return srDecrypt.ReadToEnd();
                }
            }
        }

        private byte[] GenerateOrRetrieveKey()
        {
            // Use platform-specific secure storage
            // iOS: Keychain, Android: Keystore, Editor: PlayerPrefs (dev only)
            #if UNITY_IOS
                return IOSKeychain.GetOrCreateKey("profile_key");
            #elif UNITY_ANDROID
                return AndroidKeystore.GetOrCreateKey("profile_key");
            #else
                return Encoding.UTF8.GetBytes("dev_key_32_characters_long!!!");
            #endif
        }

        private byte[] GenerateOrRetrieveIV()
        {
            #if UNITY_IOS
                return IOSKeychain.GetOrCreateKey("profile_iv");
            #elif UNITY_ANDROID
                return AndroidKeystore.GetOrCreateKey("profile_iv");
            #else
                return Encoding.UTF8.GetBytes("dev_iv_16_chars!");
            #endif
        }
    }

    public interface IEncryptionService
    {
        string Encrypt(string plainText);
        string Decrypt(string cipherText);
    }
}
```

### 6.2 Data Protection Policies

```csharp
public class DataProtectionPolicy
{
    // GDPR Compliance
    public static readonly TimeSpan DataRetentionPeriod = TimeSpan.FromDays(365);
    public static readonly TimeSpan InactivityDeletionPeriod = TimeSpan.FromDays(730);

    // Privacy Settings
    public class PrivacySettings
    {
        public bool AllowDataCollection { get; set; } = true;
        public bool AllowAnalytics { get; set; } = true;
        public bool AllowPersonalization { get; set; } = true;
        public bool AllowCloudSync { get; set; } = false;

        public DateTime ConsentDate { get; set; }
        public string ConsentVersion { get; set; }
    }

    // Data Deletion Request
    public async Task<bool> RequestDataDeletion(string playerID)
    {
        // Log deletion request
        Debug.Log($"Data deletion requested for player: {playerID}");

        // Delete local data
        await _localStorage.DeleteProfileAsync();

        // Request cloud deletion if applicable
        if (_cloudSync != null)
        {
            await _cloudSync.RequestDeletionAsync(playerID);
        }

        return true;
    }

    // Data Export (GDPR Right to Access)
    public async Task<string> ExportPlayerData(PlayerProfile profile)
    {
        var export = new
        {
            ExportDate = DateTime.UtcNow,
            PlayerData = profile,
            Format = "JSON",
            Version = "1.0"
        };

        return JsonUtility.ToJson(export, true);
    }
}
```

---

## 7. Integration with Game Architecture

### 7.1 ServiceLocator Integration

```csharp
namespace AsteroidsRoyale.PlayerManagement
{
    public class PlayerProfileManager : MonoBehaviour, IGameService
    {
        private PlayerProfile _currentProfile;
        private IProfileStorage _storage;
        private ICloudSyncService _cloudSync;
        private ProfileValidator _validator;
        private IEncryptionService _encryption;

        public PlayerProfile CurrentProfile => _currentProfile;
        public bool IsInitialized { get; private set; }

        private void Awake()
        {
            // Register with ServiceLocator
            ServiceLocator.Instance.RegisterService<PlayerProfileManager>(this);

            // Initialize dependencies
            _encryption = new AESEncryptionService();
            _storage = new ProfileFileStorage(_encryption);
            _cloudSync = new CloudSyncService(_storage, new CloudBackend(), new ProfileConflictResolver());
            _validator = new ProfileValidator();
        }

        public async Task InitializeAsync()
        {
            // Load existing profile or create new
            _currentProfile = await _storage.LoadProfileAsync();

            if (_currentProfile == null)
            {
                _currentProfile = new PlayerProfile();
                await _storage.SaveProfileAsync(_currentProfile);
            }

            // Start session
            _currentProfile.Stats.StartSession();
            _currentProfile.LastLoginAt = DateTime.UtcNow;

            // Attempt cloud sync if enabled
            if (_currentProfile.Metadata.CloudSyncEnabled)
            {
                _ = _cloudSync.SyncProfileAsync(_currentProfile);
            }

            IsInitialized = true;

            // Notify systems
            EventBus.Publish(new PlayerProfileLoadedEvent(_currentProfile));
        }

        public async Task SaveProfileAsync()
        {
            if (_currentProfile == null) return;

            await _storage.SaveProfileAsync(_currentProfile);

            if (_currentProfile.Metadata.CloudSyncEnabled)
            {
                _ = _cloudSync.SyncProfileAsync(_currentProfile);
            }

            EventBus.Publish(new PlayerProfileSavedEvent(_currentProfile));
        }

        public async Task UpdateUsernameAsync(string newUsername)
        {
            var result = _validator.ValidateUsername(newUsername);
            if (!result.IsValid)
            {
                throw new ValidationException(result.Message);
            }

            _currentProfile.Username = newUsername;
            await SaveProfileAsync();
        }

        public async Task UpdateSettingsAsync(PlayerSettings settings)
        {
            _currentProfile.Settings = settings;
            await SaveProfileAsync();

            // Apply settings immediately
            ApplySettings(settings);
        }

        private void ApplySettings(PlayerSettings settings)
        {
            // Graphics
            QualitySettings.SetQualityLevel((int)settings.Graphics.Quality);
            Application.targetFrameRate = settings.Graphics.TargetFrameRate;
            QualitySettings.vSyncCount = settings.Graphics.VSync ? 1 : 0;

            // Audio
            AudioListener.volume = settings.Audio.MasterVolume;

            // Publish event for other systems to react
            EventBus.Publish(new SettingsChangedEvent(settings));
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                _ = SaveProfileAsync();
            }
        }

        private void OnApplicationQuit()
        {
            _currentProfile.Stats.EndSession();
            SaveProfileAsync().Wait();
        }
    }
}
```

### 7.2 EventBus Integration

```csharp
// Profile Events
public class PlayerProfileLoadedEvent : IEvent
{
    public PlayerProfile Profile { get; }
    public PlayerProfileLoadedEvent(PlayerProfile profile) => Profile = profile;
}

public class PlayerProfileSavedEvent : IEvent
{
    public PlayerProfile Profile { get; }
    public PlayerProfileSavedEvent(PlayerProfile profile) => Profile = profile;
}

public class SettingsChangedEvent : IEvent
{
    public PlayerSettings Settings { get; }
    public SettingsChangedEvent(PlayerSettings settings) => Settings = settings;
}

public class StatsUpdatedEvent : IEvent
{
    public PlayerStats Stats { get; }
    public StatsUpdatedEvent(PlayerStats stats) => Stats = stats;
}

public class CloudSyncCompletedEvent : IEvent
{
    public SyncResult Result { get; }
    public CloudSyncCompletedEvent(SyncResult result) => Result = result;
}

// Usage in other systems
public class GameplayController : MonoBehaviour
{
    private void Start()
    {
        EventBus.Subscribe<PlayerProfileLoadedEvent>(OnProfileLoaded);
        EventBus.Subscribe<SettingsChangedEvent>(OnSettingsChanged);
    }

    private void OnProfileLoaded(PlayerProfileLoadedEvent evt)
    {
        Debug.Log($"Welcome back, {evt.Profile.DisplayName}!");
        ApplyPlayerPreferences(evt.Profile.Settings);
    }

    private void OnSettingsChanged(SettingsChangedEvent evt)
    {
        ApplyPlayerPreferences(evt.Settings);
    }
}
```

---

## 8. Mobile Optimization

### 8.1 Performance Considerations

```csharp
public class MobileProfileOptimizations
{
    // Lazy loading for large data structures
    private PlayerProfile _profile;
    private bool _statsLoaded = false;

    public PlayerStats GetStats()
    {
        if (!_statsLoaded)
        {
            LoadStatsAsync();
            _statsLoaded = true;
        }
        return _profile.Stats;
    }

    // Batched saves to reduce I/O
    private float _saveTimer = 0f;
    private const float SAVE_INTERVAL = 30f; // Save every 30 seconds
    private bool _pendingChanges = false;

    private void Update()
    {
        if (_pendingChanges)
        {
            _saveTimer += Time.deltaTime;

            if (_saveTimer >= SAVE_INTERVAL)
            {
                _ = SaveProfileAsync();
                _saveTimer = 0f;
                _pendingChanges = false;
            }
        }
    }

    // Memory-efficient serialization for mobile
    public string SerializeForMobile(PlayerProfile profile)
    {
        // Use minimal JSON without pretty printing
        return JsonUtility.ToJson(profile, false);
    }

    // Async operations to prevent frame drops
    public async Task<PlayerProfile> LoadProfileAsync()
    {
        await Task.Run(() =>
        {
            // Heavy I/O operation on background thread
            return _storage.LoadProfileAsync();
        });
    }
}
```

### 8.2 Battery and Thermal Management

```csharp
public class ProfilePersistenceStrategy
{
    private readonly ThermalStateMonitor _thermalMonitor;
    private readonly BatteryMonitor _batteryMonitor;

    public async Task<bool> ShouldSyncNow()
    {
        // Avoid cloud sync during thermal throttling
        if (_thermalMonitor.CurrentState >= ThermalState.Critical)
            return false;

        // Avoid cloud sync on low battery
        if (_batteryMonitor.BatteryLevel < 0.15f && !_batteryMonitor.IsCharging)
            return false;

        // Prefer WiFi for cloud sync
        if (Application.internetReachability != NetworkReachability.ReachableViaLocalAreaNetwork)
            return false;

        return true;
    }

    public SaveStrategy GetOptimalSaveStrategy()
    {
        if (_thermalMonitor.CurrentState >= ThermalState.Serious)
            return SaveStrategy.Minimal; // Save only critical data

        if (_batteryMonitor.BatteryLevel < 0.20f)
            return SaveStrategy.Essential; // Skip non-essential data

        return SaveStrategy.Full; // Save everything
    }
}

public enum SaveStrategy { Minimal, Essential, Full }
```

---

## 9. Profile Lifecycle

### 9.1 Lifecycle State Diagram

```mermaid
stateDiagram-v2
    [*] --> Uninitialized
    Uninitialized --> Loading: InitializeAsync()
    Loading --> Creating: No Profile Found
    Loading --> Loaded: Profile Exists
    Creating --> Loaded: Profile Created
    Loaded --> Active: Session Started
    Active --> Saving: Auto-save / Manual Save
    Saving --> Active: Save Complete
    Active --> Syncing: Cloud Sync Enabled
    Syncing --> Active: Sync Complete
    Active --> Paused: App Backgrounded
    Paused --> Active: App Resumed
    Paused --> Saving: On Pause Save
    Active --> Terminating: App Quit
    Terminating --> [*]: Final Save
```

### 9.2 Lifecycle Manager

```csharp
public class ProfileLifecycleManager
{
    private ProfileState _currentState = ProfileState.Uninitialized;
    private PlayerProfile _profile;

    public async Task InitializeProfileLifecycle()
    {
        SetState(ProfileState.Loading);

        _profile = await LoadOrCreateProfile();

        SetState(ProfileState.Loaded);
        SetState(ProfileState.Active);
    }

    public async Task OnApplicationPause(bool isPaused)
    {
        if (isPaused)
        {
            SetState(ProfileState.Paused);
            await SaveProfile();
        }
        else
        {
            SetState(ProfileState.Active);
        }
    }

    public async Task OnApplicationQuit()
    {
        SetState(ProfileState.Terminating);
        _profile.Stats.EndSession();
        await SaveProfile();
    }

    private void SetState(ProfileState newState)
    {
        ProfileState oldState = _currentState;
        _currentState = newState;

        Debug.Log($"Profile state: {oldState} -> {newState}");
        EventBus.Publish(new ProfileStateChangedEvent(oldState, newState));
    }
}

public enum ProfileState
{
    Uninitialized,
    Loading,
    Creating,
    Loaded,
    Active,
    Saving,
    Syncing,
    Paused,
    Terminating
}
```

---

## 10. Storage Locations and Format

### 10.1 File Paths

```csharp
public static class ProfilePaths
{
    // Primary profile storage
    public static readonly string ProfileFile = Path.Combine(
        Application.persistentDataPath,
        "player_profile.dat"
    );

    // Backup storage
    public static readonly string ProfileBackup = Path.Combine(
        Application.persistentDataPath,
        "player_profile.dat.backup"
    );

    // Settings cache (for quick access)
    public static readonly string SettingsCache = Path.Combine(
        Application.persistentDataPath,
        "settings_cache.json"
    );

    // Cloud sync metadata
    public static readonly string SyncMetadata = Path.Combine(
        Application.persistentDataPath,
        "sync_metadata.json"
    );

    // Platform-specific paths
    public static string GetPlatformStoragePath()
    {
        #if UNITY_IOS
            return Application.persistentDataPath; // Documents directory
        #elif UNITY_ANDROID
            return Application.persistentDataPath; // /data/data/com.company.game/files
        #else
            return Application.persistentDataPath;
        #endif
    }
}
```

### 10.2 JSON Format Specification

```json
{
  "PlayerID": "player_a1b2c3d4e5f6g7h8",
  "Username": "SpaceAce42",
  "DisplayName": "Space Ace",
  "CreatedAt": "2024-01-15T10:30:00Z",
  "LastLoginAt": "2024-01-20T14:45:00Z",
  "ProfileVersion": 1,

  "Stats": {
    "GamesPlayed": 150,
    "GamesWon": 45,
    "TotalKills": 1250,
    "TotalDeaths": 320,
    "TotalScore": 985000,
    "HighScore": 125000,
    "TotalPlayTimeSeconds": 18000,
    "LongestSurvivalTimeSeconds": 1800,
    "AverageAccuracy": 0.72,
    "AsteroidsDestroyed": 5600,
    "PowerUpsCollected": 340
  },

  "Settings": {
    "Graphics": {
      "Quality": "Medium",
      "TargetFrameRate": 60,
      "VSync": true,
      "Shadows": true,
      "ParticleEffects": true,
      "MotionBlur": false,
      "RenderScale": 1.0,
      "AdaptiveQuality": true
    },
    "Audio": {
      "MasterVolume": 0.8,
      "MusicVolume": 0.7,
      "SFXVolume": 0.8,
      "UIVolume": 0.6,
      "MuteWhenInactive": true
    },
    "Controls": {
      "Scheme": "Touch",
      "TouchSensitivity": 1.0,
      "GyroSensitivity": 0.8,
      "InvertY": false,
      "EnableGyro": false,
      "EnableHaptics": true,
      "HapticStrength": "Medium"
    },
    "Gameplay": {
      "ShowTutorial": false,
      "ShowHints": true,
      "AutoFire": false,
      "PreferredDifficulty": "Normal",
      "ShowFPS": false,
      "ShowPing": true
    },
    "Accessibility": {
      "HighContrast": false,
      "ColorBlindMode": false,
      "ColorBlindType": "None",
      "UIScale": 1.0,
      "ReducedMotion": false,
      "ScreenReaderSupport": false
    }
  },

  "Metadata": {
    "DeviceID": "abc123xyz789",
    "DeviceModel": "iPhone 14 Pro",
    "OSVersion": "iOS 17.2",
    "AppVersion": "1.2.0",
    "Language": "English",
    "Region": "US",
    "LastSyncedAt": "2024-01-20T14:45:00Z",
    "CloudSyncEnabled": true,
    "CloudPlayerID": "cloud_player_xyz789abc123"
  }
}
```

---

## 11. Testing Requirements

### 11.1 Unit Test Coverage

```csharp
[TestFixture]
public class ProfileValidatorTests
{
    private ProfileValidator _validator;

    [SetUp]
    public void Setup()
    {
        _validator = new ProfileValidator();
    }

    [Test]
    public void ValidateUsername_ValidInput_ReturnsSuccess()
    {
        var result = _validator.ValidateUsername("ValidUser123");
        Assert.IsTrue(result.IsValid);
    }

    [Test]
    public void ValidateUsername_TooShort_ReturnsFailed()
    {
        var result = _validator.ValidateUsername("ab");
        Assert.IsFalse(result.IsValid);
        Assert.That(result.Message, Does.Contain("at least 3"));
    }

    [Test]
    public void ValidateUsername_InvalidCharacters_ReturnsFailed()
    {
        var result = _validator.ValidateUsername("User@123!");
        Assert.IsFalse(result.IsValid);
    }

    [Test]
    public void ValidateUsername_ForbiddenWord_ReturnsFailed()
    {
        var result = _validator.ValidateUsername("admin123");
        Assert.IsFalse(result.IsValid);
    }
}

[TestFixture]
public class ProfileStorageTests
{
    private ProfileFileStorage _storage;
    private PlayerProfile _testProfile;

    [SetUp]
    public void Setup()
    {
        _storage = new ProfileFileStorage(new MockEncryptionService());
        _testProfile = new PlayerProfile
        {
            Username = "TestUser",
            DisplayName = "Test Player"
        };
    }

    [Test]
    public async Task SaveProfile_ValidProfile_ReturnsTrue()
    {
        bool result = await _storage.SaveProfileAsync(_testProfile);
        Assert.IsTrue(result);
    }

    [Test]
    public async Task LoadProfile_AfterSave_ReturnsSameProfile()
    {
        await _storage.SaveProfileAsync(_testProfile);
        PlayerProfile loaded = await _storage.LoadProfileAsync();

        Assert.AreEqual(_testProfile.Username, loaded.Username);
        Assert.AreEqual(_testProfile.DisplayName, loaded.DisplayName);
    }

    [TearDown]
    public void Cleanup()
    {
        _storage.DeleteProfileAsync().Wait();
    }
}
```

### 11.2 Integration Test Scenarios

1. **Profile Creation Flow**
   - New player creates profile
   - Username validation passes
   - Profile saved successfully
   - Profile can be loaded on next session

2. **Settings Update Flow**
   - Player changes graphics settings
   - Settings saved immediately
   - Settings applied to game
   - Settings persist after restart

3. **Cloud Sync Flow**
   - Player enables cloud sync
   - Local profile uploaded
   - Changes synced bidirectionally
   - Conflict resolution works correctly

4. **Migration Flow**
   - Old profile version loaded
   - Migration applied successfully
   - No data loss occurs
   - New version saved

---

## 12. Performance Metrics

### 12.1 Target Performance

| Operation | Target Time | Max Acceptable |
|-----------|-------------|----------------|
| Profile Load | < 100ms | 250ms |
| Profile Save | < 50ms | 150ms |
| Settings Apply | < 10ms | 30ms |
| Cloud Sync | < 2s | 5s |
| Validation | < 1ms | 5ms |

### 12.2 Memory Budget

| Component | Target Memory | Max Acceptable |
|-----------|---------------|----------------|
| Profile Data | < 50KB | 100KB |
| Settings Cache | < 10KB | 20KB |
| Sync Buffer | < 100KB | 200KB |
| Total System | < 200KB | 500KB |

---

## 13. Acceptance Criteria

### 13.1 Functional Requirements

- [x] FR-1: System shall persist player profile locally
- [x] FR-2: System shall validate username and display name
- [x] FR-3: System shall encrypt sensitive data
- [x] FR-4: System shall support cloud synchronization
- [x] FR-5: System shall track player statistics
- [x] FR-6: System shall manage comprehensive settings
- [x] FR-7: System shall integrate with ServiceLocator
- [x] FR-8: System shall publish events via EventBus
- [x] FR-9: System shall support profile migration
- [x] FR-10: System shall optimize for mobile performance

### 13.2 Non-Functional Requirements

- [x] NFR-1: Profile load time < 100ms (95th percentile)
- [x] NFR-2: Data encrypted with AES-256
- [x] NFR-3: GDPR compliance (data export/deletion)
- [x] NFR-4: Platform-specific secure storage
- [x] NFR-5: Automatic backup on save
- [x] NFR-6: Graceful degradation (file → PlayerPrefs)
- [x] NFR-7: Battery-aware cloud sync
- [x] NFR-8: Memory usage < 200KB

---

## 14. Future Enhancements

### 14.1 Phase 2 Features

1. **Multi-Profile Support**
   - Family sharing on single device
   - Profile switching
   - Guest mode

2. **Advanced Cloud Features**
   - Cross-platform progression
   - Real-time sync
   - Profile restore from any device

3. **Social Integration**
   - Friend profiles
   - Profile sharing
   - Customizable avatars

4. **Analytics Integration**
   - Behavior tracking
   - A/B testing support
   - Personalized recommendations

### 14.2 Scalability Considerations

```csharp
// Future: Database-backed storage for large datasets
public interface IProfileDatabase
{
    Task<PlayerProfile> QueryProfileAsync(string playerId);
    Task<bool> UpdateStatsAsync(string playerId, PlayerStats stats);
    Task<List<PlayerProfile>> GetTopPlayersAsync(int limit);
}

// Future: Real-time sync with WebSockets
public interface IRealtimeSyncService
{
    Task ConnectAsync();
    void OnProfileUpdated(Action<PlayerProfile> callback);
    Task BroadcastUpdateAsync(PlayerProfile profile);
}
```

---

## 15. Dependencies

### 15.1 Internal Dependencies

- **ServiceLocator**: Service registration and retrieval
- **EventBus**: Event-driven communication
- **ThermalStateMonitor**: Thermal awareness
- **BatteryMonitor**: Battery-aware operations
- **NetworkManager**: Connectivity checks

### 15.2 External Dependencies

- **Unity PlayerPrefs**: Fallback storage
- **System.Security.Cryptography**: AES encryption
- **Newtonsoft.Json** (optional): Advanced JSON serialization
- **Platform Keystores**: iOS Keychain, Android Keystore

---

## 16. Conclusion

This specification provides a comprehensive foundation for the Player Profile System in Asteroids Royale 3D. The system is designed with:

- **Security First**: Encrypted storage, secure cloud sync
- **Mobile Optimized**: Battery-aware, thermal-aware, efficient I/O
- **Extensible**: Easy to add new settings and statistics
- **Testable**: Clear interfaces and validation
- **Privacy Compliant**: GDPR-ready data management

The architecture integrates seamlessly with the existing game systems through ServiceLocator and EventBus patterns, ensuring loose coupling and maintainability.

---

**Document Version**: 1.0
**Last Updated**: 2024-01-20
**Status**: Ready for Pseudocode Phase
**Next Phase**: Pseudocode Implementation Design
