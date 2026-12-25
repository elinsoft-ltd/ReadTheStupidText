# Prepares a story's generated pictures for the repo (Slice 119): `pwsh tools/dino/prepare-story-pictures.ps1 <sourceFolder> <targetFolder> <pageCount>`.
# The source holds cover.jpg and 1.jpg..N.jpg (the originals, kept outside the repo). Each is centre-cropped to 3:4, shrunk to 896x1200
# (never enlarged: a smaller source keeps its cropped size) and saved as JPEG quality 85. Writes <targetFolder>/cover.jpg and
# <targetFolder>/pictures/1.jpg..N.jpg, e.g. content/dino/<stem> (starters and store books alike, Slice 157).
# Also writes <targetFolder>/cover-thumb.jpg (288x384, quality 80): the small cover the store list fetches (the full cover stays in the package).
# -HighRes (Slice 375 B) writes the high-res pack's pictures instead: <targetFolder>/high-res/cover.jpg, 1.jpg..N.jpg and back-cover.jpg (when the source has it), each
# centre-cropped to 3:4, shrunk to 1792x2400 (never enlarged) and saved as JPEG quality 85. A source that already is <targetFolder>/high-res is re-saved in place. No thumbnail.
# -Quick (Slice 463) writes the quick package's pictures: <targetFolder>/quick/cover.jpg, 1.jpg..N.jpg and back-cover.jpg (when the source has it), each centre-cropped to 3:4, shrunk to
# 448x600 (never enlarged) and saved as JPEG quality 75 (about ffmpeg -q:v 8). The owner's side-by-side pick (Slice 463 item 2) may change the size and quality before release. No thumbnail.
# -Inside (Slice 648 A3): `pwsh tools/dino/prepare-story-pictures.ps1 content/dino/<stem>/pictures content/dino/<stem> 3 -Inside` writes <targetFolder>/inside/1.jpg..3.jpg (288x384, quality 80, like the cover thumbnail)
# from the book's first 3 page pictures in <sourceFolder> (1.jpg..3.jpg); BookBuilder publishes them as inside-1..3.jpg beside the cover. Re-run it after a page 1-3 picture changes.
# Fails, writing nothing, when a picture is missing or the folder holds more pages than <pageCount>.
# A normal run (no switch) also writes inside/1.jpg..3.jpg this way (Slice 693 A1), one for each of pages 1 to 3 the book has, so a new book gets them with its pictures and every run (a redraw of page 1, 2
# or 3 included) re-encodes all of them from the source pages, which keeps each small copy current; the store build refuses a book with page pictures and no inside pictures (Slice 693 A2).
param(
  [Parameter(Mandatory = $true)][string]$SourceFolder,
  [Parameter(Mandatory = $true)][string]$TargetFolder,
  [Parameter(Mandatory = $true)][int]$PageCount,
  [switch]$HighRes,
  [switch]$Quick,
  [switch]$Inside
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

. (Join-Path $PSScriptRoot 'picture-review-copy.ps1')   # Save-Prepared and the 896x1200 / JPEG 85 constants (Slice 375: one copy of the resize code)
$thumbWidth = 288
$thumbHeight = 384
$thumbQuality = 80L
$quickWidth = 448    # the quick package's pictures (Slice 463): half the standard size each way
$quickHeight = 600
$quickQuality = 75L
$insideCount = 3     # Slice 648 A3: the store page shows the book's first 3 page pictures at cover-thumb size

if (-not (Test-Path -LiteralPath $SourceFolder -PathType Container)) { throw "Source folder not found: $SourceFolder" }
if ($PageCount -lt 1) { throw "Page count must be at least 1, got $PageCount." }

function Get-SourceFiles {
  $expected = @('cover.jpg') + (1..$PageCount | ForEach-Object { "$_.jpg" })
  $missing = $expected | Where-Object { -not (Test-Path -LiteralPath (Join-Path $SourceFolder $_)) }
  if ($missing) { throw "Missing in ${SourceFolder}: $($missing -join ', ')" }
  $pagesFound = Get-ChildItem -LiteralPath $SourceFolder -Filter '*.jpg' | Where-Object { $_.BaseName -match '^\d+$' }
  if ($pagesFound.Count -ne $PageCount) { throw "Expected $PageCount page pictures in $SourceFolder but found $($pagesFound.Count)." }
  $expected
}

function Save-HighRes {
  $folder = [IO.Path]::GetFullPath((Join-Path $TargetFolder 'high-res'))
  New-Item -ItemType Directory -Force -Path $folder | Out-Null
  $names = @($files)
  if (Test-Path -LiteralPath (Join-Path $SourceFolder 'back-cover.jpg')) { $names += 'back-cover.jpg' }
  foreach ($name in $names) {
    $source = (Resolve-Path -LiteralPath (Join-Path $SourceFolder $name)).Path
    $temp = Join-Path $folder "$name.tmp"
    Save-Prepared $source $temp $highResWidth $highResHeight   # a temp file first: an in-place re-save cannot write over the picture it is still reading
    Move-Item -LiteralPath $temp -Destination (Join-Path $folder $name) -Force
  }
  Write-Host "Prepared $($names.Count) high-res pictures in $folder"
}

function Save-Quick {
  $folder = [IO.Path]::GetFullPath((Join-Path $TargetFolder 'quick'))
  New-Item -ItemType Directory -Force -Path $folder | Out-Null
  $names = @($files)
  if (Test-Path -LiteralPath (Join-Path $SourceFolder 'back-cover.jpg')) { $names += 'back-cover.jpg' }
  foreach ($name in $names) {
    $source = (Resolve-Path -LiteralPath (Join-Path $SourceFolder $name)).Path
    $temp = Join-Path $folder "$name.tmp"
    Save-Prepared $source $temp $quickWidth $quickHeight $quickQuality   # a temp file first, like the high-res copy: an in-place re-save cannot write over the picture it is still reading
    Move-Item -LiteralPath $temp -Destination (Join-Path $folder $name) -Force
  }
  Write-Host "Prepared $($names.Count) quick pictures in $folder"
}

function Save-InsideAvailable {
  # Slice 693 A1: the normal run's share: the small copy of each of pages 1 to 3. A normal run has already required all pages 1 to <pageCount>, so a page is skipped here only in a book of fewer than 3 pages.
  $folder = [IO.Path]::GetFullPath((Join-Path $TargetFolder 'inside'))
  $made = 0
  foreach ($n in 1..$insideCount) {
    $source = Join-Path $SourceFolder "$n.jpg"
    if (-not (Test-Path -LiteralPath $source)) { continue }
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Save-Prepared (Resolve-Path -LiteralPath $source).Path (Join-Path $folder "$n.jpg") $thumbWidth $thumbHeight $thumbQuality
    $made++
  }
  if ($made -gt 0) { Write-Host "Prepared $made inside pictures in $folder" }
}

function Save-Inside {
  $folder = [IO.Path]::GetFullPath((Join-Path $TargetFolder 'inside'))
  $sources = 1..$insideCount | ForEach-Object { Join-Path $SourceFolder "$_.jpg" }
  $missing = $sources | Where-Object { -not (Test-Path -LiteralPath $_) }
  if ($missing) { throw "Missing in ${SourceFolder}: $($missing -join ', ')" }
  New-Item -ItemType Directory -Force -Path $folder | Out-Null
  foreach ($n in 1..$insideCount) {
    Save-Prepared (Resolve-Path -LiteralPath (Join-Path $SourceFolder "$n.jpg")).Path (Join-Path $folder "$n.jpg") $thumbWidth $thumbHeight $thumbQuality
  }
  Write-Host "Prepared $insideCount inside pictures in $folder"
}

if ($Inside) { Save-Inside; return }
$files = Get-SourceFiles
if ($HighRes) { Save-HighRes; return }
if ($Quick) { Save-Quick; return }
$picturesFolder = Join-Path $TargetFolder 'pictures'
New-Item -ItemType Directory -Force -Path $picturesFolder | Out-Null
foreach ($name in $files) {
  $target = if ($name -eq 'cover.jpg') { Join-Path $TargetFolder $name } else { Join-Path $picturesFolder $name }
  Save-Prepared (Resolve-Path -LiteralPath (Join-Path $SourceFolder $name)).Path ([IO.Path]::GetFullPath($target))
}
$coverSource = (Resolve-Path -LiteralPath (Join-Path $SourceFolder 'cover.jpg')).Path
Save-Prepared $coverSource ([IO.Path]::GetFullPath((Join-Path $TargetFolder 'cover-thumb.jpg'))) $thumbWidth $thumbHeight $thumbQuality
Save-InsideAvailable
Write-Host "Prepared cover, cover thumbnail and $PageCount pictures in $TargetFolder"
