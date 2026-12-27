// Standalone simulation of traffic sequences using the same RoadSafety and Replay source as the plugin.
using System;
using System.Collections.Generic;
using System.Drawing;
using Rage;
namespace Rage {
 public class Texture{}
 public struct Vector3 {
  public float X,Y,Z;
  public Vector3(float x,float y,float z=0){X=x;Y=y;Z=z;}
  public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.X+b.X,a.Y+b.Y,a.Z+b.Z);}
  public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.X-b.X,a.Y-b.Y,a.Z-b.Z);}
  public static Vector3 operator *(Vector3 a,float b){return new Vector3(a.X*b,a.Y*b,a.Z*b);}
 }
 public class Ped {public bool IsDead;public Vector3 Position,Velocity;public bool IsInAnyVehicle(bool a){return false;}}
 public class Model {public bool IsEmergencyVehicle;}
 public class Vehicle {
  public Vector3 Position,Velocity,ForwardVector=new Vector3(0,1),RightVector=new Vector3(1,0);
  public Ped Driver=new Ped();public Model Model=new Model();
  public float Heading,Speed;
  public bool HasSiren,IsSirenOn,IsStoppedAtTrafficLights;
 }
 public class World{public static string GetStreetName(Vector3 p){return "Test Avenue";}}
 public class Game{public static void LogTrivial(string s){}}
}
public static partial class EntryPoint{
 static float Dot(Vector3 a,Vector3 b){return a.X*b.X+a.Y*b.Y+a.Z*b.Z;}
 static Vector3 Axis(float bearing){return new Vector3(0,1);}
 static int gear=1,step=8,Now=1000,blockedSince,grace,brakeUntil,mergeAt,close,signal,heldLook,begun,readPage;
 static bool yard,junction,nearJunction,blocked,rightLane=true;
 static Ped me=new Ped(),examiner=new Ped();
 static float speed;
 static Vehicle car=new Vehicle();
 static string[] mirrorNames={"centre","left","right"};
 static Color ink,gold,muted,aqua,red,white,slate;
 static int shapes;
 static bool DrawSatellite(Incident item,Vector3 centre){return true;}
 static void Box(float x,float y,float w,float h,Color c){if(float.IsNaN(x)||w<0)throw new Exception("layout");shapes++;}
 static void Label(string s,float x,float y,int size,Color c,float width=1000){shapes++;}
 static void RightText(string s,float x,float y,int size,Color c,float width){shapes++;}
 static bool Alive(object o){return o!=null;}
 static List<string> faults=new List<string>();
 static void Fault(string s,int n){faults.Add(s);SaveIncident(s,n);}
 static void Intervene(string s){Fault(s,12);brakeUntil=Now+2400;}
 static void Expect(bool ok,string what){if(!ok)throw new Exception(what);Console.WriteLine("OK "+what);}
 static void Clear(){
  ResetSafety();faults.Clear();nearJunction=junction=blocked=false;close=blockedSince=0;
  car.Position=new Vector3();recent.Clear();incidents.Clear();
 }
 static void Run(int count,float own,Vehicle v,Ped p=null){
  var vs=v==null?new Vehicle[0]:new[]{v};var ps=p==null?new Ped[0]:new[]{p};
  car.Speed=own;speed=own*3.6f;car.Velocity=new Vector3(0,own);
  for(int j=0;j<count;j++){Now+=200;RecordMoment(vs,ps);RoadSafety(vs,ps);}
 }
 static string lastSound;
 static int ignitionAt,model;
 static void DrawKey(float u,bool off){}
 static Vector3 BeltHand(float u){return Vector3Zero();}
 static Vector3 KeyHand(float u,bool off){return Vector3Zero();}
 static Vector3 Vector3Zero(){return new Vector3();}
 static void Ignition(bool on){}
 static void Foley(string sound){lastSound=sound;}
 static int tuning=-1;
 static Vector3[] mounts=new Vector3[4];
 static int sequence,laneHintEnd,blinkAt,phase,next,finished;
 static bool practice=true,coach=true;
 static float heading;
 static string laneHint;
 static Vector3 origin;
 static bool HeldStill(bool ok,int ms){return ok;}
 static void Done(){finished++;}
 class NativeStubs{
  public T IS_POINT_ON_ROAD<T>(float x,float y,float z,int h){return (T)(object)(Math.Abs(x)<4||Math.Abs(y)<3);}
  public void DRAW_LINE(params object[] args){}
  public void DRAW_MARKER(params object[] args){}
  public int hand,calls;
  public float x,y,z;
  public void SET_IK_TARGET(params object[] args){calls++;hand=(int)args[1];x=(float)args[4];y=(float)args[5];z=(float)args[6];}
 }
 static NativeStubs N=new NativeStubs();
 static void Main(){
  phase=2;tuning=0;mirrorReachStart=Now;Gestures();
  Now+=500;Gestures();Now+=4000;Gestures();
  Expect(N.calls==3&&N.hand==4&&N.x>.20f,"centre hand stays to the right without arrows");
  tuning=2;Gestures();Expect(N.hand==3&&N.x<-.65f,"side adjustment holds door switch");
  tuning=-1;Gestures();Expect(N.calls==4,"release after confirmation");
  tuning=0;NudgeWrist(1,0);Now+=95;Gestures();float moved=N.x;
  Now+=100;Gestures();Expect(moved>N.x+.007f,"mirror hand nudges and settles");
  tuning=-1;phase=3;FlickStalk(1);Now+=150;Gestures();
  Expect(N.hand==3&&N.x<-.56f,"indicator stalk uses left hand");
  float down=N.z;
  Expect(N.y>WheelHub().Y,"stalk is behind wheel");
  Now+=300;FlickStalk(-1);Now+=150;Gestures();Expect(N.z>down+.04f,"opposite stalk direction");
  int count=N.calls;Now+=301;Gestures();Expect(N.calls==count,"stalk releases");
  ShiftTo(-1,1);Now+=400;Gestures();Expect(lastSound=="ShiftBack"&&gear==1,"select Drive from Reverse");
  ShiftTo(1,2);Now+=530;Gestures();Now+=400;Gestures();Expect(lastSound=="ShiftForward"&&gear==0,"shift into Park");
  step=9;Reach(7);Now+=530;Gestures();Now+=400;Gestures();Expect(lastSound=="BrakeOn","raise handbrake");
  step=8;Reach(7);Now+=670;Gestures();Now+=400;Gestures();Expect(lastSound=="BrakeOff","release handbrake");
  gear=1;reachAt=0;
  phase=0;Now=1000;
  for(int test=0;test<4;test++){
   Clear();laneFault=violation=false;innerAt=sequence=finished=0;
   float side=test==1?-7:-9;
   RulesDrill(15,26,side);Now+=650;RulesDrill(15,30,side);
   blinkAt=Now;signal=test==2?0:-1;Now+=test==3?400:1500;RulesDrill(15,41,-1);
   Expect(finished==1&&faults.Count==(test==0?0:1),new[]{"roundabout outside lane","roundabout inner lane fault","roundabout signal omitted","roundabout signal late"}[test]);
  }
  signal=0;

  Vehicle v=new Vehicle{Position=new Vector3(0,5.5f),Speed=2,Velocity=new Vector3(0,2)};
  Clear();Run(30,2,v);Expect(faults.Count==1&&faults[0].Contains("closely"),"queue spacing single fault");
  v.Position=new Vector3(0,12);Run(16,2,v);Expect(faults.Count==1,"gap restored");
  Clear();v.Speed=0;v.Velocity=new Vector3();nearJunction=true;Run(4,1,v);junction=true;Run(31,0,v);
  Expect(faults.Count==1&&blocked,"blocked junction");
  Clear();car.IsStoppedAtTrafficLights=true;nearJunction=true;Run(4,1,v);junction=true;Run(31,0,v);
  Expect(faults.Count==0,"waiting at light excluded");car.IsStoppedAtTrafficLights=false;
  Clear();v.Model.IsEmergencyVehicle=v.HasSiren=v.IsSirenOn=true;v.Position=new Vector3(0,-10);Run(40,6,v);
  Expect(faults.Count==1&&emergencyMarked,"emergency vehicle obstruction");
  Clear();rightLane=false;Run(40,6,v);Expect(faults.Count==0,"no free lane");rightLane=true;
  for(int i=0;i<2;i++){
   Clear();v=new Vehicle{Position=new Vector3(0,14),Speed=6,Velocity=new Vector3(0,6)};
   Run(2,12,v);car.Position=new Vector3(-3,13);Run(2,12,v);
   car.Position=new Vector3(-3,i==0?21:37);Run(2,12,v);
   car.Position=new Vector3(-1,i==0?22:38);Run(2,12,v);
   Expect(faults.Count==(i==0?1:0),i==0?"cut-in":"safe pass");
  }
  Clear();nearJunction=true;Run(35,8,null);
  Run(1,8,null,new Ped{Position=new Vector3(-1,8),Velocity=new Vector3(1,0)});
  Expect(faults.Count==1&&brakeUntil>Now,"pedestrian intervention");
  Expect(incidents[0].frames.Length==31,"six-second history");

  var road=incidents[0];
  Expect(road.street=="Test Avenue"&&road.zoom>0&&road.zoom<=2.15f,"north-up replay and street");
  playbackStart=Now;DrawIncident();Now+=6300;DrawIncident();Expect(shapes>35,"looping replay layout");
  Clear();
  car.Position=new Vector3();
  var crowd=new List<Ped>{me,examiner,new Ped{Position=new Vector3(151,0)}};
  var fleet=new List<Vehicle>{car,new Vehicle{Position=new Vector3(0,10,8)}};
  for(int i=0;i<24;i++){
   crowd.Add(new Ped{Position=new Vector3(80+i,12,6)});
   fleet.Add(new Vehicle{Position=new Vector3(120+i,0)});
  }
  RecordMoment(fleet,crowd);
  var wide=recent.ToArray()[recent.Count-1];
  Expect(wide.people.Count==24&&wide.cars.Count==24,"wide replay on slopes, excludes occupants, overhead and distant actors");
  Expect(InReplayArea(new Vector3(150,0),car.Position)&&!InReplayArea(new Vector3(110,110),car.Position),"150 m circular replay boundary");
  Clear();MovementBoundary();
  var sheet=new Assessment();
  foreach(string label in new[]{"Lane change without mirror check","No turn signal","Lane change without shoulder check"}){
   int cost=label.Contains("mirror")?4:5;
   var it=SaveIncident(label,cost);
   sheet.RecordFault(label,it.charged,it.caption,it.total,it.faults.Count>1);
   Now+=400;car.Position+=new Vector3(1,4);
  }
  Expect(incidents.Count==1&&incidents[0].summary=="Lane change without mirror or shoulder check / No turn signal","one event across multiple samples");
  Expect(sheet.Score==90&&sheet.Notes.Count==1&&sheet.Loss[0]==5&&sheet.Loss[1]==5,"grouped note preserves category scores");
  MovementBoundary();SaveIncident("Turn taken too fast",4);Now+=900;SaveIncident("Vehicle damage",12);
  Expect(incidents.Count==2&&incidents[1].total==16,"turn grouped separately");
  speed=0;TrackMovement();Now+=800;TrackMovement();speed=7;TrackMovement();SaveIncident("No turn signal",5);
  Expect(incidents.Count==3,"fresh movement after stop");
  Now+=3600;SaveIncident("Harsh braking",3);car.Position+=new Vector3(40,0);SaveIncident("Vehicle damage",12);
  Expect(incidents.Count==5,"time and distance boundaries");
  Expect(Assessment.RetryDue(96000,8,2,0)&&!Assessment.RetryDue(96000,8,6,0)&&!Assessment.RetryDue(96000,8,4,Now)&&!Assessment.RetryDue(96000,9,5,0),"neutral retry protects active stops and emergency drills");
  Clear();nearJunction=true;Run(2,4,new Vehicle{Position=new Vector3(0,15)});
  junction=true;protectedWait=true;Run(35,0,new Vehicle{Position=new Vector3(0,12)});
  Expect(!blocked&&faults.Count==0,"signal wait protects queued junction");
  Clear();SaveIncident("Test",0);DrawIncident();Expect(ReviewPages()==1,"no frame fallback");
 }
}
