# Unity Mobile Setup Guide - Hive Asteroids Royale 3D

## Overview

This guide covers the complete setup for Unity 3D mobile development following SPARC methodology and CLAUDE.md architectural principles.

## Project Structure

```
hive-asteriods-royal-3d/
├── src/
│   ├── Scripts/
│   │   ├── Core/          # Core systems (Performance, Managers)
│   │   ├── Input/         # Input handling (Touch, Mobile)
│   │   ├── Camera/        # Camera controllers
│   │   ├── Gameplay/      # Game logic
│   │   └── UI/           # User interface
│   ├── Shaders/          # Custom shaders
│   ├── Materials/        # Material assets
│   ├── Prefabs/          # Prefab assets
│   └── Scenes/           # Game scenes
├── tests/
│   ├── Unit/             # Unit tests
│   ├── Integration/      # Integration tests
│   └── Performance/      # Performance tests
├── docs/
│   ├── Architecture/     # System design docs
│   ├── API/             # API documentation
│   └── Setup/           # Setup guides
├── config/
│   ├── Build/           # Build configurations
│   ├── Quality/         # Quality settings
│   ├── Input/           # Input system configs
│   └── URP/            # Universal Render Pipeline
├── scripts/
│   ├── Build/           # Build automation
│   ├── Deploy/          # Deployment scripts
│   └── Tools/           # Development tools
└── examples/
    ├── Demos/           # Demo scenes
    └── Samples/         # Code samples
```

## Mobile Optimization Features

### 1. Performance Management
- **Adaptive Quality System**: Automatically adjusts quality based on device performance
- **Thermal Throttling**: Prevents overheating on mobile devices
- **Memory Management**: Efficient memory usage with object pooling
- **Battery Optimization**: Power-efficient rendering and update cycles

### 2. Input System
- **Modern Unity Input System**: Touch-first design with multi-touch support
- **Gesture Recognition**: Tap, drag, pinch, and rotation gestures
- **Platform Adaptive**: Seamless keyboard/mouse fallback for testing

### 3. Camera Control
- **Touch-Based Navigation**: Smooth pan, zoom, and rotation
- **Mobile-Optimized**: Efficient update cycles and smooth interpolation
- **Configurable Limits**: Boundary constraints and zoom limits

### 4. Universal Render Pipeline (URP)
- **Mobile-First Configuration**: Optimized for mobile GPU architectures
- **Adaptive Performance Integration**: Dynamic quality adjustment
- **Efficient Lighting**: Single cascade shadows, optimized light counts

## Setup Instructions

### 1. Unity Configuration

**Required Unity Version**: 2022.3.20f1 or later

**Required Packages**:
```
com.unity.render-pipelines.universal
com.unity.inputsystem
com.unity.mobile.notifications
com.unity.analytics
com.unity.addressables
com.unity.test-framework
```

### 2. Platform Settings

#### iOS Configuration
- **Minimum iOS Version**: 12.0
- **Target Architecture**: ARM64
- **Scripting Backend**: IL2CPP
- **Managed Code Stripping**: High
- **Compression**: ASTC

#### Android Configuration
- **Minimum API Level**: 21 (Android 5.0)
- **Target API Level**: 33 (Android 13)
- **Architectures**: ARM64, ARMv7
- **Scripting Backend**: IL2CPP
- **Compression**: ETC2

### 3. Quality Settings

The project includes three quality levels:

- **Low**: For older/budget devices (render scale 0.75x)
- **Medium**: For typical mobile devices (render scale 1.0x)
- **High**: For premium devices (render scale 1.0x + enhanced features)

### 4. Build System

Automated build scripts are available in `/scripts/Build/`:

```bash
# iOS builds
npm run unity:ios

# Android builds
npm run unity:android

# Run tests
npm run unity:test
```

## Development Workflow

### 1. SPARC Methodology Integration

```bash
# Specification phase
npm run sparc:spec

# Architecture phase
npm run sparc:architect

# Test-Driven Development
npm run sparc:tdd

# View available modes
npm run sparc:modes
```

### 2. Testing Strategy

- **Unit Tests**: Component-level testing in `/tests/Unit/`
- **Integration Tests**: System-level testing in `/tests/Integration/`
- **Performance Tests**: Mobile-specific performance validation

### 3. Mobile-Specific Testing

1. **Device Testing**: Test on actual devices across different performance tiers
2. **Thermal Testing**: Monitor temperature during extended gameplay
3. **Battery Testing**: Measure power consumption and optimize accordingly
4. **Network Testing**: Test offline/online connectivity scenarios

## Performance Optimization Guidelines

### 1. Rendering Optimization
- Use URP mobile-optimized settings
- Implement LOD (Level of Detail) systems
- Optimize texture compression (ASTC/ETC2)
- Minimize draw calls through batching

### 2. Memory Management
- Implement object pooling for frequently created objects
- Use Addressable Asset System for efficient loading
- Monitor memory usage with Unity Profiler
- Avoid memory leaks in update cycles

### 3. Input Optimization
- Use modern Input System for better touch handling
- Implement gesture filtering to reduce noise
- Optimize update frequency for input processing

### 4. Battery Life
- Implement adaptive frame rate targeting
- Use efficient rendering techniques
- Minimize background processing
- Implement proper sleep/wake handling

## Common Issues and Solutions

### 1. Performance Issues
- **Low Frame Rate**: Check quality settings and reduce render scale
- **High Memory Usage**: Implement object pooling and asset streaming
- **Thermal Throttling**: Enable adaptive performance system

### 2. Input Issues
- **Touch Not Responding**: Verify Input System package installation
- **Gesture Recognition Problems**: Check touch sensitivity settings
- **Multi-touch Conflicts**: Implement proper gesture prioritization

### 3. Build Issues
- **iOS Build Fails**: Check Xcode version compatibility
- **Android Build Fails**: Verify SDK and NDK versions
- **Missing Dependencies**: Run package resolution in Unity

## Next Steps

1. **Game Implementation**: Start with core gameplay systems
2. **Asset Integration**: Import and optimize game assets
3. **UI Development**: Create mobile-friendly user interface
4. **Testing and Optimization**: Continuous performance monitoring
5. **Platform Deployment**: Prepare for app store submission

## Resources

- [Unity Mobile Optimization Guide](https://docs.unity3d.com/Manual/MobileOptimization.html)
- [URP Mobile Best Practices](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@latest)
- [Unity Input System Documentation](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest)

---

This setup provides a solid foundation for Unity 3D mobile game development with modern optimization techniques and development best practices.