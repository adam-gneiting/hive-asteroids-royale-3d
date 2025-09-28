# Hive Asteroids Royale 3D - Visual Style Guide

## Overview

This document defines the visual style, technical art requirements, and aesthetic guidelines for "Hive Asteroids Royale 3D". The game combines realistic sci-fi elements with stylized enhancements to create an engaging mobile space combat experience.

## Art Direction Philosophy

### Core Visual Principles
- **Realistic Foundation**: Grounded in believable physics and materials
- **Stylized Enhancement**: Exaggerated effects and colors for gameplay clarity
- **Mobile Optimization**: Every asset designed with performance constraints in mind
- **Readability First**: Clear visual communication over pure realism

### Visual Pillars
1. **Cinematic Space Combat**: Epic battles with Hollywood-inspired effects
2. **Technical Precision**: Clean, engineered look for spaceships and UI
3. **Cosmic Wonder**: Beautiful space environments that inspire awe
4. **Tactical Clarity**: Visual design supports strategic gameplay

## Color Palette

### Primary Colors
- **Deep Space Blue**: #0B1426 (Background, UI base)
- **Stellar White**: #E8F4FD (Text, highlights)
- **Nebula Purple**: #6B46C1 (Accent, special effects)
- **Plasma Blue**: #0EA5E9 (Friendly forces, shields)
- **Warning Orange**: #F59E0B (Alerts, explosions)
- **Danger Red**: #DC2626 (Enemy forces, damage)

### Secondary Colors
- **Asteroid Gray**: #6B7280 (Environmental objects)
- **Metal Silver**: #9CA3AF (Ship hulls, structures)
- **Energy Green**: #10B981 (Positive feedback, power-ups)
- **Void Black**: #000000 (Deep space, shadows)

### Gradient Combinations
```css
/* Engine Trails */
blue-to-white: linear-gradient(0deg, #0EA5E9 0%, #E8F4FD 100%)

/* Explosions */
orange-to-red: linear-gradient(45deg, #F59E0B 0%, #DC2626 100%)

/* Shields */
blue-to-purple: linear-gradient(90deg, #0EA5E9 0%, #6B46C1 100%)

/* Space Background */
deep-space: radial-gradient(circle, #0B1426 0%, #000000 100%)
```

## Material Design Standards

### Spaceship Materials

#### Primary Hull Material
- **Base Color**: Metallic gray with subtle blue tint
- **Metallic Value**: 0.8-0.9
- **Roughness**: 0.3-0.5 (worn metal look)
- **Normal Detail**: Panel lines, rivets, wear patterns
- **Emission**: Blue accent lights for engines and systems

#### Secondary Hull Material
- **Base Color**: Darker gray for contrast
- **Metallic Value**: 0.6-0.8
- **Roughness**: 0.4-0.6
- **Normal Detail**: Different panel texture
- **Emission**: Orange/red for warning systems

#### Glass/Cockpit Material
- **Base Color**: Transparent blue tint
- **Metallic Value**: 0.1
- **Roughness**: 0.05 (very smooth)
- **Emission**: Subtle interior lighting
- **Special**: Fresnel reflection for realism

### Asteroid Materials

#### Rock Surface
- **Base Color**: Gray-brown with color variation
- **Metallic Value**: 0.0-0.1
- **Roughness**: 0.8-0.9 (very rough)
- **Normal Detail**: Heavy surface detail, cracks
- **Height Maps**: Displacement for surface variation

#### Metal Ore Veins
- **Base Color**: Metallic silver/gold
- **Metallic Value**: 0.9-1.0
- **Roughness**: 0.2-0.4
- **Emission**: Subtle glow for rare materials
- **Integration**: Seamlessly blended with rock

### Space Environment Materials

#### Nebula Clouds
- **Rendering**: Volumetric or billboard sprites
- **Colors**: Purple, blue, pink gradients
- **Animation**: Slow drift and subtle pulsing
- **Transparency**: Alpha blended for depth

#### Star Field
- **Implementation**: Skybox with parallax layers
- **Density**: Varied star sizes and brightness
- **Colors**: White, blue, yellow star colors
- **Animation**: Subtle twinkling effect

## Visual Effects Style

### Explosion Effects

#### Small Explosions (Weapon Hits)
- **Duration**: 0.5-1.0 seconds
- **Colors**: Orange to white core, red outer
- **Particles**: 200-500 particles max
- **Shape**: Spherical burst with directional bias
- **Secondary**: Sparks and debris particles

#### Large Explosions (Ship Destruction)
- **Duration**: 2-3 seconds
- **Colors**: White core, orange-red expansion
- **Particles**: 1000-2000 particles max
- **Shape**: Asymmetrical, realistic
- **Secondary**: Shockwave, debris field

### Engine Trails

#### Main Thrusters
- **Length**: 3-5x ship length
- **Width**: Tapered from thruster to point
- **Colors**: Blue-white gradient
- **Animation**: Flickering intensity based on thrust
- **Optimization**: Ribbon particles for mobile

#### Maneuvering Thrusters
- **Length**: 1-2x thruster size
- **Colors**: Pure blue
- **Behavior**: Short bursts during direction changes
- **Particles**: Minimal count for performance

### Weapon Effects

#### Laser Weapons
- **Beam Style**: Solid core with energy outline
- **Colors**: Red (enemy), blue (player), green (special)
- **Animation**: Instant travel with brief fade
- **Impact**: Bright flash with sparks

#### Plasma Weapons
- **Projectile**: Glowing orb with trailing energy
- **Colors**: Purple-white core with outer glow
- **Animation**: Visible travel time
- **Impact**: Energy explosion with electromagnetic distortion

#### Missile Weapons
- **Trail**: Smoke with exhaust flame
- **Colors**: White smoke, orange flame
- **Animation**: Visible projectile with realistic physics
- **Impact**: Large explosion with debris

### Shield Effects

#### Energy Shields
- **Appearance**: Translucent energy field
- **Colors**: Blue-cyan with electric patterns
- **Animation**: Ripple effects on impact
- **Visibility**: Only visible when active or hit

#### Impact Visualization
- **Hit Pattern**: Hexagonal or circular ripples
- **Colors**: Shield color intensification at impact point
- **Duration**: 0.2-0.5 seconds
- **Sound Sync**: Synchronized with audio feedback

## UI Visual Design

### HUD Elements

#### Health/Shield Bars
- **Style**: Sleek, minimal design
- **Colors**: Green (health), blue (shield)
- **Animation**: Smooth transitions, damage flicker
- **Layout**: Corner-mounted for mobile thumb zones

#### Targeting Reticle
- **Style**: Geometric, high-tech appearance
- **Colors**: Dynamic based on target type
- **Animation**: Lock-on sequences, range indication
- **Feedback**: Clear hit confirmation

#### Minimap/Radar
- **Style**: Circular radar design
- **Colors**: Green background, white contacts
- **Information**: Enemy/friendly/neutral indicators
- **Scale**: Adjustable zoom levels

### Menu Systems

#### Main Menu
- **Background**: Animated space scene
- **Style**: Clean, futuristic typography
- **Colors**: Primary palette with accent highlights
- **Navigation**: Touch-optimized button sizes

#### In-Game Menus
- **Background**: Semi-transparent overlays
- **Style**: Consistent with HUD design
- **Performance**: Optimized for gameplay continuation
- **Accessibility**: Clear contrast and readability

## Technical Art Specifications

### Model Complexity Guidelines

#### Player Spaceships
- **LOD 0 (Close)**: 5,000-8,000 triangles
- **LOD 1 (Medium)**: 2,500-4,000 triangles
- **LOD 2 (Far)**: 1,000-2,000 triangles
- **LOD 3 (Very Far)**: 200-500 triangles
- **Impostor**: 2 triangles with high-quality texture

#### Enemy Spaceships
- **LOD 0**: 2,000-4,000 triangles
- **LOD 1**: 1,000-2,000 triangles
- **LOD 2**: 500-1,000 triangles
- **LOD 3**: 100-300 triangles

#### Asteroids
- **LOD 0**: 1,000-2,000 triangles
- **LOD 1**: 500-1,000 triangles
- **LOD 2**: 200-500 triangles
- **LOD 3**: 50-100 triangles

### Texture Resolution Standards

#### Spaceships
- **Albedo**: 1024x1024 (hero ships), 512x512 (others)
- **Normal**: 1024x1024 (hero ships), 512x512 (others)
- **Metallic/Roughness**: 512x512 (packed RGBA)
- **Emission**: 512x512 (only when needed)

#### Environment
- **Skybox**: 2048x2048 (cube map faces)
- **Asteroid Textures**: 512x512
- **VFX Textures**: 256x256 (maximum)
- **UI Elements**: 512x512 (maximum)

### Animation Requirements

#### Ship Animations
- **Idle Float**: Subtle bobbing and rotation
- **Engine Thrust**: Thruster glow animation
- **Damage States**: Progressive damage visualization
- **Destruction**: Explosion and debris sequence

#### Environmental Animations
- **Asteroid Rotation**: Slow, realistic tumbling
- **Debris Field**: Particle system with physics
- **Nebula Movement**: Subtle flowing animation
- **Star Twinkling**: Animated intensity variation

## Performance Optimization Guidelines

### Mobile-First Approach
- **Triangle Budget**: Strict polygon limits per object
- **Texture Streaming**: Automatic LOD based on distance
- **Effect Culling**: VFX disabled beyond viewing distance
- **Batch Optimization**: Shared materials where possible

### Quality Scaling System
- **Ultra**: Full effects, maximum detail
- **High**: Reduced particle counts, high textures
- **Medium**: Simplified effects, medium textures
- **Low**: Essential effects only, low textures
- **VeryLow**: Compatibility mode for older devices

### Memory Management
- **Texture Compression**: Platform-specific optimization
- **Mesh Compression**: Automatic vertex compression
- **Asset Bundling**: Efficient resource loading
- **Pool Management**: Reuse of effect instances

## Artistic Coherence Standards

### Visual Consistency
- **Style Unity**: All assets follow established guidelines
- **Scale Accuracy**: Realistic proportions maintained
- **Color Harmony**: Consistent palette application
- **Detail Level**: Appropriate detail for viewing distance

### Quality Assurance
- **Reference Standards**: Master reference sheets
- **Review Process**: Artist and technical review
- **Testing Protocol**: Performance validation required
- **Iteration Cycle**: Feedback integration process

## Platform-Specific Considerations

### iOS Optimization
- **Metal Shaders**: Platform-specific optimizations
- **ASTC Compression**: Optimal texture compression
- **Thermal Management**: Quality scaling for heat
- **Retina Support**: High-DPI texture variants

### Android Optimization
- **Vulkan/OpenGL**: Multi-API support
- **ETC2 Compression**: Android-optimized textures
- **Fragment Complexity**: Simplified shaders for Mali/Adreno
- **Memory Constraints**: Efficient resource usage

## Future Visual Enhancements

### Potential Features
- **Ray-Traced Reflections**: For high-end devices
- **Volumetric Lighting**: Enhanced atmosphere
- **Advanced Post-Processing**: Screen-space effects
- **Procedural Details**: Runtime detail generation

### Scalability Planning
- **Next-Gen Support**: Preparation for future hardware
- **AR/VR Compatibility**: Potential platform expansion
- **HDR Support**: Enhanced color range
- **Variable Rate Shading**: Selective quality optimization

This visual style guide ensures consistent, high-quality visuals across all aspects of "Hive Asteroids Royale 3D" while maintaining optimal performance on mobile devices.