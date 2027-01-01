# check: Apps=dino EstimateSeconds=300 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  kept-free-books: a kept free book on the shelf is never locked once it is sold; another sold book is (Slice 773 part A, Decision 181).
.DESCRIPTION
  Books of the Debug test store: The Gingerbread Man and The Three Little Pigs are two of the four kept free books; Good Enough is the control (free first, sold later, not one of the four).
  Every "not locked" step expects `[Subscription] banners locked=1` on the grown-up Books tab: only the control is locked. 0 means locking is off, 2 or 3 means a kept book is locked; both fail.
  Each step also lets the subscription run (`locked=0`) and end (`locked=1` again), so its last line is one written after a completed store read.
  1. Clear data, skip-first-run: the books arrive free and `dino.book.unlocks` holds `Free` for each. Then all three are sold: only the control is locked.
  2. An update while sold: `stage-book-update` stages The Three Little Pigs and refuses the control (`failed not owned`).
  3. Cold start: `<id>: swapped to v<n>`, still `Free`, only the control is locked.
  4. A kept book is taken off the shelf and downloaded again while sold: its record is still `Free` and it is not locked.
     App side only: the test store serves the package from the app, so nothing is asked of the Worker. The shelf-remove hook skips the app's own clean-up of the record (the unit tests have that).
  5. Cold start, `norecords=1` (a phone that never wrote a record): the shelf stamp writes `Free` for both and `FromBefore` for the control; only the control is locked.
  6. The control is owned: `locked=0`, so the one locked book was the control.
  7. As on a new phone: both kept books are off the shelf and there is no record. The Store lists all three as sold (`[StoreOrder] free=1 sold=3`) and no `Free` record comes back for the two.
     The Buy button itself is not covered (no hook opens a book's page on a phone); .maestro/dino/store-book-page.yaml has it.
  Debug build only, no network download, no device network change.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [int]$HookSeconds = 60,
    [int]$StageSeconds = 120,
    [int]$ApplySeconds = 90
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the kept free books are in Dino Reader only.') }

# The test store's four books by store id (the records use it). The first two are in KeptFreeBooks.Ids; good-enough is the control; tortoise-and-hare stays free.
$pigs = '966400017c494fb5b045786f53852c9e'
$gingerbread = 'bee62232085d4c1ab50cdf574530f473'
$control = '61bb25b8f132413c82a4208827c7563b'
$stems = @{ $gingerbread = 'gingerbread-man'; $pigs = 'three-little-pigs'; $control = 'good-enough'; '0fa29ae0d09643a9a16a5e586e8c7119' = 'tortoise-and-hare' }
$keptIds = @($gingerbread, $pigs)
$paid = (@($gingerbread, $pigs, $control) | ForEach-Object { $stems[$_] }) -join ','
$keptFree = @{ $gingerbread = 'Free'; $pigs = 'Free' }

# Sends a hook and returns @{ Sent; Text }, whatever the answer; Invoke-Hook also throws on a refusal.
function Get-HookAnswer([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words, [int]$Seconds) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $Seconds $sent "waiting for $Command"
    if (-not $answer) { throw "$Command did not answer in $Seconds s." }
    return @{ Sent = $sent; Text = ($answer.Line -split 'RTST-TEST ')[-1].Trim() }
}

function Invoke-Hook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words, [int]$Seconds = $HookSeconds) {
    $answer = Get-HookAnswer $AppPid $Command $HookArgs $Words $Seconds
    if ($answer.Text -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $($answer.Text)" }
    return $answer
}

function Assert-Banners([string]$AppPid, [double]$After, [int]$Locked, [string]$Step) {
    Assert-WithinBudget $Step
    $line = Wait-LogMatch $Phone $package $AppPid "\[Subscription\] banners locked=$Locked " $HookSeconds $After "waiting for banners locked=$Locked ($Step)"
    if (-not $line) {
        $seen = @(Get-PidLog $Phone $AppPid $After | Where-Object { $_ -match '\[Subscription\] banners locked=\d+' } | ForEach-Object { [regex]::Match($_, 'locked=\d+').Value }) -join ', '
        throw "$Step : the app did not log 'banners locked=$Locked' within $HookSeconds s (it logged: $(if ($seen) { $seen } else { 'no banners line' }))."
    }
    Write-Host "   $Step : banners locked=$Locked"
}

# A subscription that runs and ends: each answer comes after a completed read, and the count goes 0 and back to 1.
function Assert-ControlLockedAfterRead([string]$AppPid, [string]$Step) {
    $active = Invoke-Hook $AppPid 'fake-subscription' @{ state = 'active' } 'ok'
    Assert-Banners $AppPid $active.Sent 0 "$Step, subscription running"
    $none = Invoke-Hook $AppPid 'fake-subscription' @{ state = 'none' } 'ok'
    Assert-Banners $AppPid $none.Sent 1 "$Step, subscription over"
}

# Puts the three books on sale with nothing owned and opens the grown-up Books tab; returns the phone time of the sale.
function Start-Sale([string]$AppPid, [hashtable]$Extra, [string]$Step) {
    Invoke-Hook $AppPid 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
    $sale = Invoke-Hook $AppPid 'fake-purchases' (@{ mode = 'on'; paid = $paid } + $Extra) 'ok on'
    Invoke-Hook $AppPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
    Invoke-Hook $AppPid 'enter-grown-up' @{ tab = 'books' } 'entered' | Out-Null
    Assert-Banners $AppPid $sale.Sent 1 "$Step, sold"
    Assert-ControlLockedAfterRead $AppPid $Step
    return $sale.Sent
}

# Not even for a moment was a second book locked since the sale.
function Assert-NeverTwoLocked([string]$AppPid, [double]$Since, [string]$Step) {
    $bad = @(Get-PidLog $Phone $AppPid $Since | Where-Object { $_ -match '\[Subscription\] banners locked=([2-9]|\d\d)' }) | Select-Object -First 1
    if ($bad) { throw "$Step : more than the control was locked: $(($bad -split 'RTST-TEST ')[-1].Trim())" }
}

# The unlock records on disk: @{ <store id> = <record> }; empty when there are none; $null when the preferences could not be read (an empty answer or a run-as error), so "no record" is never taken from an unreadable folder.
function Get-UnlockRecords {
    $prefs = @(Invoke-Adb $Phone @('shell', "run-as $package sh -c 'cat shared_prefs/*.xml'")) -join ' '
    if ([string]::IsNullOrWhiteSpace($prefs) -or $prefs -match 'run-as:|Permission denied|No such file') { return $null }
    $match = [regex]::Match($prefs, 'name="dino\.book\.unlocks"[^>]*>([^<]*)<')
    $records = @{}
    if (-not $match.Success) { return $records }
    $json = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
    foreach ($pair in [regex]::Matches($json, '"([0-9a-f]{32})"\s*:\s*"(\w+)"')) { $records[$pair.Groups[1].Value] = $pair.Groups[2].Value }
    return $records
}

# A preference reaches the disk a moment after the app sets it, so the records are polled. Returns '' when they match, else what is wrong.
function Wait-Records([hashtable]$Want, [string]$Step, [int]$Seconds = 20) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    do {
        Assert-WithinBudget $Step
        $records = Get-UnlockRecords
        if ($null -eq $records) { $unreadable = $true } else {
            $unreadable = $false
            $wrong = @($Want.Keys | Where-Object { $records[$_] -ne $Want[$_] })
            if ($wrong.Count -eq 0) { return '' }
        }
        Start-Sleep -Milliseconds 700
    } while ((Get-Date) -lt $deadline)
    if ($unreadable) { return 'the preferences of the app could not be read (run-as gave nothing)' }
    return (@($wrong | ForEach-Object { "$($stems[$_]) has '$($records[$_])', expected '$($Want[$_])'" }) -join '; ')
}

function Assert-Records([hashtable]$Want, [string]$Step) {
    $wrong = Wait-Records $Want $Step
    if ($wrong) { throw "$Step : unlock records: $wrong." }
    Write-Host "   $Step : unlock records as expected"
}

# Takes the first book of the shelf away until enough kept ones are gone; returns the store ids removed (the shelf's order is not this check's subject).
function Remove-KeptBooks([string]$AppPid, [int]$Needed) {
    $removed = @()
    for ($try = 0; $try -lt 8; $try++) {
        $answer = Invoke-Hook $AppPid 'shelf-remove' @{ from = '1' } 'ok'
        if ($answer.Text -notmatch 'shelf-remove ok ([0-9a-f]{32})') { throw "shelf-remove named no book: $($answer.Text)" }
        if ($removed -notcontains $Matches[1]) { $removed += $Matches[1] }
        if (@($removed | Where-Object { $keptIds -contains $_ }).Count -ge $Needed) { return $removed }
        Start-Sleep -Seconds 2   # the shelf draws again before the next slot 1 is read
    }
    throw "shelf-remove did not reach $Needed kept book(s) in 8 tries (removed: $($removed -join ', '))."
}

function Start-App([string]$Step) {
    $started = Start-DevAppWithHook $Phone $package
    if (-not (Wait-LogMatch $Phone $package $started 'HOOK skip-first-run ok' $HookSeconds 0 "waiting for the app to skip first run ($Step)")) { throw "$Step : the skip-first-run hook did not report ok within $HookSeconds s." }
    return $started
}

& (Join-Path (Join-Path $PSScriptRoot '..') 'reset-dev-app.ps1') -App $App -Level clear -Serial $Phone -AllowEmulator:((Get-DeviceKind $Phone) -eq $script:KindEmulator) | Out-Host
if ($LASTEXITCODE -ne 0) { throw "reset-dev-app -Level clear did not bring $package back alive (exit $LASTEXITCODE)." }

# Process 1: downloaded while free, then sold; the update.
$appPid = Start-App 'free'
Set-DevNoUsageMarker $Phone $package
$allFree = $keptFree + @{ $control = 'Free' }
if (Wait-Records $allFree 'free') {
    # The reset's own launch may have been stopped while the books were still arriving: ask for them again, still free.
    Invoke-Hook $appPid 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
    Invoke-Hook $appPid 'import-test-book' @{ id = $paid } 'ok' $StageSeconds | Out-Null
}
Assert-Records $allFree 'free'
$sale = Start-Sale $appPid @{} 'free record'
$refused = Get-HookAnswer $appPid 'stage-book-update' @{ id = $stems[$control]; force = 'true' } 'ok' $StageSeconds
if ($refused.Text -notmatch 'failed not owned') { throw "The control's update was not refused as not owned: $($refused.Text)" }
# The phone holds English sound of this book and the test store lists none, which the update gate reads as reader 1 and refuses (failed schema): list it for this reader.
# The sound language is set to English first, so the listing below is for the language the phone really holds.
Invoke-Hook $appPid 'set-language' @{ lang = 'en' } 'ok' | Out-Null
Invoke-Hook $appPid 'store-pack-schema' @{ id = $stems[$pigs]; lang = 'en'; schema = 'current' } 'ok' | Out-Null
$staged = Invoke-Hook $appPid 'stage-book-update' @{ id = $stems[$pigs]; force = 'true' } 'ok' $StageSeconds
if ($staged.Text -notmatch "ok $pigs v\d+") { throw "The kept book's update was not staged: $($staged.Text)" }
Write-Host "   update while sold: $($staged.Text); control: $($refused.Text)"
Assert-NeverTwoLocked $appPid $sale 'free record'
Stop-DevApp $Phone $package

# Process 2, cold: the update lands, nothing kept locks, and a kept book comes back.
$appPid = Start-App 'cold start'
if (-not (Wait-LogMatch $Phone $package $appPid "\[BookUpdate\] ${pigs}: swapped to v\d+" $ApplySeconds 0 'waiting for the staged book to be swapped in')) { throw "No '[BookUpdate] ${pigs}: swapped to v<n>' line within $ApplySeconds s of the cold start." }
$sale = Start-Sale $appPid @{} 'cold start'
Assert-Records $keptFree 'after the update'
$removed = @(Remove-KeptBooks $appPid 1)
$back = $stems[$removed[-1]]
Assert-Records $keptFree "$back removed (the hook skips the app's clean-up, so this shows only that the record is still there)"
Invoke-Hook $appPid 'import-test-book' @{ id = (@($removed | ForEach-Object { $stems[$_] }) -join ',') } 'ok' $StageSeconds | Out-Null
Assert-Records $keptFree "$back downloaded again (the record was never cleaned up here, see above)"
Assert-ControlLockedAfterRead $appPid "$back downloaded again"
Assert-NeverTwoLocked $appPid $sale 'cold start'
Stop-DevApp $Phone $package

# Process 3, cold: no record at all, then the control owned, then the two as on a new phone.
$appPid = Start-App 'no records'
$sale = Start-Sale $appPid @{ norecords = '1' } 'no records'
Assert-Records ($keptFree + @{ $control = 'FromBefore' }) 'no records, stamped'
Assert-NeverTwoLocked $appPid $sale 'no records'
$owned = Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $paid; owned = $stems[$control] } 'ok on'
Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
Assert-Banners $appPid $owned.Sent 0 'control owned'

Remove-KeptBooks $appPid 2 | Out-Null
$fresh = Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $paid; norecords = '1' } 'ok on'
Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok' | Out-Null
Invoke-Hook $appPid 'enter-grown-up' @{ tab = 'store' } 'entered' | Out-Null
if (-not (Wait-LogMatch $Phone $package $appPid '\[StoreOrder\] free=1 sold=3 ' $HookSeconds $fresh.Sent 'waiting for the store list')) { throw "The Store did not log '[StoreOrder] free=1 sold=3' within $HookSeconds s: the kept books are not offered for sale to a phone without them." }
Assert-Records @{ $gingerbread = $null; $pigs = $null } 'new phone'

Stop-DevApp $Phone $package   # the check leaves the dev app stopped; its data is cleared by the next check's own reset
return (New-CheckResult $true "sold and not owned, gingerbread-man and three-little-pigs never locked while good-enough did: with a Free record, after a cold start, after an update ($(($staged.Text -split ' ok ')[-1])), after $back was removed and downloaded again (app side), and with no records; off the shelf they are listed as sold.")
