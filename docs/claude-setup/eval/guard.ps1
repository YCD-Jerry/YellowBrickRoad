# Exits with code 3 (and says so) when Unity is in play mode, so callers never recompile or rebuild
# while the user is playing:  & D:\GameDev\_eval\guard.ps1; if ($LASTEXITCODE -ne 0) { return }
# Exits with code 5 while D:\GameDev\_eval\import.lock exists: someone is running
# YBR/Setup/5. Import Characters, which regenerates every character controller, so no scene
# rebuild may run at the same time (2026-10-28: Chapter 4 baked an empty Toto controller).
# A lock older than 30 minutes is treated as stale and ignored.
$env:UNITY_PROJECT_PATH = "D:\GameDev\YellowBrickRoad"
$lock = "D:\GameDev\_eval\import.lock"
if (Test-Path $lock) {
    $age = (Get-Date) - (Get-Item $lock).LastWriteTime
    if ($age.TotalMinutes -lt 30) {
        Write-Output ("IMPORT CHARACTERS IS RUNNING (" + (Get-Content $lock -Raw).Trim() + ") - not touching it")
        exit 5
    }
}
$r = unity command script eval_file --file D:\GameDev\_eval\playing.cs 2>&1 | Out-String
if ($r -match 'playing=True') {
    Write-Output "UNITY IS IN PLAY MODE - not touching it"
    exit 3
}
if ($r -notmatch 'playing=False') {
    Write-Output "Could not read Unity's play state - not touching it"
    exit 4
}
exit 0
