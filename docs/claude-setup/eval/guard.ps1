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
# Exits with code 6 while D:\GameDev\_eval\editor.lock (under 20 minutes old) names another session:
# one session rebuilds at a time (2026-10-31: queued rebuilds firing together froze the editor).
# Pass your own session name as the first argument so your own lock does not stop you.
$elock = "D:\GameDev\_eval\editor.lock"
if (Test-Path $elock) {
    $eage = (Get-Date) - (Get-Item $elock).LastWriteTime
    $owner = (Get-Content $elock -Raw -Encoding UTF8).Trim()
    if ($eage.TotalMinutes -lt 20 -and -not ($args.Count -gt 0 -and $owner.StartsWith($args[0]))) {
        Write-Output ("EDITOR IS BUSY (" + $owner + ") - wait")
        exit 6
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
