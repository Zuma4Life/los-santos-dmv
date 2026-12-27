using System;
public enum CrossingVerdict { None, Caution, Strong }
public sealed class SignalApproach {
 float line;
 bool armed,passed;
 int since=-1,flowSince=-1,last=-1;
 // Range is distance to the pole. The leading stopped driver's centre is
 // a reference for our centre too, even when the pole is across the junction.
 public CrossingVerdict Sample(int now,float range,float leader,bool cross,bool moving,bool aligned,float kmh){
  if(passed)return CrossingVerdict.None;
  if(now-last>550||moving||!aligned||leader<0){
   armed=false;since=flowSince=-1;
  }
  last=now;
  if(moving||!aligned||leader<0)return CrossingVerdict.None;
  if(since<0||Math.Abs(line-leader)>1.5f){
   line=leader;since=now;flowSince=-1;armed=range-line>3;
  }
  if(!cross)flowSince=-1;
  else if(flowSince<0)flowSince=now;
  if(!armed||range-line> -3.5f||kmh<3)return CrossingVerdict.None;
  passed=true;
  if(now-since<600)return CrossingVerdict.None;
  return now-since>=1000&&flowSince>=0&&now-flowSince>=600?CrossingVerdict.Strong:CrossingVerdict.Caution;
 }
}
public enum Adjacent { Clear, Approaching, Passing, Alongside, BlindSpot }
public enum LampEvidence { Unknown, LikelyRed, TrafficMoving }
public static class TrafficRules {
 public static bool Matches(bool stop,float ahead,float side,float height,float alignment){
  return ahead>1&&ahead<=(stop?37:55)&&Math.Abs(height)<3.5f&&alignment>.85f&&
   (stop?side>1&&side<10:Math.Abs(side)<14);
 }
 public static Adjacent Side(float x,float y,float dz,float alignment,float longitudinal,float relative){
  if(Math.Abs(dz)>2.1f||Math.Abs(x)<1.55f||Math.Abs(x)>5.4f||alignment<.73f||longitudinal<.8f)
   return Adjacent.Clear;
  if(y>=-7&&y<=4.8f){
   if(relative>1.5f)return Adjacent.Passing;
   return y<-.8f?Adjacent.BlindSpot:Adjacent.Alongside;
  }
  if(y< -7&&y>=-35&&relative>2&&( -y-5)/relative<=2.8f)return Adjacent.Approaching;
  return Adjacent.Clear;
 }
 public static bool Rear(float x,float y,float dz,float alignment,float closing){
  return Math.Abs(x)<1.55f&&y< -4&&y> -32&&Math.Abs(dz)<2&&alignment>.85f&&closing>4&&(-y-4)/closing<1.8f;
 }
 public static bool Crossing(float x,float y,float dz,float vx,float vy,float own){
  if(Math.Abs(dz)>2||Math.Abs(x)>32||Math.Abs(x)<2||x*vx>=0||Math.Abs(vx)<3||Math.Abs(vy)>Math.Abs(vx)*.55f)return false;
  float t=-x/vx,at=y+vy*t;
  return t<3&&at>1&&at<36&&(own<1?at<17:Math.Abs(at-own*t)<6);
 }
 public static LampEvidence Lamp(bool stopped,bool moving,bool crossing){
  if(stopped&&!moving)return LampEvidence.LikelyRed;
  if(moving&&!stopped&&!crossing)return LampEvidence.TrafficMoving;
  return LampEvidence.Unknown;
 }
}
// Track the same sign in its original approach coordinate system through a turn.
public sealed class StopApproach {
 public bool Halted,Passed;
 int since=-1;
 public bool Sample(float distance,float kmh,int now){
  if(Passed)return false;
  if(distance>=-.8f&&distance<=7&&kmh<1){
   if(since<0)since=now;
   if(now-since>=1000)Halted=true;
  }else since=-1;
  if(distance>=-1.5f)return false;
  Passed=true;return true;
 }
}
