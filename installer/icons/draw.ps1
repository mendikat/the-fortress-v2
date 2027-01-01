# Dibuja el icono del juego (una torre de noche, bajo la luna) en todos los tamaños. Solo hace falta si se cambia el dibujo.
Add-Type -AssemblyName System.Drawing
function New-Torre([int]$n)
{
    $b = New-Object Drawing.Bitmap $n, $n; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.ScaleTransform($n / 256, $n / 256)
    function Color($h) { [Drawing.ColorTranslator]::FromHtml($h) }
    function Brush($h) { New-Object Drawing.SolidBrush (Color $h) }
    function Poly($h, [single[]]$p) { $q = for ($i = 0; $i -lt $p.Count; $i += 2) { New-Object Drawing.PointF $p[$i], $p[$i + 1] }; $g.FillPolygon((Brush $h), [Drawing.PointF[]]$q) }
    $f = New-Object Drawing.Drawing2D.GraphicsPath; foreach ($a in @(4, 4, 180), @(196, 4, 270), @(196, 196, 0), @(4, 196, 90)) { $f.AddArc($a[0], $a[1], 56, 56, $a[2], 90) }; $f.CloseFigure()
    $g.FillPath((New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 0, 256), (Color '#0B1030'), (Color '#3A4A86')), $f); $g.SetClip($f)
    $g.FillEllipse((Brush '#55F4EFD8'), 148, 20, 92, 92); $g.FillEllipse((Brush '#F4EFD8'), 158, 30, 72, 72)
    Poly '#151A34' 0, 214, 60, 196, 190, 196, 256, 216, 256, 256, 0, 256
    $g.FillRectangle((Brush '#7C86A4'), 72, 104, 92, 130); $g.FillRectangle((Brush '#565F7E'), 72, 104, 34, 130)
    foreach ($x in 60, 92, 124, 156) { $g.FillRectangle((Brush $(if ($x -lt 92) { '#5E6786' } else { '#8C96B4' })), $x, 88, 20, 20) }; $g.FillRectangle((Brush '#8C96B4'), 60, 104, 116, 16); $g.FillRectangle((Brush '#5E6786'), 60, 104, 40, 16)
    Poly '#8E2F2A' 118, 14, 166, 90, 70, 90; Poly '#5F1D20' 118, 14, 104, 90, 70, 90
    $g.FillEllipse((Brush '#FFB53C'), 104, 136, 28, 28); $g.FillRectangle((Brush '#FFB53C'), 104, 150, 28, 32)
    $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddArc(100, 200, 36, 36, 180, 180); $p.AddLine(136, 236, 100, 236); $g.FillPath((Brush '#2A1A14'), $p)
    $g.Dispose(); $b
}
foreach ($p in @('StoreLogo', 50), @('Logo44', 44), @('Logo150', 150), @('logo64', 64)) { $b = New-Torre $p[1]; $b.Save("$PSScriptRoot\$($p[0]).png", 'Png'); $b.Dispose() }
# el .ico: una cabecera y los PNG uno detrás de otro
$sizes = 16, 24, 32, 48, 64, 128, 256; $pngs = foreach ($n in $sizes) { $m = New-Object IO.MemoryStream; $b = New-Torre $n; $b.Save($m, 'Png'); $b.Dispose(); , $m.ToArray() }
$w = New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\Fortress.ico")); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) { $s = [byte]($sizes[$i] % 256); $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$at); $at += $pngs[$i].Length }
foreach ($p in $pngs) { $w.Write([byte[]]$p) }; $w.Close()
