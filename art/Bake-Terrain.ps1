# Bake the repeatable relief source in a temporary Godot project.
param(
    [string]$Godot = "$PSScriptRoot\..\.local\terrain\Godot_v4.5.1-stable_win64_console.exe",
    [string]$Addon = "$PSScriptRoot\..\.local\terrain\addons\terrain_3d"
)
$ErrorActionPreference = "Stop"
$tool = (Resolve-Path -LiteralPath $Godot).Path
$terrain = (Resolve-Path -LiteralPath $Addon).Path
$folder = Join-Path $PSScriptRoot '../.local/terrain-bake'
New-Item -ItemType Directory -Path "$folder/.godot","$folder/addons/terrain_3d" -Force | Out-Null
Get-ChildItem -LiteralPath $terrain -Force | Copy-Item -Destination "$folder/addons/terrain_3d" -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/terrain.gd" -Destination $folder -Force
@('[application]', 'config/name="Vroom Terrain Workshop"', '[rendering]', 'renderer/rendering_method="gl_compatibility"') | Set-Content -Encoding ascii "$folder/project.godot"
'res://addons/terrain_3d/terrain.gdextension' | Set-Content -Encoding ascii "$folder/.godot/extension_list.cfg"
$output = Join-Path $folder ([guid]::NewGuid().ToString() + '.bytes')
& $tool --headless --path $folder --quit-after 180 --script res://terrain.gd -- $output
if ($LASTEXITCODE -ne 0 -or (Get-Item -LiteralPath $output).Length -ne 2097152) { throw 'Terrain3D bake failed' }
Copy-Item -LiteralPath $output -Destination "$PSScriptRoot/../VroomUnity/Assets/Meridian/Resources/Relief.bytes" -Force
Get-FileHash -LiteralPath $output
