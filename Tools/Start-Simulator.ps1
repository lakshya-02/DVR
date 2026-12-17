param(
    [switch]$Probe,
    [switch]$ResolveOnly,
    [ValidatePattern('^http://127\.0\.0\.1:[0-9]{1,5}$')][string]$FixtureOrigin,
    [string]$SimulatorRoot = (Join-Path $env:ProgramFiles 'MetaXRSimulator')
)
$ErrorActionPreference = 'Stop'
$candidates = Get-ChildItem -LiteralPath $SimulatorRoot -Directory |
    Where-Object { $_.Name -match '^v\d+(\.\d+){1,3}$' } |
    Sort-Object { [version]$_.Name.Substring(1) } -Descending
$installation = foreach ($candidate in $candidates) {
    $runtime = Join-Path $candidate.FullName 'meta_openxr_simulator.json'
    $config = Join-Path $candidate.FullName 'config/sim_core_configuration.json'
    if (!(Test-Path -LiteralPath $runtime -PathType Leaf) -or !(Test-Path -LiteralPath $config -PathType Leaf)) { continue }
    try {
        $manifest = Get-Content -LiteralPath $runtime -Raw | ConvertFrom-Json
        $library = $manifest.runtime.library_path
        if (!$library) { continue }
        if (![IO.Path]::IsPathRooted($library)) { $library = Join-Path $candidate.FullName $library }
        if (!(Test-Path -LiteralPath $library -PathType Leaf)) { continue }
        [pscustomobject]@{ Version = $candidate.Name; Runtime = $runtime; Config = $config }
        break
    } catch { Write-Verbose "Skipping invalid simulator manifest $runtime" }
}
if (!$installation) { throw "No complete Meta XR Simulator installation in $SimulatorRoot." }
if ($ResolveOnly) { $installation; return }
if ($FixtureOrigin -and !$Probe) { throw '-FixtureOrigin requires -Probe.' }
$project = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt') -First 1) -split ' ')[1]
$editor = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$version/Editor/Unity.exe"
if (!(Test-Path -LiteralPath $editor -PathType Leaf)) { throw "Missing pinned Unity Editor $editor." }
if (Test-Path (Join-Path $project 'Temp/UnityLockfile')) { throw 'Close the project in Unity before using the launcher.' }
$launch = [Diagnostics.ProcessStartInfo]::new()
$launch.FileName = $editor
$launch.UseShellExecute = $false
$launch.WorkingDirectory = $project
$launch.EnvironmentVariables['XR_RUNTIME_JSON'] = $installation.Runtime
$launch.EnvironmentVariables['XR_SELECTED_RUNTIME_JSON'] = $installation.Runtime
$launch.EnvironmentVariables['META_XRSIM_CONFIG_JSON'] = $installation.Config
if ($FixtureOrigin) { $launch.EnvironmentVariables['DVR_FIXTURE_ORIGIN'] = $FixtureOrigin }
$launch.Arguments = '-projectPath "' + $project + '" -force-d3d11 -executeMethod DvrBuild.RunSimulator -logFile Logs/DVR-Simulator.log'
if ($Probe) { $launch.Arguments += ' -dvrProbe' }
Write-Host "Using Meta XR Simulator $($installation.Version) for this Unity process."
[Diagnostics.Process]::Start($launch) | Select-Object Id,ProcessName
