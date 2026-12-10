# One command per picture after its check (Slice 499; create-dino-story step 6, run by the illustrator once it has read the small copy):
#   pwsh picture-files.ps1 -Verdict pass -Folder <out folder> -Candidate cand-5.jpg -Name <cover|page> -Stem <stem> [-Page <p>] [-Group g1]
#        [-Reason "<why>"] [-PageCount <n>] [-Root <checkout>] [-BackupFolder <the brief's backup>] [-UserAskedRedo]
#   -Candidate must be in -Folder (refused otherwise) and must not already be named <Name> (a FAILED line, no change).
#   -Candidate is the file name from gemini-step's SAVED line (usually .jpg; it keeps its own extension, and the contact sheet only
#   counts <Name>.jpg, so a non-jpg picture shows up in the "contact sheet waits for" part of the line).
#   pass is refused when the book's art.md lists the page under "## Accepted by the user" and -UserAskedRedo is not given.
#   pwsh picture-files.ps1 -Verdict fail -Folder <out folder> -Candidate cand-5.jpg -Stem <stem> -Page <p> -Reason "<what was wrong>"
# pass: renames the candidate to <Name>.<ext> and its small copy to <Name>.small.jpg (never one without the other; a picture already
#   there is copied to <Folder>/previous first), deletes the line-70 overlay, logs `check-pass`; when -PageCount is given and the cover and
#   every page 1..N are all in the folder as .jpg, also rebuilds <Folder>/contact-sheet.jpg (otherwise it says what is still missing).
# fail: deletes the candidate, its small copy and its overlay and logs `check-fail` (a rejected picture is never kept).
# Prints ONE line. A picture-log error is one LOG WARNING in that line and never undoes the files. Exit 0 done; 1 the files were not changed.
#   -HiresOf <ChatGPT file> (Slice 535): log mode for the Real-ESRGAN high-res copy. -Candidate is the copy (in -Folder, already prepared), -HiresOf the
#   passed ChatGPT file it came from. Nothing is renamed or deleted; it only logs check-pass/check-fail with model `Real-ESRGAN x4plus`, group
#   `<-Group>-hires` and attachment = the ChatGPT file. Prints `LOGGED-HIRES <file> | logged <event>`.
param(
  [Parameter(Mandatory = $true)][ValidateSet('pass', 'fail')][string]$Verdict,
  [Parameter(Mandatory = $true)][string]$Folder,
  [Parameter(Mandatory = $true)][string]$Candidate,
  [string]$Name = '',
  [string]$Stem = '', [string]$Page = '', [string]$Group = '', [string]$Reason = '',
  [int]$PageCount = 0,
  [string]$HiresOf = '',
  [string]$Root = '',
  [string]$BackupFolder = '',   # where a replaced picture is copied; pass the brief's `backup` (the same folder gemini-step save uses). Default <Folder>/previous
  [switch]$UserAskedRedo   # only when the owner named this accepted page; otherwise a pass over an accepted page is refused
)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
. (Join-Path $here 'accepted-pages.ps1')
$checkout = (Resolve-Path (Join-Path $here '..\..\..')).Path   # this checkout, never the caller's folder
if (-not $Root) { $Root = $checkout }   # -Root is only where the picture log's docs/books lives (a test seam)

function Stop-Files([string]$message, [int]$code = 1) { Write-Host $message; exit $code }

# -Name and -Stem become path parts (Join-Path, Move-Item -Force): only the shapes the book folders use are allowed.
if ($Name -and $Name -notmatch '^(cover|back-cover|\d+)$') { Stop-Files "FAILED: -Name must be 'cover', 'back-cover' or a page number, not '$Name'" }
if ($Stem -and $Stem -notmatch '^[a-z0-9][a-z0-9-]*$') { Stop-Files "FAILED: -Stem may hold only lower-case letters, digits and hyphens, not '$Stem'" }

function Get-Companions([string]$candidatePath) {
  $directory = Split-Path -Parent $candidatePath
  $base = [System.IO.Path]::GetFileNameWithoutExtension($candidatePath)
  [pscustomobject]@{
    Directory = $directory
    Base = $base
    Small = Join-Path $directory "$base.small.jpg"
    # line70.ps1 names its overlay <picture leaf>.line70.png (cand-5.jpg.line70.png, cand-5.small.jpg.line70.png)
    Overlays = @(Get-ChildItem -LiteralPath $directory -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name.StartsWith("$base.", [System.StringComparison]::OrdinalIgnoreCase) -and $_.Name.EndsWith('.line70.png', [System.StringComparison]::OrdinalIgnoreCase) } |
        ForEach-Object { $_.FullName })
  }
}

# A picture already there is copied to <Folder>/previous first; an earlier backup is never overwritten (Get-FreeBackupName adds a timestamp/counter).
function Move-Aside([string]$target) {
  if (-not (Test-Path -LiteralPath $target)) { return }
  $previous = if ($BackupFolder) { $BackupFolder } else { Join-Path $Folder 'previous' }
  New-Item -ItemType Directory -Force -Path $previous | Out-Null
  $name = [System.IO.Path]::GetFileNameWithoutExtension($target)
  $copy = Get-FreeBackupName $previous $name ([System.IO.Path]::GetExtension($target))
  Copy-Item -LiteralPath $target -Destination $copy
}

# The book's "## Accepted by the user" list (its art.md, content/dino/<stem>/) is the same guard gemini-take-download.ps1 applies.
function Assert-PageNotAccepted([string]$pictureName) {
  if ($UserAskedRedo) { return }
  if (-not $Stem) { Stop-Files 'FAILED: -Stem is required for pass (it finds the book''s accepted pages); only -UserAskedRedo skips that check' }
  $target = Join-Path $Root "content\dino\$Stem\high-res\$pictureName.jpg"
  try { Assert-NotAccepted $target $false }
  catch { Stop-Files "FAILED: $($_.Exception.Message)" }
}

function Install-Candidate($candidateFile, $companions, [string]$pictureName) {
  $extension = $candidateFile.Extension
  $target = Join-Path $companions.Directory "$pictureName$extension"
  $targetSmall = Join-Path $companions.Directory "$pictureName.small.jpg"
  # An older <Name>.<other extension> would be picked instead of the new picture: found now, backed up and removed only after the move worked.
  $older = @(Get-ChildItem -LiteralPath $companions.Directory -File -ErrorAction SilentlyContinue |
    Where-Object { $_.BaseName -eq $pictureName -and $_.Extension -ne $extension -and $_.Name -notlike '*.small.jpg' -and $_.Extension -match '^\.(jpg|jpeg|png|webp)$' })
  Move-Aside $target
  Move-Aside $targetSmall
  # The small copy first, and put it back if the picture cannot move: never an unpaired picture.
  Move-Item -LiteralPath $companions.Small -Destination $targetSmall -Force
  try { Move-Item -LiteralPath $candidateFile.FullName -Destination $target -Force -ErrorAction Stop }
  catch {
    Move-Item -LiteralPath $targetSmall -Destination $companions.Small -Force
    Stop-Files "FAILED: could not move the picture to ${target}: $($_.Exception.Message)"
  }
  try { $older | ForEach-Object { Move-Aside $_.FullName; Remove-Item -LiteralPath $_.FullName -Force -ErrorAction Stop } }
  catch { Stop-Files "FAILED: the new picture is installed as ${target}, but an older copy could not be removed: $($_.Exception.Message)" }
  $companions.Overlays | ForEach-Object { Remove-Item -LiteralPath $_ -Force }
  $target
}

function Write-Check([string]$event, [string]$file) {
  $pageToLog = if ($Page) { $Page } else { $Name }
  if (-not $Stem -or -not $pageToLog) { return 'LOG WARNING: give -Stem and -Page (or -Name) to log this check; nothing was logged' }
  try {
    $fields = @{ Stem = $Stem; Page = $pageToLog; Event = $event; Group = $Group; File = $file; Reason = $Reason; By = 'illustrator'; Root = $Root }
    if ($HiresOf) {   # the Real-ESRGAN copy: its own model and group, the ChatGPT file it was enlarged from as the attachment
      $fields.Model = 'Real-ESRGAN x4plus'
      $fields.Group = if ($Group) { "$Group-hires" } else { 'hires' }
      $fields.Attachments = Split-Path -Leaf $HiresOf
    }
    $global:LASTEXITCODE = 0
    $line = & (Join-Path $checkout 'tools\dino\picture-log.ps1') 'add' @fields 6>&1 2>&1
    if ($LASTEXITCODE -ne 0) { return "LOG WARNING: picture-log add exited ${LASTEXITCODE}: $(($line | ForEach-Object { "$_" }) -join ' ')" }
    return "logged $event"
  }
  catch { return "LOG WARNING: picture log not written: $($_.Exception.Message)" }
}

function Update-ContactSheet([string]$target) {
  if ($PageCount -le 0) { return '' }
  $names = @('cover') + @(1..$PageCount | ForEach-Object { "$_" })
  $missing = @($names | Where-Object { -not (Test-Path -LiteralPath (Join-Path $Folder "$_.jpg") -PathType Leaf) })
  if ($missing.Count) { return " | contact sheet waits for $($missing -join ',')" }
  $sheet = Join-Path $Folder 'contact-sheet.jpg'
  $output = & pwsh -NoProfile -File (Join-Path $here 'contact-sheet.ps1') $Folder $PageCount $sheet 2>&1
  if ($LASTEXITCODE -ne 0) { return " | contact sheet FAILED: $(($output | ForEach-Object { "$_" }) -join ' ')" }
  " | contact sheet $sheet"
}

$candidatePath = if ([System.IO.Path]::IsPathRooted($Candidate)) { $Candidate } else { Join-Path $Folder $Candidate }
if (-not (Test-Path -LiteralPath $candidatePath -PathType Leaf)) { Stop-Files "FAILED: no candidate at $candidatePath" }
$candidateFile = Get-Item -LiteralPath $candidatePath
$companions = Get-Companions $candidateFile.FullName
# The rename, the backup and the contact sheet all work in -Folder: a candidate from another folder would install the picture where nothing looks for it.
$folderFull = [System.IO.Path]::GetFullPath($Folder).TrimEnd('\', '/')
if ([System.IO.Path]::GetFullPath($companions.Directory).TrimEnd('\', '/') -ne $folderFull) { Stop-Files "FAILED: the candidate $($candidateFile.FullName) is not in -Folder $Folder (give the file from the SAVED line, in the out folder)" }

if ($HiresOf) {
  # The ChatGPT file it was enlarged from must exist: a path, or a name in -Folder, in -Folder\chatgpt-png or in the out folder's chatgpt-png.
  $hiresSources = @($HiresOf, (Join-Path $Folder $HiresOf), (Join-Path (Join-Path $Folder 'chatgpt-png') $HiresOf), (Join-Path (Join-Path (Split-Path -Parent $folderFull) 'chatgpt-png') $HiresOf))
  if (-not ($hiresSources | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })) { Stop-Files "FAILED: no ChatGPT file '$HiresOf' to log the high-res copy of (give its path or its name in the out folder's chatgpt-png)" }
  # The ChatGPT file's name carries its page (cand-<page>-<timestamp>.png): a mistyped -Page would log the verdict on the wrong page.
  $hiresPage = if ($Page) { $Page } else { $Name }
  if ($hiresPage -and (Split-Path -Leaf $HiresOf) -notmatch "(?<![0-9])$([regex]::Escape($hiresPage))(?![0-9])") { Stop-Files "FAILED: the ChatGPT file '$(Split-Path -Leaf $HiresOf)' does not name page '$hiresPage' (-Page and -HiresOf must be the same picture)" }
  $hiresEvent = if ($Verdict -eq 'pass') { 'check-pass' } else { 'check-fail' }
  Stop-Files "LOGGED-HIRES $($candidateFile.Name) | $(Write-Check $hiresEvent $candidateFile.Name)" 0
}

if ($Verdict -eq 'fail') {
  # Only cand-* files are candidates: an installed picture (cover, 3, back-cover) or any other file (line-up, prompt) is never deleted.
  if ($companions.Base -notmatch '^cand-') { Stop-Files "FAILED: $($candidateFile.Name) is not a candidate (an installed picture or another file); fail deletes only cand-* files" }
  Remove-Item -LiteralPath $candidateFile.FullName -Force
  @($companions.Small) + $companions.Overlays | Where-Object { Test-Path -LiteralPath $_ } | ForEach-Object { Remove-Item -LiteralPath $_ -Force }
  Stop-Files "DELETED $($candidateFile.Name) | $(Write-Check 'check-fail' $candidateFile.Name)" 0
}

if (-not $Name) { Stop-Files 'FAILED: -Name (cover or the page number) is required for pass' }
if (-not (Test-Path -LiteralPath $companions.Small -PathType Leaf)) { Stop-Files "FAILED: no small copy at $($companions.Small) (a pass renames both files or neither)" }
if ($companions.Base -eq $Name) { Stop-Files "FAILED: $($candidateFile.Name) is already named $Name (an installed picture, not a candidate)" }
if ($companions.Base -notmatch '^cand-') { Stop-Files "FAILED: $($candidateFile.Name) is not a candidate (an installed picture or another file); pass renames only cand-* files" }
Assert-PageNotAccepted $Name
$installed = Install-Candidate $candidateFile $companions $Name
$leaf = Split-Path -Leaf $installed
Stop-Files "KEPT $leaf | $(Write-Check 'check-pass' $leaf)$(Update-ContactSheet $installed)" 0
