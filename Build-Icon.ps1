$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$images = @()
foreach ($size in @(16, 24, 32, 48, 64, 128, 256)) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform($size / 256.0, $size / 256.0)
    $graphics.ScaleTransform(8, 8)
    $shape = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddArc(1, 1, 8, 8, 180, 90)
    $shape.AddArc(23, 1, 8, 8, 270, 90)
    $shape.AddArc(23, 23, 8, 8, 0, 90)
    $shape.AddArc(1, 23, 8, 8, 90, 90)
    $shape.CloseFigure()
    $fill = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Rectangle]::new(1, 1, 30, 30),
        [System.Drawing.ColorTranslator]::FromHtml('#493029'),
        [System.Drawing.ColorTranslator]::FromHtml('#1C1717'), 45.0)
    $graphics.FillPath($fill, $shape)
    $pen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#805044'), 0.7)
    $graphics.DrawPath($pen, $shape)
    $letter = [System.Drawing.Drawing2D.GraphicsPath]::new([System.Drawing.Drawing2D.FillMode]::Alternate)
    $letter.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(9,6), [System.Drawing.PointF]::new(21,6),
        [System.Drawing.PointF]::new(25,10), [System.Drawing.PointF]::new(24,15),
        [System.Drawing.PointF]::new(20,19), [System.Drawing.PointF]::new(25,26),
        [System.Drawing.PointF]::new(18,26), [System.Drawing.PointF]::new(13,20),
        [System.Drawing.PointF]::new(11,20), [System.Drawing.PointF]::new(10,26),
        [System.Drawing.PointF]::new(5,26)))
    $letter.AddPolygon([System.Drawing.PointF[]]@(
        [System.Drawing.PointF]::new(13,10), [System.Drawing.PointF]::new(12,15),
        [System.Drawing.PointF]::new(18,15), [System.Drawing.PointF]::new(20,13),
        [System.Drawing.PointF]::new(20,11), [System.Drawing.PointF]::new(19,10)))
    $ink = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Rectangle]::new(5, 6, 20, 20),
        [System.Drawing.ColorTranslator]::FromHtml('#FFB294'),
        [System.Drawing.ColorTranslator]::FromHtml('#F05232'), 55.0)
    $graphics.FillPath($ink, $letter)
    $memory = [System.IO.MemoryStream]::new()
    $bitmap.Save($memory, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += ,@{ Size = $size; Data = $memory.ToArray() }
    $memory.Dispose(); $ink.Dispose(); $letter.Dispose(); $pen.Dispose(); $fill.Dispose(); $shape.Dispose(); $graphics.Dispose(); $bitmap.Dispose()
}
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'Raizkin-logo.png'), [byte[]]($images | Where-Object { $_.Size -eq 256 } | Select-Object -First 1).Data)
$file = [System.IO.File]::Create((Join-Path $PSScriptRoot 'Raizkin.ico'))
$writer = [System.IO.BinaryWriter]::new($file)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($image in $images) {
        $dimension = if ($image.Size -eq 256) { 0 } else { $image.Size }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$image.Data.Length); $writer.Write([uint32]$offset)
        $offset += $image.Data.Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image.Data) }
} finally { $writer.Dispose(); $file.Dispose() }
