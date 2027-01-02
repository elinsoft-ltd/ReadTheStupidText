# check: Apps=dino EstimateSeconds=240 NeedsPack=false Variant=debug
<#
.SYNOPSIS
  paid-shelf-kept-owned: a paid book the account owns is saved in the kept owned set after a complete read (Slice 667, Decision 177).
.DESCRIPTION
  1. Clear data, skip-first-run, test store, `fake-purchases paid=<A>,<B> owned=<A>`, then a complete read (`fake-subscription state=none`): the app must log `kept owned saved books=1`.
     Grown-up Books tab: `banners locked=1` (B locked, A open).
  Persistence half only: after the fake complete read the kept set must be on disk (run-as, dino.books.owned holds book A, not B). The cold start with the store unavailable (Decision 177: the real launch read of the phone Play account replaces the kept set, and only a device network cut would make it unreachable) needs a network cut and is left to the unit tests (KeptOwnedTests). Debug build only, Dino only, no device network change.
#>
param(
    [Parameter(Mandatory)][string]$Phone,
    [Parameter(Mandatory)][ValidateSet('rtst', 'dino')][string]$App,
    [string]$BookA = 'tortoise-and-hare',
    [string]$BookB = 'good-enough',   # never one of the four kept free books: those do not lock (Slice 773)
    [string]$TitleA = 'The Tortoise and the Hare',
    [string]$TitleB = 'Good Enough',
    [int]$HookSeconds = 60
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\common.ps1')
. (Join-Path $PSScriptRoot '_lib.ps1')
. (Join-Path $PSScriptRoot '_device.ps1')

$package = Get-DevPackage $App
if ($App -ne 'dino') { return (New-CheckResult $false 'the kept-owned check is for Dino Reader only.') }

function Invoke-Hook([string]$AppPid, [string]$Command, [hashtable]$HookArgs, [string]$Words) {
    $sent = Send-DevHook $Phone $App $Command $HookArgs
    $answer = Wait-LogMatch $Phone $package $AppPid "HOOK $Command ($Words|failed|fault)" $HookSeconds $sent "waiting for $Command"
    if (-not $answer -or $answer.Line -match "HOOK $Command (failed|fault)") { throw "$Command did not work: $(if ($answer) { ($answer.Line -split 'RTST-TEST ')[-1].Trim() } else { "no answer in $HookSeconds s" })" }
    return $sent
}

function Assert-Banners([string]$AppPid, [double]$After, [int]$Locked, [string]$Step) {
    Assert-WithinBudget $Step
    $line = Wait-LogMatch $Phone $package $AppPid "\[Subscription\] banners locked=$Locked " $HookSeconds $After "waiting for banners locked=$Locked ($Step)"
    if (-not $line) { throw "$Step : the app did not log 'banners locked=$Locked' within $HookSeconds s." }
    Write-Host "   $Step : banners locked=$Locked"
}

$paid = "$BookA,$BookB"
& (Join-Path (Join-Path $PSScriptRoot '..') 'reset-dev-app.ps1') -App $App -Level clear -Serial $Phone -AllowEmulator:((Get-DeviceKind $Phone) -eq $script:KindEmulator) | Out-Host
if ($LASTEXITCODE -ne 0) { throw "reset-dev-app -Level clear did not bring $package back alive (exit $LASTEXITCODE)." }

# Phase 1: a complete read of an account that owns book A.
$appPid = Start-DevAppWithHook $Phone $package
if (-not (Wait-LogMatch $Phone $package $appPid 'HOOK skip-first-run ok' 60 0 'waiting for the app to skip first run')) { throw 'The skip-first-run hook did not report ok within 60 s.' }
Set-DevNoUsageMarker $Phone $package
Invoke-Hook $appPid 'test-store' @{ mode = 'ok' } 'ok' | Out-Null
Invoke-Hook $appPid 'fake-purchases' @{ mode = 'on'; paid = $paid; owned = $BookA } 'ok on' | Out-Null
$sent = Invoke-Hook $appPid 'fake-subscription' @{ state = 'none' } 'ok'
if (-not (Wait-LogMatch $Phone $package $appPid 'kept owned saved books=1' $HookSeconds $sent 'waiting for the kept owned set to be saved')) { throw "No 'kept owned saved books=1' line after a complete read." }
Write-Host '   phase 1: kept owned saved books=1'
Invoke-Hook $appPid 'enter-grown-up' @{ tab = 'books' } '(ok|entered)' | Out-Null
Assert-Banners $appPid $sent 1 'phase 1, owned book open, unowned locked'

# The kept set is on disk: dino.books.owned in the app's preferences holds book A and not book B.
$prefs = @(Invoke-Adb $Phone @('shell', "run-as $package sh -c 'cat shared_prefs/*.xml'")) -join ' '
$match = [regex]::Match($prefs, 'name="dino\.books\.owned"[^>]*>([^<]*)<')
if (-not $match.Success) { throw 'dino.books.owned is not in the dev app preferences after a complete read.' }
$value = [System.Net.WebUtility]::HtmlDecode($match.Groups[1].Value)
Write-Host "   phase 1: dino.books.owned = $value"
# The book ids are the store's (a GUID per book); the app's own book database (Slice 789 part C, files/books.db and its -wal file) maps the English title to it:
# The English title is in the table book (column title), else in book_text with language en. Both files are pulled under one base name (books.db, books.db-wal) so SQLite applies the wal,
# and node's built-in node:sqlite reads the id; the path and the title are arguments, never spliced into the code.
$lookupScript = @'
import { DatabaseSync } from 'node:sqlite';
const [file, title] = process.argv.slice(2);
const db = new DatabaseSync(file);
let rows = db.prepare('SELECT id FROM book WHERE title = ?').all(title);
if (rows.length === 0) rows = db.prepare("SELECT book_id AS id FROM book_text WHERE language = 'en' AND title = ?").all(title);
console.log(JSON.stringify(rows.map((r) => r.id)));
'@
function Get-ListedId([string]$Title) {
    $raw = & node --no-warnings (Join-Path $copyFolder 'lookup.mjs') (Join-Path $copyFolder 'books.db') $Title 2>$null
    if ($LASTEXITCODE -ne 0) { throw "The book database lookup for '$Title' failed (node exit $LASTEXITCODE)." }
    $ids = @(@($raw | ConvertFrom-Json) | ForEach-Object { ([string]$_ -replace '-', '').ToLowerInvariant() })
    if ($ids.Count -eq 0) { throw "The app's book database has no book titled '$Title'." }
    if ($ids.Count -gt 1) { throw "The app's book database has $($ids.Count) books titled '$Title'." }
    if ($ids[0] -notmatch '^[0-9a-f]{32}$') { throw "The id of book '$Title' is not 32 hex digits: $($ids[0])" }
    return $ids[0]
}
$shellCopy = "run-as $package cat files/books.db > /data/local/tmp/dino-books.db; run-as $package cat files/books.db-wal > /data/local/tmp/dino-books.db-wal"
Invoke-Adb $Phone @('shell', $shellCopy) | Out-Null
$copyFolder = Join-Path ([IO.Path]::GetTempPath()) ('dino-books-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $copyFolder | Out-Null
try {
    foreach ($name in 'books.db', 'books.db-wal') { Invoke-Adb $Phone @('pull', "/data/local/tmp/dino-$name", (Join-Path $copyFolder $name)) | Out-Null }
    Set-Content -LiteralPath (Join-Path $copyFolder 'lookup.mjs') -Value $lookupScript
    $idA = Get-ListedId $TitleA
    $idB = Get-ListedId $TitleB
}
finally {
    Remove-Item -LiteralPath $copyFolder -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Adb $Phone @('shell', 'rm -f /data/local/tmp/dino-books.db /data/local/tmp/dino-books.db-wal') | Out-Null
}
Write-Host "   $BookA = $idA, $BookB = $idB"
if ($value -notmatch [regex]::Escape($idA)) { throw "dino.books.owned does not hold $BookA ($idA): $value" }
if ($value -match [regex]::Escape($idB)) { throw "dino.books.owned holds the unowned $BookB ($idB): $value" }
return (New-CheckResult $true "kept owned saved books=1 and dino.books.owned holds $BookA ($idA) and not $BookB ($idB); banners locked=1.")
