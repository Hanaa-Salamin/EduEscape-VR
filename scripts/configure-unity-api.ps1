<#
Writes vr-app/Assets/StreamingAssets/api-config.json for this computer.
Run it after the first "docker compose up", and again when the computer's address or the certificate changes.

  .\scripts\configure-unity-api.ps1                       finds the Wi-Fi/LAN address
  .\scripts\configure-unity-api.ps1 -HostAddress 10.0.0.7 uses the given address
  .\scripts\configure-unity-api.ps1 -Usb                  headset on a USB cable (adb reverse)
#>
param([string]$HostAddress, [switch]$Usb, [int]$Port = 8443, [int]$TimeoutSeconds = 10)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$certificate = Join-Path $root 'web\certs\server.crt'
if (-not (Test-Path $certificate)) { throw "Certificate not found. Start the server first: docker compose up -d --build" }

if ($Usb) { $HostAddress = 'localhost' }
if (-not $HostAddress) {
    # The adapter that has the default gateway is the one the headset can reach.
    $HostAddress = Get-NetIPConfiguration |
        Where-Object { $_.IPv4DefaultGateway -and $_.NetAdapter.Status -eq 'Up' } |
        ForEach-Object { $_.IPv4Address.IPAddress } | Select-Object -First 1
    if (-not $HostAddress) { $HostAddress = 'localhost'; Write-Warning 'No network found. The headset address is set to localhost (USB only).' }
}

$sha = (New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 $certificate).RawData
$hash = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($sha)) -replace '-', ''
$folder = Join-Path $root 'vr-app\Assets\StreamingAssets'
New-Item -ItemType Directory -Force $folder | Out-Null
$json = [ordered]@{
    editorBaseUrl     = "https://localhost:$Port/api/v1"
    deviceBaseUrl     = "https://${HostAddress}:$Port/api/v1"
    certificateSha256 = $hash
    timeoutSeconds    = $TimeoutSeconds
} | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $folder 'api-config.json'), $json)

Write-Host "Saved vr-app\Assets\StreamingAssets\api-config.json"
Write-Host "Headset address: https://${HostAddress}:$Port"
if ($Usb) { Write-Host "With the headset connected, run: adb reverse tcp:$Port tcp:$Port" }
