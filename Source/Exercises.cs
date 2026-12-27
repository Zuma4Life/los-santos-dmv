using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Speech.Synthesis;
using Rage;
public static partial class EntryPoint {
 static int sequence,heldSince;
 static bool reversed,hitCone;
 static Vector3 centre;
 static float alignment;
 static void ResetExercise(){sequence=heldSince=0;reversed=hitCone=false;}
 static void SetExercise(int cmd){
  ResetExercise();innerAt=0;laneFault=violation=false;greenAt=Now+rng.Next(9000,14001);
  alignment=heading+(cmd==8?90:cmd==9?-45:0);
  centre=origin+Axis(heading)*14+Axis(heading-90)*(cmd==7?3.6f:5.5f);
 }
 static void Marker(Vector3 p,int type,float size){
  N.DRAW_MARKER(type,p.X,p.Y,p.Z-.55f,0f,0f,0f,0f,0f,0f,size,size,.75f,255,153,40,190,false,false,2,false,0,0,false);
 }
 static bool HeldStill(bool ready,int ms){
  if(!ready){heldSince=0;return false;}
  if(heldSince==0)heldSince=Now;
  return Now-heldSince>=ms;
 }
 static void Exercise(int cmd,float forward,float yaw){
  float motion=Vector3.Dot(car.Velocity,car.ForwardVector);
  if(cmd==6){
   if(HeldStill(speed<1,1700)){
    if(Now-issued>6000)Fault("Late emergency stop",5);
    slow=1;Done();
   }
   return;
  }
  if(cmd==10){
   if(sequence==0&&HeldStill(speed<1&&car.ForwardVector.Z>.04f,1400)){
    origin=car.Position;heading=car.Heading;sequence=1;Speak("Move uphill without rolling back.");return;
   }
   if(sequence>0){
    if(forward<-.5f&&sequence==1){Fault("Hill rollback",6);sequence=2;}
    if(forward>7)Done();
   }
   return;
  }
  if(cmd==11){
   if(sequence==0&&Math.Abs(yaw)>40&&motion>1)sequence=1;
   if(sequence==1&&motion<-.8f&&gear==-1)sequence=2;
   if(sequence==2&&motion>1&&gear==1&&Math.Abs(yaw)>155)Done();
   return;
  }
  if(motion<-.5f&&gear==-1)reversed=true;
  Vector3 a=Axis(alignment),b=Axis(alignment+90),offset=car.Position-centre;
  foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1}){
   var cone=centre+a*(x*3.2f)+b*(y*1.65f);Marker(cone,0,.32f);
   var delta=cone-car.Position;
   if(!hitCone&&Math.Abs(delta.Z)<2&&Math.Abs(Vector3.Dot(delta,car.ForwardVector))<2.38&&Math.Abs(Vector3.Dot(delta,car.RightVector))<1.02){
    hitCone=true;Fault("Cone touched",4);
   }
  }
  float along=Vector3.Dot(offset,a),across=Vector3.Dot(offset,b),angle=Assessment.Delta(alignment,car.Heading);
  if(practice)prompt="Bay   "+along.ToString("0.0")+" m longitudinal   "+across.ToString("0.0")+" m lateral   "+(int)angle+" deg";
  if(HeldStill(Rules.Bay(along,across,angle,speed,cmd!=9,reversed)&&Math.Abs(offset.Z)<2,2000)){slow=0;Done();}
 }
}
