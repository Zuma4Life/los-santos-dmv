using System;
using System.IO;
using System.Windows.Forms;
using Rage;

public static partial class EntryPoint {
 const float LotHeading=292.249f;
 static int lotTick;
 static bool borrowed;
 static readonly Parked[] lineup={new Parked(),new Parked(),new Parked()};
 // Reference is the old lane-side line, one full bay behind the curb return.
 static readonly float[] inset={2.15f,2.15f,2.15f};
 static readonly bool[] measured=new bool[3];
 static Vector3 LaneReference(int i){
  return new Vector3(-544.7922f,-152.3134f,37.34375f)-Axis(LotHeading)*(9.8f+6.55f*i)+Axis(LotHeading-90)*1.70f;
 }
 static Vector3 Slot(int i){return LaneReference(i)+Axis(LotHeading-90)*inset[i];}
 static bool LocateCurb(int slot){
  if(measured[slot])return true;
  Vector3 origin=LaneReference(slot),right=Axis(LotHeading-90);
  N.REQUEST_COLLISION_AT_COORD(origin.X,origin.Y,origin.Z);
  float[] distances=new float[3];int valid=0;
  for(int j=0;j<3;j++){
   var start=origin+Axis(LotHeading)*((j-1)*1.75f);
   var z=new float[29];bool complete=true;
   for(int k=0;k<z.Length;k++){
    var p=start+right*(k*.2f);
    float h;
    if(!N.GET_GROUND_Z_FOR_3D_COORD<bool>(p.X,p.Y,p.Z+2f,out h,false,false)||!School.BayGround(p.Z,h)){complete=false;break;}
    z[k]=h;
   }
   if(complete)valid++;
   distances[j]=complete?School.CurbDistance(z):-1;
  }
  if(valid<2)return false;
  Array.Sort(distances);
  inset[slot]=School.BayInset(distances[1]);
  measured[slot]=true;
  Game.LogTrivial("DMV bay "+slot+" curb samples="+string.Join(",",distances)+" inset="+inset[slot]);
  return true;
 }
 static float RoofHeight(int id,float fallback){
  // Highest roof point under the sign minus the sign mesh's -75 mm base.
  return id==0?.980f:id==2?1.016f:id==3?.908f:fallback;
 }
 static bool Free(Vector3 p){
  if(N.IS_ANY_VEHICLE_NEAR_POINT<bool>(p.X,p.Y,p.Z,3.12f))return false;
  for(int j=-1;j<=1;j++){
   var q=p+Axis(LotHeading)*(1.75f*j);
   if(N.IS_ANY_PED_NEAR_POINT<bool>(q.X,q.Y,q.Z,1.5f))return false;
  }
  return true;
 }
 sealed class Parked {
  public int id=-1;
  public Vehicle vehicle;
  readonly Rage.Object[] trim=new Rage.Object[4],glass=new Rage.Object[7];
  public bool Ready(int index){return id==index&&Alive(vehicle);}
  public Vehicle Take(){
   ClearDecals(trim);ClearDecals(glass);
   var result=vehicle;vehicle=null;id=-1;return result;
  }
  public void Clear(){
   var v=Take();if(Alive(v))v.Delete();
  }
  public bool Place(float floor){
   Vector3 lo,hi;
   vehicle.Model.GetDimensions(out lo,out hi);
   if(!N.HAS_COLLISION_LOADED_AROUND_ENTITY<bool>(vehicle))return false;
   if(!N.SET_VEHICLE_ON_GROUND_PROPERLY<bool>(vehicle,5f))return false;
   if(!School.ParkedHeight(floor,vehicle.Position.Z,lo.Z))return false;
   N.SET_VEHICLE_HANDBRAKE(vehicle,true);
   N.SET_VEHICLE_ENGINE_ON(vehicle,false,true,true);
   N.SET_VEHICLE_DOORS_LOCKED(vehicle,2);
   N.FREEZE_ENTITY_POSITION(vehicle,true);
   return true;
  }
  public void Create(int index,int slot){
   Clear();
   var pos=Slot(slot);
   float floor;
   N.REQUEST_COLLISION_AT_COORD(pos.X,pos.Y,pos.Z);
   if(!N.GET_GROUND_Z_FOR_3D_COORD<bool>(pos.X,pos.Y,pos.Z+2f,out floor,false,false)||
      !School.BayGround(pos.Z,floor))return;
   pos=new Vector3(pos.X,pos.Y,floor+1.05f);
   var names=index==1?new string[0]:KitFor(index);
   var hashes=Array.ConvertAll(names,n=>new Model(n).Hash);
   foreach(var h in hashes)if(!N.IS_MODEL_VALID<bool>(h))return;
   var path=Asset(new[]{"Premier","Stock","Asea","Primo","X32"}[index]+"-fit.txt");
   if(index!=1&&!File.Exists(path))return;
   var f=index==1?new float[10]:Array.ConvertAll(File.ReadAllText(path).Split((char[])null,StringSplitOptions.RemoveEmptyEntries),s=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture));
   if(f.Length!=10)return;
   try{
    foreach(var h in hashes)N.REQUEST_MODEL(h);
    int until=Now+3000;
    while(Array.Exists(hashes,h=>!N.HAS_MODEL_LOADED<bool>(h))){
     if(Now>=until)return;
     GameFiber.Yield();
    }
    if(!Free(pos))return;
    vehicle=new Vehicle(new Model(models[index]),pos,LotHeading);
    vehicle.IsPersistent=true;vehicle.LicensePlate="DMV 0"+(index+1);
    N.SET_ENTITY_VISIBLE(vehicle,false,false);
    N.SET_VEHICLE_HANDBRAKE(vehicle,true);
    for(int attempt=0;!Place(floor);attempt++){
     if(attempt>=8){
      Game.LogTrivial("DMV queue retry "+slot+" ground="+floor+" body="+vehicle.Position.Z);
      Clear();return;
     }
     N.REQUEST_COLLISION_AT_COORD(pos.X,pos.Y,floor);
     GameFiber.Yield();
     if(!Alive(vehicle)||unloading)return;
    }
    N.SET_ENTITY_VISIBLE(vehicle,true,false);
    Game.LogTrivial("DMV queue grounded "+slot+" pavement="+floor+" body="+vehicle.Position.Z);
    Dress(vehicle,trim,index);
    if(index==1){id=index;return;}
    var rig=new MirrorRig(vehicle);
    for(int i=0;i<glass.Length;i++){
     var part=glass[i]=new Rage.Object(new Model(names[i]),pos);
     part.IsPersistent=true;part.IsCollisionEnabled=false;
     int j=i>=4?i-4:i;
     float x=j==3?0:(j==1?-1:1)*f[j*3],y=j==3?-.26f:f[j*3+1];
     float z=j==3?RoofHeight(index,f[9]):f[j*3+2];
     rig.Attach(part,j,new Vector3(x,y,z),0f,j==3?0f:ParkYaw(index,j));
    }
    id=index;Game.LogTrivial("DMV queue "+slot+" "+models[id]+" "+vehicle.Position);
   }catch(Exception e){Clear();Game.LogTrivial("DMV bay unavailable "+e.Message);}
   finally{foreach(var h in hashes)N.SET_MODEL_AS_NO_LONGER_NEEDED(h);}
  }
 }
 static void ClearLineup(){foreach(var p in lineup)p.Clear();}
 static bool filling;
 static readonly Random lotRandom=new Random();
 static void MaintainLineup(int choice=-1){
  if(unloading||filling)return;
  filling=true;
  try{
   lotTick=Now+1500;
   for(int i=0;i<3;i++){
    int wanted=School.QueueModel(i,choice,Alive(lineup[i].vehicle)?lineup[i].id:-1,availableCars,lotRandom);
    if(wanted<0||lineup[i].Ready(wanted))continue;
    if(!LocateCurb(i))continue;
    if(Alive(lineup[i].vehicle))lineup[i].Clear();
    if(Free(Slot(i)))lineup[i].Create(wanted,i);
   }
  }finally{filling=false;}
 }
 static void RefillAfterDeparture(){
  while(!unloading){
   GameFiber.Sleep(750);
   if(unloading||phase<2||phase>4||!Alive(car)||filling||Now<lotTick)continue;
   float dist=Vector3.Distance(car.Position,Slot(0));
   if(dist<10||dist>180||!Array.Exists(lineup,p=>!Alive(p.vehicle)))continue;
   try{MaintainLineup();}catch(Exception e){Game.LogTrivial("DMV refill "+e.Message);}
  }
 }
 // Separate fiber keeps the phone disabled even while models stream.
 static void PhoneGuard(){
  bool blocked=false;
  while(!unloading){
   if(panelOpen||phase==5||revealing||Now<returnUntil)blocked=true;
   else if(!Held(Keys.Up)&&!Held(Keys.Down)&&!Held(Keys.Left)&&!Held(Keys.Right)&&!Held(Keys.Return)&&!Held(Keys.Back))blocked=false;
   if(blocked){
    for(int group=0;group<=2;group++){
     N.DISABLE_CONTROL_ACTION(group,27,true);
     for(int id=172;id<=181;id++)N.DISABLE_CONTROL_ACTION(group,id,true);
    }
   }
   GameFiber.Yield();
  }
 }
}
