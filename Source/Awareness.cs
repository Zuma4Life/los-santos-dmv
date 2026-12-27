using System;
using Rage;
public static partial class EntryPoint {
 static readonly string[] fixtures={"prop_sign_road_01a","prop_traffic_01a","prop_traffic_01b","prop_traffic_01d",
  "prop_traffic_02a","prop_traffic_02b","prop_traffic_03a","prop_traffic_03b"};
 static uint[] fixtureHashes;
 static Vector3 post,axis,sideAxis,lastStop;
 static int scanAt,lastStopTime,fixtureKind,trafficUntil,signUntil,stableSince;
 static string signHint="",trafficHint="",lastAlert="";
 static StopApproach approachStop;
 static SignalApproach citySignal;
 static int lastRedReview;
 static float stopInitial,stopDot;
 static int stopHits,stopHandle;
 static LampEvidence evidence;
 static bool sensorFailed,scanned;
 static int leftBusy,rightBusy,crossBusy,rearBusy,waitTick;
 static int conflictCount,conflictUntil;
 static Vehicle conflictCar;
 static float priorBearing;
 static void CheckTurnRisk(Vehicle other){
  bool turning=(junction||nearJunction)&&speed>7&&Math.Abs(Assessment.Delta(priorBearing,car.Heading))>2;
  priorBearing=car.Heading;
  if(!turning||other==null){conflictCount=0;conflictCar=null;return;}
  conflictCount=other==conflictCar?conflictCount+1:1;conflictCar=other;
  if(conflictCount>=2&&Now>=conflictUntil&&Now>=signBlock&&Now>=brakeUntil){
   conflictUntil=Now+6000;signBlock=Now+3000;
   Fault("Unsafe turn across moving traffic",8);
   laneHint="Unsafe turn   Wait for a clear gap";laneHintEnd=Now+2500;
  }
 }
 static void ProbeTraffic(){
  try{
   var pos=me.Position;
   int nearby=me.GetNearbyVehicles(16).Length;
   int found=0;
   foreach(string name in System.Linq.Enumerable.Concat(fixtures,Array.ConvertAll(signs,s=>"prop_sign_road_"+s.code))){
    int obj=N.GET_CLOSEST_OBJECT_OF_TYPE<int>(pos.X,pos.Y,pos.Z,85f,new Model(name).Hash,false,false,false);
    if(obj==0||!N.DOES_ENTITY_EXIST<bool>(obj))continue;
    Vector3 p=N.GET_ENTITY_COORDS<Vector3>(obj,false),face=N.GET_ENTITY_FORWARD_VECTOR<Vector3>(obj);
    Game.LogTrivial("DMV survey "+name+" at "+p+" forward "+face);found++;
   }
   Game.LogTrivial("DMV survey completed vehicles="+nearby+" fixtures="+found);
  }catch(Exception ex){Game.LogTrivial("DMV survey failed "+ex);}
 }
 static float Dot(Vector3 a,Vector3 b){return Vector3.Dot(a,b);}
 static void ResetAwareness(){
  conflictCount=conflictUntil=0;conflictCar=null;priorBearing=0;
  leftBusy=rightBusy=crossBusy=rearBusy=waitTick=0;
  lastRedReview=0;scanned=false;ResetSigns();scanAt=lastStopTime=fixtureKind=trafficUntil=signUntil=stableSince=0;
  trafficHint=signHint=lastAlert="";sensorFailed=false;approachStop=null;evidence=LampEvidence.Unknown;
 }
 static void FindFixture(){
  if(Now<scanAt||fixtureKind!=0||ReverseMotion()||speed<2)return;
  scanAt=Now+550;
  if(fixtureHashes==null)fixtureHashes=Array.ConvertAll(fixtures,n=>new Model(n).Hash);
  var pos=car.Position;var f=car.ForwardVector;var r=car.RightVector;
  float nearest=56;
  for(int i=0;i<fixtures.Length;i++){
   bool stop=i==0;
   var point=pos+f*(stop?17f:26f)+r*(stop?4f:0f);
   int obj=N.GET_CLOSEST_OBJECT_OF_TYPE<int>(point.X,point.Y,point.Z,stop?22f:33f,fixtureHashes[i],false,false,false);
   if(obj==0||!N.DOES_ENTITY_EXIST<bool>(obj))continue;
   Vector3 p=N.GET_ENTITY_COORDS<Vector3>(obj,false);
   var d=p-pos;float distance=Dot(d,f);
   if(distance>=nearest||stop&&lastStopTime!=0&&Now-lastStopTime<15000&&Vector3.Distance(lastStop,p)<2)continue;
   Vector3 facing=N.GET_ENTITY_FORWARD_VECTOR<Vector3>(obj);
   if(!TrafficRules.Matches(stop,distance,Dot(d,r),d.Z,Dot(facing,f)))continue;
   if(stop){stopInitial=distance;stopDot=Dot(facing,f);stopHandle=obj;stopHits=1;}
   post=p;nearest=distance;fixtureKind=stop?1:2;
  }
  if(fixtureKind==0)return;
  axis=f;sideAxis=r;stableSince=Now;evidence=LampEvidence.Unknown;
  citySignal=fixtureKind==2?new SignalApproach():null;
  approachStop=fixtureKind==1?new StopApproach():null;
  Game.LogTrivial("DMV approaching "+(fixtureKind==1?"stop sign":"signal")+" at "+post);
 }
 static bool ReverseMotion(){return gear<0||Dot(car.Velocity,car.ForwardVector)<-1;}
 static string SideDescription(Adjacent side,string label){
  switch(side){
   case Adjacent.Approaching:return label+"   Closing from behind";
   case Adjacent.Passing:return label+"   Overtaking";
   case Adjacent.BlindSpot:return label+"   Blind spot occupied";
   case Adjacent.Alongside:return label+"   Vehicle alongside";
   default:return "";
  }
 }
 static void ObserveTraffic(Vehicle[] vehicles){
  if(yard||sensorFailed||step>8)return;
  try{
   if(ReverseMotion()||motorway||offRoad){fixtureKind=0;signUntil=0;}
   else FindFixture();
   var pos=car.Position;var f=car.ForwardVector;var r=car.RightVector;
   float own=Dot(car.Velocity,f);
   bool stopped=fixtureKind==2&&car.IsStoppedAtTrafficLights,moving=false,crossing=false,rear=false;
   float lineReference=-1;
   bool crossFlow=false;
   Vehicle risk=null;
   Adjacent l=Adjacent.Clear,b=Adjacent.Clear;
   foreach(var v in vehicles){
    if(!Alive(v)||v==car)continue;
    var d=v.Position-pos;float x=Dot(d,r),y=Dot(d,f);
    var velocity=v.Velocity;float vy=Dot(velocity,f),align=Dot(f,v.ForwardVector);
   if(y>2&&y<16&&Math.Abs(d.Z)<1.8f&&Math.Abs(x)>1.5f&&Math.Abs(x)<3.7f&&v.Speed<.6f&&Math.Abs(align)>.8f){
    int side=x*align>0?0:1;
    if(N.GET_VEHICLE_DOOR_ANGLE_RATIO<float>(v,side)>.15f||N.GET_VEHICLE_DOOR_ANGLE_RATIO<float>(v,side+2)>.15f)
     Advise("Open door ahead   Give the vehicle room",4);
   }
    if(!Alive(v.Driver))continue;
    ObserveGap(pos,v.Position,velocity,align);
    if((junction||nearJunction)&&v.Speed>2&&TrafficRules.Crossing(x,y,d.Z,Dot(velocity,r),vy,own)&&
       LaneRules.TurnConflict(x,y,d.Z,Dot(velocity-car.Velocity,r),vy-own,align))risk=v;
    float lateral=Dot(velocity,r);
   if((junction||nearJunction||approach)&&(signal==1||phase==4&&deck[paper.Completed]==1)&&School.Oncoming(x,y,d.Z,align,own-vy)){
    Advise("Oncoming traffic   Wait for a clear left turn",4);crossBusy=Now+950;
   }
   if(School.Backing(x,y,d.Z,lateral,vy,own)){
    if(Dot(velocity,v.ForwardVector)<-.4f)Advise("Vehicle reversing into your path   Be ready to stop",5);
    else if(v.Model.IsBus)Advise("Bus pulling out   Leave space",4);
   }
   var zone=TrafficRules.Side(x,y,d.Z,align,vy,vy-own);
    if(zone!=Adjacent.Clear&&(v.IsBike||v.IsBicycle)&&(x<0?signal==1:signal==-1))
     Advise(x<0?"Rider on the left   Check beside you":"Rider on the right   Check beside you",4);
    if(x<0&&zone>l)l=zone;
    if(x>0&&zone>b)b=zone;
    if(TrafficRules.Rear(x,y,d.Z,align,vy-own))rear=true;
    if(TrafficRules.Crossing(x,y,d.Z,Dot(velocity,r),vy,own))crossing=true;
    if(fixtureKind!=2||Math.Abs(d.Z)>2.3f)continue;
    float crossAt=Dot(d,axis);
    if(Math.Abs(Dot(v.ForwardVector,axis))<.3f&&Math.Abs(Dot(velocity,sideAxis))>3.5f&&
       crossAt>1&&crossAt<24&&Math.Abs(Dot(d,sideAxis))<14)crossFlow=true;
    if(align<.92f||Math.Abs(x)>6||y< -10||y>55)continue;
    float toPole=Dot(post-v.Position,axis);
    if(toPole>=-3&&toPole<=32&&v.IsStoppedAtTrafficLights){
     stopped=true;
     if(toPole>=0&&toPole<=22&&v.Speed<.45f&&Math.Abs(x)>1.8f&&(lineReference<0||toPole<lineReference))
      lineReference=toPole;
    }
    if(Math.Abs(toPole)<7&&vy>4&&y>2)moving=true;
   }
   if(l!=Adjacent.Clear)leftBusy=Now+950;
   if(b!=Adjacent.Clear)rightBusy=Now+950;
   if(crossing)crossBusy=Now+950;
   if(rear)rearBusy=Now+1400;
   string leftText=SideDescription(l,"Left"),rightText=SideDescription(b,"Right");
   string msg=crossing?"Cross traffic   Check both ways":leftText+(l!=0&&b!=0?"     /     ":"")+rightText;
   if(msg.Length==0&&rear)msg="Vehicle closing quickly behind";
   if(msg.Length>0){
    trafficHint=msg;trafficUntil=Now+450;
    if(msg!=lastAlert)Game.LogTrivial("DMV nearby "+msg);
    lastAlert=msg;
   }else if(Now>=trafficUntil)lastAlert="";
   WatchSigns(pos,f,r,crossing);
   WatchLanes(pos,f,r);
   CheckTurnRisk(risk);
   if(!scanned){Game.LogTrivial("DMV traffic and sign scan active");scanned=true;}
   if(fixtureKind==0)return;
   float ahead=Dot(post-pos,axis);
   if(ahead>58||ahead< -10||Dot(axis,f)<.55f||Math.Abs(Dot(post-pos,sideAxis))>15){
    fixtureKind=0;signUntil=0;return;
   }
   signUntil=Now+480;
   if(fixtureKind==1){
    // Front bumper estimate for the supported sedans.
    if(N.DOES_ENTITY_EXIST<bool>(stopHandle)&&Vector3.Distance(post,N.GET_ENTITY_COORDS<Vector3>(stopHandle,false))<.45f)stopHits++;
    float distance=ahead-2.3f;
    bool passed=approachStop.Sample(distance,speed,Now);
    signHint=approachStop.Halted?"STOP   Check cross traffic":distance>7?"STOP ahead   "+(int)distance+" m":"STOP   Hold still for one second";
    if(passed){
     if(!approachStop.Halted&&SignRules.Verified(stopHits,stopInitial,Dot(post-pos,sideAxis),stopDot)&&Dot(f,axis)>.9f&&Road(0,0)&&Now>=signBlock){
      Fault("Missed full stop at STOP sign",8);signBlock=Now+6500;
     }
     lastStop=post;lastStopTime=Now;fixtureKind=0;
     signHint=approachStop.Halted?"Full stop recorded":"STOP   No full stop detected";
     signUntil=Now+2000;Game.LogTrivial("DMV "+signHint+" at "+post);
    }
   }else{
    var verdict=citySignal.Sample(Now,ahead,lineReference,crossFlow,moving,
     Dot(axis,f)>.96f&&gear==1&&signal==0&&(junction||nearJunction)&&Dot(car.Velocity,axis)>-.1f,speed);
    if(verdict!=CrossingVerdict.None&&(lastRedReview==0||Now-lastRedReview>6500)){
     lastRedReview=Now;
     Game.LogTrivial("DMV signal crossing "+verdict+" pole="+post+" reference="+lineReference+" range="+ahead);
     if(verdict==CrossingVerdict.Strong)Fault("Likely red signal violation",12);
     else if(practice)Advise("Possible red light   Check the signal before crossing",4);
    }
    if(ahead< -4){fixtureKind=0;signUntil=0;return;}
    var sample=TrafficRules.Lamp(stopped,moving,crossing);
    if(sample!=evidence){stableSince=Now;evidence=sample;Game.LogTrivial("DMV signal evidence "+sample);}
    signHint=Now-stableSince<550||sample==LampEvidence.Unknown?"Signal ahead   Check the light":
     sample==LampEvidence.LikelyRed?"Signal   Likely red   Check the light":"Signal   Traffic moving   Verify green";
   }
  }catch(Exception e){
   ResetSigns();sensorFailed=true;trafficUntil=signUntil=0;
   Game.LogTrivial("DMV traffic advisories disabled for this drive: "+e);
  }
 }
 static void TrafficHints(){
  if(uiTime<priorityUntil)Caption(priorityText,580);
  if(uiTime<laneHintEnd)Caption(laneHint,610);
  if(uiTime<signUntil)Caption(signHint,660);
  if(uiTime<signEnd)Caption(advice,uiTime<signUntil?635:660);
  if(uiTime<trafficUntil)Caption(trafficHint,685);
 }
}
