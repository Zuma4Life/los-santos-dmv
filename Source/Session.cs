using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

using Rage;
public static partial class EntryPoint {
 static bool practice,yard,shuffleWorld,weatherSet,female,logged,reviewStarted,clipboard;
 static uint weather;
 static TimeSpan clock;
 static int begun,reviewAt,reviewEnd,feedbackAt,readPage;
 static string directory {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Plugins");}}
 static string Licence {get{return Path.Combine(directory,"RoadTest-licence-"+me.Model.Hash+".txt");}}
 static string Mode {get{return (practice?"PRACTICE":"EXAM")+"  /  "+(shortLesson?School.Names[course]:circuit?"CIRCUIT":yard?"SKILLS":"ROAD");}}
 static readonly int[] best=Enumerable.Repeat(-1,School.Names.Length).ToArray();
 static bool newBest;
 static readonly bool[] completedLessons=new bool[School.Names.Length];
 static int CompletedCount {get{return Array.FindAll(completedLessons,b=>b).Length;}}
 static void ReadCompletions(){
  try{
   var path=Path.Combine(directory,"RoadTest-results.txt");
   if(File.Exists(path))foreach(var line in File.ReadLines(path)){
    int id=School.RecordedLesson(line);
    if(id>=3){
     int score=School.ScoreFromRecord(line);
     if(score>=0){completedLessons[id]=true;best[id]=Math.Max(best[id],score);}
    }
   }
   Game.LogTrivial("DMV completed lessons "+CompletedCount);
  }catch(Exception e){Game.LogTrivial("DMV history "+e.Message);}
 }
 static int instructorTurn;
 static void Begin(){
  female=instructorTurn++==0?rng.Next(2)==0:!female;
  begun=Now;readPage=feedbackAt=0;logged=reviewStarted=clipboard=false;
  if(shuffleWorld){
   weather=N.x564B884A05EC45A3<uint>();
   clock=new TimeSpan(N.GET_CLOCK_HOURS<int>(),N.GET_CLOCK_MINUTES<int>(),N.GET_CLOCK_SECONDS<int>());weatherSet=true;
   N.SET_CLOCK_TIME(rng.Next(6,21),rng.Next(60),0);
   N.SET_WEATHER_TYPE_NOW(new[]{"CLEAR","CLOUDS","OVERCAST","RAIN","EXTRASUNNY"}[rng.Next(5)]);
  }
  ResetCoach();ClearCabin();ClearRoad();LoadProfile();
 }
 static void Restore(){
  CloseMirror();
  if(weatherSet){weatherSet=false;N.SET_CLOCK_TIME(clock.Hours,clock.Minutes,clock.Seconds);
   foreach(string w in new[]{"EXTRASUNNY","CLEAR","CLOUDS","SMOG","FOGGY","OVERCAST","RAIN","THUNDER","CLEARING","NEUTRAL","SNOW","BLIZZARD","SNOWLIGHT","XMAS","HALLOWEEN"})
    if(new Model(w).Hash==weather){N.SET_WEATHER_TYPE_NOW(w);break;}}
 }
 static void Feedback(string why,int cost){
  if(!practice)return;
  if(Now<feedbackAt&&cost<=correctionRank)return;
  correctionRank=cost;feedbackAt=Now+3500;
  correctionTitle=why;correctionAdvice=SafetyRules.Explain(why);
  correctionUntil=Now+(cost>=12?10500:7000);
  correctionCue=detailed?AdviceClip(why.ToLowerInvariant()):-1;
  queuedLesson=0;
 }
 static void Finish(string reason){
  if(phase>=5)return;
  if(reason!=null&&reason!="Practice stopped")SaveIncident(reason,0);
  emitters[2].Stop();CloseMirror();Lights(0);paper.Critical=reason;phase=6;
  reviewAt=Now;reviewEnd=0;StopVoice();
  if(car.Speed>.45f)Speak(speech[30]);
 }
 static Rage.Object reviewBoard;
 static bool verdictGiven,boardRequested;
 static Model boardModel;
 static void ClearDebrief(){
  if(Alive(reviewBoard))reviewBoard.Delete();
  reviewBoard=null;
  if(boardRequested)N.SET_MODEL_AS_NO_LONGER_NEEDED(boardModel.Hash);
  boardRequested=verdictGiven=false;
 }
 static void Review(){
  N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,75,true);N.DISABLE_CONTROL_ACTION(0,37,true);
  if(!reviewStarted){
   if(car.Speed>.45f&&car.Driver==me){
    Dashboard(speech[30]);
    if(Now-reviewAt>9000||gear<0)N.SET_VEHICLE_HANDBRAKE(car,true);
    else if(Now-reviewAt>5000)N.xE8A25867FBA3B05E(0,72,1f);
    return;
   }
   reviewStarted=true;reviewAt=Now;reviewEnd=Now+10500;
   N.SET_VEHICLE_HANDBRAKE(car,true);Ignition(false);StopVoice();
   N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(oldView);
   if(car.GetPedOnSeat(0)!=examiner||car.Driver!=me){Reveal();return;}
   boardModel=new Model("p_amb_clipboard_01");
   if(N.IS_MODEL_VALID<bool>(boardModel.Hash)){N.REQUEST_MODEL(boardModel.Hash);boardRequested=true;}
   var eye=car.GetOffsetPosition(new Vector3(-.045f,.51f,.56f));
   camera=N.CREATE_CAM_WITH_PARAMS<int>("DEFAULT_SCRIPTED_CAMERA",eye.X,eye.Y,eye.Z,0f,0f,0f,57f,true,2);
   var target=car.GetOffsetPosition(new Vector3(.345f,-.09f,.44f));
   N.POINT_CAM_AT_COORD(camera,target.X,target.Y,target.Z);
   N.SET_CAM_NEAR_CLIP(camera,.055f);
   N.RENDER_SCRIPT_CAMS(true,true,520,true,false);
   Speak(speech[31]);
  }
  N.DISABLE_CONTROL_ACTION(0,72,true);N.SET_VEHICLE_HANDBRAKE(car,true);
  int elapsed=Now-reviewAt;
  if(elapsed>300&&Tap(Keys.Space)){Reveal();return;}
  if(!clipboard&&boardRequested&&N.HAS_MODEL_LOADED<bool>(boardModel.Hash)){
   clipboard=true;
   try{
    reviewBoard=new Rage.Object(boardModel,car.Position);
    reviewBoard.IsPersistent=true;reviewBoard.IsCollisionEnabled=false;
    N.ATTACH_ENTITY_TO_ENTITY(reviewBoard,car,-1,.355f,.145f,.237f,19f,0f,-9f,false,false,false,false,2,true);
   }catch(Exception e){Game.LogTrivial("DMV clipboard unavailable "+e.Message);}
  }
  if(clipboard&&Alive(reviewBoard)){
   N.SET_IK_TARGET(examiner,3,car,-1,.245f,.12f,.24f,0,240,220);
   if(!verdictGiven)N.SET_IK_TARGET(examiner,4,car,-1,.39f+.026f*(float)Math.Sin(elapsed*.018),.153f,.265f,0,215,240);
  }
  if(!verdictGiven){
   if(elapsed<630)N.SET_IK_TARGET(examiner,1,car,-1,-.37f,-.145f,.57f,0,180,150);
   else N.SET_IK_TARGET(examiner,1,car,-1,.35f,.16f,.24f,0,290,200);
   if(School.DebriefAdvance(elapsed,player==null&&Now>=voiceUntil,false)){
    StopVoice();verdictGiven=true;reviewAt=Now;
    N.TASK_LOOK_AT_ENTITY(examiner,me,5200,2048,3);
    Speak(speech[practice?32:paper.Passed?33:34]);
   }
  }
  string outcome=practice?(paper.Critical==null?"Practice complete":"Practice ended"):paper.Passed?"Test passed":"Test failed";
  Show(2,verdictGiven?outcome+"    /    "+paper.Score+" out of 100":"Reviewing your assessment...");
  if(Now>=reviewEnd||verdictGiven&&School.DebriefAdvance(Now-reviewAt,player==null&&Now>=voiceUntil,true))Reveal();
 }
 static void Reveal(){
  StopVoice();ClearDebrief();EndCamera();shopInput.Suspend();phase=5;playbackStart=Now;until=Now+120000;
  string verdict=practice?(paper.Critical==null?"PRACTICE COMPLETE":"PRACTICE ENDED"):paper.Passed?"PASS":"FAIL";
  result=verdict+"   "+paper.Score+"/100   |   "+paper.Completed+"/"+deck.Length+"   |   "+(int)mileage+" m";
  Show(5);
  if(logged)return;logged=true;
  newBest=false;
  if(shortLesson&&paper.Critical==null&&paper.Completed==deck.Length){
   newBest=paper.Score>best[course];completedLessons[course]=true;
   best[course]=Math.Max(best[course],paper.Score);
  }
  try{
   Directory.CreateDirectory(directory);
   string record=DateTime.Now+"   "+Mode+"   "+result+"   "+paper.Critical+Environment.NewLine+string.Join(Environment.NewLine,paper.Notes)+Environment.NewLine+Environment.NewLine;
   foreach(var item in incidents)record+=item.caption+"   "+item.street+"   "+item.tip+Environment.NewLine;
   File.AppendAllText(Path.Combine(directory,"RoadTest-results.txt"),record);
   if(paper.Passed&&!practice&&!yard)File.WriteAllText(Licence,"Los Santos DMV | Fictional driving licence"+Environment.NewLine+record);
  }catch(Exception ex){Game.DisplayNotification("Could not save test history.");Game.LogTrivial(ex.Message);}
 }
 static void Results(){
  Show(5);if(!ReadShop())return;readPage+=change;
  int pages=ReviewPages();
  if(change!=0){playbackStart=Now;until=Now+120000;}
  readPage=(readPage+pages)%pages;
  if(practice&&(HitKey(12)||(click&&ShopLayout.Retry(mx,my))||(pad&&Press(203)))){
   if((Alive(car.Driver)&&car.Driver!=me)||(me.IsInAnyVehicle(false)&&me.CurrentVehicle!=car)){
    Game.DisplayNotification("Free the driver's seat to retry.");return;
   }
   SoundMenu("SELECT");Show(0);shopInput.Suspend();StopVoice();
   Reset();retryFromDesk=true;return;
  }
  if(Now>until||accept||back)Reset();
 }
}
