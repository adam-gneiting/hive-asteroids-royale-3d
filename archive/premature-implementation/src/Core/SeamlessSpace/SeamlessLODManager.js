/**
 * SeamlessLODManager
 *
 * Adaptive Level-of-Detail manager optimized for seamless space transitions.
 * Manages LOD levels across portal boundaries with mobile-first optimization.
 *
 * Based on SeamlessSpaceArchitecture.md mobile optimization specifications.
 */

import { Vector3 } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class SeamlessLODManager {
    constructor(config = {}) {
        this.config = {
            // LOD distances
            lodLevels: config.lodLevels || [50, 100, 200, 400],
            portalLODExtension: config.portalLODExtension || 1.5,
            transitionSmoothness: config.transitionSmoothness || 0.1,

            // Portal-specific settings
            portalPreviewLOD: config.portalPreviewLOD || 2, // Medium LOD for portal previews
            seamlessTransitionZone: config.seamlessTransitionZone || 25.0,

            // Mobile optimizations
            aggressiveLOD: config.aggressiveLOD || true,
            dynamicLODEnabled: config.dynamicLODEnabled !== false,
            performanceBasedLOD: config.performanceBasedLOD !== false,

            // Quality settings
            maxLODLevel: config.maxLODLevel || 4,
            minLODLevel: config.minLODLevel || 0,
            lodBias: config.lodBias || 0,

            // Performance budgets
            targetFrameTime: config.targetFrameTime || 16.67, // 60 FPS
            lodUpdateFrequency: config.lodUpdateFrequency || 0.1, // 10 times per second

            ...config
        };

        // Core systems
        this.camera = null;
        this.portals = new Map();
        this.lodObjects = new Map(); // objectId -> LODData
        this.portalLODContext = new Map(); // portalId -> LODContext
        this.profiler = new PerformanceProfiler('SeamlessLOD');

        // LOD state tracking
        this.lodTransitions = new Map(); // objectId -> TransitionState
        this.lastUpdateTime = 0;
        this.framePerformance = {
            averageFrameTime: 16.67,
            samples: [],
            maxSamples: 60
        };

        // Adaptive LOD settings
        this.adaptiveLOD = {
            performanceMultiplier: 1.0,
            distanceMultiplier: 1.0,
            qualityLevel: 'medium',
            lastAdaptation: 0
        };

        this.initialized = false;
    }

    /**
     * Initialize the seamless LOD manager
     */
    async initialize(camera, deviceCapabilities) {
        this.profiler.startTimer('initialization');

        try {
            this.camera = camera;
            this.deviceCapabilities = deviceCapabilities;

            // Setup adaptive LOD based on device capabilities
            this.setupAdaptiveLOD();

            // Initialize LOD levels
            this.initializeLODLevels();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('SeamlessLODManager initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize SeamlessLODManager:', error);
            throw error;
        }
    }

    /**
     * Setup adaptive LOD based on device capabilities
     */
    setupAdaptiveLOD() {
        const { gpu, memory, cores } = this.deviceCapabilities;

        // Determine quality level
        if (gpu.performance > 0.7 && memory > 4096 && cores >= 6) {
            this.adaptiveLOD.qualityLevel = 'high';
            this.adaptiveLOD.performanceMultiplier = 1.2;
            this.adaptiveLOD.distanceMultiplier = 1.3;
        } else if (gpu.performance > 0.4 && memory > 2048 && cores >= 4) {
            this.adaptiveLOD.qualityLevel = 'medium';
            this.adaptiveLOD.performanceMultiplier = 1.0;
            this.adaptiveLOD.distanceMultiplier = 1.0;
        } else {
            this.adaptiveLOD.qualityLevel = 'low';
            this.adaptiveLOD.performanceMultiplier = 0.7;
            this.adaptiveLOD.distanceMultiplier = 0.8;
        }

        console.log(`Adaptive LOD configured for ${this.adaptiveLOD.qualityLevel} quality`);
    }

    /**
     * Initialize LOD levels with adaptive distances
     */
    initializeLODLevels() {
        const baseDistances = this.config.lodLevels;
        const multiplier = this.adaptiveLOD.distanceMultiplier;

        this.lodDistances = baseDistances.map(distance => distance * multiplier);

        console.log('LOD distances:', this.lodDistances);
    }

    /**
     * Register object for LOD management
     */
    registerLODObject(object) {
        const lodData = {
            id: object.id,
            object: object,
            currentLOD: 0,
            targetLOD: 0,
            lastDistance: 0,
            lodMeshes: object.lodMeshes || this.generateLODMeshes(object),
            portalContext: null,
            transitionState: null,
            lastUpdate: Date.now()
        };

        this.lodObjects.set(object.id, lodData);
        return lodData;
    }

    /**
     * Generate LOD meshes for object if not provided
     */
    generateLODMeshes(object) {
        const lodMeshes = [];
        const baseMesh = object.mesh || object.geometry;

        if (!baseMesh) {
            console.warn('Object has no mesh for LOD generation:', object.id);
            return [baseMesh];
        }

        // Generate simplified versions
        for (let level = 0; level <= this.config.maxLODLevel; level++) {
            const simplificationRatio = Math.pow(0.5, level);
            const lodMesh = this.simplifyMesh(baseMesh, simplificationRatio);
            lodMeshes.push(lodMesh);
        }

        return lodMeshes;
    }

    /**
     * Simplify mesh for LOD level
     */
    simplifyMesh(baseMesh, ratio) {
        if (ratio >= 1.0) {
            return baseMesh;
        }

        // Simplified mesh simplification
        // In a real implementation, this would use proper mesh simplification algorithms
        return {
            ...baseMesh,
            vertices: this.decimateVertices(baseMesh.vertices, ratio),
            triangles: this.decimateTriangles(baseMesh.triangles, ratio),
            lodLevel: Math.round(-Math.log2(ratio))
        };
    }

    /**
     * Decimate vertices for mesh simplification
     */
    decimateVertices(vertices, ratio) {
        if (!vertices || ratio >= 1.0) return vertices;

        const step = Math.max(1, Math.floor(1 / ratio));
        const decimated = [];

        for (let i = 0; i < vertices.length; i += step) {
            decimated.push(vertices[i]);
        }

        return decimated;
    }

    /**
     * Decimate triangles for mesh simplification
     */
    decimateTriangles(triangles, ratio) {
        if (!triangles || ratio >= 1.0) return triangles;

        const step = Math.max(1, Math.floor(1 / ratio));
        const decimated = [];

        for (let i = 0; i < triangles.length; i += step) {
            decimated.push(triangles[i]);
        }

        return decimated;
    }

    /**
     * Update portals for LOD context
     */
    updatePortals(portals) {
        this.portals.clear();
        this.portalLODContext.clear();

        for (const portal of portals) {
            this.portals.set(portal.id, portal);

            // Create LOD context for portal
            const lodContext = this.createPortalLODContext(portal);
            this.portalLODContext.set(portal.id, lodContext);
        }
    }

    /**
     * Create LOD context for portal
     */
    createPortalLODContext(portal) {
        const context = {
            portalId: portal.id,
            direction: portal.direction,
            position: portal.boundary.position,
            previewDistance: this.config.seamlessTransitionZone,
            lodMultiplier: this.config.portalLODExtension,
            objects: new Set(),
            lastUpdate: Date.now()
        };

        return context;
    }

    /**
     * Update LOD system
     */
    update(deltaTime) {
        if (!this.initialized) return;

        this.profiler.startTimer('update');

        // Update performance tracking
        this.updatePerformanceTracking(deltaTime);

        // Check if we need to update LODs
        this.lastUpdateTime += deltaTime;
        if (this.lastUpdateTime >= this.config.lodUpdateFrequency) {
            this.updateLODLevels();
            this.lastUpdateTime = 0;
        }

        // Update LOD transitions
        this.updateLODTransitions(deltaTime);

        // Apply adaptive LOD adjustments
        if (this.config.performanceBasedLOD) {
            this.updateAdaptiveLOD();
        }

        this.profiler.endTimer('update');
    }

    /**
     * Update performance tracking for adaptive LOD
     */
    updatePerformanceTracking(deltaTime) {
        const frameTime = deltaTime * 1000; // Convert to milliseconds

        this.framePerformance.samples.push(frameTime);
        if (this.framePerformance.samples.length > this.framePerformance.maxSamples) {
            this.framePerformance.samples.shift();
        }

        // Calculate moving average
        const sum = this.framePerformance.samples.reduce((a, b) => a + b, 0);
        this.framePerformance.averageFrameTime = sum / this.framePerformance.samples.length;
    }

    /**
     * Update LOD levels for all objects
     */
    updateLODLevels() {
        this.profiler.startTimer('updateLODLevels');

        const cameraPosition = this.camera.position;

        for (const [objectId, lodData] of this.lodObjects.entries()) {
            // Calculate base distance
            const distance = cameraPosition.distanceTo(lodData.object.position);
            lodData.lastDistance = distance;

            // Calculate base LOD level
            let baseLOD = this.calculateBaseLOD(distance);

            // Apply portal context if applicable
            const portalLOD = this.calculatePortalLOD(lodData, distance);
            const finalLOD = Math.min(baseLOD, portalLOD);

            // Apply performance-based adjustments
            const adjustedLOD = this.applyPerformanceAdjustment(finalLOD);

            // Clamp to valid range
            const clampedLOD = Math.max(this.config.minLODLevel,
                                     Math.min(this.config.maxLODLevel, adjustedLOD));

            // Update LOD if changed
            if (lodData.targetLOD !== clampedLOD) {
                this.setTargetLOD(lodData, clampedLOD);
            }
        }

        this.profiler.endTimer('updateLODLevels');
    }

    /**
     * Calculate base LOD level from distance
     */
    calculateBaseLOD(distance) {
        for (let level = 0; level < this.lodDistances.length; level++) {
            if (distance <= this.lodDistances[level]) {
                return level;
            }
        }
        return this.config.maxLODLevel;
    }

    /**
     * Calculate portal-influenced LOD
     */
    calculatePortalLOD(lodData, distance) {
        let minPortalLOD = this.config.maxLODLevel;

        // Check if object is visible through any portal
        for (const [portalId, context] of this.portalLODContext.entries()) {
            if (this.isObjectVisibleThroughPortal(lodData, context)) {
                const portalDistance = distance * context.lodMultiplier;
                const portalLOD = this.calculateBaseLOD(portalDistance);
                minPortalLOD = Math.min(minPortalLOD, portalLOD);
            }
        }

        return minPortalLOD;
    }

    /**
     * Check if object is visible through portal
     */
    isObjectVisibleThroughPortal(lodData, portalContext) {
        const objectPos = lodData.object.position;
        const portalPos = portalContext.position;
        const cameraPos = this.camera.position;

        // Simple visibility check - object is beyond portal in viewing direction
        const cameraToPortal = portalPos.clone().sub(cameraPos);
        const cameraToObject = objectPos.clone().sub(cameraPos);

        const dot = cameraToPortal.normalize().dot(cameraToObject.normalize());
        return dot > 0.5; // Object is in roughly the same direction as portal
    }

    /**
     * Apply performance-based LOD adjustment
     */
    applyPerformanceAdjustment(baseLOD) {
        if (!this.config.performanceBasedLOD) {
            return baseLOD;
        }

        const targetFrameTime = this.config.targetFrameTime;
        const actualFrameTime = this.framePerformance.averageFrameTime;
        const performanceRatio = targetFrameTime / actualFrameTime;

        let adjustment = 0;

        if (performanceRatio < 0.8) {
            // Performance is poor, increase LOD (lower quality)
            adjustment = 1;
        } else if (performanceRatio > 1.2) {
            // Performance is good, decrease LOD (higher quality)
            adjustment = -1;
        }

        return baseLOD + adjustment + this.config.lodBias;
    }

    /**
     * Set target LOD for object
     */
    setTargetLOD(lodData, targetLOD) {
        if (lodData.targetLOD === targetLOD) return;

        lodData.targetLOD = targetLOD;

        // Start smooth transition if enabled
        if (this.config.transitionSmoothness > 0) {
            this.startLODTransition(lodData);
        } else {
            // Immediate transition
            this.applyLOD(lodData, targetLOD);
        }
    }

    /**
     * Start smooth LOD transition
     */
    startLODTransition(lodData) {
        const transition = {
            objectId: lodData.id,
            startLOD: lodData.currentLOD,
            targetLOD: lodData.targetLOD,
            progress: 0,
            duration: this.config.transitionSmoothness,
            startTime: Date.now()
        };

        this.lodTransitions.set(lodData.id, transition);
        lodData.transitionState = transition;
    }

    /**
     * Update LOD transitions
     */
    updateLODTransitions(deltaTime) {
        for (const [objectId, transition] of this.lodTransitions.entries()) {
            const elapsed = (Date.now() - transition.startTime) / 1000;
            transition.progress = Math.min(1, elapsed / transition.duration);

            const lodData = this.lodObjects.get(objectId);
            if (!lodData) {
                this.lodTransitions.delete(objectId);
                continue;
            }

            if (transition.progress >= 1) {
                // Transition complete
                this.applyLOD(lodData, transition.targetLOD);
                this.lodTransitions.delete(objectId);
                lodData.transitionState = null;
            } else {
                // Update transition
                this.updateLODTransition(lodData, transition);
            }
        }
    }

    /**
     * Update LOD transition progress
     */
    updateLODTransition(lodData, transition) {
        const progress = this.smoothstep(transition.progress);
        const currentLOD = this.lerp(transition.startLOD, transition.targetLOD, progress);

        // Apply blended LOD
        this.applyBlendedLOD(lodData, currentLOD);
    }

    /**
     * Apply blended LOD for smooth transitions
     */
    applyBlendedLOD(lodData, exactLOD) {
        const lowerLOD = Math.floor(exactLOD);
        const upperLOD = Math.ceil(exactLOD);
        const blend = exactLOD - lowerLOD;

        if (blend === 0 || lowerLOD === upperLOD) {
            // No blending needed
            this.applyLOD(lodData, lowerLOD);
        } else {
            // Blend between LOD levels
            this.applyBlendedMeshes(lodData, lowerLOD, upperLOD, blend);
        }
    }

    /**
     * Apply blended meshes for smooth LOD transitions
     */
    applyBlendedMeshes(lodData, lowerLOD, upperLOD, blend) {
        const lowerMesh = lodData.lodMeshes[lowerLOD];
        const upperMesh = lodData.lodMeshes[upperLOD];

        if (!lowerMesh || !upperMesh) {
            this.applyLOD(lodData, lowerLOD);
            return;
        }

        // Create blended mesh (simplified approach)
        const blendedMesh = this.blendMeshes(lowerMesh, upperMesh, blend);
        this.applyMeshToObject(lodData.object, blendedMesh);

        lodData.currentLOD = lowerLOD + blend;
    }

    /**
     * Blend two meshes
     */
    blendMeshes(meshA, meshB, factor) {
        // Simplified mesh blending
        // In a real implementation, this would handle vertex interpolation
        return factor > 0.5 ? meshB : meshA;
    }

    /**
     * Apply LOD to object
     */
    applyLOD(lodData, lodLevel) {
        const mesh = lodData.lodMeshes[lodLevel];
        if (!mesh) {
            console.warn(`LOD level ${lodLevel} not available for object ${lodData.id}`);
            return;
        }

        this.applyMeshToObject(lodData.object, mesh);
        lodData.currentLOD = lodLevel;
        lodData.lastUpdate = Date.now();
    }

    /**
     * Apply mesh to object
     */
    applyMeshToObject(object, mesh) {
        // Update object's rendering mesh
        if (object.setMesh) {
            object.setMesh(mesh);
        } else if (object.mesh) {
            object.mesh = mesh;
        } else if (object.geometry) {
            object.geometry = mesh;
        }

        // Update object's triangle count for performance tracking
        object.triangleCount = mesh.triangles ? mesh.triangles.length / 3 : 100;
    }

    /**
     * Update adaptive LOD settings based on performance
     */
    updateAdaptiveLOD() {
        const currentTime = Date.now();

        // Update adaptive settings every 2 seconds
        if (currentTime - this.adaptiveLOD.lastAdaptation < 2000) {
            return;
        }

        const targetFrameTime = this.config.targetFrameTime;
        const actualFrameTime = this.framePerformance.averageFrameTime;
        const performanceRatio = targetFrameTime / actualFrameTime;

        if (performanceRatio < 0.7) {
            // Significant performance issues, reduce quality
            this.adaptiveLOD.performanceMultiplier *= 0.9;
            this.adaptiveLOD.distanceMultiplier *= 0.9;
        } else if (performanceRatio > 1.3) {
            // Good performance, increase quality
            this.adaptiveLOD.performanceMultiplier *= 1.05;
            this.adaptiveLOD.distanceMultiplier *= 1.05;
        }

        // Clamp multipliers
        this.adaptiveLOD.performanceMultiplier = Math.max(0.5, Math.min(1.5, this.adaptiveLOD.performanceMultiplier));
        this.adaptiveLOD.distanceMultiplier = Math.max(0.5, Math.min(1.5, this.adaptiveLOD.distanceMultiplier));

        // Update LOD distances
        this.initializeLODLevels();

        this.adaptiveLOD.lastAdaptation = currentTime;
    }

    /**
     * Utility functions
     */
    lerp(a, b, t) {
        return a + (b - a) * t;
    }

    smoothstep(t) {
        return t * t * (3 - 2 * t);
    }

    setupPerformanceMonitoring() {
        this.profiler.addMetric('lod_objects', () => this.lodObjects.size);
        this.profiler.addMetric('active_transitions', () => this.lodTransitions.size);
        this.profiler.addMetric('average_frame_time', () => this.framePerformance.averageFrameTime);
        this.profiler.addMetric('performance_multiplier', () => this.adaptiveLOD.performanceMultiplier);
    }

    /**
     * Public API
     */
    getLODData(objectId) {
        return this.lodObjects.get(objectId);
    }

    getAllLODObjects() {
        return Array.from(this.lodObjects.values());
    }

    getActiveTransitions() {
        return Array.from(this.lodTransitions.values());
    }

    getAdaptiveSettings() {
        return { ...this.adaptiveLOD };
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    setLODBias(bias) {
        this.config.lodBias = bias;
    }

    setAggressiveLOD(enabled) {
        this.config.aggressiveLOD = enabled;
    }

    destroy() {
        this.lodObjects.clear();
        this.lodTransitions.clear();
        this.portalLODContext.clear();
        this.portals.clear();
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default SeamlessLODManager;