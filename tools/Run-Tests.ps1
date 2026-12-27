#Requires -Version 7
<#
.SYNOPSIS
  Builds once, then runs the core tests and the app tests at the same time, on several cores, and after them those of the new app for Windows and the Mac.

.DESCRIPTION
  Every app test that uses WPF runs on one thread of its process, so one process uses one core however many there are. This script runs the app tests
  as several processes, each with some of the test classes, or some of the tests of a very slow class. They are shared out by the times in
  tools/test-times.csv. The last part runs everything that no other part names, so a new test always runs, and no test runs twice.

  The new app's tests come next: those of the drawing, and those of the window in two processes, as its tests share a thread too.

  The tests with a limit in milliseconds or in memory run at the end, one part after another, when nothing else does. The tests that time the app's frames are left out: the README says
  how to run them, alone.

  Ends with exit code 1 if a test fails, if a part does not finish, or if a part runs no test at all.

.PARAMETER Parts
  How many processes share the app tests.

.PARAMETER NoBuild
  Uses what was built last.

.PARAMETER SaveTimes
  Writes the times measured in this run to tools/test-times.csv, if everything passes. Use it when test classes are added or become much slower.

.PARAMETER NewAppOnly
  Runs only the tests of the new app and of its drawing. For a change that touches nothing else.

.EXAMPLE
  pwsh tools/Run-Tests.ps1
#>
[CmdletBinding()]
param(
    [ValidateRange(1, 16)][int]$Parts = 4,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [switch]$NoBuild,
    [switch]$SaveTimes,
    [switch]$NewAppOnly
)
if ($NewAppOnly -and $SaveTimes) { throw 'The times to save are those of the old app.' }

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$coreProject = Join-Path $root 'tests\SolarSystem3D.Tests\SolarSystem3D.Tests.csproj'
$appProject = Join-Path $root 'tests\SolarSystem3D.App.Tests\SolarSystem3D.App.Tests.csproj'
$drawingProject = Join-Path $root 'tests\SolarSystem3D.Drawing.Tests\SolarSystem3D.Drawing.Tests.csproj'
$desktopProject = Join-Path $root 'tests\SolarSystem3D.Desktop.Tests\SolarSystem3D.Desktop.Tests.csproj'
$missionProject = Join-Path $root 'tests\SolarSystem3D.Desktop.MissionTests\SolarSystem3D.Desktop.MissionTests.csproj'
$timesFile = Join-Path $PSScriptRoot 'test-times.csv'
$results = Join-Path $root 'artifacts\tests' # not in git

# Tests that must run alone (timed), or only when asked for.
$coreFilter = 'Category!=Network'
$appFilter = 'Category!=Network&Category!=PlayThrough&FullyQualifiedName!~DoesNotStall&FullyQualifiedName!~AsQuickAsVoyagers&FullyQualifiedName!~ADateIn2012'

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
    foreach ($project in $coreProject, $appProject, $drawingProject, $desktopProject, $missionProject) {
        dotnet build $project -c $Configuration --nologo -v quiet "-clp:ErrorsOnly;NoSummary"
        if ($LASTEXITCODE -ne 0) { Write-Host 'The build failed.' -ForegroundColor Red; exit 1 }
    }
    Write-Host "Built in $(Format-Time $clock.Elapsed.TotalSeconds)."
}

# Shares out the classes and tests: the slowest first, each to the part with the least to do.
$known = @(Import-Csv $timesFile | ForEach-Object {
    [pscustomobject]@{
        Name = if ($_.Test) { "$($_.Class).$($_.Test)" } else { $_.Class }
        Is = if ($_.Test) { "FullyQualifiedName=$($_.Class).$($_.Test)" } else { "FullyQualifiedName~$($_.Class)." }
        IsNot = if ($_.Test) { "FullyQualifiedName!=$($_.Class).$($_.Test)" } else { "FullyQualifiedName!~$($_.Class)." }
        Seconds = [double]::Parse($_.Seconds, [Globalization.CultureInfo]::InvariantCulture)
    }
})
$bins = @(1..$Parts | ForEach-Object { [pscustomobject]@{ Seconds = 0.0; Work = @() } })
foreach ($work in $known | Sort-Object Seconds -Descending) {
    $bin = $bins | Sort-Object Seconds | Select-Object -First 1
    $bin.Seconds += $work.Seconds
    $bin.Work += $work
}
# The part with the least to do is the last one, which also gets the tests that have no time yet.
$bins = @($bins | Sort-Object Seconds -Descending)

$runs = @([pscustomobject]@{
    Name = 'core'; Project = $coreProject; Settings = ''; Turn = 1
    Filter = $coreFilter + -join ($timed | ForEach-Object { "&FullyQualifiedName!=$_" })
})
for ($k = 0; $k -lt $Parts; $k++) {
    if ($k -lt $Parts - 1) {
        if ($bins[$k].Work.Count -eq 0) { continue }
        $mine = '&(' + ($bins[$k].Work.Is -join '|') + ')'
    }
    else { $mine = -join ($bins | Select-Object -First ($Parts - 1) | ForEach-Object { $_.Work } | ForEach-Object { "&$($_.IsNot)" }) }
    # One test at a time in each process: side by side they would only wait for the one WPF thread, and their times would count the waiting.
    $runs += [pscustomobject]@{ Name = "app $($k + 1) of $Parts"; Project = $appProject; Settings = $oneAtATime; Turn = 1; Filter = $appFilter + $mine }
}
# The last part of the window's tests has every class that the others do not name.
$window = 'ControllerTests', 'MainWindowTests', 'SnapshotTests'
$panels = 'MissionPanelsTests', 'StepTests'
# The same tests of the missions as the app for Windows has, on the new app. Those marked part2 or part3 need missions that are not in it yet.
$missions = 'NewApp!=part2&NewApp!=part3&FullyQualifiedName!~Stall&FullyQualifiedName!~AsQuickAsVoyagers'
$missionParts = [ordered]@{ 1 = 'MissionSceneTests.A', 'MissionSceneTests.B', 'MissionSceneTests.C', 'MissionSceneTests.D', 'MissionSceneTests.E', 'MissionSceneTests.F', 'MissionSceneTests.G', 'MissionSceneTests.H'
    2 = 'JunoSceneTests.', 'CraftBehindTests.', 'PlanetLapseTests.', 'WholePathDashesTests.'; 3 = 'PlayThroughTests.', 'ViewsOf181Tests.' }
$speed = 'FullyQualifiedName~SceneSpeedTests.'
$memory = 'FullyQualifiedName~CardMemoryTests.'
$cardSpeed = 'FullyQualifiedName~CardSpeedTests.'
function New-Run($Name, $Project, $Turn, $Filter) { [pscustomobject]@{ Name = $Name; Project = $Project; Settings = $oneAtATime; Turn = $Turn; Filter = $Filter } }
$runs += New-Run 'drawing' $drawingProject 2 (($memory, $cardSpeed -replace '~', '!~') -join '&')
$runs += New-Run 'window 1 of 3' $desktopProject 2 (($window | ForEach-Object { "FullyQualifiedName~Tests.$_." }) -join '|')
$runs += New-Run 'window 2 of 3' $desktopProject 2 (($panels | ForEach-Object { "FullyQualifiedName~Tests.$_." }) -join '|')
$runs += New-Run 'window 3 of 3' $desktopProject 2 (($speed -replace '~', '!~') + -join ($window + $panels | ForEach-Object { "&FullyQualifiedName!~Tests.$_." }))
foreach ($part in $missionParts.Keys) {
    $runs += New-Run "missions $part of 4" $missionProject 2 ("$missions&(" + (($missionParts[$part - 1] | ForEach-Object { "FullyQualifiedName~Tests.$_" }) -join '|') + ')')
}
$runs += New-Run 'missions 4 of 4' $missionProject 2 ($missions + -join ($missionParts.Values | ForEach-Object { $_ } | ForEach-Object { "&FullyQualifiedName!~Tests.$_" }))
$runs += New-Run 'core, timed' $coreProject 3 (($timed | ForEach-Object { "FullyQualifiedName=$_" }) -join '|')
$runs += New-Run 'scene, timed' $desktopProject 4 $speed
$runs += New-Run 'missions, timed' $missionProject 5 'NewApp!=part2&NewApp!=part3&(FullyQualifiedName~Stall|FullyQualifiedName~AsQuickAsVoyagers)'
$runs += New-Run 'card memory' $drawingProject 6 $memory
$runs += New-Run 'card, timed' $drawingProject 7 $cardSpeed
if ($NewAppOnly) { $runs = @($runs | Where-Object Project -in $drawingProject, $desktopProject, $missionProject) }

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
    $line = '{0,-13} {1,5} passed, {2} failed, {3} skipped, after {4}' -f $Run.Name, $passed, $failed.Count, $skipped, (Format-Time $Run.Seconds)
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
    Write-Host "Running the core tests and $Parts parts of the app tests, then the new app's ..."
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
        if ($run.PSObject.Properties['Process'] -and -not $run.Process.HasExited) { $null = taskkill /T /F /PID $run.Process.Id 2>&1 }
    }
}

$tests = @($runs | ForEach-Object { $_.Tests })
$bad = @($runs | Where-Object Problem)
$total = '{0} tests: {1} passed, {2} failed, {3} skipped, in {4}.' -f $tests.Count, @($tests | Where-Object Outcome -eq 'Passed').Count,
    @($tests | Where-Object Outcome -eq 'Failed').Count, @($tests | Where-Object { $_.Outcome -notin 'Passed', 'Failed' }).Count, (Format-Time $clock.Elapsed.TotalSeconds)

$appTests = @($runs | Where-Object Project -eq $appProject | ForEach-Object { $_.Tests })
if ($SaveTimes -and $bad.Count -eq 0) {
    $times = foreach ($class in $appTests | Group-Object Class) {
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
    $new = @($appTests | Where-Object { $_.Class -notin $known.Name -and "$($_.Class).$($_.Test)" -notin $known.Name })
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
