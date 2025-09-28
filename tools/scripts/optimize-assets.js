#!/usr/bin/env node

/**
 * Asset Optimization Pipeline for Unity Mobile Game
 * Optimizes textures, audio, and other assets for mobile deployment
 */

const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const chalk = require('chalk');
const sharp = require('sharp');
const imagemin = require('imagemin');
const imageminPngquant = require('imagemin-pngquant');
const imageminMozjpeg = require('imagemin-mozjpeg');

class AssetOptimizer {
    constructor() {
        this.projectRoot = process.cwd();
        this.assetsPath = path.join(this.projectRoot, 'Assets');
        this.texturesPath = path.join(this.assetsPath, 'Textures');
        this.audioPath = path.join(this.assetsPath, 'Audio');
        this.optimizedPath = path.join(this.projectRoot, 'Builds/Optimized');

        this.textureFormats = {
            mobile: {
                ios: 'PVRTC',
                android: 'ETC2'
            },
            desktop: 'DXT5'
        };

        this.compressionSettings = {
            textures: {
                quality: 85,
                maxSize: 2048
            },
            audio: {
                quality: 128,
                format: 'ogg'
            }
        };
    }

    async optimize(target = 'all') {
        console.log(chalk.blue('🎨 Starting Asset Optimization Pipeline'));
        console.log(chalk.gray('━'.repeat(50)));

        try {
            this.setupOptimizedDirectory();

            if (target === 'all' || target === 'textures') {
                await this.optimizeTextures();
            }

            if (target === 'all' || target === 'audio') {
                await this.optimizeAudio();
            }

            if (target === 'all' || target === 'meshes') {
                await this.optimizeMeshes();
            }

            await this.generateOptimizationReport();

            console.log(chalk.green('✅ Asset optimization completed successfully!'));
        } catch (error) {
            console.error(chalk.red(`❌ Optimization failed: ${error.message}`));
            process.exit(1);
        }
    }

    setupOptimizedDirectory() {
        if (!fs.existsSync(this.optimizedPath)) {
            fs.mkdirSync(this.optimizedPath, { recursive: true });
        }

        ['Textures', 'Audio', 'Meshes'].forEach(dir => {
            const dirPath = path.join(this.optimizedPath, dir);
            if (!fs.existsSync(dirPath)) {
                fs.mkdirSync(dirPath, { recursive: true });
            }
        });
    }

    async optimizeTextures() {
        console.log(chalk.yellow('🖼️  Optimizing textures...'));

        if (!fs.existsSync(this.texturesPath)) {
            console.log(chalk.gray('   No textures directory found, skipping...'));
            return;
        }

        const textureFiles = this.findImageFiles(this.texturesPath);
        console.log(chalk.gray(`   Found ${textureFiles.length} texture files`));

        for (const textureFile of textureFiles) {
            await this.optimizeTexture(textureFile);
        }

        console.log(chalk.green('✓ Texture optimization completed'));
    }

    findImageFiles(directory) {
        const imageExtensions = ['.png', '.jpg', '.jpeg', '.tga', '.psd'];
        const files = [];

        function scanDirectory(dir) {
            const items = fs.readdirSync(dir);

            for (const item of items) {
                const fullPath = path.join(dir, item);
                const stat = fs.statSync(fullPath);

                if (stat.isDirectory()) {
                    scanDirectory(fullPath);
                } else if (imageExtensions.some(ext => item.toLowerCase().endsWith(ext))) {
                    files.push(fullPath);
                }
            }
        }

        scanDirectory(directory);
        return files;
    }

    async optimizeTexture(filePath) {
        const fileName = path.basename(filePath);
        const fileExt = path.extname(filePath).toLowerCase();
        const outputPath = path.join(this.optimizedPath, 'Textures', fileName);

        console.log(chalk.gray(`   Processing: ${fileName}`));

        try {
            // Get original image info
            const stats = fs.statSync(filePath);
            const originalSize = stats.size;

            // Skip if file is already small
            if (originalSize < 50000) { // 50KB
                console.log(chalk.gray(`     Skipping small file: ${fileName}`));
                return;
            }

            if (fileExt === '.png') {
                await this.optimizePNG(filePath, outputPath);
            } else if (['.jpg', '.jpeg'].includes(fileExt)) {
                await this.optimizeJPEG(filePath, outputPath);
            } else {
                // For other formats (TGA, PSD), convert to PNG and optimize
                await this.convertAndOptimize(filePath, outputPath);
            }

            // Compare sizes
            if (fs.existsSync(outputPath)) {
                const optimizedStats = fs.statSync(outputPath);
                const optimizedSize = optimizedStats.size;
                const savings = ((originalSize - optimizedSize) / originalSize * 100).toFixed(1);

                console.log(chalk.green(`     Optimized: ${fileName} (${savings}% smaller)`));
            }

        } catch (error) {
            console.error(chalk.red(`     Failed to optimize ${fileName}: ${error.message}`));
        }
    }

    async optimizePNG(inputPath, outputPath) {
        await imagemin([inputPath], {
            destination: path.dirname(outputPath),
            plugins: [
                imageminPngquant({
                    quality: [0.6, 0.8],
                    strip: true
                })
            ]
        });
    }

    async optimizeJPEG(inputPath, outputPath) {
        await imagemin([inputPath], {
            destination: path.dirname(outputPath),
            plugins: [
                imageminMozjpeg({
                    quality: this.compressionSettings.textures.quality,
                    progressive: true
                })
            ]
        });
    }

    async convertAndOptimize(inputPath, outputPath) {
        const outputPngPath = outputPath.replace(path.extname(outputPath), '.png');

        await sharp(inputPath)
            .png({ quality: 80, compressionLevel: 9 })
            .resize({
                width: this.compressionSettings.textures.maxSize,
                height: this.compressionSettings.textures.maxSize,
                fit: 'inside',
                withoutEnlargement: true
            })
            .toFile(outputPngPath);
    }

    async optimizeAudio() {
        console.log(chalk.yellow('🎵 Optimizing audio files...'));

        if (!fs.existsSync(this.audioPath)) {
            console.log(chalk.gray('   No audio directory found, skipping...'));
            return;
        }

        const audioFiles = this.findAudioFiles(this.audioPath);
        console.log(chalk.gray(`   Found ${audioFiles.length} audio files`));

        for (const audioFile of audioFiles) {
            await this.optimizeAudioFile(audioFile);
        }

        console.log(chalk.green('✓ Audio optimization completed'));
    }

    findAudioFiles(directory) {
        const audioExtensions = ['.wav', '.mp3', '.ogg', '.aiff', '.flac'];
        const files = [];

        function scanDirectory(dir) {
            const items = fs.readdirSync(dir);

            for (const item of items) {
                const fullPath = path.join(dir, item);
                const stat = fs.statSync(fullPath);

                if (stat.isDirectory()) {
                    scanDirectory(fullPath);
                } else if (audioExtensions.some(ext => item.toLowerCase().endsWith(ext))) {
                    files.push(fullPath);
                }
            }
        }

        scanDirectory(directory);
        return files;
    }

    async optimizeAudioFile(filePath) {
        const fileName = path.basename(filePath);
        const baseName = path.parse(fileName).name;
        const outputPath = path.join(this.optimizedPath, 'Audio', `${baseName}.ogg`);

        console.log(chalk.gray(`   Processing: ${fileName}`));

        try {
            // Use ffmpeg to convert and compress audio
            const ffmpegCommand = [
                'ffmpeg',
                '-i', `"${filePath}"`,
                '-c:a libvorbis',
                '-q:a 4', // Quality level 4 (roughly 128kbps)
                '-ar 44100', // Sample rate
                '-ac 2', // Stereo
                '-y', // Overwrite output file
                `"${outputPath}"`
            ].join(' ');

            execSync(ffmpegCommand, { stdio: 'pipe' });

            // Compare file sizes
            const originalStats = fs.statSync(filePath);
            const optimizedStats = fs.statSync(outputPath);
            const savings = ((originalStats.size - optimizedStats.size) / originalStats.size * 100).toFixed(1);

            console.log(chalk.green(`     Optimized: ${fileName} → ${baseName}.ogg (${savings}% smaller)`));

        } catch (error) {
            console.error(chalk.red(`     Failed to optimize ${fileName}: ${error.message}`));
        }
    }

    async optimizeMeshes() {
        console.log(chalk.yellow('🗿 Optimizing 3D meshes...'));

        // This would involve mesh compression, LOD generation, etc.
        // For now, we'll just log that this step exists
        console.log(chalk.gray('   Mesh optimization not implemented yet'));
        console.log(chalk.gray('   Consider using Unity\'s built-in mesh compression'));
    }

    async generateOptimizationReport() {
        console.log(chalk.yellow('📊 Generating optimization report...'));

        const report = {
            timestamp: new Date().toISOString(),
            optimization: {
                textures: this.getDirectoryStats(path.join(this.optimizedPath, 'Textures')),
                audio: this.getDirectoryStats(path.join(this.optimizedPath, 'Audio')),
                original: {
                    textures: this.getDirectoryStats(this.texturesPath),
                    audio: this.getDirectoryStats(this.audioPath)
                }
            }
        };

        const reportPath = path.join(this.optimizedPath, 'optimization-report.json');
        fs.writeFileSync(reportPath, JSON.stringify(report, null, 2));

        console.log(chalk.green(`✓ Optimization report generated: ${reportPath}`));

        // Display summary
        this.displayOptimizationSummary(report);
    }

    getDirectoryStats(dirPath) {
        if (!fs.existsSync(dirPath)) {
            return { files: 0, totalSize: 0 };
        }

        let totalSize = 0;
        let fileCount = 0;

        function scanDirectory(dir) {
            const items = fs.readdirSync(dir);

            for (const item of items) {
                const fullPath = path.join(dir, item);
                const stat = fs.statSync(fullPath);

                if (stat.isDirectory()) {
                    scanDirectory(fullPath);
                } else {
                    totalSize += stat.size;
                    fileCount++;
                }
            }
        }

        scanDirectory(dirPath);

        return {
            files: fileCount,
            totalSize: totalSize,
            totalSizeMB: (totalSize / (1024 * 1024)).toFixed(2)
        };
    }

    displayOptimizationSummary(report) {
        console.log(chalk.blue('\n📈 Optimization Summary:'));
        console.log(chalk.gray('━'.repeat(40)));

        if (report.optimization.original.textures.files > 0) {
            const originalTextures = parseFloat(report.optimization.original.textures.totalSizeMB);
            const optimizedTextures = parseFloat(report.optimization.textures.totalSizeMB);
            const textureSavings = ((originalTextures - optimizedTextures) / originalTextures * 100).toFixed(1);

            console.log(chalk.cyan(`🖼️  Textures: ${originalTextures}MB → ${optimizedTextures}MB (${textureSavings}% reduction)`));
        }

        if (report.optimization.original.audio.files > 0) {
            const originalAudio = parseFloat(report.optimization.original.audio.totalSizeMB);
            const optimizedAudio = parseFloat(report.optimization.audio.totalSizeMB);
            const audioSavings = ((originalAudio - optimizedAudio) / originalAudio * 100).toFixed(1);

            console.log(chalk.cyan(`🎵 Audio: ${originalAudio}MB → ${optimizedAudio}MB (${audioSavings}% reduction)`));
        }
    }
}

// CLI Interface
async function main() {
    const args = process.argv.slice(2);
    const target = args[0] || 'all';

    const optimizer = new AssetOptimizer();
    await optimizer.optimize(target);
}

if (require.main === module) {
    main().catch(error => {
        console.error(chalk.red('Optimization failed:'), error);
        process.exit(1);
    });
}

module.exports = AssetOptimizer;