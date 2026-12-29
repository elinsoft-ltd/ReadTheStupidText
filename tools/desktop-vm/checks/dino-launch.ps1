# after: dino-onboarding
# Launches Dino Reader (or finds the running instance) and checks that the first run is done and the shelf shows. Slice 701: the first run (language, story languages, then the Store on an empty shelf) is walked by dino-onboarding-keys, and dino-onboarding gets two books and locks the shelf; both run first and this check then only finds the shelf.
param([string] $ResultFile, [Parameter(Position = 0)] [string] $PackageName)
. "$PSScriptRoot\_lib.ps1"
Invoke-Check -ResultFile $ResultFile -Body {
    $pkg = Get-InstalledPackage $PackageName
    $window = { Get-AppWindows 'DinoReader.App' | Select-Object -First 1 }
    # Closes the Start menu the VM checkpoint was taken with. Not when Dino is already the window in front AND shows its locked shelf (dino-onboarding leaves it so): there Escape opens the app's "Close Dino?" question over the shelf and the next check's gate never opens. A Dino window in front without the shelf (a stale dialog) still gets Escape.
    $front = Test-AppInFront 'DinoReader.App'
    $onShelf = $front -and (& $window) -and (Test-LockedShelfShown (& $window))
    if (-not $onShelf) { [NativeKeys]::Chord(0x1B) }
    # Slice 325: a WinUI 3 app opens a second process and window on every launch, and dino-onboarding-keys leaves its instance running. Two windows at 0,0 split the checks: UIA answers for one while the mouse presses land on the other (the gate's press-and-hold never started; every log since the key walk shows two pids here, older ones one). Start the app only when none runs.
    # A process that exists but has no window, or is not responding, is a stale or hung instance (not the one dino-onboarding-keys left working): kill it and start fresh.
    $running = @(Get-Process DinoReader.App -ErrorAction SilentlyContinue)
    # A process still starting has no window yet: give it up to 20 s to show one before it counts as stale.
    if ($running.Count -gt 0 -and -not (& $window)) {
        $deadline = (Get-Date).AddSeconds(20)
        while (-not (& $window) -and (Get-Date) -lt $deadline -and @(Get-Process DinoReader.App -ErrorAction SilentlyContinue).Count -gt 0) { Start-Sleep -Milliseconds 500 }
    }
    # A process that reports Responding=false may only be painting its first frame: re-check for up to 10 s (fresh Get-Process each time, Responding is cached on an object) before it counts as hung.
    if ($running.Count -gt 0 -and ($running | Where-Object { -not $_.Responding })) {
        $grace = (Get-Date).AddSeconds(10)
        while ((Get-Date) -lt $grace -and @(Get-Process DinoReader.App -ErrorAction SilentlyContinue | Where-Object { -not $_.Responding }).Count -gt 0) { Start-Sleep -Milliseconds 500 }
        $running = @(Get-Process DinoReader.App -ErrorAction SilentlyContinue)
    }
    # A process that still does not respond after the grace, or still shows no window after the 20 s above, is stopped and the app started fresh (a windowless instance would only fail the window wait below).
    if ($running.Count -gt 0 -and (($running | Where-Object { -not $_.Responding }) -or -not (& $window))) {
        $running | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
        $running = @()
    }
    $running = @(Get-Process DinoReader.App -ErrorAction SilentlyContinue)   # the waits above can outlast a process: decide on what runs now
    if ($running.Count -eq 0) { Start-PackagedApp $pkg }
    $w = Wait-Until $window 30 'Dino Reader window did not open'
    # The first run is not walked here (Slice 362, Slice 701): dino-onboarding-keys and dino-onboarding finish it before this check.
    if (Find-UiaVisibleById (& $window) 'FirstRunLanguage') { throw 'FAIL the first run is still at its language page: dino-onboarding-keys and dino-onboarding must run before this check' }
    # The shelf is the locked one with its title area: the Store's title area has the same id, so the lock must read locked (a fresh start and dino-onboarding both leave it so). The title's name is empty on a correct shelf.
    $null = Wait-Until { $now = & $window; $now -and (Test-LockedShelfShown $now) -and (Find-UiaById $now 'GalleryTitle') } 30 'FAIL the locked shelf did not show (the Store or an unlocked corner is in front, or the first run is not done)'
    "launched, first run done, the locked shelf shows (pid $((Get-Process DinoReader.App).Id -join ','))"
}
