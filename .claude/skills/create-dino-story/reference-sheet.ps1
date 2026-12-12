# Slice 610: puts a ChatGPT draw's reference pictures side by side on ONE labelled sheet, so the picture uses one file attachment
# (free accounts run out of attachments long before pictures): `pwsh reference-sheet.ps1 <out.jpg> <a.jpg> <b.jpg> ...`.
# Panels are numbered 1, 2, 3 ... in the order given, the number written above each; up to 3 sit in one row, more in a grid of
# 3 columns. Each picture is fitted whole into its panel (never stretched, never enlarged) and the sheet is at most 2048 px on its
# long side. Fails, writing nothing, when a picture is missing or fewer than 1 or more than 6 are given (prompts.md: at most 6 panels, or each is too small to hold a face). The last line printed is
# the sheet's full path.
param(
  [Parameter(Mandatory = $true, Position = 0)][string]$OutFile,
  [Parameter(Mandatory = $true, Position = 1, ValueFromRemainingArguments = $true)][string[]]$Pictures
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$maxSide = 2048
$maxPanels = 6
$columnsMax = 3
$labelHeight = 56
$gap = 12
$sheetQuality = 90L

function Get-Layout([int]$count, $sizes) {
  $columns = [math]::Min($count, $columnsMax)
  $rows = [math]::Ceiling($count / $columns)
  $cellWidth = [math]::Floor(($maxSide - ($columns + 1) * $gap) / $columns)
  $tallest = ($sizes | ForEach-Object { $_.Height / $_.Width } | Measure-Object -Maximum).Maximum
  $cellHeight = [math]::Ceiling($cellWidth * $tallest)
  $height = $rows * ($labelHeight + $cellHeight + $gap) + $gap
  $scale = [math]::Min(1.0, $maxSide / $height)
  [pscustomobject]@{
    Columns = $columns; Rows = $rows
    CellWidth = [int][math]::Floor($cellWidth * $scale); CellHeight = [int][math]::Floor($cellHeight * $scale)
    Label = [int][math]::Floor($labelHeight * $scale); Gap = [int][math]::Max(2, [math]::Floor($gap * $scale))
  }
}

function Get-Sizes([string[]]$files) {
  foreach ($file in $files) {
    $picture = [System.Drawing.Image]::FromFile($file)
    try { [pscustomobject]@{ Width = $picture.Width; Height = $picture.Height } } finally { $picture.Dispose() }
  }
}

function Add-Panel([System.Drawing.Graphics]$graphics, [string]$file, [int]$index, $layout, [System.Drawing.Font]$font) {
  $column = $index % $layout.Columns
  $row = [math]::Floor($index / $layout.Columns)
  $x = $layout.Gap + $column * ($layout.CellWidth + $layout.Gap)
  $y = $layout.Gap + $row * ($layout.Label + $layout.CellHeight + $layout.Gap)
  $graphics.DrawString("$($index + 1)", $font, [System.Drawing.Brushes]::Black, $x + 2, $y)
  $picture = [System.Drawing.Image]::FromFile($file)
  try {
    $fit = [math]::Min([math]::Min($layout.CellWidth / $picture.Width, $layout.CellHeight / $picture.Height), 1.0)
    $w = [int][math]::Floor($picture.Width * $fit)
    $h = [int][math]::Floor($picture.Height * $fit)
    $graphics.DrawImage($picture, [System.Drawing.Rectangle]::new($x + [int](($layout.CellWidth - $w) / 2), $y + $layout.Label, $w, $h))
  }
  finally { $picture.Dispose() }
}

function Save-Sheet([System.Drawing.Bitmap]$sheet, [string]$path) {
  $encoder = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
  $parameters = [System.Drawing.Imaging.EncoderParameters]::new(1)
  $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new([System.Drawing.Imaging.Encoder]::Quality, $sheetQuality)
  # Save next to the target, then move: a failed save never leaves a truncated JPEG at the real name.
  $temp = "$path.tmp"
  try {
    $sheet.Save($temp, $encoder, $parameters)
    Move-Item -LiteralPath $temp -Destination $path -Force
  }
  finally { if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp -Force } }
}

if ($Pictures.Count -lt 1 -or $Pictures.Count -gt $maxPanels) { throw "Give 1 to $maxPanels pictures, got $($Pictures.Count)." }
$missing = $Pictures | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) }
if ($missing) { throw "Missing picture: $($missing -join ', ')" }
$files = @($Pictures | ForEach-Object { (Resolve-Path -LiteralPath $_).Path })
$target = [IO.Path]::GetFullPath($OutFile)
$targetFolder = Split-Path -Parent $target
if (-not (Test-Path -LiteralPath $targetFolder -PathType Container)) { throw "Output folder not found: $targetFolder (create it first)" }
$layout = Get-Layout $files.Count @(Get-Sizes $files)
$width = $layout.Columns * ($layout.CellWidth + $layout.Gap) + $layout.Gap
$height = $layout.Rows * ($layout.Label + $layout.CellHeight + $layout.Gap) + $layout.Gap
$sheet = [System.Drawing.Bitmap]::new($width, $height)
try {
  $graphics = [System.Drawing.Graphics]::FromImage($sheet)
  $font = [System.Drawing.Font]::new('Segoe UI', [single][math]::Max(10, $layout.Label * 0.55), [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
  try {
    $graphics.Clear([System.Drawing.Color]::White)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    for ($i = 0; $i -lt $files.Count; $i++) { Add-Panel $graphics $files[$i] $i $layout $font }
  }
  finally { $font.Dispose(); $graphics.Dispose() }
  Save-Sheet $sheet $target
}
finally { $sheet.Dispose() }
Write-Host "Reference sheet with $($files.Count) panels ($width x $height)"
Write-Host $target
