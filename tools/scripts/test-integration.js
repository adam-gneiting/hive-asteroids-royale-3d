#!/usr/bin/env node

/**
 * Integration Test Runner for Hive Asteroids Royal 3D
 * Runs integration tests for the Zone3D system
 */

const { execSync } = require('child_process');
const path = require('path');
const fs = require('fs');

const projectRoot = path.resolve(__dirname, '../..');

console.log('🔗 Starting Integration Tests for Zone3D System');
console.log('=' .repeat(60));

// Integration tests focus on component interaction
try {
    console.log('🧪 Running Zone3D Integration Tests...');
    console.log('-' .repeat(60));

    // Run specific integration tests
    const integrationTests = [
        'tests/Zone3D/**/*.test.js'
    ];

    for (const testPattern of integrationTests) {
        console.log(`Testing: ${testPattern}`);

        try {
            execSync(`npx jest --testPathPattern="${testPattern}" --colors --verbose`, {
                stdio: 'inherit',
                cwd: projectRoot
            });
        } catch (error) {
            console.error(`❌ Integration test failed for ${testPattern}`);
            throw error;
        }
    }

    console.log('✅ All integration tests passed!');

} catch (error) {
    console.error('❌ Integration tests failed:', error.message);
    process.exit(1);
}