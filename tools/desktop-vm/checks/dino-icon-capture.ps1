# after: dino-launch
# Slice 498: the new app icon as Windows shows it, as PNGs in the results folder (copy them out with -CopyOut): the splash frames, the taskbar and the Start menu's search result for the app.
# A person looks at them; the check itself only proves each was taken at the right moment. The splash frames (dino-icon-splash-01.png and on) start at the first frame after launch that differs
# from the desktop before it and run for a few seconds (Windows may show the app's first window there when it shows no splash). Every failure names the step that failed.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$StartSearchText = 'Dino'   # the package's display name is "Dino: Kids Books & Stories", so "Dino Reader" finds nothing
$ProcessName = 'DinoReader.App'
$VirtualKeyEscape = 0x1B
$VirtualKeyWindows = 0x5B
$SampleStepPixels = 32
$ChangedShare = 0.05
$SplashSeconds = 30
$SplashKeepSeconds = 4
$SplashFrameGapMs = 400
$StartReadySeconds = 2
$StartHostNames = @('StartMenuExperienceHost', 'SearchHost', 'SearchApp')

function New-ScreenBitmap {
    Add-Type -AssemblyName System.Drawing
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try { $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size) } finally { $g.Dispose() }
    return $bmp
}

function Get-ChangedShare {
    # The share of sampled pixels that differ between two screen bitmaps of the same size.
    param($Before, $After)
    $total = 0
    $changed = 0
    for ($x = 0; $x -lt $Before.Width; $x += $SampleStepPixels) {
        for ($y = 0; $y -lt $Before.Height; $y += $SampleStepPixels) {
            $total++
            if ($Before.GetPixel($x, $y).ToArgb() -ne $After.GetPixel($x, $y).ToArgb()) { $changed++ }
        }
    }
    return $changed / $total
}

function Stop-Dino {
    Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Wait-Until { -not (Get-Process -Name $ProcessName -ErrorAction SilentlyContinue) } 30 'FAIL step splash: Dino Reader did not exit' | Out-Null
}

function Save-SplashFrames {
    # The first changed frame can be a half-faded or still empty window, and the splash may be gone by a later one, so keep every frame of the next few seconds, numbered.
    param($FirstFrame, [string] $Path)
    $base = $Path -replace '\.png$', ''
    $number = 1
    $FirstFrame.Save("$base-{0:d2}.png" -f $number, [System.Drawing.Imaging.ImageFormat]::Png)
    $deadline = (Get-Date).AddSeconds($SplashKeepSeconds)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds $SplashFrameGapMs
        $number++
        $frame = New-ScreenBitmap
        try { $frame.Save("$base-{0:d2}.png" -f $number, [System.Drawing.Imaging.ImageFormat]::Png) } finally { $frame.Dispose() }
    }
}

function Save-SplashShot {
    param($Package, [string] $Path)
    Stop-Dino
    Start-Sleep -Seconds 2   # the desktop repaints after the window closes
    $before = New-ScreenBitmap
    try {
        Start-PackagedApp $Package
        $deadline = (Get-Date).AddSeconds($SplashSeconds)
        while ((Get-Date) -lt $deadline) {
            $frame = New-ScreenBitmap
            try {
                if ((Get-ChangedShare $before $frame) -ge $ChangedShare) { Save-SplashFrames $frame $Path; return }
            } finally { $frame.Dispose() }
        }
        throw "FAIL step splash: nothing appeared on screen $SplashSeconds s after the launch"
    } finally { $before.Dispose() }
}

function Save-TaskbarShot {
    param([string] $Path)
    Wait-Until { Get-AppWindows $ProcessName | Select-Object -First 1 } 30 'FAIL step taskbar: Dino Reader opened no window' | Out-Null
    Start-Sleep -Seconds 2   # the taskbar button gets its icon just after the window shows
    $r = (Get-TaskbarElement).Current.BoundingRectangle
    if ($r.IsEmpty) { throw 'FAIL step taskbar: the taskbar has no bounds' }
    $bmp = New-Object System.Drawing.Bitmap ([int]$r.Width), ([int]$r.Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $bmp.Size)
        $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $bmp.Dispose() }
}

function Test-StartInFront {
    return [bool]($StartHostNames | Where-Object { Test-AppInFront $_ } | Select-Object -First 1)
}

function Save-StartShot {
    param([string] $Path)
    [NativeKeys]::Chord($VirtualKeyWindows)
    try {
        Wait-Until { Test-StartInFront } 15 'FAIL step start: the Windows key did not bring up the Start menu' | Out-Null
        Start-Sleep -Seconds $StartReadySeconds   # fixed-wait: Start is in front a moment before it takes keys, and keys sent then are lost
        [System.Windows.Forms.SendKeys]::SendWait($StartSearchText)
        Start-Sleep -Seconds 5   # fixed-wait: the search results and their icon take a few seconds, and the host is not readable through UIA
        if (-not (Test-StartInFront)) { throw 'FAIL step start: the Start search closed before the picture was taken' }
        Save-Screen $Path
    } finally {
        if (Test-StartInFront) { [NativeKeys]::Chord($VirtualKeyEscape) }
    }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    $dir = Split-Path $ResultFile
    $splash = Join-Path $dir 'dino-icon-splash.png'
    $taskbar = Join-Path $dir 'dino-icon-taskbar.png'
    $start = Join-Path $dir 'dino-icon-start.png'
    Save-SplashShot $pkg $splash
    Save-TaskbarShot $taskbar
    Save-StartShot $start
    "icon pictures taken, look at each: splash frames $($splash -replace '\.png$', '-*.png'); taskbar $taskbar; start $start"
}
