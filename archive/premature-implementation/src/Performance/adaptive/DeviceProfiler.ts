import {
  DeviceTier,
  HardwareProfile,
  PerformanceBaseline,
  GPUCapabilities,
  MemoryProfile,
  FeatureMatrix,
  Resolution
} from './types';

export class DeviceProfiler {
  private profile: HardwareProfile | null = null;
  private gpuCapabilities: GPUCapabilities | null = null;
  private memoryProfile: MemoryProfile | null = null;
  private features: FeatureMatrix | null = null;

  async detectHardware(): Promise<HardwareProfile> {
    if (this.profile) {
      return this.profile;
    }

    const resolution = this.getScreenResolution();
    const platform = this.detectPlatform();

    this.profile = {
      deviceModel: this.getDeviceModel(),
      gpuModel: await this.getGPUModel(),
      cpuCores: this.getCPUCores(),
      memoryGB: await this.getMemoryGB(),
      screenResolution: resolution,
      refreshRate: this.getRefreshRate(),
      platform,
      userAgent: navigator.userAgent
    };

    return this.profile;
  }

  async classifyDevice(): Promise<DeviceTier> {
    const profile = await this.detectHardware();
    const score = this.calculateDeviceScore(profile);

    if (score >= 900) return DeviceTier.FLAGSHIP;
    if (score >= 700) return DeviceTier.HIGH_END;
    if (score >= 500) return DeviceTier.MID_RANGE;
    return DeviceTier.LOW_END;
  }

  async measurePerformance(): Promise<PerformanceBaseline> {
    const startTime = performance.now();

    // CPU benchmark
    const cpuScore = await this.benchmarkCPU();

    // GPU benchmark
    const renderScore = await this.benchmarkGPU();

    // Memory benchmark
    const memoryScore = await this.benchmarkMemory();

    const benchmarkTime = performance.now() - startTime;
    const overallScore = (cpuScore * 0.3 + renderScore * 0.5 + memoryScore * 0.2);

    return {
      renderScore,
      cpuScore,
      memoryScore,
      overallScore,
      benchmarkTime,
      timestamp: Date.now()
    };
  }

  async assessGPUCapabilities(): Promise<GPUCapabilities> {
    if (this.gpuCapabilities) {
      return this.gpuCapabilities;
    }

    const canvas = document.createElement('canvas');
    const gl = this.createGLContext(canvas);

    if (!gl) {
      // Fallback capabilities for context creation failure
      this.gpuCapabilities = {
        webGLVersion: '1',
        webGPUSupported: false,
        maxTextureSize: 1024,
        maxRenderTargets: 1,
        maxVertexAttribs: 8,
        maxVaryingVectors: 8,
        maxAnisotropy: 1,
        supportsInstancing: false,
        supportsPBR: false,
        supportsHDR: false,
        extensions: []
      };
      return this.gpuCapabilities;
    }

    const extensions = this.getGLExtensions(gl);

    this.gpuCapabilities = {
      webGLVersion: this.getWebGLVersion(gl),
      webGPUSupported: 'gpu' in navigator,
      maxTextureSize: gl.getParameter(gl.MAX_TEXTURE_SIZE),
      maxRenderTargets: this.getMaxRenderTargets(gl),
      maxVertexAttribs: gl.getParameter(gl.MAX_VERTEX_ATTRIBS),
      maxVaryingVectors: gl.getParameter(gl.MAX_VARYING_VECTORS),
      maxAnisotropy: this.getMaxAnisotropy(gl, extensions),
      supportsInstancing: extensions.includes('ANGLE_instanced_arrays'),
      supportsPBR: this.supportsPBR(gl, extensions),
      supportsHDR: extensions.includes('EXT_color_buffer_half_float'),
      extensions
    };

    return this.gpuCapabilities;
  }

  async measureMemoryBandwidth(): Promise<MemoryProfile> {
    // Use performance.memory if available (Chrome)
    const memInfo = (performance as any).memory;

    const totalRAM = this.estimateRAM();
    const availableRAM = memInfo ?
      Math.max(0, totalRAM - (memInfo.usedJSHeapSize / (1024 * 1024 * 1024))) :
      totalRAM * 0.7; // Estimate 70% available

    // Simple memory bandwidth test
    const bandwidth = await this.testMemoryBandwidth();
    const latency = await this.testMemoryLatency();

    this.memoryProfile = {
      totalRAM,
      availableRAM,
      bandwidth,
      latency,
      gcPressure: this.estimateGCPressure(),
      heapSize: memInfo ? memInfo.totalJSHeapSize / (1024 * 1024) : 0
    };

    return this.memoryProfile;
  }

  async detectFeatureSupport(): Promise<FeatureMatrix> {
    if (this.features) {
      return this.features;
    }

    this.features = {
      webGL: !!this.createGLContext(document.createElement('canvas')),
      webGPU: 'gpu' in navigator,
      webAssembly: 'WebAssembly' in window,
      offscreenCanvas: 'OffscreenCanvas' in window,
      sharedArrayBuffer: 'SharedArrayBuffer' in window,
      deviceOrientation: 'DeviceOrientationEvent' in window,
      touchEvents: 'ontouchstart' in window,
      accelerometer: 'DeviceMotionEvent' in window,
      gyroscope: 'DeviceOrientationEvent' in window,
      gamepad: 'getGamepads' in navigator,
      fullscreen: 'requestFullscreen' in document.documentElement,
      pointerLock: 'requestPointerLock' in document.documentElement
    };

    return this.features;
  }

  isMobile(): boolean {
    return /Android|iPhone|iPad|iPod|BlackBerry|IEMobile|Opera Mini/i.test(navigator.userAgent);
  }

  private calculateDeviceScore(profile: HardwareProfile): number {
    let score = 0;

    // CPU contribution (25%)
    score += this.getCPUScore(profile) * 0.25;

    // GPU contribution (40%)
    score += this.getGPUScore() * 0.4;

    // Memory contribution (20%)
    score += this.getMemoryScore(profile) * 0.2;

    // Display contribution (15%)
    score += this.getDisplayScore(profile) * 0.15;

    return Math.min(1000, Math.max(0, score));
  }

  private getCPUScore(profile: HardwareProfile): number {
    const cores = profile.cpuCores;
    const baseScore = cores * 100;

    // Adjust based on platform and known architectures
    if (profile.platform === 'ios') {
      return baseScore * 1.2; // iOS generally more optimized
    }

    return baseScore;
  }

  private getGPUScore(): number {
    if (!this.gpuCapabilities) {
      return 300; // Default score
    }

    let score = 0;

    // Base score from texture size
    score += Math.log2(this.gpuCapabilities.maxTextureSize) * 50;

    // WebGL 2 bonus
    if (this.gpuCapabilities.webGLVersion === '2') {
      score += 200;
    }

    // Feature bonuses
    if (this.gpuCapabilities.supportsInstancing) score += 100;
    if (this.gpuCapabilities.supportsPBR) score += 150;
    if (this.gpuCapabilities.supportsHDR) score += 100;

    return Math.min(1000, score);
  }

  private getMemoryScore(profile: HardwareProfile): number {
    return Math.min(1000, profile.memoryGB * 125);
  }

  private getDisplayScore(profile: HardwareProfile): number {
    const { width, height, pixelRatio } = profile.screenResolution;
    const pixels = width * height * pixelRatio * pixelRatio;
    const refreshBonus = profile.refreshRate > 60 ? 100 : 0;

    return Math.min(1000, (pixels / 1000000) * 200 + refreshBonus);
  }

  private getScreenResolution(): Resolution {
    return {
      width: screen.width,
      height: screen.height,
      pixelRatio: window.devicePixelRatio || 1
    };
  }

  private detectPlatform(): 'ios' | 'android' | 'desktop' | 'unknown' {
    const ua = navigator.userAgent.toLowerCase();

    if (/iphone|ipad|ipod/.test(ua)) return 'ios';
    if (/android/.test(ua)) return 'android';
    if (/windows|mac|linux/.test(ua) && !this.isMobile()) return 'desktop';

    return 'unknown';
  }

  private getDeviceModel(): string {
    const ua = navigator.userAgent;

    // Extract device model from user agent
    const iPhoneMatch = ua.match(/iPhone(\d+,\d+)/);
    if (iPhoneMatch) return `iPhone ${iPhoneMatch[1]}`;

    const androidMatch = ua.match(/Android.*?;\s*([^)]+)/);
    if (androidMatch) return androidMatch[1].trim();

    return 'Unknown Device';
  }

  private async getGPUModel(): Promise<string> {
    try {
      const canvas = document.createElement('canvas');
      const gl = this.createGLContext(canvas);

      if (gl) {
        const debugInfo = gl.getExtension('WEBGL_debug_renderer_info');
        if (debugInfo) {
          return gl.getParameter(debugInfo.UNMASKED_RENDERER_WEBGL) || 'Unknown GPU';
        }
      }
    } catch (error) {
      console.warn('Failed to get GPU model:', error);
    }

    return 'Unknown GPU';
  }

  private getCPUCores(): number {
    return navigator.hardwareConcurrency || 4; // Fallback to 4 cores
  }

  private async getMemoryGB(): Promise<number> {
    // Estimate memory based on various signals
    const memInfo = (navigator as any).deviceMemory;
    if (memInfo) return memInfo;

    // Fallback estimation based on platform and other factors
    if (this.isMobile()) {
      return this.estimateMobileMemory();
    }

    return 8; // Default assumption for desktop
  }

  private estimateMobileMemory(): number {
    const ua = navigator.userAgent;

    // iOS memory estimation
    if (/iPhone/.test(ua)) {
      if (/iPhone1[5-9]/.test(ua)) return 6; // iPhone 15+ series
      if (/iPhone1[3-4]/.test(ua)) return 4; // iPhone 13-14 series
      if (/iPhone1[0-2]/.test(ua)) return 3; // iPhone X-12 series
      return 2; // Older iPhones
    }

    // Android memory estimation (very rough)
    if (/Android/.test(ua)) {
      const androidVersion = parseFloat(ua.match(/Android (\d+\.\d+)/)?.[1] || '0');
      if (androidVersion >= 12) return 6;
      if (androidVersion >= 10) return 4;
      return 3;
    }

    return 4; // Default for mobile
  }

  private getRefreshRate(): number {
    return (screen as any).refreshRate || 60;
  }

  private createGLContext(canvas: HTMLCanvasElement): WebGLRenderingContext | WebGL2RenderingContext | null {
    const options = { antialias: false, alpha: false };

    return canvas.getContext('webgl2', options) ||
           canvas.getContext('webgl', options) ||
           canvas.getContext('experimental-webgl', options);
  }

  private getWebGLVersion(gl: WebGLRenderingContext | WebGL2RenderingContext): string {
    return gl instanceof WebGL2RenderingContext ? '2' : '1';
  }

  private getGLExtensions(gl: WebGLRenderingContext | WebGL2RenderingContext): string[] {
    return gl.getSupportedExtensions() || [];
  }

  private getMaxRenderTargets(gl: WebGLRenderingContext | WebGL2RenderingContext): number {
    if (gl instanceof WebGL2RenderingContext) {
      return gl.getParameter(gl.MAX_DRAW_BUFFERS);
    }

    const drawBuffers = gl.getExtension('WEBGL_draw_buffers');
    return drawBuffers ? gl.getParameter(drawBuffers.MAX_DRAW_BUFFERS_WEBGL) : 1;
  }

  private getMaxAnisotropy(gl: WebGLRenderingContext | WebGL2RenderingContext, extensions: string[]): number {
    const anisotropyExt = gl.getExtension('EXT_texture_filter_anisotropic');
    return anisotropyExt ? gl.getParameter(anisotropyExt.MAX_TEXTURE_MAX_ANISOTROPY_EXT) : 1;
  }

  private supportsPBR(gl: WebGLRenderingContext | WebGL2RenderingContext, extensions: string[]): boolean {
    // Check for extensions needed for PBR rendering
    return extensions.includes('OES_standard_derivatives') &&
           extensions.includes('EXT_shader_texture_lod');
  }

  private estimateRAM(): number {
    const memInfo = (navigator as any).deviceMemory;
    if (memInfo) return memInfo;

    // Platform-based estimation
    if (this.isMobile()) {
      return this.estimateMobileMemory();
    }

    return 8; // Desktop default
  }

  private async testMemoryBandwidth(): Promise<number> {
    const arraySize = 1024 * 1024; // 1MB
    const iterations = 10;
    const array = new Float32Array(arraySize);

    const start = performance.now();

    for (let i = 0; i < iterations; i++) {
      // Write test
      for (let j = 0; j < arraySize; j++) {
        array[j] = Math.random();
      }

      // Read test
      let sum = 0;
      for (let j = 0; j < arraySize; j++) {
        sum += array[j];
      }
    }

    const duration = performance.now() - start;
    const bytesProcessed = arraySize * 4 * 2 * iterations; // Float32 = 4 bytes, read+write

    return (bytesProcessed / 1024 / 1024) / (duration / 1000); // MB/s
  }

  private async testMemoryLatency(): Promise<number> {
    const iterations = 1000;
    const array = new Float32Array(1024);

    const start = performance.now();

    for (let i = 0; i < iterations; i++) {
      const index = Math.floor(Math.random() * array.length);
      array[index] = array[index] + 1;
    }

    const duration = performance.now() - start;
    return duration / iterations; // Average latency per access
  }

  private estimateGCPressure(): number {
    const memInfo = (performance as any).memory;
    if (!memInfo) return 0;

    const heapUsage = memInfo.usedJSHeapSize / memInfo.totalJSHeapSize;
    return Math.min(1, Math.max(0, heapUsage));
  }

  private async benchmarkCPU(): Promise<number> {
    const iterations = 100000;
    const start = performance.now();

    // CPU-intensive calculation
    let result = 0;
    for (let i = 0; i < iterations; i++) {
      result += Math.sqrt(Math.sin(i) * Math.cos(i));
    }

    const duration = performance.now() - start;
    const score = Math.max(0, 1000 - duration); // Higher score for faster execution

    return Math.min(1000, score);
  }

  private async benchmarkGPU(): Promise<number> {
    const canvas = document.createElement('canvas');
    canvas.width = 512;
    canvas.height = 512;

    const gl = this.createGLContext(canvas);
    if (!gl) return 100; // Fallback score

    // Simple GPU benchmark
    const start = performance.now();

    // Create and render to texture multiple times
    for (let i = 0; i < 10; i++) {
      gl.clear(gl.COLOR_BUFFER_BIT);
      // Draw a simple quad with some shader work
      this.drawBenchmarkQuad(gl);
    }

    // Force GPU sync
    gl.finish();

    const duration = performance.now() - start;
    const score = Math.max(0, 1000 - duration * 10); // Scale the score

    return Math.min(1000, score);
  }

  private drawBenchmarkQuad(gl: WebGLRenderingContext | WebGL2RenderingContext): void {
    // Simple quad rendering for GPU benchmark
    // This is a minimal implementation
    const vertices = new Float32Array([
      -1, -1,
       1, -1,
      -1,  1,
       1,  1
    ]);

    const buffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(gl.ARRAY_BUFFER, vertices, gl.STATIC_DRAW);

    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);

    gl.deleteBuffer(buffer);
  }

  private async benchmarkMemory(): Promise<number> {
    const start = performance.now();

    // Memory allocation and access patterns
    const arrays: Float32Array[] = [];
    const arraySize = 64 * 1024; // 64KB arrays
    const arrayCount = 100;

    // Allocation test
    for (let i = 0; i < arrayCount; i++) {
      arrays.push(new Float32Array(arraySize));
    }

    // Access pattern test
    for (let i = 0; i < arrays.length; i++) {
      const array = arrays[i];
      for (let j = 0; j < array.length; j += 64) {
        array[j] = Math.random();
      }
    }

    const duration = performance.now() - start;
    const score = Math.max(0, 1000 - duration); // Higher score for faster memory operations

    return Math.min(1000, score);
  }
}