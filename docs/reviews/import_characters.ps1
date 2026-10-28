# YBR/Setup/5. Import Characters behind D:\GameDev\_eval\import.lock (TEAM §9, 2026-10-28): only the art-pipeline
# session imports; the lock makes guard.ps1 return 5 so other sessions' rebuilds wait. Usage: import_characters.ps1 "why"
param([string]$Why = "import")
$env:UNITY_PROJECT_PATH = "D:\GameDev\YellowBrickRoad"
$lock = "D:\GameDev\_eval\import.lock"
& D:\GameDev\_eval\guard.ps1 | Out-Null
if ($LASTEXITCODE -ne 0) { "guard said $LASTEXITCODE (playing or locked); not importing"; exit $LASTEXITCODE }
"美术流水线 $(Get-Date -Format s): Import Characters — $Why" | Set-Content -Encoding utf8 $lock
try { unity command editor invoke_menu --path "YBR/Setup/5. Import Characters" --timeout 900 }
finally { Remove-Item $lock -ErrorAction SilentlyContinue }
