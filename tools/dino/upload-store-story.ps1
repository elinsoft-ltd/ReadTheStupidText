# CI does this after every store-book merge and daily (Slice 158: dino-store.yml `publish-store`, .github/scripts/publish-store-books.mjs); this script is the manual fallback.
# Uploads one built store story (Slice 102) to the downloads bucket: `pwsh tools/dino/upload-store-story.ps1 <story id> [-Root <store folder>]` (from any folder; Root defaults to the repo's artifacts/store).
# Build the folder first with `dotnet run --project tools/dino/DinoReader.BookBuilder -- build` (from content/dino/, Slice 157). The cover and every package go up first and meta.json
# LAST, so a half-finished upload is never listed (worker/stories.ts offers a folder only when meta.json and a package are both there).
# Audio packs (Slice 246 B2) are uploaded with the cover and the package, so meta.json (whose `audio` field lists them) is still last. -MetaOnly sends meta.json alone.
# -MetaOnly re-uploads just meta.json (Slice 112: new age/author fields on a story whose package is unchanged; the folder must still hold the package).
# wrangler must already be logged in; --remote writes to the real bucket, not the local simulator.
# -CheckOnly is the dry run: it checks the audio (Slice 277), a paid book's preview files in the built folder or the private bucket (Slice 804 A3) and the hidden-language guard; it sends and deletes nothing.
param(
  [Parameter(Mandatory = $true)][string]$Id,
  [string]$Root = (Join-Path $PSScriptRoot '..' '..' 'artifacts' 'store'),
  [string]$Bucket = 'readthestupidtext-downloads',
  [string]$FreeBucket = 'dino-free-files',
  [switch]$MetaOnly,
  # The dry run (see the header): nothing is uploaded or deleted.
  [switch]$CheckOnly
)
$ErrorActionPreference = 'Stop'
if ($Id -notmatch '^[0-9a-f]{32}$') { throw "Not a story id: $Id" }

# Slice 277: a book reaches the store only with complete audio (a pack in every language, a clip for every sentence). The check names the book, language and first missing sentences; a gap uploads nothing.
# Needs the manifests: node tools/dino/content/content.mjs pull --dir content/dino --include "content/dino/*/audio/*/manifest.json"
$stem = Get-ChildItem -Path (Join-Path $PSScriptRoot '..' '..' 'content' 'dino') -Directory | Where-Object { (Test-Path (Join-Path $_.FullName 'book.json')) -and ((Get-Content -Raw (Join-Path $_.FullName 'book.json') | ConvertFrom-Json).id -eq $Id) } | Select-Object -First 1 -ExpandProperty Name
if (-not $stem) { throw "No content/dino book has the id $Id; refusing to upload a story whose audio cannot be checked." }
$bookDir = Join-Path $PSScriptRoot '..' '..' 'content' 'dino' $stem
# A manifest that is still a pointer would make the check throw with no hint; say what to run.
$pointers = Get-ChildItem -Path (Join-Path $bookDir 'audio') -Recurse -Filter 'manifest.json' -ErrorAction SilentlyContinue | Where-Object { (Get-Content -TotalCount 1 $_.FullName) -like 'version https://git-lfs*' }
if ($pointers) { throw "The audio manifests of $stem are pointers, not the files; run: node tools/dino/content/content.mjs pull --dir content/dino --include `"content/dino/$stem/audio/*/manifest.json`" and try again." }
& dotnet run --project (Join-Path $PSScriptRoot 'DinoReader.BookBuilder') --configuration Release -- check-audio $stem
if ($LASTEXITCODE -ne 0) { throw "The audio of $stem is incomplete (see the lines above); nothing was uploaded." }
# Slice 801 C7: the same hidden-language guard as the CI publish. check-schema writes the reader verdict, then check-hidden-packs writes the verdict's older readers into the meta.json given
# and judges that file (the one about to be sent) against the live list and app-config. A non-zero exit of either stops the script before anything is sent or deleted.
function Invoke-HiddenPackGuard([string]$MetaPath) {
  $repoRoot = Join-Path $PSScriptRoot '..' '..'
  $MetaPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($MetaPath) # absolute before Push-Location: -Root may be relative to the caller's folder
  $verdict = Join-Path ([IO.Path]::GetTempPath()) "reader-verdict-$Id-$PID.json"
  try {
    & dotnet run --project (Join-Path $PSScriptRoot 'DinoReader.BookBuilder') --configuration Release -- check-schema $stem --verdict $verdict
    if ($LASTEXITCODE -ne 0) { throw "The reader check of $stem failed (see the lines above); nothing was uploaded." }
    Push-Location $repoRoot
    try { & node .github/scripts/check-hidden-packs.mjs --reader-verdict $verdict --meta $MetaPath --id $Id } finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { throw "The hidden-language check of $stem failed (see the lines above); nothing was uploaded." }
  } finally { Remove-Item -LiteralPath $verdict -Force -ErrorAction SilentlyContinue }
}
# Slice 804 A3: a PAID book's free preview (preview-v<n>.dino at the story version and preview-audio-<lang>-v<n>.zip for every pack version meta.json lists) must be in the private bucket before meta.json lists
# that version, like the CI publish (publish-store-books.mjs ensurePreview). A file in the folder is sent first (private bucket only, Sync-PublicCopy skips a paid book); a file in neither the folder nor the bucket
# refuses the book, naming each one, and nothing is sent. Build them with BookBuilder build-preview (preview-needs lists the clips; both are in tools/dino/DinoReader.BookBuilder/PreviewPack.cs).
function Get-PreviewFiles {
  $files = @([pscustomobject]@{ Name = "preview-v$version.dino"; ContentType = 'application/octet-stream' })
  if ($meta.PSObject.Properties['audio'] -and $meta.audio) {
    foreach ($language in $meta.audio.PSObject.Properties) { $files += [pscustomobject]@{ Name = "preview-audio-$($language.Name)-v$($language.Value.version).zip"; ContentType = 'application/zip' } }
  }
  return $files
}
function Test-PreviewInBucket([string]$Name) {
  $probe = Join-Path ([IO.Path]::GetTempPath()) "preview-probe-$PID-$Name"
  try {
    & npx wrangler r2 object get "$Bucket/dinoreader/stories/$Id/$Name" --remote --file $probe *> $null
    return ($LASTEXITCODE -eq 0)
  } finally { Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue }
}
# Reads only. The preview files by where they are (the folder, else the bucket); a file in neither place refuses the book.
function Find-Preview {
  $inFolder = @(); $inBucket = @(); $missing = @()
  foreach ($file in (Get-PreviewFiles)) {
    if (Test-Path (Join-Path $folder $file.Name)) { $inFolder += $file } elseif (Test-PreviewInBucket $file.Name) { $inBucket += $file } else { $missing += $file.Name }
  }
  if ($missing.Count -gt 0) { throw "$Id is a paid book and its free preview is not complete: $($missing -join ', ') is in neither $folder nor the bucket (or wrangler could not read the bucket: check its login); nothing was sent and no public file was deleted. Build it (BookBuilder preview-needs, then build-preview <stem> --version $version --package --packs <lang>:<pack version>,...)." }
  return [pscustomobject]@{ InFolder = $inFolder; InBucket = $inBucket }
}
function Show-PreviewCheck {
  if ($meta.access -ne 'paid') { Write-Host "$stem is a free book: it needs no preview."; return }
  $found = Find-Preview
  foreach ($file in $found.InFolder) { Write-Host "Preview file $($file.Name): in the folder." }
  foreach ($file in $found.InBucket) { Write-Host "Preview file $($file.Name): in the bucket." }
}
$folder = Join-Path $Root $Id
if ($CheckOnly) {
  Write-Host "Audio of $stem is complete."
  if (Test-Path (Join-Path $folder 'meta.json')) {
    # The preview check runs first, so its lines are there even when the guard below fails.
    $meta = Get-Content -Raw (Join-Path $folder 'meta.json') | ConvertFrom-Json
    $version = $meta.version
    Show-PreviewCheck
    # A dry run changes nothing: the guard writes the older readers into a temporary copy of meta.json.
    $copy = Join-Path ([IO.Path]::GetTempPath()) "meta-check-$Id-$PID.json"
    Copy-Item -LiteralPath (Join-Path $folder 'meta.json') -Destination $copy
    try { Invoke-HiddenPackGuard $copy } finally { Remove-Item -LiteralPath $copy -Force -ErrorAction SilentlyContinue }
    Write-Host "Hidden-language guard passed; -CheckOnly, nothing uploaded."
  } else { Write-Host "No built folder ${folder}: the preview check did not run and the hidden-language guard did not run; -CheckOnly, nothing uploaded." }
  return
}
if (-not (Test-Path (Join-Path $folder 'meta.json'))) { throw "No meta.json in $folder; build the store folder first." }
$packages = Get-ChildItem -Path $folder -Filter 'story-v*.dino'
if (-not $packages) { throw "No story-v<n>.dino in $folder." }
$meta = Get-Content -Raw (Join-Path $folder 'meta.json') | ConvertFrom-Json
$version = $meta.version
# The check above read the working tree; the folder being uploaded must be the build of that tree: every audio pack the book records (audio-cast.json) must be listed in meta.json at the same version.
$castPath = Join-Path $bookDir 'audio-cast.json'
$recorded = if (Test-Path $castPath) { (Get-Content -Raw $castPath | ConvertFrom-Json).audioPacks } else { $null }
$listed = if ($meta.PSObject.Properties['audio']) { $meta.audio } else { $null }
# Slice 277: a language counts as complete only with its audioPacks record too; a language with clips and a manifest but no record would ship with no audio.
$recordedNames = if ($recorded) { @($recorded.PSObject.Properties.Name) } else { @() }
$withoutRecord = Get-ChildItem -Path (Join-Path $bookDir 'audio') -Directory -ErrorAction SilentlyContinue | Where-Object { (Test-Path (Join-Path $_.FullName 'manifest.json')) -and ($recordedNames -notcontains $_.Name) } | ForEach-Object { $_.Name }
if ($withoutRecord) { throw "$stem has audio for $($withoutRecord -join ', ') but no audioPacks record in audio-cast.json for it; run build-audio ($stem --lang <language>) and try again." }
if ($recorded) {
  foreach ($language in $recorded.PSObject.Properties) {
    $built = if ($listed -and $listed.PSObject.Properties[$language.Name]) { $listed.($language.Name).version } else { $null }
    if ($built -ne $language.Value.version) { throw "$folder is stale: audio $($language.Name) is v$built in meta.json but v$($language.Value.version) in $stem's audio-cast.json; rebuild the store folder (BookBuilder build, build-audio)." }
    # Same pack version is not enough (clips can change without a new version in a folder built earlier): the size meta.json lists and the zip's own size must equal the size the book records.
    $listedBytes = $listed.($language.Name).bytes
    $zip = Join-Path $folder "audio-$($language.Name)-v$($language.Value.version).zip"
    if ($listedBytes -ne $language.Value.bytes -or -not (Test-Path $zip) -or (Get-Item $zip).Length -ne $language.Value.bytes) { throw "$folder is stale: audio $($language.Name) differs in size from the pack $stem's audio-cast.json records ($($language.Value.bytes) bytes); rebuild the store folder (BookBuilder build, build-audio)." }
  }
}
if (-not ($packages | Where-Object { $_.Name -eq "story-v$version.dino" })) { throw "meta.json says version $version but $folder has no story-v$version.dino; the story would drop out of the list." }
Invoke-HiddenPackGuard (Join-Path $folder 'meta.json')
$meta = Get-Content -Raw (Join-Path $folder 'meta.json') | ConvertFrom-Json

function Send-Object([string]$Name, [string]$ContentType) {
  $file = Join-Path $folder $Name
  & npx wrangler r2 object put "$Bucket/dinoreader/stories/$Id/$Name" --file $file --content-type $ContentType --remote
  if ($LASTEXITCODE -ne 0) { throw "Upload of $Name failed." }
  Sync-PublicCopy $Name $ContentType $file
}

# Slice 570: a FREE book's files (package, high-res and quick packages, audio packs, cover; never meta.json) are also copied to the public bucket $FreeBucket under the same key, right after the private put,
# so before meta.json. The Worker reads free files through the CDN from there and falls back to the private bucket for a file the public one lacks, so a failed copy only warns.
# A PAID book copies nothing: Remove-PublicBook (below, run before anything is sent, -MetaOnly included) lists the whole folder through the Cloudflare API, deletes every file (all old versions and audio packs too)
# and purges the CDN copies, like CI (publish-store-books.mjs deletePublicBook); any failure stops the script before meta.json goes up. Free = access is not 'paid', as the Worker reads it.
function Sync-PublicCopy([string]$Name, [string]$ContentType, [string]$File) {
  if ($Name -eq 'meta.json' -or $Name -like 'edition-*') { return } # an edition is private, like meta.json
  if ($meta.access -eq 'paid') { return }
  $key = "$FreeBucket/dinoreader/stories/$Id/$Name"
  & npx wrangler r2 object put $key --file $File --content-type $ContentType --remote
  if ($LASTEXITCODE -ne 0) { Write-Warning "Public copy of $Name failed; the Worker serves it from the private bucket until it is copied." }
}

# Slice 570 review #5: every public file of a paid book goes (and is purged from the CDN) BEFORE its paid meta.json is sent. Needs CLOUDFLARE_API_TOKEN (R2 edit + Cache Purge) and CLOUDFLARE_ACCOUNT_ID.
# A list, delete or purge that fails throws (no 404 shortcut); the keys already deleted are purged before the delete error is raised.
function Remove-PublicBook {
  if (-not $env:CLOUDFLARE_API_TOKEN -or -not $env:CLOUDFLARE_ACCOUNT_ID) { throw 'A paid book needs CLOUDFLARE_API_TOKEN and CLOUDFLARE_ACCOUNT_ID to delete its public files; nothing was sent.' }
  $headers = @{ Authorization = "Bearer $($env:CLOUDFLARE_API_TOKEN)" }
  $api = 'https://api.cloudflare.com/client/v4'
  $objects = "$api/accounts/$($env:CLOUDFLARE_ACCOUNT_ID)/r2/buckets/$FreeBucket/objects"
  $prefix = "dinoreader/stories/$Id/"
  $keys = @()
  $cursor = $null
  do {
    $uri = "${objects}?prefix=$([uri]::EscapeDataString($prefix))&per_page=1000"
    if ($cursor) { $uri += "&cursor=$([uri]::EscapeDataString($cursor))" }
    $page = Invoke-RestMethod -Uri $uri -Headers $headers -Method Get
    $keys += @($page.result | ForEach-Object { $_.key })
    $cursor = $page.result_info.cursor
  } while ($cursor)
  $deleted = @()
  $failure = $null
  foreach ($key in $keys) {
    try {
      Invoke-RestMethod -Uri "$objects/$([uri]::EscapeDataString($key))" -Headers $headers -Method Delete | Out-Null
      $deleted += $key
    } catch { $failure = $_; break }
  }
  if ($deleted.Count -gt 0) {
    $zone = (Invoke-RestMethod -Uri "$api/zones?name=elinsoft.co.uk" -Headers $headers -Method Get).result | Select-Object -First 1
    if (-not $zone) { throw 'Zone elinsoft.co.uk not found, so the CDN copies were not purged.' }
    for ($start = 0; $start -lt $deleted.Count; $start += 30) {
      $files = @($deleted[$start..([Math]::Min($start + 29, $deleted.Count - 1))] | ForEach-Object { "https://files.elinsoft.co.uk/$_" })
      Invoke-RestMethod -Uri "$api/zones/$($zone.id)/purge_cache" -Headers $headers -Method Post -ContentType 'application/json' -Body (@{ files = $files } | ConvertTo-Json) | Out-Null
    }
    Write-Host "Removed and purged $($deleted.Count) public file(s) of $Id."
  }
  if ($failure) { throw "Deleting a public file failed: $($failure.Exception.Message)" }
}
# Slice 804 A3: the upload path's preview step (see Find-Preview): the folder's preview files go first; a missing one throws before anything is sent.
function Confirm-Preview {
  if ($meta.access -ne 'paid') { return }
  foreach ($file in (Find-Preview).InFolder) { Send-Object $file.Name $file.ContentType }
}
Confirm-Preview
if ($meta.access -eq 'paid') { Remove-PublicBook }

if (-not $MetaOnly) {
  if (Test-Path (Join-Path $folder 'cover.jpg')) { Send-Object 'cover.jpg' 'image/jpeg' }
  # Slice 648 A3: the inside pictures (inside-1.jpg .. inside-3.jpg, written by the builder beside the cover) go up with the cover, before meta.json; a book without them behaves as before.
  foreach ($inside in 1..3) { if (Test-Path (Join-Path $folder "inside-$inside.jpg")) { Send-Object "inside-$inside.jpg" 'image/jpeg' } }
  foreach ($package in $packages) { Send-Object $package.Name 'application/octet-stream' }
  # Slice 246 B2: the audio packs (audio-<lang>-v<n>.zip, built by `BookBuilder build-audio`) go up before meta.json too; a book without any behaves as before.
  # Only the version meta.json lists for each language goes up, never the superseded zips build-audio leaves in the folder. The same version means the same content hash (and the zip is
  # deterministic), so re-uploading a version already in the bucket replaces it with identical bytes; a new content hash is always a new version, never an overwrite.
  $audio = if ($meta.PSObject.Properties['audio']) { $meta.audio } else { $null }
  if ($audio) {
    foreach ($language in $audio.PSObject.Properties) {
      $packName = "audio-$($language.Name)-v$($language.Value.version).zip"
      if (-not (Test-Path (Join-Path $folder $packName))) { throw "meta.json lists $packName but $folder does not have it; run build-audio first." }
      Send-Object $packName 'application/zip'
    }
  }
}
# Slice 806 A1: the edition (`edition-<UTC time>.json`: the versions of the text, each sound and the preview, with their reader fields) goes up before meta.json, like every other upload path. It only ADDS a file;
# a failure here is a warning and the book is published without it (the list then follows meta.json as before).
function Send-Edition {
  $absoluteRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Root)
  Push-Location (Join-Path $PSScriptRoot '..' '..')
  try { $name = (& node .github/scripts/publish-store-books.mjs --write-edition --root $absoluteRoot --id $Id | Select-Object -Last 1) } finally { Pop-Location }
  if ($LASTEXITCODE -ne 0 -or -not $name) { throw "node exited $LASTEXITCODE" }
  Send-Object $name 'application/json'
}
try { Send-Edition } catch { Write-Warning "The edition of $Id was not written ($($_.Exception.Message)); the book is published without it." }
Send-Object 'meta.json' 'application/json'
Write-Host "Uploaded $Id"
