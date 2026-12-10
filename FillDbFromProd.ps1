[CmdletBinding()]
param(
    [string]$ProdHost = "ubuntu@ew.syndev.moe",
    [string]$RemoteDbPath = "/home/ubuntu/mocha/data/database.nocturne",
    [string]$LocalDbPath = ".\data\database.nocturne",
    [int]$Port = 22
)

$ErrorActionPreference = "Stop"

foreach ($tool in "ssh", "scp", "ssh-add") {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "'$tool' was notfound!!!"
    }
}

$agent = Get-Service ssh-agent -ErrorAction SilentlyContinue
if (-not $agent -or $agent.Status -ne "Running") {
    throw "ssh-agent is not up"
}
& ssh-add -l *> $null
if ($LASTEXITCODE -ne 0) {
    throw "ssh-agent has no keys loaded"
}

$sshOpts = @("-P", $Port, "-o", "BatchMode=yes")

$localFull = [System.IO.Path]::GetFullPath((Join-Path (Get-Location) $LocalDbPath))
$localDir  = Split-Path $localFull -Parent
if (-not (Test-Path $localDir)) { New-Item -ItemType Directory -Path $localDir | Out-Null }

$stamp    = Get-Date -Format "yyyyMMdd-HHmmss"
$tmpLocal = "$localFull.download"

try {
    Write-Host "Downloading $RemoteDbPath from $ProdHost ..." -ForegroundColor Cyan
    & scp @sshOpts "${ProdHost}:${RemoteDbPath}" $tmpLocal

    if ($LASTEXITCODE -ne 0) { throw "scp failed" }
    if ((Get-Item $tmpLocal).Length -eq 0) { throw "Downloaded db file is empty" }
    if (Test-Path $localFull) { Remove-Item $localFull -Force }
    
    Move-Item $tmpLocal $localFull -Force
    $size = "{0:N1} MB" -f ((Get-Item $localFull).Length / 1MB)
    Write-Host "Done. Local DB updated: $localFull ($size)" -ForegroundColor Green
}
finally {
    if (Test-Path $tmpLocal) { Remove-Item $tmpLocal -Force -ErrorAction SilentlyContinue }
}

Write-Host ""
Write-Host "Reminder: this is production data, please do not share or commit otherwise eu will bonk!!" -ForegroundColor Yellow