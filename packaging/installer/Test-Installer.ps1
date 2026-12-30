<#
.SYNOPSIS
  Tests SolarSystem3D-Setup.exe on a build computer: installs a released version, sees that an installer whose program cannot draw changes
  nothing, upgrades with the new installer, checks every installed file, has the installed app draw three pictures, and uninstalls it.
.NOTES
  It really installs and uninstalls the program, so it only runs on GitHub's build computers (release.yml), never on somebody's own.
#>
param(
    [Parameter(Mandatory)] [string] $Setup,
    [Parameter(Mandatory)] [string] $PublishDir,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $PictureDir,
    # The installer of a released version, to upgrade from.
    [string] $OldSetup,
    # An installer of the same program with a damaged webgpu_dawn.dll.
    [string] $DamagedSetup
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'This test installs and uninstalls the program, so it only runs on GitHub Actions.' }

$app = Join-Path $env:ProgramFiles 'Qapow\SolarSystem3D'
$key = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{C12B7F10-6676-5F9D-B498-1A752AF4B8D6}_is1'

function Invoke-Program([string] $Path, [string[]] $Arguments, [int] $Minutes) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -PassThru
    $null = $process.Handle # without this the exit code is not kept
    if (-not $process.WaitForExit($Minutes * 60000)) { $process.Kill(); throw "$Path did not finish within $Minutes minutes." }
    $process.ExitCode
}

function Invoke-Setup([string] $Path, [string[]] $More = @()) {
    $log = Join-Path $env:RUNNER_TEMP 'setup.log'
    $code = Invoke-Program $Path (@('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "`"/LOG=$log`"") + $More) 8
    $checks = Select-String -Path $log -Pattern 'The check|cannot draw' | ForEach-Object Line
    if ($checks) { $checks | Write-Host }
    $code
}

function Install-App([string] $Path, [string[]] $More = @()) {
    $code = Invoke-Setup $Path $More
    if ($code -ne 0) { throw "$Path ended with exit code $code." }
    (Get-ItemProperty $key).DisplayVersion
}

# Every file in the program's folder, with its SHA-256.
function Get-Installed {
    $all = @{}
    Get-ChildItem $app -Recurse -File | ForEach-Object { $all[[IO.Path]::GetRelativePath($app, $_.FullName)] = (Get-FileHash $_.FullName).Hash }
    $all
}

$menu = "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Qapow"
$desktop = [Environment]::GetFolderPath('CommonDesktopDirectory')
$own = 'my notes.txt'

if ($OldSetup) {
    "Installed the released version: $(Install-App $OldSetup @('/TASKS=desktopicon'))"
    'Something of the user' | Set-Content (Join-Path $app $own)
}
if ($DamagedSetup) {
    if (-not $OldSetup) { throw 'The test of the damaged installer needs the released version.' }
    $before = Get-Installed
    $code = Invoke-Setup $DamagedSetup
    if ($code -ne 7) { throw "An installer whose program cannot draw ended with exit code $code, not 7." }
    $after = Get-Installed
    $changed = @($before.Keys + $after.Keys | Select-Object -Unique | Where-Object { $before[$_] -ne $after[$_] })
    if ($changed) { $changed; throw "It changed $($changed.Count) files of the released version." }
    "An installer whose program cannot draw stopped, and all $($before.Count) files are as before."
}

# Without the box for a desktop icon: who had one of version 1 gets one all the same.
$installed = Install-App $Setup @('/MERGETASKS=!desktopicon')
if ($installed -ne $Version) { throw "Windows lists version $installed, not $Version." }
"Installed the new version: $installed"

$source = (Resolve-Path $PublishDir).Path
$files = Get-ChildItem $source -Recurse -File
$wrong = $files | Where-Object {
    $copy = Join-Path $app ([IO.Path]::GetRelativePath($source, $_.FullName))
    -not (Test-Path $copy) -or (Get-FileHash $copy).Hash -ne (Get-FileHash $_.FullName).Hash
}
if ($wrong) { $wrong.FullName; throw "$(@($wrong).Count) files are missing or different in $app." }
"All $($files.Count) files are in place."
$expected = @($files | ForEach-Object { [IO.Path]::GetRelativePath($source, $_.FullName) }) + $own
$others = @((Get-Installed).Keys | Where-Object { $_ -notin $expected -and $_ -notlike 'unins*' })
if ($others) { $others; throw "$($others.Count) files of an older version are still there." }
$empty = @(Get-ChildItem $app -Recurse -Directory | Where-Object { -not (Get-ChildItem $_.FullName) })
if ($empty) { $empty.FullName; throw 'Empty folders of an older version are still there.' }
if ($OldSetup -and -not (Test-Path (Join-Path $app $own))) { throw 'A file that is not ours was deleted.' }
$entries = @(Get-ChildItem $menu -Filter '*Solar*' | ForEach-Object Name)
if (($entries -join '|') -ne 'Qapow Solar System 3D.lnk') { throw "The Start menu has: $($entries -join ', ')" }
$icons = @(Get-ChildItem $desktop -Filter '*Solar*' | ForEach-Object Name)
if ($OldSetup -and ($icons -join '|') -ne 'Qapow Solar System 3D.lnk') { throw "The desktop has: $($icons -join ', ')" }
'The old files are gone, and the shortcuts have the new name.'

New-Item -ItemType Directory -Force $PictureDir | Out-Null
$pictures = [ordered]@{
    'huygens-on-titan.png' = 'Titan', '2005-01-14T13:00:00Z', '--mission', 'cassini-huygens', '--craft', 'huygens', '--names'
    'jupiter.png'          = 'Jupiter', '2026-12-17T12:00:00Z', '--from-sun'
    'about.png'            = 'Earth', '2026-12-17T12:00:00Z', '--about'
}
foreach ($name in $pictures.Keys) {
    $png = Join-Path (Resolve-Path $PictureDir).Path $name
    $body, $date, $rest = $pictures[$name]
    $code = Invoke-Program "$app\SolarSystem3D.App.exe" (@('--snapshot', $body, $date, "`"$png`"") + $rest + @('--size', '1000x640')) 5
    if ($code -ne 0 -or -not (Test-Path $png)) {
        if (Test-Path "$png.txt") { Get-Content "$png.txt" }
        throw "The installed app did not draw $name (exit code $code)."
    }
    "The installed app drew $name, $((Get-Item $png).Length) bytes."
}

$code = Invoke-Program "$app\unins000.exe" @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') 5
if ($code -ne 0) { throw "The uninstaller ended with exit code $code." }
$deadline = (Get-Date).AddMinutes(1) # the uninstaller finishes in a copy of itself
while ((Test-Path "$app\SolarSystem3D.App.exe") -or (Test-Path $key) -or (Test-Path "$app\unins*")) {
    if ((Get-Date) -gt $deadline) { throw "The uninstaller left the program in $app." }
    Start-Sleep -Milliseconds 500
}
'Uninstalled.'
$left = @(Get-ChildItem $app -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object Name)
if ($OldSetup -and ($left -join '|') -ne $own) { throw "The uninstaller left: $($left -join ', ')" }
if (Test-Path "$menu\Qapow Solar System 3D.lnk") { throw 'The uninstaller left the Start menu entry.' }
