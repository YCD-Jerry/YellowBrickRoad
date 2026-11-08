# Ch7PropArt: the newest into Scripts/Editor, the stray copy out of Scripts/Narrative. Waits for the editor holding nothing; holds the lock only for this.
$lockf='D:\GameDev\_eval\editor.lock'; $got=$false; $tag='ch7 propart'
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
if (-not $got) { "still locked"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
$s='D:\GameDev\YellowBrickRoad\Assets\_Project\Scripts'
try {
  Copy-Item 'D:\GameDev\_wip\ch7\Ch7PropArt.cs' "$s\Editor\Ch7PropArt.cs" -Force
  Remove-Item "$s\Narrative\Ch7PropArt.cs","$s\Narrative\Ch7PropArt.cs.meta" -Force
  unity command console clear
  unity command script eval_file --file D:\GameDev\_eval\refresh.cs
  for ($i=0;$i -lt 90;$i++){ Start-Sleep 5; $t = unity command script recompile_status 2>&1 | Out-String; if ($t -match 'completed') { break } }
  Start-Sleep 8
  $state=''
  for ($i=0;$i -lt 40;$i++){ $state = unity command script eval_file --file D:\GameDev\_wip\compile_state_ch7.cs 2>&1 | Out-String; if ($state -match 'compiling=False') { break }; Start-Sleep 5 }
  "state: " + ([regex]::Match($state,'failed=\w+ compiling=\w+').Value)
  $c = unity command console get 2>&1 | Out-String
  [regex]::Matches($c,'[^"]*error CS[^"]{0,260}') | Select-Object -First 12 | ForEach-Object Value
  "CS0436 Ch7PropArt: " + ([regex]::Matches($c,'CS0436[^"]{0,120}Ch7PropArt').Count)
} finally {
  unity command script eval_file --file D:\GameDev\_eval\hand_back.cs
  Remove-Item $lockf -Force; "released $(Get-Date -Format s)"
}
