# Bundle the approved portrait as a multi-resolution Windows icon.
Add-Type -AssemblyName System.Drawing
$src = [System.Drawing.Bitmap]::FromFile((Join-Path $PSScriptRoot 'art\candidates\front-v1.png'))
$sizes = @(16,24,32,48,64,128,256)
$blocks = @()
try {
    foreach ($n in $sizes) {
        $bmp = [System.Drawing.Bitmap]::new($n,$n)
        $ctx = [System.Drawing.Graphics]::FromImage($bmp)
        $stream = [System.IO.MemoryStream]::new()
        try {
            $ctx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $ctx.DrawImage($src, [System.Drawing.Rectangle]::new(0,0,$n,$n),[System.Drawing.Rectangle]::new(283,4,337,337),[System.Drawing.GraphicsUnit]::Pixel)
            $bmp.Save($stream,[System.Drawing.Imaging.ImageFormat]::Png)
            $blocks += ,$stream.ToArray()
        } finally { $ctx.Dispose(); $bmp.Dispose(); $stream.Dispose() }
    }
} finally { $src.Dispose() }
$bw = [System.IO.BinaryWriter]::new([System.IO.File]::Create((Join-Path $PSScriptRoot 'art\shuangli.ico')))
try {
    $bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]$sizes.Length)
    $off = 6+16*$sizes.Length
    for($i=0;$i -lt $sizes.Length;$i++) {
        $n=[byte]($sizes[$i]%256)
        $bw.Write($n);$bw.Write($n);$bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]32)
        $bw.Write([uint32]$blocks[$i].Length);$bw.Write([uint32]$off)
        $off += $blocks[$i].Length
    }
    foreach ($block in $blocks){$bw.Write([byte[]]$block)}
} finally { $bw.Dispose() }
