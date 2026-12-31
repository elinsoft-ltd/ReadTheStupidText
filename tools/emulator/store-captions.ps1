<#
.SYNOPSIS
  Slice 433 item 1: the store frame of a Dino screenshot. The app screen fills the picture edge to edge at the exact store size, with a caption band across the top in the app's own colour and font. The raw PNGs are never touched.
.DESCRIPTION
  Frame (the note docs/plan/notes/2026-11-23-dino-store-screenshots-and-video.md, Constraints and Decisions): no device frame, no status bar, no letterbox, no stretch and no colour outside the app's palette.
  Palette and font are read from the Dino app's resources (read only): the band is Brand #5B57E8 (src/Dino/DinoReader.App/App.xaml, key Brand), the text is white, the font is Fredoka Medium
  (Resources/Fonts/Fredoka-Medium.ttf, which has no Cyrillic: Russian uses Andika-Regular.ttf, the app's reading font; Farsi and Arabic use Vazirmatn.ttf, which the app uses for them; every caption is checked glyph by glyph against its font and the run fails on a missing one, never a silent fallback; Japanese and Chinese use the Windows UI fonts Yu Gothic UI Semibold and Microsoft YaHei UI, because Fredoka has no such glyphs).
  Layout: a solid band across the top (Play phone 13.125% of the height = 252 px, under the 20% Play allows; the App Store sets 5% to 10%) holds the caption, centred, one or two lines. The raw shot is scaled to the output WIDTH (one scale for both axes, so never stretched) and cropped
  at the top by the status bar (the Play phone keeps 36 px of its cream, Get-TopCut in store-frames.ps1; the icons are always cut) and at the bottom by the navigation bar plus a small remainder; it fills exactly the area under the band.
  The caption lines (Slice 736): Get-CaptionLines breaks the caption itself (at most two lines; Korean and every language written with spaces only at spaces, Japanese and Chinese between characters but never a line of one character), Get-CaptionFit picks the largest font size at which that fits the band less 24 px, closing the distance between the two lines down to $MinLinePitch x the font size when the natural line height is too tall, and each line is drawn on its own (no wrapping by DrawString). A shot whose ratio does not fit (the app would be cropped by more than the form allows, or would have to be letterboxed) FAILS the run (Get-ShotCrop): nothing is stretched, letterboxed or cut beyond the allowance.
  The forms (Get-FrameSpec): phone = Play phone 1080 x 1920 (the emulator runs with `wm size` set by store-screenshots.ps1 so the shot fits exactly); tablet = Play tablet 1440 x 2560, NO caption (large-screen guidance), written to tablet-framed/;
  iphone-6.9 = App Store iPhone 1320 x 2868; ipad-13 = App Store iPad 13" landscape 2752 x 2064; iphone-duo-outer = iPhone Duo outer display 1398 x 2034 and iphone-duo-inner = inner display in landscape 2853 x 2007 (Slice 444; bands 6.8% and 6%; the clock stands beside the app on both and is painted out, Hide-StatusBox).
  The status bar and navigation bar heights of the raw shots are read from <ShotsRoot>/<app>/<form>/frame-info.json when it exists (a custom -ShotsRoot run of store-screenshots.ps1 writes it there), else from the tracked docs/store-listings/screenshots/<app>/<form>/frame-info.json in this repo ({ "statusBarPx": n, "navBarPx": n }, written by store-screenshots.ps1 from the device); without either the form's default is used.
  Raw shots and outputs live under <marketing repo>/store-listings/screenshots (env DINO_MARKETING_REPO, default D:\DinoMarketing; Slice 694 part B).
  Caption lines live in docs/store-listings/screenshots/captions.json (this repo): { "<app>": { "<n>-<screen>": { "<lang>": "line" } } }. A shot with no line for the language fails the run (never a blank band).
  Raw shots: <ShotsRoot>/<app>/<form>/store-<app>-<form>-<n>-<screen>.png (-ShotsRoot, else the marketing repo path above; it must exist). A screen whose app text follows the language (iphone-duo-outer 3-record) may have a raw of its own, store-<app>-<form>-<n>-<screen>-<lang>.png, which takes the shared name in that language's output; with none, the shared raw is used and a warning says so. Output: <app>/<form>-captioned/<lang>/ with the same file names (tablet: <app>/tablet-framed/).
  Run: pwsh -NoProfile -File tools/emulator/store-captions.ps1 -App dino -Form phone -Lang en
  Rules for the lines (stores.md, Captions): no price, ranking, "best", "free" or call to action; at most 45 characters.
#>
param(
    [ValidateSet('rtst', 'dino')][string]$App,
    [ValidateSet('phone', 'tablet', 'iphone-6.9', 'ipad-13', 'iphone-duo-outer', 'iphone-duo-inner')][string]$Form,
    [ValidatePattern('^[a-z]{2,3}(-[A-Za-z0-9]+)?$')][string]$Lang = 'en',
    [string]$ShotsRoot,
    [string]$CaptionsFile,
    [string]$ContactSheet   # optional: also write a small contact sheet PNG of the framed shots here
)
$ErrorActionPreference = 'Stop'; . (Join-Path $PSScriptRoot '..\rtst-maintenance.ps1'); Assert-RtstTestsAllowed $App   # Slice 510 (a dot-sourced self-test passes no -App)
$repoRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
# Slice 694 part B: the pictures live in the private marketing repo (env DINO_MARKETING_REPO, default D:\DinoMarketing); captions.json (text) stays in this repo.
if (-not $ShotsRoot) { $marketingRepo = if ($env:DINO_MARKETING_REPO) { $env:DINO_MARKETING_REPO } else { 'D:\DinoMarketing' }; $ShotsRoot = Join-Path $marketingRepo 'store-listings\screenshots' }
if (-not $CaptionsFile) { $CaptionsFile = Join-Path $repoRoot 'docs\store-listings\screenshots\captions.json' }
Add-Type -AssemblyName System.Drawing

$MaxCaptionLength = 45
# The app's palette (src/Dino/DinoReader.App/App.xaml: Brand). The only colours the caption band may hold are this and white (and the blends of the two the text edge makes).
$BandColor = [System.Drawing.ColorTranslator]::FromHtml('#5B57E8')
$TextColor = [System.Drawing.Color]::White
$FontFolder = Join-Path $repoRoot 'src\Dino\DinoReader.App\Resources\Fonts'
$MaxCaptionLines = 2           # a caption takes at most two lines, in every font (Slice 736: counted lines, not a height ratio)
$MinLinePitch = 1.15           # (about 1.2; 1.15 keeps Andika's two lines at 81 px inside the 228 px with room for rounding) the closest two lines may sit, from baseline to baseline, as a multiple of the font size: their accents and descenders do not touch
$CjkBreakLangs = @('ja', 'zh') # these may break between any two characters; every other language breaks only at a space
$RightToLeftLangs = @('fa', 'ar')
$MinRtlDrawStringPx = 72       # right-to-left captions smaller than this are drawn as outlines (Add-CaptionText)
# Currency signs by code point (pound U+00A3, euro U+20AC) so the file stays ASCII and reads the same in Windows PowerShell 5.1 and pwsh.
$PricePattern = '[$' + [char]0x00A3 + [char]0x20AC + ']|\d\s*(usd|eur|gbp)\b'
# Apple 2.3.7 and Play policy: no price, ranking or call to action. ("new" is allowed: the note's own caption is "New books on the shelf".)
$ForbiddenWords = @('best', 'top', 'free', 'sale', 'discount', 'download', 'try now', '#1', 'million')

# The frame sizes (Get-FrameSpec, Get-BandHeight) live in store-frames.ps1, which store-screenshots.ps1 shares.
. (Join-Path $PSScriptRoot 'store-frames.ps1')

# Pure: the caption problems for one line (empty = fine). Prices, rankings and calls to action are out (Apple 2.3.7, Play policy).
function Test-CaptionLine([string]$Line) {
    if ([string]::IsNullOrWhiteSpace($Line)) { return 'empty' }
    if ($Line.Length -gt $MaxCaptionLength) { return "longer than $MaxCaptionLength characters" }
    if ($Line -match $PricePattern) { return 'looks like a price' }
    foreach ($w in $ForbiddenWords) { if ($Line -match ('(?i)(^|\W)' + [regex]::Escape($w) + '(\W|$)')) { return "contains '$w'" } }
    return ''
}

# Pure: which part of a raw shot goes under the band. The raw shot is scaled to the output width (one scale for both axes), the status bar (less the form's TopAir, Get-TopCut) is cut off the top, the navigation bar and a small remainder off the bottom, and what is left must fill the area under
# the band exactly. Returns @(srcY, srcHeight) in raw pixels. Throws when the shot cannot fill the area without a stretch, a letterbox or a cut beyond $MaxBottomFraction of its height, or when the status bar would show.
function Get-ShotCrop([int]$SrcWidth, [int]$SrcHeight, [int]$OutWidth, [int]$OutHeight, [int]$BandHeight, [int]$StatusPx, [int]$NavPx, [double]$MaxBottomFraction) {
    $scale = [double]$OutWidth / $SrcWidth
    $areaSrcHeight = ($OutHeight - $BandHeight) / $scale
    $crop = $SrcHeight - $areaSrcHeight
    $tolerance = 1.5 / $scale
    if ($crop -lt -$tolerance) { throw "The $SrcWidth x $SrcHeight shot is too short to fill $OutWidth x $($OutHeight - $BandHeight) at its own ratio: it would have to be stretched or letterboxed. Make the shot at a taller size (store-screenshots.ps1 sets it)." }
    if ($crop -lt $StatusPx + $NavPx - $tolerance) { throw "The $SrcWidth x $SrcHeight shot leaves no room to cut the status bar ($StatusPx px) and navigation bar ($NavPx px) off: the status bar would show." }
    $extra = $crop - $StatusPx - $NavPx
    if ($extra -gt $MaxBottomFraction * $SrcHeight + $tolerance) { throw "Filling $OutWidth x $($OutHeight - $BandHeight) from the $SrcWidth x $SrcHeight shot would cut $([int][math]::Round($extra)) px of the app off the bottom (more than $([math]::Round($MaxBottomFraction * 100, 1))% of its height). Not cropped, not stretched, not letterboxed: take the shot at another size." }
    $top = [math]::Min([double]$StatusPx, $crop)
    return @([int][math]::Round($top), [int][math]::Round($areaSrcHeight))
}

# Pure: the caption for a shot key and language from the parsed data file; throws when missing.
function Get-CaptionLine($Captions, [string]$App, [string]$Key, [string]$Lang) {
    $line = $Captions.$App.$Key.$Lang
    if (-not $line) { throw "No $Lang caption for $App $Key in captions.json." }
    $problem = Test-CaptionLine $line
    if ($problem) { throw "Caption for $App $Key ($Lang) rejected: $problem." }
    return [string]$line
}

# Pure: what raw shot files are ordered by (Slice 433 review pass 2, finding 5): the name without .png, so store-dino-phone-4-language (Spanish) comes before store-dino-phone-4-language-ja (a name sort with the extension puts '-' before '.').
function Get-ShotOrderKey([string]$FileName) { return [IO.Path]::GetFileNameWithoutExtension($FileName).ToLowerInvariant() }

# Pure: the shot key (<n>-<screen>) from a raw file name store-<app>-<form>-<n>-<screen>.png.
function Get-ShotKey([string]$FileName, [string]$App, [string]$Form) {
    $prefix = "store-$App-$Form-"
    if (-not $FileName.StartsWith($prefix) -or -not $FileName.EndsWith('.png')) { return $null }
    return $FileName.Substring($prefix.Length, $FileName.Length - $prefix.Length - 4)
}

# Pure: the caption key of a shot key: an extra file of the same screen in another language (4-language-ja) uses the caption of its screen (4-language).
function Get-CaptionKey([string]$ShotKey) { return ($ShotKey -replace '^(\d+-[a-z]+)-[a-z]{2,3}$', '$1') }   # the same suffix rule as Get-PerLanguageScreen

# Slice 750 item 2: the screens whose app text follows the language, so the raw picture is taken once per language (store-<app>-<form>-<n>-<screen>-<lang>.png) beside the shared one.
# Only these screens: a name ending in a language code is otherwise a normal extra picture for every set (4-language-ja).
$script:PerLanguageScreens = @{ 'iphone-duo-outer' = @('3-record') }

# Pure: the per-language screen a shot key belongs to (3-record, 3-record-de), or $null for every other shot.
function Get-PerLanguageScreen([string]$ShotKey, [string]$Form) {
    foreach ($screen in @($script:PerLanguageScreens[$Form])) {
        if ($screen -and ($ShotKey -eq $screen -or $ShotKey -match ('^' + [regex]::Escape($screen) + '-[a-z]{2,3}$'))) { return $screen }
    }
    return $null
}

# Pure: which raw files one language's set is made of, and the name each gets in the set. A per-language screen takes the language's own raw and no other
# language's; with no raw of its own it falls back to the shared one (store-...-3-record.png). Every other raw is used as it is, whatever the language.
function Select-ShotsForLanguage([string[]]$FileNames, [string]$App, [string]$Form, [string]$Lang) {
    $hasOwn = @{}
    foreach ($file in $FileNames) {
        $key = Get-ShotKey $file $App $Form
        $screen = if ($key) { Get-PerLanguageScreen $key $Form } else { $null }
        if ($screen -and $key -eq "$screen-$Lang") { $hasOwn[$screen] = $true }
    }
    foreach ($file in $FileNames) {
        $key = Get-ShotKey $file $App $Form
        $screen = if ($key) { Get-PerLanguageScreen $key $Form } else { $null }
        if (-not $screen) { [pscustomobject]@{ File = $file; OutName = $file }; continue }
        if ($key -eq $screen -and -not $hasOwn[$screen]) { Write-Warning "${Form} ${Lang}: no raw of its own for ${screen}, the shared raw is used (the app text in it may be in another language)" }
        if ($key -eq "$screen-$Lang" -or ($key -eq $screen -and -not $hasOwn[$screen])) { [pscustomobject]@{ File = $file; OutName = "store-$App-$Form-$screen.png" } }
    }
}

# Pure: what to cut off a form's raw shots at the top (Get-TopCut of the status bar height) and at the bottom (the navigation bar height); the heights are <raw folder>/frame-info.json's when it exists, else the form's defaults.
function Get-FrameBars([string]$RawDir, [string]$Form) {
    $spec = Get-FrameSpec $Form
    $bars = @{ StatusPx = $spec.StatusPx; NavPx = $spec.NavPx }
    $file = Join-Path $RawDir 'frame-info.json'
    if (Test-Path $file) {
        $info = Get-Content $file -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($null -ne $info.statusBarPx) { $bars.StatusPx = [int]$info.statusBarPx }
        if ($null -ne $info.navBarPx) { $bars.NavPx = [int]$info.navBarPx }
    }
    $bars.StatusPx = Get-TopCut $spec $bars.StatusPx
    return $bars
}

$script:PrivateFonts = $null
$CyrillicLangs = @('ru', 'pl', 'ro', 'tr', 'uk') # pl, ro, tr: Fredoka has no Latin Extended (ą, ż, ł, ș, ț, ğ, ş...), so Polish, Romanian and Turkish use Andika too (Slice 664 B3, E, F3)
$SystemFonts = @{ 'ja' = 'Yu Gothic UI Semibold'; 'zh' = 'Microsoft YaHei UI'; 'ko' = 'Malgun Gothic'; 'hi' = 'Nirmala UI' }

# Pure: the app font file (in Resources/Fonts) a language's captions use. Fredoka has no Cyrillic, so Russian uses Andika, the app's reading font.
function Get-CaptionFontFile([string]$Lang) {
    if ($RightToLeftLangs -contains $Lang) { return 'Vazirmatn.ttf' }
    if ($CyrillicLangs -contains $Lang) { return 'Andika-Regular.ttf' }
    return 'Fredoka-Medium.ttf'
}

function Read-FontU16([byte[]]$B, [int]$O) { return ([int]$B[$O] -shl 8) -bor [int]$B[$O + 1] }
function Read-FontU32([byte[]]$B, [int]$O) { return ([long]$B[$O] -shl 24) -bor ([long]$B[$O + 1] -shl 16) -bor ([long]$B[$O + 2] -shl 8) -bor [long]$B[$O + 3] }

# Pure: true when a cmap subtable (format 4 or 12) at $Sub maps the code point to a real glyph.
function Test-CmapSubtable([byte[]]$B, [int]$Sub, [int]$Cp) {
    $format = Read-FontU16 $B $Sub
    if ($format -eq 12) {
        $groups = Read-FontU32 $B ($Sub + 12)
        for ($i = 0; $i -lt $groups; $i++) {
            $g = $Sub + 16 + 12 * $i
            if ($Cp -ge (Read-FontU32 $B $g) -and $Cp -le (Read-FontU32 $B ($g + 4))) { return $true }
        }
        return $false
    }
    if ($format -ne 4 -or $Cp -gt 0xFFFF) { return $false }
    $segX2 = Read-FontU16 $B ($Sub + 6)
    $endOff = $Sub + 14; $startOff = $endOff + $segX2 + 2; $deltaOff = $startOff + $segX2; $rangeOff = $deltaOff + $segX2
    for ($i = 0; $i -lt ($segX2 / 2); $i++) {
        if ($Cp -gt (Read-FontU16 $B ($endOff + 2 * $i))) { continue }
        if ($Cp -lt (Read-FontU16 $B ($startOff + 2 * $i))) { return $false }
        $delta = Read-FontU16 $B ($deltaOff + 2 * $i)
        $ro = Read-FontU16 $B ($rangeOff + 2 * $i)
        if ($ro -eq 0) { return ((($Cp + $delta) -band 0xFFFF) -ne 0) }
        $glyph = Read-FontU16 $B ($rangeOff + 2 * $i + $ro + 2 * ($Cp - (Read-FontU16 $B ($startOff + 2 * $i))))
        return ($glyph -ne 0)
    }
    return $false
}

# Pure: the characters of $Text that a font file (TrueType, read by its cmap table) has no glyph for, as one string ('' = all covered). Spaces and punctuation the caption rules allow are checked like the rest.
function Get-MissingGlyphsInFile([string]$FontPath, [string]$Text) {
    $b = [IO.File]::ReadAllBytes($FontPath)
    $tables = Read-FontU16 $b 4
    $cmap = -1
    for ($i = 0; $i -lt $tables; $i++) { if ([Text.Encoding]::ASCII.GetString($b, 12 + 16 * $i, 4) -eq 'cmap') { $cmap = [int](Read-FontU32 $b (12 + 16 * $i + 8)) } }
    if ($cmap -lt 0) { throw "Font file $FontPath has no cmap table." }
    $subs = @(0..((Read-FontU16 $b ($cmap + 2)) - 1) | ForEach-Object { $cmap + [int](Read-FontU32 $b ($cmap + 4 + 8 * $_ + 4)) })
    $missing = New-Object System.Text.StringBuilder
    foreach ($ch in $Text.ToCharArray()) {
        $found = $false
        foreach ($s in $subs) { if (Test-CmapSubtable $b $s ([int]$ch)) { $found = $true; break } }
        if (-not $found -and $missing.ToString().IndexOf($ch) -lt 0) { $null = $missing.Append($ch) }
    }
    return $missing.ToString()
}

# The characters of $Text an installed Windows font has no glyph for (GDI GetGlyphIndices; Windows would otherwise draw them in a fallback font).
function Get-MissingGlyphsInSystemFont([string]$FamilyName, [string]$Text) {
    if (-not ('CaptionGlyphProbe' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class CaptionGlyphProbe {
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern uint GetGlyphIndicesW(IntPtr dc, string text, int count, ushort[] idx, uint flags);
    public static void Free(IntPtr hfont) { DeleteObject(hfont); }
    public static string Missing(IntPtr hfont, string text) {
        IntPtr dc = GetDC(IntPtr.Zero);
        IntPtr old = SelectObject(dc, hfont);
        try {
            ushort[] idx = new ushort[text.Length];
            if (GetGlyphIndicesW(dc, text, text.Length, idx, 1) == 0xFFFFFFFF) throw new InvalidOperationException("GetGlyphIndicesW failed");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < idx.Length; i++) if (idx[i] == 0xFFFF && sb.ToString().IndexOf(text[i]) < 0) sb.Append(text[i]);
            return sb.ToString();
        } finally { SelectObject(dc, old); ReleaseDC(IntPtr.Zero, dc); }
    }
}
'@
    }
    $font = New-Object System.Drawing.Font($FamilyName, 20, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $hfont = $font.ToHfont()
    try { return [CaptionGlyphProbe]::Missing($hfont, $Text) }
    finally { [CaptionGlyphProbe]::Free($hfont); $font.Dispose() }
}

# Throws when the font a language's captions use has no glyph for a character of the line (GDI+ would silently draw it in another font).
function Assert-CaptionGlyphs([string]$Lang, [string]$Text) {
    if ($SystemFonts.ContainsKey($Lang)) { $missing = Get-MissingGlyphsInSystemFont $SystemFonts[$Lang] $Text; $fontName = $SystemFonts[$Lang] }
    else { $file = Get-CaptionFontFile $Lang; $missing = Get-MissingGlyphsInFile (Join-Path $FontFolder $file) $Text; $fontName = $file }
    if ($missing) { throw "The caption font for '$Lang' ($fontName) has no glyph for: $missing in '$Text'. Pick a font that covers it; a substitute font is not allowed on a store shot." }
}

# The font family of a language's captions: the app's own font files for Latin, Cyrillic, Farsi and Arabic; the Windows UI font for Japanese and Chinese. Throws when it is not there (Windows would substitute another).
function Get-CaptionFamily([string]$Lang) {
    if ($SystemFonts.ContainsKey($Lang)) {
        $family = New-Object System.Drawing.FontFamily($SystemFonts[$Lang])
        if ($family.Name -ne $SystemFonts[$Lang]) { throw "Font '$($SystemFonts[$Lang])' is not installed (Windows substituted '$($family.Name)'); captions in '$Lang' need it." }
        return $family
    }
    $file = Get-CaptionFontFile $Lang
    $wanted = if ($RightToLeftLangs -contains $Lang) { 'Vazirmatn Medium' } elseif ($CyrillicLangs -contains $Lang) { 'Andika*' } else { 'Fredoka*' }
    if (-not $script:PrivateFonts) { $script:PrivateFonts = @{} }
    if (-not $script:PrivateFonts.ContainsKey($file)) {
        $collection = New-Object System.Drawing.Text.PrivateFontCollection
        $collection.AddFontFile((Join-Path $FontFolder $file))
        $script:PrivateFonts[$file] = $collection
    }
    $match = @($script:PrivateFonts[$file].Families | Where-Object { $_.Name -like $wanted })
    if ($match.Count -eq 0) { throw "Font file $file has no family '$wanted' (it has: $(($script:PrivateFonts[$file].Families | ForEach-Object Name) -join ', '))." }
    return $match[0]
}

# Pure: the characters of a line that count as characters (letters and digits; punctuation and spaces do not).
function Get-CaptionCharCount([string]$Line) { return @($Line.ToCharArray() | Where-Object { [char]::IsLetterOrDigit($_) }).Count }

# Pure: false when a line may not start with this character: closing and other punctuation (the ideographic comma and full stop, the full-width ones) and the prolonged sound mark.
function Test-LineStartAllowed([char]$Ch) {
    if ($Ch -eq [char]0x30FC) { return $false }
    return (@('ClosePunctuation', 'FinalQuotePunctuation', 'OtherPunctuation') -notcontains [char]::GetUnicodeCategory($Ch).ToString())
}

# Pure: true when this character ends a sentence: full stop, exclamation mark, question mark, the Arabic question mark (U+061F) and the Devanagari danda (U+0964).
function Test-SentenceEnd([char]$Ch) { return (@(0x2E, 0x21, 0x3F, 0x061F, 0x0964) -contains [int]$Ch) }

# Pure: false when a line may not end with this character (an opening bracket or quote).
function Test-LineEndAllowed([char]$Ch) { return (@('OpenPunctuation', 'InitialQuotePunctuation') -notcontains [char]::GetUnicodeCategory($Ch).ToString()) }

# Pure: a Japanese or Chinese line is fine when it holds at least two characters (punctuation does not count), does not start with closing punctuation and does not end with an opening one.
function Test-CjkLine([string]$Line) {
    if ((Get-CaptionCharCount $Line) -lt 2) { return $false }
    return ((Test-LineStartAllowed $Line[0]) -and (Test-LineEndAllowed $Line[$Line.Length - 1]))
}

# Pure (Slice 736): the lines of a caption, or $null when it does not fit in $MaxCaptionLines lines of $MaxWidth. $Measure is a scriptblock that takes a string and returns its width, so the same function serves the measuring and the drawing.
# An explicit line break in the caption always counts. Otherwise one line when it fits; else two, the most even pair (the smallest wider line; on a tie the longer first line): with $BreakAnywhere (Japanese, Chinese) between any two characters, only pairs that Test-CjkLine
# accepts, and when some such pair's first line ends with closing or other punctuation (a sentence or clause end, not U+30FC) only those; else (every language written with spaces, Korean included) only at a space, and when some such pair's first line ends a
# sentence (Test-SentenceEnd, not a comma) only those. A word wider than the line leaves no pair, so the size does not fit.
function Get-CaptionLines([string]$Text, [double]$MaxWidth, [scriptblock]$Measure, [bool]$BreakAnywhere) {
    $whole = $Text.Trim()
    if ($whole -match '[\r\n]') {
        $parts = @($whole -split '\r?\n' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        if ($parts.Count -gt $MaxCaptionLines) { return $null }
        foreach ($p in $parts) { if ([double](& $Measure $p) -gt $MaxWidth) { return $null } }
        return , $parts
    }
    if ([double](& $Measure $whole) -le $MaxWidth) { return , @($whole) }
    $best = $null; $bestWidth = [double]::MaxValue; $bestEnd = $null; $bestEndWidth = [double]::MaxValue
    for ($i = $whole.Length - 1; $i -ge 1; $i--) {
        if (-not $BreakAnywhere -and $whole[$i] -ne [char]' ') { continue }
        $first = $whole.Substring(0, $i).TrimEnd(); $second = $whole.Substring($i).TrimStart()
        if (-not $first -or -not $second) { continue }
        $secondWidth = [double](& $Measure $second)
        if ($secondWidth -gt $MaxWidth) { break }   # a shorter first line only lengthens the second
        $firstWidth = [double](& $Measure $first)
        if ($firstWidth -gt $MaxWidth) { continue }
        if ($BreakAnywhere -and -not ((Test-CjkLine $first) -and (Test-CjkLine $second))) { continue }
        $widest = [math]::Max($firstWidth, $secondWidth)
        if ($widest -lt $bestWidth) { $best = @($first, $second); $bestWidth = $widest }
        $last = $first[$first.Length - 1]
        $preferred = if ($BreakAnywhere) { $last -ne [char]0x30FC -and -not (Test-LineStartAllowed $last) } else { Test-SentenceEnd $last }
        if ($preferred -and $widest -lt $bestEndWidth) { $bestEnd = @($first, $second); $bestEndWidth = $widest }
    }
    if ($bestEnd) { return , $bestEnd }
    if ($best) { return , $best }
    return $null
}

# The string format every caption line is measured and drawn with: centred, no wrapping, no clipping (the lines are broken by Get-CaptionLines, never by DrawString), right-to-left for Arabic and Farsi.
function New-CaptionFormat([string]$Lang) {
    $fmt = New-Object System.Drawing.StringFormat
    $fmt.Alignment = [System.Drawing.StringAlignment]::Center
    $fmt.LineAlignment = [System.Drawing.StringAlignment]::Near
    $flags = [System.Drawing.StringFormatFlags]::NoWrap -bor [System.Drawing.StringFormatFlags]::NoClip
    if ($RightToLeftLangs -contains $Lang) { $flags = $flags -bor [System.Drawing.StringFormatFlags]::DirectionRightToLeft }
    $fmt.FormatFlags = $flags
    return $fmt
}

# The largest font size (down to 10 px) at which the caption takes at most two lines and the block fits the band less 24 px (Slice 736). A line's height is the font's ascent plus descent; two lines sit one natural line height apart when that fits,
# else closer, down to $MinLinePitch x the size. Returns Font (the caller disposes it), Lines, Pitch (baseline to baseline), Box (one line's height) and Size. $Format comes from New-CaptionFormat.
function Get-CaptionFit([System.Drawing.Graphics]$G, [System.Drawing.FontFamily]$Family, [string]$Text, [int]$MaxWidth, [int]$BandHeight, [double]$StartFraction, [System.Drawing.StringFormat]$Format, [string]$Lang) {
    $style = [System.Drawing.FontStyle]::Regular
    $em = [double]$Family.GetEmHeight($style)
    $naturalEm = [double]$Family.GetLineSpacing($style) / $em
    $boxEm = [math]::Min($naturalEm, ([double]$Family.GetCellAscent($style) + [double]$Family.GetCellDescent($style)) / $em)
    $floorEm = [math]::Min($MinLinePitch, $naturalEm)
    $avail = $BandHeight - 24
    $anywhere = $CjkBreakLangs -contains $Lang
    for ($size = [int]($BandHeight * $StartFraction); $size -ge 10; $size--) {
        $font = New-Object System.Drawing.Font($Family, $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
        $measure = { param($s) $G.MeasureString($s, $font, 100000, $Format).Width }.GetNewClosure()
        $lines = Get-CaptionLines $Text $MaxWidth $measure $anywhere
        if ($null -ne $lines) {
            $count = @($lines).Count
            $box = $boxEm * $size   # one line's height: never more than the font's line spacing (Vazirmatn's win ascent plus descent, 1.709 em, is far above its 1.5625 em spacing)
            $pitch = $naturalEm * $size
            if ($count -gt 1) { $pitch = [math]::Min($pitch, ($avail - $box) / ($count - 1)) }
            if ($box -le $avail -and ($count -eq 1 -or $pitch -ge $floorEm * $size)) { return [pscustomobject]@{ Font = $font; Lines = @($lines); Pitch = $pitch; Box = $box; Size = $size } }
        }
        $font.Dispose()
    }
    throw "Caption does not fit the band: $Text"
}

# Draws one caption line. DrawString puts the Arabic marks (shadda, damma) far off their letters, even outside the band, below about 70 px (seen on the outer Duo's 56 px captions), so small right-to-left text is drawn as an outline, which places them right.
function Add-CaptionLine([System.Drawing.Graphics]$G, [string]$Line, [System.Drawing.Font]$Font, [System.Drawing.Brush]$Brush, [System.Drawing.RectangleF]$Rect, [System.Drawing.StringFormat]$Format, [string]$Lang) {
    if ($RightToLeftLangs -notcontains $Lang -or $Font.Size -ge $MinRtlDrawStringPx) { $G.DrawString($Line, $Font, $Brush, $Rect, $Format); return }
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    try {
        $path.FillMode = [System.Drawing.Drawing2D.FillMode]::Winding
        $path.AddString($Line, $Font.FontFamily, [int]$Font.Style, $Font.Size, $Rect, $Format)
        $G.FillPath($Brush, $path)
        $pen = New-Object System.Drawing.Pen($Brush, 0.75)   # closes the hairline where two joined letters meet
        $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
        try { $G.DrawPath($pen, $path) } finally { $pen.Dispose() }
    } finally { $path.Dispose() }
}

# Draws the caption of a Get-CaptionFit result: each line on its own in a rectangle of the side margins, the block of lines centred in the band by its line boxes.
function Add-CaptionText([System.Drawing.Graphics]$G, $Fit, [System.Drawing.Brush]$Brush, [double]$Left, [double]$Width, [double]$BandHeight, [System.Drawing.StringFormat]$Format, [string]$Lang) {
    $lines = @($Fit.Lines)
    $top = ($BandHeight - (($lines.Count - 1) * $Fit.Pitch + $Fit.Box)) / 2
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $rect = New-Object System.Drawing.RectangleF([single]$Left, [single]($top + $i * $Fit.Pitch), [single]$Width, [single]$Fit.Box)
        Add-CaptionLine $G $lines[$i] $Fit.Font $Brush $rect $Format $Lang
    }
}

# Draws the part of $Src chosen by Get-ShotCrop into the area under the band, scaled to the output width.
function Add-ScreenArea([System.Drawing.Graphics]$G, [System.Drawing.Image]$Src, [int]$OutWidth, [int]$BandHeight, [int]$OutHeight, [int[]]$Crop) {
    $attributes = New-Object System.Drawing.Imaging.ImageAttributes
    try {
        $attributes.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $dest = New-Object System.Drawing.Rectangle(0, $BandHeight, $OutWidth, ($OutHeight - $BandHeight))
        $G.DrawImage($Src, $dest, 0, $Crop[0], $Src.Width, $Crop[1], [System.Drawing.GraphicsUnit]::Pixel, $attributes)
    } finally { $attributes.Dispose() }
}

# Paints a clock that no crop can remove out of the loaded picture (never the file): each row of the box (x, y, width, height) gets the colour of the pixel just left of it.
# Throws unless every pixel of the line just around the box is within 8 levels per channel of its first one (iOS draws a glow of up to 4 levels round the clock): anything more means the box cuts the clock or touches the app.
# A form with a $Ring (StatusRing) has one way out when that check fails, because the app reaches into the ring's backdrop: top, left and right are then checked above the ring's app row only, those rows are painted as usual, and Set-StatusRingFill takes the disc out of the app below.
function Hide-StatusBox([System.Drawing.Bitmap]$Bmp, [int[]]$Box, [int[]]$Ring) {
    $left = $Box[0] - 1; $top = $Box[1] - 1; $right = $Box[0] + $Box[2]; $bottom = $Box[1] + $Box[3]
    $first = $Bmp.GetPixel($left, $top)
    $edge = @(foreach ($x in $left..$right) { , @($x, $top); , @($x, $bottom) }) + @(foreach ($y in $top..$bottom) { , @($left, $y); , @($right, $y) })
    $busy = Find-BusyPixel $Bmp $edge $first
    $useRing = $busy -and $Ring
    if ($useRing) {
        $bottom = $Ring[3]
        $edge = @(foreach ($x in $left..$right) { , @($x, $top) }) + @(foreach ($y in $top..($bottom - 1)) { , @($left, $y); , @($right, $y) })
        $busy = Find-BusyPixel $Bmp $edge $first
    }
    if ($busy) { throw "The status box is not on a plain background (pixel $($busy[0]),$($busy[1])): it cuts the clock or touches the app. Not painted; correct StatusBox in store-frames.ps1." }
    for ($y = $Box[1]; $y -lt $bottom; $y++) { $fill = $Bmp.GetPixel($left, $y); for ($x = $Box[0]; $x -lt $right; $x++) { $Bmp.SetPixel($x, $y, $fill) } }
    if ($useRing) { Set-StatusRingFill $Bmp $Ring }
}

# The largest difference of two colours in any one channel.
function Get-ColourGap([System.Drawing.Color]$A, [System.Drawing.Color]$B) {
    return [math]::Max([math]::Max([math]::Abs($A.R - $B.R), [math]::Abs($A.G - $B.G)), [math]::Abs($A.B - $B.B))
}

# The colour a share $T (0 to 1) of the way from $A to $B.
function Get-BlendColour([System.Drawing.Color]$A, [System.Drawing.Color]$B, [double]$T) {
    return [System.Drawing.Color]::FromArgb([int]($A.R + ($B.R - $A.R) * $T), [int]($A.G + ($B.G - $A.G) * $T), [int]($A.B + ($B.B - $A.B) * $T))
}

# The first of $Points (x, y) more than 8 levels from $First, or nothing.
function Find-BusyPixel([System.Drawing.Bitmap]$Bmp, [object[]]$Points, [System.Drawing.Color]$First) {
    foreach ($p in $Points) { if ((Get-ColourGap $Bmp.GetPixel($p[0], $p[1]) $First) -gt 8) { return $p } }
}

# Half the width of the ring's circle (cx, cy, r, appRow) at row $Y.
function Get-RingHalfWidth([int[]]$Ring, [int]$Y) {
    return [int][math]::Floor([math]::Sqrt($Ring[2] * $Ring[2] - ($Y - $Ring[1]) * ($Y - $Ring[1])))
}

# Takes the backdrop disc out of the app: from the ring's app row to its foot, the pixels inside the circle become a straight blend of the two pixels just outside it in that row.
# Guard, measured on shots 5 and 6 of run 52020603785: those two pixels differ by at most 7 levels, so more than 10 is refused. Test-StatusRingFoot then checks the row under the circle.
function Set-StatusRingFill([System.Drawing.Bitmap]$Bmp, [int[]]$Ring) {
    $cx = $Ring[0]
    foreach ($y in $Ring[3]..($Ring[1] + $Ring[2])) {
        $half = Get-RingHalfWidth $Ring $y
        $from = $cx - $half - 1; $to = $cx + $half + 1
        $a = $Bmp.GetPixel($from, $y); $b = $Bmp.GetPixel($to, $y)
        if ((Get-ColourGap $a $b) -gt 10) { throw "The status box is not on a plain background (status ring, row $y): the two sides of the circle differ. Not painted; correct StatusRing in store-frames.ps1." }
        for ($x = $from + 1; $x -lt $to; $x++) { $Bmp.SetPixel($x, $y, (Get-BlendColour $a $b (($x - $from) / ($to - $from)))) }
    }
    Test-StatusRingFoot $Bmp $Ring
}

# Throws when the row under the circle's foot does not carry on from the fill: over the circle's width at the app row it must be near a straight blend of its own two ends, and at the centre near the last filled pixel.
# Measured on the same shots: at most 16 levels from its own blend (the cover's painted sky) and 4 from the last filled pixel, so more than 20 is refused; a clock is over 150 away.
function Test-StatusRingFoot([System.Drawing.Bitmap]$Bmp, [int[]]$Ring) {
    $cx = $Ring[0]; $y = $Ring[1] + $Ring[2] + 1
    $half = Get-RingHalfWidth $Ring $Ring[3]
    $from = $cx - $half - 1; $to = $cx + $half + 1
    $a = $Bmp.GetPixel($from, $y); $b = $Bmp.GetPixel($to, $y)
    $worst = Get-ColourGap $Bmp.GetPixel($cx, $y) $Bmp.GetPixel($cx, ($y - 1))
    for ($x = $from + 1; $x -lt $to; $x++) { $worst = [math]::Max($worst, (Get-ColourGap $Bmp.GetPixel($x, $y) (Get-BlendColour $a $b (($x - $from) / ($to - $from))))) }
    if ($worst -gt 20) { throw "The status box is not on a plain background (status ring, row $y under the circle, $worst levels off): something dark crosses the circle. Not painted; correct StatusRing in store-frames.ps1." }
}

# Writes the framed copy of $RawPath to $OutPath at the form's exact size; $Text empty = no band (the screen fills the whole picture below the status bar). The raw file is only read. 24-bit, so no alpha.
function New-FramedShot([string]$RawPath, [string]$OutPath, [string]$Form, [string]$Text, [string]$Lang, [hashtable]$Bars) {
    $spec = Get-FrameSpec $Form
    $w = [int]$spec.Width; $h = [int]$spec.Height
    $band = if ($Text) { Get-BandHeight $h $spec.Band } else { 0 }
    $src = [System.Drawing.Image]::FromFile($RawPath)
    try {
        $crop = Get-ShotCrop $src.Width $src.Height $w $h $band $Bars.StatusPx $Bars.NavPx $spec.MaxBottom
        if ($spec.StatusBox) { Hide-StatusBox $src $spec.StatusBox $spec.StatusRing }
        $bmp = New-Object System.Drawing.Bitmap($w, $h,[System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = $null; $fmt = $null; $font = $null; $brush = $null
        try {
            $bmp.SetResolution(72, 72)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.Clear($BandColor)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
            $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
            $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
            Add-ScreenArea $g $src $w $band $h $crop
            if ($Text) {
                $fmt = New-CaptionFormat $Lang
                Assert-CaptionGlyphs $Lang $Text
                $margin = [int]($w * 0.06)
                $fit = Get-CaptionFit $g (Get-CaptionFamily $Lang) $Text ($w - 2 * $margin) $band $spec.Start $fmt $Lang
                $font = $fit.Font
                $brush = New-Object System.Drawing.SolidBrush($TextColor)
                Add-CaptionText $g $fit $brush $margin ($w - 2 * $margin) $band $fmt $Lang
            }
            $g.Dispose(); $g = $null
            $null = New-Item -ItemType Directory -Force (Split-Path $OutPath -Parent)
            $bmp.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
        } finally {
            foreach ($o in @($brush, $font, $fmt, $g, $bmp)) { if ($o) { $o.Dispose() } }
        }
    } finally { $src.Dispose() }
}

# A small contact sheet: the framed shots side by side, each scaled to $CellHeight tall.
function New-CaptionSheet([string[]]$Paths, [string]$OutPath, [int]$CellHeight = 640) {
    $images = @($Paths | ForEach-Object { [System.Drawing.Image]::FromFile($_) })
    try {
        $widths = @($images | ForEach-Object { [int]($_.Width * $CellHeight / $_.Height) })
        $total = [int](($widths | Measure-Object -Sum).Sum + 10 * ($images.Count + 1))
        $bmp = New-Object System.Drawing.Bitmap($total, ($CellHeight + 20))
        $g = $null
        try {
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.Clear([System.Drawing.Color]::White)
            $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $x = 10
            for ($i = 0; $i -lt $images.Count; $i++) { $g.DrawImage($images[$i], $x, 10, $widths[$i], $CellHeight); $x += $widths[$i] + 10 }
            $null = New-Item -ItemType Directory -Force (Split-Path $OutPath -Parent)
            $bmp.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
        } finally { if ($g) { $g.Dispose() }; $bmp.Dispose() }
    } finally { $images | ForEach-Object { $_.Dispose() } }
}

if ($MyInvocation.InvocationName -eq '.') { return }   # dot-sourced by a self-test: functions only

if (-not $App -or -not $Form) { Write-Host 'STORE CAPTIONS: -App and -Form are required.'; exit 1 }
$spec = Get-FrameSpec $Form
$captioned = $spec.Band -gt 0
if (-not (Test-Path -LiteralPath $ShotsRoot -PathType Container)) { Write-Host "STORE CAPTIONS: the shots folder $ShotsRoot does not exist (check out the private marketing repo at D:\DinoMarketing, set DINO_MARKETING_REPO, or pass -ShotsRoot)."; exit 1 }
$rawDir = Join-Path $ShotsRoot "$App\$Form"
$outDir = if ($captioned) { Join-Path $ShotsRoot "$App\$Form-captioned\$Lang" } else { Join-Path $ShotsRoot "$App\$Form-framed" }
$captions = if ($captioned) { Get-Content $CaptionsFile -Raw -Encoding UTF8 | ConvertFrom-Json } else { $null }
$raws = @(Get-ChildItem $rawDir -Filter 'store-*.png' -File | Sort-Object { Get-ShotOrderKey $_.Name })
if ($raws.Count -eq 0) { Write-Host "STORE CAPTIONS: no raw shots in $rawDir."; exit 1 }
# frame-info.json: the one beside the raw shots when it is there (a custom -ShotsRoot, where store-screenshots.ps1 wrote it), else the tracked copy in this repo (beside captions.json).
$frameInfoDir = if (Test-Path -LiteralPath (Join-Path $rawDir 'frame-info.json')) { $rawDir } else { Join-Path $repoRoot "docs\store-listings\screenshots\$App\$Form" }
$bars = Get-FrameBars $frameInfoDir $Form

# Validate every shot first (a missing or rejected line stops the run before anything is written), then render into a temp folder and swap it in only when all succeeded.
$jobs = @()
foreach ($raw in $raws) { if (-not (Get-ShotKey $raw.Name $App $Form)) { throw "Raw shot $($raw.Name) does not match store-$App-$Form-<n>-<screen>.png; rename or remove it." } }
foreach ($pick in @(Select-ShotsForLanguage @($raws | ForEach-Object { $_.Name }) $App $Form $Lang)) {
    $raw = $raws | Where-Object { $_.Name -eq $pick.File } | Select-Object -First 1
    $key = Get-ShotKey $raw.Name $App $Form
    $text = if ($captioned) { Get-CaptionLine $captions $App (Get-CaptionKey $key) $Lang } else { '' }
    if ($text) { Assert-CaptionGlyphs $Lang $text }
    $jobs += [pscustomobject]@{ Raw = $raw; Text = $text; OutName = $pick.OutName }
}
$tempDir = Join-Path (Split-Path $outDir -Parent) (".captions-tmp-" + [guid]::NewGuid().ToString('N'))
$backupDir = $null
try {
    foreach ($job in $jobs) { New-FramedShot $job.Raw.FullName (Join-Path $tempDir $job.OutName) $Form $job.Text $Lang $bars }
    # Swap: old set to a backup, new set in, backup removed. A failed move puts the old set back.
    if (Test-Path $outDir) { $backupDir = Join-Path (Split-Path $outDir -Parent) (".captions-old-" + [guid]::NewGuid().ToString('N')); Move-Item $outDir $backupDir }
    try { Move-Item $tempDir $outDir }
    catch { if ($backupDir -and -not (Test-Path $outDir)) { Move-Item $backupDir $outDir; $backupDir = $null }; throw }
    if ($backupDir) { Remove-Item $backupDir -Recurse -Force; $backupDir = $null }
} finally { if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force } }
$written = @($jobs | ForEach-Object { Join-Path $outDir $_.OutName })
foreach ($job in $jobs) { Write-Host "STORE CAPTIONS: $($job.Raw.Name) -> $outDir\$($job.OutName) ($($job.Text))" }
if ($ContactSheet) { New-CaptionSheet $written $ContactSheet; Write-Host "STORE CAPTIONS: contact sheet $ContactSheet" }
# Every file is checked against its store's size before anything uploads it (store-size-check.ps1 is the upload step's first command too).
& (Join-Path $PSScriptRoot 'store-size-check.ps1') -Target $spec.Target -Path $outDir
exit $LASTEXITCODE
