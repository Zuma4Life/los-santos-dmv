using System;
using System.IO;

using System.Windows.Forms;
using Rage;
public static partial class EntryPoint {
 static readonly string[] speech={
  "Welcome. Please take the driver's seat.",
  "Prepare the car and move off when ready.",
  "Adjust your seat and mirrors, then fasten your belt.",
  "Move off when safe.",
  "Check your mirrors and signal before moving off.",
  "Take the next safe left turn.",
  "Turn right at the next safe opportunity.",
  "When safe, change one lane to the left.",
  "When safe, change one lane to the right.",
  "Continue straight for eighty metres.",
  "Find a safe place and pull over on the right.",
  "Emergency stop. Brake now!",
  "Reverse parallel park inside the four markers.",
  "Reverse into the marked bay on your right.",
  "Drive into the angled bay on your right.",
  "Stop on the slope and hold the brake.",
  "Perform a three point turn when clear.",
  "Stop completely before the white line, then proceed.",
  "Observe the training signal. Cross only on green.",
  "Stay between the solid white lines.",
  "Take the second exit at the roundabout.",
  "Park on the right, then secure the car.",
  "Check traffic and move off when safe.",
  "Thank you. Continue driving safely.",
  "Understood. Continue until conditions allow.",
  "Watch your speed.",
  "Check your blind spot.",
  "Check your mirrors.",
  "Signal before moving.",
  "Take your time.",
  "Please stop safely for your review.",
  "One moment while I review your assessment.",
  "Let's review your practice session.",
  "Congratulations. You passed your driving test.",
  "Unfortunately, you did not pass this time."
 };
 static SpeechJob player;
 static int nextPan;
 static void VoicePosition(out float pan,out float gain,out float rear){
  pan=rear=0;gain=.75f;
  if(Alive(examiner))LocateSound(N.GET_PED_BONE_COORDS<Vector3>(examiner,31086,0f,0f,0f),1f,out pan,out gain,out rear);
 }
 static bool mouthOpen,faceFailed;
 static int talkUntil;
 static void Mouth(bool voiced){
  if(faceFailed)return;
  if(voiced)talkUntil=Now+125;
  bool speaking=player!=null&&player.Active&&Now<talkUntil;
  if(mouthOpen==speaking)return;
  mouthOpen=speaking;
  try{
   if(Alive(examiner))N.xE1E65CA8AC9C00ED(examiner,speaking?"mic_chatter":"mood_normal_1",speaking?"mp_facial":female?"facials@gen_female@base":"facials@gen_male@base");
  }catch(Exception ex){faceFailed=true;Game.LogTrivial("DMV facial animation unavailable "+ex.Message);}
 }
 static void MixSpeech(){
  Mouth(player!=null&&player.Talking);
  if(player==null)return;
  if(player.Active){
   voiceUntil=Now+260;
   if(Now<nextPan)return;
   nextPan=Now+32;
   try{float p,v,rear;VoicePosition(out p,out v,out rear);player.Update(p,v,rear);}
   catch(Exception e){player.Update(0,.75f);Game.LogTrivial("DMV speech position: "+e.Message);nextPan=Now+1000;}
   return;
  }
  if(player.Error!=null)Game.LogTrivial("DMV audio failure: "+player.Error);
  player.Dispose();player=null;
 }
 static int pendingVoice=-1,pendingPhase,currentLine=-1,voiceAt;
 static void StopVoice(){
  talkUntil=0;Mouth(false);pendingVoice=currentLine=-1;voiceUntil=0;speakingLesson=false;queuedLesson=0;
  if(player!=null){player.Dispose();player=null;}
 }
 static void Say(string text){

  int i=Array.IndexOf(speech,text);
  if(i<0)i=Array.IndexOf(alternate,text);
  if(i<0){
   if(text.Contains("uphill"))i=56;
   else if(text.Contains("wrong direction")||text.Contains("try again"))i=24;
   else if(text.StartsWith("Continue"))i=23;
   else if(text=="Brake now.")i=11;
   else return;
  }
  PlayLine(i);
 }
 static void PlayLine(int i){
  if(i==currentLine&&(player!=null||Now<voiceUntil))return;
  if(i==11){StopVoice();StartLine(i);return;}
  if(i<35)queuedLesson=0;
  if(player!=null||Now<voiceUntil){
   // One current instruction, never a backlog of obsolete coaching or corrections.
   if(i==23||i==24||i>=25&&i<=29&&pendingVoice>=0)return;
   pendingVoice=i;pendingPhase=phase;voiceAt=Now;return;
  }
  pendingVoice=-1;StartLine(i);
 }
 static void PumpVoice(){
  MixSpeech();
  if(pendingVoice<0||Now<voiceUntil)return;
  int i=pendingVoice;pendingVoice=-1;
  if(phase==0||phase!=pendingPhase||i>=25&&i<=29&&Now-voiceAt>3000)return;
  if(i>=35&&i<56&&(!practice||!detailed))return;
  StartLine(i);
 }
 static void StartLine(int i){
  try{
   if(player!=null){player.Dispose();player=null;}
   int take=i>=57?0:PickTake(i);
   if(i<speech.Length&&(prompt==speech[i]||prompt==alternate[i]))prompt=take==0?speech[i]:alternate[i];
   string file=Asset(Path.Combine("Voice",female?"F":"M",(i>=57?"Brief"+(i-57):i.ToString("00")+(take==0?"":"b"))+".wav"));
   float p,v,rear;VoicePosition(out p,out v,out rear);
   player=new SpeechJob(file,p,v,null,rear);nextPan=Now+32;
   currentLine=i;speakingLesson=i>=35&&i<56;voiceUntil=Now+260;
   Game.LogTrivial("DMV speech "+(female?"F":"M")+i+" take="+take);
   if(Alive(examiner)&&Alive(me)&&phase!=1&&phase!=6&&speed<3)N.TASK_LOOK_AT_ENTITY(examiner,me,900,2048,3);
  }catch(Exception e){Game.LogTrivial("DMV voice: "+e.Message);}
 }
 static int tuning,adjustAt,lookAt,gasAt,heldLook;
 static int[] az=new int[3],el=new int[3];
 static int oldAz,oldEl,confirmedLook;
 static string Profile {get{return Asset(custom?"Glass08-"+variant+".txt":"Views-"+models[model]+".txt");}}
 static void LoadProfile(){
  SeatInit();skipMouse=true;tuning=-1;adjustAt=lookAt=gasAt=heldLook=confirmedLook=0;Array.Clear(seen,0,3);
  az=new int[3];el=new int[3];
  try{
   if(!File.Exists(Profile))return;
   string[] a=File.ReadAllLines(Profile);
   if(a.Length!=6)return;
   for(int i=0;i<3;i++){az[i]=Rules.AimStep(model,i,false,int.Parse(a[i]));el[i]=Rules.AimStep(model,i,true,int.Parse(a[i+3]));}
  }catch(Exception e){Game.LogTrivial(e.Message);}
 }
 static void LeaveMirror(){
  if(tuning<0)return;
  int i=tuning;
  az[i]=oldAz;el[i]=oldEl;
  if(kitReady)FitPart(i);
  tuning=-1;
 }
 static void SelectMirror(){
  if(phase==2&&Now<reachAt&&reachKind>=4)return;
  if(tuning>=0&&phase==2&&speed<=.5f&&!seatEdit)return;
  int i=heldLook-1;
  if(confirmedLook!=heldLook)confirmedLook=0;
  if(confirmedLook!=0||i<0||i>2||speed>.5f||seatEdit||phase!=2||!Rules.Observed(heldLook,Now-lookAt)){LeaveMirror();return;}
  if(tuning==i)return;
  LeaveMirror();glideAt=0;tuning=i;oldAz=az[i];oldEl=el[i];adjustAt=Now;mirrorReachStart=Now;reachAt=0;
  Game.LogTrivial("DMV selected by mouse "+mirrorNames[i]);
 }
 static int glideAt,glideH,glideV;
 static void Tune(){
  int i=tuning,priorH=az[i],priorV=el[i];
  foreach(int id in new[]{27,172,173,174,175,176,177})N.DISABLE_CONTROL_ACTION(0,id,true);
  if(kitReady&&Now>=adjustAt){
   int h=(Held(Keys.Left)?1:0)-(Held(Keys.Right)?1:0);
   int v=(Held(Keys.Up)?1:0)-(Held(Keys.Down)?1:0);
   if(h!=0||v!=0){az[i]=Rules.AimStep(model,i,false,az[i]+(kitReady?-h:h));el[i]=Rules.AimStep(model,i,true,el[i]+v);adjustAt=Now+85;}
  }
  if(kitReady&&Tap(Keys.Delete))az[i]=el[i]=0;
  if(kitReady&&(priorH!=az[i]||priorV!=el[i])){
   NudgeWrist(az[i]-priorH,el[i]-priorV);
   glideAt=Now;glideH=priorH;glideV=priorV;

  }
  if(kitReady&&glideAt>0){
   float t=School.Smooth((Now-glideAt)/80f);
   FitGlass(i,glideH+(az[i]-glideH)*t,glideV+(el[i]-glideV)*t);
   if(t>=1)glideAt=0;
  }

  engineLive=N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car);
  if(!kitReady)Show(2,mirrorNames[i]+" mirror","Enter   Confirm       Backspace   Cancel");
  else Show(2,mirrorNames[i]+(kitReady?" mirror":" mirror glance")+"     H "+az[i]+"/"+Rules.Limit(model,i,false)+"     V "+el[i]+"/"+Rules.Limit(model,i,true),"Arrows   Aim       Enter   Save       Delete   Reset       Backspace   Cancel");
  bool cancel=Tap(Keys.Back);
  if(cancel||Tap(Keys.Return)){
   if(cancel){az[i]=oldAz;el[i]=oldEl;if(kitReady)FitPart(i);}
   else{
    if(kitReady)FitPart(i);
     if(kitReady)Game.LogTrivial("DMV glass saved "+i+" "+az[i]+","+el[i]+" rotation "+kit[i].Rotation);
    mask|=1<<(i+1);
    try{if(kitReady)File.WriteAllLines(Profile,Array.ConvertAll(new[]{az[0],az[1],az[2],el[0],el[1],el[2]},x=>x.ToString()));ConfirmGlass(i);}
    catch(IOException){Note("View saved for this drive only");}
   }
   tuning=-1;confirmedLook=heldLook;
  }
 }
 static void Glance(){
  if(!Rules.Observed(heldLook,Now-lookAt))return;
  if(heldLook>=1&&heldLook<=5){lookMiles[heldLook]=mileage;lookBearing[heldLook]=car.Heading;}
  if(heldLook==4)left=Now;
  else if(heldLook==5)right=Now;
  else {
   seen[heldLook-1]=Now;
   mirror=seen[1];
  }
  if(!credited){Game.LogTrivial("DMV observation "+heldLook+" dwell "+(Now-lookAt));credited=true;}
 }
 static void Ignition(bool on){
  N.SET_VEHICLE_ENGINE_ON(car,on,!on,true);
 }
 static void IdleLock(){
  N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,72,true);
  N.SET_VEHICLE_HANDBRAKE(car,true);
  if(N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car))Ignition(false);
 }
 static void Throttle(){
  if(step!=8||gear==0||Now<brakeUntil){gasAt=0;return;}
  float input=N.GET_CONTROL_NORMAL<float>(0,gear==1?71:72);
  if(input<.02f)gasAt=0;
  else if(gasAt==0)gasAt=Now;
  float factor=Rules.Torque(speed,gasAt==0?0:Now-gasAt,gear<0);
  N.xB59E4BD37AE292DB(car,factor);
 }
}
