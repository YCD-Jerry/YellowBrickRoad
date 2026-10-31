# YBR/Setup/5. Import Characters behind D:\GameDev\_eval\import.lock (TEAM §9, 2026-10-28) and, since TEAM §6 rule 11
# (2026-10-31), the editor lock D:\GameDev\_eval\editor.lock: only the art-pipeline session imports, one session uses
# the editor at a time. Afterwards everything is saved and hand_back.cs opens World and tiles 1-4 (rule 11 as of 04f0402),
# then both locks go.
# Usage: import_characters.ps1 "why"
param([string]$Why = "import")
$env:UNITY_PROJECT_PATH = "D:\GameDev\YellowBrickRoad"
$me = "美术流水线"
$lock = "D:\GameDev\_eval\import.lock"
$elock = "D:\GameDev\_eval\editor.lock"
& D:\GameDev\_eval\guard.ps1 $me | Out-Null
if ($LASTEXITCODE -ne 0) { "guard said $LASTEXITCODE (playing, locked or editor busy); not importing"; exit $LASTEXITCODE }
"$me $(Get-Date -Format s): Import Characters - $Why" | Set-Content -Encoding utf8 $lock
"$me $(Get-Date -Format s): Import Characters - $Why" | Set-Content -Encoding utf8 $elock
try {
    unity command editor invoke_menu --path "YBR/Setup/5. Import Characters" --timeout 900
    unity command script eval_file --file D:\GameDev\_eval\save_all.cs --timeout 120
    unity command script eval_file --file D:\GameDev\_eval\hand_back.cs --timeout 300
}
finally {
    Remove-Item $lock -ErrorAction SilentlyContinue
    Remove-Item $elock -ErrorAction SilentlyContinue
}
