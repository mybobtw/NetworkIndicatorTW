# Generates app.ico (DIB entries 16/24/32/48, XP compatible) from Icons.Draw in the built exe.
Add-Type -AssemblyName System.Drawing
$asm = [Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot 'build\NetworkIndicatorTW.exe'))
$draw = $asm.GetType('Icons').GetMethod('Draw', [Reflection.BindingFlags]'NonPublic,Static')
$sizes = 16,24,32,48
$ms = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $ms
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$blobs = @()
foreach ($s in $sizes) {
  $bmp = $draw.Invoke($null, @(0, $true, $true, $false, $s))
  $rect = New-Object Drawing.Rectangle 0,0,$s,$s
  $bd = $bmp.LockBits($rect, 'ReadOnly', 'Format32bppArgb')
  $px = New-Object byte[] ($s*$s*4); [Runtime.InteropServices.Marshal]::Copy($bd.Scan0, $px, 0, $px.Length); $bmp.UnlockBits($bd)
  $b = New-Object IO.MemoryStream; $bw = New-Object IO.BinaryWriter $b
  $bw.Write([uint32]40); $bw.Write([int32]$s); $bw.Write([int32]($s*2)); $bw.Write([uint16]1); $bw.Write([uint16]32)
  $bw.Write([uint32]0); $bw.Write([uint32]($s*$s*4)); $bw.Write([int32]0); $bw.Write([int32]0); $bw.Write([uint32]0); $bw.Write([uint32]0)
  for ($y = $s-1; $y -ge 0; $y--) { $bw.Write($px, $y*$s*4, $s*4) }
  $stride = [int]([math]::Ceiling($s/32.0)*4)
  $bw.Write((New-Object byte[] ($stride*$s)))     # AND mask: all 0, alpha channel does the work
  $blobs += ,$b.ToArray()
}
$off = 6 + 16*$sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]
  $w.Write([byte]$s); $w.Write([byte]$s); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32)
  $w.Write([uint32]$blobs[$i].Length); $w.Write([uint32]$off); $off += $blobs[$i].Length
}
foreach ($b in $blobs) { $w.Write($b) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'src\app.ico'), $ms.ToArray())
'app.ico written'
