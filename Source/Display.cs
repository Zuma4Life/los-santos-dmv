using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using Rage;
using Color=System.Drawing.Color;
using Rect=System.Drawing.RectangleF;
using Point=System.Drawing.PointF;
public static partial class EntryPoint {
 static readonly Color ink=Color.FromArgb(245,9,24,36), aqua=Color.FromArgb(88,239,208),white=Color.White,
  muted=Color.FromArgb(170,193,207),slate=Color.FromArgb(30,51,67),red=Color.FromArgb(255,109,104);
 static readonly Dictionary<string,Texture> art=new Dictionary<string,Texture>();
 static bool glassAvailable=true;
 static int selection,model,uiTime,uiMode;
 static bool panelOpen,licensed,engineLive,showHelp;
 static string[] models={"rtprem","premier","rtasea","rtprimo","rtx32"};

 static string uiPrompt="",uiStatus="";
 static float scale,x0,y0;
 sealed class Frame {
  public readonly int stamp=Environment.TickCount;
  public readonly List<Action<Rage.Graphics>> draws=new List<Action<Rage.Graphics>>(36);
 }
 static Frame building;
 static volatile Frame current;
 static string Asset(string name){return Path.Combine(directory,"RoadTest",name);}
 static void OpenDisplay(){
  foreach(string file in Directory.GetFiles(Asset("Art"),"*.png"))
   art[Path.GetFileNameWithoutExtension(file)]=Game.CreateTextureFromFile(file);
  Game.RawFrameRender+=Render;
 }
 static void Box(float x,float y,float w,float h,Color c){
  var rect=new Rect(x0+x*scale,y0+y*scale,w*scale,h*scale);
  building.draws.Add(g=>g.DrawRectangle(rect,c));
 }
 static void Label(string text,float x,float y,float size,Color c,float max=900){
  if(string.IsNullOrEmpty(text))return;
  string font="Arial";
  float px=size*scale;
  var width=Rage.Graphics.MeasureText(text,font,px).Width;
  if(width>max*scale)px*=max*scale/width;
  var point=new Point(x0+x*scale,y0+y*scale);
  building.draws.Add(g=>g.DrawText(text,font,px,point,c));
 }
 static void Icon(string name,int i,float x,float y,float size){
  Texture t;if(!art.TryGetValue(name+i,out t)||t==null)return;
  var rect=new Rect(x0+x*scale,y0+y*scale,size*scale,size*scale);
  building.draws.Add(g=>g.DrawTexture(t,rect));
 }
 static bool driveCall;
 static bool GameOverlay(){
  if(Game.IsPaused||Game.Console.IsOpen||!Game.IsScreenFadedIn||
     Held(Keys.Escape)||Held(Keys.F4)||Held(Keys.P))return true;
  bool call=N.x7497D2CE2C30D24C<bool>(); // IS_MOBILE_PHONE_CALL_ONGOING
  bool inCall=phase!=0&&call;
  if(inCall!=driveCall){
   driveCall=inCall;
   Game.LogTrivial("DMV phone "+(inCall?"active":"ended")+" phase="+phase+" camera="+mirrorCam+" voice="+currentLine);
  }
  return /* IS_PAUSE_MENU_ACTIVE */ N.xB0034A223497FFCB<bool>()||/* GET_PAUSE_MENU_STATE */ N.x272ACD84970869C5<int>()!=0||
   /* IS_WARNING_MESSAGE_ACTIVE */ N.xE18B138FABC53103<bool>()||/* IS_SCREEN_FADING_OUT */ N.x797AC7CB535BA28F<bool>()||
   /* IS_CUTSCENE_ACTIVE */ N.x991251AFC3981F84<bool>()||/* IS_PLAYER_SWITCH_IN_PROGRESS */ N.xD9D2CFFF49FAB35F<bool>()||
   Rules.PauseForCall(phase,call)||/* IS_HUD_COMPONENT_ACTIVE */ N.xBC4C9EA5391ECC0D<bool>(19);
 }
 static void Render(object sender,GraphicsEventArgs args){
  // Never call natives on the render thread. Expire the snapshot if GTA freezes fibers.
  System.Threading.Interlocked.Increment(ref renderedFrames);
  Frame f=current;
  if(f==null||!Foreground()||unchecked((uint)(Environment.TickCount-f.stamp))>550)return;
  foreach(var draw in f.draws)draw(args.Graphics);
 }
 static void Publish(){
  if(uiMode==0){current=null;return;}
  building=new Frame();
  var res=Game.Resolution;
  scale=Math.Min(res.Width/1600f,res.Height/900f);x0=(res.Width-scale*1600)/2;y0=(res.Height-scale*900)/2;
  if(uiMode==1||uiMode==5){DeskView();}
  else if(uiMode==7)DrawBrief();
  else {y0-=100*scale;DashView();}
  current=building;
 }
 static void DashView(){
  if(phase==6){Caption(uiPrompt,817);if(reviewStarted)Caption("SPACE    Skip",850);return;}
  bool prepStage=phase==2;
  if(phase>=2&&phase<=4&&Alive(car)){
   Gauges();DriverNotices();
   if(practice&&phase>=3){
    int done=paper.Completed,total=deck.Length;
    string status=phase==4?"EXERCISE  "+(done+1)+" / "+total:done+" / "+total+"  COMPLETE";
    if(!yard&&!shortLesson&&phase==3&&done==total-1&&mileage<900)status=((int)Math.Ceiling(900-mileage))+" m TO FINAL TASK";
    bool lanes=course==5&&done<2;
    if(lanes)status="LANE CHANGES     "+done+" / 2";
    Label(status,1341,174,16,Color.Black,188);Label(status,1340,173,16,white,188);
    int segments=lanes?2:total;
    float stride=186f/segments;
    for(int i=0;i<segments;i++)Box(1340+i*stride,198,stride-3,4,i<done?aqua:i==done&&phase==4?gold:slate);
    if(lanes||course==5&&done==2&&phase==3&&uiTime-taskEnd<2800){
     string hint=done>0&&phase==3&&uiTime-taskEnd<2800?"Lane change complete":trafficHold?(trainingRoad!=null?"Follow marked route":"Waiting for traffic"):
      phase==4?(deck[done]>0?"Move left when safe":"Move right when safe"):laneStatus;
     Label(hint,1341,211,16,Color.Black,188);Label(hint,1340,210,16,white,188);
    }
    if(phase==4&&done<total&&deck[done]==3&&straight!=null){
     string progress=(straight.Waiting?"Waiting":"Straight")+"    "+(int)straight.Metres+" / 80 m";
     Label(progress,1341,211,16,Color.Black,188);Label(progress,1340,210,16,straight.Waiting?gold:white,188);
     Box(1340,234,186,4,slate);
     if(straight.Metres>0)Box(1340,234,186*straight.Metres/StraightRun.Goal,4,aqua);
    }
    if(coach&&uiTime<correctionUntil&&!showHelp&&uiTime>=priorityUntil&&uiTime>=brakeUntil){
     Caption(correctionTitle,490);Caption(correctionAdvice,515);
    }
   }
   if(practice&&phase>=3&&coach)TrafficHints();
   if(practice&&uiTime<wrongNotice&&uiTime>=priorityUntil)Caption("WRONG WAY    /    One-way street",570);
  }
  if(prepStage&&practice&&coach&&!showHelp)Checklist();
  if(practice&&uiTime<coachBanner&&uiTime>=laneHintEnd)Caption(detailed?"Spoken lessons on":"Spoken lessons off",610);
  else if(practice&&coach&&!prepStage&&credited&&heldLook>=1&&heldLook<=5)
   Caption((heldLook<=3?mirrorNames[heldLook-1]+" mirror":heldLook==4?"Left shoulder":"Right shoulder")+" checked",715);
  if(prepStage){Guide();DrawConfirmation();if(seatEdit)return;}
  if(phase==4&&landmark!=""&&turnAt==0&&!showHelp&&(!practice||coach))
   Caption((deck[paper.Completed]>0?"Turn left ":"Turn right ")+landmark+".",781);
  else if(!showHelp&&practice&&lesson.Length>0){Caption(lesson,781);Caption(tip,754);}
  else if(showHelp)Caption(uiPrompt,781);
  if(showHelp)Caption(uiStatus,754);
 }
 static void Caption(string text,float y){
  if(string.IsNullOrEmpty(text))return;
  float w=Rage.Graphics.MeasureText(text,"Arial",15*scale).Width/scale;
  float x=800-Math.Min(w,620)/2;
  Label(text,x+1,y+1,15,Color.Black,620);
  Label(text,x,y,15,white,620);
 }
 static void Show(int mode,string message="",string status=""){
  if(mode==2){Tutorial();if(practice){
   string h=CurbTip();
   if(h.Length>0&&(coach||speed<1.5f)){tip=h;if(lesson.Length==0)lesson=prompt;}
   if(phase==3&&Now<noteEnd&&notice.StartsWith("Stop accepted")){tip=notice;if(lesson.Length==0)lesson=prompt;}
  }}
  showHelp=mode==2&&Held(Keys.F3);uiTime=Now;uiPrompt=message;uiStatus=status;uiMode=mode;
 }
 static void Dashboard(string message){
  engineLive=N.GET_IS_VEHICLE_ENGINE_RUNNING<bool>(car);
  string status=practice?"PRACTICE     "+paper.Score+"/100     "+paper.Completed+"/"+deck.Length+"     ":"";
  if(practice&&Now<noteEnd)status+=notice.Replace("~g~","").Replace("~r~","");
  if(wipers)status+="    WIPERS";if(hazards)status+="    HAZARDS";
  Show(2,message,status+"    "+(int)speed+" / "+limit+" km/h");
 }
}
