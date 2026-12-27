using System;
internal static class School {
 public static int CompletedChecks(int mask){
  int count=0;for(int i=0;i<8;i++)if((mask&(1<<i))!=0)count++;
  return count;
 }
 public static bool DebriefAdvance(int elapsed,bool silent,bool verdict){
  return verdict?elapsed>=2750&&silent:elapsed>=5450||elapsed>=3050&&silent;
 }
 public static readonly string[] Names={"Open Road","Skills yard","Circuit","1  Car control","2  Turns","3  Lane changes","4  Parking","5  Junctions"};
 public static readonly string[] Detail={"Follow changing instructions in live traffic.","Practise parking and low-speed manoeuvres.","Follow the gates and practise roundabouts.","Set up, move off, steer straight, brake smoothly and park.","Practise left and right turns in traffic, then park.","Move one lane each way when clear, then park.","Practise reversing into a bay and parallel parking.","Practise a stop, a traffic light and a roundabout."};
 static readonly int[][] drills={new[]{3,4,5},new[]{1,-1,5},new[]{2,-2,5},new[]{8,7,5},new[]{12,13,15,5}};
 // Keep the existing course IDs so open road remains the default and full-length.
 public static readonly int[] PracticeOrder={3,4,5,6,7,0,1,2};
 public static float CurbDistance(float[] z){
  // A raised sidewalk persists beyond the gutter. Ignore road camber and isolated bumps.
  for(int k=12;k+2<z.Length;k++){
   float baseZ=Math.Min(z[k-1],z[k-2]);
   if(z[k]-baseZ>=.075f&&z[k+1]-baseZ>=.07f&&z[k+2]-baseZ>=.07f)return (k-.5f)*.2f;
  }
  return -1;
 }
 public static float BayInset(float curb){
  return curb<0?2.15f:Math.Min(3.4f,Math.Max(.8f,curb-1.48f));
 }
 public static bool BayGround(float reference,float ground){
  return Math.Abs(reference-ground)<1.65f;
 }
 public static bool ParkedHeight(float ground,float centre,float bottom){
  // Reject a vehicle still at spawn height or embedded by more than suspension travel.
  float clearance=centre-ground+bottom;
  return centre-ground>.21f&&clearance>=-.16f&&clearance<=.19f;
 }
 public static int QueueModel(int slot,int selected,int existing,bool[] available,Random rng){
  if(slot==0&&selected>=0&&selected<available.Length&&selected!=1&&available[selected])return selected;
  if(existing>=0&&existing!=1&&existing<available.Length&&available[existing])return existing;
  int n=0,result=-1;
  for(int i=0;i<available.Length;i++)if(i!=1&&available[i]&&rng.Next(++n)==0)result=i;
  return result<0&&available.Length>1&&available[1]?1:result;
 }
 public static string Medal(int score){return score>=90?"Gold":score>=80?"Silver":"Bronze";}
 public static int ScoreFromRecord(string record){
  const string tag="PRACTICE COMPLETE   ";
  int at=record.IndexOf(tag,StringComparison.Ordinal);
  if(at<0||RecordedLesson(record)<3)return -1;
  at+=tag.Length;
  int end=record.IndexOf("/100",at,StringComparison.Ordinal),value;
  return end>at&&int.TryParse(record.Substring(at,end-at),out value)&&value>=0&&value<=100?value:-1;
 }
 public static int RecordedLesson(string record){
  for(int id=3;id<Names.Length;id++){
   string title="PRACTICE  /  "+Names[id]+"   PRACTICE COMPLETE   ";
   if(record.Contains(title)&&record.Contains("|   "+Count(id)+"/"+Count(id)+"   |"))return id;
  }
  return -1;
 }
 public static int NextPractice(int id,int change){
  int n=PracticeOrder.Length;
  return PracticeOrder[(Array.IndexOf(PracticeOrder,id)+change+n)%n];
 }
 public static int CourseHit(float x,float y){
  if(x<394||x>=754||y<42||y>=42+31*PracticeOrder.Length)return -1;
  return PracticeOrder[(int)((y-42)/31)];
 }
 public static int[] Tasks(int course){return (int[])drills[course-3].Clone();}
 public static int Count(int course){return course<3?new[]{8,6,5}[course]:drills[course-3].Length;}
 public static int Course(int selected,bool practice){return selected<3||practice?selected:selected==6?1:selected==7?2:0;}
 public static float Smooth(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 public static float Steer(float prior,int input,float kmh,int ms){
  float target=input*Math.Max(.42f,1f-Math.Max(0,kmh-20)*.006f);
  float rate=input==0?3.1f:prior*input<0?3.95f:kmh<20?2.85f:2.12f;
  if(input!=0&&prior*input>=0)rate*=.62f+.38f*Smooth(Math.Abs(prior)/.23f);
  float d=rate*Math.Min(75,Math.Max(0,ms))*.001f;
  if(Math.Abs(target-prior)<.14f)d*=.38f+.62f*Math.Abs(target-prior)/.14f;
  return prior+Math.Max(-d,Math.Min(d,target-prior));
 }
 public static int Pulse(float metres){return metres>2.4f?0:120+(int)(Math.Max(0,metres-.25f)*270);}
 public static bool Backing(float x,float y,float z,float vx,float vy,float own){
  if(Math.Abs(z)>1.85f||y<2||y>24||Math.Abs(x)>10||x*vx>=0||Math.Abs(vx)<.45f)return false;
  float t=-x/vx;return t<3&&Math.Abs(y+(vy-own)*t)<5;
 }
 public static bool Oncoming(float x,float y,float dz,float alignment,float relative){
  return alignment<-.8f&&Math.Abs(dz)<2&&x<-.9f&&x> -9&&y>4&&y<55&&relative>3&&y/relative<3.4f;
 }
 public static bool TooFar(float x,float forward,float yaw,int lanes){
  return lanes>=3&&Math.Abs(x)>5.3f&&Math.Abs(x)<8.4f&&forward>=12&&forward<=60&&Math.Abs(yaw)<10;
 }
 public static bool ReverseRisk(float x,float y,float dz,float own,float closing){
  return own>1.15f&&closing>.8f&&Math.Abs(x)<1.05f&&Math.Abs(dz)<1.6f&&y< -1.6f&&-y<2.65f+.6f*closing;
 }
 public static string Tip(int cmd,int stage){
  if(stage==1)return cmd==3?"Keep the wheel steady and look well ahead.":cmd==6?"Brake firmly now.":cmd>=7&&cmd<=11?"Slow down and check clearance on both sides.":cmd>=12?"Read the markings before entering the exercise.":"Check traffic first. Signal before moving.";
  switch(cmd){
   case 1:case -1:return "Check the exit and yield to crossing traffic. Turn only when clear.";
   case 2:case -2:return "Check both mirrors, signal, check your shoulder, then move one lane.";
   case 3:return "Follow the road. Stop when needed. Your distance is saved.";
   case 4:case 5:return "Signal right, stop parallel to the curb and hold still.";
   case 6:return "Hold the brake until the car stops.";
   case 7:case 8:case 9:return "Use small steering corrections. Straighten inside the markers.";
   case 10:return "Hold S until stopped. Release it gently as you pull away.";
   case 11:return "Turn across, reverse on opposite lock, then drive forward.";
   case 12:return "Stop before the white line for at least a second and a half.";
   case 13:return "Wait behind the line until the training light turns green.";
   case 14:return "Look down the centre of the lane. Avoid sudden steering inputs.";
   default:return "Stay outside. After the first exit, signal right for the second.";
  }
 }
}
