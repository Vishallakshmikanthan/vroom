# Run the self-contained Windows player with a fresh, disposable test profile.
[CmdletBinding()]
param(
    [string]$Player = "$PSScriptRoot/../../VroomUnity/Builds/Vroom.exe",
    [string]$OutputDirectory = "$PSScriptRoot/../../.local/playtest-$(Get-Date -Format yyyyMMdd-HHmmss)",
    [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
if ($CheckOnly) {
    $capture = Get-Item -LiteralPath $OutputDirectory
} else {
    if (!(Test-Path -LiteralPath $Player -PathType Leaf)) {
        throw 'Build and package Vroom before running the city checks.'
    }
    if (Test-Path -LiteralPath $OutputDirectory) {
        throw 'Choose a new directory for an isolated playtest.'
    }
    $capture = New-Item -ItemType Directory -Path $OutputDirectory
    $run = Start-Process -FilePath $Player -WindowStyle Hidden -PassThru -Wait -ArgumentList @(
        '-vroomTest', ('"{0}"' -f $capture.FullName)
    )
    if ($run.ExitCode -ne 0) { throw "Player did not complete. Check $capture" }
}
$log = Join-Path $capture.FullName 'player.log'
if (!(Test-Path -LiteralPath $log)) {
    throw "Player did not complete. Check $capture"
}
$lines = Get-Content -LiteralPath $log
$errorsFound = $lines | Where-Object { $_ -match '(CITY|INPUT|SUNPIER) failed|Exception|Portal blocked|Shader error' }
if ($errorsFound) {
    $errorsFound | Write-Output
    throw "Gameplay regression. See $log"
}
foreach ($marker in 'CITY REVIEW COMPLETE','CITY pass all doors 210','VROOM RACE finish=True gate=7','INPUT pass drive without a race') {
    if (!($lines -match $marker)) { throw "Missing check $marker in $log" }
}
foreach ($name in 'Waterfront','Indoor0','Rooftop','Cabin','Directory','ShopMenu') {
    $frame = Get-Item -LiteralPath (Join-Path $capture.FullName "$name.png")
    if ($frame.Length -lt 50000) { throw "Check potentially blank frame $frame" }
}
$passes = @($lines -match '^(SUNPIER|CITY|INPUT) pass ').Count
Write-Output "$passes checks passed. Captures and log at $($capture.FullName)"
