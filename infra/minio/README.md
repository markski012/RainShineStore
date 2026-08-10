# MinIO — native Windows Server install (S3-compatible object storage)

RainShineStore's Catalog service stores product images via S3-compatible
storage (`Catalog.Api/Services/S3PictureService.cs`,
`S3BucketInitializer.cs`). Production config
(`RSSBEServer/Catalog.Api/appsettings.Production.json`) expects an S3 endpoint
at `http://127.0.0.1:9000` with bucket `rainshine-products`.

> **On a shared dev machine already running another MinIO instance** on the
> default ports (9000/9001), use `install-native.ps1` in this folder instead
> — it installs a dedicated `RainShineStoreMinIO` Windows Service on ports
> 9002 (API) / 9003 (console) by default, so it never collides with the
> other instance, and creates the `rainshine-products` bucket + an app access
> key automatically. Run it from an **elevated** PowerShell prompt:
> ```powershell
> cd infra\minio
> .\install-native.ps1
> ```
> It prints the access key/secret to paste into
> `RainShineStore.AppHost/appsettings.Development.json`.

## Install (native Windows binary as a service)

1. Download the MinIO server binary for Windows:
   https://dl.min.io/server/minio/release/windows-amd64/minio.exe
   Place it at e.g. `C:\MinIO\minio.exe`.
2. Create a data directory, e.g. `C:\MinIO\data`.
3. Set credentials via environment variables (do NOT leave these as the
   MinIO defaults `minioadmin`/`minioadmin` in production):
   ```powershell
   [Environment]::SetEnvironmentVariable("MINIO_ROOT_USER", "rainshine-admin", "Machine")
   [Environment]::SetEnvironmentVariable("MINIO_ROOT_PASSWORD", "<strong-password>", "Machine")
   ```
4. Register MinIO as a Windows Service using NSSM (Non-Sucking Service
   Manager) or `sc.exe`:
   ```powershell
   # Using NSSM (recommended, handles restarts/logging better than sc.exe)
   winget install nssm
   nssm install MinIO "C:\MinIO\minio.exe" "server C:\MinIO\data --address 127.0.0.1:9000 --console-address 127.0.0.1:9001"
   nssm set MinIO AppEnvironmentExtra MINIO_ROOT_USER=rainshine-admin MINIO_ROOT_PASSWORD=<strong-password>
   nssm start MinIO
   ```
5. Verify:
   ```powershell
   Get-Service MinIO
   curl http://127.0.0.1:9000/minio/health/live
   ```
6. Create the bucket and an access key/secret pair for the app (do this via
   the MinIO Console at http://127.0.0.1:9001, or `mc` CLI):
   ```powershell
   mc alias set local http://127.0.0.1:9000 rainshine-admin <strong-password>
   mc mb local/rainshine-products
   mc admin user add local <app-access-key> <app-secret-key>
   mc admin policy attach local readwrite --user <app-access-key>
   ```
7. Fill in `CloudStorage:AccessKey` / `CloudStorage:SecretKey` in
   `appsettings.Production.json` (or better, via environment variables /
   a secrets manager rather than committing them to the JSON file).

## Firewall

Bind MinIO to `127.0.0.1` (as above) if only the local app services need
access — no inbound firewall rule needed. If `CloudStorage:PublicBaseUrl`
serves images through the gateway/reverse proxy (as configured — see
`PublicBaseUrl: https://api.rainshine.it`), MinIO itself never needs to be
publicly exposed; the app proxies image requests instead.

## Data location

`C:\MinIO\data` (or wherever configured above). Back this up regularly.
