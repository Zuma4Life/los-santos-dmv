using System;
// Hold one approach through queues, detector dropouts and repeated stop/go cycles.
public sealed class ApproachMemory {
 bool active;
 float x,y,fx,fy;
 public bool Ready(float px,float py){
  if(active){
   float dx=px-x,dy=py-y;
   if(dx*fx+dy*fy>12||Math.Abs(dx*fy-dy*fx)>26||dx*dx+dy*dy>10000)active=false;
  }
  return !active;
 }
 public void Mark(float px,float py,float forwardX,float forwardY){
  x=px;y=py;fx=forwardX;fy=forwardY;active=true;
 }
}
public sealed class ContactEpisode {
 int last=-1;
 public bool First(int now){
  bool first=last<0||now-last>=2200;
  last=now;return first;
 }
}
public sealed class SpeedEpisode {
 int since=-1,clear=-1;
 bool marked;
 public bool Update(int now,bool speeding){
  if(!speeding){
   if(clear<0)clear=now;
   if(now-clear>=2000){marked=false;since=-1;}
   if(!marked)since=-1;
   return false;
  }
  clear=-1;
  if(since<0)since=now;
  if(marked||now-since<3000)return false;
  marked=true;return true;
 }
}
public static class Rules {
 public static bool PauseForCall(int phase,bool ongoing){
  // Calls may delay a new visit, but never suspend a session already underway.
  return ongoing&&phase==0;
 }
 public static bool CabinActive(int phase,int camera){
  return phase>=2&&phase<=4&&camera!=0;
 }
 public static bool RearImpact(float x,float y,float z,float closing,float alignment,float speed,bool driver){
  return driver&&speed<12&&Math.Abs(z)<1.4f&&Math.Abs(x)<1.35f&&alignment>.8f&&
   y< -2&&y> -9&&closing>2.5f&&(-y-4.6f)/closing<.42f;
 }
 public static bool SignalWait(bool stopped,bool red,float ahead,float kmh){
  return stopped||red&&ahead>=0&&ahead<=29&&kmh<4;
 }
 public static bool AdaptiveLook(int observed,int onset,int now,int window,int order,float travelled,float turn,bool unchanged){
  if(RecentLook(observed,onset,now,window))return true;
  return unchanged&&observed>0&&observed<=order&&order-observed<=4500&&
    travelled>=0&&travelled<22&&Math.Abs(turn)<15&&RecentLook(observed,onset,now,window+3000);
 }
 public static bool Threat(float x,float y,float z,float vx,float closing,bool pedestrian){
  if(Math.Abs(z)>2||y<1||closing<1.5f||y>42)return false;
  float t=Math.Max(0,(y-(pedestrian?2.4f:4.6f))/closing);
  return t<=2.1f&&Math.Abs(x+vx*t)<(pedestrian?1.65f:2.05f);
 }
 public static bool ExitBlocked(float lateral,float ahead,float z,float junctionAt,int dir,float speed){
  float into=-dir*lateral;
  return Math.Abs(z)<2.4f&&speed<1.6f&&into>5&&into<25&&Math.Abs(ahead-junctionAt)<6;
 }
 public static bool RouteReady(int last,int cmd,int elapsed,float metres){
  if(last==0||elapsed>=28000)return true;
  bool lateral=Math.Abs(last)==2||Math.Abs(cmd)==2;
  bool reverseSide=last*cmd<0&&Math.Abs(cmd)<=2&&Math.Abs(last)<=2;
  return !lateral&&!reverseSide||metres>=(reverseSide?65:42);
 }
 public static bool ReachedRoad(float distance,float height,bool stopped){
  return !stopped&&distance<28&&Math.Abs(height)<5;
 }
 public static int LessonWait(int accumulated,int dt,bool suitable,bool stopped){
  if(suitable)return 0;
  return stopped?accumulated:accumulated+Math.Min(300,Math.Max(0,dt));
 }
 public static bool PauseOrder(bool stopped,bool lane,bool available,bool resuming,bool gap){
  return stopped||lane&&(!available||resuming&&!gap);
 }
 public static bool LaneWindow(bool junction,float distance,float kmh){
  return !junction&&(distance<=0||distance>=Math.Max(30f,kmh*.95f));
 }
 public static bool InCarriageway(float side,int lanes,int opposing){
  if(lanes<2)return false;
  return opposing>0?side>.45f&&side<lanes*3.85f:Math.Abs(side)<lanes*1.95f;
 }
 public static bool BrakingInTime(float previous,float current,float closing,float ahead,int dt,float clearance){
  if(dt<100||dt>450||closing<=0)return false;
  float decel=(previous-current)*1000f/(3.6f*dt);
  return decel>=3&&ahead-clearance>closing*closing/(2*Math.Min(8,decel))+.65f;
 }
 public static bool GapOpen(float x,float y,float z,float alignment,float relative,float own){
  if(Math.Abs(z)>2.3f||Math.Abs(x)<1.6f||Math.Abs(x)>5.3f)return true;
  if(alignment<-.5f&&y>=-3&&y<50)return false;
  if(y<0)return -y>Math.Max(8,5+Math.Max(0,relative)*3);
  return y>Math.Max(9,5+own*.9f+Math.Max(0,-relative)*1.3f);
 }
 public static bool ClearLane(bool road,int since,int now,int busy){
  return road&&since>0&&now-since>=1400&&now>=busy;
 }
 public static bool Bay(bool clear,bool wheels,bool front,bool rear,bool middle,bool edge){
  return clear&&wheels&&edge&&middle&&(front||rear);
 }
 public static float VoicePan(float x,float y,float z,float heading){
  double angle=heading*Math.PI/180;
  return (float)((x*Math.Cos(angle)+y*Math.Sin(angle))/Math.Sqrt(Math.Max(.01,x*x+y*y+z*z)));
 }
 public static float Behind(float x,float y,float z,float yaw,float pitch){
  double a=yaw*Math.PI/180,b=pitch*Math.PI/180;
  double forward=(y*Math.Cos(a)-x*Math.Sin(a))*Math.Cos(b)+z*Math.Sin(b);
  return (float)Math.Max(0,Math.Min(1,-forward/Math.Sqrt(Math.Max(.01,x*x+y*y+z*z))));
 }
 public static bool ReadyToDrive(int bits){return (bits&239)==239;}
 public static bool BeltDue(bool buckled,float metres,int now,int due){
  return !buckled&&metres>=5&&now>=due;
 }
 public static float BeltTravel(float metres,float distance,float kmh,int dt){
  if(kmh<.5f||dt<=0||dt>1000||distance>1+dt*(kmh/3.6f+5)*.001f)return metres;
  return Math.Min(5,metres+distance);
 }
 public static float VoiceGain(float distance){return 1f/(1f+.24f*Math.Max(0,distance-.8f));}
 public static int BraceTime(int total,float start,float end,int dt){
  if(dt<100||dt>400||start<26||start-end<dt*.0324f)return 0;
  return total+dt;
 }
 public static float BrakeDemand(int ms){
  float t=Math.Min(1f,Math.Max(0,ms)/1300f);
  return .14f+.86f*t*t*(3-2*t);
 }
 public static bool HardStop(float start,float end,int dt,bool emergency,bool full){
  return full&&!emergency&&dt>=160&&dt<=400&&start>32&&start-end>.042f*dt;
 }
 public static bool AgainstFlow(int forward,int reverse,float dot,float kmh,bool excluded){
  if(excluded||kmh<10||forward<0||reverse<0||(forward==0)==(reverse==0))return false;
  return forward>0?dot<-.8f:dot>.8f;
 }
 public static bool CurbStop(bool clear,bool roadUnder,bool rightEdge,bool leftRoad,bool parallel,float travelled,float kmh){
  return clear&&roadUnder&&rightEdge&&leftRoad&&parallel&&travelled>=2f&&kmh<1.5f;
 }
 public static bool ConfirmFlow(bool here,bool ahead,bool behind,int against,int same,float distance,int elapsed){
  return here&&ahead&&behind&&against>=1&&same==0&&distance>=14f&&elapsed>=2500;
 }
 public static float CabinClip(float angle){return .135f-.095f*ShoulderLean(angle);}
 public static float ShoulderLean(float angle){
  float t=Math.Max(0f,Math.Min(1f,(Math.Abs(angle)-72f)/35f));
  return t*t*(3f-2f*t);
 }
 // Half-degree servo steps. Reserve edge clearance even at combined pitch and yaw.
 static readonly int[,] H={{12,6,12},{18,18,18},{12,5,12},{12,5,12},{10,4,4}};
 static readonly int[,] V={{8,4,4},{12,12,12},{8,4,3},{8,4,4},{7,3,3}};
 public static int Limit(int car,int mirror,bool vertical){return (vertical?V:H)[car,mirror];}
 public static int AimStep(int car,int mirror,bool vertical,int value){return Clamp(value,Limit(car,mirror,vertical));}
 public static int Shoulder(float yaw,float pitch){
  return Math.Abs(pitch)>29?0:yaw>=98?4:yaw<=-98?5:0;
 }
 public static bool OnMirror(float yaw,float pitch,float x,float y,float z,bool centre,bool keep){
  double dx=yaw+Math.Atan2(x,y)*180/Math.PI;
  double dy=pitch-Math.Atan2(z,Math.Sqrt(x*x+y*y))*180/Math.PI;
  if(Math.Abs(yaw)<6 || Shoulder(yaw,pitch)!=0)return false;
  double w=(centre?17:14)+(keep?3:0),h=11+(keep?3:0);
  return dx*dx/(w*w)+dy*dy/(h*h)<=1;
 }
 public static bool RecentLook(int observed,int onset,int now,int window){
  int reference=onset>0&&onset<=now&&now-onset<=3500?onset:now;
  return observed>0&&observed<=now&&reference-observed<=window;
 }
 public static int LessonFor(int command){
  if(Math.Abs(command)==1)return 38;
  if(Math.Abs(command)==2)return 37;
  return command==4||command==5?39:0;
 }
 public static bool Observed(int target,int ms){return target>=1&&target<=5&&ms>=(target<=3?150:300);}
 public static int NextPrep(int mask){int i=0;while(i<8&&(mask&(1<<i))!=0)i++;return i;}
 public static int Clamp(int n,int max){return Math.Max(-max,Math.Min(max,n));}
 public static float Torque(float kmh,int ms,bool reverse){
  float ramp=Math.Min(1f,Math.Max(0,ms)/1500f);
  float cruise=Math.Min(1f,Math.Max(0,kmh)/55f);
  return reverse?.25f+.14f*ramp:.21f+.24f*ramp+.43f*cruise;
 }
 public static bool Pass(bool practice,int score,int completed,int required,string critical){
  return !practice && score>=80 && completed>=required && critical==null;
 }
 public static int Limit(bool motorway,bool offRoad){return motorway?100:offRoad?40:60;}
 public static bool Bay(float along,float across,float yaw,float speed,bool reverseNeeded,bool reversed){
  return Math.Abs(along)<1.1 && Math.Abs(across)<.68 && Math.Abs(yaw)<11 && speed<.9 && (!reverseNeeded||reversed);
 }
 public static bool Conflict(float ahead,float side,float height,float closing){
  return ahead>2.4 && ahead<5+closing*.65 && Math.Abs(side)<1.45 && Math.Abs(height)<2 && closing>4;
 }
 public static bool Visible(bool practice,bool revealed){return practice||revealed;}
 public static int[] Deck(bool yard,Random rng,bool circuit=false){
  int[] a=circuit?new[]{12,13,14,15}:yard?new[]{7,8,9,10,11}:new[]{1,-1,2,-2,3,4,6};
  Assessment.Shuffle(a,rng);
  Array.Resize(ref a,a.Length+1);a[a.Length-1]=5;return a;
 }
}
