<#
.SYNOPSIS
    Generates Assets\GW2Timers.ico, the multi-size application icon.

.DESCRIPTION
    Artwork for the GW2 Timers strip: a dark rounded surface with an amber
    hourglass, using the palette from MainWindow.xaml.

    The .ico contains 16/20/24/32/48/64 px frames as 32-bit DIBs and 128/256 px
    frames as PNGs - the usual mix for Windows shell, taskbar and installer use.

    Re-run after changing the drawing code:

        pwsh -File .\Assets\Generate-Icon.ps1

    Requires Windows (System.Drawing).
#>
[CmdletBinding()]
param(
    [string] $OutFile = (Join-Path $PSScriptRoot 'GW2Timers.ico')
)

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([float] $X, [float] $Y, [float] $W, [float] $H, [float] $Radius)

    $path  = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d     = 2 * $Radius
    $path.AddArc($X,           $Y,           $d, $d, 180, 90)
    $path.AddArc($X + $W - $d, $Y,           $d, $d, 270, 90)
    $path.AddArc($X + $W - $d, $Y + $H - $d, $d, $d,   0, 90)
    $path.AddArc($X,          $Y + $H - $d, $d, $d,  90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap {
    param([int] $Size)

    $bmp = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode      = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode    = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float] $Size

    # Dark rounded surface with the strip's muted border colour.
    $bgBrush   = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#10141B'))
    $bgPath    = New-RoundedRectPath 0.5 0.5 ($s - 1) ($s - 1) ($s * 0.22)
    $borderPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#3A4452'), [Math]::Max(1.0, $s * 0.018))
    $g.FillPath($bgBrush, $bgPath)
    $g.DrawPath($borderPen, $bgPath)

    # Amber hourglass: two trapezoids pinched at the neck. Chosen over a clock,
    # stopwatch and five-bar motif because it stays legible down to 16 px.
    $amberBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#FFE27A'))
    $top = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $top.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(0.29 * $s, 0.26 * $s),
        [System.Drawing.PointF]::new(0.71 * $s, 0.26 * $s),
        [System.Drawing.PointF]::new(0.535 * $s, 0.475 * $s),
        [System.Drawing.PointF]::new(0.465 * $s, 0.475 * $s)))
    $bottom = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $bottom.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(0.465 * $s, 0.525 * $s),
        [System.Drawing.PointF]::new(0.535 * $s, 0.525 * $s),
        [System.Drawing.PointF]::new(0.71 * $s, 0.74 * $s),
        [System.Drawing.PointF]::new(0.29 * $s, 0.74 * $s)))
    $g.FillPath($amberBrush, $top)
    $g.FillPath($amberBrush, $bottom)

    # Dark wedge inside the lower bulb so it reads as a vessel, not a solid triangle.
    $cutBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#10141B'))
    $wedge = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $wedge.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(0.44 * $s, 0.66 * $s),
        [System.Drawing.PointF]::new(0.56 * $s, 0.66 * $s),
        [System.Drawing.PointF]::new(0.50 * $s, 0.60 * $s)))
    $g.FillPath($cutBrush, $wedge)

    $wedge.Dispose(); $cutBrush.Dispose(); $bottom.Dispose(); $top.Dispose(); $amberBrush.Dispose()
    $borderPen.Dispose()
    $bgPath.Dispose(); $bgBrush.Dispose(); $g.Dispose()
    return $bmp
}

$sizes  = @(16, 20, 24, 32, 48, 64, 128, 256)
$pngAt  = @(128, 256)   # PNG-compressed frames for the large sizes

$frames = foreach ($size in $sizes) {
    $bmp = New-IconBitmap -Size $size

    if ($pngAt -contains $size) {
        $ms = [System.IO.MemoryStream]::new()
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [pscustomobject]@{ Size = $size; BitCount = 32; Data = $ms.ToArray() }
        $ms.Dispose()
    }
    else {
        # 32-bit DIB frame: BITMAPINFOHEADER + bottom-up BGRA pixels + AND mask.
        $rect   = [System.Drawing.Rectangle]::new(0, 0, $size, $size)
        $locked = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $stride = $locked.Stride
        $pixels = [byte[]]::new($stride * $size)
        [System.Runtime.InteropServices.Marshal]::Copy($locked.Scan0, $pixels, 0, $pixels.Length)
        $bmp.UnlockBits($locked)

        $maskStride = [int]([Math]::Floor(($size + 31) / 32) * 4)
        $ms = [System.IO.MemoryStream]::new()
        $bw = [System.IO.BinaryWriter]::new($ms)
        $bw.Write([int] 40)                                          # biSize
        $bw.Write([int] $size)                                       # biWidth
        $bw.Write([int] ($size * 2))                                 # biHeight (XOR + AND)
        $bw.Write([int16] 1)                                         # biPlanes
        $bw.Write([int16] 32)                                        # biBitCount
        $bw.Write([int] 0)                                           # biCompression
        $bw.Write([int] ($size * $size * 4 + $maskStride * $size))   # biSizeImage
        $bw.Write([int] 0); $bw.Write([int] 0)                        # pels per metre
        $bw.Write([int] 0); $bw.Write([int] 0)                        # clrUsed / clrImportant
        for ($y = $size - 1; $y -ge 0; $y--) {
            $bw.Write($pixels, $y * $stride, $size * 4)
        }
        $bw.Write([byte[]]::new($maskStride * $size))                # AND mask (alpha does the work)
        $bw.Flush()
        [pscustomobject]@{ Size = $size; BitCount = 32; Data = $ms.ToArray() }
        $bw.Dispose(); $ms.Dispose()
    }

    $bmp.Dispose()
}

$out = [System.IO.MemoryStream]::new()
$w   = [System.IO.BinaryWriter]::new($out)
$w.Write([int16] 0)                     # reserved
$w.Write([int16] 1)                     # type: icon
$w.Write([int16] $frames.Count)

$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $dim = if ($frame.Size -ge 256) { [byte] 0 } else { [byte] $frame.Size }
    $w.Write($dim)                     # width
    $w.Write($dim)                     # height
    $w.Write([byte] 0)                 # palette colour count
    $w.Write([byte] 0)                 # reserved
    $w.Write([int16] 1)                # planes
    $w.Write([int16] $frame.BitCount)
    $w.Write([int] $frame.Data.Length)
    $w.Write([int] $offset)
    $offset += $frame.Data.Length
}
foreach ($frame in $frames) { $w.Write([byte[]] $frame.Data) }
$w.Flush()

[System.IO.File]::WriteAllBytes($OutFile, $out.ToArray())
$w.Dispose(); $out.Dispose()

Write-Host ("Wrote {0} ({1} frames, {2:N0} bytes)" -f $OutFile, $frames.Count, (Get-Item -LiteralPath $OutFile).Length)
