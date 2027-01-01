<# Rebuilds everything in ..\Content\Kemik from ..\assets: models, movements, textures, sounds, definitions.
   .\build.ps1                 all of it (a few minutes)
   .\build.ps1 Windmare        one model, then the shared files
   The items alone: .\items.ps1. Preview pictures go to %TEMP%\animals-of-kemik. Needs Blender 5 and the .NET 9 SDK. #>
param([string[]]$Models = @('Tricheliped', 'Vorathorn', 'Windmare', 'Skrillhop', 'Glimmerwing', 'Leviathan', 'Saddle', 'Trap', 'Containment', 'Relay'), [string]$Blender = "$env:ProgramFiles\Blender Foundation\Blender 5.2\blender.exe")
$ErrorActionPreference = 'Stop'; Set-Location $PSScriptRoot
$all = 'Tricheliped', 'Vorathorn', 'Windmare', 'Skrillhop', 'Glimmerwing', 'Leviathan', 'Saddle', 'Trap', 'Containment', 'Relay'
$game = ([xml](Get-Content ..\Game2Dir.local.props)).Project.PropertyGroup.Game2Dir
$preview = Join-Path $env:TEMP 'animals-of-kemik'; New-Item -ItemType Directory -Force $preview, build, ..\Content\Kemik\Sounds | Out-Null
$jobs = foreach ($a in $Models) { Start-Process $Blender "-b --factory-startup -t 3 --python-exit-code 1 --python kemik.py -- $a `"$preview`"" -PassThru -NoNewWindow -RedirectStandardOutput "$preview\$a.log" -RedirectStandardError "$preview\$a.err" }
$jobs | ForEach-Object { $null = $_.Handle; $_.WaitForExit(); if ($_.ExitCode) { throw "A model failed to build: see $preview\*.log" } }
# The bird's and the mount's sounds come zipped.
$audio = Join-Path $preview 'audio'
Expand-Archive ..\assets\alien-bird-audio-kit.zip (Join-Path $audio 'bird') -Force
Expand-Archive ..\assets\mount-audio-pack.zip (Join-Path $audio 'mount') -Force
python content.py $audio; if ($LASTEXITCODE) { throw 'content.py failed' }
# The Windmare's gallop gets a longer stride (see stride.py).
python stride.py build\Windmare.anim ..\Content\Kemik\Windmare.anim; if ($LASTEXITCODE) { throw 'stride.py failed' }
$bpy = (Get-ChildItem (Split-Path $Blender) -Filter python.exe -Recurse | Select-Object -First 1).FullName
& $bpy sounds.py ..\Content\Kemik\Sounds; if ($LASTEXITCODE) { throw 'sounds.py failed' }
dotnet build VrmBuilder -v q -nologo; if ($LASTEXITCODE) { throw 'VrmBuilder does not compile' }
$i = 0
foreach ($n in $all) { $i++
    $ids = @('b3e51f70-6a2c-4c1d-8e0f-5d94a7c2{0:d2}01' -f $i)
    if (Test-Path "..\Content\Kemik\${n}_glass.def") { $ids += 'b3e51f70-6a2c-4c1d-8e0f-5d94a7c2{0:d2}06' -f $i }
    dotnet "$env:TEMP\se2-kemik-vrmbuilder\bin\net9.0\VrmBuilder.dll" $game build "build\$n.mesh" "..\Content\Kemik\$n.vrm" @ids; if ($LASTEXITCODE) { throw "$n.vrm failed" } }
# The plugin's own blocks: the Windmare's seat and body.
& "$PSScriptRoot\blocks.ps1" -Blender $Blender
# The three items: models for the hand and the ground, pictures, definitions.
& "$PSScriptRoot\items.ps1" -Blender $Blender
