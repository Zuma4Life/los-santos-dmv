using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

using Rage;
public static partial class EntryPoint {
 static int ignitionAt,crankUntil;
 static bool relayHigh;
 static int mirrorCam,clickAt,chimeAt,gear,mask;
 static bool wipers,hazards;
 static void ClearCabin(){ResetBelt();ignitionAt=crankUntil=0;tach=new Tachometer();rpmProbe=rpmLog=0;engineLive=false;gear=mask=clickAt=chimeAt=0;wipers=hazards=false;CloseMirror();}
 static void CloseMirror(){
  ResetLook();gaze=vertical=0;
  if(mirrorCam!=0){N.RENDER_SCRIPT_CAMS(false,false,0,true,false);N.DESTROY_CAM(mirrorCam,false);mirrorCam=0;N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(4);}

 }
 static void Cabin(){
  if(Tap(Keys.F9)){
   if(hazards)Lights(0);else{
    Lights(0);hazards=true;
    N.SET_VEHICLE_INDICATOR_LIGHTS(car,1,true);N.SET_VEHICLE_INDICATOR_LIGHTS(car,0,true);
   }
  }
  if((signal!=0||hazards)&&Now>=clickAt){
   clickAt=Now+440;relayHigh=!relayHigh;Foley(relayHigh?"RelayOn":"RelayOff");
  }
  if(Tap(Keys.F5))wipers=!wipers;
  if(wipers){
   double a=.14+1.24*(.5-.5*Math.Cos(Now*.006));
   for(int k=0;k<2;k++)for(int i=5;i<43;i++)
    N.DRAW_RECT((float)(.46+.29*k-i*.005*Math.Cos(a)),(float)(.81-i*.008*Math.Sin(a)),.006f,.009f,20,24,29,190,false);
  }
  Glance();
  if(step==8&&speed<1&&Held(Keys.S)){
   if(Tap(Keys.R))ShiftTo(gear,-1);
   if(Tap(Keys.G))ShiftTo(gear,1);
   if(Tap(Keys.N))ShiftTo(gear,0);
  }
  if(gear==-1&&Held(Keys.W)){N.SET_VEHICLE_HANDBRAKE(car,true);N.DISABLE_CONTROL_ACTION(0,72,true);return;}
  if(gear<=0)N.DISABLE_CONTROL_ACTION(0,71,true);
  if(gear==0)N.DISABLE_CONTROL_ACTION(0,72,true);
  if(gear==1&&Vector3.Dot(car.Velocity,car.ForwardVector)<.05f&&speed<1&&Held(Keys.S)){
   N.DISABLE_CONTROL_ACTION(0,72,true);N.SET_VEHICLE_HANDBRAKE(car,true);
  }else if(step==8)N.SET_VEHICLE_HANDBRAKE(car,false);
 }
 static void Prepare(){
  N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,72,true);
  N.SET_VEHICLE_HANDBRAKE(car,true);
  if((mask&32)==0&&crankUntil==0)IdleLock();
  if(ignitionAt!=0){
   if(Now<ignitionAt){Dashboard("Turning the key...");return;}
   ignitionAt=0;Ignition(true);crankUntil=Now+4000;
   Game.LogTrivial("DMV starter "+variant);
  }
  if(crankUntil!=0){
   if(N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car)){
    crankUntil=0;mask|=32;Game.LogTrivial("DMV ignition confirmed "+variant);
   }else if(Now>=crankUntil){
    crankUntil=0;Ignition(false);Note("Engine did not start. Press O to retry.");
   }else{Dashboard("Starting engine...");return;}
  }
  if(reachKind==5&&Now<reachAt){Dashboard("Starting engine...");return;}
  if(beltPending||reachKind==4&&Now<reachAt){Dashboard("Fastening seat belt...");if(Tap(Keys.O)&&(mask&32)==0){ignitionAt=int.MaxValue;Reach(5);}return;}
  if(seatEdit){SeatMenu();return;}
  SelectMirror();
  if(tuning>=0){Tune();return;}

  int target=Rules.NextPrep(mask);
  if(tuning<0)Dashboard(practice?prep[Math.Min(7,target)]:prompt);
  for(int i=0;i<8;i++){
   if(i>=1&&i<=3)continue;
   if(!Tap(buttons[i]))continue;
   if(i==0){LeaveMirror();savedHeight=height;savedReach=reach;seatEdit=true;SeatMenu();return;}
   if((mask&(1<<i))!=0)continue;
   if(i==6&&(!Held(Keys.S)||(mask&32)==0))continue;
   if(i==7&&(mask|16)!=127){if(!practice&&Now>feedbackAt){Fault("Incomplete departure checks",3);feedbackAt=Now+3500;}continue;}
   if(i==7)LeaveMirror();
   if(i==5){if(Now<reachAt&&reachKind>=6)return;ignitionAt=int.MaxValue;Reach(5);Game.LogTrivial("DMV ignition requested by driver");return;}
   if(i==6)ShiftTo(2,1);else if(i==4){Fasten();return;}else Reach(i);
   mask|=1<<i;

  }
  if(!Rules.ReadyToDrive(mask)||pendingHands.Count!=0||reachKind==7&&reachAt-Now>390||!N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car))return;
  LeaveMirror();ResetLook();step=8;N.SET_VEHICLE_HANDBRAKE(car,false);
  phase=3;beltPos=car.Position;beltSample=Now;health=N.GET_VEHICLE_BODY_HEALTH<float>(car);
  last=car.Position;lastCheck=Now;next=Now+(yard?3500:shortLesson?6000:rng.Next(16000,27001));grace=Now+2500;
  if(practice&&detailed){prompt=speech[4];PlayLine(35);}else Speak(speech[practice?4:3]);
 }
}
