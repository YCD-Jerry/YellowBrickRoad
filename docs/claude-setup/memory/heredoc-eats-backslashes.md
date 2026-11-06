---
name: heredoc-eats-backslashes
description: "Git Bash heredocs (even quoted 'EOF') turn \\\\ into \\ ; write any file holding backslash escapes (C# \"\\n\", Python \"\\\\n\", Windows paths) with the Write tool"
metadata:
  node_type: memory
  type: feedback
  originSessionId: 621df456-172a-4db7-98f2-036233dfa999
  modified: 2026-11-06T00:16:05.034Z
---

In this machine's Git Bash, a heredoc (`cat > f <<'EOF'`, `python - <<'EOF'`) collapsed `"\\n"` to `"\n"`. A Python patch then wrote real newlines into C# string literals, and `ch8glinda_shots.cs` (and its repo copy) carried three literals cut in two, a compile error, found 2026-11-06.

**Why:** an eval that fails to compile can read as "done" in a long background round (see [[job-checks-can-fail-silently]]).

**How to apply:** write scripts, evals and patch files with the Write tool, not with heredocs, whenever they contain a backslash. Inside Python, `chr(92)` is a safe way to build one. After writing, check a C# eval for lines with an odd number of quotes.
