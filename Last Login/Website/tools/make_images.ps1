# Makes the website's pictures: JPEGs at web size from the game's renders, the print files and the
# paper textures. Run from anywhere:  powershell -ExecutionPolicy Bypass -File make_images.ps1
# Paper textures keep their smoothness in alpha (see CLAUDE.md), so alpha is dropped, not blended.
Add-Type -AssemblyName System.Drawing
$proj = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent       # ...\Last Login
$out  = Join-Path (Split-Path $PSScriptRoot -Parent) 'img'
New-Item -ItemType Directory -Force $out | Out-Null
$scratch = $env:CUTSCENE_FRAMES   # optional: folder with open\ and close\ frames from Blender

$S = "$proj\Snapshots"; $P = "$proj\Print"; $T = "$proj\Assets\LastLogin\Textures"; $G = "$proj\Assets\LastLogin\Generated"; $A = "$proj\SourceArt"
$list = @(
  # name, source, longest side
  @('house', "$S\polaroid\raw_1_house.png", 1400), @('ren_door', "$S\polaroid\raw_2_rens_door.png", 1200),
  @('ren_room_wide', "$S\polaroid\raw_3_rens_room.png", 1400), @('doorway', "$S\polaroid\raw_4_doorway.png", 1200),
  @('workshop', "$S\polaroid\raw_5_workshop.png", 1400),
  @('taxi', "$S\tour_0_taxi.png", 1400), @('cab', "$S\tour_0_cab.png", 1400), @('cutting_held', "$S\tour_0b_cutting.png", 1400),
  @('arrival', "$S\tour_1_arrival.png", 1400), @('front_door', "$S\tour_2_front_door.png", 1400),
  @('torch', "$S\tour_3_torch_on.png", 1400), @('fuse_box', "$S\tour_3c_fuse_box.png", 1400),
  @('fuse_puzzle', "$S\ui_fuse_puzzle_levers.png", 1400), @('photo_table', "$S\tour_4_family_photo.png", 1400),
  @('photo_dusty', "$S\ui_photo_dusty.png", 1400), @('photo_ren', "$S\ui_photo_ren.png", 1400),
  @('stairs', "$S\tour_4_stairs.png", 1400), @('landing_light', "$S\tour_5b_light_under_rens_door.png", 1400),
  @('ren_room', "$S\tour_7_rens_room.png", 1400), @('sticky_desk', "$S\x_fix_sticky_desk.png", 1400),
  @('book_viewer', "$S\x_fix_book_viewer.png", 1400), @('headset_3d', "$S\ui_headset_3d.png", 1400),
  @('drawing_board', "$S\x_fix_headset_drawing.png", 1400), @('boot', "$S\x_ren_boot.png", 1400),
  @('talk', "$S\x_ren_talk.png", 1400), @('failing', "$S\x_failing_c_error.png", 1400),
  @('bag', "$S\x_ren_bag.png", 1400), @('cable_panel', "$S\x_cable_panel_wide.png", 1400),
  @('copying', "$S\x_ren_copying.png", 1400), @('copied', "$S\x_ren_copied.png", 1400),
  @('laptop_message', "$S\x_ren_laptop_message.png", 1400), @('title', "$S\ui_logo_title.png", 1400),
  @('street', "$S\x_street_across.png", 1400), @('calendar_desk', "$S\x_calendar_ren_desk.png", 1400),
  @('dadnote_table', "$S\route_dad_note_table.png", 1400), @('route_choice', "$S\x_fix_route_choice.png", 1400),
  @('b_basement_door', "$S\routeb_b_2_basement_door.png", 1400), @('b_stairs', "$S\routeb_b_3_top_of_the_stairs.png", 1400),
  @('b_rens_note', "$S\routeb_close_Secret_RensNote.png", 1400), @('b_statement', "$S\routeb_close_Secret_DadStatement.png", 1400),
  @('b_log', "$S\routeb_close_Secret_RepairLog.png", 1400), @('b_cable', "$S\routeb_viewer_Workshop_NullModemCable.png", 1400),
  @('b_desk', "$S\routeb_b_6_dads_desk.png", 1400),
  @('police_1', "$P\CrimeScenePhotos\crime_scene_sheet_1.png", 1800), @('police_2', "$P\CrimeScenePhotos\crime_scene_sheet_2.png", 1800),
  @('police_3', "$P\CrimeScenePhotos\crime_scene_sheet_3.png", 1800), @('police_4', "$P\CrimeScenePhotos\crime_scene_sheet_4.png", 1800),
  @('police_5', "$P\CrimeScenePhotos\crime_scene_sheet_5.png", 1800),
  @('missing_poster', "$P\MissingPoster\missing_poster_ren_A3.png", 1800),
  @('gazette_p1', "$P\Newspaper\proof\page1_preview.png", 2000),
  @('cal_07', "$P\Calendar1992\as in the game\1992_07_july.png", 1400), @('cal_08', "$P\Calendar1992\as in the game\1992_08_august.png", 1400),
  @('cal_09', "$P\Calendar1992\as in the game\1992_09_september.png", 1400), @('cal_10', "$P\Calendar1992\as in the game\1992_10_october.png", 1400),
  @('cal_11', "$P\Calendar1992\as in the game\1992_11_november.png", 1400), @('cal_12', "$P\Calendar1992\as in the game\1992_12_december.png", 1400),
  @('paper_sticky', "$T\print_sticky.png", 900), @('paper_book', "$G\ui_book_p47_open.png", 1400),
  @('paper_drawing', "$T\print_headset_drawing.png", 1400), @('paper_calendar', "$T\print_cal_jul92.png", 1200),
  @('paper_statement', "$T\print_dad_statement.png", 1200), @('paper_log', "$T\print_repair_log.png", 1100),
  @('paper_ren_note', "$T\print_ren_note.png", 1000), @('paper_dad_note', "$G\print_dad_note.png", 1000),
  @('paper_placard', "$T\print_ren_placard.png", 900), @('family_photo', "$G\ui_family_photo.png", 1400),
  @('cutting', "$G\ui_newspaper_cutting.png", 1600), @('ren_portrait', "$A\ren_photo.jpg", 900),
  @('flyer', "$T\print_missing_flyer.png", 1200)
)
if ($scratch) {
  $list += @(
    @('cs_clock', "$scratch\open\f00031.jpg", 720), @('cs_asleep', "$scratch\open\f00301.jpg", 720),
    @('cs_cat_door', "$scratch\open\f01051.jpg", 720), @('cs_eyes', "$scratch\open\f01351.jpg", 720),
    @('cs_landing', "$scratch\open\f01741.jpg", 720), @('cs_doorway', "$scratch\open\f02221.jpg", 720),
    @('cs_feet', "$scratch\open\f02551.jpg", 720), @('cs_helmet', "$scratch\open\f02641.jpg", 720),
    @('cs_look_back', "$scratch\open\f02941.jpg", 720), @('cs_never', "$scratch\open\f03181.jpg", 720),
    @('cs_tears', "$scratch\close\f00061.jpg", 720), @('cs_smile', "$scratch\close\f00361.jpg", 720),
    @('cs_after', "$scratch\close\f00631.jpg", 720)
  )
}
$enc = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$ep = New-Object System.Drawing.Imaging.EncoderParameters 1
$ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 82L
foreach ($e in $list) {
  $name, $src, $max = $e
  if (-not (Test-Path -LiteralPath $src)) { Write-Warning "missing: $src"; continue }
  $img = [System.Drawing.Bitmap]::FromFile($src)
  # drop alpha: copy RGB only (alpha holds smoothness on the paper textures, not transparency)
  $rgb = New-Object System.Drawing.Bitmap $img.Width, $img.Height, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $r = New-Object System.Drawing.Rectangle 0, 0, $img.Width, $img.Height
  $d = $img.LockBits($r, 'ReadOnly', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $bytes = New-Object byte[] ($d.Stride * $img.Height)
  [System.Runtime.InteropServices.Marshal]::Copy($d.Scan0, $bytes, 0, $bytes.Length); $img.UnlockBits($d)
  $keepAlpha = $name -in @('paper_book')   # a real cut-out (transparent ground): composite over the page colour instead
  for ($i = 3; $i -lt $bytes.Length; $i += 4) {
    if ($keepAlpha) { $a = $bytes[$i] / 255.0; for ($c = 1; $c -le 3; $c++) { $bg = @(0, 0x1a, 0x1c, 0x22)[$c]; $bytes[$i - $c] = [byte]([math]::Round($bytes[$i - $c] * $a + $bg * (1 - $a))) } }
    $bytes[$i] = 255
  }
  $d2 = $rgb.LockBits($r, 'WriteOnly', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  [System.Runtime.InteropServices.Marshal]::Copy($bytes, 0, $d2.Scan0, $bytes.Length); $rgb.UnlockBits($d2)
  $k = [math]::Min(1.0, $max / [math]::Max($img.Width, $img.Height))
  $w = [int]($img.Width * $k); $h = [int]($img.Height * $k)
  $dst = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g = [System.Drawing.Graphics]::FromImage($dst)
  $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
  $g.DrawImage($rgb, 0, 0, $w, $h)
  $dst.Save((Join-Path $out "$name.jpg"), $enc, $ep)
  $g.Dispose(); $dst.Dispose(); $rgb.Dispose(); $img.Dispose()
}
$files = Get-ChildItem $out -Filter *.jpg
"{0} images, {1:N1} MB" -f $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB)
