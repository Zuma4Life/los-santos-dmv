using Rage;
using Rage.Native;
using System;
using System.IO;
using System.Windows.Forms;

using System.Collections.Generic;
using System.Linq;
[assembly:System.Reflection.AssemblyVersion("0.9.9.2")]
[assembly:Rage.Attributes.Plugin("Road Test",Author="Road Test",Description="Single-player practical driving assessment")]
public static partial class EntryPoint {
 static dynamic N {get{return NativeFunction.Natives;}}
 static Random rng=new Random();
 static Vector3 office=new Vector3(-545.3f,-204.1f,38.22f);
 static Blip desk;
 static Vehicle car;
 static Ped examiner,me;

 static int camera,oldView,phase,step,until,signal,blinkAt,mirror,left,right,next,issued,stable,slow,close,lastCheck,lastBrake,turnAt,grace;
 static float health,speed,previous,heading,mileage;
 static Vector3 origin,last;
 static Assessment paper;
 static int[] deck;
 static string lastOrder="",prompt="",notice="",result="";
 static int noteEnd;
 static int Now {get{return (int)Game.GameTime;}}
 static bool Tap(Keys k){return Game.IsKeyDown(k);}
 static bool Held(Keys k){return Game.IsKeyDownRightNow(k);}
 static bool Alive(Entity e){return e!=null && e.Exists();}
 static void Speak(string s){
  prompt=s;
  Say(s);
 }
 static void Note(string s){notice=s;noteEnd=Now+2800;}
 static void Fault(string why,int points){
  if(phase>=3&&phase<=4&&points>=4)notesDue=Now+1250;
  var item=SaveIncident(why,points);
  points=item.charged;
  paper.RecordFault(why,points,item.caption,item.total,item.faults.Count>1);
  Feedback(why,points);
 }
 static void EndCamera(){
  if(camera!=0){N.RENDER_SCRIPT_CAMS(false,false,0,true,false);N.DESTROY_CAM(camera,false);camera=0;}
 }
 static bool ownFade;
 static void Reset(){
  bool fade=phase!=0&&!unloading&&Alive(me)&&!me.IsDead&&Game.IsScreenFadedIn;
  try{
   if(fade){
    current=null;ownFade=true;N.DO_SCREEN_FADE_OUT(330);
    int stop=Environment.TickCount;
    while(!N.IS_SCREEN_FADED_OUT<bool>()&&unchecked(Environment.TickCount-stop)<600)GameFiber.Yield();
   }
   ResetSession();
   if(fade&&Alive(me)){
    int stop=Environment.TickCount;
    while(!N.HAS_COLLISION_LOADED_AROUND_ENTITY<bool>(me)&&unchecked(Environment.TickCount-stop)<1800)GameFiber.Yield();
   }
  }finally{if(ownFade){N.DO_SCREEN_FADE_IN(450);ownFade=false;}}
 }
 static void ResetSession(){
  ClearLaneGuide();ClearDebrief();stalkUntil=wristUntil=0;briefing=-1;mirrorToastUntil=0;
  retryFromDesk=false;
  ReportFrames();StopFoley();ReleaseSeats();CloseDesk();StopVoice();Show(0);panelOpen=false;
  EndCamera();ResetBelt();RemoveKit();Restore();
  if(phase!=0)N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(oldView);
  if(Alive(examiner))examiner.Delete();
  if(Alive(car)){
   N.SET_VEHICLE_DOORS_LOCKED(car,1);
   N.SET_VEHICLE_ENGINE_ON(car,N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car),true,false);
   N.SET_VEHICLE_HANDBRAKE(car,false);
   N.SET_VEHICLE_INDICATOR_LIGHTS(car,0,false);N.SET_VEHICLE_INDICATOR_LIGHTS(car,1,false);
   if(Alive(me)&&me.CurrentVehicle==car&&!unloading&&!me.IsDead)N.CLEAR_PED_TASKS_IMMEDIATELY(me);
   if(Alive(me)&&me.CurrentVehicle==car&&unloading)car.Dismiss();else car.Delete();
  }
  if(phase!=0&&!unloading&&Alive(me)&&!me.IsDead&&!me.IsInAnyVehicle(false)){
   N.REQUEST_COLLISION_AT_COORD(office.X,office.Y,office.Z);
   me.Position=office+new Vector3(0,0,.55f);me.Heading=205f;
   Game.LogTrivial("DMV session cleared, returned to City Hall");
   dismissed=true;returnUntil=Now+650;lotTick=0;
  }
  car=null;examiner=null;phase=0;
 }
 static bool protectedSeat,oldDrag,oldStay;
 static int lastSeatBits=-1,seatStamp;
 static void ReleaseSeats(){
  if(protectedSeat&&Alive(me)){
   N.SET_PED_CONFIG_FLAG(me,26,oldDrag);
   N.SET_PED_CONFIG_FLAG(me,27,oldStay);
  }
  protectedSeat=false;
 }
 static void WatchSeat(){
  bool exit=N.IS_DISABLED_CONTROL_PRESSED<bool>(0,75)||Held(Keys.F);
  bool jack=N.IS_PED_BEING_JACKED<bool>(me);
  bool hit=N.HAS_ENTITY_COLLIDED_WITH_ANYTHING<bool>(car);
  bool door=N.GET_VEHICLE_DOOR_ANGLE_RATIO<float>(car,0)>.08f;
  bool seated=car.Driver==me;
  bool leaving=N.GET_IS_TASK_ACTIVE<bool>(me,2);
  int bits=(exit?1:0)|(jack?2:0)|(hit?4:0)|(door?8:0)|(seated?16:0)|(leaving?32:0);
  if(bits==lastSeatBits&&Now-seatStamp<10000)return;
  lastSeatBits=bits;seatStamp=Now;
  Game.LogTrivial("DMV driver seated="+seated+" exit="+exit+" jack="+jack+" impact="+hit+" door="+door+" task2="+leaving+" ragdoll="+N.IS_PED_RAGDOLL<bool>(me)+" body="+N.GET_VEHICLE_BODY_HEALTH<float>(car)+" mirror="+tuning+" phase="+phase);
 }
 static void SecureSeats(){
  lastSeatBits=-1;
  if(!protectedSeat){
   oldDrag=N.GET_PED_CONFIG_FLAG<bool>(me,26,true);
   oldStay=N.GET_PED_CONFIG_FLAG<bool>(me,27,true);
   protectedSeat=true;
  }
  N.SET_PED_CAN_BE_DRAGGED_OUT(me,false);
  N.SET_PED_STAY_IN_VEHICLE_WHEN_JACKED(me,true);
  N.SET_VEHICLE_DOORS_LOCKED(car,4);
  N.SET_PED_STAY_IN_VEHICLE_WHEN_JACKED(examiner,true);
  N.SET_PED_CAN_BE_DRAGGED_OUT(examiner,false);
 }
 static int checkpoint,seatLost,entryShotAt;
 static void GuardEntry(){
  foreach(var v in me.GetNearbyVehicles(12)){
   if(!Alive(v)||v==car||Vector3.Distance(v.Position,car.Position)>18)continue;
   N.SET_ENTITY_NO_COLLISION_ENTITY(me,v,true);
   N.SET_ENTITY_NO_COLLISION_ENTITY(examiner,v,true);
  }
 }
 static void OfficeMarker(bool visible){
  if(!visible){
   if(checkpoint!=0)N.DELETE_CHECKPOINT(checkpoint);
   checkpoint=0;return;
  }
  if(checkpoint!=0)return;
  checkpoint=N.CREATE_CHECKPOINT<int>(47,office.X,office.Y,office.Z-.95f,0f,0f,0f,2.1f,30,200,180,120,0);
  if(checkpoint!=0)N.SET_CHECKPOINT_CYLINDER_HEIGHT(checkpoint,.45f,.45f,1.05f);
 }
 static readonly bool[] availableCars=new bool[5];
 static bool unloading,retryFromDesk;
 public static void OnUnload(bool isTerminating){
  if(unloading)return;
  unloading=true;
  Game.LogTrivial("DMV unloading forced="+isTerminating);
  current=null;Game.RawFrameRender-=Render;OfficeMarker(false);
  StopInspection();
  try{ProtectBays(false);}catch(Exception e){Game.LogTrivial("DMV parking restore "+e.Message);}
  Reset();ClearLineup();if(desk!=null&&desk.Exists())desk.Delete();

  Game.LogTrivial("DMV cleanup complete");
 }
 public static void Main(){
  try{
   Game.LogTrivial("DMV 0.9.9.2 loading interface");OpenDisplay();Game.LogTrivial("DMV interface ready");
   foreach(string part in kitNames.Distinct()){
    uint hash=new Model(part).Hash;
    bool streamed=N.IS_MODEL_IN_CDIMAGE<bool>(hash),registered=N.IS_MODEL_VALID<bool>(hash);
    glassAvailable&=streamed&&registered;
    Game.LogTrivial("DMV startup "+part+" streamed "+streamed+" registered "+registered);
   }
   for(int vehicleIndex=0;vehicleIndex<models.Length;vehicleIndex++){
    string name=models[vehicleIndex];
    var ok=N.IS_MODEL_A_VEHICLE<bool>(new Model(name).Hash);
    Game.LogTrivial("DMV car "+name+" ready="+ok);
    availableCars[vehicleIndex]=vehicleIndex!=1&&ok&&glassAvailable;
   }
   if(!Array.Exists(availableCars,ready=>ready)&&N.IS_MODEL_A_VEHICLE<bool>(new Model("premier").Hash)){
    availableCars[1]=true;
    Game.LogTrivial("DMV standalone mode: Premier with factory glass");
   }
   if(!availableCars[0])model=ShopLayout.NextCar(0,1,availableCars);
   else if(File.Exists(Asset("test-x32.tmp"))&&availableCars[4])model=4;
   LoadPreferences();ReadCompletions();DmvDestination();
   try{ProtectBays(true);}catch(Exception e){Game.LogTrivial("DMV parking protection "+e.Message);}
   GameFiber.StartNew(PhoneGuard);GameFiber.StartNew(RefillAfterDeparture);
   Game.DisplayNotification("~b~Los Santos DMV~s~  |  Look for the D at City Hall.");
   while(true){
    GameFiber.Yield();
    try{
     if((phase>=2&&phase<=4)||phase==6){
      N.DISABLE_CONTROL_ACTION(0,75,true);N.DISABLE_CONTROL_ACTION(0,23,true);
      // Reset flags expire every frame, including frames skipped by an overlay.
      if((Rules.CabinActive(phase,mirrorCam)||(phase==6&&mirrorCam!=0))&&Alive(me))N.SET_PED_RESET_FLAG(me,166,true);
     }
     if(!Foreground()||Held(Keys.Menu)||Held(Keys.LMenu)||Held(Keys.RMenu)||GameOverlay()){
      SuspendStats();skipMouse=true;ResetLook();shopInput.Suspend();current=null;uiMode=0;continue;
     }
     SampleFrames();Tick();if(inspecting<0)SavePreferences();PumpVoice();TrackEffects();Publish();
    }catch(System.Threading.ThreadAbortException){throw;}catch(Exception ex){Game.LogTrivial("Road Test: "+ex);Reset();Game.DisplayNotification("Road Test stopped. Check RagePluginHook.log.");GameFiber.Sleep(2500);}
   }
  }catch(System.Threading.ThreadAbortException){throw;}
 }
 static bool DeskBay(out Vector3 bay,out float yaw){
  yaw=LotHeading;bay=Slot(0);
  if(inspecting>=0){ClearLineup();return Free(bay);}
  MaintainLineup(model);
  bay=Slot(0);
  return !filling&&lineup[0].Ready(model);
 }
 static void Start(){
  if(!availableCars[model]){Game.DisplayNotification("No DMV vehicle ready. Check the car and glass packs.");return;}
  CloseDesk();
  Vector3 bay;float yaw;
  if(!DeskBay(out bay,out yaw)){Game.DisplayNotification("Waiting for a clear test bay. Try again.");return;}
  if(!N.IS_MODEL_A_VEHICLE<bool>(new Model(models[model]).Hash)||!PrepareKit()){selection=2;glassAvailable=false;return;}
  if(custom)glassAvailable=true;
  Game.LogTrivial("DMV selected "+bay+" heading "+yaw);
  oldView=N.GET_FOLLOW_VEHICLE_CAM_VIEW_MODE<int>();phase=1;Begin();ProbeTraffic();
  car=lineup[0].Take();
  N.FREEZE_ENTITY_POSITION(car,false);N.SET_VEHICLE_DOORS_LOCKED(car,1);
  car.IsPersistent=true;Game.LogTrivial("DMV started "+models[model]);Ignition(false);car.LicensePlate="DMV TEST";SpawnKit();
  MountGlass();
  N.SET_VEHICLE_ON_GROUND_PROPERLY(car,5f);
  N.SET_VEHICLE_HANDBRAKE(car,true);
  examiner=new Ped(new Model(female?"s_f_y_cop_01":"s_m_m_highsec_01"),car.GetOffsetPositionRight(2.3f),yaw);
  examiner.IsPersistent=true;examiner.BlockPermanentEvents=true;
  Vector3 eye=car.GetOffsetPosition(new Vector3(-5,6,2.4f));
  camera=N.CREATE_CAM_WITH_PARAMS<int>("DEFAULT_SCRIPTED_CAMERA",eye.X,eye.Y,eye.Z,0f,0f,0f,52f,true,2);
  N.POINT_CAM_AT_ENTITY(camera,car,0f,0f,0.5f,true);
  N.RENDER_SCRIPT_CAMS(true,false,0,true,false);
  entryShotAt=Now;
  GuardEntry();
  me.Position=car.GetOffsetPosition(new Vector3(-1.95f,-1.55f,.5f));
  me.Heading=car.Heading;
  me.Tasks.EnterVehicle(car,10000,-1);examiner.Tasks.EnterVehicle(car,10000,0);
  until=Now+11500;
  InitPaper();
  Speak(speech[0]);
 }
 static void InitPaper(){
  recent.Clear();incidents.Clear();MovementBoundary();correctionCue=-1;correctionUntil=leftBusy=rightBusy=crossBusy=rearBusy=waitTick=0;
  ResetSchool();deck=shortLesson?School.Tasks(course):Rules.Deck(yard,rng,circuit);paper=new Assessment{Required=deck.Length,Practice=practice};
  wasLeft=wasRight=wasCancel=false;
  lesson=tip="";
  step=signal=mirror=left=right=stable=slow=close=lastBrake=turnAt=noteEnd=0;
  mileage=previous=0;reachAt=writeAt=0;pendingHands.Clear();

 }
 static bool wasLeft,wasRight,wasCancel;
 static void ReadSignals(){
  bool l=Held(Keys.OemOpenBrackets)||Held(Keys.NumPad4);
  bool r=Held(Keys.OemCloseBrackets)||Held(Keys.NumPad6);
  bool c=Held(Keys.OemPipe)||Held(Keys.NumPad5);
  int press=Indicators.Input(l&&!wasLeft,r&&!wasRight,c&&!wasCancel);
  wasLeft=l;wasRight=r;wasCancel=c;
  if(press!=0){
   int nextSignal=Indicators.Toggle(signal,press);
   if(nextSignal!=signal)FlickStalk(nextSignal==0?-signal:nextSignal);
   Lights(nextSignal);
  }
 }
 static void Lights(int d){
  cancelSignal.Reset();hazards=false;signal=d;blinkAt=Now;
  N.SET_VEHICLE_INDICATOR_LIGHTS(car,1,d==1);N.SET_VEHICLE_INDICATOR_LIGHTS(car,0,d==-1);
 }
 static void Check(int d){
  int checkedAt=seen[d==1?1:d==-1?2:0];
  int onset=phase==4?intentAt:0;
  Game.LogTrivial("DMV check direction "+d+" onset "+onset+" now "+Now+" mirror "+checkedAt+" shoulder "+(d==1?left:right));
  bool changing=phase==4&&Math.Abs(deck[paper.Completed])==2;
  if(!RelevantLook(checkedAt,onset,12000,d==1?2:d==-1?3:1,d))Fault(changing?"Lane change without mirror check":"Mirrors not checked",4);
  if(d!=0){
   string error=Indicators.Fault(signal,d,Now-blinkAt);
   if(error!=null)Fault(error,error=="Late turn signal"&&Now-blinkAt>=650&&Now>=hazardUntil?2:5);
   int look=d==1?left:right;
   if(!RelevantLook(look,onset,8500,d==1?4:5,d))Fault(changing?"Lane change without shoulder check":"Missed shoulder check",5);
  }
  Array.Clear(seen,0,3);mirror=left=right=0;if(phase==3)Lights(0);
 }
 static void Tick(){
  if(phase==0){
   Show(0);
   me=Game.LocalPlayer.Character;if(!Alive(me))return;
   if(Now<returnUntil){HoldHall();return;}
   if(retryFromDesk){
    if(filling)return;
    retryFromDesk=false;
    if(!me.IsDead&&!me.IsInAnyVehicle(false)&&Vector3.Distance(me.Position,office)<5)Start();
    return;
   }
   if(Tap(Keys.F11)&&!me.IsDead&&!me.IsInAnyVehicle(false)&&Game.LocalPlayer.WantedLevel==0&&!N.GET_MISSION_FLAG<bool>()){
    N.REQUEST_COLLISION_AT_COORD(office.X,office.Y,office.Z);
    me.Position=office+new Vector3(0,0,.78f);
    Game.LogTrivial("DMV arrived on foot");ProbeTraffic();
   }
   float dist=Vector3.Distance(me.Position,office);
   if(InspectFit(dist))return;
   if(dist<220&&Now>=lotTick&&(!panelOpen||selection!=2||Now-rowAt>225))MaintainLineup();
   OfficeMarker(!panelOpen&&dist<55 && dist>=(checkpoint==0?3.4f:3f));
   if(dist<(panelOpen?3.6f:3f)&&!me.IsDead&&!me.IsInAnyVehicle(false)){
    Menu();
   }else {if(panelOpen)CloseDesk();dismissed=panelOpen=false;}
   return;
  }
  if(!Alive(me)||me.IsDead||!Alive(car)||!Alive(examiner)||examiner.IsDead){Reset();return;}
  if(Tap(Keys.F10)){
   if(practice && phase>=2 && phase<=4){Finish("Practice stopped");return;}
   if(phase!=6||!practice){Reset();return;}
  }
  DualBrake();
  if(phase==6){Review();return;}
  if(phase==5){N.DISABLE_CONTROL_ACTION(0,75,true);N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,72,true);Results();return;}
  if(phase==1){
   GuardEntry();IdleLock();
   if(camera!=0)N.SET_CAM_FOV(camera,52f-6f*Ease(entryShotAt,950));
   if(Now>until){
    Game.LogTrivial("DMV entry fallback");if(car.Driver!=me)me.WarpIntoVehicle(car,-1);
    if(car.GetPedOnSeat(0)!=examiner)examiner.WarpIntoVehicle(car,0);
   }
   if(Now>until+2500){Reset();return;}
   if(car.Driver==me&&car.GetPedOnSeat(0)==examiner){
    Game.LogTrivial("DMV seated after "+(Now-until+11500)+" ms");EndCamera();seatLost=0;SecureSeats();phase=2;Ignition(false);N.SET_VEH_RADIO_STATION(car,"OFF");
    BeginBrief();
   }
   return;
  }
  N.INVALIDATE_IDLE_CAM();
  N.DISABLE_CONTROL_ACTION(0,23,true);
  N.DISABLE_CONTROL_ACTION(0,75,true);

  if(kitReady)ReadFit(false);
  WatchSeat();
  if(car.Driver!=me||car.GetPedOnSeat(0)!=examiner){
   if(seatLost==0){seatLost=Now;Game.LogTrivial("DMV seat change driver="+(car.Driver==me)+" passenger="+(car.GetPedOnSeat(0)==examiner));}
   if(Now-seatLost>250){
    if(car.GetPedOnSeat(0)==null&&!examiner.IsInAnyVehicle(false))examiner.WarpIntoVehicle(car,0);
   }
   if(Now-seatLost>3500 && (car.Driver!=me||car.GetPedOnSeat(0)!=examiner))Finish(car.Driver!=me?"Driver seat lost":"Examiner unavailable");
   return;
  }
  if(seatLost!=0)Game.LogTrivial("DMV seats confirmed after "+(Now-seatLost)+" ms");
  seatLost=0;
  if(mirrorCam==0)N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(4);
  N.DISABLE_CONTROL_ACTION(0,0,true);
  N.DISABLE_CONTROL_ACTION(0,75,true);
  N.DISABLE_CONTROL_ACTION(0,80,true);
  N.DISABLE_CONTROL_ACTION(0,74,true);
  N.DISABLE_CONTROL_ACTION(0,47,true);
  N.DISABLE_CONTROL_ACTION(0,29,true);
  speed=car.Speed*3.6f;
  for(int id=81;id<=85;id++)N.DISABLE_CONTROL_ACTION(0,id,true);
  foreach(int id in weaponControls)N.DISABLE_CONTROL_ACTION(0,id,true);
  DriverView();
  if(phase==2&&Briefing())return;
  Gestures();Posture();CoachTick();CabinAlerts();BeltUpdate();
  if(phase>=3&&phase<=4&&practice&&!yard&&step==8)MarkLane();
  if(phase==2){Prepare();return;}

  ReadSignals();Cabin();Steering();ReturnStalk();Tutor();BrakeAssist();Throttle();DualBrake();


  if(Tap(Keys.Y)){
   if(phase==4&&practice){encourage=School.Tip(deck[paper.Completed],2);encourageUntil=Now+5500;}
   Speak(phase==4&&lastOrder.Length>0?lastOrder:prompt);
  }
  if(step>8){N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,72,true);}
  if(Now-lastCheck>=200){Monitor();if(phase>=5)return;}
  Drive();
  if(phase>=5)return;
  Dashboard(prompt);
 }
 static string[] prep={"J   Set height and distance to wheel","Mouse   Look up and right at the centre mirror","Mouse   Look at the left mirror","Mouse   Look at the right mirror","B   Fasten seat belt","O   Start engine","Hold S + G   Select Drive","H   Release parking brake"};
 static Keys[] buttons={Keys.J,Keys.None,Keys.None,Keys.None,Keys.B,Keys.O,Keys.G,Keys.H};
 static int monitorMs;
 static void Monitor(){
  int dt=Now-lastCheck;monitorMs=dt;lastCheck=Now;
  ObserveBraking(dt);
  Traffic();if(phase>=5)return;
  Vector3 pos=car.Position;
  mileage+=Math.Min(20f,Vector3.Distance(pos,last));last=pos;
  float h=N.GET_VEHICLE_BODY_HEALTH<float>(car);
  bool rearImpact=Now<rearRiskUntil&&gear>=0&&signal==0&&Math.Abs(steering)<.14f&&!yard;
  if(car.IsUpsideDown||health-h>=45&&!rearImpact){Finish("Major impact or rollover");return;}
  if(health-h>2){
   if(damageEpisode.First(Now)){
    if(rearImpact){Game.LogTrivial("DMV likely rear impact, no deduction");if(practice)Note("You were struck from behind. Check the road before continuing.");}
    else Fault("Vehicle damage",12);
   }
   health=h;
  }
  bool speedGrace=posted>0&&Now-zoneStart<3000;
  if(!speedGrace&&speed>Math.Max(limit,Rules.Limit(motorway,offRoad))+30){Finish("Dangerous speed");return;}
  if(speedEpisode.Update(Now,!speedGrace&&speed>limit+3))Fault(posted>0?"Over posted speed limit":"Over test speed limit",5);
  JudgeBrake(dt);
  previous=speed;

 }
 static StraightRun straight;
 static Vector3 straightPos;
 static int straightProbe;
 static void FollowRoad(int dt){
  var pos=car.Position;
  float forward=Vector3.Dot(pos-straightPos,car.ForwardVector);
  straightPos=pos;
  if(speed>=1&&Now>=straightProbe){
   straightProbe=Now+350;
   straight.Probe(EndOfRoad());
  }
  straight.Advance(forward,car.Heading,speed,gear==1,car.IsOnAllWheels,Math.Min(20f,1.5f+(speed/3.6f+5)*dt/1000f));
  if(straight.Withdraw){
   Game.LogTrivial("DMV straight withdrawn at "+straight.Metres+" m, no deduction");
   phase=3;next=Now+12000;intentAt=0;encourageUntil=0;
   Speak(speech[24]);return;
  }
  if(straight.Complete){
   Game.LogTrivial("DMV straight completed 80 m");
   encourageUntil=0;Done();
  }
 }
 static void Issue(){
  bool keepRoute=practice&&course==5&&routed;
  ClearLaneGuide();routed=keepRoute;
  MovementBoundary();mergeSamples=0;
  curbAtMileage=mileage;curbProbe=0;curbHint=lastCurbHint="";curbRight=curbValid=false;
  waitTick=Now;phase=4;origin=car.Position;heading=car.Heading;issued=Now;stable=turnAt=0;
  SetExercise(deck[paper.Completed]);issuedFaults=paper.Notes.Count;assistStage=0;encourageUntil=0;
  string s="";
  switch(deck[paper.Completed]){
   case 1:s="Take the next safe left turn.";break;
   case -1:s="Turn right at the next safe opportunity.";break;
   case 2:s="When safe, change one lane to the left.";break;
   case -2:s="When safe, change one lane to the right.";break;
   case 3:straight=new StraightRun(heading);straightPos=origin;straightProbe=0;s=speech[9];break;
   case 4:s="Find a safe place and pull over on the right.";break;
   case 6:s="Emergency stop. Brake now!";break;
   case 7:s="Reverse parallel park inside the four markers.";break;
   case 8:s="Reverse into the marked bay on your right.";break;
   case 9:s="Drive into the angled bay on your right.";break;
   case 10:s="Stop on the slope and hold the brake.";break;
   case 11:s="Perform a three point turn when clear.";break;
   case 12:s="Stop completely before the white line, then proceed.";break;
   case 13:s="Observe the training signal. Cross only on green.";break;
   case 14:s="Stay between the solid white lines.";break;
   case 15:s="Take the second exit at the roundabout.";break;
   case 5:s="Park on the right, then secure the car.";break;
  }
  intentAt=0;lanePeak=0;
  StartGuidance(deck[paper.Completed]);
  if(leadingTurn){lastOrder="Turn "+(deck[paper.Completed]>0?"left":"right")+" at the second junction.";prompt=lastOrder;}
  else{lastOrder=s;Speak(s);}
  if(!leadingTurn)QueueLesson(Rules.LessonFor(deck[paper.Completed]));
 }
 static void Done(){
  calmSince=0;lastTask=deck[paper.Completed];taskEnd=Now;taskMiles=mileage;
  Positive(deck[paper.Completed]);deferrals=0;if(Math.Abs(lastTask)!=1||signal!=lastTask)Lights(0);paper.Completed++;writeAt=Now+1900;circuitReady=false;

  if(paper.Completed==deck.Length){Finish(null);return;}
  phase=3;next=Now+(yard?5000:shortLesson?8500:rng.Next(15000,36001));stable=turnAt=0;
  if(practice&&(Now<feedbackAt||Now<correctionUntil||paper.Notes.Count!=issuedFaults)&&slow!=0){prompt=speed<2?speech[22]:"Continue safely. Choose your own route.";return;}
  if(!practice||speed>=2&&rng.Next(3)!=0){prompt=speed<2?speech[22]:"Follow the road until the next instruction.";return;}
  Speak(speed<2?speech[22]:speech[23]);
 }
 static Vector3 Axis(float yaw){
  double a=yaw*Math.PI/180;return new Vector3(-(float)Math.Sin(a),(float)Math.Cos(a),0);
 }
 static float lanePeak;
 static void Drive(){
  if(phase==3){
   if(slow==0&&speed>2){Check(1);slow=1;prompt="Continue safely. Choose your own route.";}
   if(yard&&paper.Completed<deck.Length-1&&deck[paper.Completed]!=10){
    if(!circuitReady){
     prompt=slow==0?"Check traffic and move off when safe.":"Find a flat, open area. Stop and press F7 to place the exercise.";
     if(slow!=0&&speed<1&&Tap(Keys.F7)){circuitReady=true;slow=1;Issue();}
     return;
    }
   }
   if(yard&&paper.Completed<deck.Length-1&&deck[paper.Completed]==10)prompt="Find an uphill stretch and drive slowly up it.";
   bool laneLesson=practice&&course==5&&Math.Abs(deck[paper.Completed])==2&&slow!=0;
   if(laneLesson&&Now-laneClock>=175)GuideLaneLesson();
   if(laneLesson&&trainingRoad!=null)return;
   if(!yard&&!(laneLesson?LaneReadyToAsk():QuietRoad()))return;
   if(Now>next && speed>(yard?3:12) && speed<limit){
    next=Now+650;
    if(!yard && !shortLesson && paper.Completed==deck.Length-1 && mileage<900){prompt="Continue safely until the final parking exercise.";return;}
    if(!Choose())return;
    Issue();
   }
   return;
  }
  int cmd=deck[paper.Completed],dir=Math.Sign(cmd);
  int dt=waitTick==0?0:Math.Max(0,Math.Min(500,Now-waitTick));waitTick=Now;
  if(!yard&&step==8&&cmd!=6&&cmd!=3&&HoldForTraffic(cmd,dt))return;
  WatchOpportunities(cmd);
  if(TurnGuide(cmd))return;
  if(!yard&&!leadingTurn&&Math.Abs(cmd)==1&&turnAt==0&&ExitQueue(cmd)){
   phase=3;next=Now+9000;intentAt=0;
   Speak(speech[24]);prompt="That exit is blocked. Follow the road when clear.";if(practice)Note("Exit blocked. Wait for a clear junction.");return;
  }
  if(!yard&&cmd!=6&&cmd!=3&&step==8){
   bool waiting=AtSignal()||Now<emergencyUntil||Now<brakeUntil||Now<priorityUntil&&priorityRank>=3||
    speed<3&&(car.IsStoppedAtTrafficLights||Now<crossBusy||close!=0||blocked)||
    (cmd==4||cmd==5)&&turnAt==0&&(!safeStop||approach||Now<rightBusy)||
    Math.Abs(cmd)==2&&turnAt==0&&Now<(cmd>0?leftBusy:rightBusy);
   if(waiting){issued+=dt;if(practice&&Now>=priorityUntil&&Now>=encourageUntil&&Now>=correctionUntil){encourage=AtSignal()?"Wait for the lights. The timer is paused.":Now<crossBusy?"Let cross traffic clear. The timer is paused.":"Wait for a safe gap. The timer is paused.";encourageUntil=Now+950;}}
  }
  if((!AtSignal()&&ConflictsWithLane(cmd))||cmd==1&&RestrictedLeft()){
   phase=3;next=Now+12000;intentAt=0;if(cmd!=3)Lights(0);
   Speak("Understood. Continue until conditions allow.");return;
  }

  if(Tap(Keys.U)&&step==8&&cmd!=6){
   if(practice){deferrals++;encourage=Now<crossBusy?"Cross traffic ahead. We can wait.":Math.Abs(cmd)==2&&Now<(cmd>0?leftBusy:rightBusy)?"That lane is busy. Wait for a gap.":"We will try again when the road is clear.";encourageUntil=Now+4300;}
   Lights(0);
   circuitReady=false;phase=3;next=Now+rng.Next(8000,15000);
   if(!shortLesson&&paper.Completed<deck.Length-1){int j=rng.Next(paper.Completed,deck.Length-1);if(j!=paper.Completed)deferrals=0;deck[paper.Completed]=deck[j];deck[j]=cmd;}
   Speak("Understood. Continue until conditions allow.");return;
  }
  if(cmd==3){FollowRoad(dt);return;}
  // Elapsed time alone cannot establish that a safe opportunity existed.
  if(Assessment.RetryDue(Now-issued,step,cmd,stable)){
   Game.LogTrivial("DMV deferred order "+cmd+" without deduction");
   circuitReady=false;phase=3;next=Now+10000;intentAt=turnAt=stable=0;
   if(practice)deferrals++;
   Speak("Understood. Continue until conditions allow.");return;
  }
  Vector3 move=car.Position-origin;
  float yaw=Assessment.Delta(heading,car.Heading);
  float forward=Vector3.Dot(move,Axis(heading)),side=Vector3.Dot(move,Axis(heading+90));
  if(cmd>=12){RulesDrill(cmd,forward,side);return;}
  if(cmd>=6){Exercise(cmd,forward,yaw);return;}
  bool ok=false;
  // Accumulated offset from the issue heading alone can be a bend in the road.
  if(Math.Abs(cmd)==2&&turnAt==0&&Math.Abs(yaw)<2&&Math.Abs(side)<.65f&&forward>8){
   origin=car.Position;heading=car.Heading;intentAt=0;lanePeak=0;return;
  }
  int toward=cmd>=4?-1:dir;
  bool starting=speed>2&&(Math.Abs(cmd)==1?yaw*toward>4:side*toward>.25f);
  if(!starting)intentAt=0;
  else if(intentAt==0)intentAt=Now;
  if(Math.Abs(cmd)==1){
   if(leadingTurn){
    if(Math.Abs(yaw)>24){phase=3;next=Now+10000;Speak(speech[24]);}
    return;
   }
   if(Math.Abs(yaw)>25 && turnAt==0){turnAt=Now;Check(dir);if(speed>38)Fault("Turn taken too fast",4);}
   if(Assessment.Turn(yaw)==-dir){Lights(0);Fault("Wrong turn",8);phase=3;next=Now+14000;Speak(practice?"That was the wrong direction. Continue safely.":"Continue driving safely.");return;}
   ok=Assessment.Turn(yaw)==dir && speed>4;
  }else if(Math.Abs(cmd)==2){
   lanePeak=Math.Max(lanePeak,yaw*dir);
   if(turnAt==0&&signal!=dir&&side*dir>1.25f&&Math.Abs(yaw)>12){
    phase=3;next=Now+10000;Speak("Understood. Continue until conditions allow.");return;
   }
   // Wait for countersteering or a matching indicator to distinguish a bend.
   if(side*dir>1.25f&&turnAt==0&&(signal==dir||lanePeak-yaw*dir>1.5f)){Check(dir);turnAt=Now;}
   ok=turnAt!=0&&Assessment.Lane(forward,side*dir,yaw)&&speed>8;
  }else{
   ok=AtCurb();
   if(turnAt==0&&(ok||signal==-1&&speed>2&&speed<7&&curbRight&&mileage-curbAtMileage>2&&Now-issued>2000)){
    Check(-1);turnAt=Now;
   }
   if(ok&&cmd==5){
    prompt=!practice?"Secure the vehicle.":step==8?"G    Select Park":step==9?"H    Apply parking brake":step==11?"Switching off":"O    Shut down engine";
    if(step==8&&Tap(Keys.G)){ShiftTo(gear,2);step++;Note("Park selected");}
    else if(step==9&&Tap(Keys.H)){Reach(7);step++;N.SET_VEHICLE_HANDBRAKE(car,true);Note("Parking brake on");}
    else if(step==10&&Tap(Keys.O)){Reach(5);step=11;return;}
    else if(step==11&&Now>=reachAt&&pendingHands.Count==0){Ignition(false);Done();return;}
    if(stable==0)stable=Now;
    return;
   }
   if(cmd==5 && !ok && stable!=0){stable=0;step=8;gear=1;N.SET_VEHICLE_HANDBRAKE(car,false);}
  }
  if(!ok){stable=0;return;}
  if(stable==0)stable=Now;
  if(Now-stable>(cmd==4?2000:650)){
   if(cmd==4){slow=0;Game.LogTrivial("DMV pull-over complete");Note("Stop accepted. Check traffic before moving off.");}
   Done();
  }
 }
}
