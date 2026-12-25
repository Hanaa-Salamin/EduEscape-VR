<#
Builds the Meta Quest APK for the live server and publishes it in GitHub Releases. Close Unity first.
  .\scripts\release-apk.ps1 -PublicUrl https://eduescape.up.railway.app -Version v1.0.0            builds, publishes nothing
  .\scripts\release-apk.ps1 -PublicUrl https://eduescape.up.railway.app -Version v1.0.0 -Publish   builds and publishes
GitHub Actions cannot build it: Unity needs a personal licence there.
#>
param([Parameter(Mandatory)][string]$PublicUrl, [Parameter(Mandatory)][ValidatePattern('^v\d+\.\d+\.\d+$')][string]$Version, [switch]$Publish)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$PublicUrl = $PublicUrl.TrimEnd('/')

# An APK for a server that does not answer is useless, so this is checked first. The server may need to wake up.
$devices = Invoke-RestMethod "$PublicUrl/api/v1/components" -TimeoutSec 90
if (@($devices).Count -ne 5) { throw "The server does not return the five devices: $PublicUrl" }

$config = Join-Path $root 'vr-app\Assets\StreamingAssets\api-config.json'
$before = if (Test-Path $config) { [IO.File]::ReadAllText($config) }
try {
    & "$PSScriptRoot\configure-unity-api.ps1" -PublicUrl $PublicUrl
    & "$PSScriptRoot\build-android.ps1"
}
finally {
    if ($before) { [IO.File]::WriteAllText($config, $before) }   # the local settings of this computer
}

$apk = Join-Path $root "vr-app\Builds\EduEscapeVR-$Version.apk"
Copy-Item "$root\vr-app\Builds\EduEscapeVR.apk" $apk -Force
$sha = (Get-FileHash $apk -Algorithm SHA256).Hash
Write-Host "APK: $apk`nSHA-256: $sha"
if (-not $Publish) { return }

$notes = Join-Path ([IO.Path]::GetTempPath()) "eduescape-$Version.md"
@"
Meta Quest build of EduEscape VR (Android 12L or later, arm64). It uses the live server $PublicUrl.

Install with developer mode on: ``adb install -r EduEscapeVR-$Version.apk``. The app is then under Unknown Sources.
Not tested on a headset yet. The first start can take up to a minute, because the free server sleeps when nobody uses it.

SHA-256: ``$sha``
"@ | Set-Content $notes -Encoding utf8
gh release create $Version $apk --repo Hanaa-Salamin/EduEscape-VR --target main --title "EduEscape VR $Version" --notes-file $notes
if ($LASTEXITCODE -ne 0) { throw 'Publishing failed.' }
