param([string[]]$Frames)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$stage = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$layout = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'layout.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$bow = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'BackBow.png'))
$flags = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'BackFlags.png'))

try {
    foreach ($pose in $layout.poses) {
        if ($Frames -and $pose.name -notin $Frames) { continue }

        $plate = [Drawing.Bitmap]::new((Join-Path $PSScriptRoot "plates/$($pose.name).png"))
        $output = [Drawing.Bitmap]::new($plate.Width, $plate.Height, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $drawing = [Drawing.Graphics]::FromImage($output)
        $transform = [Drawing.Drawing2D.Matrix]::new()
        try {
            $drawing.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $drawing.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality

            $flagRatio = $layout.flags.scale
            $flagRect = [Drawing.Rectangle]::new(0, 0, $flags.Width, $flags.Height)
            $flagLayers = @(
                @{X = $pose.flagMount[0] + $layout.flags.rearOffset[0]
                  Y = $pose.flagMount[1] + $layout.flags.rearOffset[1]
                  Angle = $layout.flags.rearRotation}
                @{X = $pose.flagMount[0]; Y = $pose.flagMount[1]; Angle = $layout.flags.frontRotation}
            )
            foreach ($flag in $flagLayers) {
                $transform.Translate($flag.X, $flag.Y)
                $transform.Rotate($flag.Angle)
                $transform.Scale($flagRatio, $flagRatio)
                $transform.Translate(-$layout.flags.anchor[0], -$layout.flags.anchor[1])
                $drawing.Transform = $transform
                $drawing.DrawImage($flags, $flagRect)
                $transform.Reset()
            }
            $drawing.ResetTransform()

            # Draw flag cloth below the bow. The character then masks their shared attachment.
            if ($pose.mount) {
                $transform.Translate($pose.mount[0], $pose.mount[1])
                $transform.Rotate($pose.rotation)
                $transform.Scale($pose.scale, $pose.scale)
                $transform.Translate(-$layout.bow.grip[0], -$layout.bow.grip[1])
                $drawing.Transform = $transform
                $drawing.DrawImage($bow, [Drawing.Rectangle]::new(0, 0, $bow.Width, $bow.Height))
                $drawing.ResetTransform()
            }
            $drawing.DrawImageUnscaled($plate, 0, 0)

            $folder = if ($pose.name -in 'ContactA','PassingA','ContactB','PassingB') {
                'frames/SamuraiArcher'
            } else {
                'other-poses/SamuraiArcher'
            }
            $destination = Join-Path $stage "$folder/$($pose.name).png"
            $output.Save($destination, [Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $transform.Dispose()
            $drawing.Dispose()
            $output.Dispose()
            $plate.Dispose()
        }
    }
} finally {
    $flags.Dispose()
    $bow.Dispose()
}
