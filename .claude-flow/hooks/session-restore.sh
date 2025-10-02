#!/bin/bash
# Post-Compaction Verification Hook
# Automatically executed when Claude Flow restores a session

echo "🔍 POST-COMPACTION VERIFICATION STARTED"
echo "========================================"
echo ""

# Check if this is actually a compacted session restoration
# (You can add more sophisticated detection here)

echo "📋 MANDATORY VERIFICATION CHECKLIST:"
echo ""
echo "Claude MUST execute these steps BEFORE any work:"
echo ""
echo "1. ✅ Read docs/Post-Compaction-Verification.md"
echo "2. ✅ Read docs/TDD-Vertical-Slice-Plan.md"
echo "3. ✅ Read .hive-mind/current-slice.json"
echo "4. ✅ Read docs/Vertical-Slice-Branching-Strategy.md"
echo "5. ✅ Run: git status"
echo "6. ✅ Run: git branch"
echo "7. ✅ Run: git log --oneline -10"
echo ""
echo "📊 VALIDATION REQUIRED:"
echo "- Verify week/day counts match plan"
echo "- Verify completed slices in git"
echo "- Verify current branch is correct"
echo "- Flag ANY discrepancies to user"
echo ""
echo "⚠️  BEFORE PROCEEDING:"
echo "Claude must ASK USER: 'Should I proceed with [verified next task]?'"
echo ""
echo "❌ DO NOT assume summary is complete"
echo "❌ DO NOT proceed without user confirmation"
echo ""
echo "🎯 This hook reminds Claude to execute post-compaction verification."
echo "   User: If Claude skips this, say 'Execute post-compaction protocol'"
echo ""
echo "========================================"
echo "✅ Session restore hook complete"
