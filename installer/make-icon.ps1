# Erzeugt src\Zeiterfassung.App\app.ico (Uhr mit erfasster Zeit als Bogen) in 16–256 px.
# Aufruf: powershell -ExecutionPolicy Bypass -File installer\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot "..\src\Zeiterfassung.App\app.ico"
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256

function New-IconPng([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $f = $s / 256.0

    # Hintergrund: abgerundetes Quadrat, Petrol-Verlauf
    $r = 56 * $f; $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc(0, 0, 2*$r, 2*$r, 180, 90); $p.AddArc($s-2*$r, 0, 2*$r, 2*$r, 270, 90)
    $p.AddArc($s-2*$r, $s-2*$r, 2*$r, 2*$r, 0, 90); $p.AddArc(0, $s-2*$r, 2*$r, 2*$r, 90, 90); $p.CloseFigure()
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0,0)), ([System.Drawing.PointF]::new($s,$s)),
        ([System.Drawing.Color]::FromArgb(20,184,166)), ([System.Drawing.Color]::FromArgb(15,118,110))
    $g.FillPath($bg, $p)

    # Zifferblatt
    $c = 128 * $f; $rad = 84 * $f
    $g.FillEllipse([System.Drawing.Brushes]::White, $c-$rad, $c-$rad, 2*$rad, 2*$rad)

    # Erfasste Zeit: Bogen von 12 bis 4 Uhr (Bernstein)
    $arcW = [Math]::Max(2, 20 * $f); $ar = $rad - 2*$f - $arcW/2
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(245,158,11)), $arcW
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawArc($pen, $c-$ar, $c-$ar, 2*$ar, 2*$ar, -90, 120)

    # Zeiger (dunkles Petrol), ab 32 px zusätzlich Stundenstriche
    $ink = [System.Drawing.Color]::FromArgb(19,78,74)
    if ($s -ge 32) {
        $tick = New-Object System.Drawing.Pen $ink, ([Math]::Max(1.5, 8*$f)); $tick.StartCap = 'Round'; $tick.EndCap = 'Round'
        foreach ($a in 0, 90, 180, 270) {
            $t = $a * [Math]::PI / 180; $r1 = 50*$f; $r2 = 60*$f
            $g.DrawLine($tick, $c + $r1*[Math]::Sin($t), $c - $r1*[Math]::Cos($t), $c + $r2*[Math]::Sin($t), $c - $r2*[Math]::Cos($t))
        }
    }
    $hand = New-Object System.Drawing.Pen $ink, ([Math]::Max(1.6, 14*$f)); $hand.StartCap = 'Round'; $hand.EndCap = 'Round'
    $g.DrawLine($hand, $c, $c, $c, $c - 46*$f)                    # Minutenzeiger auf 12
    $g.DrawLine($hand, $c, $c, $c + 34*$f, $c + 20*$f)            # Stundenzeiger auf 4
    $dot = [Math]::Max(2, 12*$f)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $ink), $c-$dot, $c-$dot, 2*$dot, 2*$dot)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    if ($s -ge 256) { $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png) }
    else {
        # klassischer DIB-Eintrag (32 bpp BGRA, von unten nach oben + leere AND-Maske) – lesen alle Windows-Komponenten
        $bw = New-Object System.IO.BinaryWriter $ms
        $bw.Write([UInt32]40); $bw.Write([Int32]$s); $bw.Write([Int32]($s*2)); $bw.Write([UInt16]1); $bw.Write([UInt16]32)
        $bw.Write([UInt32]0); $bw.Write([UInt32]0); $bw.Write([Int32]0); $bw.Write([Int32]0); $bw.Write([UInt32]0); $bw.Write([UInt32]0)
        for ($y = $s - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $s; $x++) { $px = $bmp.GetPixel($x, $y); $bw.Write([byte]$px.B); $bw.Write([byte]$px.G); $bw.Write([byte]$px.R); $bw.Write([byte]$px.A) } }
        $bw.Write((New-Object byte[] ([int]([Math]::Ceiling($s / 32.0) * 4 * $s))))
        $bw.Flush()
    }
    $bmp.Dispose()
    return ,$ms.ToArray()
}

# ICO-Datei schreiben
$pngs = $sizes | ForEach-Object { ,(New-IconPng $_) }
$fs = [System.IO.File]::Create($out); $w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]$pngs[$i].Length); $w.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($png in $pngs) { $w.Write($png) }
$w.Close()
"geschrieben: $out"
