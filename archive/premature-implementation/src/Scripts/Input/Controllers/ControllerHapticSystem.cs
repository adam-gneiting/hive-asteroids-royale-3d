using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroids.Input.Controllers
{
    /// <summary>
    /// Advanced haptic feedback system for mobile controllers
    /// Supports various haptic patterns and platform-specific implementations
    /// </summary>
    public class ControllerHapticSystem : MonoBehaviour
    {
        [Header("Haptic Configuration")]
        [SerializeField] private bool hapticEnabled = true;
        [SerializeField] private float globalHapticIntensity = 1.0f;
        [SerializeField] private int maxConcurrentHaptics = 3;
        [SerializeField] private bool adaptToController = true;

        [Header("Pattern Settings")]
        [SerializeField] private HapticPatternLibrary patternLibrary;
        [SerializeField] private float patternBlendTime = 0.1f;
        [SerializeField] private bool enablePatternQueuing = true;

        [Header("Performance")]
        [SerializeField] private float minHapticInterval = 0.05f; // 20 FPS max
        [SerializeField] private bool enableBatching = true;
        [SerializeField] private int batchSize = 4;

        // Events
        public event Action<GameEvent, float> OnHapticTriggered;
        public event Action<string> OnHapticError;

        // State management
        private Dictionary<string, ControllerHapticCapabilities> controllerCapabilities;
        private Dictionary<GameEvent, HapticPattern> eventPatterns;
        private Queue<HapticCommand> hapticQueue;
        private List<ActiveHapticEffect> activeEffects;
        private Dictionary<HapticMotor, float> currentMotorStates;

        // Timing and performance
        private float lastHapticTime;
        private CoroutineHandle hapticProcessingCoroutine;
        private bool isProcessing = false;

        // Platform-specific implementations
        private IPlatformHapticProvider hapticProvider;

        private void Awake()
        {
            InitializeHapticSystem();
        }

        private void Start()
        {
            StartHapticProcessing();

            // Subscribe to controller events
            var controllerManager = FindObjectOfType<MobileControllerManager>();
            if (controllerManager != null)
            {
                controllerManager.OnControllerConnected += OnControllerConnected;
                controllerManager.OnControllerDisconnected += OnControllerDisconnected;
            }
        }

        private void OnDestroy()
        {
            StopHapticProcessing();
        }

        /// <summary>
        /// Initialize the haptic feedback system
        /// </summary>
        private void InitializeHapticSystem()
        {
            controllerCapabilities = new Dictionary<string, ControllerHapticCapabilities>();
            eventPatterns = new Dictionary<GameEvent, HapticPattern>();
            hapticQueue = new Queue<HapticCommand>();
            activeEffects = new List<ActiveHapticEffect>();
            currentMotorStates = new Dictionary<HapticMotor, float>();

            // Initialize motor states
            foreach (HapticMotor motor in Enum.GetValues(typeof(HapticMotor)))
            {
                currentMotorStates[motor] = 0.0f;
            }

            // Create platform-specific haptic provider
            hapticProvider = CreateHapticProvider();

            // Initialize default patterns
            CreateDefaultHapticPatterns();
        }

        /// <summary>
        /// Create platform-specific haptic provider
        /// </summary>
        private IPlatformHapticProvider CreateHapticProvider()
        {
#if UNITY_IOS
            return new iOSHapticProvider();
#elif UNITY_ANDROID
            return new AndroidHapticProvider();
#elif UNITY_STANDALONE_WIN
            return new WindowsHapticProvider();
#else
            return new GenericHapticProvider();
#endif
        }

        /// <summary>
        /// Create default haptic patterns for game events
        /// </summary>
        private void CreateDefaultHapticPatterns()
        {
            // Weapon fire - sharp, quick pulse
            eventPatterns[GameEvent.WeaponFire] = new HapticPattern
            {
                name = "WeaponFire",
                leftMotorIntensity = 0.3f,
                rightMotorIntensity = 0.8f,
                duration = 100,
                fadeInTime = 0,
                fadeOutTime = 50,
                repeatCount = 1,
                patternType = HapticPatternType.Impact,
                waveform = HapticWaveform.Sharp
            };

            // Hit feedback - strong impact
            eventPatterns[GameEvent.Hit] = new HapticPattern
            {
                name = "Hit",
                leftMotorIntensity = 0.8f,
                rightMotorIntensity = 0.8f,
                duration = 200,
                fadeInTime = 0,
                fadeOutTime = 100,
                repeatCount = 1,
                patternType = HapticPatternType.Pulse,
                waveform = HapticWaveform.Heavy
            };

            // Shield activation - sustained vibration
            eventPatterns[GameEvent.Shield] = new HapticPattern
            {
                name = "Shield",
                leftMotorIntensity = 0.5f,
                rightMotorIntensity = 0.2f,
                duration = 300,
                fadeInTime = 50,
                fadeOutTime = 100,
                repeatCount = 1,
                patternType = HapticPatternType.Constant,
                waveform = HapticWaveform.Smooth
            };

            // Boost activation - ramping vibration
            eventPatterns[GameEvent.Boost] = new HapticPattern
            {
                name = "Boost",
                leftMotorIntensity = 0.6f,
                rightMotorIntensity = 0.6f,
                duration = 500,
                fadeInTime = 100,
                fadeOutTime = 200,
                repeatCount = 1,
                patternType = HapticPatternType.Ramp,
                waveform = HapticWaveform.Rumble
            };

            // Explosion - intense, dramatic feedback
            eventPatterns[GameEvent.Explosion] = new HapticPattern
            {
                name = "Explosion",
                leftMotorIntensity = 1.0f,
                rightMotorIntensity = 1.0f,
                duration = 400,
                fadeInTime = 0,
                fadeOutTime = 300,
                repeatCount = 1,
                patternType = HapticPatternType.Impact,
                waveform = HapticWaveform.Chaos
            };

            // Collision - variable intensity based on impact
            eventPatterns[GameEvent.Collision] = new HapticPattern
            {
                name = "Collision",
                leftMotorIntensity = 0.4f,
                rightMotorIntensity = 0.4f,
                duration = 150,
                fadeInTime = 0,
                fadeOutTime = 75,
                repeatCount = 1,
                patternType = HapticPatternType.Impact,
                waveform = HapticWaveform.Sharp
            };

            // Low health warning - pulsing pattern
            eventPatterns[GameEvent.LowHealth] = new HapticPattern
            {
                name = "LowHealth",
                leftMotorIntensity = 0.3f,
                rightMotorIntensity = 0.3f,
                duration = 200,
                fadeInTime = 20,
                fadeOutTime = 50,
                repeatCount = 2,
                patternType = HapticPatternType.Pulse,
                waveform = HapticWaveform.Heartbeat,
                repeatInterval = 100
            };

            // Power-up - positive, energetic feedback
            eventPatterns[GameEvent.PowerUp] = new HapticPattern
            {
                name = "PowerUp",
                leftMotorIntensity = 0.4f,
                rightMotorIntensity = 0.6f,
                duration = 250,
                fadeInTime = 50,
                fadeOutTime = 100,
                repeatCount = 1,
                patternType = HapticPatternType.Ramp,
                waveform = HapticWaveform.Smooth
            };

            // Achievement - celebratory pattern
            eventPatterns[GameEvent.Achievement] = new HapticPattern
            {
                name = "Achievement",
                leftMotorIntensity = 0.7f,
                rightMotorIntensity = 0.7f,
                duration = 300,
                fadeInTime = 30,
                fadeOutTime = 100,
                repeatCount = 3,
                patternType = HapticPatternType.Pulse,
                waveform = HapticWaveform.Celebration,
                repeatInterval = 80
            };

            // Menu selection - subtle feedback
            eventPatterns[GameEvent.MenuSelect] = new HapticPattern
            {
                name = "MenuSelect",
                leftMotorIntensity = 0.2f,
                rightMotorIntensity = 0.2f,
                duration = 50,
                fadeInTime = 0,
                fadeOutTime = 25,
                repeatCount = 1,
                patternType = HapticPatternType.Impact,
                waveform = HapticWaveform.Tick
            };
        }

        /// <summary>
        /// Handle controller connection
        /// </summary>
        private void OnControllerConnected(DetectedController controller)
        {
            if (controller.hapticSupported && controller.profile?.hapticCapabilities != null)
            {
                var capabilities = new ControllerHapticCapabilities
                {
                    controllerId = controller.deviceId,
                    hasLeftMotor = controller.profile.hapticCapabilities.hasLeftMotor,
                    hasRightMotor = controller.profile.hapticCapabilities.hasRightMotor,
                    supportsVariableIntensity = controller.profile.hapticCapabilities.supportsVariableIntensity,
                    maxFrequency = controller.profile.hapticCapabilities.maxFrequency,
                    latency = controller.profile.hapticCapabilities.latency,
                    controllerType = controller.controllerType
                };

                controllerCapabilities[controller.deviceId] = capabilities;

                // Adapt patterns for controller capabilities
                if (adaptToController)
                {
                    AdaptPatternsForController(capabilities);
                }

                Debug.Log($"Haptic capabilities registered for controller: {controller.deviceName}");
            }
        }

        /// <summary>
        /// Handle controller disconnection
        /// </summary>
        private void OnControllerDisconnected(string controllerId)
        {
            if (controllerCapabilities.ContainsKey(controllerId))
            {
                controllerCapabilities.Remove(controllerId);

                // Stop any active effects for this controller
                StopAllHapticsForController(controllerId);
            }
        }

        /// <summary>
        /// Adapt haptic patterns for specific controller capabilities
        /// </summary>
        private void AdaptPatternsForController(ControllerHapticCapabilities capabilities)
        {
            foreach (var pattern in eventPatterns.Values)
            {
                // Adjust for single motor controllers
                if (!capabilities.hasLeftMotor && capabilities.hasRightMotor)
                {
                    pattern.rightMotorIntensity = Mathf.Max(pattern.leftMotorIntensity, pattern.rightMotorIntensity);
                    pattern.leftMotorIntensity = 0.0f;
                }
                else if (capabilities.hasLeftMotor && !capabilities.hasRightMotor)
                {
                    pattern.leftMotorIntensity = Mathf.Max(pattern.leftMotorIntensity, pattern.rightMotorIntensity);
                    pattern.rightMotorIntensity = 0.0f;
                }

                // Adjust for variable intensity support
                if (!capabilities.supportsVariableIntensity)
                {
                    pattern.leftMotorIntensity = pattern.leftMotorIntensity > 0.5f ? 1.0f : 0.0f;
                    pattern.rightMotorIntensity = pattern.rightMotorIntensity > 0.5f ? 1.0f : 0.0f;
                }

                // Adjust for frequency limitations
                if (capabilities.maxFrequency < 200.0f && pattern.patternType == HapticPatternType.Pulse)
                {
                    pattern.patternType = HapticPatternType.Constant;
                }
            }
        }

        /// <summary>
        /// Trigger haptic feedback for a game event
        /// </summary>
        public void TriggerHapticFeedback(GameEvent gameEvent, float intensity = 1.0f, string controllerId = null)
        {
            if (!hapticEnabled || !HasHapticCapableController())
                return;

            // Check minimum interval
            if (Time.time - lastHapticTime < minHapticInterval)
                return;

            if (!eventPatterns.ContainsKey(gameEvent))
            {
                Debug.LogWarning($"No haptic pattern defined for game event: {gameEvent}");
                return;
            }

            var pattern = eventPatterns[gameEvent];
            var command = CreateHapticCommand(pattern, intensity, controllerId);

            if (enablePatternQueuing)
            {
                hapticQueue.Enqueue(command);
            }
            else
            {
                ExecuteHapticCommand(command);
            }

            lastHapticTime = Time.time;
            OnHapticTriggered?.Invoke(gameEvent, intensity);
        }

        /// <summary>
        /// Trigger custom haptic pattern
        /// </summary>
        public void TriggerCustomHaptic(HapticPattern pattern, float intensity = 1.0f, string controllerId = null)
        {
            if (!hapticEnabled || !HasHapticCapableController())
                return;

            var command = CreateHapticCommand(pattern, intensity, controllerId);
            ExecuteHapticCommand(command);
        }

        /// <summary>
        /// Create haptic command from pattern
        /// </summary>
        private HapticCommand CreateHapticCommand(HapticPattern pattern, float intensity, string controllerId)
        {
            var scaledPattern = ScaleHapticPattern(pattern, globalHapticIntensity * intensity);

            return new HapticCommand
            {
                pattern = scaledPattern,
                controllerId = controllerId,
                startTime = Time.time,
                priority = GetEventPriority(pattern.name),
                id = System.Guid.NewGuid().ToString()
            };
        }

        /// <summary>
        /// Scale haptic pattern by intensity factor
        /// </summary>
        private HapticPattern ScaleHapticPattern(HapticPattern pattern, float scale)
        {
            return new HapticPattern
            {
                name = pattern.name,
                leftMotorIntensity = Mathf.Clamp01(pattern.leftMotorIntensity * scale),
                rightMotorIntensity = Mathf.Clamp01(pattern.rightMotorIntensity * scale),
                duration = pattern.duration,
                fadeInTime = pattern.fadeInTime,
                fadeOutTime = pattern.fadeOutTime,
                repeatCount = pattern.repeatCount,
                repeatInterval = pattern.repeatInterval,
                patternType = pattern.patternType,
                waveform = pattern.waveform
            };
        }

        /// <summary>
        /// Execute haptic command
        /// </summary>
        private void ExecuteHapticCommand(HapticCommand command)
        {
            // Check if we have room for more concurrent effects
            if (activeEffects.Count >= maxConcurrentHaptics)
            {
                // Remove lowest priority effect
                var lowestPriority = activeEffects.OrderBy(e => e.priority).First();
                StopHapticEffect(lowestPriority.id);
            }

            // Create active effect
            var activeEffect = new ActiveHapticEffect
            {
                id = command.id,
                pattern = command.pattern,
                controllerId = command.controllerId,
                startTime = command.startTime,
                priority = command.priority,
                isActive = true
            };

            activeEffects.Add(activeEffect);

            // Start the haptic effect
            StartCoroutine(ProcessHapticEffect(activeEffect));
        }

        /// <summary>
        /// Process individual haptic effect
        /// </summary>
        private IEnumerator ProcessHapticEffect(ActiveHapticEffect effect)
        {
            var pattern = effect.pattern;
            var totalDuration = pattern.duration / 1000.0f; // Convert to seconds
            var fadeInDuration = pattern.fadeInTime / 1000.0f;
            var fadeOutDuration = pattern.fadeOutTime / 1000.0f;
            var sustainDuration = totalDuration - fadeInDuration - fadeOutDuration;

            for (int repeat = 0; repeat < pattern.repeatCount && effect.isActive; repeat++)
            {
                if (repeat > 0 && pattern.repeatInterval > 0)
                {
                    yield return new WaitForSeconds(pattern.repeatInterval / 1000.0f);
                }

                var startTime = Time.time;

                while (Time.time - startTime < totalDuration && effect.isActive)
                {
                    var elapsed = Time.time - startTime;
                    var intensity = CalculateIntensityAtTime(pattern, elapsed, fadeInDuration, sustainDuration, fadeOutDuration);

                    // Apply haptic to controllers
                    ApplyHapticToControllers(effect.controllerId, pattern, intensity);

                    yield return null;
                }
            }

            // Clean up
            StopHapticEffect(effect.id);
        }

        /// <summary>
        /// Calculate intensity at specific time in pattern
        /// </summary>
        private float CalculateIntensityAtTime(HapticPattern pattern, float elapsed, float fadeIn, float sustain, float fadeOut)
        {
            var totalFadeIn = fadeIn;
            var totalSustain = totalFadeIn + sustain;

            if (elapsed <= totalFadeIn)
            {
                // Fade in phase
                return elapsed / totalFadeIn;
            }
            else if (elapsed <= totalSustain)
            {
                // Sustain phase
                return ApplyWaveform(pattern.waveform, elapsed - totalFadeIn, sustain);
            }
            else
            {
                // Fade out phase
                var fadeOutProgress = (elapsed - totalSustain) / fadeOut;
                var baseIntensity = ApplyWaveform(pattern.waveform, sustain, sustain);
                return baseIntensity * (1.0f - fadeOutProgress);
            }
        }

        /// <summary>
        /// Apply waveform to base intensity
        /// </summary>
        private float ApplyWaveform(HapticWaveform waveform, float time, float duration)
        {
            switch (waveform)
            {
                case HapticWaveform.Constant:
                    return 1.0f;

                case HapticWaveform.Sine:
                    return 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * time * 5); // 5 Hz

                case HapticWaveform.Square:
                    return Mathf.Sin(2 * Mathf.PI * time * 3) > 0 ? 1.0f : 0.0f; // 3 Hz

                case HapticWaveform.Sawtooth:
                    return (time * 4) % 1.0f; // 4 Hz

                case HapticWaveform.Heartbeat:
                    var heartRate = 1.2f; // 1.2 Hz (72 BPM)
                    var beat = (time * heartRate) % 1.0f;
                    return beat < 0.1f ? 1.0f : (beat < 0.3f ? 0.5f : 0.1f);

                case HapticWaveform.Rumble:
                    return 0.7f + 0.3f * Mathf.PerlinNoise(time * 10, 0);

                case HapticWaveform.Sharp:
                    return 1.0f;

                case HapticWaveform.Smooth:
                    return Mathf.SmoothStep(0, 1, (time % 0.5f) * 2);

                case HapticWaveform.Heavy:
                    return 1.0f;

                case HapticWaveform.Tick:
                    return time < 0.05f ? 1.0f : 0.0f;

                case HapticWaveform.Celebration:
                    return 0.8f + 0.2f * Mathf.Sin(2 * Mathf.PI * time * 8);

                case HapticWaveform.Chaos:
                    return UnityEngine.Random.Range(0.5f, 1.0f);

                default:
                    return 1.0f;
            }
        }

        /// <summary>
        /// Apply haptic to controllers
        /// </summary>
        private void ApplyHapticToControllers(string targetControllerId, HapticPattern pattern, float intensity)
        {
            var leftIntensity = pattern.leftMotorIntensity * intensity;
            var rightIntensity = pattern.rightMotorIntensity * intensity;

            if (string.IsNullOrEmpty(targetControllerId))
            {
                // Apply to all capable controllers
                foreach (var capabilities in controllerCapabilities.Values)
                {
                    ApplyHapticToController(capabilities.controllerId, leftIntensity, rightIntensity, capabilities);
                }
            }
            else if (controllerCapabilities.ContainsKey(targetControllerId))
            {
                // Apply to specific controller
                var capabilities = controllerCapabilities[targetControllerId];
                ApplyHapticToController(targetControllerId, leftIntensity, rightIntensity, capabilities);
            }
        }

        /// <summary>
        /// Apply haptic to specific controller
        /// </summary>
        private void ApplyHapticToController(string controllerId, float leftIntensity, float rightIntensity, ControllerHapticCapabilities capabilities)
        {
            // Clamp intensities based on capabilities
            if (!capabilities.hasLeftMotor) leftIntensity = 0.0f;
            if (!capabilities.hasRightMotor) rightIntensity = 0.0f;

            // Apply through platform provider
            hapticProvider.SetMotorIntensities(controllerId, leftIntensity, rightIntensity);

            // Update current motor states
            currentMotorStates[HapticMotor.Left] = leftIntensity;
            currentMotorStates[HapticMotor.Right] = rightIntensity;
        }

        /// <summary>
        /// Start haptic processing coroutine
        /// </summary>
        private void StartHapticProcessing()
        {
            if (!isProcessing)
            {
                hapticProcessingCoroutine = StartCoroutine(ProcessHapticQueue());
                isProcessing = true;
            }
        }

        /// <summary>
        /// Stop haptic processing
        /// </summary>
        private void StopHapticProcessing()
        {
            if (isProcessing)
            {
                StopCoroutine(hapticProcessingCoroutine);
                isProcessing = false;
            }
        }

        /// <summary>
        /// Process haptic queue
        /// </summary>
        private IEnumerator ProcessHapticQueue()
        {
            while (true)
            {
                if (enablePatternQueuing && hapticQueue.Count > 0)
                {
                    var batchCount = enableBatching ? Mathf.Min(batchSize, hapticQueue.Count) : 1;

                    for (int i = 0; i < batchCount; i++)
                    {
                        var command = hapticQueue.Dequeue();
                        ExecuteHapticCommand(command);
                    }
                }

                yield return new WaitForSeconds(0.05f); // 20 FPS processing
            }
        }

        /// <summary>
        /// Stop specific haptic effect
        /// </summary>
        private void StopHapticEffect(string effectId)
        {
            var effect = activeEffects.FirstOrDefault(e => e.id == effectId);
            if (effect != null)
            {
                effect.isActive = false;
                activeEffects.Remove(effect);
            }
        }

        /// <summary>
        /// Stop all haptics for specific controller
        /// </summary>
        private void StopAllHapticsForController(string controllerId)
        {
            var effectsToStop = activeEffects.Where(e => e.controllerId == controllerId).ToList();
            foreach (var effect in effectsToStop)
            {
                StopHapticEffect(effect.id);
            }

            // Reset motor states
            if (controllerCapabilities.ContainsKey(controllerId))
            {
                hapticProvider.SetMotorIntensities(controllerId, 0.0f, 0.0f);
            }
        }

        /// <summary>
        /// Check if any connected controller has haptic capabilities
        /// </summary>
        private bool HasHapticCapableController()
        {
            return controllerCapabilities.Count > 0;
        }

        /// <summary>
        /// Get priority for haptic event
        /// </summary>
        private int GetEventPriority(string eventName)
        {
            switch (eventName)
            {
                case "Explosion":
                case "Hit":
                    return 10; // Highest priority
                case "WeaponFire":
                case "Collision":
                    return 8;
                case "Shield":
                case "Boost":
                    return 6;
                case "PowerUp":
                case "Achievement":
                    return 4;
                case "LowHealth":
                    return 3;
                case "MenuSelect":
                    return 1; // Lowest priority
                default:
                    return 5; // Medium priority
            }
        }

        // Public API methods
        public void SetHapticEnabled(bool enabled)
        {
            hapticEnabled = enabled;
            if (!enabled)
            {
                StopAllHaptics();
            }
        }

        public void SetGlobalIntensity(float intensity)
        {
            globalHapticIntensity = Mathf.Clamp01(intensity);
        }

        public void StopAllHaptics()
        {
            foreach (var effect in activeEffects.ToList())
            {
                StopHapticEffect(effect.id);
            }

            hapticQueue.Clear();

            // Reset all motor states
            foreach (var controllerId in controllerCapabilities.Keys)
            {
                hapticProvider.SetMotorIntensities(controllerId, 0.0f, 0.0f);
            }
        }

        public bool IsHapticEnabled()
        {
            return hapticEnabled;
        }

        public float GetGlobalIntensity()
        {
            return globalHapticIntensity;
        }

        public int GetActiveEffectCount()
        {
            return activeEffects.Count;
        }

        public List<string> GetConnectedHapticControllers()
        {
            return controllerCapabilities.Keys.ToList();
        }
    }

    // Supporting classes and interfaces
    public interface IPlatformHapticProvider
    {
        void SetMotorIntensities(string controllerId, float leftIntensity, float rightIntensity);
        bool IsControllerSupported(string controllerId);
        void Initialize();
        void Cleanup();
    }

    // Platform-specific implementations (simplified)
    public class iOSHapticProvider : IPlatformHapticProvider
    {
        public void SetMotorIntensities(string controllerId, float leftIntensity, float rightIntensity)
        {
            // iOS Game Controller framework implementation
        }

        public bool IsControllerSupported(string controllerId) => true;
        public void Initialize() { }
        public void Cleanup() { }
    }

    public class AndroidHapticProvider : IPlatformHapticProvider
    {
        public void SetMotorIntensities(string controllerId, float leftIntensity, float rightIntensity)
        {
            // Android HID/Vibrator implementation
        }

        public bool IsControllerSupported(string controllerId) => true;
        public void Initialize() { }
        public void Cleanup() { }
    }

    public class WindowsHapticProvider : IPlatformHapticProvider
    {
        public void SetMotorIntensities(string controllerId, float leftIntensity, float rightIntensity)
        {
            // XInput implementation
        }

        public bool IsControllerSupported(string controllerId) => true;
        public void Initialize() { }
        public void Cleanup() { }
    }

    public class GenericHapticProvider : IPlatformHapticProvider
    {
        public void SetMotorIntensities(string controllerId, float leftIntensity, float rightIntensity)
        {
            // Generic implementation
        }

        public bool IsControllerSupported(string controllerId) => false;
        public void Initialize() { }
        public void Cleanup() { }
    }

    // Supporting enums and data structures
    public enum HapticMotor
    {
        Left, Right
    }

    public enum HapticPatternType
    {
        Constant, Pulse, Ramp, Custom, Impact, Rumble
    }

    public enum HapticWaveform
    {
        Constant, Sine, Square, Sawtooth, Heartbeat, Rumble,
        Sharp, Smooth, Heavy, Tick, Celebration, Chaos
    }

    [System.Serializable]
    public class HapticPattern
    {
        public string name;
        public float leftMotorIntensity;
        public float rightMotorIntensity;
        public int duration; // milliseconds
        public int fadeInTime;
        public int fadeOutTime;
        public int repeatCount = 1;
        public int repeatInterval = 0;
        public HapticPatternType patternType;
        public HapticWaveform waveform = HapticWaveform.Constant;
    }

    [System.Serializable]
    public class HapticCommand
    {
        public string id;
        public HapticPattern pattern;
        public string controllerId;
        public float startTime;
        public int priority;
    }

    [System.Serializable]
    public class ActiveHapticEffect
    {
        public string id;
        public HapticPattern pattern;
        public string controllerId;
        public float startTime;
        public int priority;
        public bool isActive;
    }

    [System.Serializable]
    public class ControllerHapticCapabilities
    {
        public string controllerId;
        public bool hasLeftMotor;
        public bool hasRightMotor;
        public bool supportsVariableIntensity;
        public float maxFrequency;
        public int latency;
        public ControllerType controllerType;
    }

    [System.Serializable]
    public class HapticPatternLibrary
    {
        public List<HapticPattern> patterns;
    }

    // Coroutine handle for Unity 2020+
    public struct CoroutineHandle
    {
        public Coroutine coroutine;

        public static implicit operator CoroutineHandle(Coroutine coroutine)
        {
            return new CoroutineHandle { coroutine = coroutine };
        }

        public static implicit operator Coroutine(CoroutineHandle handle)
        {
            return handle.coroutine;
        }
    }
}