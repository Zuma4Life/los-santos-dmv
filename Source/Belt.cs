using System;
using System.Windows.Forms;
using Rage;
public static partial class EntryPoint {
 static Vector3 beltPos;
 static int beltSample;
 static float unbeltedDistance;
 static bool meshFailed,beltPending;
 static readonly Vector3 wheelGrip=new Vector3(-.21f,.36f,.42f);
 static readonly Vector3 latchPoint=new Vector3(-.135f,-.08f,.13f);
 static Vector3 KeySlot(){return new Vector3(model==3?-.25f:-.225f,model==2?.405f:.43f,model==3?.303f:.32f);}
 static Vector3 BlendPose(Vector3 a,Vector3 b,float t){return a+(b-a)*School.Smooth(t);}
 static Vector3 KeyHand(float u,bool off){
  var slot=KeySlot();
  float turn=School.Smooth((u-.3f)/.16f)-(off?0:.47f)*School.Smooth((u-.64f)/.11f);
  double angle=turn*(off?-1:1)*1.14;
  var grip=slot+new Vector3(.034f*(float)Math.Sin(angle),.017f*School.Smooth((u-.24f)/.09f),.042f*((float)Math.Cos(angle)-1));
  return BlendPose(BlendPose(wheelGrip,grip,u/.25f),wheelGrip,(u-.78f)/.22f);
 }
 static Vector3 BeltHand(float u){
  var grab=new Vector3(-.655f,-.035f,.55f);
  var above=latchPoint+new Vector3(0,.025f,.066f);
  if(u<.26f)return BlendPose(wheelGrip,grab,u/.26f);
  if(u<.65f){
   float t=School.Smooth((u-.26f)/.39f);
   return grab+(above-grab)*t+new Vector3(0,.195f,.045f)*(4*t*(1-t));
  }
  if(u<.74f)return BlendPose(above,latchPoint,(u-.65f)/.08f);
  return BlendPose(latchPoint,wheelGrip,(u-.78f)/.22f);
 }
 static void ResetBelt(){beltSample=0;unbeltedDistance=0;meshFailed=beltPending=false;}
 static void Fasten(){
  if((mask&16)!=0||beltPending)return;
  beltPending=true;Reach(4);
 }
 static void BeltUpdate(){
  if(phase>=3&&step!=11&&(mask&16)==0&&Tap(Keys.B))Fasten();
  float u=reachKind==4?1-(reachAt-Now)/(float)reachLength:0;
  if(beltPending&&reachKind!=4&&pendingHands.Count==0&&Now>=reachAt)Reach(4);
  if(beltPending&&u>=.72f){
   mask|=16;beltPending=false;emitters[2].Stop();
   if(notice=="B   Fasten your seat belt")noteEnd=0;
  }
  if(phase>=3&&(mask&16)==0){
   var pos=car.Position;
   var delta=pos-beltPos;
   float metres=(float)Math.Sqrt(delta.X*delta.X+delta.Y*delta.Y);
   unbeltedDistance=Rules.BeltTravel(unbeltedDistance,metres,Math.Abs(speed),Now-beltSample);
   beltPos=pos;beltSample=Now;
   if(Rules.BeltDue(false,unbeltedDistance,Now,chimeAt)){
    Foley("BeltChime");chimeAt=Now+1900;
    if(practice&&Now>=noteEnd)Note("B   Fasten your seat belt");
   }
  }
  if(meshFailed||((mask&16)==0&&(!beltPending||u<.24f)))return;
  try{DrawHarness((mask&16)!=0?1:u);}
  catch(Exception ex){meshFailed=true;Game.LogTrivial("DMV belt rendering disabled: "+ex.Message);}
 }
 static Vector3 BodyPoint(int bone){return N.GET_PED_BONE_COORDS<Vector3>(me,bone,0f,0f,0f);}
 static readonly Vector3[] strap=new Vector3[7];
 static void DrawHarness(float u){
  var r=car.RightVector;var f=car.ForwardVector;var up=car.UpVector;
  var latch=car.GetOffsetPosition(latchPoint);
  var tongue=u>=.72f?latch:BlendPose(BodyPoint(57005),latch,(u-.61f)/.11f);
  float fit=(u-.29f)/.4f;
  strap[0]=car.GetOffsetPosition(new Vector3(-.69f,-.31f,.61f));
  strap[1]=BlendPose(strap[0]+(tongue-strap[0])*.23f,BodyPoint(64729)-r*.133f+f*.102f+up*.04f,fit);
  strap[2]=BlendPose(strap[0]+(tongue-strap[0])*.48f,BodyPoint(24818)+f*.176f-r*.054f,fit);
  strap[3]=BlendPose(strap[0]+(tongue-strap[0])*.76f,BodyPoint(24816)+f*.181f+r*.089f,fit);
  strap[4]=tongue;
  strap[6]=car.GetOffsetPosition(new Vector3(-.65f,-.115f,.115f));
  strap[5]=BlendPose(tongue+(strap[6]-tongue)*.5f,BodyPoint(11816)+f*.159f+up*.044f,fit);
  DrawWebbing(0,4,r,up);DrawWebbing(4,6,r,up);
 }
 static void DrawWebbing(int start,int end,Vector3 right,Vector3 up){
  Vector3 prevA=strap[start],prevB=prevA;
  for(int i=start;i<=end;i++){
   var d=strap[Math.Min(end,i+1)]-strap[Math.Max(start,i-1)];
   var w=right*Dot(d,up)-up*Dot(d,right);
   w=w*(.0235f/(float)Math.Sqrt(Math.Max(.000001f,Dot(w,w))));
   var a=strap[i]-w;var b=strap[i]+w;
   if(i>start){
    BeltFace(prevA,prevB,a);BeltFace(a,prevB,b);
    BeltFace(a,prevB,prevA);BeltFace(b,prevB,a);
   }
   prevA=a;prevB=b;
  }
 }
 static void BeltFace(Vector3 a,Vector3 b,Vector3 c){
  N.DRAW_POLY(a.X,a.Y,a.Z,b.X,b.Y,b.Z,c.X,c.Y,c.Z,32,33,36,255);
 }
}
