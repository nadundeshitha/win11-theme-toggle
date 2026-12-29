$ErrorActionPreference = 'Stop'

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$exePath = Join-Path $projectDir 'Win11ThemeToggle.exe'
$icoPath = Join-Path $projectDir 'app.ico'
$srcPath = Join-Path $projectDir 'Program.cs'

Add-Type -AssemblyName System.Drawing

function New-AppIcon {
    param([string]$OutputPath)

    $sizes = @(16, 32, 48, 256)
    $pngBlobs = New-Object System.Collections.ArrayList

    foreach ($sz in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap($sz, $sz)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = $sz * 0.06
        $d = $sz - ($pad * 2)

        # Rounded square dark-slate background
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $r = $sz * 0.22
        $rad2 = $r * 2
        $path.AddArc([float]$pad, [float]$pad, [float]$rad2, [float]$rad2, 180, 90)
        $path.AddArc([float]($pad + $d - $rad2), [float]$pad, [float]$rad2, [float]$rad2, 270, 90)
        $path.AddArc([float]($pad + $d - $rad2), [float]($pad + $d - $rad2), [float]$rad2, [float]$rad2, 0, 90)
        $path.AddArc([float]$pad, [float]($pad + $d - $rad2), [float]$rad2, [float]$rad2, 90, 90)
        $path.CloseFigure()

        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            (New-Object System.Drawing.PointF(0, 0)),
            (New-Object System.Drawing.PointF($sz, $sz)),
            [System.Drawing.Color]::FromArgb(255, 24, 34, 54),
            [System.Drawing.Color]::FromArgb(255, 15, 23, 42)
        )
        $g.FillPath($bgBrush, $path)

        # Split Light/Dark circle in center
        $cx = $sz / 2.0
        $cy = $sz / 2.0
        $cr = $sz * 0.30
        $circleRect = New-Object System.Drawing.RectangleF([float]($cx - $cr), [float]($cy - $cr), [float]($cr * 2), [float]($cr * 2))

        $sunBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 251, 191, 36))
        $moonBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 125, 211, 252))

        # Left half: Sun gold; Right half: Moon sky-blue
        $g.FillPie($sunBrush, $circleRect.X, $circleRect.Y, $circleRect.Width, $circleRect.Height, 90, 180)
        $g.FillPie($moonBrush, $circleRect.X, $circleRect.Y, $circleRect.Width, $circleRect.Height, 270, 180)

        $ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(200, 255, 255, 255), [float]([Math]::Max(1.0, $sz * 0.04)))
        $g.DrawEllipse($ringPen, $circleRect)

        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [void]$pngBlobs.Add(@{ Size = $sz; Bytes = $ms.ToArray() })

        $ms.Dispose()
        $ringPen.Dispose()
        $moonBrush.Dispose()
        $sunBrush.Dispose()
        $bgBrush.Dispose()
        $path.Dispose()
        $g.Dispose()
        $bmp.Dispose()
    }

    $fs = [System.IO.File]::Create($OutputPath)
    $bw = New-Object System.IO.BinaryWriter($fs)

    # ICO header
    $bw.Write([UInt16]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]$pngBlobs.Count)

    $offset = 6 + (16 * $pngBlobs.Count)
    foreach ($item in $pngBlobs) {
        $dim = if ($item.Size -ge 256) { [byte]0 } else { [byte]$item.Size }
        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([UInt16]1)
        $bw.Write([UInt16]32)
        $bw.Write([UInt32]$item.Bytes.Length)
        $bw.Write([UInt32]$offset)
        $offset += $item.Bytes.Length
    }

    foreach ($item in $pngBlobs) {
        $bw.Write($item.Bytes)
    }

    $bw.Dispose()
    $fs.Dispose()
}

Write-Host "Generating app icon..."
New-AppIcon -OutputPath $icoPath

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

Write-Host "Compiling Win11ThemeToggle.exe..."
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /out:$exePath `
    /win32icon:$icoPath `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    $srcPath

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built successfully: $exePath"
