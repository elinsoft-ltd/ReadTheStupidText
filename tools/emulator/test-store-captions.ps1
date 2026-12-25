<#
.SYNOPSIS
  Self-test of store-captions.ps1 and store-size-check.ps1 (Slice 291 item 9, Slice 433 item 1): the pure rules, the caption data, the crop arithmetic, and one real render per form of a synthetic PNG with the exact output sizes and the palette asserted. No device. Run in pwsh and powershell 5.1.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'store-captions.ps1')
. (Join-Path $PSScriptRoot 'store-size-check.ps1')
$script:failed = 0
function Assert-Equal([string]$Name, $Expected, $Actual) {
    if ("$Expected" -ne "$Actual") { Write-Host "FAIL $Name : expected '$Expected', got '$Actual'"; $script:failed++ }
}
function Assert-Throws([string]$Name, [scriptblock]$Block) {
    try { & $Block; Write-Host "FAIL $Name : no error"; $script:failed++ } catch { }
}

function Get-RawHash([string]$Path) { return [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($Path))) }

Assert-Equal 'a plain line is fine' '' (Test-CaptionLine 'Picture books, read aloud')
Assert-Equal 'the note caption with "New" is fine' '' (Test-CaptionLine 'New books on the shelf')
Assert-Equal 'empty is rejected' 'empty' (Test-CaptionLine '  ')
Assert-Equal 'a price is rejected' 'looks like a price' (Test-CaptionLine 'Only $4.99')
Assert-Equal 'a call to action is rejected' "contains 'download'" (Test-CaptionLine 'Download now')
Assert-Equal 'best is rejected' "contains 'best'" (Test-CaptionLine 'The best stories')
Assert-Equal 'free is rejected' "contains 'free'" (Test-CaptionLine 'Free stories')
Assert-Equal 'a word that only contains a banned one is fine' '' (Test-CaptionLine 'Topsy tales')
Assert-Equal 'a long line is rejected' 'longer than 45 characters' (Test-CaptionLine ('x' * 46))

# The frames: exact store sizes, and the Play phone band stays under the 20% Play allows.
Assert-Equal 'phone is the Play phone size' '1080x1920' "$((Get-FrameSpec 'phone').Width)x$((Get-FrameSpec 'phone').Height)"
Assert-Equal 'tablet is the Play tablet size (true 9:16)' '1440x2560' "$((Get-FrameSpec 'tablet').Width)x$((Get-FrameSpec 'tablet').Height)"
Assert-Equal 'iphone-6.9 size' '1320x2868' "$((Get-FrameSpec 'iphone-6.9').Width)x$((Get-FrameSpec 'iphone-6.9').Height)"
Assert-Equal 'ipad-13 is landscape' '2752x2064' "$((Get-FrameSpec 'ipad-13').Width)x$((Get-FrameSpec 'ipad-13').Height)"
Assert-Equal 'iphone-duo-outer size and target' '1398x2034 appstore-duo-outer' "$((Get-FrameSpec 'iphone-duo-outer').Width)x$((Get-FrameSpec 'iphone-duo-outer').Height) $((Get-FrameSpec 'iphone-duo-outer').Target)"
Assert-Equal 'iphone-duo-inner is landscape, size and target' '2853x2007 appstore-duo-inner' "$((Get-FrameSpec 'iphone-duo-inner').Width)x$((Get-FrameSpec 'iphone-duo-inner').Height) $((Get-FrameSpec 'iphone-duo-inner').Target)"
Assert-Equal 'the Duo frame sizes are the size-check targets' $true (((Get-SizeRule (Get-FrameSpec 'iphone-duo-outer').Target).Width -eq 1398) -and ((Get-SizeRule (Get-FrameSpec 'iphone-duo-inner').Target).Height -eq 2007))
Assert-Equal 'a Duo raw name gives its shot key' '1-picture' (Get-ShotKey 'store-dino-iphone-duo-outer-1-picture.png' 'dino' 'iphone-duo-outer')
Assert-Equal 'the Play phone band is at most 20%' $true ((Get-FrameSpec 'phone').Band -le 0.20)
Assert-Equal 'the Play tablet has no caption band' 0 (Get-FrameSpec 'tablet').Band
Assert-Equal 'band is 15% of 1920' 288 (Get-BandHeight 1920 0.15)
Assert-Equal 'the Play phone band is 252 px (Slice 714)' 252 (Get-BandHeight (Get-FrameSpec 'phone').Height (Get-FrameSpec 'phone').Band)
Assert-Throws 'an unknown form has no frame' { Get-FrameSpec 'watch' }
Assert-Equal 'shot key from a file name' '1-picture' (Get-ShotKey 'store-dino-phone-1-picture.png' 'dino' 'phone')
Assert-Equal 'another form is no shot' $null (Get-ShotKey 'store-dino-tablet-1-picture.png' 'dino' 'phone')
Assert-Equal 'the Japanese extra shot uses the language caption' '4-language' (Get-CaptionKey '4-language-ja')
Assert-Equal 'a plain shot key is its own caption key' '6-ages' (Get-CaptionKey '6-ages')
$orderedShots = @('store-dino-phone-5-shelf.png', 'store-dino-phone-4-language-ja.png', 'store-dino-phone-4-language.png') | Sort-Object { Get-ShotOrderKey $_ }
Assert-Equal 'the Spanish language shot comes before the Japanese one, then the shelf' 'store-dino-phone-4-language.png,store-dino-phone-4-language-ja.png,store-dino-phone-5-shelf.png' ($orderedShots -join ',')
Assert-Equal 'an iOS form name with a dot is a shot key prefix' '3-record' (Get-ShotKey 'store-dino-iphone-6.9-3-record.png' 'dino' 'iphone-6.9')

# Get-ShotCrop: width fill, status bar off the top, navigation bar and a small remainder off the bottom; never stretch or letterbox, never cut more than the form allows.
Assert-Equal 'an exact Android fit: only the status bar is cut' '63 1632' ((Get-ShotCrop 1080 1695 1080 1920 288 63 0 0.01) -join ' ')
Assert-Equal 'an exact fit with a navigation bar' '63 1632' ((Get-ShotCrop 1080 1759 1080 1920 288 63 64 0.01) -join ' ')
Assert-Equal 'a tablet without a band' '63 2560' ((Get-ShotCrop 1440 2623 1440 2560 0 63 0 0.01) -join ' ')
Assert-Equal 'an iPhone shot: status bar off, the rest from the bottom' '186 2581' ((Get-ShotCrop 1320 2868 1320 2868 287 186 0 0.06) -join ' ')
Assert-Equal 'an iPad shot: a scale of 1 keeps the width' '48 1920' ((Get-ShotCrop 2752 2064 2752 2064 144 48 0 0.06) -join ' ')
Assert-Equal 'a wider shot is scaled by the width, not stretched' '31 1632' ((Get-ShotCrop 2160 1710 1080 960 144 31 0 0.06) -join ' ')
Assert-Throws 'a shot too short would be stretched or letterboxed' { Get-ShotCrop 1080 1500 1080 1920 288 63 0 0.01 }
Assert-Throws 'a shot that leaves no room for the status bar' { Get-ShotCrop 1080 1640 1080 1920 288 63 0 0.01 }
Assert-Throws 'a tall phone shot would lose too much of the app' { Get-ShotCrop 1080 2400 1080 1920 288 63 0 0.01 }
Assert-Equal 'the same tall shot is allowed where the form allows it' '63 1632' ((Get-ShotCrop 1080 1800 1080 1920 288 63 0 0.06) -join ' ')

# frame-info.json overrides the defaults.
$work = Join-Path ([IO.Path]::GetTempPath()) ("rtst-caps-" + [guid]::NewGuid().ToString('N'))
try {
    $null = New-Item -ItemType Directory -Force $work
    Assert-Equal 'no frame-info: the form default status bar' 63 (Get-FrameBars $work 'phone').StatusPx
    [IO.File]::WriteAllText((Join-Path $work 'frame-info.json'), '{ "statusBarPx": 80, "navBarPx": 48 }')
    $bars = Get-FrameBars $work 'phone'
    Assert-Equal 'frame-info: an 80 px status bar is cut to the end of its icons' 68 $bars.StatusPx
    Assert-Equal 'frame-info: navigation bar' 48 $bars.NavPx
    foreach ($f in 'tablet', 'iphone-6.9', 'ipad-13') { Assert-Equal "frame-info: $f cuts the whole status bar" 80 (Get-FrameBars $work $f).StatusPx }
} finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }

# The committed frame-info.json files live in this repo (not the marketing repo, Slice 694 part B) and are read from there.
$repoInfo = Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'docs\store-listings\screenshots\dino\phone'
Assert-Equal 'the repo keeps the phone frame-info.json' $true (Test-Path (Join-Path $repoInfo 'frame-info.json'))
Assert-Equal 'the repo frame-info is read, not the form default' $true ((Get-FrameBars $repoInfo 'phone').StatusPx -gt 0)
# Slice 714: the phone shot keeps 36 px of cream above the app (128 px status bar, 92 cut) and the band gives them back, so the bottom cut (the 63 px navigation bar) and the capture size (1080 x 1823) stay.
$phoneBars = Get-FrameBars $repoInfo 'phone'
Assert-Equal 'the phone cut and navigation bar from the repo frame-info' '92 63' "$($phoneBars.StatusPx) $($phoneBars.NavPx)"
$phoneCrop = Get-ShotCrop 1080 1823 1080 1920 (Get-BandHeight 1920 (Get-FrameSpec 'phone').Band) $phoneBars.StatusPx $phoneBars.NavPx 0.01
Assert-Equal 'the phone crop starts at 92 and is 1668 high' '92 1668' ($phoneCrop -join ' ')
Assert-Equal 'the phone bottom cut is the navigation bar' 63 (1823 - $phoneCrop[0] - $phoneCrop[1])

# The data file: every Dino shot has a caption in every listing language that passes the rules; English is the note's text.
$captions = Get-Content (Join-Path $PSScriptRoot '..\..\docs\store-listings\screenshots\captions.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$expected = [ordered]@{ '1-picture' = 'Picture books, read aloud'; '2-voices' = 'A different voice for every character'; '3-record' = 'Record your voice. Be the wolf.'; '4-language' = 'Stories in 22 languages'; '5-shelf' = 'New books on the shelf'; '6-ages' = 'For ages 1 to 9. No ads.' }
foreach ($k in $expected.Keys) { Assert-Equal "caption $k" $expected[$k] (Get-CaptionLine $captions 'dino' $k 'en') }
$listingLangs = 'en', 'ar', 'da', 'de', 'es', 'fa', 'fi', 'fr', 'hi', 'it', 'ja', 'ko', 'nb', 'nl', 'pl', 'pt', 'ro', 'ru', 'sv', 'tr', 'uk', 'zh'
foreach ($lang in $listingLangs) { foreach ($k in $expected.Keys) { Assert-Equal "caption $k in $lang passes the rules" '' (Test-CaptionLine ([string]$captions.dino.$k.$lang)) } }
Assert-Throws 'a missing language fails' { Get-CaptionLine $captions 'dino' '1-picture' 'xx' }
foreach ($lang in $listingLangs) { $family = Get-CaptionFamily $lang; Assert-Equal "a caption font exists for $lang" $true ($null -ne $family) }
# Every caption has a glyph in its language's font (a missing one makes GDI+ draw a fallback font); Fredoka has no Cyrillic, so the check must catch it.
foreach ($lang in $listingLangs) { foreach ($k in $expected.Keys) { Assert-CaptionGlyphs $lang ([string]$captions.dino.$k.$lang) } }
Assert-Equal 'Fredoka has no Cyrillic (the reason Russian uses Andika)' ([string]$captions.dino.'1-picture'.ru -replace ' |,', '' | ForEach-Object { ($_.ToCharArray() | Select-Object -Unique) -join '' }) (Get-MissingGlyphsInFile (Join-Path $FontFolder 'Fredoka-Medium.ttf') ([string]$captions.dino.'1-picture'.ru -replace ' |,', ''))
Assert-Equal 'Russian uses Andika' 'Andika-Regular.ttf' (Get-CaptionFontFile 'ru')
Assert-Equal 'Ukrainian uses Andika' 'Andika-Regular.ttf' (Get-CaptionFontFile 'uk')
Assert-Equal 'Romanian uses Andika' 'Andika-Regular.ttf' (Get-CaptionFontFile 'ro')
Assert-Equal 'Turkish uses Andika' 'Andika-Regular.ttf' (Get-CaptionFontFile 'tr')
Assert-Throws 'a missing glyph fails' { Assert-CaptionGlyphs 'en' ([string][char]0x044F) }
Assert-Throws 'a missing glyph in a system font fails' { Assert-CaptionGlyphs 'zh' ([string][char]0xE000) }

# Font fit, with the phone frame's own band, start size and side margins (as New-FramedShot draws it): a caption too long for one line wraps to two lines at the same font size as a short one (never shrinks while two lines fit).
$phone = Get-FrameSpec 'phone'
$phoneBand = Get-BandHeight $phone.Height $phone.Band
$phoneWidth = $phone.Width - 2 * [int]($phone.Width * 0.06)
$oldBand = 288; $oldStart = 0.28   # the phone band and start before Slice 714
# [int] rounds: 80.64 is 81 px, before and after.
Assert-Equal 'the phone caption start size did not change with the shorter band (Slice 714)' ([int]($oldBand * $oldStart)) ([int]($phoneBand * $phone.Start))
Assert-Equal 'the phone caption starts at 81 px' 81 ([int]($phoneBand * $phone.Start))
$probe = New-Object System.Drawing.Bitmap(10, 10)
$probe.SetResolution(72, 72)
$pg = [System.Drawing.Graphics]::FromImage($probe)
$pg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$pf = New-Object System.Drawing.StringFormat
function Get-CaptionSize([string]$Lang, [string]$Text, [int]$Band, [double]$Start) {
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    if ($RightToLeftLangs -contains $Lang) { $format.FormatFlags = [System.Drawing.StringFormatFlags]::DirectionRightToLeft }
    try {
        $font = Get-FittingFont $pg (Get-CaptionFamily $Lang) $Text $phoneWidth $Band $Start $format
        try { return [int]$font.Size } finally { $font.Dispose() }
    } finally { $format.Dispose() }
}
try {
    $family = Get-CaptionFamily 'en'
    $shortFont = Get-FittingFont $pg $family 'Stories in 22 languages' $phoneWidth $phoneBand $phone.Start $pf
    $longFont = Get-FittingFont $pg $family 'A different voice for every character' $phoneWidth $phoneBand $phone.Start $pf
    Assert-Equal 'a long caption keeps the short caption font size' $shortFont.Size $longFont.Size
    $oneLine = $pg.MeasureString('Stories in 22 languages', $shortFont, $phoneWidth, $pf).Height
    $twoLines = $pg.MeasureString('A different voice for every character', $longFont, $phoneWidth, $pf).Height
    Assert-Equal 'the long caption wraps to a second line' $true ($twoLines -gt $oneLine * 1.5)
    $shortFont.Dispose(); $longFont.Dispose()

    # Every phone caption fits the band in at most two lines (Get-FittingFont throws when not); the sizes before and after Slice 714 are printed, a smaller one is marked.
    Write-Host "Phone caption font px per shot ($($expected.Keys -join ' ')): band $oldBand start $oldStart -> band $phoneBand start $($phone.Start)"
    foreach ($lang in $listingLangs) {
        $before = @(); $after = @(); $smaller = @()
        foreach ($k in $expected.Keys) {
            $text = [string]$captions.dino.$k.$lang
            $old = Get-CaptionSize $lang $text $oldBand $oldStart
            $new = Get-CaptionSize $lang $text $phoneBand $phone.Start
            $before += $old; $after += $new
            if ($new -lt $old) { $smaller += $k }
        }
        $mark = if ($smaller) { "  SMALLER: $($smaller -join ' ')" } else { '' }
        Write-Host "  $lang  $($before -join ' ') -> $($after -join ' ')$mark"
    }
} finally { $pf.Dispose(); $pg.Dispose(); $probe.Dispose() }

# One real render per form from a synthetic raw shot: exact output size, 24-bit (no alpha), the raw file untouched.
function New-SolidPng([string]$Path, [int]$W, [int]$H, [System.Drawing.Color]$Color) {
    $bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $g =[System.Drawing.Graphics]::FromImage($bmp); $g.Clear($Color); $g.Dispose()
    $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
# True when the pixel is the band colour, white, or a blend of the two on the line between them (what an anti-aliased text edge makes): the band holds no other colour.
function Test-PaletteBlend([System.Drawing.Color]$C) {
    $span = 255 - $BandColor.R
    $t = ($C.R - $BandColor.R) / $span
    if ($t -lt -0.02 -or $t -gt 1.02) { return $false }
    return ([math]::Abs($C.G - ($BandColor.G + $t * (255 - $BandColor.G))) -le 6) -and ([math]::Abs($C.B - ($BandColor.B + $t * (255 - $BandColor.B))) -le 6)
}
$red = [System.Drawing.Color]::FromArgb(255, 200, 30, 30)
$cases = @(
    @{ Form = 'phone'; W = 1080; H = 1731; Text = 'A different voice for every character'; Band = 252 },
    @{ Form = 'tablet'; W = 1440; H = 2623; Text = ''; Band = 0 },
    @{ Form = 'iphone-6.9'; W = 1320; H = 2868; Text = 'Stories in 22 languages'; Band = 287 },
    @{ Form = 'ipad-13'; W = 2752; H = 2064; Text = 'Stories in 22 languages'; Band = 103 },
    @{ Form = 'iphone-duo-outer'; W = 1398; H = 2034; Text = 'Stories in 22 languages'; Band = 138 },
    @{ Form = 'iphone-duo-inner'; W = 2853; H = 2007; Text = 'Stories in 22 languages'; Band = 120 }
)
$work = Join-Path ([IO.Path]::GetTempPath()) ("rtst-caps-" + [guid]::NewGuid().ToString('N'))
try {
    $null = New-Item -ItemType Directory -Force $work
    foreach ($case in $cases) {
        $spec = Get-FrameSpec $case.Form
        $raw = Join-Path $work "store-dino-$($case.Form)-1-picture.png"
        New-SolidPng $raw $case.W $case.H $red
        $before = Get-RawHash $raw
        $out = Join-Path $work "out\$($case.Form).png"
        New-FramedShot $raw $out $case.Form $case.Text 'en' (@{ StatusPx = $spec.StatusPx; NavPx = $spec.NavPx })
        $img = [System.Drawing.Bitmap]::FromFile($out)
        try {
            Assert-Equal "$($case.Form): exact output size" "$($spec.Width)x$($spec.Height)" "$($img.Width)x$($img.Height)"
            Assert-Equal "$($case.Form): no alpha channel" 'Format24bppRgb' $img.PixelFormat
            $stray = 0; $screenWrong = 0
            for ($y = 0; $y -lt $img.Height; $y += 3) {
                for ($x = 0; $x -lt $img.Width; $x += 3) {
                    $c = $img.GetPixel($x, $y)
                    if ($y -lt $case.Band) { if (-not (Test-PaletteBlend $c)) { $stray++ } }
                    elseif ([math]::Abs($c.R - 200) -gt 2 -or [math]::Abs($c.G - 30) -gt 2 -or [math]::Abs($c.B - 30) -gt 2) { $screenWrong++ }
                }
            }
            Assert-Equal "$($case.Form): no band pixel outside the palette" 0 $stray
            Assert-Equal "$($case.Form): the screen fills everything under the band, edge to edge" 0 $screenWrong
            if ($case.Text) {
                Assert-Equal "$($case.Form): band corner is the app's Brand colour" ($BandColor.ToArgb()) ($img.GetPixel(2, 2).ToArgb())
                $lit = 0; for ($x = 20; $x -lt ($img.Width - 20); $x += 2) { for ($y = 10; $y -lt ($case.Band - 10); $y += 2) { if ($img.GetPixel($x, $y).G -gt 200) { $lit++ } } }
                Assert-Equal "$($case.Form): caption text is drawn in the band" $true ($lit -gt 20)
            }
        } finally { $img.Dispose() }
        Assert-Equal "$($case.Form): the raw file is untouched" $before (Get-RawHash $raw)
        Assert-Equal "$($case.Form): store-size-check passes the file" 0 @(Get-ImageProblems (Get-ImageFacts $out) (Get-SizeRule $spec.Target)).Count
    }
    # A shot that does not fit fails; nothing is stretched or letterboxed.
    $bad = Join-Path $work 'store-dino-phone-2-voices.png'
    New-SolidPng $bad 1080 1500 $red
    Assert-Throws 'a too-short phone shot fails the render' { New-FramedShot $bad (Join-Path $work 'out\bad.png') 'phone' 'x' 'en' @{ StatusPx = 63; NavPx = 0 } }
    Assert-Equal 'a failed render leaves no file' $false (Test-Path (Join-Path $work 'out\bad.png'))

    # StatusBox (Slice 444): the outer Duo's clock is painted over row by row; a box that cuts the clock or touches the app is refused; a form without a box keeps every pixel.
    # $Marks: black rectangles (x, y, width, height). The page is $red, 4 levels darker from row 300 down, so a painted row must follow its own row.
    function New-ClockPng([string]$Path, [int]$W, [int]$H, [object[]]$Marks) {
        $bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp); $g.Clear($red)
        $dark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 196, 26, 26))
        $g.FillRectangle($dark, 0, 300, $W, ($H - 300)); $dark.Dispose()
        foreach ($m in $Marks) { $g.FillRectangle([System.Drawing.Brushes]::Black, $m[0], $m[1], $m[2], $m[3]) }
        $g.Dispose(); $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    }
    function Get-PixelText([System.Drawing.Bitmap]$B, [int]$X, [int]$Y) { $c = $B.GetPixel($X, $Y); return "$($c.R),$($c.G),$($c.B)" }
    # The outer Duo's cut, measured on the six shots of run 50968868672: the app uses rows 24 (the layout toggle) to 1919 (the tab labels), so both must be in the rendered picture.
    $used = Join-Path $work 'duo-used.png'; $usedOut = Join-Path $work 'out\duo-used.png'
    New-ClockPng $used 1398 2034 @(@(100, 24, 100, 1), @(100, 1919, 100, 1))
    $outer = Get-FrameSpec 'iphone-duo-outer'
    New-FramedShot $used $usedOut 'iphone-duo-outer' 'x' 'en' @{ StatusPx = $outer.StatusPx; NavPx = $outer.NavPx }
    $img = [System.Drawing.Bitmap]::FromFile($usedOut)
    try {
        $kept = 0; for ($y = 0; $y -lt $img.Height; $y++) { $c = $img.GetPixel(150, $y); if ($c.R -lt 100 -and $c.B -lt 100) { $kept++ } }
        Assert-Equal 'the outer Duo cut keeps the top-most and the lowest used row' 2 $kept
    } finally { $img.Dispose() }
    # Small Arabic captions: DrawString put the shadda of the record caption at the very top of the band and cut the damma of the picture caption; both must sit near their letters, inside the band.
    foreach ($key in '1-picture', '3-record') {
        $arOut = Join-Path $work "out\ar-$key.png"
        New-FramedShot $used $arOut 'iphone-duo-outer' ([string]$captions.dino.$key.ar) 'ar' @{ StatusPx = $outer.StatusPx; NavPx = $outer.NavPx }
        $img = [System.Drawing.Bitmap]::FromFile($arOut)
        try {
            $ink = 0; for ($y = 0; $y -lt 16; $y++) { for ($x = 0; $x -lt $img.Width; $x++) { if ($img.GetPixel($x, $y).R -gt 200) { $ink++ } } }
            Assert-Equal "Arabic $key`: no mark at the top edge of the band" 0 $ink
        } finally { $img.Dispose() }
    }
    $duoBars = @{ StatusPx = 0; NavPx = 0 }
    $clock =Join-Path $work 'clock.png'; $clockOut = Join-Path $work 'out\clock.png'
    New-ClockPng $clock 1398 2034 @(, @(1193, 260, 123, 193))
    $before = Get-RawHash $clock
    New-FramedShot $clock $clockOut 'iphone-duo-outer' 'x' 'en' $duoBars
    $img = [System.Drawing.Bitmap]::FromFile($clockOut)
    try {
        $black = 0; for ($y = 142; $y -lt 700; $y += 2) { for ($x = 1100; $x -lt 1398; $x += 2) { if ($img.GetPixel($x, $y).R -lt 190) { $black++ } } }
        Assert-Equal 'StatusBox: no pixel of the clock is left' 0 $black
        Assert-Equal 'StatusBox: a row above the shade takes its own colour' (Get-PixelText $img 1100 (142 + 280)) (Get-PixelText $img 1250 (142 + 280))
        Assert-Equal 'StatusBox: a row under the shade takes its own colour' (Get-PixelText $img 1100 (142 + 400)) (Get-PixelText $img 1250 (142 + 400))
        Assert-Equal 'StatusBox: the two rows differ (the shade is kept)' $true ((Get-PixelText $img 1250 (142 + 280)) -ne (Get-PixelText $img 1250 (142 + 400)))
    } finally { $img.Dispose() }
    Assert-Equal 'StatusBox: the raw file is untouched' $before (Get-RawHash $clock)
    $refused = [ordered]@{ 'app content over the left edge' = @(1100, 300, 100, 20); 'app content over the right edge' = @(1330, 300, 68, 20); 'a clock higher than the box' = @(1200, 200, 60, 100); 'a clock lower than the box' = @(1200, 440, 60, 60) }
    foreach ($name in $refused.Keys) {
        $bad = Join-Path $work 'refused.png'; New-ClockPng $bad 1398 2034 @(, $refused[$name])
        $message = ''; try { New-FramedShot $bad (Join-Path $work 'out\refused.png') 'iphone-duo-outer' 'x' 'en' $duoBars } catch { $message = "$_" }
        Assert-Equal "StatusBox: refused, $name" $true ($message -like '*not on a plain background*')
        Assert-Equal "StatusBox: no file after a refusal, $name" $false (Test-Path (Join-Path $work 'out\refused.png'))
    }
    # The inner Duo, measured on the six shots of run 51730228893 (2853 x 2007): the app uses rows 24 to 1904, the clock and its ring stand at x 2646-2772, y 99-299, and a few black pixels sit in the top right corner. The used rows stay, the clock and the corner go.
    $inner = Get-FrameSpec 'iphone-duo-inner'
    $innerRaw = Join-Path $work 'inner.png'; $innerOut = Join-Path $work 'out\inner.png'
    New-ClockPng $innerRaw 2853 2007 @(@(100, 24, 100, 1), @(100, 1904, 100, 1), @(2646, 99, 127, 201), @(2850, 0, 3, 3))
    New-FramedShot $innerRaw $innerOut 'iphone-duo-inner' 'x' 'en' @{ StatusPx = $inner.StatusPx; NavPx = $inner.NavPx }
    $img = [System.Drawing.Bitmap]::FromFile($innerOut)
    try {
        $kept = 0; $black = 0
        for ($y = 120; $y -lt $img.Height; $y++) {
            $c = $img.GetPixel(150, $y); if ($c.R -lt 100 -and $c.B -lt 100) { $kept++ }
            if ($y -lt 450) { for ($x = 2600; $x -lt 2853; $x += 2) { if ($img.GetPixel($x, $y).R -lt 190) { $black++ } } }
        }
        Assert-Equal 'the inner Duo cut keeps the top-most and the lowest used row' 2 $kept
        Assert-Equal 'the inner Duo clock and the black corner are gone' 0 $black
    } finally { $img.Dispose() }
    Assert-Equal 'a portrait inner shot is refused by the size check (one orientation for the whole set)' 2 @(Get-ImageProblems ([pscustomobject]@{ Width = 2007; Height = 2853; Alpha = $false }) (Get-SizeRule 'appstore-duo-inner')).Count
    Assert-Equal 'only the two Duo displays have a StatusBox' 'iphone-duo-inner,iphone-duo-outer' ((@($FrameSpecs.Keys) | Where-Object { $FrameSpecs[$_].StatusBox } | Sort-Object) -join ',')
    # Without a box nothing is painted: every pixel is the raw shot's, a clock included.
    $plain = Join-Path $work 'nobox.png'; $plainOut = Join-Path $work 'out\nobox.png'
    New-ClockPng $plain 1320 2868 @(, @(1100, 260, 123, 193))
    New-FramedShot $plain $plainOut 'iphone-6.9' 'x' 'en' @{ StatusPx = 186; NavPx = 0 }
    $img = [System.Drawing.Bitmap]::FromFile($plainOut); $rawImg = [System.Drawing.Bitmap]::FromFile($plain)
    try {
        $moved = 0; for ($y = 287; $y -lt 700; $y += 3) { for ($x = 1000; $x -lt 1320; $x += 3) { if ($img.GetPixel($x, $y).ToArgb() -ne $rawImg.GetPixel($x, ($y - 287 + 186)).ToArgb()) { $moved++ } } }
        Assert-Equal 'a form without a StatusBox keeps every pixel of the shot' 0 $moved
    } finally { $img.Dispose(); $rawImg.Dispose() }

    # store-size-check: size, ratio and alpha.
    $rgba = Join-Path $work 'rgba.png'
    $bmp = New-Object System.Drawing.Bitmap(1080, 1920, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb); $bmp.Save($rgba, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    $problems = @(Get-ImageProblems (Get-ImageFacts $rgba) (Get-SizeRule 'play-phone'))
    Assert-Equal 'an RGBA PNG fails on alpha' 1 $problems.Count
    Assert-Equal 'the alpha problem is named' $true ($problems[0] -like '*alpha*')
    $wrong = Join-Path $work 'wrong.png'
    New-SolidPng $wrong 1080 2400 $red
    $problems = @(Get-ImageProblems (Get-ImageFacts $wrong) (Get-SizeRule 'play-phone'))
    Assert-Equal 'a 1080x2400 file fails on size and ratio' 2 $problems.Count
    Assert-Equal 'a 1600x2560 tablet shot (the old live size) fails' 2 @(Get-ImageProblems ([pscustomobject]@{ Width = 1600; Height = 2560; Alpha = $false }) (Get-SizeRule 'play-tablet')).Count
    Assert-Equal 'a non-image fails' 1 @(Get-ImageProblems $null (Get-SizeRule 'play-phone')).Count
    Assert-Equal 'the feature graphic size' '1024x500' "$((Get-SizeRule 'play-feature').Width)x$((Get-SizeRule 'play-feature').Height)"
    Assert-Equal 'the Duo sizes' '1398x2034,2853x2007' ((@((Get-SizeRule 'appstore-duo-outer'), (Get-SizeRule 'appstore-duo-inner')) | ForEach-Object { "$($_.Width)x$($_.Height)" }) -join ',')
    Assert-Throws 'an unknown target is an error' { Get-SizeRule 'play-watch' }
    # A JPEG header is read too (feature graphic).
    $jpg = Join-Path $work 'feature.jpg'
    $bmp = New-Object System.Drawing.Bitmap(1024, 500, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb); $bmp.Save($jpg, [System.Drawing.Imaging.ImageFormat]::Jpeg); $bmp.Dispose()
    Assert-Equal 'a 1024x500 JPEG passes the feature graphic check' 0 @(Get-ImageProblems (Get-ImageFacts $jpg) (Get-SizeRule 'play-feature')).Count

    # Preview videos: the encoding limits on a parsed ffprobe answer.
    $good = '{"streams":[{"codec_type":"video","codec_name":"h264","profile":"High","width":886,"height":1920,"r_frame_rate":"30/1","bit_rate":"11000000"},{"codec_type":"audio","codec_name":"aac","channels":2,"sample_rate":"48000","bit_rate":"256000"}],"format":{"duration":"20.0"}}' | ConvertFrom-Json
    Assert-Equal 'a good iPhone preview passes' 0 @(Get-VideoProblems $good (Get-SizeRule 'preview-iphone') 27500000).Count
    $slow = '{"streams":[{"codec_type":"video","codec_name":"h264","profile":"Main","width":1080,"height":1920,"r_frame_rate":"60/1"},{"codec_type":"audio","codec_name":"mp3","channels":1,"sample_rate":"22050","bit_rate":"128000"}],"format":{"duration":"40.0"}}' | ConvertFrom-Json
    Assert-Equal 'a wrong size, profile, 60 fps, 40 s, low bit rate and bad audio each fail' 9 @(Get-VideoProblems $slow (Get-SizeRule 'preview-iphone') 1000000).Count
    $lowAudio = '{"streams":[{"codec_type":"video","codec_name":"h264","profile":"High","width":886,"height":1920,"r_frame_rate":"30/1","bit_rate":"11000000"},{"codec_type":"audio","codec_name":"aac","channels":2,"sample_rate":"48000","bit_rate":"128000"}],"format":{"duration":"20.0"}}' | ConvertFrom-Json
    Assert-Equal 'a 128 kbps audio track fails on its own' 1 @(Get-VideoProblems $lowAudio (Get-SizeRule 'preview-iphone') 27500000).Count
    Assert-Equal 'a rational frame rate' 29.97 ([math]::Round((ConvertTo-Fps '30000/1001'), 2))
} finally { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }

if ($script:failed -gt 0) { Write-Host "$($script:failed) check(s) failed."; exit 1 }
Write-Host 'test-store-captions: all passed.'
exit 0
