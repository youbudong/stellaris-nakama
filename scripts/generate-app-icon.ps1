# Generates assets/StellarisNakama.ico (multi-size) and assets/StellarisNakama.png.
# Run from Windows PowerShell 5.1:
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts/generate-app-icon.ps1
param(
    [string]$OutputDirectory = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function Get-HexColor {
    param([string]$Hex, [int]$Alpha = 255)
    $value = $Hex.TrimStart("#")
    return [System.Drawing.Color]::FromArgb(
        $Alpha,
        [Convert]::ToInt32($value.Substring(0, 2), 16),
        [Convert]::ToInt32($value.Substring(2, 2), 16),
        [Convert]::ToInt32($value.Substring(4, 2), 16))
}

function New-RoundedRectPath {
    param([float]$X, [float]$Y, [float]$Width, [float]$Height, [float]$Radius)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $Radius * 2.0
    $path.AddArc($X, $Y, $d, $d, 180, 90)
    $path.AddArc($X + $Width - $d, $Y, $d, $d, 270, 90)
    $path.AddArc($X + $Width - $d, $Y + $Height - $d, $d, $d, 0, 90)
    $path.AddArc($X, $Y + $Height - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-StarPath {
    param([float]$CenterX, [float]$CenterY, [float]$OuterRadius, [float]$InnerRadius)
    $points = [System.Collections.Generic.List[System.Drawing.PointF]]::new()
    for ($i = 0; $i -lt 8; $i++) {
        $angle = -90.0 + $i * 45.0
        if (($i % 2) -eq 0) {
            $radius = $OuterRadius
        } else {
            $radius = $InnerRadius
        }
        $radians = $angle * [Math]::PI / 180.0
        $points.Add([System.Drawing.PointF]::new(
            [float]($CenterX + $radius * [Math]::Cos($radians)),
            [float]($CenterY + $radius * [Math]::Sin($radians))))
    }
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddPolygon($points.ToArray())
    return $path
}

function Add-RadialGlow {
    param(
        $Graphics,
        [float]$CenterX,
        [float]$CenterY,
        [float]$RadiusX,
        [float]$RadiusY,
        [System.Drawing.Color]$CenterColor,
        [System.Drawing.Color]$EdgeColor)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddEllipse($CenterX - $RadiusX, $CenterY - $RadiusY, $RadiusX * 2.0, $RadiusY * 2.0)
    $brush = [System.Drawing.Drawing2D.PathGradientBrush]::new($path)
    $brush.CenterColor = $CenterColor
    $brush.SurroundColors = [System.Drawing.Color[]]@($EdgeColor)
    $Graphics.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()
}

function Add-Circle {
    param($Graphics, [float]$CenterX, [float]$CenterY, [float]$Radius, [System.Drawing.Color]$Color)
    $brush = [System.Drawing.SolidBrush]::new($Color)
    $Graphics.FillEllipse($brush, $CenterX - $Radius, $CenterY - $Radius, $Radius * 2.0, $Radius * 2.0)
    $brush.Dispose()
}

function Add-Ring {
    param($Graphics, [float]$CenterX, [float]$CenterY, [float]$Radius, [float]$Width, [System.Drawing.Color]$Color)
    $pen = [System.Drawing.Pen]::new($Color, $Width)
    $Graphics.DrawEllipse($pen, $CenterX - $Radius, $CenterY - $Radius, $Radius * 2.0, $Radius * 2.0)
    $pen.Dispose()
}

function Add-Line {
    param(
        $Graphics,
        [float]$X1,
        [float]$Y1,
        [float]$X2,
        [float]$Y2,
        [float]$Width,
        [System.Drawing.Color]$Color)
    $pen = [System.Drawing.Pen]::new($Color, $Width)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $Graphics.DrawLine($pen, $X1, $Y1, $X2, $Y2)
    $pen.Dispose()
}

function New-IconBitmap {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new(
        $Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.ScaleTransform([float]($Size / 1024.0), [float]($Size / 1024.0))

        $background = New-RoundedRectPath -X 18 -Y 18 -Width 988 -Height 988 -Radius 216
        $backgroundBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
            [System.Drawing.RectangleF]::new(0, 0, 1024, 1024),
            (Get-HexColor "#1A2B5A"),
            (Get-HexColor "#070A17"),
            [float]60)
        $graphics.FillPath($backgroundBrush, $background)
        $backgroundBrush.Dispose()

        $graphics.SetClip($background)

        Add-RadialGlow -Graphics $graphics -CenterX 300 -CenterY 830 -RadiusX 430 -RadiusY 430 `
            -CenterColor (Get-HexColor "#7A4DFF" 95) -EdgeColor (Get-HexColor "#7A4DFF" 0)
        Add-RadialGlow -Graphics $graphics -CenterX 810 -CenterY 220 -RadiusX 420 -RadiusY 420 `
            -CenterColor (Get-HexColor "#2E7BFF" 88) -EdgeColor (Get-HexColor "#2E7BFF" 0)
        Add-RadialGlow -Graphics $graphics -CenterX 220 -CenterY 180 -RadiusX 360 -RadiusY 360 `
            -CenterColor (Get-HexColor "#FFFFFF" 18) -EdgeColor (Get-HexColor "#FFFFFF" 0)

        if ($Size -ge 64) {
            $stars = @(
                @(170, 245, 7, 190), @(845, 180, 6, 170), @(878, 760, 8, 180),
                @(150, 812, 6, 155), @(610, 120, 5, 130), @(430, 886, 5, 140),
                @(110, 500, 5, 125), @(906, 520, 5, 140)
            )
            foreach ($star in $stars) {
                Add-Circle -Graphics $graphics -CenterX $star[0] -CenterY $star[1] -Radius $star[2] `
                    -Color (Get-HexColor "#CFE7FF" $star[3])
            }
        }

        if ($Size -le 24) {
            $nodeRadius = 78.0
            $lineWidth = 48.0
            $ringWidth = 32.0
            $starOuter = 210.0
            $starInner = 82.0
        } elseif ($Size -le 48) {
            $nodeRadius = 64.0
            $lineWidth = 32.0
            $ringWidth = 30.0
            $starOuter = 202.0
            $starInner = 72.0
        } else {
            $nodeRadius = 52.0
            $lineWidth = 24.0
            $ringWidth = 26.0
            $starOuter = 196.0
            $starInner = 64.0
        }

        $orbitRadius = 336.0
        $nodeAngles = @(270.0, 30.0, 150.0)
        $nodes = [System.Collections.Generic.List[System.Drawing.PointF]]::new()
        foreach ($angle in $nodeAngles) {
            $radians = $angle * [Math]::PI / 180.0
            $nodes.Add([System.Drawing.PointF]::new(
                [float](512.0 + $orbitRadius * [Math]::Cos($radians)),
                [float](512.0 + $orbitRadius * [Math]::Sin($radians))))
        }

        Add-Ring -Graphics $graphics -CenterX 512 -CenterY 512 -Radius $orbitRadius `
            -Width 88 -Color (Get-HexColor "#3FD8FF" 34)
        foreach ($node in $nodes) {
            Add-Line -Graphics $graphics -X1 512 -Y1 512 -X2 $node.X -Y2 $node.Y `
                -Width ($lineWidth * 2.8) -Color (Get-HexColor "#3FD8FF" 38)
        }
        foreach ($node in $nodes) {
            Add-Line -Graphics $graphics -X1 512 -Y1 512 -X2 $node.X -Y2 $node.Y `
                -Width $lineWidth -Color (Get-HexColor "#7DEEFF" 210)
        }

        Add-Ring -Graphics $graphics -CenterX 512 -CenterY 512 -Radius $orbitRadius `
            -Width $ringWidth -Color (Get-HexColor "#72EBFF" 205)

        foreach ($node in $nodes) {
            Add-RadialGlow -Graphics $graphics -CenterX $node.X -CenterY $node.Y `
                -RadiusX ($nodeRadius * 2.1) -RadiusY ($nodeRadius * 2.1) `
                -CenterColor (Get-HexColor "#7DEEFF" 130) -EdgeColor (Get-HexColor "#7DEEFF" 0)
            Add-Circle -Graphics $graphics -CenterX $node.X -CenterY $node.Y -Radius $nodeRadius `
                -Color (Get-HexColor "#BDF8FF")
            Add-Circle -Graphics $graphics -CenterX $node.X -CenterY $node.Y -Radius ($nodeRadius * 0.42) `
                -Color (Get-HexColor "#FFFFFF")
        }

        Add-RadialGlow -Graphics $graphics -CenterX 512 -CenterY 512 -RadiusX 320 -RadiusY 320 `
            -CenterColor (Get-HexColor "#FFC857" 90) -EdgeColor (Get-HexColor "#FFC857" 0)
        Add-RadialGlow -Graphics $graphics -CenterX 512 -CenterY 512 -RadiusX 190 -RadiusY 190 `
            -CenterColor (Get-HexColor "#FFFFFF" 65) -EdgeColor (Get-HexColor "#FFFFFF" 0)

        $starPath = New-StarPath -CenterX 512 -CenterY 512 -OuterRadius $starOuter -InnerRadius $starInner
        $starBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
            [System.Drawing.RectangleF]::new(512 - $starOuter, 512 - $starOuter, $starOuter * 2.0, $starOuter * 2.0),
            (Get-HexColor "#FFFFFF"),
            (Get-HexColor "#FFBE4D"),
            [float]90)
        $graphics.FillPath($starBrush, $starPath)
        $starBrush.Dispose()

        $graphics.ResetClip()
        $borderPen = [System.Drawing.Pen]::new((Get-HexColor "#8FA6FF" 85), 8)
        $graphics.DrawPath($borderPen, $background)
        $borderPen.Dispose()
    } finally {
        $graphics.Dispose()
    }
    return $bitmap
}

function Get-PngBytes {
    param([System.Drawing.Bitmap]$Bitmap)
    $stream = [System.IO.MemoryStream]::new()
    try {
        $Bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
        return ,$stream.ToArray()
    } finally {
        $stream.Dispose()
    }
}

function Write-IcoFile {
    param([string]$Path, [System.Collections.IEnumerable]$Frames)
    $frameList = @($Frames)
    $stream = [System.IO.File]::Create($Path)
    $writer = [System.IO.BinaryWriter]::new($stream)
    try {
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]$frameList.Count)
        $offset = 6 + 16 * $frameList.Count
        foreach ($frame in $frameList) {
            $dimension = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
            $writer.Write([byte]$dimension)
            $writer.Write([byte]$dimension)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$frame.Bytes.Length)
            $writer.Write([uint32]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach ($frame in $frameList) {
            $writer.Write($frame.Bytes)
        }
    } finally {
        $writer.Dispose()
        $stream.Dispose()
    }
}

$scriptDirectory = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($scriptDirectory)) {
    $scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
}
$repositoryRoot = Split-Path -Parent $scriptDirectory
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repositoryRoot "assets"
}
[System.IO.Directory]::CreateDirectory($OutputDirectory) | Out-Null

$preview = New-IconBitmap -Size 512
$previewPath = Join-Path $OutputDirectory "StellarisNakama.png"
try {
    $preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    $preview.Dispose()
}

$iconSizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$frames = @()
foreach ($size in $iconSizes) {
    $bitmap = New-IconBitmap -Size $size
    try {
        $frames += [pscustomobject]@{
            Size = $size
            Bytes = (Get-PngBytes -Bitmap $bitmap)
        }
    } finally {
        $bitmap.Dispose()
    }
}

$iconPath = Join-Path $OutputDirectory "StellarisNakama.ico"
Write-IcoFile -Path $iconPath -Frames $frames

Write-Host "Wrote $iconPath"
Write-Host "Wrote $previewPath"
