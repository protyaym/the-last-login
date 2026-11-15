# The exhibition's polaroids: Snapshots/polaroid/raw_*.png (Editor/PolaroidShots.cs, menu The
# Last Login > Polaroid Frames) -> Print/Polaroids/ (each card at true size, png 600 dpi + pdf;
# the same without captions; an A3 sheet of ten with crop marks).
# Run: powershell -ExecutionPolicy Bypass -File Tools\polaroid.ps1
$root = Split-Path -Parent $PSScriptRoot
Add-Type -TypeDefinition (Get-Content -Raw "$PSScriptRoot\Polaroid.cs") -ReferencedAssemblies System.Drawing
$raw = Join-Path $root "Snapshots\polaroid"
$out = Join-Path $root "Print\Polaroids"
$blank = Join-Path $out "no caption"
New-Item -ItemType Directory -Force $out, $blank | Out-Null

# name, caption, seed, caption tilt (deg), paper exposure (mean of the picture after lifting)
$shots = @(
    @("1_house",     "home",                      11, -2.0, 0.26),
    @("2_rens_door", "he left a light on",        23,  1.4, 0.36),
    @("3_rens_room", "Ren's room, as he left it", 37, -1.0, 0.38),
    @("4_doorway",   "Who is this?",              41,  1.8, 0.34),
    @("5_workshop",  "Dad's workshop",            53, -1.5, 0.32)
)
$cards = @()
foreach ($s in $shots) {
    $src = Join-Path $raw ("raw_" + $s[0] + ".png")
    $base = Join-Path $out ("polaroid_" + $s[0])
    [Polaroid]::Make($src, $base, $s[1], $s[2], $s[3], $s[4])
    [Polaroid]::Make($src, (Join-Path $blank ("polaroid_" + $s[0])), "", $s[2], $s[3], $s[4])
    $cards += "$base.png"
    Write-Output ("made " + $s[0])
}
# ten on A3: 1 2 3 / 4 5 1 upright, then 2 3 / 4 5 lying
[Polaroid]::SheetA3([string[]]$cards, [int[]]@(0,1,2,3,4,0,1,2,3,4), (Join-Path $out "A3_sheet_10_polaroids"))
Write-Output "made A3 sheet"
