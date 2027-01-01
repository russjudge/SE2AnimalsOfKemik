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
python blockdefs.py $content; if ($LASTEXITCODE) { throw 'blockdefs.py failed' }
