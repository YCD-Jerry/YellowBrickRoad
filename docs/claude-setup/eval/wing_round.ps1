# The Winged Monkey's wing bones: WingBeat.cs, the rebuilt SK_WingedMonkey.fbx, the King's refitted chain and ruff; compiles, shoots. The character's import settings are the art pipeline's (Import Characters); this only puts the files in. Waits at most about 40 minutes for the lock or for Play to end, holding nothing (TEAM 6.11).
param([switch]$ShotsOnly)
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false; $tag = 'Wings'
for ($i = 0; $i -lt 800; $i++) {
  if (-not (Test-Path $lockf) -and -not (Test-Path 'D:\GameDev\_eval\import.lock')) {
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
if (-not $got) { "NOT DONE: the editor stayed busy or in Play"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$repo = 'D:\GameDev\YellowBrickRoad'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Back { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs }
try {
  Back
  if (-not $ShotsOnly) {
    Copy-Item 'D:\GameDev\_wip\ch7props\WingBeat.cs' "$repo\Assets\_Project\Scripts\Gameplay\WingBeat.cs" -Force
    Copy-Item 'D:\GameDev\_wip\ch7props\wing\out\SK_WingedMonkey.fbx' "$repo\Assets\_Project\Art\Characters\WingedMonkey\SK_WingedMonkey.fbx" -Force
    Copy-Item 'D:\GameDev\_wip\ch7props\kfbx\*.fbx' "$repo\Assets\_Project\Art\Environment\Ch7" -Force
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    for ($i = 0; $i -lt 90; $i++) { Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
    Start-Sleep 8
    $c = unity command console get 2>&1 | Out-String
    $errs = [regex]::Matches($c, '[^"]*error CS[^"]{0,220}') | Select-Object -First 8 | ForEach-Object Value
    if ($errs) { "COMPILE ERRORS:"; $errs; return }
    "compiled $(Get-Date -Format s)"
    $warn = [regex]::Matches($c, '[^"]*(WingedMonkey|Avatar|avatar)[^"]{0,220}') | Select-Object -First 6 | ForEach-Object Value
    if ($warn) { "CONSOLE about the model:"; $warn }
  }
  unity command script eval_file --file D:\GameDev\_eval\wing_shots.cs --timeout 300
  "shots done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
