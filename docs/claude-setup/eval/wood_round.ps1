# The raft, the dead tree, the stump: take the editor, bring the FBX and textures in, set the normal maps' import, hand back.
$lockf='D:\GameDev\_eval\editor.lock'; $got=$false; $tag='wood round'
for ($i=0;$i -lt 800;$i++){
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 建模 | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "建模 $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
        if ((Get-Content $lockf -Raw -Encoding utf8) -match $tag) { $got=$true; break }
      }
    }
  }
  Start-Sleep 3
}
if (-not $got) { "still locked: $(Get-Content $lockf -Encoding utf8)"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
try {
  $art='D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Environment'
  $w='D:\GameDev\_wip\wood'
  Copy-Item "$w\fbx\SM_Raft.fbx","$w\T_Raft_BaseColor.png","$w\T_Raft_Normal.png" "$art\Ch5" -Force
  Copy-Item "$w\fbx\SM_DeadTree.fbx","$w\fbx\SM_DeadTreeStump.fbx","$w\T_DeadTree_BaseColor.png","$w\T_DeadTree_Normal.png","$w\T_DeadTreeStump_BaseColor.png","$w\T_DeadTreeStump_Normal.png" "$art\Ch4" -Force
  unity command script eval_file --file D:\GameDev\_eval\refresh.cs
  for ($i=0;$i -lt 90;$i++){ Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
  Start-Sleep 5
  unity command script eval_file --file D:\GameDev\_eval\wood_import.cs
} finally {
  unity command script eval_file --file D:\GameDev\_eval\save_named.cs
  unity command script eval_file --file D:\GameDev\_eval\hand_back.cs
  Remove-Item $lockf -Force; "released $(Get-Date -Format s)"
}
