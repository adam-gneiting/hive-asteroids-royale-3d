/**
 * Jest Configuration for Asteroids Royale 3D
 * Week 1: Core Infrastructure Testing
 */

module.exports = {
  // Test environment
  testEnvironment: 'node',

  // Setup files
  setupFilesAfterEnv: ['<rootDir>/tests/setup.js'],

  // Test file patterns
  testMatch: [
    '**/tests/**/*.test.js',
    '**/tests/**/*.spec.js'
  ],

  // Ignore archived tests
  testPathIgnorePatterns: [
    '/node_modules/',
    '/archive/'
  ],

  // Coverage configuration - Week 1 targets
  collectCoverage: true,
  coverageDirectory: 'coverage',
  coverageReporters: ['text', 'lcov', 'html'],

  // Week 1 Coverage Thresholds: 80%+
  coverageThreshold: {
    global: {
      statements: 80,
      branches: 80,
      functions: 80,
      lines: 80
    }
  },

  // Coverage patterns
  collectCoverageFrom: [
    'src/**/*.js',
    '!src/**/*.test.js',
    '!src/**/*.spec.js',
    '!**/node_modules/**'
  ],

  // Module paths
  moduleDirectories: ['node_modules', 'src'],

  // Verbose output
  verbose: true,

  // Test timeout (for integration tests)
  testTimeout: 10000,

  // Transform TypeScript/ES6
  transform: {
    '^.+\\.(js|jsx)$': 'babel-jest'
  }
};
