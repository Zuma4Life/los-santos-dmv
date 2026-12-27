using System;
using System.Windows.Forms;
using Rage;
public static partial class EntryPoint {
 static Vector3 beltPos;
 static int beltSample;
 static float unbeltedDistance;
 static bool meshFailed,beltPending;
 static Vector3 wheelGrip {get{return WheelHub()+new Vector3(.151f,-.034f,.056f);}}
 static Vector3 latchPoint {get{return WheelHub()+new Vector3(.228f,-.485f,-.18f);}}
 static Vector3 KeySlot(){return WheelHub()+new Vector3(.098f,.168f,-.07f);}
 static Vector3 BlendPose(Vector3 a,Vector3 b,float t){return a+(b-a)*School.Smooth(t);}
 static float KeyAngle(float u,bool off){
  float twist=School.Smooth((u-.32f)/.16f);
  return off?.55f*(1-twist):1.09f*twist-.54f*School.Smooth((u-.61f)/.1f);
 }
 static Vector3 KeyHand(float u,bool off){
  var slot=KeySlot();
  float angle=KeyAngle(u,off);
  var grip=slot+new Vector3(.048f*(float)Math.Cos(angle),-.041f,-.048f*(float)Math.Sin(angle));
  // Withdraw on the driver's side of the rim before crossing its plane.
  float t=u<.32f?u/.32f:u>.71f?(1-u)/.29f:1f;
  var hub=WheelHub();
  var outboard=hub+new Vector3(.263f,-.099f,-.012f);
  var behind=hub+new Vector3(.257f,.131f,-.082f);
  if(t<.30f)return BlendPose(wheelGrip,outboard,t/.30f);
  if(t<.71f)return BlendPose(outboard,behind,(t-.30f)/.41f);
  return BlendPose(behind,grip,(t-.71f)/.29f);
 }
 static void DrawKey(float u,bool off){
  var angle=KeyAngle(u,off);
  var axis=car.RightVector*(float)Math.Cos(angle)-car.UpVector*(float)Math.Sin(angle);
  var across=car.UpVector*(float)Math.Cos(angle)+car.RightVector*(float)Math.Sin(angle);
  var point=car.GetOffsetPosition(KeySlot());
  var stem=car.ForwardVector*(-.032f);
  KeyQuad(point,stem,axis*.004f,172);
  KeyQuad(point+stem,car.ForwardVector*(-.019f)+across*.005f,axis*.021f,38);
 }
 static void KeyQuad(Vector3 start,Vector3 length,Vector3 width,int tone){
  var a=start-width;var b=start+width;var c=b+length;var d=a+length;
  BeltFace(a,b,c,tone);BeltFace(c,d,a,tone);BeltFace(c,b,a,tone);BeltFace(a,d,c,tone);
 }
 static Vector3 BeltHand(float u){
  var grab=WheelHub()+new Vector3(-.274f,-.46f,.245f);
  var above=latchPoint+new Vector3(0,.025f,.066f);
  if(u<.26f)return BlendPose(wheelGrip,grab,u/.26f);
  if(u<.65f){
   float t=School.Smooth((u-.26f)/.39f);
   return grab+(above-grab)*t+new Vector3(0,.195f,.045f)*(4*t*(1-t));
  }
  if(u<.74f)return BlendPose(above,latchPoint,(u-.65f)/.08f);
  return BlendPose(latchPoint,wheelGrip,(u-.78f)/.22f);
 }
 static Rage.Object wornBelt;
 static bool strapRequested,strapUnavailable;
 static uint strapHash;
 static Vector3 beltOrigin;
 static void ResetBelt(){
  var old=wornBelt;wornBelt=null;
  if(Alive(old)){N.DETACH_ENTITY(old,false,false);old.Delete();}
  if(strapRequested)N.SET_MODEL_AS_NO_LONGER_NEEDED(strapHash);
  strapRequested=strapUnavailable=false;
  beltSample=0;unbeltedDistance=0;meshFailed=beltPending=false;}
 // A scene entity survives pause frames where the script cannot submit polygons.
 static bool WearBelt(){
  if(strapUnavailable)return false;
  try{
   if(!strapRequested){
    strapHash=new Model("rt_strap").Hash;
    if(!N.IS_MODEL_VALID<bool>(strapHash)){strapUnavailable=true;return false;}
    N.REQUEST_MODEL(strapHash);strapRequested=true;
   }
   if((mask&16)==0||!N.HAS_MODEL_LOADED<bool>(strapHash))return false;
   var spine=BodyPoint(24818);
   var o=N.GET_OFFSET_FROM_ENTITY_GIVEN_WORLD_COORDS<Vector3>(car,spine.X,spine.Y,spine.Z);
   if(!Alive(wornBelt)){
    wornBelt=new Rage.Object(new Model(strapHash),spine);
    wornBelt.IsPersistent=true;wornBelt.IsCollisionEnabled=false;
   }else if(Dot(o-beltOrigin,o-beltOrigin)<.0004f)return true;
   N.ATTACH_ENTITY_TO_ENTITY(wornBelt,car,-1,o.X,o.Y,o.Z,0f,0f,0f,false,false,false,false,2,true);
   if(!N.IS_ENTITY_ATTACHED_TO_ENTITY<bool>(wornBelt,car))throw new InvalidOperationException("attachment");
   beltOrigin=o;return true;
  }catch(Exception e){
   strapUnavailable=true;
   if(Alive(wornBelt))wornBelt.Delete();
   wornBelt=null;Game.LogTrivial("DMV belt fallback: "+e.Message);return false;
  }
 }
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
  if((beltPending||(mask&16)!=0)&&WearBelt())return;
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
  strap[0]=car.GetOffsetPosition(WheelHub()+new Vector3(-.295f,-.8f,.303f));
  strap[1]=BlendPose(strap[0]+(tongue-strap[0])*.23f,BodyPoint(64729)-r*.10f+f*.035f+up*.04f,fit);
  strap[2]=BlendPose(strap[0]+(tongue-strap[0])*.48f,BodyPoint(24818)+f*.15f-r*.054f+up*.019f,fit);
  strap[3]=BlendPose(strap[0]+(tongue-strap[0])*.76f,BodyPoint(24816)+f*.18f+r*.089f,fit);
  strap[4]=tongue;
  strap[6]=car.GetOffsetPosition(WheelHub()+new Vector3(-.267f,-.54f,-.19f));
  strap[5]=BlendPose(tongue+(strap[6]-tongue)*.5f,BodyPoint(11816)+f*.198f+up*.088f,fit);
  DrawWebbing(0,4,r,up);DrawWebbing(4,6,r,up);
 }
 static void DrawWebbing(int start,int end,Vector3 right,Vector3 up){
  Vector3 prevA=strap[start],prevB=prevA;
  // Shared tangents round the belt over the chest and lap. The buckle is a hard join.
  for(int i=start;i<end;i++){
   var p=strap[i];var q=strap[i+1];
   var m=(q-strap[Math.Max(start,i-1)])*.5f;
   var n=(strap[Math.Min(end,i+2)]-p)*.5f;
   for(int j=i==start?0:1;j<=3;j++){
   float t=j/3f;
   var point=p+(q-p)*(t*t*(3-2*t))+m*(t*(1-t)*(1-t))-n*(t*t*(1-t));
   var d=(q-p)*(6*t*(1-t))+m*(1-4*t+3*t*t)+n*(3*t*t-2*t);
   var w=right*Dot(d,up)-up*Dot(d,right);
   w=w*(.0235f/(float)Math.Sqrt(Math.Max(.000001f,Dot(w,w))));
   var a=point-w;var b=point+w;
   if(j>0){
    BeltFace(prevA,prevB,a);BeltFace(a,prevB,b);
    BeltFace(a,prevB,prevA);BeltFace(b,prevB,a);
   }
   prevA=a;prevB=b;
   }
  }
 }
 static void BeltFace(Vector3 a,Vector3 b,Vector3 c,int tone=32){
  N.DRAW_POLY(a.X,a.Y,a.Z,b.X,b.Y,b.Z,c.X,c.Y,c.Z,tone,tone+1,tone+4,255);
 }
}
