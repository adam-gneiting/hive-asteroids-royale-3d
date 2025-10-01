using UnityEngine;
using HiveAsteroids.Platform.Mobile;

namespace HiveAsteroids.Platform.Android
{
    /// <summary>
    /// Android-specific input handling including vibration patterns and back button
    /// </summary>
    public class AndroidInputManager : MonoBehaviour
    {
        private MobileInputManager mobileInputManager;
        private AndroidJavaObject currentActivity;
        private AndroidJavaObject vibrator;
        private AndroidJavaObject vibrationEffect;
        private bool vibratorSupported;
        private bool vibrationEffectSupported;
        
        [Header("Vibration Settings")]
        [SerializeField] private bool enableVibration = true;
        [SerializeField] private VibrationPattern[] customPatterns;
        
        [Header("Back Button Settings")]
        [SerializeField] private bool handleBackButton = true;
        [SerializeField] private float backButtonCooldown = 0.5f;
        
        // Events
        public static event System.Action OnBackButtonPressed;
        public static event System.Action OnMenuButtonPressed;
        public static event System.Action OnVolumeUpPressed;
        public static event System.Action OnVolumeDownPressed;
        
        private float lastBackButtonTime;
        
        [System.Serializable]
        public class VibrationPattern
        {
            public string name;
            public long[] pattern;
            public int repeat = -1;
        }
        
        public void Initialize(MobileInputManager manager)
        {
            mobileInputManager = manager;
            
#if UNITY_ANDROID && !UNITY_EDITOR
            InitializeAndroidSpecific();
#else
            vibratorSupported = false;
            vibrationEffectSupported = false;
#endif
            
            Debug.Log($"Android Input Manager initialized - Vibrator: {vibratorSupported}, VibrationEffect: {vibrationEffectSupported}");
        }
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private void InitializeAndroidSpecific()
        {
            try
            {
                // Get current activity
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                }
                
                // Get vibrator service
                using (AndroidJavaClass contextClass = new AndroidJavaClass("android.content.Context"))
                {
                    string vibratorService = contextClass.GetStatic<string>("VIBRATOR_SERVICE");
                    vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", vibratorService);
                }
                
                if (vibrator != null)
                {
                    vibratorSupported = vibrator.Call<bool>("hasVibrator");
                    
                    // Check for VibrationEffect support (API 26+)
                    if (GetAndroidAPILevel() >= 26)
                    {
                        try
                        {
                            using (AndroidJavaClass vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            {
                                vibrationEffectSupported = true;
                            }
                        }
                        catch (System.Exception)
                        {
                            vibrationEffectSupported = false;
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to initialize Android vibrator: {e.Message}");
                vibratorSupported = false;
                vibrationEffectSupported = false;
            }
        }
        
        private int GetAndroidAPILevel()
        {
            using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                return versionClass.GetStatic<int>("SDK_INT");
            }
        }
#endif
        
        void Update()
        {
            if (handleBackButton)
            {
                HandleAndroidButtons();
            }
        }
        
        private void HandleAndroidButtons()
        {
            // Handle back button
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Time.time - lastBackButtonTime > backButtonCooldown)
                {
                    lastBackButtonTime = Time.time;
                    OnBackButtonPressed?.Invoke();
                    TriggerHapticFeedback(MobileInputManager.HapticIntensity.Light);
                }
            }
            
            // Handle menu button
            if (Input.GetKeyDown(KeyCode.Menu))
            {
                OnMenuButtonPressed?.Invoke();
            }
            
            // Handle volume buttons
            if (Input.GetKeyDown(KeyCode.VolumeUp))
            {
                OnVolumeUpPressed?.Invoke();
            }
            
            if (Input.GetKeyDown(KeyCode.VolumeDown))
            {
                OnVolumeDownPressed?.Invoke();
            }
        }
        
        public void TriggerHapticFeedback(MobileInputManager.HapticIntensity intensity)
        {
            if (!enableVibration || !vibratorSupported) return;
            
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrationEffectSupported)
                {
                    TriggerVibrationEffect(intensity);
                }
                else
                {
                    TriggerLegacyVibration(intensity);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to trigger vibration: {e.Message}");
            }
#endif
        }
        
#if UNITY_ANDROID && !UNITY_EDITOR
        private void TriggerVibrationEffect(MobileInputManager.HapticIntensity intensity)
        {
            using (AndroidJavaClass vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
            {
                AndroidJavaObject effect = null;
                
                switch (intensity)
                {
                    case MobileInputManager.HapticIntensity.Light:
                        effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 50L, 100);
                        break;
                        
                    case MobileInputManager.HapticIntensity.Medium:
                        effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 100L, 150);
                        break;
                        
                    case MobileInputManager.HapticIntensity.Heavy:
                        effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", 150L, 255);
                        break;
                }
                
                if (effect != null)
                {
                    vibrator.Call("vibrate", effect);
                    effect.Dispose();
                }
            }
        }
        
        private void TriggerLegacyVibration(MobileInputManager.HapticIntensity intensity)
        {
            long duration = intensity switch
            {
                MobileInputManager.HapticIntensity.Light => 50L,
                MobileInputManager.HapticIntensity.Medium => 100L,
                MobileInputManager.HapticIntensity.Heavy => 150L,
                _ => 50L
            };
            
            vibrator.Call("vibrate", duration);
        }
#endif
        
        public void TriggerCustomVibration(string patternName)
        {
            if (!enableVibration || !vibratorSupported) return;
            
            var pattern = System.Array.Find(customPatterns, p => p.name == patternName);
            if (pattern == null || pattern.pattern == null || pattern.pattern.Length == 0)
            {
                Debug.LogWarning($"Vibration pattern '{patternName}' not found or invalid");
                return;
            }
            
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (vibrationEffectSupported)
                {
                    using (AndroidJavaClass vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    {
                        AndroidJavaObject effect = vibrationEffectClass.CallStatic<AndroidJavaObject>(
                            "createWaveform", pattern.pattern, pattern.repeat);
                        
                        vibrator.Call("vibrate", effect);
                        effect.Dispose();
                    }
                }
                else
                {
                    vibrator.Call("vibrate", pattern.pattern, pattern.repeat);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to trigger custom vibration: {e.Message}");
            }
#endif
        }
        
        public void StopVibration()
        {
            if (!vibratorSupported) return;
            
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                vibrator.Call("cancel");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to stop vibration: {e.Message}");
            }
#endif
        }
        
        public bool IsVibratorSupported()
        {
            return vibratorSupported;
        }
        
        public bool IsVibrationEffectSupported()
        {
            return vibrationEffectSupported;
        }
        
        public void SetVibrationEnabled(bool enabled)
        {
            enableVibration = enabled;
        }
        
        public void SetBackButtonHandling(bool enabled)
        {
            handleBackButton = enabled;
        }
        
        public void SetBackButtonCooldown(float cooldown)
        {
            backButtonCooldown = Mathf.Max(0f, cooldown);
        }
        
        public void AddCustomVibrationPattern(string name, long[] pattern, int repeat = -1)
        {
            if (string.IsNullOrEmpty(name) || pattern == null || pattern.Length == 0)
            {
                Debug.LogWarning("Invalid vibration pattern parameters");
                return;
            }
            
            // Check if pattern already exists
            for (int i = 0; i < customPatterns.Length; i++)
            {
                if (customPatterns[i].name == name)
                {
                    customPatterns[i].pattern = pattern;
                    customPatterns[i].repeat = repeat;
                    return;
                }
            }
            
            // Add new pattern
            var newPattern = new VibrationPattern
            {
                name = name,
                pattern = pattern,
                repeat = repeat
            };
            
            var newPatterns = new VibrationPattern[customPatterns.Length + 1];
            System.Array.Copy(customPatterns, newPatterns, customPatterns.Length);
            newPatterns[customPatterns.Length] = newPattern;
            customPatterns = newPatterns;
        }
        
        public string[] GetAvailablePatterns()
        {
            var names = new string[customPatterns.Length];
            for (int i = 0; i < customPatterns.Length; i++)
            {
                names[i] = customPatterns[i].name;
            }
            return names;
        }
        
        // Android-specific utility methods
        public string GetDeviceInfo()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (AndroidJavaClass buildClass = new AndroidJavaClass("android.os.Build"))
            {
                string manufacturer = buildClass.GetStatic<string>("MANUFACTURER");
                string model = buildClass.GetStatic<string>("MODEL");
                string version = buildClass.GetStatic<string>("VERSION").GetStatic<string>("RELEASE");
                int apiLevel = GetAndroidAPILevel();
                
                return $"{manufacturer} {model} (Android {version}, API {apiLevel})";
            }
#else
            return "Android Device (Editor)";
#endif
        }
        
        public bool HasNavigationBar()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaObject resources = currentActivity.Call<AndroidJavaObject>("getResources"))
                {
                    int resourceId = resources.Call<int>("getIdentifier", "navigation_bar_height", "dimen", "android");
                    return resourceId > 0;
                }
            }
            catch (System.Exception)
            {
                return false;
            }
#else
            return false;
#endif
        }
        
        public int GetNavigationBarHeight()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaObject resources = currentActivity.Call<AndroidJavaObject>("getResources"))
                {
                    int resourceId = resources.Call<int>("getIdentifier", "navigation_bar_height", "dimen", "android");
                    if (resourceId > 0)
                    {
                        return resources.Call<int>("getDimensionPixelSize", resourceId);
                    }
                }
            }
            catch (System.Exception)
            {
                // Fall through to return 0
            }
#endif
            return 0;
        }
    }
}