using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Speech.Synthesis;
using Rage;
public static partial class EntryPoint {
 static int limit=60,brakeUntil,mergeAt,blockedSince,curbAt,probeAt;
 static bool nearJunction,approach,junction,motorway,offRoad,leftLane,rightLane,safeStop,blocked;
 static void ClearRoad(){
  ClearDecisions();ResetSafety();ResetLanes();ResetAwareness();ResetAssist();limit=60;brakeUntil=mergeAt=blockedSince=curbAt=probeAt=0;
  nearJunction=approach=junction=motorway=offRoad=leftLane=rightLane=safeStop=blocked=false;
  circuitReady=false;ResetExercise();
 }
 static bool Road(float side,float distance){
  var p=car.GetOffsetPosition(new Vector3(side,distance,0));
  return N.IS_POINT_ON_ROAD<bool>(p.X,p.Y,p.Z,car);
 }
 static int Properties(float distance){
  var p=car.GetOffsetPositionFront(distance);int density=0,flags=0;
  bool found=N.GET_VEHICLE_NODE_PROPERTIES<bool>(p.X,p.Y,p.Z,out density,out flags);
  return found?flags:0;
 }
 static void Survey(){
  if(Now<probeAt)return;
  probeAt=Now+500;
  int here=Properties(0);
  junction=(here&128)!=0;motorway=(here&64)!=0;
  turnDistance=0;nearJunction=approach=false;
  if(!yard&&!motorway){
   for(int i=8;i<=64;i+=8)if((Properties(i)&128)!=0){
    turnDistance=i;nearJunction=i<=24;approach=true;break;
   }
  }
  if(approachMemory.Ready(car.Position.X,car.Position.Y)&&practice&&detailed&&approach&&!junction&&phase==3&&slow!=0&&speed>8&&!AtSignal()&&queuedLesson==0&&Now>=voiceUntil){
   QueueLesson(36,0);
  }
  offRoad=(here&1)!=0&&!motorway;
  CheckDirection();
  limit=yard?30:Rules.Limit(motorway,offRoad);
  leftLane=Road(-3.5f,5)&&Road(-3.5f,19);
  rightLane=Road(3.5f,5)&&Road(3.5f,19);
  LaneSpace();
  safeStop=!junction&&!motorway&&Road(0,15);

 }
 // Look beyond the intersection, allowing for offset lanes and curved approaches.
 static bool EndOfRoad(){
  if(yard||motorway||!Road(0,0))return false;
  for(int i=16;i<=26;i+=10)
   if(Road(0,i)||Road(-4,i)||Road(4,i))return false;
  return Road(-8,7)||Road(8,7)||Road(-8,12)||Road(8,12)||!Road(0,9);
 }
 static bool Suitable(int cmd){
  if(!yard&&(Now<emergencyUntil||Now<priorityUntil&&priorityRank>=3))return false;
  if(yard)return cmd!=10||car.ForwardVector.Z>.045f;
  if(AtSignal()||Now<hazardUntil||!Rules.RouteReady(lastTask,cmd,Now-taskEnd,mileage-taskMiles))return false;
  if(ConflictsWithLane(cmd)||cmd==1&&RestrictedLeft())return false;
  if(Math.Abs(cmd)==1){
   return !motorway&&!junction&&!ExitQueue(cmd)&&Now>=crossBusy&&turnDistance>=Math.Max(24,speed*1.05f)&&
    Road(-Math.Sign(cmd)*8,turnDistance)&&Road(-Math.Sign(cmd)*12,turnDistance);
  }
  if(Math.Abs(cmd)==2)return LaneWindow()&&Rules.ClearLane(cmd>0?leftLane:rightLane,
   cmd>0?leftOpen:rightOpen,Now,cmd>0?leftBusy:rightBusy);
  if(cmd==6)return Now>=rearBusy&&Now>=crossBusy&&!approach&&safeStop&&speed>=20&&speed<=45&&!me.GetNearbyVehicles(8).Any(v=>Alive(v)&&v!=car&&Vector3.Distance(v.Position,car.Position)<26);
  if(cmd==3)return !EndOfRoad();
  return safeStop&&Now>=rightBusy&&!approach;
 }
 static bool Choose(){
  int first=paper.Completed;
  if(first==deck.Length-1){
   bool ok=Suitable(5);
   if(!ok)prompt="Continue until the right side is clear beyond the junction.";
   return ok;
  }
  if(shortLesson){
   int cmd=deck[first];if(Suitable(cmd))return true;
   if(Math.Abs(cmd)==2){
    if(first==0&&deck[1]==-cmd&&Suitable(-cmd)){deck[0]=-cmd;deck[1]=cmd;return true;}
    LanePrompt();return false;
   }
   prompt=cmd==3?"Follow the road until you have a clear stretch.":Math.Abs(cmd)==1?"Continue towards a safe junction.":"Continue until there is a safe place to stop.";return false;
  }
  for(int i=first;i<deck.Length-1;i++){
   if(!Suitable(deck[i]))continue;
   int t=deck[first];deck[first]=deck[i];deck[i]=t;return true;
  }
  if(yard)prompt="Find an uphill stretch for your hill start.";
  else if(Math.Abs(deck[first])==1)prompt="Continue towards a junction.";
  else if(Math.Abs(deck[first])==2)prompt="Continue to a wider road.";
  else prompt="Continue on a quiet local street at 20 to 45 km/h.";
  return false;
 }
 static bool replayQueryWarned;
 static void Traffic(){
  var vehicles=me.GetNearbyVehicles(16);
  var walkers=me.GetNearbyPeds(12);
  // The ped's nearby cache is capped and evicts actors even inside the replay map.
  Entity[] area=null;
  try{area=World.GetEntities(car.Position,ReplayRadius,GetEntitiesFlags.ConsiderGroundVehicles|GetEntitiesFlags.ConsiderHumanPeds);}
  catch(Exception ex){if(!replayQueryWarned){Game.LogTrivial("DMV replay using nearby cache: "+ex.Message);replayQueryWarned=true;}}
  if(area==null||area.Length==0)RecordMoment(vehicles,walkers);
  else RecordMoment(area.OfType<Vehicle>(),area.OfType<Ped>());
  Survey();
  ObserveTraffic(vehicles);
  ScanChoices(vehicles,walkers);
  RoadSafety(vehicles,walkers);
  if(phase>=5)return;
  if(posted>0&&!yard)limit=posted;

  if(Now<brakeUntil)return;
  Vector3 pos=car.Position;
  foreach(Ped p in walkers){
   if(!Alive(p)||p==examiner||p==me||p.IsDead||p.IsInAnyVehicle(false))continue;
   var d=p.Position-pos;
   if(gear==-1&&School.ReverseRisk(Dot(d,car.RightVector),Dot(d,car.ForwardVector),d.Z,-Dot(car.Velocity,car.ForwardVector),Dot(p.Velocity-car.Velocity,car.ForwardVector))){
    Intervene("Pedestrian behind reversing vehicle");return;
   }
   if(gear==1&&speed>5&&!Rules.BrakingInTime(previous,speed,speed/3.6f,Dot(d,car.ForwardVector),monitorMs,2.4f)&&Vector3.Dot(car.Velocity,car.ForwardVector)>1&&Rules.Conflict(Vector3.Dot(d,car.ForwardVector),Vector3.Dot(d,car.RightVector),d.Z,speed/3.6f)){
    Intervene("Pedestrian in path");return;
   }
  }
  foreach(Vehicle v in vehicles){
   if(!Alive(v)||v==car)continue;
   var d=v.Position-pos;
   float x=Vector3.Dot(d,car.RightVector),y=Vector3.Dot(d,car.ForwardVector);
   float closing=Dot(car.Velocity-v.Velocity,car.ForwardVector);
   if(gear==1&&Rules.Conflict(y,x,d.Z,closing)&&speed>16&&!Rules.BrakingInTime(previous,speed,closing,y,monitorMs,4.6f)){
    Intervene("Imminent collision");return;
   }

  }
  if(!car.IsOnAllWheels&&speed>8&&speed<40&&Now>curbAt&&N.HAS_ENTITY_COLLIDED_WITH_ANYTHING<bool>(car)){Fault("Possible curb strike",3);curbAt=Now+6000;}
 }
 static void Intervene(string why){
  brakeUntil=Now+2400;
  if(practice){Fault(why,12);Say("Brake now.");}

  else Finish("Examiner intervention - "+why);
 }
 static void DualBrake(){
  if(Now>=brakeUntil||car.Driver!=me)return;
  N.DISABLE_CONTROL_ACTION(0,71,true);
  if(gear<0||Dot(car.Velocity,car.ForwardVector)<-.2f){N.DISABLE_CONTROL_ACTION(0,72,true);N.SET_VEHICLE_HANDBRAKE(car,true);}
  else if(car.Speed>.5f)N.xE8A25867FBA3B05E(0,72,1f);
  else N.SET_VEHICLE_HANDBRAKE(car,true);
 }
}
