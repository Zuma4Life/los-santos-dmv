using System;
using Rage;
public static partial class EntryPoint {
 static int lastQueue,priorityUntil,emergencyAt,emergencyUntil,crossingUntil,passAt,passStage,noPassUntil,passClearAt;
 static bool protectedWait;
 static bool inBox,enteredQueue,gapMarked,emergencyMarked;
 static Vehicle lead,responder,passing;
 static string priorityText="";
 static int priorityRank;
 static float passBearing;
 static Vector3 passStart,passRight;
 static void ResetSafety(){
  protectedWait=false;
  lead=responder=passing=null;inBox=enteredQueue=gapMarked=emergencyMarked=false;
  lastQueue=priorityUntil=emergencyAt=emergencyUntil=crossingUntil=passAt=passStage=noPassUntil=passClearAt=0;
  priorityRank=0;priorityText="";
 }
 static void Advise(string text,int rank){
  if(Now<priorityUntil&&rank<priorityRank)return;
  priorityRank=rank;priorityText=text;priorityUntil=Now+900;
 }
 static void PassWatch(Vehicle front,float distance){
  if(speed<10||junction||nearJunction||gear!=1||!Alive(passing)||Now-passAt>20000||
     Math.Abs(Assessment.Delta(passBearing,car.Heading))>32){
   passing=null;passStage=0;
  }
  if(junction||nearJunction||gear!=1||speed<10)return;
  if(passing==null){
   if(front!=null&&distance<32&&front.Speed>1&&car.Speed>front.Speed+.5f){
    passing=front;passStart=car.Position;passRight=car.RightVector;passBearing=car.Heading;passAt=Now;
   }
   return;
  }
  Vector3 d=passing.Position-car.Position;
  var forward=Axis(passBearing);
  float y=Dot(d,forward),x=Dot(d,passRight),offset=Dot(car.Position-passStart,passRight);
  if(Math.Abs(d.Z)>2.2f||Dot(passing.ForwardVector,forward)<.82f||Math.Abs(offset+x)>1.8f||Math.Abs(x)>6){
   passing=null;passStage=0;return;
  }
  if(passStage==0&&offset< -2.3f&&x>2&&Math.Abs(y)<6){
   passStage=1;passClearAt=0;
   Game.LogTrivial("DMV passing on left");
   if(Now<noPassUntil)Fault("Overtaking in a no passing zone",8);
  }
  if(passStage!=1)return;
  if(y< -5&&-y>4.5f+Math.Max(5,passing.Speed*1.15f)){
   if(passClearAt==0)passClearAt=Now;
   Advise("Check your right mirror and blind spot before returning",1);
  }else{passClearAt=0;Advise("Overtaking   Leave room before moving back",2);}
  if(y<0&&Math.Abs(x)<2.1f&&Math.Abs(offset)<2.1f){
   if(SafetyRules.CutIn(y,x,car.Speed,passing.Speed)&&Now>mergeAt){
    Fault("Cut in after overtaking",8);mergeAt=Now+5500;
   }else if(passClearAt>0)Game.LogTrivial("DMV safe return after pass");
   passing=null;passStage=0;
  }
 }
 static void RoadSafety(Vehicle[] vehicles,Ped[] walkers){
  if(yard||gear!=1||step!=8)return;
  var p=car.Position;var f=car.ForwardVector;var r=car.RightVector;
  float own=Dot(car.Velocity,f),distance=65,behind=-65;
  Vehicle front=null,emergency=null;
  bool queue=false;
  foreach(var v in vehicles){
   if(!Alive(v)||v==car||!Alive(v.Driver))continue;
   var d=v.Position-p;
   float y=Dot(d,f),x=Dot(d,r),alignment=Dot(v.ForwardVector,f);
   if(Math.Abs(d.Z)>2.2f)continue;
   if(y>1&&y<distance&&Math.Abs(x)<1.55f&&alignment>.82f){
    distance=y;front=v;
   }
   if(y>3&&y<27&&Math.Abs(x)<1.8f&&alignment>.82f&&v.Speed<1.25f)queue=true;
   if(y>behind&&SafetyRules.Siren(x,y,d.Z,alignment,Dot(v.Velocity,f)-own)&&v.Model.IsEmergencyVehicle&&v.HasSiren&&v.IsSirenOn){
    emergency=v;behind=y;
   }
  }
  if(front!=lead){lead=front;close=0;gapMarked=false;}
  if(front!=null&&SafetyRules.Gap(distance,own,Dot(front.Velocity,f))){
   if(close==0)close=Now;
   if(Now-close>700)Advise("Ease off   Leave more room behind the vehicle ahead",2);
   if(!gapMarked&&Now>grace&&Now-close>2700){Fault("Following too closely",5);gapMarked=true;}
  }else{close=0;gapMarked=false;}
  if(!junction){
   if(nearJunction&&queue){lastQueue=Now;Advise("Queue ahead   Wait until your exit is clear",3);}
   inBox=enteredQueue=blocked=false;blockedSince=0;
  }else{
   if(!inBox){inBox=true;enteredQueue=lastQueue>0&&Now-lastQueue<1700;lastQueue=0;}
   if(speed<1&&queue&&!protectedWait&&!car.IsStoppedAtTrafficLights){
    if(blockedSince==0)blockedSince=Now;
    if(!blocked&&SafetyRules.Blocked(queue,enteredQueue,true,false,Now-blockedSince)){
     Fault("Junction obstructed by entering a queue",6);blocked=true;
    }
   }else blockedSince=0;
  }
  if(emergency!=null){
   if(emergency!=responder){responder=emergency;emergencyAt=Now;emergencyMarked=false;}
   emergencyUntil=Now+2200;
   Advise("Emergency vehicle behind   Make space when clear",5);
   if(queue||junction||nearJunction||speed<12||!rightLane||behind< -18||car.IsStoppedAtTrafficLights){
    emergencyAt=Now;
   }else if(!emergencyMarked&&Now-emergencyAt>6500){
    bool clear=true;
    foreach(var v in vehicles)if(Alive(v)&&v!=car){
     var d=v.Position-p;float x=Dot(d,r);
     if(x>1.4f&&x<5.6f&&Math.Abs(d.Z)<2.5f&&Math.Abs(Dot(d,f))<24){clear=false;break;}
    }
    if(clear){Fault("Did not yield to emergency vehicle",8);emergencyMarked=true;}
    else emergencyAt=Now;
   }
  }else{responder=null;emergencyAt=0;}
  PassWatch(front,distance);
  foreach(var ped in walkers){
   if(!Alive(ped)||ped==me||ped==examiner||ped.IsDead||ped.IsInAnyVehicle(false))continue;
   var d=ped.Position-p;var v=ped.Velocity;
   float y=Dot(d,f),x=Dot(d,r);
   if(!SafetyRules.Pedestrian(x,y,d.Z,Dot(v,r),Dot(v,f),own))continue;
   Advise("Pedestrian crossing   Stop before the crossing",6);
   if(Now>=brakeUntil&&own>2&&y<2.4f+own*.95f&&Math.Abs(x)<2.5f&&
      (Now<crossingUntil||junction||nearJunction||Math.Abs(x)<1.35f)){
    Intervene("Pedestrian crossing in path");return;
   }
  }
 }
}
