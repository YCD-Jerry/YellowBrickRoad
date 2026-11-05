# Chapter 8, a round: wait for the editor holding nothing (40 min at most), bring the staged files in together, compile, import the tables if asked, rebuild, shots, hand back.
# Holds the lock 25 minutes at most (TEAM 6.11). Stops at the first compile error or a build with no [YBR] Built line.
param([switch]$Import, [switch]$NoBuild, [string]$Shots = '')
$lockf='D:\GameDev\_eval\editor.lock'; $got=$false; $tag='ch8 round'
for ($i=0;$i -lt 800;$i++){
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 第八章 | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "第八章 $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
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
  $root='D:\GameDev\YellowBrickRoad\Assets\_Project\Scripts'
  function Home($name) { if ($name -like 'Ch8Builder*') { "$root\Editor" } else { "$root\Narrative" } }
  $moved = Get-ChildItem 'D:\GameDev\_wip\ch8\*.cs' | ForEach-Object Name | Where-Object { $_ -like 'Ch8*' }
  foreach ($name in $moved) { Copy-Item "D:\GameDev\_wip\ch8\$name" (Join-Path (Home $name) $name) -Force }
  $flow = "$root\Core\ChapterFlow.cs"
  $text = [IO.File]::ReadAllText($flow)
  if ($text -match '"Ch7_WickedWitch", ""') { [IO.File]::WriteAllText($flow, $text.Replace('"Ch7_WickedWitch", ""', '"Ch7_WickedWitch", "Ch8_HomeAgain"'), [Text.UTF8Encoding]::new($false)) }
  unity command console clear
  unity command script eval_file --file D:\GameDev\_eval\refresh.cs
  for ($i=0;$i -lt 90;$i++){ Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
  Start-Sleep 8
  $state = ''
  for ($i=0;$i -lt 40;$i++){
    $state = unity command script eval_file --file D:\GameDev\_wip\compile_state_ch7.cs 2>&1 | Out-String
    if ($state -match 'compiling=False') { break }
    Start-Sleep 5
  }
  $c = unity command console get 2>&1 | Out-String
  $errs = [regex]::Matches($c,'[^"]*error CS[^"]{0,260}') | ForEach-Object Value | Select-Object -Unique -First 30
  "state: " + ([regex]::Match($state,'failed=\w+ compiling=\w+').Value)
  if ($state -notmatch 'failed=False compiling=False') {
    "COMPILE ERRORS:"; $errs
    # Nobody else's compile waits on ours: our scripts go back out of the project at once.
    foreach ($name in $moved) {
      $file = Join-Path (Home $name) $name
      Push-Location 'D:\GameDev\YellowBrickRoad'
      $rel = $file.Substring('D:\GameDev\YellowBrickRoad\'.Length).Replace('\','/')
      git cat-file -e "HEAD:$rel" 2>$null
      if ($LASTEXITCODE -eq 0) { git checkout HEAD -- $rel } else { Remove-Item "$file*" -Force -ErrorAction SilentlyContinue }
      Pop-Location
    }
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
    unity command console clear
    unity command editor invoke_menu --path "YBR/Build/Chapter 8" --timeout 900
    $c = unity command console get 2>&1 | Out-String
    [regex]::Matches($c,'\[YBR\][^"]{0,300}') | Select-Object -Last 4 | ForEach-Object Value
    if ($c -notmatch 'Built Assets/_Project/Scenes/Ch8') { "NO [YBR] Built LINE - the build may have thrown"; [regex]::Matches($c,'[^"]*(Exception|NullReference)[^"]{0,500}') | Select-Object -First 4 | ForEach-Object Value; return }
    unity command editor invoke_menu --path "YBR/Build/Main Menu" --timeout 300
    $c = unity command console get 2>&1 | Out-String
    if ($c -notmatch 'Built Assets/_Project/Scenes/MainMenu') { "NO MAIN MENU BUILT LINE" }
  }
  if ($Shots -and (Get-Date) -lt $deadline) { unity command script eval_file --file $Shots }
} finally { Release; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
