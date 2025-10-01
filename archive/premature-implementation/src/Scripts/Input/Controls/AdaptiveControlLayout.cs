using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Input.Controls
{
    /// <summary>
    /// Adaptive control layout system that adjusts to device and user preferences
    /// </summary>
    public class AdaptiveControlLayout : MonoBehaviour
    {
        [Header("Layout Configuration")]
        [SerializeField] private ControlScheme currentScheme = ControlScheme.Default;
        [SerializeField] private bool enableAccessibility = false;
        [SerializeField] private bool oneHandedMode = false;
        [SerializeField] private HandSide dominantHand = HandSide.Right;

        [Header("Device Adaptation")]
        [SerializeField] private float tabletThreshold = 7.0f; // inches
        [SerializeField] private float thumbReachBase = 3.5f; // inches
        [SerializeField] private bool adaptToSafeArea = true;

        // Control elements
        private Dictionary<ControlElement, ControlConfig> controlElements;
        private List<AdaptiveRegion> adaptiveRegions;

        // Device info
        private DeviceInfo deviceInfo;
        private AccessibilityConfig accessibilityConfig;
        private UserPreferences userPreferences;

        // Events
        public event System.Action<ControlLayout> OnLayoutChanged;

        private void Awake()
        {
            InitializeDeviceInfo();
            InitializeControlElements();
            CreateAdaptiveRegions();
        }

        private void Start()
        {
            AdaptLayout();
        }

        /// <summary>
        /// Initialize device information for adaptation
        /// </summary>
        private void InitializeDeviceInfo()
        {
            var screenSize = new Vector2(Screen.width, Screen.height);
            var screenDiagonal = CalculateScreenDiagonal(screenSize);

            deviceInfo = new DeviceInfo
            {
                screenSize = screenSize,
                screenDiagonal = screenDiagonal,
                dpi = Screen.dpi > 0 ? Screen.dpi : 300f,
                isTablet = screenDiagonal >= tabletThreshold,
                safeArea = GetSafeArea(),
                orientation = GetCurrentOrientation()
            };

            // Initialize accessibility config
            accessibilityConfig = new AccessibilityConfig
            {
                largeControls = false,
                highContrast = false,
                vibrationFeedback = true,
                audioFeedback = false,
                voiceOver = false,
                reduceMotion = false,
                colorBlindSupport = ColorBlindType.None
            };

            // Initialize user preferences
            userPreferences = LoadUserPreferences();
        }

        /// <summary>
        /// Initialize control elements with default positions
        /// </summary>
        private void InitializeControlElements()
        {
            controlElements = new Dictionary<ControlElement, ControlConfig>
            {
                [ControlElement.VirtualJoystick] = new ControlConfig
                {
                    position = new Vector2(Screen.width * 0.2f, Screen.height * 0.75f),
                    size = new Vector2(120, 120),
                    opacity = 0.8f,
                    isVisible = true,
                    isEnabled = true,
                    priority = 10
                },

                [ControlElement.ActionButton] = new ControlConfig
                {
                    position = new Vector2(Screen.width * 0.8f, Screen.height * 0.7f),
                    size = new Vector2(80, 80),
                    opacity = 0.9f,
                    isVisible = true,
                    isEnabled = true,
                    priority = 10
                },

                [ControlElement.SecondaryButton] = new ControlConfig
                {
                    position = new Vector2(Screen.width * 0.8f, Screen.height * 0.55f),
                    size = new Vector2(60, 60),
                    opacity = 0.8f,
                    isVisible = true,
                    isEnabled = true,
                    priority = 7
                },

                [ControlElement.SpecialButton] = new ControlConfig
                {
                    position = new Vector2(Screen.width * 0.9f, Screen.height * 0.8f),
                    size = new Vector2(50, 50),
                    opacity = 0.7f,
                    isVisible = true,
                    isEnabled = true,
                    priority = 5
                }
            };
        }

        /// <summary>
        /// Create adaptive regions for smart control placement
        /// </summary>
        private void CreateAdaptiveRegions()
        {
            adaptiveRegions = new List<AdaptiveRegion>();

            var thumbReach = CalculateThumbReach();

            // Left thumb region
            var leftThumbRegion = new AdaptiveRegion
            {
                area = new Rect(0, Screen.height - thumbReach, thumbReach * 2, thumbReach * 2),
                density = 0.8f,
                priority = 10,
                contextualActions = new List<UserAction> { UserAction.Move, UserAction.Shield }
            };

            // Right thumb region
            var rightThumbRegion = new AdaptiveRegion
            {
                area = new Rect(Screen.width - thumbReach * 2, Screen.height - thumbReach, thumbReach * 2, thumbReach * 2),
                density = 0.8f,
                priority = 10,
                contextualActions = new List<UserAction> { UserAction.Fire, UserAction.Boost }
            };

            // Central gesture region
            var centralRegion = new AdaptiveRegion
            {
                area = new Rect(Screen.width * 0.3f, Screen.height * 0.3f, Screen.width * 0.4f, Screen.height * 0.4f),
                density = 0.2f,
                priority = 1,
                contextualActions = new List<UserAction> { UserAction.SpecialAttack, UserAction.Dodge }
            };

            adaptiveRegions.Add(leftThumbRegion);
            adaptiveRegions.Add(rightThumbRegion);
            adaptiveRegions.Add(centralRegion);
        }

        /// <summary>
        /// Main layout adaptation function
        /// </summary>
        public void AdaptLayout()
        {
            var layout = new ControlLayout
            {
                scheme = currentScheme,
                elements = new Dictionary<ControlElement, ControlConfig>(controlElements),
                adaptiveRegions = adaptiveRegions,
                accessibility = accessibilityConfig
            };

            // Apply device-specific adaptations
            layout = AdaptForDevice(layout);

            // Apply user preference adaptations
            layout = AdaptForUser(layout);

            // Apply accessibility adaptations
            if (enableAccessibility)
            {
                layout = AdaptForAccessibility(layout);
            }

            // Apply orientation adaptations
            layout = AdaptForOrientation(layout);

            // Apply one-handed mode if enabled
            if (oneHandedMode)
            {
                layout = AdaptForOneHanded(layout);
            }

            // Validate and optimize layout
            layout = OptimizeLayout(layout);

            // Update control elements
            controlElements = layout.elements;

            // Notify listeners
            OnLayoutChanged?.Invoke(layout);
        }

        /// <summary>
        /// Adapt layout for specific device characteristics
        /// </summary>
        private ControlLayout AdaptForDevice(ControlLayout layout)
        {
            if (deviceInfo.isTablet)
            {
                // Scale up controls for tablet
                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    config.size *= 1.3f;
                    layout.elements[element] = config;
                }

                // Spread controls wider on tablets
                var joystickConfig = layout.elements[ControlElement.VirtualJoystick];
                joystickConfig.position = new Vector2(Screen.width * 0.15f, joystickConfig.position.y);
                layout.elements[ControlElement.VirtualJoystick] = joystickConfig;

                var actionConfig = layout.elements[ControlElement.ActionButton];
                actionConfig.position = new Vector2(Screen.width * 0.85f, actionConfig.position.y);
                layout.elements[ControlElement.ActionButton] = actionConfig;
            }
            else
            {
                // Optimize for thumb reach on phones
                var thumbReach = CalculateThumbReach();

                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    if (!IsInThumbReach(config.position, thumbReach))
                    {
                        config.position = AdjustForThumbReach(config.position, thumbReach);
                        layout.elements[element] = config;
                    }
                }
            }

            // Adjust for safe area
            if (adaptToSafeArea && deviceInfo.safeArea.HasValue)
            {
                layout = AdjustForSafeArea(layout, deviceInfo.safeArea.Value);
            }

            return layout;
        }

        /// <summary>
        /// Adapt layout for user preferences
        /// </summary>
        private ControlLayout AdaptForUser(ControlLayout layout)
        {
            if (userPreferences != null)
            {
                // Apply saved custom positions
                foreach (var customElement in userPreferences.customPositions)
                {
                    if (layout.elements.ContainsKey(customElement.Key))
                    {
                        var config = layout.elements[customElement.Key];
                        config.position = customElement.Value;
                        layout.elements[customElement.Key] = config;
                    }
                }

                // Apply opacity preferences
                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    config.opacity *= userPreferences.globalOpacity;
                    layout.elements[element] = config;
                }

                // Apply size scaling
                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    config.size *= userPreferences.sizeMultiplier;
                    layout.elements[element] = config;
                }
            }

            return layout;
        }

        /// <summary>
        /// Adapt layout for accessibility needs
        /// </summary>
        private ControlLayout AdaptForAccessibility(ControlLayout layout)
        {
            if (accessibilityConfig.largeControls)
            {
                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    config.size *= 1.5f;
                    layout.elements[element] = config;
                }
            }

            if (accessibilityConfig.highContrast)
            {
                // Apply high contrast styling (would be handled by UI system)
                foreach (var element in layout.elements.Keys.ToArray())
                {
                    var config = layout.elements[element];
                    config.opacity = 1.0f; // Full opacity for high contrast
                    layout.elements[element] = config;
                }
            }

            // Add haptic feedback configuration
            if (accessibilityConfig.vibrationFeedback)
            {
                // Configure enhanced haptics (would be handled by haptic system)
            }

            return layout;
        }

        /// <summary>
        /// Adapt layout for current orientation
        /// </summary>
        private ControlLayout AdaptForOrientation(ControlLayout layout)
        {
            var orientation = GetCurrentOrientation();

            switch (orientation)
            {
                case Orientation.Portrait:
                    layout = AdaptForPortrait(layout);
                    break;

                case Orientation.LandscapeLeft:
                case Orientation.LandscapeRight:
                    layout = AdaptForLandscape(layout);
                    break;
            }

            return layout;
        }

        /// <summary>
        /// Adapt for portrait orientation
        /// </summary>
        private ControlLayout AdaptForPortrait(ControlLayout layout)
        {
            // Position controls for vertical layout
            var joystickConfig = layout.elements[ControlElement.VirtualJoystick];
            joystickConfig.position = new Vector2(Screen.width * 0.2f, Screen.height * 0.75f);
            layout.elements[ControlElement.VirtualJoystick] = joystickConfig;

            var actionConfig = layout.elements[ControlElement.ActionButton];
            actionConfig.position = new Vector2(Screen.width * 0.8f, Screen.height * 0.7f);
            layout.elements[ControlElement.ActionButton] = actionConfig;

            // Stack secondary controls vertically
            var secondaryConfig = layout.elements[ControlElement.SecondaryButton];
            secondaryConfig.position = new Vector2(Screen.width * 0.8f, Screen.height * 0.55f);
            layout.elements[ControlElement.SecondaryButton] = secondaryConfig;

            return layout;
        }

        /// <summary>
        /// Adapt for landscape orientation
        /// </summary>
        private ControlLayout AdaptForLandscape(ControlLayout layout)
        {
            // Position controls for horizontal layout
            var joystickConfig = layout.elements[ControlElement.VirtualJoystick];
            joystickConfig.position = new Vector2(Screen.width * 0.15f, Screen.height * 0.7f);
            layout.elements[ControlElement.VirtualJoystick] = joystickConfig;

            var actionConfig = layout.elements[ControlElement.ActionButton];
            actionConfig.position = new Vector2(Screen.width * 0.85f, Screen.height * 0.7f);
            layout.elements[ControlElement.ActionButton] = actionConfig;

            // Arrange secondary controls horizontally
            var secondaryConfig = layout.elements[ControlElement.SecondaryButton];
            secondaryConfig.position = new Vector2(Screen.width * 0.75f, Screen.height * 0.5f);
            layout.elements[ControlElement.SecondaryButton] = secondaryConfig;

            return layout;
        }

        /// <summary>
        /// Adapt for one-handed play
        /// </summary>
        private ControlLayout AdaptForOneHanded(ControlLayout layout)
        {
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float targetSide = dominantHand == HandSide.Right ?
                screenCenter.x + (screenCenter.x * 0.3f) :
                screenCenter.x - (screenCenter.x * 0.3f);

            // Move controls to dominant side
            var joystickConfig = layout.elements[ControlElement.VirtualJoystick];
            var actionConfig = layout.elements[ControlElement.ActionButton];

            if (dominantHand == HandSide.Right)
            {
                joystickConfig.position = new Vector2(targetSide - 100, joystickConfig.position.y);
                actionConfig.position = new Vector2(targetSide + 50, actionConfig.position.y);
            }
            else
            {
                joystickConfig.position = new Vector2(targetSide + 100, joystickConfig.position.y);
                actionConfig.position = new Vector2(targetSide - 50, actionConfig.position.y);
            }

            layout.elements[ControlElement.VirtualJoystick] = joystickConfig;
            layout.elements[ControlElement.ActionButton] = actionConfig;

            // Hide less important controls to reduce clutter
            var specialConfig = layout.elements[ControlElement.SpecialButton];
            specialConfig.isVisible = false;
            layout.elements[ControlElement.SpecialButton] = specialConfig;

            return layout;
        }

        /// <summary>
        /// Optimize layout to prevent overlaps and ensure usability
        /// </summary>
        private ControlLayout OptimizeLayout(ControlLayout layout)
        {
            // Check for control overlaps and resolve them
            var elements = new List<ControlElement>(layout.elements.Keys);

            for (int i = 0; i < elements.Count; i++)
            {
                for (int j = i + 1; j < elements.Count; j++)
                {
                    var element1 = elements[i];
                    var element2 = elements[j];

                    if (ControlsOverlap(layout.elements[element1], layout.elements[element2]))
                    {
                        layout = ResolveOverlap(layout, element1, element2);
                    }
                }
            }

            // Ensure all controls are within screen bounds
            foreach (var element in layout.elements.Keys.ToArray())
            {
                var config = layout.elements[element];
                config.position = ClampToScreen(config.position, config.size);
                layout.elements[element] = config;
            }

            return layout;
        }

        /// <summary>
        /// Check if two controls overlap
        /// </summary>
        private bool ControlsOverlap(ControlConfig config1, ControlConfig config2)
        {
            var rect1 = new Rect(config1.position - config1.size * 0.5f, config1.size);
            var rect2 = new Rect(config2.position - config2.size * 0.5f, config2.size);

            return rect1.Overlaps(rect2);
        }

        /// <summary>
        /// Resolve overlap between two controls
        /// </summary>
        private ControlLayout ResolveOverlap(ControlLayout layout, ControlElement element1, ControlElement element2)
        {
            var config1 = layout.elements[element1];
            var config2 = layout.elements[element2];

            // Move lower priority element
            if (config1.priority > config2.priority)
            {
                config2.position = FindNearestNonOverlappingPosition(config2, layout);
                layout.elements[element2] = config2;
            }
            else
            {
                config1.position = FindNearestNonOverlappingPosition(config1, layout);
                layout.elements[element1] = config1;
            }

            return layout;
        }

        /// <summary>
        /// Find nearest position that doesn't overlap with other controls
        /// </summary>
        private Vector2 FindNearestNonOverlappingPosition(ControlConfig config, ControlLayout layout)
        {
            var originalPosition = config.position;
            var testRadius = 50f;
            var angleStep = 30f;

            for (float radius = testRadius; radius <= 200f; radius += testRadius)
            {
                for (float angle = 0; angle < 360f; angle += angleStep)
                {
                    var testPosition = originalPosition + new Vector2(
                        Mathf.Cos(angle * Mathf.Deg2Rad) * radius,
                        Mathf.Sin(angle * Mathf.Deg2Rad) * radius
                    );

                    var testConfig = config;
                    testConfig.position = testPosition;

                    bool overlaps = false;
                    foreach (var otherElement in layout.elements)
                    {
                        if (ControlsOverlap(testConfig, otherElement.Value))
                        {
                            overlaps = true;
                            break;
                        }
                    }

                    if (!overlaps && IsWithinScreen(testPosition, config.size))
                    {
                        return testPosition;
                    }
                }
            }

            return originalPosition; // Fallback to original position
        }

        // Helper methods
        private float CalculateScreenDiagonal(Vector2 screenSize)
        {
            var diagonal = Mathf.Sqrt(screenSize.x * screenSize.x + screenSize.y * screenSize.y);
            return diagonal / deviceInfo.dpi; // Convert to inches
        }

        private float CalculateThumbReach()
        {
            var screenDiagonal = deviceInfo.screenDiagonal;
            var reachFactor = Mathf.Clamp(screenDiagonal / 5.5f, 0.8f, 1.4f);
            return thumbReachBase * reachFactor * deviceInfo.dpi / 2.54f; // Convert to pixels
        }

        private bool IsInThumbReach(Vector2 position, float thumbReach)
        {
            var bottomLeft = new Vector2(0, Screen.height - thumbReach);
            var bottomRight = new Vector2(Screen.width - thumbReach, Screen.height - thumbReach);

            return Vector2.Distance(position, bottomLeft) <= thumbReach ||
                   Vector2.Distance(position, bottomRight) <= thumbReach;
        }

        private Vector2 AdjustForThumbReach(Vector2 position, float thumbReach)
        {
            // Move position to nearest thumb reach area
            var bottomLeft = new Vector2(thumbReach * 0.5f, Screen.height - thumbReach * 0.5f);
            var bottomRight = new Vector2(Screen.width - thumbReach * 0.5f, Screen.height - thumbReach * 0.5f);

            var distToLeft = Vector2.Distance(position, bottomLeft);
            var distToRight = Vector2.Distance(position, bottomRight);

            return distToLeft < distToRight ? bottomLeft : bottomRight;
        }

        private ControlLayout AdjustForSafeArea(ControlLayout layout, Rect safeArea)
        {
            foreach (var element in layout.elements.Keys.ToArray())
            {
                var config = layout.elements[element];

                // Ensure control is within safe area
                if (config.position.x < safeArea.xMin)
                    config.position = new Vector2(safeArea.xMin + config.size.x * 0.5f, config.position.y);
                if (config.position.x > safeArea.xMax)
                    config.position = new Vector2(safeArea.xMax - config.size.x * 0.5f, config.position.y);
                if (config.position.y < safeArea.yMin)
                    config.position = new Vector2(config.position.x, safeArea.yMin + config.size.y * 0.5f);
                if (config.position.y > safeArea.yMax)
                    config.position = new Vector2(config.position.x, safeArea.yMax - config.size.y * 0.5f);

                layout.elements[element] = config;
            }

            return layout;
        }

        private Vector2 ClampToScreen(Vector2 position, Vector2 size)
        {
            var halfSize = size * 0.5f;
            return new Vector2(
                Mathf.Clamp(position.x, halfSize.x, Screen.width - halfSize.x),
                Mathf.Clamp(position.y, halfSize.y, Screen.height - halfSize.y)
            );
        }

        private bool IsWithinScreen(Vector2 position, Vector2 size)
        {
            var halfSize = size * 0.5f;
            return position.x >= halfSize.x && position.x <= Screen.width - halfSize.x &&
                   position.y >= halfSize.y && position.y <= Screen.height - halfSize.y;
        }

        private Rect? GetSafeArea()
        {
            // Unity's Screen.safeArea for notch/safe area handling
            return Screen.safeArea;
        }

        private Orientation GetCurrentOrientation()
        {
            switch (Screen.orientation)
            {
                case ScreenOrientation.Portrait: return Orientation.Portrait;
                case ScreenOrientation.LandscapeLeft: return Orientation.LandscapeLeft;
                case ScreenOrientation.LandscapeRight: return Orientation.LandscapeRight;
                default: return Orientation.Portrait;
            }
        }

        private UserPreferences LoadUserPreferences()
        {
            // Load from PlayerPrefs or save system
            return new UserPreferences
            {
                customPositions = new Dictionary<ControlElement, Vector2>(),
                globalOpacity = 1.0f,
                sizeMultiplier = 1.0f
            };
        }

        // Public API
        public void SetOneHandedMode(bool enabled, HandSide hand)
        {
            oneHandedMode = enabled;
            dominantHand = hand;
            AdaptLayout();
        }

        public void SetAccessibilityMode(bool enabled)
        {
            enableAccessibility = enabled;
            AdaptLayout();
        }

        public void SaveCustomLayout(string name)
        {
            // Save current layout configuration
            var layoutData = new LayoutData
            {
                name = name,
                elements = new Dictionary<ControlElement, ControlConfig>(controlElements),
                timestamp = System.DateTime.Now
            };

            // Save to persistent storage
            SaveLayoutData(layoutData);
        }

        public void LoadCustomLayout(string name)
        {
            var layoutData = LoadLayoutData(name);
            if (layoutData != null)
            {
                controlElements = layoutData.elements;
                AdaptLayout();
            }
        }

        private void SaveLayoutData(LayoutData data)
        {
            // Implementation for saving layout data
            var json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString($"Layout_{data.name}", json);
        }

        private LayoutData LoadLayoutData(string name)
        {
            // Implementation for loading layout data
            var json = PlayerPrefs.GetString($"Layout_{name}", null);
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<LayoutData>(json);
        }
    }

    // Data structures
    public enum ControlScheme
    {
        Default, OneHanded, Accessibility, Custom, Landscape, Portrait, Tablet
    }

    public enum ControlElement
    {
        VirtualJoystick, ActionButton, SecondaryButton, SpecialButton,
        TouchArea, GestureZone, HapticFeedback
    }

    public enum HandSide
    {
        Left, Right
    }

    public enum Orientation
    {
        Portrait, LandscapeLeft, LandscapeRight
    }

    public enum UserAction
    {
        Fire, Shield, Boost, SpecialAttack, Pause, Menu, Dodge, Rotate, Move
    }

    public enum ColorBlindType
    {
        None, Protanopia, Deuteranopia, Tritanopia
    }

    [System.Serializable]
    public class ControlConfig
    {
        public Vector2 position;
        public Vector2 size;
        public float opacity;
        public bool isVisible;
        public bool isEnabled;
        public int priority;
    }

    [System.Serializable]
    public class ControlLayout
    {
        public ControlScheme scheme;
        public Dictionary<ControlElement, ControlConfig> elements;
        public List<AdaptiveRegion> adaptiveRegions;
        public AccessibilityConfig accessibility;
    }

    [System.Serializable]
    public class AdaptiveRegion
    {
        public Rect area;
        public float density;
        public int priority;
        public List<UserAction> contextualActions;
    }

    [System.Serializable]
    public class DeviceInfo
    {
        public Vector2 screenSize;
        public float screenDiagonal;
        public float dpi;
        public bool isTablet;
        public Rect? safeArea;
        public Orientation orientation;
    }

    [System.Serializable]
    public class AccessibilityConfig
    {
        public bool largeControls;
        public bool highContrast;
        public bool vibrationFeedback;
        public bool audioFeedback;
        public bool voiceOver;
        public bool reduceMotion;
        public ColorBlindType colorBlindSupport;
    }

    [System.Serializable]
    public class UserPreferences
    {
        public Dictionary<ControlElement, Vector2> customPositions;
        public float globalOpacity;
        public float sizeMultiplier;
    }

    [System.Serializable]
    public class LayoutData
    {
        public string name;
        public Dictionary<ControlElement, ControlConfig> elements;
        public System.DateTime timestamp;
    }
}