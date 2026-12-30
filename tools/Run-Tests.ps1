#Requires -Version 7
<#
.SYNOPSIS
  Builds once, then runs all tests, on several cores.

.DESCRIPTION
  The tests of the window share one thread of their process, and so do those of the missions, so one process uses one core however many there are. This script runs them as several
  processes, each with some of the test classes, or some of the tests of a very slow class. They are shared out by the times in tools/test-times.csv. The last part of each
  runs everything that no other part names, so a new test always runs, and no test runs twice.

  The core tests, which use every core by themselves, run first. The tests with a limit in milliseconds or in memory run at the end, one part after another, when nothing else does.

  Ends with exit code 1 if a test fails, if a part does not finish, or if a part runs no test at all.

.PARAMETER Set
  Full: every test. This is what counts before a merge and a release.
  Quick: for daily work. Without the tests that go through all missions (each would take minutes), and without those with a limit in milliseconds or in memory.
  Core: only the tests of the calculations and of the panels' texts, without limits in milliseconds. They need no window and no graphics card: GitHub runs them on Windows and on a Mac (.github/workflows/tests.yml).

.PARAMETER MissionParts
  How many processes share the tests of the missions.

.PARAMETER WindowParts
  How many processes share the tests of the window.

.PARAMETER NoBuild
  Uses what was built last.

.PARAMETER SaveTimes
  Writes the times measured in this run to tools/test-times.csv, if everything passes. Use it when test classes are added or become much slower.

.EXAMPLE
  pwsh tools/Run-Tests.ps1

.EXAMPLE
  pwsh tools/Run-Tests.ps1 -Set Quick
#>
[CmdletBinding()]
param(
    [ValidateSet('Full', 'Quick', 'Core')][string]$Set = 'Full',
    [ValidateRange(1, 16)][int]$MissionParts = 5,
    [ValidateRange(1, 16)][int]$WindowParts = 3,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [switch]$NoBuild,
    [switch]$SaveTimes
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$coreProject = Join-Path $root 'tests/SolarSystem3D.Tests/SolarSystem3D.Tests.csproj'
$presentationProject = Join-Path $root 'tests/SolarSystem3D.Presentation.Tests/SolarSystem3D.Presentation.Tests.csproj'
$drawingProject = Join-Path $root 'tests/SolarSystem3D.Drawing.Tests/SolarSystem3D.Drawing.Tests.csproj'
$desktopProject = Join-Path $root 'tests/SolarSystem3D.Desktop.Tests/SolarSystem3D.Desktop.Tests.csproj'
$missionProject = Join-Path $root 'tests/SolarSystem3D.Desktop.MissionTests/SolarSystem3D.Desktop.MissionTests.csproj'
$timesFile = Join-Path $PSScriptRoot 'test-times.csv'
$results = Join-Path $root 'artifacts/tests' # not in git

# Tests that run only when asked for.
$coreFilter = 'Category!=Network'

# Core tests with a limit in milliseconds: they run after all the others, one at a time. Add new ones here.
$timed = @(
    'MissionGeometryTests.ApoapsesAreTheFarthestPointOfEachOrbit'
    'MissionGeometryTests.LongOrbitLineShowsTwoOrbits'
    'MoonStayTests.GrailsYearIsTightAtOnce'
    'SearchTests.ASearchInTheLargestCatalogIsQuick'
    'ShapeTests.HeightsAreQuick'
    'ThousandsOfOrbitsTests.AtMostThreeHundredOrbitsAreDrawn'
    'ThousandsOfOrbitsTests.FromTheSunATightStayIsCutLikeItsPlanet'
) | ForEach-Object { "SolarSystem3D.Tests.$_" }

# A class that takes longer than this, in seconds, is shared out test by test.
$longClass = 400
$oneAtATime = ' -- xUnit.ParallelizeTestCollections=false'

$clock = [Diagnostics.Stopwatch]::StartNew()
function Format-Time([double]$Seconds) { '{0}:{1:00}' -f [int][Math]::Floor($Seconds / 60), [int][Math]::Floor($Seconds % 60) }

if (-not $NoBuild) {
    foreach ($project in @($coreProject, $presentationProject) + $(if ($Set -ne 'Core') { $drawingProject, $desktopProject, $missionProject })) {
        dotnet build $project -c $Configuration --nologo -v quiet "-clp:ErrorsOnly;NoSummary"
        if ($LASTEXITCODE -ne 0) { Write-Host 'The build failed.' -ForegroundColor Red; exit 1 }
    }
    Write-Host "Built in $(Format-Time $clock.Elapsed.TotalSeconds)."
}

$known = @(Import-Csv $timesFile | ForEach-Object {
    [pscustomobject]@{
        Project = if ($_.Class -like 'SolarSystem3D.Desktop.Tests.*') { $desktopProject } else { $missionProject }
        Name = if ($_.Test) { "$($_.Class).$($_.Test)" } else { $_.Class }
        Is = if ($_.Test) { "FullyQualifiedName=$($_.Class).$($_.Test)" } else { "FullyQualifiedName~$($_.Class)." }
        IsNot = if ($_.Test) { "FullyQualifiedName!=$($_.Class).$($_.Test)" } else { "FullyQualifiedName!~$($_.Class)." }
        Seconds = [double]::Parse($_.Seconds, [Globalization.CultureInfo]::InvariantCulture)
    }
})

# One test at a time in each process: side by side they would only wait for the one thread of the window, and their times would count the waiting.
function New-Run($Name, $Project, $Turn, $Filter, $Settings = $oneAtATime) { [pscustomobject]@{ Name = $Name; Project = $Project; Settings = $Settings; Turn = $Turn; Filter = $Filter } }

# Shares out the classes and tests of a project: the slowest first, each to the part with the least to do.
function New-Parts($Name, $Project, [int]$Parts, $Turn, $Always) {
    $bins = @(1..$Parts | ForEach-Object { [pscustomobject]@{ Seconds = 0.0; Work = @() } })
    foreach ($work in $known | Where-Object Project -eq $Project | Sort-Object Seconds -Descending) {
        $bin = $bins | Sort-Object Seconds | Select-Object -First 1
        $bin.Seconds += $work.Seconds
        $bin.Work += $work
    }
    # The part with the least to do is the last one, which also gets the tests that have no time yet.
    $bins = @($bins | Sort-Object Seconds -Descending)
    for ($k = 0; $k -lt $Parts; $k++) {
        if ($k -lt $Parts - 1) {
            if ($bins[$k].Work.Count -eq 0) { continue }
            $mine = '&(' + ($bins[$k].Work.Is -join '|') + ')'
        }
        else { $mine = -join ($bins | Select-Object -First ($Parts - 1) | ForEach-Object { $_.Work } | ForEach-Object { "&$($_.IsNot)" }) }
        New-Run "$Name $($k + 1) of $Parts" $Project $Turn ($Always + $mine)
    }
}

# Go through all missions, for minutes: not in a quick run. Add new ones here.
$long = if ($Set -ne 'Quick') { '' } else {
    -join ('PlayedToItsEnd', 'NoDragTakesTheCameraUnderAnyGround', 'TheSameView', 'NearTheGroundThereIsANameOrASentence', 'AllMissionTextCanBeReadAndNothingCoversTheCraft', 'TheBarKeepsItsHeight',
        'InTheWholePathNothingCoversTheCraft', 'CraftBehindTests.', 'GalileoSceneTests.', 'MissionSceneLandingTests.' | ForEach-Object { "&FullyQualifiedName!~$_" })
}

# With a limit in milliseconds or in memory: alone.
$speed = 'FullyQualifiedName~SceneSpeedTests.'
$memory = 'FullyQualifiedName~CardMemoryTests.'
$cardSpeed = 'FullyQualifiedName~CardSpeedTests.'
$runs = @(
    New-Run 'core' $coreProject 1 ($coreFilter + -join ($timed | ForEach-Object { "&FullyQualifiedName!=$_" })) ''
    New-Run 'presentation' $presentationProject 1 $coreFilter ''
    New-Parts 'missions' $missionProject $MissionParts 2 ('FullyQualifiedName!~Stall&FullyQualifiedName!~AsQuickAsVoyagers' + $long)
    New-Parts 'window' $desktopProject $WindowParts 2 (($speed -replace '~', '!~') + $long)
    New-Run 'drawing' $drawingProject 2 (($memory, $cardSpeed -replace '~', '!~') -join '&')
    New-Run 'core, timed' $coreProject 3 (($timed | ForEach-Object { "FullyQualifiedName=$_" }) -join '|')
    New-Run 'scene, timed' $desktopProject 4 $speed
    New-Run 'missions, timed' $missionProject 5 'FullyQualifiedName~Stall|FullyQualifiedName~AsQuickAsVoyagers'
    New-Run 'card memory' $drawingProject 6 $memory
    New-Run 'card, timed' $drawingProject 7 $cardSpeed
)

if ($Set -ne 'Full') {
    if ($SaveTimes) { throw 'Only a full run can save the times.' }
    $runs = @($runs | Where-Object { $_.Turn -le $(if ($Set -eq 'Core') { 1 } else { 2 }) })
}
if (Test-Path $results) { Remove-Item $results -Recurse -Force }
$null = New-Item -ItemType Directory $results

function Read-Run($Run) {
    $Run | Add-Member Seconds $clock.Elapsed.TotalSeconds
    $Run | Add-Member Tests @()
    $trx = Join-Path $results "$($Run.File).trx"
    if (Test-Path $trx) {
        $xml = New-Object Xml.XmlDocument
        $xml.Load($trx)
        $classes = @{}
        foreach ($test in $xml.GetElementsByTagName('UnitTest')) { $classes[$test.id] = $test.TestMethod }
        $Run.Tests = @(foreach ($test in $xml.GetElementsByTagName('UnitTestResult')) {
            [pscustomobject]@{
                Class = $classes[$test.testId].className; Test = $classes[$test.testId].name; Name = $test.testName; Outcome = $test.outcome
                Seconds = if ($test.duration) { [TimeSpan]::Parse($test.duration, [Globalization.CultureInfo]::InvariantCulture).TotalSeconds } else { 0 }
                Message = if ($test.outcome -eq 'Failed') { $test.Output.ErrorInfo.Message } else { '' }
            }
        })
    }
    $passed = @($Run.Tests | Where-Object Outcome -eq 'Passed').Count
    $failed = @($Run.Tests | Where-Object Outcome -eq 'Failed')
    $skipped = $Run.Tests.Count - $passed - $failed.Count
    # A filter that matches nothing makes dotnet test succeed, so what ran is counted.
    $Run | Add-Member Problem $(
        if ($failed.Count -gt 0) { "$($failed.Count) failed" }
        elseif ($Run.Process.ExitCode -ne 0) { "dotnet test ended with code $($Run.Process.ExitCode)" }
        elseif ($passed -eq 0) { 'no test ran' }
        else { '' })
    $line = '{0,-16} {1,5} passed, {2} failed, {3} skipped, after {4}' -f $Run.Name, $passed, $failed.Count, $skipped, (Format-Time $Run.Seconds)
    if ($Run.Problem) {
        Write-Host "$line  FAILED: $($Run.Problem). Log: $(Join-Path $results "$($Run.File).log")" -ForegroundColor Red
        foreach ($test in $failed) { Write-Host "  $($test.Name)`n    $($test.Message -replace '\r?\n', "`n    ")" -ForegroundColor Red }
    }
    else { Write-Host $line }
}

function Start-Run($Run) {
    $Run | Add-Member File ($Run.Name -replace '\W+', '-')
    $arguments = 'test "{0}" --no-build --nologo -c {1} --filter "{2}" --results-directory "{3}" --logger "trx;LogFileName={4}.trx"{5}' -f
        $Run.Project, $Configuration, $Run.Filter, $results, $Run.File, $Run.Settings
    $process = Start-Process dotnet $arguments -NoNewWindow -PassThru -RedirectStandardOutput (Join-Path $results "$($Run.File).log") `
        -RedirectStandardError (Join-Path $results "$($Run.File).errors.log")
    $null = $process.Handle # keeps the exit code readable after the process has ended
    $Run | Add-Member Process $process
}

try {
    Write-Host $(if ($Set -eq 'Core') { 'Running the core tests ...' } else { 'Running the core tests, then those of the missions, the window and the drawing ...' })
    foreach ($turn in $runs.Turn | Sort-Object -Unique) {
        $waiting = @($runs | Where-Object Turn -eq $turn)
        foreach ($run in $waiting) { Start-Run $run }
        while ($waiting) {
            Start-Sleep -Milliseconds 500
            $ended = @($waiting | Where-Object { $_.Process.HasExited })
            foreach ($run in $ended) { Read-Run $run }
            $waiting = @($waiting | Where-Object { $_ -notin $ended })
        }
    }
}
finally {
    # After Ctrl+C: ends what this script started, with the processes that those started.
    foreach ($run in $runs) {
        if ($run.PSObject.Properties['Process'] -and -not $run.Process.HasExited) { $run.Process.Kill($true) }
    }
}

$tests = @($runs | ForEach-Object { $_.Tests })
$bad = @($runs | Where-Object Problem)
$total = '{0} tests: {1} passed, {2} failed, {3} skipped, in {4}.' -f $tests.Count, @($tests | Where-Object Outcome -eq 'Passed').Count,
    @($tests | Where-Object Outcome -eq 'Failed').Count, @($tests | Where-Object { $_.Outcome -notin 'Passed', 'Failed' }).Count, (Format-Time $clock.Elapsed.TotalSeconds)

$shared = @($runs | Where-Object { $_.Turn -eq 2 -and $_.Project -in $missionProject, $desktopProject } | ForEach-Object { $_.Tests })
if ($SaveTimes -and $bad.Count -eq 0) {
    $times = foreach ($class in $shared | Group-Object Class) {
        $seconds = ($class.Group | Measure-Object Seconds -Sum).Sum
        if ($seconds -le $longClass) { [pscustomobject]@{ Class = $class.Name; Test = ''; Seconds = $seconds } }
        else {
            foreach ($test in $class.Group | Group-Object Test) {
                [pscustomobject]@{ Class = $class.Name; Test = $test.Name; Seconds = ($test.Group | Measure-Object Seconds -Sum).Sum }
            }
        }
    }
    $lines = @('Class,Test,Seconds') + @($times | Sort-Object Class, Test |
        ForEach-Object { [string]::Format([Globalization.CultureInfo]::InvariantCulture, '{0},{1},{2:F1}', $_.Class, $_.Test, $_.Seconds) })
    [IO.File]::WriteAllLines($timesFile, $lines)
    Write-Host "Wrote $timesFile."
}
else {
    $new = @($shared | Where-Object { $_.Class -notin $known.Name -and "$($_.Class).$($_.Test)" -notin $known.Name })
    if ($new.Count -gt 0) {
        Write-Host ('Tests that have no time yet, in {0}: {1}, {2:F0} s in all. They ran in the last part; -SaveTimes shares them out.' -f
            (($new.Class | ForEach-Object { $_.Split('.')[-1] } | Sort-Object -Unique) -join ', '), $new.Count, ($new | Measure-Object Seconds -Sum).Sum)
    }
}

if ($bad.Count -gt 0) {
    Write-Host "FAILED: $(($bad | ForEach-Object { "$($_.Name) ($($_.Problem))" }) -join '; '). $total" -ForegroundColor Red
    exit 1
}
Write-Host "All passed. $total" -ForegroundColor Green
