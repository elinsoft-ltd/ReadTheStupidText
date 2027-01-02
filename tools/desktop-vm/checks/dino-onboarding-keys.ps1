# order: first in the Dino list (Invoke-DesktopTest.ps1 $Apps), so it has no `# after:` header; dino-onboarding declares `# after: dino-onboarding-keys`. On a guest whose first run is already done it throws at once ("first run already done, key walk not run").
# The Windows keys of the first run (Slice 701 parts A and B). It runs FIRST in the Dino list (before dino-launch) because it needs the fresh app.
# Steps: language page: a press on English saves it and moves on (no Continue) -> the story languages: Space ticks the focused row, Esc does nothing (setup never goes back), Enter is Continue -> the listen step, from the page inside the
# app: Space presses the focused flag, a held Enter is Continue and does not press Record -> the voice step: Enter is Record; a refused microphone, Stop or Skip ends it -> the shelf is empty, so setup ends in the Store, unlocked (the rail's lock row reads unlocked).
# Slice 701 part E (boards win_O1 to win_O5): on each of the four steps the logo or the picture is on the left and the step on the right half, the listen step says its sentence and three rows, and the notifications step never comes.
# Slice 701 part E (board win_T1): setup ends in the Store with the tour's first step on it: the pop-up is under the Free books row, Esc does nothing to it and the corner stays unlocked. The check leaves it so: dino-onboarding walks the two stops,
# dino-onboarding-skip sets the tour done.
# Keys are real key events (keybd_event) sent to the focused window; each is proved by what the page shows, or by the app's "Dino keyboard: ... used" line in window-trace.log.
# Screenshots go to <results>\onboarding-wn1.png (the language page), -wn2.png (the story languages), -wn3.png (listen), -wn4.png (voice) and onboarding-store.png (the Store setup ends in). The check leaves the app in the unlocked Store: dino-onboarding.ps1 goes on from there.
# The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$TraceFileName = 'window-trace.log'
$VkSpace = 0x20; $VkEnter = 0x0D; $VkEscape = 0x1B
$KeyUp = 2
$StepCount = 5   # Windows has no push, so the notifications step is not counted (OnboardingFlow; Slice 826 part F added the lock step)
$NoEffectWaitMs = 1500
$script:Notes = [System.Collections.Generic.List[string]]::new()   # the harness collects only the string Invoke-Check's body returns (Write-Host goes nowhere), so notes ride on the pass message

function Get-DinoWindow {
    $w = Get-AppWindows 'DinoReader.App' | Select-Object -First 1
    if (-not $w) { throw 'Dino Reader is not running' }
    return $w
}

function Get-TraceLines {
    param($Package)
    $path = Join-Path $env:LOCALAPPDATA "Packages\$($Package.PackageFamilyName)\LocalState\$TraceFileName"
    if (-not (Test-Path $path)) { return @() }
    return @(Get-Content -Path $path)
}

function Focus-DinoWindow {
    $w = Get-DinoWindow
    [NativeKeys]::SetForegroundWindow([IntPtr]$w.Current.NativeWindowHandle) | Out-Null
    try { $w.SetFocus() } catch { }
    Start-Sleep -Milliseconds 400
}

function Press-Key {
    param([byte] $Vk)
    [NativeKeys]::keybd_event($Vk, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 120
    [NativeKeys]::keybd_event($Vk, 0, $KeyUp, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 300
}

function Save-Shot {
    param([string] $Name)
    Save-WindowScreenshot -Window (Get-DinoWindow) -Path (Join-Path (Split-Path $script:ResultPath) $Name)
}

function Assert-StepBar {
    # The bar has no label: its screen-reader text is the element's name.
    param([int] $Step)
    $text = "Step $Step of $StepCount"
    Wait-Until { Find-UiaExact (Get-DinoWindow) $text } 20 "FAIL the step bar did not read '$text'" | Out-Null
}

function Assert-StepSide {
    # Slice 701 part E, boards win_O1 to win_O5: the logo or the picture is on the left, the whole step on the right half of the window (560 wide, or half of a smaller window). The element is the step's own button.
    param([string] $Id)
    $window = (Get-DinoWindow).Current.BoundingRectangle
    $button = (Wait-Until { Find-UiaById (Get-DinoWindow) $Id } 20 "FAIL $Id is not on the page").Current.BoundingRectangle
    $middle = $window.Left + ($window.Width / 2)
    if ($button.Left -lt $middle) { throw "FAIL $Id starts at $([int]$button.Left), left of the window's middle ($([int]$middle)): the step is not beside its picture" }
}

function Assert-Texts {
    param([string] $Step, [string[]] $Texts)
    foreach ($text in $Texts) { Wait-Until { Find-UiaExact (Get-DinoWindow) $text } 10 "FAIL the $Step step does not say '$text'" | Out-Null }
}

function Test-LanguagePage {
    # A press on a language is the whole step: it saves the language and moves on.
    Assert-StepBar 1
    Assert-StepSide 'FirstRunLanguage-en'
    Assert-Texts 'language' @('Dino')   # the name under the logo
    if (Find-UiaByName -Root (Get-DinoWindow) -Name 'Continue') { throw 'FAIL the language page shows a Continue button (a language press moves on by itself)' }
    Save-Shot 'onboarding-wn1.png'
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'FirstRunLanguage-en' } 20 'FAIL the language page has no English button (FirstRunLanguage-en)')
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'OnboardingLanguagesContinue' } 30 'FAIL a press on English did not move on to the story languages' | Out-Null
}

function Test-StoryLanguagesKeys {
    # Space ticks the focused row, Esc does nothing, Enter is Continue.
    Assert-StepBar 2
    Assert-StepSide 'OnboardingLanguagesContinue'
    $row = Wait-Until { Find-UiaById (Get-DinoWindow) 'StoryLanguageRow-sv' } 20 'FAIL the Swedish row is not a focusable button (StoryLanguageRow-sv)'
    Start-Sleep -Seconds 1   # fixed-wait: the flags draw in after the page shows
    Save-Shot 'onboarding-wn2.png'
    Focus-DinoWindow
    $row.SetFocus()
    Start-Sleep -Milliseconds 300
    Press-Key $VkSpace
    Start-Sleep -Milliseconds $NoEffectWaitMs
    $script:Notes.Add('Space pressed on the focused Swedish row')
    Focus-DinoWindow
    Press-Key $VkEscape
    Start-Sleep -Milliseconds $NoEffectWaitMs
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingLanguagesContinue')) { throw 'FAIL Esc left the story languages (setup never goes back)' }
    Focus-DinoWindow
    Press-Key $VkEnter
}

function Assert-KeyUsed {
    # Presses a key and waits for the app's own trace line that says it acted on it.
    param($Package, [byte] $Vk, [string] $KeyName)
    $pattern = "Dino keyboard: $KeyName used"
    $before = @(Get-TraceLines $Package | Where-Object { $_ -match $pattern }).Count
    Focus-DinoWindow
    Press-Key $Vk
    Wait-Until { @(Get-TraceLines $Package | Where-Object { $_ -match $pattern }).Count -gt $before } 10 "FAIL window-trace.log has no new line '$pattern'" | Out-Null
}

function Test-ListenKeys {
    # Slice 701 part B: the page inside the app shows on an empty shelf. Space on the focused Swedish flag reads the page in Swedish (the flag then reads "..., selected"), Esc does nothing, a held Enter is Continue, live from the start.
    # The VM has no sound device, so the read itself is not proved here (the phone flows prove it).
    param($Package)
    Wait-Until { Find-UiaById (Get-DinoWindow) 'OnboardingContinue' } 60 'FAIL Enter on the story languages did not open the listen step (no OnboardingContinue)' | Out-Null
    Assert-StepBar 3
    Wait-Until { Find-UiaExact (Get-DinoWindow) 'Hear Dino read' } 20 'FAIL the listen step has no heading "Hear Dino read"' | Out-Null
    Assert-StepSide 'OnboardingContinue'
    Assert-Texts 'listen' @('Dino reads the story aloud while your child follows along in the pictures.', 'Follow along', 'Who is talking', 'Switch language')   # board win_O3: the sentence and the three rows
    $flag = Wait-Until { Find-UiaById (Get-DinoWindow) 'OnboardingLanguage-sv' } 20 'FAIL the listen step has no Swedish flag (two story languages are on)'
    if ($flag.Current.Name -match ', selected$') { throw "FAIL the Swedish flag is selected before it was pressed ('$($flag.Current.Name)')" }
    Start-Sleep -Seconds 1   # fixed-wait: the picture loads in after the page shows
    Save-Shot 'onboarding-wn3.png'
    Focus-DinoWindow
    # Slice 825: SetFocus alone is sometimes lost, and Space then stops or starts the read instead of choosing the flag.
    Wait-Until { if ($flag.Current.HasKeyboardFocus) { return $true }; $flag.SetFocus(); return $false } 10 'FAIL the Swedish flag never took the keyboard focus' | Out-Null
    Start-Sleep -Milliseconds 300   # fixed-wait: the app's own focus state follows the system's
    if (-not $flag.Current.HasKeyboardFocus) { throw 'FAIL the Swedish flag lost the keyboard focus again before Space' }
    Press-Key $VkSpace
    Wait-Until { (Find-UiaById (Get-DinoWindow) 'OnboardingLanguage-sv').Current.Name -match ', selected$' } 10 'FAIL Space on the focused Swedish flag did not switch the page to Swedish' | Out-Null
    Focus-DinoWindow
    Press-Key $VkEscape
    Start-Sleep -Milliseconds $NoEffectWaitMs
    if (-not (Find-UiaById (Get-DinoWindow) 'OnboardingContinue')) { throw 'FAIL Esc left the listen step (setup never goes back)' }
    Test-HeldEnter $Package
    $script:Notes.Add('Space on the Swedish flag switched the page')
}

function Get-RecordPressSign {
    # What shows that Record was pressed on the voice step, or $null. The trace line comes first: it stays when the page has moved on.
    param($Package, [int] $AppProcessId, [int] $LinesBefore = 0)
    $line = @(Get-TraceLines $Package | Where-Object { $_ -match 'Dino keyboard: Enter used \(OnboardingVoicePage' }) | Select-Object -Skip $LinesBefore -First 1   # lines from before this press are skipped
    if ($line) { return "window-trace.log: $line" }
    if (Find-ConsentButtonFocused $AppProcessId) { return 'the microphone question is up' }
    $record = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord'
    if ($record -and $record.Current.Name -eq 'Stop') { return 'the Record button reads Stop' }
    if (Find-UiaExact (Get-DinoWindow) "The recording didn't work. Please try again.") { return 'the message that the recording did not work is up' }   # the VM has no microphone
    return $null
}

function Test-HeldEnter {
    # Slice 750 P2: Enter held down on Continue (key-downs with no key-up, as Windows repeats a held key) opens the voice step and must not press Record there. A single Enter as Continue is Test-StoryLanguagesKeys.
    param($Package)
    $appId = (Get-DinoWindow).Current.ProcessId
    Focus-DinoWindow
    (Find-UiaById (Get-DinoWindow) 'OnboardingContinue').SetFocus()
    Start-Sleep -Milliseconds 300
    $unusedPattern = 'Dino keyboard: Enter not used \(OnboardingListenPage'
    $usedBefore = @(Get-TraceLines $Package | Where-Object { $_ -match 'Dino keyboard: Enter used \(OnboardingVoicePage' }).Count   # a stale line of an earlier run must not read as a Record press
    $unusedBefore = @(Get-TraceLines $Package | Where-Object { $_ -match $unusedPattern }).Count   # a stale line from an earlier press must not pass
    $deadline = (Get-Date).AddSeconds(30); $shownAt = $null; $sign = $null; $repeats = 0
    try {
        while (-not $sign -and (Get-Date) -lt $deadline -and (-not $shownAt -or ((Get-Date) - $shownAt).TotalMilliseconds -lt $NoEffectWaitMs)) {
            foreach ($i in 1..3) { [NativeKeys]::keybd_event($VkEnter, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 100 }   # a look at the page is slower than a key repeat, so three per look
            if ($shownAt) { $repeats += 3 } elseif (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord') { $shownAt = Get-Date }
            $sign = Get-RecordPressSign $Package $appId $usedBefore
        }
    } finally { [NativeKeys]::keybd_event($VkEnter, 0, $KeyUp, [UIntPtr]::Zero) }
    Start-Sleep -Milliseconds $NoEffectWaitMs
    if (-not $sign) { $sign = Get-RecordPressSign $Package $appId $usedBefore }
    if (@(Get-TraceLines $Package | Where-Object { $_ -match $unusedPattern }).Count -le $unusedBefore) { throw 'FAIL the held Enter did not reach the focused Continue button (no "Enter not used" line of the listen step), so this proves nothing' }
    if ($sign) { throw "FAIL a held Enter that left the listen step pressed Record on the voice step ($sign)" }
    if (-not $shownAt) { throw 'FAIL Enter held on the listen step did not open the voice step' }
    if ($repeats -eq 0) { throw 'FAIL the held Enter sent no key-down while the voice step showed, so this proves nothing' }
    $script:Notes.Add("a held Enter opened the voice step and $repeats repeats there did not press Record")
}

function Test-VoiceKeys {
    # Slice 701 part B: Esc does nothing and Enter is Record. Windows may ask for the microphone: the prompt is denied, and a refused microphone goes on by itself. With consent already given Enter is Stop, which goes on too.
    # A recorder that cannot start (no microphone in the VM) shows its message and stays; Skip then ends the step. The pass message names the route taken.
    param($Package)
    Assert-StepBar 4
    Assert-StepSide 'OnboardingRecord'
    Assert-Texts 'voice' @('Your voice stays only on this computer.')
    $heading = 'Read Pip' + [char]0x2019 + 's line'
    Wait-Until { Find-UiaExact (Get-DinoWindow) $heading } 20 'FAIL the voice step has no heading that names Pip' | Out-Null
    Start-Sleep -Seconds 1   # fixed-wait: the picture loads in after the page shows
    Save-Shot 'onboarding-wn4.png'
    Focus-DinoWindow
    Press-Key $VkEscape
    Start-Sleep -Milliseconds $NoEffectWaitMs
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord')) { throw 'FAIL Esc left the voice step (setup never goes back)' }
    Assert-KeyUsed $Package $VkEnter 'Enter'
    $recording = { $r = Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord'; $r -and $r.Current.Name -eq 'Stop' }
    $script:Notes.Add((Answer-MicConsentPrompt -AppProcessId (Get-DinoWindow).Current.ProcessId -Choice Deny -NoPromptNeeded $recording))
    if (& $recording) {
        Assert-KeyUsed $Package $VkEnter 'Enter'
        $script:Notes.Add('Enter recorded and Enter stopped')
    }
    try { Wait-Until { -not (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord') } 10 'the voice step to end by itself' | Out-Null } catch { $null = $_ }
    if (-not (Find-UiaVisibleById (Get-DinoWindow) 'OnboardingRecord')) { $script:Notes.Add("the voice step ended by itself (seen at $((Get-Date).ToString('HH:mm:ss.fff')))"); return }
    $ok = Find-UiaByName -Root (Get-DinoWindow) -Name 'OK'
    if (-not $ok) { throw 'FAIL after Enter on Record the voice step neither ended nor said that the recording did not work' }
    Invoke-Uia $ok
    Start-Sleep -Milliseconds 800   # fixed-wait: the message closes
    Invoke-Uia (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'OnboardingSkipStep' } 10 'FAIL the voice step has no Skip')
    $script:Notes.Add('the recorder could not start here: its message, then Skip')
}

function Test-SetupEndsInStore {
    # Slice 826 part F: the lock step follows the voice step (Windows has no notifications step), then setup ends in the Store.
    Complete-SetupLockStep { Get-DinoWindow } 60 (Join-Path (Split-Path $script:ResultPath) '826f-setup-lock-win.png')
    # The Store's "All books" button may lie below the fold: it only has to be there. The rail's lock row says the corner is unlocked (the Windows Store tab hides the countdown chip).
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 60 'FAIL the voice step did not end setup in the Store (no All books button)' | Out-Null
    Assert-NoNotificationsStep (Get-DinoWindow)
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the Store after setup is locked (the lock does not read unlocked)' | Out-Null
    Test-TourFirstStep
    Save-Shot 'onboarding-store.png'
}

function Test-TourFirstStep {
    # Slice 701 part E, board win_T1: the pop-up under the free books' covers; Esc is swallowed while it is up (no close question, no locked shelf).
    $title = Wait-TourTitle { Get-DinoWindow } $TourT1Title 30
    Assert-TourUnder $title (Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'StoreCard' } 20 'FAIL the Free books row has no card')
    Assert-Texts 'first tour' @('Tap one to put it on your shelf.')
    Focus-DinoWindow
    Press-Key $VkEscape
    Start-Sleep -Milliseconds $NoEffectWaitMs
    Wait-TourTitle { Get-DinoWindow } $TourT1Title 5 | Out-Null
    if (-not (Test-UnlockedCornerShown (Get-DinoWindow))) { throw 'FAIL Esc on the first tour step locked the corner' }
    $script:Notes.Add('the tour starts on the Free books row and Esc does nothing to it')
}

Invoke-Check -ResultFile $ResultFile -Body {
    $script:ResultPath = $ResultFile
    $pkg = Get-InstalledPackage $PackageName
    $window = { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 }
    [NativeKeys]::Chord(0x1B)   # closes the Start menu the VM checkpoint was taken with
    Start-PackagedApp $pkg
    Wait-Until $window 90 'Dino Reader window did not open' | Out-Null   # the first start after a restored checkpoint took 21 s in one VM run and about 36 s in another (2026-12-25)
    $already = Find-UiaVisibleById (& $window) 'GalleryTitle'
    if ($already) { throw "FAIL first run already done, key walk not run (the shelf shows '$($already.Current.Name)'; the first-run keys need a fresh app)" }
    Wait-Until { Find-UiaById (& $window) 'FirstRunLanguage-en' } 30 'first-run language page did not show' | Out-Null
    Invoke-Uia (Find-UiaById (& $window) 'Maximize')   # the default window cuts off the first-run buttons
    Start-Sleep -Seconds 2   # fixed-wait: the window animates to its maximised size
    try {
        Test-LanguagePage
        Test-StoryLanguagesKeys
        Test-ListenKeys $pkg
        Test-VoiceKeys $pkg
        Test-SetupEndsInStore
        'language: a press on English moved on; story languages: Space, Esc did nothing, Enter continued; listen: Space on the Swedish flag, Esc did nothing, a held Enter continued; voice: Esc did nothing, Enter is Record; the empty shelf ended setup in the unlocked Store; screenshots onboarding-wn1/wn2/wn3/wn4/store.png; ' + ($script:Notes -join '; ')
    } catch {
        $tail = (Get-TraceLines $pkg | Select-Object -Last 40) -join ' | '
        $voice = (Get-TraceLines $pkg | Where-Object { $_ -match 'Dino voice step:' } | Select-Object -Last 15) -join ' | '   # Slice 834 B1: the voice step's own finish-path lines
        throw "$($_.Exception.Message) -- script notes: $($script:Notes -join '; ') -- voice step trace: $voice -- window-trace.log tail: $tail"
    }
}
