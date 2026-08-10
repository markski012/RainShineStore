<#
.SYNOPSIS
    Generates turnserver.generated.conf from turnserver.conf.template by
    substituting values from .env, then (re)starts the coturn container.

.DESCRIPTION
    Run this after creating/updating infra/coturn/.env (copy from
    .env.example first). Re-run any time the external IP or secret changes.
#>
param(
    [string]$EnvFile = (Join-Path $PSScriptRoot ".env"),
    [switch]$SkipComposeUp
)

if (-not (Test-Path $EnvFile)) {
    throw "Env file not found at $EnvFile. Copy .env.example to .env and fill in real values first."
}

$envVars = @{}
Get-Content $EnvFile | ForEach-Object {
    $line = $_.Trim()
    if ($line -and -not $line.StartsWith("#") -and $line.Contains("=")) {
        $parts = $line.Split("=", 2)
        $envVars[$parts[0].Trim()] = $parts[1].Trim()
    }
}

$templatePath = Join-Path $PSScriptRoot "turnserver.conf.template"
$outputPath = Join-Path $PSScriptRoot "turnserver.generated.conf"

$content = Get-Content $templatePath -Raw
foreach ($key in $envVars.Keys) {
    $content = $content.Replace('${' + $key + '}', $envVars[$key])
}

if ($content -match '\$\{[A-Z_]+\}') {
    Write-Warning "Generated config still contains unresolved placeholders. Check that .env defines every ${...} variable used in the template."
}

Set-Content -Path $outputPath -Value $content -NoNewline
Write-Host "Generated $outputPath"

if (-not $SkipComposeUp) {
    Push-Location $PSScriptRoot
    try {
        docker compose --env-file $EnvFile up -d
    }
    finally {
        Pop-Location
    }
}
