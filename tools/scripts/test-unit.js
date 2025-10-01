#!/usr/bin/env node

/**
 * Unit Test Runner for Hive Asteroids Royal 3D
 * Runs Jest-based unit tests
 */

const { execSync } = require('child_process');
const path = require('path');
const fs = require('fs');

const projectRoot = path.resolve(__dirname, '../..');
const testDir = path.join(projectRoot, 'tests');

console.log('🚀 Starting Unit Tests for Hive Asteroids Royal 3D');
console.log('=' .repeat(60));

// Check if Jest is available
try {
    execSync('npx jest --version', { stdio: 'pipe' });
} catch (error) {
    console.log('📦 Installing Jest...');
    try {
        execSync('npm install --save-dev jest @jest/globals', { stdio: 'inherit', cwd: projectRoot });
    } catch (installError) {
        console.error('❌ Failed to install Jest:', installError.message);
        process.exit(1);
    }
}

// Create Jest configuration if it doesn't exist
const jestConfigPath = path.join(projectRoot, 'jest.config.js');
if (!fs.existsSync(jestConfigPath)) {
    console.log('⚙️ Creating Jest configuration...');

    const jestConfig = `module.exports = {
  testEnvironment: 'node',
  testMatch: [
    '**/tests/**/*.test.js',
    '**/tests/**/*.spec.js'
  ],
  collectCoverageFrom: [
    'src/**/*.js',
    '!src/**/*.test.js',
    '!src/**/*.spec.js'
  ],
  coverageDirectory: 'coverage',
  coverageReporters: ['text', 'lcov', 'html'],
  verbose: true,
  setupFilesAfterEnv: ['<rootDir>/tests/setup.js']
};`;

    fs.writeFileSync(jestConfigPath, jestConfig);
}

// Create test setup file if it doesn't exist
const testSetupPath = path.join(testDir, 'setup.js');
if (!fs.existsSync(testSetupPath)) {
    console.log('⚙️ Creating test setup...');

    const setupContent = `// Test setup for Hive Asteroids Royal 3D
// Global test utilities and mocks

// Mock Unity engine components
global.Unity = {
    Vector3: class {
        constructor(x = 0, y = 0, z = 0) {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        static get zero() { return new Unity.Vector3(0, 0, 0); }

        magnitude() {
            return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
        }

        add(other) {
            return new Unity.Vector3(this.x + other.x, this.y + other.y, this.z + other.z);
        }

        subtract(other) {
            return new Unity.Vector3(this.x - other.x, this.y - other.y, this.z - other.z);
        }

        multiply(scalar) {
            return new Unity.Vector3(this.x * scalar, this.y * scalar, this.z * scalar);
        }

        clone() {
            return new Unity.Vector3(this.x, this.y, this.z);
        }

        toString() {
            return \`(\${this.x}, \${this.y}, \${this.z})\`;
        }
    },

    Time: {
        time: 0,
        deltaTime: 0.016
    },

    MonoBehaviour: class {
        constructor() {
            this.gameObject = { name: 'TestObject' };
        }
    }
};

// Mock performance APIs
global.performance = global.performance || {
    now: () => Date.now()
};

console.log('🔧 Test environment setup completed');
`;

    fs.writeFileSync(testSetupPath, setupContent);
}

// Run the tests
try {
    console.log('🧪 Running Unit Tests...');
    console.log('-' .repeat(60));

    const args = process.argv.slice(2);
    const testPattern = args.length > 0 ? args.join(' ') : 'tests/**/*.test.js';

    const jestArgs = [
        '--testPathPatterns=' + testPattern,
        '--colors',
        '--verbose'
    ];

    execSync(`npx jest ${jestArgs.join(' ')}`, {
        stdio: 'inherit',
        cwd: projectRoot
    });

    console.log('✅ All unit tests passed!');

} catch (error) {
    console.error('❌ Unit tests failed:', error.message);
    process.exit(1);
}