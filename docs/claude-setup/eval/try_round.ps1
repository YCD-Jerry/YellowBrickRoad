# The modelling session: runs one look-only eval (no files into Assets) under the editor lock, then hands the editor back.
# Waits at most about 40 minutes for the lock or for Play to end, holding nothing (TEAM 6.11).
param([Parameter(Mandatory = $true)][string]$Eval, [string]$Tag = 'look only')
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false
for ($i = 0; $i -lt 800; $i++) {
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 $me | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "$me $(Get-Date -Format s) $Tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
        if ((Get-Content $lockf -Raw -Encoding utf8) -match [regex]::Escape($Tag)) { $got = $true; break }
      }
    }
  }
  Start-Sleep 3
}
if (-not $got) { "NOT DONE: the editor stayed busy, importing or in Play"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Back { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs }
try {
  Back
  unity command script eval_file --file $Eval --timeout 900
  "eval done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
