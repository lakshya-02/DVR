# Measures local navigation output; does not estimate model tokens or build speed.
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$tasks = @(
    @{ File = 'Assets/DVR/Scripts/AudioBridge.cs'; Pattern = 'AttachNative|Detach\(' },
    @{ File = 'Assets/DVR/Scripts/DepthEstimator.cs'; Pattern = 'ScheduleIterable|Publish\(' },
    @{ File = 'Assets/DVR/Editor/DvrBuild.cs'; Pattern = 'RebuildWiredPilot|BuildAndroid' }
)
$results = foreach ($task in $tasks) {
    $path = Join-Path $project $task.File
    $full = [IO.File]::ReadAllText($path)
    $expected = @([regex]::Split($full, '\r?\n') | Where-Object { $_ -cmatch $task.Pattern })
    if ($expected.Count -eq 0) { throw "Benchmark no longer matches $($task.File)" }
    for ($trial = 1; $trial -le 3; $trial++) {
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $output = @(& rg --no-heading --color never -n $task.Pattern $path)
        $exit = $LASTEXITCODE
        $watch.Stop()
        if ($exit -ne 0) { throw "rg failed: $exit" }
        $actual = @($output | ForEach-Object { $_ -replace '^\d+:', '' })
        if (($actual -join "`n") -cne ($expected -join "`n")) { throw 'Search lost matches' }
        [pscustomobject]@{
            file = $task.File; trial = $trial
            milliseconds = [Math]::Round($watch.Elapsed.TotalMilliseconds, 3)
            outputBytes = [Text.Encoding]::UTF8.GetByteCount(($output -join "`n") + "`n")
            fullFileBytes = [Text.Encoding]::UTF8.GetByteCount($full)
            matches = $actual.Count
        }
    }
}
$results | ConvertTo-Json
