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
    'ipad-13'    = @{ Width = 2752; Height = 2064; Band = 0.05; Start = 0.5; StatusPx = 48; NavPx = 0; MaxBottom = 0.03; Target = 'appstore-ipad-13' }
    # Slice 444 iPhone Duo (one set per display, outer portrait, inner landscape; the raw shot is exactly the output size, so the band height is the crop; frame-info.json in the raw folder overrides the bars). Raw files: the dinoreader-ios-sim.yml draft release names.
    # Outer, measured on the six shots of run 50968868672: no status band; the app uses rows 24 (layout toggle, shots 1, 2, 4) to 1919 (tab labels, shots 5, 6), 1896 rows. So the band is 6.8% (138 px, not 7%) and StatusPx 24 cuts only the empty rows above: no used row is lost.
    # The clock (x 1193-1315, y 260-452) stands in a side column no crop reaches: StatusBox = x, y, width, height in raw pixels, painted over by Hide-StatusBox in store-captions.ps1. A form without the field is drawn as it is.
    # StatusRing = cx, cy, r, appRow (Slice 750a A6, measured on shots 5 and 6 of run 52020603785): since Slice 750 A1 the third cover starts at row 459 (appRow) and the ring's pale backdrop disc (centre x 1254, y about 392, radius about 80, foot row 472,
    # 93 px wide at row 459) runs into it. Hide-StatusBox uses it only when the plain box check fails; r = 82 leaves about 2 px spare round the disc.
    # A recording (not a still) also shows the camera as a black disc above the clock (x 1199-1310, y 88-199, all 4 frames of run 51615252127): CameraBox covers it, clear of the view buttons (they end at x 1110). Only store-media.mjs `cut` reads it.
    'iphone-duo-outer' = @{ Width = 1398; Height = 2034; Band = 0.068; Start = 0.5; StatusPx = 24; NavPx = 0; MaxBottom = 0.07; StatusBox = @(1165, 240, 180, 232); StatusRing = @(1254, 393, 82, 459); CameraBox = @(1165, 60, 180, 160); Target = 'appstore-duo-outer' }
    # Inner, landscape (the two-page book layout), measured on the six shots of run 51730228893: no status band; the app uses rows 24 (view toggle, shots 1, 2, 4) to 1904 (book covers, shot 5), 1881 rows. So the band is 6% (120 px): StatusPx 18 cuts empty rows
    # and the few black pixels in the top right corner (rows 0-2), and the rest (102 px, rows 1905 on) comes off the empty foot, so no cream line is left under the covers. The clock and ring (x 2646-2772, y 99-299) stand right of the app in a faint glow (x 2627-2791, y 61-314): StatusBox starts outside the glow, so the paint is the exact background.
    'iphone-duo-inner' = @{ Width = 2853; Height = 2007; Band = 0.06; Start = 0.5; StatusPx = 18; NavPx = 0; MaxBottom = 0.055; StatusBox = @(2620, 50, 180, 276); Target = 'appstore-duo-inner' }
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
