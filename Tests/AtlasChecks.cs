using System;
using System.IO;
using System.Drawing;
class AtlasChecks{
 static void Main(string[] args){
  string voice=Path.Combine(Path.GetDirectoryName(args[0]),"Voice");
  if(File.Exists(Path.Combine(voice,"M","Brief0.wav"))){
   foreach(string actor in new[]{"M","F"})for(int i=0;i<=8;i++){
    byte[] b=File.ReadAllBytes(Path.Combine(voice,actor,"Brief"+i+".wav"));
    if(b.Length<48044||b.Length>336044||BitConverter.ToInt16(b,20)!=1||BitConverter.ToInt16(b,22)!=1||
       BitConverter.ToInt32(b,24)!=24000||BitConverter.ToInt16(b,34)!=16||BitConverter.ToInt32(b,40)!=b.Length-44)
     throw new Exception("Briefing audio format");
   }
   Console.WriteLine("OK 18 briefing WAVs, mono PCM16 24 kHz");
  }
  if(Atlas.East(1)<=Atlas.East(0)||Atlas.South(1)>=Atlas.South(0))throw new Exception("orientation");
  int count=256;
  using(var file=new BinaryReader(File.OpenRead(args[0]))){
   int width=file.ReadInt32();
   if(width==16384)count=1536;
   int start=4*(count+2);
   if((width!=8192&&width!=16384)||file.ReadInt32()!=start)throw new Exception("header");
   for(int i=0;i<count;i++){
    int end=file.ReadInt32();
    if(end<=start||end>file.BaseStream.Length)throw new Exception("offset");
    long pos=file.BaseStream.Position;
    file.BaseStream.Position=start;
    using(var stream=new MemoryStream(file.ReadBytes(end-start)))
    using(var tile=new Bitmap(stream))if(tile.Width!=512||tile.Height!=512)throw new Exception("tile");
    file.BaseStream.Position=pos;
    start=end;
   }
  }
  using(var image=Atlas.Crop(args[0],-545.3f,-204.1f,1.5f)){
   if(image.Width!=410||image.Height!=230)throw new Exception("extent");
   if(args.Length>1){
    using(var g=Graphics.FromImage(image)){
     Action<float,float,Brush> plot=(x,y,b)=>g.FillEllipse(b,202+(x+545.3f)*1.5f,112-(y+204.1f)*1.5f,6,6);
     plot(-545.3f,-204.1f,Brushes.Aqua);
     plot(-546.25f,-148.75f,Brushes.Yellow);
     plot(-598,-163,Brushes.Red);plot(-601,-179.62f,Brushes.Red);
     plot(-515.77f,-150,Brushes.Red);plot(-467.58f,-233.93f,Brushes.Red);plot(-548.3f,-277.89f,Brushes.Red);
    }
    image.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
   }
  }
  using(var join=Atlas.Crop(args[0],count==256?(4096-Atlas.East(0))/Atlas.PixelsPerMetre:360f,count==256?(Atlas.South(0)-4096)/Atlas.PixelsPerMetre:-600f,2.15f)){
   for(int i=0;i<410;i++)if(join.GetPixel(i,115).A!=255)throw new Exception("tile seam");
  }
  Console.WriteLine("OK "+count+" satellite tiles, orientation, DMV crop and tile boundary");
 }
}