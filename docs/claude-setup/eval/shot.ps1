param([string]$Name = "shot")
# Captures the Unity game view through the Pipeline CLI and saves it as a PNG.
$u = "$env:LOCALAPPDATA\Unity\bin\unity.exe"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$env:UNITY_NO_BANNER = '1'
$json = cmd /c "`"$u`" command capture game_view --json 2>&1" | Out-String
$start = $json.IndexOf('{')
$obj = $json.Substring($start) | ConvertFrom-Json
$b64 = $obj.data.result.base64
if (-not $b64) { Write-Output "capture failed: $json"; exit 1 }
$out = "D:\GameDev\_eval\$Name.png"
[IO.File]::WriteAllBytes($out, [Convert]::FromBase64String($b64))
Write-Output $out
