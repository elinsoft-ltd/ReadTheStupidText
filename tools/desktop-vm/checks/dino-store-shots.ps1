# after: dino-onboarding-skip
# Slice 434: the Microsoft Store desktop shots of Dino Reader, and the landscape footage for the store trailer. Opt-in (not in the default Dino list). The VM is offline by design, so nothing here uses the network: all eight added books are imported from packages the host staged
# (fetch-shelf-packages.mjs <folder> --include-free), and the Store tab (shot 06) is the test store the DINO_TEST_BOOKS package compiles in (its four books carry their age ranges):
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store-shots -WithShelfPackages <folder from fetch-shelf-packages.mjs --include-free> -WithShelfAudio <folder of sound packs> -CopyOut <host folder>
# Slice 480 item 2e: the reading clips and shots must show a book that is really being read, so The Three Little Pigs' sound packs (en, es, ja) come from the host too (-WithShelfAudio) and the check fails when the "no sound" chip
# shows, when the book is not being read, or when a clip that must move stands still ($ClipMotion).
# 1. Sets the guest display to exactly 1920 x 1080 (Set-ScreenResolution; logs the ChangeDisplaySettings return code, and on a refusal the modes the adapter offers) at 100% scale. The VM's video adapter tops out at 1920 x 1200, so no larger mode exists.
# 2. Asks the app for the 12-book shelf (the full-shelf hook, through the request file the Release test package watches) and waits for its "HOOK full-shelf ok" line.
# 3. Puts the Dino window in the FullScreen presenter (the fullscreen hook, through fullscreen.request) so its CLIENT area is the whole 1920 x 1080 display, and captures that area only (never the desktop), printing every size; any other size throws.
# 4. Leaves store-<nn>-<name>.png (the shots) and footage-<clip>-<nnnn>.png (10 frames per second, the same 1920 x 1080 area) in the results folder; the runner's -CopyOut copies the shots and
#    encodes each clip's frames to <clip>.mp4 on the host one clip at a time (ffmpeg), deleting the frames.
# Shots: 01 book page, 02 reading with the highlighted line, 03 the recording screen, 04 the same page in English, Spanish and Japanese (store-04-lang-en|es|ja.png; the story-language hook through its
# request file), 05 the 12-book shelf, 06 the Store tab of the grown-ups' corner, where each book shows its "Ages x-y" (through the real gate), 07 and 08 Pip's and the Wolf's own lines lit while they are read
# (Slice 480 D1; lit-store-07... and lit-store-08... beside them are the lit words alone, as they were read back). Clips: shelf, page, voices, record, languages.
# $Only = 'character-shots' (Invoke-DesktopTest.ps1 -CharacterShotsOnly) takes shots 07 and 08 and nothing else.
# $Only = 'feature-all' (Invoke-DesktopTest.ps1 -FeatureClips all; Slice 480 D4) records the parts of the feature video and nothing else: the clip pick (Freddy and the Slipper chosen on the shelf), store-09-freddy.png and
# store-10-tummy.png, the clips recording and playlist. 'feature-pick', 'feature-voices', 'feature-recording' and 'feature-playlist' take that part alone. Freddy's package is one more folder beside the eight of
# -WithShelfPackages: the full-shelf hook leaves it out, the test store lists it as a free book, and the check gets it there as a grown-up would, so the shelf of the phone flows and the store pictures stays as it is.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName,
    [Parameter(Position = 1)] [ValidateSet('', 'character-shots', 'feature-all', 'feature-pick', 'feature-voices', 'feature-recording', 'feature-playlist')] [string] $Only = '')
. "$PSScriptRoot\_lib.ps1"

$TargetWidth = 1920
$TargetHeight = 1080
$TraceFileName = 'window-trace.log'
$RequestFileName = 'full-shelf.request'
$FullScreenRequestFileName = 'fullscreen.request'   # FullShelfRequest.FullScreenFileName on the app side
$LanguageRequestFileName = 'story-language.request'   # FullShelfRequest.LanguageFileName on the app side
$OpenBookRequestFileName = 'open-book.request'   # FullShelfRequest.OpenBookFileName on the app side
$ThreeLittlePigsId = '966400017c494fb5b045786f53852c9e'   # "id" in content/dino/three-little-pigs/book.json
$FootageFps = 10
$MaxRepeatedFrameFraction = 0.02   # Slice 480: a clip with more than 2% of its frames repeated for speed is choppy (a loaded host), so the check fails; the clips here are 30 or 40 frames, so in practice zero repeats are allowed (one is 2.5% or 3.3%)
$script:ChoppyClips = @()   # the failure messages of the choppy clips; the check fails with all of them after the last clip
$script:PictureFaults = @()   # what a clip or shot shows wrongly (no sound, a paused book, a still clip); collected like $script:ChoppyClips, so every picture is there to look at
$SamplePixels = 8   # the grid of Get-FrameSamples
$ChangedGrey = 24   # a sample differs when its grey (0-255) moved by more than this
# What must change in a clip between its first frame and a later one: the area looked at (x, y, width, height) and the smallest part of its samples that must differ. Measured on run 5 and 6's clips: unchanged frames 0.0;
# an arrow step on the shelf 0.0014 to 0.012 of the whole frame; a page turn 0.30 of the picture (a new highlight changes none of it); a new highlight 0.032 to 0.072 of the whole frame. 'record' is a still screen by design.
$ClipMotion = @{
    shelf     = @{ Area = 0, 0, 1920, 1080; Min = 0.0005; Missing = 'nothing moves' }
    page      = @{ Area = 24, 96, 592, 712; Min = 0.2; Missing = 'the page does not turn (its picture stays the same)' }
    voices    = @{ Area = 640, 96, 1256, 712; Min = 0.01; Missing = 'the lit words do not move on' }
    languages = @{ Area = 640, 96, 1256, 712; Min = 0.01; Missing = 'the words do not change language' }
    pick      = @{ Area = 0, 0, 1920, 1080; Min = 0.1; Missing = 'the chosen book does not open' }
    recording = @{ Area = 0, 0, 1920, 1080; Min = 0.1; Missing = 'the recording screen does not open' }
    playlist  = @{ Area = 0, 0, 1920, 1080; Min = 0.1; From = 0.6; Missing = 'the second story does not open' }   # From: the part of the clip its first compared frame is at, here while the first story shows
}
$PauseName = 'Pause'   # the play button's name while the book is being read (Reading_Pause)
$PlayName = 'Play'   # and while it is not (Reading_Play); while a sentence loads it has a third name
$SoundNoteIds = 'ReadingAudioStatus', 'ReadingSoundNote'   # SoundStatusPill and PackRepairCard: any words about missing sound on the reading page
$LastSentenceOfPage1 = 2   # The Three Little Pigs in English, counted from 0: page 1 holds sentences 0 to 2, and 2 takes 5.8 s to read
$FirstSentenceOfPage2 = 3   # 2.4 s; sentence 4, on the same page, takes 3.3 s (the voices clip presses Right to get there)
# Slice 480 D1: the lines two characters say themselves, in English (sentences counted from 0; the lit words are the whole sentence, "said Pip." included). Pop says Pip's words too, on the next page.
$CharacterLines = @(
    @{ Name = 'store-07-voice-pip.png'; Sentence = 5; Words = '"Yay! Now I can play all day!" said Pip.' }
    @{ Name = 'store-08-voice-wolf.png'; Sentence = 17; Words = '"Little pig, little pig, let me come in!" said Wolf.' }
)
$CharacterShotTries = 3
# Slice 480 D4: the feature video's book and its two lines, both on its last page. Back takes the mark from any sentence to the first one.
$FreddyId = 'af402c9974294fcb91a2c8a985c17558'   # "id" in content/dino/freddy-and-the-slipper/book.json
$FreddyTitle = 'Freddy and the Slipper'
$FeatureLines = @(
    @{ Name = 'store-09-freddy.png'; Sentence = 81; Back = 100; Words = '"Yes, please!" said Freddy.' }
    @{ Name = 'store-10-tummy.png'; Sentence = 85; Back = 100; Words = '"That''s what tummies are for!"' }
)
$FeatureClipTakes = 2
$MaxCutFrames = 16   # at 10 a second; the recording clip leaves out the shelf between two pages (about 4) and the keyboard box each time the app puts the keyboard on Record (about 2 or 3 each)
$RecordSpeakers = [ordered]@{ Storyteller = $false; Freddy = $true; Mummy = $false; Tummy = $false }   # who is ticked in the recording clip (owner: one character alone)
$PlaylistStoryText = 'story 2 of'   # the reading page's line in playlist mode (Playlists_StoryOf), after one Right
$LitColor = 0xFF, 0xE2, 0x7A   # SentenceFill in the app's App.xaml, the fill behind the sentence being read
$LitTolerance = 12   # per colour channel
$LitStep = 4   # the grid the lit words are looked for on, in pixels
$WordsArea = 640, 96, 1256, 712   # the words' card on the reading page (x, y, width, height)
$script:HeldKeys = @()   # the virtual keys a clip has pressed and not released yet (Send-KeyDown, Send-KeyUp)
$HookOk = 'HOOK full-shelf ok'
$HookFailed = 'HOOK full-shelf failed'
$HookFault = 'HOOK full-shelf fault'
$ShelfWaitSeconds = 300
$ShotTries = 10
$MinShotSpread = 8.0   # brightness standard deviation (0-255) under which a shot counts as blank
# What each story language must show on the reading page (the book's title, from ShippedTitles): English, Spanish, Japanese (the three kana ko-bu-ta, written as code points so this file stays ASCII).
$LanguageTitleFragments = @{ en = 'Three Little Pigs'; es = 'cerditos'; ja = (-join [char[]](0x3053, 0x3076, 0x305F)) }
$ResultsDir = Split-Path $ResultFile

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Get-LocalState {
    param($Package)
    return (Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState")
}

function Assert-StoreScale {
    # Run after the display mode switch: the app window's own DPI is what the capture sees (the logon-time registry value does not follow a mode switch).
    Initialize-NativeWindow
    $dpi = [NativeWindow]::Dpi([IntPtr](Get-DinoWindow).Current.NativeWindowHandle)
    if ($dpi -ne 96) { throw "FAIL the Dino window's scale is $([int]($dpi / 96 * 100))% (DPI $dpi) after the mode switch, the 1920 x 1080 capture needs 100% (the guest has no scale setter; the clean image is 100%)" }
    return 'scale 100%'
}

function Request-FullShelf {
    # Writes the request file, then waits for the hook's outcome line in window-trace.log (it imports eight packages from disk, no download).
    param($Package)
    $state = Get-LocalState $Package
    $trace = Join-Path $state $TraceFileName
    # Trace lines start with HH:mm:ss.fff (guest clock); the app trims the file to its last 200 lines, so a line count would hide new lines. Only outcome lines stamped after the request count.
    $sentAt = (Get-Date).TimeOfDay
    Set-Content -Path (Join-Path $state $RequestFileName) -Value 'full-shelf'
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK full-shelf (ok|failed|fault)' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } $ShelfWaitSeconds 'the full-shelf hook wrote no outcome line (is the package a -p:DinoTestBooks=true build, and were the eight packages staged with -WithShelfPackages?)'
    if ($line -match [regex]::Escape($HookFailed) -or $line -match [regex]::Escape($HookFault)) { throw "FAIL $line" }
    return ($line -replace '^.*(HOOK full-shelf)', '$1')
}

function Set-GuestDisplay {
    # Slice 434 redesign: the guest display is set to exactly 1920 x 1080 (the VM's video adapter tops out at 1920 x 1200, so no larger mode exists to hold a framed window). Logs the ChangeDisplaySettings return code;
    # on a refusal it also lists the modes EnumDisplaySettings offers, then throws. Returns the note for the result line.
    try { $code = Set-ScreenResolution $TargetWidth $TargetHeight } catch { throw "FAIL $($_.Exception.Message) Modes the adapter offers: $(Get-DisplayModes)" }
    Write-Host "DISPLAY ${TargetWidth}x${TargetHeight} set (ChangeDisplaySettings returned $code)"
    return "display ${TargetWidth}x${TargetHeight} (ChangeDisplaySettings returned $code)"
}

function Get-DisplayModes {
    # Every distinct width x height EnumDisplaySettings lists for the primary display.
    Initialize-NativeDisplay
    $seen = @{}
    $dm = New-Object NativeDisplay+DEVMODE
    $dm.dmSize = [int16][System.Runtime.InteropServices.Marshal]::SizeOf([type]'NativeDisplay+DEVMODE')
    for ($i = 0; [NativeDisplay]::EnumDisplaySettings($null, $i, [ref]$dm) -ne 0; $i++) { $seen["$($dm.dmPelsWidth)x$($dm.dmPelsHeight)"] = $true }
    return (@($seen.Keys | Sort-Object) -join ', ')
}

function Set-StoreWindow {
    # Slice 434 redesign: the full-screen hook (fullscreen.request, same pattern as full-shelf) puts the Dino window in the FullScreen presenter, so its client area is the whole 1920 x 1080 display with no frame or
    # title bar; waits for the hook's outcome line and checks the client area. Returns "<w>x<h> at <x>,<y>".
    param($Package)
    Initialize-NativeWindow
    $state = Get-LocalState $Package
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay   # the app trims the trace to its last lines, so only lines stamped after the request count
    Set-Content -Path (Join-Path $state $FullScreenRequestFileName) -Value 'fullscreen'
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK fullscreen (ok|failed)' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'the fullscreen hook wrote no outcome line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -match 'HOOK fullscreen failed') { throw "FAIL $line" }
    if ($line -notmatch "HOOK fullscreen ok ${TargetWidth}x${TargetHeight} zoom 1\.5\s*$") { throw "FAIL the fullscreen hook did not report 'ok ${TargetWidth}x${TargetHeight} zoom 1.5': $line" }   # the 150% look: root laid out at 1280 x 720, drawn 1.5x
    $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
    [NativeKeys]::SetForegroundWindow($handle) | Out-Null
    $c = Wait-Until { $now = [NativeWindow]::Client($handle); if ($now[2] -eq $TargetWidth -and $now[3] -eq $TargetHeight) { return , $now } } 15 "FAIL the window client area is not ${TargetWidth}x${TargetHeight} after the fullscreen hook ($(([NativeWindow]::Client($handle)) -join ','))"
    return "$($c[2])x$($c[3]) at $($c[0]),$($c[1]) ($($line -replace '^.*(HOOK fullscreen)', '$1'))"
}

function Get-ShotSpread {
    # The standard deviation of the brightness of a PNG, sampled on a 24 px grid (3600 points): a flat or blank frame is near 0, a drawn page or shelf is far above $MinShotSpread.
    param([string] $Path)
    Add-Type -AssemblyName System.Drawing
    $bmp = New-Object System.Drawing.Bitmap $Path
    try {
        $sum = 0.0; $sumSq = 0.0; $n = 0
        for ($y = 0; $y -lt $bmp.Height; $y += 24) {
            for ($x = 0; $x -lt $bmp.Width; $x += 24) {
                $p = $bmp.GetPixel($x, $y)
                $l = 0.299 * $p.R + 0.587 * $p.G + 0.114 * $p.B
                $sum += $l; $sumSq += $l * $l; $n++
            }
        }
        $mean = $sum / $n
        return [math]::Sqrt([math]::Max(0, $sumSq / $n - $mean * $mean))
    } finally { $bmp.Dispose() }
}

function Test-InertPoint {
    # True when the UIA element at the screen point, and every ancestor, can neither be pressed nor selected nor edited, so a click there cannot do anything.
    param([int] $X, [int] $Y)
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $active = @([System.Windows.Automation.InvokePattern]::Pattern, [System.Windows.Automation.SelectionItemPattern]::Pattern, [System.Windows.Automation.TogglePattern]::Pattern,
        [System.Windows.Automation.ExpandCollapsePattern]::Pattern, [System.Windows.Automation.ValuePattern]::Pattern)
    $node = [System.Windows.Automation.AutomationElement]::FromPoint((New-Object System.Windows.Point($X, $Y)))
    $window = (Get-DinoWindow).Current.NativeWindowHandle
    while ($node -and $node.Current.NativeWindowHandle -ne $window) {
        if (@($node.GetSupportedPatterns() | Where-Object { $active -contains $_ }).Count) { return $false }
        $node = $walker.GetParent($node)
    }
    return [bool]$node
}

function Clear-FocusVisual {
    # Shots 03 and 06 showed a keyboard focus ring (the Store tab, the Record button): the keys that got there left focus on a control. WinUI draws that ring only for keyboard focus (FocusState.Keyboard),
    # so a real mouse click on a spot where nothing can be pressed (the app stays as it is, nothing is hidden in it) makes the last input a pointer's and the ring goes. Returns a note naming what happened.
    $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
    $c = [NativeWindow]::Client($handle)
    foreach ($fy in 0.96, 0.9, 0.5, 0.1) {
        foreach ($fx in 0.99, 0.01, 0.5, 0.9) {
            $x = [int]($c[0] + $c[2] * $fx); $y = [int]($c[1] + $c[3] * $fy)
            if (-not (Test-InertPoint $x $y)) { continue }
            Move-MouseTo $x $y
            Start-Sleep -Milliseconds 300   # fixed-wait: the pointer move lands before the press
            [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
            Start-Sleep -Milliseconds 500   # fixed-wait: the ring is redrawn without
            return "focus cleared by a click at $x,$y"
        }
    }
    return 'focus not cleared: no inert spot found'
}

function Save-Shot {
    # Captures the client area; a near-uniform frame (the page had not drawn yet) is retaken once a second for up to $ShotTries tries, and a frame still blank after that fails the check, so a blank shot can never pass.
    param([string] $Name)
    Write-Host "SHOT $Name $(Clear-FocusVisual)"
    $path = Join-Path $ResultsDir $Name
    for ($try = 1; $try -le $ShotTries; $try++) {
        $size = Save-ClientScreenshot -Window (Get-DinoWindow) -Path $path -Width $TargetWidth -Height $TargetHeight
        $spread = Get-ShotSpread $path
        if ($spread -ge $MinShotSpread) {
            Write-Host "SHOT $Name $size spread $([int]$spread) (try $try)"
            return "$Name $size"
        }
        Write-Host "SHOT $Name is near-uniform (spread $([math]::Round($spread, 1)), try $try of $ShotTries), retaking"
        Start-Sleep -Seconds 1   # fixed-wait: the page draws
    }
    throw "FAIL $Name is a blank or near-uniform frame (brightness spread $([math]::Round($spread, 1)) is under $MinShotSpread after $ShotTries tries): the page had not rendered"
}

function Wait-VisibleText {
    # Waits for a visible UIA element whose Name contains $Fragment (the page's title in the language shown); on a timeout the failure names what was on screen.
    param([string] $Fragment, [string] $What)
    try {
        Wait-Until {
            $all = (Get-DinoWindow).FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
            foreach ($e in $all) { if ($e.Current.Name -and $e.Current.Name.Contains($Fragment) -and -not $e.Current.BoundingRectangle.IsEmpty) { return $e } }
        } 25 "FAIL no visible text with '$Fragment' ($What)" | Out-Null
    } catch { throw "$($_.Exception.Message). On screen: $((Get-VisibleNames (Get-DinoWindow) 30) -join ' / ')" }
}

function Save-Clip {
    # Captures $Seconds of the same area at $FootageFps frames per second as footage-<clip>-<nnnn>.png; $Actions maps a second (as a number) to the scriptblock to run at that moment.
    # Frames the capture was too slow for repeat the previous one, so the clip keeps its real length. Returns "CLIP <clip> <frames> frames (<n> repeated for speed), grab <n> ms, encode <n> ms per frame" (the CLIP line,
    # once; "capture lowered to <n> fps" comes before the times when it happened). Only the returned string and the check's failure message reach the host (the guest's console is lost), so the times go there;
    # never throws for choppiness: a choppy clip's message goes to $script:ChoppyClips and the check fails after every clip is recorded (Assert-ClipSmooth names the limit).
    # Slice 480 (third failed run: shelf 12/30, page 7/30): a 1920 x 1080 grab can take longer than 1/$FootageFps, so the clip's capture rate is lowered to what the grab can do (measured on 3 probe grabs
    # before the clip starts) instead of repeating frames; the rate goes to footage-<clip>.fps.txt next to the frames and the host encodes the clip at that rate, so frame count and length stay the real ones.
    # Item 2b (a frame took 334 ms: window lookup, bitmap, PNG encode and disk write): the window is looked up and every bitmap made before the clip, a frame only copies pixels, and the PNGs are written after the last
    # frame. $After runs right after the last frame, before that encoding (which takes seconds).
    # Item 2e: $Before runs right before the first frame, when the bitmaps are made; a clip named in $ClipMotion is checked for movement after the encoding.
    # Slice 480 D4: $Cut answers $true for a frame to leave out of the clip (one that shows something the app draws for a moment); more than $MaxCutFrames of them is a fault, since the clip then jumps.
    param([string] $Clip, [double] $Seconds, [hashtable] $Actions = @{}, [scriptblock] $After = {}, [scriptblock] $Before = {}, [scriptblock] $Cut = $null)
    $origin = Get-ClipOrigin
    $clipFps = Measure-ClipFps -MaxFps $FootageFps -GrabSeconds (Measure-GrabSeconds 3 $origin)
    Set-Content -Path (Join-Path $ResultsDir "footage-$Clip.fps.txt") -Value $clipFps -Encoding ascii
    $total = [int]($Seconds * $clipFps)
    $frames = @(New-ClipFrames $total)
    try {
        & $Before | Out-Null
        $take = Read-ClipFrames -Frames $frames -Origin $origin -Fps $clipFps -Actions $Actions
        & $After | Out-Null
        Get-ClipOrigin | Out-Null   # throws when the app closed or its window changed size during the clip
        $kept = $take.Shown
        if ($Cut) { $kept = @($take.Shown | Where-Object { -not (& $Cut $_) }) }
        $left = $take.Shown.Count - $kept.Count
        if ($left -gt $MaxCutFrames) { Add-PictureFault "FAIL the $Clip clip leaves out $left frames, more than ${MaxCutFrames}: the keyboard box or the shelf shows too long" }
        $encodeSeconds = Save-ClipFrames -Clip $Clip -Frames $kept
        if ($kept.Count) { Test-ClipMotion -Clip $Clip -Frames $kept }
    }
    finally { Remove-ClipFrames $frames }
    $times = "$(if ($Cut) { "$left frames left out, " })grab $([math]::Round($take.GrabSeconds * 1000)) ms, encode $([math]::Round($encodeSeconds * 1000)) ms per frame"
    if ($clipFps -lt $FootageFps) { $times = "capture lowered to $clipFps fps, $times" }
    try { return "$(Assert-ClipSmooth -Clip $Clip -Total $total -Repeated $take.Repeated -MaxFraction $MaxRepeatedFrameFraction), $times" }
    catch { $script:ChoppyClips += "$($_.Exception.Message); $times"; return "CLIP $Clip $total frames ($($take.Repeated) repeated for speed) CHOPPY, $times" }
}

function Get-ClipOrigin {
    # The app window's client area on the screen (x, y, width, height); throws unless it is exactly the target size, as Save-ClientScreenshot does.
    Initialize-NativeWindow
    $c = [NativeWindow]::Client([IntPtr](Get-DinoWindow).Current.NativeWindowHandle)
    if ($c[2] -ne $TargetWidth -or $c[3] -ne $TargetHeight) { throw "FAIL the window client area is $($c[2])x$($c[3]), not ${TargetWidth}x${TargetHeight}" }
    return $c
}

function New-ClipFrame {
    # One frame's bitmap (32 bits per pixel, the screen's own depth, so CopyFromScreen has nothing to convert; about 8 MB, 40 frames about 330 MB in the 6 GB guest) and the Graphics that draws into it.
    Add-Type -AssemblyName System.Drawing
    $bitmap = New-Object System.Drawing.Bitmap $TargetWidth, $TargetHeight, ([System.Drawing.Imaging.PixelFormat]::Format32bppRgb)
    try { return [pscustomobject]@{ Bitmap = $bitmap; Graphics = [System.Drawing.Graphics]::FromImage($bitmap) } }
    catch { $bitmap.Dispose(); throw }
}

function New-ClipFrames {
    # $Count frames; when one cannot be made, the ones before it are disposed.
    param([int] $Count)
    $made = @()
    try { for ($n = 0; $n -lt $Count; $n++) { $made += New-ClipFrame } }
    catch { Remove-ClipFrames $made; throw }
    return $made
}

function Remove-ClipFrames {
    param([object[]] $Frames)
    foreach ($frame in $Frames) { $frame.Graphics.Dispose(); $frame.Bitmap.Dispose() }
}

function Copy-ScreenToFrame {
    # The grab: pixels only, no window lookup, no allocation, no file.
    param($Frame, [int[]] $Origin)
    $Frame.Graphics.CopyFromScreen($Origin[0], $Origin[1], 0, 0, $Frame.Bitmap.Size)
}

function Save-FramePng {
    param($Frame, [string] $Path)
    $Frame.Bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
}

function Send-KeyDown {
    param([byte] $Key)
    $script:HeldKeys += $Key
    [NativeKeys]::keybd_event($Key, 0, 0, [UIntPtr]::Zero)
}

function Send-KeyUp {
    param([byte] $Key)
    [NativeKeys]::keybd_event($Key, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
    $script:HeldKeys = @($script:HeldKeys | Where-Object { $_ -ne $Key })
}

function New-KeyPresses {
    # Save-Clip's $Actions for pressing $Key at each of $Seconds: the key goes down then and up $HoldSeconds later, as an action of its own. Never [NativeKeys]::Chord inside a clip: it sleeps 150 ms between
    # the two, which with a 59 ms grab is past the next frame's deadline at 10 fps, so every press repeated a frame (Slice 480 run 5: 4 of 30).
    param([byte] $Key, [double[]] $Seconds, [double] $HoldSeconds = 0.15)
    $actions = @{}
    foreach ($second in $Seconds) {
        $actions.Add($second, [scriptblock]::Create("Send-KeyDown $Key"))
        $actions.Add($second + $HoldSeconds, [scriptblock]::Create("Send-KeyUp $Key"))
    }
    return $actions
}

function Get-ClipSeconds {
    # Slice 769 A5: the clip's clock, in seconds, read from its stopwatch. The only place a clip reads the time, so test-recording-lock.ps1 replaces it with a virtual clock and a loaded PC cannot make a clip repeat a frame there.
    param([System.Diagnostics.Stopwatch] $Watch)
    return $Watch.Elapsed.TotalSeconds
}

function Read-ClipFrames {
    # Fills $Frames at $Fps and runs each due action; a key still down after the last frame, or when a grab throws, is released. Returns Shown (the frame to show at each position; a late position shows the previous frame again), Repeated (how many did) and GrabSeconds (the mean real grab).
    param([object[]] $Frames, [int[]] $Origin, [int] $Fps, [hashtable] $Actions)
    $shown = @()
    $repeated = 0
    $due = @($Actions.Keys | Sort-Object)
    $grabWatch = New-Object System.Diagnostics.Stopwatch
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $began = Get-ClipSeconds $watch   # Slice 769 A5: every clock read goes through Get-ClipSeconds, so the self-test can run the clip on a virtual clock
    try {
        for ($i = 1; $i -le $Frames.Count; $i++) {
            while ($due.Count -gt 0 -and ((Get-ClipSeconds $watch) - $began) -ge $due[0]) { & $Actions[$due[0]] | Out-Null; $due = @($due | Select-Object -Skip 1) }
            if ($shown.Count -gt 0 -and ((Get-ClipSeconds $watch) - $began) -gt $i / $Fps) { $shown += $shown[-1]; $repeated++; continue }
            while (((Get-ClipSeconds $watch) - $began) -lt ($i - 1) / $Fps) { Start-Sleep -Milliseconds 5 }   # fixed-wait: pacing the frame clock, 5 ms
            $grabWatch.Start()
            Copy-ScreenToFrame $Frames[$i - 1] $Origin
            $grabWatch.Stop()
            $shown += $Frames[$i - 1]
        }
    }
    finally { foreach ($key in $script:HeldKeys) { Send-KeyUp $key } }
    return [pscustomobject]@{ Shown = $shown; Repeated = $repeated; GrabSeconds = $grabWatch.Elapsed.TotalSeconds / [math]::Max(1, $Frames.Count - $repeated) }
}

function Save-ClipFrames {
    # Writes footage-<clip>-<nnnn>.png for every position; returns the mean seconds per frame. An earlier take's frames go first: a shorter take would leave the last of them, and the host encodes every one it finds.
    param([string] $Clip, [object[]] $Frames)
    Remove-Item (Join-Path $ResultsDir "footage-$Clip-*.png") -Force
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    for ($i = 1; $i -le $Frames.Count; $i++) { Save-FramePng $Frames[$i - 1] (Join-Path $ResultsDir ('footage-{0}-{1:0000}.png' -f $Clip, $i)) }
    return $watch.Elapsed.TotalSeconds / [math]::Max(1, $Frames.Count)
}

function Measure-GrabSeconds {
    # Slice 480: the mean time of $Count real grabs of the clip's area (the same pixel-only grab the clip does, frames thrown away), after one warm-up grab that is not timed, so Save-Clip knows what the capture can do
    # before the clip starts.
    param([int] $Count, [int[]] $Origin)
    $probe = New-ClipFrame
    try {   # the probe frame is disposed even when a grab throws
        Copy-ScreenToFrame $probe $Origin   # warm-up grab, excluded from the measurement
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $began = Get-ClipSeconds $watch   # Slice 769 A5: through Get-ClipSeconds, like Read-ClipFrames
        for ($n = 0; $n -lt $Count; $n++) { Copy-ScreenToFrame $probe $Origin }
        $elapsed = (Get-ClipSeconds $watch) - $began
    }
    finally { Remove-ClipFrames $probe }
    return $elapsed / $Count
}

function Measure-ClipFps {
    # Slice 480: pure. The grab time always gets a 25% margin: $MaxFps when a grab plus margin fits in 1/$MaxFps, else the whole frames per second it fits in; throws when that is under $MinFps (a very slow host would record a slideshow).
    param([int] $MaxFps, [double] $GrabSeconds, [int] $MinFps = 5)
    $withMargin = $GrabSeconds * 1.25
    if ($withMargin -le 1 / $MaxFps) { return $MaxFps }
    $fps = [int][math]::Floor(1 / $withMargin)
    if ($fps -lt $MinFps) { throw "FAIL the host is too slow to record: a grab takes $([math]::Round($GrabSeconds * 1000)) ms, so the clip would run at $fps fps (under the $MinFps fps minimum); record it again on a quiet machine (Slice 480 recording lock)" }
    return $fps
}

function Assert-ClipSmooth {
    # Slice 480: returns "CLIP <clip> <frames> frames (<n> repeated for speed)" (prints nothing); throws, naming the clip, when more than $MaxFraction of its frames were repeated because the capture was late.
    param([string] $Clip, [int] $Total, [int] $Repeated, [double] $MaxFraction)
    $line = "CLIP $Clip $Total frames ($Repeated repeated for speed)"
    if ($Total -gt 0 -and ($Repeated / $Total) -gt $MaxFraction) {
        throw "FAIL the $Clip clip is choppy: $Repeated of $Total frames ($([math]::Round(100 * $Repeated / $Total, 1))%) were repeated because the capture was late, over the $([math]::Round(100 * $MaxFraction, 1))% limit; the machine was busy, so record it again alone (Slice 480 recording lock)"
    }
    return $line
}

function Add-PictureFault {
    # One line per fault, however often it is seen.
    param([string] $Message)
    if ($script:PictureFaults -notcontains $Message) { $script:PictureFaults += $Message }
}

function Get-FrameSamples {
    # The grey (0-255) of every $SamplePixels-th pixel of $Area (x, y, width, height) of a frame's bitmap.
    param($Frame, [int[]] $Area)
    $samples = New-Object System.Collections.Generic.List[int]
    for ($y = $Area[1]; $y -lt $Area[1] + $Area[3]; $y += $SamplePixels) {
        for ($x = $Area[0]; $x -lt $Area[0] + $Area[2]; $x += $SamplePixels) {
            $p = $Frame.Bitmap.GetPixel($x, $y)
            $samples.Add([int](0.299 * $p.R + 0.587 * $p.G + 0.114 * $p.B))
        }
    }
    return , $samples.ToArray()
}

function Measure-ChangedPart {
    # Pure: the part (0 to 1) of the samples that differ by more than $ChangedGrey.
    param([int[]] $Before, [int[]] $After)
    $changed = 0
    for ($i = 0; $i -lt $Before.Count; $i++) { if ([math]::Abs($Before[$i] - $After[$i]) -gt $ChangedGrey) { $changed++ } }
    return $changed / [math]::Max(1, $Before.Count)
}

function Test-ClipMotion {
    # Slice 480 item 2e: records a fault, naming the clip, when no frame differs enough from the first one ($ClipMotion). Looks at the last frame first, so a moving clip takes one comparison.
    param([string] $Clip, [object[]] $Frames)
    $motion = $ClipMotion[$Clip]
    if (-not $motion) { return }
    $start = if ($motion.From) { [int][math]::Floor($motion.From * ($Frames.Count - 1)) } else { 0 }
    $first = Get-FrameSamples $Frames[$start] $motion.Area
    $most = 0.0
    for ($i = $Frames.Count - 1; $i -gt $start; $i--) {
        $most = [math]::Max($most, (Measure-ChangedPart $first (Get-FrameSamples $Frames[$i] $motion.Area)))
        if ($most -ge $motion.Min) { return }
    }
    Add-PictureFault "FAIL the $Clip clip has no changed frame: $($motion.Missing) in $($Frames.Count) frames (at most $([math]::Round(100 * $most, 2))% of the samples differ from the first frame, at least $(100 * $motion.Min)% must)"
}

function Install-ShelfAudio {
    # Slice 480 item 2e: moves the sound packs the host staged in LocalState\shelf-audio\<book id>\<language>-v<n> (-WithShelfAudio) to LocalState\audio-packs, where the app looks for them when it opens a book. Only after the
    # full-shelf hook: at its start the app deletes the packs of books that are not on the shelf (AudioPackStore), and the onboarding checks start the app before the pigs are on it.
    param($Package)
    $state = Get-LocalState $Package
    $staged = Join-Path $state 'shelf-audio'
    $packs = @(if (Test-Path $staged) { Get-ChildItem $staged -Directory | ForEach-Object { Get-ChildItem $_.FullName -Directory } })
    if (-not $packs.Count) { throw 'FAIL no sound pack was staged, so no book can be read aloud: run Invoke-DesktopTest.ps1 with -WithShelfAudio <folder>' }
    foreach ($pack in $packs) {
        $book = Join-Path (Join-Path $state 'audio-packs') $pack.Parent.Name
        $null = New-Item -ItemType Directory -Force $book
        Move-Item $pack.FullName (Join-Path $book $pack.Name)
    }
    return "sound packs $(@($packs | ForEach-Object Name) -join ', ')"
}

function Get-ReadingState {
    # What the play button says: 'reading' (it shows Pause), 'stopped' (it shows Play) or 'loading'.
    $window = Get-DinoWindow
    if (Find-UiaExact $window $PauseName) { return 'reading' }
    if (Find-UiaExact $window $PlayName) { return 'stopped' }
    return 'loading'
}

function Set-ReadingState {
    # Slice 480 item 2e: waits until the play button says $Wanted ('reading' or 'stopped') and presses Space only when it says the opposite, once, after $GraceSeconds (a book that was just opened starts reading by itself).
    # Returns whether it got there within $TimeoutSec.
    param([string] $Wanted, [double] $GraceSeconds = 0, [double] $TimeoutSec = 20)
    $opposite = if ($Wanted -eq 'reading') { 'stopped' } else { 'reading' }
    $pressed = $false
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    while ($watch.Elapsed.TotalSeconds -lt $TimeoutSec) {
        $now = Get-ReadingState
        if ($now -eq $Wanted) { return $true }
        if ($now -eq $opposite -and -not $pressed -and $watch.Elapsed.TotalSeconds -ge $GraceSeconds) { [NativeKeys]::Chord(0x20); $pressed = $true }
        Start-Sleep -Milliseconds 200   # fixed-wait: poll
    }
    return $false
}

function Suspend-Reading {
    if (-not (Set-ReadingState 'stopped')) { throw "FAIL the book did not pause (the play button never said $PlayName)" }
}

function Set-ReadingMark {
    # Pauses the book and moves its mark to $Sentence (from 0) with the arrow keys: a paused book only moves the mark, one sentence a press, and stops at the first one, so 12 Lefts from the first pages always end there
    # ($Back is more for a book that is further on).
    param([int] $Sentence, [int] $Back = 12)
    Suspend-Reading
    foreach ($key in (@(0x25) * $Back) +(@(0x27) * $Sentence)) { [NativeKeys]::Chord($key); Start-Sleep -Milliseconds 50 }   # fixed-wait: two presses stay two
}

function Test-BeingRead {
    # Slice 480 item 2e: records a fault, naming the clip or shot, when words about missing sound show or when the play button does not say Pause.
    param([string] $What)
    $window = Get-DinoWindow
    foreach ($id in $SoundNoteIds) {
        $note = Find-UiaVisibleById $window $id
        if ($note) { Add-PictureFault "FAIL $What shows the no-sound chip: '$($note.Current.Name)'" }
    }
    $state = Get-ReadingState
    if ($state -ne 'reading') { Add-PictureFault "FAIL $What does not show a book being read: the play button says '$state', not $PauseName" }
}

function Save-ReadingShot {
    # A shot of the reading page while the book is being read; $GraceSeconds as in Set-ReadingState.
    param([string] $Name, [double] $GraceSeconds = 0)
    $null = Set-ReadingState 'reading' $GraceSeconds   # when it never does, Test-BeingRead says so
    Start-Sleep -Seconds 1   # fixed-wait: the page has drawn and the line is lit
    Test-BeingRead $Name
    $note = Save-Shot $Name
    Test-BeingRead $Name
    return $note
}

function Get-LitStrips {
    # Slice 480 D1: where the picture shows the lit fill in the words' card: one strip (X, Y, Width, Height) per $LitStep rows, from its first to its last lit point, so the unlit words beside it are left out.
    param($Bitmap)
    for ($y = $WordsArea[1]; $y -lt $WordsArea[1] + $WordsArea[3]; $y += $LitStep) {
        $lit = @(for ($x = $WordsArea[0]; $x -lt $WordsArea[0] + $WordsArea[2]; $x += $LitStep) {
            $p = $Bitmap.GetPixel($x, $y)
            if ([math]::Abs($p.R - $LitColor[0]) -le $LitTolerance -and [math]::Abs($p.G - $LitColor[1]) -le $LitTolerance -and [math]::Abs($p.B - $LitColor[2]) -le $LitTolerance) { $x }
        })
        if ($lit.Count -ge 5) { [pscustomobject]@{ X = $lit[0]; Y = $y; Width = $lit[-1] - $lit[0] + $LitStep; Height = $LitStep } }
    }
}

function Save-LitWords {
    # Slice 480 D1: a copy of the shot with everything but the lit words painted white. Returns whether any were lit.
    param([string] $ShotPath, [string] $Path)
    Add-Type -AssemblyName System.Drawing
    $shot = New-Object System.Drawing.Bitmap $ShotPath
    $lit = New-Object System.Drawing.Bitmap $shot.Width, $shot.Height
    $pen = [System.Drawing.Graphics]::FromImage($lit)
    try {
        $pen.Clear([System.Drawing.Color]::White)
        $strips = @(Get-LitStrips $shot)
        foreach ($s in $strips) {
            $box = New-Object System.Drawing.Rectangle $s.X, $s.Y, $s.Width, $s.Height
            $pen.DrawImage($shot, $box, $box, [System.Drawing.GraphicsUnit]::Pixel)
        }
        $lit.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
        return $strips.Count -gt 0
    } finally { $pen.Dispose(); $lit.Dispose(); $shot.Dispose() }
}

function Read-PictureWords {
    # Slice 480 D1: the English words in a picture, by Windows' own text recognition (as tools/dino/ocr-starter-pages.ps1; Windows PowerShell only, which is what the guest runs a check in). Throws when it has no English.
    param([string] $Path)
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
    $null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
    $null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Foundation, ContentType = WindowsRuntime]
    $null = [Windows.Globalization.Language, Windows.Globalization, ContentType = WindowsRuntime]
    $asTask = @([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
    $wait = { param($Operation, [Type] $Type) $task = $asTask.MakeGenericMethod($Type).Invoke($null, @($Operation)); $null = $task.Wait(20000); return $task.Result }
    $engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromLanguage([Windows.Globalization.Language]::new('en-US'))
    if (-not $engine) { throw 'Windows has no English text recognition here' }
    $file = & $wait ([Windows.Storage.StorageFile]::GetFileFromPathAsync($Path)) ([Windows.Storage.StorageFile])
    $stream = & $wait ($file.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
    try {
        $decoder = & $wait ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
        $picture = & $wait ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
        return (& $wait ($engine.RecognizeAsync($picture)) ([Windows.Media.Ocr.OcrResult])).Text
    } finally { $stream.Dispose() }
}

function ConvertTo-PlainLetters {
    # Pure: only the letters, small, with l, 1 and | read as i (text recognition mixes those up).
    param([string] $Text)
    return $Text.ToLowerInvariant() -replace '[l1|]', 'i' -replace '[^a-z]', ''
}

function Test-LitSentence {
    # Slice 480 D1: records a fault, naming the shot, unless the lit words in it are exactly $Words, so a neighbour's line never passes for it. Returns the words read.
    param([string] $Name, [string] $Words)
    $litPath = Join-Path $ResultsDir "lit-$Name"
    if (-not (Save-LitWords (Join-Path $ResultsDir $Name) $litPath)) { Add-PictureFault "FAIL $Name has no lit words"; return '' }
    try { $read = Read-PictureWords $litPath } catch { Add-PictureFault "FAIL the lit words of $Name could not be read: $($_.Exception.Message)"; return '' }
    if ((ConvertTo-PlainLetters $read) -cne (ConvertTo-PlainLetters $Words)) { Add-PictureFault "FAIL $Name lights '$read', not '$Words'" }
    return $read
}

function Save-CharacterShot {
    # Slice 480 D1: a shot while $Line's sentence is read. The mark is set and the focus ring cleared while the book is paused and the words are read back after it is paused again: a play left alone shows the no-sound
    # chip after about 2.5 s (item 2h). A try with a fault is taken again; only the last try's faults count.
    param([hashtable] $Line)
    $back = if ($Line.Back) { $Line.Back } else { 24 }
    $faultsBefore = $script:PictureFaults
    for ($try = 1; $try -le $CharacterShotTries; $try++) {
        $script:PictureFaults = $faultsBefore
        Set-ReadingMark $Line.Sentence -Back $back
        $null = Clear-FocusVisual
        Start-Sleep -Milliseconds 700   # fixed-wait: the page has drawn
        $null = Set-ReadingState 'reading'   # when it never does, Test-BeingRead says so
        Start-Sleep -Milliseconds 300   # fixed-wait: the button and the line are drawn
        $size = Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $Line.Name) -Width $TargetWidth -Height $TargetHeight
        Test-BeingRead $Line.Name
        Suspend-Reading
        $read = Test-LitSentence $Line.Name $Line.Words
        if ($script:PictureFaults.Count -eq $faultsBefore.Count) { break }
    }
    return "$($Line.Name) $size lights '$read' (try $([math]::Min($try, $CharacterShotTries)))"
}

function Open-FirstBook {
    # The Three Little Pigs; the language shots reopen the book in es and ja (run 8 log).
    param($Package, [string] $Language = 'en')
    Open-StoryBook $Package $ThreeLittlePigsId $LanguageTitleFragments[$Language] "the reading page of The Three Little Pigs in $Language after open-book"
}

function Open-StoryBook {
    # Opens a book on the reading page through the open-book hook (its request file holds the story id), never through the shelf tiles: the zoomed window shows one shelf row, so the titles of the second read empty.
    # Waits for the hook's outcome line, then for $TitlePart in a visible text of the reading page; $What names the page in the failure.
    param($Package, [string] $Id, [string] $TitlePart, [string] $What)
    $window = { Get-DinoWindow }
    Enter-KidsShelf
    $state = Get-LocalState $Package
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay   # only lines stamped after the request count (the app trims the trace, so a line count would hide new lines)
    Set-Content -Path (Join-Path $state $OpenBookRequestFileName) -Value $Id
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK open-book' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 40 'the open-book hook wrote no line'
    Write-Host "TRACE $line"
    # The request names the package id (book.json); the hook answers with the runtime story id, which differs (run 6 log), so only "ok" is required here.
    if ($line -notmatch 'HOOK open-book ok ') { throw "FAIL $line" }
    Wait-Until { Find-UiaById (& $window) 'ReadingTransport' } 20 'the reading page did not open' | Out-Null
    # ReadingSurface (a Border subclass) is not exposed to UI Automation (run 7 log); the visible title is, and the other Dino checks wait the same way.
    Wait-VisibleText $TitlePart $What
}

function Close-ReadingPage {
    $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'
    if ($back) { Invoke-Uia $back }
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryTitle' } 20 'the shelf did not come back from the reading page' | Out-Null
}

function Set-StoryLanguage {
    # The story-language hook through its request file; waits for its outcome line in window-trace.log.
    param($Package, [string] $Code)
    $state = Get-LocalState $Package
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay   # the app trims the trace to its last lines, so a line count would hide new lines: only lines stamped after the request count
    Set-Content -Path (Join-Path $state $LanguageRequestFileName) -Value $Code
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK story-language' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 20 "the story-language hook wrote no line for $Code"
    Write-Host "TRACE $line"
    if ($line -notmatch "HOOK story-language ok $Code") { throw "FAIL $line" }
}

function Test-StillsMotion {
    # Test-ClipMotion for a clip made of saved pictures.
    param([string] $Clip, [string[]] $Paths)
    Add-Type -AssemblyName System.Drawing
    $frames = @()
    try {
        foreach ($path in $Paths) { $frames += [pscustomobject]@{ Bitmap = New-Object System.Drawing.Bitmap $path } }
        Test-ClipMotion $Clip $frames
    } finally { foreach ($frame in $frames) { $frame.Bitmap.Dispose() } }
}

function Save-LanguageShots {
    # Shot 04: the same book and page in English, Spanish and Japanese (one still each, store-04-lang-<code>.png), and the 'languages' clip from them: 10 frames (1 s) of each still.
    param($Package)
    $notes = @()
    $stills = @()
    foreach ($code in @('en', 'es', 'ja')) {
        Close-ReadingPage
        Set-StoryLanguage $Package $code
        Open-FirstBook $Package $code
        Wait-VisibleText $LanguageTitleFragments[$code] "the reading page in $code (story-language hook outcome ok, then the book reopened)"
        $name = "store-04-lang-$code.png"
        $notes += Save-ReadingShot $name 10
        $stills += (Join-Path $ResultsDir $name)
    }
    Test-StillsMotion 'languages' $stills
    $frame = 0
    foreach ($still in $stills) {
        for ($i = 0; $i -lt $FootageFps; $i++) { $frame++; Copy-Item $still (Join-Path $ResultsDir ('footage-languages-{0:0000}.png' -f $frame)) }
    }
    Close-ReadingPage
    Set-StoryLanguage $Package 'en'
    return $notes + "languages $frame frames"
}

function Open-RecordRow {
    # The unlocked shelf's first book: its dots button opens the book's sheet. Returns the sheet's "Record your voice" row.
    $dots = Wait-Until { Find-FirstTileMore (Get-DinoWindow) } 15 'FAIL no dots button (TileMore) on a book of the unlocked shelf'
    Invoke-Uia $dots
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'BookSheetClose' } 10 'FAIL the book sheet did not open' | Out-Null
    return Wait-Until { Find-UiaByName -Root (Get-DinoWindow) -Name 'Record your voice' } 10 'FAIL no "Record your voice" on the book sheet'
}

function Wait-RecordStart {
    return Wait-Until { $b = Find-UiaVisibleById (Get-DinoWindow) 'RecordIntroStart'; if ($b -and $b.Current.IsEnabled) { $b } } 15 'FAIL the Record intro showed no enabled Start button'
}

function Start-RecordScreen {
    # Presses the intro's $Start and waits for the recording screen.
    param($Start)
    Invoke-Uia $Start
    # The first invoke of Start can be lost (dino-record.ps1 Start-RecordingFromIntro retries for the same reason; run 9 log): invoke once more while Start is still showing.
    $shown = { Find-UiaVisibleById (Get-DinoWindow) 'RecordButton' }
    try { Wait-Until $shown 15 'RecordButton after the first Start' | Out-Null }
    catch {
        # The intro may already be closing (run 11: the second invoke hit a Start with no bounds and threw): a failed retry only means the first invoke was taken.
        $again = Find-UiaVisibleById (Get-DinoWindow) 'RecordIntroStart'
        if ($again) { try { Invoke-Uia $again } catch { Write-Host "NOTE second Start not invoked: $($_.Exception.Message)" } }
        try { Wait-Until $shown 25 'FAIL the recording screen did not show (no visible RecordButton)' | Out-Null }
        catch { throw "$($_.Exception.Message). On screen: $((Get-VisibleNames (Get-DinoWindow) 30) -join ' / ')" }
    }
    Start-Sleep -Seconds 1   # fixed-wait: the recording screen settles
}

function Close-RecordScreens {
    $covering = { foreach ($id in 'RecordButton', 'RecordIntroStart', 'BookSheetClose') { if (Find-UiaVisibleById (Get-DinoWindow) $id) { return $true } }; return $false }
    for ($i = 0; $i -lt 6 -and (& $covering); $i++) {
        [NativeKeys]::Chord(0x1B)   # Esc steps back: recording screen, intro, sheet
        Start-Sleep -Seconds 1   # fixed-wait: the page closes
    }
    if (& $covering) { throw 'FAIL Esc did not bring the shelf back from the recording screen' }
}

function Save-RecordShot {
    # Shot 03 and the 'record' clip: the real recording screen (the shelf is unlocked): the first book's dots button, the sheet's "Record your voice", the intro's Start, then the screen's RecordButton must be visible
    # (never started, so no microphone prompt). Then back out to the shelf with Esc.
    Invoke-Uia (Open-RecordRow)
    Start-RecordScreen (Wait-RecordStart)
    $notes = @(Save-Shot 'store-03-record.png')
    $notes += Save-Clip 'record' 4
    Close-RecordScreens
    return $notes
}

function Unlock-Shelf {
    # The real gate (hold, then the sum), never a bypass; leaves the shelf unlocked.
    $HoldRingName = 'Press and hold for 1 second'
    Enter-KidsShelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryLock' } 15 'FAIL the lock is not on the shelf')
    $answer = [string](Invoke-GateHold -FindRing { Wait-Until { Find-UiaExact (Get-DinoWindow) $HoldRingName } 15 'FAIL the gate did not open' } -PackageName $PackageName -HoldMs 3500)
    $key = Find-UiaExact (Get-DinoWindow) $answer 'Button'
    if (-not $key) { throw "FAIL no answer key $answer on the gate" }
    Invoke-Uia $key
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'LockChip' } 15 'FAIL the shelf did not unlock after the gate' | Out-Null
}

function Save-AgesShot {
    # Shot 06: the grown-ups' corner Store tab, each book showing its age range (the shelf is unlocked).
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryStore' } 10 'FAIL no Store tab in the rail')
    Start-Sleep -Seconds 3   # fixed-wait: the store list loads and its covers draw
    return Save-Shot 'store-06-ages.png'
}

function Add-FreddyToShelf {
    # Slice 480 D4: Freddy and the Slipper from the Store tab: All books, "Not on my shelf", its card, Get. The test store lists every staged package, one with no sale line as free, and reads it from disk (the VM is offline).
    Unlock-Shelf
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryStore' } 10 'FAIL no Store tab in the rail')
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL no All books button in the Store')
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'FilterPanelNotOnShelf' } 20 'FAIL All books has no "Not on my shelf" chip')
    $card = Wait-Until { Find-FreddyCard } 20 "FAIL All books draws no card of '$FreddyTitle': is its package in the -WithShelfPackages folder?"
    Invoke-Uia $card
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreRowGet' } 15 "FAIL the page of '$FreddyTitle' has no Get button")
    Wait-Until { (Find-UiaById (Get-DinoWindow) 'StoreBookBack') -and -not (Find-UiaById (Get-DinoWindow) 'StoreRowGet') -and (Find-UiaExact (Get-DinoWindow) 'On the shelf') } 60 "FAIL '$FreddyTitle' did not reach the shelf" | Out-Null
    Enter-KidsShelf
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryTitle' } 20 'FAIL the shelf did not come back from the Store' | Out-Null
    return "$FreddyTitle is on the shelf"
}

function Find-FreddyCard {
    # A card's name is its title, alone or followed by ", " and its price or state; the grid's cards only, since the store home under it draws cards with the same id.
    $grid = Find-UiaById (Get-DinoWindow) 'AllBooksGrid'
    if (-not $grid) { return $null }
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'StoreCard')
    return @($grid.FindAll($script:TreeScope::Descendants, $cond) | Where-Object { -not $_.Current.BoundingRectangle.IsEmpty -and $_.Current.Name.StartsWith($FreddyTitle) })[0]
}

function Get-ElementCentre {
    param($Element)
    $r = $Element.Current.BoundingRectangle
    if ($r.IsEmpty) { throw "FAIL '$($Element.Current.Name)' is not on the screen, so it cannot be clicked in a clip" }
    return @([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
}

function New-Clicks {
    # Save-Clip's $Actions for a real mouse click at each point of $Points (second -> x, y): the pointer comes 0.3 s before and leaves for the window's corner 0.2 s after, so no tooltip opens. The points are read before the
    # clip: a UI Automation lookup inside one takes longer than a frame. CopyFromScreen leaves the pointer out of the picture.
    param([hashtable] $Points)
    $actions = @{}
    foreach ($second in $Points.Keys) {
        $actions.Add($second - 0.3, [scriptblock]::Create("Move-MouseTo $($Points[$second][0]) $($Points[$second][1])"))
        $actions.Add($second, { [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero) })
        $actions.Add($second + 0.2, [scriptblock]::Create("Move-MouseTo $($TargetWidth - 4) $($TargetHeight - 4)"))
    }
    return $actions
}

function Get-PickKeys {
    # The pick clip's keys, with the keyboard on the first book (Freddy, the newest): Right along the shelf's first row to its fourth book, Left back to the first and Enter.
    return (New-KeyPresses 0x27 0.6, 1.2, 1.8) + (New-KeyPresses 0x25 2.5, 3.0, 3.5) + (New-KeyPresses 0x0D 4.4)
}

function Set-MarkOnFreddy {
    # Puts the keyboard on Freddy's book on the shelf. After the Store or a book page it stands elsewhere, and the arrows then move nothing that shows (Slice 480 D4, run 1). Returns whether it is there.
    $item = Find-UiaExact (Get-DinoWindow) $FreddyTitle
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $types = [System.Windows.Automation.ControlType]::ListItem, [System.Windows.Automation.ControlType]::DataItem
    while ($item -and $item.Current.ControlType -notin $types) { $item = $walker.GetParent($item) }
    if (-not $item) { return $false }
    try { $item.SetFocus() } catch { return $false }
    Start-Sleep -Milliseconds 300   # fixed-wait: the keyboard arrives
    return $item.Current.HasKeyboardFocus
}

function Test-ShownText {
    # Records a fault, naming the clip, unless a visible text contains $Fragment.
    param([string] $Clip, [string] $Fragment)
    $all = (Get-DinoWindow).FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) { if ($e.Current.Name -and $e.Current.Name.Contains($Fragment) -and -not $e.Current.BoundingRectangle.IsEmpty) { return } }
    Add-PictureFault "FAIL the $Clip clip does not end on '$Fragment'"
}

function Save-FeatureClip {
    # A clip with a fault or a repeated frame is taken again; only the last take's faults count. $Take records it and leaves the app where the next take can start.
    param([scriptblock] $Take)
    $faults = $script:PictureFaults; $choppy = $script:ChoppyClips
    for ($n = 1; $n -le $FeatureClipTakes; $n++) {
        $script:PictureFaults = $faults; $script:ChoppyClips = $choppy
        $note = & $Take
        if ($script:PictureFaults.Count -eq $faults.Count -and $script:ChoppyClips.Count -eq $choppy.Count) { break }
    }
    return "$note (take $([math]::Min($n, $FeatureClipTakes)))"
}

function Save-PickClip {
    # Slice 480 D4 scene 1: the locked shelf, the mark moving along the books, Freddy picked last and opening. The clip ends before his first sentence fails without sound (2.5 s after it starts).
    Enter-KidsShelf
    return Save-FeatureClip {
        Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryTitle' } 20 'FAIL the shelf is not showing' | Out-Null
        Start-Sleep -Seconds 1   # fixed-wait: the covers are drawn
        if (-not (Set-MarkOnFreddy)) { Add-PictureFault "FAIL the pick clip: the keyboard is not on '$FreddyTitle' before it" }
        Save-Clip 'pick' 6.5 (Get-PickKeys) -After { Test-ShownText 'pick' $FreddyTitle; if (-not (Find-UiaById (Get-DinoWindow) 'ReadingTransport')) { Add-PictureFault 'FAIL the pick clip does not end on the reading page' }; Close-ReadingPage }
    }
}

function Save-FeatureShots {
    # Slice 480 D4 scene 2: Freddy's and Tummy's own lines, each lit while it is read.
    param($Package)
    Open-StoryBook $Package $FreddyId $FreddyTitle "the reading page of $FreddyTitle after open-book"
    $null = Set-ReadingState 'reading' 10   # the book starts reading by itself; the shots pause it only after that
    $notes = @($FeatureLines | ForEach-Object { Save-CharacterShot $_ })
    Close-ReadingPage
    return $notes
}

function Save-RecordingClip {
    # Slice 480 D4 scene 3: Freddy's sheet -> "Record your voice" -> who will you record (Freddy alone) -> Start -> the recording screen (the book's name) -> Skip -> Freddy's first line. Record is never pressed: the VM has no
    # microphone, so it could only show the "recording didn't work" alert. The way is walked once before the clip to read where the buttons are and to set the ticks, which the app remembers for the book.
    # The app itself puts the keyboard on "Read now" and on Record (BookSheet.FocusReadNow, RecordFocus.Land), so a black box shows there until a click elsewhere: the frames before that click has worked are left out.
    Unlock-Shelf
    $row = Open-RecordRow
    $rowPoint = Get-ElementCentre $row
    $readNow = Get-BoxPlace (Find-UiaByName -Root (Get-DinoWindow) -Name 'Read now')
    Invoke-Uia $row
    $start = Wait-RecordStart
    Set-RecordSpeakers
    $start = Wait-RecordStart
    $startPoint = Get-ElementCentre $start
    Start-RecordScreen $start
    $record = Get-BoxPlace (Find-UiaVisibleById (Get-DinoWindow) 'RecordButton')
    $skipPoint = Get-ElementCentre (Find-UiaVisibleById (Get-DinoWindow) 'RecordSkip')
    if (-not (Test-InertPoint ($TargetWidth - 4) ($TargetHeight - 4))) { throw 'FAIL the corner of the recording screen can be pressed, so no click there can take the keyboard box away' }
    Close-RecordScreens
    return Save-FeatureClip {
        Unlock-Shelf   # in each take: writing the frames of the one before outlasts the grown-ups' 30 s
        $null = Open-RecordRow
        Clear-SheetFocus
        $actions = (New-Clicks @{ 1.2 = $rowPoint; 4.1 = $startPoint; 6.7 = $skipPoint }) + (New-CornerClicks 4.7, 4.9, 5.1, 5.3, 7.0, 7.2, 7.4)
        Save-Clip 'recording' 9.6 $actions -Cut { param($Frame) (Test-ShelfFrame $Frame) -or (Test-FocusBox $Frame $readNow) -or (Test-FocusBox $Frame $record 420) } -After { Test-ShownText 'recording' 'Freddy says'; try { Close-RecordScreens } catch { Add-PictureFault $_.Exception.Message } }
    }
}

function Get-BoxPlace {
    # Where the top line of the keyboard box round an element is looked for: the middle of the element and its top.
    param($Element)
    $centre = Get-ElementCentre $Element
    return @($centre[0], [int]$Element.Current.BoundingRectangle.Y)
}

function Test-FocusBox {
    # True when a frame shows the top line of WinUI's keyboard box over a button: two rows of near-black at four places 80 pixels wide, under a light row, between 45 pixels above $Place (x, y) and 10 under it.
    # Up to $Slide pixels to the right of it too: a new page slides in from there with the box already on it (Slice 480 D4, run 4). The box is wider than the places by more than a step, and its line is 3 rows thick.
    param($Frame, [int[]] $Place, [int] $Slide = 0)
    $grey = { param($x, $y) $p = $Frame.Bitmap.GetPixel($x, $y); 0.299 * $p.R + 0.587 * $p.G + 0.114 * $p.B }
    for ($shift = 0; $shift -le $Slide; $shift += 30) {
        $columns = -40, -28, 28, 40 | ForEach-Object { $Place[0] + $shift + $_ }
        for ($y = $Place[1] - 45; $y -le $Place[1] + 10; $y += 2) {
            if ((& $grey $columns[0] $y) -ge 60 -or (& $grey $columns[0] ($y - 3)) -lt 200) { continue }
            if (-not @($columns | Where-Object { (& $grey $_ $y) -ge 60 -or (& $grey $_ ($y + 1)) -ge 60 -or (& $grey $_ ($y - 3)) -lt 200 }).Count) { return $true }
        }
    }
    return $false
}

function Test-ShelfFrame {
    # True when a frame shows the unlocked shelf with nothing over it: its rail is plain white, which the dimmed shelf under a sheet and the recording pages are not.
    param($Frame)
    $p = $Frame.Bitmap.GetPixel(100, 600)
    return ($p.R -ge 250 -and $p.G -ge 250 -and $p.B -ge 250)
}

function New-CornerClicks {
    # Save-Clip's $Actions for a click where New-Clicks leaves the pointer, the window's corner, where nothing can be pressed: it takes the keyboard box off a button.
    param([double[]] $Seconds)
    $actions = @{}
    foreach ($second in $Seconds) { $actions.Add($second, { [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero) }) }
    return $actions
}

function Invoke-PointClick {
    param([int[]] $Point)
    Move-MouseTo $Point[0] $Point[1]
    Start-Sleep -Milliseconds 300   # fixed-wait: the pointer move lands before the press
    [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 200   # fixed-wait: the press is taken where the pointer is
    Move-MouseTo ($TargetWidth - 4) ($TargetHeight - 4)
    Start-Sleep -Milliseconds 700   # fixed-wait: the page is drawn again, no tooltip or hover left
}

function Clear-SheetFocus {
    # The keyboard box leaves "Read now" by a click on the sheet itself (its words "From the Store"); a click beside the sheet would close it.
    Invoke-PointClick (Get-ElementCentre (Wait-Until { Find-UiaExact (Get-DinoWindow) 'From the Store' } 10 'FAIL the book sheet has no "From the Store" to click on'))
}

function Find-SpeakerRow {
    # The speaker's name on the Record intro, or its row ("Freddy, 20 lines"); never the book's title, which starts with a speaker's name.
    param([string] $Name)
    return Wait-Until { $e = Find-UiaExact (Get-DinoWindow) $Name; if (-not $e) { $e = Find-UiaByName -Root (Get-DinoWindow) -Name "$Name, " }; $e } 10 "FAIL no row for $Name on the Record intro"
}

function Test-SpeakerTicked {
    # True when the row's box is filled (the brand's blue): looks from 60 pixels left of the speaker's name to 60 right of its left edge.
    param([string] $Name)
    $r = (Find-SpeakerRow $Name).Current.BoundingRectangle
    $frame = New-ClipFrame
    try {
        Copy-ScreenToFrame $frame (Get-ClipOrigin)
        $y = [int]($r.Y + $r.Height / 2)
        $blue = 0
        for ($x = [int]$r.X - 60; $x -le $r.X + 60; $x += 2) { foreach ($dy in -8, 8) { $p = $frame.Bitmap.GetPixel($x, $y + $dy); if ($p.B - $p.R -gt 80) { $blue++ } } }
        return $blue -ge 8
    }
    finally { Remove-ClipFrames @($frame) }
}

function Set-RecordSpeakers {
    # Ticks and unticks the Record intro's speakers until they are as $RecordSpeakers says.
    foreach ($name in $RecordSpeakers.Keys) {
        if ((Test-SpeakerTicked $name) -ne $RecordSpeakers[$name]) { Invoke-PointClick (Get-ElementCentre (Find-SpeakerRow $name)) }
    }
    foreach ($name in $RecordSpeakers.Keys) { if ((Test-SpeakerTicked $name) -ne $RecordSpeakers[$name]) { throw "FAIL $name should $(if (-not $RecordSpeakers[$name]) { 'not ' })be ticked on the Record intro" } }
}

function Save-PlaylistClip {
    # Slice 480 D4 scene 4: the Playlists tab, Play on "All books on the shelf", then the reading page in playlist mode. Right opens the playlist's next book, before the first one's sentence fails without sound (about 2.5 s after it
    # opens). The sound notes are looked for first: the second book's come about 1 s after the clip. The page is left before the frames are written: the grown-ups' time runs out meanwhile, and a locked page cannot be left.
    return Save-FeatureClip {
        Unlock-Shelf   # in each take: writing the frames of the one before outlasts the grown-ups' 30 s
        Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryPlaylists' } 10 'FAIL no Playlists tab in the rail')
        $play = Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'PlaylistPlayall-books' } 15 'FAIL the "All books on the shelf" card has no Play button'
        Move-MouseTo ($TargetWidth - 4) ($TargetHeight - 4)   # off the rail, or its tooltip shows in the clip
        Start-Sleep -Seconds 1   # fixed-wait: the covers are drawn
        $actions = (New-Clicks @{ 2.9 = (Get-ElementCentre $play) }) + (New-KeyPresses 0x27 5.3)
        Save-Clip 'playlist' 7.8 $actions -After { Test-BeingRead 'the playlist clip'; Test-ShownText 'playlist' $PlaylistStoryText; $back = Find-UiaById (Get-DinoWindow) 'ReadingBack'; if ($back) { Invoke-Uia $back } }
    }
}

function Reset-ToShelf {
    # After a part that failed: back to the locked shelf, wherever the app stands. Esc closes one page or sheet a press, and only while no shelf shows: on the shelf it asks to close the app.
    for ($i = 0; $i -lt 8 -and -not (Find-UiaVisibleById (Get-DinoWindow) 'GalleryTitle'); $i++) { [NativeKeys]::Chord(0x1B); Start-Sleep -Seconds 1 }   # fixed-wait: the page closes
    Enter-KidsShelf
}

function Save-FeatureParts {
    # Slice 480 D4: every part runs, also after one that failed, so only the failed one is recorded again (-FeatureClips <part>).
    param($Package, [string] $Part)
    $parts = [ordered]@{ pick = { Save-PickClip }; voices = { Save-FeatureShots $Package }; recording = { Save-RecordingClip }; playlist = { Save-PlaylistClip } }
    foreach ($name in $parts.Keys) {
        if ($Part -ne 'all' -and $Part -ne $name) { continue }
        try { & $parts[$name] }
        catch {
            Add-PictureFault "FAIL part ${name}: $($_.Exception.Message)"
            try { Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir "failed-$name.png"); Reset-ToShelf } catch { Add-PictureFault "FAIL after part ${name}: $($_.Exception.Message)" }
        }
    }
}

Invoke-Check -ResultFile $ResultFile -Body {
    $pkg =Get-InstalledPackage $PackageName
    $notes = @()
    $notes += Set-GuestDisplay
    $notes += Assert-StoreScale
    $notes += Request-FullShelf $pkg
    $notes += Install-ShelfAudio $pkg   # after the pigs are on the shelf, before their book opens
    $notes += 'window ' + (Set-StoreWindow $pkg)
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'GalleryTitle' } 20 'the shelf is not showing' | Out-Null
    if ($Only -eq 'character-shots') {
        Open-FirstBook $pkg
        $null = Set-ReadingState 'reading' 10   # the book starts reading by itself; the shots pause it only after that
        $notes += @($CharacterLines | ForEach-Object { Save-CharacterShot $_ })
        if ($script:PictureFaults.Count) { throw ((@($script:PictureFaults) + "all shots: $($notes -join '; ')") -join ' | ') }
        return $notes -join '; '
    }
    if ($Only -like 'feature-*') {
        $notes += Add-FreddyToShelf
        $notes += Save-FeatureParts $pkg ($Only -replace '^feature-', '')
        if ($script:ChoppyClips.Count + $script:PictureFaults.Count) { throw ((@($script:ChoppyClips) + @($script:PictureFaults) + "all parts: $($notes -join '; ')") -join ' | ') }
        return $notes -join '; '
    }
    $notes += Save-Clip 'shelf' 3 (New-KeyPresses 0x27 0.5, 1.2, 1.9, 2.5)   # Right arrows along the shelf
    $notes += Save-Shot 'store-05-shelf.png'
    Open-FirstBook $pkg
    $notes += Save-ReadingShot 'store-01-page.png' 10   # the book starts reading by itself
    # The page clip starts while page 1's last sentence is read, so the Right press at 1.0 s turns the page. Each clip ends paused, before its frames are encoded, so the book does not read on for those seconds.
    $notes += Save-Clip 'page' 3 (New-KeyPresses 0x27 1.0) -Before { Set-ReadingMark $LastSentenceOfPage1; $null = Set-ReadingState 'reading'; Test-BeingRead 'the page clip' } -After { Test-BeingRead 'the page clip'; Suspend-Reading }
    $notes += Save-ReadingShot 'store-02-reading.png'
    # The voices clip starts on page 2's first sentence and Right at 1.0 s moves the lit words to the next one, on the same page. The VM has no sound device, so a play left alone fails after about 2.5 s and the
    # no-sound chip shows; the press starts a new play before that. The wait is while the book is paused, so the page has drawn.
    $notes += Save-Clip 'voices' 3 (New-KeyPresses 0x27 1.0) -Before { Set-ReadingMark $FirstSentenceOfPage2; Start-Sleep -Milliseconds 700; $null = Set-ReadingState 'reading'; Test-BeingRead 'the voices clip' } -After { Test-BeingRead 'the voices clip'; Suspend-Reading }
    $notes += @($CharacterLines | ForEach-Object { Save-CharacterShot $_ })
    $notes += Save-LanguageShots $pkg   # the book is paused here; leaves the reading page first
    Unlock-Shelf
    $notes += Save-RecordShot
    $notes += Save-AgesShot
    if ($script:ChoppyClips.Count + $script:PictureFaults.Count) { throw ((@($script:ChoppyClips) + @($script:PictureFaults) + "all clips: $($notes -join '; ')") -join ' | ') }   # every clip is recorded first, then the run fails once
    $notes -join '; '
}
