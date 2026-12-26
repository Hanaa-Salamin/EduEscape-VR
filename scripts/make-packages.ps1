<#
Makes the two zip files for teammates, without passwords, private keys or generated folders:
  EduEscape-Unity-Project.zip  the whole project, to open in Unity
  EduEscape-Laptop-Game.zip    the Windows program (build it first: menu EduEscape > 7. Build Windows Program)
  .\scripts\make-packages.ps1 [-Output folder] [-Only Unity|Game] [-Program folder]
#>
param([string]$Output, [ValidateSet('Both', 'Unity', 'Game')][string]$Only = 'Both', [string]$Program)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Output) { $Output = Join-Path (Split-Path -Parent $root) 'EduEscape-Packages' }
if (-not $Program) { $Program = Join-Path $root 'vr-app\Builds\Windows' }
New-Item -ItemType Directory -Force $Output | Out-Null
$work = Join-Path ([IO.Path]::GetTempPath()) ('eduescape-package-' + [guid]::NewGuid().ToString('N'))

function Copy-Folder([string]$From, [string]$To, [string[]]$NoFolders = @(), [string[]]$NoFiles = @()) {
    $arguments = @($From, $To, '/E', '/R:1', '/W:1', '/NFL', '/NDL', '/NJH', '/NJS', '/NP')
    if ($NoFolders) { $arguments += '/XD'; $arguments += $NoFolders }
    if ($NoFiles) { $arguments += '/XF'; $arguments += $NoFiles }
    robocopy @arguments | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy failed: $From" }
}

function Copy-Server([string]$To) {
    Copy-Folder "$root\web" "$To\web" @() @('server.crt', 'server.key')
    Copy-Folder "$root\admin-panel" "$To\admin-panel" @('node_modules', 'dist')
    New-Item -ItemType Directory -Force "$To\laptop" | Out-Null
    Copy-Item "$root\laptop\docker-compose.yml", "$root\laptop\start.ps1" "$To\laptop"
    Copy-Item "$root\laptop\START.bat", "$root\laptop\STOP.bat", "$root\laptop\GUIDE-AR.html" $To
}

function Save-Package([string]$Name) {
    $folder = Join-Path $work $Name
    $private = Get-ChildItem $folder -Recurse -Force -File | Where-Object { $_.Name -in '.env', 'server.key', 'server.crt', 'server.env', 'api-config.json' -or $_.Extension -in '.pfx', '.pem', '.keystore', '.jks' }
    if ($private) { throw "Private files in the package: $($private.FullName -join ', ')" }
    # No value of the local settings file may appear anywhere in the text files.
    $secrets = @(Get-Content "$root\.env" -ErrorAction SilentlyContinue | Where-Object { $_ -match '^(\w*(PASSWORD|KEY))=(.{6,})$' } | ForEach-Object { $Matches[3].Trim() })
    if ($secrets) {
        $found = Get-ChildItem $folder -Recurse -Force -File | Where-Object { $_.Length -lt 2MB -and $_.Extension -in '.cs', '.json', '.md', '.html', '.js', '.ps1', '.yml', '.asset', '.txt', '.example', '.conf', '.sh', '.bat' } |
            Select-String -SimpleMatch -Pattern $secrets -List
        if ($found) { throw "A password from .env appears in: $($found.Path -join ', ')" }
    }
    $zip = Join-Path $Output "$Name.zip"
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $work $Name
    if ($LASTEXITCODE -ne 0) { throw "Zip failed: $Name" }
    Get-Item $zip | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB) } }
}

if ($Only -ne 'Game') {
    $to = Join-Path $work 'EduEscape-Unity-Project'
    Copy-Server $to
    Copy-Folder "$root\backend" "$to\backend" @('bin', 'obj', '.vs', 'TestResults')
    Copy-Folder "$root\docs" "$to\docs"
    Copy-Folder "$root\scripts" "$to\scripts"
    Copy-Item "$root\laptop\START.bat", "$root\laptop\STOP.bat", "$root\laptop\GUIDE-AR.html" "$to\laptop"   # so that scripts\make-packages.ps1 works there too
    Copy-Item "$root\README.md", "$root\docker-compose.yml", "$root\.env.example", "$root\.gitignore" $to
    foreach ($part in 'Assets', 'Packages', 'ProjectSettings') { Copy-Folder "$root\vr-app\$part" "$to\vr-app\$part" @() @('api-config.json', 'api-config.json.meta') }
    # The link to the owner's Unity account is of no use to others and makes Unity ask questions.
    $file = "$to\vr-app\ProjectSettings\ProjectSettings.asset"
    $text = [IO.File]::ReadAllText($file) -replace '(?m)^(  (cloudProjectId|organizationId|projectName):).*$', '$1 '
    [IO.File]::WriteAllText($file, $text)
    Save-Package 'EduEscape-Unity-Project'
}
if ($Only -ne 'Unity') {
    if (-not (Test-Path "$Program\EduEscapeVR.exe")) { throw "Build the Windows program first ($Program)" }
    $to = Join-Path $work 'EduEscape-Laptop-Game'
    Copy-Server $to
    Copy-Folder "$root\backend\EduEscape.Api" "$to\backend\EduEscape.Api" @('bin', 'obj', '.vs')
    Copy-Folder $Program "$to\Game" @('*DoNotShip*', '*DontShipIt*') @('api-config.json', 'api-config.json.meta')
    Save-Package 'EduEscape-Laptop-Game'
}
