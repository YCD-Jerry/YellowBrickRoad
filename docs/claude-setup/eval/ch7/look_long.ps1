param([string]$File)
$lockf='D:\GameDev\_eval\editor.lock'; $tag='ch7 look'; $got=$false
for ($i=0;$i -lt 800;$i++){ if (-not (Test-Path $lockf)) { & D:\GameDev\_eval\guard.ps1 第七章 | Out-Null; if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) { [IO.File]::WriteAllText($lockf, "第七章 $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); $got=$true; break } }; Start-Sleep 3 }
if (-not $got) { 'still locked'; exit 1 }
$env:UNITY_PROJECT_PATH='D:\GameDev\YellowBrickRoad'
try { unity command script eval_file --file $File --timeout 600 } finally { unity command script eval_file --file D:\GameDev\_eval\hand_back.cs; Remove-Item $lockf -Force; 'released' }
