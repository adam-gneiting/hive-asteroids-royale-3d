/**
 * Vector3 Mathematics Class
 * 3D vector operations for the Enhanced 3D Looping Zone System
 */

export class Vector3 {
    constructor(x = 0, y = 0, z = 0) {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    static zero() {
        return new Vector3(0, 0, 0);
    }

    static one() {
        return new Vector3(1, 1, 1);
    }

    static up() {
        return new Vector3(0, 1, 0);
    }

    static down() {
        return new Vector3(0, -1, 0);
    }

    static left() {
        return new Vector3(-1, 0, 0);
    }

    static right() {
        return new Vector3(1, 0, 0);
    }

    static forward() {
        return new Vector3(0, 0, 1);
    }

    static back() {
        return new Vector3(0, 0, -1);
    }

    magnitude() {
        return Math.sqrt(this.x * this.x + this.y * this.y + this.z * this.z);
    }

    sqrMagnitude() {
        return this.x * this.x + this.y * this.y + this.z * this.z;
    }

    normalized() {
        const mag = this.magnitude();
        if (mag === 0) return new Vector3(0, 0, 0);
        return new Vector3(this.x / mag, this.y / mag, this.z / mag);
    }

    add(other) {
        return new Vector3(this.x + other.x, this.y + other.y, this.z + other.z);
    }

    subtract(other) {
        return new Vector3(this.x - other.x, this.y - other.y, this.z - other.z);
    }

    multiply(scalar) {
        return new Vector3(this.x * scalar, this.y * scalar, this.z * scalar);
    }

    divide(scalar) {
        if (scalar === 0) throw new Error('Division by zero');
        return new Vector3(this.x / scalar, this.y / scalar, this.z / scalar);
    }

    dot(other) {
        return this.x * other.x + this.y * other.y + this.z * other.z;
    }

    cross(other) {
        return new Vector3(
            this.y * other.z - this.z * other.y,
            this.z * other.x - this.x * other.z,
            this.x * other.y - this.y * other.x
        );
    }

    distance(other) {
        return this.subtract(other).magnitude();
    }

    distanceSquared(other) {
        return this.subtract(other).sqrMagnitude();
    }

    lerp(other, t) {
        t = Math.max(0, Math.min(1, t)); // Clamp t between 0 and 1
        return new Vector3(
            this.x + (other.x - this.x) * t,
            this.y + (other.y - this.y) * t,
            this.z + (other.z - this.z) * t
        );
    }

    clone() {
        return new Vector3(this.x, this.y, this.z);
    }

    equals(other, tolerance = 0.001) {
        return Math.abs(this.x - other.x) < tolerance &&
               Math.abs(this.y - other.y) < tolerance &&
               Math.abs(this.z - other.z) < tolerance;
    }

    toString() {
        return `(${this.x.toFixed(3)}, ${this.y.toFixed(3)}, ${this.z.toFixed(3)})`;
    }

    toArray() {
        return [this.x, this.y, this.z];
    }

    static fromArray(array) {
        return new Vector3(array[0] || 0, array[1] || 0, array[2] || 0);
    }

    // Static utility methods
    static distance(a, b) {
        return a.distance(b);
    }

    static dot(a, b) {
        return a.dot(b);
    }

    static cross(a, b) {
        return a.cross(b);
    }

    static lerp(a, b, t) {
        return a.lerp(b, t);
    }

    static angle(a, b) {
        const dot = Vector3.dot(a.normalized(), b.normalized());
        return Math.acos(Math.max(-1, Math.min(1, dot)));
    }

    static project(vector, onNormal) {
        const dot = Vector3.dot(vector, onNormal);
        const normSqr = onNormal.sqrMagnitude();
        return onNormal.multiply(dot / normSqr);
    }

    static reflect(vector, normal) {
        const dot = Vector3.dot(vector, normal);
        return vector.subtract(normal.multiply(2 * dot));
    }
}