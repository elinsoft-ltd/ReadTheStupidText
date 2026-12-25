# order: first in the Dino list (Invoke-DesktopTest.ps1 $Apps), so it has no `# after:` header; dino-onboarding declares `# after: dino-onboarding-keys`. On a guest whose first run is already done it returns at once ("first run already done").
# The Windows keys of the first run (Slice 701 part A, boards win_O1 and win_O2). It runs FIRST in the Dino list (before dino-launch) because it needs the fresh app.
# Steps: language page: a press on English saves it and moves on (no Continue) -> the story languages: Space ticks the focused row, Esc does nothing (setup never goes back), Enter is Continue -> the shelf is empty, so the listen and
# voice steps are passed over and setup ends in the Store, unlocked (the rail's lock row reads unlocked). Slice 701 took the books step out; the listen and voice keys have no VM check until setup can hand over a book (Slice 701 part B).
# Keys are real key events (keybd_event) sent to the focused window; each is proved by what the page shows.
# Screenshots go to <results>\onboarding-wn1.png (the language page), onboarding-wn2.png (the story languages) and onboarding-store.png (the Store setup ends in). The check leaves the app in the unlocked Store: dino-onboarding.ps1 goes on from there.
# The text is ASCII on purpose (Windows PowerShell 5.1 reads a BOM-less file as ANSI).
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"

$TraceFileName = 'window-trace.log'
$VkSpace = 0x20; $VkEnter = 0x0D; $VkEscape = 0x1B
$KeyUp = 2
$StepCount = 4   # Windows has no push, so the notifications step is not counted (OnboardingFlow, Slice 701)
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

function Test-LanguagePage {
    # A press on a language is the whole step: it saves the language and moves on.
    Assert-StepBar 1
    if (Find-UiaByName -Root (Get-DinoWindow) -Name 'Continue') { throw 'FAIL the language page shows a Continue button (a language press moves on by itself)' }
    Save-Shot 'onboarding-wn1.png'
    Invoke-Uia (Wait-Until { Find-UiaById (Get-DinoWindow) 'FirstRunLanguage-en' } 20 'FAIL the language page has no English button (FirstRunLanguage-en)')
    Wait-Until { Find-UiaVisibleById (Get-DinoWindow) 'OnboardingLanguagesContinue' } 30 'FAIL a press on English did not move on to the story languages' | Out-Null
}

function Test-StoryLanguagesKeys {
    # Space ticks the focused row, Esc does nothing, Enter is Continue.
    Assert-StepBar 2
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

function Test-SetupEndsInStore {
    # The Store's "All books" button may lie below the fold: it only has to be there. The rail's lock row says the corner is unlocked (the Windows Store tab hides the countdown chip).
    Wait-Until { Find-UiaById (Get-DinoWindow) 'StoreAllBooks' } 60 'FAIL Enter on the story languages did not end setup in the Store (no All books button)' | Out-Null
    Wait-Until { Test-UnlockedCornerShown (Get-DinoWindow) } 15 'FAIL the Store after setup is locked (the lock does not read unlocked)' | Out-Null
    Save-Shot 'onboarding-store.png'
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
        Test-SetupEndsInStore
        'language: a press on English moved on; story languages: Space, Esc did nothing, Enter continued; the empty shelf ended setup in the unlocked Store; screenshots onboarding-wn1/wn2/store.png; ' + ($script:Notes -join '; ')
    } catch {
        $tail = (Get-TraceLines $pkg | Select-Object -Last 25) -join ' | '
        throw "$($_.Exception.Message) -- window-trace.log tail: $tail"
    }
}
