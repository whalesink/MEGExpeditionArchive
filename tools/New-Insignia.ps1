# Build the Explorer insignia for Windows and WPF with PowerShell (STA).
using namespace System.Windows
using namespace System.Windows.Media
using namespace System.Windows.Media.Imaging
using namespace System.IO

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore
$gold = [BrushConverter]::new().ConvertFromString('#F6CE68')
$ink = [BrushConverter]::new().ConvertFromString('#121519')

function New-InsigniaFrame([int]$size) {
    $visual = [DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([ScaleTransform]::new($size / 256, $size / 256))
    $small = $size -le 32
    $center = [Point]::new(128,128)
    $dc.DrawEllipse($ink, $null, $center, 127, 127)
    $rim = if ($small) { 12 } else { 7 }
    $dc.DrawEllipse($null, [Pen]::new($gold, $rim), $center, 127-$rim/2, 127-$rim/2)

    # Isometric marker above the eagle.
    $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M128,23 L157,38 128,53 99,38 Z
        M99,45 L125,59 V86 L99,72 Z M157,45 L131,59 V86 L157,72 Z'))

    # Each wing follows the same path, mirrored at the breast.
    foreach ($direction in @(1,-1)) {
        $dc.PushTransform([ScaleTransform]::new($direction,1,128,128))
        $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M20,91 L94,108 Q108,111 119,129 L128,137
            V201 L111,184 88,132 48,120 Q30,115 20,91 Z'))
        if ($small) {
            $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M34,124 L82,139 94,167 57,155 Q43,151 34,124 Z'))
        } else {
            $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M30,119 L84,136 91,152 49,139 Q38,135 30,119 Z
                M45,143 L94,158 100,172 65,162 Q53,159 45,143 Z'))
            $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M54,164 A82,82 0 0 0 128,210 L128,219 A91,91 0 0 1 43,161 Z'))
            $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M82,172 Q91,198 117,211 H108 Q86,199 74,170 Z'))
        }
        $dc.Pop()
    }
    $dc.DrawGeometry($gold, $null, [Geometry]::Parse('M96,122 Q108,120 111,107 Q114,94 127,94
        L142,94 146,99 Q158,99 158,111 L151,107 Q136,110 146,128
        L137,186 L128,201 L119,186 Z'))
    if (!$small) {
        $dc.DrawGeometry($ink, $null, [Geometry]::Parse('M126,98 L142,100 135,105 Z'))
    }
    $dc.Pop()
    $dc.Close()
    $bitmap = [RenderTargetBitmap]::new($size,$size,96,96,[PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [PngBitmapEncoder]::new()
    $encoder.Frames.Add([BitmapFrame]::Create($bitmap))
    $stream = [MemoryStream]::new()
    $encoder.Save($stream)
    return ,$stream.ToArray()
}

$frames = [ordered]@{}
foreach ($size in 256,128,96,64,48,40,32,24,20,16) {
    $frames.Add($size, (New-InsigniaFrame $size))
}
$path = Join-Path $PSScriptRoot '../Assets/MEG.ico'
[File]::WriteAllBytes((Join-Path $PSScriptRoot '../Assets/MEG.png'), $frames[[object]256])
$writer = [BinaryWriter]::new([File]::Create($path))
try {
    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($entry in $frames.GetEnumerator()) {
        $side = $entry.Key % 256
        $writer.Write([byte[]]@($side,$side,0,0,1,0,32,0))
        $writer.Write([int]$entry.Value.Length)
        $writer.Write([int]$offset)
        $offset += $entry.Value.Length
    }
    foreach ($png in $frames.Values) { $writer.Write([byte[]]$png) }
} finally { $writer.Dispose() }
