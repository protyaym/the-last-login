# The exhibition's police scene photographs: Snapshots/crimescene/raw_NN.png (Editor/CrimeSceneShots.cs,
# menu The Last Login > Crime Scene Photos) -> Print/CrimeScenePhotos/: five A4 sheets, two prints each,
# as PNG (300 dpi) and PDF, and all five in one PDF. Print at 100 % / actual size.
# Run: powershell -ExecutionPolicy Bypass -File Tools\crimescene.ps1
$root = Split-Path -Parent $PSScriptRoot
Add-Type -TypeDefinition (Get-Content -Raw "$PSScriptRoot\CrimeScene.cs") -ReferencedAssemblies System.Drawing
$raw = Join-Path $root "Snapshots\crimescene"
$out = Join-Path $root "Print\CrimeScenePhotos"
New-Item -ItemType Directory -Force $out | Out-Null

# number, time, caption (DRAFT)
$photos = @(
    @(1,  "08:52 HRS", "Front entry from porch. Door locked on arrival. No sign of forced entry."),
    @(2,  "08:58 HRS", "Front hall from entry door. Staircase to second floor at right."),
    @(3,  "09:06 HRS", "Second floor landing. Door to subject's bedroom, closed as found. Name plate on door."),
    @(4,  "09:09 HRS", "Subject's bedroom from doorway. Room light on per family (left on overnight)."),
    @(5,  "09:14 HRS", "Subject's desk. Personal computer. Monitor powered on, no picture. Not disturbed."),
    @(6,  "09:16 HRS", "Handwritten note on monitor bezel: 'Page 47 of the book Theory of Digitization'."),
    @(7,  "09:19 HRS", "Helmet fitted with circuit boards and wiring, on desk beside computer. Photographed in place."),
    @(8,  "09:23 HRS", "Corkboard above desk. Drawing of the helmet, marked 'DOORWAY - headset, rev C, R. Sato 6/92'."),
    @(9,  "09:27 HRS", "Wall calendar, July 1992. Days 1-12 crossed out. 13th circled, written: 'run it'."),
    @(10, "09:31 HRS", "Bookshelf. Copy of 'Theory of Digitization' (see photo 06).")
)
$pages = @()
for ($s = 0; $s -lt 5; $s++) {
    $a = $photos[2 * $s]; $b = $photos[2 * $s + 1]
    $srcs = [string[]]@((Join-Path $raw ("raw_{0:D2}.png" -f $a[0])), (Join-Path $raw ("raw_{0:D2}.png" -f $b[0])))
    $sheet = [CrimeScene]::Sheet($srcs, [int[]]@($a[0], $b[0]), [string[]]@($a[2], $b[2]), [string[]]@($a[1], $b[1]), $s + 1, 5)
    $name = Join-Path $out ("crime_scene_sheet_{0}" -f ($s + 1))
    $sheet.Save("$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
    [CrimeScene]::PdfPages("$name.pdf", @($sheet))
    $pages += $sheet
    Write-Output ("made sheet " + ($s + 1))
}
[CrimeScene]::PdfPages((Join-Path $out "crime_scene_all_5_sheets_A4.pdf"), [System.Drawing.Bitmap[]]$pages)
Write-Output "made all five"

# one photo to an A4 page (landscape), a wide white border with the department's name on it
$single = Join-Path $out "one per A4"
New-Item -ItemType Directory -Force $single | Out-Null
$all = @()
foreach ($p in $photos) {
    $page = [CrimeScene]::Page((Join-Path $raw ("raw_{0:D2}.png" -f $p[0])), $p[0], 10, $p[1], $p[2])
    $name = Join-Path $single ("police_photo_{0:D2}" -f $p[0])
    $page.Save("$name.png", [System.Drawing.Imaging.ImageFormat]::Png)
    [CrimeScene]::PdfPages("$name.pdf", @($page))
    $all += $page
}
[CrimeScene]::PdfPages((Join-Path $single "police_photos_all_10_A4.pdf"), [System.Drawing.Bitmap[]]$all)
Write-Output "made ten single pages"

# two of those A4 pages to one A3 sheet (portrait, a faint cut line between): five A3 pages
$a3 = @()
for ($s = 0; $s -lt 5; $s++) { $a3 += [CrimeScene]::A3($all[2 * $s], $all[2 * $s + 1]) }
[CrimeScene]::PdfPages((Join-Path $out "police_photos_5_A3_sheets.pdf"), [System.Drawing.Bitmap[]]$a3, 297, 420)
$a3[0].Save((Join-Path $out "police_photos_A3_sheet_1_preview.png"), [System.Drawing.Imaging.ImageFormat]::Png)
Write-Output "made five A3 sheets"
