using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Rage;
using Color=System.Drawing.Color;
using Rect=System.Drawing.RectangleF;
public static partial class EntryPoint {
 static readonly Color shade=Color.FromArgb(199,0,0,0),black=Color.Black;
 static bool dismissed,pad;
 static float mx,my,marginX,marginY;
 static int hit=-1,move,change;
 static bool accept,back,click;
 static int rowCount {get{return ShopLayout.Rows(practice);}}
 static readonly string[] tutorials={"Off","Visual","Spoken","Both"};
 static readonly string[] tutorialHints={
  "Practise independently. Directions stay on. Review mistakes at the end.",
  "Show control prompts and step-by-step hints. Press F2 to toggle.",
  "Hear driving advice as you approach manoeuvres. Press T to toggle.",
  "Show control prompts and hear driving advice. F2 toggles hints and T toggles speech."
 };
 static readonly string[] hints={
  "Practice includes coaching. Examination hides your score until the review.",
  "Choose an open road, a skills yard or a circuit.",
  "Choose your test vehicle.",
  "Use current conditions or randomise the weather and time.",
  "Meet your examiner at the test car."
 };
 static bool Press(int id){return N.x91AEF906BCA88877<bool>(0,id);}
 static void SoundMenu(string sound){Vector3 at=Alive(previewCar)?previewCar.Position:Alive(examiner)?examiner.Position:office;
  N.PLAY_SOUND_FROM_COORD(-1,sound,at.X,at.Y,at.Z,"HUD_FRONTEND_DEFAULT_SOUNDSET",false,45,false);}
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr GetForegroundWindow();
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 static readonly uint gamePid=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
 static bool Foreground(){
  uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
  return pid==gamePid;
 }
 static readonly ShopInput shopInput=new ShopInput();
 static readonly Keys[] bindings={Keys.Up,Keys.Down,Keys.Left,Keys.Right,Keys.Back,Keys.Return,Keys.LButton,Keys.RButton,Keys.E,Keys.F6,Keys.F8,Keys.Tab,Keys.R};
 static int pressed;
 static bool HitKey(int bit){return (pressed&(1<<bit))!=0;}
 static bool ReadShop(){
  N.INVALIDATE_IDLE_CAM();
  var res=Game.Resolution;
  float s=Math.Min(res.Width/1600f,res.Height/900f);
  float inset=(1f-N.xBAF107B6BB2C97F0<float>())*.5f;
  marginX=Math.Max(36,1600*inset);marginY=Math.Max(30,900*inset);
  pad=!N.xA571D46727E2B718<bool>(0);
  // Leave the pause binding live. Consume gameplay actions while the pointer is active.
  foreach(int id in shopInputs)N.DISABLE_CONTROL_ACTION(0,id,true);
  N.x5E6CC07646BBEAB8(N.PLAYER_ID<int>(),true);
  if(!pad)N.xAAE7CE1D63167423();
  float x=(N.x11E65974A982637C<float>(0,239)-.5f)*res.Width/s+800;
  float y=(N.x11E65974A982637C<float>(0,240)-.5f)*res.Height/s+450;
  bool moved=Math.Abs(x-marginX-mx)+Math.Abs(y-marginY-my)>.5f;
  mx=x-marginX;my=y-marginY;
  int held=0;
  for(int k=0;k<bindings.Length;k++)if(Held(bindings[k]))held|=1<<k;
  if(!pad){
   if(Press(237)||N.xE2587F8CBBD87B1D<bool>(0,237))held|=1<<6;
   if(Press(238)||N.xE2587F8CBBD87B1D<bool>(0,238))held|=1<<7;
  }
  bool ready=shopInput.Ready;
  pressed=shopInput.Update(held);
  if(!ready)return false;
  click=!pad&&HitKey(6);
  int footer=click?ShopLayout.Footer(x,y):0;
  if(Math.Abs(footer)==2&&(uiMode==1?selection==rowCount-1:ReviewPages()<=1))footer=0;
  hit=pad?-1:ShopLayout.Hit(mx,my,practice);
  back=footer==-1||HitKey(4)||HitKey(7)||(pad&&Press(202));
  accept=footer==1||HitKey(5)||(pad&&Press(201));
  move=Press(241)||HitKey(0)||(pad&&Press(172))?-1:Press(242)||HitKey(1)||(pad&&Press(173))?1:0;
  change=HitKey(2)||(pad&&Press(174))?-1:HitKey(3)||(pad&&Press(175))?1:0;
  if(Math.Abs(footer)==2)change=footer/2;
  if(footer!=0)click=false;
  if(uiMode==1){
   int old=selection;
   if((click||(moved&&move==0&&change==0))&&hit>=0)selection=hit;
   if(move!=0)selection=ShopLayout.Cycle(selection,move,rowCount);
   if(old!=selection)SoundMenu("NAV_UP_DOWN");
   if(click&&hit>=0){
    Game.LogTrivial("DMV click row "+hit);
    if(hit==rowCount-1)accept=true;else change=mx>=180&&mx<244?-1:1;
   }
  }else{
   if(move!=0)change=move;
   if(click&&mx>=0&&mx<380&&my>=158&&my<415)change=mx<190?-1:1;
  }
  return true;
 }
 static readonly int[] shopInputs={1,2,14,15,16,17,24,25,27,30,31,37,44,45,51,75,203,140,141,142,172,173,174,175,176,177,201,202,237,238,239,240,241,242,257,263,264};
 static void RightText(string text,float edge,float y,float size,Color color,float max){
  float w=Rage.Graphics.MeasureText(text,"Arial",size*scale).Width/scale;
  Label(text,edge-Math.Min(max,w),y,size,color,max);
 }
 static void Arrow(float x,float y,bool right,Color color){
  for(int i=0;i<9;i++)Box(x+(right?i:8-i),y+i*.65f,1.2f,12-i*1.3f,color);
 }
 static void DeskView(){
  bool report=uiMode==5;
  int pages=report?ReviewPages():rowCount;
  int pos=report?readPage:selection;
  bool adjust=(report?pages>1:selection<rowCount-1);
  Box(adjust?1184:1300,808,adjust?336:220,34,shade);
  if(adjust){
   Label(report?"Page":"Adjust",1194,814,16,white);
   Box(1251,814,23,22,white);Box(1277,814,23,22,white);
   if(pad){Label("◀",1253,815,15,black);Label("▶",1279,815,15,black);}else {Arrow(1258,819,false,black);Arrow(1284,819,true,black);}
  }
  Label("Back",1323,814,16,white);
  Label(report?"Close":"Select",1421,814,16,white);
  Box(1369,814,32,22,white);Box(1476,814,36,22,white);
  if(pad){Label("B",1379,814,16,black);Label("A",1488,814,16,black);}
  else{
   Arrow(1374,819,false,black);Box(1381,824,14,2,black);
   Arrow(1481,821,false,black);Box(1487,826,17,2,black);Box(1502,818,2,10,black);
  }
  if(!report){
   if(shownRow!=selection){slideFrom=shownRow<0?selection:Highlight();shownRow=selection;rowAt=Now;}
   x0-=32*(1-Ease(deskAt,185))*scale;
  }
  x0+=marginX*scale;y0+=marginY*scale;
  Texture logo;
  if(art.TryGetValue("dmv",out logo)){
   Rect r=new Rect(x0,y0,380*scale,127*scale);
   building.draws.Add(g=>g.DrawTexture(logo,r));
  }else{Box(0,0,380,127,ink);Label("Los Santos DMV",25,40,32,white);}
  Box(0,127,380,31,black);
  Label(report?"ASSESSMENT":licensed?"DRIVER SERVICES":"DRIVER LICENSING",9,132,16,white,280);
  RightText((pos+1)+" / "+pages,371,132,16,white,80);
  if(report){
   Breakdown();DrawIncident();Box(0,158,380,257,shade);

    Label(Mode,10,168,17,white,240);
    RightText(paper.Score+" / 100",370,168,18,white,110);
    Label(practice?(paper.Critical==null?"Practice complete":"Practice ended"):paper.Passed?"Passed":"Failed",10,203,25,paper.Critical!=null?red:white);
    Label(paper.Completed+" of "+deck.Length+" exercises     "+(int)mileage+" m     "+TimeSpan.FromMilliseconds(reviewAt-begun).ToString(@"mm\:ss"),10,242,16,white,360);
    Label(paper.Critical??"Examiner notes",10,280,17,white,360);
    if(pos<paper.Notes.Count)Label(paper.Notes[pos],10,317,16,white,360);
    if(pages>1)Label("Left / Right    Review another event",10,355,15,muted,360);
    if(paper.Notes.Count==0)Label("No deductions recorded",10,317,16,white);
   if(shortLesson&&completedLessons[course]){
    Label((newBest?"NEW BEST":"PERSONAL BEST")+"    /    "+School.Medal(best[course])+"    "+best[course]+"/100",10,385,15,gold,356);
   }
   if(practice){
    bool hover=!pad&&ShopLayout.Retry(mx,my);
    Box(0,421,380,36,hover?white:shade);
    Label("Retry practice",10,428,17,hover?black:white);
    Box(343,428,26,22,hover?black:white);
    Label(pad?"X":"R",350,428,16,hover?white:black);
   }else HelpBox(pages>1?"Left / Right   Change page":"Right-click to go back.",421);
   return;
  }
  int tutorial=ShopLayout.Tutorial(coach,detailed);
  string[] names={"Session","Course","Vehicle","Conditions",practice?"Tutorial":"Start examination","Start practice"};
  string[] values={practice?"Practice":"Examination",School.Names[course]+(practice&&completedLessons[course]?"  (Done)":""),availableCars[model]?"DMV "+variant:"Unavailable",shuffleWorld?"Random":"Current",practice?tutorials[tutorial]:"",""};
  Details(values);
  Box(0,158,380,ShopLayout.Height*rowCount,shade);
  Box(0,158+31*Highlight(),380,31,white);
  for(int i=0;i<rowCount;i++){
   bool on=i==selection;int y=158+i*31;Color c=Math.Abs(Highlight()-i)<.5f?black:white;
   Label(names[i],9,y+4,17,c,174);
   if(i==rowCount-1)Arrow(360,y+9,true,c);
   else if(on){
    Arrow(207,y+9,false,c);RightText(values[i],341,y+4,17,c,116);Arrow(354,y+9,true,c);
   }else RightText(values[i],370,y+4,17,c,175);
  }
  string hint=selection==rowCount-1?"":hints[selection];
  if(selection==1)hint=practice&&course==0?"Choose your route in live traffic. No lessons required.":shortLesson?School.Detail[course]:circuit?"Follow the gates and practise roundabouts.":yard?"Practise parking and low-speed manoeuvres.":"Follow changing instructions in live traffic.";
  if(practice&&selection==4)hint=tutorialHints[tutorial];
  if(selection==rowCount-1)hint=values[1]+"  /  "+values[2]+"  /  "+values[3]+(practice?"  /  Tutorial: "+tutorials[tutorial]:". Score hidden.");
  HelpBox(!availableCars[model]?"No DMV vehicle ready. Check the car and glass packs.":custom&&!glassAvailable?"DMV glass unavailable. Choose another vehicle.":selection==2?(custom?"Use Left / Right to change car. Press R to change view.":"Premier with factory mirrors. Press R to change view."):hint,ShopLayout.Top+ShopLayout.Height*rowCount+6);
 }
 static void HelpBox(string message,int y){
  string a="",b="";
  foreach(string word in message.Split(' ')){
   string candidate=(a+" "+word).Trim();
   if(b==""&&Rage.Graphics.MeasureText(candidate,"Arial",16*scale).Width<=359*scale)a=candidate;
   else b=(b+" "+word).Trim();
  }
  Box(0,y,380,b==""?35:56,shade);Box(0,y,380,2,white);
  Label(a,9,y+7,16,white,361);Label(b,9,y+28,16,white,361);
 }
 static void Menu(){
  if(dismissed){
   if(!Tap(Keys.E)&&!Tap(Keys.F6)&&!Tap(Keys.Return)&&!N.x580417101DDB492F<bool>(0,51))return;
   dismissed=false;return;
  }
  if(!panelOpen){panelOpen=true;licensed=File.Exists(Licence);shopInput.Suspend();OpenHall();}
  HoldHall();
  if(revealing){
   foreach(int id in shopInputs)N.DISABLE_CONTROL_ACTION(0,id,true);
   if(Now<deskAt)return;
   revealing=false;shopInput.Suspend();
   Game.LogTrivial("DMV desk revealed rows="+rowCount);
  }
  selection=Math.Min(selection,rowCount-1);
  Show(1);if(!ReadShop())return;
  if(back){
   SoundMenu("BACK");
   CloseDesk(true);dismissed=true;panelOpen=false;Show(0);Game.DisplayHelp("Press ~INPUT_CONTEXT~ to open Driver Licensing.");
   return;
  }
  if(selection==1&&practice&&click){
   int picked=School.CourseHit(mx,my);
   if(picked>=0){ChooseCourse(picked);SoundMenu("SELECT");return;}
  }
  if(accept&&selection<rowCount-1)change=1;
  if(change!=0){
   SoundMenu("NAV_LEFT_RIGHT");
   switch(selection){
    case 0:practice=!practice;ChooseCourse(course);break;
    case 2:model=ShopLayout.NextCar(model,change,availableCars);ApplyTutorial();break;
    case 3:shuffleWorld=!shuffleWorld;break;
    case 4:
     if(practice){
      int mode=ShopLayout.Cycle(ShopLayout.Tutorial(coach,detailed),change,4);
      coach=(mode&1)!=0;detailed=(mode&2)!=0;
      Game.LogTrivial("DMV tutorial "+tutorials[mode]);
     }
     break;
   }
  }
  if(selection==1&&change!=0){
   ChooseCourse(practice?School.NextPractice(course,change):ShopLayout.Cycle(course,change,3));
  }
  if(selection==2&&HitKey(12)){previewAngle=(previewAngle+1)%4;SoundMenu("NAV_LEFT_RIGHT");}
  if(HitKey(10))shuffleWorld=!shuffleWorld;
  bool train=HitKey(9),exam=HitKey(8);
  if(!me.IsDead&&(train||exam||accept&&selection==rowCount-1)){
   if(train||exam){practice=train;ChooseCourse(course);selection=Math.Min(selection,rowCount-1);}
   Game.LogTrivial("DMV start "+(practice?tutorials[ShopLayout.Tutorial(coach,detailed)]:"Examination"));
   SoundMenu("SELECT");panelOpen=false;Show(0);current=null;Start();
  }
 }
}
