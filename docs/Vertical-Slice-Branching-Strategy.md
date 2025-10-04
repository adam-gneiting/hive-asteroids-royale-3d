# Vertical Slice Branching Strategy

## Core Principle

**Each vertical slice gets its own feature branch that is merged independently to main.**

## What is a Vertical Slice?

A vertical slice is a **complete, testable, deployable increment** of functionality that:
- Has clear acceptance criteria
- Delivers user-facing value or technical foundation
- Passes all tests independently
- Can be merged without breaking main

## Branching Rules

### Rule 1: One Feature Branch Per Vertical Slice

Each vertical slice gets its own feature branch:

```bash
# Week 1
feature/vertical-slice-week1-day1-servicelocator
feature/vertical-slice-week1-day2-eventbus
feature/vertical-slice-week1-day3-objectpool
feature/vertical-slice-week1-day4-touchinput
feature/vertical-slice-week1-day5-playercontroller

# Week 2
feature/vertical-slice-week2-day1-2-6dof-refinement
feature/vertical-slice-week2-day3-4-camera-controller
feature/vertical-slice-week2-day5-integration-tests
```

### Rule 2: Merge After GREEN Phase

Merge to main when:
- ✅ All tests passing (RED → GREEN complete)
- ✅ Coverage targets met (80%+ overall, 85%+ for slice)
- ✅ Post-merge tests passing (critical workflow requirement)
- ✅ Quality gates satisfied

**Do NOT wait** to batch multiple slices - merge immediately after GREEN.

### Rule 3: Naming Convention

```
feature/vertical-slice-week{N}-day{D}-{feature-name}
```

Examples:
- `feature/vertical-slice-week1-day1-servicelocator`
- `feature/vertical-slice-week2-day1-2-6dof-refinement` (multi-day slice)
- `feature/vertical-slice-week3-day5-integration-tests`

### Rule 4: Multi-Day Slices

Some slices span multiple days (e.g., Days 1-2, Days 3-4):

```bash
# This is ONE vertical slice spanning Days 1-2
feature/vertical-slice-week2-day1-2-6dof-refinement

# This is ONE vertical slice spanning Days 3-4
feature/vertical-slice-week2-day3-4-camera-controller
```

**Naming pattern:**
- Single day: `week{N}-day{D}-{name}`
- Multi-day: `week{N}-day{D1}-{D2}-{name}`

## Workflow Per Vertical Slice

### Step 1: Create Feature Branch

```bash
git checkout main
git pull origin main
git checkout -b feature/vertical-slice-week{N}-day{D}-{name}
```

### Step 2: TDD RED-GREEN-REFACTOR

```bash
# RED Phase
# - Write failing tests
# - Verify tests fail (npm test)

# GREEN Phase
# - Implement minimum code to pass tests
# - Verify all tests pass (npm test -- --coverage)
# - Check coverage meets target

# REFACTOR Phase (optional)
# - Improve code quality
# - Verify tests still pass

# Commit GREEN Phase
git add -A
git commit -m "Week {N} Day {D} GREEN: {Feature} TDD implementation

RED → GREEN Phase Complete:
- ✅ All X tests passing
- ✅ Y% code coverage (exceeds Z% target)

Implementation:
- Feature 1
- Feature 2

Quality Gates:
✅ Gate 1
✅ Gate 2

🚀 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>"
```

### Step 2.5: PRE-MERGE FULL TEST VALIDATION (MANDATORY)

**🚨 CRITICAL: Run FULL test suite on feature branch BEFORE merging**

This step is **MANDATORY** and prevents breaking main branch.

**Why This Is Critical:**
- Individual agents only test their specific changes
- Agent test reports ≠ Full codebase validation
- Untested integration points can break other components
- **Week 2 Code Quality lesson**: Skipping this broke CameraController tests

**Process:**

```bash
# Spawn tester agent to run COMPREHENSIVE test suite
# This validates ALL 119 tests, not just changed components
```

**Tester Agent Task:**
```
Run full Unity EditMode test suite on feature branch:
- Command: Unity -runTests -testPlatform EditMode
- Verify ALL tests pass (not just changed components)
- Report total pass/fail count
- Flag ANY failures before merge approval
```

**Success Criteria:**
- [ ] 100% of tests passing (no failures)
- [ ] No test failures in ANY component
- [ ] Coverage maintained or improved
- [ ] Zero regressions detected

**If ANY test fails:**
1. ❌ DO NOT merge to main
2. 🔧 Fix failing tests on feature branch
3. ✅ Re-run full test suite
4. Only merge when 100% passing

**Only after 100% passing**, proceed to Step 3: Merge to Main

### Step 3: Merge to Main

```bash
git checkout main
git merge feature/vertical-slice-week{N}-day{D}-{name} --no-ff -m "Merge Week {N} Day {D}: {Feature}

Vertical Slice Complete:
✅ All tests passing
✅ Coverage: X%
✅ Quality gates met

🚀 Generated with [Claude Code](https://claude.com/claude-code)

Co-Authored-By: Claude <noreply@anthropic.com>"
```

### Step 4: Post-Merge Testing (CRITICAL)

```bash
npm test -- --coverage
```

**If tests fail after merge:**
1. DO NOT proceed
2. Fix issues immediately
3. Re-run tests until passing

### Step 5: Update Tracking

```bash
# Update .hive-mind/current-slice.json
# Mark slice as complete
# Update week progress
```

## Why Independent Merges?

### Advantages

1. **Continuous Integration**
   - Main always has latest working code
   - No "waiting for full week" to merge
   - Easier to identify what broke if issues arise

2. **Faster Feedback**
   - See slice integrated immediately
   - Catch integration issues early
   - Team sees progress continuously

3. **Reduced Merge Conflicts**
   - Smaller, focused changes
   - Less time diverged from main
   - Easier to resolve conflicts

4. **Clear History**
   - Each merge = one vertical slice
   - Easy to review what was added
   - Simple to revert if needed

5. **Flexible Planning**
   - Can adjust scope mid-week
   - Can skip or reorder slices
   - Not locked into batch merges

### Disadvantages (and Mitigations)

**Concern:** "Too many merges clutters history"
- **Mitigation:** Use `--no-ff` for clear merge commits
- **Mitigation:** Descriptive commit messages
- **Mitigation:** Git graph clearly shows slice boundaries

**Concern:** "What if later slice depends on earlier slice?"
- **Mitigation:** Merge earlier slice first (dependency order)
- **Mitigation:** Test integration points
- **Mitigation:** Follow TDD-Vertical-Slice-Plan.md order

## Examples

### Good: Independent Merges

```bash
# Day 1: ServiceLocator
git checkout -b feature/vertical-slice-week1-day1-servicelocator
# ... TDD work ...
git checkout main
git merge feature/vertical-slice-week1-day1-servicelocator --no-ff
npm test  # Post-merge verification

# Day 2: EventBus (new branch from updated main)
git checkout main
git checkout -b feature/vertical-slice-week1-day2-eventbus
# ... TDD work ...
git checkout main
git merge feature/vertical-slice-week1-day2-eventbus --no-ff
npm test  # Post-merge verification

# Day 3: ObjectPool (new branch from updated main)
git checkout main
git checkout -b feature/vertical-slice-week1-day3-objectpool
# ... TDD work ...
git checkout main
git merge feature/vertical-slice-week1-day3-objectpool --no-ff
npm test  # Post-merge verification
```

**Result:** 3 clean merges, main always stable, progress visible

### Bad: Batched Merges

```bash
# Days 1-5: All in one branch
git checkout -b feature/vertical-slice-week1-all-days
# ... Day 1 work ...
# ... Day 2 work ...
# ... Day 3 work ...
# ... Day 4 work ...
# ... Day 5 work ...
# Wait until end of week...
git checkout main
git merge feature/vertical-slice-week1-all-days --no-ff
```

**Problems:**
- Main diverged for 5 days
- Huge merge with 5 slices at once
- Hard to identify what broke if tests fail
- No continuous integration
- Team doesn't see progress until week end

## Multi-Day Vertical Slices

Some slices naturally span multiple days:

**Week 2:**
- Days 1-2: 6DOF Movement Refinement (one coherent feature)
- Days 3-4: Camera Controller (one coherent feature)
- Day 5: Integration Testing (standalone)

**Pattern:**
```bash
# Days 1-2 = ONE slice
git checkout -b feature/vertical-slice-week2-day1-2-6dof-refinement
# Work on Days 1-2 together
git checkout main
git merge feature/vertical-slice-week2-day1-2-6dof-refinement --no-ff

# Days 3-4 = ONE slice
git checkout -b feature/vertical-slice-week2-day3-4-camera-controller
# Work on Days 3-4 together
git checkout main
git merge feature/vertical-slice-week2-day3-4-camera-controller --no-ff

# Day 5 = ONE slice
git checkout -b feature/vertical-slice-week2-day5-integration
# Work on Day 5
git checkout main
git merge feature/vertical-slice-week2-day5-integration --no-ff
```

**Result:** 3 merges for Week 2, each a complete vertical slice

## Integration with TDD Plan

The TDD-Vertical-Slice-Plan.md defines slices:

**Week 1:**
- Day 1-2: Project Setup & TDD Framework → **2 separate slices**
- Day 3-4: Input System → **2 separate slices**
- Day 5: Player Controller → **1 slice**

**Week 2:**
- Day 1-2: 6DOF Movement Refinement → **1 slice** (multi-day)
- Day 3-4: Camera Controller → **1 slice** (multi-day)
- Day 5: Integration Testing → **1 slice**

**Rule of thumb:**
- If plan groups days together (e.g., "Days 1-2: Feature X") → **1 slice**
- If plan separates days (e.g., "Day 1: X, Day 2: Y") → **2 slices**

## Quality Gates Per Slice

Each vertical slice must pass:

- [ ] All tests passing
- [ ] Coverage target met (80%+ overall, 85%+ for slice)
- [ ] TDD cycle complete (RED → GREEN → REFACTOR)
- [ ] Code reviewed (if team process requires)
- [ ] Post-merge tests passing
- [ ] No known critical bugs
- [ ] Feature complete per acceptance criteria

## Continuous Integration Pipeline

Ideal CI/CD setup:

```yaml
# .github/workflows/vertical-slice-merge.yml
on:
  push:
    branches:
      - 'feature/vertical-slice-**'
  pull_request:
    branches:
      - main

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v2
      - run: npm install
      - run: npm test -- --coverage
      - run: npm run lint
```

**Benefits:**
- Every vertical slice tested before merge
- Main protected from broken code
- Coverage tracked per slice

## Summary

**Golden Rules:**
1. **One feature branch per vertical slice**
2. **Merge immediately after GREEN phase**
3. **Always run post-merge tests**
4. **Main branch always stable**
5. **Follow TDD-Vertical-Slice-Plan.md for slice boundaries**

**DO:**
- ✅ Merge small, complete vertical slices
- ✅ Keep main always deployable
- ✅ Run tests after every merge
- ✅ Use descriptive commit messages
- ✅ Follow `--no-ff` merge strategy

**DON'T:**
- ❌ Batch multiple slices into one merge
- ❌ Merge broken tests to main
- ❌ Skip post-merge testing
- ❌ Wait until "end of week" to merge
- ❌ Create long-lived feature branches

This strategy ensures **continuous integration**, **fast feedback**, and **stable main branch** throughout the 6-8 week vertical slice development.
