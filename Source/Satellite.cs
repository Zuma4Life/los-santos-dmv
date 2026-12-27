using System;
using System.IO;
using Rage;

public static partial class EntryPoint {
 static System.Drawing.Bitmap ReplayCrop(Vector3 centre,float zoom){
  string hd=Asset("Satellite16.bin");
  if(File.Exists(hd)){
   try{return Atlas.Crop(hd,centre.X,centre.Y,zoom);}
   catch(Exception e){Game.LogTrivial("DMV HD map fallback "+e.Message);}
  }
  return Atlas.Crop(Asset("Satellite.bin"),centre.X,centre.Y,zoom);
 }
 static bool DrawSatellite(Incident item,Vector3 centre){
  if(!item.loaded){
   item.loaded=true;
   string temp=Path.Combine(Path.GetTempPath(),"dmv-"+Guid.NewGuid().ToString("N")+".png");
   try{
    using(var crop=ReplayCrop(centre,item.zoom)){
     crop.Save(temp,System.Drawing.Imaging.ImageFormat.Png);
    }
    item.image=Game.CreateTextureFromFile(temp);
    Game.LogTrivial("DMV satellite "+centre+" zoom="+item.zoom);
   }catch(Exception e){Game.LogTrivial("DMV satellite unavailable "+e.Message);}
   finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
  }
  var texture=item.image;
  if(texture==null)return false;
  var rect=new System.Drawing.RectangleF(x0+782*scale,y0+81*scale,410*scale,230*scale);
  building.draws.Add(g=>g.DrawTexture(texture,rect));
  Box(782,81,410,230,System.Drawing.Color.FromArgb(66,4,13,22));
  Box(1162,85,24,22,ink);Label("N",1168,88,13,white);
  return true;
 }
}