<#
.SYNOPSIS
    Installs MinIO natively on Windows as a dedicated service for
    RainShineStore, listening on ports that won't collide with any other
    MinIO instance already running on this machine (e.g. on the default
    9000/9001 ports).

.DESCRIPTION
    MUST be run from an elevated (Administrator) PowerShell prompt.
    Downloads the MinIO server binary + NSSM (service wrapper - MinIO doesn't
    natively speak the Windows Service Control Manager protocol), registers
    "RainShineStoreMinIO" as a Windows Service, and creates the
    rainshine-products bucket.

.EXAMPLE
    # From an elevated PowerShell prompt:
    .\install-native.ps1
#>
param(
    [int]$ApiPort = 9002,
    [int]$ConsolePort = 9003,
    [string]$RootUser = "rainshinestore-admin",
    [string]$RootPassword,
    [string]$InstallDir = "C:\RainShineStore\minio",
    [string]$DataDir = "C:\RainShineStore\minio-data",
    [string]$BucketName = "rainshine-products"
)

$ErrorActionPreference = "Stop"

$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltinRole]::Administrator)) {
    throw "This script must be run from an elevated (Administrator) PowerShell prompt."
}

if (-not $RootPassword) {
    $randBytes = New-Object byte[] 24
    (New-Object System.Security.Cryptography.RNGCryptoServiceProvider).GetBytes($randBytes)
    $RootPassword = [Convert]::ToBase64String($randBytes)
    Write-Host "Generated random root password: $RootPassword" -ForegroundColor Yellow
    Write-Host "Save this - you'll need it for CloudStorage:SecretKey / an app access key." -ForegroundColor Yellow
}

New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
New-Item -ItemType Directory -Path $DataDir -Force | Out-Null

Write-Host "Downloading MinIO server..." -ForegroundColor Cyan
Invoke-WebRequest -Uri "https://dl.min.io/server/minio/release/windows-amd64/minio.exe" -OutFile (Join-Path $InstallDir "minio.exe")

Write-Host "Downloading mc (MinIO client)..." -ForegroundColor Cyan
Invoke-WebRequest -Uri "https://dl.min.io/client/mc/release/windows-amd64/mc.exe" -OutFile (Join-Path $InstallDir "mc.exe")

Write-Host "Downloading NSSM (service wrapper)..." -ForegroundColor Cyan
$nssmZip = Join-Path $env:TEMP "nssm.zip"
Invoke-WebRequest -Uri "https://nssm.cc/ci/nssm-2.24-101-g897c7ad.zip" -OutFile $nssmZip
$nssmExtractDir = Join-Path $env:TEMP "nssm-extract"
Expand-Archive -Path $nssmZip -DestinationPath $nssmExtractDir -Force
$nssmSrc = Get-ChildItem $nssmExtractDir -Recurse -Filter "nssm.exe" | Where-Object { $_.DirectoryName -match "win64" } | Select-Object -First 1
Copy-Item $nssmSrc.FullName -Destination (Join-Path $InstallDir "nssm.exe")

$nssm = Join-Path $InstallDir "nssm.exe"
$minioExe = Join-Path $InstallDir "minio.exe"
$serviceName = "RainShineStoreMinIO"

if (Get-Service $serviceName -ErrorAction SilentlyContinue) {
    Write-Host "Service '$serviceName' already exists, removing it first..." -ForegroundColor Yellow
    & $nssm stop $serviceName
    & $nssm remove $serviceName confirm
}

Write-Host "Registering '$serviceName' as a Windows Service..." -ForegroundColor Cyan
& $nssm install $serviceName $minioExe "server `"$DataDir`" --address 127.0.0.1:$ApiPort --console-address 127.0.0.1:$ConsolePort"
& $nssm set $serviceName AppEnvironmentExtra "MINIO_ROOT_USER=$RootUser" "MINIO_ROOT_PASSWORD=$RootPassword"
& $nssm set $serviceName Start SERVICE_AUTO_START
& $nssm start $serviceName

Start-Sleep -Seconds 3

Write-Host "Waiting for MinIO to become healthy..." -ForegroundColor Cyan
$healthy = $false
for ($i = 0; $i -lt 15; $i++) {
    try {
        $resp = Invoke-WebRequest -Uri "http://127.0.0.1:$ApiPort/minio/health/live" -UseBasicParsing -TimeoutSec 2
        if ($resp.StatusCode -eq 200) { $healthy = $true; break }
    } catch {}
    Start-Sleep -Seconds 2
}
if (-not $healthy) {
    throw "MinIO did not become healthy in time. Check 'Get-Service $serviceName' and the NSSM-captured logs."
}

Write-Host "Creating bucket '$BucketName' and an app access key..." -ForegroundColor Cyan
$mc = Join-Path $InstallDir "mc.exe"
& $mc alias set rainshinestore "http://127.0.0.1:$ApiPort" $RootUser $RootPassword
& $mc mb --ignore-existing "rainshinestore/$BucketName"

$appAccessKey = "rainshinestore-app"
$appSecretBytes = New-Object byte[] 24
(New-Object System.Security.Cryptography.RNGCryptoServiceProvider).GetBytes($appSecretBytes)
$appSecretKey = [Convert]::ToBase64String($appSecretBytes)
& $mc admin user add rainshinestore $appAccessKey $appSecretKey
& $mc admin policy attach rainshinestore readwrite --user $appAccessKey

Write-Host ""
Write-Host "Done. MinIO is listening on:" -ForegroundColor Green
Write-Host "  API:     http://127.0.0.1:$ApiPort"
Write-Host "  Console: http://127.0.0.1:$ConsolePort  (root login: $RootUser / $RootPassword)"
Write-Host ""
Write-Host "App credentials to use in RainShineStore.AppHost/appsettings.Development.json:" -ForegroundColor Green
Write-Host "  CloudStorage:AccessKey = $appAccessKey"
Write-Host "  CloudStorage:SecretKey = $appSecretKey"
