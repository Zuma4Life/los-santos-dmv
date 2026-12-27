using System;
using Rage;
public static partial class EntryPoint {
 static ContactEpisode damageEpisode=new ContactEpisode();
 static SpeedEpisode speedEpisode=new SpeedEpisode();
 static int hazardUntil,leftOpen,rightOpen,leftChanged,rightChanged,lastTask,taskEnd,exitLeft,exitRight,mergeSamples;
 static float taskMiles,turnDistance;
 static readonly float[] lookMiles=new float[6],lookBearing=new float[6];
 static void ClearDecisions(){
  ClearInstructor();damageEpisode=new ContactEpisode();speedEpisode=new SpeedEpisode();
  hazardUntil=leftOpen=rightOpen=leftChanged=rightChanged=lastTask=taskEnd=exitLeft=exitRight=mergeSamples=0;
  taskMiles=turnDistance=0;
 }
 static bool RelevantLook(int at,int onset,int window,int index,int dir){
  return Rules.AdaptiveLook(at,onset,Now,window,phase==4?issued:0,mileage-lookMiles[index],
   Assessment.Delta(lookBearing[index],car.Heading),at>(dir>0?leftChanged:rightChanged));
 }
 static bool AtSignal(){
  return Rules.SignalWait(car.IsStoppedAtTrafficLights,fixtureKind==2&&Now<signUntil&&
   evidence==LampEvidence.LikelyRed&&Now-stableSince>=550,Dot(post-car.Position,axis),speed);
 }
 static bool ExitQueue(int dir){return Now<(dir>0?exitLeft:exitRight);}
 // Use lane counts and the centre of the road segment to reject opposing lanes.
 static void LaneSpace(){
  if(yard||!LaneWindow()||offRoad){leftLane=rightLane=false;return;}
  Vector3 a,b;int fw,rev;float gap;
  var p=car.Position;
  if(!N.x132F52BBA570FE92<bool>(p.X,p.Y,p.Z,2f,1,out a,out b,out fw,out rev,out gap,false)){
   leftLane=rightLane=false;return;
  }
  var delta=b-a;float len=(float)Math.Sqrt(Dot(delta,delta));
  float along=Dot(delta,car.ForwardVector);
  int count=along>0?fw:rev,other=along>0?rev:fw;
  if(len<5||Math.Abs(along)<len*.93f||count<2){leftLane=rightLane=false;return;}
  var rightAxis=new Vector3(delta.Y,-delta.X,0)*(Math.Sign(along)/len);
  float side=Dot(p-a,rightAxis)-(other>0?Math.Max(0,gap)*.5f:0);
  leftLane=leftLane&&Rules.InCarriageway(side-3.45f,count,other);
  rightLane=rightLane&&Rules.InCarriageway(side+3.45f,count,other);
 }
 static void ScanChoices(Vehicle[] vehicles,Ped[] walkers){
  protectedWait=AtSignal();
  if(yard||gear!=1||step!=8){leftOpen=rightOpen=0;return;}
  var pos=car.Position;var f=car.ForwardVector;var r=car.RightVector;
  float own=Dot(car.Velocity,f);
  bool l=leftLane&&Now>=leftBusy,b=rightLane&&Now>=rightBusy;
  bool merge=false;
  int order=phase==4?deck[paper.Completed]:0;
  foreach(var v in vehicles){
   if(!Alive(v)||v==car)continue;
   var d=v.Position-pos;var rel=v.Velocity-car.Velocity;
   float x=Dot(d,r),y=Dot(d,f),vy=Dot(rel,f);
   if(Rules.RearImpact(x,y,d.Z,vy,Dot(v.ForwardVector,f),speed,Alive(v.Driver)))rearRiskUntil=Now+550;
   if(Rules.Threat(x,y,d.Z,Dot(rel,r),-vy,false))hazardUntil=Now+1350;
   if(!Rules.GapOpen(x,y,d.Z,Dot(v.ForwardVector,f),vy,own)){
    if(x<0){l=false;leftChanged=Now;}else{b=false;rightChanged=Now;}
   }
   if(turnDistance>0){
    if(Rules.ExitBlocked(x,y,d.Z,turnDistance,1,v.Speed))exitLeft=Now+1300;
    if(Rules.ExitBlocked(x,y,d.Z,turnDistance,-1,v.Speed))exitRight=Now+1300;
   }
   if(!shiftLive&&Math.Abs(order)==2&&!junction&&!nearJunction&&Math.Abs(d.Z)<2&&
      Math.Abs(y)<5.8f&&Math.Abs(x)<4.7f&&x*Math.Sign(order)<-1.6f&&
      Dot(pos-origin,Axis(heading+90))*Math.Sign(order)>1.25f)merge=true;
  }
  foreach(var p in walkers){
   if(!Alive(p)||p==me||p==examiner||p.IsInAnyVehicle(false))continue;
   var d=p.Position-pos;var rel=p.Velocity-car.Velocity;
   if(Rules.Threat(Dot(d,r),Dot(d,f),d.Z,Dot(rel,r),-Dot(rel,f),true))hazardUntil=Now+1350;
  }
  mergeSamples=merge?mergeSamples+1:0;
  if(mergeSamples==2&&Now>mergeAt){Fault("Unsafe merge",8);mergeAt=Now+6000;}
  if(!l)leftOpen=0;else if(leftOpen==0)leftOpen=Now;
  if(!b)rightOpen=0;else if(rightOpen==0)rightOpen=Now;
 }
}
