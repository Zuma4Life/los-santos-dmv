using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;

public static class Atlas {
 public const float PixelsPerMetre=.66f;
 public static float East(float x){return 3756f+x*PixelsPerMetre;}
 public static float South(float y){return 5530f-y*PixelsPerMetre;}
 public const float HighDensity=8192f/4500f;
 public static float HighEast(float x){return (4140f+x)*HighDensity;}
 public static float HighSouth(float y){return (8400f-y)*HighDensity;}
 public static Bitmap Crop(string path,float x,float y,float zoom){
  if(zoom<=0||float.IsNaN(zoom))throw new ArgumentOutOfRangeException("zoom");
  float ratio=zoom/PixelsPerMetre,cx=East(x),cy=South(y);
  var result=new Bitmap(410,230);
  try{
   using(var reader=new BinaryReader(File.OpenRead(path)))
   using(var g=Graphics.FromImage(result)){
    int width=reader.ReadInt32();
    if(width!=8192&&width!=16384)throw new InvalidDataException("Satellite size");
    int columns=width/512,rows=width==16384?48:16;
    if(width==16384){cx=HighEast(x);cy=HighSouth(y);ratio=zoom/HighDensity;}
    if(cx<0||cy<0||cx>=width||cy>=rows*512)throw new InvalidDataException("Outside satellite coverage");
    int[] offsets=new int[rows*columns+1];
    for(int i=0;i<offsets.Length;i++)offsets[i]=reader.ReadInt32();
    g.Clear(Color.FromArgb(14,35,48));
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    using(var attr=new System.Drawing.Imaging.ImageAttributes()){
     attr.SetWrapMode(WrapMode.TileFlipXY);
     for(int row=0;row<rows;row++)for(int col=0;col<columns;col++){
      int n=row*columns+col;
      int left=(int)Math.Round(205+(col*512-cx)*ratio),right=(int)Math.Round(205+((col+1)*512-cx)*ratio);
      int top=(int)Math.Round(115+(row*512-cy)*ratio),bottom=(int)Math.Round(115+((row+1)*512-cy)*ratio);
      if(right<=0||bottom<=0||left>=410||top>=230)continue;
      int length=offsets[n+1]-offsets[n];
      if(length<1||length>2000000||offsets[n]<(offsets.Length+1)*4||offsets[n+1]>reader.BaseStream.Length)throw new InvalidDataException("Satellite index");
      reader.BaseStream.Position=offsets[n];
      using(var stream=new MemoryStream(reader.ReadBytes(length)))
      using(var tile=new Bitmap(stream))g.DrawImage(tile,Rectangle.FromLTRB(left,top,right,bottom),0,0,512,512,GraphicsUnit.Pixel,attr);
     }
    }
   }
   return result;
  }catch{result.Dispose();throw;}
 }
}