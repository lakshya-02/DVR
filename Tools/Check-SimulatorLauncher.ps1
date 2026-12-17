$ErrorActionPreference = 'Stop'
$launcher = Join-Path $PSScriptRoot 'Start-Simulator.ps1'
$project = Split-Path $PSScriptRoot -Parent
$root = Join-Path $project ('.utmp/simulator-versions-' + [guid]::NewGuid().ToString('N'))
$runtimeKey = 'HKLM:/SOFTWARE/Khronos/OpenXR/1'
$before = Get-ItemPropertyValue $runtimeKey ActiveRuntime -ErrorAction SilentlyContinue

function Add-TestInstallation($version, [switch]$WithoutLibrary) {
    $folder = Join-Path $root $version
    New-Item -ItemType Directory -Path (Join-Path $folder 'config') -Force | Out-Null
    '{"runtime":{"library_path":"SIMULATOR.dll"}}' | Set-Content -LiteralPath (Join-Path $folder 'meta_openxr_simulator.json')
    '{}' | Set-Content -LiteralPath (Join-Path $folder 'config/sim_core_configuration.json')
    if (!$WithoutLibrary) { New-Item -ItemType File -Path (Join-Path $folder 'SIMULATOR.dll') | Out-Null }
}

try {
    Add-TestInstallation 'v207.1' -WithoutLibrary
    $rejected = $false
    try { & $launcher -ResolveOnly -SimulatorRoot $root | Out-Null }
    catch { $rejected = $_.Exception.Message -like 'No complete Meta XR Simulator installation*' }
    if (!$rejected) { throw 'Launcher accepted an installation without the runtime DLL.' }

    $missingManifest = Join-Path $root 'v208.0/config'
    New-Item -ItemType Directory -Path $missingManifest -Force | Out-Null
    '{}' | Set-Content -LiteralPath (Join-Path $missingManifest 'sim_core_configuration.json')
    Add-TestInstallation 'v206.9'
    Add-TestInstallation 'v206.10'
    $selected = & $launcher -ResolveOnly -SimulatorRoot $root
    if ($selected.Version -ne 'v206.10') { throw "Expected v206.10, got $($selected.Version)." }
    $after = Get-ItemPropertyValue $runtimeKey ActiveRuntime -ErrorAction SilentlyContinue
    if ($after -ne $before) { throw 'Windows OpenXR default changed during launcher resolution.' }
    'PASS: missing manifest and DLL are skipped, complete versions use numeric ordering, and OpenXR default is unchanged'
}
finally {
    if (Test-Path -LiteralPath $root -PathType Container) {
        $testRoot = (Resolve-Path -LiteralPath $root).Path
        $allowed = (Resolve-Path -LiteralPath (Join-Path $project '.utmp')).Path + [IO.Path]::DirectorySeparatorChar
        if ($testRoot.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $testRoot -Recurse -Force
        }
    }
}
