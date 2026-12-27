using System;
using System.IO;
using System.Windows.Forms;
using Rage;
using Color=System.Drawing.Color;

public static partial class EntryPoint {
 static readonly int[] preferences={1,1,1,1,1};
 static int savedCar=-1;
 static string SettingsPath {get{return Asset("DriverPreferences.txt");}}
 static void ApplyTutorial(){
  coach=(preferences[model]&1)!=0;detailed=(preferences[model]&2)!=0;
 }
 static void LoadPreferences(){
  try{
   if(File.Exists(SettingsPath)){
    var lines=File.ReadAllLines(SettingsPath);
    if(lines.Length==preferences.Length+1){
     for(int i=0;i<preferences.Length;i++){
      int value;
      if(int.TryParse(lines[i+1],out value)&&value>=0&&value<=3)preferences[i]=value;
      if(availableCars[i]&&lines[0]==models[i])model=i;
     }
    }
   }
  }catch(Exception ex){Game.LogTrivial("DMV preferences "+ex.Message);}
  savedCar=model;ApplyTutorial();
 }
 static void SavePreferences(){
  int mode=ShopLayout.Tutorial(coach,detailed);
  if(savedCar==model&&preferences[model]==mode)return;
  savedCar=model;preferences[model]=mode;
  try{
   var data=new string[preferences.Length+1];data[0]=models[model];
   for(int i=0;i<preferences.Length;i++)data[i+1]=preferences[i].ToString();
   string temp=SettingsPath+".tmp";
   File.WriteAllLines(temp,data);
   if(File.Exists(SettingsPath))File.Replace(temp,SettingsPath,null);else File.Move(temp,SettingsPath);
  }catch(Exception ex){Game.LogTrivial("DMV preferences not saved "+ex.Message);}
 }
 static int mirrorToastUntil,storedMirror;
 static void ConfirmGlass(int i){
  storedMirror=i;mirrorToastUntil=Now+1350;Foley("RelayOff",mounts[i]);
 }
 static void DrawConfirmation(){
  if(uiTime>=mirrorToastUntil||tuning>=0||seatEdit)return;
  var green=Color.FromArgb(95,245,153);
  Box(690,674,220,30,ink);
  for(int j=0;j<6;j++)Box(702+j,688+j,3,3,green);
  for(int j=0;j<11;j++)Box(707+j,693-j,3,3,green);
  Label(mirrorNames[storedMirror]+" mirror saved",728,679,16,white,174);
 }
 static void Medal(int id,int y,bool active){
  int score=best[id];
  Color metal=score>=90?Color.FromArgb(245,186,53):score>=80?Color.FromArgb(184,198,215):Color.FromArgb(197,127,78);
  Box(603,y+5,5,8,Color.FromArgb(38,87,151));Box(609,y+5,5,8,Color.FromArgb(201,65,55));
  for(int j=-7;j<=7;j++){
   int r=(int)Math.Sqrt(52-j*j);
   Box(609-r,y+18+j,2*r+1,1.2f,metal);
  }
  Box(606,y+13,6,1.5f,white);
  RightText(School.Medal(score)+"   "+score+"/100",740,y+6,15,active?black:white,118);
 }
 static readonly string[] objectives={
  "Choose your route today. I'll give you directions in traffic, then we'll park.",
  "We'll practise parking, a hill start and a three-point turn. Take it slowly.",
  "On this circuit, watch the signals, stay in your lane and take the second exit.",
  "Let's work on car control. Drive straight, pull over smoothly, then park.",
  "We'll practise a left turn and a right turn, then find somewhere to park.",
  "We'll change lanes in both directions, then park. Check your blind spots before moving.",
  "We'll reverse into a bay, practise parallel parking, then secure the car.",
  "We'll practise a stop, a traffic light and a roundabout before parking.",
  "I'll give you directions as we go. Drive safely and follow the road signs."
 };
 static int briefing=-1,briefAt;
 static bool delivered;
 static void BeginBrief(){
  briefing=practice?course:8;briefAt=Now;delivered=false;
  if(practice&&!coach&&!detailed){briefing=-1;Speak(speech[2]);}
 }
 static bool Briefing(){
  if(briefing<0)return false;
  N.DISABLE_CONTROL_ACTION(0,71,true);N.DISABLE_CONTROL_ACTION(0,72,true);
  N.DISABLE_CONTROL_ACTION(0,76,true);IdleLock();
  bool skip=Now-briefAt>300&&Tap(Keys.Space);
  if(!skip&&!delivered){
   if(player!=null||Now<voiceUntil){Show(0);return true;}
   delivered=true;briefAt=Now;
   if(!practice||detailed)PlayLine(57+briefing);
  }
  if(skip||Now-briefAt>=6600&&player==null){
   if(skip)StopVoice();
   briefing=-1;ResetLook();Speak(speech[practice?2:1]);Show(0);return true;
  }
  Show(7);return true;
 }
 static void DrawBrief(){
  if(briefing<0)return;
  bool visual=!practice||coach;
  float y=visual?603:685;
  Box(492,y,616,visual?127:45,ink);Box(492,y,4,visual?127:45,gold);
  Label((practice?"INSTRUCTOR":"EXAMINER")+"    /    "+School.Names[course],514,y+12,17,aqua,420);
  RightText("SPACE   Skip",1087,y+13,14,muted,110);
  if(!visual)return;
  string s=objectives[briefing];int cut=s.Length<=61?s.Length:s.LastIndexOf(' ',61);
  Label(s.Substring(0,cut),514,y+45,18,white,572);
  if(cut<s.Length)Label(s.Substring(cut+1),514,y+70,18,white,572);
  Box(514,y+109,572,3,slate);Box(514,y+109,572*Math.Min(1,(Now-briefAt)/6600f),3,aqua);
 }
 static bool baysProtected;
 static void ProtectBays(bool enable){
  if(enable==baysProtected)return;
  // Restrict parked car generators to small boxes along the three curb spaces.
  for(int i=0;i<3;i++)for(int j=-1;j<=1;j++){
   Vector3 p=LaneReference(i)+Axis(LotHeading-90)*2.15f+Axis(LotHeading)*(1.85f*j);
   N.xC12321827687FE4D(p.X-1.31f,p.Y-1.31f,p.Z-2f,p.X+1.31f,p.Y+1.31f,p.Z+2f,!enable,false);
  }
  baysProtected=enable;
 }
}