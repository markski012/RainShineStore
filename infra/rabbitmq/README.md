# RabbitMQ — native Windows Server install

RainShineStore's production `appsettings.Production.json` files expect
RabbitMQ reachable at `amqp://localhost:5672/` (see e.g.
`RSSBEServer/Catalog.Api/appsettings.Production.json`). This is a standalone
service on the app server — separate from the Docker container that Aspire's
AppHost spins up automatically for local development
(`builder.AddRabbitMQ("eventbus")` in `RainShineStore.AppHost/AppHost.cs`).

> **On a shared dev machine already running another RabbitMQ instance** on the
> default ports (5672/15672), use `install-native.ps1` in this folder instead
> — it installs RabbitMQ on dedicated ports (5673 AMQP / 15673 management by
> default) so it never collides with the other instance. Run it from an
> **elevated** PowerShell prompt:
> ```powershell
> cd infra\rabbitmq
> .\install-native.ps1
> ```
> It prints the connection string to paste into
> `RainShineStore.AppHost/appsettings.Development.json`.

## Install (native, no Docker)

1. Install Erlang/OTP (RabbitMQ's runtime dependency):
   `winget install ErlangSolutions.Erlang`
2. Install RabbitMQ Server:
   `winget install RabbitMQ.RabbitMQ`
   (or download the installer from https://www.rabbitmq.com/docs/install-windows)
3. The installer registers "RabbitMQ" as a Windows Service (auto-start). Verify:
   ```powershell
   Get-Service RabbitMQ
   ```
4. Enable the management UI plugin (optional, matches `.WithManagementPlugin()`
   used in dev):
   ```powershell
   & "C:\Program Files\RabbitMQ Server\rabbitmq_server-<version>\sbin\rabbitmq-plugins.bat" enable rabbitmq_management
   ```
   Management UI: http://localhost:15672 (default guest/guest — **change this**,
   see below).
5. Create a dedicated app user and vhost instead of using the default `guest`
   account (guest only works over localhost by default, which is fine here,
   but a scoped user is still recommended):
   ```powershell
   $rabbit = "C:\Program Files\RabbitMQ Server\rabbitmq_server-<version>\sbin\rabbitmqctl.bat"
   & $rabbit add_user rainshine "<strong-password>"
   & $rabbit set_user_tags rainshine administrator
   & $rabbit set_permissions -p / rainshine ".*" ".*" ".*"
   ```
6. Update the `eventbus` connection string in each service's
   `appsettings.Production.json` to
   `amqp://rainshine:<strong-password>@localhost:5672/` if you created a
   dedicated user.

## Firewall

RabbitMQ only needs to be reachable from the app services running on the same
box (localhost), so no inbound firewall rule is required unless services run
on separate machines. If so, open TCP 5672 (AMQP) and 15672 (management UI,
restrict to admin IPs) via Windows Defender Firewall.

## Data location

Default RabbitMQ Windows data/config dir:
`%APPDATA%\RabbitMQ` (per-service-account). Back this up along with SQL Server
backups.
