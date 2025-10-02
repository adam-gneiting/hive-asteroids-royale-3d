# Post-Compaction Verification Hook

## Overview
This project uses Claude Flow hooks to automatically trigger post-compaction verification when a session is restored.

## Hook Location
`.claude-flow/hooks/session-restore.sh`

## Configuration
`.claude-flow/settings.json`

## How It Works

### Automatic Trigger
When Claude Code resumes a compacted conversation, it should execute:
```bash
npx claude-flow@alpha hooks session-restore --session-id "swarm-current"
```

This displays a verification checklist that reminds Claude to:
1. Read all planning documents
2. Verify project state against git
3. Flag discrepancies to user
4. Ask for confirmation before proceeding

### Manual Trigger
If Claude doesn't automatically execute the hook, user can say:
```
Execute: npx claude-flow@alpha hooks session-restore --session-id "swarm-current"
```

## What the Hook Does

The `session-restore.sh` script:
- ✅ Displays mandatory verification checklist
- ✅ Lists all documents Claude must read
- ✅ Lists all commands Claude must run
- ✅ Reminds Claude to verify against ground truth
- ✅ Reminds Claude to ask user for confirmation

## Integration with CLAUDE.md

The hook is referenced at the top of `CLAUDE.md` as Step 0 of the post-compaction verification protocol.

## Testing the Hook

```bash
# Test the hook manually
npx claude-flow@alpha hooks session-restore --session-id "test"

# Expected output: Verification checklist displayed
```

## User Instructions

After a conversation is compacted and resumed:

1. **Check if Claude executed the hook**: Look for verification checklist output
2. **If not executed**: Say "Execute session-restore hook"
3. **Verify Claude reads documents**: Claude should read all planning docs in first message
4. **Confirm before work**: Claude should ask "Should I proceed with [task]?"

## Why This Matters

**Previous incident**: Compaction lost Week 1 Day 5. User had to manually catch it.

**Prevention**: This hook automates the reminder so Claude always knows to verify after compaction.

## Maintenance

If you need to update the verification steps:
1. Edit `.claude-flow/hooks/session-restore.sh`
2. Update `.claude-flow/settings.json` if needed
3. Update `CLAUDE.md` to match
4. Keep `docs/Post-Compaction-Verification.md` in sync

## Troubleshooting

**Hook not executing?**
- Check `.claude-flow/hooks/session-restore.sh` exists and is executable
- Check `.claude-flow/settings.json` has hook enabled
- Manually trigger: `npx claude-flow@alpha hooks session-restore --session-id "current"`

**Claude still skipping verification?**
- Remind Claude: "Execute post-compaction verification protocol from CLAUDE.md"
- Point Claude to this file: "Read docs/Post-Compaction-Hook-Setup.md"
