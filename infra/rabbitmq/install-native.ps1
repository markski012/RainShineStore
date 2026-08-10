<#
.SYNOPSIS
    Installs RabbitMQ natively on Windows for RainShineStore, listening on
    dedicated ports (5673 AMQP / 15673 management) so it does not collide with
    any other RabbitMQ instance already running on this machine (e.g. on the
    default 5672/15672 ports).

.DESCRIPTION
    MUST be run from an elevated (Administrator) PowerShell prompt.
    Installs Erlang/OTP + RabbitMQ via winget, configures custom ports via
    rabbitmq.conf, enables the management plugin, and creates a dedicated
    "rainshinestore" user + vhost.

.EXAMPLE
    # From an elevated PowerShell prompt:
    .\install-native.ps1
#>
param(
    [int]$AmqpPort = 5673,
    [int]$ManagementPort = 15673,
    [string]$AppUser = "rainshinestore",
    [string]$AppPassword,
    [string]$VHost = "/rainshinestore"
)

$ErrorActionPreference = "Stop"

$currentPrincipal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $currentPrincipal.IsInRole([Security.Principal.WindowsBuiltinRole]::Administrator)) {
    throw "This script must be run from an elevated (Administrator) PowerShell prompt."
}

if (-not $AppPassword) {
    $randBytes = New-Object byte[] 24
    (New-Object System.Security.Cryptography.RNGCryptoServiceProvider).GetBytes($randBytes)
    $AppPassword = [Convert]::ToBase64String($randBytes)
    Write-Host "Generated random password for user '$AppUser': $AppPassword" -ForegroundColor Yellow
    Write-Host "Save this - you'll need it for appsettings/connection strings." -ForegroundColor Yellow
}

Write-Host "Installing Erlang/OTP..." -ForegroundColor Cyan
# RabbitMQ 4.3.x does not yet support the latest Erlang/OTP 29 releases (the
# "horus" bytecode compiler fails to boot on OTP 29's newer JIT instructions),
# so pin to a supported OTP 27.x release.
winget install --id Erlang.ErlangOTP --version 27.3.4.13 -e --accept-package-agreements --accept-source-agreements

Write-Host "Downloading RabbitMQ server installer..." -ForegroundColor Cyan
$rabbitVersion = "4.3.4"
$installerUrl = "https://github.com/rabbitmq/rabbitmq-server/releases/download/v$rabbitVersion/rabbitmq-server-$rabbitVersion.exe"
$installerPath = Join-Path $env:TEMP "rabbitmq-server-$rabbitVersion.exe"
Invoke-WebRequest -Uri $installerUrl -OutFile $installerPath

Write-Host "Running RabbitMQ installer (silent)..." -ForegroundColor Cyan
Start-Process -FilePath $installerPath -ArgumentList "/S" -Wait

# Locate the install directory (versioned folder under Program Files)
$rabbitBase = Get-ChildItem "C:\Program Files\RabbitMQ Server" -Directory | Select-Object -First 1
if (-not $rabbitBase) {
    throw "Could not find RabbitMQ install directory under 'C:\Program Files\RabbitMQ Server'."
}
$sbin = Join-Path $rabbitBase.FullName "sbin"

# Configure dedicated ports via rabbitmq.conf so this instance never collides
# with another RabbitMQ broker already running on the default ports.
$configDir = "$env:APPDATA\RabbitMQ"
New-Item -ItemType Directory -Path $configDir -Force | Out-Null
@"
listeners.tcp.default = $AmqpPort
management.tcp.port = $ManagementPort
"@ | Set-Content -Path (Join-Path $configDir "rabbitmq.conf") -Encoding ASCII

Write-Host "Restarting RabbitMQ service to apply port configuration..." -ForegroundColor Cyan
Restart-Service RabbitMQ -Force
Start-Sleep -Seconds 5

Write-Host "Enabling management plugin..." -ForegroundColor Cyan
& (Join-Path $sbin "rabbitmq-plugins.bat") enable rabbitmq_management

$rabbitmqctl = Join-Path $sbin "rabbitmqctl.bat"

Write-Host "Creating dedicated vhost '$VHost' and user '$AppUser'..." -ForegroundColor Cyan
& $rabbitmqctl add_vhost $VHost
& $rabbitmqctl add_user $AppUser $AppPassword
& $rabbitmqctl set_user_tags $AppUser administrator
& $rabbitmqctl set_permissions -p $VHost $AppUser ".*" ".*" ".*"

Write-Host ""
Write-Host "Done. RabbitMQ is listening on:" -ForegroundColor Green
Write-Host "  AMQP:       amqp://${AppUser}:<password>@localhost:$AmqpPort$VHost"
Write-Host "  Management: http://localhost:$ManagementPort"
Write-Host ""
Write-Host "Connection string to use in RainShineStore.AppHost/appsettings.Development.json:" -ForegroundColor Green
Write-Host "  amqp://${AppUser}:${AppPassword}@localhost:${AmqpPort}$([Uri]::EscapeDataString($VHost))"
