# The exhibition wall's 1992 calendar, July-December, A3 at 300 dpi -> Print/Calendar1992/
#   as in the game\  Ren's calendar: a painted scene a month, July with his ballpoint marks
#   plain\           no picture, no marks
# Run: powershell -ExecutionPolicy Bypass -File Tools\calendar1992.ps1
$root = Split-Path -Parent $PSScriptRoot
Add-Type -Path "$PSScriptRoot\Calendar1992.cs" -ReferencedAssemblies System.Drawing
$out = Join-Path $root "Print\Calendar1992"
[Calendar1992]::Series((Join-Path $out "as in the game"), $true, $true)
Write-Output "made: as in the game"
[Calendar1992]::Series((Join-Path $out "plain"), $false, $false)
Write-Output "made: plain"
