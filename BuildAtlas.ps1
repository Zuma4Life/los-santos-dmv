param([Parameter(Mandatory=$true)][string]$Source,[string]$Destination="$PSScriptRoot/Plugins/RoadTest/Satellite.bin")
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
$inputSheet=[System.Drawing.Bitmap]::FromFile((Resolve-Path $Source))
try {$map=[Drawing.Bitmap]::new($inputSheet)}finally{$inputSheet.Dispose()}
try {
 if($map.Width -ne 8192 -or $map.Height -ne 8192){throw "The DMV calibration requires the 8192 x 8192 satellite sheet."}
 $codec=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object MimeType -eq 'image/jpeg'
 $opt=[Drawing.Imaging.EncoderParameters]::new(1)
 $opt.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]95)
 $writer=[IO.BinaryWriter]::new([IO.File]::Create($Destination))
 try {
  $writer.Write([int]8192)
  $writer.Write([byte[]]::new(257*4))
  $offsets=[Collections.Generic.List[int]]::new()
  for($row=0;$row -lt 16;$row++){
   for($col=0;$col -lt 16;$col++){
    $tile=$map.Clone([Drawing.Rectangle]::new(($col*512),($row*512),512,512),[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $stream=[IO.MemoryStream]::new()
    try {
     $tile.Save($stream,$codec,$opt)
     $offsets.Add($writer.BaseStream.Position)
     $writer.Write($stream.ToArray())
    }finally{$stream.Dispose();$tile.Dispose()}
   }
  }
  $offsets.Add($writer.BaseStream.Position)
  $writer.BaseStream.Position=4
  foreach($v in $offsets){$writer.Write($v)}
 }finally{$writer.Dispose();$opt.Dispose()}
}finally{$map.Dispose()}