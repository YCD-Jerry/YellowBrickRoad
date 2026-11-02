param([string]$Path, [string]$Id, [string]$Status, [string]$Review)
# Sets the status and Claude review of one task section in ART_QUEUE.md.
$lines = [IO.File]::ReadAllLines($Path, [Text.Encoding]::UTF8)
$inSection = $false
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match '^## \[') { $inSection = $lines[$i].StartsWith("## [$Id]") }
    if (-not $inSection) { continue }
    if ($Status -and $lines[$i] -match '^- 状态：') { $lines[$i] = "- 状态：$Status" }
    if ($lines[$i] -match '^- Claude 审核：') { $lines[$i] = "- Claude 审核：$Review"; break }
}
[IO.File]::WriteAllLines($Path, $lines, (New-Object Text.UTF8Encoding $false))
