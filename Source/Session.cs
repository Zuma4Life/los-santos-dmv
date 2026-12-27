using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

using Rage;
public static partial class EntryPoint {
 static bool practice,yard,shuffleWorld,weatherSet,female,logged,reviewStarted;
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
  begun=Now;readPage=feedbackAt=0;logged=reviewStarted=false;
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
  ClearLaneGuide();emitters[2].Stop();Lights(0);paper.Critical=reason;phase=6;
  reviewAt=Now;reviewEnd=0;StopVoice();
  if(car.Speed>.45f)Speak(speech[30]);
 }
 static bool verdictGiven;
 static int panStart;
 static float startYaw,startPitch;
 static void ClearDebrief(){verdictGiven=false;}
 static void FaceInstructor(){
  var eye=Eye;
  var face=N.GET_PED_BONE_COORDS<Vector3>(examiner,31086,0f,0f,.025f);
  var d=N.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS<Vector3>(car,face.X,face.Y,face.Z)-eye;
  float t=School.Smooth((Now-panStart)/900f);
  float yaw=(float)(Math.Atan2(-d.X,d.Y)*180/Math.PI);
  float pitch=5f+(float)(Math.Atan2(d.Z,Math.Sqrt(d.X*d.X+d.Y*d.Y))*180/Math.PI);
  gaze=startYaw+(yaw-startYaw)*t;
  vertical=startPitch+(pitch-startPitch)*t;
  AimDriver(Rules.ShoulderLean(startYaw)*(1-t));
  N.SET_IK_TARGET(examiner,1,car,-1,eye.X,eye.Y,eye.Z,0,300,180);
 }
 static void Review(){
  N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,75,true);N.DISABLE_CONTROL_ACTION(0,37,true);
  if(!reviewStarted){
   if(car.Speed>.45f&&car.Driver==me){
    DriverView();Dashboard(speech[30]);
    if(Now-reviewAt>9000||gear<0)N.SET_VEHICLE_HANDBRAKE(car,true);
    else if(Now-reviewAt>5000)N.xE8A25867FBA3B05E(0,72,1f);
    return;
   }
   reviewStarted=true;reviewAt=Now;reviewEnd=Now+10500;
   N.SET_VEHICLE_HANDBRAKE(car,true);Ignition(false);StopVoice();
   if(car.GetPedOnSeat(0)!=examiner||car.Driver!=me){Reveal();return;}
   if(mirrorCam==0)DriverView();
   if(mirrorCam==0){Reveal();return;}
   panStart=Now;startYaw=gaze;startPitch=vertical;writeAt=0;
   N.TASK_LOOK_AT_ENTITY(examiner,me,10500,2048,3);
   Speak(speech[31]);
  }
  N.DISABLE_CONTROL_ACTION(0,72,true);N.SET_VEHICLE_HANDBRAKE(car,true);
  int elapsed=Now-reviewAt;
  if(elapsed>300&&Tap(Keys.Space)){Reveal();return;}
  FaceInstructor();
  if(!verdictGiven){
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
  StopVoice();ClearDebrief();CloseMirror();N.SET_FOLLOW_VEHICLE_CAM_VIEW_MODE(oldView);EndCamera();shopInput.Suspend();phase=5;playbackStart=Now;until=Now+120000;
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
