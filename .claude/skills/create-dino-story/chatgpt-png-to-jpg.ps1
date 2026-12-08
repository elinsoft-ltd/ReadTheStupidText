# Slice 535: a ChatGPT picture downloads as a .png. gemini-step.ps1 save runs this on it, so the contact sheet and high-res/<n>.jpg see a .jpg:
#   pwsh chatgpt-png-to-jpg.ps1 <picture.png> [-Quality 92] [-OriginalsFolder <folder>]
# Writes <picture>.jpg (JPEG quality 92) beside it, moves the original (any extension but .jpg/.jpeg) to <OriginalsFolder> (default <picture folder>/chatgpt-png,
# for the later Real-ESRGAN step) as <base>-<yyyyMMdd-HHmmssfff>.<ext>, a name no earlier original has, and prints the .jpg path as the last line.
# Nothing is deleted or overwritten. The .jpg is written only after the conversion worked, so a failure leaves the original where it was. A <base>.small.jpg is left as it is.
param(
  [Parameter(Mandatory = $true, Position = 0)][string]$Png,
  [int]$Quality = 92,
  [string]$OriginalsFolder = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = (Resolve-Path -LiteralPath $Png).Path
if ([System.IO.Path]::GetExtension($source).ToLowerInvariant() -in '.jpg', '.jpeg') { throw "already a .jpg: $source" }
$folder = [System.IO.Path]::GetDirectoryName($source)
$target = [System.IO.Path]::ChangeExtension($source, '.jpg')
if (-not $OriginalsFolder) { $OriginalsFolder = Join-Path $folder 'chatgpt-png' }

function Save-Jpeg([string]$from, [string]$to, [int]$quality) {
  $picture = [System.Drawing.Image]::FromFile($from)
  try {
    $encoder = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
    $parameters = [System.Drawing.Imaging.EncoderParameters]::new(1)
    $parameters.Param[0] = [System.Drawing.Imaging.EncoderParameter]::new([System.Drawing.Imaging.Encoder]::Quality, [long]$quality)
    $flat = [System.Drawing.Bitmap]::new($picture.Width, $picture.Height, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
      $flat.SetResolution($picture.HorizontalResolution, $picture.VerticalResolution)
      $canvas = [System.Drawing.Graphics]::FromImage($flat)
      try {
        $canvas.Clear([System.Drawing.Color]::White)   # transparent pixels become white, never black
        $canvas.DrawImage($picture, 0, 0, $picture.Width, $picture.Height)
      }
      finally { $canvas.Dispose() }
      $flat.Save($to, $encoder, $parameters)
    }
    finally { $flat.Dispose() }
  }
  finally { $picture.Dispose() }
}

$temp = "$target.new-$([guid]::NewGuid().ToString('N'))"
Save-Jpeg $source $temp $Quality
Move-Item -LiteralPath $temp -Destination $target -Force
New-Item -ItemType Directory -Force -Path $OriginalsFolder | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmssfff'
$keptName = "$([System.IO.Path]::GetFileNameWithoutExtension($source))-$stamp$([System.IO.Path]::GetExtension($source))"
Move-Item -LiteralPath $source -Destination (Join-Path $OriginalsFolder $keptName)   # no -Force: a name that exists is an error, never an overwrite
Write-Output $target
