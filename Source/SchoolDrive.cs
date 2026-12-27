using System;
using System.Windows.Forms;
using Rage;
public static partial class EntryPoint {
 static int course;
 static bool shortLesson {get{return practice&&course>=3;}}
 static void ChooseCourse(int id){
  course=School.Course(id,practice);circuit=course==2||course==7;yard=circuit||course==1||course==6;
 }
 static int steerAt,sensorAt,pulseAt,doorAt,doorSound,attentionAt,encourageUntil,issuedFaults,assistStage,deferrals;
 static float steering,range;
 static bool sensorFailedThisDrive;
 static string sensorSide="",doorWarning="",encourage="";
 static void ResetSchool(){
  steerAt=sensorAt=pulseAt=doorAt=doorSound=attentionAt=encourageUntil=issuedFaults=assistStage=deferrals=0;
  steering=0;range=99;sensorFailedThisDrive=false;doorWarning=sensorSide=encourage="";
 }
 static void Steering(){
  int input=(Held(Keys.D)?1:0)-(Held(Keys.A)?1:0);
  int dt=steerAt==0?16:Now-steerAt;steerAt=Now;
  if(step!=8||Now<brakeUntil||dt>200){steering=0;return;}
  if(input==0&&(steering==0||!N.xA571D46727E2B718<bool>(0))){steering=0;return;}
  steering=School.Steer(steering,input,speed,dt);
  N.DISABLE_CONTROL_ACTION(0,63,true);N.DISABLE_CONTROL_ACTION(0,64,true);
  N.xE8A25867FBA3B05E(0,59,steering);
 }
 static void CabinAlerts(){
  if(Now>=doorAt){
   doorAt=Now+300;doorWarning="";
   for(int d=0;d<4;d++)if(N.GET_VEHICLE_DOOR_ANGLE_RATIO<float>(car,d)>.12f){
    doorWarning=(d<2?"Front ":"Rear ")+(d%2==0?"left":"right")+" door open";break;
   }
   if(doorWarning.Length>0&&speed>2&&Now>=doorSound){
    doorSound=Now+3000;Foley("Proximity",new Vector3(-.37f,.54f,.41f));
   }
  }
  if(sensorFailedThisDrive||phase==2||step!=8||gear==0||speed>10||
    gear>0&&!(phase==4&&(deck[paper.Completed]==4||deck[paper.Completed]==5||yard))){range=99;return;}
  try{
   if(Now>=sensorAt){
    sensorAt=Now+125;range=99;
    Vector3 lo,hi;car.Model.GetDimensions(out lo,out hi);
    for(int lane=-1;lane<=1;lane++){
     var from=car.GetOffsetPosition(new Vector3(lane*hi.X*.76f,gear<0?lo.Y-.04f:hi.Y+.04f,lo.Z+.48f));
     var to=from+car.ForwardVector*(gear*2.4f)+car.RightVector*(lane*.32f);
     var hit=World.TraceLine(from,to,TraceFlags.IntersectEverything);
     if(!hit.Hit||hit.HitEntity==car)continue;
     float metres=Vector3.Distance(from,hit.HitPosition);
     if(metres<range){range=metres;sensorSide=(gear<0?"REAR":"FRONT")+(lane<0?" LEFT":lane>0?" RIGHT":"");}
    }
   }
   int pulse=School.Pulse(range);
   if(pulse>0&&Now>=pulseAt){pulseAt=Now+pulse;Foley("Proximity");}
  }catch(Exception e){sensorFailedThisDrive=true;range=99;Game.LogTrivial("DMV proximity disabled "+e.Message);}
 }
 static void Tutor(){
  if(Now>=attentionAt&&Now>=writeAt&&player==null&&Now>=brakeUntil){
   attentionAt=Now+rng.Next(2900,5300);
   if(Now>=braceUntil){
    var point=signal!=0?mounts[signal==1?1:2]:approach||Now<priorityUntil?
     new Vector3(rng.Next(2)==0?-7:7,5,.6f):speed>limit-5||rng.Next(4)==0?
     new Vector3(-.36f,.49f,.38f):new Vector3(.15f,14,.6f);
    var p=car.GetOffsetPosition(point);
    N.TASK_LOOK_AT_COORD(examiner,p.X,p.Y,p.Z,signal!=0?850:650,0,2);
   }
  }
  if(!practice||phase!=4||trafficHold||step!=8||Now<brakeUntil||Now<priorityUntil||Now<correctionUntil||Now<encourageUntil||AtSignal())return;
  int cmd=deck[paper.Completed];
  if(cmd==3)return; // No time-based coaching while waiting for a light or a gap.
  int stage=Now-issued>=35000||deferrals>=2?2:Now-issued>=16000||deferrals>0?1:0;
  if(stage<=assistStage||cmd==6)return;
  assistStage=stage;encourage=School.Tip(cmd,stage);encourageUntil=Now+6500;
  if(stage==2&&turnAt==0&&detailed&&player==null&&pendingVoice<0&&Now>=correctionUntil){
   int cue=Rules.LessonFor(cmd);if(cue!=0)PlayLine(cue);
  }
 }
 static void Positive(int cmd){
  if(!practice||paper.Notes.Count!=issuedFaults||Now<correctionUntil||Now<priorityUntil)return;
  encourage=Math.Abs(cmd)==2?"Good lane change. You settled into one lane.":Math.Abs(cmd)==1?"Good turn. You kept it controlled.":cmd==4?"Good stop. You held a steady position.":cmd==3?"Good line. You kept the car straight.":cmd==6?"Good reaction. You stopped promptly.":"Nicely done. No faults on that exercise.";
  encourageUntil=Now+3500;
 }
 static void DriverNotices(){
  if(doorWarning.Length>0)Caption(doorWarning,465);
  if(range<=2.4f&&Now>=brakeUntil)Caption(sensorSide+"     "+range.ToString("0.0")+" m",545);
  if(practice&&coach&&Now<encourageUntil&&Now>=correctionUntil&&Now>=priorityUntil)Caption(encourage,515);
 }
}
