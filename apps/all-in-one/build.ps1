param(
    [Parameter(Mandatory = $true)]
    [string]$NakamaExe,

    [Parameter(Mandatory = $true)]
    [string]$PgsqlDir,

    [string]$Output = "",
    [string]$FallbackJs = ""
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $NakamaExe)) {
    throw "Nakama Windows executable not found: $NakamaExe"
}
if (-not (Test-Path -LiteralPath (Join-Path $PgsqlDir "bin\postgres.exe"))) {
    throw "PostgreSQL bin directory not found under: $PgsqlDir"
}

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent (Split-Path -Parent $root)
if ([string]::IsNullOrWhiteSpace($FallbackJs)) {
    $FallbackJs = Join-Path $repo "server\fallback-js\stellaris\index.js"
}
if (-not (Test-Path -LiteralPath $FallbackJs)) {
    throw "Fallback JS module not found: $FallbackJs"
}
$icon = Join-Path $repo "assets\StellarisNakama.ico"
if (-not (Test-Path -LiteralPath $icon)) {
    throw "Application icon not found: $icon"
}

$build = Join-Path $root "build"
$runtime = Join-Path $build "runtime"
$zip = Join-Path $build "runtime.zip"
if ([string]::IsNullOrWhiteSpace($Output)) {
    $Output = Join-Path $root "StellarisNakamaAllInOne.exe"
}

if (Test-Path -LiteralPath $build) {
    Remove-Item -LiteralPath $build -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $runtime | Out-Null

Copy-Item -LiteralPath $NakamaExe -Destination (Join-Path $runtime "nakama.exe") -Force
foreach ($dir in @("bin", "lib", "share")) {
    $source = Join-Path $PgsqlDir $dir
    if (-not (Test-Path -LiteralPath $source)) {
        throw "PostgreSQL directory not found: $source"
    }
    Copy-Item -LiteralPath $source -Destination (Join-Path $runtime "pgsql\$dir") -Recurse -Force
}
$moduleDir = Join-Path $runtime "data\modules\stellaris"
New-Item -ItemType Directory -Force -Path $moduleDir | Out-Null
Copy-Item -LiteralPath $FallbackJs -Destination (Join-Path $moduleDir "index.js") -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $zip) {
    Remove-Item -LiteralPath $zip -Force
}
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $runtime,
    $zip,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false)

$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw ".NET Framework 4.x csc.exe not found"
}

$arguments = @(
    "/nologo",
    "/target:winexe",
    "/codepage:65001",
    "/r:System.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Drawing.dll",
    "/r:System.IO.Compression.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    "/resource:$zip,StellarisNakama.runtime.zip",
    "/win32icon:$icon",
    "/out:$Output",
    (Join-Path $root "StellarisNakamaAllInOne.cs"),
    (Join-Path $root "UiText.cs")
)
& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "csc failed with exit code $LASTEXITCODE"
}

Write-Host "Built $Output"
Write-Host "Runtime archive: $zip"
