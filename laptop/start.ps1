<#
Starts the server on this laptop, connects the game to it, and opens the game when the Windows program is present.
The passwords are random, created on this computer and kept in %LOCALAPPDATA%\EduEscapeVR\server.env.
They stay outside this folder, so a newer copy of the folder still fits the existing database.
#>
param([switch]$NoGame)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compose = Join-Path $PSScriptRoot 'docker-compose.yml'
$settings = Join-Path $env:LOCALAPPDATA 'EduEscapeVR\server.env'

function Test-Docker {
    $ErrorActionPreference = 'Continue'
    docker info 2>&1 | Out-Null
    return $LASTEXITCODE -eq 0
}

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker Desktop is not installed. Install it from https://www.docker.com/products/docker-desktop and restart the computer.'
}
if (-not (Test-Docker)) {
    $desktop = Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'
    if (Test-Path $desktop) { Write-Host 'Starting Docker Desktop...'; Start-Process $desktop }
    $limit = (Get-Date).AddMinutes(4)
    while (-not (Test-Docker)) {
        if ((Get-Date) -gt $limit) { throw 'Docker is not running. Open Docker Desktop, wait until it says "Engine running", and try again.' }
        Start-Sleep 4
    }
}

if (-not (Test-Path $settings)) {
    function New-Secret([int]$Bytes) {
        $data = New-Object byte[] $Bytes
        $random = [Security.Cryptography.RandomNumberGenerator]::Create()
        $random.GetBytes($data)
        return [BitConverter]::ToString($data).Replace('-', '').ToLowerInvariant()
    }
    New-Item -ItemType Directory -Force (Split-Path $settings) | Out-Null
    [IO.File]::WriteAllLines($settings, [string[]]@(
        "MYSQL_ROOT_PASSWORD=$(New-Secret 16)", "MYSQL_PASSWORD=$(New-Secret 16)",
        "SEED_ADMIN_PASSWORD=$(New-Secret 6)", "JWT_KEY=$(New-Secret 32)"))
}

Write-Host 'Starting the server. The first time downloads about 1.5 GB and can take 10 minutes or more...'
docker compose --env-file $settings -f $compose up -d --build --wait --wait-timeout 420
if ($LASTEXITCODE -ne 0) { throw 'The server did not start. Check the internet connection and that Docker Desktop is running, then try again.' }

$certificate = Join-Path $root 'web\certs\server.crt'
for ($i = 0; $i -lt 20 -and -not (Test-Path $certificate); $i++) { Start-Sleep 1 }
if (-not (Test-Path $certificate)) { throw 'The server did not create its certificate. Run STOP.bat and then START.bat.' }
$raw = (New-Object Security.Cryptography.X509Certificates.X509Certificate2 $certificate).RawData
$json = [ordered]@{
    editorBaseUrl     = 'https://localhost:9443/api/v1'
    deviceBaseUrl     = 'https://localhost:9443/api/v1'
    certificateSha256 = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($raw)) -replace '-', ''
    timeoutSeconds    = 10
} | ConvertTo-Json

$game = Join-Path $root 'Game\EduEscapeVR.exe'
$project = Join-Path $root 'vr-app\Assets'
foreach ($place in @(@($game, 'Game\EduEscapeVR_Data\StreamingAssets'), @($project, 'vr-app\Assets\StreamingAssets'))) {
    if (-not (Test-Path $place[0])) { continue }
    $folder = Join-Path $root $place[1]
    New-Item -ItemType Directory -Force $folder | Out-Null
    [IO.File]::WriteAllText((Join-Path $folder 'api-config.json'), $json)
}

Write-Host ''
Write-Host 'The server is ready.' -ForegroundColor Green
Write-Host 'Admin page: http://localhost:9081   user name: admin'
Write-Host "Admin password: the line SEED_ADMIN_PASSWORD in $settings"
if ((Test-Path $game) -and -not $NoGame) { Write-Host 'Opening the game...'; Start-Process $game }
elseif (Test-Path $project) { Write-Host 'Now open the folder vr-app with Unity Hub and press Play.' }
