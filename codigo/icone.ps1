Add-Type -AssemblyName System.Drawing
$b=New-Object Drawing.Bitmap 256,256;$g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias'
function Add-Caixa($cor,$x,$y,$w,$h,$r){$p=New-Object Drawing.Drawing2D.GraphicsPath;$d=2*$r
$p.AddArc($x,$y,$d,$d,180,90);$p.AddArc($x+$w-$d,$y,$d,$d,270,90);$p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90);$p.AddArc($x,$y+$h-$d,$d,$d,90,90);$p.CloseFigure()
$g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($cor))),$p)}
Add-Caixa '#7C3AED' 8 8 240 240 50
Add-Caixa '#111111' 78 8 100 40 18
Add-Caixa '#FFFFFF' 36 172 184 44 20
Add-Caixa '#7C3AED' 60 184 20 20 6
Add-Caixa '#EA580C' 96 184 20 20 6
Add-Caixa '#16A34A' 132 184 20 20 6
$m=New-Object IO.MemoryStream;$b.Save($m,[Drawing.Imaging.ImageFormat]::Png);$png=$m.ToArray()
$f=[IO.File]::Create("$PSScriptRoot\icone.ico");$w=New-Object IO.BinaryWriter $f
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]1);$w.Write([byte[]](0,0,0,0));$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$png.Length);$w.Write([uint32]22);$w.Write($png);$w.Close()
