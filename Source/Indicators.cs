public static class Indicators {
 public static int Input(bool left,bool right,bool cancel){
  return cancel || (left&&right) ? 2 : left ? 1 : right ? -1 : 0;
 }
 public static int Toggle(int active,int press){
  if(press==0)return active;
  return press==2||press==active ? 0 : press;
 }
 public static string Fault(int active,int required,int elapsed){
  if(active==0)return "No turn signal";
  if(active!=required)return "Wrong turn signal";
  return elapsed<1200?"Late turn signal":null;
 }
 public static string Display(int active,int elapsed){
  if(active==0)return "~c~[ Left  ] Right";
  return (elapsed%800<400?"~g~":"~c~")+(active==1?"< LEFT":"RIGHT >");
 }
}

// Accumulate actual heading change, then wait until the car has straightened.
public sealed class TurnReturn {
 float last,angle;
 bool initial;
 int sample,settled;
 public void Reset(){initial=false;angle=0;settled=0;}
 public bool Update(int now,int side,float heading,float kmh,float steer){
  if(side==0){Reset();return false;}
  if(!initial){last=heading;sample=now;initial=true;return false;}
  int dt=now-sample;
  if(dt<65)return false;
  float change=Assessment.Delta(last,heading)*side;
  last=heading;sample=now;
  if(dt>450||kmh<2||System.Math.Abs(change)>40){settled=0;return false;}
  angle=System.Math.Max(0,angle+change);
  if(angle<42||System.Math.Abs(change)>.009f*dt||System.Math.Abs(steer)>.15f)settled=0;
  else settled+=dt;
  return settled>=330;
 }
}
