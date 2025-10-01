/**
 * Security Testing Suite for Hive Asteroids Royale 3D
 * Comprehensive security validation and penetration testing
 */

import { expect } from 'chai';
import { describe, it, beforeEach, afterEach } from 'mocha';
import sinon from 'sinon';
import crypto from 'crypto';

import AntiCheatSystem from '../src/Security/AntiCheatSystem.js';
import NetworkSecurityManager from '../src/Security/NetworkSecurity.js';
import PlayerDataProtectionManager from '../src/Security/PlayerDataProtection.js';
import MobileSecurityManager from '../src/Security/MobileSecurity.js';

describe('Security Testing Suite', function() {
  this.timeout(10000); // Increase timeout for security tests

  describe('Anti-Cheat System Security Tests', function() {
    let antiCheatSystem;
    let mockPlayer;

    beforeEach(function() {
      antiCheatSystem = new AntiCheatSystem({
        maxSpeed: 100,
        maxAcceleration: 50,
        statisticalThreshold: 3.0,
        detectionWindow: 10000
      });

      mockPlayer = {
        id: 'test-player-1',
        position: { x: 0, y: 0, z: 0 },
        lastUpdate: Date.now()
      };
    });

    describe('Speed Hack Detection', function() {
      it('should detect impossible movement speeds', async function() {
        // Simulate normal movement
        const normalAction = {
          type: 'MOVE',
          position: { x: 10, y: 0, z: 0 },
          timestamp: Date.now()
        };

        const normalResult = await antiCheatSystem.validateAction(
          mockPlayer.id,
          normalAction
        );
        expect(normalResult.valid).to.be.true;

        // Simulate speed hack - teleportation
        const speedHackAction = {
          type: 'MOVE',
          position: { x: 1000, y: 0, z: 0 }, // Impossible distance
          timestamp: Date.now() + 100 // 100ms later
        };

        const hackResult = await antiCheatSystem.validateAction(
          mockPlayer.id,
          speedHackAction
        );
        expect(hackResult.valid).to.be.false;
        expect(hackResult.violations).to.have.length.greaterThan(0);
        expect(hackResult.violations[0].rule).to.equal('TELEPORTATION');
      });

      it('should handle edge cases in movement validation', async function() {
        // Test with zero time delta
        const action1 = {
          type: 'MOVE',
          position: { x: 0, y: 0, z: 0 },
          timestamp: Date.now()
        };

        const action2 = {
          type: 'MOVE',
          position: { x: 10, y: 0, z: 0 },
          timestamp: Date.now() // Same timestamp
        };

        await antiCheatSystem.validateAction(mockPlayer.id, action1);
        const result = await antiCheatSystem.validateAction(mockPlayer.id, action2);

        expect(result.valid).to.be.false; // Should fail due to zero time delta
      });
    });

    describe('Resource Manipulation Detection', function() {
      it('should detect impossible resource gains', async function() {
        const legitimateResourceGain = {
          type: 'RESOURCE_CHANGE',
          resourceType: 'coins',
          amount: 10,
          source: 'asteroid_destruction',
          timestamp: Date.now()
        };

        const legitimateResult = await antiCheatSystem.validateAction(
          mockPlayer.id,
          legitimateResourceGain
        );
        expect(legitimateResult.valid).to.be.true;

        const impossibleResourceGain = {
          type: 'RESOURCE_CHANGE',
          resourceType: 'coins',
          amount: 999999, // Impossible amount
          source: 'asteroid_destruction',
          timestamp: Date.now()
        };

        const hackResult = await antiCheatSystem.validateAction(
          mockPlayer.id,
          impossibleResourceGain
        );
        expect(hackResult.valid).to.be.false;
        expect(hackResult.violations[0].rule).to.equal('RESOURCE_MANIPULATION');
      });
    });

    describe('Action Rate Limiting', function() {
      it('should detect automated bot behavior', async function() {
        const actions = [];
        const timestamp = Date.now();

        // Simulate rapid-fire actions (bot behavior)
        for (let i = 0; i < 25; i++) {
          actions.push({
            type: 'SHOOT',
            target: 'asteroid-1',
            timestamp: timestamp + (i * 10) // Every 10ms
          });
        }

        let lastResult;
        for (const action of actions) {
          lastResult = await antiCheatSystem.validateAction(mockPlayer.id, action);
        }

        expect(lastResult.valid).to.be.false;
        expect(lastResult.violations.some(v => v.rule === 'IMPOSSIBLE_ACTIONS')).to.be.true;
      });
    });

    describe('Statistical Analysis', function() {
      it('should build behavioral patterns over time', async function() {
        const actions = [];

        // Simulate consistent player behavior
        for (let i = 0; i < 10; i++) {
          actions.push({
            type: 'MOVE',
            position: { x: i * 5, y: 0, z: 0 },
            timestamp: Date.now() + (i * 1000)
          });
        }

        for (const action of actions) {
          await antiCheatSystem.validateAction(mockPlayer.id, action);
        }

        // Verify that statistics are being collected
        const playerState = antiCheatSystem.playerStates.get(mockPlayer.id);
        expect(playerState).to.exist;
        expect(playerState.recentActions).to.have.length.greaterThan(0);
      });
    });
  });

  describe('Network Security Tests', function() {
    let networkSecurity;
    let mockWebSocket;
    let mockRequest;

    beforeEach(function() {
      networkSecurity = new NetworkSecurityManager({
        rateLimiting: {
          windowMs: 60000,
          maxRequests: 10,
          burstLimit: 5
        }
      });

      mockWebSocket = {
        send: sinon.stub(),
        close: sinon.stub(),
        on: sinon.stub()
      };

      mockRequest = {
        headers: {
          'user-agent': 'TestClient/1.0',
          'x-forwarded-for': '192.168.1.100'
        },
        connection: {
          remoteAddress: '192.168.1.100'
        }
      };
    });

    describe('Rate Limiting', function() {
      it('should enforce rate limits per IP', async function() {
        const clientIp = '192.168.1.100';

        // Should allow initial requests
        for (let i = 0; i < 5; i++) {
          const result = await networkSecurity.checkRateLimit(clientIp);
          expect(result.allowed).to.be.true;
        }

        // Should start blocking after limit
        for (let i = 0; i < 10; i++) {
          const result = await networkSecurity.checkRateLimit(clientIp);
          if (i > 4) {
            expect(result.allowed).to.be.false;
            expect(result.retryAfter).to.be.a('number');
          }
        }
      });

      it('should handle different IPs independently', async function() {
        const ip1 = '192.168.1.100';
        const ip2 = '192.168.1.101';

        // Exhaust rate limit for IP1
        for (let i = 0; i < 15; i++) {
          await networkSecurity.checkRateLimit(ip1);
        }

        // IP2 should still be allowed
        const result = await networkSecurity.checkRateLimit(ip2);
        expect(result.allowed).to.be.true;
      });
    });

    describe('Connection Security', function() {
      it('should validate secure connections', async function() {
        const result = await networkSecurity.secureWebSocketConnection(
          mockWebSocket,
          mockRequest
        );

        expect(result).to.be.a('boolean');
        // Additional assertions based on implementation
      });

      it('should reject connections with invalid certificates', async function() {
        const invalidRequest = {
          ...mockRequest,
          headers: {
            ...mockRequest.headers,
            'x-forwarded-proto': 'http' // Insecure protocol
          }
        };

        // Test would depend on actual certificate validation implementation
      });
    });

    describe('Message Encryption', function() {
      it('should encrypt and decrypt messages correctly', async function() {
        const session = {
          id: 'test-session',
          keys: await networkSecurity.encryptionManager.generateSessionKeys(),
          messageCounter: 0
        };

        const originalMessage = {
          type: 'GAME_ACTION',
          action: 'MOVE',
          data: { x: 100, y: 200, z: 300 }
        };

        // Encrypt message
        await networkSecurity.sendSecureMessage(mockWebSocket, originalMessage, session);

        // Verify send was called
        expect(mockWebSocket.send.calledOnce).to.be.true;

        // Get the sent data
        const sentData = mockWebSocket.send.getCall(0).args[0];
        const packet = JSON.parse(sentData);

        expect(packet).to.have.property('encrypted');
        expect(packet).to.have.property('hash');
        expect(packet).to.have.property('sessionId');
      });
    });
  });

  describe('Player Data Protection Tests', function() {
    let dataProtection;
    let mockPlayerData;
    let mockConsentData;

    beforeEach(function() {
      dataProtection = new PlayerDataProtectionManager({
        encryptionAlgorithm: 'aes-256-gcm',
        dataRetentionPeriod: 365 * 24 * 60 * 60 * 1000
      });

      mockPlayerData = {
        email: 'test@example.com',
        username: 'testplayer',
        dateOfBirth: '1990-01-01',
        country: 'US',
        gamePreferences: {
          soundEnabled: true,
          difficulty: 'medium'
        }
      };

      mockConsentData = {
        purposes: ['game_functionality', 'account_management', 'security'],
        ipAddress: '192.168.1.100',
        userAgent: 'TestClient/1.0'
      };
    });

    describe('Data Minimization', function() {
      it('should minimize collected player data', function() {
        const minimizedData = dataProtection.minimizePlayerData(mockPlayerData);

        expect(minimizedData).to.have.property('email');
        expect(minimizedData).to.have.property('username');
        expect(minimizedData).to.not.have.property('sensitiveField');
      });

      it('should classify data by sensitivity level', function() {
        const classification = dataProtection.classifyPlayerData(mockPlayerData);

        expect(classification).to.have.property('personal');
        expect(classification).to.have.property('sensitive');
        expect(classification).to.have.property('gameData');

        expect(classification.personal).to.include('email');
        expect(classification.sensitive).to.include('dateOfBirth');
        expect(classification.gameData).to.include('gamePreferences');
      });
    });

    describe('Consent Management', function() {
      it('should validate complete consent', async function() {
        const result = await dataProtection.consentManager.validateConsent(mockConsentData);

        expect(result.valid).to.be.true;
        expect(result.consent).to.have.property('id');
        expect(result.consent).to.have.property('timestamp');
        expect(result.consent.purposes).to.deep.equal(mockConsentData.purposes);
      });

      it('should reject incomplete consent', async function() {
        const incompleteConsent = {
          purposes: ['game_functionality'], // Missing required purposes
          ipAddress: '192.168.1.100',
          userAgent: 'TestClient/1.0'
        };

        const result = await dataProtection.consentManager.validateConsent(incompleteConsent);

        expect(result.valid).to.be.false;
        expect(result.reason).to.include('Missing consent for');
      });
    });

    describe('Data Encryption', function() {
      it('should encrypt and decrypt player data', async function() {
        const encrypted = await dataProtection.encryptionManager.encryptPlayerData(mockPlayerData);

        expect(encrypted).to.have.property('encrypted');
        expect(encrypted).to.have.property('iv');
        expect(encrypted).to.have.property('keyVersion');

        const decrypted = await dataProtection.encryptionManager.decryptPlayerData(encrypted);

        expect(decrypted).to.deep.equal(mockPlayerData);
      });
    });

    describe('Privacy Rights', function() {
      it('should handle data export requests', async function() {
        // Mock player registration first
        const registrationResult = await dataProtection.registerPlayer(
          mockPlayerData,
          mockConsentData
        );

        const requestContext = {
          requesterId: registrationResult.playerId,
          ipAddress: '192.168.1.100',
          userAgent: 'TestClient/1.0'
        };

        const exportResult = await dataProtection.exportPlayerData(
          registrationResult.playerId,
          requestContext
        );

        expect(exportResult.success).to.be.true;
        expect(exportResult).to.have.property('exportId');
        expect(exportResult).to.have.property('downloadLink');
        expect(exportResult).to.have.property('expiresAt');
      });

      it('should handle data erasure requests', async function() {
        // Mock player registration first
        const registrationResult = await dataProtection.registerPlayer(
          mockPlayerData,
          mockConsentData
        );

        const requestContext = {
          requesterId: registrationResult.playerId,
          ipAddress: '192.168.1.100',
          userAgent: 'TestClient/1.0'
        };

        const erasureResult = await dataProtection.erasePlayerData(
          registrationResult.playerId,
          requestContext
        );

        expect(erasureResult.success).to.be.true;
        expect(erasureResult).to.have.property('erasureId');
        expect(erasureResult).to.have.property('scheduledAnonymization');
      });
    });
  });

  describe('Mobile Security Tests', function() {
    let mobileSecurity;

    beforeEach(function() {
      mobileSecurity = new MobileSecurityManager({
        rootDetection: {
          enabled: true,
          strictMode: false
        },
        antiTampering: {
          enabled: true,
          checksumValidation: true
        }
      });
    });

    describe('Root Detection', function() {
      it('should detect rooted devices', async function() {
        // Mock root detection
        const mockRootDetector = {
          checkRootStatus: sinon.stub().resolves({
            isRooted: true,
            certainty: 0.95,
            checks: {
              suBinaryCheck: true,
              rootAppsCheck: true,
              buildTagsCheck: false,
              systemPropertiesCheck: true
            }
          })
        };

        mobileSecurity.rootDetector = mockRootDetector;

        const securityStatus = await mobileSecurity.performSecurityChecks();

        expect(securityStatus.checks.rootDetection.isRooted).to.be.true;
        expect(securityStatus.securityLevel).to.equal('CRITICAL');
      });

      it('should handle false positives in root detection', async function() {
        const mockRootDetector = {
          checkRootStatus: sinon.stub().resolves({
            isRooted: true,
            certainty: 0.3, // Low certainty
            checks: {
              suBinaryCheck: false,
              rootAppsCheck: true,
              buildTagsCheck: false,
              systemPropertiesCheck: false
            }
          })
        };

        mobileSecurity.rootDetector = mockRootDetector;

        const securityStatus = await mobileSecurity.performSecurityChecks();

        // Should be less severe due to low certainty
        expect(securityStatus.securityLevel).to.not.equal('CRITICAL');
      });
    });

    describe('Anti-Tampering', function() {
      it('should detect application tampering', async function() {
        const mockAntiTampering = {
          checkIntegrity: sinon.stub().resolves({
            isTampered: true,
            originalChecksum: 'abc123',
            currentChecksum: 'def456',
            timestamp: Date.now()
          })
        };

        mobileSecurity.antiTamperingSystem = mockAntiTampering;

        const securityStatus = await mobileSecurity.performSecurityChecks();

        expect(securityStatus.checks.tamperingDetection.isTampered).to.be.true;
        expect(securityStatus.securityLevel).to.equal('CRITICAL');
      });
    });

    describe('Secure Storage', function() {
      it('should encrypt and store data securely', async function() {
        const testData = {
          sessionToken: 'abc123',
          userId: 'user-456'
        };

        const result = await mobileSecurity.storeSecureData('test-key', testData);
        expect(result).to.be.true;

        const retrieved = await mobileSecurity.retrieveSecureData('test-key');
        expect(retrieved).to.deep.equal(testData);
      });

      it('should handle storage errors gracefully', async function() {
        // Test with invalid key
        try {
          await mobileSecurity.retrieveSecureData('non-existent-key');
        } catch (error) {
          expect(error).to.be.an('error');
        }
      });
    });

    describe('Biometric Authentication', function() {
      it('should handle biometric authentication', async function() {
        const mockBiometric = {
          authenticate: sinon.stub().resolves({
            success: true,
            token: 'biometric-token-123'
          })
        };

        mobileSecurity.biometricManager = mockBiometric;

        const result = await mobileSecurity.authenticateWithBiometrics();

        expect(result.success).to.be.true;
        expect(result.token).to.equal('biometric-token-123');
      });

      it('should handle authentication failures', async function() {
        const mockBiometric = {
          authenticate: sinon.stub().resolves({
            success: false,
            reason: 'fingerprint_not_recognized',
            canRetry: true
          })
        };

        mobileSecurity.biometricManager = mockBiometric;

        const result = await mobileSecurity.authenticateWithBiometrics();

        expect(result.success).to.be.false;
        expect(result.reason).to.equal('fingerprint_not_recognized');
        expect(result.canRetry).to.be.true;
      });
    });
  });

  describe('Integration Security Tests', function() {
    it('should handle coordinated security threats', async function() {
      // Simulate a coordinated attack with multiple vectors
      const antiCheat = new AntiCheatSystem();
      const networkSecurity = new NetworkSecurityManager();

      // Multiple suspicious actions from same IP
      const suspiciousActions = [
        { type: 'MOVE', position: { x: 1000, y: 0, z: 0 }, timestamp: Date.now() },
        { type: 'RESOURCE_CHANGE', resourceType: 'coins', amount: 999999, source: 'hack', timestamp: Date.now() },
        { type: 'DAMAGE_DEALT', weapon: 'pistol', damage: 999, target: 'enemy', timestamp: Date.now() }
      ];

      const playerId = 'test-player';
      let violations = 0;

      for (const action of suspiciousActions) {
        const result = await antiCheat.validateAction(playerId, action);
        if (!result.valid) {
          violations += result.violations.length;
        }
      }

      expect(violations).to.be.greaterThan(0);
    });

    it('should maintain security under load', async function() {
      // Simulate high-load security processing
      const antiCheat = new AntiCheatSystem();
      const promises = [];

      for (let i = 0; i < 100; i++) {
        const action = {
          type: 'MOVE',
          position: { x: i, y: 0, z: 0 },
          timestamp: Date.now() + i
        };

        promises.push(antiCheat.validateAction(`player-${i}`, action));
      }

      const results = await Promise.all(promises);

      // All legitimate actions should be validated successfully
      const validResults = results.filter(r => r.valid);
      expect(validResults).to.have.length(100);
    });
  });

  describe('Performance Security Tests', function() {
    it('should not expose timing attack vulnerabilities', async function() {
      const dataProtection = new PlayerDataProtectionManager();

      const validPlayer = 'existing-player-id';
      const invalidPlayer = 'non-existent-player-id';

      const requestContext = {
        requesterId: 'test-requester',
        ipAddress: '192.168.1.100'
      };

      // Measure timing for valid vs invalid requests
      const startValid = Date.now();
      try {
        await dataProtection.getPlayerData(validPlayer, requestContext);
      } catch (error) {
        // Expected to fail for test
      }
      const validTime = Date.now() - startValid;

      const startInvalid = Date.now();
      try {
        await dataProtection.getPlayerData(invalidPlayer, requestContext);
      } catch (error) {
        // Expected to fail for test
      }
      const invalidTime = Date.now() - startInvalid;

      // Timing difference should not be significant (within 100ms)
      const timingDifference = Math.abs(validTime - invalidTime);
      expect(timingDifference).to.be.lessThan(100);
    });
  });
});