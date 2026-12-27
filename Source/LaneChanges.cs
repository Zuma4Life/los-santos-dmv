using Rage;
using System;
public static partial class EntryPoint {
 static bool shiftLive,shiftDisabled;
 static Vector3 shiftOrigin,shiftAxis,shiftRight;
 static float shiftBearing,shiftLeft,shiftRightPeak;
 static int shiftAt,shiftCooldown,leftThreat,rightThreat,shiftSignal,shiftMirror,shiftShoulder;
 static int riskSide,riskCount,riskAt;
 static void ObserveGap(Vector3 pos,Vector3 other,Vector3 velocity,float alignment){
  if(!shiftLive||shiftDisabled)return;
  var delta=other-pos;
  float across=Dot(other-shiftOrigin,shiftRight);
  if(!LaneRules.UnsafeGap(across,Dot(delta,shiftAxis),delta.Z,alignment,Dot(velocity-car.Velocity,shiftAxis),speed/3.6f))return;
  if(across<0)leftThreat=Now;else rightThreat=Now;
 }
 static void WatchLanes(Vector3 pos,Vector3 f,Vector3 r){
  if(shiftDisabled)return;
  try{
   if(ReverseMotion()||offRoad){shiftLive=committed=false;activeLane=null;return;}
   WatchTurn(pos,f,r);
   if(speed<12||junction||nearJunction||slow==0||Now<shiftCooldown||committed||
     phase==4&&(deck[paper.Completed]==4||deck[paper.Completed]==5)){
    shiftLive=false;return;
   }
   Vector3 a,end;int fw,rev;float gap;
   if(!N.x132F52BBA570FE92<bool>(pos.X,pos.Y,pos.Z,2f,1,out a,out end,out fw,out rev,out gap,false)){
    shiftLive=false;return;
   }
   var delta=end-a;float len=(float)Math.Sqrt(Dot(delta,delta));
   if(len<6||Math.Abs(Dot(f,delta)/len)<.9f||(Dot(f,delta)>0?fw:rev)<2){shiftLive=false;return;}
   Vector3 road=delta*(Math.Sign(Dot(f,delta))/len);
   if(!shiftLive||Now-shiftAt>6500||Dot(road,shiftAxis)<.9976f){
    shiftLive=false;
    if(Dot(f,road)<.9986f)return;
    shiftOrigin=pos;shiftAxis=road;shiftRight=new Vector3(road.Y,-road.X,0);
    shiftBearing=car.Heading;shiftAt=Now;shiftLeft=shiftRightPeak=0;
    riskSide=riskCount=riskAt=0;shiftSignal=shiftMirror=shiftShoulder=leftThreat=rightThreat=0;shiftLive=true;return;
   }
   var d=pos-shiftOrigin;
   float x=Dot(d,shiftRight),y=Dot(d,shiftAxis),yaw=Assessment.Delta(shiftBearing,car.Heading);
   shiftLeft=Math.Max(shiftLeft,yaw);shiftRightPeak=Math.Max(shiftRightPeak,-yaw);
   int toward=x<0?1:-1;
   int danger=toward==1?leftThreat:rightThreat;
   if(danger!=0&&Now-danger<175&&(signal==toward||Math.Abs(x)>.6f)){
    laneHint="Unsafe gap   "+(toward==1?"Left":"Right")+" lane occupied or closing";laneHintEnd=Now+600;
    if(Math.Abs(x)>.65f&&Math.Abs(x)<3.8f){
     riskCount=riskSide==toward&&Now-riskAt<500?riskCount+1:1;
     riskSide=toward;riskAt=Now;
    }
   }
   if(Math.Abs(x)<1.8f&&Math.Abs(x)>.1f){
    int side=x<0?1:-1;
    if(signal==side)shiftSignal=side;
    if(Rules.RecentLook(seen[side==1?1:2],0,Now,12000))shiftMirror=side;
    if(Rules.RecentLook(side==1?left:right,0,Now,8500))shiftShoulder=side;
   }
   int dir=LaneRules.Shift(y,x,yaw,x<0?shiftLeft:shiftRightPeak,
    (float)(Math.Acos(Math.Min(1,Dot(shiftAxis,road)))*180/Math.PI));
   if(dir==0){
    if(School.TooFar(x,y,yaw,Dot(f,delta)>0?fw:rev))Advise("Move one lane at a time   Recheck before moving again",2);
    if(Math.Abs(x)>5.3f||y>65||y>15&&Math.Abs(x)<.35f&&Math.Abs(yaw)<3)shiftLive=false;
    return;
   }
   shiftLive=false;shiftCooldown=Now+1800;
   if(!Road(0,0)||!Road(dir*3.3f,0))return;
   int order=phase==4?deck[paper.Completed]:0;

   Game.LogTrivial("DMV lane change "+dir+" order="+order+" distance="+x);
   if(order==-2*dir){
    Fault("Changed lane in the wrong direction",6);
    Lights(0);phase=3;turnAt=stable=intentAt=0;next=Now+12000;
    Speak("Understood. Continue until conditions allow.");
   }else if(Math.Abs(order)!=2){
    if(shiftSignal!=dir)Fault("Lane change without correct signal",5);
    if(shiftMirror!=dir)Fault("Lane change without mirror check",4);
    if(shiftShoulder!=dir)Fault("Lane change without shoulder check",5);
   }
   if(riskSide==dir&&riskCount>=2&&Now-riskAt<2600&&Now>mergeAt){
    Fault("Unsafe lane change - insufficient gap",8);mergeAt=Now+6000;
    laneHint="Unsafe lane change   Leave more space";laneHintEnd=Now+2600;
   }
  }catch(Exception ex){shiftDisabled=true;activeLane=null;Game.LogTrivial("DMV lane detection unavailable "+ex);}
 }
}
