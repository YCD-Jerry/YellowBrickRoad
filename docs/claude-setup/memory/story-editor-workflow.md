---
name: story-editor-workflow
description: The user edits story text directly in tools/story_editor from now on; keep its console window open; never overwrite their edits; Claude imports and commits
metadata:
  type: feedback
---

From now on the user edits story text in the local editor `tools/story_editor/` (double-click 打开剧情编辑器.bat), which writes straight into `Assets/_Project/Localization/Source/*.tsv`.

User's words (2026-11-03): 「不错，以后我就用这种方式干活，黑框绝对不可以关」. The black console window is the editor's server: Claude never kills it and never tells the user to close it.

**Why:** the user finds many Claude-written lines off and wants to fix them by hand, fast. Other sessions change the same tsv files.

**How to apply:** a tsv line that differs from what a session wrote may be the user's edit: re-read the file from disk before changing it, change only your own keys, never restore a line from an older copy or `git checkout` a tsv. The user's wording wins unless they say otherwise. Their edits are uncommitted until someone commits them: the commander runs `YBR/Setup/3. Import Localization Tables` (behind guard) and commits when they say a batch is done. Requests in `docs/story_notes.tsv` (notes, 想删掉) are theirs to act on through the commander. Related: [[shared-index-commit-by-path]], [[github-is-the-backup]].
