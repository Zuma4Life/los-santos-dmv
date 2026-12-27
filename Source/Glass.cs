using System;
using System.IO;
using System.Linq;
using Rage;
using System.Windows.Forms;
public static partial class EntryPoint {
 static readonly Rage.Object[] kit=new Rage.Object[7];
 static string variant {get{return new[]{"Premier","Premier","Asea","Primo","X32"}[model];}}
 static string[] kitNames {get{
  return KitFor(model);
 }}
 static string[] KitFor(int id){
  string p="rt_"+new[]{"prem","prem","asea","primo","x32"}[id]+"_";
  return new[]{p+"c",p+"l",p+"r","rt_roof",p+"c_bed",p+"l_bed",p+"r_bed"};
 }
 static readonly string[] mirrorNames={"Centre","Left","Right"};
 static readonly Vector3[] mounts=new Vector3[4];
 static bool custom { get { return model!=1; } }
 static bool kitReady;
 // Capture both pivots in the closed-door pose. Never recalculate them during
 // an adjustment: the glass and its fixed backing must share one door frame.
 sealed class MirrorRig {
  readonly int[] bones={-1,-1,-1,-1};
  readonly Vector3[] pivots=new Vector3[4];
  readonly Vehicle vehicle;
  public MirrorRig(Vehicle target){
   vehicle=target;
   for(int j=1;j<=2;j++){
    int bone=N.GET_ENTITY_BONE_INDEX_BY_NAME<int>(target,doors[j-1]);
    if(bone<0){Game.LogTrivial("DMV missing mirror door "+doors[j-1]);continue;}
    var p=N.GET_WORLD_POSITION_OF_ENTITY_BONE<Vector3>(target,bone);
    pivots[j]=N.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS<Vector3>(target,p.X,p.Y,p.Z);
    bones[j]=bone;
   }
  }
  public void Attach(Rage.Object part,int j,Vector3 mount,float tilt,float yaw){
   var p=mount-pivots[j];
   N.ATTACH_ENTITY_TO_ENTITY(part,vehicle,bones[j],p.X,p.Y,p.Z,tilt,0f,yaw,false,false,false,false,2,true);
  }
  public void LogDoors(){
   Game.LogTrivial("DMV mirror door bones left="+bones[1]+" right="+bones[2]+" before entry");
  }
 }
 static MirrorRig activeRig;
 static void RemoveKit(){
  ClearDecals(decals);kitReady=false;activeRig=null;
  for(int i=0;i<kit.Length;i++){
   var part=kit[i];
   kit[i]=null;
   if(Alive(part)){
    N.DETACH_ENTITY(part,false,false);
    if(Alive(part))part.Delete();
   }
  }
 }
 static float BaseYaw(int i){return ParkYaw(model,i);}
 static float ParkYaw(int id,int i){
  float a=id==0?26.55f:id==2?20.99f:21.29f;
  return i==0?-14f:i==1?a:-a;
 }
 static void FitPart(int i){FitGlass(i,i<3?az[i]:0,i<3?el[i]:0);}
 static void FitGlass(int i,float horizontal,float verticalAim){
  int j=i>=4?i-4:i;Vector3 m=mounts[j];
  // Optical normals are baked into each insert. The mount follows the casing.
  float yaw=j==3?0:BaseYaw(j),tilt=0;
  if(i<3){
   yaw+=horizontal*.5f;
   tilt=-verticalAim*.5f;
  }
  activeRig.Attach(kit[i],j,m,tilt,yaw);
  N.SET_ENTITY_COLLISION(kit[i],false,false);
  N.SET_ENTITY_LOD_DIST(kit[i],180);
 }
 static bool PrepareKit(){
  if(!custom)return true;
  uint[] hashes=Array.ConvertAll(kitNames,n=>new Model(n).Hash);
  foreach(uint h in hashes){
   bool streamed=N.IS_MODEL_IN_CDIMAGE<bool>(h),registered=N.IS_MODEL_VALID<bool>(h);
   Game.LogTrivial("DMV component "+h+" streamed "+streamed+" registered "+registered);
   if(!streamed||!registered){
    Game.LogTrivial("DMV unregistered component "+h);
    return false;
   }
  }
  foreach(uint h in hashes)N.REQUEST_MODEL(h);
  int untilLoaded=Now+4500;
  while(Array.Exists(hashes,h=>!N.HAS_MODEL_LOADED<bool>(h))){
   if(Now>untilLoaded)return false;
   GameFiber.Yield();
  }
  return true;
 }
 static void SpawnKit(){
  if(!custom)return;
  Dress(car,decals,model);
  activeRig=new MirrorRig(car);
  activeRig.LogDoors();
  N.SET_VEHICLE_WINDOW_TINT(car,0);
  car.LicensePlate="DMV 05";
  Vector3 min,max;
  N.GET_MODEL_DIMENSIONS(car.Model.Hash,out min,out max);
  mounts[3]=new Vector3(0,-.26f,RoofHeight(model,max.Z-.085f));
  Game.LogTrivial("DMV body "+min+" / "+max);
  for(int i=0;i<kit.Length;i++){
   kit[i]=new Rage.Object(new Model(kitNames[i]),car.Position);
   kit[i].IsPersistent=true;kit[i].IsCollisionEnabled=false;
   N.SET_ENTITY_VISIBLE(kit[i],i==3,false);
   if(i==3)FitPart(i);
  }
  foreach(string s in kitNames)N.SET_MODEL_AS_NO_LONGER_NEEDED(new Model(s).Hash);
 }
 static bool sedan {get{return model!=4;}}
 static string DimPath {get{return Asset(variant+"-fit.txt");}}
 static int checkFit;
 static DateTime fitTime;
 static void ReadFit(bool force){
  if(!force&&Now<checkFit)return;
  checkFit=Now+500;
  DateTime time=File.GetLastWriteTimeUtc(DimPath);
  if(!force&&time==fitTime)return;
  if(!File.Exists(DimPath))return;
  try{
   var parts=File.ReadAllText(DimPath).Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
   if(parts.Length!=10)return;
   var a=Array.ConvertAll(parts,x=>float.Parse(x,System.Globalization.CultureInfo.InvariantCulture));
   if(Array.Exists(a,x=>float.IsNaN(x)||Math.Abs(x)>1.6f))return;
   mounts[0]=new Vector3(a[0],a[1],a[2]);
   mounts[1]=new Vector3(-a[3],a[4],a[5]);
   mounts[2]=new Vector3(a[6],a[7],a[8]);
   mounts[3]=new Vector3(0,-.26f,RoofHeight(model,a[9]));
   fitTime=time;
  }catch(IOException){return;}catch(FormatException){return;}
  FitPart(3);
  if(!force){for(int i=0;i<3;i++){FitPart(i);FitPart(i+4);}}
  Game.LogTrivial("DMV fit "+string.Join(" ",mounts.Select(x=>x.ToString())));
 }
 static void MountGlass(){
  if(!custom){
   mounts[0]=new Vector3(0,.382f,.697f);mounts[1]=new Vector3(-.842f,.664f,.437f);mounts[2]=new Vector3(.842f,.664f,.437f);
   return;
  }
  ReadFit(true);
  for(int i=0;i<3;i++){

   FitPart(i+4);N.SET_ENTITY_VISIBLE(kit[i+4],true,false);
   FitPart(i);
   N.SET_ENTITY_VISIBLE(kit[i],true,false);
   if(!N.IS_ENTITY_ATTACHED_TO_ENTITY<bool>(kit[i],car)||!N.IS_ENTITY_ATTACHED_TO_ENTITY<bool>(kit[i+4],car))throw new Exception("Mirror mount failed "+i);
   Game.LogTrivial("DMV glass "+i+" "+mounts[i]+" aim "+az[i]+","+el[i]);
  }
  kitReady=true;
  Game.LogTrivial("DMV driver eye "+Eye+" / mirrors mounted");
 }
}
