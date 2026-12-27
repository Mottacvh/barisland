# Gera o icone.ico em vários tamanhos: a ilha em cima e a barra embaixo
Add-Type -AssemblyName System.Drawing
function Add-Caixa($g,$c1,$c2,$x,$y,$w,$h,$r){$d=2*[math]::Min($r,[math]::Min($w,$h)/2);$p=New-Object Drawing.Drawing2D.GraphicsPath
$p.AddArc($x,$y,$d,$d,180,90);$p.AddArc($x+$w-$d,$y,$d,$d,270,90);$p.AddArc($x+$w-$d,$y+$h-$d,$d,$d,0,90);$p.AddArc($x,$y+$h-$d,$d,$d,90,90);$p.CloseFigure()
$f=New-Object Drawing.RectangleF ($x-1),($y-1),($w+2),($h+2);$c=[Drawing.ColorTranslator]
$g.FillPath((New-Object Drawing.Drawing2D.LinearGradientBrush $f,$c::FromHtml($c1),$c::FromHtml($c2),60),$p)}
$tam=16,20,24,32,48,64,256;$png=@()
foreach($t in $tam){$e=$t/256;$b=New-Object Drawing.Bitmap $t,$t;$g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode='AntiAlias';$g.PixelOffsetMode='HighQuality'
# nos tamanhos pequenos as formas ficam maiores, para não sumirem
$k=if($t -le 32){1.35}else{1}
Add-Caixa $g '#3A3A46' '#26262E' (6*$e) (6*$e) (244*$e) (244*$e) (60*$e)
Add-Caixa $g '#17171C' '#0B0B0E' (10*$e) (10*$e) (236*$e) (236*$e) (56*$e)
Add-Caixa $g '#FFFFFF' '#FFFFFF' ((128-32*$k)*$e) (56*$e) (64*$k*$e) (24*$k*$e) 999
Add-Caixa $g '#8B5CF6' '#6D28D9' ((128-78*[math]::Min($k,1.15))*$e) (156*$e) (156*[math]::Min($k,1.15)*$e) (40*$k*$e) 999
$m=New-Object IO.MemoryStream;$b.Save($m,[Drawing.Imaging.ImageFormat]::Png);$png+=,$m.ToArray()}
$w=New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\icone.ico"))
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$tam.Count);$pos=6+16*$tam.Count
for($i=0;$i -lt $tam.Count;$i++){$w.Write([byte]($tam[$i]%256));$w.Write([byte]($tam[$i]%256));$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$png[$i].Length);$w.Write([uint32]$pos);$pos+=$png[$i].Length}
foreach($p in $png){$w.Write([byte[]]$p)};$w.Close()
