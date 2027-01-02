# Helpers for the check scripts. They run inside the VM, in the signed-in user's desktop session, under Windows
# PowerShell 5.1. Each check dot-sources this file and ends with Invoke-Check. (Slice 163)

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase
Add-Type -AssemblyName System.Windows.Forms

function Add-Win32Members {
    # Adds a Win32.<Name> class once per session. A second dot-source finds the type already there and skips; a compile error is never hidden (Slice 633 item 10).
    param([Parameter(Mandatory)] [string] $Name, [Parameter(Mandatory)] [string] $MemberDefinition)
    if (-not ("Win32.$Name" -as [type])) { Add-Type -Namespace Win32 -Name $Name -MemberDefinition $MemberDefinition }
}

$script:AutomationElement = [System.Windows.Automation.AutomationElement]
$script:TreeScope = [System.Windows.Automation.TreeScope]

# Slice 780: one UI Automation search can answer badly once while WinUI rebuilds its tree (Slice 531 met it first, then dino-store). Every tree search here goes through Invoke-UiaSearch.
$script:UiaRetries = 0   # searches run again after a throw, told in a check's message
$script:UiaRetryGuard = $null   # optional: run after a failed search, before the retry; a check sets it to throw at once when its app is dead

function Invoke-UiaSearch {
    # Runs $Search (a search and the reading of what it found). Only a throw is tried again, after a short pause, for up to $LimitMs in all; then the error is thrown on with how long it tried
    # (the first error stays the inner exception). An empty result is an answer. The limit is time, so a search that holds another one does not multiply the wait.
    param([Parameter(Mandatory)] [scriptblock] $Search, [string] $What = 'an element', [int] $LimitMs = 5000, [int] $PauseMs = 400)
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $tries = 0
    while ($true) {
        $tries++
        try { return (& $Search) }
        catch {
            $failed = $_.Exception
            if ($script:UiaRetryGuard) { $null = & $script:UiaRetryGuard }
            if ($watch.ElapsedMilliseconds + $PauseMs -ge $LimitMs) {
                $spent = [math]::Round($watch.Elapsed.TotalSeconds, 1)
                throw (New-Object System.Exception("$($failed.Message) (UI Automation search for $What still failing after $spent s, tries: $tries)", $failed))
            }
            $script:UiaRetries++
            Write-Host "UIA search for $What failed (try $tries): $($failed.Message); retrying"
            Start-Sleep -Milliseconds $PauseMs
        }
    }
}

Add-Win32Members -Name Mouse -MemberDefinition '[DllImport("user32.dll")] public static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);'

Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class NativeKeys {
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  public const uint KeyUp = 2;
  public static void Chord(params byte[] keys) {
    foreach (byte k in keys) keybd_event(k, 0, 0, UIntPtr.Zero);
    System.Threading.Thread.Sleep(150);
    for (int i = keys.Length - 1; i >= 0; i--) keybd_event(keys[i], 0, KeyUp, UIntPtr.Zero);
  }
}
'@

function Invoke-Check {
    # Runs the body; whatever it returns as a string is the pass message, any throw is a failure. Writes the result file.
    param([Parameter(Mandatory)] [string] $ResultFile, [Parameter(Mandatory)] [scriptblock] $Body)
    $result = @{ pass = $false; message = '' }
    try {
        $result.message = [string](& $Body)
        $result.pass = $true
    } catch {
        $result.message = $_.Exception.Message
    }
    # Write under a temp name and rename, so the runner never reads a half-written file.
    ($result | ConvertTo-Json -Compress) | Set-Content -Path "$ResultFile.tmp" -Encoding UTF8
    Move-Item -Path "$ResultFile.tmp" -Destination $ResultFile -Force
}

function Get-InstalledPackage {
    param([string] $Name)
    $pkg = Get-AppxPackage -Name $Name
    if (-not $pkg) { throw "Package $Name is not installed." }
    return $pkg
}

function Start-PackagedApp {
    param($Package)
    $manifest = Get-AppxPackageManifest -Package $Package
    $appId = @($manifest.Package.Applications.Application)[0].Id
    Start-Process "shell:AppsFolder\$($Package.PackageFamilyName)!$appId"
}

function Wait-Until {
    param([Parameter(Mandatory)] [scriptblock] $Condition, [int] $TimeoutSec = 30, [string] $Failure = 'condition not met')
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ((Get-Date) -lt $deadline) {
        $value = & $Condition
        if ($value) { return $value }
        Start-Sleep -Milliseconds 500
    }
    throw "$Failure (waited $TimeoutSec s)"
}

function Get-RtstLogText {
    # The Serilog system log and the input log under the package's TempState\logs folder.
    param($Package)
    $dir = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\TempState\logs"
    if (-not (Test-Path $dir)) { return '' }
    $text = Get-ChildItem $dir -Filter *.log -ErrorAction SilentlyContinue | ForEach-Object {
        try { [IO.File]::ReadAllText($_.FullName) } catch { '' }
    }
    return ($text -join "`n")
}

function Find-UiaByName {
    # Finds a descendant by Name (case-insensitive): an exact match wins, else the first partial match; optional control type name such as 'Button'.
    # ToolTip popups and everything inside one are skipped: a button's tooltip carries its name too ("Next page (Right arrow)", with a child Text of the same name) and comes first in the tree.
    param($Root = $script:AutomationElement::RootElement, [Parameter(Mandatory)] [string] $Name, [string] $ControlType)
    $partial = $null
    $all = Invoke-UiaSearch -What "'$Name'" { $Root.FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition) }
    foreach ($e in $all) {
        # An element that vanished mid-read (a tooltip closing, ElementNotAvailableException or any COM error) is skipped, never a throw.
        try {
            $n = $e.Current.Name
            if (-not $n -or $n.IndexOf($Name, [StringComparison]::OrdinalIgnoreCase) -lt 0) { continue }
            if ($ControlType -and $e.Current.ControlType.ProgrammaticName -ne "ControlType.$ControlType") { continue }
            if (Test-InsideToolTip $e) { continue }
            if ($n.Equals($Name, [StringComparison]::OrdinalIgnoreCase)) { return $e }
            if (-not $partial) { $partial = $e }
        } catch { continue }
    }
    return $partial
}

function Test-InsideToolTip {
    # True for a ToolTip element or one whose UIA parent is a ToolTip (its text child).
    # An element that vanished while being read counts as a tooltip (skipped by the caller), never a throw.
    param($Element)
    try {
        if ($Element.Current.ControlType.ProgrammaticName -eq 'ControlType.ToolTip') { return $true }
        $parent = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetParent($Element)
        return ($null -ne $parent) -and $parent.Current.ControlType.ProgrammaticName -eq 'ControlType.ToolTip'
    } catch { return $true }
}

function Invoke-Uia {
    param($Element)
    if (-not $Element) { throw 'Invoke-Uia: element not found (the UIA lookup returned nothing).' }
    $pattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) { $pattern.Invoke(); return }
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) { $pattern.Toggle(); return }
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$pattern)) { $pattern.Select(); return }
    $rect = $Element.Current.BoundingRectangle
    if ($rect.IsEmpty) { throw "Element '$($Element.Current.Name)' has no pattern and no bounds." }
    [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point([int]($rect.X + $rect.Width / 2), [int]($rect.Y + $rect.Height / 2))
    Start-Sleep -Milliseconds 200
    [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

Add-Win32Members -Name ForePid -MemberDefinition '[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);'

function Test-AppInFront {
    # True when the window in front belongs to a process of the given executable base name and that process answers (a hung window is not "in front" for a check). The Start menu, a flyout or no window in front is false.
    param([Parameter(Mandatory)] [string] $ProcessName)
    $pidOut = [uint32]0
    [Win32.ForePid]::GetWindowThreadProcessId([Win32.ForePid]::GetForegroundWindow(), [ref]$pidOut) | Out-Null
    return [bool](Get-Process -Id $pidOut -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq $ProcessName -and $_.Responding })
}

function Get-AppWindows {
    # Top-level UIA windows owned by the processes of the given executable base name.
    param([Parameter(Mandatory)] [string] $ProcessName)
    $ids = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | ForEach-Object Id)
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window)
    return @(Invoke-UiaSearch -What "the windows of $ProcessName" {
        $script:AutomationElement::RootElement.FindAll($script:TreeScope::Children, $cond) | Where-Object { $ids -contains $_.Current.ProcessId }
    })
}

Add-Win32Members -Name Windows -MemberDefinition '[DllImport("user32.dll")] public static extern IntPtr FindWindow(string cls, string title);'

function Get-TaskbarElement {
    # AutomationElement.RootElement does not list the taskbar as a child, so go through its window handle.
    $handle = [Win32.Windows]::FindWindow('Shell_TrayWnd', $null)
    if ($handle -eq [IntPtr]::Zero) { throw 'No taskbar (Shell_TrayWnd) in this session.' }
    return $script:AutomationElement::FromHandle($handle)
}

function Save-Screen {
    param([Parameter(Mandatory)] [string] $Path)
    Add-Type -AssemblyName System.Drawing
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try { $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size); $bmp.Save($Path) } finally { $g.Dispose(); $bmp.Dispose() }
}

function Set-TrayIconPromoted {
    # Win11 hides a new tray icon in the overflow flyout; promoting it puts it on the taskbar where it can be seen and clicked.
    param([Parameter(Mandatory)] [string] $ExeName)
    $entries = @(Get-ChildItem 'HKCU:\Control Panel\NotifyIconSettings' -ErrorAction SilentlyContinue | Where-Object { (Get-ItemProperty $_.PSPath).ExecutablePath -like "*$ExeName" })
    if (-not $entries.Count) { throw "Windows has no tray-icon entry for $ExeName (the app never registered its icon)." }
    $entries | ForEach-Object { Set-ItemProperty $_.PSPath -Name IsPromoted -Value 1 -Type DWord }
}

function Find-TrayIconCenter {
    # The taskbar is not visible to UI Automation in this VM, so look for the icon's own blue (#2556A8) in the tray strip.
    # Returns @{X;Y} or $null. The VM is frozen at its checkpoint, so the strip holds the same few icons every run.
    $shot = Join-Path $env:TEMP 'rtst-tray.png'
    Save-Screen $shot
    $bmp = [System.Drawing.Bitmap]::FromFile($shot)
    try {
        $h = $bmp.Height; $w = $bmp.Width
        $xs = @(); $ys = @()
        for ($x = $w - 300; $x -lt $w; $x++) {
            for ($y = $h - 46; $y -lt $h - 8; $y++) {
                $c = $bmp.GetPixel($x, $y)
                if ($c.R -lt 70 -and $c.G -ge 60 -and $c.G -le 115 -and $c.B -ge 140 -and $c.B -le 190) { $xs += $x; $ys += $y }
            }
        }
        if ($xs.Count -lt 10) { return $null }
        return @{ X = [int](($xs | Measure-Object -Average).Average); Y = [int](($ys | Measure-Object -Average).Average) }
    } finally { $bmp.Dispose(); Remove-Item $shot -ErrorAction SilentlyContinue }
}

function Click-Screen {
    param([int] $X, [int] $Y)
    [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point($X, $Y)
    Start-Sleep -Milliseconds 300
    [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero)
}

function Move-MouseTo {
    # A real pointer move (mouse_event MOUSEEVENTF_MOVE | ABSOLUTE | VIRTUALDESK); setting Cursor.Position alone raises no WinUI pointer move in the VM (Slice 235, Slice 269).
    param([int] $X, [int] $Y)
    $screen = [System.Windows.Forms.SystemInformation]::VirtualScreen
    $ax = [uint32][Math]::Round(($X - $screen.Left) * 65535.0 / [Math]::Max(1, $screen.Width - 1))
    $ay = [uint32][Math]::Round(($Y - $screen.Top) * 65535.0 / [Math]::Max(1, $screen.Height - 1))
    [Win32.Mouse]::mouse_event(0x8001 -bor 0x4000, $ax, $ay, 0, [UIntPtr]::Zero)
}

function Find-UiaById {
    param([Parameter(Mandatory)] $Root, [Parameter(Mandatory)] [string] $Id)
    return Invoke-UiaSearch -What "element $Id" { $Root.FindFirst($script:TreeScope::Descendants, (New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, $Id))) }
}

function Find-UiaExact {
    # Finds a visible descendant whose Name is exactly $Name (case-sensitive), optionally of one control type such as 'Button'.
    # The match runs inside UIA (a Name condition), so a poll does not walk the whole tree in PowerShell.
    param([Parameter(Mandatory)] $Root, [Parameter(Mandatory)] [string] $Name, [string] $ControlType)
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::NameProperty, $Name)
    return Invoke-UiaSearch -What "'$Name'" {
        foreach ($e in $Root.FindAll($script:TreeScope::Descendants, $cond)) {
            if ($e.Current.BoundingRectangle.IsEmpty) { continue }
            if (-not $ControlType -or $e.Current.ControlType.ProgrammaticName -eq "ControlType.$ControlType") { return $e }
        }
        return $null
    }
}

function Find-UiaVisibleById {
    param([Parameter(Mandatory)] $Root, [Parameter(Mandatory)] [string] $Id)
    $e = Find-UiaById $Root $Id
    if ($e -and -not $e.Current.BoundingRectangle.IsEmpty) { return $e }
    return $null
}

function Assert-NoNotificationsStep {
    # Slice 701 part E: Windows has no push, so setup has five steps (Slice 826 part F: the lock step is the fifth) and the question about new books is never asked.
    param([Parameter(Mandatory)] $Root)
    if (Find-UiaById $Root 'NotifyAskYes') { throw 'FAIL the notifications step shows on Windows (it has no push: setup is five steps)' }
}

function Complete-SetupLockStep {
    # Slice 826 part F (board SetupLock): the lock step that follows the voice step. The VM has no Windows Hello, so the face card is out; the passcode switch is turned off (nothing is asked) and Continue saves the hold and the sum.
    # $Window is a script block that returns the Dino window. Waits for the step, says "Step 5 of 5", and returns once Continue is pressed.
    param([Parameter(Mandatory)] [scriptblock] $Window, [int] $TimeoutSec = 30, [string] $ShotPath = '')
    Wait-Until { Find-UiaVisibleById (& $Window) 'OnboardingLockContinue' } $TimeoutSec 'FAIL the lock step (How do you want to unlock Dino?) did not show after the voice step' | Out-Null
    if (-not (Find-UiaExact (& $Window) 'Step 5 of 5')) { throw "FAIL the lock step's bar does not read 'Step 5 of 5'" }
    foreach ($id in 'LockWaysSwitch_passcode', 'LockWaysSwitch_sum') { Wait-Until { Find-UiaById (& $Window) $id } 10 "FAIL the lock step has no $id switch" | Out-Null }   # a card is a Border, which UI Automation does not expose
    if ($ShotPath) { Save-WindowScreenshot -Window (& $Window) -Path $ShotPath }
    $face = Find-UiaVisibleById (& $Window) 'LockWaysSwitch_face'
    if ($face) { Invoke-Uia $face; Start-Sleep -Milliseconds 500 }   # fixed-wait: the switch settles; a PC with Windows Hello shows the card, and face goes off first so the hold and the sum is the last way left
    $passcode = Wait-Until { Find-UiaVisibleById (& $Window) 'LockWaysSwitch_passcode' } 10 'FAIL the lock step has no passcode switch'
    Invoke-Uia $passcode
    Start-Sleep -Milliseconds 500   # fixed-wait: the switch settles before Continue
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (& $Window) 'OnboardingLockContinue' } 10 'FAIL the lock step has no Continue')
}

# Slice 701 part E: the two-stop tour on Windows (boards win_T1 and win_T2). Its title is the one element every step has (AutomationId TourTitle); the ringed controls keep their own ids.
$script:TourT1Title = 'Start with a free book'
$script:TourT2Title = 'More on every book'

function Set-TourMode {
    # The test package's way to the tour hook (FullShelfRequest.TourFileName): done, reset or step1 to step5. Returns once the app took the file.
    param([Parameter(Mandatory)] $Package, [Parameter(Mandatory)] [string] $Mode)
    $file = Join-Path (Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState") 'tour.request'
    Set-Content -Path $file -Value $Mode
    Wait-Until { -not (Test-Path $file) } 10 "FAIL the app did not take the tour request '$Mode'" | Out-Null
}

function Wait-TourTitle {
    # The pop-up of a step is up when its title is on screen with these words; returns the title element.
    param([Parameter(Mandatory)] [scriptblock] $Window, [Parameter(Mandatory)] [string] $Title, [int] $Seconds = 20)
    return Wait-Until { $t = Find-UiaVisibleById (& $Window) 'TourTitle'; if ($t -and $t.Current.Name -ceq $Title) { $t } } $Seconds "FAIL the tour does not show '$Title'"
}

function Wait-NoTour {
    param([Parameter(Mandatory)] [scriptblock] $Window)
    Wait-Until { -not (Find-UiaVisibleById (& $Window) 'TourTitle') } 15 'FAIL the tour is still on screen' | Out-Null
}

function Assert-TourUnder {
    # Boards win_T1 and win_T2: the pop-up is under what it speaks of, and starts left of its right edge.
    param([Parameter(Mandatory)] $Title, [Parameter(Mandatory)] $Target)
    $t = $Title.Current.BoundingRectangle; $o = $Target.Current.BoundingRectangle
    if ($t.Top -lt $o.Bottom) { throw "FAIL the pop-up '$($Title.Current.Name)' (top $([int]$t.Top)) covers its target, which ends at $([int]$o.Bottom)" }
    if ($t.Left -gt $o.Right) { throw "FAIL the pop-up '$($Title.Current.Name)' starts at $([int]$t.Left), past its target's right edge $([int]$o.Right)" }
}

function Find-FirstTileMore {
    # Slice 420: the dots button (AutomationId TileMore) of the first visible book, in reading order. A tap on a cover reads the book (Slice 418 decision 6); a book's sheet opens from this button, shown only while the shelf is unlocked.
    param([Parameter(Mandatory)] $Root)
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:AutomationElement::AutomationIdProperty, 'TileMore')
    return Invoke-UiaSearch -What "the books' dots buttons" {
        $dots = foreach ($e in $Root.FindAll($script:TreeScope::Descendants, $cond)) { if (-not $e.Current.BoundingRectangle.IsEmpty) { $e } }
        @($dots | Sort-Object { [int]($_.Current.BoundingRectangle.Y / 20) }, { $_.Current.BoundingRectangle.X })[0]
    }
}

# Slice 418: there is one shelf, and the lock (AutomationId GalleryLock: the rail's lock row, or the bar's lock) is on it always. Its screen-reader name says the state (AppResources Lock_LockedA11y / Lock_UnlockedA11y).
# The countdown chip (LockChip) cannot say it: the Windows Store tab hides the chip while the corner is unlocked (GalleryPage ShowChip).
$script:LockedLockName = 'Locked. Tap to unlock.'
$script:UnlockedLockName = 'Unlocked. Tap to lock.'

function Find-ShelfLock {
    # The lock when it shows and reads $Name, else nothing.
    param([Parameter(Mandatory)] $Root, [Parameter(Mandatory)] [string] $Name)
    $lock = Find-UiaVisibleById $Root 'GalleryLock'
    if ($lock -and $lock.Current.Name -ceq $Name) { return $lock }
    return $null
}

function Test-LockedShelfShown {
    param([Parameter(Mandatory)] $Root)
    return [bool](Find-ShelfLock $Root $script:LockedLockName)
}

function Test-UnlockedCornerShown {
    param([Parameter(Mandatory)] $Root)
    return [bool](Find-ShelfLock $Root $script:UnlockedLockName)
}

function Enter-KidsShelf {
    # Slice 418: a check that starts from the locked shelf taps the lock when the corner is unlocked: a tap on the lock locks at once. Does nothing when it is locked already.
    if (-not (Get-AppWindows 'DinoReader.App')) { throw 'FAIL Enter-KidsShelf: Dino Reader has no window (not running, or closed)' }
    $window = { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 }
    $w = & $window
    $lock = Find-ShelfLock $w $script:UnlockedLockName
    if (-not $lock) {
        if (-not (Find-UiaVisibleById $w 'LockChip') -or (Test-LockedShelfShown $w)) { return }
        # One look can find the lock reading neither state: look again before failing.
        try {
            $lock = Wait-Until { try { $now = & $window; if ($now) { $e = Find-UiaVisibleById $now 'GalleryLock'; if ($e -and $e.Current.Name -cin $script:LockedLockName, $script:UnlockedLockName) { $e } } } catch { $null = $_ } } 10 'FAIL Enter-KidsShelf: the countdown chip shows but the lock (GalleryLock) reads neither locked nor unlocked'
        } catch {
            $failure = $_.Exception.Message
            $seen = try {
                $now = & $window
                $e = if ($now) { Find-UiaVisibleById $now 'GalleryLock' }
                if ($e) { "GalleryLock is on screen, named '$($e.Current.Name)'" } else { 'GalleryLock is not on screen' }
            } catch { 'GalleryLock could not be read' }
            throw "${failure}: $seen"
        }
        if ($lock.Current.Name -ceq $script:LockedLockName) { return }
    }
    Invoke-Uia $lock
    $null = Wait-Until { $now = & $window; $now -and (Test-LockedShelfShown $now) } 15 'FAIL a tap on the lock did not lock the shelf'   # Wait-Until throws when the time runs out, so a stuck unlocked shelf fails the check here
}

function Get-ConsentDialogAbove {
    # The Shell_SystemDialog window above an element (RawViewWalker), or $null: the system microphone prompt is not under the UIA root, only reachable as the focused element (tools/desktop-vm/CLAUDE.md, dino-record).
    param($Element)
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $node = $Element
    for ($depth = 0; $node -and $depth -lt 12; $depth++) {
        if ($node.Current.ClassName -eq 'Shell_SystemDialog') { return $node }
        $node = $walker.GetParent($node)
    }
    return $null
}

function Find-ConsentButtonFocused {
    # The focused Button of the microphone consent prompt (a Button outside the app's process under a Shell_SystemDialog), or $null while the focus is anywhere else.
    param([Parameter(Mandatory)] [int] $AppProcessId)
    try {
        $focused = $script:AutomationElement::FocusedElement
        if (-not $focused -or $focused.Current.ControlType -ne [System.Windows.Automation.ControlType]::Button) { return $null }
        if ($focused.Current.ProcessId -eq $AppProcessId) { return $null }
        if (Get-ConsentDialogAbove $focused) { return $focused }
    } catch { $null = $_ }   # no-fallback: a focus read that fails this poll is "no prompt yet"; the caller polls again
    return $null
}

function Get-ConsentDialogButtons {
    # The dialog's buttons, walked with RawViewWalker (FindAll on the dialog returns nothing; at most 200 nodes).
    param($Dialog)
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
    $buttons = @(); $queue = New-Object System.Collections.Queue; $queue.Enqueue($Dialog); $seen = 0
    while ($queue.Count -gt 0 -and $seen -lt 200) {
        $node = $queue.Dequeue(); $seen++
        if ($node.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button) { $buttons += $node }
        for ($child = $walker.GetFirstChild($node); $child; $child = $walker.GetNextSibling($child)) { $queue.Enqueue($child) }
    }
    return $buttons
}

function Answer-MicConsentPrompt {
    # Answers the first-use Windows microphone prompt with its Allow ("Yes", "Allow") or Deny ("No", "Don't allow", "Deny", "Block") button (the VM runs in English). Polls up to $Seconds (short: the prompt opens right after the key press,
    # and a run with no prompt must not wait long); returns a note naming the path taken, also when no prompt appeared (consent already decided). A prompt with no matching button throws with the buttons it saw.
    param([Parameter(Mandatory)] [int] $AppProcessId, [Parameter(Mandatory)] [ValidateSet('Allow', 'Deny')] [string] $Choice, [int] $Seconds = 6, [scriptblock] $NoPromptNeeded)
    # Only "No" is seen on a real run; the Allow names (Yes, Allow ...) are a guess no run has proven (a wrong guess throws naming the buttons seen).
    $buttonPattern = if ($Choice -eq 'Allow') { '^(Yes|Allow|Allow once|Allow this time)$' } else { '^(No|Don.t allow|Deny|Block)$' }
    $script:ConsentPrompt = $null
    # $NoPromptNeeded (optional): a condition that shows the app got past the prompt (recording started); the wait ends at once when it is true, so a slow prompt is not missed and a run with no prompt does not wait the full time.
    try { Wait-Until { $script:ConsentPrompt = Find-ConsentButtonFocused $AppProcessId; [bool]$script:ConsentPrompt -or ($NoPromptNeeded -and (& $NoPromptNeeded)) } $Seconds 'the microphone consent prompt' | Out-Null } catch { $null = $_ }
    $prompt = $script:ConsentPrompt
    if (-not $prompt) { return "no microphone consent prompt appeared in $Seconds s (consent already decided)" }
    $dialog = Get-ConsentDialogAbove $prompt
    $buttons = if ($dialog) { @(Get-ConsentDialogButtons $dialog) } else { @() }
    $button = if ($prompt.Current.Name -match $buttonPattern) { $prompt } else { $buttons | Where-Object { $_.Current.Name -match $buttonPattern } | Select-Object -First 1 }
    $names = @($buttons | ForEach-Object { $_.Current.Name } | Where-Object { $_ })
    if (-not $button) { throw "FAIL the microphone consent prompt showed no $Choice button (Name matching $buttonPattern); focused: '$($prompt.Current.Name)'; buttons seen: $($names -join ' / ')" }
    $clicked = $button.Current.Name
    Invoke-Uia $button
    Start-Sleep -Milliseconds 800   # fixed-wait: the prompt closes and focus returns to the app
    return "microphone consent prompt answered $Choice through '$clicked' (buttons seen: $($names -join ' / '))"
}

function Get-VisibleNames {
    # "Type:Name" of the first $Max named, visible elements: the UI dump a failing check appends to its message.
    param([Parameter(Mandatory)] $Root, [int] $Max = 40)
    return @(Invoke-UiaSearch -What 'the visible names' {
        $names = foreach ($e in $Root.FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            if ($e.Current.Name -and -not $e.Current.BoundingRectangle.IsEmpty) { $e.Current.ControlType.ProgrammaticName.Substring(12) + ':' + $e.Current.Name }
        }
        $names | Select-Object -First $Max
    })
}

function Invoke-PressAndHold {
    # Presses the left mouse button on the element's centre and holds it for $HoldMs (default 3500), nudging the pointer by
    # one pixel every 250 ms so the app keeps seeing pointer moves. Used for Dino's real grown-up gate (hold 1 s, no bypass; the script holds longer on purpose).
    param([Parameter(Mandatory)] $Element, [int] $HoldMs = 3500)
    $r = $Element.Current.BoundingRectangle
    if ($r.IsEmpty) { throw "Invoke-PressAndHold: '$($Element.Current.Name)' has no bounds." }
    $cx = [int]($r.X + $r.Width / 2); $cy = [int]($r.Y + $r.Height / 2)
    [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point($cx, $cy)
    Start-Sleep -Milliseconds 300
    [Win32.Mouse]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero)
    try {
        $steps = [int][Math]::Ceiling($HoldMs / 250)
        foreach ($i in 1..$steps) { Start-Sleep -Milliseconds 250; [System.Windows.Forms.Cursor]::Position = New-Object System.Drawing.Point(($cx + ($i % 2)), $cy) }
    } finally { [Win32.Mouse]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero) }
}

function Get-GateHoldResetCount {
    # Lines in the app's window-trace.log saying a gate hold was reset while still holding (GatePage.ResetHold).
    param([string] $PackageName)
    $pkg = Get-AppxPackage -Name $PackageName
    if (-not $pkg) { return 0 }
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($pkg.PackageFamilyName)\LocalState\window-trace.log"
    if (-not (Test-Path $path)) { return 0 }
    return @(Get-Content -Path $path | Where-Object { $_ -match 'gate hold reset while holding' }).Count
}

# The gate's question in English (Slice 803): the label's UIA name is the sentence (Gate_Question in Resources/Strings/Features/Gate.resx), its text the sum. The VM runs a Release build, which has no hook that answers, so a check reads the question like a grown-up does.
function Get-GateAnswerOf {
    # "What is 27 plus 48?" or the shown "27 + 48 = ?" (no-break spaces, which \s matches) -> 75; any other text -> nothing.
    param([AllowEmptyString()] [AllowNull()] [string] $Text)
    if ($Text -notmatch 'What is ([0-9]+) plus ([0-9]+)\?' -and $Text -notmatch '([0-9]+)\s\+\s([0-9]+)\s=\s\?') { return $null }
    return [int]$Matches[1] + [int]$Matches[2]
}

function Find-GateAnswer {
    # The right answer of the question on screen, or nothing when no question shows.
    $window = Get-DinoWindow
    return Invoke-UiaSearch -What 'the gate question' {
        foreach ($e in $window.FindAll($script:TreeScope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
            $answer = Get-GateAnswerOf $e.Current.Name
            if ($answer) { return $answer }
        }
        return $null
    }
}

function Send-GateAnswer {
    # Presses the answer on the gate's number pad, digit by digit, then OK.
    param([Parameter(Mandatory)] [string] $Answer)
    foreach ($ch in $Answer.ToCharArray()) {
        Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) ([string]$ch) 'Button' } 5 "FAIL no number pad key $ch on the gate")
        Start-Sleep -Milliseconds 300   # fixed-wait: one key press at a time on the number pad
    }
    Invoke-Uia (Wait-Until { Find-UiaExact (Get-DinoWindow) 'OK' 'Button' } 5 'FAIL no OK key on the gate')
}

function Invoke-GateHold {
    # Holds Dino's grown-up gate ring and returns the right answer of the question it then shows (Send-GateAnswer types it). The VM's synthetic mouse sometimes delivers a release ~7 ms after the press
    # while the button is still held (Slice 325), so when no question appears the hold is repeated, up to $MaxAttempts times in all; only then it throws.
    param(
        [Parameter(Mandatory)] [scriptblock] $FindRing,
        [Parameter(Mandatory)] [string] $PackageName,
        [int] $HoldMs = 3500,
        [int] $MaxAttempts = 3,
        [int] $QuestionTimeoutSec = 10
    )
    foreach ($attempt in 1..$MaxAttempts) {
        $resetsBefore = Get-GateHoldResetCount $PackageName
        Invoke-PressAndHold (& $FindRing) $HoldMs
        try { return (Wait-Until { Find-GateAnswer } $QuestionTimeoutSec 'gate question not shown') } catch { Write-Verbose $_.Exception.Message }
        if ($attempt -eq $MaxAttempts) { break }
        $confirmed = if ((Get-GateHoldResetCount $PackageName) -gt $resetsBefore) { ' (window-trace.log shows "gate hold reset while holding")' } else { '' }
        Write-Host "gate hold retried: the VM delivered an early release (attempt $($attempt + 1))$confirmed"
    }
    throw "FAIL the gate question did not appear after the hold ($MaxAttempts attempts)"
}

function Initialize-NativeDisplay {
    # Compiled on first use only, so checks that never change the resolution pay nothing; a compile error is thrown, not swallowed.
    if ('NativeDisplay' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class NativeDisplay {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
  public struct DEVMODE {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
    public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
    public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
    public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
    public short dmLogPixels; public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
    public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
  }
  [DllImport("user32.dll", CharSet = CharSet.Ansi)] public static extern int EnumDisplaySettings(string dev, int mode, ref DEVMODE dm);
  [DllImport("user32.dll", CharSet = CharSet.Ansi)] public static extern int ChangeDisplaySettings(ref DEVMODE dm, int flags);
  public static int Set(int w, int h) {
    DEVMODE dm = new DEVMODE(); dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
    if (EnumDisplaySettings(null, -1, ref dm) == 0) return -100;
    dm.dmPelsWidth = w; dm.dmPelsHeight = h; dm.dmFields = 0x80000 | 0x100000;
    return ChangeDisplaySettings(ref dm, 0);
  }
}
'@
}

function Set-ScreenResolution {
    # Sets the primary display to $Width x $Height (the harness resets the guest to 1024x768); throws when Windows refuses it.
    param([int] $Width = 1920, [int] $Height = 1080)
    Initialize-NativeDisplay
    $code = [NativeDisplay]::Set($Width, $Height)
    if ($code -ne 0) { throw "Windows refused ${Width}x${Height} (ChangeDisplaySettings returned $code)." }
    Start-Sleep -Seconds 2
    return $code   # always 0 here (a non-zero code threw above); the caller prints it
}

function Initialize-NativeWindow {
    # Slice 434: Win32 window sizing, compiled on first use only.
    if ('NativeWindow' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class NativeWindow {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
  [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
  public static uint Dpi(IntPtr h) { return GetDpiForWindow(h); }   // 96 = 100% scale
  public static void Restore(IntPtr h) { ShowWindow(h, 9); }
  // x, y, width, height of the client area, on the screen.
  public static int[] Client(IntPtr h) {
    RECT c; GetClientRect(h, out c); POINT p = new POINT(); ClientToScreen(h, ref p);
    return new int[] { p.X, p.Y, c.R - c.L, c.B - c.T };
  }
  // Moves the window to (x, y) and gives its CLIENT area the size w x hgt (the frame is whatever Windows adds); returns the client area reached.
  public static int[] SizeClient(IntPtr h, int x, int y, int w, int hgt) {
    for (int i = 0; i < 4; i++) {
      RECT win; GetWindowRect(h, out win); int[] cl = Client(h);
      int frameW = (win.R - win.L) - cl[2], frameH = (win.B - win.T) - cl[3];
      SetWindowPos(h, IntPtr.Zero, x, y, w + frameW, hgt + frameH, 0x4 | 0x10);   // SWP_NOZORDER | SWP_NOACTIVATE
      System.Threading.Thread.Sleep(400);
      int[] now = Client(h);
      if (now[2] == w && now[3] == hgt) return now;
    }
    return Client(h);
  }
}
'@
}

function Save-ClientScreenshot {
    # Slice 434: only the window's client area (never the desktop) as a PNG; throws unless it is exactly $Width x $Height. The window must be on top and fully on screen. Returns "<w>x<h>".
    param([Parameter(Mandatory)] $Window, [Parameter(Mandatory)] [string] $Path, [int] $Width = 1920, [int] $Height = 1080)
    Initialize-NativeWindow
    Add-Type -AssemblyName System.Drawing
    $c = [NativeWindow]::Client([IntPtr]$Window.Current.NativeWindowHandle)
    if ($c[2] -ne $Width -or $c[3] -ne $Height) { throw "FAIL the window client area is $($c[2])x$($c[3]), not ${Width}x${Height}" }
    $bmp = New-Object System.Drawing.Bitmap $Width, $Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try { $g.CopyFromScreen($c[0], $c[1], 0, 0, $bmp.Size); $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png) } finally { $g.Dispose(); $bmp.Dispose() }
    return "$($bmp.Width)x$($bmp.Height)"
}

function Save-WindowScreenshot {
    # Saves only the given UIA window's rectangle as a PNG (the window must be fully on screen and not covered).
    param([Parameter(Mandatory)] $Window, [Parameter(Mandatory)] [string] $Path)
    Add-Type -AssemblyName System.Drawing
    $r = $Window.Current.BoundingRectangle
    if ($r.IsEmpty) { throw 'Save-WindowScreenshot: the window has no bounds.' }
    $bmp = New-Object System.Drawing.Bitmap ([int]$r.Width), ([int]$r.Height)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.CopyFromScreen([int]$r.X, [int]$r.Y, 0, 0, $bmp.Size)
        $bmp.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $g.Dispose(); $bmp.Dispose() }
}
