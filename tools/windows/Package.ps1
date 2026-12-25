# Run after Vroom > Build Windows. Requires the .NET Framework tools on Windows.
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot/../../VroomUnity").Path
$build = Join-Path $project 'Builds'
$game = Join-Path $build 'Windows'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$zip = Join-Path $build 'Vroom-Windows.zip'
$exe = Join-Path $build 'Vroom.exe'
$required = @('Vroom.exe','UnityPlayer.dll','Vroom_Data/Managed/Assembly-CSharp.dll',
    'Vroom_Data/level0','Vroom_Data/resources.assets','MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll')
foreach ($file in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $game $file) -PathType Leaf)) { throw "Missing $file" }
}
$guide = Get-Content -Raw -Encoding UTF8 "$project/README.md"
$instructions = $guide.Substring($guide.IndexOf('## Drive'),$guide.IndexOf('## Scene sources')-$guide.IndexOf('## Drive'))
"VROOM / PORT MERIDIAN`r`n`r`nExtract the entire folder, then open Vroom.exe.`r`n`r`n$instructions" |
    Set-Content -LiteralPath "$game/Controls.txt" -Encoding UTF8
Copy-Item "$project/Assets/Meridian/barlow*.txt" -Destination $game
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$stream = [IO.File]::Create($zip)
try {
    $archive = [IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = Get-ChildItem -LiteralPath $game -Recurse -File | Sort-Object FullName
        foreach ($file in $files) {
            $path = $file.FullName.Substring($game.Length + 1).Replace('\','/')
            if ($path -match 'DoNotShip|BackUpThisFolder|\.pdb$') { continue }
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,"Vroom/$path") | Out-Null
        }
    } finally { $archive.Dispose() }
} finally { $stream.Dispose() }
$source = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'Player.cs')).Path
& $compiler /nologo /target:winexe /optimize+ /platform:x64 /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Windows.Forms.dll "/resource:$zip,Vroom.Windows.zip" "/out:$exe" $source
if ($LASTEXITCODE -ne 0) { throw 'Standalone player compilation failed' }
Get-FileHash -Algorithm SHA256 -LiteralPath $exe,$zip | ForEach-Object {
    '{0}  {1}' -f $_.Hash.ToLowerInvariant(),[IO.Path]::GetFileName($_.Path)
} | Set-Content -LiteralPath "$build/SHA256SUMS.txt" -Encoding ascii
Get-Content "$build/SHA256SUMS.txt"
