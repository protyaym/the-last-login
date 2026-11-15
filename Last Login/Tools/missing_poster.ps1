# Ren's MISSING poster, A3 at 300 dpi -> Print/MissingPoster/ (png + pdf at its exact size)
# Run: powershell -ExecutionPolicy Bypass -File Tools\missing_poster.ps1
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path "$PSScriptRoot\MissingPoster.cs", "$PSScriptRoot\Polaroid.cs" -ReferencedAssemblies System.Drawing
$out = Join-Path $root "Print\MissingPoster"; New-Item -ItemType Directory -Force $out | Out-Null
[MissingPoster]::Make((Join-Path $root "SourceArt\ren_photo.jpg"), (Join-Path $out "missing_poster_ren_A3"))
Write-Output "made $out\missing_poster_ren_A3.png / .pdf"
