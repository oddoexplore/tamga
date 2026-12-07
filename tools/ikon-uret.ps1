# Tamga logosunu çizer: assets\tamga-logo.png ve src\Tamga\Assets\Tamga.ico
# Motif: Kayı boyunun ok-yay tamgasının sadeleştirilmiş yorumu (iki yanda ok, ortada oklu yay).
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$assets = Join-Path $root 'assets'
$iconDir = Join-Path $root 'src\Tamga\Assets'
New-Item -ItemType Directory -Force $assets, $iconDir | Out-Null

function New-Logo([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)

    # Zemin: yuvarlatılmış kare, koyu degrade
    $r = [int]($S * 0.22); $d = $r * 2; $w = $S - 1
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90); $path.AddArc($w - $d, 0, $d, $d, 270, 90)
    $path.AddArc($w - $d, $w - $d, $d, $d, 0, 90); $path.AddArc(0, $w - $d, $d, $d, 90, 90); $path.CloseFigure()
    $rect = New-Object System.Drawing.Rectangle 0, 0, $S, $S
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(48, 53, 68)), ([System.Drawing.Color]::FromArgb(22, 23, 28)), 90
    $g.FillPath($bg, $path)
    $border = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(90, 120, 200)), ([Math]::Max(1, $S / 64))
    $g.DrawPath($border, $path)

    # Tamga: mavi, köşeli (oyma) çizgiler
    $pw = [Math]::Max(1.8, $S * 0.085)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(110, 165, 255)), $pw
    $pen.StartCap = 'Flat'; $pen.EndCap = 'Flat'; $pen.LineJoin = 'Miter'; $pen.MiterLimit = 4
    $fill = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 165, 255))
    function P([double]$v) { [single]($v * $S) }
    function Pt([double]$x, [double]$y) { New-Object System.Drawing.PointF (P $x), (P $y) }

    # yay: köşeli kupa, iki yan ok gövdesi
    $bow = [System.Drawing.PointF[]]@((Pt 0.27 0.30), (Pt 0.27 0.56), (Pt 0.50 0.74), (Pt 0.73 0.56), (Pt 0.73 0.30))
    $g.DrawLines($pen, $bow)
    # orta ok gövdesi (alta uzanır)
    $g.DrawLine($pen, (P 0.50), (P 0.88), (P 0.50), (P 0.24))
    # üçgen ok uçları
    foreach ($t in @(@(0.27, 0.30), @(0.73, 0.30), @(0.50, 0.24))) {
        $x = $t[0]; $y = $t[1]
        $tri = [System.Drawing.PointF[]]@((Pt $x ($y - 0.12)), (Pt ($x - 0.095) ($y + 0.02)), (Pt ($x + 0.095) ($y + 0.02)))
        $g.FillPolygon($fill, $tri)
    }
    # alt yatay işaret (koruma/mühür çizgisi)
    $g.DrawLine($pen, (P 0.38), (P 0.88), (P 0.62), (P 0.88))
    $g.Dispose()
    return $bmp
}

function Get-PngBytes($bmp) {
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    return , $ms.ToArray()
}

# Logo PNG
$big = New-Logo 512
$big.Save((Join-Path $assets 'tamga-logo.png'), [System.Drawing.Imaging.ImageFormat]::Png)

# ICO (PNG gömülü girişler)
$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($s in $sizes) { , @($s, (Get-PngBytes (New-Logo $s))) }
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($im in $images) {
    $s = $im[0]; $bytes = $im[1]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$bytes.Length); $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}
foreach ($im in $images) { $bw.Write([byte[]]$im[1]) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $iconDir 'Tamga.ico'), $ms.ToArray())
"Tamam: $assets\tamga-logo.png ve $iconDir\Tamga.ico"
