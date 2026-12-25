<#
Runs the Unity tests without opening the editor. Close Unity first: a project can be open only once.

  .\scripts\run-unity-tests.ps1            Edit Mode and Play Mode tests (no server needed)
  .\scripts\run-unity-tests.ps1 -Live      also the end-to-end tests against the running backend
  .\scripts\run-unity-tests.ps1 -Pictures  also saves pictures of the game to docs/images

-Live changes one description and restores it; the administrator login is read from .env and is not printed.
#>
param([switch]$Live, [switch]$Pictures)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'vr-app'
$version = (Select-String -Path "$project\ProjectSettings\ProjectVersion.txt" -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value
$unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe"
if (-not (Test-Path $unity)) { throw "Unity $version was not found at $unity" }
$results = Join-Path $root 'TestResults'
New-Item -ItemType Directory -Force $results | Out-Null

function Invoke-UnityTest([string]$Name, [string]$Platform, [string[]]$Extra) {
    $xml = "$results\$Name.xml"
    if (Test-Path $xml) { Remove-Item $xml }
    $arguments = @('-batchmode', '-projectPath', "`"$project`"", '-runTests', '-testPlatform', $Platform,
        '-testResults', "`"$xml`"", '-logFile', "`"$results\$Name.log`"") + $Extra
    $process = Start-Process $unity -ArgumentList $arguments -Wait -PassThru
    if (-not (Test-Path $xml)) { throw "Unity did not write results (exit $($process.ExitCode)). See TestResults\$Name.log" }
    $run = ([xml](Get-Content $xml)).'test-run'
    Write-Host ("{0}: {1} passed, {2} failed, {3} skipped" -f $Name, $run.passed, $run.failed, $run.skipped)
    foreach ($case in Select-Xml -Path $xml -XPath "//test-case[@result='Failed']") { Write-Host "  FAILED $($case.Node.fullname)" }
    return [int]$run.failed
}

$failed = Invoke-UnityTest 'EditMode' 'EditMode' @()
$failed += Invoke-UnityTest 'PlayMode' 'PlayMode' @('-testCategory', '"!Live;!Pictures"')
if ($Live) {
    $values = @{}
    Get-Content (Join-Path $root '.env') | Where-Object { $_ -match '^\s*([A-Z_]+)=(.*)$' } | ForEach-Object { $values[$Matches[1]] = $Matches[2].Trim() }
    try {
        $env:EDUESCAPE_ADMIN_USERNAME = $values['SEED_ADMIN_USERNAME']
        $env:EDUESCAPE_ADMIN_PASSWORD = $values['SEED_ADMIN_PASSWORD']
        $failed += Invoke-UnityTest 'Live' 'PlayMode' @('-testCategory', 'Live')
    }
    finally { Remove-Item Env:EDUESCAPE_ADMIN_USERNAME, Env:EDUESCAPE_ADMIN_PASSWORD -ErrorAction SilentlyContinue }
}
if ($Pictures) { $failed += Invoke-UnityTest 'Pictures' 'PlayMode' @('-testFilter', 'EduEscape.Tests.PictureTests.SaveGamePictures') }
exit $failed
