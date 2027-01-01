# after: dino-launch
# Slice 776 part A (A3 and the Verification line "typing in Farsi and with a keyboard on the Windows VM"): the store's search, driven by real keys. Opt-in (not in the default Dino list), like dino-store.
#   .\Invoke-DesktopTest.ps1 -App dino -Check dino-store-search -CopyOut <host folder>
# Data: the DINO_TEST_BOOKS package lists the four test books. The story-language request file (Testing/StoryLanguageHook.cs, as dino-store-shots uses it) makes English, Spanish and Japanese the story languages, so the
# search header has its language button; the reading language stays English. The guest is 1920 x 1080 and the Dino window has a client area of 1280 x 720. No network.
# Steps, each asserted and photographed (store-search-<nn>-<name>.png): 01 a click on the home's search field opens the page with the keyboard focus already in the field; 02 "thr" typed key by key shows the story row of
# The Three Little Pigs and no other; 03 Clear empties the field and the row goes; 04 a word no book has gives "Nothing found" and no row; 05 Farsi typed as Unicode key input is exactly what the field holds;
# 06 the language list is open over the search; 07 the first Esc closed the list and the search stays; 08 the second Esc left the search and the store home is there; 09 the field of All books opens the same page.
# Not reached: a Farsi title or author that matches. The test store lists only each book's English title (no Titles map, no author) although the packages hold Farsi translations, so step 05 asserts "Nothing found".
# The Esc keys are sent with the focus wherever the app left it. Every wait is on a condition; the check is meant to end well inside the harness's 240 s.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
$script:UiaRetryGuard = { Assert-AppAlive }

$FullWidth = 1920
$FullHeight = 1080
$WindowWidth = 1280
$WindowHeight = 720
$VkEscape = 0x1B
$TraceFileName = 'window-trace.log'
$LanguageRequestFileName = 'story-language.request'   # FullShelfRequest.LanguageFileName on the app side
$ResultsDir = Split-Path $ResultFile
$TitleStart = 'thr'
$TitleFound = 'Three Little Pigs'
$NoBookWord = 'zzzqqq'
# "three little pigs" in Farsi, written as code points: Windows PowerShell reads this BOM-less file as ANSI.
$FarsiText = -join ([char[]](0x0633, 0x0647, 0x0020, 0x0628, 0x0686, 0x0647, 0x0020, 0x062E, 0x0648, 0x06A9))
$OtherLanguageName = 'Espa' + [char]0x00F1 + 'ol'   # a row of the language list; nothing else on the page has exactly this name
$HintStart = 'Type a story title'
$NothingStart = 'Nothing found'
$script:App = $null

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class UnicodeKeys
{
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx; public int dy; public uint data; public uint flags; public uint time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk; public ushort scan; public uint flags; public uint time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct UNION { [FieldOffset(0)] public MOUSEINPUT mouse; [FieldOffset(0)] public KEYBDINPUT key; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public UNION u; }
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, INPUT[] inputs, int size);

    // One character as KEYEVENTF_UNICODE down and up; false when Windows did not take both.
    public static bool Send(char c)
    {
        INPUT[] inputs = new INPUT[2];
        for (int i = 0; i < 2; i++)
        {
            inputs[i].type = 1;
            inputs[i].u.key.scan = c;
            inputs[i].u.key.flags = i == 0 ? 0x0004u : 0x0006u;
        }
        return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
    }
}
'@

function Start-AppWatch {
    $window = Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 10 'FAIL Dino Reader is not running, or has no window'
    $script:App = Get-Process -Id $window.Current.ProcessId
    $script:App.Handle | Out-Null
    return "process $($script:App.Id)"
}

function Assert-AppAlive {
    if ($script:App -and $script:App.HasExited) { throw "FAIL the app died: process $($script:App.Id) ended" }
}

function Get-DinoWindow {
    Assert-AppAlive
    return Wait-Until { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 } 5 'FAIL Dino Reader has no window'
}

function Wait-VisibleId {
    # An element scrolled off the page has empty bounds: the keyboard focus scrolls it into view, and the wait goes on.
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    return Wait-Until {
        $element = Find-UiaById (Get-DinoWindow) $Id
        if (-not $element) { return $null }
        if (-not $element.Current.BoundingRectangle.IsEmpty) { return $element }
        try { $element.SetFocus() } catch { Write-Verbose "$Id takes no focus" }
        return $null
    } $TimeoutSec $Failure
}

function Set-HomeScroll {
    # The store home keeps its scroll position (dino-onboarding, run before this check, leaves it scrolled down), and what is off the page has no bounds to click.
    # Moves the scroll view that holds the element $Id: 0 is the top (the search field), 100 the bottom (the All books row). Nothing to do when the whole home fits.
    param([string] $Id, [double] $Percent)
    $element = Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 20 "FAIL $Id is not on the store home"
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $node = $walker.GetParent($element)
    while ($node) {
        $pattern = $null
        if ($node.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern) -and $pattern.Current.VerticallyScrollable) {
            $pattern.SetScrollPercent([System.Windows.Automation.ScrollPattern]::NoScroll, $Percent)
            return
        }
        $node = $walker.GetParent($node)
    }
}

function Get-SeenAutomationIds {
    # Every automation id of the window, for a failure message; one with no bounds is marked.
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the automation ids' {
        $ids = foreach ($e in $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            # An element that vanished mid-read is skipped: PowerShell reads its properties as $null, and a COM error throws.
            try {
                $id = $e.Current.AutomationId
                $bounds = $e.Current.BoundingRectangle
                if (-not $id -or $null -eq $bounds) { continue }
                if ($bounds.IsEmpty) { "$id (off screen)" } else { $id }
            } catch { continue }
        }
        $ids | Select-Object -Unique -First 80
    })
}

function Wait-GoneId {
    param([string] $Id, [int] $TimeoutSec, [string] $Failure)
    Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) $Id) } $TimeoutSec $Failure | Out-Null
}

function Set-Foreground {
    [NativeKeys]::SetForegroundWindow([IntPtr](Get-DinoWindow).Current.NativeWindowHandle) | Out-Null
}

function Send-Escape {
    Set-Foreground
    [NativeKeys]::keybd_event($VkEscape, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
    [NativeKeys]::keybd_event($VkEscape, 0, [NativeKeys]::KeyUp, [UIntPtr]::Zero)
}

function Send-Letters {
    # Real key presses, one per letter (ASCII letters only: the virtual key is the capital letter).
    param([string] $Text)
    Set-Foreground
    foreach ($letter in $Text.ToUpperInvariant().ToCharArray()) {
        [NativeKeys]::Chord([byte[]]([int]$letter))
        Start-Sleep -Milliseconds 60
    }
}

function Send-UnicodeText {
    param([string] $Text)
    Set-Foreground
    foreach ($character in $Text.ToCharArray()) {
        if (-not [UnicodeKeys]::Send($character)) { throw 'FAIL SendInput did not take a Unicode key' }
        Start-Sleep -Milliseconds 60
    }
}

function Get-SearchText {
    $entry = Find-UiaById (Get-DinoWindow) 'StoreSearchEntry'
    if (-not $entry) { return $null }
    return $entry.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
}

function Wait-SearchText {
    param([string] $Expected, [string] $Step)
    try { Wait-Until { (Get-SearchText) -ieq $Expected } 10 'x' | Out-Null }
    catch {
        $held = [string](Get-SearchText)
        throw "FAIL $Step : the field holds '$held' (code points $((($held.ToCharArray() | ForEach-Object { [int]$_ }) -join ','))), not the $($Expected.Length) characters typed"
    }
}

function Get-StoryRows {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'StoreSearchStory')
    $window = Get-DinoWindow
    return @(Invoke-UiaSearch -What 'the story rows' { $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition) | ForEach-Object { $_.Current.Name } })
}

function Wait-Note {
    # A line of the results (hint or "Nothing found") by its first words, with no story row under the field.
    param([string] $Start, [string] $Failure)
    Wait-Until { (Find-UiaByName -Root (Get-DinoWindow) -Name $Start) -and (Get-StoryRows).Count -eq 0 } 10 $Failure | Out-Null
}

function Get-FocusedElementText {
    # Who has the keyboard focus, for a failure message.
    try {
        $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
        if (-not $focused) { return 'no element' }
        $current = $focused.Current
        return "automation id '$($current.AutomationId)', name '$($current.Name)', control type $($current.ControlType.ProgrammaticName)"
    } catch { return "an element that could not be read: $($_.Exception.Message)" }
}

function Wait-SearchFocus {
    param([string] $Failure)
    try {
        Wait-Until {
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            $focused -and $focused.Current.AutomationId -eq 'StoreSearchEntry'
        } 10 $Failure | Out-Null
    } catch {
        throw "$($_.Exception.Message); the focus is on $(Get-FocusedElementText)"
    }
}

function Save-SearchShot {
    param([string] $Name)
    $file = "store-search-$Name.png"
    Set-Foreground
    Save-ClientScreenshot -Window (Get-DinoWindow) -Path (Join-Path $ResultsDir $file) -Width $WindowWidth -Height $WindowHeight | Out-Null
    return $file
}

function Set-ThreeStoryLanguages {
    $package = Get-InstalledPackage $PackageName
    $state = Join-Path $env:LOCALAPPDATA "Packages\$($package.PackageFamilyName)\LocalState"
    $trace = Join-Path $state $TraceFileName
    $sentAt = (Get-Date).TimeOfDay   # only trace lines stamped after the request count
    Set-Content -Path (Join-Path $state $LanguageRequestFileName) -Value 'en'
    $line = Wait-Until {
        if (-not (Test-Path $trace)) { return $null }
        @(Get-Content $trace) | Where-Object { $_ -match '^(\d\d):(\d\d):(\d\d)\.(\d+) HOOK story-language' -and ([TimeSpan]::new(0, [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4].PadRight(3, '0').Substring(0, 3)) -ge $sentAt) } | Select-Object -Last 1
    } 30 'FAIL the story-language hook wrote no line (is the package a -p:DinoTestBooks=true build?)'
    if ($line -notmatch 'HOOK story-language ok en') { throw "FAIL $line" }
    return 'story languages en, es, ja'
}

function Test-WaitMet {
    # Waits for the condition as dino-store does: $false when the time runs out; a read that failed because the page was being drawn is polled again.
    param([scriptblock] $Condition, [int] $TimeoutSec)
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        try { if (& $Condition) { return $true } }
        catch {
            Assert-AppAlive
            $inner = $_.Exception
            while ($inner -and $inner -isnot [System.Windows.Automation.ElementNotAvailableException] -and $inner -isnot [System.Runtime.InteropServices.COMException]) { $inner = $inner.InnerException }
            if (-not $inner) { throw }
        }
        Start-Sleep -Milliseconds 500
    }
    return $false
}

function Open-StoreTab {
    # Unlocks through the gate when the shelf is locked, then presses the corner's Store row.
    if (-not (Test-WaitMet { Test-UnlockedCornerShown (Get-DinoWindow) } 3)) {
        Set-Foreground
        [NativeKeys]::Chord([byte[]](0x11, 0x4C))   # Ctrl+L
        Wait-Until { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } 10 'FAIL Ctrl+L did not open the gate' | Out-Null
        Send-GateAnswer (Invoke-GateHold -FindRing { Find-UiaExact (Get-DinoWindow) 'Press and hold for 1 second' } -PackageName $PackageName)
        Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the gate did not unlock' | Out-Null
    }
    Invoke-Uia (Wait-VisibleId 'GalleryStore' 15 'FAIL no Store row on the rail')
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 20 'FAIL the store home did not show' | Out-Null
}

function Open-SearchByClick {
    # A real mouse click on the field; the code focuses the text field itself, so no second click is made.
    param([string] $Id, [string] $From)
    $field = Wait-VisibleId $Id 15 "FAIL no search field on $From"
    Set-Foreground
    $rect = $field.Current.BoundingRectangle
    Click-Screen ([int]($rect.X + $rect.Width / 2)) ([int]($rect.Y + $rect.Height / 2))
    Wait-VisibleId 'StoreSearchEntry' 10 "FAIL a click on the search field of $From did not open the search" | Out-Null
    Wait-SearchFocus "FAIL the search opened from $From without the keyboard focus in its field"
    Wait-Note $HintStart "FAIL the search opened from $From without its hint line"
}

function Open-LanguageList {
    # The button is a MAUI Border: pressed at its name when UI Automation lists it, else at its place, the header's right end (it ends where the field's frame ends, level with Back).
    $button = Find-UiaByName -Root (Get-DinoWindow) -Name 'Story language:'
    if ($button -and -not $button.Current.BoundingRectangle.IsEmpty) {
        $rect = $button.Current.BoundingRectangle
        $x = $rect.X + $rect.Width / 2
        $y = $rect.Y + $rect.Height / 2
        $how = 'by its name'
    } else {
        $entry = (Wait-VisibleId 'StoreSearchEntry' 5 'FAIL no search field').Current.BoundingRectangle
        $back = (Wait-VisibleId 'StoreSearchBack' 5 'FAIL no back button').Current.BoundingRectangle
        $x = $entry.Right - 27
        $y = $back.Y + $back.Height / 2
        $how = 'by its place'
    }
    Set-Foreground
    Click-Screen ([int]$x) ([int]$y)
    Wait-Until { Find-UiaExact (Get-DinoWindow) $OtherLanguageName } 10 "FAIL the language button (pressed $how at $([int]$x),$([int]$y)) opened no list" | Out-Null
    return "language button pressed $how"
}

Invoke-Check -ResultFile $ResultFile -Body {
    try {
        $notes = @(Start-AppWatch)
        $notes += "display $FullWidth x $FullHeight (ChangeDisplaySettings returned $(Set-ScreenResolution $FullWidth $FullHeight))"
        Initialize-NativeWindow
        $handle = [IntPtr](Get-DinoWindow).Current.NativeWindowHandle
        [NativeWindow]::Restore($handle)
        $size = [NativeWindow]::SizeClient($handle, 0, 0, $WindowWidth, $WindowHeight)
        if ($size[2] -ne $WindowWidth -or $size[3] -ne $WindowHeight) { throw "FAIL the window client area is $($size[2])x$($size[3])" }
        $notes += Set-ThreeStoryLanguages
        Open-StoreTab

        Set-HomeScroll 'StoreAllBooks' 0
        Open-SearchByClick 'StoreSearchHomeOpen' 'the store home'
        $notes += Save-SearchShot '01-open'

        Send-Letters $TitleStart
        Wait-SearchText $TitleStart 'typing a title'
        Wait-Until { $rows = @(Get-StoryRows); $rows.Count -eq 1 -and $rows[0] -match $TitleFound } 10 "FAIL typing '$TitleStart' did not show the one story row of $TitleFound" | Out-Null
        $notes += Save-SearchShot '02-title'

        Invoke-Uia (Wait-VisibleId 'StoreSearchClear' 5 'FAIL no Clear button with text in the field')
        Wait-SearchText '' 'Clear'
        Wait-Note $HintStart 'FAIL Clear left story rows, or no hint line'
        $notes += Save-SearchShot '03-cleared'

        Wait-SearchFocus 'FAIL Clear did not give the field the keyboard focus back'
        Send-Letters $NoBookWord
        Wait-SearchText $NoBookWord 'typing a word no book has'
        Wait-Note $NothingStart "FAIL no '$NothingStart' line, or a story row, for '$NoBookWord'"
        $notes += Save-SearchShot '04-nothing'

        Invoke-Uia (Wait-VisibleId 'StoreSearchClear' 5 'FAIL no Clear button with text in the field')
        Wait-SearchText '' 'Clear before Farsi'
        Wait-SearchFocus 'FAIL Clear did not give the field the keyboard focus back'
        Send-UnicodeText $FarsiText
        Wait-SearchText $FarsiText 'typing Farsi'
        Wait-Note $NothingStart "FAIL no '$NothingStart' line, or a story row, for the Farsi words"
        $notes += Save-SearchShot '05-farsi'

        $notes += Open-LanguageList
        $notes += Save-SearchShot '06-language-list'
        Send-Escape
        Wait-Until { -not (Find-UiaExact (Get-DinoWindow) $OtherLanguageName) } 10 'FAIL the first Esc did not close the language list' | Out-Null
        if (-not (Find-UiaVisibleById (Get-DinoWindow) 'StoreSearchEntry')) { throw 'FAIL the first Esc left the search together with the language list' }
        Wait-SearchText $FarsiText 'after the first Esc'
        $notes += Save-SearchShot '07-esc-list'

        Send-Escape
        Wait-GoneId 'StoreSearchEntry' 10 'FAIL the second Esc did not leave the search'
        Set-HomeScroll 'StoreAllBooks' 0
        Wait-VisibleId 'StoreSearchHomeOpen' 10 'FAIL the store home is not there after Esc left the search' | Out-Null
        $notes += Save-SearchShot '08-esc-home'

        Set-HomeScroll 'StoreAllBooks' 100
        Invoke-Uia (Wait-VisibleId 'StoreAllBooks' 15 'FAIL no All books button on the store home')
        Open-SearchByClick 'StoreSearchAllOpen' 'All books'
        $notes += Save-SearchShot '09-from-all-books'
        Send-Escape
        Wait-GoneId 'StoreSearchEntry' 10 'FAIL Esc did not leave the search opened from All books'
        Wait-VisibleId 'AllBooksBack' 10 'FAIL All books is not there after Esc left the search' | Out-Null

        Assert-AppAlive
        "Windows store search: $($notes -join '; ')"
    } catch {
        $failure = $_.Exception.Message
        try {
            Save-Screen (Join-Path $ResultsDir 'store-search-failed.png') | Out-Null
            $failure += ' | UI: ' + ((Get-VisibleNames (Get-DinoWindow) 60) -join ' / ')
            $failure += ' | automation ids: ' + ((Get-SeenAutomationIds) -join ', ')
        } catch { $failure += " | no picture or names of the window: $($_.Exception.Message)" }
        throw $failure
    }
}
