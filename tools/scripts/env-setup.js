#!/usr/bin/env node

/**
 * Environment Setup Script for Unity Mobile Game Development
 * Configures development environment, installs dependencies, and validates setup
 */

const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const chalk = require('chalk');
const inquirer = require('inquirer');

class EnvironmentSetup {
    constructor() {
        this.projectRoot = process.cwd();
        this.platform = process.platform;
        this.requirements = {
            node: '>=18.0.0',
            npm: '>=9.0.0',
            unity: '2023.2.20f1',
            git: '>=2.30.0'
        };
    }

    async setup() {
        console.log(chalk.blue('🚀 Starting Unity Mobile Game Development Environment Setup'));
        console.log(chalk.gray('━'.repeat(60)));

        try {
            await this.checkSystemRequirements();
            await this.setupProjectStructure();
            await this.installDependencies();
            await this.configureGitHooks();
            await this.setupMobileSDKs();
            await this.createEnvironmentFiles();
            await this.validateSetup();

            console.log(chalk.green('✅ Environment setup completed successfully!'));
            await this.displayNextSteps();
        } catch (error) {
            console.error(chalk.red(`❌ Setup failed: ${error.message}`));
            process.exit(1);
        }
    }

    async checkSystemRequirements() {
        console.log(chalk.yellow('🔍 Checking system requirements...'));

        const checks = [
            { name: 'Node.js', command: 'node --version', required: this.requirements.node },
            { name: 'npm', command: 'npm --version', required: this.requirements.npm },
            { name: 'Git', command: 'git --version', required: this.requirements.git }
        ];

        for (const check of checks) {
            try {
                const output = execSync(check.command, { encoding: 'utf8' }).trim();
                console.log(chalk.green(`✓ ${check.name}: ${output}`));
            } catch (error) {
                throw new Error(`${check.name} is required but not found. Please install ${check.name} ${check.required}`);
            }
        }

        // Check Unity (optional but recommended)
        try {
            const unityPath = this.getUnityPath();
            if (fs.existsSync(unityPath)) {
                console.log(chalk.green(`✓ Unity: Found at ${unityPath}`));
            } else {
                console.log(chalk.yellow(`⚠ Unity not found. Please install Unity ${this.requirements.unity}`));
            }
        } catch (error) {
            console.log(chalk.yellow(`⚠ Unity check failed: ${error.message}`));
        }
    }

    getUnityPath() {
        const unityPaths = {
            darwin: '/Applications/Unity/Hub/Editor/2023.2.20f1/Unity.app/Contents/MacOS/Unity',
            win32: 'C:\\Program Files\\Unity\\Hub\\Editor\\2023.2.20f1\\Editor\\Unity.exe',
            linux: '/opt/Unity/Editor/Unity'
        };

        return unityPaths[this.platform];
    }

    async setupProjectStructure() {
        console.log(chalk.yellow('📁 Setting up project structure...'));

        const directories = [
            'Assets/Scripts',
            'Assets/Scenes',
            'Assets/Materials',
            'Assets/Textures',
            'Assets/Prefabs',
            'Assets/Audio',
            'Assets/Plugins',
            'Assets/StreamingAssets',
            'ProjectSettings',
            'Packages',
            'UserSettings',
            'Builds/iOS',
            'Builds/Android',
            'Builds/WebGL',
            'tools/scripts',
            'tools/ci',
            'tools/optimization',
            'config/environments',
            'config/build',
            'config/analytics',
            'tests/unit',
            'tests/integration',
            'tests/performance',
            'docs/api',
            'docs/setup',
            'docs/deployment'
        ];

        directories.forEach(dir => {
            const fullPath = path.join(this.projectRoot, dir);
            if (!fs.existsSync(fullPath)) {
                fs.mkdirSync(fullPath, { recursive: true });
                console.log(chalk.gray(`  Created: ${dir}`));
            }
        });

        console.log(chalk.green('✓ Project structure setup complete'));
    }

    async installDependencies() {
        console.log(chalk.yellow('📦 Installing Node.js dependencies...'));

        try {
            execSync('npm install', { stdio: 'inherit', cwd: this.projectRoot });
            console.log(chalk.green('✓ Dependencies installed successfully'));
        } catch (error) {
            throw new Error('Failed to install Node.js dependencies');
        }
    }

    async configureGitHooks() {
        console.log(chalk.yellow('🪝 Configuring Git hooks...'));

        const hookScript = `#!/bin/sh
# Pre-commit hook for Unity project
echo "Running pre-commit checks..."

# Run linting
npm run lint || exit 1

# Run unit tests
npm run test:unit || exit 1

echo "Pre-commit checks passed!"
`;

        const hookPath = path.join(this.projectRoot, '.git/hooks/pre-commit');
        fs.writeFileSync(hookPath, hookScript);

        try {
            fs.chmodSync(hookPath, '755');
            console.log(chalk.green('✓ Git hooks configured'));
        } catch (error) {
            console.log(chalk.yellow('⚠ Could not set executable permissions on Git hook'));
        }
    }

    async setupMobileSDKs() {
        console.log(chalk.yellow('📱 Checking mobile SDK setup...'));

        const { setupAndroid, setupIOS } = await inquirer.prompt([
            {
                type: 'confirm',
                name: 'setupAndroid',
                message: 'Do you want to setup Android SDK configuration?',
                default: true
            },
            {
                type: 'confirm',
                name: 'setupIOS',
                message: 'Do you want to setup iOS SDK configuration? (macOS only)',
                default: this.platform === 'darwin'
            }
        ]);

        if (setupAndroid) {
            await this.setupAndroidSDK();
        }

        if (setupIOS && this.platform === 'darwin') {
            await this.setupIOSSDK();
        }
    }

    async setupAndroidSDK() {
        console.log(chalk.cyan('🤖 Setting up Android SDK configuration...'));

        const androidConfig = {
            buildToolsVersion: '34.0.0',
            compileSdkVersion: 34,
            targetSdkVersion: 34,
            minSdkVersion: 24,
            keystore: {
                debug: 'debug.keystore',
                release: 'release.keystore'
            }
        };

        const configPath = path.join(this.projectRoot, 'config/build/android.json');
        fs.writeFileSync(configPath, JSON.stringify(androidConfig, null, 2));

        console.log(chalk.green('✓ Android configuration created'));
    }

    async setupIOSSDK() {
        console.log(chalk.cyan('🍎 Setting up iOS SDK configuration...'));

        const iosConfig = {
            bundleId: 'com.hivegames.asteroidsroyal3d',
            version: '1.0.0',
            buildNumber: '1',
            deploymentTarget: '12.0',
            provisioningProfile: 'development',
            signingIdentity: 'iPhone Developer'
        };

        const configPath = path.join(this.projectRoot, 'config/build/ios.json');
        fs.writeFileSync(configPath, JSON.stringify(iosConfig, null, 2));

        // Create export options plist
        const exportOptions = `<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>method</key>
    <string>development</string>
    <key>teamID</key>
    <string>YOUR_TEAM_ID</string>
    <key>uploadBitcode</key>
    <false/>
    <key>uploadSymbols</key>
    <true/>
    <key>compileBitcode</key>
    <false/>
</dict>
</plist>`;

        fs.writeFileSync(path.join(this.projectRoot, 'config/build/ExportOptions.plist'), exportOptions);

        console.log(chalk.green('✓ iOS configuration created'));
    }

    async createEnvironmentFiles() {
        console.log(chalk.yellow('⚙️  Creating environment configuration files...'));

        // Development environment
        const devEnv = `# Development Environment Configuration
NODE_ENV=development
DEBUG=true

# Unity Configuration
UNITY_VERSION=2023.2.20f1
UNITY_PROJECT_PATH=${this.projectRoot}

# Build Configuration
BUILD_TARGET=development
ENABLE_PROFILER=true
ENABLE_DEEP_PROFILING=false

# Mobile Configuration
ANDROID_SDK_ROOT=
IOS_SIGNING_IDENTITY=
IOS_PROVISIONING_PROFILE=

# Analytics (Development)
ANALYTICS_ENABLED=false
ANALYTICS_API_KEY=dev_api_key

# Performance Monitoring
PERFORMANCE_MONITORING=true
CRASH_REPORTING=false
`;

        // Production environment template
        const prodEnv = `# Production Environment Configuration
NODE_ENV=production
DEBUG=false

# Unity Configuration
UNITY_VERSION=2023.2.20f1
UNITY_PROJECT_PATH=${this.projectRoot}

# Build Configuration
BUILD_TARGET=production
ENABLE_PROFILER=false
ENABLE_DEEP_PROFILING=false

# Mobile Configuration
ANDROID_SDK_ROOT=
IOS_SIGNING_IDENTITY=
IOS_PROVISIONING_PROFILE=

# Analytics (Production)
ANALYTICS_ENABLED=true
ANALYTICS_API_KEY=

# Performance Monitoring
PERFORMANCE_MONITORING=true
CRASH_REPORTING=true
`;

        fs.writeFileSync(path.join(this.projectRoot, '.env.development'), devEnv);
        fs.writeFileSync(path.join(this.projectRoot, '.env.production.template'), prodEnv);

        console.log(chalk.green('✓ Environment files created'));
    }

    async validateSetup() {
        console.log(chalk.yellow('🔍 Validating setup...'));

        const validations = [
            {
                name: 'Package.json',
                check: () => fs.existsSync(path.join(this.projectRoot, 'package.json'))
            },
            {
                name: 'Node modules',
                check: () => fs.existsSync(path.join(this.projectRoot, 'node_modules'))
            },
            {
                name: 'Unity project structure',
                check: () => fs.existsSync(path.join(this.projectRoot, 'Assets'))
            },
            {
                name: 'Build tools',
                check: () => fs.existsSync(path.join(this.projectRoot, 'tools/scripts'))
            },
            {
                name: 'Git repository',
                check: () => fs.existsSync(path.join(this.projectRoot, '.git'))
            }
        ];

        validations.forEach(validation => {
            if (validation.check()) {
                console.log(chalk.green(`✓ ${validation.name}`));
            } else {
                console.log(chalk.red(`✗ ${validation.name}`));
            }
        });
    }

    async displayNextSteps() {
        console.log(chalk.blue('\n🎯 Next Steps:'));
        console.log(chalk.gray('━'.repeat(40)));

        const steps = [
            '1. Configure your Unity project settings in ProjectSettings/',
            '2. Set up your mobile SDK paths in environment files',
            '3. Configure signing certificates for iOS/Android',
            '4. Run "npm run build" to test the build system',
            '5. Set up CI/CD secrets in your repository settings',
            '6. Start development with "npm run dev:setup"'
        ];

        steps.forEach(step => {
            console.log(chalk.cyan(`   ${step}`));
        });

        console.log(chalk.blue('\n📚 Documentation:'));
        console.log(chalk.gray('   Check docs/ folder for detailed setup guides'));

        console.log(chalk.blue('\n🛠️  Available Commands:'));
        console.log(chalk.gray('   npm run build           - Build all platforms'));
        console.log(chalk.gray('   npm run build:ios       - Build iOS'));
        console.log(chalk.gray('   npm run build:android   - Build Android'));
        console.log(chalk.gray('   npm run test            - Run tests'));
        console.log(chalk.gray('   npm run optimize:assets - Optimize assets'));
    }
}

// CLI Interface
async function main() {
    const setup = new EnvironmentSetup();
    await setup.setup();
}

if (require.main === module) {
    main().catch(error => {
        console.error(chalk.red('Setup failed:'), error);
        process.exit(1);
    });
}

module.exports = EnvironmentSetup;