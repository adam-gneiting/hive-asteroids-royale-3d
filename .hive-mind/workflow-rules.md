# Hive-Mind Workflow Rules

## TDD Vertical Slice Branching Strategy

**CRITICAL: This must be followed for ALL vertical slice development**

### Branch Strategy

1. **Feature Branch per Vertical Slice**
   - Each vertical slice gets its own feature branch
   - Branch naming: `feature/vertical-slice-<week-number>-<description>`
   - Example: `feature/vertical-slice-week1-core-infrastructure`

2. **TDD Workflow on Feature Branch**
   - All development happens on the feature branch
   - Red-Green-Refactor cycle on feature branch
   - Tests MUST be written first
   - All tests MUST pass before commit
   - **Work is NOT complete until committed to git**
   - All tests MUST pass before merge

3. **Merge Requirements**
   - ✅ All tests passing on feature branch
   - ✅ Code coverage targets met
   - ✅ Performance benchmarks met
   - ✅ Code reviewed (if team > 1)
   - ✅ No merge conflicts with main
   - ✅ Clean commit history
   - ✅ **Tests MUST pass after merge to main** (validates merge success)

4. **Merge Process**
   ```bash
   # On feature branch - verify all tests pass
   npm test

   # Merge to main only if all tests pass
   git checkout main
   git merge feature/vertical-slice-<name> --no-ff

   # CRITICAL: Run tests again after merge to verify success
   npm test

   # Only push if tests pass after merge
   git push origin main

   # Delete feature branch after successful merge
   git branch -d feature/vertical-slice-<name>
   ```

5. **Post-Merge Verification (CRITICAL)**
   - ✅ Tests MUST pass after merge to main
   - ✅ This verifies the merge was successful
   - ✅ DO NOT push to origin until post-merge tests pass
   - ✅ If tests fail after merge, abort and investigate conflicts

### Vertical Slice Branches (Planned)

From TDD-Vertical-Slice-Plan.md:

- `feature/vertical-slice-week1-core-infrastructure`
- `feature/vertical-slice-week2-player-movement`
- `feature/vertical-slice-week3-seamless-space`
- `feature/vertical-slice-week4-portal-system`
- `feature/vertical-slice-week5-network-sync`
- `feature/vertical-slice-week6-combat-asteroids`
- `feature/vertical-slice-week7-mobile-optimization`
- `feature/vertical-slice-week8-integration-demo`

### Quality Gates (Per Branch)

Each feature branch must meet these criteria before merge:

**Week 1-2:**
- Unit tests: 80%+ coverage
- All tests passing
- No runtime errors

**Week 3-4:**
- Unit tests: 80%+ coverage
- Integration tests: 60%+ coverage
- Performance: 60 FPS on test device

**Week 5-6:**
- Unit tests: 85%+ coverage
- Integration tests: 70%+ coverage
- Network tests: 90%+ coverage (critical path)
- Bandwidth: <100kbps

**Week 7-8:**
- Unit tests: 85%+ coverage
- Integration tests: 80%+ coverage
- Performance tests: All targets met
- Mobile optimization: Battery/thermal targets met

### TDD Development Cycle (CRITICAL)

**Red-Green-Refactor with Commits:**

1. **RED Phase**
   - Write failing test first
   - Run tests to verify failure
   - DO NOT commit failing tests

2. **GREEN Phase**
   - Write minimal code to pass test
   - Run tests to verify pass
   - **Commit immediately when tests pass**
   - Work is NOT complete until committed

3. **REFACTOR Phase**
   - Improve code quality/design
   - Run tests after each change
   - **Commit after each refactor** if tests pass
   - Small, focused commits preferred

### Hive Initialization Checklist

When starting a new vertical slice:

1. ✅ Create feature branch from main
2. ✅ Update .hive-mind/current-slice.json with branch info
3. ✅ Initialize test infrastructure for slice
4. ✅ Commit infrastructure setup
5. ✅ Communicate branch name to all hive agents
6. ✅ Begin TDD Red-Green-Refactor cycle
7. ✅ Verify tests pass before ANY commit
8. ✅ **Commit immediately after tests pass** (work not complete until committed)
9. ✅ Merge to main only when ALL quality gates met
10. ✅ **Run tests after merge to validate merge success**
11. ✅ Only push to origin after post-merge tests pass

---

**Last Updated:** 2025-10-01 (Commit Requirements Added)
**Enforced By:** Hive Collective Memory System
**Status:** ACTIVE - Must be followed for all development
