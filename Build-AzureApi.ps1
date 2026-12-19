param(
    [Parameter(Mandatory = $true)]
    [string]$DatabasePath
)

$ErrorActionPreference = "Stop"

# Resolve the database directory.
$DatabasePath = (
    Resolve-Path -LiteralPath $DatabasePath
).Path

# Check the database entry point.
$infoFile = Join-Path $DatabasePath "info.lki"

if (-not (Test-Path -LiteralPath $infoFile)) {
    throw "Database info.lki not found: $DatabasePath"
}

# Locate the solution root from this script.
$solutionRoot = $PSScriptRoot

$dockerfile = Join-Path `
    $solutionRoot `
    "PaleyEngine.Api/Dockerfile.Azure"

# Build the self-contained API image.
docker buildx build `
    --file $dockerfile `
    --build-context "database=$DatabasePath" `
    --tag "paleyengine-api-azure:local" `
    --load `
    $solutionRoot

if ($LASTEXITCODE -ne 0) {
    throw "Docker build failed."
}

Write-Host "Azure API image built successfully."