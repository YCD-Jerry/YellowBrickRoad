# N-175 temporary bare-head Dorothy: copies the two FBX, the hair texture and M_DorothyHairCap (with their metas) into
# Characters/Dorothy, refreshes, checks bones, bind poses and the material, works out the Golden Cap mount and shoots her head in
# Chapter 8's daylight. No Import Characters (the import.lock is 美术流水线's): plain asset import with the metas given.
# -ShotsOnly: just the shots. Waits at most about 40 minutes for the lock or for Play to end, holding nothing (TEAM 6.11).
param([switch]$ShotsOnly)
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false; $tag = 'Dorothy bare head'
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
$dst = 'D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Characters\Dorothy'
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
    Copy-Item D:\GameDev\_wip\dorothy_hat\deliver\* $dst -Recurse -Force
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    Start-Sleep 15
    if (-not (Settle)) { "EDITOR NEVER SETTLED"; return }
    "imported $(Get-Date -Format s)"
    unity command script eval_file --file D:\GameDev\_eval\barehead_check.cs --timeout 300
  }
  unity command script eval_file --file D:\GameDev\_eval\barehead_shots.cs --timeout 600
  "shots done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
