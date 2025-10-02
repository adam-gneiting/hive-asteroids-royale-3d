/**
 * Jest Test Setup for Asteroids Royale 3D
 * Week 1: Core Infrastructure Test Configuration
 */

// Mock Unity API for Node.js testing environment
global.Unity = {
  Debug: {
    Log: jest.fn(),
    LogWarning: jest.fn(),
    LogError: jest.fn()
  }
};

// Mock performance APIs
global.performance = {
  now: () => Date.now()
};

// Test utilities
global.TestHelpers = {
  // Create mock GameObject
  createMockGameObject: (name = 'TestObject') => ({
    name,
    transform: {
      position: { x: 0, y: 0, z: 0 },
      rotation: { x: 0, y: 0, z: 0, w: 1 },
      localScale: { x: 1, y: 1, z: 1 }
    },
    GetComponent: jest.fn(),
    AddComponent: jest.fn()
  }),

  // Create mock component
  createMockComponent: (type) => ({
    enabled: true,
    gameObject: global.TestHelpers.createMockGameObject()
  }),

  // Memory allocation helper
  allocateTestMemory: (bytes) => new ArrayBuffer(bytes)
};

// Coverage thresholds for Week 1
global.WEEK1_COVERAGE = {
  statements: 80,
  branches: 80,
  functions: 80,
  lines: 80
};

console.log('✅ Week 1 Test Infrastructure Initialized');
console.log('📊 Coverage Target: 80%+ for all metrics');
console.log('🧪 Test Environment: Jest with Unity mocks');
