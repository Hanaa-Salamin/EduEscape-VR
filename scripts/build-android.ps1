<#
Builds vr-app/Builds/EduEscapeVR.apk. Close Unity first.
Run scripts/configure-unity-api.ps1 before, so the app knows the address of this computer.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'vr-app'
$version = (Select-String -Path "$project\ProjectSettings\ProjectVersion.txt" -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value
$unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { throw "Unity $version was not found at $unity" }
$results = Join-Path $root 'TestResults'
New-Item -ItemType Directory -Force $results | Out-Null

$process = Start-Process $unity -Wait -PassThru -ArgumentList @('-batchmode', '-projectPath', "`"$project`"", '-buildTarget', 'Android',
    '-executeMethod', 'EduEscape.EditorTools.LabTools.BuildAndroid', '-logFile', "`"$results\android-build.log`"")
if ($process.ExitCode -ne 0) { throw "Build failed (exit $($process.ExitCode)). See TestResults\android-build.log" }
Get-Item "$project\Builds\EduEscapeVR.apk" | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB) } }, LastWriteTime
