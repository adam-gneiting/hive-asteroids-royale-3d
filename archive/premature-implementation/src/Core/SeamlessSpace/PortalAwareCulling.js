/**
 * PortalAwareCulling
 *
 * Advanced culling system optimized for mobile devices with portal awareness.
 * Performs intelligent frustum culling, occlusion culling, and portal-specific optimizations.
 *
 * Based on SeamlessSpaceArchitecture.md mobile optimization specifications.
 */

import { Vector3, Matrix4, Plane, Frustum } from '../Math/Vector3Math.js';
import { PerformanceProfiler } from '../../Performance/PerformanceProfiler.js';

export class PortalAwareCulling {
    constructor(config = {}) {
        this.config = {
            // Frustum culling
            frustumCullingEnabled: config.frustumCullingEnabled !== false,
            portalFrustumExtension: config.portalFrustumExtension || 1.2,

            // Occlusion culling
            occlusionCullingEnabled: config.occlusionCullingEnabled !== false,
            occlusionBufferSize: config.occlusionBufferSize || 256,
            occlusionThreshold: config.occlusionThreshold || 0.01,

            // Portal culling
            portalCullingEnabled: config.portalCullingEnabled !== false,
            portalPreviewDistance: config.portalPreviewDistance || 100.0,
            maxPortalDepth: config.maxPortalDepth || 2,

            // Mobile optimizations
            aggressiveCulling: config.aggressiveCulling || true,
            dynamicLODEnabled: config.dynamicLODEnabled !== false,
            batchingEnabled: config.batchingEnabled !== false,

            // Performance budgets
            maxDrawCalls: config.maxDrawCalls || 200,
            maxTriangles: config.maxTriangles || 100000,
            targetFPS: config.targetFPS || 60,

            ...config
        };

        // Core systems
        this.camera = null;
        this.portals = new Map();
        this.visibleObjects = new Set();
        this.culledObjects = new Set();
        this.profiler = new PerformanceProfiler('PortalCulling');

        // Culling data structures
        this.frustumPlanes = [];
        this.portalFrustums = new Map();
        this.occlusionBuffer = null;
        this.hierarchicalCulling = new Map();

        // Performance tracking
        this.frameStats = {
            objectsProcessed: 0,
            objectsCulled: 0,
            objectsVisible: 0,
            drawCalls: 0,
            triangles: 0,
            portalDepth: 0
        };

        // Mobile optimization state
        this.deviceCapabilities = null;
        this.adaptiveSettings = null;
        this.lastPerformanceCheck = 0;

        this.initialized = false;
    }

    /**
     * Initialize the portal-aware culling system
     */
    async initialize(camera, deviceCapabilities) {
        this.profiler.startTimer('initialization');

        try {
            this.camera = camera;
            this.deviceCapabilities = deviceCapabilities;

            // Initialize frustum planes
            this.initializeFrustumPlanes();

            // Initialize occlusion culling
            if (this.config.occlusionCullingEnabled) {
                this.initializeOcclusionCulling();
            }

            // Setup adaptive settings based on device
            this.setupAdaptiveSettings();

            // Setup performance monitoring
            this.setupPerformanceMonitoring();

            this.initialized = true;
            this.profiler.endTimer('initialization');

            console.log('PortalAwareCulling initialized successfully');
        } catch (error) {
            this.profiler.endTimer('initialization');
            console.error('Failed to initialize PortalAwareCulling:', error);
            throw error;
        }
    }

    /**
     * Initialize frustum planes for culling
     */
    initializeFrustumPlanes() {
        // Create 6 frustum planes (near, far, left, right, top, bottom)
        this.frustumPlanes = [
            new Plane(), // Near
            new Plane(), // Far
            new Plane(), // Left
            new Plane(), // Right
            new Plane(), // Top
            new Plane()  // Bottom
        ];
    }

    /**
     * Initialize occlusion culling system
     */
    initializeOcclusionCulling() {
        const bufferSize = this.config.occlusionBufferSize;
        this.occlusionBuffer = new Float32Array(bufferSize * bufferSize);
    }

    /**
     * Setup adaptive settings based on device capabilities
     */
    setupAdaptiveSettings() {
        const { gpu, memory, cores } = this.deviceCapabilities;

        // Tier device performance
        let performanceTier = 'low';
        if (gpu.performance > 0.7 && memory > 4096 && cores >= 6) {
            performanceTier = 'high';
        } else if (gpu.performance > 0.4 && memory > 2048 && cores >= 4) {
            performanceTier = 'medium';
        }

        this.adaptiveSettings = {
            performanceTier,
            cullDistance: performanceTier === 'high' ? 1000 : performanceTier === 'medium' ? 600 : 400,
            lodDistance: performanceTier === 'high' ? 500 : performanceTier === 'medium' ? 300 : 200,
            maxPortalDepth: performanceTier === 'high' ? 2 : performanceTier === 'medium' ? 1 : 1,
            aggressiveCulling: performanceTier === 'low',
            occlusionEnabled: performanceTier !== 'low'
        };

        console.log(`Adaptive settings configured for ${performanceTier} performance tier`);
    }

    /**
     * Update portal information for culling
     */
    updatePortals(portals) {
        this.portals.clear();
        this.portalFrustums.clear();

        for (const portal of portals) {
            this.portals.set(portal.id, portal);

            // Create extended frustum for portal preview
            if (this.shouldCreatePortalFrustum(portal)) {
                const portalFrustum = this.createPortalFrustum(portal);
                this.portalFrustums.set(portal.id, portalFrustum);
            }
        }
    }

    /**
     * Check if portal needs frustum for culling
     */
    shouldCreatePortalFrustum(portal) {
        const distanceToPortal = this.camera.position.distanceTo(portal.boundary.position);
        return distanceToPortal <= this.config.portalPreviewDistance;
    }

    /**
     * Create frustum for portal preview rendering
     */
    createPortalFrustum(portal) {
        const portalPosition = portal.boundary.position;
        const portalNormal = this.getPortalNormal(portal);
        const portalSize = this.getPortalSize(portal);

        // Create frustum extending from camera through portal
        const frustum = new Frustum();

        // Calculate portal corners in world space
        const corners = this.calculatePortalCorners(portalPosition, portalNormal, portalSize);

        // Create planes from camera to portal corners
        const cameraPos = this.camera.position;
        const planes = [];

        for (let i = 0; i < corners.length; i++) {
            const corner1 = corners[i];
            const corner2 = corners[(i + 1) % corners.length];

            // Create plane from camera to edge
            const plane = new Plane();
            plane.setFromCoplanarPoints(cameraPos, corner1, corner2);
            planes.push(plane);
        }

        // Add near and far planes
        const nearPlane = new Plane();
        nearPlane.setFromNormalAndCoplanarPoint(portalNormal, portalPosition);
        planes.push(nearPlane);

        const farPlane = new Plane();
        const farPoint = portalPosition.clone().add(portalNormal.clone().multiplyScalar(this.adaptiveSettings.cullDistance));
        farPlane.setFromNormalAndCoplanarPoint(portalNormal.clone().negate(), farPoint);
        planes.push(farPlane);

        frustum.planes = planes;
        return frustum;
    }

    /**
     * Perform complete culling pass
     */
    performCulling(sceneObjects, deltaTime) {
        this.profiler.startTimer('culling');

        try {
            // Reset frame stats
            this.resetFrameStats();

            // Update camera frustum
            this.updateCameraFrustum();

            // Update occlusion buffer if enabled
            if (this.config.occlusionCullingEnabled && this.adaptiveSettings.occlusionEnabled) {
                this.updateOcclusionBuffer();
            }

            // Perform hierarchical culling
            const cullingResults = this.performHierarchicalCulling(sceneObjects);

            // Apply portal-specific culling
            if (this.config.portalCullingEnabled) {
                this.performPortalCulling(cullingResults);
            }

            // Apply adaptive optimizations
            this.applyAdaptiveOptimizations(cullingResults, deltaTime);

            // Update performance metrics
            this.updatePerformanceMetrics(deltaTime);

            this.profiler.endTimer('culling');
            return cullingResults;
        } catch (error) {
            this.profiler.endTimer('culling');
            console.error('Error in culling pass:', error);
            return { visible: [], culled: sceneObjects };
        }
    }

    /**
     * Reset frame statistics
     */
    resetFrameStats() {
        this.frameStats.objectsProcessed = 0;
        this.frameStats.objectsCulled = 0;
        this.frameStats.objectsVisible = 0;
        this.frameStats.drawCalls = 0;
        this.frameStats.triangles = 0;
        this.frameStats.portalDepth = 0;
    }

    /**
     * Update camera frustum planes
     */
    updateCameraFrustum() {
        const camera = this.camera;
        const projectionMatrix = camera.projectionMatrix;
        const viewMatrix = camera.matrixWorldInverse;
        const viewProjectionMatrix = new Matrix4().multiplyMatrices(projectionMatrix, viewMatrix);

        // Extract frustum planes from view-projection matrix
        this.extractFrustumPlanes(viewProjectionMatrix, this.frustumPlanes);
    }

    /**
     * Extract frustum planes from matrix
     */
    extractFrustumPlanes(matrix, planes) {
        const m = matrix.elements;

        // Left plane
        planes[2].setComponents(m[3] + m[0], m[7] + m[4], m[11] + m[8], m[15] + m[12]).normalize();
        // Right plane
        planes[3].setComponents(m[3] - m[0], m[7] - m[4], m[11] - m[8], m[15] - m[12]).normalize();
        // Top plane
        planes[4].setComponents(m[3] - m[1], m[7] - m[5], m[11] - m[9], m[15] - m[13]).normalize();
        // Bottom plane
        planes[5].setComponents(m[3] + m[1], m[7] + m[5], m[11] + m[9], m[15] + m[13]).normalize();
        // Near plane
        planes[0].setComponents(m[3] + m[2], m[7] + m[6], m[11] + m[10], m[15] + m[14]).normalize();
        // Far plane
        planes[1].setComponents(m[3] - m[2], m[7] - m[6], m[11] - m[10], m[15] - m[14]).normalize();
    }

    /**
     * Update occlusion buffer for occlusion culling
     */
    updateOcclusionBuffer() {
        // Simple depth-based occlusion approximation
        // In a real implementation, this would render depth-only passes
        this.occlusionBuffer.fill(Infinity);

        // Render major occluders to buffer
        for (const [portalId, portal] of this.portals.entries()) {
            this.renderPortalToOcclusionBuffer(portal);
        }
    }

    /**
     * Render portal to occlusion buffer
     */
    renderPortalToOcclusionBuffer(portal) {
        // Simplified occlusion rendering
        const portalPos = portal.boundary.position;
        const distance = this.camera.position.distanceTo(portalPos);

        // Project portal to screen space and mark as occluder
        const screenPos = this.worldToScreen(portalPos);
        if (screenPos) {
            const bufferSize = this.config.occlusionBufferSize;
            const x = Math.floor(screenPos.x * bufferSize);
            const y = Math.floor(screenPos.y * bufferSize);

            if (x >= 0 && x < bufferSize && y >= 0 && y < bufferSize) {
                const index = y * bufferSize + x;
                this.occlusionBuffer[index] = Math.min(this.occlusionBuffer[index], distance);
            }
        }
    }

    /**
     * Perform hierarchical culling
     */
    performHierarchicalCulling(sceneObjects) {
        const visible = [];
        const culled = [];

        for (const obj of sceneObjects) {
            this.frameStats.objectsProcessed++;

            let isCulled = false;

            // Distance culling
            if (this.isDistanceCulled(obj)) {
                isCulled = true;
                culled.push(obj);
                this.frameStats.objectsCulled++;
                continue;
            }

            // Frustum culling
            if (this.config.frustumCullingEnabled && this.isFrustumCulled(obj)) {
                isCulled = true;
                culled.push(obj);
                this.frameStats.objectsCulled++;
                continue;
            }

            // Occlusion culling
            if (this.config.occlusionCullingEnabled &&
                this.adaptiveSettings.occlusionEnabled &&
                this.isOcclusionCulled(obj)) {
                isCulled = true;
                culled.push(obj);
                this.frameStats.objectsCulled++;
                continue;
            }

            if (!isCulled) {
                visible.push(obj);
                this.frameStats.objectsVisible++;
                this.frameStats.drawCalls += obj.drawCalls || 1;
                this.frameStats.triangles += obj.triangleCount || 100;
            }
        }

        return { visible, culled };
    }

    /**
     * Check if object is distance culled
     */
    isDistanceCulled(obj) {
        const distance = this.camera.position.distanceTo(obj.position);
        return distance > this.adaptiveSettings.cullDistance;
    }

    /**
     * Check if object is frustum culled
     */
    isFrustumCulled(obj) {
        const boundingBox = obj.boundingBox;
        if (!boundingBox) return false;

        // Test bounding box against all frustum planes
        for (const plane of this.frustumPlanes) {
            if (this.isBoxOnWrongSideOfPlane(boundingBox, plane)) {
                return true;
            }
        }

        return false;
    }

    /**
     * Check if bounding box is on wrong side of plane
     */
    isBoxOnWrongSideOfPlane(boundingBox, plane) {
        const center = boundingBox.getCenter(new Vector3());
        const size = boundingBox.getSize(new Vector3());
        const radius = size.length() * 0.5;

        const distance = plane.distanceToPoint(center);
        return distance < -radius;
    }

    /**
     * Check if object is occlusion culled
     */
    isOcclusionCulled(obj) {
        const screenPos = this.worldToScreen(obj.position);
        if (!screenPos) return false;

        const bufferSize = this.config.occlusionBufferSize;
        const x = Math.floor(screenPos.x * bufferSize);
        const y = Math.floor(screenPos.y * bufferSize);

        if (x < 0 || x >= bufferSize || y < 0 || y >= bufferSize) {
            return false;
        }

        const index = y * bufferSize + x;
        const occluderDistance = this.occlusionBuffer[index];
        const objectDistance = this.camera.position.distanceTo(obj.position);

        return objectDistance > occluderDistance + this.config.occlusionThreshold;
    }

    /**
     * Perform portal-specific culling
     */
    performPortalCulling(cullingResults) {
        const { visible } = cullingResults;
        const portalVisible = [];

        for (const obj of visible) {
            let isVisibleThroughPortal = false;

            // Check visibility through each portal
            for (const [portalId, portalFrustum] of this.portalFrustums.entries()) {
                if (this.isObjectVisibleThroughPortal(obj, portalFrustum)) {
                    isVisibleThroughPortal = true;
                    break;
                }
            }

            // Also check direct visibility (not through portal)
            if (isVisibleThroughPortal || this.isDirectlyVisible(obj)) {
                portalVisible.push(obj);
            }
        }

        cullingResults.visible = portalVisible;
    }

    /**
     * Check if object is visible through portal
     */
    isObjectVisibleThroughPortal(obj, portalFrustum) {
        const boundingBox = obj.boundingBox;
        if (!boundingBox) return false;

        // Test against portal frustum
        for (const plane of portalFrustum.planes) {
            if (this.isBoxOnWrongSideOfPlane(boundingBox, plane)) {
                return false;
            }
        }

        return true;
    }

    /**
     * Check if object is directly visible (not through portal)
     */
    isDirectlyVisible(obj) {
        // For now, assume all frustum-culled objects are directly visible
        // This could be enhanced with more sophisticated visibility tests
        return true;
    }

    /**
     * Apply adaptive optimizations based on performance
     */
    applyAdaptiveOptimizations(cullingResults, deltaTime) {
        const currentTime = Date.now();

        // Check performance every second
        if (currentTime - this.lastPerformanceCheck > 1000) {
            this.adaptSettings(deltaTime);
            this.lastPerformanceCheck = currentTime;
        }

        // Apply aggressive culling if performance is poor
        if (this.adaptiveSettings.aggressiveCulling) {
            this.applyAggressiveCulling(cullingResults);
        }

        // Limit draw calls and triangles
        this.enforceBudgets(cullingResults);
    }

    /**
     * Adapt settings based on performance
     */
    adaptSettings(deltaTime) {
        const targetFrameTime = 1000 / this.config.targetFPS;
        const actualFrameTime = deltaTime * 1000;
        const performanceRatio = targetFrameTime / actualFrameTime;

        if (performanceRatio < 0.8) {
            // Performance is poor, reduce quality
            this.adaptiveSettings.cullDistance *= 0.95;
            this.adaptiveSettings.lodDistance *= 0.95;
            this.adaptiveSettings.aggressiveCulling = true;

            if (this.adaptiveSettings.maxPortalDepth > 0) {
                this.adaptiveSettings.maxPortalDepth--;
            }
        } else if (performanceRatio > 1.2) {
            // Performance is good, increase quality
            this.adaptiveSettings.cullDistance *= 1.02;
            this.adaptiveSettings.lodDistance *= 1.02;

            if (this.adaptiveSettings.maxPortalDepth < this.config.maxPortalDepth) {
                this.adaptiveSettings.maxPortalDepth++;
            }
        }

        // Clamp values
        this.adaptiveSettings.cullDistance = Math.max(200, Math.min(2000, this.adaptiveSettings.cullDistance));
        this.adaptiveSettings.lodDistance = Math.max(100, Math.min(1000, this.adaptiveSettings.lodDistance));
    }

    /**
     * Apply aggressive culling optimizations
     */
    applyAggressiveCulling(cullingResults) {
        const { visible } = cullingResults;

        // Sort by distance and cull furthest objects
        visible.sort((a, b) => {
            const distA = this.camera.position.distanceToSquared(a.position);
            const distB = this.camera.position.distanceToSquared(b.position);
            return distA - distB;
        });

        // Keep only closest objects within budget
        const maxObjects = Math.floor(this.config.maxDrawCalls * 0.8);
        if (visible.length > maxObjects) {
            cullingResults.visible = visible.slice(0, maxObjects);
            cullingResults.culled.push(...visible.slice(maxObjects));
        }
    }

    /**
     * Enforce performance budgets
     */
    enforceBudgets(cullingResults) {
        const { visible } = cullingResults;
        let currentDrawCalls = 0;
        let currentTriangles = 0;
        const budgetVisible = [];

        for (const obj of visible) {
            const objDrawCalls = obj.drawCalls || 1;
            const objTriangles = obj.triangleCount || 100;

            if (currentDrawCalls + objDrawCalls <= this.config.maxDrawCalls &&
                currentTriangles + objTriangles <= this.config.maxTriangles) {
                budgetVisible.push(obj);
                currentDrawCalls += objDrawCalls;
                currentTriangles += objTriangles;
            } else {
                cullingResults.culled.push(obj);
            }
        }

        cullingResults.visible = budgetVisible;
        this.frameStats.drawCalls = currentDrawCalls;
        this.frameStats.triangles = currentTriangles;
    }

    /**
     * Utility methods
     */
    worldToScreen(worldPosition) {
        const vector = worldPosition.clone();
        vector.project(this.camera);

        // Convert to screen coordinates (0-1)
        if (vector.z < 1) {
            return {
                x: (vector.x + 1) / 2,
                y: (-vector.y + 1) / 2
            };
        }

        return null;
    }

    getPortalNormal(portal) {
        // Extract normal from portal direction
        const directionVectors = {
            'NORTH': new Vector3(0, 0, 1),
            'SOUTH': new Vector3(0, 0, -1),
            'EAST': new Vector3(1, 0, 0),
            'WEST': new Vector3(-1, 0, 0),
            'TOP': new Vector3(0, 1, 0),
            'BOTTOM': new Vector3(0, -1, 0)
        };

        return directionVectors[portal.direction] || new Vector3(0, 0, 1);
    }

    getPortalSize(portal) {
        return portal.boundary.detectionZone.size || new Vector3(100, 100, 10);
    }

    calculatePortalCorners(position, normal, size) {
        // Calculate 4 corners of portal rectangle
        const right = new Vector3(1, 0, 0);
        const up = new Vector3(0, 1, 0);

        // Ensure right and up are perpendicular to normal
        if (Math.abs(normal.dot(right)) > 0.9) {
            right.set(0, 0, 1);
        }
        right.cross(normal).normalize();
        up.crossVectors(normal, right).normalize();

        const halfWidth = size.x / 2;
        const halfHeight = size.y / 2;

        return [
            position.clone().add(right.clone().multiplyScalar(-halfWidth)).add(up.clone().multiplyScalar(-halfHeight)),
            position.clone().add(right.clone().multiplyScalar(halfWidth)).add(up.clone().multiplyScalar(-halfHeight)),
            position.clone().add(right.clone().multiplyScalar(halfWidth)).add(up.clone().multiplyScalar(halfHeight)),
            position.clone().add(right.clone().multiplyScalar(-halfWidth)).add(up.clone().multiplyScalar(halfHeight))
        ];
    }

    updatePerformanceMetrics(deltaTime) {
        const cullingRatio = this.frameStats.objectsCulled / Math.max(1, this.frameStats.objectsProcessed);

        this.profiler.recordMetric('culling_ratio', cullingRatio);
        this.profiler.recordMetric('visible_objects', this.frameStats.objectsVisible);
        this.profiler.recordMetric('draw_calls', this.frameStats.drawCalls);
        this.profiler.recordMetric('triangles', this.frameStats.triangles);
    }

    setupPerformanceMonitoring() {
        this.profiler.addMetric('culling_ratio', () =>
            this.frameStats.objectsCulled / Math.max(1, this.frameStats.objectsProcessed));
        this.profiler.addMetric('visible_objects', () => this.frameStats.objectsVisible);
        this.profiler.addMetric('active_portals', () => this.portals.size);
        this.profiler.addMetric('portal_frustums', () => this.portalFrustums.size);
    }

    /**
     * Public API
     */
    getFrameStats() {
        return { ...this.frameStats };
    }

    getAdaptiveSettings() {
        return { ...this.adaptiveSettings };
    }

    setAggressiveCulling(enabled) {
        this.adaptiveSettings.aggressiveCulling = enabled;
    }

    getPerformanceMetrics() {
        return this.profiler.getMetrics();
    }

    destroy() {
        this.portals.clear();
        this.portalFrustums.clear();
        this.visibleObjects.clear();
        this.culledObjects.clear();
        this.hierarchicalCulling.clear();
        this.profiler.destroy();
        this.initialized = false;
    }
}

export default PortalAwareCulling;