# Slice 433 (review pass 2, finding 4): the store frame sizes, shared by store-captions.ps1 (cuts the frame) and store-screenshots.ps1 (sizes the emulator from the same numbers).
# No param block and no side effect but its own names, so dot-sourcing it cannot reset a caller's variable.

# The frames: output size, caption band (fraction of the output height; 0 = no caption), the caption's start font size (fraction of the band height), the default status bar and navigation bar heights of a raw shot (px), and how much of the raw shot's height
# may be cropped at the bottom beyond the navigation bar (the home indicator zone on an iPhone; an Android shot is made to fit exactly, so 1%).
$script:FrameSpecs = @{
    # Slice 714: the Play phone keeps TopAir px of the status bar's cream above the app (Get-TopCut) and its band is as much shorter (252 px, was 288), so the app's picture and the capture size stay. Start is 0.32 so the caption's start size stays too (252 x 0.32 = 288 x 0.28).
    'phone'      = @{ Width = 1080; Height = 1920; Band = 0.13125; TopAir = 36; Start = 0.32; StatusPx = 63; NavPx = 0; MaxBottom = 0.01; Target = 'play-phone' }
    'tablet'     = @{ Width = 1440; Height = 2560; Band = 0.0;  Start = 0.28; StatusPx = 63; NavPx = 0; MaxBottom = 0.01; Target = 'play-tablet' }
    'iphone-6.9' = @{ Width = 1320; Height = 2868; Band = 0.10; Start = 0.28; StatusPx = 186; NavPx = 0; MaxBottom = 0.06; Target = 'appstore-iphone-6.9' }
    # iPad: the raw shot is 2752 x 2064, so the band height is the crop; 5% (103 px) cuts 48 px of status bar and 55 px at the bottom, a little over the 40 px home-indicator zone, and MaxBottom (3%, 62 px) stops anything bigger.
    # Slice 444 iPhone Duo (portrait, one set per display; the raw shot is exactly the output size). Band 10% like the iPhone. StatusPx is the iPhone 6.9's 6.5% of the height (186 / 2868) scaled to the Duo heights: an estimate until a real Duo shot is read
    # (the extra cut at the bottom is then 3.5% of the height, inside MaxBottom 6%); frame-info.json in the raw folder overrides it. Raw files: <app>/iphone-duo-<display>/store-<app>-iphone-duo-<display>-<n>-<screen>.png (the dinoreader-ios-sim.yml draft release names).
    'iphone-duo-outer' = @{ Width = 1398; Height = 2034; Band = 0.10; Start = 0.28; StatusPx = 132; NavPx = 0; MaxBottom = 0.06; Target = 'appstore-duo-outer' }
    'iphone-duo-inner' = @{ Width = 2007; Height = 2853; Band = 0.10; Start = 0.28; StatusPx = 185; NavPx = 0; MaxBottom = 0.06; Target = 'appstore-duo-inner' }
    'ipad-13'    = @{ Width = 2752; Height = 2064; Band = 0.05; Start = 0.5; StatusPx = 48; NavPx = 0; MaxBottom = 0.03; Target = 'appstore-ipad-13' }
}

# Pure: the frame spec of a form (throws on an unknown form).
function Get-FrameSpec([string]$Form) {
    if (-not $script:FrameSpecs.ContainsKey($Form)) { throw "No frame for form '$Form'." }
    return $script:FrameSpecs[$Form]
}

$script:StatusIconsEndPx = 68   # where the status icons end in a raw Play phone shot: never kept as air

# Pure: how much of a raw shot's status bar is cut off the top: all of it, less the form's TopAir, but always past the status icons (a bar shorter than that is cut whole).
function Get-TopCut([hashtable]$Spec, [int]$StatusPx) {
    if (-not $Spec.TopAir) { return $StatusPx }
    return [math]::Max($StatusPx - [int]$Spec.TopAir, [math]::Min($StatusPx, $script:StatusIconsEndPx))
}

# Pure: the band height in pixels for an image height and a band fraction.
function Get-BandHeight([int]$ImageHeight, [double]$Fraction) { return [int][math]::Round($ImageHeight * $Fraction) }
