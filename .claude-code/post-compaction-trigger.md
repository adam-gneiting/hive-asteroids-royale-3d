# Post-Compaction Verification Trigger

## Purpose
This file serves as a visual reminder in the project root that post-compaction verification MUST be done.

## When You See This File
If you (Claude) are reading this file, it means:
1. A conversation was compacted and resumed
2. You need to execute the Post-Compaction Verification Protocol
3. This is in CLAUDE.md at the very top

## Immediate Action Required
Execute these commands in a SINGLE message:

```
Read "docs/Post-Compaction-Verification.md"
Read "docs/TDD-Vertical-Slice-Plan.md"
Read ".hive-mind/current-slice.json"
Read "docs/Vertical-Slice-Branching-Strategy.md"
Bash "git status"
Bash "git branch"
Bash "git log --oneline -10"
```

Then verify summary against reality and ASK USER before proceeding.

## User Instructions
If Claude does NOT automatically execute post-compaction verification after a resumed conversation, please remind Claude by saying:

"Execute the post-compaction verification protocol from CLAUDE.md"
