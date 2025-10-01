using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Network.Algorithms
{
    /// <summary>
    /// Bandwidth optimization and Quality of Service management system
    /// Implements adaptive algorithms for optimal network resource allocation
    /// </summary>
    public class BandwidthQoSManager : MonoBehaviour
    {
        #region Constants
        private const float MIN_UPDATE_RATE = 10f; // Hz
        private const float MAX_UPDATE_RATE = 60f; // Hz
        private const float BANDWIDTH_SAFETY_MARGIN = 0.8f;
        private const float CONGESTION_THRESHOLD = 0.7f;
        private const float QUALITY_ADAPTATION_STEP = 0.1f;
        private const int MAX_CLIENTS = 100;

        private static readonly float[] BANDWIDTH_WEIGHTS = { 0.4f, 0.3f, 0.2f, 0.1f }; // Per tier
        private static readonly float[] LATENCY_PRIORITIES = { 1f, 0.8f, 0.6f, 0.4f }; // Per tier
        private static readonly int[] PACKET_PRIORITIES = { 255, 192, 128, 64 }; // DSCP values
        #endregion

        #region Data Structures
        public enum QoSTier
        {
            Premium = 0,    // Guaranteed high quality
            Standard = 1,   // Best effort high quality
            Basic = 2,      // Acceptable quality
            Limited = 3     // Minimal quality
        }

        [Serializable]
        public class QoSAllocation
        {
            public QoSTier tier;
            public float allocatedBandwidth;
            public float maxLatency;
            public int packetPriority;
            public bool guaranteedDelivery;
            public bool adaptiveQuality;
        }

        [Serializable]
        public class ClientConnection
        {
            public string clientId;
            public QoSTier subscriptionTier;
            public float currentBandwidth;
            public float averageLatency;
            public float packetLoss;
            public float connectionStability;
            public MobileNetworkAdapter.DeviceClass deviceType;
            public bool isActive = true;
        }

        [Serializable]
        public class ServerCapacity
        {
            public float totalBandwidth;
            public float cpuCapacity;
            public float memoryCapacity;
            public int maxConnections;
            public float currentLoad;
        }

        [Serializable]
        public class NetworkConditions
        {
            public float totalBandwidth;
            public float congestionLevel;
            public float averageLatency;
            public float packetLossRate;
            public float jitter;
        }

        [Serializable]
        public class SendSchedule
        {
            public Dictionary<string, ClientSendSchedule> clientSchedules = new Dictionary<string, ClientSendSchedule>();
            public float globalUpdateRate;
            public int compressionLevel;
        }

        [Serializable]
        public class ClientSendSchedule
        {
            public float updateRate;
            public float[] priorityWeights = new float[4];
            public int compressionLevel;
            public uint enabledFeatures;
        }

        [Serializable]
        public class BandwidthProfile
        {
            public float allocatedBandwidth;
            public float usedBandwidth;
            public float efficiency;
            public QoSTier effectiveTier;
            public List<string> activeOptimizations = new List<string>();
        }

        [Serializable]
        public class TrafficShaper
        {
            public Dictionary<QoSTier, Queue<NetworkPacket>> tierQueues = new Dictionary<QoSTier, Queue<NetworkPacket>>();
            public Dictionary<QoSTier, float> tierWeights = new Dictionary<QoSTier, float>();
            public float totalWeight;
            public long lastProcessTime;
        }

        [Serializable]
        public class NetworkPacket
        {
            public string packetId;
            public QoSTier priority;
            public byte[] data;
            public long timestamp;
            public string sourceClientId;
            public int size;
            public bool requiresAck;
        }
        #endregion

        #region Private Fields
        private readonly Dictionary<string, ClientConnection> activeClients = new Dictionary<string, ClientConnection>();
        private readonly Dictionary<string, QoSAllocation> qosAllocations = new Dictionary<string, QoSAllocation>();
        private readonly Dictionary<string, BandwidthProfile> bandwidthProfiles = new Dictionary<string, BandwidthProfile>();

        private ServerCapacity serverCapacity = new ServerCapacity();
        private NetworkConditions networkConditions = new NetworkConditions();
        private TrafficShaper trafficShaper = new TrafficShaper();

        private float lastOptimizationUpdate;
        private float lastQoSUpdate;
        private NetworkCoordinationHooks coordinationHooks;
        #endregion

        #region Public Methods
        /// <summary>
        /// Allocates bandwidth and QoS settings for all connected clients
        /// </summary>
        public Dictionary<string, QoSAllocation> AllocateQoSResources()
        {
            var allocations = new Dictionary<string, QoSAllocation>();

            // Calculate total resource demands
            var totalBandwidthDemand = 0f;
            var tierCounts = new int[4];

            foreach (var client in activeClients.Values)
            {
                if (!client.isActive) continue;

                tierCounts[(int)client.subscriptionTier]++;
                totalBandwidthDemand += EstimateBandwidthNeed(client);
            }

            // Calculate available bandwidth per tier
            var availableBandwidth = serverCapacity.totalBandwidth * BANDWIDTH_SAFETY_MARGIN;
            var tierBandwidthAllocations = AllocateBandwidthByTier(availableBandwidth, tierCounts);

            // Allocate QoS to each client
            foreach (var client in activeClients.Values)
            {
                if (!client.isActive) continue;

                var allocation = new QoSAllocation
                {
                    tier = client.subscriptionTier,
                    packetPriority = PACKET_PRIORITIES[(int)client.subscriptionTier],
                    guaranteedDelivery = client.subscriptionTier <= QoSTier.Standard,
                    adaptiveQuality = client.subscriptionTier >= QoSTier.Standard
                };

                // Calculate bandwidth allocation
                var tierBandwidth = tierBandwidthAllocations[(int)client.subscriptionTier];
                var clientsInTier = tierCounts[(int)client.subscriptionTier];

                if (clientsInTier > 0)
                {
                    var baseBandwidth = tierBandwidth / clientsInTier;
                    var performanceMultiplier = CalculatePerformanceMultiplier(client);
                    allocation.allocatedBandwidth = baseBandwidth * performanceMultiplier;
                }
                else
                {
                    allocation.allocatedBandwidth = 0;
                }

                // Set latency targets
                allocation.maxLatency = CalculateLatencyTarget(client.subscriptionTier, client);

                // Apply adaptive quality settings
                if (allocation.adaptiveQuality)
                {
                    ApplyAdaptiveQualitySettings(allocation, client);
                }

                allocations[client.clientId] = allocation;
                qosAllocations[client.clientId] = allocation;
            }

            // Balance allocations if over-subscribed
            var totalAllocatedBandwidth = allocations.Values.Sum(a => a.allocatedBandwidth);
            if (totalAllocatedBandwidth > availableBandwidth)
            {
                BalanceQoSAllocations(allocations, availableBandwidth);
            }

            // Update bandwidth profiles
            UpdateBandwidthProfiles(allocations);

            return allocations;
        }

        /// <summary>
        /// Optimizes bandwidth usage based on current network conditions
        /// </summary>
        public SendSchedule OptimizeBandwidthUsage()
        {
            var schedule = new SendSchedule();

            // Calculate available bandwidth per client
            var totalBandwidth = networkConditions.totalBandwidth * BANDWIDTH_SAFETY_MARGIN;
            var averageBandwidthPerClient = totalBandwidth / activeClients.Count;

            foreach (var client in activeClients.Values)
            {
                if (!client.isActive) continue;

                var clientSchedule = new ClientSendSchedule();

                // Determine optimal update rate based on client capabilities
                var clientBandwidth = Mathf.Min(client.currentBandwidth, averageBandwidthPerClient);
                var baseUpdateRate = CalculateBaseUpdateRate(clientBandwidth, client.averageLatency);

                // Adjust for network congestion
                var congestionFactor = networkConditions.congestionLevel;
                float adjustedUpdateRate;
                if (congestionFactor > CONGESTION_THRESHOLD)
                {
                    adjustedUpdateRate = baseUpdateRate * (1.0f - congestionFactor + CONGESTION_THRESHOLD);
                }
                else
                {
                    adjustedUpdateRate = baseUpdateRate;
                }

                // Clamp to acceptable range
                clientSchedule.updateRate = Mathf.Clamp(adjustedUpdateRate, MIN_UPDATE_RATE, MAX_UPDATE_RATE);

                // Adjust compression level based on bandwidth
                if (clientBandwidth < 100000) // < 100KB/s
                    clientSchedule.compressionLevel = 9; // Maximum compression
                else if (clientBandwidth < 500000) // < 500KB/s
                    clientSchedule.compressionLevel = 6; // High compression
                else
                    clientSchedule.compressionLevel = 3; // Light compression

                // Configure feature flags based on available bandwidth
                clientSchedule.enabledFeatures = ConfigureFeatures(clientBandwidth, client.deviceType);

                schedule.clientSchedules[client.clientId] = clientSchedule;
            }

            // Set global parameters
            schedule.globalUpdateRate = CalculateGlobalUpdateRate();
            schedule.compressionLevel = CalculateGlobalCompressionLevel();

            return schedule;
        }

        /// <summary>
        /// Shapes network traffic based on QoS priorities
        /// </summary>
        public void ShapeTraffic(List<NetworkPacket> incomingPackets)
        {
            // Initialize tier queues if needed
            foreach (QoSTier tier in Enum.GetValues(typeof(QoSTier)))
            {
                if (!trafficShaper.tierQueues.ContainsKey(tier))
                {
                    trafficShaper.tierQueues[tier] = new Queue<NetworkPacket>();
                    trafficShaper.tierWeights[tier] = BANDWIDTH_WEIGHTS[(int)tier];
                }
            }

            // Sort incoming packets into tier queues
            foreach (var packet in incomingPackets)
            {
                trafficShaper.tierQueues[packet.priority].Enqueue(packet);
            }

            // Process queues based on weighted fair queuing
            ProcessTrafficQueues();
        }

        /// <summary>
        /// Adds a new client connection to the QoS management system
        /// </summary>
        public void AddClient(string clientId, QoSTier tier, MobileNetworkAdapter.DeviceClass deviceType)
        {
            var client = new ClientConnection
            {
                clientId = clientId,
                subscriptionTier = tier,
                deviceType = deviceType,
                currentBandwidth = EstimateInitialBandwidth(tier),
                averageLatency = 50f, // Default latency
                packetLoss = 0.01f, // Default packet loss
                connectionStability = 0.8f, // Default stability
                isActive = true
            };

            activeClients[clientId] = client;

            // Immediately allocate QoS for the new client
            var allocation = CreateInitialQoSAllocation(client);
            qosAllocations[clientId] = allocation;

            // Create bandwidth profile
            CreateBandwidthProfile(clientId, allocation);

            // Notify coordination system
            coordinationHooks?.StoreInMemory($\"client-added-{clientId}\", new Dictionary<string, object>
            {
                [\"client_id\"] = clientId,
                [\"tier\"] = tier.ToString(),
                [\"device_type\"] = deviceType.ToString(),
                [\"timestamp\"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
        }

        /// <summary>
        /// Removes a client from the QoS management system
        /// </summary>
        public void RemoveClient(string clientId)
        {
            if (activeClients.ContainsKey(clientId))
            {
                activeClients[clientId].isActive = false;

                // Clean up after a delay to allow for final data transmission
                StartCoroutine(CleanupClientAfterDelay(clientId, 5f));
            }
        }

        /// <summary>
        /// Updates client network statistics for dynamic QoS adjustment
        /// </summary>
        public void UpdateClientMetrics(string clientId, float latency, float packetLoss,
            float bandwidth, float stability)
        {
            if (activeClients.TryGetValue(clientId, out var client))
            {
                // Apply exponential moving average for smoothing
                const float alpha = 0.3f; // Smoothing factor

                client.averageLatency = (1 - alpha) * client.averageLatency + alpha * latency;
                client.packetLoss = (1 - alpha) * client.packetLoss + alpha * packetLoss;
                client.currentBandwidth = (1 - alpha) * client.currentBandwidth + alpha * bandwidth;
                client.connectionStability = (1 - alpha) * client.connectionStability + alpha * stability;

                // Update bandwidth profile efficiency
                UpdateBandwidthEfficiency(clientId);

                // Trigger QoS reallocation if significant change detected
                if (ShouldReallocateQoS(clientId))
                {
                    AllocateQoSResources();
                }
            }
        }

        /// <summary>
        /// Gets current QoS allocation for a specific client
        /// </summary>
        public QoSAllocation GetClientQoS(string clientId)
        {
            return qosAllocations.TryGetValue(clientId, out var allocation) ? allocation : null;
        }

        /// <summary>
        /// Gets bandwidth profile for performance analysis
        /// </summary>
        public BandwidthProfile GetBandwidthProfile(string clientId)
        {
            return bandwidthProfiles.TryGetValue(clientId, out var profile) ? profile : null;
        }
        #endregion

        #region Private Methods
        private float[] AllocateBandwidthByTier(float availableBandwidth, int[] tierCounts)
        {
            var allocations = new float[4];
            var totalWeight = 0f;

            // Calculate total weight based on active clients per tier
            for (int i = 0; i < 4; i++)
            {
                if (tierCounts[i] > 0)
                {
                    totalWeight += BANDWIDTH_WEIGHTS[i] * tierCounts[i];
                }
            }

            // Allocate bandwidth proportionally
            for (int i = 0; i < 4; i++)
            {
                if (tierCounts[i] > 0 && totalWeight > 0)
                {
                    allocations[i] = availableBandwidth * (BANDWIDTH_WEIGHTS[i] * tierCounts[i]) / totalWeight;
                }
            }

            return allocations;
        }

        private float CalculatePerformanceMultiplier(ClientConnection client)
        {
            var multiplier = 1.0f;

            // Reward stable connections
            if (client.connectionStability > 0.9f)
                multiplier *= 1.1f;
            else if (client.connectionStability < 0.7f)
                multiplier *= 0.9f;

            // Penalize high packet loss
            if (client.packetLoss > 0.05f) // > 5%
            {
                var lossMultiplier = 1.0f - (client.packetLoss * 2.0f);
                multiplier *= Mathf.Max(lossMultiplier, 0.5f);
            }

            // Adjust for latency
            if (client.averageLatency > 200f) // > 200ms
            {
                var latencyMultiplier = 1.0f - ((client.averageLatency - 200f) / 1000f);
                multiplier *= Mathf.Max(latencyMultiplier, 0.7f);
            }

            return Mathf.Clamp(multiplier, 0.5f, 1.5f);
        }

        private float CalculateLatencyTarget(QoSTier tier, ClientConnection client)
        {
            var basePriority = LATENCY_PRIORITIES[(int)tier];
            var baseLatency = 100f; // Base latency target in ms

            // Scale based on priority (higher tier = lower latency target)
            var targetLatency = baseLatency * (2.0f - basePriority);

            // Adjust for client's current network conditions
            var adjustment = Mathf.Max(client.averageLatency * 0.5f, targetLatency * 0.5f);

            return targetLatency + adjustment;
        }

        private void ApplyAdaptiveQualitySettings(QoSAllocation allocation, ClientConnection client)
        {
            // Adaptive quality adjusts based on current network conditions
            var qualityFactor = CalculateQualityFactor(client);

            // Adjust bandwidth allocation based on quality
            allocation.allocatedBandwidth *= qualityFactor;

            // Adjust latency target
            allocation.maxLatency /= qualityFactor;
        }

        private float CalculateQualityFactor(ClientConnection client)
        {
            var stabilityFactor = client.connectionStability;
            var latencyFactor = Mathf.Clamp01(1.0f - (client.averageLatency / 500f)); // Normalize to 500ms
            var lossFactor = Mathf.Clamp01(1.0f - (client.packetLoss * 20f)); // 5% loss = 0 factor

            return (stabilityFactor + latencyFactor + lossFactor) / 3f;
        }

        private void BalanceQoSAllocations(Dictionary<string, QoSAllocation> allocations, float availableBandwidth)
        {
            var totalAllocated = allocations.Values.Sum(a => a.allocatedBandwidth);
            var scaleFactor = availableBandwidth / totalAllocated;

            // Scale down all allocations proportionally
            foreach (var allocation in allocations.Values)
            {
                allocation.allocatedBandwidth *= scaleFactor;
            }
        }

        private float EstimateBandwidthNeed(ClientConnection client)
        {
            // Base bandwidth estimate based on tier
            var baseBandwidth = GetBaseBandwidthForTier(client.subscriptionTier);

            // Adjust for device type
            var deviceMultiplier = GetDeviceMultiplier(client.deviceType);

            return baseBandwidth * deviceMultiplier;
        }

        private float GetBaseBandwidthForTier(QoSTier tier)
        {
            switch (tier)
            {
                case QoSTier.Premium: return 2000000f; // 2 Mbps
                case QoSTier.Standard: return 1000000f; // 1 Mbps
                case QoSTier.Basic: return 500000f; // 500 Kbps
                case QoSTier.Limited: return 200000f; // 200 Kbps
                default: return 500000f;
            }
        }

        private float GetDeviceMultiplier(MobileNetworkAdapter.DeviceClass deviceType)
        {
            switch (deviceType)
            {
                case MobileNetworkAdapter.DeviceClass.HighEnd: return 1.2f;
                case MobileNetworkAdapter.DeviceClass.MidRange: return 1.0f;
                case MobileNetworkAdapter.DeviceClass.LowEnd: return 0.7f;
                default: return 1.0f;
            }
        }

        private float CalculateBaseUpdateRate(float bandwidth, float latency)
        {
            // Higher bandwidth allows higher update rates
            var bandwidthFactor = Mathf.Min(bandwidth / 1000000f, 1.0f); // Normalize to 1MB/s

            // Lower latency allows higher update rates
            var latencyFactor = 1.0f - Mathf.Min(latency / 1000f, 0.8f); // Normalize to 1 second

            // Combine factors with weighted average
            var combinedFactor = (bandwidthFactor * 0.7f) + (latencyFactor * 0.3f);

            // Scale to update rate range
            return MIN_UPDATE_RATE + (combinedFactor * (MAX_UPDATE_RATE - MIN_UPDATE_RATE));
        }

        private uint ConfigureFeatures(float bandwidth, MobileNetworkAdapter.DeviceClass deviceType)
        {
            uint features = 0;

            // Always enable basic features
            const uint FEATURE_POSITION_UPDATES = 1 << 0;
            const uint FEATURE_HEALTH_UPDATES = 1 << 1;
            features |= FEATURE_POSITION_UPDATES | FEATURE_HEALTH_UPDATES;

            // Medium bandwidth features
            if (bandwidth > 200000) // > 200KB/s
            {
                const uint FEATURE_SMOOTH_INTERPOLATION = 1 << 2;
                const uint FEATURE_PARTICLE_EFFECTS = 1 << 3;
                features |= FEATURE_SMOOTH_INTERPOLATION | FEATURE_PARTICLE_EFFECTS;
            }

            // High bandwidth features
            if (bandwidth > 500000) // > 500KB/s
            {
                const uint FEATURE_HIGH_QUALITY_AUDIO = 1 << 4;
                const uint FEATURE_DETAILED_ANIMATIONS = 1 << 5;
                features |= FEATURE_HIGH_QUALITY_AUDIO | FEATURE_DETAILED_ANIMATIONS;
            }

            // Premium bandwidth features
            if (bandwidth > 1000000) // > 1MB/s
            {
                const uint FEATURE_HD_TEXTURES = 1 << 6;
                const uint FEATURE_ADVANCED_LIGHTING = 1 << 7;
                features |= FEATURE_HD_TEXTURES | FEATURE_ADVANCED_LIGHTING;
            }

            // Device-specific adjustments
            if (deviceType == MobileNetworkAdapter.DeviceClass.LowEnd)
            {
                // Disable battery-intensive features on low-end devices
                const uint FEATURE_ADVANCED_LIGHTING = 1 << 7;
                const uint FEATURE_COMPLEX_PARTICLES = 1 << 8;
                features &= ~(FEATURE_ADVANCED_LIGHTING | FEATURE_COMPLEX_PARTICLES);
            }

            return features;
        }

        private float CalculateGlobalUpdateRate()
        {
            var totalWeight = 0f;
            var weightedSum = 0f;

            foreach (var schedule in qosAllocations.Values)
            {
                var weight = BANDWIDTH_WEIGHTS[(int)schedule.tier];
                totalWeight += weight;
                weightedSum += schedule.maxLatency * weight; // Use max latency as a proxy for update rate
            }

            if (totalWeight > 0)
            {
                var averageLatency = weightedSum / totalWeight;
                return Mathf.Clamp(60f - (averageLatency / 10f), MIN_UPDATE_RATE, MAX_UPDATE_RATE);
            }

            return 30f; // Default global update rate
        }

        private int CalculateGlobalCompressionLevel()
        {
            var averageBandwidth = activeClients.Values.Average(c => c.currentBandwidth);

            if (averageBandwidth < 500000) return 9; // High compression for low bandwidth
            if (averageBandwidth < 2000000) return 6; // Medium compression
            return 3; // Light compression for high bandwidth
        }

        private void ProcessTrafficQueues()
        {
            var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var timeSinceLastProcess = currentTime - trafficShaper.lastProcessTime;

            if (timeSinceLastProcess < 16) return; // Limit to ~60 FPS processing

            // Calculate bandwidth allocation for this time slice
            var timeSliceBandwidth = serverCapacity.totalBandwidth * (timeSinceLastProcess / 1000f);

            var processedBandwidth = 0f;
            var totalWeight = trafficShaper.tierWeights.Values.Sum();

            // Process each tier queue based on weighted allocation
            foreach (var tier in Enum.GetValues(typeof(QoSTier)).Cast<QoSTier>())
            {
                var queue = trafficShaper.tierQueues[tier];
                var tierWeight = trafficShaper.tierWeights[tier];
                var tierBandwidth = timeSliceBandwidth * (tierWeight / totalWeight);

                var processedTierBandwidth = 0f;
                while (queue.Count > 0 && processedTierBandwidth < tierBandwidth)
                {
                    var packet = queue.Peek();
                    if (processedTierBandwidth + packet.size <= tierBandwidth)
                    {
                        queue.Dequeue();
                        processedTierBandwidth += packet.size;
                        ProcessPacket(packet);
                    }
                    else
                    {
                        break; // Cannot fit more packets in this time slice
                    }
                }

                processedBandwidth += processedTierBandwidth;
            }

            trafficShaper.lastProcessTime = currentTime;

            // Update bandwidth utilization metrics
            var utilizationRatio = processedBandwidth / timeSliceBandwidth;
            coordinationHooks?.PerformanceEventHook(\"traffic-shaper\", utilizationRatio,
                new Dictionary<string, float>
                {
                    [\"processed_bandwidth\"] = processedBandwidth,
                    [\"available_bandwidth\"] = timeSliceBandwidth,
                    [\"queue_sizes\"] = trafficShaper.tierQueues.Values.Sum(q => q.Count)
                });
        }

        private void ProcessPacket(NetworkPacket packet)
        {
            // Simulate packet processing (in real implementation, this would send the packet)
            Debug.Log($\"[QoS] Processing packet {packet.packetId} (Priority: {packet.priority}, Size: {packet.size})");
        }

        private QoSAllocation CreateInitialQoSAllocation(ClientConnection client)
        {
            return new QoSAllocation
            {
                tier = client.subscriptionTier,
                allocatedBandwidth = EstimateBandwidthNeed(client),
                maxLatency = CalculateLatencyTarget(client.subscriptionTier, client),
                packetPriority = PACKET_PRIORITIES[(int)client.subscriptionTier],
                guaranteedDelivery = client.subscriptionTier <= QoSTier.Standard,
                adaptiveQuality = client.subscriptionTier >= QoSTier.Standard
            };
        }

        private void CreateBandwidthProfile(string clientId, QoSAllocation allocation)
        {
            bandwidthProfiles[clientId] = new BandwidthProfile
            {
                allocatedBandwidth = allocation.allocatedBandwidth,
                usedBandwidth = 0f,
                efficiency = 1.0f,
                effectiveTier = allocation.tier,
                activeOptimizations = new List<string>()
            };
        }

        private void UpdateBandwidthProfiles(Dictionary<string, QoSAllocation> allocations)
        {
            foreach (var kvp in allocations)
            {
                var clientId = kvp.Key;
                var allocation = kvp.Value;

                if (bandwidthProfiles.TryGetValue(clientId, out var profile))
                {
                    profile.allocatedBandwidth = allocation.allocatedBandwidth;
                    profile.effectiveTier = allocation.tier;

                    // Calculate efficiency (used vs allocated)
                    if (profile.allocatedBandwidth > 0)
                    {
                        profile.efficiency = profile.usedBandwidth / profile.allocatedBandwidth;
                    }
                }
            }
        }

        private void UpdateBandwidthEfficiency(string clientId)
        {
            if (bandwidthProfiles.TryGetValue(clientId, out var profile) &&
                activeClients.TryGetValue(clientId, out var client))
            {
                // Update used bandwidth based on current throughput
                profile.usedBandwidth = client.currentBandwidth * 0.8f; // Estimate 80% utilization

                // Recalculate efficiency
                if (profile.allocatedBandwidth > 0)
                {
                    profile.efficiency = profile.usedBandwidth / profile.allocatedBandwidth;
                }
            }
        }

        private bool ShouldReallocateQoS(string clientId)
        {
            if (!activeClients.TryGetValue(clientId, out var client) ||
                !bandwidthProfiles.TryGetValue(clientId, out var profile))
                return false;

            // Reallocate if efficiency is very low or very high
            return profile.efficiency < 0.3f || profile.efficiency > 1.2f;
        }

        private float EstimateInitialBandwidth(QoSTier tier)
        {
            return GetBaseBandwidthForTier(tier) * 0.8f; // Conservative initial estimate
        }

        private System.Collections.IEnumerator CleanupClientAfterDelay(string clientId, float delay)
        {
            yield return new WaitForSeconds(delay);

            activeClients.Remove(clientId);
            qosAllocations.Remove(clientId);
            bandwidthProfiles.Remove(clientId);

            coordinationHooks?.StoreInMemory($\"client-removed-{clientId}\", new Dictionary<string, object>
            {
                [\"client_id\"] = clientId,
                [\"timestamp\"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
        }
        #endregion

        #region Unity Lifecycle
        private void Start()
        {
            // Initialize server capacity
            serverCapacity = new ServerCapacity
            {
                totalBandwidth = 100000000f, // 100 Mbps
                cpuCapacity = 1.0f,
                memoryCapacity = 16000f, // 16 GB
                maxConnections = MAX_CLIENTS,
                currentLoad = 0.1f
            };

            // Initialize network conditions
            networkConditions = new NetworkConditions
            {
                totalBandwidth = serverCapacity.totalBandwidth,
                congestionLevel = 0.2f,
                averageLatency = 50f,
                packetLossRate = 0.01f,
                jitter = 10f
            };

            // Get coordination hooks reference
            coordinationHooks = GetComponent<NetworkCoordinationHooks>();

            // Start periodic optimization
            InvokeRepeating(nameof(PeriodicOptimization), 1f, 5f);
            InvokeRepeating(nameof(UpdateNetworkConditions), 0f, 1f);
        }

        private void PeriodicOptimization()
        {
            if (Time.time - lastQoSUpdate > 5f) // Update QoS every 5 seconds
            {
                AllocateQoSResources();
                lastQoSUpdate = Time.time;
            }

            if (Time.time - lastOptimizationUpdate > 2f) // Optimize bandwidth every 2 seconds
            {
                OptimizeBandwidthUsage();
                lastOptimizationUpdate = Time.time;
            }
        }

        private void UpdateNetworkConditions()
        {
            // Simulate changing network conditions (in production, this would come from real monitoring)
            networkConditions.congestionLevel = Mathf.Lerp(networkConditions.congestionLevel,
                UnityEngine.Random.Range(0.1f, 0.8f), 0.1f);
            networkConditions.averageLatency = Mathf.Lerp(networkConditions.averageLatency,
                UnityEngine.Random.Range(30f, 150f), 0.1f);
            networkConditions.packetLossRate = Mathf.Lerp(networkConditions.packetLossRate,
                UnityEngine.Random.Range(0f, 0.05f), 0.1f);

            // Update server load
            serverCapacity.currentLoad = Mathf.Clamp01(activeClients.Count / (float)serverCapacity.maxConnections);
        }
        #endregion
    }
}