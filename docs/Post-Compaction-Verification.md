# Post-Compaction Verification Protocol

## Purpose
Prevent information loss and ensure conversation summaries accurately reflect project state after context compaction.

## The Problem
When conversations are compacted to save context, the summarization process can:
- **Omit critical details** (tasks, deliverables, requirements)
- **Misrepresent structure** (incorrect groupings, missing items)
- **Lose temporal context** (what was planned vs. completed)
- **Create false assumptions** (treating incomplete summaries as complete truth)

## Golden Rule
**After every compaction: Treat the summary as UNTRUSTED until verified against source of truth.**

---

## Mandatory Post-Compaction Checklist

### Phase 1: Re-Establish Ground Truth (DO THIS FIRST)

**Before making ANY decisions based on compacted summary:**

```bash
# 1. Read ALL authoritative planning documents
Read "docs/TDD-Vertical-Slice-Plan.md"
Read "docs/WorkEstimates.md"
Read "docs/GDD.md"
Read "docs/TechnicalArchitecture.md"
Read ".hive-mind/current-slice.json"

# 2. Read project-specific instructions
Read "CLAUDE.md"
Read "docs/workflow-rules.md" (if exists)
```

**Purpose:** Re-ingest the complete project context that may have been compressed or lost.

### Phase 2: Structural Validation

**Compare summary structure to plan documents:**

- [ ] **Count verification**: Do item counts match? (e.g., "5 days" vs "4 days")
- [ ] **Completeness check**: Are all listed items present in summary?
- [ ] **Boundary verification**: Are groupings correct? (e.g., what belongs to Week 1 vs Week 2)
- [ ] **Status accuracy**: Does claimed completion match actual state?
- [ ] **Dependency chains**: Are prerequisite relationships preserved?

**Red Flags:**
- Summary lists fewer items than plan document
- Grouping boundaries differ (e.g., "Week 1: Days 1-4" when plan shows 1-5)
- Missing deliverables or features
- Completion status conflicts with git history

### Phase 3: State Reconciliation

**Verify actual project state matches summary claims:**

```bash
# Check git history
git log --oneline --all --graph -20
git branch -a

# Check file system
ls -R src/
ls -R tests/

# Check test state
npm test -- --coverage
```

**Verify:**
- [ ] All claimed completed files exist
- [ ] All claimed test suites are present
- [ ] Branch structure matches described workflow
- [ ] Coverage numbers are accurate
- [ ] No claimed features are actually missing

### Phase 4: Gap Analysis

**Identify discrepancies between summary and reality:**

**For each discrepancy found:**
1. **Document it**: Write down what summary says vs what reality shows
2. **Trace the gap**: Was this omitted, misrepresented, or incorrect?
3. **Determine impact**: Does this affect current work? Future work?
4. **Flag to user**: "I notice the summary shows X, but plan/git shows Y. Which is correct?"

**Common Gap Patterns:**
- Items present in plan but missing from summary
- Work claimed complete that isn't in git
- Incorrect phase/week assignments
- Missing dependencies or prerequisites
- Compressed multi-step processes into single steps

### Phase 5: User Confirmation

**ALWAYS ask the user to confirm critical facts if any discrepancy exists:**

**Template Questions:**
- "The summary indicates [X], but the plan document shows [Y]. Can you confirm which is accurate?"
- "I see [N] items in the plan but only [M] in the summary. Should I proceed with all [N] items?"
- "The summary suggests Week [N] is complete, but I don't see [feature] in git. Has this been completed?"

**Never assume:**
- The summary is complete
- Missing items were intentionally excluded
- Structural differences are correct

### Phase 6: Rebuild Context Document

**Create a verified state document:**

```bash
Write "docs/Verified-Project-State.md"
```

**Include:**
- Current phase/week/day (verified against plan)
- Completed items (verified against git)
- Pending items (from plan, not yet in git)
- Active branch and status
- Test coverage (actual numbers from npm test)
- Next steps (from plan document)

This becomes your **working truth** until next compaction.

---

## Specific Verification Patterns

### Pattern 1: Sequential Work Verification
**For any sequential process (days, weeks, phases):**

```bash
# Extract structure from plan
grep -n "Day [0-9]" docs/TDD-Vertical-Slice-Plan.md
grep -n "Week [0-9]" docs/TDD-Vertical-Slice-Plan.md

# Count items
# Compare to summary count
# Flag if counts don't match
```

**Checklist:**
- [ ] First item matches
- [ ] Last item matches
- [ ] Count matches
- [ ] All intermediate items present
- [ ] No gaps in sequence

### Pattern 2: Deliverable Completeness
**For any feature/component list:**

```bash
# List all deliverables from plan
grep "Deliverable:" docs/*.md

# Check each exists
ls src/[component].js
ls tests/[component].test.js

# Flag missing items
```

**Checklist:**
- [ ] Every planned deliverable listed in summary
- [ ] Every summary deliverable exists in filesystem
- [ ] No phantom deliverables (in summary but not plan)

### Pattern 3: Temporal Accuracy
**For any claimed completion:**

```bash
# Check git history for evidence
git log --all --grep="[feature]"
git log --all --oneline | grep -i "[feature]"

# Check current branch state
git status
git diff main

# Verify test evidence
npm test -- --testNamePattern="[feature]"
```

**Checklist:**
- [ ] Commit exists for claimed work
- [ ] Tests exist for claimed implementation
- [ ] Files match claimed state
- [ ] Coverage supports completion claim

### Pattern 4: Dependency Chain Validation
**For any prerequisite relationships:**

```bash
# Check if prerequisites are actually complete
# before proceeding with dependent work
```

**Checklist:**
- [ ] All prerequisites verified complete (not just claimed)
- [ ] Dependencies resolved in correct order
- [ ] No orphaned work (depends on incomplete prerequisites)

---

## Automation Helpers

### Verification Script Template

```bash
#!/bin/bash
# post-compaction-verify.sh

echo "🔍 Post-Compaction Verification"
echo "================================"

# 1. Count check
echo "📊 Checking item counts..."
PLAN_DAYS=$(grep -c "Day [0-9]" docs/TDD-Vertical-Slice-Plan.md)
echo "Plan shows: $PLAN_DAYS days in current section"

# 2. File check
echo "📁 Checking file existence..."
# List expected files from plan
# Check each exists

# 3. Test check
echo "🧪 Running test suite..."
npm test -- --coverage --silent

# 4. Git check
echo "📜 Checking git history..."
git log --oneline -10

echo "✅ Verification complete - review output above"
```

### Quick Verification Commands

```bash
# Count days in week
grep "Day [0-9]:" docs/TDD-Vertical-Slice-Plan.md | wc -l

# List all deliverables
grep -h "Deliverable\|Feature:" docs/*.md | sort

# Check test coverage reality
npm test -- --coverage --silent 2>&1 | grep "All files"

# List completed work
git log --oneline --all --graph -20
```

---

## When to Skip Verification

**Never.** Always verify after compaction.

Even if summary seems accurate, the cost of verification (2-3 minutes) is far less than:
- Implementing wrong features
- Missing critical requirements
- Building on incomplete foundations
- Discovering gaps late in development

---

## Escalation Protocol

**If verification reveals major discrepancies:**

1. **STOP all work immediately**
2. **Document all gaps found** (write them down)
3. **Present findings to user**: "I found [N] discrepancies between summary and plan. Here they are..."
4. **Request clarification**: "Can you help me establish the correct project state?"
5. **Rebuild context** based on user input
6. **Re-verify** before proceeding

**Do NOT:**
- Guess which version is correct
- Proceed with partial information
- Assume "close enough" is acceptable
- Fill in gaps with assumptions

---

## Success Criteria

**Verification is complete when:**

- [ ] All plan documents read and cross-referenced
- [ ] Summary structure matches plan structure exactly
- [ ] All claimed completions verified in git/filesystem
- [ ] All discrepancies flagged and resolved
- [ ] User confirmed any ambiguous points
- [ ] Verified state document created
- [ ] Confident in next steps based on verified facts

**Only then proceed with work.**

---

## Meta-Learning

**After each compaction event:**
1. Document what was lost/misrepresented
2. Identify why (too much compression, ambiguous wording, etc.)
3. Update this protocol with new patterns
4. Share findings with user to improve process

**Remember:** Compaction is a lossy process. Verification recovers the loss.
