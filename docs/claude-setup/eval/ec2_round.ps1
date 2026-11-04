# The Emerald City's rebuild, a round: take the editor, bring the new FBX in, rebuild Chapter 6, take shots, hand back.
# Waits at most 40 minutes for the lock, holding nothing; holds the lock 25 minutes at most (TEAM 6.11).
param([switch]$NoBuild, [switch]$Probes, [string]$Shots = 'D:\GameDev\_eval\ec2_shots2.cs', [string]$Before = '')
$lockf='D:\GameDev\_eval\editor.lock'; $got=$false; $tag='EC2 round'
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
$deadline=(Get-Date).AddMinutes(25)
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Release { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs; Remove-Item $lockf -Force; "released $(Get-Date -Format s)" }
try {
  if ($Before) { uv run --no-project python $Before; if ($LASTEXITCODE -ne 0) { "BEFORE FAILED"; return } }
  $art='D:\GameDev\YellowBrickRoad\Assets\_Project\Art\Environment\Ch6\City'
  New-Item -ItemType Directory -Force $art | Out-Null
  # Only what changed: Unity keeps some files mapped, and copying over one of those fails (error 1224).
  Get-ChildItem 'D:\GameDev\_wip\ec2\City' -File | ForEach-Object {
    $to = Join-Path $art $_.Name; $old = Get-Item $to -ErrorAction SilentlyContinue
    if (-not $old -or $old.Length -ne $_.Length -or $old.LastWriteTime -ne $_.LastWriteTime) {
      for ($t=0;$t -lt 6;$t++){ try { Copy-Item $_.FullName $to -Force -ErrorAction Stop; break } catch { if ($t -eq 5) { "COPY FAILED $($_.Exception.Message)" }; Start-Sleep 10 } }
    }
  }
  # Parts the kit no longer makes go too, with their metas, so an old tower can't linger in the build.
  Get-ChildItem $art -File | Where-Object { $_.Extension -ne '.meta' -and -not (Test-Path (Join-Path 'D:\GameDev\_wip\ec2\City' $_.Name)) } | ForEach-Object { "removed $($_.Name)"; Remove-Item $_.FullName -Force; Remove-Item "$($_.FullName).meta" -Force -ErrorAction SilentlyContinue }
  unity command script eval_file --file D:\GameDev\_eval\refresh.cs
  for ($i=0;$i -lt 90;$i++){ Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
  Start-Sleep 8
  $c = unity command console get 2>&1 | Out-String
  $errs = [regex]::Matches($c,'[^"]*error CS[^"]{0,220}|Shader error[^"]{0,220}') | Select-Object -First 8 | ForEach-Object Value
  if ($errs) { "COMPILE ERRORS:"; $errs; return }
  "compiled $(Get-Date -Format s)"
  if ($Probes) { [IO.File]::WriteAllText('D:\GameDev\YellowBrickRoad\Temp\ybr_rebake_probes', 'x') }
  if (-not $NoBuild) {
    if ((Get-Date) -gt $deadline) { "out of time before the build"; return }
    unity command editor invoke_menu --path "YBR/Build/Chapter 6 (The Emerald City)" --timeout 900
    $c = unity command console get 2>&1 | Out-String
    [regex]::Matches($c,'\[YBR\][^"]{0,500}') | Select-Object -Last 6 | ForEach-Object Value
    if ($c -notmatch 'Built Assets/_Project/Scenes/Ch6') { "NO [YBR] Built LINE - the build may have thrown"; [regex]::Matches($c,'[^"]*(Exception|NullReference)[^"]{0,300}') | Select-Object -First 4 | ForEach-Object Value; return }
  }
  if ((Get-Date) -gt $deadline) { "out of time before the shots"; return }
  unity command script eval_file --file $Shots
} finally { Release; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
