<# Rebuilds the plugin's own blocks in ..\Content\Kemik: the box model and the definitions (under a minute).
   Run by build.ps1; can be run alone. Needs Blender 5 and the .NET 9 SDK. #>
param([string]$Blender = "$env:ProgramFiles\Blender Foundation\Blender 5.2\blender.exe")
$ErrorActionPreference = 'Stop'; Set-Location $PSScriptRoot
$game = ([xml](Get-Content ..\Game2Dir.local.props)).Project.PropertyGroup.Game2Dir
$work = Join-Path $env:TEMP 'animals-of-kemik\blocks'; $content = [IO.Path]::GetFullPath("$PSScriptRoot\..\Content\Kemik")
New-Item -ItemType Directory -Force $work | Out-Null
& $Blender -b --factory-startup --python-exit-code 1 --python blocks.py -- $work | Select-String '^BOX|Error|Traceback|^\s+File '; if ($LASTEXITCODE) { throw 'blocks.py failed' }
dotnet build BlockBuilder -v q -nologo; if ($LASTEXITCODE) { throw 'BlockBuilder does not compile' }
dotnet "$env:TEMP\se2-kemik-blockbuilder\bin\net9.0\BlockBuilder.dll" $game "$work\KemikWindmareBox" $content KemikWindmareBox '-0.375,-0.875,-0.875' '0.625,0.125,1.625'; if ($LASTEXITCODE) { throw 'the box model failed' }
dotnet "$env:TEMP\se2-kemik-blockbuilder\bin\net9.0\BlockBuilder.dll" $game "$work\KemikContainmentBox" $content KemikContainmentBox '-0.625,-0.625,-0.875' '0.625,0.875,1.125'; if ($LASTEXITCODE) { throw 'the containment box model failed' }
# The Synapsis Inhibitor Relay: what of the animated model never moves (its cabinet) is the block's model, standing in
# a box of 4 x 8 x 4 cells; what moves (its lights and its screen) is a model the plugin draws over it, with the
# relay's movements. Its picture for the building menu.
dotnet build VrmBuilder -v q -nologo; if ($LASTEXITCODE) { throw 'VrmBuilder does not compile' }
dotnet "$env:TEMP\se2-kemik-vrmbuilder\bin\net9.0\VrmBuilder.dll" $game block build\Relay.mesh build\Relay.anim activate 18 "$content\KemikRelayBlock.vrm" '-0.375,-0.875,-0.375' '0.625,1.125,0.625' 'b3e51f70-6a2c-4c1d-8e0f-5d94a7c30420'; if ($LASTEXITCODE) { throw 'the relay block model failed' }
dotnet "$env:TEMP\se2-kemik-vrmbuilder\bin\net9.0\VrmBuilder.dll" $game moving build\Relay.mesh build\Relay.anim "$content\RelayLights.vrm" 'b3e51f70-6a2c-4c1d-8e0f-5d94a7c21001'; if ($LASTEXITCODE) { throw 'the relay lights model failed' }
$preview = Join-Path $env:TEMP 'animals-of-kemik'; New-Item -ItemType Directory -Force $preview | Out-Null
& $Blender -b --factory-startup -t 4 --python-exit-code 1 --python icons.py -- Relay $content *> "$preview\icon_Relay.log"; if ($LASTEXITCODE) { throw "the picture of the relay failed: see $preview\icon_Relay.log" }
python blockdefs.py $content; if ($LASTEXITCODE) { throw 'blockdefs.py failed' }
