# Technical Architecture Specification
## Hive Asteroids Royale 3D

### Document Information
- **Version**: 1.0.0
- **Date**: 2025-09-27
- **Author**: SPARC Architecture Team
- **Status**: Initial Specification

## 1. System Overview

### 1.1 High-Level Architecture

```mermaid
graph TB
    Client[Mobile Client] --> LB[Load Balancer]
    LB --> GS[Game Servers]
    LB --> MM[Matchmaking Service]
    LB --> PS[Player Service]

    GS --> Redis[(Redis Cache)]
    MM --> Redis
    PS --> DB[(PostgreSQL)]

    GS --> Telemetry[Telemetry Service]
    GS --> AS[Analytics Service]

    CDN[CDN] --> Client
    Push[Push Notifications] --> Client
```

### 1.2 Technology Stack

```yaml
client_technology:
  framework: "Unity 2023.2 LTS"
  rendering: "Universal Render Pipeline (URP)"
  networking: "Unity Netcode for GameObjects"
  platforms: ["iOS", "Android"]
  minimum_unity_version: "2023.2.0f1"

server_technology:
  runtime: "Node.js 18+"
  framework: "Express.js + Socket.io"
  database: "PostgreSQL 15+"
  cache: "Redis 7+"
  message_queue: "Redis Pub/Sub"
  hosting: "AWS / Google Cloud"

infrastructure:
  container_orchestration: "Kubernetes"
  service_mesh: "Istio"
  monitoring: "Prometheus + Grafana"
  logging: "ELK Stack"
  ci_cd: "GitHub Actions"
```

## 2. Client Architecture

### 2.1 Unity Client Structure

```
Assets/
├── Scripts/
│   ├── Core/
│   │   ├── GameManager.cs
│   │   ├── NetworkManager.cs
│   │   └── InputManager.cs
│   ├── Networking/
│   │   ├── ClientNetworkBehaviour.cs
│   │   ├── ServerRpc.cs
│   │   └── ClientRpc.cs
│   ├── Gameplay/
│   │   ├── PlayerController.cs
│   │   ├── WeaponSystem.cs
│   │   └── PhysicsController.cs
│   ├── UI/
│   │   ├── MainMenu.cs
│   │   ├── HUD.cs
│   │   └── TouchControls.cs
│   └── Data/
│       ├── GameState.cs
│       ├── PlayerData.cs
│       └── NetworkMessages.cs
```

### 2.2 Client-Side Architecture Patterns

#### 2.2.1 Entity Component System (ECS)
```csharp
// Core component interfaces
public interface IComponent
{
    void Initialize();
    void Update(float deltaTime);
    void Cleanup();
}

// Example: Player ship components
public class ShipMovementComponent : IComponent
{
    public Vector3 velocity;
    public Vector3 angularVelocity;
    public float thrustPower;
    public float maxSpeed;
}

public class WeaponComponent : IComponent
{
    public WeaponType weaponType;
    public float damage;
    public float fireRate;
    public int ammunition;
}
```

#### 2.2.2 State Management
```csharp
public enum GameState
{
    MainMenu,
    Matchmaking,
    Loading,
    Playing,
    Paused,
    GameOver
}

public class GameStateManager : Singleton<GameStateManager>
{
    private GameState currentState;
    private Dictionary<GameState, IGameState> states;

    public void ChangeState(GameState newState)
    {
        states[currentState].Exit();
        currentState = newState;
        states[currentState].Enter();
    }
}
```

### 2.3 Mobile Optimization Strategies

#### 2.3.1 Performance Optimization
```yaml
rendering_optimization:
  LOD_system:
    levels: 4
    distance_thresholds: [50, 150, 300, 500]
    poly_reduction: ["100%", "50%", "25%", "10%"]

  occlusion_culling:
    enabled: true
    method: "frustum_and_occlusion"
    update_frequency: "every_3_frames"

  batching:
    static_batching: true
    dynamic_batching: true
    gpu_instancing: true
    srp_batcher: true

texture_optimization:
  compression:
    android: "ASTC"
    ios: "PVRTC"
    fallback: "ETC2"

  streaming:
    enabled: true
    budget: "100MB"
    quality_levels: ["256px", "512px", "1024px", "2048px"]
```

#### 2.3.2 Memory Management
```csharp
public class ObjectPoolManager : Singleton<ObjectPoolManager>
{
    private Dictionary<string, Queue<GameObject>> pools;

    public GameObject SpawnFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (pools[tag].Count > 0)
        {
            GameObject obj = pools[tag].Dequeue();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.SetActive(true);
            return obj;
        }

        return Instantiate(GetPrefab(tag), position, rotation);
    }

    public void ReturnToPool(string tag, GameObject obj)
    {
        obj.SetActive(false);
        pools[tag].Enqueue(obj);
    }
}
```

### 2.4 Input System Architecture

#### 2.4.1 Touch Control Implementation
```csharp
public class TouchInputManager : MonoBehaviour
{
    [SerializeField] private FloatingJoystick movementJoystick;
    [SerializeField] private TouchArea rotationArea;

    public struct InputData
    {
        public Vector2 movement;
        public Vector2 rotation;
        public bool primaryFire;
        public bool secondaryFire;
        public bool boost;
    }

    public InputData GetInputData()
    {
        return new InputData
        {
            movement = movementJoystick.Direction,
            rotation = rotationArea.GetRotationDelta(),
            primaryFire = GetTouchFire(),
            secondaryFire = GetDoubleTapFire(),
            boost = GetSwipeBoost()
        };
    }
}
```

## 3. Server Architecture

### 3.1 Microservices Design

#### 3.1.1 Game Server Service
```typescript
// Game server main class
export class GameServer {
    private rooms: Map<string, GameRoom> = new Map();
    private players: Map<string, Player> = new Map();

    constructor(
        private io: Server,
        private redis: Redis,
        private database: Database
    ) {
        this.setupEventHandlers();
    }

    private setupEventHandlers(): void {
        this.io.on('connection', (socket: Socket) => {
            socket.on('join_match', this.handleJoinMatch.bind(this));
            socket.on('player_input', this.handlePlayerInput.bind(this));
            socket.on('player_action', this.handlePlayerAction.bind(this));
        });
    }

    private handlePlayerInput(socket: Socket, inputData: PlayerInput): void {
        const player = this.players.get(socket.id);
        if (player && player.room) {
            player.room.processPlayerInput(player.id, inputData);
        }
    }
}
```

#### 3.1.2 Matchmaking Service
```typescript
export class MatchmakingService {
    private queue: MatchmakingQueue;
    private skillRating: SkillRatingSystem;

    async findMatch(player: Player): Promise<MatchResult> {
        const criteria = {
            skillRange: this.calculateSkillRange(player.rating),
            maxWaitTime: 30000, // 30 seconds
            preferredRegion: player.region
        };

        return await this.queue.addPlayer(player, criteria);
    }

    private calculateSkillRange(rating: number): SkillRange {
        const baseRange = 100;
        const expandedRange = Math.min(baseRange * 3, 500);

        return {
            min: rating - baseRange,
            max: rating + baseRange,
            expandedMin: rating - expandedRange,
            expandedMax: rating + expandedRange
        };
    }
}
```

### 3.2 Real-Time Networking Protocol

#### 3.2.1 Message Types and Structure
```typescript
export enum MessageType {
    // Client to Server
    PLAYER_INPUT = 'player_input',
    PLAYER_ACTION = 'player_action',
    CHAT_MESSAGE = 'chat_message',

    // Server to Client
    GAME_STATE_UPDATE = 'game_state_update',
    PLAYER_UPDATE = 'player_update',
    WORLD_EVENT = 'world_event',
    MATCH_RESULT = 'match_result'
}

export interface NetworkMessage {
    type: MessageType;
    timestamp: number;
    sequenceId: number;
    playerId?: string;
    data: any;
}

export interface PlayerInputMessage {
    movement: Vector2;
    rotation: Vector2;
    actions: PlayerAction[];
    timestamp: number;
}
```

#### 3.2.2 Server-Side Game Loop
```typescript
export class GameRoom {
    private gameState: GameState;
    private players: Map<string, Player> = new Map();
    private lastUpdateTime: number = Date.now();
    private updateInterval: number = 50; // 20 Hz

    start(): void {
        setInterval(() => {
            this.updateGame();
        }, this.updateInterval);
    }

    private updateGame(): void {
        const currentTime = Date.now();
        const deltaTime = (currentTime - this.lastUpdateTime) / 1000;

        // Process player inputs
        this.processInputs(deltaTime);

        // Update physics
        this.updatePhysics(deltaTime);

        // Check game rules
        this.checkGameRules();

        // Send updates to clients
        this.broadcastGameState();

        this.lastUpdateTime = currentTime;
    }

    processPlayerInput(playerId: string, input: PlayerInputMessage): void {
        const player = this.players.get(playerId);
        if (player) {
            // Server-side input validation
            if (this.validateInput(input)) {
                player.applyInput(input);
            }
        }
    }
}
```

### 3.3 Anti-Cheat and Security

#### 3.3.1 Server Authority Implementation
```typescript
export class ServerAuthority {
    validatePlayerAction(player: Player, action: PlayerAction): boolean {
        switch (action.type) {
            case ActionType.MOVE:
                return this.validateMovement(player, action.data);
            case ActionType.FIRE:
                return this.validateWeaponFire(player, action.data);
            case ActionType.USE_ITEM:
                return this.validateItemUsage(player, action.data);
            default:
                return false;
        }
    }

    private validateMovement(player: Player, moveData: MovementData): boolean {
        const maxSpeed = player.ship.getMaxSpeed();
        const distance = Vector3.distance(player.lastPosition, moveData.position);
        const maxDistance = maxSpeed * this.deltaTime;

        return distance <= maxDistance * 1.1; // 10% tolerance for lag
    }

    private validateWeaponFire(player: Player, fireData: FireData): boolean {
        const weapon = player.ship.getCurrentWeapon();
        const timeSinceLastFire = Date.now() - player.lastFireTime;
        const minFireInterval = 60000 / weapon.fireRate; // Convert RPM to ms

        return timeSinceLastFire >= minFireInterval;
    }
}
```

#### 3.3.2 Lag Compensation
```typescript
export class LagCompensation {
    private playerStates: Map<string, PlayerState[]> = new Map();
    private maxHistoryTime: number = 500; // 500ms history

    rewindPlayerStates(timestamp: number): void {
        for (const [playerId, states] of this.playerStates) {
            const targetState = this.findStateAtTime(states, timestamp);
            if (targetState) {
                this.applyState(playerId, targetState);
            }
        }
    }

    private findStateAtTime(states: PlayerState[], timestamp: number): PlayerState | null {
        // Binary search for closest state
        let left = 0;
        let right = states.length - 1;

        while (left <= right) {
            const mid = Math.floor((left + right) / 2);
            const state = states[mid];

            if (state.timestamp === timestamp) {
                return state;
            } else if (state.timestamp < timestamp) {
                left = mid + 1;
            } else {
                right = mid - 1;
            }
        }

        // Interpolate between two closest states
        return this.interpolateStates(states[right], states[left], timestamp);
    }
}
```

## 4. Database Architecture

### 4.1 Data Models

#### 4.1.1 Player Data Schema
```sql
-- Players table
CREATE TABLE players (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    username VARCHAR(50) UNIQUE NOT NULL,
    email VARCHAR(255) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    skill_rating INTEGER DEFAULT 1000,
    level INTEGER DEFAULT 1,
    experience BIGINT DEFAULT 0,
    credits BIGINT DEFAULT 1000,
    premium_currency INTEGER DEFAULT 0,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    last_active TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Player statistics
CREATE TABLE player_stats (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    player_id UUID REFERENCES players(id) ON DELETE CASCADE,
    matches_played INTEGER DEFAULT 0,
    matches_won INTEGER DEFAULT 0,
    kills INTEGER DEFAULT 0,
    deaths INTEGER DEFAULT 0,
    damage_dealt BIGINT DEFAULT 0,
    damage_taken BIGINT DEFAULT 0,
    playtime_seconds BIGINT DEFAULT 0,
    highest_placement INTEGER DEFAULT 0,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Player loadouts
CREATE TABLE player_loadouts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    player_id UUID REFERENCES players(id) ON DELETE CASCADE,
    name VARCHAR(100) NOT NULL,
    ship_type VARCHAR(50) NOT NULL,
    primary_weapon VARCHAR(50) NOT NULL,
    secondary_weapon VARCHAR(50) NOT NULL,
    hull_module VARCHAR(50),
    engine_module VARCHAR(50),
    utility_module VARCHAR(50),
    is_active BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
```

#### 4.1.2 Match Data Schema
```sql
-- Matches table
CREATE TABLE matches (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    match_type VARCHAR(50) NOT NULL,
    map_name VARCHAR(100) NOT NULL,
    server_region VARCHAR(50) NOT NULL,
    max_players INTEGER NOT NULL,
    start_time TIMESTAMP NOT NULL,
    end_time TIMESTAMP,
    duration_seconds INTEGER,
    winner_id UUID REFERENCES players(id),
    status VARCHAR(20) DEFAULT 'active',
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Match participants
CREATE TABLE match_participants (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    match_id UUID REFERENCES matches(id) ON DELETE CASCADE,
    player_id UUID REFERENCES players(id) ON DELETE CASCADE,
    placement INTEGER,
    kills INTEGER DEFAULT 0,
    damage_dealt INTEGER DEFAULT 0,
    damage_taken INTEGER DEFAULT 0,
    survival_time_seconds INTEGER DEFAULT 0,
    experience_gained INTEGER DEFAULT 0,
    credits_earned INTEGER DEFAULT 0,
    joined_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    eliminated_at TIMESTAMP
);

-- Match events (for analytics and replay)
CREATE TABLE match_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    match_id UUID REFERENCES matches(id) ON DELETE CASCADE,
    event_type VARCHAR(50) NOT NULL,
    timestamp TIMESTAMP NOT NULL,
    player_id UUID REFERENCES players(id),
    target_player_id UUID REFERENCES players(id),
    data JSONB,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
```

### 4.2 Caching Strategy

#### 4.2.1 Redis Cache Implementation
```typescript
export class CacheService {
    private redis: Redis;

    constructor(redisUrl: string) {
        this.redis = new Redis(redisUrl);
    }

    // Player session caching
    async cachePlayerSession(playerId: string, sessionData: PlayerSession): Promise<void> {
        const key = `player:session:${playerId}`;
        await this.redis.setex(key, 3600, JSON.stringify(sessionData)); // 1 hour TTL
    }

    // Matchmaking queue caching
    async addToMatchmakingQueue(playerId: string, queueData: QueueData): Promise<void> {
        const queueKey = `matchmaking:${queueData.region}:${queueData.skillTier}`;
        await this.redis.zadd(queueKey, Date.now(), JSON.stringify({
            playerId,
            ...queueData
        }));
    }

    // Leaderboard caching
    async updateLeaderboard(playerId: string, skillRating: number): Promise<void> {
        await this.redis.zadd('leaderboard:global', skillRating, playerId);
    }

    // Game state caching for quick recovery
    async cacheGameState(matchId: string, gameState: GameState): Promise<void> {
        const key = `gamestate:${matchId}`;
        await this.redis.setex(key, 1800, JSON.stringify(gameState)); // 30 minutes TTL
    }
}
```

## 5. Performance and Scalability

### 5.1 Horizontal Scaling Strategy

#### 5.1.1 Game Server Scaling
```yaml
scaling_configuration:
  game_servers:
    min_instances: 3
    max_instances: 50
    target_cpu_utilization: 70%
    scale_up_threshold: 80%
    scale_down_threshold: 30%

  matchmaking_service:
    min_instances: 2
    max_instances: 10
    target_memory_utilization: 75%

  database:
    read_replicas: 3
    connection_pooling:
      min_connections: 10
      max_connections: 100
      idle_timeout: 300
```

#### 5.1.2 Load Balancing Configuration
```typescript
export class LoadBalancer {
    private gameServers: GameServerInstance[] = [];

    selectServer(region: string, gameMode: string): GameServerInstance {
        const candidateServers = this.gameServers.filter(server =>
            server.region === region &&
            server.supportedModes.includes(gameMode) &&
            server.currentLoad < 0.8
        );

        if (candidateServers.length === 0) {
            return this.createNewServerInstance(region, gameMode);
        }

        // Select server with lowest load
        return candidateServers.reduce((lowest, current) =>
            current.currentLoad < lowest.currentLoad ? current : lowest
        );
    }

    private createNewServerInstance(region: string, gameMode: string): GameServerInstance {
        // Trigger auto-scaling to create new instance
        return this.autoScaler.createInstance({
            region,
            supportedModes: [gameMode],
            initialCapacity: 16 // players
        });
    }
}
```

### 5.2 Monitoring and Analytics

#### 5.2.1 Performance Metrics
```typescript
export class MetricsCollector {
    private prometheus: PrometheusRegistry;

    private readonly counters = {
        matchesStarted: new Counter('matches_started_total'),
        playersConnected: new Counter('players_connected_total'),
        networkMessages: new Counter('network_messages_total'),
        errors: new Counter('errors_total')
    };

    private readonly gauges = {
        activeMatches: new Gauge('active_matches'),
        activePlayers: new Gauge('active_players'),
        serverLoad: new Gauge('server_load_percentage'),
        memoryUsage: new Gauge('memory_usage_bytes')
    };

    private readonly histograms = {
        matchDuration: new Histogram('match_duration_seconds'),
        responseTime: new Histogram('response_time_milliseconds'),
        networkLatency: new Histogram('network_latency_milliseconds')
    };

    recordMatchStart(gameMode: string, playerCount: number): void {
        this.counters.matchesStarted.inc({ game_mode: gameMode, player_count: playerCount });
        this.gauges.activeMatches.inc();
    }

    recordNetworkLatency(playerId: string, latency: number): void {
        this.histograms.networkLatency.observe({ player_id: playerId }, latency);
    }
}
```

## 6. Security Architecture

### 6.1 Authentication and Authorization

#### 6.1.1 JWT Token Implementation
```typescript
export class AuthService {
    private jwtSecret: string;
    private tokenExpiry: number = 3600; // 1 hour

    generateTokens(player: Player): TokenPair {
        const accessToken = jwt.sign(
            {
                playerId: player.id,
                username: player.username,
                role: player.role
            },
            this.jwtSecret,
            { expiresIn: this.tokenExpiry }
        );

        const refreshToken = jwt.sign(
            { playerId: player.id },
            this.jwtSecret,
            { expiresIn: '7d' }
        );

        return { accessToken, refreshToken };
    }

    validateToken(token: string): PlayerClaims | null {
        try {
            return jwt.verify(token, this.jwtSecret) as PlayerClaims;
        } catch (error) {
            return null;
        }
    }
}
```

#### 6.1.2 Rate Limiting
```typescript
export class RateLimiter {
    private redis: Redis;
    private limits: Map<string, RateLimit> = new Map([
        ['api_general', { requests: 100, window: 60 }], // 100 req/min
        ['matchmaking', { requests: 10, window: 60 }],   // 10 req/min
        ['chat', { requests: 30, window: 60 }]           // 30 req/min
    ]);

    async checkLimit(identifier: string, action: string): Promise<boolean> {
        const limit = this.limits.get(action);
        if (!limit) return true;

        const key = `ratelimit:${action}:${identifier}`;
        const current = await this.redis.incr(key);

        if (current === 1) {
            await this.redis.expire(key, limit.window);
        }

        return current <= limit.requests;
    }
}
```

### 6.2 Data Protection

#### 6.2.1 Encryption at Rest
```yaml
encryption_configuration:
  database:
    method: "AES-256-GCM"
    key_rotation: "90_days"
    encrypted_fields:
      - "player_email"
      - "payment_information"
      - "personal_data"

  backup_storage:
    method: "AES-256-CBC"
    compression: "gzip"
    verification: "SHA-256"
```

#### 6.2.2 Network Security
```typescript
export class NetworkSecurity {
    private encryptionKey: Buffer;

    encryptMessage(message: NetworkMessage): EncryptedMessage {
        const iv = crypto.randomBytes(16);
        const cipher = crypto.createCipher('aes-256-gcm', this.encryptionKey);
        cipher.setAAD(Buffer.from(message.type));

        let encrypted = cipher.update(JSON.stringify(message.data), 'utf8', 'hex');
        encrypted += cipher.final('hex');

        const authTag = cipher.getAuthTag();

        return {
            iv: iv.toString('hex'),
            data: encrypted,
            authTag: authTag.toString('hex'),
            type: message.type,
            timestamp: message.timestamp
        };
    }

    decryptMessage(encryptedMessage: EncryptedMessage): NetworkMessage | null {
        try {
            const iv = Buffer.from(encryptedMessage.iv, 'hex');
            const authTag = Buffer.from(encryptedMessage.authTag, 'hex');

            const decipher = crypto.createDecipher('aes-256-gcm', this.encryptionKey);
            decipher.setAuthTag(authTag);
            decipher.setAAD(Buffer.from(encryptedMessage.type));

            let decrypted = decipher.update(encryptedMessage.data, 'hex', 'utf8');
            decrypted += decipher.final('utf8');

            return {
                type: encryptedMessage.type as MessageType,
                timestamp: encryptedMessage.timestamp,
                sequenceId: 0, // Will be set by receiver
                data: JSON.parse(decrypted)
            };
        } catch (error) {
            return null;
        }
    }
}
```

## 7. Deployment Architecture

### 7.1 Container Configuration

#### 7.1.1 Docker Configuration
```dockerfile
# Game Server Dockerfile
FROM node:18-alpine

WORKDIR /app

# Install dependencies
COPY package*.json ./
RUN npm ci --only=production

# Copy application code
COPY dist/ ./dist/
COPY config/ ./config/

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:3000/health || exit 1

# Run as non-root user
USER node

EXPOSE 3000
CMD ["node", "dist/server.js"]
```

#### 7.1.2 Kubernetes Deployment
```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: game-server
  labels:
    app: hive-asteroids
    component: game-server
spec:
  replicas: 3
  selector:
    matchLabels:
      app: hive-asteroids
      component: game-server
  template:
    metadata:
      labels:
        app: hive-asteroids
        component: game-server
    spec:
      containers:
      - name: game-server
        image: hive-asteroids/game-server:latest
        ports:
        - containerPort: 3000
          name: http
        - containerPort: 8080
          name: websocket
        env:
        - name: NODE_ENV
          value: "production"
        - name: REDIS_URL
          valueFrom:
            secretKeyRef:
              name: redis-secret
              key: url
        - name: DATABASE_URL
          valueFrom:
            secretKeyRef:
              name: postgres-secret
              key: url
        resources:
          requests:
            memory: "256Mi"
            cpu: "250m"
          limits:
            memory: "512Mi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /health
            port: 3000
          initialDelaySeconds: 30
          periodSeconds: 10
        readinessProbe:
          httpGet:
            path: /ready
            port: 3000
          initialDelaySeconds: 5
          periodSeconds: 5
```

### 7.2 Infrastructure as Code

#### 7.2.1 Terraform Configuration
```hcl
# Game server auto-scaling group
resource "aws_autoscaling_group" "game_servers" {
  name                = "hive-asteroids-game-servers"
  vpc_zone_identifier = var.private_subnet_ids
  target_group_arns   = [aws_lb_target_group.game_servers.arn]
  health_check_type   = "ELB"
  health_check_grace_period = 300

  min_size         = 3
  max_size         = 50
  desired_capacity = 5

  launch_template {
    id      = aws_launch_template.game_server.id
    version = "$Latest"
  }

  tag {
    key                 = "Name"
    value               = "hive-asteroids-game-server"
    propagate_at_launch = true
  }
}

# Database cluster
resource "aws_rds_cluster" "main" {
  cluster_identifier     = "hive-asteroids-db"
  engine                = "aurora-postgresql"
  engine_version        = "13.7"
  database_name         = "hiveasteroids"
  master_username       = var.db_username
  master_password       = var.db_password

  backup_retention_period = 7
  preferred_backup_window = "03:00-04:00"
  preferred_maintenance_window = "sun:04:00-sun:05:00"

  vpc_security_group_ids = [aws_security_group.database.id]
  db_subnet_group_name   = aws_db_subnet_group.main.name

  skip_final_snapshot = false
  final_snapshot_identifier = "hive-asteroids-final-snapshot"

  enabled_cloudwatch_logs_exports = ["postgresql"]
}

# Redis cluster
resource "aws_elasticache_replication_group" "redis" {
  replication_group_id         = "hive-asteroids-redis"
  description                  = "Redis cluster for Hive Asteroids"
  port                        = 6379
  parameter_group_name        = "default.redis6.x"
  node_type                   = "cache.r6g.large"
  num_cache_clusters          = 3

  automatic_failover_enabled = true
  multi_az_enabled          = true

  subnet_group_name = aws_elasticache_subnet_group.main.name
  security_group_ids = [aws_security_group.redis.id]

  at_rest_encryption_enabled = true
  transit_encryption_enabled = true
}
```

## 8. Testing Strategy

### 8.1 Automated Testing

#### 8.1.1 Unit Testing Configuration
```typescript
// Jest configuration for server testing
export default {
  preset: 'ts-jest',
  testEnvironment: 'node',
  roots: ['<rootDir>/src', '<rootDir>/tests'],
  testMatch: ['**/__tests__/**/*.test.ts'],
  collectCoverageFrom: [
    'src/**/*.ts',
    '!src/**/*.d.ts',
    '!src/index.ts'
  ],
  coverageThreshold: {
    global: {
      branches: 80,
      functions: 80,
      lines: 80,
      statements: 80
    }
  },
  setupFilesAfterEnv: ['<rootDir>/tests/setup.ts']
};

// Example unit test
describe('GameRoom', () => {
  let gameRoom: GameRoom;
  let mockPlayers: Player[];

  beforeEach(() => {
    gameRoom = new GameRoom('test-room', 'classic');
    mockPlayers = createMockPlayers(8);
  });

  describe('player management', () => {
    test('should add player to room', () => {
      const player = mockPlayers[0];
      gameRoom.addPlayer(player);

      expect(gameRoom.getPlayerCount()).toBe(1);
      expect(gameRoom.hasPlayer(player.id)).toBe(true);
    });

    test('should not exceed max player limit', () => {
      // Add max players
      for (let i = 0; i < 16; i++) {
        gameRoom.addPlayer(createMockPlayer(`player-${i}`));
      }

      // Try to add one more
      const extraPlayer = createMockPlayer('extra-player');
      expect(() => gameRoom.addPlayer(extraPlayer)).toThrow('Room is full');
    });
  });
});
```

#### 8.1.2 Integration Testing
```typescript
// Integration test for matchmaking flow
describe('Matchmaking Integration', () => {
  let matchmakingService: MatchmakingService;
  let gameServerManager: GameServerManager;
  let redis: Redis;

  beforeAll(async () => {
    redis = new Redis(process.env.REDIS_TEST_URL);
    matchmakingService = new MatchmakingService(redis);
    gameServerManager = new GameServerManager(redis);
  });

  afterAll(async () => {
    await redis.flushdb();
    await redis.disconnect();
  });

  test('should create match when enough players queue', async () => {
    const players = createMockPlayers(8);

    // Add players to queue
    const queuePromises = players.map(player =>
      matchmakingService.joinQueue(player, { gameMode: 'classic', region: 'us-east' })
    );

    await Promise.all(queuePromises);

    // Wait for match creation
    await new Promise(resolve => setTimeout(resolve, 1000));

    // Verify match was created
    const activeMatches = await gameServerManager.getActiveMatches();
    expect(activeMatches).toHaveLength(1);
    expect(activeMatches[0].players).toHaveLength(8);
  });
});
```

### 8.2 Performance Testing

#### 8.2.1 Load Testing Configuration
```javascript
// K6 load testing script
import { check } from 'k6';
import ws from 'k6/ws';

export let options = {
  stages: [
    { duration: '2m', target: 100 },  // Ramp up
    { duration: '5m', target: 100 },  // Sustained load
    { duration: '2m', target: 200 },  // Scale up
    { duration: '5m', target: 200 },  // Sustained high load
    { duration: '2m', target: 0 },    // Ramp down
  ],
  thresholds: {
    'ws_connecting': ['avg<1000'],
    'ws_msgs_received': ['count>1000'],
    'iteration_duration': ['avg<5000'],
  },
};

export default function () {
  const url = 'ws://localhost:3000/socket.io/?EIO=4&transport=websocket';

  const res = ws.connect(url, {}, function (socket) {
    socket.on('open', () => {
      // Simulate player joining match
      socket.send(JSON.stringify({
        type: 'join_match',
        data: { gameMode: 'classic', region: 'us-east' }
      }));
    });

    socket.on('message', (data) => {
      const message = JSON.parse(data);
      check(message, {
        'receives game state updates': (msg) => msg.type === 'game_state_update',
      });
    });

    // Simulate game input every 50ms
    socket.setInterval(() => {
      socket.send(JSON.stringify({
        type: 'player_input',
        data: {
          movement: { x: Math.random() * 2 - 1, y: Math.random() * 2 - 1 },
          rotation: { x: Math.random() * 360, y: Math.random() * 360 },
          actions: []
        }
      }));
    }, 50);

    socket.setTimeout(() => {
      socket.close();
    }, 60000); // 1 minute test duration
  });
}
```

## 9. Disaster Recovery and Business Continuity

### 9.1 Backup Strategy

#### 9.1.1 Database Backup Configuration
```typescript
export class BackupService {
  private s3Client: AWS.S3;
  private pgClient: Client;

  async performDatabaseBackup(): Promise<BackupResult> {
    const timestamp = new Date().toISOString();
    const backupKey = `database-backups/backup-${timestamp}.sql.gz`;

    try {
      // Create database dump
      const dumpStream = spawn('pg_dump', [
        '--host', process.env.DB_HOST,
        '--port', process.env.DB_PORT,
        '--username', process.env.DB_USER,
        '--format', 'custom',
        '--compress', '9',
        '--no-password',
        process.env.DB_NAME
      ]);

      // Compress and upload to S3
      const compressedStream = dumpStream.stdout.pipe(zlib.createGzip());

      const uploadParams = {
        Bucket: process.env.BACKUP_BUCKET,
        Key: backupKey,
        Body: compressedStream,
        StorageClass: 'GLACIER',
        Metadata: {
          timestamp,
          database: process.env.DB_NAME,
          version: await this.getDatabaseVersion()
        }
      };

      const result = await this.s3Client.upload(uploadParams).promise();

      return {
        success: true,
        location: result.Location,
        size: result.Size || 0,
        timestamp
      };
    } catch (error) {
      return {
        success: false,
        error: error.message,
        timestamp
      };
    }
  }

  async scheduleBackups(): void {
    // Daily full backup at 3 AM UTC
    cron.schedule('0 3 * * *', () => {
      this.performDatabaseBackup();
    });

    // Hourly incremental backup
    cron.schedule('0 * * * *', () => {
      this.performIncrementalBackup();
    });
  }
}
```

### 9.2 High Availability Configuration

#### 9.2.1 Multi-Region Deployment
```yaml
regions:
  primary: "us-east-1"
  secondary: "us-west-2"
  tertiary: "eu-west-1"

failover_strategy:
  automatic: true
  health_check_interval: "30s"
  failover_threshold: "3_consecutive_failures"

  routing:
    method: "geo_dns"
    latency_threshold: "150ms"

cross_region_replication:
  database:
    method: "streaming_replication"
    lag_tolerance: "5s"

  cache:
    method: "redis_cluster"
    sync_frequency: "1s"

  storage:
    method: "s3_cross_region_replication"
    encryption: "AES256"
```

---

**Document Status**: Architecture Specification v1.0
**Dependencies**: Game Design Document, Core Mechanics Specification
**Next Phase**: Implementation Planning and Resource Allocation