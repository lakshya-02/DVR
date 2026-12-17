# Local smoke checks. No install, build, capture or access to a real Google account.
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
$manifest = [IO.File]::ReadAllText((Join-Path $project 'Packages/manifest.json')) | ConvertFrom-Json
if ($manifest.dependencies.'com.unity.pipeline' -ne '1.0.1') { throw 'Review the tooling pin before changing Pipeline' }
$skills = @(Get-ChildItem (Join-Path $project '.agents/skills') -Directory -Filter 'dvr-*')
if ($skills.Count -ne 12) { throw "Expected twelve DVR skills, got $($skills.Count)" }
foreach ($skill in $skills) {
    $text = [IO.File]::ReadAllText((Join-Path $skill.FullName 'SKILL.md'))
    if ($text -notmatch ('(?s)^---\r?\nname: ' + [regex]::Escape($skill.Name) + '\r?\ndescription: .+?\r?\n---')) {
        throw "Invalid skill header: $($skill.Name)"
    }
    foreach ($link in [regex]::Matches($text, '\]\(([^)]+)\)')) {
        if (-not (Test-Path -LiteralPath (Join-Path $skill.FullName $link.Groups[1].Value))) {
            throw "Broken skill reference: $($skill.Name)"
        }
    }
}
if (Select-String -LiteralPath (Join-Path $project 'ProjectSettings/ProjectSettings.asset') -Pattern 'ENABLE_RUNTIME_PIPELINE') {
    throw 'Runtime Pipeline must stay disabled for DVR'
}
Push-Location (Join-Path $project 'DriveService')
try {
    & npm test
    if ($LASTEXITCODE -ne 0) { throw 'Drive mock tests failed' }
} finally { Pop-Location }
& ffprobe -v error -show_entries stream=codec_name,width,height,channels -of json (Join-Path $project 'Assets/DVR/Media/OfflineDemo.mp4')
if ($LASTEXITCODE -ne 0) { throw 'Offline film inspection failed' }
Write-Output "PASS: $($skills.Count) skill headers/references, runtime guard, Drive mocks, offline media inspection"
