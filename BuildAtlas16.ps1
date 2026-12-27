param([Parameter(Mandatory=$true)][string]$Source,[string]$Destination="$PSScriptRoot/Plugins/RoadTest/Satellite16.bin")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
if(Test-Path -LiteralPath $Destination){throw 'Choose a new output file or back up the existing cache first.'}
$codec=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders()|Where-Object MimeType -eq 'image/jpeg'
$opt=[Drawing.Imaging.EncoderParameters]::new(1)
$opt.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]95)
$writer=[IO.BinaryWriter]::new([IO.File]::Open("$Destination.partial",[IO.FileMode]::CreateNew))
try {
 $writer.Write([int]16384)
 $writer.Write([byte[]]::new(1537*4))
 $offsets=[Collections.Generic.List[int]]::new()
 for($row=0;$row -lt 3;$row++){
  $images=@()
  try {
   foreach($column in 0,1){
    $file=Join-Path $Source "minimap_${row}_$column.png"
    $png=[Drawing.Image]::FromFile((Resolve-Path -LiteralPath $file).Path)
    try{$image=[Drawing.Bitmap]::new($png)}finally{$png.Dispose()}
    $images+=$image
    if($image.Width -ne 8192 -or $image.Height -ne 8192){throw "Expected 8192 x 8192 in $file"}
   }
   for($y=0;$y -lt 16;$y++){
    foreach($image in $images){
     for($x=0;$x -lt 16;$x++){
      $rect=[Drawing.Rectangle]::new(($x*512),($y*512),512,512)
      $tile=$image.Clone($rect,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
      $stream=[IO.MemoryStream]::new()
      try {
       $tile.Save($stream,$codec,$opt)
       $offsets.Add([int]$writer.BaseStream.Position)
       $writer.Write($stream.ToArray())
      }finally{$stream.Dispose();$tile.Dispose()}
     }
    }
   }
  }finally{foreach($image in $images){$image.Dispose()}}
 }
 $offsets.Add([int]$writer.BaseStream.Position)
 $writer.BaseStream.Position=4
 foreach($offset in $offsets){$writer.Write([int]$offset)}
}finally{$writer.Dispose();$opt.Dispose()}
[IO.File]::Move("$Destination.partial",$Destination)
