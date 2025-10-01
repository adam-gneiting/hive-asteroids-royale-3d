using UnityEngine;
using System.Runtime.InteropServices;
using HiveAsteroids.Platform.Mobile;

namespace HiveAsteroids.Platform.iOS
{
    /// <summary>
    /// iOS-specific input handling including Taptic Engine and 3D Touch
    /// </summary>
    public class iOSInputManager : MonoBehaviour
    {
#if UNITY_IOS && !UNITY_EDITOR
        // Native iOS methods
        [DllImport("__Internal")]
        private static extern void _triggerImpactFeedback(int style);
        
        [DllImport("__Internal")]
        private static extern void _triggerSelectionFeedback();
        
        [DllImport("__Internal")]
        private static extern void _triggerNotificationFeedback(int type);
        
        [DllImport("__Internal")]
        private static extern bool _isHapticFeedbackSupported();
        
        [DllImport("__Internal")]
        private static extern bool _is3DTouchSupported();
        
        [DllImport("__Internal")]
        private static extern float _get3DTouchForce();
        
        [DllImport("__Internal")]
        private static extern void _enableMotionUpdates();
        
        [DllImport("__Internal")]
        private static extern void _disableMotionUpdates();
        
        [DllImport("__Internal")]
        private static extern Vector3 _getDeviceMotion();
        
        [DllImport("__Internal")]
        private static extern Vector3 _getGravity();
        
        [DllImport("__Internal")]
        private static extern Vector3 _getUserAcceleration();
#endif
        
        private MobileInputManager mobileInputManager;
        private bool hapticSupported;
        private bool force3DSupported;
        private bool motionEnabled;
        
        // 3D Touch settings
        [Header("3D Touch Settings")]
        [SerializeField] private float lightPressureThreshold = 0.2f;
        [SerializeField] private float deepPressureThreshold = 0.6f;
        [SerializeField] private bool enable3DTouch = true;
        
        // Motion settings
        [Header("Motion Settings")]
        [SerializeField] private bool enableMotionData = true;
        [SerializeField] private float motionUpdateRate = 60.0f;
        
        // Events
        public static event System.Action<float> On3DTouchForceChanged;
        public static event System.Action OnLightPress;
        public static event System.Action OnDeepPress;
        public static event System.Action<Vector3> OnDeviceMotionChanged;
        public static event System.Action<Vector3> OnGravityChanged;
        
        private float lastForceValue;
        private bool lightPressTriggered;
        private bool deepPressTriggered;
        
        public void Initialize(MobileInputManager manager)
        {
            mobileInputManager = manager;
            
#if UNITY_IOS && !UNITY_EDITOR
            hapticSupported = _isHapticFeedbackSupported();
            force3DSupported = _is3DTouchSupported();
            
            if (enableMotionData && motionUpdateRate > 0)
            {
                _enableMotionUpdates();
                motionEnabled = true;
                InvokeRepeating(nameof(UpdateMotionData), 0f, 1f / motionUpdateRate);
            }
#else
            hapticSupported = false;
            force3DSupported = false;
#endif
            
            Debug.Log($"iOS Input Manager initialized - Haptic: {hapticSupported}, 3D Touch: {force3DSupported}");
        }
        
        void OnDestroy()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (motionEnabled)
            {
                _disableMotionUpdates();
            }
#endif
        }
        
        void Update()
        {
            if (force3DSupported && enable3DTouch)
            {
                Update3DTouch();
            }
        }
        
        private void Update3DTouch()
        {
#if UNITY_IOS && !UNITY_EDITOR
            float currentForce = _get3DTouchForce();
            
            if (Mathf.Abs(currentForce - lastForceValue) > 0.01f)
            {
                On3DTouchForceChanged?.Invoke(currentForce);
                lastForceValue = currentForce;
                
                // Check pressure thresholds
                if (currentForce >= lightPressureThreshold && !lightPressTriggered)
                {
                    lightPressTriggered = true;
                    OnLightPress?.Invoke();
                    TriggerHapticFeedback(MobileInputManager.HapticIntensity.Light);
                }
                
                if (currentForce >= deepPressureThreshold && !deepPressTriggered)
                {
                    deepPressTriggered = true;
                    OnDeepPress?.Invoke();
                    TriggerHapticFeedback(MobileInputManager.HapticIntensity.Heavy);
                }
                
                // Reset triggers when pressure decreases
                if (currentForce < lightPressureThreshold)
                {
                    lightPressTriggered = false;
                    deepPressTriggered = false;
                }
            }
#endif
        }
        
        private void UpdateMotionData()
        {
#if UNITY_IOS && !UNITY_EDITOR
            Vector3 deviceMotion = _getDeviceMotion();
            Vector3 gravity = _getGravity();
            Vector3 userAcceleration = _getUserAcceleration();
            
            OnDeviceMotionChanged?.Invoke(deviceMotion);
            OnGravityChanged?.Invoke(gravity);
#endif
        }
        
        public void TriggerHapticFeedback(MobileInputManager.HapticIntensity intensity)
        {
            if (!hapticSupported) return;
            
#if UNITY_IOS && !UNITY_EDITOR
            switch (intensity)
            {
                case MobileInputManager.HapticIntensity.Light:
                    _triggerImpactFeedback(0); // UIImpactFeedbackStyleLight
                    break;
                    
                case MobileInputManager.HapticIntensity.Medium:
                    _triggerImpactFeedback(1); // UIImpactFeedbackStyleMedium
                    break;
                    
                case MobileInputManager.HapticIntensity.Heavy:
                    _triggerImpactFeedback(2); // UIImpactFeedbackStyleHeavy
                    break;
            }
#endif
        }
        
        public void TriggerSelectionFeedback()
        {
            if (!hapticSupported) return;
            
#if UNITY_IOS && !UNITY_EDITOR
            _triggerSelectionFeedback();
#endif
        }
        
        public void TriggerNotificationFeedback(NotificationType type)
        {
            if (!hapticSupported) return;
            
#if UNITY_IOS && !UNITY_EDITOR
            _triggerNotificationFeedback((int)type);
#endif
        }
        
        public enum NotificationType
        {
            Success = 0,
            Warning = 1,
            Error = 2
        }
        
        // Control Center and iOS-specific features
        public void RegisterForControlCenterCallbacks()
        {
            // Register for Control Center events
            // This would be implemented with native iOS code
        }
        
        public void SetupGameCenterIntegration()
        {
            // Setup Game Center leaderboards and achievements
            // This would integrate with Unity's Game Center plugin
        }
        
        public bool IsHapticSupported()
        {
            return hapticSupported;
        }
        
        public bool Is3DTouchSupported()
        {
            return force3DSupported;
        }
        
        public float GetCurrentForce()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return _get3DTouchForce();
#else
            return 0f;
#endif
        }
        
        public void Enable3DTouch(bool enabled)
        {
            enable3DTouch = enabled && force3DSupported;
        }
        
        public void EnableMotionData(bool enabled)
        {
            enableMotionData = enabled;
            
#if UNITY_IOS && !UNITY_EDITOR
            if (enabled && !motionEnabled)
            {
                _enableMotionUpdates();
                motionEnabled = true;
                InvokeRepeating(nameof(UpdateMotionData), 0f, 1f / motionUpdateRate);
            }
            else if (!enabled && motionEnabled)
            {
                _disableMotionUpdates();
                motionEnabled = false;
                CancelInvoke(nameof(UpdateMotionData));
            }
#endif
        }
        
        public void SetMotionUpdateRate(float rate)
        {
            motionUpdateRate = Mathf.Clamp(rate, 1f, 120f);
            
            if (motionEnabled)
            {
                CancelInvoke(nameof(UpdateMotionData));
                InvokeRepeating(nameof(UpdateMotionData), 0f, 1f / motionUpdateRate);
            }
        }
        
        public void Set3DTouchThresholds(float lightThreshold, float deepThreshold)
        {
            lightPressureThreshold = Mathf.Clamp01(lightThreshold);
            deepPressureThreshold = Mathf.Clamp01(deepThreshold);
            
            // Ensure deep threshold is higher than light threshold
            if (deepPressureThreshold <= lightPressureThreshold)
            {
                deepPressureThreshold = lightPressureThreshold + 0.1f;
            }
        }
    }
}