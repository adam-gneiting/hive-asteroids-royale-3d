using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace HiveAsteroids.Network.Protocols
{
    /// <summary>
    /// Handles the high-frequency, low-latency UDP game protocol
    /// Optimized for real-time game state synchronization
    /// </summary>
    public class GameProtocolHandler : MonoBehaviour
    {
        [Header("Protocol Settings")]
        public int maxPacketSize = 1200;
        public float sendRate = 60f;
        public bool compressionEnabled = true;
        public bool encryptionEnabled = true;

        // Socket management
        private UdpClient udpClient;
        private IPEndPoint serverEndpoint;
        private bool isConnected = false;

        // Message handling
        private MessageSerializer serializer;
        private PacketCompressor compressor;
        private EncryptionHandler encryption;
        private ReliabilityLayer reliability;

        // Buffering and batching
        private Queue<OutgoingPacket> outgoingQueue;
        private Dictionary<ushort, IncomingPacket> incomingBuffer;
        private float lastSendTime;

        // Metrics and monitoring
        private ProtocolMetrics metrics;
        private PacketLossDetector lossDetector;

        // Events
        public event Action<GameStateUpdate> OnGameStateReceived;
        public event Action<PlayerAction> OnPlayerActionReceived;
        public event Action<ServerEvent> OnServerEventReceived;

        private void Awake()
        {
            InitializeProtocol();
        }

        private void InitializeProtocol()
        {
            // Initialize components
            serializer = new MessageSerializer();
            compressor = new PacketCompressor();
            encryption = new EncryptionHandler();
            reliability = new ReliabilityLayer();

            // Initialize collections
            outgoingQueue = new Queue<OutgoingPacket>();
            incomingBuffer = new Dictionary<ushort, IncomingPacket>();

            // Initialize monitoring
            metrics = new ProtocolMetrics();
            lossDetector = new PacketLossDetector();

            Debug.Log("[GameProtocol] Protocol handler initialized");
        }

        public async Task<bool> InitializeAsync(UdpClient socket)
        {
            try
            {
                udpClient = socket;
                isConnected = true;

                // Start async receive loop
                _ = Task.Run(ReceiveLoop);

                Debug.Log("[GameProtocol] UDP protocol initialized");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameProtocol] Initialization failed: {ex.Message}");
                return false;
            }
        }

        private async Task ReceiveLoop()
        {
            while (isConnected && udpClient != null)
            {
                try
                {
                    var result = await udpClient.ReceiveAsync();
                    await ProcessIncomingPacket(result.Buffer, result.RemoteEndPoint);
                }
                catch (Exception ex) when (isConnected)
                {
                    Debug.LogWarning($"[GameProtocol] Receive error: {ex.Message}");
                }
            }
        }

        private async Task ProcessIncomingPacket(byte[] data, IPEndPoint endpoint)
        {
            try
            {
                // Decrypt if enabled
                if (encryptionEnabled)
                {
                    data = encryption.Decrypt(data);
                }

                // Decompress if enabled
                if (compressionEnabled)
                {
                    data = compressor.Decompress(data);
                }

                // Deserialize packet
                var packet = serializer.DeserializePacket(data);

                // Update metrics
                metrics.RecordIncomingPacket(packet);

                // Check for packet loss
                lossDetector.ProcessPacket(packet);

                // Handle reliability layer
                if (packet.RequiresAck)
                {
                    await SendAcknowledgment(packet.SequenceNumber);
                }

                // Process message based on type
                await ProcessMessage(packet);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameProtocol] Packet processing error: {ex.Message}");
                metrics.RecordError();
            }
        }

        private async Task ProcessMessage(GamePacket packet)
        {
            switch (packet.MessageType)
            {
                case MessageType.GameStateUpdate:
                    var stateUpdate = serializer.DeserializeGameState(packet.Payload);
                    OnGameStateReceived?.Invoke(stateUpdate);
                    break;

                case MessageType.PlayerAction:
                    var playerAction = serializer.DeserializePlayerAction(packet.Payload);
                    OnPlayerActionReceived?.Invoke(playerAction);
                    break;

                case MessageType.ServerEvent:
                    var serverEvent = serializer.DeserializeServerEvent(packet.Payload);
                    OnServerEventReceived?.Invoke(serverEvent);
                    break;

                case MessageType.Heartbeat:
                    await SendHeartbeatResponse();
                    break;

                default:
                    Debug.LogWarning($"[GameProtocol] Unknown message type: {packet.MessageType}");
                    break;
            }
        }

        public void SendPlayerAction(PlayerAction action)
        {
            var packet = new OutgoingPacket
            {
                MessageType = MessageType.PlayerAction,
                Payload = serializer.SerializePlayerAction(action),
                Priority = PacketPriority.Critical,
                RequiresAck = true,
                Timestamp = DateTime.UtcNow
            };

            QueuePacket(packet);
        }

        public void SendGameState(GameStateUpdate state)
        {
            var packet = new OutgoingPacket
            {
                MessageType = MessageType.GameStateUpdate,
                Payload = serializer.SerializeGameState(state),
                Priority = PacketPriority.High,
                RequiresAck = false,
                Timestamp = DateTime.UtcNow
            };

            QueuePacket(packet);
        }

        private void QueuePacket(OutgoingPacket packet)
        {
            lock (outgoingQueue)
            {
                outgoingQueue.Enqueue(packet);
            }
        }

        private void Update()
        {
            if (!isConnected)
                return;

            // Send queued packets at specified rate
            if (Time.time - lastSendTime >= 1f / sendRate)
            {
                ProcessOutgoingQueue();
                lastSendTime = Time.time;
            }

            // Update reliability layer
            reliability.Update();

            // Update metrics
            metrics.Update();
        }

        private async void ProcessOutgoingQueue()
        {
            var packetsToSend = new List<OutgoingPacket>();

            lock (outgoingQueue)
            {
                // Batch packets by priority
                while (outgoingQueue.Count > 0 && packetsToSend.Count < 10)
                {
                    packetsToSend.Add(outgoingQueue.Dequeue());
                }
            }

            if (packetsToSend.Count > 0)
            {
                await SendBatchedPackets(packetsToSend);
            }
        }

        private async Task SendBatchedPackets(List<OutgoingPacket> packets)
        {
            try
            {
                // Create batched packet
                var batchedData = serializer.SerializeBatch(packets);

                // Compress if enabled
                if (compressionEnabled)
                {
                    batchedData = compressor.Compress(batchedData);
                }

                // Encrypt if enabled
                if (encryptionEnabled)
                {
                    batchedData = encryption.Encrypt(batchedData);
                }

                // Ensure packet size limit
                if (batchedData.Length > maxPacketSize)
                {
                    await SendFragmentedPackets(packets);
                    return;
                }

                // Send packet
                await udpClient.SendAsync(batchedData, batchedData.Length, serverEndpoint);

                // Update metrics
                metrics.RecordOutgoingPacket(packets.Count, batchedData.Length);

                // Handle reliability
                foreach (var packet in packets)
                {
                    if (packet.RequiresAck)
                    {
                        reliability.TrackPacket(packet);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GameProtocol] Send error: {ex.Message}");
                metrics.RecordError();
            }
        }

        private async Task SendFragmentedPackets(List<OutgoingPacket> packets)
        {
            // Send packets individually if batch is too large
            foreach (var packet in packets)
            {
                var data = serializer.SerializePacket(packet);

                if (compressionEnabled)
                    data = compressor.Compress(data);

                if (encryptionEnabled)
                    data = encryption.Encrypt(data);

                await udpClient.SendAsync(data, data.Length, serverEndpoint);
            }
        }

        private async Task SendAcknowledgment(ushort sequenceNumber)
        {
            var ackPacket = new OutgoingPacket
            {
                MessageType = MessageType.Acknowledgment,
                Payload = BitConverter.GetBytes(sequenceNumber),
                Priority = PacketPriority.System,
                RequiresAck = false
            };

            var data = serializer.SerializePacket(ackPacket);
            await udpClient.SendAsync(data, data.Length, serverEndpoint);
        }

        private async Task SendHeartbeatResponse()
        {
            var heartbeatPacket = new OutgoingPacket
            {
                MessageType = MessageType.HeartbeatResponse,
                Payload = BitConverter.GetBytes(DateTime.UtcNow.Ticks),
                Priority = PacketPriority.System,
                RequiresAck = false
            };

            var data = serializer.SerializePacket(heartbeatPacket);
            await udpClient.SendAsync(data, data.Length, serverEndpoint);
        }

        public void Shutdown()
        {
            isConnected = false;
            udpClient?.Close();
            udpClient?.Dispose();

            Debug.Log("[GameProtocol] Protocol handler shutdown");
        }

        public ProtocolMetrics GetMetrics()
        {
            return metrics.GetSnapshot();
        }
    }

    [Serializable]
    public class OutgoingPacket
    {
        public MessageType MessageType;
        public byte[] Payload;
        public PacketPriority Priority;
        public bool RequiresAck;
        public DateTime Timestamp;
        public ushort SequenceNumber;
    }

    [Serializable]
    public class GamePacket
    {
        public MessageType MessageType;
        public byte[] Payload;
        public ushort SequenceNumber;
        public bool RequiresAck;
        public DateTime Timestamp;
    }

    public enum MessageType : byte
    {
        GameStateUpdate = 1,
        PlayerAction = 2,
        ServerEvent = 3,
        Heartbeat = 4,
        HeartbeatResponse = 5,
        Acknowledgment = 6,
        ConnectionRequest = 7,
        ConnectionResponse = 8
    }

    public enum PacketPriority : byte
    {
        System = 0,     // Heartbeats, acks
        Critical = 1,   // Player input
        High = 2,       // Game state
        Normal = 3,     // General updates
        Low = 4         // Analytics
    }
}