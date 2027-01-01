<# Rebuilds the three items in ..\Content\Kemik: their models (the animated models held in one frame, with a box to
   collide with), their inventory pictures and their definitions (under a minute).
   Run by build.ps1 after the models; can be run alone. Needs Blender 5, Python and the .NET 9 SDK. #>
param([string]$Blender = "$env:ProgramFiles\Blender Foundation\Blender 5.2\blender.exe")
$ErrorActionPreference = 'Stop'; Set-Location $PSScriptRoot
$game = ([xml](Get-Content ..\Game2Dir.local.props)).Project.PropertyGroup.Game2Dir
$content = [IO.Path]::GetFullPath("$PSScriptRoot\..\Content\Kemik"); $preview = Join-Path $env:TEMP 'animals-of-kemik'
New-Item -ItemType Directory -Force $preview | Out-Null
dotnet build VrmBuilder -v q -nologo; if ($LASTEXITCODE) { throw 'VrmBuilder does not compile' }
$builder = "$env:TEMP\se2-kemik-vrmbuilder\bin\net9.0\VrmBuilder.dll"; $m = 'b3e51f70-6a2c-4c1d-8e0f-5d94a7c5'
# name, the movement and the frame it is held in, size, its materials (itemdefs.py: the item's own, which are drawn as
# a model without bones is - with the animated model's materials it is a purple blob in the hand)
# The trap: no field yet. The containment: shut, and a tenth of its size - folded, for the hand. The saddle: as it is.
dotnet $builder $game item build\Trap.mesh build\Trap.anim activate first 1 "$content\TrapItem.vrm" "${m}0122" "${m}0123"; if ($LASTEXITCODE) { throw 'TrapItem.vrm failed' }
dotnet $builder $game item build\Containment.mesh build\Containment.anim open_hatch first 0.1 "$content\ContainmentItem.vrm" "${m}0222" "${m}0223"; if ($LASTEXITCODE) { throw 'ContainmentItem.vrm failed' }
dotnet $builder $game item build\Saddle.mesh build\Saddle.anim rest first 1 "$content\SaddleItem.vrm" "${m}0322"; if ($LASTEXITCODE) { throw 'SaddleItem.vrm failed' }
foreach ($n in 'Trap', 'Containment', 'Saddle') {
    & $Blender -b --factory-startup -t 4 --python-exit-code 1 --python icons.py -- $n $content *> "$preview\icon_$n.log"; if ($LASTEXITCODE) { throw "the picture of $n failed: see $preview\icon_$n.log" } }
python itemdefs.py $content; if ($LASTEXITCODE) { throw 'itemdefs.py failed' }
