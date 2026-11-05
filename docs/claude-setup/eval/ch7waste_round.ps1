# The modelling list's items 6 to 9: copies the FBX and maps in, the importer script in, compiles, imports, shoots. Waits at most about 40 minutes for the lock or for Play to end, holding nothing (TEAM 6.11).
param([switch]$ShotsOnly)
$me = -join [char[]](0x5EFA, 0x6A21)
$lockf = 'D:\GameDev\_eval\editor.lock'; $got = $false; $tag = 'Ch7 waste'
for ($i = 0; $i -lt 800; $i++) {
  if (-not (Test-Path $lockf)) {
    Start-Sleep -Milliseconds (Get-Random -Maximum 1500)
    if (-not (Test-Path $lockf)) {
      & D:\GameDev\_eval\guard.ps1 $me | Out-Null
      if ($LASTEXITCODE -eq 0 -and -not (Test-Path $lockf)) {
        [IO.File]::WriteAllText($lockf, "$me $(Get-Date -Format s) $tag", [Text.UTF8Encoding]::new($false)); Start-Sleep 2
        if ((Get-Content $lockf -Raw -Encoding utf8) -match $tag) { $got = $true; break }
      }
    }
  }
  Start-Sleep 3
}
if (-not $got) { "NOT DONE: the editor stayed busy or in Play"; exit 1 }
"taken $(Get-Date -Format s)"
$env:UNITY_PROJECT_PATH = 'D:\GameDev\YellowBrickRoad'
$repo = 'D:\GameDev\YellowBrickRoad'
$dst = "$repo\Assets\_Project\Art\Environment\Ch7"
$src = 'D:\GameDev\_wip\ch7props'
$watch = Start-Job -FilePath 'D:\GameDev\_eval\answer_file_dialog.ps1'
function Back { unity command script eval_file --file D:\GameDev\_eval\save_named.cs; unity command script eval_file --file D:\GameDev\_eval\hand_back.cs }
try {
  Back
  if (-not $ShotsOnly) {
    foreach ($d in 'Waste', 'Tree', 'Wrecks') { New-Item -ItemType Directory -Force "$dst\$d" | Out-Null; Copy-Item "$src\fbx2\$d\*" "$dst\$d" -Force }
    Copy-Item "$src\fbx2\Props\*.fbx" $dst -Force
    Copy-Item "$src\t3\T_TallTree_Leaf.png" "$dst\Tree" -Force
    Copy-Item "$src\dl\bark_willow_02\bark_willow_02_diff_2k.jpg" "$dst\Tree\T_TallTree_Bark_BaseColor.jpg" -Force
    Copy-Item "$src\dl\bark_willow_02\bark_willow_02_nor_gl_2k.jpg" "$dst\Tree\T_TallTree_Bark_Normal.jpg" -Force
    Copy-Item "$src\Ch7PropArt.cs" "$repo\Assets\_Project\Scripts\Editor\Ch7PropArt.cs" -Force
    unity command script eval_file --file D:\GameDev\_eval\refresh.cs
    for ($i = 0; $i -lt 90; $i++) { Start-Sleep 5; $s = unity command script recompile_status 2>&1 | Out-String; if ($s -match 'completed') { break } }
    Start-Sleep 8
    $c = unity command console get 2>&1 | Out-String
    $errs = [regex]::Matches($c, '[^"]*error CS[^"]{0,220}') | Select-Object -First 8 | ForEach-Object Value
    if ($errs) { "COMPILE ERRORS:"; $errs; return }
    "compiled $(Get-Date -Format s)"
    unity command editor invoke_menu --path "YBR/Setup/Chapter 7 Props" --timeout 600
    Start-Sleep 5
    $c = unity command console get 2>&1 | Out-String
    if ($c -notmatch 'Chapter 7 props imported') { "IMPORT DID NOT FINISH"; $c.Substring(0, [Math]::Min(1500, $c.Length)); return }
    "imported $(Get-Date -Format s)"
  }
  unity command script eval_file --file D:\GameDev\_eval\ch7waste_shots.cs --timeout 400
  "shots done $(Get-Date -Format s)"
} finally { Back; Remove-Item $lockf -Force; "released $(Get-Date -Format s)"; Stop-Job $watch -ErrorAction SilentlyContinue; Remove-Job $watch -Force -ErrorAction SilentlyContinue }
