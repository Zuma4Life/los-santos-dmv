using Rage;
using System;
using System.Windows.Forms;
public static partial class EntryPoint {
 static int pressAt,hardMs,wrongAt,wrongLast,wrongNotice;
 static int braceMs,braceCooldown;
 static bool markedWrong;
 static readonly int[] weaponControls={12,13,14,15,16,17,37,45,69,70,92,99,100,115,116,261,262};
 static void ResetAssist(){
  pressAt=hardMs=wrongAt=wrongLast=wrongNotice=0;markedWrong=false;braceMs=braceCooldown=0;
 }
 static bool Emergency(){return Now<hazardUntil||Now<brakeUntil||phase==4&&deck[paper.Completed]==6;}
 static void BrakeAssist(){
  // Use a continuous pedal ramp instead of alternating full brake and coasting frames.
  if(step!=8||gear!=1||!Held(Keys.S)||speed<2||Emergency()||Held(Keys.Space)){
   if(pressAt!=0)N.SET_VEHICLE_BRAKE_LIGHTS(car,false);
   pressAt=0;return;
  }
  if(pressAt==0)pressAt=Now;
  float pedal=Rules.BrakeDemand(Now-pressAt);
  if(pedal<.999f){
   N.xE8A25867FBA3B05E(0,72,pedal);
  }
  N.SET_VEHICLE_BRAKE_LIGHTS(car,true);
 }
 static void ObserveBraking(int dt){
  if(Now<braceCooldown)return;
  braceMs=Rules.BraceTime(braceMs,previous,speed,dt);
  if(braceMs<390)return;
  braceMs=0;braceUntil=Now+960;braceCooldown=Now+5500;writeAt=0;
 }
 static void JudgeBrake(int dt){
  bool manual=Held(Keys.Space)||(!Held(Keys.S)&&N.GET_CONTROL_NORMAL<float>(0,72)>.95f);
  if(Rules.HardStop(previous,speed,dt,Emergency()||Now<priorityUntil&&priorityRank>=4||Now<crossBusy,manual)&&car.IsOnAllWheels&&!N.HAS_ENTITY_COLLIDED_WITH_ANYTHING<bool>(car))hardMs+=dt;
  else hardMs=0;
  if(hardMs>=500&&Now-lastBrake>7500){Fault("Harsh braking",3);lastBrake=Now;hardMs=0;}
 }
 static Vector3 wrongStart;
 static int flowAgainst,flowSame;
 static bool OneWayAt(Vector3 p){
  Vector3 a,b;int forward,reverse;float gap;
  if(!N.x132F52BBA570FE92<bool>(p.X,p.Y,p.Z,2f,1,out a,out b,out forward,out reverse,out gap,false))return false;
  var axis=b-a;float len2=Vector3.Dot(axis,axis);
  if(len2<4)return false;
  float t=Math.Max(0f,Math.Min(1f,Vector3.Dot(p-a,axis)/len2));
  var error=p-(a+axis*t);
  if(Math.Abs(error.Z)>3||Vector3.Distance(error,Vector3.Zero)>Math.Max(3.75f,1.9f*Math.Max(forward,reverse)+1))return false;
  var v=car.Velocity;
  float dot=Vector3.Dot(v,axis)/(float)Math.Sqrt(Math.Max(.01f,Vector3.Dot(v,v)*len2));
  return Rules.AgainstFlow(forward,reverse,dot,speed,false);
 }
 static void CheckDirection(){
  if(Now<noEntryUntil){wrongAt=0;return;}
  if(markedWrong){
   // A short wait in traffic does not start another violation.
   if(Now-wrongLast<30000||Vector3.Distance(car.Position,wrongStart)<120)return;
   markedWrong=false;wrongAt=0;
  }
  bool clear=!yard&&!junction&&!nearJunction&&!motorway&&!offRoad&&gear==1&&speed>=15&&Road(0,0)
    &&Vector3.Dot(car.Velocity,car.ForwardVector)>3f;
  if(!clear||!OneWayAt(car.Position)||!OneWayAt(car.GetOffsetPositionFront(9))||
     !OneWayAt(car.GetOffsetPosition(new Vector3(0,-8,0)))){
   wrongAt=0;return;
  }
  if(wrongAt==0||Now-wrongLast>1100){
   wrongAt=Now;wrongStart=car.Position;flowSame=flowAgainst=0;
  }
  wrongLast=Now;
  // Only count moving traffic on this carriageway, never parked or crossing cars.
  foreach(var v in me.GetNearbyVehicles(16)){
   if(!Alive(v)||v==car||v.Speed<3||!Alive(v.Driver))continue;
   var d=v.Position-car.Position;
   if(Math.Abs(d.Z)>2.5f||Math.Abs(Vector3.Dot(d,car.RightVector))>4.5f||
      Math.Abs(Vector3.Dot(d,car.ForwardVector))>35)continue;
   float alignment=Vector3.Dot(v.Velocity,car.ForwardVector)/v.Speed;
   if(alignment>.85f)flowSame++;
   if(alignment<-.85f)flowAgainst++;
  }
  if(flowSame>0){wrongAt=0;return;}
  if(!Rules.ConfirmFlow(true,true,true,flowAgainst,flowSame,Vector3.Distance(wrongStart,car.Position),Now-wrongAt))return;
  markedWrong=true;
  if(practice)wrongNotice=Now+3500;
  Game.LogTrivial("DMV opposing travel confirmed at "+car.Position+" traffic samples "+flowAgainst);
  Fault("Wrong way on a one-way street",12);
 }
 static void GaugeText(string text,int x,int y,int size,System.Drawing.Color color){
  Label(text,x+1,y+2,size,black);Label(text,x,y,size,color);
 }
 static Tachometer tach=new Tachometer();
 static int rpmProbe,rpmLog;
 static void SampleRpm(){
  if(Now<rpmProbe)return;
  rpmProbe=Now+40;
  float raw=float.NaN;
  int driveGear=-1;
  if(engineLive){
   try{raw=car.EngineRevolutionsRatio;}catch(InvalidOperationException){ }
   if(gear<0)driveGear=0;
   else try{int g=(int)car.CurrentGear;if(g>0&&g<=6)driveGear=g;}catch(InvalidOperationException){ }
  }
  bool prior=tach.Fallback;
  tach.Update(Now,engineLive,raw,step>8||gear==0?0:speed,driveGear,gasAt==0||step!=8?0:1);
  if(engineLive&&(Now>=rpmLog||prior!=tach.Fallback)){
   rpmLog=Now+10000;
   Game.LogTrivial(String.Format("DMV tach raw={0:F3} gear={1} kmh={2:F1} display={3} fallback={4}",raw,driveGear,speed,tach.Rpm,tach.Fallback));
  }
 }
 static readonly string[] readiness={"Driving position","Centre mirror","Left mirror","Right mirror","Seat belt","Engine","Drive","Parking brake released"};
 static void Checklist(){
  int done=School.CompletedChecks(mask);
  int x=(int)Math.Max(55,marginX),y=100+(int)Math.Max(45,marginY);
  Box(x,y,249,29,black);
  Label("PRE-DRIVE CHECKS",x+10,y+5,15,white);
  RightText(done+" / 8",x+239,y+5,15,white,56);
  Box(x,y+29,249,3,shade);
  if(done>0)Box(x,y+29,249*done/8f,3,readyGreen);
  if(tuning>=0||seatEdit)return;
  int row=0;
  for(int i=0;i<8;i++){
   if((mask&(1<<i))!=0)continue;
   int top=y+33+row*26;
   Box(x,top,249,26,row==0?white:shade);
   var text=row==0?black:white;
   Label(readiness[i],x+10,top+3,15,text,205);
   if(row==0)Arrow(x+228,top+7,true,text);
   else {Box(x+228,top+9,9,9,white);Box(x+229,top+10,7,7,black);}
   row++;
  }
 }
 static readonly System.Drawing.Color readyGreen=System.Drawing.Color.FromArgb(156,225,150);
 static void Gauges(){
  // Keep location and vehicle popups out of the instrument area.
  N.HIDE_HUD_COMPONENT_THIS_FRAME(6);N.HIDE_HUD_COMPONENT_THIS_FRAME(7);N.HIDE_HUD_COMPONENT_THIS_FRAME(9);
  SampleRpm();
  int x=1600-(int)Math.Max(64,marginX)-251,y=100+900-(int)Math.Max(75,marginY)-78;
  if(posted>0&&practice&&coach&&phase>=3)GaugeText("LIMIT  "+posted+" km/h",x,y-25,14,white);
  bool park=step>8||phase==2&&(mask&64)==0;
  string position=park?"P":gear<0?"R":gear==0?"N":"D";
  int rpm=tach.Rpm;
  var tint=rpm>=5600?red:white;
  GaugeText(Math.Round(Math.Abs(speed)).ToString("000"),x,y,36,speed>limit+3?red:white);
  GaugeText("KM/H",x+68,y+21,13,white);
  Box(x+116,y+8,26,29,shade);Label(position,x+121,y+9,21,white);
  GaugeText((tach.Fallback?"~":"")+rpm+" RPM",x+153,y+5,15,tint);
  float fuel=car.FuelLevel;
  bool valid=fuel>=0&&fuel<200;
  GaugeText(valid?"FUEL  "+fuel.ToString("0.0")+" L":"FUEL  --",x+153,y+25,13,valid&&fuel<7?gold:white);
  for(int i=0;i<25;i++){
   float fill=Math.Max(0,Math.Min(1,rpm/260f-i));
   Box(x+i*10,y+48,8,6,shade);
   if(fill>0)Box(x+i*10,y+48,8*fill,6,i>=21?red:readyGreen);
  }
  bool flash=(uiTime-blinkAt)%880<440;
  if((signal==1||hazards)&&flash)Icon("left",1,x,y+60,22);
  if((signal==-1||hazards)&&flash)Icon("right",1,x+226,y+60,22);
  if((mask&16)==0)Icon("belt",2,x+88,y+60,22);
  if((phase==2&&(mask&128)==0)||step>=10)Icon("park",2,x+114,y+60,22);
  if(wipers)Icon("wipe",1,x+140,y+60,22);
 }
}
