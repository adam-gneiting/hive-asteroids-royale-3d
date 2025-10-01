// Test setup for Hive Asteroids Royal 3D
// Global test utilities and mocks

// Mock Unity engine components
global.Unity = {
    Vector3: class {
        constructor(x = 0, y = 0, z = 0) {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        static get zero() { return new Unity.Vector3(0, 0, 0); }

        magnitude() {
            return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
        }

        add(other) {
            return new Unity.Vector3(this.x + other.x, this.y + other.y, this.z + other.z);
        }

        subtract(other) {
            return new Unity.Vector3(this.x - other.x, this.y - other.y, this.z - other.z);
        }

        multiply(scalar) {
            return new Unity.Vector3(this.x * scalar, this.y * scalar, this.z * scalar);
        }

        clone() {
            return new Unity.Vector3(this.x, this.y, this.z);
        }

        toString() {
            return `(${this.x}, ${this.y}, ${this.z})`;
        }
    },

    Time: {
        time: 0,
        deltaTime: 0.016
    },

    MonoBehaviour: class {
        constructor() {
            this.gameObject = { name: 'TestObject' };
        }
    }
};

// Mock performance APIs
global.performance = global.performance || {
    now: () => Date.now()
};

console.log('🔧 Test environment setup completed');
