# N-195 (the modelling session): copies the castle's west half (SM_CastleWalls_v2, SM_CastleYardWest) and the maze's pieces (SM_MazeWall_2m,
# SM_MazeWall_2m_B, SM_MazeWall_Post, SM_WitchDais, SM_RainBarrel) into Environment/Ch7/Castle, refreshes, remaps their slots
# onto Chapter 7's materials (maze_import.cs), then shoots them in Chapter 7's scene (maze_shots.cs).
# TEAM 6 rule 12: nothing goes into Assets while the user plays (guard exit 3 = wait).
# Waits at most about 40 minutes for the lock or for Play to end, holding nothing (TEAM 6.11). -ShotsOnly: just the shots.
param([switch]$ShotsOnly)
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false; $tag = 'Maze pieces'
for ($i = 0; $i -lt 800; $i++) {
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 $me | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "$me $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
        if ((Get-Content $lockf -Raw -Encoding utf8) -match $tag) { $got = $true; break }
      }
    }
  }
  Start-Sleep 3
}
if (-not $got) { "NOT DONE: the editor stayed busy, importing or in Play"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$dst = 'D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Environment\Ch7\Castle'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Back { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs }
function Settle {
  $ok = 0
  for ($i = 0; $i -lt 120 -and $ok -lt 3; $i++) {
    Start-Sleep 5
    $s = unity command script eval_file --file D:\GameDev\_eval\ch8_probe.cs 2>&1 | Out-String
    if ($s -match 'compiling=False updating=False') { $ok++ } else { $ok = 0 }
  }
  return ($ok -ge 3)
}
try {
  Back
  if (-not $ShotsOnly) {
    & D:\GameDev\_eval\guard.ps1 $me | Out-Null
    if ($LASTEXITCODE -ne 0) { "guard said $LASTEXITCODE just before copying: not copying"; return }
    Copy-Item 'D:\GameDev\_wip\maze\out\SM_CastleWalls_v2.fbx', 'D:\GameDev\_wip\maze\out\SM_CastleYardWest.fbx' $dst -Force
    Copy-Item 'D:\GameDev\_wip\maze\out_maze\*.fbx' $dst -Force
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    Start-Sleep 15
    if (-not (Settle)) { "EDITOR NEVER SETTLED"; return }
    "imported $(Get-Date -Format s)"
    unity command script eval_file --file D:\GameDev\_eval\maze_import.cs --timeout 900
    if (-not (Settle)) { "EDITOR NEVER SETTLED after the import settings"; return }
  }
  unity command script eval_file --file D:\GameDev\_eval\maze_shots.cs --timeout 900
  "shots done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
