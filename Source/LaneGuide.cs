using System;
using Rage;
using System.Windows.Forms;
public static partial class EntryPoint {
 static Blip trainingRoad;
 static int laneWaitMs,laneClock,laneLog,roadScanAt;
 static bool routed;
 static string laneStatus="Finding suitable road";
 static bool resumeLane,trafficHold;
 static string priorOrder;
 static bool LaneWindow(){return Rules.LaneWindow(junction,turnDistance,speed);}
 static void RemoveRoad(){
  if(trainingRoad!=null&&trainingRoad.Exists())trainingRoad.Delete();
  trainingRoad=null;
 }
 static void ClearLaneGuide(){
  RemoveRoad();routed=false;laneStatus="Finding suitable road";laneWaitMs=laneClock=laneLog=roadScanAt=0;
  resumeLane=trafficHold=false;priorOrder=null;
 }
 static bool LaneReadyToAsk(){
  return gear==1&&step==8&&signal==0&&!hazards&&Math.Abs(steering)<.26f&&Now>=hazardUntil&&
    Now>=priorityUntil&&Now>=emergencyUntil&&Now>=brakeUntil&&player==null&&pendingVoice<0&&Now>=voiceUntil;
 }
 static bool LessonSide(){
  if(phase==3&&paper.Completed==0)return leftLane||rightLane;
  return deck[paper.Completed]>0?leftLane:rightLane;
 }
 static void LanePrompt(){
  laneStatus=AtSignal()||speed<3?"Waiting for traffic":trainingRoad!=null?"Follow marked route":!LaneWindow()?"Clear the junction":LessonSide()?"Waiting for a gap":"Finding suitable road";
  if(AtSignal())prompt="Wait for the light. The lane exercise will continue.";
  else if(speed<3)prompt="Stay in your lane until traffic moves.";
  else if(!LaneWindow())prompt="Continue through the junction when clear.";
  else if(trainingRoad!=null)prompt="Follow the marked route or press U to find your own road.";
  else if(signal!=0&&phase==3)prompt="Cancel the indicator once your manoeuvre is complete.";
  else if(speed>=limit)prompt="Ease below the speed limit before the lane change.";
  else if(LessonSide())prompt="Hold your lane. Wait for a safe gap in traffic.";
  else prompt="Find a road with two lanes going your way.";
 }
 static void GuideLaneLesson(){
  int dt=laneClock==0?0:Math.Max(0,Math.Min(300,Now-laneClock));laneClock=Now;
  if(Now>=laneLog){
   laneLog=Now+5000;
   Game.LogTrivial("DMV lane lesson order="+deck[paper.Completed]+" lanes="+leftLane+"/"+rightLane+
    " open="+leftOpen+"/"+rightOpen+" junction="+turnDistance+" red="+AtSignal()+" wait="+laneWaitMs);
  }
  bool suitable=LessonSide();
  laneWaitMs=Rules.LessonWait(laneWaitMs,dt,suitable,speed<=4||AtSignal()||gear!=1);
  if(trainingRoad!=null){
   if(!trainingRoad.Exists()){RemoveRoad();routed=false;roadScanAt=Now+6500;}
   else if(phase==3&&Tap(Keys.U))RemoveRoad();
   else if(Rules.ReachedRoad(Vector3.Distance(car.Position,trainingRoad.Position),car.Position.Z-trainingRoad.Position.Z,AtSignal()||speed<3))RemoveRoad();
  }
  if(!routed&&laneWaitMs>=2200&&!suitable&&Now>=roadScanAt&&trainingRoad==null&&!AtSignal()&&LaneWindow()){
   roadScanAt=Now+6500;FindTrainingRoad();
  }
  LanePrompt();
 }
 static void FindTrainingRoad(){
  // Sample road segments in expanding rings. Require a same-direction pair,
  // not two lanes divided by a centre line. Keep the player's waypoint intact.
  var p=car.Position;float best=float.MaxValue;Vector3 target=p;
  for(int n=0;n<25;n++){
   var q=n==0?p:p+Axis((n-1)%8*45f)*new[]{85f,205f,390f}[(n-1)/8];
   Vector3 a,b;int fw,rev;float median;
   if(!N.x132F52BBA570FE92<bool>(q.X,q.Y,q.Z,28f,2,out a,out b,out fw,out rev,out median,false))continue;
   if(Math.Max(fw,rev)<2)continue;
   var mid=(a+b)*.5f;
   float dist=Vector3.Distance(mid,p);
   if(dist<35||dist>520||Math.Abs(mid.Z-p.Z)>28)continue;
   int density,flags;
   if(!N.GET_VEHICLE_NODE_PROPERTIES<bool>(mid.X,mid.Y,mid.Z,out density,out flags)||(flags&129)!=0)continue;
   var diff=b-a;
   float len=(float)Math.Sqrt(Dot(diff,diff));
   if(len<28)continue;
   var axis=diff*((fw>=2?1f:-1f)/len);
   float score=dist-Math.Min(120f,len)*.75f+80f*(1-Dot(axis,car.ForwardVector));
   if(score>=best)continue;
   var lane=mid+new Vector3(diff.Y,-diff.X,0)*((fw>=2?1:-1)*(Math.Min(6,Math.Max(0,median))*.5f+1.65f)/len);
   if(!N.IS_POINT_ON_ROAD<bool>(lane.X,lane.Y,lane.Z,car))continue;
   bool straight=true;
   for(int j=1;j<=3;j++){
    var test=lane+axis*(j*15);
    if(!N.IS_POINT_ON_ROAD<bool>(test.X,test.Y,test.Z,car)||
       !N.GET_VEHICLE_NODE_PROPERTIES<bool>(test.X,test.Y,test.Z,out density,out flags)||(flags&129)!=0){straight=false;break;}
   }
   if(straight){best=score;target=lane;}
  }
  if(best==float.MaxValue)return;
  routed=true;
  trainingRoad=new Blip(target);trainingRoad.Name="DMV lane practice";
  N.SET_BLIP_COLOUR(trainingRoad,3);
  if(!N.IS_WAYPOINT_ACTIVE<bool>())trainingRoad.IsRouteEnabled=true;
  Game.LogTrivial("DMV suggested multi-lane road "+target);
 }
 static bool HoldForTraffic(int cmd,int dt){
  bool lane=Math.Abs(cmd)==2&&turnAt==0;
  bool stopped=lane&&practice&&course==5&&speed<3||AtSignal()||speed<3&&(blocked||close!=0||Now<crossBusy);
  if(!stopped&&!resumeLane&&trafficHold){
   trafficHold=false;prompt=priorOrder??lastOrder;
  }
  bool gap=speed>10&&Now>=hazardUntil&&Now>=brakeUntil&&Now>=emergencyUntil&&
   Rules.ClearLane(cmd>0?leftLane:rightLane,cmd>0?leftOpen:rightOpen,Now,cmd>0?leftBusy:rightBusy);
  if(trainingRoad!=null)gap=false;
  bool waitingGap=lane&&practice&&course==5&&intentAt==0&&!gap&&Math.Abs(Dot(car.Position-origin,Axis(heading+90)))<.25f;
  if(!waitingGap&&!Rules.PauseOrder(stopped,lane,LaneWindow(),resumeLane,gap)){
   if(!resumeLane)return false;
   RemoveRoad();
   resumeLane=trafficHold=false;origin=car.Position;heading=car.Heading;lanePeak=0;intentAt=0;
   prompt=lastOrder;
   return false;
  }
  if(!trafficHold){priorOrder=prompt;trafficHold=true;}
  issued+=dt;safeGap=hadGap=false;clearSince=Now+1200;
  if(lane){
   resumeLane=true;
   if(!stopped&&practice&&course==5&&Now-laneClock>=175)GuideLaneLesson();
   if(!stopped&&Tap(Keys.U)){
    ClearLaneGuide();phase=3;next=Now+3000;intentAt=0;Speak(speech[24]);return true;
   }
  }
  if(stopped)prompt=AtSignal()?"Wait for the light. Your instruction is paused.":"Wait for traffic to move.";
  else if(!practice||course!=5)prompt="Stay in your lane until there is a safe gap beyond the junction.";
  return true;
 }
}
