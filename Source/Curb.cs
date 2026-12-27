using Rage;
using System;
public static partial class EntryPoint {
 static float curbAtMileage;
 static int curbProbe;
 static bool curbValid,curbRight;
 static string curbHint="";
 static bool Surface(float lateral,float longitudinal,out float z){
  var p=car.GetOffsetPosition(new Vector3(lateral,longitudinal,0));
  z=0;
  return N.GET_GROUND_Z_FOR_3D_COORD<bool>(p.X,p.Y,p.Z+1.5f,out z,false,false)&&Math.Abs(z-p.Z)<1.7f;
 }
 static bool ParkingStrip(float y,float offset=0){
  float a,b,c,d;
  return Road(-3.25f-offset,y)&&!Road(2.65f,y)&&Surface(-4.5f-offset,y,out a)&&Surface(-3.25f-offset,y,out b)&&
    Surface(-.75f,y,out c)&&Surface(.75f,y,out d)&&LaneRules.LevelEdge(a,b,c,d,offset);
 }
 static bool AtCurb(){
  if(step>8)return speed<1.5f;
  if(Now>=curbProbe){
   curbProbe=Now+200;
   bool clear=!junction&&!motorway&&!AtSignal()&&!(nearJunction&&Now<crossBusy);
   if(yard&&!Road(0,0)&&!Road(-1.8f,0)){
    curbValid=speed<1.5f&&mileage-curbAtMileage>=2;curbHint="Stop safely in the practice area";return curbValid;
   }
   bool road=Road(0,0)||Road(-.8f,0);
   bool leftRoad=Road(-1.8f,0);
   bool front=!Road(2.65f,1.45f),rear=!Road(2.65f,-1.45f);
   curbRight=!Road(2.45f,0)&&(front||rear);
   bool parallel=Road(-1f,2.6f)&&Road(-1f,-2.6f)&&!Road(3.6f,2.6f)&&!Road(3.6f,-2.6f);
   bool strip=false;
   if(clear&&curbRight&&speed<6&&car.IsOnAllWheels&&(!road||!leftRoad||!parallel)){
    strip=ParkingStrip(1.65f)&&ParkingStrip(-1.65f);
    if(!strip){
     // Check both wheel tracks and an extra sample for recessed bays.
     for(int i=0;i<2&&!strip;i++){
      float inset=i*1.05f;
      strip=Rules.Bay(clear,car.IsOnAllWheels,ParkingStrip(1.15f,inset),ParkingStrip(-1.15f,inset),
       ParkingStrip(0,inset),front&&rear&&Road(-3.25f-inset,2.5f)&&Road(-3.25f-inset,-2.5f));
     }
    }
    if(strip)road=leftRoad=parallel=true;
   }
   float travel=mileage-curbAtMileage;
   curbValid=Rules.CurbStop(clear,road,curbRight,leftRoad,parallel,travel,speed);
   curbHint=!clear?"Move clear of the junction or traffic lights":!road||!leftRoad?"Find a level bay closer to the traffic lane":
    !curbRight?"Move closer to the right curb":!parallel?"Straighten the car alongside the curb":
    travel<2?"Move forward a little farther":speed>=1.5f?"Bring the car to a complete stop":"";
   if(speed<1.5f&&practice&&curbHint!=lastCurbHint){
    Game.LogTrivial("DMV curb check "+(curbValid?"accepted":curbHint)+" level bay="+strip+" at "+car.Position);lastCurbHint=curbHint;
   }
  }
  return curbValid&&speed<1.5f;
 }
 static string lastCurbHint="";
 static string CurbTip(){
  if(phase!=4||step!=8||speed>6||paper.Completed>=deck.Length)return "";
  int command=deck[paper.Completed];
  if(command!=4&&command!=5)return "";
  if(!curbValid)return curbHint;
  return command==4?"Hold still   "+Math.Max(0,2-(Now-stable)*.001).ToString("0.0")+" s":"Press G to select Park";
 }
}
