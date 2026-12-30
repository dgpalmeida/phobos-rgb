# Render the planet from the studio header at each Windows icon resolution.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sizes = 16,20,24,32,40,48,64,128,256
$writer = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot '../src/Phobos.ico')))
$offset = 6 + 16*$sizes.Length
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$sizes.Length)
    $images = foreach ($size in $sizes) {
        $bmp = [Drawing.Bitmap]::new($size,$size)
        $g = [Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'
        $g.ScaleTransform($size/256,$size/256)
        $g.TranslateTransform(128,128)
        $g.RotateTransform(-29)
        $disk = [Drawing.Rectangle]::new(-98,-98,196,196)
        $brush = [Drawing.Drawing2D.LinearGradientBrush]::new($disk,[Drawing.Color]::FromArgb(255,179,82),[Drawing.Color]::FromArgb(206,35,31),100.0)
        $stroke = [Drawing.Pen]::new([Drawing.Color]::FromArgb(255,121,54),10)
        $shadow = [Drawing.Pen]::new([Drawing.Color]::FromArgb(30,17,25),23)
        $g.DrawEllipse($stroke,-133,-36,266,72)
        $g.FillEllipse($brush,$disk)
        $g.DrawArc($shadow,-133,-36,266,72,39,102)
        $g.DrawArc($stroke,-133,-36,266,72,0,180)
        $g.FillEllipse([Drawing.Brushes]::Cornsilk,99,-35,25,25)
        $ms = [IO.MemoryStream]::new()
        $bmp.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
        $writer.Write([byte]($size%256))
        $writer.Write([byte]($size%256))
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$ms.Length)
        $writer.Write([uint32]$offset)
        $offset += $ms.Length
        ,$ms.ToArray()
        foreach ($obj in $ms,$stroke,$shadow,$brush,$g,$bmp) { $obj.Dispose() }
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image) }
} finally { $writer.Dispose() }
