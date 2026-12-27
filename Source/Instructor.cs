using System;
using Rage;
public static partial class EntryPoint {

 static int calmSince,braceUntil,notesDue,heldAt,clearSince,openings,rearRiskUntil;
 static bool safeGap,hadGap,leadingTurn;
 static float firstTarget;
 static float turnTarget,approachBearing;
 static string landmark="";
 static void ClearInstructor(){
  calmSince=braceUntil=notesDue=heldAt=clearSince=openings=rearRiskUntil=0;
  safeGap=hadGap=leadingTurn=false;landmark="";
 }
 static void Posture(){
  if(!Alive(examiner))return;
  if(Now<braceUntil){
   float elapsed=Now-(braceUntil-960);
   float t=School.Smooth(elapsed/225)*School.Smooth((960-elapsed)/530);
   N.SET_IK_TARGET(examiner,4,car,-1,.54f+.12f*t,.13f+.36f*t,.23f+.205f*t,0,100,250);
   N.SET_IK_TARGET(examiner,3,car,-1,.27f-.045f*t,.12f+.09f*t,.21f+.06f*t,0,100,250);
   N.SET_IK_TARGET(examiner,1,car,-1,.34f,2f,.52f-.22f*t,0,170,310);
   return;
  }
  if(notesDue!=0&&Now>=notesDue&&Now>=priorityUntil&&Now>=hazardUntil&&!junction&&player==null){
   writeAt=Now+1300;notesDue=0;
  }
 }
 static bool QuietRoad(){
  bool busy=Now<hazardUntil||Now<emergencyUntil||Now<brakeUntil||Now<priorityUntil||junction||
   signal!=0||Math.Abs(steering)>.23f||Math.Abs(N.GET_ENTITY_ROTATION_VELOCITY<Vector3>(car).Z)>.16f||
   player!=null||pendingVoice>=0||Now<voiceUntil||Now<correctionUntil||AtSignal()||slow==0;
  if(busy)calmSince=0;else if(calmSince==0)calmSince=Now;
  return calmSince!=0&&Now-calmSince>=1700;
 }
 static void StartGuidance(int cmd){
  openings=clearSince=0;hadGap=safeGap=false;leadingTurn=false;landmark="";
  if(yard||Math.Abs(cmd)!=1)return;
  approachBearing=car.Heading;turnTarget=mileage+turnDistance;
  bool light=fixtureKind==2&&Math.Abs(Dot(post-car.Position,car.ForwardVector)-turnDistance)<19;
  landmark=light?"at the traffic lights":"at the next junction";
  // Only use an ordinal when two distinct junctions have been observed.
  if(practice&&coach&&!light&&turnDistance>=32&&turnDistance<=48&&rng.Next(3)==0){
   bool between=false;
   for(float p=turnDistance+8;p<=96;p+=8){
    if((Properties(p)&128)==0){between=true;continue;}
    if(!between)continue;
    if(p-turnDistance>=40&&Road(-cmd*9,p)&&Road(-cmd*12,p)&&Road(0,turnDistance+12)){
     leadingTurn=true;firstTarget=turnTarget;turnTarget=mileage+p;landmark="at the second junction";
    }
    break;
   }
  }
 }
 static bool TurnGuide(int cmd){
  if(yard||Math.Abs(cmd)!=1||turnAt!=0||landmark=="")return false;
  float leftToGo=turnTarget-mileage;
  if(leadingTurn&&mileage>firstTarget+10&&!junction){
   leadingTurn=false;landmark="at the next junction";
   lastOrder=speech[cmd>0?5:6];Speak(lastOrder);
  }
  if(leftToGo< -18||leftToGo>20&&Math.Abs(Assessment.Delta(approachBearing,car.Heading))>32){
   phase=3;next=Now+10000;Speak(speech[24]);return true;
  }
  return false;
 }
 static void WatchOpportunities(int cmd){
  if(yard||Math.Abs(cmd)!=2||turnAt!=0||step!=8||Now<clearSince)return;
  bool available=Rules.ClearLane(cmd>0?leftLane:rightLane,cmd>0?leftOpen:rightOpen,Now,cmd>0?leftBusy:rightBusy)
   &&speed>=16&&speed<limit&&LaneWindow()&&!AtSignal()&&Now>=priorityUntil&&Now>=hazardUntil&&Now>=emergencyUntil;
  if(!LaneWindow()||AtSignal()||speed<10||Now<hazardUntil||Now<brakeUntil){safeGap=hadGap=false;return;}
  if(!available){
   if(!safeGap)return;
   safeGap=false;
   if(hadGap&&signal==0&&intentAt==0&&Now-issued>8000&&++openings==3){
    if(practice)Note("Use the next safe gap. Press U if the change is unsafe.");
    else Fault("Repeated hesitation on clear lane changes",2);
   }
   clearSince=Now+1600;return;
  }
  if(!safeGap){safeGap=true;hadGap=false;heldAt=Now;}
  if(signal!=0||intentAt!=0){heldAt=Now;hadGap=false;}
  else if(Now-heldAt>=5500)hadGap=true;
 }
}
