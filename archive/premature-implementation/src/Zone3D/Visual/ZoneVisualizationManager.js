/**
 * Zone Visualization Manager
 * Manages visual effects, countdown displays, and mobile-optimized rendering
 */

import { Vector3 } from '../../../core/math/Vector3.js';

/**
 * Visual Effect Types
 */
export const EffectType = {
    STABLE_PHASE: 'STABLE_PHASE',
    COUNTDOWN_WARNING: 'COUNTDOWN_WARNING',
    SHRINKING_ZONE: 'SHRINKING_ZONE',
    BARRIER_ACTIVATION: 'BARRIER_ACTIVATION',
    PORTAL_TRANSITION: 'PORTAL_TRANSITION',
    TRANSITION_PHASE: 'TRANSITION_PHASE'
};

/**
 * LOD (Level of Detail) Settings
 */
export const LODLevel = {
    LOW: 'LOW',
    MEDIUM: 'MEDIUM',
    HIGH: 'HIGH',
    ULTRA: 'ULTRA'
};

/**
 * Visual Effect Structure
 */
export class VisualEffect {
    constructor(type, position) {
        this.type = type;
        this.position = position.clone();
        this.isActive = false;
        this.intensity = 1.0;
        this.duration = 0;
        this.elapsedTime = 0;
        this.particleSystem = null;
        this.audioSource = null;
        this.materialEffect = null;
    }

    update(deltaTime) {
        if (!this.isActive) return;

        this.elapsedTime += deltaTime;

        // Update intensity over time
        if (this.duration > 0) {
            const progress = this.elapsedTime / this.duration;
            this.intensity = Math.max(0, 1.0 - progress);

            // Deactivate when duration expires
            if (progress >= 1.0) {
                this.isActive = false;
            }
        }

        // Update subsystems
        if (this.particleSystem) {
            this.particleSystem.update(deltaTime);
        }

        if (this.audioSource) {
            this.audioSource.update(deltaTime);
        }

        if (this.materialEffect) {
            this.materialEffect.update(deltaTime);
        }
    }

    destroy() {
        this.isActive = false;
        if (this.particleSystem) this.particleSystem.destroy();
        if (this.audioSource) this.audioSource.destroy();
        if (this.materialEffect) this.materialEffect.destroy();
    }
}

/**
 * Zone Visualization Manager
 * Central manager for all zone-related visual effects
 */
export class ZoneVisualizationManager {
    constructor() {
        this.activeEffects = new Map();
        this.effectPool = new Map();
        this.isInitialized = false;

        // Visual settings
        this.lodLevel = LODLevel.MEDIUM;
        this.mobileOptimization = false;
        this.maxSimultaneousEffects = 50;
        this.effectUpdateFrequency = 60; // Hz

        // Performance tracking
        this.lastUpdateTime = 0;
        this.effectsCreated = 0;
        this.effectsDestroyed = 0;
        this.framesSinceLastUpdate = 0;

        // Countdown display
        this.countdownDisplay = {
            isVisible: false,
            remainingTime: 0,
            position: Vector3.zero(),
            text: '',
            color: '#FF4444',
            fontSize: 48
        };

        // Zone boundary visualization
        this.zoneBoundary = {
            isVisible: true,
            radius: 100,
            height: 50,
            center: Vector3.zero(),
            color: '#00AAFF',
            opacity: 0.3,
            pulseSpeed: 1.0
        };

        // Audio settings
        this.audioEnabled = true;
        this.masterVolume = 1.0;
        this.effectVolume = 0.8;
        this.warningVolume = 1.0;
    }

    /**
     * Initialize the visualization manager
     */
    initialize() {
        this.setupEffectPools();
        this.initializeCountdownDisplay();
        this.initializeZoneBoundary();
        this.isInitialized = true;

        console.log('Zone Visualization Manager initialized');
    }

    /**
     * Setup object pools for effects
     */
    setupEffectPools() {
        const poolSizes = {
            [EffectType.STABLE_PHASE]: 10,
            [EffectType.COUNTDOWN_WARNING]: 20,
            [EffectType.SHRINKING_ZONE]: 15,
            [EffectType.BARRIER_ACTIVATION]: 30,
            [EffectType.PORTAL_TRANSITION]: 25,
            [EffectType.TRANSITION_PHASE]: 10
        };

        for (let [type, size] of Object.entries(poolSizes)) {
            this.effectPool.set(type, []);

            // Pre-create pool objects
            for (let i = 0; i < size; i++) {
                const effect = new VisualEffect(type, Vector3.zero());
                this.effectPool.get(type).push(effect);
            }
        }
    }

    /**
     * Initialize countdown display system
     */
    initializeCountdownDisplay() {
        this.countdownDisplay.element = this.createCountdownElement();
    }

    /**
     * Create countdown display element
     * @returns {Object} Countdown display element
     */
    createCountdownElement() {
        return {
            text: '',
            position: { x: 0.5, y: 0.1 }, // Normalized screen coordinates
            style: {
                fontSize: this.mobileOptimization ? 36 : 48,
                fontWeight: 'bold',
                color: '#FF4444',
                textAlign: 'center',
                textShadow: '2px 2px 4px rgba(0,0,0,0.8)'
            },
            isVisible: false
        };
    }

    /**
     * Initialize zone boundary visualization
     */
    initializeZoneBoundary() {
        this.zoneBoundary.material = this.createZoneBoundaryMaterial();
    }

    /**
     * Create zone boundary material
     * @returns {Object} Zone boundary material
     */
    createZoneBoundaryMaterial() {
        return {
            color: this.zoneBoundary.color,
            opacity: this.zoneBoundary.opacity,
            wireframe: true,
            transparent: true,
            depthWrite: false
        };
    }

    /**
     * Update visualization system
     * @param {number} deltaTime - Time since last update
     * @param {Object} zoneConfig - Zone configuration
     */
    update(deltaTime, zoneConfig) {
        this.lastUpdateTime += deltaTime;
        this.framesSinceLastUpdate++;

        // Update at target frequency
        if (this.shouldUpdateThisFrame()) {
            this.updateActiveEffects(deltaTime);
            this.updateCountdownDisplay(deltaTime);
            this.updateZoneBoundary(deltaTime, zoneConfig);
            this.updateAudioEffects(deltaTime);

            this.framesSinceLastUpdate = 0;
        }

        // Clean up completed effects
        this.cleanupCompletedEffects();
    }

    /**
     * Check if should update this frame based on target frequency
     * @returns {boolean} True if should update
     */
    shouldUpdateThisFrame() {
        if (this.mobileOptimization) {
            // Reduce update frequency for mobile
            return this.framesSinceLastUpdate >= 2; // 30 FPS instead of 60
        }

        return true; // Update every frame for desktop
    }

    /**
     * Update all active effects
     * @param {number} deltaTime - Time since last update
     */
    updateActiveEffects(deltaTime) {
        for (let [id, effect] of this.activeEffects) {
            effect.update(deltaTime);

            if (!effect.isActive) {
                this.returnEffectToPool(effect);
                this.activeEffects.delete(id);
                this.effectsDestroyed++;
            }
        }
    }

    /**
     * Show stable phase effects
     */
    showStablePhaseEffects() {
        const effect = this.createEffect(EffectType.STABLE_PHASE, Vector3.zero());

        if (effect) {
            effect.intensity = 0.5;
            effect.duration = 0; // Indefinite
            this.configureStablePhaseEffect(effect);
        }
    }

    /**
     * Configure stable phase effect
     * @param {VisualEffect} effect - Effect to configure
     */
    configureStablePhaseEffect(effect) {
        // Gentle ambient glow around zone boundary
        effect.particleSystem = {
            particleCount: this.mobileOptimization ? 50 : 100,
            emissionRate: 10,
            lifetime: 3.0,
            startSize: 2.0,
            endSize: 0.5,
            startColor: '#00AAFF',
            endColor: '#004080',
            velocity: new Vector3(0, 1, 0),
            update: function(deltaTime) {
                // Particle system update logic
            },
            destroy: function() {
                // Cleanup
            }
        };

        if (this.audioEnabled) {
            effect.audioSource = {
                sound: 'zone_stable_ambient',
                volume: this.effectVolume * 0.3,
                loop: true,
                update: function(deltaTime) {},
                destroy: function() {}
            };
        }
    }

    /**
     * Hide stable phase effects
     */
    hideStablePhaseEffects() {
        this.removeEffectsByType(EffectType.STABLE_PHASE);
    }

    /**
     * Show countdown effects
     * @param {number} duration - Countdown duration in seconds
     */
    showCountdownEffects(duration) {
        this.countdownDisplay.isVisible = true;
        this.countdownDisplay.remainingTime = duration;

        // Create warning effects around zone boundary
        const warningEffect = this.createEffect(EffectType.COUNTDOWN_WARNING, Vector3.zero());

        if (warningEffect) {
            warningEffect.duration = duration;
            this.configureCountdownWarningEffect(warningEffect);
        }

        // Show countdown timer
        this.updateCountdownTimer(duration);
    }

    /**
     * Configure countdown warning effect
     * @param {VisualEffect} effect - Effect to configure
     */
    configureCountdownWarningEffect(effect) {
        // Pulsing warning particles
        effect.particleSystem = {
            particleCount: this.mobileOptimization ? 100 : 200,
            emissionRate: 20,
            lifetime: 2.0,
            startSize: 3.0,
            endSize: 1.0,
            startColor: '#FF4444',
            endColor: '#AA0000',
            pulseFrequency: 2.0,
            update: function(deltaTime) {
                // Pulsing effect logic
            },
            destroy: function() {}
        };

        if (this.audioEnabled) {
            effect.audioSource = {
                sound: 'zone_countdown_warning',
                volume: this.warningVolume,
                loop: true,
                update: function(deltaTime) {},
                destroy: function() {}
            };
        }
    }

    /**
     * Hide countdown effects
     */
    hideCountdownEffects() {
        this.countdownDisplay.isVisible = false;
        this.removeEffectsByType(EffectType.COUNTDOWN_WARNING);
    }

    /**
     * Update countdown timer display
     * @param {number} remainingTime - Remaining time in seconds
     */
    updateCountdownTimer(remainingTime) {
        this.countdownDisplay.remainingTime = remainingTime;

        if (remainingTime > 0) {
            const minutes = Math.floor(remainingTime / 60);
            const seconds = Math.floor(remainingTime % 60);
            this.countdownDisplay.text = `${minutes}:${seconds.toString().padStart(2, '0')}`;

            // Change color based on remaining time
            if (remainingTime <= 10) {
                this.countdownDisplay.color = '#FF0000'; // Red
            } else if (remainingTime <= 30) {
                this.countdownDisplay.color = '#FF8800'; // Orange
            } else {
                this.countdownDisplay.color = '#FFFF00'; // Yellow
            }
        } else {
            this.countdownDisplay.text = '';
            this.countdownDisplay.isVisible = false;
        }
    }

    /**
     * Show shrinking effects
     */
    showShrinkingEffects() {
        const effect = this.createEffect(EffectType.SHRINKING_ZONE, Vector3.zero());

        if (effect) {
            effect.duration = 0; // Indefinite during shrinking
            this.configureShrinkingEffect(effect);
        }
    }

    /**
     * Configure shrinking effect
     * @param {VisualEffect} effect - Effect to configure
     */
    configureShrinkingEffect(effect) {
        // Intense energy barrier effects
        effect.particleSystem = {
            particleCount: this.mobileOptimization ? 150 : 300,
            emissionRate: 50,
            lifetime: 1.5,
            startSize: 4.0,
            endSize: 0.1,
            startColor: '#FF0044',
            endColor: '#880022',
            velocity: new Vector3(0, 0, 0),
            update: function(deltaTime) {
                // Shrinking effect logic
            },
            destroy: function() {}
        };

        if (this.audioEnabled) {
            effect.audioSource = {
                sound: 'zone_shrinking_energy',
                volume: this.effectVolume,
                loop: true,
                update: function(deltaTime) {},
                destroy: function() {}
            };
        }
    }

    /**
     * Hide shrinking effects
     */
    hideShrinkingEffects() {
        this.removeEffectsByType(EffectType.SHRINKING_ZONE);
    }

    /**
     * Update shrinking progress visualization
     * @param {number} progress - Shrinking progress (0-1)
     */
    updateShrinkingProgress(progress) {
        // Update intensity of shrinking effects based on progress
        for (let [id, effect] of this.activeEffects) {
            if (effect.type === EffectType.SHRINKING_ZONE) {
                effect.intensity = 0.5 + (progress * 0.5); // 0.5 to 1.0 intensity
            }
        }
    }

    /**
     * Show transition effects
     */
    showTransitionEffects() {
        const effect = this.createEffect(EffectType.TRANSITION_PHASE, Vector3.zero());

        if (effect) {
            effect.duration = 2.0; // 2 second transition
            this.configureTransitionEffect(effect);
        }
    }

    /**
     * Configure transition effect
     * @param {VisualEffect} effect - Effect to configure
     */
    configureTransitionEffect(effect) {
        // Smooth energy dissipation
        effect.particleSystem = {
            particleCount: this.mobileOptimization ? 75 : 150,
            emissionRate: 30,
            lifetime: 2.0,
            startSize: 2.0,
            endSize: 5.0,
            startColor: '#FFFFFF',
            endColor: '#000000',
            fadeOut: true,
            update: function(deltaTime) {
                // Transition effect logic
            },
            destroy: function() {}
        };

        if (this.audioEnabled) {
            effect.audioSource = {
                sound: 'zone_transition',
                volume: this.effectVolume * 0.7,
                loop: false,
                update: function(deltaTime) {},
                destroy: function() {}
            };
        }
    }

    /**
     * Hide transition effects
     */
    hideTransitionEffects() {
        this.removeEffectsByType(EffectType.TRANSITION_PHASE);
    }

    /**
     * Update transition progress visualization
     * @param {number} progress - Transition progress (0-1)
     */
    updateTransitionProgress(progress) {
        for (let [id, effect] of this.activeEffects) {
            if (effect.type === EffectType.TRANSITION_PHASE) {
                effect.intensity = 1.0 - progress; // Fade out over time
            }
        }
    }

    /**
     * Create visual effect
     * @param {string} type - Effect type
     * @param {Vector3} position - Effect position
     * @returns {VisualEffect|null} Created effect or null if pool exhausted
     */
    createEffect(type, position) {
        const pool = this.effectPool.get(type);

        if (pool && pool.length > 0) {
            const effect = pool.pop();
            effect.position = position.clone();
            effect.isActive = true;
            effect.elapsedTime = 0;
            effect.intensity = 1.0;

            const effectId = `${type}_${Date.now()}_${Math.random()}`;
            this.activeEffects.set(effectId, effect);
            this.effectsCreated++;

            return effect;
        }

        // Pool exhausted - create new effect if under limit
        if (this.activeEffects.size < this.maxSimultaneousEffects) {
            const effect = new VisualEffect(type, position);
            effect.isActive = true;

            const effectId = `${type}_${Date.now()}_${Math.random()}`;
            this.activeEffects.set(effectId, effect);
            this.effectsCreated++;

            return effect;
        }

        console.warn(`Effect pool exhausted for type: ${type}`);
        return null;
    }

    /**
     * Return effect to pool
     * @param {VisualEffect} effect - Effect to return
     */
    returnEffectToPool(effect) {
        effect.isActive = false;
        effect.elapsedTime = 0;
        effect.intensity = 1.0;

        const pool = this.effectPool.get(effect.type);
        if (pool) {
            pool.push(effect);
        }
    }

    /**
     * Remove effects by type
     * @param {string} type - Effect type to remove
     */
    removeEffectsByType(type) {
        const toRemove = [];

        for (let [id, effect] of this.activeEffects) {
            if (effect.type === type) {
                toRemove.push(id);
                this.returnEffectToPool(effect);
            }
        }

        for (let id of toRemove) {
            this.activeEffects.delete(id);
        }
    }

    /**
     * Update countdown display
     * @param {number} deltaTime - Time since last update
     */
    updateCountdownDisplay(deltaTime) {
        if (this.countdownDisplay.isVisible && this.countdownDisplay.remainingTime > 0) {
            this.countdownDisplay.remainingTime -= deltaTime;
            this.updateCountdownTimer(this.countdownDisplay.remainingTime);
        }
    }

    /**
     * Update zone boundary visualization
     * @param {number} deltaTime - Time since last update
     * @param {Object} zoneConfig - Zone configuration
     */
    updateZoneBoundary(deltaTime, zoneConfig) {
        if (this.zoneBoundary.isVisible) {
            this.zoneBoundary.radius = zoneConfig.currentRadius;
            this.zoneBoundary.height = zoneConfig.currentHeight;

            // Pulsing effect
            const pulseValue = Math.sin(this.lastUpdateTime * this.zoneBoundary.pulseSpeed) * 0.1 + 0.9;
            this.zoneBoundary.opacity = 0.3 * pulseValue;
        }
    }

    /**
     * Update audio effects
     * @param {number} deltaTime - Time since last update
     */
    updateAudioEffects(deltaTime) {
        if (!this.audioEnabled) return;

        for (let [id, effect] of this.activeEffects) {
            if (effect.audioSource) {
                effect.audioSource.volume = this.masterVolume * this.effectVolume * effect.intensity;
            }
        }
    }

    /**
     * Clean up completed effects
     */
    cleanupCompletedEffects() {
        // This is handled in updateActiveEffects
    }

    /**
     * Get count of active effects
     * @returns {number} Number of active effects
     */
    getActiveEffectCount() {
        return this.activeEffects.size;
    }

    /**
     * Set LOD level
     * @param {string} level - LOD level
     */
    setLODLevel(level) {
        this.lodLevel = level;

        // Adjust effect limits based on LOD
        switch (level) {
            case LODLevel.LOW:
                this.maxSimultaneousEffects = 20;
                this.effectUpdateFrequency = 30;
                break;
            case LODLevel.MEDIUM:
                this.maxSimultaneousEffects = 50;
                this.effectUpdateFrequency = 60;
                break;
            case LODLevel.HIGH:
                this.maxSimultaneousEffects = 100;
                this.effectUpdateFrequency = 60;
                break;
            case LODLevel.ULTRA:
                this.maxSimultaneousEffects = 200;
                this.effectUpdateFrequency = 120;
                break;
        }
    }

    /**
     * Set mobile optimization
     * @param {boolean} enabled - Enable mobile optimization
     */
    setMobileOptimization(enabled) {
        this.mobileOptimization = enabled;

        if (enabled) {
            this.maxSimultaneousEffects = Math.floor(this.maxSimultaneousEffects * 0.5);
            this.effectUpdateFrequency = Math.floor(this.effectUpdateFrequency * 0.5);
            this.countdownDisplay.element.style.fontSize = 36;
        }
    }

    /**
     * Get memory usage estimation
     * @returns {Object} Memory usage data
     */
    getMemoryUsage() {
        return {
            activeEffects: this.activeEffects.size,
            pooledEffects: Array.from(this.effectPool.values()).reduce((sum, pool) => sum + pool.length, 0),
            estimatedBytes: (this.activeEffects.size * 2048) + (this.effectPool.size * 1024)
        };
    }

    /**
     * Get visualization statistics
     * @returns {Object} Statistics data
     */
    getStatistics() {
        return {
            activeEffects: this.activeEffects.size,
            effectsCreated: this.effectsCreated,
            effectsDestroyed: this.effectsDestroyed,
            lodLevel: this.lodLevel,
            mobileOptimization: this.mobileOptimization,
            maxSimultaneousEffects: this.maxSimultaneousEffects,
            updateFrequency: this.effectUpdateFrequency
        };
    }

    /**
     * Cleanup and destroy the visualization manager
     */
    destroy() {
        // Clear all active effects
        for (let [id, effect] of this.activeEffects) {
            effect.destroy();
        }
        this.activeEffects.clear();

        // Clear effect pools
        for (let [type, pool] of this.effectPool) {
            for (let effect of pool) {
                effect.destroy();
            }
        }
        this.effectPool.clear();

        // Reset state
        this.isInitialized = false;
        this.countdownDisplay.isVisible = false;

        console.log('Zone Visualization Manager destroyed');
    }
}