param([Parameter(Mandatory)][string]$OutputFolder)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$layout=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'outlaw-layout.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$destination=(New-Item -ItemType Directory -Force $OutputFolder).FullName
$bow=[Drawing.Bitmap]::new((Resolve-Path -LiteralPath (Join-Path $PSScriptRoot $layout.bow)).Path)
try {
 foreach($row in $layout.frames) {
  $plate=[Drawing.Bitmap]::new((Join-Path $PSScriptRoot $row.plate))
  $pad=$row.pad
  $dest=[Drawing.Bitmap]::new($plate.Width+2*$pad,$plate.Height+2*$pad,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g=[Drawing.Graphics]::FromImage($dest)
  $matrix=[Drawing.Drawing2D.Matrix]::new()
  try {
   $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
   $g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceOver
   $matrix.Translate(($row.mount[0]+$pad),($row.mount[1]+$pad))
   $matrix.Rotate($row.rotation)
   $matrix.Scale($row.scale,$row.scale)
   $matrix.Translate(-$layout.grip[0],-$layout.grip[1])
   $g.Transform=$matrix
   $g.DrawImage($bow,[Drawing.Rectangle]::new(0,0,$bow.Width,$bow.Height))
   $g.ResetTransform()
   $g.DrawImageUnscaled($plate,$pad,$pad)
   $dest.Save((Join-Path $destination ($row.name+'.png')),[Drawing.Imaging.ImageFormat]::Png)
  } finally { $matrix.Dispose(); $g.Dispose(); $dest.Dispose(); $plate.Dispose() }
 }
} finally { $bow.Dispose() }

