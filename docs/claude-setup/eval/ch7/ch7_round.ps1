# Chapter 7, a round: wait for the editor holding nothing (40 min at most), bring the staged files in together, compile, import the tables if asked, rebuild, step the fight, hand back.
# Holds the lock 25 minutes at most (TEAM 6.11). Stops at the first compile error or a build with no [YBR] Built line.
param([switch]$Import, [switch]$NoBuild, [switch]$NoCheck)
$lockf='D:\GameDev\_eval\editor.lock'; $got=$false; $tag='ch7 round'
for ($i=0;$i -lt 800;$i++){
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 第七章 | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "第七章 $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
        if ((Get-Content $lockf -Raw -Encoding utf8) -match $tag) { $got=$true; break }
      }
    }
  }
  Start-Sleep 3
}
if (-not $got) { "still locked: $(Get-Content $lockf -Encoding utf8)"; exit 1 }
"taken $(Get-Date -Format s)"
$deadline=(Get-Date).AddMinutes(25)
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Release { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs; Remove-Item $lockf -Force; "released $(Get-Date -Format s)" }
try {
  $root='D:\GameDev\YellowBrickRoad\Assets\_Project'
  function Home($name) { if ($name -eq 'BagPage.cs') { "$root\Scripts\UI" } elseif ($name -eq 'BattleBag.cs') { "$root\Scripts\Gameplay" } elseif ($name -like 'Ch7Builder*' -or $name -eq 'Ch7Checks.cs' -or $name -eq 'Ch7PropArt.cs') { "$root\Scripts\Editor" } elseif ($name -in 'BattleHearts.cs','WitchBoss.cs','DorothyCap.cs') { "$root\Scripts\Gameplay" } else { "$root\Scripts\Narrative" } }
  $moved = Get-ChildItem 'D:\GameDev\_wip\ch7\*.cs' | ForEach-Object Name
  # Only what changed: overwriting an unchanged file Unity has mapped fails ("user-mapped section open") and stopped two rounds.
  foreach ($name in $moved) { if ($name -ne 'compile_state.cs') { $to = Join-Path (Home $name) $name; if (-not (Test-Path $to) -or (Get-FileHash "D:\GameDev\_wip\ch7\$name").Hash -ne (Get-FileHash $to).Hash) { Copy-Item "D:\GameDev\_wip\ch7\$name" $to -Force } } }
  unity command console clear
  unity command script eval_file --file D:\GameDev\_eval\refresh.cs
  for ($i=0;$i -lt 90;$i++){ Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
  Start-Sleep 8
  $c = unity command console get 2>&1 | Out-String
  $errs = [regex]::Matches($c,'[^"]*error CS[^"]{0,260}') | Select-Object -First 12 | ForEach-Object Value
  # Compiling, or the domain reloading: the eval times out or says so. Wait it out; only a settled answer counts.
  $state = ''
  for ($i=0;$i -lt 40;$i++){
    $state = unity command script eval_file --file D:\GameDev\_wip\compile_state_ch7.cs 2>&1 | Out-String
    if ($state -match 'compiling=False') { break }
    Start-Sleep 5
  }
  $c = unity command console get 2>&1 | Out-String
  $errs = [regex]::Matches($c,'[^"]*error CS[^"]{0,260}') | Select-Object -First 12 | ForEach-Object Value
  "state: " + ([regex]::Match($state,'failed=\w+ compiling=\w+').Value)
  if ($state -notmatch 'failed=False compiling=False') {
    "COMPILE ERRORS:"; $errs
    # Nobody else's compile waits on ours: our scripts go back out of the project at once.
    Push-Location 'D:\GameDev\YellowBrickRoad'
    foreach ($name in $moved) {
      if ($name -eq 'compile_state.cs') { continue }
      $file = Join-Path (Home $name) $name
      $rel = $file.Substring('D:\GameDev\YellowBrickRoad\'.Length).Replace('\','/')
      git cat-file -e "HEAD:$rel" 2>$null
      if ($LASTEXITCODE -eq 0) { git checkout HEAD -- $rel } else { Remove-Item "$file*" -Force -ErrorAction SilentlyContinue }
    }
    Pop-Location
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    return
  }
  "compiled $(Get-Date -Format s)"
  if ($Import) {
    unity command editor invoke_menu --path "YBR/Setup/3. Import Localization Tables" --timeout 300
    $c = unity command console get 2>&1 | Out-String
    if ($c -notmatch 'Localization tables imported') { "NO IMPORT LINE"; return }
    "tables imported"
  }
  if (-not $NoBuild) {
    if ((Get-Date) -gt $deadline) { "out of time before the build"; return }
    unity command editor invoke_menu --path "YBR/Build/Chapter 7" --timeout 600
    $c = unity command console get 2>&1 | Out-String
    [regex]::Matches($c,'\[YBR\][^"]{0,300}') | Select-Object -Last 4 | ForEach-Object Value
    if ($c -notmatch 'Built Assets/_Project/Scenes/Ch7') { "NO [YBR] Built LINE - the build may have thrown"; [regex]::Matches($c,'[^"]*(Exception|NullReference)[^"]{0,400}') | Select-Object -First 4 | ForEach-Object Value; return }
  }
  if ((Get-Date) -gt $deadline) { "out of time before the steps"; return }
  if (Test-Path D:\GameDev\_wip\ch7_extra.cs) { unity command script eval_file --file D:\GameDev\_wip\ch7_extra.cs }
  if (-not $NoCheck) {
    unity command editor invoke_menu --path "YBR/Check/Chapter 7 Wolves" --timeout 300
    Get-Content 'D:\GameDev\YellowBrickRoad\docs\reviews\ch7-wolves-20261105\sim.txt' -Encoding utf8
    $c = unity command console get 2>&1 | Out-String
    [regex]::Matches($c,'[^"]*(Exception|NullReference)[^"]{0,400}') | Select-Object -First 4 | ForEach-Object Value
  }
} finally { Release; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
