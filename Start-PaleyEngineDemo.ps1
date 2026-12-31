# Rebuild and share the current local PaleyEngine source.
# Example:
# .\Start-PaleyEngineDemo.ps1 -AllowedEmails 'me@example.com','friend@example.com' -CloudflaredPath 'C:\Tools\cloudflared.exe'
[CmdletBinding()]
param(
    [string]$SolutionPath = 'C:\Users\jonat\source\repos\PaleyEngine',
    [string]$CloudflaredPath = 'cloudflared.exe',
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string[]]$AllowedEmails
)

$ErrorActionPreference = 'Stop'

function Invoke-Checked {
    param([string]$Label, [string]$Executable, [string[]]$Arguments)
    Write-Host "`n==> $Label" -ForegroundColor Cyan
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Label failed (exit code $LASTEXITCODE)."
    }
}

try {
    if (-not (Test-Path -LiteralPath (Join-Path $SolutionPath 'compose.yaml') -PathType Leaf)) {
        throw "Cannot find compose.yaml in $SolutionPath"
    }
    foreach ($email in $AllowedEmails) {
        if ($email -notmatch '^[^\s@,]+@[^\s@,]+\.[^\s@,]+$') {
            throw "Invalid allowed email address: $email"
        }
    }
    $docker = Get-Command docker -ErrorAction Stop
    $cloudflared = Get-Command $CloudflaredPath -ErrorAction Stop

    Write-Host '==> Checking Docker Desktop' -ForegroundColor Cyan
    if (-not (Get-Process -Name 'Docker Desktop' -ErrorAction SilentlyContinue)) {
        throw 'Docker Desktop is not open. Start Docker Desktop and run this script again.'
    }
    & $docker.Source info *> $null
    if ($LASTEXITCODE -ne 0) {
        throw 'Docker Desktop is open, but its engine is not responding. Wait for it to finish starting.'
    }
    Write-Host 'Docker engine is ready.' -ForegroundColor Green

    Push-Location -LiteralPath $SolutionPath
    try {
        Invoke-Checked 'Building API image' $docker.Source @('build','-f','PaleyEngine.Api/Dockerfile','-t','paleyengine-api:latest','.')
        Invoke-Checked 'Building Blazor image' $docker.Source @('build','-f','PaleyEngine.Blazor/Dockerfile','-t','paleyengine-blazor:latest','.')
        Invoke-Checked 'Recreating containers' $docker.Source @('compose','-f','compose.yaml','up','-d','--force-recreate')
        Invoke-Checked 'Container status' $docker.Source @('compose','-f','compose.yaml','ps')

        $running = @(& $docker.Source compose -f compose.yaml ps --status running --services)
        if ($LASTEXITCODE -ne 0 -or 'api' -notin $running -or 'blazor' -notin $running) {
            throw 'Both api and blazor must be running before starting the tunnel.'
        }
    }
    finally {
        Pop-Location
    }

    Write-Host "`n==> Checking http://localhost:8081" -ForegroundColor Cyan
    $ready = $false
    for ($attempt = 1; $attempt -le 20; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri 'http://localhost:8081' -TimeoutSec 5 -UseBasicParsing
            if ($response.StatusCode -ge 200 -and $response.StatusCode -lt 400) {
                $ready = $true
                break
            }
        }
        catch { Start-Sleep -Seconds 3 }
    }
    if (-not $ready) {
        throw 'Blazor did not respond successfully at http://localhost:8081. Tunnel not started.'
    }
    Write-Host 'Local application is responding.' -ForegroundColor Green

    $tunnelArgs = @('tunnel','--url','http://localhost:8081')
    foreach ($email in $AllowedEmails) {
        $tunnelArgs += @('--allowed-mail', $email)
    }
    Write-Host "`n==> Starting protected Cloudflare tunnel for $($AllowedEmails.Count) email address(es)" -ForegroundColor Cyan
    Write-Host 'Leave this window open. Press Ctrl+C to stop the tunnel.'
    Invoke-Checked 'Cloudflare tunnel' $cloudflared.Source $tunnelArgs
}
catch {
    Write-Host "`nERROR: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
