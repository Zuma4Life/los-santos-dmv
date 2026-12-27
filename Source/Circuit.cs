using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Speech.Synthesis;
using Rage;
public static partial class EntryPoint {
 static bool circuit,circuitReady,violation;
 static int greenAt,innerAt;
 static bool laneFault;
 static void Line(Vector3 a,Vector3 b,int r,int g,int blue){
  for(int i=0;i<3;i++){
   float z=.52f-i*.035f;
   N.DRAW_LINE(a.X,a.Y,a.Z-z,b.X,b.Y,b.Z-z,r,g,blue,245);
  }
 }
 static void RulesDrill(int cmd,float f,float s){
  Vector3 a=Axis(heading),b=Axis(heading+90);
  Vector3 gate=origin+a*20;
  if(cmd==15){
   var island=gate+a*9;
   for(int i=0;i<24;i++){
    Vector3 d1=Axis(heading+15*i),d2=Axis(heading+15*(i+1));
    if(i%2==0)Line(island+d1*8.15f,island+d2*8.15f,245,245,245);
    Line(island+d1*5,island+d2*5,255,176,35);
    if(i%6!=0&&i%6!=5)Line(island+d1*11,island+d2*11,230,230,240);
   }
   float radius=(float)Math.Sqrt((f-29)*(f-29)+s*s);
   if(!violation&&((f>22&&f<36&&s>=0)||radius<5.8|| (f>24&&f<34&&radius>11.5))){
    Fault("Roundabout direction or boundary",10);violation=true;
   }
   if(SafetyRules.CircleInner(radius,f,s)){
    if(innerAt==0)innerAt=Now;
    if(!laneFault&&Now-innerAt>500){Fault("Roundabout wrong lane for second exit",6);laneFault=true;}
   }else innerAt=0;
   if(practice&&coach){
    laneHint=f<29?"Second exit   Use the outer lane":"Signal right after the first exit";
    laneHintEnd=Now+300;
   }
   if(f>25&&f<34&&s< -5&&s> -12)sequence=1;
   if(f>39&&Math.Abs(s)<4){
    if(sequence!=1){Fault("Missed second exit",6);phase=3;next=Now+3000;circuitReady=false;return;}
    if(signal!=-1||Now-blinkAt<1000)Fault("Missing or late right signal at exit",5);
    Done();
   }
   return;
  }
  if(cmd==14){
   foreach(float sign in new[]{-1f,1f})Line(origin+b*(2*sign),gate+b*(2*sign),255,255,255);
   if(!violation&&Math.Abs(s)>1.15f){violation=true;Fault("Solid lane boundary crossed",6);}
   if(f>=20)Done();return;
  }
  bool red=cmd==13&&Now<greenAt;
  Line(gate-b*2,gate+b*2,255,255,255);
  Vector3 post=gate-b*2.5f;
  N.DRAW_MARKER(28,post.X,post.Y,post.Z+1,0f,0f,0f,0f,0f,0f,.65f,.65f,.65f,red||cmd==12?255:0,red||cmd==12?20:255,35,220,false,false,2,false,0,0,false);
  if(cmd==12&&HeldStill(f>=13&&f<=18&&speed<1,1500))sequence=1;
  if(f>18&&!violation){
   if(red||cmd==12&&sequence==0){Fault(red?"Red signal violation":"Rolling stop",red?25:8);violation=true;}
  }
  if(f>22){
   if(Math.Abs(s)>3){Fault("Missed stop gate",5);phase=3;next=Now+3000;circuitReady=false;return;}
   Done();
  }
 }
 static int mirrorReachStart,reachAt,reachKind,writeAt,reachLength;
 static float selectorFrom,selectorTo;
 static bool brakePull,controlSound;
 static float SlotY(int state){return state==2?.315f:state<0?.253f:state==0?.194f:.131f;}
 static void ShiftTo(int from,int to){
  if(from==to)return;
  selectorFrom=SlotY(from);selectorTo=SlotY(to);gear=to==2?0:to;Reach(6);
 }
 static readonly Queue<Action> pendingHands=new Queue<Action>();
 static void Reach(int kind){
  bool pull=kind==7&&step==9;
  float from=selectorFrom,to=selectorTo;
  Action start=()=>{
   if(kind==5&&phase==2)ignitionAt=Now+620;
   reachKind=kind;controlSound=false;brakePull=pull;
   if(kind==6){activeFrom=from;activeTo=to;}
   reachLength=kind==4?1620:kind==5?1350:kind==6?920:kind==7?1060:720;
   reachAt=Now+reachLength;
  };
  if(Now<reachAt&&(reachKind==6||reachKind==7||reachKind==4)){
   if(pendingHands.Count>=3)pendingHands.Clear();
   pendingHands.Enqueue(start);
  }else start();
 }
 static float activeFrom,activeTo;
 static Vector3 WheelHub(){
  if(model==3)return new Vector3(-.449f,.540f,.264f);
  if(model==2)return new Vector3(-.390f,.436f,.353f);
  return new Vector3(-.370f,.432f,.306f);
 }
 static int stalkUntil,stalkDirection,wristUntil,wristHorizontal,wristVertical;
 static void FlickStalk(int direction){
  stalkDirection=direction;stalkUntil=Now+445;
 }
 static void NudgeWrist(int horizontal,int vertical){
  wristHorizontal=Math.Sign(horizontal);wristVertical=Math.Sign(vertical);wristUntil=Now+190;
 }
 static void Gestures(){
  if(phase>=3&&phase<=4&&Now<stalkUntil){
   float t=1-(stalkUntil-Now)/445f;
   float lift=School.Smooth(t/.29f)*School.Smooth((1-t)/.44f);
   float flick=School.Smooth((t-.25f)/.18f)*School.Smooth((.76f-t)/.27f);
   // Reach around the rim, then push the outboard end down for left or up for right.
   var point=WheelHub()+new Vector3(-.156f-.049f*lift,-.029f+.12f*lift,.063f-.057f*lift-.043f*stalkDirection*flick);
   N.SET_IK_TARGET(me,3,car,-1,point.X,point.Y,point.Z,0,40,115);
  }
  if(Now>=reachAt&&pendingHands.Count!=0)pendingHands.Dequeue()();
  if(phase==2&&tuning>=0){
   // Hold the outside edge of the centre housing, or the driver's door switch.
   float a=School.Smooth((Now-mirrorReachStart)/370f);
   bool centre=tuning==0;
   var grip=centre?mounts[0]+new Vector3(.213f,-.022f,-.016f):new Vector3(-.704f,.245f,.345f);
   var rest=WheelHub()+new Vector3(centre?.151f:-.151f,-.034f,.056f);
   if(centre){
    a=School.Smooth((Now-mirrorReachStart)/590f);
    grip=mounts[0]+new Vector3(.218f,-.028f,-.007f);
   }
   if(Now<wristUntil){
    float pulse=(float)Math.Sin(Math.PI*(wristUntil-Now)/190f);
    grip+=new Vector3(.009f*wristHorizontal,centre?.003f:.007f,.008f*wristVertical)*pulse;
   }
   var goal=rest+(grip-rest)*a;
   if(centre)goal+=new Vector3(.104f,-.092f,-.029f)*(4*a*(1-a));
   N.SET_IK_TARGET(me,centre?4:3,car,-1,goal.X,goal.Y,goal.Z,0,85,345);
  }else if(Now<reachAt){
   float u=1-(reachAt-Now)/(float)reachLength;
   if(reachKind==4||reachKind==5){
    var target=reachKind==4?BeltHand(u):KeyHand(u,step==11);
    if(reachKind==5)DrawKey(u,step==11);
    N.SET_IK_TARGET(me,4,car,-1,target.X,target.Y,target.Z,0,45,110);
    if(!controlSound&&u>=(reachKind==4?.72f:.32f)){
     controlSound=true;Foley(reachKind==4?"Latch":"Key");
     if(reachKind==5&&step==11)Ignition(false);
    }
   }else if(reachKind==6||reachKind==7){
    bool lever=reachKind==7;
    float hold=School.Smooth(u/.30f)*School.Smooth((1-u)/.29f);
    float slide=School.Smooth((u-.34f)/.29f);
    float arc=(float)Math.Sin(Math.PI*slide);
    float angle=(brakePull?slide:1-slide)*.59f+.09f*arc;
    float y=lever?-.19f+.245f*(float)Math.Cos(angle):activeFrom+(activeTo-activeFrom)*slide;
    float z=lever?.16f+.245f*(float)Math.Sin(angle):.251f+.012f*arc;
    var rest=new Vector3(-.21f,.36f,.42f);
    var grip=new Vector3(lever?-.092f:-.015f+.018f*arc,y,z);
    var handPos=rest+(grip-rest)*hold+new Vector3(0,0,.11f*hold*(1-hold));
    N.SET_IK_TARGET(me,4,car,-1,handPos.X,handPos.Y,handPos.Z,0,45,95);
    if(!controlSound&&u>=.29f){
     controlSound=true;
     Foley(lever?(brakePull?"BrakeOn":"BrakeOff"):(activeTo<activeFrom?"ShiftBack":"ShiftForward"));
    }
   }else{
   bool leftHand=reachKind==2||reachKind==3;
   float x=leftHand?-.68f:reachKind==1?-.04f:-.14f;
   float z=reachKind==1?.8f:leftHand?.37f:.21f;
   float y=reachKind==1?.49f:leftHand?.24f:.21f;
   float amount=School.Smooth(Math.Min(u,1-u)*4.5f);
   float hand=leftHand?-.53f:-.21f;
   N.SET_IK_TARGET(me,leftHand?3:4,car,-1,hand+(x-hand)*amount,.36f+(y-.36f)*amount,.42f+(z-.42f)*amount,0,110,160);
  }
  }
  if(Now<writeAt){
   N.SET_IK_TARGET(examiner,4,car,-1,.4f+.045f*(float)Math.Sin(Now*.028),.34f,.28f,0,200,200);
   N.SET_IK_TARGET(examiner,1,car,-1,.36f,.35f,.22f,0,200,200);
  }
 }
}
