<# The pictures of the five animals for the screen of the first research station: ..\Content\Kemik\<Name>Pic.dds
   (512 x 512). Needs Blender 5. #>
param([string]$Blender = "$env:ProgramFiles\Blender Foundation\Blender 5.2\blender.exe")
$ErrorActionPreference = 'Stop'; Set-Location $PSScriptRoot
$content = (Resolve-Path ..\Content\Kemik).Path
$preview = Join-Path $env:TEMP 'animals-of-kemik'; New-Item -ItemType Directory -Force $preview | Out-Null
foreach ($n in 'Tricheliped', 'Vorathorn', 'Windmare', 'Skrillhop', 'Glimmerwing') {
    & $Blender -b --factory-startup -t 4 --python-exit-code 1 --python icons.py -- $n $content lcd *> "$preview\pic_$n.log"; if ($LASTEXITCODE) { throw "the picture of $n failed: see $preview\pic_$n.log" }
    Select-String -Path "$preview\pic_$n.log" -Pattern "^${n}: covers" | ForEach-Object { $_.Line } }
# The datapads' definitions, and the list of both (pads.txt).
python paddefs.py $content; if ($LASTEXITCODE) { throw 'paddefs.py failed' }
