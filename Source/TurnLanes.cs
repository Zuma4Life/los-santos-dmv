using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using Rage;
public static partial class EntryPoint {
 sealed class TurnLane {
  public Vector3 center;
  public float heading;
  public int must;
  public bool mapped;
 }
 static readonly List<TurnLane> laneMap=new List<TurnLane>();
 static TurnLane activeLane;
 static string laneHint="";
 static int laneHintEnd,laneScan,laneCooldown,laneSamples,exitSamples;
 static bool committed;
 static float entryDistance;
 static Vector3 entry;
 static string LaneFile {get{return Asset("TurnLanes.csv");}}
 static void ResetLanes(){
  activeLane=null;committed=false;laneSamples=exitSamples=laneHintEnd=laneScan=laneCooldown=0;
  shiftLive=shiftDisabled=false;shiftCooldown=0;laneMap.Clear();
  try{
   if(!File.Exists(LaneFile))return;
   foreach(var line in File.ReadAllLines(LaneFile)){
    var a=line.Split(',');if(a.Length!=5)continue;
    var v=new float[5];bool valid=true;
    for(int i=0;i<5;i++)if(!float.TryParse(a[i],NumberStyles.Float,CultureInfo.InvariantCulture,out v[i])||!(Math.Abs(v[i])<20000))valid=false;
    if(valid&&Math.Abs(v[4])==1)laneMap.Add(new TurnLane{center=new Vector3(v[0],v[1],v[2]),heading=v[3],must=(int)v[4],mapped=true});
   }
  }catch(IOException e){Game.LogTrivial("DMV lane map read "+e.Message);}
 }
 static void MarkLane(){
  if(speed>=1||!Held(Keys.LControlKey)||!Held(Keys.LShiftKey))return;
  int dir=Tap(Keys.Right)?-1:Tap(Keys.Left)?1:Tap(Keys.Down)?0:2;
  if(dir==2)return;
  var p=car.Position;
  laneMap.RemoveAll(t=>Math.Abs(Assessment.Delta(t.heading,car.Heading))<25&&
   Math.Abs(Dot(t.center-p,car.RightVector))<1.5f&&Vector3.Distance(t.center,p)<8);
  if(dir!=0)laneMap.Add(new TurnLane{center=p,heading=car.Heading,must=dir,mapped=true});
  activeLane=null;committed=false;laneCooldown=0;
  try{
   var lines=laneMap.ConvertAll(t=>string.Format(CultureInfo.InvariantCulture,"{0:R},{1:R},{2:R},{3:R},{4}",t.center.X,t.center.Y,t.center.Z,t.heading,t.must));
   File.WriteAllLines(LaneFile,lines.ToArray());
   Note(dir==0?"Local lane marker cleared":dir<0?"Right-only lane saved":"Left-only lane saved");
  }catch(Exception e){Note("Lane marker only saved for this session");Game.LogTrivial("DMV lane map "+e.Message);}
 }
 static bool ConflictsWithLane(int cmd){
  return activeLane!=null&&(committed||laneSamples>=2)&&LaneRules.Conflict(activeLane.must,cmd);
 }
 static void SeekLane(Vector3 pos,Vector3 f,Vector3 r){
  if(Now<laneScan||Now<laneCooldown)return;
  laneScan=Now+400;
  foreach(var m in laneMap){
   var d=m.center-pos;
   if(Dot(d,f)>=-1&&Dot(d,f)<34&&LaneRules.InLane(Dot(d,r),d.Z,Dot(f,Axis(m.heading)))){
    activeLane=m;return;
   }
  }
  if(!approach&&!nearJunction)return;
  for(int dir=-1;dir<=1;dir+=2){
   Vector3 q=pos+f*15-r*dir*3;
   int obj=N.GET_CLOSEST_OBJECT_OF_TYPE<int>(q.X,q.Y,q.Z,17f,new Model(dir<0?"prop_sign_road_06r":"prop_sign_road_06q").Hash,false,false,false);
   if(obj==0||!N.DOES_ENTITY_EXIST<bool>(obj))continue;
   Vector3 p=N.GET_ENTITY_COORDS<Vector3>(obj,false),face=N.GET_ENTITY_FORWARD_VECTOR<Vector3>(obj);
   float ahead=Dot(p-pos,f),side=-dir*Dot(p-pos,r);
   if(ahead<4||ahead>32||side<1.1f||side>4.7f||Math.Abs(p.Z-pos.Z)>3||Dot(face,f)<.95f)continue;
   if(!Road(0,0)||Road(-dir*3.65f,0)||Road(-dir*3.65f,3))continue;
   activeLane=new TurnLane{center=pos+f*ahead,heading=car.Heading,must=dir};return;
  }
 }
 static void WatchTurn(Vector3 pos,Vector3 f,Vector3 r){
  if(activeLane==null){laneSamples=exitSamples=0;SeekLane(pos,f,r);}
  if(activeLane==null)return;
  var t=activeLane;var along=Axis(t.heading);var across=Axis(t.heading-90);
  string side=t.must>0?"Left":"Right";
  if(!committed){
   var d=t.center-pos;
   float ahead=Dot(d,along);
   if(ahead< -34||ahead>45||!LaneRules.InLane(Dot(d,across),d.Z,Dot(f,along))){
    activeLane=null;return;
   }
   laneSamples++;
   if(laneSamples<2)return;
   bool entered=t.mapped?ahead<=.8f:junction&&ahead<14;
   if(entered){
    committed=true;entry=pos;entryDistance=mileage;
    Game.LogTrivial("DMV "+side+" only entered "+pos+" mapped="+t.mapped);
   }
  }
  laneHint=side+" turn only   Signal and check for crossing traffic";laneHintEnd=Now+400;
  if(!committed)return;
  float travelled=mileage-entryDistance;
  int outcome=LaneRules.Exit(t.must,travelled,Assessment.Delta(t.heading,car.Heading),Dot(pos-entry,along),Dot(pos-entry,across));
  if(outcome<0&&!junction&&Road(0,0))exitSamples++;else exitSamples=0;
  if(exitSamples>=2){
   Fault("Ignored "+side.ToLowerInvariant()+"-turn-only lane",8);
   laneHint="Wrong lane   "+side+" turn required";laneHintEnd=Now+2500;
  }
  if(exitSamples>=2||outcome>0||travelled>58){
   Game.LogTrivial("DMV turn lane result "+(exitSamples>=2?"violation":outcome>0?"correct":"uncertain"));
   activeLane=null;committed=false;laneCooldown=Now+3500;
  }
 }
}
