# Slice 433 (review pass 2, finding 4): the store frame sizes, shared by store-captions.ps1 (cuts the frame) and store-screenshots.ps1 (sizes the emulator from the same numbers).
# No param block and no side effect but its own names, so dot-sourcing it cannot reset a caller's variable.

# The frames: output size, caption band (fraction of the output height; 0 = no caption), the caption's start font size (fraction of the band height), the default status bar and navigation bar heights of a raw shot (px), and how much of the raw shot's height
# may be cropped at the bottom beyond the navigation bar (the home indicator zone on an iPhone; an Android shot is made to fit exactly, so 1%).
$script:FrameSpecs = @{
    'phone'      = @{ Width = 1080; Height = 1920; Band = 0.15; Start = 0.28; StatusPx = 63; NavPx = 0; MaxBottom = 0.01; Target = 'play-phone' }
    'tablet'     = @{ Width = 1440; Height = 2560; Band = 0.0;  Start = 0.28; StatusPx = 63; NavPx = 0; MaxBottom = 0.01; Target = 'play-tablet' }
    'iphone-6.9' = @{ Width = 1320; Height = 2868; Band = 0.10; Start = 0.28; StatusPx = 186; NavPx = 0; MaxBottom = 0.06; Target = 'appstore-iphone-6.9' }
    # iPad: the raw shot is 2752 x 2064, so the band height is the crop; 5% (103 px) cuts 48 px of status bar and 55 px at the bottom, a little over the 40 px home-indicator zone, and MaxBottom (3%, 62 px) stops anything bigger.
    'ipad-13'    = @{ Width = 2752; Height = 2064; Band = 0.05; Start = 0.5; StatusPx = 48; NavPx = 0; MaxBottom = 0.03; Target = 'appstore-ipad-13' }
    # Slice 444 iPhone Duo (portrait, one set per display; the raw shot is exactly the output size, so the band height is the crop; frame-info.json in the raw folder overrides the bars). Raw files: the dinoreader-ios-sim.yml draft release names.
    # Outer, measured on two real shots (run 51595593002): no status band; the app fills y 24 to 1853, so nothing is cut at the top and the 7% band (142 px) takes only empty rows at the bottom (39 px stay under the play button).
    # The clock (x 1193-1315, y 260-452) stands in a side column no crop reaches: StatusBox = x, y, width, height in raw pixels, painted over by Hide-StatusBox in store-captions.ps1. A form without the field is drawn as it is.
    'iphone-duo-outer' = @{ Width = 1398; Height = 2034; Band = 0.07; Start = 0.5; StatusPx = 0; NavPx = 0; MaxBottom = 0.07; StatusBox = @(1165, 240, 180, 232); Target = 'appstore-duo-outer' }
    # Inner: an ESTIMATE (the iPhone 6.9's numbers scaled) until the inner shots are read.
    'iphone-duo-inner' = @{ Width = 2007; Height = 2853; Band = 0.10; Start = 0.28; StatusPx = 185; NavPx = 0; MaxBottom = 0.06; Target = 'appstore-duo-inner' }
}

# Pure: the frame spec of a form (throws on an unknown form).
function Get-FrameSpec([string]$Form) {
    if (-not $script:FrameSpecs.ContainsKey($Form)) { throw "No frame for form '$Form'." }
    return $script:FrameSpecs[$Form]
}

# Pure: the band height in pixels for an image height and a band fraction.
function Get-BandHeight([int]$ImageHeight, [double]$Fraction) { return [int][math]::Round($ImageHeight * $Fraction) }
