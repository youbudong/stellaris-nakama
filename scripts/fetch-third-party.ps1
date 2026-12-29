param(
    [string]$Destination = "",
    [string]$NakamaVersion = "3.16.0",
    [string]$PostgresVersion = "12.2-1",
    [string]$ExpectedNakamaSha256 = "",
    [string]$ExpectedPostgresSha256 = ""
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

if ([string]::IsNullOrWhiteSpace($Destination)) {
    if (-not [string]::IsNullOrWhiteSpace($env:RUNNER_TEMP)) {
        $Destination = Join-Path $env:RUNNER_TEMP "third-party"
    } else {
        $Destination = Join-Path (Get-Location) "third-party"
    }
}
New-Item -ItemType Directory -Force -Path $Destination | Out-Null

$nakamaUrl = "https://github.com/heroiclabs/nakama/releases/download/v$NakamaVersion/nakama-$NakamaVersion-windows-amd64.tar.gz"
$postgresUrl = "https://get.enterprisedb.com/postgresql/postgresql-$PostgresVersion-windows-x64-binaries.zip"

function Get-FileWithRetry {
    param([string]$Uri, [string]$OutFile)
    if ((Test-Path $OutFile) -and ((Get-Item $OutFile).Length -gt 0)) {
        return
    }
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Write-Host "Downloading $Uri"
            Invoke-WebRequest -Uri $Uri -OutFile $OutFile -TimeoutSec 300
            if (-not (Test-Path $OutFile) -or (Get-Item $OutFile).Length -eq 0) {
                throw "Downloaded file is empty"
            }
            return
        } catch {
            if ($attempt -eq 3) {
                throw
            }
            Start-Sleep -Seconds 5
        }
    }
}

function Assert-FileHash {
    param([string]$Path, [string]$Expected, [string]$Label)
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    Write-Host "$Label archive SHA256: $actual"
    if (-not [string]::IsNullOrWhiteSpace($Expected) -and
        $actual -ne $Expected.Trim()) {
        throw "$Label archive SHA256 mismatch: expected $Expected, got $actual"
    }
}

$nakamaTar = Join-Path $Destination "nakama-$NakamaVersion-windows-amd64.tar.gz"
$nakamaExtract = Join-Path $Destination "nakama-$NakamaVersion"
Get-FileWithRetry -Uri $nakamaUrl -OutFile $nakamaTar
Assert-FileHash -Path $nakamaTar -Expected $ExpectedNakamaSha256 -Label "Nakama"

$nakamaExe = $null
if (Test-Path $nakamaExtract) {
    $nakamaExe = Get-ChildItem -Path $nakamaExtract -Recurse -File -Filter "nakama.exe" |
        Select-Object -First 1
}
if ($null -eq $nakamaExe) {
    New-Item -ItemType Directory -Force -Path $nakamaExtract | Out-Null
    & tar.exe -xzf $nakamaTar -C $nakamaExtract
    if ($LASTEXITCODE -ne 0) {
        throw "tar failed to extract Nakama archive"
    }
    $nakamaExe = Get-ChildItem -Path $nakamaExtract -Recurse -File -Filter "nakama.exe" |
        Select-Object -First 1
}
if ($null -eq $nakamaExe) {
    throw "nakama.exe was not found in the extracted Nakama archive"
}

$postgresZip = Join-Path $Destination "postgresql-$PostgresVersion-windows-x64-binaries.zip"
$postgresExtract = Join-Path $Destination "postgresql-$PostgresVersion"
Get-FileWithRetry -Uri $postgresUrl -OutFile $postgresZip
Assert-FileHash -Path $postgresZip -Expected $ExpectedPostgresSha256 -Label "PostgreSQL"

$postgresExe = $null
if (Test-Path $postgresExtract) {
    $postgresExe = Get-ChildItem -Path $postgresExtract -Recurse -File -Filter "postgres.exe" |
        Where-Object { $_.Directory.Name -eq "bin" } |
        Select-Object -First 1
}
if ($null -eq $postgresExe) {
    Expand-Archive -Path $postgresZip -DestinationPath $postgresExtract -Force
    $postgresExe = Get-ChildItem -Path $postgresExtract -Recurse -File -Filter "postgres.exe" |
        Where-Object { $_.Directory.Name -eq "bin" } |
        Select-Object -First 1
}
if ($null -eq $postgresExe) {
    throw "postgres.exe was not found in the extracted PostgreSQL archive"
}

$pgsqlDir = $postgresExe.Directory.Parent.FullName
$result = [pscustomobject]@{
    nakama_exe = $nakamaExe.FullName
    pgsql_dir  = $pgsqlDir
}
$jsonPath = Join-Path $Destination "third-party.json"
$result | ConvertTo-Json | Set-Content -Path $jsonPath -Encoding utf8

Write-Host "Nakama: $($nakamaExe.FullName)"
Write-Host "PostgreSQL: $pgsqlDir"
Write-Host "Paths: $jsonPath"
