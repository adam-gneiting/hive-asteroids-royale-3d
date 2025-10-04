# Unity C# Development with Enhanced Agents - Usage Guide

## Purpose

The **coder** and **code-analyzer** agents have been enhanced with Unity C# expertise, specializing in:
- Unity framework best practices
- Performance optimization for mobile games
- Unity-specific design patterns
- MonoBehaviour lifecycle management
- Test-Driven Development with Unity Test Framework

## Enhanced Agent Capabilities

### Coder Agent (Enhanced with Unity Expertise)
**Configuration:** `.hive-mind/config/coder-unity-enhancement.json`

**New Capabilities:**
- Unity MonoBehaviour lifecycle hook expertise
- Unity design patterns (ServiceLocator, ObjectPool, EventBus)
- Performance optimization for mobile 60 FPS
- Algorithm complexity analysis (Big O/Little O)
- GC allocation elimination
- Testable architecture patterns

### Code-Analyzer Agent (Enhanced with Performance Analysis)
**Configuration:** `.hive-mind/config/code-analyzer-unity-enhancement.json`

**New Capabilities:**
- Big O time complexity (best/average/worst case)
- Big O space complexity (auxiliary/total)
- Little-o asymptotic analysis
- Unity frame budget impact (60 FPS = 16.67ms)
- GC allocation detection
- Scalability projections (100, 1000, 10000 objects)

## When to Use Enhanced Agents

### Required for:
- ✅ All Unity C# code implementation
- ✅ MonoBehaviour lifecycle hook validation
- ✅ Performance optimization reviews
- ✅ Unity design pattern recommendations
- ✅ Mobile optimization strategies
- ✅ Unity Test Framework test design

### Works in Tandem With:
- **Coder agent**: Implements features, Unity Developer validates Unity patterns
- **Tester agent**: Writes tests, Unity Developer ensures Unity test best practices
- **Code-analyzer agent**: Reviews code, Unity Developer adds Unity-specific checks
- **Performance-benchmarker agent**: Measures performance, Unity Developer suggests optimizations

## Agent Configuration

**Location:** `.hive-mind/config/unity-developer-agent.json`

**Key Capabilities:**
- Unity framework expertise
- C# best practices
- Performance optimization (CPU, GPU, memory)
- MonoBehaviour lifecycle management
- ScriptableObjects, coroutines, async
- TDD with Unity Test Framework (EditMode, PlayMode)

## Usage Patterns

### Pattern 1: TDD Implementation with Unity Developer

```javascript
// Spawn both coder and unity-developer agents together
Task("Coder", "Implement PlayerController movement logic following TDD RED-GREEN-REFACTOR", "coder")
Task("Unity Developer", "Review PlayerController for Unity best practices, lifecycle hooks, and performance", "unity-developer")
```

**Workflow:**
1. Coder implements feature (TDD cycle)
2. Unity Developer reviews for:
   - Proper lifecycle hook usage (Awake vs Start vs Update)
   - Performance considerations (caching, allocations)
   - Unity design patterns (ServiceLocator, ObjectPool)
   - Testability (plain C# class + MonoBehaviour wrapper)

### Pattern 2: Performance Review

```javascript
Task("Unity Developer", "Review all Update/FixedUpdate loops for O(1) complexity and GC allocations. Suggest optimizations.", "unity-developer")
Task("Code-analyzer", "Analyze algorithm complexity and identify bottlenecks using Big O analysis", "code-analyzer")
```

**Deliverables:**
- Unity Developer: Unity-specific optimizations (object pooling, caching)
- Code-analyzer: Algorithm complexity analysis (Big O/Little O)

### Pattern 3: Architecture Design

```javascript
Task("Unity Developer", "Design Zone3D coordinate system architecture using Unity best practices for seamless infinite space", "unity-developer")
Task("System-architect", "Design overall system architecture and component interactions", "system-architect")
```

**Outcome:**
- Unity-appropriate design patterns
- Performance-conscious architecture
- Testable component structure

## Unity-Specific Best Practices

### Lifecycle Hook Usage

**Unity Developer validates:**
- `Awake()`: Initialize internal state, cache component references
- `Start()`: Initialize with dependencies from other components
- `OnEnable()`: Subscribe to events
- `Update()`: Frame-based logic (use `Time.deltaTime`)
- `FixedUpdate()`: Physics updates (use `Time.fixedDeltaTime`)
- `LateUpdate()`: Camera follow, post-processing
- `OnDisable()`: Unsubscribe from events
- `OnDestroy()`: Cleanup resources

**Common Mistake Caught:**
```csharp
// ❌ WRONG (Coder might write this)
public void Update(float deltaTime) { ... }

// ✅ CORRECT (Unity Developer fixes)
private void Update() {
    float deltaTime = Time.deltaTime;
    ...
}
```

### Performance Optimization

**Unity Developer checks for:**
1. **Component caching** (avoid `GetComponent` in `Update`)
2. **Object pooling** (for bullets, particles, enemies)
3. **GC allocations** (avoid in hot paths)
4. **String operations** (use `CompareTag`, not `==`)
5. **Collection iteration** (use `for` loops, not `foreach` on Unity collections)
6. **LINQ avoidance** in `Update` (creates allocations)

**Example Review:**
```csharp
// ❌ WRONG
void Update() {
    var rb = GetComponent<Rigidbody>(); // Every frame!
    rb.AddForce(Vector3.forward);
}

// ✅ CORRECT (Unity Developer suggests)
private Rigidbody rb;
void Awake() {
    rb = GetComponent<Rigidbody>(); // Cache once
}
void Update() {
    rb.AddForce(Vector3.forward);
}
```

### Testability Pattern

**Unity Developer recommends:**
- **Plain C# class** for logic (testable without Unity)
- **MonoBehaviour wrapper** for Unity integration

**Example:**
```csharp
// PlayerController.cs (plain C#, unit testable)
public class PlayerController {
    private readonly object rigidbody;
    public void Update(float deltaTime) { /* logic */ }
}

// PlayerControllerBehaviour.cs (MonoBehaviour wrapper)
public class PlayerControllerBehaviour : MonoBehaviour {
    private PlayerController controller;
    private void Update() {
        controller?.Update(Time.deltaTime);
    }
}
```

**Benefits:**
- Logic tests run without Unity editor (fast)
- Integration tests validate MonoBehaviour wrapper
- Easy to mock dependencies

## Integration with Code-Analyzer

### Big O / Little O Algorithm Analysis

**Enhancement:** `.hive-mind/config/algorithm-analyzer-enhancement.json`

**Code-analyzer now provides:**
- **Big O time complexity** (worst/average/best case)
- **Big O space complexity** (auxiliary space)
- **Little-o analysis** (strict upper bound comparisons)
- **Frame budget impact** (Unity-specific)
- **Optimization suggestions**

**Example Analysis:**
```csharp
// Naive collision detection
for (int i = 0; i < objects.Length; i++) {
    for (int j = i + 1; j < objects.Length; j++) {
        if (Collides(objects[i], objects[j])) {
            HandleCollision(i, j);
        }
    }
}
```

**Code-analyzer report:**
```
Time Complexity: O(n²) worst/average/best
Space Complexity: O(1) auxiliary

Frame Impact:
- n=100: 4,950 checks/frame (~0.5ms)
- n=1000: 499,500 checks/frame (~50ms) ❌ EXCEEDS BUDGET

Little-o: This is o(n³) (strictly faster than cubic, but still quadratic)

Optimization: Use spatial partitioning (grid, octree)
Expected: O(n) average, O(n log n) worst
Improvement: 100× faster for n=1000
```

### Unity Developer + Code-Analyzer Workflow

```javascript
// Step 1: Implement feature
Task("Coder", "Implement collision detection for asteroids", "coder")

// Step 2: Parallel review
Task("Unity Developer", "Review for Unity performance best practices", "unity-developer")
Task("Code-analyzer", "Analyze algorithm complexity (Big O) and suggest optimizations", "code-analyzer")

// Step 3: Optimize
Task("Coder", "Apply optimizations from Unity Developer and Code-analyzer", "coder")
```

**Result:**
- Unity-optimized implementation
- Algorithm complexity validated
- Performance targets met (60 FPS)

## Common Scenarios

### Scenario 1: Implementing New Feature (Week 3 Zone3D)

**Agents:**
1. **Unity Developer**: Design Zone3D using Unity spatial partitioning patterns
2. **Coder**: Implement Zone3D following TDD
3. **Tester**: Write EditMode tests for coordinate math, PlayMode tests for integration
4. **Code-analyzer**: Validate O(1) coordinate transformations

**Quality Gates:**
- Unity Developer: ✅ Uses Unity best practices
- Code-analyzer: ✅ O(1) or O(log n) complexity
- Tester: ✅ 90%+ coverage

### Scenario 2: Performance Optimization (1000 Objects @ 60 FPS)

**Agents:**
1. **Unity Developer**: Suggest object pooling, spatial partitioning
2. **Code-analyzer**: Analyze current O(n²) → target O(n)
3. **Performance-benchmarker**: Measure before/after
4. **Coder**: Implement optimizations

**Success Criteria:**
- Before: O(n²) collision = 1000² = 1M checks/frame ❌
- After: O(n) spatial grid = 1000 checks/frame ✅

### Scenario 3: Mobile Optimization (30-60 FPS Target)

**Agents:**
1. **Unity Developer**: Review for mobile-specific optimizations (battery, thermal)
2. **Code-analyzer**: Identify GC allocation hotspots
3. **Performance-benchmarker**: Test on target devices (iPhone SE, Pixel 5)

**Optimizations:**
- Object pooling: Zero GC allocations
- Component caching: Eliminate GetComponent calls
- Batch operations: Reduce per-frame overhead

## Performance Targets

### Unity 60 FPS Budget: 16.67ms per frame

**Unity Developer ensures:**
- `Update()` logic: O(1) per object
- Spatial queries: O(log n) or O(1)
- Sorting: O(n log n) if not per-frame
- **Avoid:** O(n²) or worse in hot paths

**Code-analyzer validates:**
- Algorithm complexity meets targets
- Frame budget projections (1000 objects × complexity)

### Mobile 30 FPS Budget: 33ms per frame

**More headroom, but:**
- Battery/thermal constraints
- Lower CPU/GPU power
- Same complexity targets

## Documentation

**Key References:**
- `.hive-mind/config/unity-developer-agent.json` (agent config)
- `.hive-mind/config/algorithm-analyzer-enhancement.json` (Big O analysis)
- `docs/TDD-Vertical-Slice-Plan.md` (performance targets Week 3+)

## Example Agent Prompt

```javascript
Task("Unity Developer", `
Review PlayerController implementation for:
1. Proper MonoBehaviour lifecycle usage (Awake vs Start vs Update)
2. Performance: Cache component references, avoid allocations
3. Testability: Is logic separated from MonoBehaviour wrapper?
4. Design patterns: ServiceLocator usage correct?
5. Mobile optimization: Any expensive operations in Update?

Provide specific code suggestions and Big O complexity analysis.
`, "unity-developer")
```

## Summary

**Unity Developer agent:**
- ✅ Expert in Unity C# framework
- ✅ Validates MonoBehaviour lifecycle hooks
- ✅ Recommends Unity design patterns
- ✅ Ensures performance optimization (O(1) Update loops)
- ✅ Works with Coder, Tester, Code-analyzer agents
- ✅ TDD-focused (EditMode + PlayMode tests)

**Code-analyzer enhancement:**
- ✅ Big O time complexity (best/avg/worst)
- ✅ Big O space complexity
- ✅ Little-o asymptotic analysis
- ✅ Frame budget impact (Unity-specific)
- ✅ Optimization suggestions with expected complexity

**Together:** Ensures Unity game meets 60 FPS @ 1000 objects with clean, testable code.
