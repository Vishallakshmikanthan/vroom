# Run from the project root after a Windows build. Uses a visible Unity player.
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path 'VroomUnity/Builds/ChennaiMetro/Chennai.exe').Path
$folder = (New-Item -ItemType Directory -Path (Join-Path $PWD ('.local/chennai-review-' + (Get-Date -Format 'yyyyMMdd-HHmmssfff')))).FullName
$log = Join-Path $folder 'log.txt'
$job = Start-Process -FilePath $exe -ArgumentList @('-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-chennaiTest', ('"' + $folder + '"'), '-logFile', ('"' + $log + '"')) -PassThru -Wait
$report = Get-Content -LiteralPath $log -Raw
if ($job.ExitCode -ne 0 -or $report -match 'check failed|Exception:|Shader error' -or $report -notmatch 'CHENNAI TOUR COMPLETE' -or $report -notmatch 'checked route progress and recalculation' -or $report -notmatch 'checked walk, enter, hold and steal') {
    throw "Review the Unity log at $log"
}
foreach ($marker in 'STREETS verified map pin, landmark selection and both route modes','STREETS active vehicles','STREETS fastest','MOBILITY driven on deck','MOBILITY impact','MOBILITY bus') {
    if ($report -notmatch $marker) {throw "Missing $marker in $log"}
}
foreach ($name in @((0..10) + @('walk','route','guidance','map','front0','choose','bus','rail','metro','bridge'))) {
    if ((Get-Item -LiteralPath (Join-Path $folder "$name.png")).Length -lt 1024) {throw "Missing screenshot $name"}
}
Select-String -Path $log -Pattern 'CHENNAI |STREETS |ROUTE search|MOBILITY '
Write-Output "Verified player captures in $folder"
