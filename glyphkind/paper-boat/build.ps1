$ErrorActionPreference='Stop'
$ffmpeg=(Get-Command ffmpeg.exe).Source
$root=$PSScriptRoot
python (Join-Path $root gpu_layers.py)
if($LASTEXITCODE){throw 'OpenCL bake failed'}
python (Join-Path $root foley.py)
if($LASTEXITCODE){throw 'Sound render failed'}
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $root Render.cs) -ReferencedAssemblies System.Drawing
[PaperFilm]::Export($ffmpeg,$root)

