using System;
using System.Collections.Generic;
using Rage;
using Color=System.Drawing.Color;
public static partial class EntryPoint {
 sealed class Moment {
  public int time,indicator,look;
  public float kmh;
  public Vector3 pos,f,r;
  public List<Vector3> cars=new List<Vector3>(),people=new List<Vector3>();
 }
 sealed class Incident {
  public Moment[] frames;
  public int start,movement,total,topCost,charged;
  public Vector3 anchor;
  public List<string> faults=new List<string>();
  public string summary;
  public string Summary(){
   var parts=new List<string>(faults);
   foreach(string prefix in new[]{"Lane change without ",""}){
    string m=prefix==""?"Mirrors not checked":prefix+"mirror check";
    string s=prefix==""?"Missed shoulder check":prefix+"shoulder check";
    if(parts.Contains(m)&&parts.Contains(s)){
     parts.Remove(m);parts.Remove(s);
     parts.Insert(0,prefix==""?"Mirror and shoulder checks missed":prefix+"mirror or shoulder check");
    }
   }
   return string.Join(" / ",parts);
  }
  public string caption,tip,street="";
  public float zoom=2.15f;
  public bool loaded;
  public Rage.Texture image;
 }
 static readonly Queue<Moment> recent=new Queue<Moment>();
 static readonly List<Incident> incidents=new List<Incident>();
 static int playbackStart,movementId,restSince,lastMotionGear;
 static bool resting;
 static void MovementBoundary(){movementId++;restSince=0;resting=false;lastMotionGear=0;}
 static void TrackMovement(){
  if(speed<1){
   if(restSince==0)restSince=Now;
   if(Now-restSince>=700)resting=true;
  }else if(speed>2){
   if(resting||lastMotionGear*gear<0)MovementBoundary();
   lastMotionGear=gear;restSince=0;
  }
 }
 const float ReplayRadius=150f;
 static bool InReplayArea(Vector3 p,Vector3 origin){
  var d=p-origin;
  // Allow for hills while filtering stacked roads close to the driver.
  return Dot(d,d)<=ReplayRadius*ReplayRadius && Math.Abs(d.Z)<3f+.12f*Math.Sqrt(d.X*d.X+d.Y*d.Y);
 }
 static void RecordMoment(IEnumerable<Vehicle> vehicles,IEnumerable<Ped> walkers){
  TrackMovement();
  var m=new Moment{time=Now,indicator=signal,look=heldLook,kmh=speed,pos=car.Position,f=car.ForwardVector,r=car.RightVector};
  foreach(var v in vehicles)if(Alive(v)&&v!=car&&InReplayArea(v.Position,m.pos))m.cars.Add(v.Position);
  foreach(var p in walkers)if(Alive(p)&&p!=me&&p!=examiner&&InReplayArea(p.Position,m.pos)&&!p.IsInAnyVehicle(false))m.people.Add(p.Position);
  recent.Enqueue(m);
  while(recent.Count>32||Now-recent.Peek().time>6000)recent.Dequeue();
 }
 static Incident SaveIncident(string reason,int cost){
  var item=incidents.Count==0?null:incidents[incidents.Count-1];
  var pos=Alive(car)?car.Position:new Vector3();
  // Anchor to the first fault, so a sequence of small gaps cannot chain a whole drive.
  if(item==null||item.movement!=movementId||Now-item.start>3500||
     Dot(pos-item.anchor,pos-item.anchor)>35*35||item.faults.Contains(reason)){
   item=new Incident{start=Now,movement=movementId,anchor=pos};
   incidents.Add(item);
  }
  // Limit stacked minor procedure errors, never discount a dangerous event.
  if(cost>0&&cost<=5&&item.total+cost>10&&item.topCost<=5)cost=Math.Max(0,Math.Min(cost,10-item.total));
  item.charged=cost;item.faults.Add(reason);item.total+=cost;
  item.summary=item.Summary();
  item.caption=((item.start-begun)/1000)+"s     "+item.summary;
  if(cost>=item.topCost||cost==0){item.tip=SafetyRules.Explain(reason);item.topCost=cost;}
  item.frames=recent.ToArray();item.zoom=2.15f;
  if(item.frames.Length>0){
   var end=item.frames[item.frames.Length-1];
   foreach(var frame in item.frames){
    var d=frame.pos-end.pos;
    item.zoom=Math.Min(item.zoom,Math.Min(184/(1+Math.Abs(d.X)),98/(1+Math.Abs(d.Y))));
   }
   try{item.street=World.GetStreetName(end.pos)??"";}catch(Exception){item.street="";}
  }
  Game.LogTrivial("DMV review "+item.caption+" points="+item.total+" frames="+item.frames.Length);
  return item;
 }

 static int ReviewPages(){return Math.Max(1,incidents.Count);}
 static void DrawIncident(){
  if(incidents.Count==0)return;
  var item=incidents[readPage];var frames=item.frames;
  Box(766,0,442,457,ink);Box(766,0,442,3,gold);
  Label("REPLAY   /   "+(item.street.Length>0?item.street:"Local area"),782,14,17,gold,266);
  RightText("EVENT  "+(readPage+1)+" / "+incidents.Count,1192,14,14,muted,160);
  if(item.caption.Length<=53)Label(item.caption,782,43,17,white,410);
  else{
   int split=item.caption.LastIndexOf(' ',item.caption.Length/2);
   Label(item.caption.Substring(0,split),782,36,15,white,410);
   Label(item.caption.Substring(split+1),782,54,15,white,410);
  }
  Box(782,77,410,238,Color.FromArgb(255,14,35,48));
  if(frames.Length>0){
   var lastFrame=frames[frames.Length-1];
   int start=frames[0].time,length=lastFrame.time-start;
   int elapsed=Math.Min(length,Math.Max(0,Now-playbackStart)%(length+1900));
   int index=0;
   while(index+1<frames.Length&&frames[index+1].time-start<=elapsed)index++;
   var m=frames[index];
   float zoom=item.zoom;
   if(!DrawSatellite(item,lastFrame.pos))Label("Satellite map unavailable",790,86,13,muted,200);
   Box(788,288,62+10*zoom,20,ink);
   Box(792,301,10*zoom,2,white);Label("10 m",796+10*zoom,291,12,white,45);
   Action<Vector3,int,Color> point=(p,size,color)=>{
    var diff=p-lastFrame.pos;
    float x=987+diff.X*zoom,y=196-diff.Y*zoom;
    if(x>788&&x<1186&&y>87&&y<305){if(size>=5)Box(x-size*.5f-1,y-size*.5f-1,size+2,size+2,ink);Box(x-size*.5f,y-size*.5f,size,size,color);}
   };
   for(int j=1;j<=index;j++){
    var delta=frames[j].pos-frames[j-1].pos;
    int steps=Math.Min(60,1+(int)(Math.Sqrt(Dot(delta,delta))*zoom/2));
    for(int k=0;k<steps;k++)point(frames[j-1].pos+delta*((float)k/steps),3,aqua);
   }
   foreach(var p in m.cars)point(p,7,white);
   foreach(var p in m.people)point(p,5,gold);
   point(lastFrame.pos,12,red);point(m.pos,9,aqua);
   for(int i=1;i<=4;i++)point(m.pos+m.f*(i*2.5f/zoom),3,aqua);
   Box(782,314,410,3,slate);Box(782,314,length==0?410:410f*elapsed/length,3,aqua);
   string look=m.look==4?"Left shoulder":m.look==5?"Right shoulder":m.look>=1&&m.look<=3?mirrorNames[m.look-1]+" mirror":"";
   Label(((elapsed-length)*.001f).ToString("0.0")+" s     "+(int)m.kmh+" km/h     "+(m.indicator==1?"Left signal":m.indicator==-1?"Right signal":"Signal off")+"     "+look,782,326,15,white,410);
   Label("You",782,352,14,aqua);Label("Traffic",837,352,14,white);Label("Pedestrians",909,352,14,gold);Label("Event",1014,352,14,red);
  }else Label("No movement captured before this event",802,178,16,muted,360);
  Label(practice?"INSTRUCTOR":"EXAMINER",782,380,14,gold);
  int cut=item.tip.Length>51?item.tip.LastIndexOf(' ',51):item.tip.Length;
  Label(item.tip.Substring(0,cut),782,400,16,white,410);
  if(cut<item.tip.Length)Label(item.tip.Substring(cut+1),782,422,16,white,410);
 }
}
