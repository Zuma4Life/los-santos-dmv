using System;
using System.Collections.Generic;
using Rage;
public static partial class EntryPoint {
 sealed class RoadSign{
  public string code,hint;
  public int mph;
  public uint hash;
  public RoadSign(string suffix,string instruction,int value=0){code=suffix;hint=instruction;mph=value;}
 }
 static readonly RoadSign[] signs={
  new RoadSign("02a","Yield   Give way to crossing traffic"),
  new RoadSign("03a","No entry   Choose a different road"),
  new RoadSign("03b","Wrong way   Do not enter"),
  new RoadSign("03l","No left turn   Continue legally"),
  new RoadSign("03m","No U-turn   Continue ahead"),
  new RoadSign("01c","Stop ahead   Prepare to brake"),
  new RoadSign("05a","Crossing   Slow down and check for pedestrians"),
  new RoadSign("05b","Children   Slow down and watch both sides"),
  new RoadSign("05g","Bumps   Reduce speed before the bump"),
  new RoadSign("05c","Left bend   Slow before turning"),
  new RoadSign("05d","Right bend   Slow before turning"),
  new RoadSign("05y","Winding road   Reduce speed before each bend"),
  new RoadSign("05o","Merge ahead   Check mirrors and leave space"),
  new RoadSign("05m","Hidden junction   Ease off and check both sides"),
  new RoadSign("05t","Slippery road   Avoid abrupt braking"),
  new RoadSign("03e","Keep the junction clear   Wait for space beyond"),
  new RoadSign("06l","No passing   Stay behind the vehicle ahead"),
  new RoadSign("03k","Rail crossing   Look both ways for trains"),
  new RoadSign("06a","",15),new RoadSign("06c","",15),new RoadSign("06d","",25),
  new RoadSign("06e","",35),new RoadSign("06f","",50),new RoadSign("06g","",60)
 };
 sealed class SignTrack{
  public RoadSign sign;public Vector3 point,forward,right;
  public float first,alignment,bearing;public int hits,conflicts;
  public bool crossed;public int passedAt;
 }
 static readonly List<SignTrack> tracks=new List<SignTrack>();
 static int noEntryUntil,nextSign,posted,zoneStart,signEnd,signBlock;
 static float zoneDistance,zoneHeading;
 static bool zoneFreeway;
 static string advice="";
 static void ResetSigns(){
  tracks.Clear();noEntryUntil=nextSign=posted=zoneStart=signEnd=signBlock=0;advice="";
 }
 static void ScanSigns(Vector3 pos,Vector3 forward,Vector3 right){
  // Stagger prop lookups. Recheck tracked sign geometry every traffic tick.
  Vector3 center=pos+forward*31f+right*4f;
  for(int n=0;n<8;n++){
   var s=signs[nextSign];nextSign=(nextSign+1)%signs.Length;
   if(s.hash==0)s.hash=new Model("prop_sign_road_"+s.code).Hash;
   int obj=N.GET_CLOSEST_OBJECT_OF_TYPE<int>(center.X,center.Y,center.Z,32f,s.hash,false,false,false);
   if(obj==0||!N.DOES_ENTITY_EXIST<bool>(obj))continue;
   Vector3 p=N.GET_ENTITY_COORDS<Vector3>(obj,false),d=p-pos;
   float a=Dot(d,forward),x=Dot(d,right);
   Vector3 face=N.GET_ENTITY_FORWARD_VECTOR<Vector3>(obj);
   float direction=Dot(face,forward);
   if(!SignRules.Facing(a,x,d.Z,direction))continue;
   SignTrack match=null;
   foreach(var t in tracks)if(t.sign==s&&Vector3.Distance(t.point,p)<1.5f){match=t;break;}
   if(match!=null){match.hits++;continue;}
   tracks.Add(new SignTrack{sign=s,point=p,forward=forward,right=right,first=a,alignment=direction,bearing=car.Heading,hits=1});
   Game.LogTrivial("DMV sign "+s.code+" at "+p);
  }
 }
 static void WatchSigns(Vector3 pos,Vector3 f,Vector3 r,bool crossing){
  if(offRoad||ReverseMotion()){tracks.Clear();signEnd=0;if(offRoad)posted=0;return;}
  if(posted>0&&!SignRules.InZone(mileage-zoneDistance,Assessment.Delta(zoneHeading,car.Heading),motorway!=zoneFreeway)){
   posted=0;
  }
  ScanSigns(pos,f,r);
  float nearest=65;
  for(int i=tracks.Count-1;i>=0;i--){
   var t=tracks[i];var s=t.sign;var d=t.point-pos;
   float along=Dot(d,t.forward)-2.3f,side=Dot(d,t.right),turn=Assessment.Delta(t.bearing,car.Heading);
   bool restriction=s.code=="03l"||s.code=="03m";
   if(!t.crossed&&Math.Abs(turn)>48||along>68||along< -38||Math.Abs(d.Z)>4||Math.Abs(side)>22||t.crossed&&Now-t.passedAt>6500){
    tracks.RemoveAt(i);continue;
   }
   if(!t.crossed&&along>0&&along<nearest&&side>0&&side<10&&Math.Abs(turn)<32){
    nearest=along;signEnd=Now+350;
    advice=s.mph>0?"Speed limit ahead   "+s.mph+" mph   /   "+SignRules.Kmh(s.mph)+" km/h":s.hint;
   }
   if((s.code=="05a"||s.code=="05b")&&along<30&&side>0&&side<10)crossingUntil=Now+2200;
   if(s.code=="02a")t.conflicts=crossing?t.conflicts+1:0;
   if(!t.crossed&&along<=0){
    t.crossed=true;t.passedAt=Now;
    if(!SignRules.Verified(t.hits,t.first,side,t.alignment)||Math.Abs(turn)>25||!Road(0,0)){
     tracks.RemoveAt(i);continue;
    }
    if(s.code=="06l")noPassUntil=Now+12000;
    if(s.mph>0){
     posted=SignRules.Kmh(s.mph);zoneDistance=mileage;zoneHeading=car.Heading;zoneFreeway=motorway;
     zoneStart=Now;Game.LogTrivial("DMV posted limit "+posted);
    }
   }
   if(!t.crossed)continue;
   string violation=SignRules.Restriction(s.code,turn,along,side,markedWrong);
   if(s.code=="02a"&&SignRules.CutAcross(crossing,t.conflicts,speed,along)&&Now>=brakeUntil)violation="Failed to yield to crossing traffic";
   if(violation!=null&&Now>=signBlock){
    if(s.code=="03a"||s.code=="03b")noEntryUntil=Now+30000;
    signBlock=Now+6500;Game.LogTrivial("DMV "+violation);
    Fault(violation,8);
   }
   if(violation!=null||(!restriction&&along< -7)||s.mph>0)tracks.RemoveAt(i);
  }
 }
 static bool RestrictedLeft(){
  foreach(var t in tracks)if(t.sign.code=="03l")return true;
  return false;
 }
}
