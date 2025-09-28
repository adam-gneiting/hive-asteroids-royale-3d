#!/usr/bin/env node

/**
 * Universal Build Script for Unity Mobile Game
 * Handles iOS, Android, and WebGL builds with optimization
 */

const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const chalk = require('chalk');

class UnityBuildSystem {
    constructor() {
        this.projectPath = process.cwd();
        this.buildsPath = path.join(this.projectPath, 'Builds');
        this.unityPath = this.getUnityPath();
        this.buildTargets = {
            ios: 'iOS',
            android: 'Android',
            webgl: 'WebGL'
        };
    }

    getUnityPath() {
        const platform = process.platform;
        const unityPaths = {
            darwin: '/Applications/Unity/Hub/Editor/2023.2.20f1/Unity.app/Contents/MacOS/Unity',
            win32: 'C:\\Program Files\\Unity\\Hub\\Editor\\2023.2.20f1\\Editor\\Unity.exe',
            linux: '/opt/Unity/Editor/Unity'
        };

        return unityPaths[platform] || 'unity';
    }

    async build(target = 'all') {
        console.log(chalk.blue(`🚀 Starting Unity build process for: ${target}`));

        try {
            // Setup build directory
            this.setupBuildDirectory();

            // Run pre-build optimizations
            await this.preBuildOptimizations();

            if (target === 'all') {
                await this.buildAll();
            } else {
                await this.buildTarget(target);
            }

            // Run post-build optimizations
            await this.postBuildOptimizations(target);

            console.log(chalk.green(`✅ Build completed successfully for: ${target}`));
        } catch (error) {
            console.error(chalk.red(`❌ Build failed: ${error.message}`));
            process.exit(1);
        }
    }

    setupBuildDirectory() {
        if (!fs.existsSync(this.buildsPath)) {
            fs.mkdirSync(this.buildsPath, { recursive: true });
        }

        Object.keys(this.buildTargets).forEach(target => {
            const targetPath = path.join(this.buildsPath, this.buildTargets[target]);
            if (!fs.existsSync(targetPath)) {
                fs.mkdirSync(targetPath, { recursive: true });
            }
        });
    }

    async preBuildOptimizations() {
        console.log(chalk.yellow('⚡ Running pre-build optimizations...'));

        // Asset optimization
        try {
            execSync('npm run optimize:assets', { stdio: 'inherit' });
        } catch (error) {
            console.warn('Asset optimization failed, continuing...');
        }

        // Code quality checks
        try {
            execSync('npm run lint', { stdio: 'inherit' });
        } catch (error) {
            console.warn('Linting failed, continuing...');
        }
    }

    async buildTarget(target) {
        const buildTarget = this.buildTargets[target];
        if (!buildTarget) {
            throw new Error(`Unknown build target: ${target}`);
        }

        console.log(chalk.blue(`📱 Building for ${buildTarget}...`));

        const buildPath = path.join(this.buildsPath, buildTarget);
        const logPath = path.join(this.buildsPath, `${target}-build.log`);

        const unityArgs = [
            '-batchmode',
            '-quit',
            '-projectPath', this.projectPath,
            '-buildTarget', buildTarget,
            '-buildPath', buildPath,
            '-logFile', logPath
        ];

        // Platform-specific arguments
        if (target === 'ios') {
            unityArgs.push('-executeMethod', 'BuildScript.BuildIOS');
        } else if (target === 'android') {
            unityArgs.push('-executeMethod', 'BuildScript.BuildAndroid');
        } else if (target === 'webgl') {
            unityArgs.push('-executeMethod', 'BuildScript.BuildWebGL');
        }

        try {
            execSync(`"${this.unityPath}" ${unityArgs.join(' ')}`, {
                stdio: 'inherit',
                timeout: 1800000 // 30 minutes
            });
        } catch (error) {
            // Check build log for details
            if (fs.existsSync(logPath)) {
                const log = fs.readFileSync(logPath, 'utf8');
                console.error(chalk.red('Build log:'), log);
            }
            throw error;
        }
    }

    async buildAll() {
        for (const target of Object.keys(this.buildTargets)) {
            await this.buildTarget(target);
        }
    }

    async postBuildOptimizations(target) {
        console.log(chalk.yellow('🔧 Running post-build optimizations...'));

        // Platform-specific optimizations
        if (target === 'android' || target === 'all') {
            await this.optimizeAndroidBuild();
        }

        if (target === 'ios' || target === 'all') {
            await this.optimizeIOSBuild();
        }

        if (target === 'webgl' || target === 'all') {
            await this.optimizeWebGLBuild();
        }

        // Generate build report
        await this.generateBuildReport(target);
    }

    async optimizeAndroidBuild() {
        console.log(chalk.cyan('🤖 Optimizing Android build...'));
        const androidPath = path.join(this.buildsPath, 'Android');

        // APK optimization would go here
        // For now, just log the build size
        if (fs.existsSync(androidPath)) {
            const files = fs.readdirSync(androidPath);
            const apkFiles = files.filter(f => f.endsWith('.apk'));

            apkFiles.forEach(apk => {
                const apkPath = path.join(androidPath, apk);
                const stats = fs.statSync(apkPath);
                const sizeInMB = (stats.size / (1024 * 1024)).toFixed(2);
                console.log(chalk.green(`📦 Android APK: ${apk} (${sizeInMB} MB)`));
            });
        }
    }

    async optimizeIOSBuild() {
        console.log(chalk.cyan('🍎 Optimizing iOS build...'));
        // iOS-specific optimizations would go here
    }

    async optimizeWebGLBuild() {
        console.log(chalk.cyan('🌐 Optimizing WebGL build...'));
        // WebGL-specific optimizations would go here
    }

    async generateBuildReport(target) {
        const report = {
            timestamp: new Date().toISOString(),
            target: target,
            status: 'success',
            builds: {}
        };

        Object.keys(this.buildTargets).forEach(t => {
            const buildPath = path.join(this.buildsPath, this.buildTargets[t]);
            if (fs.existsSync(buildPath)) {
                const files = fs.readdirSync(buildPath);
                report.builds[t] = {
                    files: files.length,
                    path: buildPath
                };
            }
        });

        const reportPath = path.join(this.buildsPath, 'build-report.json');
        fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));

        console.log(chalk.green(`📊 Build report generated: ${reportPath}`));
    }
}

// CLI Interface
async function main() {
    const args = process.argv.slice(2);
    const target = args[0] || 'all';

    const builder = new UnityBuildSystem();
    await builder.build(target);
}

if (require.main === module) {
    main().catch(error => {
        console.error(chalk.red('Build failed:'), error);
        process.exit(1);
    });
}

module.exports = UnityBuildSystem;