# Ship Customization System Architecture

## Overview

The Ship Customization System provides players with meaningful choice and personalization while maintaining competitive balance through standardized hitboxes, projectile speeds, and carefully curated customization options.

## Core Design Principles

1. **Competitive Balance**: All ships have identical hitbox volumes and projectile speeds
2. **Data-Driven Configuration**: ScriptableObjects and JSON for easy tuning
3. **Visual Variety**: Ship meshes, colors, and projectile effects provide diversity
4. **Fair Customization**: Color presets prevent camouflage exploitation
5. **Performance**: Shared components and prefab variants minimize overhead

---

## System Architecture

### High-Level Component Structure

```mermaid
graph TB
    subgraph "Ship Selection Layer"
        SSM[ShipSelectionManager]
        SSU[ShipSelectionUI]
        Preview[ShipPreviewRenderer]
    end

    subgraph "Configuration Layer"
        STD[ShipTypeDefinition<br/>ScriptableObject]
        SCC[ShipCustomizationConfig<br/>ScriptableObject]
        PVD[ProjectileVariantDefinition<br/>ScriptableObject]
        CPD[ColorPresetDefinition<br/>ScriptableObject]
    end

    subgraph "Runtime Layer"
        SC[ShipController]
        ShipStats[ShipStatsComponent]
        PC[ProjectileController]
        CM[CustomizationManager]
    end

    subgraph "Data Layer"
        PD[PlayerDataService]
        JSON[JSON Configuration]
        DB[PlayerPrefs/SaveData]
    end

    SSM --> STD
    SSM --> SCC
    SSU --> Preview
    SSU --> SSM

    STD --> ShipStats
    SCC --> CM
    PVD --> PC
    CPD --> CM

    SC --> ShipStats
    SC --> PC

    CM --> PD
    PD --> DB
    JSON --> STD
    JSON --> SCC
```

---

## 1. Ship Type Definitions

### Ship Classes

#### Light Fighter
- **Playstyle**: High mobility, low durability
- **Stats**:
  - Max Health: 60
  - Speed: 12 units/sec
  - Rotation Speed: 180°/sec
  - Fire Rate: 0.3s cooldown
  - Damage: 15 per shot
  - Mass: 1.0

#### Medium Fighter
- **Playstyle**: Balanced approach
- **Stats**:
  - Max Health: 100
  - Speed: 8 units/sec
  - Rotation Speed: 120°/sec
  - Fire Rate: 0.4s cooldown
  - Damage: 20 per shot
  - Mass: 1.5

#### Heavy Cruiser
- **Playstyle**: Tank with firepower
- **Stats**:
  - Max Health: 150
  - Speed: 5 units/sec
  - Rotation Speed: 80°/sec
  - Fire Rate: 0.6s cooldown
  - Damage: 30 per shot
  - Mass: 2.5

### ShipTypeDefinition ScriptableObject

```csharp
[CreateAssetMenu(fileName = "ShipType", menuName = "Asteroids/Ship Type Definition")]
public class ShipTypeDefinition : ScriptableObject
{
    [Header("Ship Identity")]
    public string shipName;
    public ShipClass shipClass; // Light, Medium, Heavy
    public string description;
    public Sprite icon;

    [Header("Base Stats")]
    public float maxHealth = 100f;
    public float moveSpeed = 8f;
    public float rotationSpeed = 120f;
    public float fireCooldown = 0.4f;
    public float projectileDamage = 20f;
    public float mass = 1.5f;

    [Header("Visual Configuration")]
    public GameObject shipPrefab; // Mesh variant with ShipController
    public List<ColorPresetDefinition> allowedColorPresets;

    [Header("Projectile Configuration")]
    public ProjectileVariantDefinition projectileVariant;
    public bool allowProjectileCustomization = false;
    public List<ProjectileVariantDefinition> customizableProjectiles;

    [Header("Hitbox Configuration")]
    public Vector3 normalizedHitboxSize = new Vector3(2f, 2f, 2f); // Standardized
    public HitboxShape hitboxShape = HitboxShape.Sphere; // Sphere or Box

    [Header("Unlock Requirements")]
    public int unlockLevel = 0;
    public int unlockCost = 0; // In-game currency
    public bool isDefaultUnlocked = false;
}

public enum ShipClass
{
    Light,
    Medium,
    Heavy
}

public enum HitboxShape
{
    Sphere,
    Box
}
```

---

## 2. Hitbox Normalization System

### Design Requirements

All ships must have **identical effective hitbox volumes** to ensure fair gameplay regardless of visual ship size.

### Normalization Strategy

```csharp
public class HitboxNormalizer : MonoBehaviour
{
    [Header("Global Configuration")]
    public static readonly float STANDARD_HITBOX_RADIUS = 2f; // All ships use this
    public static readonly Vector3 STANDARD_HITBOX_BOUNDS = new Vector3(2f, 2f, 2f);

    [Header("Runtime Configuration")]
    [SerializeField] private HitboxShape hitboxShape;
    [SerializeField] private Vector3 visualScale = Vector3.one; // Mesh scale

    private SphereCollider sphereCollider;
    private BoxCollider boxCollider;

    private void Awake()
    {
        NormalizeHitbox();
    }

    private void NormalizeHitbox()
    {
        // Remove any existing colliders
        foreach (var col in GetComponents<Collider>())
        {
            if (col is SphereCollider || col is BoxCollider)
                Destroy(col);
        }

        // Add standardized collider
        switch (hitboxShape)
        {
            case HitboxShape.Sphere:
                sphereCollider = gameObject.AddComponent<SphereCollider>();
                sphereCollider.radius = STANDARD_HITBOX_RADIUS;
                sphereCollider.isTrigger = false;
                break;

            case HitboxShape.Box:
                boxCollider = gameObject.AddComponent<BoxCollider>();
                boxCollider.size = STANDARD_HITBOX_BOUNDS;
                boxCollider.isTrigger = false;
                break;
        }
    }

    // Visual scaling independent of hitbox
    public void SetVisualScale(Vector3 scale)
    {
        visualScale = scale;
        transform.localScale = scale;
        // Hitbox remains unchanged
    }
}
```

### Hitbox Testing Utilities

```csharp
public class HitboxValidator : MonoBehaviour
{
    [ContextMenu("Validate All Ship Hitboxes")]
    public void ValidateAllHitboxes()
    {
        var ships = FindObjectsOfType<ShipController>();

        foreach (var ship in ships)
        {
            var normalizer = ship.GetComponent<HitboxNormalizer>();
            if (normalizer == null)
            {
                Debug.LogError($"Ship {ship.name} missing HitboxNormalizer!");
                continue;
            }

            var collider = ship.GetComponent<Collider>();
            float volume = CalculateColliderVolume(collider);
            float standardVolume = CalculateStandardVolume();

            if (Mathf.Abs(volume - standardVolume) > 0.01f)
            {
                Debug.LogError($"Ship {ship.name} hitbox volume mismatch! " +
                              $"Expected: {standardVolume}, Got: {volume}");
            }
            else
            {
                Debug.Log($"Ship {ship.name} hitbox validated ✓");
            }
        }
    }

    private float CalculateColliderVolume(Collider col)
    {
        if (col is SphereCollider sphere)
        {
            return (4f/3f) * Mathf.PI * Mathf.Pow(sphere.radius, 3);
        }
        else if (col is BoxCollider box)
        {
            return box.size.x * box.size.y * box.size.z;
        }
        return 0f;
    }

    private float CalculateStandardVolume()
    {
        return (4f/3f) * Mathf.PI * Mathf.Pow(HitboxNormalizer.STANDARD_HITBOX_RADIUS, 3);
    }
}
```

---

## 3. Color Customization System

### Color Preset Design

Color presets are curated to prevent exploitation (e.g., black ships in dark space backgrounds).

```csharp
[CreateAssetMenu(fileName = "ColorPreset", menuName = "Asteroids/Color Preset")]
public class ColorPresetDefinition : ScriptableObject
{
    [Header("Preset Identity")]
    public string presetName;
    public Sprite presetIcon;

    [Header("Ship Colors")]
    public Color primaryColor = Color.white;
    public Color secondaryColor = Color.gray;
    public Color accentColor = Color.cyan;
    public Color emissiveColor = Color.blue;

    [Header("Material Configuration")]
    public float metallicValue = 0.5f;
    public float smoothnessValue = 0.7f;
    public float emissionIntensity = 1.5f;

    [Header("Unlock Requirements")]
    public bool isDefaultUnlocked = true;
    public int unlockLevel = 0;
    public int unlockCost = 0;

    [Header("Validation")]
    [Range(0f, 1f)]
    public float minimumBrightness = 0.3f; // Prevent too-dark colors

    private void OnValidate()
    {
        ValidateColorBrightness();
    }

    private void ValidateColorBrightness()
    {
        if (ColorBrightness(primaryColor) < minimumBrightness)
        {
            Debug.LogWarning($"ColorPreset {name}: Primary color too dark! " +
                           $"Brightness: {ColorBrightness(primaryColor)}");
        }
    }

    private float ColorBrightness(Color color)
    {
        return (color.r + color.g + color.b) / 3f;
    }
}
```

### Ship Color Applicator

```csharp
public class ShipColorCustomizer : MonoBehaviour
{
    [Header("Material Slots")]
    [SerializeField] private Renderer shipRenderer;
    [SerializeField] private int primaryMaterialIndex = 0;
    [SerializeField] private int secondaryMaterialIndex = 1;
    [SerializeField] private int accentMaterialIndex = 2;

    [Header("Particle Systems")]
    [SerializeField] private ParticleSystem engineParticles;
    [SerializeField] private ParticleSystem thrusterParticles;

    private ColorPresetDefinition currentPreset;

    public void ApplyColorPreset(ColorPresetDefinition preset)
    {
        if (preset == null) return;

        currentPreset = preset;

        // Apply to materials
        Material[] materials = shipRenderer.materials;

        if (materials.Length > primaryMaterialIndex)
        {
            materials[primaryMaterialIndex].SetColor("_BaseColor", preset.primaryColor);
            materials[primaryMaterialIndex].SetFloat("_Metallic", preset.metallicValue);
            materials[primaryMaterialIndex].SetFloat("_Smoothness", preset.smoothnessValue);
        }

        if (materials.Length > secondaryMaterialIndex)
        {
            materials[secondaryMaterialIndex].SetColor("_BaseColor", preset.secondaryColor);
        }

        if (materials.Length > accentMaterialIndex)
        {
            materials[accentMaterialIndex].SetColor("_BaseColor", preset.accentColor);
            materials[accentMaterialIndex].SetColor("_EmissionColor",
                preset.emissiveColor * preset.emissionIntensity);
            materials[accentMaterialIndex].EnableKeyword("_EMISSION");
        }

        shipRenderer.materials = materials;

        // Apply to particle systems
        if (engineParticles != null)
        {
            var main = engineParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(preset.emissiveColor);
        }

        if (thrusterParticles != null)
        {
            var main = thrusterParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(preset.accentColor);
        }
    }

    public ColorPresetDefinition GetCurrentPreset()
    {
        return currentPreset;
    }
}
```

### Curated Color Palette Examples

```json
{
  "colorPresets": [
    {
      "name": "Default Blue",
      "primary": "#4A90E2",
      "secondary": "#2C5282",
      "accent": "#63B3ED",
      "emissive": "#90CDF4",
      "defaultUnlocked": true
    },
    {
      "name": "Crimson Strike",
      "primary": "#E53E3E",
      "secondary": "#9B2C2C",
      "accent": "#FC8181",
      "emissive": "#FEB2B2",
      "defaultUnlocked": false,
      "unlockLevel": 5
    },
    {
      "name": "Emerald Hunter",
      "primary": "#38A169",
      "secondary": "#276749",
      "accent": "#68D391",
      "emissive": "#9AE6B4",
      "defaultUnlocked": false,
      "unlockLevel": 10
    },
    {
      "name": "Royal Purple",
      "primary": "#805AD5",
      "secondary": "#553C9A",
      "accent": "#B794F4",
      "emissive": "#D6BCFA",
      "defaultUnlocked": false,
      "unlockLevel": 15
    },
    {
      "name": "Solar Flare",
      "primary": "#ED8936",
      "secondary": "#C05621",
      "accent": "#F6AD55",
      "emissive": "#FBD38D",
      "defaultUnlocked": false,
      "unlockLevel": 20
    }
  ]
}
```

---

## 4. Projectile Customization System

### Projectile Speed Consistency

**CRITICAL**: All projectiles travel at the **same speed** regardless of visual differences.

```csharp
public class ProjectileConfig : MonoBehaviour
{
    // Global constant - ALL projectiles use this speed
    public static readonly float STANDARD_PROJECTILE_SPEED = 20f;

    // Global constant - ALL projectiles use this lifetime
    public static readonly float STANDARD_PROJECTILE_LIFETIME = 3f;

    // Visual variance allowed, physics identical
}
```

### ProjectileVariantDefinition

```csharp
[CreateAssetMenu(fileName = "ProjectileVariant", menuName = "Asteroids/Projectile Variant")]
public class ProjectileVariantDefinition : ScriptableObject
{
    [Header("Visual Identity")]
    public string variantName;
    public Sprite icon;

    [Header("Mesh & Materials")]
    public GameObject projectilePrefab; // Visual mesh variant
    public Material projectileMaterial;
    public Color projectileColor = Color.cyan;

    [Header("Particle Effects")]
    public ParticleSystem trailEffect;
    public ParticleSystem impactEffect;
    public Color particleColor = Color.cyan;
    public float particleEmissionRate = 50f;

    [Header("Audio")]
    public AudioClip fireSound;
    public AudioClip impactSound;
    public float soundPitch = 1f;

    [Header("Visual Effects")]
    public bool hasGlow = true;
    public float glowIntensity = 2f;
    public bool hasDistortion = false;

    [Header("Physics (READ-ONLY - Global Constants)")]
    [ReadOnly] public float speed = ProjectileConfig.STANDARD_PROJECTILE_SPEED;
    [ReadOnly] public float lifetime = ProjectileConfig.STANDARD_PROJECTILE_LIFETIME;
    [ReadOnly] public float hitboxRadius = 0.3f; // Standardized

    [Header("Unlock Requirements")]
    public bool isDefaultForShip = false;
    public bool allowedForAllShips = false;
    public List<ShipClass> allowedShipClasses;
}
```

### Projectile Controller

```csharp
public class ProjectileController : MonoBehaviour
{
    private ProjectileVariantDefinition variantDefinition;
    private Rigidbody rb;
    private SphereCollider hitboxCollider;
    private ParticleSystem trailParticles;
    private float spawnTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        hitboxCollider = GetComponent<SphereCollider>();

        // Enforce standardized hitbox
        if (hitboxCollider == null)
        {
            hitboxCollider = gameObject.AddComponent<SphereCollider>();
        }
        hitboxCollider.radius = 0.3f; // Standard projectile hitbox
        hitboxCollider.isTrigger = true;
    }

    public void Initialize(ProjectileVariantDefinition variant, Vector3 direction)
    {
        variantDefinition = variant;
        spawnTime = Time.time;

        // Apply visual configuration
        ApplyVisualConfiguration();

        // Apply STANDARD physics (not from variant)
        rb.velocity = direction.normalized * ProjectileConfig.STANDARD_PROJECTILE_SPEED;
        rb.useGravity = false;

        // Standard lifetime
        Destroy(gameObject, ProjectileConfig.STANDARD_PROJECTILE_LIFETIME);
    }

    private void ApplyVisualConfiguration()
    {
        if (variantDefinition == null) return;

        // Apply material color
        var renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = variantDefinition.projectileMaterial;
            renderer.material.SetColor("_BaseColor", variantDefinition.projectileColor);

            if (variantDefinition.hasGlow)
            {
                renderer.material.SetColor("_EmissionColor",
                    variantDefinition.projectileColor * variantDefinition.glowIntensity);
                renderer.material.EnableKeyword("_EMISSION");
            }
        }

        // Instantiate trail particles
        if (variantDefinition.trailEffect != null)
        {
            trailParticles = Instantiate(variantDefinition.trailEffect, transform);
            var main = trailParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(variantDefinition.particleColor);
            var emission = trailParticles.emission;
            emission.rateOverTime = variantDefinition.particleEmissionRate;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Spawn impact effect
        if (variantDefinition?.impactEffect != null)
        {
            var impact = Instantiate(variantDefinition.impactEffect,
                transform.position, Quaternion.identity);
            Destroy(impact.gameObject, 2f);
        }

        // Play impact sound
        if (variantDefinition?.impactSound != null)
        {
            AudioSource.PlayClipAtPoint(variantDefinition.impactSound,
                transform.position, 1f);
        }

        Destroy(gameObject);
    }
}
```

### Ship-Specific Projectile Assignment

```csharp
public class ProjectileCustomizationManager : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private List<ProjectileVariantDefinition> allProjectileVariants;

    public List<ProjectileVariantDefinition> GetAvailableProjectilesForShip(
        ShipTypeDefinition shipType)
    {
        var availableProjectiles = new List<ProjectileVariantDefinition>();

        // Always include ship's default projectile
        if (shipType.projectileVariant != null)
        {
            availableProjectiles.Add(shipType.projectileVariant);
        }

        // If ship allows customization, add compatible variants
        if (shipType.allowProjectileCustomization)
        {
            foreach (var variant in shipType.customizableProjectiles)
            {
                if (!availableProjectiles.Contains(variant))
                {
                    availableProjectiles.Add(variant);
                }
            }
        }

        // Add global projectiles available to all ships
        foreach (var variant in allProjectileVariants)
        {
            if (variant.allowedForAllShips && !availableProjectiles.Contains(variant))
            {
                availableProjectiles.Add(variant);
            }
        }

        return availableProjectiles;
    }
}
```

---

## 5. Ship Selection UI Architecture

### Ship Selection Flow

```mermaid
sequenceDiagram
    participant Player
    participant MainMenu
    participant ShipSelectionUI
    participant PreviewRenderer
    participant CustomizationPanel
    participant MatchmakingSystem

    Player->>MainMenu: Click "Play"
    MainMenu->>ShipSelectionUI: Open Ship Selection
    ShipSelectionUI->>PreviewRenderer: Load Default Ship
    PreviewRenderer-->>ShipSelectionUI: Display 3D Preview

    loop Ship Browsing
        Player->>ShipSelectionUI: Select Ship Type
        ShipSelectionUI->>PreviewRenderer: Update Preview
        PreviewRenderer-->>Player: Show Ship Model
        ShipSelectionUI-->>Player: Display Stats
    end

    Player->>CustomizationPanel: Open Customization
    CustomizationPanel->>Player: Show Color Presets
    Player->>CustomizationPanel: Select Color Preset
    CustomizationPanel->>PreviewRenderer: Apply Color
    PreviewRenderer-->>Player: Update Preview

    opt Projectile Customization (if allowed)
        Player->>CustomizationPanel: Select Projectile Variant
        CustomizationPanel->>PreviewRenderer: Update Projectile Preview
    end

    Player->>ShipSelectionUI: Confirm Selection
    ShipSelectionUI->>MatchmakingSystem: Submit Ship Configuration
    MatchmakingSystem-->>Player: Enter Match Queue
```

### ShipSelectionManager

```csharp
public class ShipSelectionManager : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private List<ShipTypeDefinition> availableShips;
    [SerializeField] private ShipSelectionUI uiController;
    [SerializeField] private ShipPreviewRenderer previewRenderer;

    [Header("Player Data")]
    private PlayerDataService playerData;

    [Header("Current Selection")]
    private ShipTypeDefinition selectedShipType;
    private ColorPresetDefinition selectedColorPreset;
    private ProjectileVariantDefinition selectedProjectile;

    private void Start()
    {
        playerData = PlayerDataService.Instance;
        LoadPlayerLastSelection();
        InitializeUI();
    }

    private void InitializeUI()
    {
        // Filter ships based on unlock status
        var unlockedShips = availableShips.Where(ship =>
            ship.isDefaultUnlocked || playerData.IsShipUnlocked(ship.shipName)
        ).ToList();

        uiController.PopulateShipList(unlockedShips);

        // Select first unlocked ship
        if (unlockedShips.Count > 0)
        {
            SelectShip(selectedShipType ?? unlockedShips[0]);
        }
    }

    public void SelectShip(ShipTypeDefinition shipType)
    {
        selectedShipType = shipType;

        // Update preview
        previewRenderer.LoadShipPreview(shipType);

        // Update UI stats display
        uiController.DisplayShipStats(shipType);

        // Load color presets for this ship
        var colorPresets = GetAvailableColorPresets(shipType);
        uiController.PopulateColorPresets(colorPresets);

        // Load projectile variants
        if (shipType.allowProjectileCustomization)
        {
            var projectileVariants = GetAvailableProjectiles(shipType);
            uiController.PopulateProjectileVariants(projectileVariants);
            uiController.ShowProjectileCustomization(true);
        }
        else
        {
            uiController.ShowProjectileCustomization(false);
            selectedProjectile = shipType.projectileVariant;
        }

        // Select default color if none selected
        if (selectedColorPreset == null ||
            !colorPresets.Contains(selectedColorPreset))
        {
            SelectColorPreset(colorPresets.FirstOrDefault(cp => cp.isDefaultUnlocked));
        }
    }

    public void SelectColorPreset(ColorPresetDefinition preset)
    {
        if (preset == null) return;

        selectedColorPreset = preset;
        previewRenderer.ApplyColorPreset(preset);
        uiController.HighlightSelectedColorPreset(preset);
    }

    public void SelectProjectileVariant(ProjectileVariantDefinition variant)
    {
        if (variant == null || !selectedShipType.allowProjectileCustomization) return;

        selectedProjectile = variant;
        previewRenderer.ShowProjectilePreview(variant);
        uiController.HighlightSelectedProjectile(variant);
    }

    public void ConfirmSelection()
    {
        // Save player selection
        var shipConfig = new ShipConfiguration
        {
            shipType = selectedShipType,
            colorPreset = selectedColorPreset,
            projectileVariant = selectedProjectile
        };

        playerData.SaveShipConfiguration(shipConfig);

        // Notify matchmaking system
        MatchmakingSystem.Instance.SetPlayerShip(shipConfig);

        // Close UI and proceed
        uiController.CloseSelectionUI();
    }

    private List<ColorPresetDefinition> GetAvailableColorPresets(ShipTypeDefinition shipType)
    {
        return shipType.allowedColorPresets.Where(preset =>
            preset.isDefaultUnlocked || playerData.IsColorPresetUnlocked(preset.presetName)
        ).ToList();
    }

    private List<ProjectileVariantDefinition> GetAvailableProjectiles(ShipTypeDefinition shipType)
    {
        if (!shipType.allowProjectileCustomization)
            return new List<ProjectileVariantDefinition>();

        return shipType.customizableProjectiles.Where(variant =>
            variant.isDefaultForShip || playerData.IsProjectileUnlocked(variant.variantName)
        ).ToList();
    }

    private void LoadPlayerLastSelection()
    {
        var lastConfig = playerData.GetLastShipConfiguration();
        if (lastConfig != null)
        {
            selectedShipType = lastConfig.shipType;
            selectedColorPreset = lastConfig.colorPreset;
            selectedProjectile = lastConfig.projectileVariant;
        }
    }
}
```

### ShipPreviewRenderer

```csharp
public class ShipPreviewRenderer : MonoBehaviour
{
    [Header("Preview Setup")]
    [SerializeField] private Camera previewCamera;
    [SerializeField] private Transform shipAnchor;
    [SerializeField] private Light mainLight;
    [SerializeField] private Light fillLight;

    [Header("Animation")]
    [SerializeField] private float rotationSpeed = 30f;
    [SerializeField] private bool autoRotate = true;

    private GameObject currentShipInstance;
    private ShipColorCustomizer colorCustomizer;
    private ProjectileController projectilePreview;

    public void LoadShipPreview(ShipTypeDefinition shipType)
    {
        // Destroy existing preview
        if (currentShipInstance != null)
        {
            Destroy(currentShipInstance);
        }

        // Instantiate new ship
        currentShipInstance = Instantiate(shipType.shipPrefab,
            shipAnchor.position, shipAnchor.rotation, shipAnchor);

        // Get color customizer
        colorCustomizer = currentShipInstance.GetComponent<ShipColorCustomizer>();
        if (colorCustomizer == null)
        {
            colorCustomizer = currentShipInstance.AddComponent<ShipColorCustomizer>();
        }

        // Disable gameplay components in preview
        DisableGameplayComponents(currentShipInstance);

        // Position camera for optimal view
        PositionCameraForShip(shipType);
    }

    public void ApplyColorPreset(ColorPresetDefinition preset)
    {
        if (colorCustomizer != null)
        {
            colorCustomizer.ApplyColorPreset(preset);
        }
    }

    public void ShowProjectilePreview(ProjectileVariantDefinition variant)
    {
        // Visual preview of projectile next to ship
        // Implementation details...
    }

    private void Update()
    {
        if (autoRotate && currentShipInstance != null)
        {
            currentShipInstance.transform.Rotate(Vector3.up,
                rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    private void DisableGameplayComponents(GameObject ship)
    {
        var controller = ship.GetComponent<ShipController>();
        if (controller != null) controller.enabled = false;

        var rigidbody = ship.GetComponent<Rigidbody>();
        if (rigidbody != null) rigidbody.isKinematic = true;

        var colliders = ship.GetComponents<Collider>();
        foreach (var col in colliders) col.enabled = false;
    }

    private void PositionCameraForShip(ShipTypeDefinition shipType)
    {
        // Adjust camera distance based on ship size
        float cameraDistance = 10f;

        switch (shipType.shipClass)
        {
            case ShipClass.Light:
                cameraDistance = 8f;
                break;
            case ShipClass.Medium:
                cameraDistance = 10f;
                break;
            case ShipClass.Heavy:
                cameraDistance = 12f;
                break;
        }

        previewCamera.transform.position = shipAnchor.position +
            new Vector3(0, 2f, -cameraDistance);
        previewCamera.transform.LookAt(shipAnchor.position);
    }
}
```

---

## 6. Ship Prefab Variant Architecture

### Prefab Structure

```
ShipPrefabs/
├── LightFighter/
│   ├── LightFighter_Base.prefab
│   ├── Variants/
│   │   ├── LightFighter_Interceptor.prefab (mesh variant)
│   │   ├── LightFighter_Scout.prefab (mesh variant)
│   │   └── LightFighter_Racer.prefab (mesh variant)
│   └── Materials/
│       ├── LightFighter_Primary.mat
│       ├── LightFighter_Secondary.mat
│       └── LightFighter_Accent.mat
├── MediumFighter/
│   ├── MediumFighter_Base.prefab
│   ├── Variants/
│   │   ├── MediumFighter_Assault.prefab
│   │   └── MediumFighter_Defender.prefab
│   └── Materials/...
└── HeavyCruiser/
    ├── HeavyCruiser_Base.prefab
    ├── Variants/
    │   ├── HeavyCruiser_Dreadnought.prefab
    │   └── HeavyCruiser_Battleship.prefab
    └── Materials/...
```

### Base Prefab Component Hierarchy

```
ShipPrefab
├── ShipController (Component)
├── ShipStatsComponent (Component)
├── HitboxNormalizer (Component)
├── ShipColorCustomizer (Component)
├── Rigidbody (Component)
├── SphereCollider/BoxCollider (Component - Standardized)
├── Model (GameObject)
│   ├── Hull (MeshRenderer)
│   ├── Wings (MeshRenderer)
│   ├── Cockpit (MeshRenderer)
│   └── Engines (MeshRenderer)
├── VFX (GameObject)
│   ├── EngineParticles (ParticleSystem)
│   ├── ThrusterParticles (ParticleSystem)
│   └── ShieldEffect (ParticleSystem)
├── Audio (GameObject)
│   ├── EngineAudioSource (AudioSource)
│   └── WeaponAudioSource (AudioSource)
└── WeaponSlots (GameObject)
    ├── ProjectileSpawnPoint (Transform)
    └── MuzzleFlashEffect (ParticleSystem)
```

### Prefab Variant System

```csharp
[RequireComponent(typeof(ShipController))]
public class ShipPrefabVariant : MonoBehaviour
{
    [Header("Variant Configuration")]
    public ShipTypeDefinition shipTypeDefinition;
    public string variantName;

    [Header("Mesh Overrides")]
    public GameObject meshVariant; // Different visual mesh

    [Header("Shared Components (DO NOT OVERRIDE)")]
    [ReadOnly] public ShipController controller;
    [ReadOnly] public ShipStatsComponent stats;
    [ReadOnly] public HitboxNormalizer hitbox;

    private void Awake()
    {
        ValidatePrefabConfiguration();
        ApplyShipTypeDefinition();
    }

    private void ValidatePrefabConfiguration()
    {
        controller = GetComponent<ShipController>();
        stats = GetComponent<ShipStatsComponent>();
        hitbox = GetComponent<HitboxNormalizer>();

        if (controller == null)
            Debug.LogError($"ShipPrefabVariant {name} missing ShipController!");

        if (stats == null)
            Debug.LogError($"ShipPrefabVariant {name} missing ShipStatsComponent!");

        if (hitbox == null)
            Debug.LogError($"ShipPrefabVariant {name} missing HitboxNormalizer!");
    }

    private void ApplyShipTypeDefinition()
    {
        if (shipTypeDefinition == null)
        {
            Debug.LogError($"ShipPrefabVariant {name} missing ShipTypeDefinition!");
            return;
        }

        // Apply stats from ScriptableObject
        stats.InitializeFromDefinition(shipTypeDefinition);

        // Ensure hitbox is normalized
        hitbox.NormalizeHitbox();
    }
}
```

---

## 7. Data-Driven Configuration

### JSON Configuration Structure

```json
{
  "shipTypes": [
    {
      "shipName": "Raptor",
      "shipClass": "Light",
      "description": "Fast and agile interceptor",
      "stats": {
        "maxHealth": 60,
        "moveSpeed": 12,
        "rotationSpeed": 180,
        "fireCooldown": 0.3,
        "projectileDamage": 15,
        "mass": 1.0
      },
      "hitbox": {
        "shape": "Sphere",
        "radius": 2.0
      },
      "projectile": {
        "defaultVariant": "LaserBlue",
        "allowCustomization": true,
        "customizableVariants": ["LaserBlue", "LaserGreen", "PlasmaBolt"]
      },
      "colorPresets": [
        "DefaultBlue",
        "CrimsonStrike",
        "EmeraldHunter"
      ],
      "unlock": {
        "isDefaultUnlocked": true,
        "unlockLevel": 0,
        "unlockCost": 0
      }
    },
    {
      "shipName": "Guardian",
      "shipClass": "Medium",
      "description": "Balanced fighter with versatility",
      "stats": {
        "maxHealth": 100,
        "moveSpeed": 8,
        "rotationSpeed": 120,
        "fireCooldown": 0.4,
        "projectileDamage": 20,
        "mass": 1.5
      },
      "hitbox": {
        "shape": "Sphere",
        "radius": 2.0
      },
      "projectile": {
        "defaultVariant": "PlasmaBolt",
        "allowCustomization": false
      },
      "colorPresets": [
        "DefaultBlue",
        "RoyalPurple",
        "SolarFlare"
      ],
      "unlock": {
        "isDefaultUnlocked": false,
        "unlockLevel": 5,
        "unlockCost": 1000
      }
    },
    {
      "shipName": "Titan",
      "shipClass": "Heavy",
      "description": "Heavily armored battleship",
      "stats": {
        "maxHealth": 150,
        "moveSpeed": 5,
        "rotationSpeed": 80,
        "fireCooldown": 0.6,
        "projectileDamage": 30,
        "mass": 2.5
      },
      "hitbox": {
        "shape": "Box",
        "bounds": [2.0, 2.0, 2.0]
      },
      "projectile": {
        "defaultVariant": "HeavyCannon",
        "allowCustomization": false
      },
      "colorPresets": [
        "DefaultBlue",
        "CrimsonStrike"
      ],
      "unlock": {
        "isDefaultUnlocked": false,
        "unlockLevel": 15,
        "unlockCost": 5000
      }
    }
  ],

  "globalSettings": {
    "projectileSpeed": 20.0,
    "projectileLifetime": 3.0,
    "standardHitboxRadius": 2.0,
    "minimumColorBrightness": 0.3
  }
}
```

### Configuration Loader

```csharp
public class ShipConfigurationLoader : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private TextAsset configurationJSON;

    [Header("ScriptableObject Mapping")]
    [SerializeField] private List<ShipTypeDefinition> shipDefinitions;
    [SerializeField] private List<ColorPresetDefinition> colorPresets;
    [SerializeField] private List<ProjectileVariantDefinition> projectileVariants;

    public static ShipConfigurationLoader Instance { get; private set; }

    private ShipConfigData configData;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadConfiguration();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadConfiguration()
    {
        if (configurationJSON == null)
        {
            Debug.LogError("Ship configuration JSON not assigned!");
            return;
        }

        try
        {
            configData = JsonUtility.FromJson<ShipConfigData>(configurationJSON.text);
            ValidateConfiguration();
            ApplyGlobalSettings();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to load ship configuration: {e.Message}");
        }
    }

    private void ValidateConfiguration()
    {
        // Validate hitbox consistency
        foreach (var shipType in configData.shipTypes)
        {
            if (shipType.hitbox.radius != configData.globalSettings.standardHitboxRadius)
            {
                Debug.LogWarning($"Ship {shipType.shipName} hitbox radius mismatch! " +
                                $"Expected: {configData.globalSettings.standardHitboxRadius}, " +
                                $"Got: {shipType.hitbox.radius}");
            }
        }
    }

    private void ApplyGlobalSettings()
    {
        ProjectileConfig.STANDARD_PROJECTILE_SPEED =
            configData.globalSettings.projectileSpeed;
        ProjectileConfig.STANDARD_PROJECTILE_LIFETIME =
            configData.globalSettings.projectileLifetime;
        HitboxNormalizer.STANDARD_HITBOX_RADIUS =
            configData.globalSettings.standardHitboxRadius;
    }

    public ShipTypeDefinition GetShipDefinition(string shipName)
    {
        return shipDefinitions.FirstOrDefault(ship =>
            ship.shipName.Equals(shipName, System.StringComparison.OrdinalIgnoreCase));
    }
}

[System.Serializable]
public class ShipConfigData
{
    public List<ShipTypeData> shipTypes;
    public GlobalSettingsData globalSettings;
}

[System.Serializable]
public class ShipTypeData
{
    public string shipName;
    public string shipClass;
    public string description;
    public ShipStatsData stats;
    public HitboxData hitbox;
    public ProjectileConfigData projectile;
    public List<string> colorPresets;
    public UnlockData unlock;
}

[System.Serializable]
public class ShipStatsData
{
    public float maxHealth;
    public float moveSpeed;
    public float rotationSpeed;
    public float fireCooldown;
    public float projectileDamage;
    public float mass;
}

[System.Serializable]
public class HitboxData
{
    public string shape;
    public float radius;
    public float[] bounds;
}

[System.Serializable]
public class ProjectileConfigData
{
    public string defaultVariant;
    public bool allowCustomization;
    public List<string> customizableVariants;
}

[System.Serializable]
public class UnlockData
{
    public bool isDefaultUnlocked;
    public int unlockLevel;
    public int unlockCost;
}

[System.Serializable]
public class GlobalSettingsData
{
    public float projectileSpeed;
    public float projectileLifetime;
    public float standardHitboxRadius;
    public float minimumColorBrightness;
}
```

---

## 8. Player Data Persistence

### ShipConfiguration Model

```csharp
[System.Serializable]
public class ShipConfiguration
{
    public ShipTypeDefinition shipType;
    public ColorPresetDefinition colorPreset;
    public ProjectileVariantDefinition projectileVariant;

    public string Serialize()
    {
        var data = new ShipConfigSerializable
        {
            shipTypeName = shipType?.shipName,
            colorPresetName = colorPreset?.presetName,
            projectileVariantName = projectileVariant?.variantName
        };
        return JsonUtility.ToJson(data);
    }

    public static ShipConfiguration Deserialize(string json)
    {
        var data = JsonUtility.FromJson<ShipConfigSerializable>(json);
        var loader = ShipConfigurationLoader.Instance;

        return new ShipConfiguration
        {
            shipType = loader.GetShipDefinition(data.shipTypeName),
            colorPreset = loader.GetColorPreset(data.colorPresetName),
            projectileVariant = loader.GetProjectileVariant(data.projectileVariantName)
        };
    }
}

[System.Serializable]
private class ShipConfigSerializable
{
    public string shipTypeName;
    public string colorPresetName;
    public string projectileVariantName;
}
```

### PlayerDataService

```csharp
public class PlayerDataService : MonoBehaviour
{
    public static PlayerDataService Instance { get; private set; }

    private const string SHIP_CONFIG_KEY = "PlayerShipConfig";
    private const string UNLOCKED_SHIPS_KEY = "UnlockedShips";
    private const string UNLOCKED_COLORS_KEY = "UnlockedColors";
    private const string UNLOCKED_PROJECTILES_KEY = "UnlockedProjectiles";

    private ShipConfiguration currentShipConfig;
    private HashSet<string> unlockedShips;
    private HashSet<string> unlockedColors;
    private HashSet<string> unlockedProjectiles;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadPlayerData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadPlayerData()
    {
        // Load ship configuration
        string configJson = PlayerPrefs.GetString(SHIP_CONFIG_KEY, null);
        if (!string.IsNullOrEmpty(configJson))
        {
            currentShipConfig = ShipConfiguration.Deserialize(configJson);
        }

        // Load unlocked items
        unlockedShips = LoadStringSet(UNLOCKED_SHIPS_KEY);
        unlockedColors = LoadStringSet(UNLOCKED_COLORS_KEY);
        unlockedProjectiles = LoadStringSet(UNLOCKED_PROJECTILES_KEY);
    }

    public void SaveShipConfiguration(ShipConfiguration config)
    {
        currentShipConfig = config;
        string json = config.Serialize();
        PlayerPrefs.SetString(SHIP_CONFIG_KEY, json);
        PlayerPrefs.Save();
    }

    public ShipConfiguration GetLastShipConfiguration()
    {
        return currentShipConfig;
    }

    public bool IsShipUnlocked(string shipName)
    {
        return unlockedShips.Contains(shipName);
    }

    public void UnlockShip(string shipName)
    {
        unlockedShips.Add(shipName);
        SaveStringSet(UNLOCKED_SHIPS_KEY, unlockedShips);
    }

    public bool IsColorPresetUnlocked(string presetName)
    {
        return unlockedColors.Contains(presetName);
    }

    public void UnlockColorPreset(string presetName)
    {
        unlockedColors.Add(presetName);
        SaveStringSet(UNLOCKED_COLORS_KEY, unlockedColors);
    }

    public bool IsProjectileUnlocked(string variantName)
    {
        return unlockedProjectiles.Contains(variantName);
    }

    public void UnlockProjectile(string variantName)
    {
        unlockedProjectiles.Add(variantName);
        SaveStringSet(UNLOCKED_PROJECTILES_KEY, unlockedProjectiles);
    }

    private HashSet<string> LoadStringSet(string key)
    {
        string json = PlayerPrefs.GetString(key, "[]");
        var list = JsonUtility.FromJson<StringListWrapper>(json);
        return list != null ? new HashSet<string>(list.items) : new HashSet<string>();
    }

    private void SaveStringSet(string key, HashSet<string> set)
    {
        var wrapper = new StringListWrapper { items = set.ToList() };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(key, json);
        PlayerPrefs.Save();
    }

    [System.Serializable]
    private class StringListWrapper
    {
        public List<string> items;
    }
}
```

---

## 9. Testing & Validation

### Unit Tests

```csharp
using NUnit.Framework;
using UnityEngine;

public class ShipCustomizationSystemTests
{
    [Test]
    public void AllShips_HaveIdenticalHitboxVolumes()
    {
        var shipLoader = Object.FindObjectOfType<ShipConfigurationLoader>();
        var ships = shipLoader.GetAllShipDefinitions();

        float standardVolume = CalculateStandardHitboxVolume();

        foreach (var ship in ships)
        {
            var prefab = ship.shipPrefab;
            var normalizer = prefab.GetComponent<HitboxNormalizer>();
            Assert.IsNotNull(normalizer, $"Ship {ship.shipName} missing HitboxNormalizer");

            var collider = prefab.GetComponent<Collider>();
            float volume = CalculateColliderVolume(collider);

            Assert.AreEqual(standardVolume, volume, 0.01f,
                $"Ship {ship.shipName} hitbox volume mismatch");
        }
    }

    [Test]
    public void AllProjectiles_HaveSameSpeed()
    {
        var projectileLoader = Object.FindObjectOfType<ShipConfigurationLoader>();
        var projectiles = projectileLoader.GetAllProjectileVariants();

        float standardSpeed = ProjectileConfig.STANDARD_PROJECTILE_SPEED;

        foreach (var projectile in projectiles)
        {
            Assert.AreEqual(standardSpeed, projectile.speed,
                $"Projectile {projectile.variantName} speed mismatch");
        }
    }

    [Test]
    public void AllColorPresets_MeetBrightnessRequirements()
    {
        var colorLoader = Object.FindObjectOfType<ShipConfigurationLoader>();
        var presets = colorLoader.GetAllColorPresets();

        float minBrightness = 0.3f;

        foreach (var preset in presets)
        {
            float brightness = CalculateColorBrightness(preset.primaryColor);
            Assert.GreaterOrEqual(brightness, minBrightness,
                $"ColorPreset {preset.presetName} primary color too dark");
        }
    }

    [Test]
    public void ShipSelection_PersistsAcrossSessions()
    {
        var dataService = new PlayerDataService();
        var testConfig = CreateTestShipConfiguration();

        dataService.SaveShipConfiguration(testConfig);
        var loaded = dataService.GetLastShipConfiguration();

        Assert.AreEqual(testConfig.shipType.shipName, loaded.shipType.shipName);
        Assert.AreEqual(testConfig.colorPreset.presetName, loaded.colorPreset.presetName);
    }

    private float CalculateStandardHitboxVolume()
    {
        float r = HitboxNormalizer.STANDARD_HITBOX_RADIUS;
        return (4f/3f) * Mathf.PI * Mathf.Pow(r, 3);
    }

    private float CalculateColliderVolume(Collider col)
    {
        if (col is SphereCollider sphere)
        {
            return (4f/3f) * Mathf.PI * Mathf.Pow(sphere.radius, 3);
        }
        else if (col is BoxCollider box)
        {
            return box.size.x * box.size.y * box.size.z;
        }
        return 0f;
    }

    private float CalculateColorBrightness(Color color)
    {
        return (color.r + color.g + color.b) / 3f;
    }
}
```

---

## 10. Performance Considerations

### Object Pooling for Projectiles

```csharp
public class ProjectilePool : MonoBehaviour
{
    [Header("Pool Configuration")]
    [SerializeField] private int initialPoolSize = 50;
    [SerializeField] private int maxPoolSize = 200;

    private Dictionary<string, Queue<GameObject>> projectilePools;
    private Dictionary<string, GameObject> projectilePrefabs;

    public static ProjectilePool Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializePools();
        }
    }

    private void InitializePools()
    {
        projectilePools = new Dictionary<string, Queue<GameObject>>();
        projectilePrefabs = new Dictionary<string, GameObject>();

        // Pre-populate pools for common projectile variants
        var loader = ShipConfigurationLoader.Instance;
        var variants = loader.GetAllProjectileVariants();

        foreach (var variant in variants)
        {
            CreatePool(variant.variantName, variant.projectilePrefab, initialPoolSize);
        }
    }

    private void CreatePool(string variantName, GameObject prefab, int size)
    {
        projectilePrefabs[variantName] = prefab;
        projectilePools[variantName] = new Queue<GameObject>();

        for (int i = 0; i < size; i++)
        {
            var obj = Instantiate(prefab, transform);
            obj.SetActive(false);
            projectilePools[variantName].Enqueue(obj);
        }
    }

    public GameObject GetProjectile(string variantName, Vector3 position, Quaternion rotation)
    {
        if (!projectilePools.ContainsKey(variantName))
        {
            Debug.LogError($"Projectile pool for {variantName} not found!");
            return null;
        }

        GameObject obj;

        if (projectilePools[variantName].Count > 0)
        {
            obj = projectilePools[variantName].Dequeue();
        }
        else
        {
            // Pool exhausted, create new instance
            obj = Instantiate(projectilePrefabs[variantName], transform);
        }

        obj.transform.position = position;
        obj.transform.rotation = rotation;
        obj.SetActive(true);

        return obj;
    }

    public void ReturnProjectile(string variantName, GameObject obj)
    {
        if (projectilePools[variantName].Count < maxPoolSize)
        {
            obj.SetActive(false);
            projectilePools[variantName].Enqueue(obj);
        }
        else
        {
            Destroy(obj);
        }
    }
}
```

### Material Instancing

```csharp
public class ShipMaterialInstanceManager : MonoBehaviour
{
    private Material[] instancedMaterials;
    private Renderer shipRenderer;

    private void Awake()
    {
        shipRenderer = GetComponent<Renderer>();

        // Create material instances to avoid modifying shared materials
        instancedMaterials = shipRenderer.materials;

        // Unity automatically creates instances when accessing .materials
        // Store them to avoid repeated allocations
        shipRenderer.materials = instancedMaterials;
    }

    public void SetMaterialColor(int materialIndex, string propertyName, Color color)
    {
        if (materialIndex < instancedMaterials.Length)
        {
            instancedMaterials[materialIndex].SetColor(propertyName, color);
        }
    }

    private void OnDestroy()
    {
        // Clean up instanced materials
        if (instancedMaterials != null)
        {
            foreach (var mat in instancedMaterials)
            {
                if (mat != null) Destroy(mat);
            }
        }
    }
}
```

---

## Summary

The Ship Customization System provides:

### ✅ Competitive Balance
- Standardized hitboxes (identical volumes)
- Consistent projectile speeds
- Curated color presets (no camouflage advantage)

### ✅ Player Expression
- 3 ship classes with distinct playstyles
- Visual mesh variants per ship
- Color customization with presets
- Projectile visual variants (where allowed)

### ✅ Data-Driven Design
- ScriptableObject-based configuration
- JSON configuration support
- Easy balancing and tuning
- Runtime validation

### ✅ Robust Architecture
- Prefab variant system
- Object pooling for performance
- Material instancing
- Comprehensive testing

### ✅ Player Progression
- Ship unlock system
- Color preset unlocks
- Projectile variant unlocks
- Persistent player data

---

## Implementation Files

### Required ScriptableObjects
1. `/Assets/ScriptableObjects/Ships/` - ShipTypeDefinition assets
2. `/Assets/ScriptableObjects/ColorPresets/` - ColorPresetDefinition assets
3. `/Assets/ScriptableObjects/Projectiles/` - ProjectileVariantDefinition assets

### Required Scripts
1. `/src/Gameplay/Ships/ShipTypeDefinition.cs`
2. `/src/Gameplay/Ships/HitboxNormalizer.cs`
3. `/src/Customization/ColorPresetDefinition.cs`
4. `/src/Customization/ShipColorCustomizer.cs`
5. `/src/Customization/ProjectileVariantDefinition.cs`
6. `/src/Customization/ProjectileController.cs`
7. `/src/UI/ShipSelectionManager.cs`
8. `/src/UI/ShipPreviewRenderer.cs`
9. `/src/Data/PlayerDataService.cs`
10. `/src/Configuration/ShipConfigurationLoader.cs`

### Required Prefabs
1. `/Assets/Prefabs/Ships/LightFighter/` - Light fighter variants
2. `/Assets/Prefabs/Ships/MediumFighter/` - Medium fighter variants
3. `/Assets/Prefabs/Ships/HeavyCruiser/` - Heavy cruiser variants
4. `/Assets/Prefabs/Projectiles/` - Projectile variants

### Configuration Files
1. `/Assets/Configuration/ShipConfiguration.json` - Master ship config
2. `/Assets/Configuration/ColorPresets.json` - Color preset definitions

---

**Architecture Status**: ✅ Complete and ready for implementation
