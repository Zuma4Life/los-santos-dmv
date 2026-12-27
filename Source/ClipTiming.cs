using System;
using System.IO;
public static class ClipTiming {
 public static int Milliseconds(string path){
  using(var reader=new BinaryReader(File.OpenRead(path))){
   var f=reader.BaseStream;
   if(reader.ReadUInt32()!=0x46464952)throw new InvalidDataException("Missing RIFF");
   f.Position=8;
   if(reader.ReadUInt32()!=0x45564157)throw new InvalidDataException("Missing WAVE");
   int rate=0;
   while(f.Position+8<=f.Length){
    uint tag=reader.ReadUInt32(),size=reader.ReadUInt32();
    long start=f.Position;
    if(start+size>f.Length)break;
    if(tag==0x20746d66&&size>=16){f.Position=start+8;rate=reader.ReadInt32();}
    if(tag==0x61746164&&rate>0)return (int)Math.Ceiling(1000.0*size/rate);
    f.Position=start+size+(size&1);
   }
   throw new InvalidDataException("Invalid WAV");
  }
 }
}
