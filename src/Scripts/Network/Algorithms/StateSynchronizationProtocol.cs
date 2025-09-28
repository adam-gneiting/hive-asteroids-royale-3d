using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HiveAsteroids.Network.Algorithms
{
    /// <summary>
    /// State synchronization protocol with delta compression and priority queuing
    /// Based on the pseudocode algorithms in docs/Pseudocode/Networking/02_StateSynchronization.md
    /// </summary>
    public class StateSynchronizationProtocol : MonoBehaviour
    {
        #region Constants
        private const float POSITION_PRECISION = 0.01f; // cm precision
        private const float ROTATION_PRECISION = 0.001f; // mrad precision
        private const float VELOCITY_PRECISION = 0.1f; // dm/s precision
        private const int HEALTH_PRECISION = 1; // integer precision
        private const int MAX_ENTITY_CHANGES = 64; // per packet
        private const int MAX_PACKET_SIZE = 1200; // bytes (safe UDP size)
        private const int BATCH_TIMEOUT = 16; // milliseconds (60fps)
        private const int MIN_BATCH_SIZE = 2; // minimum messages per batch
        private const int FRAGMENTATION_OVERHEAD = 12; // bytes per fragment
        #endregion

        #region Data Structures
        [Serializable]
        public class DeltaPacket
        {
            public PacketHeader header;
            public List<EntityDelta> entityDeltas = new List<EntityDelta>();
            public List<string> removedEntities = new List<string>();
            public List<EntityData> addedEntities = new List<EntityData>();
            public uint checksum;
        }

        [Serializable]
        public class PacketHeader
        {
            public long timestamp;
            public uint sequenceNumber;
            public int fragmentId = -1;
            public int totalFragments = 1;
            public string originalPacketId;
        }

        [Serializable]
        public class EntityDelta
        {
            public string entityId;
            public FieldChangeFlags changedFields;
            public byte[] compressedData;
        }

        [Serializable]
        public class EntityData
        {
            public string entityId;
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 velocity;
            public float health;
            public int weaponState;
        }

        [Flags]
        public enum FieldChangeFlags : byte
        {
            Position = 1 << 0,
            Rotation = 1 << 1,
            Velocity = 1 << 2,
            Health = 1 << 3,
            WeaponState = 1 << 4,
            SpecialAbility = 1 << 5
        }

        [Serializable]
        public class NetworkMessage
        {
            public string id;
            public Priority priority;
            public long timestamp;
            public byte[] data;
            public string clientId;
            public int estimatedSize;
            public int retries;
            public MessageType type;
        }

        public enum Priority
        {
            Critical = 0,   // Death, spawn, critical events
            High = 1,       // Weapon fire, collisions
            Medium = 2,     // Movement updates, state changes
            Low = 3,        // Chat, UI updates
            Bulk = 4        // Asset downloads, metrics
        }

        public enum MessageType
        {
            PlayerDeath,
            PlayerSpawn,
            GameEnd,
            WeaponFire,
            CollisionEvent,
            DamageEvent,
            PositionUpdate,
            StateChange,
            ChatMessage,
            UIUpdate
        }

        [Serializable]
        public class PriorityQueue
        {
            public Queue<NetworkMessage>[] queues = new Queue<NetworkMessage>[5];
            public int totalSize;
            public float[] processingRatios = { 0.4f, 0.3f, 0.2f, 0.08f, 0.02f };
            public long[] lastProcessTime = new long[5];

            public PriorityQueue()
            {
                for (int i = 0; i < queues.Length; i++)
                {
                    queues[i] = new Queue<NetworkMessage>();
                }
            }
        }

        [Serializable]
        public class ClientState
        {
            public string playerId;
            public float maxBandwidth;
            public float averageLatency;
            public float nearRadius = 50f;
            public float mediumRadius = 100f;
            public DeviceType deviceType;
        }

        public enum DeviceType
        {
            Desktop,
            Mobile,
            Console
        }
        #endregion

        #region Private Fields
        private readonly PriorityQueue priorityQueue = new PriorityQueue();
        private readonly Dictionary<string, EntityData> previousEntityStates = new Dictionary<string, EntityData>();
        private uint sequenceNumber = 0;
        private readonly Dictionary<string, ClientState> clientStates = new Dictionary<string, ClientState>();
        #endregion

        #region Public Methods
        /// <summary>
        /// Encodes delta compression for game state changes
        /// </summary>
        public DeltaPacket DeltaCompressionEncoder(
            Dictionary<string, EntityData> previousState,
            Dictionary<string, EntityData> currentState)
        {
            var compressedDelta = new DeltaPacket();
            compressedDelta.header = new PacketHeader
            {
                timestamp = GetCurrentTime(),
                sequenceNumber = GetNextSequenceNumber()
            };

            // Track added and removed entities
            var addedEntities = FindAddedEntities(previousState, currentState);
            var removedEntities = FindRemovedEntities(previousState, currentState);

            compressedDelta.addedEntities = CompressEntityList(addedEntities);
            compressedDelta.removedEntities = removedEntities.ToList();

            // Process existing entities for changes
            int entityChangeCount = 0;
            foreach (var entity in currentState.Values)
            {
                if (entityChangeCount >= MAX_ENTITY_CHANGES)
                    break; // Defer remaining changes to next packet

                if (previousState.TryGetValue(entity.entityId, out var previousEntity))
                {
                    var entityDelta = CreateEntityDelta(previousEntity, entity);

                    if (entityDelta.changedFields != 0)
                    {
                        compressedDelta.entityDeltas.Add(entityDelta);
                        entityChangeCount++;
                    }
                }
            }

            // Calculate and add checksum
            compressedDelta.checksum = CalculateChecksum(compressedDelta);

            return compressedDelta;
        }

        /// <summary>
        /// Manages priority-based message queuing
        /// </summary>
        public (int queuePosition, float estimatedDelay) PriorityMessageQueue(
            NetworkMessage message,
            ClientState clientContext)
        {
            var priority = CalculateMessagePriority(message, clientContext);
            message.priority = priority;

            // Check queue capacity
            const int MAX_QUEUE_SIZE = 1000;
            if (priorityQueue.totalSize >= MAX_QUEUE_SIZE)
            {
                // Remove lowest priority messages to make space
                var removedCount = EvictLowPriorityMessages(Priority.Bulk);
                if (removedCount == 0)
                {
                    EvictLowPriorityMessages(Priority.Low);
                }
            }

            // Add message to appropriate priority queue
            var targetQueue = priorityQueue.queues[(int)priority];
            var queuePosition = targetQueue.Count;
            targetQueue.Enqueue(message);
            priorityQueue.totalSize++;

            // Calculate estimated processing delay
            var estimatedDelay = CalculateEstimatedDelay(priority, queuePosition, clientContext);

            return (queuePosition, estimatedDelay);
        }

        /// <summary>
        /// Handles message batching and fragmentation
        /// </summary>
        public List<NetworkPacket> MessageBatchingSystem(
            List<NetworkMessage> messages,
            int maxPacketSize = MAX_PACKET_SIZE)
        {
            var packets = new List<NetworkPacket>();
            var currentBatch = new List<NetworkMessage>();
            var currentBatchSize = 0;

            // Group messages by priority and destination
            var groupedMessages = GroupMessagesByPriority(messages);

            foreach (var priorityGroup in groupedMessages)
            {
                foreach (var message in priorityGroup)
                {
                    var messageSize = EstimateMessageSize(message);

                    // Check if message fits in current batch
                    if ((currentBatchSize + messageSize) <= maxPacketSize &&
                        currentBatch.Count < MIN_BATCH_SIZE)
                    {
                        // Add to current batch
                        currentBatch.Add(message);
                        currentBatchSize += messageSize;
                    }
                    else
                    {
                        // Finalize current batch if it has content
                        if (currentBatch.Count > 0)
                        {
                            var packet = CreatePacketFromBatch(currentBatch);

                            // Fragment packet if necessary
                            if (packet.totalSize > maxPacketSize)
                            {
                                var fragmentedPackets = FragmentPacket(packet, maxPacketSize);
                                packets.AddRange(fragmentedPackets);
                            }
                            else
                            {
                                packets.Add(packet);
                            }
                        }

                        // Start new batch with current message
                        currentBatch = new List<NetworkMessage> { message };
                        currentBatchSize = messageSize;
                    }
                }
            }

            // Handle remaining batch
            if (currentBatch.Count > 0)
            {
                var packet = CreatePacketFromBatch(currentBatch);
                packets.Add(packet);
            }

            return packets;
        }
        #endregion

        #region Private Helper Methods
        private EntityDelta CreateEntityDelta(EntityData previousEntity, EntityData currentEntity)
        {
            var delta = new EntityDelta
            {
                entityId = currentEntity.entityId,
                changedFields = 0
            };

            var compressedData = new List<byte>();

            // Check position changes
            if (Vector3.Distance(previousEntity.position, currentEntity.position) > POSITION_PRECISION)
            {
                delta.changedFields |= FieldChangeFlags.Position;
                var positionDelta = currentEntity.position - previousEntity.position;
                compressedData.AddRange(CompressVector3(positionDelta, POSITION_PRECISION));
            }

            // Check rotation changes
            if (Quaternion.Angle(previousEntity.rotation, currentEntity.rotation) > ROTATION_PRECISION)
            {
                delta.changedFields |= FieldChangeFlags.Rotation;
                var rotationDelta = QuaternionDelta(previousEntity.rotation, currentEntity.rotation);
                compressedData.AddRange(CompressQuaternion(rotationDelta, ROTATION_PRECISION));
            }

            // Check velocity changes
            if (Vector3.Distance(previousEntity.velocity, currentEntity.velocity) > VELOCITY_PRECISION)
            {
                delta.changedFields |= FieldChangeFlags.Velocity;
                var velocityDelta = currentEntity.velocity - previousEntity.velocity;
                compressedData.AddRange(CompressVector3(velocityDelta, VELOCITY_PRECISION));
            }

            // Check health changes
            if (Mathf.Abs(previousEntity.health - currentEntity.health) >= HEALTH_PRECISION)
            {
                delta.changedFields |= FieldChangeFlags.Health;
                var healthDelta = currentEntity.health - previousEntity.health;
                compressedData.AddRange(CompressFloat(healthDelta, HEALTH_PRECISION));
            }

            // Check weapon state changes
            if (previousEntity.weaponState != currentEntity.weaponState)
            {
                delta.changedFields |= FieldChangeFlags.WeaponState;
                compressedData.AddRange(CompressWeaponState(currentEntity.weaponState));
            }

            delta.compressedData = compressedData.ToArray();
            return delta;
        }

        private Priority CalculateMessagePriority(NetworkMessage message, ClientState clientContext)
        {
            // Critical events always get highest priority
            if (message.type == MessageType.PlayerDeath ||
                message.type == MessageType.PlayerSpawn ||
                message.type == MessageType.GameEnd)
            {
                return Priority.Critical;
            }

            // Combat actions get high priority
            if (message.type == MessageType.WeaponFire ||
                message.type == MessageType.CollisionEvent ||
                message.type == MessageType.DamageEvent)
            {
                return Priority.High;
            }

            // Movement and state updates based on visibility and relevance
            if (message.type == MessageType.PositionUpdate ||
                message.type == MessageType.StateChange)
            {
                // Higher priority for nearby entities
                var distance = CalculateDistanceToClient(message.id, clientContext.playerId);
                if (distance < clientContext.nearRadius)
                    return Priority.High;
                else if (distance < clientContext.mediumRadius)
                    return Priority.Medium;
                else
                    return Priority.Low;
            }

            // Default to medium priority
            return Priority.Medium;
        }

        private float CalculateEstimatedDelay(Priority priority, int queuePosition, ClientState clientContext)
        {
            // Calculate processing rate for this priority level
            var processingRate = clientContext.maxBandwidth * priorityQueue.processingRatios[(int)priority];

            // Account for messages ahead in queue
            var queueDelay = queuePosition / processingRate;

            // Add network latency
            var networkDelay = clientContext.averageLatency;

            // Factor in current network congestion
            var congestionMultiplier = CalculateCongestionMultiplier(clientContext);

            var totalDelay = (queueDelay + networkDelay) * congestionMultiplier;

            return totalDelay;
        }

        private float CalculateCongestionMultiplier(ClientState clientContext)
        {
            // Simple congestion calculation based on queue sizes
            var totalQueueSize = priorityQueue.totalSize;
            var congestionLevel = Mathf.Clamp01(totalQueueSize / 1000f);
            return 1.0f + (congestionLevel * 0.5f);
        }

        private List<EntityData> FindAddedEntities(
            Dictionary<string, EntityData> previousState,
            Dictionary<string, EntityData> currentState)
        {
            return currentState.Values
                .Where(entity => !previousState.ContainsKey(entity.entityId))
                .ToList();
        }

        private List<string> FindRemovedEntities(
            Dictionary<string, EntityData> previousState,
            Dictionary<string, EntityData> currentState)
        {
            return previousState.Keys
                .Where(entityId => !currentState.ContainsKey(entityId))
                .ToList();
        }

        private List<EntityData> CompressEntityList(List<EntityData> entities)
        {
            // In a real implementation, this would apply entity-specific compression
            return entities;
        }

        private byte[] CompressVector3(Vector3 vector, float precision)
        {
            // Quantize and compress vector components
            var quantizedX = Mathf.RoundToInt(vector.x / precision);
            var quantizedY = Mathf.RoundToInt(vector.y / precision);
            var quantizedZ = Mathf.RoundToInt(vector.z / precision);

            return BitConverter.GetBytes(quantizedX)
                .Concat(BitConverter.GetBytes(quantizedY))
                .Concat(BitConverter.GetBytes(quantizedZ))
                .ToArray();
        }

        private byte[] CompressQuaternion(Quaternion rotation, float precision)
        {
            // Compress quaternion using smallest three components method
            var compressed = new List<byte>();

            // Find the largest component and omit it
            var components = new[] { rotation.x, rotation.y, rotation.z, rotation.w };
            var maxIndex = 0;
            var maxValue = Mathf.Abs(components[0]);

            for (int i = 1; i < 4; i++)
            {
                if (Mathf.Abs(components[i]) > maxValue)
                {
                    maxValue = Mathf.Abs(components[i]);
                    maxIndex = i;
                }
            }

            compressed.Add((byte)maxIndex);

            for (int i = 0; i < 4; i++)
            {
                if (i != maxIndex)
                {
                    var quantized = Mathf.RoundToInt(components[i] / precision);
                    compressed.AddRange(BitConverter.GetBytes(quantized));
                }
            }

            return compressed.ToArray();
        }

        private byte[] CompressFloat(float value, float precision)
        {
            var quantized = Mathf.RoundToInt(value / precision);
            return BitConverter.GetBytes(quantized);
        }

        private byte[] CompressWeaponState(int weaponState)
        {
            return BitConverter.GetBytes(weaponState);
        }

        private Quaternion QuaternionDelta(Quaternion from, Quaternion to)
        {
            return Quaternion.Inverse(from) * to;
        }

        private uint CalculateChecksum(DeltaPacket packet)
        {
            // Simple checksum calculation (in production, use CRC32 or similar)
            uint checksum = 0;
            checksum ^= (uint)packet.header.timestamp;
            checksum ^= packet.header.sequenceNumber;
            checksum ^= (uint)packet.entityDeltas.Count;
            return checksum;
        }

        private uint GetNextSequenceNumber()
        {
            return ++sequenceNumber;
        }

        private long GetCurrentTime()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        private float CalculateDistanceToClient(string entityId, string playerId)
        {
            // Placeholder distance calculation
            return UnityEngine.Random.Range(0f, 200f);
        }

        private int EvictLowPriorityMessages(Priority priority)
        {
            var queue = priorityQueue.queues[(int)priority];
            var removedCount = queue.Count;
            queue.Clear();
            priorityQueue.totalSize -= removedCount;
            return removedCount;
        }

        private List<List<NetworkMessage>> GroupMessagesByPriority(List<NetworkMessage> messages)
        {
            return messages
                .GroupBy(m => m.priority)
                .OrderBy(g => g.Key)
                .Select(g => g.ToList())
                .ToList();
        }

        private int EstimateMessageSize(NetworkMessage message)
        {
            return message.data?.Length ?? 64; // Default estimate
        }

        private NetworkPacket CreatePacketFromBatch(List<NetworkMessage> batch)
        {
            return new NetworkPacket
            {
                batchedMessages = batch,
                totalSize = batch.Sum(m => EstimateMessageSize(m))
            };
        }

        private List<NetworkPacket> FragmentPacket(NetworkPacket packet, int maxFragmentSize)
        {
            // Simplified fragmentation - in production would serialize and fragment properly
            var fragments = new List<NetworkPacket>();
            var fragmentDataSize = maxFragmentSize - FRAGMENTATION_OVERHEAD;
            var totalFragments = Mathf.CeilToInt((float)packet.totalSize / fragmentDataSize);

            for (int i = 0; i < totalFragments; i++)
            {
                var fragment = new NetworkPacket
                {
                    fragments = new List<PacketFragment>
                    {
                        new PacketFragment
                        {
                            fragmentId = i,
                            totalFragments = totalFragments,
                            data = new byte[Math.Min(fragmentDataSize, packet.totalSize - (i * fragmentDataSize))]
                        }
                    }
                };
                fragments.Add(fragment);
            }

            return fragments;
        }
        #endregion

        #region Additional Data Structures
        [Serializable]
        public class NetworkPacket
        {
            public PacketHeader header;
            public List<NetworkMessage> batchedMessages = new List<NetworkMessage>();
            public List<PacketFragment> fragments = new List<PacketFragment>();
            public int totalSize;
        }

        [Serializable]
        public class PacketFragment
        {
            public int fragmentId;
            public int totalFragments;
            public byte[] data;
            public uint checksum;
        }
        #endregion
    }
}