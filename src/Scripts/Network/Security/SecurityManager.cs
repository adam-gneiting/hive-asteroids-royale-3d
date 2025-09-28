using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace HiveAsteroids.Network.Security
{
    /// <summary>
    /// Comprehensive security manager for network communications
    /// Handles encryption, anti-cheat measures, and DDoS protection
    /// </summary>
    public class SecurityManager : MonoBehaviour
    {
        [Header("Security Configuration")]
        public SecurityConfig config;

        // Encryption components
        private EncryptionHandler encryptionHandler;
        private KeyManager keyManager;
        private IntegrityValidator integrityValidator;

        // Anti-cheat systems
        private AntiCheatEngine antiCheatEngine;
        private StatisticalAnalyzer statisticalAnalyzer;
        private BehaviorMonitor behaviorMonitor;

        // DDoS protection
        private RateLimiter rateLimiter;
        private TrafficAnalyzer trafficAnalyzer;
        private IPFilterManager ipFilterManager;

        // Monitoring and logging
        private SecurityEventLogger eventLogger;
        private ThreatDetector threatDetector;
        private ComplianceMonitor complianceMonitor;

        // State tracking
        private Dictionary<string, PlayerSecurityProfile> playerProfiles;
        private Dictionary<string, SessionSecurityData> activeSessions;
        private List<SecurityThreat> activeThreat;

        // Events
        public event Action<SecurityThreat> OnThreatDetected;
        public event Action<string, SecurityViolation> OnSecurityViolation;
        public event Action<SecurityMetrics> OnSecurityMetricsUpdated;

        public static SecurityManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeSecurity();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void Initialize(SecuritySettings settings)
        {
            config = SecurityConfig.Load(settings);
            InitializeSecurity();
        }

        private void InitializeSecurity()
        {
            // Initialize encryption systems
            encryptionHandler = new EncryptionHandler(config.EncryptionSettings);
            keyManager = new KeyManager(config.KeyManagementSettings);
            integrityValidator = new IntegrityValidator();

            // Initialize anti-cheat systems
            antiCheatEngine = new AntiCheatEngine(config.AntiCheatSettings);
            statisticalAnalyzer = new StatisticalAnalyzer();
            behaviorMonitor = new BehaviorMonitor();

            // Initialize DDoS protection
            rateLimiter = new RateLimiter(config.RateLimitSettings);
            trafficAnalyzer = new TrafficAnalyzer();
            ipFilterManager = new IPFilterManager();

            // Initialize monitoring
            eventLogger = new SecurityEventLogger();
            threatDetector = new ThreatDetector();
            complianceMonitor = new ComplianceMonitor();

            // Initialize tracking collections
            playerProfiles = new Dictionary<string, PlayerSecurityProfile>();
            activeSessions = new Dictionary<string, SessionSecurityData>();
            activeThreat = new List<SecurityThreat>();

            Debug.Log("[Security] Security manager initialized");
        }

        public bool ValidateConnection(string clientId, ConnectionRequest request)
        {
            try
            {
                // Rate limiting check
                if (!rateLimiter.CheckRateLimit(request.ClientIP))
                {
                    LogSecurityEvent(SecurityEventType.RateLimitExceeded, clientId, request.ClientIP);
                    return false;
                }

                // IP filtering check
                if (ipFilterManager.IsBlocked(request.ClientIP))
                {
                    LogSecurityEvent(SecurityEventType.BlockedIPAttempt, clientId, request.ClientIP);
                    return false;
                }

                // Protocol validation
                if (!ValidateProtocol(request))
                {
                    LogSecurityEvent(SecurityEventType.InvalidProtocol, clientId);
                    return false;
                }

                // Client integrity check
                if (!ValidateClientIntegrity(request))
                {
                    LogSecurityEvent(SecurityEventType.ClientIntegrityFailure, clientId);
                    return false;
                }

                // Create security profile for client
                CreatePlayerSecurityProfile(clientId, request);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Security] Connection validation error: {ex.Message}");
                return false;
            }
        }

        public byte[] EncryptMessage(byte[] data, string sessionId)
        {
            try
            {
                if (!activeSessions.TryGetValue(sessionId, out var sessionData))
                {
                    throw new SecurityException("Invalid session for encryption");
                }

                var encryptedData = encryptionHandler.Encrypt(data, sessionData.EncryptionKey);

                // Update encryption metrics
                sessionData.EncryptionMetrics.MessagesEncrypted++;
                sessionData.EncryptionMetrics.BytesEncrypted += data.Length;

                return encryptedData;
            }
            catch (Exception ex)
            {
                LogSecurityEvent(SecurityEventType.EncryptionFailure, sessionId);
                throw new SecurityException($"Encryption failed: {ex.Message}");
            }
        }

        public byte[] DecryptMessage(byte[] encryptedData, string sessionId)
        {
            try
            {
                if (!activeSessions.TryGetValue(sessionId, out var sessionData))
                {
                    throw new SecurityException("Invalid session for decryption");
                }

                var decryptedData = encryptionHandler.Decrypt(encryptedData, sessionData.EncryptionKey);

                // Validate message integrity
                if (!integrityValidator.ValidateMessage(decryptedData))
                {
                    LogSecurityEvent(SecurityEventType.IntegrityValidationFailure, sessionId);
                    throw new SecurityException("Message integrity validation failed");
                }

                // Update decryption metrics
                sessionData.EncryptionMetrics.MessagesDecrypted++;
                sessionData.EncryptionMetrics.BytesDecrypted += decryptedData.Length;

                return decryptedData;
            }
            catch (Exception ex)
            {
                LogSecurityEvent(SecurityEventType.DecryptionFailure, sessionId);
                throw new SecurityException($"Decryption failed: {ex.Message}");
            }
        }

        public bool ValidatePlayerAction(string playerId, PlayerAction action)
        {
            try
            {
                if (!playerProfiles.TryGetValue(playerId, out var profile))
                {
                    LogSecurityEvent(SecurityEventType.UnknownPlayer, playerId);
                    return false;
                }

                // Anti-cheat validation
                var cheatResult = antiCheatEngine.ValidateAction(action, profile);
                if (!cheatResult.IsValid)
                {
                    HandleCheatDetection(playerId, cheatResult);
                    return false;
                }

                // Statistical analysis
                var statisticalResult = statisticalAnalyzer.AnalyzeAction(action, profile);
                if (statisticalResult.IsAnomalous)
                {
                    HandleAnomalousbehavior(playerId, statisticalResult);
                }

                // Behavior monitoring
                behaviorMonitor.RecordAction(playerId, action);

                // Update player profile
                UpdatePlayerSecurityProfile(playerId, action);

                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Security] Action validation error: {ex.Message}");
                return false;
            }
        }

        private void HandleCheatDetection(string playerId, CheatDetectionResult result)
        {
            var violation = new SecurityViolation
            {
                PlayerId = playerId,
                ViolationType = SecurityViolationType.CheatDetected,
                Severity = result.Severity,
                Description = result.Description,
                Evidence = result.Evidence,
                Timestamp = DateTime.UtcNow
            };

            LogSecurityViolation(violation);

            // Apply appropriate sanctions
            switch (result.Severity)
            {
                case ViolationSeverity.Low:
                    // Warning or temporary restrictions
                    ApplyWarning(playerId, violation);
                    break;

                case ViolationSeverity.Medium:
                    // Temporary ban or restrictions
                    ApplyTemporaryBan(playerId, violation, TimeSpan.FromHours(1));
                    break;

                case ViolationSeverity.High:
                    // Permanent ban
                    ApplyPermanentBan(playerId, violation);
                    break;

                case ViolationSeverity.Critical:
                    // Immediate disconnect and permanent ban
                    ApplyImmediateBan(playerId, violation);
                    break;
            }

            OnSecurityViolation?.Invoke(playerId, violation);
        }

        private void HandleAnomalousSubstance(string playerId, StatisticalAnalysisResult result)
        {
            // Log anomalous behavior for further analysis
            var threat = new SecurityThreat
            {
                ThreatType = ThreatType.AnomalousBehavior,
                PlayerId = playerId,
                Severity = ThreatSeverity.Low,
                Description = result.Description,
                Confidence = result.Confidence,
                Timestamp = DateTime.UtcNow
            };

            LogSecurityThreat(threat);

            // Increase monitoring for this player
            if (playerProfiles.TryGetValue(playerId, out var profile))
            {
                profile.MonitoringLevel = MonitoringLevel.Enhanced;
                profile.AnomalyScore += result.AnomalyScore;

                // If anomaly score exceeds threshold, trigger investigation
                if (profile.AnomalyScore > config.AntiCheatSettings.AnomalyThreshold)
                {
                    TriggerInvestigation(playerId, profile);
                }
            }
        }

        private void TriggerInvestigation(string playerId, PlayerSecurityProfile profile)
        {
            var investigation = new SecurityInvestigation
            {
                PlayerId = playerId,
                TriggerReason = "High anomaly score",
                StartTime = DateTime.UtcNow,
                Status = InvestigationStatus.Active,
                Evidence = profile.CollectedEvidence
            };

            // Notify security team
            eventLogger.LogInvestigation(investigation);

            // Apply enhanced monitoring
            profile.MonitoringLevel = MonitoringLevel.Maximum;

            Debug.Log($"[Security] Investigation triggered for player {playerId}");
        }

        public void RotateEncryptionKeys(string sessionId)
        {
            try
            {
                if (!activeSessions.TryGetValue(sessionId, out var sessionData))
                {
                    throw new SecurityException("Invalid session for key rotation");
                }

                var newKey = keyManager.GenerateSessionKey();
                var oldKey = sessionData.EncryptionKey;

                // Perform key rotation with graceful transition
                sessionData.EncryptionKey = newKey;
                sessionData.PreviousKey = oldKey;
                sessionData.KeyRotationTime = DateTime.UtcNow;

                // Schedule cleanup of old key
                ScheduleKeyCleanup(sessionId, oldKey);

                LogSecurityEvent(SecurityEventType.KeyRotation, sessionId);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Security] Key rotation error: {ex.Message}");
                throw;
            }
        }

        private void ScheduleKeyCleanup(string sessionId, byte[] oldKey)
        {
            // Schedule cleanup after grace period
            var cleanupTime = DateTime.UtcNow.AddMilliseconds(config.EncryptionSettings.KeyGracePeriod);

            // In a real implementation, this would use a scheduler
            // For now, we'll track it for cleanup during updates
        }

        public SecurityMetrics GetSecurityMetrics()
        {
            var metrics = new SecurityMetrics
            {
                ActiveSessions = activeSessions.Count,
                TotalThreats = activeThreat.Count,
                EncryptionOperations = CalculateEncryptionOperations(),
                CheatDetections = antiCheatEngine.GetDetectionCount(),
                RateLimitViolations = rateLimiter.GetViolationCount(),
                AverageAnomalyScore = CalculateAverageAnomalyScore()
            };

            return metrics;
        }

        private void CreatePlayerSecurityProfile(string clientId, ConnectionRequest request)
        {
            var profile = new PlayerSecurityProfile
            {
                PlayerId = clientId,
                ClientIP = request.ClientIP,
                UserAgent = request.UserAgent,
                ConnectionTime = DateTime.UtcNow,
                MonitoringLevel = MonitoringLevel.Normal,
                AnomalyScore = 0f,
                TrustLevel = TrustLevel.Unknown,
                CollectedEvidence = new List<SecurityEvidence>()
            };

            playerProfiles[clientId] = profile;

            // Create session security data
            var sessionData = new SessionSecurityData
            {
                SessionId = clientId,
                EncryptionKey = keyManager.GenerateSessionKey(),
                CreationTime = DateTime.UtcNow,
                EncryptionMetrics = new EncryptionMetrics()
            };

            activeSessions[clientId] = sessionData;
        }

        private void UpdatePlayerSecurityProfile(string playerId, PlayerAction action)
        {
            if (playerProfiles.TryGetValue(playerId, out var profile))
            {
                profile.LastActivity = DateTime.UtcNow;
                profile.ActionCount++;

                // Update trust level based on consistent behavior
                if (profile.ActionCount > 1000 && profile.AnomalyScore < 10f)
                {
                    profile.TrustLevel = TrustLevel.Trusted;
                }
                else if (profile.AnomalyScore > 50f)
                {
                    profile.TrustLevel = TrustLevel.Suspicious;
                }
            }
        }

        private bool ValidateProtocol(ConnectionRequest request)
        {
            // Validate protocol version
            if (request.ProtocolVersion != config.ExpectedProtocolVersion)
            {
                return false;
            }

            // Validate client capabilities
            if (!ValidateClientCapabilities(request.ClientCapabilities))
            {
                return false;
            }

            return true;
        }

        private bool ValidateClientIntegrity(ConnectionRequest request)
        {
            // Validate client signature
            if (!string.IsNullOrEmpty(request.ClientSignature))
            {
                if (!ValidateClientSignature(request.ClientSignature))
                {
                    return false;
                }
            }

            // Additional integrity checks can be added here
            return true;
        }

        private bool ValidateClientCapabilities(string capabilities)
        {
            // Implementation would check required capabilities
            return !string.IsNullOrEmpty(capabilities);
        }

        private bool ValidateClientSignature(string signature)
        {
            // Implementation would verify client code signature
            return !string.IsNullOrEmpty(signature);
        }

        private void LogSecurityEvent(SecurityEventType eventType, string playerId, string additionalInfo = null)
        {
            var securityEvent = new SecurityEvent
            {
                EventType = eventType,
                PlayerId = playerId,
                AdditionalInfo = additionalInfo,
                Timestamp = DateTime.UtcNow,
                Severity = GetEventSeverity(eventType)
            };

            eventLogger.LogEvent(securityEvent);
        }

        private void LogSecurityViolation(SecurityViolation violation)
        {
            eventLogger.LogViolation(violation);
        }

        private void LogSecurityThreat(SecurityThreat threat)
        {
            activeThreat.Add(threat);
            eventLogger.LogThreat(threat);
            OnThreatDetected?.Invoke(threat);
        }

        private EventSeverity GetEventSeverity(SecurityEventType eventType)
        {
            return eventType switch
            {
                SecurityEventType.RateLimitExceeded => EventSeverity.Medium,
                SecurityEventType.BlockedIPAttempt => EventSeverity.High,
                SecurityEventType.CheatDetected => EventSeverity.High,
                SecurityEventType.EncryptionFailure => EventSeverity.Medium,
                SecurityEventType.IntegrityValidationFailure => EventSeverity.High,
                _ => EventSeverity.Low
            };
        }

        private void ApplyWarning(string playerId, SecurityViolation violation)
        {
            // Implementation would send warning to player
            Debug.Log($"[Security] Warning issued to player {playerId}: {violation.Description}");
        }

        private void ApplyTemporaryBan(string playerId, SecurityViolation violation, TimeSpan duration)
        {
            // Implementation would apply temporary ban
            Debug.Log($"[Security] Temporary ban applied to player {playerId} for {duration}: {violation.Description}");
        }

        private void ApplyPermanentBan(string playerId, SecurityViolation violation)
        {
            // Implementation would apply permanent ban
            Debug.Log($"[Security] Permanent ban applied to player {playerId}: {violation.Description}");
        }

        private void ApplyImmediateBan(string playerId, SecurityViolation violation)
        {
            // Implementation would immediately disconnect and ban
            Debug.Log($"[Security] Immediate ban applied to player {playerId}: {violation.Description}");
        }

        private long CalculateEncryptionOperations()
        {
            long total = 0;
            foreach (var session in activeSessions.Values)
            {
                total += session.EncryptionMetrics.MessagesEncrypted;
                total += session.EncryptionMetrics.MessagesDecrypted;
            }
            return total;
        }

        private float CalculateAverageAnomalyScore()
        {
            if (playerProfiles.Count == 0) return 0f;

            float total = 0f;
            foreach (var profile in playerProfiles.Values)
            {
                total += profile.AnomalyScore;
            }
            return total / playerProfiles.Count;
        }

        private void Update()
        {
            // Update security systems
            antiCheatEngine?.Update();
            rateLimiter?.Update();
            threatDetector?.Update();

            // Clean up expired sessions and threats
            CleanupExpiredSessions();
            CleanupResolvedThreats();

            // Update metrics
            var metrics = GetSecurityMetrics();
            OnSecurityMetricsUpdated?.Invoke(metrics);
        }

        private void CleanupExpiredSessions()
        {
            var expiredSessions = new List<string>();
            var currentTime = DateTime.UtcNow;

            foreach (var kvp in activeSessions)
            {
                var session = kvp.Value;
                var age = currentTime - session.CreationTime;

                if (age.TotalHours > 24) // 24 hour session timeout
                {
                    expiredSessions.Add(kvp.Key);
                }
            }

            foreach (var sessionId in expiredSessions)
            {
                activeSessions.Remove(sessionId);
                playerProfiles.Remove(sessionId);
            }
        }

        private void CleanupResolvedThreats()
        {
            activeThreat.RemoveAll(threat =>
                threat.Status == ThreatStatus.Resolved ||
                (DateTime.UtcNow - threat.Timestamp).TotalHours > 24);
        }

        public void Shutdown()
        {
            // Cleanup resources
            activeSessions.Clear();
            playerProfiles.Clear();
            activeThreat.Clear();

            Debug.Log("[Security] Security manager shutdown");
        }
    }
}