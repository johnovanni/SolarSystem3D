<#
.SYNOPSIS
  Tests SolarSystem3D-Setup.exe on a build computer: installs the latest released version, upgrades it with the new installer, checks every
  installed file, has the installed app draw two pictures, and uninstalls it.
.NOTES
  It really installs and uninstalls the program, so it only runs on GitHub's build computers (release.yml), never on somebody's own.
#>
param(
    [Parameter(Mandatory)] [string] $Setup,
    [Parameter(Mandatory)] [string] $PublishDir,
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $PictureDir,
    [string] $OldSetup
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

function Install-App([string] $Path) {
    $code = Invoke-Program $Path @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') 5
    if ($code -ne 0) { throw "$Path ended with exit code $code." }
    (Get-ItemProperty $key).DisplayVersion
}

if ($OldSetup) { "Installed the released version: $(Install-App $OldSetup)" }

$installed = Install-App $Setup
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
if (-not (Test-Path "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\Qapow\Solar System 3D.lnk")) { throw 'There is no Start menu entry.' }

New-Item -ItemType Directory -Force $PictureDir | Out-Null
$pictures = [ordered]@{
    'huygens-on-titan.png' = 'Titan', '2005-01-14T13:00:00Z', '--mission', 'cassini-huygens', '--craft', 'huygens', '--names'
    'jupiter.png'          = 'Jupiter', '2026-12-17T12:00:00Z', '--from-sun'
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
while ((Test-Path "$app\SolarSystem3D.App.exe") -or (Test-Path $key)) {
    if ((Get-Date) -gt $deadline) { throw "The uninstaller left the program in $app." }
    Start-Sleep -Milliseconds 500
}
'Uninstalled.'
