using System;
using System.Collections.Generic;
// A rolling heading window allows long, gentle bends without accepting a junction turn.
public sealed class StraightRun {
 public const float Goal=80;
 public float Metres {get;private set;}
 public bool Waiting {get;private set;}
 public bool Withdraw {get;private set;}
 public bool Complete {get{return !Withdraw&&Metres>=Goal;}}
 float travel,backtrack,nextSample;
 int blockedSamples;
 readonly Queue<KeyValuePair<float,float>> trail=new Queue<KeyValuePair<float,float>>();
 public StraightRun(float bearing){
  trail.Enqueue(new KeyValuePair<float,float>(0,bearing));nextSample=1;
 }
 public void Probe(bool roadEnds){
  blockedSamples=roadEnds?blockedSamples+1:0;
  if(blockedSamples>=3)Withdraw=true;
 }
 public void Advance(float forward,float bearing,float speed,bool drive,bool grounded,float maxStep){
  Waiting=speed<1;
  if(Withdraw||Waiting||!grounded||Math.Abs(forward)>maxStep)return;
  if(forward<0){backtrack-=forward;return;}
  if(!drive||forward==0)return;
  float retraced=Math.Min(backtrack,forward);
  backtrack-=retraced;forward-=retraced;
  travel+=forward;
  while(trail.Count>1&&travel-trail.Peek().Key>20)trail.Dequeue();
  if(Math.Abs(Assessment.Delta(trail.Peek().Value,bearing))>=48){Withdraw=true;return;}
  if(travel>=nextSample){trail.Enqueue(new KeyValuePair<float,float>(travel,bearing));nextSample=travel+1;}
  Metres=Math.Min(Goal,Metres+forward);
 }
}
public class Assessment {
 public int Score=100, Completed;
 public string Critical;
 public bool Practice;
 public int Required=7;
 public List<string> Notes=new List<string>();
 public bool Passed {get{return Rules.Pass(Practice,Score,Completed,Required,Critical);}}
 public static int Category(string note){
  string n=note.ToLowerInvariant();
  if(n.Contains("mirror")||n.Contains("shoulder")||n.Contains("check")||n.Contains("blind"))return 0;
  if(n.Contains("signal")||n.Contains("indicator"))return 1;
  if(n.Contains("speed")||n.Contains("closely")||n.Contains("gap")||n.Contains("braking"))return 2;
  return 3;
 }
 public readonly int[] Loss=new int[4];
 public static bool RetryDue(int elapsed,int step,int cmd,int stable){
  return elapsed>95000&&step==8&&cmd!=3&&cmd!=6&&stable==0;
 }
 public void RecordFault(string reason,int cost,string caption,int total,bool grouped){
  if(grouped&&Notes.Count>0)Notes.RemoveAt(Notes.Count-1);
  Mark(reason,cost);
  Notes[Notes.Count-1]="-"+total+"  "+caption;
 }
 public void Mark(string reason,int cost){
  Loss[Category(reason)]+=cost;
  Score=Math.Max(0,Score-cost);
  Notes.Add("-"+cost+"  "+reason);
 }
 public static float Delta(float from,float to){return (to-from+540)%360-180;}
 public static int Turn(float delta){return Math.Abs(delta)>=60 && Math.Abs(delta)<=135 ? Math.Sign(delta):0;}
 public static bool Lane(float forward,float side,float yaw){
  return forward>9 && side>=2.6f && side<=5.5f && Math.Abs(yaw)<9;
 }
 public static void Shuffle(int[] a,Random r){
  for(int i=a.Length-1;i>0;i--){int j=r.Next(i+1);int v=a[j];a[j]=a[i];a[i]=v;}
 }
}
