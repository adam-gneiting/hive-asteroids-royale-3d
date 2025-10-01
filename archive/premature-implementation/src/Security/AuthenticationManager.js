/**
 * Authentication Manager for Hive Asteroids Royale 3D
 * Secure authentication and session management system
 */

import crypto from 'crypto';
import jwt from 'jsonwebtoken';
import bcrypt from 'bcrypt';
import { EventEmitter } from 'events';
import speakeasy from 'speakeasy';

export class AuthenticationManager extends EventEmitter {
  constructor(config = {}) {
    super();
    this.config = {
      jwtSecret: process.env.JWT_SECRET || 'default-secret-change-in-production',
      jwtExpiry: '1h',
      refreshTokenExpiry: '7d',
      bcryptRounds: 12,
      sessionTimeout: 60 * 60 * 1000, // 1 hour
      maxConcurrentSessions: 3,
      mfaRequired: false,
      accountLockout: {
        enabled: true,
        maxAttempts: 5,
        lockoutDuration: 15 * 60 * 1000, // 15 minutes
        progressiveLockout: true
      },
      passwordPolicy: {
        minLength: 8,
        requireUppercase: true,
        requireLowercase: true,
        requireNumbers: true,
        requireSpecialChars: true,
        preventReuse: 5
      },
      ...config
    };

    this.sessions = new Map();
    this.failedAttempts = new Map();
    this.lockedAccounts = new Map();
    this.refreshTokens = new Map();
    this.mfaSecrets = new Map();

    this.initializeAuthentication();
  }

  /**
   * Initialize authentication system
   */
  async initializeAuthentication() {
    try {
      // Set up session cleanup
      this.setupSessionCleanup();

      // Initialize rate limiting
      this.setupRateLimiting();

      this.emit('initialized', { status: 'Authentication system initialized' });
    } catch (error) {
      this.emit('error', { error: error.message, component: 'authentication_init' });
    }
  }

  /**
   * Register a new user
   */
  async registerUser(userData) {
    try {
      const { email, password, username, ...additionalData } = userData;

      // Validate email format
      if (!this.isValidEmail(email)) {
        throw new Error('Invalid email format');
      }

      // Validate password policy
      const passwordValidation = this.validatePassword(password);
      if (!passwordValidation.valid) {
        throw new Error(`Password policy violation: ${passwordValidation.reasons.join(', ')}`);
      }

      // Check if user already exists
      const existingUser = await this.getUserByEmail(email);
      if (existingUser) {
        throw new Error('User already exists');
      }

      // Hash password
      const hashedPassword = await bcrypt.hash(password, this.config.bcryptRounds);

      // Generate MFA secret
      const mfaSecret = speakeasy.generateSecret({
        name: `Hive Asteroids Royale 3D (${email})`,
        issuer: 'Hive Games'
      });

      // Create user record
      const userId = crypto.randomUUID();
      const user = {
        id: userId,
        email,
        username,
        hashedPassword,
        mfaSecret: mfaSecret.base32,
        mfaEnabled: false,
        emailVerified: false,
        accountLocked: false,
        passwordHistory: [hashedPassword],
        created: Date.now(),
        lastLogin: null,
        loginAttempts: 0,
        ...additionalData
      };

      // Store user (would be in database)
      await this.storeUser(user);

      // Generate email verification token
      const verificationToken = this.generateVerificationToken(userId);

      // Log registration event
      this.emit('userRegistered', {
        userId,
        email,
        username,
        timestamp: Date.now()
      });

      return {
        userId,
        verificationToken,
        mfaQRCode: mfaSecret.otpauth_url
      };

    } catch (error) {
      this.emit('registrationError', { error: error.message, userData: this.sanitizeUserData(userData) });
      throw error;
    }
  }

  /**
   * Authenticate user with email and password
   */
  async authenticateUser(email, password, clientInfo = {}) {
    try {
      // Check account lockout
      if (this.isAccountLocked(email)) {
        const lockInfo = this.lockedAccounts.get(email);
        throw new Error(`Account locked until ${new Date(lockInfo.lockedUntil).toISOString()}`);
      }

      // Get user from database
      const user = await this.getUserByEmail(email);
      if (!user) {
        await this.recordFailedAttempt(email, 'user_not_found');
        throw new Error('Invalid credentials');
      }

      // Verify password
      const passwordValid = await bcrypt.compare(password, user.hashedPassword);
      if (!passwordValid) {
        await this.recordFailedAttempt(email, 'invalid_password');
        throw new Error('Invalid credentials');
      }

      // Check if email is verified
      if (!user.emailVerified) {
        throw new Error('Email not verified');
      }

      // Clear failed attempts on successful password verification
      this.clearFailedAttempts(email);

      // Check if MFA is required
      if (user.mfaEnabled || this.config.mfaRequired) {
        return {
          requiresMFA: true,
          mfaChallenge: this.generateMFAChallenge(user.id),
          partialToken: this.generatePartialToken(user.id)
        };
      }

      // Complete authentication
      return await this.completeAuthentication(user, clientInfo);

    } catch (error) {
      this.emit('authenticationError', {
        email,
        error: error.message,
        clientInfo,
        timestamp: Date.now()
      });
      throw error;
    }
  }

  /**
   * Complete MFA authentication
   */
  async completeMFAAuthentication(partialToken, mfaCode, clientInfo = {}) {
    try {
      // Verify partial token
      const payload = jwt.verify(partialToken, this.config.jwtSecret);
      if (payload.type !== 'partial') {
        throw new Error('Invalid token type');
      }

      // Get user
      const user = await this.getUserById(payload.userId);
      if (!user) {
        throw new Error('User not found');
      }

      // Verify MFA code
      const mfaValid = speakeasy.totp.verify({
        secret: user.mfaSecret,
        encoding: 'base32',
        token: mfaCode,
        window: 2 // Allow 2 time steps of variance
      });

      if (!mfaValid) {
        await this.recordFailedAttempt(user.email, 'invalid_mfa');
        throw new Error('Invalid MFA code');
      }

      // Complete authentication
      return await this.completeAuthentication(user, clientInfo);

    } catch (error) {
      this.emit('mfaAuthenticationError', {
        error: error.message,
        clientInfo,
        timestamp: Date.now()
      });
      throw error;
    }
  }

  /**
   * Complete the authentication process
   */
  async completeAuthentication(user, clientInfo) {
    // Generate session
    const session = await this.createSession(user, clientInfo);

    // Generate tokens
    const accessToken = this.generateAccessToken(user, session);
    const refreshToken = this.generateRefreshToken(user, session);

    // Update user last login
    await this.updateUserLastLogin(user.id);

    // Log successful authentication
    this.emit('authenticationSuccess', {
      userId: user.id,
      email: user.email,
      sessionId: session.id,
      clientInfo,
      timestamp: Date.now()
    });

    return {
      accessToken,
      refreshToken,
      expiresIn: this.parseExpiry(this.config.jwtExpiry),
      user: this.sanitizeUserForResponse(user),
      sessionId: session.id
    };
  }

  /**
   * Refresh access token
   */
  async refreshAccessToken(refreshToken) {
    try {
      // Verify refresh token
      const payload = jwt.verify(refreshToken, this.config.jwtSecret);
      if (payload.type !== 'refresh') {
        throw new Error('Invalid token type');
      }

      // Check if refresh token is still valid
      const storedToken = this.refreshTokens.get(payload.jti);
      if (!storedToken || storedToken.revoked) {
        throw new Error('Refresh token revoked or expired');
      }

      // Get user and session
      const user = await this.getUserById(payload.userId);
      const session = this.sessions.get(payload.sessionId);

      if (!user || !session || session.revoked) {
        throw new Error('Invalid session');
      }

      // Generate new access token
      const newAccessToken = this.generateAccessToken(user, session);

      // Log token refresh
      this.emit('tokenRefreshed', {
        userId: user.id,
        sessionId: session.id,
        timestamp: Date.now()
      });

      return {
        accessToken: newAccessToken,
        expiresIn: this.parseExpiry(this.config.jwtExpiry)
      };

    } catch (error) {
      this.emit('tokenRefreshError', { error: error.message });
      throw error;
    }
  }

  /**
   * Verify access token
   */
  async verifyAccessToken(token) {
    try {
      const payload = jwt.verify(token, this.config.jwtSecret);

      if (payload.type !== 'access') {
        throw new Error('Invalid token type');
      }

      // Check session validity
      const session = this.sessions.get(payload.sessionId);
      if (!session || session.revoked || Date.now() > session.expiresAt) {
        throw new Error('Session expired or revoked');
      }

      // Update session last activity
      session.lastActivity = Date.now();

      return {
        valid: true,
        userId: payload.userId,
        sessionId: payload.sessionId,
        permissions: payload.permissions
      };

    } catch (error) {
      return {
        valid: false,
        error: error.message
      };
    }
  }

  /**
   * Logout user and revoke session
   */
  async logout(sessionId) {
    try {
      const session = this.sessions.get(sessionId);
      if (!session) {
        throw new Error('Session not found');
      }

      // Revoke session
      session.revoked = true;
      session.revokedAt = Date.now();

      // Revoke associated refresh tokens
      for (const [tokenId, tokenData] of this.refreshTokens) {
        if (tokenData.sessionId === sessionId) {
          tokenData.revoked = true;
          tokenData.revokedAt = Date.now();
        }
      }

      this.emit('userLoggedOut', {
        userId: session.userId,
        sessionId,
        timestamp: Date.now()
      });

      return { success: true };

    } catch (error) {
      this.emit('logoutError', { sessionId, error: error.message });
      throw error;
    }
  }

  /**
   * Enable MFA for user
   */
  async enableMFA(userId, verificationCode) {
    try {
      const user = await this.getUserById(userId);
      if (!user) {
        throw new Error('User not found');
      }

      // Verify the setup code
      const mfaValid = speakeasy.totp.verify({
        secret: user.mfaSecret,
        encoding: 'base32',
        token: verificationCode,
        window: 2
      });

      if (!mfaValid) {
        throw new Error('Invalid verification code');
      }

      // Enable MFA
      await this.updateUser(userId, { mfaEnabled: true });

      // Generate backup codes
      const backupCodes = this.generateBackupCodes();
      await this.storeBackupCodes(userId, backupCodes);

      this.emit('mfaEnabled', { userId, timestamp: Date.now() });

      return { success: true, backupCodes };

    } catch (error) {
      this.emit('mfaError', { userId, error: error.message });
      throw error;
    }
  }

  /**
   * Create user session
   */
  async createSession(user, clientInfo) {
    const sessionId = crypto.randomUUID();
    const session = {
      id: sessionId,
      userId: user.id,
      clientInfo,
      created: Date.now(),
      lastActivity: Date.now(),
      expiresAt: Date.now() + this.config.sessionTimeout,
      revoked: false
    };

    // Check for too many concurrent sessions
    const userSessions = Array.from(this.sessions.values())
      .filter(s => s.userId === user.id && !s.revoked && Date.now() < s.expiresAt);

    if (userSessions.length >= this.config.maxConcurrentSessions) {
      // Revoke oldest session
      const oldestSession = userSessions.sort((a, b) => a.lastActivity - b.lastActivity)[0];
      await this.logout(oldestSession.id);
    }

    this.sessions.set(sessionId, session);
    return session;
  }

  /**
   * Generate access token
   */
  generateAccessToken(user, session) {
    const payload = {
      type: 'access',
      userId: user.id,
      email: user.email,
      sessionId: session.id,
      permissions: user.permissions || [],
      iat: Math.floor(Date.now() / 1000)
    };

    return jwt.sign(payload, this.config.jwtSecret, {
      expiresIn: this.config.jwtExpiry,
      issuer: 'hive-asteroids-royale',
      audience: 'game-client'
    });
  }

  /**
   * Generate refresh token
   */
  generateRefreshToken(user, session) {
    const tokenId = crypto.randomUUID();
    const payload = {
      type: 'refresh',
      userId: user.id,
      sessionId: session.id,
      jti: tokenId
    };

    const token = jwt.sign(payload, this.config.jwtSecret, {
      expiresIn: this.config.refreshTokenExpiry,
      issuer: 'hive-asteroids-royale',
      audience: 'game-client'
    });

    // Store refresh token metadata
    this.refreshTokens.set(tokenId, {
      userId: user.id,
      sessionId: session.id,
      created: Date.now(),
      revoked: false
    });

    return token;
  }

  /**
   * Generate partial token for MFA flow
   */
  generatePartialToken(userId) {
    const payload = {
      type: 'partial',
      userId,
      iat: Math.floor(Date.now() / 1000)
    };

    return jwt.sign(payload, this.config.jwtSecret, {
      expiresIn: '5m', // Short expiry for partial tokens
      issuer: 'hive-asteroids-royale'
    });
  }

  /**
   * Generate MFA challenge
   */
  generateMFAChallenge(userId) {
    return {
      challenge: crypto.randomUUID(),
      expiresAt: Date.now() + (5 * 60 * 1000) // 5 minutes
    };
  }

  /**
   * Record failed authentication attempt
   */
  async recordFailedAttempt(email, reason) {
    const attempts = this.failedAttempts.get(email) || [];
    attempts.push({
      timestamp: Date.now(),
      reason
    });

    // Keep only recent attempts
    const recentAttempts = attempts.filter(
      attempt => Date.now() - attempt.timestamp < this.config.accountLockout.lockoutDuration
    );

    this.failedAttempts.set(email, recentAttempts);

    // Check if account should be locked
    if (recentAttempts.length >= this.config.accountLockout.maxAttempts) {
      await this.lockAccount(email, recentAttempts.length);
    }
  }

  /**
   * Lock user account
   */
  async lockAccount(email, attemptCount) {
    let lockoutDuration = this.config.accountLockout.lockoutDuration;

    // Progressive lockout
    if (this.config.accountLockout.progressiveLockout) {
      const multiplier = Math.min(attemptCount - this.config.accountLockout.maxAttempts + 1, 10);
      lockoutDuration *= multiplier;
    }

    const lockInfo = {
      lockedAt: Date.now(),
      lockedUntil: Date.now() + lockoutDuration,
      reason: 'too_many_failed_attempts',
      attemptCount
    };

    this.lockedAccounts.set(email, lockInfo);

    this.emit('accountLocked', {
      email,
      lockInfo,
      timestamp: Date.now()
    });
  }

  /**
   * Check if account is locked
   */
  isAccountLocked(email) {
    const lockInfo = this.lockedAccounts.get(email);
    if (!lockInfo) return false;

    if (Date.now() > lockInfo.lockedUntil) {
      // Lock expired, remove it
      this.lockedAccounts.delete(email);
      return false;
    }

    return true;
  }

  /**
   * Clear failed attempts for user
   */
  clearFailedAttempts(email) {
    this.failedAttempts.delete(email);
  }

  /**
   * Validate password against policy
   */
  validatePassword(password) {
    const policy = this.config.passwordPolicy;
    const reasons = [];

    if (password.length < policy.minLength) {
      reasons.push(`Password must be at least ${policy.minLength} characters long`);
    }

    if (policy.requireUppercase && !/[A-Z]/.test(password)) {
      reasons.push('Password must contain at least one uppercase letter');
    }

    if (policy.requireLowercase && !/[a-z]/.test(password)) {
      reasons.push('Password must contain at least one lowercase letter');
    }

    if (policy.requireNumbers && !/\d/.test(password)) {
      reasons.push('Password must contain at least one number');
    }

    if (policy.requireSpecialChars && !/[!@#$%^&*(),.?":{}|<>]/.test(password)) {
      reasons.push('Password must contain at least one special character');
    }

    return {
      valid: reasons.length === 0,
      reasons
    };
  }

  /**
   * Generate backup codes for MFA
   */
  generateBackupCodes(count = 10) {
    const codes = [];
    for (let i = 0; i < count; i++) {
      codes.push(crypto.randomBytes(4).toString('hex').toUpperCase());
    }
    return codes;
  }

  /**
   * Generate email verification token
   */
  generateVerificationToken(userId) {
    const payload = {
      type: 'email_verification',
      userId,
      iat: Math.floor(Date.now() / 1000)
    };

    return jwt.sign(payload, this.config.jwtSecret, {
      expiresIn: '24h',
      issuer: 'hive-asteroids-royale'
    });
  }

  /**
   * Setup session cleanup
   */
  setupSessionCleanup() {
    setInterval(() => {
      const now = Date.now();
      for (const [sessionId, session] of this.sessions) {
        if (session.revoked || now > session.expiresAt) {
          this.sessions.delete(sessionId);
        }
      }

      // Clean up refresh tokens
      for (const [tokenId, tokenData] of this.refreshTokens) {
        if (tokenData.revoked || now > (tokenData.created + this.parseExpiry(this.config.refreshTokenExpiry))) {
          this.refreshTokens.delete(tokenId);
        }
      }
    }, 60000); // Clean up every minute
  }

  /**
   * Setup rate limiting
   */
  setupRateLimiting() {
    // Clean up old failed attempts periodically
    setInterval(() => {
      const now = Date.now();
      for (const [email, attempts] of this.failedAttempts) {
        const recentAttempts = attempts.filter(
          attempt => now - attempt.timestamp < this.config.accountLockout.lockoutDuration
        );

        if (recentAttempts.length === 0) {
          this.failedAttempts.delete(email);
        } else {
          this.failedAttempts.set(email, recentAttempts);
        }
      }

      // Clean up expired account locks
      for (const [email, lockInfo] of this.lockedAccounts) {
        if (now > lockInfo.lockedUntil) {
          this.lockedAccounts.delete(email);
        }
      }
    }, 300000); // Clean up every 5 minutes
  }

  /**
   * Utility methods
   */
  isValidEmail(email) {
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return emailRegex.test(email);
  }

  parseExpiry(expiry) {
    const match = expiry.match(/^(\d+)([smhd])$/);
    if (!match) return 3600; // Default 1 hour

    const value = parseInt(match[1]);
    const unit = match[2];

    const multipliers = { s: 1, m: 60, h: 3600, d: 86400 };
    return value * multipliers[unit];
  }

  sanitizeUserData(userData) {
    const { password, ...sanitized } = userData;
    return sanitized;
  }

  sanitizeUserForResponse(user) {
    const { hashedPassword, mfaSecret, ...sanitized } = user;
    return sanitized;
  }

  // Database interaction methods (would be implemented with actual database)
  async storeUser(user) { /* Implementation */ }
  async getUserByEmail(email) { /* Implementation */ return null; }
  async getUserById(userId) { /* Implementation */ return null; }
  async updateUser(userId, updates) { /* Implementation */ }
  async updateUserLastLogin(userId) { /* Implementation */ }
  async storeBackupCodes(userId, codes) { /* Implementation */ }
}

export default AuthenticationManager;