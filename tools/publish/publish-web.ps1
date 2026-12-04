<#
.SYNOPSIS
    Publishes the Unity web build (Builds/Web) to GitHub Pages or itch.io.

.DESCRIPTION
    Build first with the Unity menu YBR/Build/Web Player. This script never builds Unity.

    -Target GhPages  Copies the build into a fresh one-commit repository and force-pushes it to the
                     gh-pages branch of -Remote (default: this repo's origin). The branch keeps no
                     history, so repeated publishes do not pile 50 MB per release into the repo.
    -Target Itch     Zips the build to Builds/itch/ for manual upload. With -Push it also uploads
                     the folder with butler (run "butler login" once beforehand).

    Step-by-step guide in Chinese: docs/publish.md

.EXAMPLE
    .\tools\publish\publish-web.ps1 -Target GhPages -Remote https://github.com/YCD-Jerry/YellowBrickRoad-web.git

.EXAMPLE
    .\tools\publish\publish-web.ps1 -Target Itch -Push -ItchTarget ycd-jerry/yellow-brick-road:html5
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("GhPages", "Itch")]
    [string]$Target,

    [string]$BuildDir,

    # GhPages: repository URL to push to. Defaults to this repo's origin.
    [string]$Remote,
    [string]$Branch = "gh-pages",

    # Itch: butler target, user/game:channel.
    [string]$ItchTarget,
    [switch]$Push,
    [string]$Version,

    # Run every check and stage the files, but do not push or upload.
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
if (-not $BuildDir) { $BuildDir = Join-Path $RepoRoot "Builds\Web" }

function Fail([string]$message) {
    Write-Host "ERROR: $message" -ForegroundColor Red
    exit 1
}

function Invoke-Git {
    # git reports progress on stderr; with "Stop", some PowerShell hosts would treat that as an error.
    $ErrorActionPreference = "Continue"
    & git @args
    if ($LASTEXITCODE -ne 0) { Fail "git $($args -join ' ') failed (exit code $LASTEXITCODE)." }
}

# ---------------------------------------------------------------------------------------------
# Check the build
# ---------------------------------------------------------------------------------------------

if (-not (Test-Path (Join-Path $BuildDir "index.html"))) {
    Fail "No index.html in $BuildDir. Build first: Unity menu YBR/Build/Web Player."
}
$BuildDir = (Resolve-Path $BuildDir).Path
$files = Get-ChildItem -Path $BuildDir -Recurse -File

if (-not ($files | Where-Object { $_.Name -like "*.loader.js" })) {
    Fail "No *.loader.js under $BuildDir\Build. The build looks incomplete."
}

$indexHtml = Get-Content -Raw -Encoding UTF8 (Join-Path $BuildDir "index.html")
if ($indexHtml -notmatch "Storybook WebGL template") {
    Write-Warning "index.html is not from the Storybook template (Player Settings > Resolution and Presentation > WebGL Template). Publishing the default Unity page."
}

# .br / .gz names mean Decompression Fallback is off; those files only load when the server
# sends Content-Encoding, which GitHub Pages cannot do. With the fallback on they end in .unityweb.
$precompressed = $files | Where-Object { $_.Name -match "\.(br|gz)$" }
if ($precompressed -and $Target -eq "GhPages") {
    Fail "Found $($precompressed[0].Name): Decompression Fallback is off, so this build cannot load on GitHub Pages. Turn it on (see docs/publish.md) and rebuild."
}

$totalBytes = ($files | Measure-Object -Property Length -Sum).Sum
$largest = $files | Sort-Object Length -Descending | Select-Object -First 1
Write-Host ("Build: {0} files, {1:N1} MB (largest {2}, {3:N1} MB)" -f $files.Count, ($totalBytes / 1MB), $largest.Name, ($largest.Length / 1MB))

if ($largest.Length -gt 100MB -and $Target -eq "GhPages") {
    Fail "$($largest.Name) is over GitHub's 100 MB per-file limit."
}
if ($Target -eq "Itch" -and $files.Count -gt 1000) {
    Write-Warning "itch.io HTML5 uploads allow about 1000 files; this build has $($files.Count)."
}

# ---------------------------------------------------------------------------------------------
# GitHub Pages
# ---------------------------------------------------------------------------------------------

if ($Target -eq "GhPages") {
    if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Fail "git is not on PATH." }
    if (-not $Remote) {
        $Remote = (& git -C $RepoRoot remote get-url origin).Trim()
        if ($LASTEXITCODE -ne 0 -or -not $Remote) { Fail "Cannot read origin; pass -Remote." }
    }
    $userName = (& git -C $RepoRoot config user.name)
    $userEmail = (& git -C $RepoRoot config user.email)
    if (-not $userName -or -not $userEmail) { Fail "Set git user.name and user.email first." }

    $stage = Join-Path ([IO.Path]::GetTempPath()) ("ybr-ghpages-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        Copy-Item -Path (Join-Path $BuildDir "*") -Destination $stage -Recurse
        # Skip Jekyll: the site is plain files, and Jekyll would hide anything starting with "_".
        New-Item -ItemType File -Path (Join-Path $stage ".nojekyll") | Out-Null

        $commit = (& git -C $RepoRoot rev-parse --short HEAD).Trim()
        $stamp = Get-Date -Format "yyyy-MM-dd HH:mm"
        Invoke-Git -C $stage init -q
        Invoke-Git -C $stage checkout -q -b $Branch
        Invoke-Git -C $stage add -A
        Invoke-Git -C $stage -c core.autocrlf=false -c "user.name=$userName" -c "user.email=$userEmail" commit -q -m "Web build $stamp (source $commit)"

        if ($DryRun) {
            Write-Host "Dry run: staged in $stage, would force-push to $Remote ($Branch)." -ForegroundColor Yellow
            return
        }
        Write-Host "Pushing to $Remote ($Branch)..."
        Invoke-Git -C $stage push --force $Remote "HEAD:refs/heads/$Branch"
        Write-Host "Done. In the repository: Settings > Pages > Source: Deploy from a branch, $Branch, / (root)." -ForegroundColor Green
    }
    finally {
        if (-not $DryRun -and (Test-Path $stage)) { Remove-Item -Recurse -Force $stage }
    }
    return
}

# ---------------------------------------------------------------------------------------------
# itch.io
# ---------------------------------------------------------------------------------------------

if (-not $Version) {
    $settings = Join-Path $RepoRoot "ProjectSettings\ProjectSettings.asset"
    $match = Select-String -Path $settings -Pattern "^\s*bundleVersion:\s*(.+)$" | Select-Object -First 1
    if ($match) { $Version = $match.Matches[0].Groups[1].Value.Trim() } else { $Version = "0.0.0" }
}

$zipDir = Join-Path $RepoRoot "Builds\itch"
New-Item -ItemType Directory -Force -Path $zipDir | Out-Null
$zipPath = Join-Path $zipDir ("YellowBrickRoad-web-{0}-{1}.zip" -f $Version, (Get-Date -Format "yyyyMMdd-HHmm"))

# Built entry by entry so paths use "/" (older Compress-Archive wrote "\", which itch.io rejects)
# and index.html sits at the root of the zip.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $entry = $file.FullName.Substring($BuildDir.Length).TrimStart('\', '/').Replace('\', '/')
        # The .unityweb files are already Brotli; storing them again saves nothing.
        $level = [IO.Compression.CompressionLevel]::Optimal
        if ($file.Extension -eq ".unityweb") { $level = [IO.Compression.CompressionLevel]::NoCompression }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry, $level) | Out-Null
    }
}
finally {
    $zip.Dispose()
}
Write-Host ("Zip: {0} ({1:N1} MB)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB)) -ForegroundColor Green

if (-not $Push) {
    Write-Host "Upload the zip on the itch.io game page, or rerun with -Push -ItchTarget user/game:html5."
    return
}
if (-not $ItchTarget) { Fail "-Push needs -ItchTarget, for example ycd-jerry/yellow-brick-road:html5." }
if (-not (Get-Command butler -ErrorAction SilentlyContinue)) {
    Fail "butler is not on PATH. Install it from https://itch.io/docs/butler/ and run 'butler login' once."
}
if ($DryRun) {
    Write-Host "Dry run: would run butler push `"$BuildDir`" $ItchTarget --userversion $Version" -ForegroundColor Yellow
    return
}
# Pushing the folder (not the zip) lets butler upload only what changed since last time.
& butler push $BuildDir $ItchTarget --userversion $Version
if ($LASTEXITCODE -ne 0) { Fail "butler push failed (exit code $LASTEXITCODE)." }
Write-Host "Done. Check the page: Edit game > Uploads, 'This file will be played in the browser' must be ticked." -ForegroundColor Green
