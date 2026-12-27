using System;
using Rage;
public static partial class EntryPoint {
 sealed class Emitter {
  public SpeechJob job;
  public Vector3 local;
  public float level;
  public string name;
  public void Stop(){
   if(job==null)return;
   if(job.Error!=null)Game.LogTrivial("DMV audio "+name+" "+job.Error);
   job.Dispose();job=null;
  }
 }
 static readonly Emitter[] emitters={new Emitter(),new Emitter(),new Emitter(),new Emitter(),new Emitter(),new Emitter()};
 static int mixAt;
 static void LocateSound(Vector3 world,float level,out float side,out float volume,out float behind){
  Vector3 d=world-N.GET_FINAL_RENDERED_CAM_COORD<Vector3>();
  var rot=N.GET_FINAL_RENDERED_CAM_ROT<Vector3>(2);
  side=Rules.VoicePan(d.X,d.Y,d.Z,rot.Z);
  behind=Rules.Behind(d.X,d.Y,d.Z,rot.Z,rot.X);
  volume=level*Rules.VoiceGain((float)Math.Sqrt(Dot(d,d)))*(1-.14f*behind);
 }
 static void Foley(string name,Vector3? overridePosition=null){
  if(!Alive(car))return;
  bool sensor=name=="Proximity";
  int channel=overridePosition.HasValue?5:sensor?1:name=="BeltChime"?2:name.StartsWith("Relay")?3:name=="Latch"||name=="Key"?4:0;
  var sound=emitters[channel];
  if(sensor&&sound.job!=null&&sound.job.Active)return;
  sound.Stop();sound.name=name;
  var local=new Vector3(-.37f,.55f,.39f);
  if(sensor){
   float x=sensorSide.EndsWith("LEFT")?-.61f:sensorSide.EndsWith("RIGHT")?.61f:0;
   local=new Vector3(x,sensorSide.StartsWith("REAR")?-1.24f:.65f,.38f);
  }else if(name.StartsWith("Shift"))local=new Vector3(-.015f,selectorTo,.25f);
  else if(name.StartsWith("Brake"))local=new Vector3(-.092f,.015f,.21f);
  else if(name=="Latch")local=latchPoint;
  else if(name=="Key")local=KeySlot();
  sound.local=overridePosition??local;
  sound.level=sensor?.54f:channel==3?.32f:channel==2?.52f:.69f;
  float pan,gain,back;
  LocateSound(car.GetOffsetPosition(sound.local),sound.level,out pan,out gain,out back);
  sound.job=new SpeechJob(Asset("Foley/"+name+".wav"),pan,gain,sound,back);
 }
 static void TrackEffects(){
  if(Now<mixAt)return;
  mixAt=Now+20;
  foreach(var sound in emitters){
   if(sound.job==null)continue;
   if(!sound.job.Active||!Alive(car)){sound.Stop();continue;}
   float pan,gain,back;
   LocateSound(car.GetOffsetPosition(sound.local),sound.level,out pan,out gain,out back);
   sound.job.Update(pan,gain,back);
  }
 }
 static void StopFoley(){foreach(var sound in emitters)sound.Stop();}
}
