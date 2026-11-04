---
name: flat-cyan-is-async-shader
description: "Flat cyan in an edit-mode shot means a shader variant not compiled yet, not a broken shader; turn off async compilation while shooting"
metadata:
  node_type: memory
  type: reference
  originSessionId: 621df456-172a-4db7-98f2-036233dfa999
  modified: 2026-11-04T17:04:36.366Z
---

In an edit-mode camera render, objects in flat cyan are Unity's placeholder for a shader variant still compiling asynchronously. It shows on the first render after a shader change, or for variants not used before (2026-11-05: a whole city went cyan and looked like 100% fog; the shader was fine, and a probe render moments later was normal).

**How to apply:** in shot evals set `UnityEditor.ShaderUtil.allowAsyncCompilation = false` before rendering and restore it in `finally` (see `D:\GameDev\_eval\ec2_shots.cs`). Don't start debugging a shader on the evidence of one cyan shot.
