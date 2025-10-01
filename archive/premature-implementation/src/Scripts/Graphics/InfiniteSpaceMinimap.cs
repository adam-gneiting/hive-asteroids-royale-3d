/**
 * Infinite Space Minimap System
 * Hive Asteroids Royale 3D - Minimap and Radar for Seamless Space
 *
 * Provides minimap and radar functionality for infinite space navigation
 * with coordinate transformation and shortest path calculation.
 *
 * @version 1.0.0
 * @author SPARC Implementation Team
 */

using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

namespace HiveAsteroidsRoyale3D.Graphics
{
    /// <summary>
    /// Minimap path data for infinite space navigation
    /// </summary>
    [System.Serializable]
    public class MinimapPath
    {
        public Vector3 direction;
        public float distance;
        public PortalAxis? viaPortal;
        public bool isWrappedPath;
        public List<Vector2> minimapWaypoints;

        public MinimapPath()
        {
            minimapWaypoints = new List<Vector2>();
        }
    }

    /// <summary>
    /// Radar contact information
    /// </summary>
    [System.Serializable]
    public class RadarContact
    {
        public string entityId;
        public Vector3 worldPosition;
        public Vector2 minimapPosition;
        public float distance;
        public float bearing;
        public ContactType contactType;
        public bool isWrapped;
        public PortalAxis? viaPortal;
        public float lastUpdate;
        public float signalStrength;
        public bool isHostile;
        public string displayName;

        public enum ContactType
        {
            Player,
            Enemy,
            Asteroid,
            Powerup,
            Projectile,
            Structure,
            Unknown
        }
    }

    /// <summary>
    /// Minimap rendering configuration
    /// </summary>
    [System.Serializable]
    public class MinimapConfig
    {
        [Header("Minimap Display")]
        public Vector2 minimapSize = new Vector2(200f, 200f);
        public float minimapScale = 0.1f;
        public bool enableRotation = true;
        public bool centerOnPlayer = true;

        [Header("Radar Configuration")]
        public float radarRange = 300f;
        public float radarUpdateFrequency = 0.2f;
        public bool enableWrappedContacts = true;
        public LayerMask radarLayers = -1;

        [Header("Visual Settings")]
        public Color backgroundColor = Color.black;
        public Color gridColor = Color.green;
        public Color playerColor = Color.blue;
        public Color enemyColor = Color.red;
        public Color neutralColor = Color.yellow;
        public float contactIconSize = 4f;

        [Header("Portal Indicators")]
        public bool showPortalBoundaries = true;
        public Color portalBoundaryColor = Color.cyan;
        public float portalBoundaryThickness = 2f;
    }

    /// <summary>
    /// Infinite coordinate transformation system
    /// </summary>
    [System.Serializable]
    public class InfiniteCoordinateTransform
    {
        public Vector3 worldSize;
        public Vector2 minimapSize;
        public float scale;

        public InfiniteCoordinateTransform(Vector3 worldSz, Vector2 minimapSz, float sc)
        {
            worldSize = worldSz;
            minimapSize = minimapSz;
            scale = sc;
        }

        /// <summary>
        /// Transform world position to minimap space
        /// </summary>
        public Vector2 TransformToMinimapSpace(Vector3 worldPos)
        {
            // Normalize to [0,1] range within world bounds
            float normalizedX = ((worldPos.x % worldSize.x) + worldSize.x) % worldSize.x / worldSize.x;
            float normalizedZ = ((worldPos.z % worldSize.z) + worldSize.z) % worldSize.z / worldSize.z;

            // Convert to minimap coordinates
            float minimapX = (normalizedX - 0.5f) * minimapSize.x * scale;
            float minimapY = (normalizedZ - 0.5f) * minimapSize.y * scale;

            return new Vector2(minimapX, minimapY);
        }

        /// <summary>
        /// Transform minimap position back to world space
        /// </summary>
        public Vector3 TransformToWorldSpace(Vector2 minimapPos)
        {
            // Convert from minimap coordinates to normalized
            float normalizedX = (minimapPos.x / (minimapSize.x * scale)) + 0.5f;
            float normalizedZ = (minimapPos.y / (minimapSize.y * scale)) + 0.5f;

            // Convert to world coordinates
            float worldX = normalizedX * worldSize.x;
            float worldZ = normalizedZ * worldSize.z;

            return new Vector3(worldX, 0f, worldZ);
        }

        /// <summary>
        /// Calculate shortest path between two positions
        /// </summary>
        public MinimapPath CalculateShortestPath(Vector3 fromPos, Vector3 toPos)
        {
            var path = new MinimapPath();

            // Calculate direct path
            var directPath = toPos - fromPos;
            var directDistance = directPath.magnitude;

            path.direction = directPath;
            path.distance = directDistance;
            path.isWrappedPath = false;

            // Calculate wrapped paths through each boundary
            var wrappedPaths = new List<(Vector3 path, float distance, PortalAxis portal)>();

            // X-axis wrapping
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.right * worldSize.x, PortalAxis.XPositive);
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.left * worldSize.x, PortalAxis.XNegative);

            // Z-axis wrapping
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.forward * worldSize.z, PortalAxis.ZPositive);
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.back * worldSize.z, PortalAxis.ZNegative);

            // Y-axis wrapping (if applicable)
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.up * worldSize.y, PortalAxis.YPositive);
            CheckWrappedPath(wrappedPaths, fromPos, toPos, Vector3.down * worldSize.y, PortalAxis.YNegative);

            // Find shortest path
            var shortestWrapped = wrappedPaths.OrderBy(p => p.distance).FirstOrDefault();
            if (shortestWrapped.distance < directDistance && shortestWrapped.distance > 0)
            {
                path.direction = shortestWrapped.path;
                path.distance = shortestWrapped.distance;
                path.viaPortal = shortestWrapped.portal;
                path.isWrappedPath = true;
            }

            // Generate minimap waypoints
            path.minimapWaypoints = GenerateMinimapWaypoints(fromPos, path);

            return path;
        }

        /// <summary>
        /// Check wrapped path through portal
        /// </summary>
        private void CheckWrappedPath(List<(Vector3, float, PortalAxis)> wrappedPaths, Vector3 fromPos, Vector3 toPos, Vector3 offset, PortalAxis portal)
        {
            var wrappedTarget = toPos + offset;
            var wrappedPath = wrappedTarget - fromPos;
            var wrappedDistance = wrappedPath.magnitude;

            wrappedPaths.Add((wrappedPath, wrappedDistance, portal));
        }

        /// <summary>
        /// Generate minimap waypoints for path
        /// </summary>
        private List<Vector2> GenerateMinimapWaypoints(Vector3 startPos, MinimapPath path)
        {
            var waypoints = new List<Vector2>();

            // Add start position
            waypoints.Add(TransformToMinimapSpace(startPos));

            if (path.isWrappedPath && path.viaPortal.HasValue)
            {
                // Add portal crossing point
                var portalPos = GetPortalPosition(path.viaPortal.Value);
                waypoints.Add(TransformToMinimapSpace(portalPos));

                // Add end position on other side
                var endPos = startPos + path.direction;
                waypoints.Add(TransformToMinimapSpace(endPos));
            }
            else
            {
                // Direct path - just add end position
                var endPos = startPos + path.direction;
                waypoints.Add(TransformToMinimapSpace(endPos));
            }

            return waypoints;
        }

        /// <summary>
        /// Get portal position for given axis
        /// </summary>
        private Vector3 GetPortalPosition(PortalAxis axis)
        {
            var halfSize = worldSize * 0.5f;

            switch (axis)
            {
                case PortalAxis.XPositive: return new Vector3(halfSize.x, 0, 0);
                case PortalAxis.XNegative: return new Vector3(-halfSize.x, 0, 0);
                case PortalAxis.YPositive: return new Vector3(0, halfSize.y, 0);
                case PortalAxis.YNegative: return new Vector3(0, -halfSize.y, 0);
                case PortalAxis.ZPositive: return new Vector3(0, 0, halfSize.z);
                case PortalAxis.ZNegative: return new Vector3(0, 0, -halfSize.z);
                default: return Vector3.zero;
            }
        }
    }

    /// <summary>
    /// Infinite space radar system
    /// </summary>
    [System.Serializable]
    public class InfiniteSpaceRadar
    {
        [Header("Radar Configuration")]
        public float radarRange = 300f;
        public float updateFrequency = 0.2f;
        public LayerMask detectionLayers = -1;
        public bool enableSignalStrengthCalculation = true;

        private Dictionary<string, RadarContact> trackedContacts;
        private InfiniteCoordinateTransform coordinateTransform;
        private float lastUpdateTime;

        public System.Action<List<RadarContact>> OnContactsUpdated;

        public void Initialize(InfiniteCoordinateTransform transform)
        {
            coordinateTransform = transform;
            trackedContacts = new Dictionary<string, RadarContact>();
        }

        /// <summary>
        /// Update radar contacts around player position
        /// </summary>
        public void UpdateRadarContacts(Vector3 playerPos)
        {
            if (Time.time - lastUpdateTime < 1f / updateFrequency) return;

            var visibleContacts = new List<RadarContact>();
            var nearbyEntities = GetNearbyEntities(playerPos);

            foreach (var entity in nearbyEntities)
            {
                if (entity == null) continue;

                var contact = ProcessEntityForRadar(entity, playerPos);
                if (contact != null)
                {
                    visibleContacts.Add(contact);
                    trackedContacts[contact.entityId] = contact;
                }
            }

            // Clean up old contacts
            CleanupOldContacts();

            // Notify listeners
            OnContactsUpdated?.Invoke(visibleContacts);

            lastUpdateTime = Time.time;
        }

        /// <summary>
        /// Get nearby entities for radar detection
        /// </summary>
        private List<GameObject> GetNearbyEntities(Vector3 playerPos)
        {
            var entities = new List<GameObject>();

            // Use sphere overlap to find nearby objects
            var colliders = Physics.OverlapSphere(playerPos, radarRange, detectionLayers);
            foreach (var collider in colliders)
            {
                if (collider.gameObject != null)
                {
                    entities.Add(collider.gameObject);
                }
            }

            return entities;
        }

        /// <summary>
        /// Process entity for radar contact
        /// </summary>
        private RadarContact ProcessEntityForRadar(GameObject entity, Vector3 playerPos)
        {
            var entityPos = entity.transform.position;

            // Calculate primary distance
            var primaryDistance = Vector3.Distance(entityPos, playerPos);

            if (primaryDistance <= radarRange)
            {
                return CreateRadarContact(entity, entityPos, primaryDistance, false, null);
            }

            // Check wrapped distances through portals
            var worldSize = coordinateTransform.worldSize;
            var wrappedContacts = new List<(float distance, Vector3 pos, PortalAxis portal)>();

            // Check all portal wrapping possibilities
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.XPositive);
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.XNegative);
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.ZPositive);
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.ZNegative);
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.YPositive);
            CheckWrappedContact(wrappedContacts, entityPos, playerPos, worldSize, PortalAxis.YNegative);

            // Find closest wrapped contact within range
            var closestWrapped = wrappedContacts
                .Where(c => c.distance <= radarRange)
                .OrderBy(c => c.distance)
                .FirstOrDefault();

            if (closestWrapped.distance > 0)
            {
                return CreateRadarContact(entity, closestWrapped.pos, closestWrapped.distance, true, closestWrapped.portal);
            }

            return null; // Entity not in range
        }

        /// <summary>
        /// Check wrapped contact through portal
        /// </summary>
        private void CheckWrappedContact(List<(float, Vector3, PortalAxis)> wrappedContacts, Vector3 entityPos, Vector3 playerPos, Vector3 worldSize, PortalAxis portal)
        {
            Vector3 wrappedPos = entityPos;

            switch (portal)
            {
                case PortalAxis.XPositive:
                    wrappedPos.x -= worldSize.x;
                    break;
                case PortalAxis.XNegative:
                    wrappedPos.x += worldSize.x;
                    break;
                case PortalAxis.YPositive:
                    wrappedPos.y -= worldSize.y;
                    break;
                case PortalAxis.YNegative:
                    wrappedPos.y += worldSize.y;
                    break;
                case PortalAxis.ZPositive:
                    wrappedPos.z -= worldSize.z;
                    break;
                case PortalAxis.ZNegative:
                    wrappedPos.z += worldSize.z;
                    break;
            }

            var distance = Vector3.Distance(wrappedPos, playerPos);
            wrappedContacts.Add((distance, wrappedPos, portal));
        }

        /// <summary>
        /// Create radar contact from entity
        /// </summary>
        private RadarContact CreateRadarContact(GameObject entity, Vector3 position, float distance, bool isWrapped, PortalAxis? viaPortal)
        {
            var contact = new RadarContact
            {
                entityId = entity.GetInstanceID().ToString(),
                worldPosition = position,
                minimapPosition = coordinateTransform.TransformToMinimapSpace(position),
                distance = distance,
                bearing = CalculateBearing(position, Camera.main.transform.position),
                contactType = DetermineContactType(entity),
                isWrapped = isWrapped,
                viaPortal = viaPortal,
                lastUpdate = Time.time,
                displayName = entity.name
            };

            // Calculate signal strength
            if (enableSignalStrengthCalculation)
            {
                contact.signalStrength = CalculateSignalStrength(distance);
            }

            // Determine hostility
            contact.isHostile = DetermineHostility(entity);

            return contact;
        }

        /// <summary>
        /// Calculate bearing to target
        /// </summary>
        private float CalculateBearing(Vector3 targetPos, Vector3 fromPos)
        {
            var direction = targetPos - fromPos;
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Determine contact type from entity
        /// </summary>
        private RadarContact.ContactType DetermineContactType(GameObject entity)
        {
            if (entity.CompareTag("Player")) return RadarContact.ContactType.Player;
            if (entity.CompareTag("Enemy")) return RadarContact.ContactType.Enemy;
            if (entity.CompareTag("Asteroid")) return RadarContact.ContactType.Asteroid;
            if (entity.CompareTag("Powerup")) return RadarContact.ContactType.Powerup;
            if (entity.CompareTag("Projectile")) return RadarContact.ContactType.Projectile;
            if (entity.CompareTag("Structure")) return RadarContact.ContactType.Structure;

            return RadarContact.ContactType.Unknown;
        }

        /// <summary>
        /// Calculate signal strength based on distance
        /// </summary>
        private float CalculateSignalStrength(float distance)
        {
            return Mathf.Clamp01(1.0f - (distance / radarRange));
        }

        /// <summary>
        /// Determine if entity is hostile
        /// </summary>
        private bool DetermineHostility(GameObject entity)
        {
            // Simple implementation - check for enemy tag or hostile component
            if (entity.CompareTag("Enemy")) return true;

            var hostileComponent = entity.GetComponent<IHostile>();
            return hostileComponent != null && hostileComponent.IsHostile();
        }

        /// <summary>
        /// Clean up old radar contacts
        /// </summary>
        private void CleanupOldContacts()
        {
            var expiredContacts = trackedContacts
                .Where(kvp => Time.time - kvp.Value.lastUpdate > 2.0f)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var contactId in expiredContacts)
            {
                trackedContacts.Remove(contactId);
            }
        }

        /// <summary>
        /// Get all tracked contacts
        /// </summary>
        public List<RadarContact> GetAllContacts()
        {
            return trackedContacts.Values.ToList();
        }

        /// <summary>
        /// Get contacts by type
        /// </summary>
        public List<RadarContact> GetContactsByType(RadarContact.ContactType type)
        {
            return trackedContacts.Values.Where(c => c.contactType == type).ToList();
        }
    }

    /// <summary>
    /// Interface for hostile entities
    /// </summary>
    public interface IHostile
    {
        bool IsHostile();
    }

    /// <summary>
    /// Main infinite space minimap system
    /// </summary>
    public class InfiniteSpaceMinimap : MonoBehaviour
    {
        [Header("Core Configuration")]
        [SerializeField] private MinimapConfig config;
        [SerializeField] private Vector3 worldSize = new Vector3(1000f, 500f, 1000f);

        [Header("UI Components")]
        [SerializeField] private RawImage minimapDisplay;
        [SerializeField] private RectTransform minimapContainer;
        [SerializeField] private GameObject contactIconPrefab;

        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugDisplay = false;
        [SerializeField] private bool showPathLines = true;

        // Core Systems
        private InfiniteCoordinateTransform coordinateTransform;
        private InfiniteSpaceRadar radarSystem;
        private Camera minimapCamera;

        // Rendering
        private RenderTexture minimapTexture;
        private Canvas minimapCanvas;
        private Dictionary<string, GameObject> contactIcons;

        // State
        private Transform playerTransform;
        private MinimapPath currentPath;
        private List<RadarContact> activeContacts;

        void Awake()
        {
            InitializeMinimap();
        }

        void Start()
        {
            SetupMinimapRendering();
            StartRadarUpdates();
        }

        void Update()
        {
            UpdateMinimapDisplay();
        }

        void OnDestroy()
        {
            CleanupResources();
        }

        /// <summary>
        /// Initialize minimap system
        /// </summary>
        public void Initialize(Camera mainCamera)
        {
            playerTransform = mainCamera.transform;
            InitializeMinimap();
        }

        /// <summary>
        /// Initialize core minimap components
        /// </summary>
        private void InitializeMinimap()
        {
            if (config == null)
            {
                config = new MinimapConfig();
            }

            // Initialize coordinate transformation
            coordinateTransform = new InfiniteCoordinateTransform(worldSize, config.minimapSize, config.minimapScale);

            // Initialize radar system
            radarSystem = new InfiniteSpaceRadar
            {
                radarRange = config.radarRange,
                updateFrequency = config.radarUpdateFrequency,
                detectionLayers = config.radarLayers
            };
            radarSystem.Initialize(coordinateTransform);
            radarSystem.OnContactsUpdated += OnRadarContactsUpdated;

            // Initialize contact tracking
            contactIcons = new Dictionary<string, GameObject>();
            activeContacts = new List<RadarContact>();

            // Find player if not already set
            if (playerTransform == null)
            {
                var playerGO = GameObject.FindGameObjectWithTag("Player");
                if (playerGO != null)
                {
                    playerTransform = playerGO.transform;
                }
            }
        }

        /// <summary>
        /// Setup minimap rendering components
        /// </summary>
        private void SetupMinimapRendering()
        {
            CreateMinimapTexture();
            CreateMinimapCamera();
            SetupMinimapUI();
        }

        /// <summary>
        /// Create minimap render texture
        /// </summary>
        private void CreateMinimapTexture()
        {
            int textureSize = Mathf.RoundToInt(Mathf.Max(config.minimapSize.x, config.minimapSize.y));
            minimapTexture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32);
            minimapTexture.name = "Minimap_Texture";
            minimapTexture.Create();

            if (minimapDisplay != null)
            {
                minimapDisplay.texture = minimapTexture;
            }
        }

        /// <summary>
        /// Create minimap camera
        /// </summary>
        private void CreateMinimapCamera()
        {
            var cameraGO = new GameObject("Minimap_Camera");
            cameraGO.transform.SetParent(transform);

            minimapCamera = cameraGO.AddComponent<Camera>();
            minimapCamera.targetTexture = minimapTexture;
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = worldSize.x * config.minimapScale * 0.5f;
            minimapCamera.transform.position = new Vector3(0, worldSize.y + 100f, 0);
            minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = config.backgroundColor;
            minimapCamera.cullingMask = config.radarLayers;
        }

        /// <summary>
        /// Setup minimap UI components
        /// </summary>
        private void SetupMinimapUI()
        {
            if (minimapContainer != null)
            {
                minimapContainer.sizeDelta = config.minimapSize;
            }

            // Create canvas for UI elements if needed
            if (minimapCanvas == null)
            {
                var canvasGO = new GameObject("Minimap_Canvas");
                canvasGO.transform.SetParent(minimapContainer != null ? minimapContainer : transform);

                minimapCanvas = canvasGO.AddComponent<Canvas>();
                minimapCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                minimapCanvas.sortingOrder = 100;

                var scaler = canvasGO.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

                canvasGO.AddComponent<GraphicRaycaster>();
            }
        }

        /// <summary>
        /// Start radar update routine
        /// </summary>
        private void StartRadarUpdates()
        {
            InvokeRepeating(nameof(UpdateRadar), 0f, 1f / config.radarUpdateFrequency);
        }

        /// <summary>
        /// Update radar contacts
        /// </summary>
        private void UpdateRadar()
        {
            if (playerTransform == null || radarSystem == null) return;

            radarSystem.UpdateRadarContacts(playerTransform.position);
        }

        /// <summary>
        /// Handle radar contacts update
        /// </summary>
        private void OnRadarContactsUpdated(List<RadarContact> contacts)
        {
            activeContacts = contacts;
            UpdateContactIcons();
        }

        /// <summary>
        /// Update minimap display each frame
        /// </summary>
        private void UpdateMinimapDisplay()
        {
            if (playerTransform == null) return;

            UpdateMinimapCamera();
            UpdateContactPositions();

            if (showPathLines && currentPath != null)
            {
                DrawPathLines();
            }
        }

        /// <summary>
        /// Update minimap camera position and rotation
        /// </summary>
        private void UpdateMinimapCamera()
        {
            if (minimapCamera == null || playerTransform == null) return;

            if (config.centerOnPlayer)
            {
                var playerPos = playerTransform.position;
                minimapCamera.transform.position = new Vector3(playerPos.x, minimapCamera.transform.position.y, playerPos.z);
            }

            if (config.enableRotation)
            {
                var playerRotation = playerTransform.rotation;
                minimapCamera.transform.rotation = Quaternion.Euler(90f, playerRotation.eulerAngles.y, 0f);
            }
        }

        /// <summary>
        /// Update contact icon positions
        /// </summary>
        private void UpdateContactPositions()
        {
            foreach (var kvp in contactIcons)
            {
                var contactId = kvp.Key;
                var iconGO = kvp.Value;

                var contact = activeContacts.FirstOrDefault(c => c.entityId == contactId);
                if (contact != null)
                {
                    UpdateContactIcon(iconGO, contact);
                }
            }
        }

        /// <summary>
        /// Update contact icon appearance and position
        /// </summary>
        private void UpdateContactIcon(GameObject iconGO, RadarContact contact)
        {
            if (iconGO == null) return;

            var rectTransform = iconGO.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = contact.minimapPosition;
            }

            // Update icon color based on contact type
            var image = iconGO.GetComponent<Image>();
            if (image != null)
            {
                image.color = GetContactColor(contact);

                // Adjust alpha based on signal strength or wrapped status
                var alpha = contact.isWrapped ? 0.7f : 1.0f;
                if (radarSystem.enableSignalStrengthCalculation)
                {
                    alpha *= contact.signalStrength;
                }

                var color = image.color;
                color.a = alpha;
                image.color = color;
            }

            // Update size based on contact importance
            var scale = config.contactIconSize / 10f;
            if (contact.isHostile)
            {
                scale *= 1.2f; // Make hostile contacts slightly larger
            }
            iconGO.transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Get color for contact type
        /// </summary>
        private Color GetContactColor(RadarContact contact)
        {
            switch (contact.contactType)
            {
                case RadarContact.ContactType.Player:
                    return config.playerColor;
                case RadarContact.ContactType.Enemy:
                    return config.enemyColor;
                case RadarContact.ContactType.Asteroid:
                    return Color.gray;
                case RadarContact.ContactType.Powerup:
                    return Color.green;
                case RadarContact.ContactType.Projectile:
                    return Color.white;
                case RadarContact.ContactType.Structure:
                    return Color.magenta;
                default:
                    return config.neutralColor;
            }
        }

        /// <summary>
        /// Update contact icons based on radar contacts
        /// </summary>
        private void UpdateContactIcons()
        {
            // Remove icons for contacts that are no longer active
            var activeContactIds = activeContacts.Select(c => c.entityId).ToHashSet();
            var iconsToRemove = contactIcons.Keys.Except(activeContactIds).ToList();

            foreach (var contactId in iconsToRemove)
            {
                if (contactIcons.ContainsKey(contactId))
                {
                    DestroyImmediate(contactIcons[contactId]);
                    contactIcons.Remove(contactId);
                }
            }

            // Create icons for new contacts
            foreach (var contact in activeContacts)
            {
                if (!contactIcons.ContainsKey(contact.entityId))
                {
                    CreateContactIcon(contact);
                }
            }
        }

        /// <summary>
        /// Create UI icon for radar contact
        /// </summary>
        private void CreateContactIcon(RadarContact contact)
        {
            GameObject iconGO;

            if (contactIconPrefab != null)
            {
                iconGO = Instantiate(contactIconPrefab, minimapCanvas.transform);
            }
            else
            {
                // Create simple icon
                iconGO = CreateSimpleContactIcon();
            }

            iconGO.name = $"Contact_{contact.entityId}";

            // Setup rect transform
            var rectTransform = iconGO.GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                rectTransform = iconGO.AddComponent<RectTransform>();
            }

            rectTransform.sizeDelta = Vector2.one * config.contactIconSize;
            rectTransform.anchoredPosition = contact.minimapPosition;

            contactIcons[contact.entityId] = iconGO;

            // Update initial appearance
            UpdateContactIcon(iconGO, contact);
        }

        /// <summary>
        /// Create simple contact icon if no prefab is provided
        /// </summary>
        private GameObject CreateSimpleContactIcon()
        {
            var iconGO = new GameObject("ContactIcon");
            iconGO.transform.SetParent(minimapCanvas.transform);

            var image = iconGO.AddComponent<Image>();
            image.sprite = CreateSimpleSprite();

            return iconGO;
        }

        /// <summary>
        /// Create simple sprite for contact icons
        /// </summary>
        private Sprite CreateSimpleSprite()
        {
            var texture = new Texture2D(16, 16);
            var pixels = new Color[16 * 16];

            // Create simple circle
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    var center = new Vector2(8, 8);
                    var distance = Vector2.Distance(new Vector2(x, y), center);
                    pixels[y * 16 + x] = distance < 6 ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, 16, 16), Vector2.one * 0.5f);
        }

        /// <summary>
        /// Draw path lines on minimap
        /// </summary>
        private void DrawPathLines()
        {
            if (currentPath == null || currentPath.minimapWaypoints == null || currentPath.minimapWaypoints.Count < 2)
                return;

            // This would use Unity's Line Renderer or UI Lines to draw the path
            // Implementation depends on specific UI framework being used
        }

        /// <summary>
        /// Clean up resources
        /// </summary>
        private void CleanupResources()
        {
            if (minimapTexture != null)
            {
                minimapTexture.Release();
            }

            foreach (var iconGO in contactIcons.Values)
            {
                if (iconGO != null)
                {
                    DestroyImmediate(iconGO);
                }
            }
            contactIcons.Clear();

            if (radarSystem != null)
            {
                radarSystem.OnContactsUpdated -= OnRadarContactsUpdated;
            }
        }

        /// <summary>
        /// Public API: Transform world position to minimap space
        /// </summary>
        public Vector2 TransformToMinimapSpace(Vector3 worldPos)
        {
            return coordinateTransform.TransformToMinimapSpace(worldPos);
        }

        /// <summary>
        /// Public API: Calculate shortest path between positions
        /// </summary>
        public MinimapPath CalculateShortestPath(Vector3 fromPos, Vector3 toPos)
        {
            return coordinateTransform.CalculateShortestPath(fromPos, toPos);
        }

        /// <summary>
        /// Public API: Set current navigation path
        /// </summary>
        public void SetNavigationPath(Vector3 fromPos, Vector3 toPos)
        {
            currentPath = CalculateShortestPath(fromPos, toPos);
        }

        /// <summary>
        /// Public API: Get radar contacts by type
        /// </summary>
        public List<RadarContact> GetContactsByType(RadarContact.ContactType type)
        {
            return radarSystem.GetContactsByType(type);
        }

        /// <summary>
        /// Public API: Get closest contact of type
        /// </summary>
        public RadarContact GetClosestContact(RadarContact.ContactType type)
        {
            var contacts = GetContactsByType(type);
            return contacts.OrderBy(c => c.distance).FirstOrDefault();
        }

        /// <summary>
        /// Public API: Update world size
        /// </summary>
        public void UpdateWorldSize(Vector3 newWorldSize)
        {
            worldSize = newWorldSize;
            coordinateTransform = new InfiniteCoordinateTransform(worldSize, config.minimapSize, config.minimapScale);
            radarSystem.Initialize(coordinateTransform);

            // Update camera
            if (minimapCamera != null)
            {
                minimapCamera.orthographicSize = worldSize.x * config.minimapScale * 0.5f;
            }
        }
    }
}