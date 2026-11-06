# Chapter 8's models, second round: copies the FBX and maps in, the importer and BalloonFill in, compiles, waits until the editor has
# really finished reloading (the first round called the menu too soon), imports, shoots the balloon and Kansas. Waits at most about 40
# minutes for the lock or for Play to end, holding nothing (TEAM 6.11).
param([switch]$ShotsOnly)
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false; $tag = 'Ch8 models 2'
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
if (-not $got) { "NOT DONE: the editor stayed busy or in Play"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$repo = 'D:\GameDev\YellowBrickRoad'
$dst = "$repo\Assets\_Project\Art\Environment\Ch8"
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Back { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs }
# Settled: three answers in a row, 5 s apart, that the editor is neither compiling nor updating.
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
    New-Item -ItemType Directory -Force $dst | Out-Null
    Copy-Item D:\GameDev\_wip\ch7props\ch8fbx\* $dst -Force
    Copy-Item D:\GameDev\_wip\ch7props\Ch8PropArt.cs "$repo\Assets\_Project\Scripts\Editor\Ch8PropArt.cs" -Force
    Copy-Item D:\GameDev\_wip\ch7props\BalloonFill.cs "$repo\Assets\_Project\Scripts\Gameplay\BalloonFill.cs" -Force
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    Start-Sleep 20
    if (-not (Settle)) { "EDITOR NEVER SETTLED"; return }
    $c = unity command console get 2>&1 | Out-String
    $errs = [regex]::Matches($c, '[^"]*error CS[^"]{0,220}') | Select-Object -First 8 | ForEach-Object Value
    if ($errs) { "COMPILE ERRORS:"; $errs; return }
    $p = unity command script eval_file --file D:\GameDev\_eval\ch8_probe.cs 2>&1 | Out-String
    if ($p -notmatch 'Ch8PropArt=True') { "NOT COMPILED IN: $p"; return }
    "compiled $(Get-Date -Format s)"
    unity command editor invoke_menu --path "YBR/Setup/Chapter 8 Models" --timeout 900
    if (-not (Settle)) { "EDITOR NEVER SETTLED AFTER IMPORT"; return }
    $c = unity command console get 2>&1 | Out-String
    if ($c -notmatch 'Chapter 8 models imported') { "IMPORT DID NOT FINISH"; $c.Substring([Math]::Max(0, $c.Length - 1500)); return }
    "imported $(Get-Date -Format s)"
  }
  unity command script eval_file --file D:\GameDev\_eval\ch8models_shots.cs --timeout 400
  unity command script eval_file --file D:\GameDev\_eval\ch8kansas_shots.cs --timeout 600
  unity command script eval_file --file D:\GameDev\_eval\ch8glinda_shots.cs --timeout 600
  unity command script eval_file --file D:\GameDev\_eval\ch8tricks_shots.cs --timeout 600
  "shots done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
