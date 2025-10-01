using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HiveAsteroids.Network.Matchmaking
{
    /// <summary>
    /// Skill-based matchmaking service with AI bot backfill and regional optimization
    /// Implements advanced matchmaking algorithms for optimal player experience
    /// </summary>
    public class MatchmakingService : MonoBehaviour
    {
        [Header("Matchmaking Configuration")]
        public MatchmakingConfig config;

        [Header("Regional Settings")]
        public List<RegionalServer> availableRegions;

        // Core matchmaking components
        private SkillBasedMatchmaker skillMatcher;
        private RegionalMatchmaker regionalMatcher;
        private QueueManager queueManager;
        private LobbyManager lobbyManager;
        private BotBackfillManager botManager;

        // Player and match tracking
        private Dictionary<string, PlayerProfile> playerProfiles;
        private Dictionary<string, MatchmakingTicket> activeTickets;
        private Dictionary<string, GameLobby> activeLobbies;

        // Analytics and optimization
        private MatchmakingAnalytics analytics;
        private WaitTimeOptimizer waitTimeOptimizer;
        private SkillRatingCalculator skillCalculator;

        // Events
        public event Action<MatchFound> OnMatchFound;
        public event Action<MatchmakingUpdate> OnMatchmakingUpdate;
        public event Action<LobbyUpdate> OnLobbyUpdate;
        public event Action<MatchmakingError> OnMatchmakingError;

        public static MatchmakingService Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeMatchmaking();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeMatchmaking()
        {
            // Load configuration
            config = MatchmakingConfig.Load();

            // Initialize core components
            skillMatcher = new SkillBasedMatchmaker(config.SkillSettings);
            regionalMatcher = new RegionalMatchmaker(availableRegions);
            queueManager = new QueueManager(config.QueueSettings);
            lobbyManager = new LobbyManager(config.LobbySettings);
            botManager = new BotBackfillManager(config.BotSettings);

            // Initialize tracking systems
            playerProfiles = new Dictionary<string, PlayerProfile>();
            activeTickets = new Dictionary<string, MatchmakingTicket>();
            activeLobbies = new Dictionary<string, GameLobby>();

            // Initialize analytics
            analytics = new MatchmakingAnalytics();
            waitTimeOptimizer = new WaitTimeOptimizer();
            skillCalculator = new SkillRatingCalculator();

            Debug.Log("[Matchmaking] Matchmaking service initialized");
        }

        public async Task<MatchmakingTicket> StartMatchmaking(PlayerProfile player, MatchmakingPreferences preferences)
        {
            try
            {
                // Validate player profile
                if (!ValidatePlayerProfile(player))
                {
                    OnMatchmakingError?.Invoke(new MatchmakingError
                    {
                        Code = ErrorCode.InvalidProfile,
                        Message = "Invalid player profile"
                    });
                    return null;
                }

                // Calculate optimal region
                var optimalRegion = await regionalMatcher.FindOptimalRegion(player, preferences);

                // Create matchmaking ticket
                var ticket = new MatchmakingTicket
                {
                    TicketId = Guid.NewGuid().ToString(),
                    Player = player,
                    Preferences = preferences,
                    Region = optimalRegion,
                    StartTime = DateTime.UtcNow,
                    Status = TicketStatus.Searching
                };

                // Add to tracking
                activeTickets[ticket.TicketId] = ticket;
                playerProfiles[player.PlayerId] = player;

                // Add to appropriate queue
                queueManager.AddToQueue(ticket);

                // Start searching process
                _ = Task.Run(() => ProcessMatchmakingTicket(ticket));

                OnMatchmakingUpdate?.Invoke(new MatchmakingUpdate
                {
                    TicketId = ticket.TicketId,
                    Status = TicketStatus.Searching,
                    EstimatedWaitTime = waitTimeOptimizer.EstimateWaitTime(ticket)
                });

                Debug.Log($"[Matchmaking] Started matchmaking for player {player.PlayerId}");
                return ticket;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Matchmaking] Error starting matchmaking: {ex.Message}");
                OnMatchmakingError?.Invoke(new MatchmakingError
                {
                    Code = ErrorCode.SystemError,
                    Message = ex.Message
                });
                return null;
            }
        }

        private async Task ProcessMatchmakingTicket(MatchmakingTicket ticket)
        {
            var searchStartTime = DateTime.UtcNow;
            var skillRange = config.SkillSettings.InitialRange;

            while (ticket.Status == TicketStatus.Searching)
            {
                try
                {
                    // Check for timeout
                    var waitTime = DateTime.UtcNow - searchStartTime;
                    if (waitTime.TotalMilliseconds > config.QueueSettings.MaxWaitTime)
                    {
                        await HandleMatchmakingTimeout(ticket);
                        return;
                    }

                    // Expand skill range over time
                    if (waitTime.TotalMilliseconds > config.SkillSettings.ExpansionInterval)
                    {
                        skillRange = Math.Min(skillRange + config.SkillSettings.ExpansionRate,
                                            config.SkillSettings.MaxRange);
                    }

                    // Find potential matches
                    var potentialMatches = await FindPotentialMatches(ticket, skillRange);

                    if (potentialMatches.Count >= config.LobbySettings.MinPlayersToStart)
                    {
                        // Create match
                        await CreateMatch(potentialMatches);
                        return;
                    }

                    // Update estimated wait time
                    var estimatedTime = waitTimeOptimizer.EstimateWaitTime(ticket);
                    OnMatchmakingUpdate?.Invoke(new MatchmakingUpdate
                    {
                        TicketId = ticket.TicketId,
                        Status = TicketStatus.Searching,
                        EstimatedWaitTime = estimatedTime,
                        PlayersFound = potentialMatches.Count
                    });

                    // Wait before next search iteration
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[Matchmaking] Error processing ticket {ticket.TicketId}: {ex.Message}");
                    await HandleMatchmakingError(ticket, ex);
                    return;
                }
            }
        }

        private async Task<List<MatchmakingTicket>> FindPotentialMatches(MatchmakingTicket primaryTicket, float skillRange)
        {
            var matches = new List<MatchmakingTicket> { primaryTicket };

            // Get candidates from queue
            var candidates = queueManager.GetCandidatesInRegion(primaryTicket.Region.Name);

            foreach (var candidate in candidates)
            {
                if (candidate.TicketId == primaryTicket.TicketId)
                    continue;

                // Check skill compatibility
                if (!skillMatcher.AreSkillsCompatible(primaryTicket.Player, candidate.Player, skillRange))
                    continue;

                // Check preferences compatibility
                if (!ArePreferencesCompatible(primaryTicket.Preferences, candidate.Preferences))
                    continue;

                // Check ping compatibility
                if (!regionalMatcher.ArePingsCompatible(primaryTicket, candidate))
                    continue;

                matches.Add(candidate);

                if (matches.Count >= config.LobbySettings.MaxLobbySize)
                    break;
            }

            return matches;
        }

        private async Task CreateMatch(List<MatchmakingTicket> matchedTickets)
        {
            try
            {
                // Update ticket statuses
                foreach (var ticket in matchedTickets)
                {
                    ticket.Status = TicketStatus.MatchFound;
                }

                // Determine if bot backfill is needed
                var needsBotBackfill = matchedTickets.Count < config.LobbySettings.MaxLobbySize &&
                                     ShouldUseBotBackfill(matchedTickets);

                List<BotProfile> bots = null;
                if (needsBotBackfill)
                {
                    var botsNeeded = config.LobbySettings.MaxLobbySize - matchedTickets.Count;
                    bots = await botManager.CreateBots(matchedTickets, botsNeeded);
                }

                // Select optimal server
                var selectedServer = await SelectOptimalServer(matchedTickets);

                // Create lobby
                var lobby = await lobbyManager.CreateLobby(matchedTickets, bots, selectedServer);
                activeLobbies[lobby.LobbyId] = lobby;

                // Notify players
                var matchFound = new MatchFound
                {
                    LobbyId = lobby.LobbyId,
                    Server = selectedServer,
                    Players = matchedTickets.ConvertAll(t => t.Player),
                    Bots = bots,
                    EstimatedPing = CalculateAveragePing(matchedTickets, selectedServer)
                };

                OnMatchFound?.Invoke(matchFound);

                // Update analytics
                analytics.RecordMatchCreated(matchedTickets, DateTime.UtcNow);

                // Clean up tickets
                foreach (var ticket in matchedTickets)
                {
                    activeTickets.Remove(ticket.TicketId);
                    queueManager.RemoveFromQueue(ticket);
                }

                Debug.Log($"[Matchmaking] Created match with {matchedTickets.Count} players and {bots?.Count ?? 0} bots");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Matchmaking] Error creating match: {ex.Message}");

                // Requeue players
                foreach (var ticket in matchedTickets)
                {
                    ticket.Status = TicketStatus.Searching;
                    queueManager.AddToQueue(ticket);
                }
            }
        }

        private bool ShouldUseBotBackfill(List<MatchmakingTicket> tickets)
        {
            // Calculate average skill level
            var averageSkill = tickets.Average(t => t.Player.SkillRating);
            var skillVariance = CalculateSkillVariance(tickets);

            // Use bots if player count is below threshold and skill variance is acceptable
            var playerRatio = (float)tickets.Count / config.LobbySettings.MaxLobbySize;

            return playerRatio < config.BotSettings.BackfillThreshold &&
                   skillVariance < config.BotSettings.MaxSkillVariance;
        }

        private float CalculateSkillVariance(List<MatchmakingTicket> tickets)
        {
            if (tickets.Count < 2) return 0f;

            var mean = tickets.Average(t => t.Player.SkillRating);
            var variance = tickets.Average(t => Math.Pow(t.Player.SkillRating - mean, 2));

            return (float)Math.Sqrt(variance);
        }

        private async Task<ServerInfo> SelectOptimalServer(List<MatchmakingTicket> tickets)
        {
            var region = tickets[0].Region; // All tickets should be in same region
            var servers = await regionalMatcher.GetAvailableServers(region.Name);

            // Score servers based on capacity, ping, and load
            var bestServer = servers
                .Where(s => s.CurrentPlayers + tickets.Count <= s.MaxPlayers)
                .OrderBy(s => CalculateServerScore(s, tickets))
                .FirstOrDefault();

            if (bestServer == null)
            {
                throw new Exception($"No available servers in region {region.Name}");
            }

            return bestServer;
        }

        private float CalculateServerScore(ServerInfo server, List<MatchmakingTicket> tickets)
        {
            // Lower score is better
            var loadScore = (float)server.CurrentPlayers / server.MaxPlayers;
            var averagePing = CalculateAveragePing(tickets, server);
            var pingScore = averagePing / 200f; // Normalize to 200ms max

            return loadScore * 0.6f + pingScore * 0.4f;
        }

        private float CalculateAveragePing(List<MatchmakingTicket> tickets, ServerInfo server)
        {
            return tickets.Average(t =>
                regionalMatcher.EstimatePing(t.Player.Location, server.Location));
        }

        private bool ArePreferencesCompatible(MatchmakingPreferences prefs1, MatchmakingPreferences prefs2)
        {
            // Check game mode compatibility
            if (prefs1.GameMode != prefs2.GameMode)
                return false;

            // Check maximum ping tolerance
            var maxPingDiff = Math.Abs(prefs1.MaxPing - prefs2.MaxPing);
            if (maxPingDiff > 50) // 50ms tolerance
                return false;

            return true;
        }

        private bool ValidatePlayerProfile(PlayerProfile player)
        {
            return !string.IsNullOrEmpty(player.PlayerId) &&
                   player.SkillRating >= 0 &&
                   player.Location != null;
        }

        private async Task HandleMatchmakingTimeout(MatchmakingTicket ticket)
        {
            ticket.Status = TicketStatus.Timeout;
            activeTickets.Remove(ticket.TicketId);
            queueManager.RemoveFromQueue(ticket);

            OnMatchmakingError?.Invoke(new MatchmakingError
            {
                Code = ErrorCode.Timeout,
                Message = "Matchmaking timed out",
                TicketId = ticket.TicketId
            });

            Debug.Log($"[Matchmaking] Ticket {ticket.TicketId} timed out");
        }

        private async Task HandleMatchmakingError(MatchmakingTicket ticket, Exception ex)
        {
            ticket.Status = TicketStatus.Error;
            activeTickets.Remove(ticket.TicketId);
            queueManager.RemoveFromQueue(ticket);

            OnMatchmakingError?.Invoke(new MatchmakingError
            {
                Code = ErrorCode.SystemError,
                Message = ex.Message,
                TicketId = ticket.TicketId
            });
        }

        public void CancelMatchmaking(string ticketId)
        {
            if (activeTickets.TryGetValue(ticketId, out var ticket))
            {
                ticket.Status = TicketStatus.Cancelled;
                activeTickets.Remove(ticketId);
                queueManager.RemoveFromQueue(ticket);

                OnMatchmakingUpdate?.Invoke(new MatchmakingUpdate
                {
                    TicketId = ticketId,
                    Status = TicketStatus.Cancelled
                });

                Debug.Log($"[Matchmaking] Cancelled ticket {ticketId}");
            }
        }

        public MatchmakingStatistics GetStatistics()
        {
            return analytics.GenerateStatistics();
        }

        private void Update()
        {
            // Update analytics
            analytics.Update();

            // Update wait time optimizer
            waitTimeOptimizer.Update();

            // Clean up expired lobbies
            CleanupExpiredLobbies();
        }

        private void CleanupExpiredLobbies()
        {
            var expiredLobbies = new List<string>();
            var currentTime = DateTime.UtcNow;

            foreach (var kvp in activeLobbies)
            {
                var lobby = kvp.Value;
                var age = currentTime - lobby.CreatedTime;

                if (age.TotalMinutes > 30) // 30 minute timeout
                {
                    expiredLobbies.Add(kvp.Key);
                }
            }

            foreach (var lobbyId in expiredLobbies)
            {
                activeLobbies.Remove(lobbyId);
                Debug.Log($"[Matchmaking] Cleaned up expired lobby {lobbyId}");
            }
        }
    }
}