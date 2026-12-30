<#
.SYNOPSIS
  Sees that every file of ours in a published app is signed, by the same signer.
.DESCRIPTION
  Which files are ours is looked up in the app's list of its parts (SolarSystem3D.App.deps.json), so that a new project cannot be forgotten: release.yml must then name its file under "Sign", or this fails.
.PARAMETER WhatIsOurs
  Only lists the files.
#>
param([Parameter(Mandatory)] [string] $PublishDir, [switch] $WhatIsOurs)
$ErrorActionPreference = 'Stop'
$parts = Get-Content (Join-Path $PublishDir 'SolarSystem3D.App.deps.json') -Raw | ConvertFrom-Json -AsHashtable
$target = $parts.targets[$parts.runtimeTarget.name]
$ours = @('SolarSystem3D.App.exe', 'webgpu_dawn.dll') # the starter, and Dawn, which is no .NET project
foreach ($name in $parts.libraries.Keys) {
    if ($parts.libraries[$name].type -eq 'project' -and $target[$name].runtime) { $ours += $target[$name].runtime.Keys | ForEach-Object { Split-Path $_ -Leaf } }
}
$ours = @($ours | Sort-Object -Unique)
if ($ours.Count -lt 8) { throw "Only $($ours.Count) files of ours were found: $($ours -join ', ')." }
if ($WhatIsOurs) { return $ours }

$signatures = @($ours | ForEach-Object { Get-AuthenticodeSignature (Join-Path $PublishDir $_) })
$bad = @($signatures | Where-Object Status -ne 'Valid')
if ($bad) { $bad | Format-Table Path, Status, StatusMessage; throw "$($bad.Count) files of ours are not signed. Are they named under ""Sign"" in release.yml?" }
$signers = @($signatures | ForEach-Object { $_.SignerCertificate.Subject } | Sort-Object -Unique)
if ($signers.Count -ne 1) { throw "There is more than one signer: $($signers -join ' | ')" }
"$($ours.Count) files of ours are signed by $($signers[0])"
